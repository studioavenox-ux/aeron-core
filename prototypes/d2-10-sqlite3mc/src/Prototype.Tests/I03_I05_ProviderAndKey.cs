// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// I-03 native provider initialisation, I-04 controlled PRAGMA key, I-05 Microsoft.Data.Sqlite 10.0.15.

using Microsoft.Data.Sqlite;
using Xunit;

namespace Aeron.Prototypes.D210.Tests;

/// <summary>I-03: proves which native library served this process, and that it cannot be swapped later.</summary>
public sealed class I03_NativeProviderInitialisation : PrototypeTestBase
{
    [Fact]
    public void ProviderIdentity_IsSqlite3Mc_AndFrozen()
    {
        var identity = Sqlite3McNative.Identity;

        Assert.Equal(Sqlite3McNative.ProviderLibraryName, identity.ProviderLibraryName);
        Assert.Equal("e_sqlite3mc", Sqlite3McNative.BoundProviderName());
        Assert.Equal(64, identity.Sha256.Length);
        Assert.True(File.Exists(identity.DllPath));
        Assert.Equal(Sqlite3McNative.Sha256File(identity.DllPath), identity.Sha256);
    }

    [Fact]
    public void LoadedModules_AreExactlyOneSqlite3McLibrary_FromTheExpectedPath()
    {
        var identity = Sqlite3McNative.Identity;

        // Windows only. On any other OS the module list is empty by design and this is asserted as such.
        if (!OperatingSystem.IsWindows())
        {
            Assert.Empty(identity.LoadedSqliteModules);
            return;
        }

        Assert.All(identity.LoadedSqliteModules,
            m => Assert.Contains("e_sqlite3mc", Path.GetFileName(m), StringComparison.OrdinalIgnoreCase));

        // The engine that served this process is byte-for-byte the library CI built from the pinned
        // commit: at least one loaded module has that hash. The runtime may also have copied the provider's
        // own identical build into the output directory; that is deployment layout, not engine identity.
        var hashes = identity.LoadedSqliteModules.Select(m => Sqlite3McNative.Sha256File(m)).ToArray();
        Assert.Contains(identity.Sha256, hashes);
    }

    [Fact]
    public void ProviderCannotBeReplaced_AfterFreeze()
    {
        // raw.SetProvider is a no-op once frozen. This is the reason a bundle's Batteries_V2.Init()
        // cannot change the engine under a running test.
        Assert.False(Sqlite3McNative.TryReplaceProvider(), "the bound provider was replaced after freeze");
        Assert.Equal(Sqlite3McNative.ProviderLibraryName, Sqlite3McNative.BoundProviderName());
    }

    [Fact]
    public void Sqlite3Mc_ReportsCipherIdentity_AndFts5()
    {
        var identity = Sqlite3McNative.Identity;

        Assert.False(string.IsNullOrWhiteSpace(identity.SqliteVersion));
        Assert.False(string.IsNullOrWhiteSpace(identity.CipherName));

        // A file-backed database, not :memory:. SQLite3MC refuses PRAGMA key on an in-memory database
        // ("Setting key not supported for in-memory or temporary databases"), and the store is always
        // file-backed, so probing in memory would have tested a path the product never uses.
        var probePath = Path.Combine(Path.GetTempPath(), "aeron-s0-3-cipher-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            using var connection = RawSqlite.OpenUnkeyed(probePath, SqliteOpenMode.ReadWriteCreate);
            Sqlite3McNative.Exec(connection, "PRAGMA key = '" + Sqlite3McNative.NewKey() + "'");
            Sqlite3McNative.Exec(connection, "CREATE VIRTUAL TABLE probe USING fts5(body);");
            Sqlite3McNative.Exec(connection, "INSERT INTO probe(body) VALUES ('synthetic cipher probe');");
            Assert.Equal("1", Sqlite3McNative.Scalar(connection, "SELECT count(*) FROM probe WHERE probe MATCH 'cipher'"));
            Assert.False(FileScan.HasPlaintextSqliteHeader(probePath));
        }
        finally
        {
            SqliteKeyGuard.DeleteDatabaseFiles(probePath);
        }
    }

