namespace Aeron.Infrastructure.Memory;

/// <summary>Outcome of an optional reranking attempt.</summary>
public enum RerankingOutcome
{
    Disabled = 0,
    Applied = 1,
    InvalidInput = 2,
    TimedOut = 3,
    Failed = 4,
}

/// <summary>
/// Executes an optional reranker without making it authoritative. Every non-success path
/// returns the original deterministic candidate order. This class performs no network,
/// persistence, logging, or provider registration.
/// </summary>
public static class RerankingExecutor
{
    /// <summary>Upper bound for one optional reranking attempt.</summary>
    public static readonly TimeSpan MaximumTimeout = TimeSpan.FromSeconds(30);

    public static async Task<(IReadOnlyList<RerankingCandidate> Candidates, RerankingOutcome Outcome)>
        ExecuteAsync(
            IReranker? reranker,
            string? query,
            IReadOnlyList<RerankingCandidate>? candidates,
            TimeSpan timeout,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var original = candidates?.ToArray() ?? [];
        if (!RerankingContract.TryValidateCandidates(query, original, out _) ||
            timeout <= TimeSpan.Zero ||
            timeout > MaximumTimeout)
        {
            return (original, RerankingOutcome.InvalidInput);
        }

        if (reranker is null)
        {
            return (original, RerankingOutcome.Disabled);
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        IReadOnlyList<RerankingScore> scores;
        try
        {
            // WaitAsync bounds the caller's wait even if an implementation ignores cancellation.
            var pending = reranker.RerankAsync(query!, original, timeoutSource.Token);
            scores = await pending.WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TimeoutException)
        {
            return (original, RerankingOutcome.TimedOut);
        }
        catch (OperationCanceledException) when (timeoutSource.IsCancellationRequested)
        {
            return (original, RerankingOutcome.TimedOut);
        }
        catch (Exception)
        {
            return (original, RerankingOutcome.Failed);
        }

        if (!RerankingContract.TryValidateScores(original, scores, out var validated, out _))
        {
            return (original, RerankingOutcome.Failed);
        }

        var ordered = original
            .Select((candidate, index) => new
            {
                Candidate = candidate,
                OriginalIndex = index,
                Score = validated[candidate.CandidateId],
            })
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.OriginalIndex)
            .Select(item => item.Candidate)
            .ToArray();

        return (ordered, RerankingOutcome.Applied);
    }
}
