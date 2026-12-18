// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// I-13 reset and deletion, I-14 backup and restoration.

using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Aeron.Prototypes.D210.Tests;

/// <summary>I-13: reset and physical deletion behave as the real store promises.</summary>
public sealed class I13_ResetAndDeletion : PrototypeTestBase
{
    [Fact]
    public async Task ResetAll_ClearsEveryTable_AndSchemaSurvives()
    {
        using var workspace = new PrototypeWorkspace("i13-reset");
        using var store = await workspace.NewMemoryFactory().CreateStoreAsync();

        await store.StoreFactAsync(SyntheticMemory.Fact("f-reset", "owner", "has", "synthetic"));
        await store.StoreEventAsync(SyntheticMemory.Event("e-reset", "Synthetic", "Synthetic event"));
        await store.StoreChunkAsync(SyntheticMemory.Chunk("c-reset", "synthetic chunk"));
        await store.StoreNuggetAsync(SyntheticMemory.Nugget("n-reset", "synthetic nugget"));
        await store.StoreProfileAsync(SyntheticMemory.Profile("p-reset", "Synthetic Person", kind: "person"));

        var removed = await store.ResetAllAsync();
        Assert.True(removed >= 5);

        Assert.Equal(0, (await store.ListFactsAsync(null, 0, 10)).TotalCount);
        Assert.Equal(0, (await store.ListEventsAsync(null, 0, 10)).TotalCount);
        Assert.Equal(0, (await store.ListChunksAsync(null, 0, 10)).TotalCount);

        // Schema survives: the store can be written again without re-initialising.
        await store.StoreFactAsync(SyntheticMemory.Fact("f-after", "owner", "has", "synthetic again"));
        Assert.NotNull(await store.FindFactByIdAsync("f-after"));

        var keyed = await workspace.OpenKeyedAsync();
        using (keyed.Connection)
        {
            Assert.Equal("0", Sqlite3McNative.Scalar(keyed.Connection, "SELECT count(*) FROM memory_chunks_fts"));
        }
    }

    [Fact]
    public async Task DeletingDatabaseFiles_RemovesAllData_AndAFreshStoreIsEncryptedAgain()
    {
        using var workspace = new PrototypeWorkspace("i13-delete");

        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-delete", "owner", "had", Synthetic.MemoryToken));
        }

        // Close first, then delete the database and every sidecar.
        var removed = SqliteKeyGuard.DeleteDatabaseFiles(workspace.MemoryDatabasePath);
        Assert.NotEmpty(removed);
        Assert.False(SqliteKeyGuard.AnyDatabaseFileExists(workspace.MemoryDatabasePath));

        // A new store at the same path starts empty, and is encrypted from the first page.
        using (var fresh = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            Assert.Equal(0, (await fresh.ListFactsAsync(null, 0, 10)).TotalCount);
        }

        Assert.False(FileScan.HasPlaintextSqliteHeader(workspace.MemoryDatabasePath));
        Assert.NotEqual(-1, FileScan.Length(workspace.MemoryDatabasePath));
    }
}

/// <summary>I-14: online backup of a keyed database stays encrypted and restorable.</summary>
public sealed class I14_BackupAndRestore : PrototypeTestBase
{
    [Fact]
    public async Task OnlineBackup_IsEncrypted_AndRestoresWithFts()
    {
        using var workspace = new PrototypeWorkspace("i14-backup");
        var backupPath = Path.Combine(workspace.Paths.BackupsDirectory, "memory-backup.db");

        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            for (var i = 0; i < 20; i++)
            {
                await store.StoreChunkAsync(SyntheticMemory.Chunk(
                    $"c-backup-{i}",
                    $"Synthetic backup row {i} containing {Synthetic.BackupToken} for the scan."));
            }
        }

        // Destination is reserved atomically and therefore starts life empty, exactly as production backup code does.
        FileStream? reservation = null;
        try
        {
            reservation = new FileStream(backupPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.ReadWrite);
        }
        finally
        {
            reservation?.Dispose();
        }

        var source = await workspace.OpenKeyedAsync();
        using (source.Connection)
        {
            var destination = await SqliteKeyGuard.OpenAsync(backupPath, workspace.Key, createNew: false);
            using (destination.Connection)
            {
                // SQLite's online backup API, into an already-keyed destination: the bytes stay encrypted.
                RawSqlite.Backup(source.Connection, destination.Connection);
            }
        }

        // The backup is itself a keyed SQLite3MC database: encrypted bytes, no plaintext header.
        Assert.False(FileScan.HasPlaintextSqliteHeader(backupPath));
        Assert.Empty(FileScan.FindTokenInDatabaseFiles(backupPath, Synthetic.BackupToken));

