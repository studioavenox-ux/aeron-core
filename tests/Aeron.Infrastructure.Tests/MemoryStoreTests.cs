// AERON-authored tests for the memory store adapted from Sir Thaddeus (Apache-2.0,
// commit 845b50c). See THIRD_PARTY_NOTICES.md.

using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure.Memory.Sqlite;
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