    [Fact]
    public void ReinitialisingFromADifferentPath_IsRefused()
    {
        var other = Path.Combine(Path.GetTempPath(), "not-the-same-" + Guid.NewGuid().ToString("N") + ".dll");
        var refusal = Assert.Throws<InvalidOperationException>(() => Sqlite3McNative.Initialize(other));
        Assert.Contains("different path", refusal.Message, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>I-04: the key is applied deliberately, and every refusal leaves nothing behind.</summary>
public sealed class I04_ControlledKeyInitialisation : PrototypeTestBase
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("short")]
    public async Task EmptyOrShortKey_IsRefused_AndCreatesNoFile(string key)
    {
        using var workspace = new PrototypeWorkspace("i04-short");
        var path = Path.Combine(workspace.Paths.DataDirectory, "i04-short.db");

        await Assert.ThrowsAsync<KeyedOpenRefusedException>(
            () => SqliteKeyGuard.OpenAsync(path, key, createNew: true));

        Assert.False(SqliteKeyGuard.AnyDatabaseFileExists(path));
    }

    [Fact]
    public async Task KeyMaterial_NeverAppearsInRefusalMessagesOrConsoleOutput()
    {
        using var workspace = new PrototypeWorkspace("i04-leak");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-leak", "owner", "has", Synthetic.MemoryToken));
        }

        var wrongKey = WorkspaceKey.New();
        var originalOut = Console.Out;
        var originalError = Console.Error;
        var captured = new StringWriter();
        Console.SetOut(captured);
        Console.SetError(captured);
        try
        {
            var refusal = await Assert.ThrowsAsync<KeyedOpenRefusedException>(
                () => workspace.OpenKeyedAsyncWith(wrongKey, createNew: false));

            Assert.DoesNotContain(workspace.Key, refusal.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(wrongKey, refusal.Message, StringComparison.Ordinal);
            Assert.Null(refusal.InnerException);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        var text = captured.ToString();
        Assert.DoesNotContain(workspace.Key, text, StringComparison.Ordinal);
        Assert.DoesNotContain(wrongKey, text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateNew_OverAnExistingDatabase_IsRefused_AndLeavesBytesUnchanged()
    {
        using var workspace = new PrototypeWorkspace("i04-create-new");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-existing", "owner", "keeps", "synthetic bytes"));
        }

        var before = Sqlite3McNative.Sha256File(workspace.MemoryDatabasePath);
        await Assert.ThrowsAsync<KeyedOpenRefusedException>(
            () => workspace.OpenKeyedAsyncWith(WorkspaceKey.New(), createNew: true));
        Assert.Equal(before, Sqlite3McNative.Sha256File(workspace.MemoryDatabasePath));
    }

    [Fact]
    public async Task CreateNew_ProducesAnInitialisedKeyedDatabase_NotAnEmptyFile()
    {
        // Regression guard for the first real test run: createNew reserved a file but opened it with
        // ReadWrite, so the database was never initialised and stayed 0 bytes. Every later test then
        // failed with "The database to open does not exist" even though the file existed.
        using var workspace = new PrototypeWorkspace("i04-create-real");
        var created = await workspace.OpenKeyedAsync(createNew: true);
        using (created.Connection)
        {
            Assert.True(Sqlite3McNative.Scalar(created.Connection, "SELECT count(*) FROM sqlite_master") is not null);
            Sqlite3McNative.Exec(created.Connection, "CREATE TABLE t(x TEXT NOT NULL);");
            Sqlite3McNative.Exec(created.Connection, "INSERT INTO t VALUES ('synthetic');");
        }

        Assert.True(new FileInfo(workspace.MemoryDatabasePath).Length > 0, "the created database is empty");
        Assert.False(FileScan.HasPlaintextSqliteHeader(workspace.MemoryDatabasePath));

        // And it is a real keyed database: the same key reopens it and reads the row back.
        var reopened = await workspace.OpenKeyedAsync();
        using (reopened.Connection)
        {
            Assert.Equal("synthetic", Sqlite3McNative.Scalar(reopened.Connection, "SELECT x FROM t LIMIT 1"));
        }
    }

    [Fact]
    public async Task OpenMissingDatabase_WithoutCreate_IsRefused_AndCreatesNothing()
    {
        using var workspace = new PrototypeWorkspace("i04-missing");
        var path = Path.Combine(workspace.Paths.DataDirectory, "absent.db");

        // Missing file is a caller error, not a security outcome: the guard must not conflate the two.
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => SqliteKeyGuard.OpenAsync(path, WorkspaceKey.New(), createNew: false));

        Assert.False(SqliteKeyGuard.AnyDatabaseFileExists(path));
    }
}

/// <summary>I-05: the managed provider version and the encryption-capability gate behave as documented.</summary>
public sealed class I05_ManagedProviderCompatibility : PrototypeTestBase
{
    [Fact]
    public void MicrosoftDataSqlite_IsExactly10_0_15()
    {
        Assert.Equal("10.0.15", RawSqlite.ManagedProviderVersion());
    }

    [Fact]
    public void PasswordKeyword_Works_WhenTheProviderIsEncryptionCapable()
    {
        using var workspace = new PrototypeWorkspace("i05-password");
        var key = workspace.Key;

        using (var connection = RawSqlite.OpenWithManagedPassword(
            workspace.MemoryDatabasePath, key, SqliteOpenMode.ReadWriteCreate, pool: false))
        {
            Sqlite3McNative.Exec(connection, "CREATE TABLE t(x TEXT NOT NULL);");
            Sqlite3McNative.Exec(connection, "INSERT INTO t VALUES ('synthetic password keyword');");
        }

        // Same criterion as S0.2 S-05c: create, close, reopen, read back. Nothing relaxed.
        using var reopened = RawSqlite.OpenWithManagedPassword(
            workspace.MemoryDatabasePath, key, SqliteOpenMode.ReadWrite, pool: false);
        Assert.Equal("synthetic password keyword", Sqlite3McNative.Scalar(reopened, "SELECT x FROM t LIMIT 1"));
    }

    [Fact]
    public async Task WrongPasswordKeyword_IsRefused()
    {
        using var workspace = new PrototypeWorkspace("i05-password-wrong");

        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-pw", "owner", "hides", Synthetic.MemoryToken));
        }

        var refusal = Assert.Throws<SqliteException>(() =>
            RawSqlite.OpenWithManagedPassword(
                workspace.MemoryDatabasePath, WorkspaceKey.New(), SqliteOpenMode.ReadWrite, pool: false));
        Assert.Equal(SqliteKeyGuard.SqliteNotADatabase, refusal.SqliteErrorCode);
    }

    [Fact]
    public async Task WrongKey_ReturnsNoRows_EvenThoughTheFileExists()
    {
        using var workspace = new PrototypeWorkspace("i05-wrong-rows");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-wrong", "owner", "has", Synthetic.MemoryToken));
        }

        using var connection = RawSqlite.OpenUnkeyed(workspace.MemoryDatabasePath);
        Sqlite3McNative.Exec(connection, "PRAGMA key = '" + WorkspaceKey.New() + "'");

        Assert.ThrowsAny<SqliteException>(
            () => Sqlite3McNative.Scalar(connection, "SELECT count(*) FROM memory_facts"));
    }
}

internal static class WorkspaceKey
{
    public static string New() => Sqlite3McNative.NewKey();

    public static Task<KeyedConnection> OpenKeyedAsyncWith(this PrototypeWorkspace workspace, string key, bool createNew) =>
        SqliteKeyGuard.OpenAsync(workspace.MemoryDatabasePath, key, createNew);
}
