using Microsoft.Data.Sqlite;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace Aeron.Infrastructure;

/// <summary>
/// Offline restoration of the existing plaintext Foundation pre-migration snapshots.
/// This does not restore memory or implement encryption or key recovery.
/// </summary>
public sealed partial class SqliteBackupRestorer
{
    private readonly SqliteConnectionFactory _factory;

    public SqliteBackupRestorer(SqliteConnectionFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <summary>
    /// Replaces an existing Foundation database with a validated snapshot. The application
    /// must be stopped and all SQLite connections closed. Refuses WAL/journal sidecars and
    /// concurrent file handles rather than attempting recovery of a live database.
    /// Only Windows x64 is supported because the exclusion relies on Windows file sharing.
    /// </summary>
    public async Task RestoreAsync(string backupPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath);
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Offline Foundation restore requires Windows file-sharing semantics.");

        var source = Path.GetFullPath(backupPath);
        var destination = Path.GetFullPath(_factory.Paths.DatabaseFilePath);
        if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Backup and destination must be different files.", nameof(backupPath));
        if (!File.Exists(destination))
            throw new FileNotFoundException("An existing offline Foundation destination is required.", destination);

        // Stage in the destination directory so replacement is a same-volume operation.
        var stage = Path.Combine(Path.GetDirectoryName(destination)!, $".aeron-restore-{Guid.NewGuid():N}.db");
        try
        {
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (input.Length == 0)
                    throw new InvalidDataException("The backup is empty.");
                EnsureNoSidecars(source);
                await using var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await input.CopyToAsync(output, cancellationToken).ConfigureAwait(false);
                await output.FlushAsync(cancellationToken).ConfigureAwait(false);
                output.Flush(flushToDisk: true);
            }

            WindowsAclHelper.SecureFile(stage);
            await PrepareStageAsync(stage, cancellationToken).ConfigureAwait(false);
            // SQLite does not share DELETE access on its read-only handle. First
            // validate while denying writes, then reacquire a rename-capable handle
            // and compare the exact bytes before using it.
            byte[] validatedHash;
            await using (var validationLock = new FileStream(stage, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                await ValidateStageAsync(stage, cancellationToken).ConfigureAwait(false);
                EnsureNoSidecars(stage);
                validatedHash = await SHA256.HashDataAsync(validationLock, cancellationToken).ConfigureAwait(false);
            }
            using var stageLock = OpenStageForRename(stage);
            if (stageLock.IsInvalid)
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Unable to lock the restore stage.");
            using var stageStream = new FileStream(stageLock, FileAccess.Read);
            var renameHash = await SHA256.HashDataAsync(stageStream, cancellationToken).ConfigureAwait(false);
            if (!CryptographicOperations.FixedTimeEquals(validatedHash, renameHash))
                throw new InvalidDataException("The validated restore stage changed before replacement.");
            EnsureNoSidecars(stage);
            cancellationToken.ThrowIfCancellationRequested();

            // FileShare.Delete allows this process to replace the file, while excluding
            // other read/write handles both before and during replacement on Windows.
            using var destinationLock = new FileStream(destination, FileMode.Open, FileAccess.Read, FileShare.Delete);
            EnsureNoSidecars(destination);
            cancellationToken.ThrowIfCancellationRequested();
            RenameStage(stageLock, destination);
        }
        finally
        {
            // Never silently report success if staging cleanup fails.
            foreach (var suffix in new[] { "", "-wal", "-shm", "-journal" })
                File.Delete(stage + suffix);
        }
    }

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
        uint creation, uint attributes, IntPtr template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetFileInformationByHandle(SafeFileHandle file, int informationClass, IntPtr info, uint size);

    private static SafeFileHandle OpenStageForRename(string stage) =>
        // GENERIC_READ | DELETE; share read and delete, but never writes.
        CreateFile(stage, 0x80010000, 0x00000005, IntPtr.Zero, 3, 0x80, IntPtr.Zero);

