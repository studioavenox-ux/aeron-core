// AERON D2-10 S0.3 prototype. NON-PRODUCTION. Test harness only.
// Guarded PRAGMA-key open: the only supported way the prototype creates or opens an encrypted database.

using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Aeron.Prototypes.D210;

/// <summary>An open, verified, keyed connection plus the ordered statements the guard executed.</summary>
public sealed record KeyedConnection(SqliteConnection Connection, IReadOnlyList<string> Statements, string ConnectionString);

/// <summary>
/// Raised when a guarded open refuses to proceed. Deliberately carries no key material and no inner
/// exception, so a failure path cannot leak either.
/// </summary>
public sealed class KeyedOpenRefusedException(int sqliteCode, string reason)
    : Exception("keyed open refused (" + reason + ")")
{
    public int SqliteCode { get; } = sqliteCode;
}

/// <summary>
/// Opens an encrypted SQLite3MC database with a controlled <c>PRAGMA key</c>.
/// </summary>
/// <remarks>
/// Invariants, each asserted by the prototype suite:
/// <list type="number">
/// <item>The key is the first statement executed on the connection, before any page can be read.</item>
/// <item>Pooling is off, so a previously keyed connection can never answer a later wrong-key open.</item>
/// <item><c>CreateNew</c> is atomic at the filesystem level and cleans up its reservation on failure.</item>
/// <item>An empty, whitespace or too-short key is refused before a file is created.</item>
/// <item>Refusals never include key material in the message or in an inner exception.</item>
/// </list>
/// </remarks>
public static class SqliteKeyGuard
{
    public const int MinimumKeyLength = 16;
    public const int DefaultTimeoutSeconds = 5;
    public const int SqliteNotADatabase = 26;

