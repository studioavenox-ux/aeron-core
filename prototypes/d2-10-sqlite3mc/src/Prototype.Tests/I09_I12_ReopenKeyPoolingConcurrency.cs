// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// I-09 reopen, I-10 wrong key, I-11 pooling, I-12 concurrency.

using Aeron.Infrastructure.Memory;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Aeron.Prototypes.D210.Tests;

/// <summary>I-09: encrypted data survives a full close/reopen cycle.</summary>
public sealed class I09_CloseAndReopen : PrototypeTestBase
{
    [Fact]
    public async Task DataSurvivesDisposeAndReopen_WithIntegrityOk()
    {
        using var workspace = new PrototypeWorkspace("i09-reopen");

        using (var first = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await first.StoreFactAsync(SyntheticMemory.Fact("f-persist", "owner", "lives in", "synthetic Bhubaneswar"));
            await first.StoreChunkAsync(SyntheticMemory.Chunk("c-persist", "The synthetic quarterly ledger reconciliation is due Friday."));
        }

        using var second = await workspace.NewMemoryFactory().CreateStoreAsync();

        var fact = await second.FindFactByIdAsync("f-persist");
        Assert.NotNull(fact);
        Assert.Equal("synthetic Bhubaneswar", fact!.Object);

        var chunks = await second.SearchChunksAsync("reconciliation", null, 10);
        Assert.Contains(chunks, c => c.Item.ChunkId == "c-persist");

        var keyed = await workspace.OpenKeyedAsync();
        using (keyed.Connection)
        {
            Assert.Equal("ok", Sqlite3McNative.Scalar(keyed.Connection, "PRAGMA integrity_check"));
            Assert.Equal("1", Sqlite3McNative.Scalar(keyed.Connection, "SELECT count(*) FROM memory_facts WHERE memory_id = 'f-persist'"));
        }
    }

    [Fact]
    public async Task RepeatedOpenCloseCycles_AreStable()
    {
        using var workspace = new PrototypeWorkspace("i09-cycles");

        for (var cycle = 0; cycle < 5; cycle++)
        {
            using var store = await workspace.NewMemoryFactory().CreateStoreAsync();
            await store.StoreFactAsync(SyntheticMemory.Fact($"f-cycle-{cycle}", "owner", "cycle", cycle.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            Assert.Equal(cycle + 1, (await store.ListFactsAsync(null, 0, 100)).TotalCount);
        }
    }
}

/// <summary>I-10: a wrong key is refused and reveals nothing about the real rows.</summary>
public sealed class I10_IncorrectKeyRejection : PrototypeTestBase
{
    [Fact]
    public async Task WrongKey_IsRefusedWithSqliteNotADatabase_AndReadsNoRows()
    {
        using var workspace = new PrototypeWorkspace("i10-wrong");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-guarded", "owner", "has", Synthetic.MemoryToken));
        }

        var refusal = await Assert.ThrowsAsync<KeyedOpenRefusedException>(
            () => workspace.OpenKeyedAsyncWith(WorkspaceKey.New(), createNew: false));
        Assert.Equal(SqliteKeyGuard.SqliteNotADatabase, refusal.SqliteCode);

        // The file itself must not have become plaintext afterwards.
        Assert.False(FileScan.HasPlaintextSqliteHeader(workspace.MemoryDatabasePath));
        Assert.Empty(FileScan.FindTokenInDatabaseFiles(workspace.MemoryDatabasePath, Synthetic.MemoryToken));
    }

    [Fact]
    public async Task CorrectKeyStillWorks_AfterAWrongKeyAttempt()
    {
        using var workspace = new PrototypeWorkspace("i10-recovery");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-recover", "owner", "keeps", "synthetic data"));
        }

        await Assert.ThrowsAsync<KeyedOpenRefusedException>(
            () => workspace.OpenKeyedAsyncWith(WorkspaceKey.New(), createNew: false));

        using var reopened = await workspace.NewMemoryFactory().CreateStoreAsync();
        var fact = await reopened.FindFactByIdAsync("f-recover");
        Assert.NotNull(fact);

        var keyed = await workspace.OpenKeyedAsync();
        using (keyed.Connection)
        {
            Assert.Equal("ok", Sqlite3McNative.Scalar(keyed.Connection, "PRAGMA integrity_check"));
        }
    }
}

