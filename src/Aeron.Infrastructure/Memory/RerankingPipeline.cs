namespace Aeron.Infrastructure.Memory;

/// <summary>
/// Result of one in-process reranking pipeline attempt.
/// </summary>
public sealed record RerankingPipelineResult<T>(
    IReadOnlyList<ScoredCandidate<T>> Candidates,
    RerankingOutcome Outcome);

/// <summary>
/// Coordinates the local relevance-gated candidate set with the bounded reranking executor.
/// This is an opt-in contract only; it is not registered in MemoryRetriever or production DI.
/// </summary>
public static class RerankingPipeline
{
    public static async Task<RerankingPipelineResult<T>> ExecuteAsync<T>(
        IReranker? reranker,
        string? query,
        IReadOnlyList<ScoredCandidate<T>> candidates,
        Func<T, string?> candidateId,
        Func<T, string?> candidateText,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var set = RerankingCandidateSet<T>.Create(candidates, candidateId, candidateText);

        if (!set.IsValid)
        {
            return new RerankingPipelineResult<T>(
                set.ApplyOrder(null),
                RerankingOutcome.InvalidInput);
        }

        // No eligible items means there is nothing to disclose or rerank.
        if (set.Candidates.Count == 0)
        {
            return new RerankingPipelineResult<T>(
                set.ApplyOrder([]),
                RerankingOutcome.Disabled);
        }

        var execution = await RerankingExecutor.ExecuteAsync(
            reranker,
            query,
            set.Candidates,
            timeout,
            cancellationToken).ConfigureAwait(false);

        return new RerankingPipelineResult<T>(
            set.ApplyOrder(execution.Candidates),
            execution.Outcome);
    }
}
