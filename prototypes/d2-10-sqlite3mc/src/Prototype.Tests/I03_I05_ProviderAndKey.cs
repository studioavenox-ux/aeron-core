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
        Assert.Equal("e_sqlite3mc", SQLitePCL.raw.GetNativeLibraryName());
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

        Assert.Single(identity.LoadedSqliteModules);
        Assert.Equal(
            identity.DllPath,
            Path.GetFullPath(identity.LoadedSqliteModules[0]),
            ignoreCase: true);
        Assert.EndsWith("e_sqlite3mc.dll", identity.LoadedSqliteModules[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProviderCannotBeReplaced_AfterFreeze()
    {
        var before = SQLitePCL.raw.GetNativeLibraryName();

        // raw.SetProvider is a no-op once frozen. This is the reason a bundle's Batteries_V2.Init()
        // cannot change the engine under a running test.
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_e_sqlite3());

        Assert.Equal(before, SQLitePCL.raw.GetNativeLibraryName());
    }

    [Fact]
    public void Sqlite3Mc_ReportsCipherIdentity_AndFts5()
    {
        var identity = Sqlite3McNative.Identity;

        Assert.False(string.IsNullOrWhiteSpace(identity.SqliteVersion));
        Assert.False(string.IsNullOrWhiteSpace(identity.CipherName));

        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        // Key even the in-memory probe: it exercises the same keyed code path the store uses, so an
        // engine that only worked unkeyed would fail here.
        Sqlite3McNative.Exec(connection, "PRAGMA key = '" + Sqlite3McNative.NewKey() + "'");
        Sqlite3McNative.Exec(connection, "CREATE VIRTUAL TABLE probe USING fts5(body);");
        Sqlite3McNative.Exec(connection, "INSERT INTO probe(body) VALUES ('synthetic cipher probe');");
        Assert.Equal("1", Sqlite3McNative.Scalar(connection, "SELECT count(*) FROM probe WHERE probe MATCH 'cipher'"));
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
        var version = typeof(SqliteConnection).Assembly.GetName().Version;
        Assert.NotNull(version);
        Assert.Equal("10.0.15", version!.ToString(3));
    }

    [Fact]
    public void PasswordKeyword_Works_WhenTheProviderIsEncryptionCapable()
    {
        using var workspace = new PrototypeWorkspace("i05-password");
        var path = workspace.MemoryDatabasePath;
        var key = workspace.Key;

        var create = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Password = key,
            Pooling = false,
        }.ToString();

        using (var connection = new SqliteConnection(create))
        {
            connection.Open();
            Sqlite3McNative.Exec(connection, "CREATE TABLE t(x TEXT NOT NULL);");
            Sqlite3McNative.Exec(connection, "INSERT INTO t VALUES ('synthetic password keyword');");
        }

        // Same criterion as S0.2 S-05c: create, close, reopen, read back. Nothing relaxed.
        using var reopened = new SqliteConnection(create);
        reopened.Open();
        Assert.Equal("synthetic password keyword", Sqlite3McNative.Scalar(reopened, "SELECT x FROM t LIMIT 1"));
    }

    [Fact]
    public async Task WrongPasswordKeyword_IsRefused()
    {
        using var workspace = new PrototypeWorkspace("i05-password-wrong");
        var path = workspace.MemoryDatabasePath;

        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-pw", "owner", "hides", Synthetic.MemoryToken));
        }

        var wrong = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadWrite,
            Password = WorkspaceKey.New(),
            Pooling = false,
        }.ToString();

        using var connection = new SqliteConnection(wrong);
        var failure = Assert.ThrowsAny<SqliteException>(() =>
        {
            connection.Open();
            // Microsoft.Data.Sqlite issues PRAGMA key and then forces decryption; assert the outcome by
            // reading a page too, so this test cannot pass merely because open is lazy.
            Sqlite3McNative.Scalar(connection, "SELECT count(*) FROM memory_facts");
        });
        Assert.Equal(SqliteKeyGuard.SqliteNotADatabase, failure.SqliteErrorCode);
    }

    [Fact]
    public async Task WrongKey_ReturnsNoRows_EvenThoughTheFileExists()
    {
        using var workspace = new PrototypeWorkspace("i05-wrong-rows");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-wrong", "owner", "has", Synthetic.MemoryToken));
        }

        var connectionString = SqliteKeyGuard.BuildConnectionString(workspace.MemoryDatabasePath, SqliteOpenMode.ReadWrite);
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        Sqlite3McNative.Exec(connection, "PRAGMA key = '" + WorkspaceKey.New() + "'");

        Assert.ThrowsAny<SqliteException>(() => Sqlite3McNative.Scalar(connection, "SELECT count(*) FROM memory_facts"));
    }
}

internal static class WorkspaceKey
{
    public static string New() => Sqlite3McNative.NewKey();

    public static Task<KeyedConnection> OpenKeyedAsyncWith(this PrototypeWorkspace workspace, string key, bool createNew) =>
        SqliteKeyGuard.OpenAsync(workspace.MemoryDatabasePath, key, createNew);
}
