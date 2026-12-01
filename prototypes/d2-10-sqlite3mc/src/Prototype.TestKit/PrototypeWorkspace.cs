// AERON D2-10 S0.3 prototype. NON-PRODUCTION. Test harness only.
// Wires the real Phase 1 store, the real foundation storage factory, and this prototype's guard together.

using Aeron.Contracts;
using Aeron.Infrastructure;
using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure.Memory.Sqlite;
using Aeron.Security;
using Microsoft.Data.Sqlite;

namespace Aeron.Prototypes.D210;

/// <summary>
/// A disposable, ACL-secured AERON storage root for one test, under the system temp directory.
/// </summary>
public sealed class PrototypeWorkspace : IDisposable
{
    public PrototypeWorkspace(string label)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        Root = Path.Combine(Path.GetTempPath(), $"aeron-s0-3-{label}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Root);
        Paths = AppPaths.FromRoot(Root);
        Paths.EnsureCreatedAndSecured();
        Key = Sqlite3McNative.NewKey();
    }

    public string Root { get; }

    public AppPaths Paths { get; }

    /// <summary>This workspace's memory key: random per workspace, in-process only, never written anywhere.</summary>
    public string Key { get; }

    /// <summary>The encrypted memory database for this workspace.</summary>
    public string MemoryDatabasePath => Path.Combine(Paths.DataDirectory, "aeron_memory.db");

    public string FoundationDatabasePath => Paths.DatabaseFilePath;

    public EncryptedMemoryStoreFactory NewMemoryFactory() => new(MemoryDatabasePath, Key);

    /// <summary>Opens a keyed connection directly, bypassing the store, for assertions on raw state.</summary>
    public Task<KeyedConnection> OpenKeyedAsync(bool createNew = false, CancellationToken cancellationToken = default) =>
        SqliteKeyGuard.OpenAsync(MemoryDatabasePath, Key, createNew, cancellationToken);

    public static string NewKey() => Sqlite3McNative.NewKey();

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best effort cleanup of a temporary directory; each workspace is already unique.
        }
        catch (UnauthorizedAccessException)
        {
            // As above: a leftover ACL-protected temp directory must not fail the test result.
        }
    }
}

/// <summary>
/// Creates <see cref="EncryptedSqliteMemoryStore"/> instances whose connections are opened only through
/// <see cref="SqliteKeyGuard"/>. The store never sees the key.
/// </summary>
public sealed class EncryptedMemoryStoreFactory(string databasePath, string key)
{
    public string DatabasePath { get; } = Path.GetFullPath(databasePath);

    /// <summary>Set by the suite: captures the connection strings the store asked for.</summary>
    public List<string> ObservedConnectionStrings { get; } = [];

    public async Task<EncryptedSqliteMemoryStore> CreateStoreAsync(CancellationToken cancellationToken = default)
    {
        var store = new EncryptedSqliteMemoryStore(DatabasePath, OpenKeyedAsync);
        await store.EnsureSchemaAsync(cancellationToken).ConfigureAwait(false);
        return store;
    }

    private async Task<SqliteConnection> OpenKeyedAsync(string path, CancellationToken cancellationToken)
    {
        var keyed = await SqliteKeyGuard.OpenAsync(path, key, createNew: false, cancellationToken).ConfigureAwait(false);
        ObservedConnectionStrings.Add(keyed.ConnectionString);
        return keyed.Connection;
    }
}

/// <summary>
/// The real production foundation storage: <see cref="SqliteConnectionFactory"/> plus
/// <see cref="SqliteMigrationRunner"/> (checksum-verified migrations, WAL, ACL protection, no key).
/// </summary>
public static class FoundationStorage
{
    public static async Task<SqliteConnectionFactory> OpenAsync(AppPaths paths, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);
        var factory = new SqliteConnectionFactory(paths);
        var runner = new SqliteMigrationRunner(factory, SystemClock.Instance);
        await runner.MigrateAsync(cancellationToken).ConfigureAwait(false);
        return factory;
    }

    /// <summary>Writes one row through the real factory. Returns the row id.</summary>
    public static async Task<long> WriteJournalRowAsync(
        SqliteConnectionFactory factory,
        string reason,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var connection = await factory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO lifecycle_journal (instance_id, state, reason, occurred_at_utc)
            VALUES ($instance, $state, $reason, $occurred);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$instance", Guid.NewGuid().ToString("N"));
        command.Parameters.AddWithValue("$state", "Running");
        command.Parameters.AddWithValue("$reason", reason);
        command.Parameters.AddWithValue("$occurred", DateTimeOffset.UtcNow.ToString("O"));
        var id = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt64(id, System.Globalization.CultureInfo.InvariantCulture);
    }

    public static async Task<long> CountJournalRowsAsync(
        SqliteConnectionFactory factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var connection = await factory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM lifecycle_journal;";
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static async Task<string> IntegrityCheckAsync(
        SqliteConnectionFactory factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var connection = await factory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA integrity_check;";
        return Convert.ToString(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
    }

    /// <summary>
    /// Runs the production health probe (fresh connection, WAL/foreign-key/integrity/migration checks)
    /// behind the production redacting logger, exactly as the foundation does.
    /// </summary>
    public static async Task<DatabaseHealthResult> ProbeAsync(
        IAppPaths paths,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(paths);

        paths.EnsureCreatedAndSecured();
        var factory = new SqliteConnectionFactory(paths);
        var runner = new SqliteMigrationRunner(factory, SystemClock.Instance);

        // Production signatures, verified in source: SqliteDatabaseService takes three arguments, and
        // RedactingLogger is a logger rather than a service dependency, so it is created for its own
        // "does production logging still work next to encrypted memory" evidence.
        using var logger = new RedactingLogger(paths, new RedactionFilter(), SystemClock.Instance);
        logger.LogInfo(nameof(FoundationStorage), "S0.3 same-process probe: production logger active.");

        var service = new SqliteDatabaseService(factory, runner, new RedactionFilter());

        await service.InitializeAsync(cancellationToken).ConfigureAwait(false);
        return await service.ProbeAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Opens the foundation database with no key at all, to prove it stayed unencrypted.</summary>
    public static async Task<long> CountJournalRowsUnkeyedAsync(
        string databasePath,
        CancellationToken cancellationToken = default)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
            DefaultTimeout = 5,
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT count(*) FROM lifecycle_journal;";
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), System.Globalization.CultureInfo.InvariantCulture);
    }
}

