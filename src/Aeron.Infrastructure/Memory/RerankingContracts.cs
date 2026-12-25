namespace Aeron.Infrastructure.Memory;

/// <summary>
/// A locally held retrieval candidate offered to an optional reranking stage.
/// The candidate ID is the stable identity; provider-returned text is never authoritative.
/// </summary>
public sealed record RerankingCandidate(string CandidateId, string Text);

/// <summary>A relevance logit associated with one original candidate ID.</summary>
/// <remarks>The score is an ordering value, not a probability or confidence percentage.</remarks>
public sealed record RerankingScore(string CandidateId, double Score);

/// <summary>
/// Provider-neutral contract for an optional reranking implementation.
/// Implementations must not change sensitivity or relevance decisions.
/// </summary>
/// <remarks>
/// No production implementation is registered by this contract. Any hosted adapter
/// requires separate provider eligibility, disclosure, credential and Owner approvals.
/// </remarks>
public interface IReranker
{
    Task<IReadOnlyList<RerankingScore>> RerankAsync(
        string query,
        IReadOnlyList<RerankingCandidate> candidates,
        CancellationToken cancellationToken = default);
}

/// <summary>Fail-closed validation helpers for optional reranker inputs and outputs.</summary>
public static class RerankingContract
{
    /// <summary>
    /// Conservative first-integration cap from Mission 22. This is an AERON application
    /// limit, not a claim about any provider's maximum request size.
    /// </summary>
    public const int MaxCandidates = 50;

    public static bool TryValidateCandidates(
        string? query,
        IReadOnlyList<RerankingCandidate>? candidates,
        out string errorCode)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            errorCode = "RERANK_QUERY_INVALID";
            return false;
        }

        if (candidates is null || candidates.Count == 0 || candidates.Count > MaxCandidates)
        {
            errorCode = "RERANK_CANDIDATES_INVALID";
            return false;
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            if (candidate is null ||
                string.IsNullOrWhiteSpace(candidate.CandidateId) ||
                string.IsNullOrWhiteSpace(candidate.Text) ||
                !ids.Add(candidate.CandidateId))
            {
                errorCode = "RERANK_CANDIDATES_INVALID";
                return false;
            }
        }

        errorCode = string.Empty;
        return true;
    }

    /// <summary>
    /// Accepts only a complete, one-to-one score mapping for the exact input candidate set.
    /// Scores must be finite. Original candidate content remains the caller's source of truth.
    /// </summary>
    public static bool TryValidateScores(
        IReadOnlyList<RerankingCandidate>? candidates,
        IReadOnlyList<RerankingScore>? scores,
        out IReadOnlyDictionary<string, double> validatedScores,
        out string errorCode)
    {
        validatedScores = new Dictionary<string, double>(StringComparer.Ordinal);

        if (candidates is null || candidates.Count == 0 || candidates.Count > MaxCandidates ||
            scores is null || scores.Count != candidates.Count)
        {
            errorCode = "RERANK_RESPONSE_INVALID";
            return false;
        }

        var expectedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            if (candidate is null ||
                string.IsNullOrWhiteSpace(candidate.CandidateId) ||
                !expectedIds.Add(candidate.CandidateId))
            {
                errorCode = "RERANK_RESPONSE_INVALID";
                return false;
            }
        }

        var mapped = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var item in scores)
        {
            if (item is null ||
                string.IsNullOrWhiteSpace(item.CandidateId) ||
                !double.IsFinite(item.Score) ||
                !expectedIds.Contains(item.CandidateId) ||
                !mapped.TryAdd(item.CandidateId, item.Score))
            {
                errorCode = "RERANK_RESPONSE_INVALID";
                return false;
            }
        }

        if (mapped.Count != expectedIds.Count)
        {
            errorCode = "RERANK_RESPONSE_INVALID";
            return false;
        }

        validatedScores = mapped;
        errorCode = string.Empty;
        return true;
    }
}
