namespace Aeron.Prototypes.D210;

using Microsoft.Data.Sqlite;

/// <summary>
/// Every raw SQLite operation the S0.3 suite needs, in one place. Those operations live here, in the
/// library that holds the Microsoft.Data.Sqlite.Core reference, rather than in the tests: a package
/// visibility mistake then shows up as one clean error instead of a dozen puzzling resolution failures.
/// </summary>
public static class RawSqlite
{
    /// <summary>Opens an unkeyed connection. Pass <c>":memory:"</c> for a private in-memory database.</summary>
    public static SqliteConnection OpenUnkeyed(string databasePath, SqliteOpenMode mode = SqliteOpenMode.ReadWrite)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DataSourceFor(databasePath),
            Mode = mode,
            Pooling = false,
            DefaultTimeout = SqliteKeyGuard.DefaultTimeoutSeconds,
        };

        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    /// <summary>
    /// <c>:memory:</c> is a magic name, not a path. Resolving it would turn an in-memory database into a
    /// file called ":memory:", so it bypasses path normalisation.
    /// </summary>
    private static string DataSourceFor(string databasePath) =>
        databasePath.Contains(":memory:", StringComparison.OrdinalIgnoreCase)
            ? databasePath
            : Path.GetFullPath(databasePath);

    /// <summary>
    /// Opens a database through the managed <c>Password=</c> path, entirely bypassing
    /// <see cref="SqliteKeyGuard"/>. Used only to prove that the managed provider does NOT treat the
    /// SQLite3MC build as encryption capable (assertion I-05), and that the refusal is not ours.
    /// </summary>
    public static SqliteConnection OpenWithManagedPassword(
        string databasePath, string password, SqliteOpenMode mode, bool pool)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath),
            Mode = mode,
            Pooling = pool,
            DefaultTimeout = SqliteKeyGuard.DefaultTimeoutSeconds,
            Password = password,
        };

        var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        return connection;
    }

    /// <summary>Builds a connection string without opening anything (pooling and mode experiments).</summary>
    public static string ConnectionString(string databasePath, SqliteOpenMode mode, bool pool, string? password = null)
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
            builder.Password = password;
        }

        return builder.ToString();
    }

    public static string Scalar(SqliteConnection connection, string sql) =>
        Sqlite3McNative.Scalar(connection, sql);

    public static void Exec(SqliteConnection connection, string sql) =>
        Sqlite3McNative.Exec(connection, sql);

    public static long LastInsertRowId(SqliteConnection connection) =>
        Convert.ToInt64(
            Scalar(connection, "SELECT last_insert_rowid();"),
            System.Globalization.CultureInfo.InvariantCulture);

    public static void Backup(SqliteConnection source, SqliteConnection destination) =>
        source.BackupDatabase(destination);

    /// <summary>
    /// Runs a read that a non-keyed connection cannot satisfy and returns the SQLite error code.
    /// Returns 0 when the read unexpectedly succeeded, so a test can assert that it did not.
    /// </summary>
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

    /// <summary>Whether a connection string enables connection pooling, without opening anything.</summary>
    public static bool PoolingEnabled(string connectionString) =>
        new SqliteConnectionStringBuilder(connectionString).Pooling;

    /// <summary>Opens an unkeyed connection asynchronously (used by backup paths).</summary>
    public static async Task<SqliteConnection> OpenUnkeyedAsync(
        string databasePath,
        SqliteOpenMode mode,
        CancellationToken cancellationToken = default)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DataSourceFor(databasePath),
            Mode = mode,
            Pooling = false,
            DefaultTimeout = SqliteKeyGuard.DefaultTimeoutSeconds,
        };

        var connection = new SqliteConnection(builder.ToString());
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        return connection;
    }

    /// <summary>Runs a PRAGMA-integrity-style single-value query and returns it as text.</summary>
    public static string IntegrityCheck(SqliteConnection connection) =>
        Scalar(connection, "PRAGMA integrity_check;");

    /// <summary>The managed provider version the process actually loaded.</summary>
    public static string ManagedProviderVersion() =>
        typeof(SqliteConnection).Assembly.GetName().Version?.ToString(3) ?? "(unknown)";

}
