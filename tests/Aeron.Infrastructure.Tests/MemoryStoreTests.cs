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

    [Fact]
    public async Task LegacySecretCaseVariantsAreNeverReturnedByFactApis()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        await store.StoreFactAsync(NewFact("public", "person", "likes", "common public"));
        await store.StoreFactAsync(NewFact("personal", "person", "likes", "common personal") with { Sensitivity = Sensitivity.Personal });
        await store.StoreFactAsync(NewFact("deleted", "person", "likes", "common deleted"));
        await store.DeleteFactAsync("deleted");
        var variants = new[] { "secret", "Secret", "SECRET", "sEcReT" };
        using (var db = new SqliteConnection($"Data Source={DbPath}"))
        {
            await db.OpenAsync();
            foreach (var variant in variants)
            {
                var id = "private-" + variant;
                await store.StoreFactAsync(NewFact(id, "person", "likes", "common hidden"));
                using var update = db.CreateCommand();
                update.CommandText = "UPDATE memory_facts SET sensitivity=@s WHERE memory_id=@id";
                update.Parameters.AddWithValue("@s", variant);
                update.Parameters.AddWithValue("@id", id);
                await update.ExecuteNonQueryAsync();
                Assert.Equal(Sensitivity.Secret, MemoryParsing.ParseSensitivity(variant));
                Assert.Null(await store.FindFactByIdAsync(id));
            }
        }
        Assert.Equal("public", (await store.FindFactByIdAsync("public"))!.MemoryId);
        Assert.Equal(Sensitivity.Personal, (await store.FindFactByIdAsync("personal"))!.Sensitivity);
        Assert.Null(await store.FindFactByIdAsync("missing"));
        Assert.Null(await store.FindFactByIdAsync("deleted"));
        Assert.Equal(new[] { "personal", "public" }, (await store.FindMatchingFactsAsync("PERSON", "LIKES")).Select(x => x.MemoryId).Order().ToArray());
        Assert.Empty(await store.FindMatchingFactsAsync("missing", "likes"));
        Assert.Equal(new[] { "personal", "public" }, (await store.SearchFactsAsync("common", null, 20)).Select(x => x.Item.MemoryId).Order().ToArray());
        Assert.Empty(await store.SearchFactsAsync("hidden", null, 20));
        Assert.Empty(await store.SearchFactsAsync("notpresent", null, 20));
        var listed = await store.ListFactsAsync("common", 0, 20);
        Assert.Equal(2, listed.TotalCount);
        Assert.Equal(new[] { "personal", "public" }, listed.Items.Select(x => x.MemoryId).Order().ToArray());
    }

    [Fact]
    public async Task LegacySecretEventAndChunkBrowseAndSearchAreFiltered()
    {
        using var store = new SqliteMemoryStore(DbPath);
        await store.EnsureSchemaAsync();
        await store.StoreEventAsync(new MemoryEvent { EventId = "visible", Type = "note", Title = "shared marker" });
        await store.StoreEventAsync(new MemoryEvent { EventId = "hidden", Type = "note", Title = "shared marker" });
        await store.StoreChunkAsync(NewChunk("visible", "shared marker"));
        await store.StoreChunkAsync(NewChunk("hidden", "shared marker"));
        using (var db = new SqliteConnection($"Data Source={DbPath}"))
        {
            await db.OpenAsync();
            using var update = db.CreateCommand();
            update.CommandText = "UPDATE memory_events SET sensitivity='Secret' WHERE event_id='hidden'; UPDATE memory_chunks SET sensitivity='SECRET' WHERE chunk_id='hidden';";
            await update.ExecuteNonQueryAsync();
        }
        Assert.Equal("visible", Assert.Single(await store.SearchEventsAsync("shared", null, 10)).Item.EventId);
        Assert.Equal("visible", Assert.Single(await store.SearchChunksAsync("shared", null, 10)).Item.ChunkId);
        var events = await store.ListEventsAsync("shared", 0, 10);
        Assert.Equal(1, events.TotalCount);
        Assert.Equal("visible", Assert.Single(events.Items).EventId);
        var chunks = await store.ListChunksAsync("shared", 0, 10);
        Assert.Equal(1, chunks.TotalCount);
        Assert.Equal("visible", Assert.Single(chunks.Items).ChunkId);
    }

    [Fact]
    public async Task DeletedChunkUpdatesStayOutOfIndexAndResetLeavesItConsistent()
    {
        using (var store = new SqliteMemoryStore(DbPath))
        {
            await store.EnsureSchemaAsync();
            await store.StoreChunkAsync(NewChunk("deleted", "oldindexterm"));
            await store.StoreChunkAsync(NewChunk("active", "activeindexterm"));
            Assert.Equal("deleted", Assert.Single(await store.SearchChunksAsync("oldindexterm", null, 10)).Item.ChunkId);
            await store.DeleteChunkAsync("deleted");
            using var db = new SqliteConnection($"Data Source={DbPath}");
            await db.OpenAsync();
            using var update = db.CreateCommand();
            update.CommandText = "UPDATE memory_chunks SET text='updateddeletedterm' WHERE chunk_id='deleted'";
            await update.ExecuteNonQueryAsync();
        }
        using (var store = new SqliteMemoryStore(DbPath))
        {
            await store.EnsureSchemaAsync();
            Assert.Empty(await store.SearchChunksAsync("oldindexterm", null, 10));
            Assert.Empty(await store.SearchChunksAsync("updateddeletedterm", null, 10));
            Assert.Equal("active", Assert.Single(await store.SearchChunksAsync("activeindexterm", null, 10)).Item.ChunkId);
            using (var db = new SqliteConnection($"Data Source={DbPath}"))
            {
                await db.OpenAsync();
                using var check = db.CreateCommand();
                check.CommandText = """
                    INSERT INTO memory_chunks_fts(memory_chunks_fts,rank) VALUES('integrity-check',1);
                    CREATE VIRTUAL TABLE temp.vocab USING fts5vocab(main,memory_chunks_fts,'row');
                    SELECT count(*) FROM vocab WHERE term IN ('oldindexterm','updateddeletedterm');
                    """;
                Assert.Equal(0L, (long)(await check.ExecuteScalarAsync())!);
            }
            await store.ResetAllAsync();
        }
        using var verify = new SqliteConnection($"Data Source={DbPath}");
        await verify.OpenAsync();
        using var verifyCmd = verify.CreateCommand();
        verifyCmd.CommandText = """
            INSERT INTO memory_chunks_fts(memory_chunks_fts,rank) VALUES('integrity-check',1);
            CREATE VIRTUAL TABLE temp.vocab USING fts5vocab(main,memory_chunks_fts,'row');
            SELECT count(*) FROM vocab;
            """;
        Assert.Equal(0L, (long)(await verifyCmd.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task FailedLegacyIndexMigrationRollsBackAndCanBeRetried()
    {
        using (var db = new SqliteConnection($"Data Source={DbPath}"))
        {
            await db.OpenAsync();
            using var setup = db.CreateCommand();
            setup.CommandText = """
                CREATE TABLE memory_chunks (chunk_id TEXT PRIMARY KEY, source_type TEXT NOT NULL DEFAULT 'doc',
                  source_ref TEXT, text TEXT NOT NULL, when_iso TEXT, sensitivity TEXT NOT NULL DEFAULT 'public',
                  is_deleted INTEGER NOT NULL DEFAULT 0, embedding BLOB, embedding_model TEXT, embedding_dims INTEGER);
                CREATE VIRTUAL TABLE memory_chunks_fts USING fts5(text,content='memory_chunks',content_rowid='rowid');
                CREATE TRIGGER memory_chunks_ai AFTER INSERT ON memory_chunks BEGIN
                  INSERT INTO memory_chunks_fts(rowid,text) VALUES(new.rowid,new.text); END;
                INSERT INTO memory_chunks(chunk_id,text) VALUES('one','rollbackterm');
                CREATE TABLE memory_chunks_fts_content (bad_column TEXT);
                """;
            await setup.ExecuteNonQueryAsync();
        }
        using (var store = new SqliteMemoryStore(DbPath))
            await Assert.ThrowsAsync<SqliteException>(() => store.EnsureSchemaAsync());
        using (var db = new SqliteConnection($"Data Source={DbPath}"))
        {
            await db.OpenAsync();
            using var check = db.CreateCommand();
            check.CommandText = "SELECT count(*) FROM memory_chunks_fts WHERE memory_chunks_fts MATCH 'rollbackterm'";
            Assert.Equal(1L, (long)(await check.ExecuteScalarAsync())!);
            check.CommandText = "SELECT count(*) FROM sqlite_master WHERE type='trigger' AND name='memory_chunks_ai'";
            Assert.Equal(1L, (long)(await check.ExecuteScalarAsync())!);
            check.CommandText = "DROP TABLE memory_chunks_fts_content";
            await check.ExecuteNonQueryAsync();
        }
        using var retried = new SqliteMemoryStore(DbPath);
        await retried.EnsureSchemaAsync();
        Assert.Equal("one", Assert.Single(await retried.SearchChunksAsync("rollbackterm", null, 10)).Item.ChunkId);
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
