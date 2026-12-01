// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// I-01 store compatibility, I-02 IMemoryStore conformance.

using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Prototypes.D210.Tests;

/// <summary>I-01: the real Phase 1 schema and store run unchanged on SQLite3MC.</summary>
public sealed class I01_StoreCompatibility : PrototypeTestBase
{
    private static readonly string[] ExpectedSchemaObjects =
    [
        "memory_facts", "memory_events", "memory_chunks", "memory_chunks_fts",
        "profile_cards", "memory_nuggets", "memory_documents",
        "memory_chunks_ai", "memory_chunks_ad", "memory_chunks_au",
        "idx_memory_facts_dedupe", "idx_memory_events_dedupe", "idx_memory_nuggets_dedupe",
        "idx_memory_documents_ingested",
    ];

    [Fact]
    public async Task RealPhase1Schema_IsCreatedOnSqlite3Mc()
    {
        using var workspace = new PrototypeWorkspace("i01-schema");
        var factory = workspace.NewMemoryFactory();

        using var store = await factory.CreateStoreAsync();

        var keyed = await workspace.OpenKeyedAsync();
        using (keyed.Connection)
        {
            using var command = keyed.Connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master WHERE name NOT LIKE 'sqlite_%' ORDER BY name;";
            var present = new List<string>();
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                present.Add(reader.GetString(0));
            }

            foreach (var expected in ExpectedSchemaObjects)
            {
                Assert.Contains(expected, present);
            }

            Assert.Equal("ok", Sqlite3McNative.Scalar(keyed.Connection, "PRAGMA integrity_check"));
            Assert.NotEqual(string.Empty, Sqlite3McNative.Scalar(keyed.Connection, "PRAGMA cipher"));
        }
    }

    [Fact]
    public async Task SchemaInitializer_IsIdempotent_AcrossTwoStoresOnOneEncryptedFile()
    {
        using var workspace = new PrototypeWorkspace("i01-idempotent");
        var factory = workspace.NewMemoryFactory();

        using (var first = await factory.CreateStoreAsync())
        {
            await first.StoreFactAsync(SyntheticMemory.Fact("f-1", "owner", "prefers", "synthetic tea"));
        }

        using var second = await factory.CreateStoreAsync();
        var facts = await second.ListFactsAsync(null, 0, 10);
        Assert.Equal(1, facts.TotalCount);

        var fact = await second.FindFactByIdAsync("f-1");
        Assert.NotNull(fact);
        Assert.Equal("synthetic tea", fact!.Object);
    }

    [Fact]
    public async Task GuardedOpen_PutsKeyFirst_AndNeverCarriesTheKeyInTheConnectionString()
    {
        using var workspace = new PrototypeWorkspace("i01-order");

        var created = await workspace.OpenKeyedAsync(createNew: true);
        using (created.Connection)
        {
            Assert.Equal("PRAGMA key = <redacted>", created.Statements[0]);
            Assert.Contains("Pooling=False", created.ConnectionString, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Mode=ReadWrite", created.ConnectionString, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ReadWriteCreate", created.ConnectionString, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(workspace.Key, created.ConnectionString, StringComparison.Ordinal);
            Assert.DoesNotContain("Password", created.ConnectionString, StringComparison.OrdinalIgnoreCase);
        }

        var reopened = await workspace.OpenKeyedAsync();
        await reopened.Connection.DisposeAsync();
    }

    [Fact]
    public async Task StoreConnectionStrings_AreKeyFree_AndNonPooled()
    {
        using var workspace = new PrototypeWorkspace("i01-cs");
        var factory = workspace.NewMemoryFactory();

        using var store = await factory.CreateStoreAsync();
        await store.StoreFactAsync(SyntheticMemory.Fact("f-cs", "owner", "uses", "synthetic"));

        Assert.Single(factory.ObservedConnectionStrings);
        var connectionString = factory.ObservedConnectionStrings[0];
        Assert.Contains("Pooling=False", connectionString, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(workspace.Key, connectionString, StringComparison.Ordinal);
        Assert.DoesNotContain("Password", connectionString, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>I-02: IMemoryStore conformance, exercised through the interface only.</summary>
public sealed class I02_MemoryStoreConformance : PrototypeTestBase
{
    [Fact]
    public async Task Facts_RoundTrip_SearchAndMatch()
    {
        using var workspace = new PrototypeWorkspace("i02-facts");
        using var store = await workspace.NewMemoryFactory().CreateStoreAsync();
        IMemoryStore memory = store;

        await memory.StoreFactAsync(SyntheticMemory.Fact("fact-a", "owner", "likes", "synthetic marmalade"));

        var loaded = await memory.FindFactByIdAsync("fact-a");
        Assert.NotNull(loaded);
        Assert.Equal("owner", loaded!.Subject);
        Assert.Equal("synthetic marmalade", loaded.Object);

        var matches = await memory.FindMatchingFactsAsync("owner", "likes");
        Assert.Contains(matches, f => f.MemoryId == "fact-a");

        var search = await memory.SearchFactsAsync("marmalade", null, 10);
        Assert.Contains(search, c => c.Item.MemoryId == "fact-a");
        Assert.All(search, c => Assert.InRange(c.LexicalScore, 0.0, 1.0));
    }

    [Fact]
    public async Task Events_RoundTrip_ThroughTheInterface()
    {
        using var workspace = new PrototypeWorkspace("i02-events");
        using var store = await workspace.NewMemoryFactory().CreateStoreAsync();
        IMemoryStore memory = store;

        await memory.StoreEventAsync(SyntheticMemory.Event("event-a", "Synthetic review", "Reviewed synthetic ledger numbers."));

        var events = await memory.SearchEventsAsync("synthetic", null, 10);
        Assert.Contains(events, e => e.Item.EventId == "event-a");

        var listed = await memory.ListEventsAsync(null, 0, 10);
        Assert.Equal(1, listed.TotalCount);
    }

    [Fact]
    public async Task SoftDelete_HidesRows_AndRemovesTheFtsEntry()
    {
        using var workspace = new PrototypeWorkspace("i02-delete");
        using var store = await workspace.NewMemoryFactory().CreateStoreAsync();
        IMemoryStore memory = store;

        await memory.StoreChunkAsync(SyntheticMemory.Chunk("chunk-a", "The synthetic kumquat reconciliation runs on Fridays."));
        Assert.Single(await memory.SearchChunksAsync("kumquat", null, 10));

        await memory.DeleteChunkAsync("chunk-a");

        Assert.Empty(await memory.SearchChunksAsync("kumquat", null, 10));
        Assert.Equal(0, (await memory.ListChunksAsync(null, 0, 10)).TotalCount);

        var keyed = await workspace.OpenKeyedAsync();
        using (keyed.Connection)
        {
            // The row survives as a tombstone; the trigger removed only the index entry.
            Assert.Equal("1", Sqlite3McNative.Scalar(keyed.Connection, "SELECT is_deleted FROM memory_chunks WHERE chunk_id = 'chunk-a'"));
            Assert.Equal("0", Sqlite3McNative.Scalar(keyed.Connection, "SELECT count(*) FROM memory_chunks_fts WHERE memory_chunks_fts MATCH 'kumquat'"));
        }
    }

    [Fact]
    public async Task BrowseOperations_ReportCountsAndPaging()
    {
        using var workspace = new PrototypeWorkspace("i02-browse");
        using var store = await workspace.NewMemoryFactory().CreateStoreAsync();
        IMemoryStore memory = store;

        for (var i = 0; i < 5; i++)
        {
            await memory.StoreFactAsync(SyntheticMemory.Fact($"fact-{i}", "owner", "knows", $"synthetic fact {i}"));
        }

        var page = await memory.ListFactsAsync(null, 0, 2);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(5, page.TotalCount);

        var filtered = await memory.ListFactsAsync("synthetic fact 3", 0, 10);
        Assert.Equal(1, filtered.TotalCount);
    }

    [Fact]
    public async Task ProfilesAndNuggets_RoundTrip()
    {
        using var workspace = new PrototypeWorkspace("i02-profiles");
        using var store = await workspace.NewMemoryFactory().CreateStoreAsync();
        IMemoryStore memory = store;

        await memory.StoreProfileAsync(SyntheticMemory.Profile("profile-user", "Synthetic Owner"));
        await memory.StoreProfileAsync(SyntheticMemory.Profile("profile-friend", "Synthetic Friend", kind: "person"));

        var user = await memory.GetUserProfileAsync();
        Assert.NotNull(user);
        Assert.Equal("Synthetic Owner", user!.DisplayName);

        var people = await memory.SearchPersonProfilesAsync("friend", 5);
        Assert.Contains(people, p => p.ProfileId == "profile-friend");

        await memory.StoreNuggetAsync(SyntheticMemory.Nugget("nugget-a", "Synthetic pinned preference", pinLevel: 2));
        Assert.NotNull(await memory.FindNuggetByIdAsync("nugget-a"));

        var pinned = await memory.ListPinnedNuggetsAsync(5);
        Assert.Contains(pinned, n => n.NuggetId == "nugget-a");

        await memory.TouchNuggetAsync("nugget-a");
        Assert.NotNull(await memory.SetNuggetPinLevelAsync("nugget-a", 1));
    }
}
