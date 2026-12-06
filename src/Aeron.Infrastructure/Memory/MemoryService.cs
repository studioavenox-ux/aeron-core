using Aeron.Contracts;
using Aeron.Infrastructure.Memory.Documents;
using Aeron.Infrastructure.Memory.Sqlite;

namespace Aeron.Infrastructure.Memory;

public enum MemoryServiceState
{
    NotStarted = 0,
    Running = 1,
    Disabled = 2,
    Faulted = 3,
    Stopped = 4,
}

/// <summary>
/// AERON's single memory service: lifecycle, document ingestion and retrieval over the existing
/// <see cref="SqliteMemoryStore"/> and <see cref="MemoryRetriever"/>.
/// </summary>
/// <remarks>
/// Fault isolation: no method throws for an operational failure. Failures become <see cref="Result"/>
/// values, so a memory fault cannot propagate into the security kernel or the lifecycle state machine.
/// This service must never be referenced from the security kernel's trust path.
/// </remarks>
public sealed class MemoryService : IAsyncDisposable
{
    private const string EphemeralPath = ":memory:";

    private readonly MemoryOptions _options;
    private readonly IAeronLogger _logger;
    private readonly IClock _clock;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private volatile MemoryServiceState _state = MemoryServiceState.NotStarted;
    private SqliteMemoryStore? _store;
    private MemoryRetriever? _retriever;
    private int _disposed;

    public MemoryService(MemoryOptions options, IAeronLogger logger, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(clock);
        _options = options;
        _logger = logger;
        _clock = clock;
    }

    public MemoryServiceState State => _state;

    /// <summary>The validated options this service was constructed with.</summary>
    public MemoryOptions Options => _options;

    /// <summary>
    /// Validates options and opens the store. Idempotent once Running or Disabled.
    /// Never throws for configuration or storage failures.
    /// </summary>
    public async Task<Result> StartAsync(CancellationToken ct = default)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return Result.Failure("MEMORY_STOPPED", "The memory service has been stopped.");
        }

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_state is MemoryServiceState.Running or MemoryServiceState.Disabled)
            {
                return Result.Success();
            }

            if (_state != MemoryServiceState.NotStarted)
            {
                return Result.Failure("MEMORY_INVALID_STATE", $"Memory cannot start from state '{_state}'.");
            }

            var validation = _options.Validate();
            if (validation.IsFailure)
            {
                _state = MemoryServiceState.Faulted;
                _logger.LogWarning(nameof(MemoryService), "Memory configuration is invalid; memory is unavailable.",
                    new Dictionary<string, string?> { ["errorCode"] = validation.ErrorCode });
                return validation;
            }

            if (_options.Mode == MemoryStorageMode.Disabled)
            {
                _state = MemoryServiceState.Disabled;
                _logger.LogInfo(nameof(MemoryService), "Memory is disabled by configuration (fail-closed default).");
                return Result.Success();
            }

            // EphemeralInMemory is the only enabled mode in Phase 1. Nothing is written to disk.
            SqliteMemoryStore? store = null;
            try
            {
                store = new SqliteMemoryStore(EphemeralPath);
                await store.EnsureSchemaAsync(ct).ConfigureAwait(false);
                _store = store;
                _retriever = new MemoryRetriever(store);
                _state = MemoryServiceState.Running;
                _logger.LogInfo(nameof(MemoryService), "Memory started in ephemeral in-memory mode.");
                return Result.Success();
            }
            catch (OperationCanceledException)
            {
                store?.Dispose();
                throw;
            }
            catch (Exception ex)
            {
                store?.Dispose();
                _state = MemoryServiceState.Faulted;
                _logger.LogWarning(nameof(MemoryService), "Memory store failed to start; memory is unavailable.", exception: ex);
                return Result.Failure("MEMORY_STARTUP_FAILED", "The memory store could not be opened.");
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Ingests a UTF-8 text document (.txt, .md, .markdown, .csv, .rtf) given as bytes.</summary>
    public Task<Result<MemoryDocument>> IngestTextDocumentAsync(
        ReadOnlyMemory<byte> content, string documentId, string fileName, CancellationToken ct = default)
    {
        return RunAsync(async (store, token) =>
        {
            var prepared = DocumentIngestion.Prepare(
                content, documentId, fileName, _clock.UtcNow,
                _options.ToIngestionLimits(), _options.DefaultDocumentSensitivity);
            if (prepared.IsFailure)
            {
                return Result<MemoryDocument>.Failure(prepared.ErrorCode, prepared.ErrorMessage);
            }

            var stored = await store.StoreDocumentAsync(prepared.Value.Document, prepared.Value.Chunks, token)
                .ConfigureAwait(false);
            return Result<MemoryDocument>.Success(stored);
        }, ct);
    }

    /// <summary>Retrieves memory for a query through the shared retriever and relevance gate.</summary>
    public Task<Result<MemoryPack>> RetrieveAsync(string query, CancellationToken ct = default)
    {
        return RunAsync(async (_, token) =>
        {
            var retriever = _retriever!;
            var pack = await retriever.BuildMemoryPackAsync(query, null, token).ConfigureAwait(false);
            return Result<MemoryPack>.Success(pack);
        }, ct);
    }

    public Task<Result<IReadOnlyList<MemoryDocument>>> ListDocumentsAsync(int maxRecords, CancellationToken ct = default)
    {
        return RunAsync(async (store, token) =>
        {
            var items = await store.ListDocumentsAsync(maxRecords, token).ConfigureAwait(false);
            return Result<IReadOnlyList<MemoryDocument>>.Success(items);
        }, ct);
    }

    public Task<Result<bool>> DeleteDocumentAsync(string documentId, CancellationToken ct = default)
    {
        return RunAsync(async (store, token) =>
        {
            var removed = await store.DeleteDocumentAsync(documentId, token).ConfigureAwait(false);
            return Result<bool>.Success(removed);
        }, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            _store?.Dispose();
            _store = null;
            _retriever = null;
            if (_state != MemoryServiceState.NotStarted)
            {
                _state = MemoryServiceState.Stopped;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Runs an operation against the open store. Returns MEMORY_UNAVAILABLE when not running, and maps any
    /// operational exception to MEMORY_OPERATION_FAILED. Cancellation is the only exception that propagates.
    /// </summary>
    private async Task<Result<T>> RunAsync<T>(
        Func<SqliteMemoryStore, CancellationToken, Task<Result<T>>> operation, CancellationToken ct)
    {
        var store = _store;
        if (_state != MemoryServiceState.Running || store is null || Volatile.Read(ref _disposed) != 0)
        {
            return Result<T>.Failure("MEMORY_UNAVAILABLE", "Memory is not running.");
        }

        try
        {
            return await operation(store, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(nameof(MemoryService), "Memory operation failed.", exception: ex);
            return Result<T>.Failure("MEMORY_OPERATION_FAILED", "The memory operation could not be completed.");
        }
    }
}