    /// <summary>Connection string used for every keyed open. Pooling is asserted off by the suite.</summary>
    public static string BuildConnectionString(string databasePath, SqliteOpenMode mode) =>
        new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode = mode,
            Cache = SqliteCacheMode.Default,
            ForeignKeys = true,
            DefaultTimeout = DefaultTimeoutSeconds,
            Pooling = false,
        }.ToString();

    /// <param name="key">
    /// The key. Applied as the first statement and never retained by this type.
    /// </param>
    /// <param name="createNew">
    /// <c>true</c> reserves the file atomically with <see cref="FileMode.CreateNew"/>, so an encrypted
    /// database can be created safely. <c>false</c> requires that the file already exists.
    /// </param>
    /// <remarks>
    /// When <paramref name="createNew"/> is <c>false</c> and the file does <b>not</b> exist, this method
    /// throws <see cref="FileNotFoundException"/> rather than a refusal. That distinction is deliberate:
    /// "no database here" is a caller bug, not a security outcome, and conflating the two would let a
    /// missing-file test pass as a wrong-key test.
    /// </remarks>
    public static async Task<KeyedConnection> OpenAsync(
        string databasePath,
        string key,
        bool createNew,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length < MinimumKeyLength)
        {
            throw new KeyedOpenRefusedException(-1, "key is empty or too short");
        }

        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrEmpty(directory))
        {
            throw new KeyedOpenRefusedException(-1, "database path has no directory");
        }

        Directory.CreateDirectory(directory);

        FileStream? reservation = null;
        SqliteConnection? connection = null;
        // Set when this call is the one that legitimately creates the file (as opposed to opening an
        // existing database), so the open can use ReadWriteCreate without weakening the existence check.
        var createdByThisCall = false;
        var statements = new List<string>();

        try
        {
            if (createNew)
            {
                // CreateNew is atomic: a race cannot turn this into an open/overwrite of an existing file.
                reservation = new FileStream(fullPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.ReadWrite);
                createdByThisCall = true;
            }
            else if (!File.Exists(fullPath))
            {
                // Not a refusal: there is nothing to guard. See the remarks on OpenAsync.
                throw new FileNotFoundException("The database to open does not exist.", fullPath);
            }

            // The reservation's job is done once it has atomically claimed the name: keeping the handle open
            // while SQLite also opens the same path only invites sharing violations.
            reservation?.Dispose();
            reservation = null;

            // The reservation above is what distinguishes "create" from "open": the file is ours and empty.
            // So a createNew open may use ReadWriteCreate to let SQLite initialise it. An open of an
            // existing database keeps ReadWrite, so a typo cannot silently create an empty database next to
            // a real one. Without this distinction a created database stayed a 0-byte file that no later
            // open could read ("The database to open does not exist" on every downstream test).
            var connectionString = BuildConnectionString(
                fullPath,
                createdByThisCall ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite);
            connection = new SqliteConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            // FIRST statement on this connection. Nothing has read page 1 yet.
            using (var keyCommand = connection.CreateCommand())
            {
                keyCommand.CommandText = "PRAGMA key = " + Quote(key);
                statements.Add("PRAGMA key = <redacted>");
                await keyCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            using (var timeoutCommand = connection.CreateCommand())
            {
                timeoutCommand.CommandText = "PRAGMA busy_timeout = 5000";
                statements.Add("PRAGMA busy_timeout = 5000");
                await timeoutCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            // Force decryption of page 1. A wrong key fails here with SQLITE_NOTADB, before any caller
            // can run a query of its own.
            using (var verifyCommand = connection.CreateCommand())
            {
                verifyCommand.CommandText = "SELECT count(*) FROM sqlite_master";
                statements.Add("SELECT count(*) FROM sqlite_master");
                await verifyCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            }

            var opened = connection;
            connection = null;
            reservation?.Dispose();
            reservation = null;
            return new KeyedConnection(opened, statements, connectionString);
        }
        catch (KeyedOpenRefusedException)
        {
            DisposeQuietly(connection);
            reservation?.Dispose();
            if (createdByThisCall)
            {
                CleanupDatabaseFiles(fullPath);
            }

            throw;
        }
        catch (SqliteException ex)
        {
            DisposeQuietly(connection);
            reservation?.Dispose();
            if (createdByThisCall)
            {
                CleanupDatabaseFiles(fullPath);
            }

            throw new KeyedOpenRefusedException(ex.SqliteErrorCode, "sqlite error " + ex.SqliteErrorCode.ToString(CultureInfo.InvariantCulture));
        }
        catch (FileNotFoundException)
        {
            // Missing database: a caller error, not a security outcome. Never mapped to a refusal.
            DisposeQuietly(connection);
            reservation?.Dispose();
            throw;
        }
        catch (IOException)
        {
            DisposeQuietly(connection);
            reservation?.Dispose();
            if (createdByThisCall)
            {
                CleanupDatabaseFiles(fullPath);
            }

            throw new KeyedOpenRefusedException(-1, "database path is unavailable or already exists");
        }
    }

    /// <summary>
    /// Deliberately unsafe shape, used only to prove the guard's value: opens a pooled connection and
    /// applies the key after <c>Open()</c> instead of before. The suite expects this to be refused.
    /// </summary>
    public static SqliteConnection OpenPooledKeyAfterOpen(string databasePath, string key)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode = SqliteOpenMode.ReadWrite,
            Pooling = true,
            DefaultTimeout = DefaultTimeoutSeconds,
        }.ToString();

        var connection = new SqliteConnection(connectionString);
        connection.Open();
        try
        {
            using var keyCommand = connection.CreateCommand();
            keyCommand.CommandText = "PRAGMA key = " + Quote(key);
            keyCommand.ExecuteNonQuery();

            using var verifyCommand = connection.CreateCommand();
            verifyCommand.CommandText = "SELECT count(*) FROM sqlite_master";
            verifyCommand.ExecuteScalar();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    /// <summary>Deletes a database and every sidecar. Returns the files removed.</summary>
    public static IReadOnlyList<string> DeleteDatabaseFiles(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        var removed = new List<string>();
        foreach (var candidate in new[] { fullPath, fullPath + "-wal", fullPath + "-shm", fullPath + "-journal" })
        {
            if (File.Exists(candidate))
            {
                File.Delete(candidate);
                removed.Add(candidate);
            }
        }

        return removed;
    }

    public static bool AnyDatabaseFileExists(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        return File.Exists(fullPath) || File.Exists(fullPath + "-wal") ||
               File.Exists(fullPath + "-shm") || File.Exists(fullPath + "-journal");
    }

    private static void CleanupDatabaseFiles(string fullPath)
    {
        foreach (var candidate in new[] { fullPath, fullPath + "-wal", fullPath + "-shm", fullPath + "-journal" })
        {
            try
            {
                if (File.Exists(candidate))
                {
                    File.Delete(candidate);
                }
            }
            catch (IOException)
            {
                // Best effort: the refusal itself has already been raised.
            }
        }
    }

    private static void DisposeQuietly(SqliteConnection? connection)
    {
        if (connection is null)
        {
            return;
        }

        try
        {
            connection.Dispose();
        }
        catch (InvalidOperationException)
        {
            // Disposing a half-open connection must never mask the refusal.
        }
    }

    private static string Quote(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";
}