    private static void RenameStage(SafeFileHandle stage, string destination)
    {
        if (IntPtr.Size != 8)
            throw new PlatformNotSupportedException("Foundation restore requires Windows x64.");
        // FILE_RENAME_INFO_EX on x64: DWORD Flags, aligned HANDLE,
        // DWORD FileNameLength, followed by a non-terminated UTF-16 filename.
        var name = Encoding.Unicode.GetBytes(destination);
        var size = checked(20 + name.Length);
        var info = Marshal.AllocHGlobal(size);
        try
        {
            for (var i = 0; i < size; i++) Marshal.WriteByte(info, i, 0);
            // Replace the existing file using POSIX semantics while its exclusive
            // read handle is held; other readers/writers remain excluded.
            Marshal.WriteInt32(info, 0, 0x1 | 0x2);
            Marshal.WriteInt32(info, 16, name.Length);
            Marshal.Copy(name, 0, IntPtr.Add(info, 20), name.Length);
            if (!SetFileInformationByHandle(stage, 22, info, (uint)size))
                throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
        finally
        {
            Marshal.FreeHGlobal(info);
        }
    }

    private static void EnsureNoSidecars(string path)
    {
        if (File.Exists(path + "-wal") || File.Exists(path + "-shm") || File.Exists(path + "-journal"))
            throw new IOException("SQLite sidecar files exist; close all connections and resolve them before restoring.");
    }

    private static async Task PrepareStageAsync(string stage, CancellationToken ct)
    {
        await using (var connection = new SqliteConnection(
            SqliteConnectionFactory.BuildConnectionString(stage, SqliteOpenMode.ReadWrite)))
        {
            await connection.OpenAsync(ct).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode=DELETE";
            var mode = (string?)await command.ExecuteScalarAsync(ct).ConfigureAwait(false);
            if (!string.Equals(mode, "delete", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Unable to make the staged database standalone.");
        }
        EnsureNoSidecars(stage);
    }

    private static async Task ValidateStageAsync(string stage, CancellationToken ct)
    {
        await using var connection = new SqliteConnection(
            SqliteConnectionFactory.BuildConnectionString(stage, SqliteOpenMode.ReadOnly));
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA trusted_schema=OFF; PRAGMA integrity_check;";
        await using (var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            if (!await reader.ReadAsync(ct).ConfigureAwait(false) || reader.GetString(0) != "ok" ||
                await reader.ReadAsync(ct).ConfigureAwait(false))
                throw new InvalidDataException("Backup failed SQLite integrity validation.");
        }

        await VerifyColumnsAsync(connection, "schema_migrations", ["version|INTEGER|1|1", "name|TEXT|1|0", "checksum_sha256|TEXT|1|0", "applied_at_utc|TEXT|1|0"], ct).ConfigureAwait(false);
        await VerifyColumnsAsync(connection, "app_instance_meta", ["key|TEXT|1|1", "value|TEXT|1|0", "updated_at_utc|TEXT|1|0"], ct).ConfigureAwait(false);
        await VerifyColumnsAsync(connection, "lifecycle_journal", ["id|INTEGER|0|1", "instance_id|TEXT|1|0", "state|TEXT|1|0", "reason|TEXT|1|0", "occurred_at_utc|TEXT|1|0"], ct).ConfigureAwait(false);

        var known = SqliteMigrationRunner.LoadBuiltInMigrations().OrderBy(m => m.Version).ToArray();
        command.CommandText = "SELECT version, name, checksum_sha256, applied_at_utc FROM schema_migrations ORDER BY version";
        await using (var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            var index = 0;
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                if (index >= known.Length || reader.GetInt32(0) != known[index].Version ||
                    reader.GetString(1) != known[index].Name || reader.GetString(2) != known[index].ChecksumSha256 ||
                    !DateTimeOffset.TryParse(reader.GetString(3), out _))
                    throw new InvalidDataException("Backup migration metadata is invalid or unsupported.");
                index++;
            }
            if (index == 0)
                throw new InvalidDataException("Backup has no Foundation migration metadata.");
        }

        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND name='ix_lifecycle_journal_occurred_at_utc' AND tbl_name='lifecycle_journal'";
        if (Convert.ToInt64(await command.ExecuteScalarAsync(ct).ConfigureAwait(false)) != 1)
            throw new InvalidDataException("Backup is missing the Foundation journal index.");
        command.CommandText = "PRAGMA foreign_key_check";
        await using (var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            if (await reader.ReadAsync(ct).ConfigureAwait(false))
                throw new InvalidDataException("Backup failed foreign-key validation.");
        }
    }

    private static async Task VerifyColumnsAsync(SqliteConnection connection, string table, string[] expected, CancellationToken ct)
    {
        await using var command = connection.CreateCommand();
        // Table names are fixed constants supplied by the caller, never user input.
        command.CommandText = $"PRAGMA table_info({table})";
        var columns = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            columns.Add($"{reader.GetString(1)}|{reader.GetString(2).ToUpperInvariant()}|{reader.GetInt32(3)}|{reader.GetInt32(5)}");
        if (!columns.SequenceEqual(expected, StringComparer.Ordinal))
            throw new InvalidDataException($"Backup has an invalid {table} schema.");
    }
}