/// <summary>
/// Every raw SQLite operation a test needs goes through here. Keeping the tests free of
/// Microsoft.Data.Sqlite types means a package-graph mistake shows up as one clean error in this file
/// instead of a dozen confusing resolution failures across the suite.
/// </summary>
public static class RawSqlite
{
    public static SqliteConnection OpenUnkeyed(string databasePath, SqliteOpenMode mode = SqliteOpenMode.ReadWrite) =>
        OpenUnkeyedWithPassword(databasePath, password: null, mode, pool: false);

    public static SqliteConnection OpenUnkeyedWithPassword(
        string databasePath, string? password, SqliteOpenMode mode = SqliteOpenMode.ReadWriteCreate, bool pool = false)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode = mode,
            Pooling = pool,
            DefaultTimeout = SqliteKeyGuard.DefaultTimeoutSeconds,
        };
        if (password is not null)
        {
            // The managed Password= path. Microsoft.Data.Sqlite only accepts it when the provider is
            // classified as encryption capable, which this prototype asserts separately (I-05).
            builder.Password = password;
        }

        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    public static string Scalar(SqliteConnection connection, string sql) =>
        Sqlite3McNative.Scalar(connection, sql);

    public static void Exec(SqliteConnection connection, string sql) =>
        Sqlite3McNative.Exec(connection, sql);

    public static long LastInsertRowId(SqliteConnection connection) =>
        Convert.ToInt64(Scalar(connection, "SELECT last_insert_rowid();"), System.Globalization.CultureInfo.InvariantCulture);

    public static void Backup(SqliteConnection source, SqliteConnection destination) =>
        source.BackupDatabase(destination);

    /// <summary>Opens a blocked, unkeyed connection and returns the SQLite error code of a failed read.</summary>
    public static int CaptureReadErrorCode(SqliteConnection connection, string sql)
    {
        try
        {
            _ = Scalar(connection, sql);
            return 0;
        }
        catch (SqliteException refusal)
        {
            return refusal.SqliteErrorCode;
        }
    }

    /// <summary>The managed provider assembly version, read without touching SQLite types in tests.</summary>
    public static string ProviderVersion() =>
        typeof(SqliteConnection).Assembly.GetName().Version?.ToString(3) ?? string.Empty;
}

/// <summary>Synthetic Phase 1 records. No real user data is ever created by this prototype.</summary>
public static class SyntheticMemory
{
    public static MemoryFact Fact(string id, string subject, string predicate, string obj, Sensitivity sensitivity = Sensitivity.Public) =>
        new()
        {
            MemoryId = id,
            Subject = subject,
            Predicate = predicate,
            Object = obj,
            Sensitivity = sensitivity,
            Origin = "s0-3-prototype",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };

    public static MemoryEvent Event(string id, string title, string summary, Sensitivity sensitivity = Sensitivity.Public) =>
        new()
        {
            EventId = id,
            Type = "synthetic",
            Title = title,
            Summary = summary,
            WhenIso = DateTimeOffset.UtcNow,
            Sensitivity = sensitivity,
            Origin = "s0-3-prototype",
        };

    public static MemoryChunk Chunk(string id, string text, string? sourceRef = "doc-s0-3", Sensitivity sensitivity = Sensitivity.Public) =>
        new()
        {
            ChunkId = id,
            SourceType = "doc",
            SourceRef = sourceRef,
            Text = text,
            WhenIso = DateTimeOffset.UtcNow,
            Sensitivity = sensitivity,
        };

    public static MemoryNugget Nugget(string id, string text, int pinLevel = 0) =>
        new()
        {
            NuggetId = id,
            Text = text,
            PinLevel = pinLevel,
            Origin = "s0-3-prototype",
        };

    public static ProfileCard Profile(string id, string displayName, string kind = "user") =>
        new()
        {
            ProfileId = id,
            DisplayName = displayName,
            Kind = kind,
        };
}
