using Aeron.Contracts;
using Aeron.Infrastructure.Memory.Documents;

namespace Aeron.Infrastructure.Memory;

/// <summary>
/// Storage modes for AERON memory.
/// </summary>
/// <remarks>
/// Phase 1 deliberately has no file-backed mode. Persistent storage of real user data is blocked
/// by open decision D2-10 (data protection / encryption at rest), which has not been approved.
/// Adding a file-backed mode requires that decision to be made by the Owner first.
/// </remarks>
public enum MemoryStorageMode
{
    /// <summary>Memory is off. No store is opened and every memory operation returns MEMORY_UNAVAILABLE. Default.</summary>
    Disabled = 0,

    /// <summary>SQLite in process memory only. Nothing is written to disk. Intended for synthetic test data and the session.</summary>
    EphemeralInMemory = 1,
}

/// <summary>
/// Validated configuration for the AERON memory service. Immutable; invalid values are rejected by <see cref="Validate"/>.
/// </summary>
public sealed record MemoryOptions
{
    public const long MinDocumentBytes = 1;
    public const long MaxDocumentBytesLimit = 16L * 1024 * 1024;
    public const int MinChunkChars = 100;
    public const int MaxChunkCharsLimit = 8000;
    public const int MaxChunksLimit = 10_000;

    public MemoryStorageMode Mode { get; init; } = MemoryStorageMode.Disabled;

    public long MaxDocumentBytes { get; init; } = 1024 * 1024;

    public int MaxChunkChars { get; init; } = 1200;

    public int MaxChunks { get; init; } = 500;

    /// <summary>Sensitivity applied to ingested documents. Secret chunks are never returned by retrieval.</summary>
    public Sensitivity DefaultDocumentSensitivity { get; init; } = Sensitivity.Personal;

    public static MemoryOptions Default => new();

    public DocumentIngestionLimits ToIngestionLimits() =>
        new(MaxDocumentBytes, MaxChunkChars, MaxChunks);

    public Result Validate()
    {
        if (!Enum.IsDefined(Mode))
        {
            return Result.Failure("MEMORY_CONFIG_INVALID", "Memory storage mode is not recognised.");
        }

        if (MaxDocumentBytes < MinDocumentBytes || MaxDocumentBytes > MaxDocumentBytesLimit)
        {
            return Result.Failure("MEMORY_CONFIG_INVALID", $"MaxDocumentBytes must be between {MinDocumentBytes} and {MaxDocumentBytesLimit}.");
        }

        if (MaxChunkChars < MinChunkChars || MaxChunkChars > MaxChunkCharsLimit)
        {
            return Result.Failure("MEMORY_CONFIG_INVALID", $"MaxChunkChars must be between {MinChunkChars} and {MaxChunkCharsLimit}.");
        }

        if (MaxChunks < 1 || MaxChunks > MaxChunksLimit)
        {
            return Result.Failure("MEMORY_CONFIG_INVALID", $"MaxChunks must be between 1 and {MaxChunksLimit}.");
        }

        if (!Enum.IsDefined(DefaultDocumentSensitivity))
        {
            return Result.Failure("MEMORY_CONFIG_INVALID", "DefaultDocumentSensitivity is not recognised.");
        }

        return Result.Success();
    }
}