/// <summary>I-11: provider pooling must not let a keyed connection serve a wrong key.</summary>
public sealed class I11_ConnectionPooling : PrototypeTestBase
{
    [Fact]
    public async Task GuardNeverPools()
    {
        using var workspace = new PrototypeWorkspace("i11-pool-off");
        var created = await workspace.OpenKeyedAsync(createNew: true);
        using (created.Connection)
        {
            var builder = new SqliteConnectionStringBuilder(created.ConnectionString);
            Assert.False(builder.Pooling);
        }
    }

    [Fact]
    public async Task PooledWrongKeyConnection_IsRefused_AndReturnsNoRows()
    {
        using var workspace = new PrototypeWorkspace("i11-pooled");
        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-pool", "owner", "hides", Synthetic.MemoryToken));
        }

        // Control: the correct key works through the same pooled shape.
        using (var good = SqliteKeyGuard.OpenPooledKeyAfterOpen(workspace.MemoryDatabasePath, workspace.Key))
        {
            Assert.Equal("1", Sqlite3McNative.Scalar(good, "SELECT count(*) FROM memory_facts"));
        }

        // The strict criterion: same connection string, different key later. This is the S0.2 W-10 shape.
        // Either the open/verify fails, or - if it somehow succeeded - it must not hand back protected rows.
        try
        {
            using var bad = SqliteKeyGuard.OpenPooledKeyAfterOpen(workspace.MemoryDatabasePath, WorkspaceKey.New());
            var rows = Sqlite3McNative.Scalar(bad, "SELECT count(*) FROM memory_facts");
            Assert.Fail("a wrong-key pooled connection returned rows: " + rows);
        }
        catch (SqliteException refusal)
        {
            Assert.Equal(SqliteKeyGuard.SqliteNotADatabase, refusal.SqliteErrorCode);
        }
    }

    [Fact]
    public async Task MultipleStoresOnTheSameEncryptedFile_DoNotCrossContaminate()
    {
        using var workspace = new PrototypeWorkspace("i11-two-stores");
        var factory = workspace.NewMemoryFactory();

        using var a = await factory.CreateStoreAsync();
        using var b = await factory.CreateStoreAsync();

        await a.StoreFactAsync(SyntheticMemory.Fact("f-a", "owner", "from", "store a"));
        await b.StoreFactAsync(SyntheticMemory.Fact("f-b", "owner", "from", "store b"));

        Assert.NotNull(await a.FindFactByIdAsync("f-b"));
        Assert.NotNull(await b.FindFactByIdAsync("f-a"));
    }
}

/// <summary>I-12: concurrent operations on the encrypted store.</summary>
public sealed class I12_Concurrency : PrototypeTestBase
{
    [Fact]
    public async Task ParallelWritersAndReaders_AllSucceed_AndIntegrityHolds()
    {
        using var workspace = new PrototypeWorkspace("i12-concurrency");

        const int Writers = 4;
        const int PerWriter = 10;

        var stores = new List<EncryptedSqliteMemoryStore>();
        try
        {
            for (var i = 0; i < Writers; i++)
            {
                stores.Add(await workspace.NewMemoryFactory().CreateStoreAsync());
            }

            // Each local is captured explicitly: the analyzer rejects a captured foreach/Select variable.
            var writes = new List<Task>();
            for (var writerIndex = 0; writerIndex < stores.Count; writerIndex++)
            {
                var writerStore = stores[writerIndex];
                var index = writerIndex;
                writes.Add(Task.Run(async () =>
                {
                    for (var item = 0; item < PerWriter; item++)
                    {
                        await writerStore.StoreChunkAsync(SyntheticMemory.Chunk(
                            $"c-{index}-{item}",
                            $"Synthetic concurrent row {index}/{item} containing {Synthetic.MemoryToken}."));
                    }
                }));
            }

            var reads = new List<Task>();
            foreach (var readerStore in stores)
            {
                reads.Add(Task.Run(async () =>
                {
                    for (var attempt = 0; attempt < 10; attempt++)
                    {
                        _ = await readerStore.SearchChunksAsync("synthetic", null, 5);
                    }
                }));
            }

            await Task.WhenAll(writes.Concat(reads));

            var total = await stores[0].ListChunksAsync(null, 0, 1000);
            Assert.Equal(Writers * PerWriter, total.TotalCount);
        }
        finally
        {
            foreach (var store in stores)
            {
                store.Dispose();
            }
        }

        var keyed = await workspace.OpenKeyedAsync();
        using (keyed.Connection)
        {
            Assert.Equal("ok", Sqlite3McNative.Scalar(keyed.Connection, "PRAGMA integrity_check"));
        }

        Assert.Empty(FileScan.FindTokenInDatabaseFiles(workspace.MemoryDatabasePath, Synthetic.MemoryToken));
    }
}
