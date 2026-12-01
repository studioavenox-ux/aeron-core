// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// X-01: THE CRITICAL TEST. Encrypted SQLite3MC memory and the existing unkeyed foundation storage must
// operate inside one application process, with one native SQLite library loaded.

using Aeron.Contracts;
using Aeron.Infrastructure.Memory.Sqlite;
using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure;
using Aeron.Security;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Aeron.Prototypes.D210.Tests;

/// <summary>
/// Runs both databases in one process, in both start orders, and asserts they do not compromise
/// each other. A separate-process result would not prove this, so this file exists on its own.
/// </summary>
public sealed class X01_SameProcess : PrototypeTestBase
{
    private const int OrderFoundationFirst = 0;
    private const int OrderMemoryFirst = 1;

    [Theory]
    [InlineData(OrderFoundationFirst, "foundation then memory")]
    [InlineData(OrderMemoryFirst, "memory then foundation")]
    public async Task BothDatabases_CoexistInOneProcess(int order, string description)
    {
        Assert.False(string.IsNullOrWhiteSpace(description));

        using var workspace = new PrototypeWorkspace($"x01-order-{order}");
        var memoryFactory = workspace.NewMemoryFactory();

        SqliteConnectionFactory? foundation = null;
        EncryptedSqliteMemoryStore? memory = null;

        try
        {
            if (order == OrderFoundationFirst)
            {
                foundation = await FoundationStorage.OpenAsync(workspace.Paths);
                memory = await memoryFactory.CreateStoreAsync();
            }
            else
            {
                memory = await memoryFactory.CreateStoreAsync();
                foundation = await FoundationStorage.OpenAsync(workspace.Paths);
            }

            // 1. One SQLite native library for the whole process, and it is SQLite3MC.
            var identity = Sqlite3McNative.Identity;
            if (OperatingSystem.IsWindows())
            {
                var modules = identity.LoadedSqliteModules;
                Assert.NotEmpty(modules);
                Assert.All(modules, m => Assert.Contains("e_sqlite3mc", Path.GetFileName(m), StringComparison.OrdinalIgnoreCase));
                Assert.Contains(identity.Sha256, modules.Select(m => Sqlite3McNative.Sha256File(m)));
            }

            // 2. Production logging is active at the same time, writing to the same protected root.
            using (var logger = new RedactingLogger(workspace.Paths, new RedactionFilter(), SystemClock.Instance))
            {
                logger.Log(AeronLogLevel.Information, "X01", "S0.3: foundation and encrypted memory share this process.");
                logger.Flush();
                Assert.True(File.Exists(workspace.Paths.ActiveLogFilePath));
            }

            // 3. Both databases are live and writable at the same time.
            await FoundationStorage.WriteJournalRowAsync(foundation, Synthetic.FoundationToken);
            await memory.StoreFactAsync(SyntheticMemory.Fact("f-x01", "owner", "owns", Synthetic.MemoryToken));

            Assert.Equal(1, await FoundationStorage.CountJournalRowsAsync(foundation));
            Assert.NotNull(await memory.FindFactByIdAsync("f-x01"));

            // 4. Foundation storage stays unkeyed-compatible: opening it with no PRAGMA key at all works.
            var unkeyedRows = await FoundationStorage.CountJournalRowsUnkeyedAsync(workspace.FoundationDatabasePath);
            Assert.Equal(1, unkeyedRows);
            Assert.False(FileScan.HasPlaintextSqliteHeader(workspace.MemoryDatabasePath));

            // 5. A wrong key against memory is refused while foundation storage is live, and does not
            //    disturb it.
            await Assert.ThrowsAsync<KeyedOpenRefusedException>(
                () => workspace.OpenKeyedAsyncWith(WorkspaceKey.New(), createNew: false));

            Assert.Equal(1, await FoundationStorage.CountJournalRowsAsync(foundation));
            Assert.Equal("ok", await FoundationStorage.IntegrityCheckAsync(foundation));

            // 6. Isolation: neither store's token appears in the other store's files.
            Assert.Empty(FileScan.FindTokenInDatabaseFiles(workspace.MemoryDatabasePath, Synthetic.FoundationToken));
            Assert.Empty(FileScan.FindTokenInDatabaseFiles(workspace.FoundationDatabasePath, Synthetic.MemoryToken));

            // 7. Closing memory does not disturb foundation storage, and vice versa.
            var memoryPath = workspace.MemoryDatabasePath;
            memory.Dispose();
            memory = null;

            Assert.Equal(1, await FoundationStorage.CountJournalRowsAsync(foundation));
            Assert.True(FileScan.Length(memoryPath) > 0);

            var foundationAgain = await FoundationStorage.OpenAsync(workspace.Paths);
            Assert.Equal(1, await FoundationStorage.CountJournalRowsAsync(foundationAgain));
            Assert.Equal("ok", await FoundationStorage.IntegrityCheckAsync(foundationAgain));

            // Both reopen with their own credentials: memory with its key, foundation with none.
            memory = await memoryFactory.CreateStoreAsync();
            Assert.NotNull(await memory.FindFactByIdAsync("f-x01"));
            Assert.Empty(FileScan.FindTokenInDatabaseFiles(memoryPath, Synthetic.MemoryToken));
        }
        finally
        {
            if (memory is not null)
            {
                memory.Dispose();
            }
        }
    }