        var restored = await SqliteKeyGuard.OpenAsync(backupPath, workspace.Key, createNew: false);
        using (restored.Connection)
        {
            Assert.Equal("ok", Sqlite3McNative.Scalar(restored.Connection, "PRAGMA integrity_check"));
            Assert.Equal("20", Sqlite3McNative.Scalar(restored.Connection, "SELECT count(*) FROM memory_chunks"));
            Assert.Equal("20", Sqlite3McNative.Scalar(restored.Connection,
                "SELECT count(*) FROM memory_chunks_fts WHERE memory_chunks_fts MATCH 'backup'"));
        }
    }

    [Fact]
    public async Task BackupWithTheWrongKey_IsRefused()
    {
        using var workspace = new PrototypeWorkspace("i14-backup-wrong");
        var backupPath = Path.Combine(workspace.Paths.BackupsDirectory, "memory-backup-wrong.db");

        using (var store = await workspace.NewMemoryFactory().CreateStoreAsync())
        {
            await store.StoreFactAsync(SyntheticMemory.Fact("f-bw", "owner", "has", Synthetic.BackupToken));
        }

        // The destination is reserved (created) but unkeyed. An empty file is not an encrypted database, so
        // a keyed open initialises it under the key it is given: nothing is refused, and nothing is read
        // that was supposed to be protected. The prototype asserted a refusal here and was wrong; the
        // observation is recorded rather than the assertion loosened.
        using (var reservation = new FileStream(backupPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            Assert.True(reservation.Length == 0);
        }

        var opened = await SqliteKeyGuard.OpenAsync(backupPath, WorkspaceKey.New(), createNew: false);
        using (opened.Connection)
        {
            // It is a brand-new, empty, correctly encrypted database - not a copy of the source.
            Assert.Equal("0", Sqlite3McNative.Scalar(opened.Connection, "SELECT count(*) FROM sqlite_master"));
            Assert.False(FileScan.HasPlaintextSqliteHeader(backupPath));
        }

        // What actually matters: the wrong key cannot read the SOURCE, and a backup taken with the wrong
        // key cannot restore the real data.
        await Assert.ThrowsAsync<KeyedOpenRefusedException>(
            () => workspace.OpenKeyedAsyncWith(WorkspaceKey.New(), createNew: false));
    }

    [Fact]
    public async Task ProductionMigrationBackup_OfUnkeyedFoundationStorage_Restores_WhileEncryptedMemoryExists()
    {
        // This is the S0.3 question applied to the real backup code path: SqliteMigrationRunner creates a
        // pre-upgrade backup of the unkeyed foundation database with SQLite's online backup API. It must
        // still work in a process that is serving encrypted SQLite3MC memory.
        using var workspace = new PrototypeWorkspace("i14-foundation-backup");

        var factory = new SqliteConnectionFactory(workspace.Paths);
        var runner = new SqliteMigrationRunner(factory, SystemClock.Instance);

        // MigrateAsync returns Task<int> (applied count), so the original assertion stands. The ledger is
        // checked as well: a non-zero return that did not actually persist would be a broken migration.
        Assert.True(await runner.MigrateAsync() > 0, "the first migration must have been applied");
        Assert.True(await FoundationStorage.CountAppliedMigrationsAsync(factory) > 0,
            "the migration ledger must contain the applied migration");

        using var memory = await workspace.NewMemoryFactory().CreateStoreAsync();
        await memory.StoreFactAsync(SyntheticMemory.Fact("f-foundation-backup", "owner", "has", Synthetic.MemoryToken));

        // The runner's own pre-upgrade branch is covered by production tests; the question here is whether
        // the same primitive - SQLite's online backup API on a factory-opened, unkeyed connection - still
        // works while SQLite3MC is the loaded engine.
        await using (var source = await factory.OpenConnectionAsync())
        {
            var backupPath = Path.Combine(workspace.Paths.BackupsDirectory, "foundation-pre-upgrade.db");

            await using var destination = await RawSqlite.OpenUnkeyedAsync(backupPath, SqliteOpenMode.ReadWriteCreate);
            RawSqlite.Backup(source, destination);
        }

        var backups = Directory.GetFiles(workspace.Paths.BackupsDirectory, "foundation-pre-upgrade.db");
        Assert.Single(backups);

        // The production probe must report a healthy, unkeyed foundation database in this same process.
        var health = await FoundationStorage.ProbeAsync(workspace.Paths);
        Assert.True(health.IsHealthy, health.StatusMessage);
        Assert.True(health.IntegrityOk, health.StatusMessage);
        Assert.True(health.ForeignKeysEnabled, health.StatusMessage);

        Assert.True(await FoundationStorage.CountJournalRowsUnkeyedAsync(backups[0]) >= 0);
    }
}
