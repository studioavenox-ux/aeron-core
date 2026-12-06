namespace Aeron.Infrastructure.Memory;

/// <summary>
/// Document-level metadata for an ingested document. The document text itself is stored as
/// <see cref="MemoryChunk"/> rows (SourceType "doc", SourceRef = <see cref="DocumentId"/>), so
/// the existing full-text index and retrieval pipeline apply unchanged.
/// </summary>
public sealed record MemoryDocument
{
    public required string DocumentId { get; init; }

    /// <summary>File name only (no directory part). Stored as metadata; never used as a path.</summary>
    public required string Title { get; init; }

    public required string MediaType { get; init; }

    /// <summary>Lower-case hexadecimal SHA-256 of the exact bytes ingested.</summary>
    public required string Sha256Hex { get; init; }

    public required long ByteLength { get; init; }

    public required int ChunkCount { get; init; }

    public required DateTimeOffset IngestedAtUtc { get; init; }
}
