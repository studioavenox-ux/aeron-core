// Adapted from Sir Thaddeus (https://github.com/raydeStar/sir-thaddeus),
// Copyright the Sir Thaddeus authors, licensed under the Apache License 2.0
// (commit 845b50c). Modified for AERON. See THIRD_PARTY_NOTICES.md.

namespace Aeron.Infrastructure.Memory;

/// <summary>
/// Optional destructive administration contract implemented by stores that can
/// permanently remove all durable memory rows. Kept separate from ordinary
/// memory CRUD so an accidental generic-store call cannot masquerade as reset.
/// </summary>
public interface IMemoryResetStore
{
    /// <returns>The number of durable rows permanently removed.</returns>
    Task<int> ResetAllAsync(CancellationToken ct = default);
}