    [Fact]
    public async Task FoundationStorage_IsStillReadableByAnIndependentlyOpenedPlainConnection()
    {
        using var workspace = new PrototypeWorkspace("x01-foundation-plain");

        using (var memory = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await memory.StoreFactAsync(SyntheticMemory.Fact("f-plain", "owner", "has", Synthetic.MemoryToken));
        }

        var foundation = await FoundationStorage.OpenAsync(workspace.Paths);
        await FoundationStorage.WriteJournalRowAsync(foundation, "synthetic foundation row");

        // A stock-style connection (no key) reads the foundation database while encrypted memory exists
        // in the same process and after the same native provider was loaded.
        Assert.Equal(1, await FoundationStorage.CountJournalRowsUnkeyedAsync(workspace.FoundationDatabasePath));

        // And the memory database remains unreadable without its key.
        using var plain = RawSqlite.OpenUnkeyed(workspace.MemoryDatabasePath);
        Assert.ThrowsAny<SqliteException>(() => Sqlite3McNative.Scalar(plain, "SELECT count(*) FROM memory_facts"));
    }

    [Fact]
    public async Task ConcurrentWrites_ToBothDatabases_SucceedTogether()
    {
        using var workspace = new PrototypeWorkspace("x01-concurrent");
        var foundation = await FoundationStorage.OpenAsync(workspace.Paths);
        using var memory = await workspace.NewMemoryFactory().CreateStoreAsync();

        var foundationWrites = Task.Run(async () =>
        {
            for (var i = 0; i < 20; i++)
            {
                await FoundationStorage.WriteJournalRowAsync(foundation, "synthetic concurrent " + i);
            }
        });

        var memoryWrites = Task.Run(async () =>
        {
            for (var i = 0; i < 20; i++)
            {
                await memory.StoreChunkAsync(SyntheticMemory.Chunk(
                    $"c-same-{i}", $"Synthetic concurrent memory row {i} with {Synthetic.MemoryToken}."));
            }
        });

        await Task.WhenAll(foundationWrites, memoryWrites);

        Assert.Equal(20, await FoundationStorage.CountJournalRowsAsync(foundation));
        Assert.Equal(20, (await memory.ListChunksAsync(null, 0, 100)).TotalCount);
        Assert.Equal("ok", await FoundationStorage.IntegrityCheckAsync(foundation));
        Assert.Empty(FileScan.FindTokenInDatabaseFiles(workspace.MemoryDatabasePath, Synthetic.MemoryToken));
    }
}
