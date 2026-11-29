// AERON-authored tests for document persistence and retrieval over the memory store.
// Uses an in-memory SQLite database. Synthetic data only; nothing is written to disk.

using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure.Memory.Documents;
using Aeron.Infrastructure.Memory.Sqlite;
using System.Text;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class DocumentStoreTests : IDisposable
{
    private static readonly DocumentIngestionLimits Limits = new(1024 * 1024, 1200, 500);
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);

    private readonly SqliteMemoryStore _store = new(":memory:");

    public DocumentStoreTests()
    {
        _store.EnsureSchemaAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _store.Dispose();

    private async Task<MemoryDocument> IngestAsync(string id, string text, Sensitivity sensitivity = Sensitivity.Public)
    {
        var prepared = DocumentIngestion.Prepare(
            Encoding.UTF8.GetBytes(text), id, "synthetic.txt", Now, Limits, sensitivity);
        Assert.True(prepared.IsSuccess, prepared.ErrorMessage);
        return await _store.StoreDocumentAsync(prepared.Value.Document, prepared.Value.Chunks);
    }

    [Fact]
    public async Task StoredDocument_CanBeFoundAndListed()
    {
        var stored = await IngestAsync("doc-a", "The marmalade recipe is synthetic.");

        var found = await _store.FindDocumentAsync("doc-a");
        Assert.NotNull(found);
        Assert.Equal(stored.Sha256Hex, found!.Sha256Hex);
        Assert.Equal("synthetic.txt", found.Title);
        Assert.Equal(stored.ChunkCount, found.ChunkCount);
        Assert.Equal(Now, found.IngestedAtUtc);

        var listed = await _store.ListDocumentsAsync(10);
        Assert.Single(listed);
        Assert.Equal("doc-a", listed[0].DocumentId);
    }

    [Fact]
    public async Task FindDocument_ReturnsNull_ForUnknownId()
    {
        Assert.Null(await _store.FindDocumentAsync("missing"));
    }

    [Fact]
    public async Task DocumentText_IsRetrievableThroughFullTextSearch()
    {
        await IngestAsync("doc-a", "The marmalade recipe is synthetic.");

        var hits = await _store.SearchChunksAsync("marmalade", null, 10);

        var hit = Assert.Single(hits);
        Assert.Equal("doc", hit.Item.SourceType);
        Assert.Equal("doc-a", hit.Item.SourceRef);
        Assert.Contains("marmalade", hit.Item.Text);
    }

    [Fact]
    public async Task ReIngestingSameId_ReplacesChunks_AndRemovesStaleSearchTerms()
    {
        await IngestAsync("doc-a", "Original zebracorn wording.\n\nSecond original paragraph.");
        await IngestAsync("doc-a", "Replacement kumquat wording only.");

        Assert.Empty(await _store.SearchChunksAsync("zebracorn", null, 10));
        Assert.Single(await _store.SearchChunksAsync("kumquat", null, 10));

        var found = await _store.FindDocumentAsync("doc-a");
        Assert.Equal(1, found!.ChunkCount);
        Assert.Single(await _store.ListDocumentsAsync(10));
    }

    [Fact]
    public async Task DeleteDocument_RemovesMetadataChunksAndSearchIndex()
    {
        await IngestAsync("doc-a", "The marmalade recipe is synthetic.");

        Assert.True(await _store.DeleteDocumentAsync("doc-a"));

        Assert.Null(await _store.FindDocumentAsync("doc-a"));
        Assert.Empty(await _store.SearchChunksAsync("marmalade", null, 10));
        Assert.Empty(await _store.ListDocumentsAsync(10));
        Assert.False(await _store.DeleteDocumentAsync("doc-a"));
    }

    [Fact]
    public async Task StoreDocument_RejectsChunksNotBelongingToDocument()
    {
        var prepared = DocumentIngestion.Prepare(
            Encoding.UTF8.GetBytes("Synthetic text."), "doc-a", "synthetic.txt", Now, Limits, Sensitivity.Public);
        Assert.True(prepared.IsSuccess);

        var foreign = new MemoryChunk
        {
            ChunkId = "conv:1",
            SourceType = "conversation",
            SourceRef = "doc-a",
            Text = "Not a document chunk.",
        };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _store.StoreDocumentAsync(prepared.Value.Document, [foreign]));

        Assert.Null(await _store.FindDocumentAsync("doc-a"));
    }

    [Fact]
    public async Task ListDocuments_RejectsOutOfRangeLimits()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _store.ListDocumentsAsync(0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _store.ListDocumentsAsync(501));
    }

    [Fact]
    public async Task ResetAll_ClearsDocumentsAsWellAsChunks()
    {
        await IngestAsync("doc-a", "The marmalade recipe is synthetic.");

        await _store.ResetAllAsync();

        Assert.Empty(await _store.ListDocumentsAsync(10));
        Assert.Empty(await _store.SearchChunksAsync("marmalade", null, 10));
    }
}
