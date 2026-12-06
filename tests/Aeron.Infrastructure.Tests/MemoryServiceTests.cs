// AERON-authored tests for the memory service lifecycle, fail-closed default, and fault isolation.
// Synthetic data only, in-memory storage only.

using System.Text;
using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class MemoryServiceTests
{
    private static MemoryService Create(MemoryOptions options) =>
        new(options, new NullAeronLogger(), SystemClock.Instance);

    private static MemoryOptions Ephemeral(Sensitivity sensitivity = Sensitivity.Public) =>
        new() { Mode = MemoryStorageMode.EphemeralInMemory, DefaultDocumentSensitivity = sensitivity };

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    // ── Fail-closed default (D2-10) ──────────────────────────────────

    [Fact]
    public void DefaultOptions_AreDisabled_SoNoStoreIsOpened()
    {
        Assert.Equal(MemoryStorageMode.Disabled, MemoryOptions.Default.Mode);
        Assert.True(MemoryOptions.Default.Validate().IsSuccess);
    }

    [Fact]
    public void StorageModes_HaveNoFileBackedOption_UntilD210IsDecided()
    {
        // Regression guard for open decision D2-10. Adding a file-backed mode needs the Owner's decision first.
        var names = Enum.GetNames<MemoryStorageMode>();
        Assert.Equal(new[] { "Disabled", "EphemeralInMemory" }, names);
    }

    [Fact]
    public async Task DisabledService_StartsWithoutStore_AndEveryOperationFailsClosed()
    {
        await using var service = Create(MemoryOptions.Default);

        var start = await service.StartAsync();

        Assert.True(start.IsSuccess);
        Assert.Equal(MemoryServiceState.Disabled, service.State);

        var ingest = await service.IngestTextDocumentAsync(Utf8("Synthetic."), "doc-a", "a.txt");
        Assert.True(ingest.IsFailure);
        Assert.Equal("MEMORY_UNAVAILABLE", ingest.ErrorCode);

        var retrieve = await service.RetrieveAsync("anything");
        Assert.Equal("MEMORY_UNAVAILABLE", retrieve.ErrorCode);

        var list = await service.ListDocumentsAsync(10);
        Assert.Equal("MEMORY_UNAVAILABLE", list.ErrorCode);
    }

    // ── Configuration validation ─────────────────────────────────────

    [Theory]
    [InlineData(0L, 1200, 500)]
    [InlineData(17L * 1024 * 1024, 1200, 500)]
    [InlineData(1024L * 1024, 50, 500)]
    [InlineData(1024L * 1024, 9000, 500)]
    [InlineData(1024L * 1024, 1200, 0)]
    [InlineData(1024L * 1024, 1200, 10001)]
    public void InvalidLimits_AreRejectedByValidation(long maxBytes, int maxChunkChars, int maxChunks)
    {
        var options = new MemoryOptions
        {
            Mode = MemoryStorageMode.EphemeralInMemory,
            MaxDocumentBytes = maxBytes,
            MaxChunkChars = maxChunkChars,
            MaxChunks = maxChunks,
        };

        var validation = options.Validate();

        Assert.True(validation.IsFailure);
        Assert.Equal("MEMORY_CONFIG_INVALID", validation.ErrorCode);
    }

    [Fact]
    public async Task InvalidConfiguration_FaultsService_WithoutOpeningStore()
    {
        await using var service = Create(new MemoryOptions
        {
            Mode = MemoryStorageMode.EphemeralInMemory,
            MaxChunks = 0,
        });

        var start = await service.StartAsync();

        Assert.True(start.IsFailure);
        Assert.Equal("MEMORY_CONFIG_INVALID", start.ErrorCode);
        Assert.Equal(MemoryServiceState.Faulted, service.State);
        Assert.Equal("MEMORY_UNAVAILABLE", (await service.RetrieveAsync("x")).ErrorCode);
    }

    // ── Ephemeral mode round trip ────────────────────────────────────

    [Fact]
    public async Task EphemeralService_IngestsRetrievesListsAndDeletesDocuments()
    {
        await using var service = Create(Ephemeral());
        var start = await service.StartAsync();
        Assert.True(start.IsSuccess);
        Assert.Equal(MemoryServiceState.Running, service.State);

        var ingest = await service.IngestTextDocumentAsync(
            Utf8("The marmalade recipe is synthetic.\n\nIt has two paragraphs."), "doc-a", "C:\\synthetic\\recipe.md");
        Assert.True(ingest.IsSuccess, ingest.ErrorMessage);
        Assert.Equal("recipe.md", ingest.Value.Title);
        Assert.Equal("text/markdown", ingest.Value.MediaType);

        var retrieved = await service.RetrieveAsync("marmalade");
        Assert.True(retrieved.IsSuccess);
        Assert.Contains(retrieved.Value.Chunks, c => c.SourceRef == "doc-a");

        var listed = await service.ListDocumentsAsync(10);
        Assert.True(listed.IsSuccess);
        Assert.Single(listed.Value);

        var deleted = await service.DeleteDocumentAsync("doc-a");
        Assert.True(deleted.IsSuccess);
        Assert.True(deleted.Value);

        var afterDelete = await service.RetrieveAsync("marmalade");
        Assert.DoesNotContain(afterDelete.Value.Chunks, c => c.SourceRef == "doc-a");
    }

    [Fact]
    public async Task SecretDocument_IsStoredButNeverReturnedByRetrieval()
    {
        await using var service = Create(Ephemeral(Sensitivity.Secret));
        await service.StartAsync();

        var ingest = await service.IngestTextDocumentAsync(
            Utf8("The marmalade vault code is synthetic."), "doc-secret", "vault.txt");
        Assert.True(ingest.IsSuccess);

        var retrieved = await service.RetrieveAsync("marmalade");

        Assert.True(retrieved.IsSuccess);
        Assert.DoesNotContain(retrieved.Value.Chunks, c => c.SourceRef == "doc-secret");
    }

    [Fact]
    public async Task InvalidDocument_ReturnsFailureResult_AndDoesNotThrow()
    {
        await using var service = Create(Ephemeral());
        await service.StartAsync();

        var result = await service.IngestTextDocumentAsync(Utf8("Synthetic."), "doc-a", "payload.exe");

        Assert.True(result.IsFailure);
        Assert.Equal("UNSUPPORTED_FORMAT", result.ErrorCode);
        Assert.Equal(MemoryServiceState.Running, service.State);
    }

    [Fact]
    public async Task StartAsync_IsIdempotentOnceRunning()
    {
        await using var service = Create(Ephemeral());

        Assert.True((await service.StartAsync()).IsSuccess);
        Assert.True((await service.StartAsync()).IsSuccess);
        Assert.Equal(MemoryServiceState.Running, service.State);
    }

    // ── Shutdown ─────────────────────────────────────────────────────

    [Fact]
    public async Task DisposeAsync_StopsService_AndRejectsFurtherWork()
    {
        var service = Create(Ephemeral());
        await service.StartAsync();

        await service.DisposeAsync();

        Assert.Equal(MemoryServiceState.Stopped, service.State);
        Assert.Equal("MEMORY_UNAVAILABLE", (await service.RetrieveAsync("x")).ErrorCode);
        Assert.Equal("MEMORY_STOPPED", (await service.StartAsync()).ErrorCode);
    }

    [Fact]
    public async Task DisposeAsync_IsIdempotent()
    {
        var service = Create(MemoryOptions.Default);
        await service.StartAsync();

        await service.DisposeAsync();
        await service.DisposeAsync();

        Assert.Equal(MemoryServiceState.Stopped, service.State);
    }

    [Fact]
    public async Task RetrieveBeforeStart_FailsClosed()
    {
        await using var service = Create(Ephemeral());

        var result = await service.RetrieveAsync("anything");

        Assert.Equal("MEMORY_UNAVAILABLE", result.ErrorCode);
        Assert.Equal(MemoryServiceState.NotStarted, service.State);
    }
}
