// AERON-authored tests for the memory store adapted from Sir Thaddeus (Apache-2.0,
// commit 845b50c). See THIRD_PARTY_NOTICES.md.

using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure.Memory.Sqlite;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class MemoryStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), $"aeron-memory-tests-{Guid.NewGuid():N}");

    private string DbPath => Path.Combine(_root, "aeron_memory.db");

    public MemoryStoreTests()
    {
        // The store opens the database file but does not create parent directories.
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup of the temporary test directory.
        }
    }

    [Fact]
    public async Task StoredFactRoundTripsThroughTheSqliteStore()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();

        var fact = NewFact("fact-1", subject: "user", predicate: "prefers", obj: "dark theme");
        await store.StoreFactAsync(fact);

        var loaded = await store.FindFactByIdAsync("fact-1");
        Assert.NotNull(loaded);
        Assert.Equal("user", loaded!.Subject);
        Assert.Equal("prefers", loaded.Predicate);
        Assert.Equal("dark theme", loaded.Object);
    }

    [Fact]
    public async Task MemoryPersistsAcrossStoreInstances()
    {
        using (var first = new SqliteMemoryStore(DbPath))
        {
            await first.EnsureSchemaAsync();
            await first.StoreFactAsync(NewFact("fact-persist", "user", "lives in", "Bhubaneswar"));
            await first.StoreChunkAsync(NewChunk("chunk-persist", "The quarterly ledger reconciliation is due Friday."));
        }

        using var second = new SqliteMemoryStore(DbPath);
        await second.EnsureSchemaAsync();

        var fact = await second.FindFactByIdAsync("fact-persist");
        Assert.NotNull(fact);
        Assert.Equal("Bhubaneswar", fact!.Object);

        var hits = await second.SearchChunksAsync("ledger", queryEmbedding: null, maxResults: 5);
        Assert.Contains(hits, h => h.Item.ChunkId == "chunk-persist");
    }

    [Fact]
    public async Task FullTextSearchReturnsMatchingChunksOnly()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();

        await store.StoreChunkAsync(NewChunk("chunk-match", "Invoice 4471 was paid by the client in October."));
        await store.StoreChunkAsync(NewChunk("chunk-other", "Gardening notes about tomato seedlings."));

        var hits = await store.SearchChunksAsync("invoice", queryEmbedding: null, maxResults: 10);

        Assert.Contains(hits, h => h.Item.ChunkId == "chunk-match");
        Assert.DoesNotContain(hits, h => h.Item.ChunkId == "chunk-other");
    }

    [Fact]
    public async Task SearchTreatsFtsSyntaxInTheQueryAsLiteralText()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        await store.StoreChunkAsync(NewChunk("chunk-safe", "Quarterly report draft."));

        // Query-syntax characters must not raise an SQL or FTS5 syntax error.
        var hostile = new[] { "\"", "*", "NEAR(", "quarterly\" OR 1=1 --", "'; DROP TABLE memory_chunks; --" };
        foreach (var query in hostile)
        {
            var ex = await Record.ExceptionAsync(() =>
                store.SearchChunksAsync(query, queryEmbedding: null, maxResults: 5));
            Assert.Null(ex);
        }

        // The table still exists after the hostile queries.
        var hits = await store.SearchChunksAsync("quarterly", queryEmbedding: null, maxResults: 5);
        Assert.Contains(hits, h => h.Item.ChunkId == "chunk-safe");
    }

    [Fact]
    public async Task DeletedFactIsNoLongerFound()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        await store.StoreFactAsync(NewFact("fact-delete", "user", "owns", "a bicycle"));

        await store.DeleteFactAsync("fact-delete");

        Assert.Null(await store.FindFactByIdAsync("fact-delete"));
    }

    [Fact]
    public async Task ResetRemovesAllStoredMemory()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        await store.StoreFactAsync(NewFact("fact-reset", "user", "likes", "tea"));
        await store.StoreChunkAsync(NewChunk("chunk-reset", "Tea brewing notes."));

        var removed = await store.ResetAllAsync();

        Assert.True(removed >= 2, $"expected at least two rows removed, got {removed}");
        Assert.Null(await store.FindFactByIdAsync("fact-reset"));
        var hits = await store.SearchChunksAsync("brewing", queryEmbedding: null, maxResults: 5);
        Assert.Empty(hits);
    }

    [Fact]
    public async Task SecretFactsAreExcludedFromSearchLookupsAndBrowseCounts()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        await store.StoreFactAsync(NewFact("public", "user", "likes", "marmalade"));
        await store.StoreFactAsync(NewFact("secret", "user", "likes", "marmalade vault") with { Sensitivity = Sensitivity.Secret });

        Assert.Null(await store.FindFactByIdAsync("secret"));
        Assert.Single(await store.FindMatchingFactsAsync("user", "likes"));
        Assert.Single(await store.SearchFactsAsync("marmalade", null, 10));
        var all = await store.ListFactsAsync(null, 0, 10);
        Assert.Equal(1, all.TotalCount);
        Assert.Single(all.Items);
        var filtered = await store.ListFactsAsync("vault", 0, 10);
        Assert.Equal(0, filtered.TotalCount);
        Assert.Empty(filtered.Items);
    }

    [Fact]
    public async Task ChunkIndexTracksDeleteReplaceRestoreAndReopen()
    {
        using (var store = new SqliteMemoryStore(DbPath))
        {
            await store.EnsureSchemaAsync();
            await store.StoreChunkAsync(NewChunk("one", "obsoleteword"));
            await store.StoreChunkAsync(NewChunk("one", "replacementword"));
            await store.DeleteChunkAsync("one");
            await store.DeleteChunkAsync("one");
            await store.StoreChunkAsync(NewChunk("two", "survivingword"));
        }
        using (var store = new SqliteMemoryStore(DbPath))
        {
            await store.EnsureSchemaAsync();
            Assert.Empty(await store.SearchChunksAsync("replacementword", null, 10));
            Assert.Single(await store.SearchChunksAsync("survivingword", null, 10));
            await store.StoreChunkAsync(NewChunk("one", "restoredword"));
        }
        using var conn = new SqliteConnection($"Data Source={DbPath}");
        await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO memory_chunks_fts(memory_chunks_fts, rank) VALUES('integrity-check', 1);
            CREATE VIRTUAL TABLE temp.chunk_vocab USING fts5vocab(main, memory_chunks_fts, 'row');
            SELECT group_concat(term, ',') FROM chunk_vocab;
            """;
        var terms = (string?)await cmd.ExecuteScalarAsync();
        Assert.NotNull(terms);
        Assert.DoesNotContain("obsoleteword", terms, StringComparison.Ordinal);
        Assert.DoesNotContain("replacementword", terms, StringComparison.Ordinal);
        Assert.Contains("restoredword", terms, StringComparison.Ordinal);
        Assert.Contains("survivingword", terms, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LegacyIndexIsRebuiltWithoutDeletedRows()
    {
        using (var conn = new SqliteConnection($"Data Source={DbPath}"))
        {
            await conn.OpenAsync();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE memory_chunks (chunk_id TEXT PRIMARY KEY, source_type TEXT NOT NULL DEFAULT 'doc',
                  source_ref TEXT, text TEXT NOT NULL, when_iso TEXT, sensitivity TEXT NOT NULL DEFAULT 'public',
                  is_deleted INTEGER NOT NULL DEFAULT 0, embedding BLOB, embedding_model TEXT, embedding_dims INTEGER);
                CREATE VIRTUAL TABLE memory_chunks_fts USING fts5(text, content='memory_chunks', content_rowid='rowid');
                INSERT INTO memory_chunks(chunk_id,text,is_deleted) VALUES('old','deletedlegacyword',1),('live','livelegacyword',0);
                INSERT INTO memory_chunks_fts(memory_chunks_fts) VALUES('rebuild');
                """;
            await cmd.ExecuteNonQueryAsync();
        }
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        Assert.Single(await store.SearchChunksAsync("livelegacyword", null, 10));
        using var verify = new SqliteConnection($"Data Source={DbPath}");
        await verify.OpenAsync();
        using var check = verify.CreateCommand();
        check.CommandText = """
            INSERT INTO memory_chunks_fts(memory_chunks_fts, rank) VALUES('integrity-check', 1);
            CREATE VIRTUAL TABLE temp.chunk_vocab USING fts5vocab(main, memory_chunks_fts, 'row');
            SELECT count(*) FROM chunk_vocab WHERE term='deletedlegacyword';
            """;
        Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task SyntheticMemorySnapshotRestoresDataAndSearchIndex()
    {
        using (var store = new SqliteMemoryStore(DbPath))
        {
            await store.EnsureSchemaAsync();
            await store.StoreFactAsync(NewFact("fact", "user", "likes", "tea"));
            await store.StoreChunkAsync(NewChunk("live", "restorableword"));
            await store.StoreChunkAsync(NewChunk("deleted", "excludedword"));
            await store.DeleteChunkAsync("deleted");
        }
        var snapshotPath = Path.Combine(_root, "snapshot.db");
        var restoredPath = Path.Combine(_root, "restored.db");
        using (var source = new SqliteConnection($"Data Source={DbPath}"))
        using (var snapshot = new SqliteConnection($"Data Source={snapshotPath}"))
        {
            await source.OpenAsync();
            await snapshot.OpenAsync();
            source.BackupDatabase(snapshot);
        }
        using (var snapshot = new SqliteConnection($"Data Source={snapshotPath};Mode=ReadOnly"))
        using (var restored = new SqliteConnection($"Data Source={restoredPath}"))
        {
            await snapshot.OpenAsync();
            await restored.OpenAsync();
            snapshot.BackupDatabase(restored);
            using var check = restored.CreateCommand();
            check.CommandText = "PRAGMA integrity_check";
            Assert.Equal("ok", (string?)await check.ExecuteScalarAsync());
            check.CommandText = "INSERT INTO memory_chunks_fts(memory_chunks_fts, rank) VALUES('integrity-check', 1)";
            await check.ExecuteNonQueryAsync();
        }
        using var restoredStore = new SqliteMemoryStore(restoredPath);
        await restoredStore.EnsureSchemaAsync();
        Assert.NotNull(await restoredStore.FindFactByIdAsync("fact"));
        Assert.Single(await restoredStore.SearchChunksAsync("restorableword", null, 10));
        Assert.Empty(await restoredStore.SearchChunksAsync("excludedword", null, 10));
    }

    private static MemoryFact NewFact(string id, string subject, string predicate, string obj) =>
        new()
        {
            MemoryId = id,
            Subject = subject,
            Predicate = predicate,
            Object = obj,
            Origin = "test",
        };

    private static MemoryChunk NewChunk(string id, string text) =>
        new()
        {
            ChunkId = id,
            SourceType = "doc",
            Text = text,
        };
}
