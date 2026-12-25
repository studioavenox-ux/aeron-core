namespace Aeron.Infrastructure.Memory;

/// <summary>
/// A bounded view of already-approved memory candidates for optional reranking.
/// The relevance gate remains authoritative: only Allow candidates are exposed.
/// </summary>
/// <remarks>
/// The set retains original scored items locally. Reranker output can change ordering
/// only; it cannot supply content, citations, or a new relevance decision.
/// </remarks>
public sealed class RerankingCandidateSet<T>
{
    private readonly IReadOnlyList<ScoredCandidate<T>> _allowed;
    private readonly IReadOnlyDictionary<string, ScoredCandidate<T>> _byId;
    private readonly IReadOnlyList<string> _submittedIds;

    private RerankingCandidateSet(
        IReadOnlyList<ScoredCandidate<T>> allowed,
        IReadOnlyDictionary<string, ScoredCandidate<T>> byId,
        IReadOnlyList<string> submittedIds,
        IReadOnlyList<RerankingCandidate> candidates,
        bool isValid)
    {
        _allowed = allowed;
        _byId = byId;
        _submittedIds = submittedIds;
        Candidates = candidates;
        IsValid = isValid;
    }

    /// <summary>At most 50 locally sourced candidates, all already marked Allow.</summary>
    public IReadOnlyList<RerankingCandidate> Candidates { get; }

    /// <summary>False when an allowed candidate has an invalid or duplicate identity/content.</summary>
    public bool IsValid { get; }

    public static RerankingCandidateSet<T> Create(
        IReadOnlyList<ScoredCandidate<T>> candidates,
        Func<T, string?> candidateId,
        Func<T, string?> candidateText)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(candidateId);
        ArgumentNullException.ThrowIfNull(candidateText);

        var allowed = candidates
            .Where(candidate => candidate.Decision == RelevanceDecision.Allow)
            .ToArray();

        var byId = new Dictionary<string, ScoredCandidate<T>>(StringComparer.Ordinal);
        var candidatePayloads = new List<RerankingCandidate>(Math.Min(allowed.Length, RerankingContract.MaxCandidates));

        foreach (var item in allowed)
        {
            var id = candidateId(item.Item);
            var text = candidateText(item.Item);

            if (string.IsNullOrWhiteSpace(id) ||
                string.IsNullOrWhiteSpace(text) ||
                !byId.TryAdd(id, item))
            {
                return new RerankingCandidateSet<T>(
                    allowed, byId, [], [], isValid: false);
            }

            if (candidatePayloads.Count < RerankingContract.MaxCandidates)
                candidatePayloads.Add(new RerankingCandidate(id, text));
        }

        var submittedIds = candidatePayloads.Select(candidate => candidate.CandidateId).ToArray();
        return new RerankingCandidateSet<T>(
            allowed,
            byId,
            submittedIds,
            candidatePayloads.ToArray(),
            isValid: true);
    }

    /// <summary>
    /// Applies an exact permutation of the submitted IDs. Invalid or incomplete output
    /// returns the original allowed order. Candidates beyond the 50-item request cap
    /// remain appended in their original deterministic order.
    /// </summary>
    public IReadOnlyList<ScoredCandidate<T>> ApplyOrder(
        IReadOnlyList<RerankingCandidate>? orderedCandidates)
    {
        if (!IsValid || orderedCandidates is null ||
            orderedCandidates.Count != _submittedIds.Count)
        {
            return _allowed;
        }

        var expected = new HashSet<string>(_submittedIds, StringComparer.Ordinal);
        var orderedIds = new List<string>(orderedCandidates.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var candidate in orderedCandidates)
        {
            if (candidate is null ||
                string.IsNullOrWhiteSpace(candidate.CandidateId) ||
                !expected.Contains(candidate.CandidateId) ||
                !seen.Add(candidate.CandidateId))
            {
                return _allowed;
            }

            orderedIds.Add(candidate.CandidateId);
        }

        if (seen.Count != expected.Count)
            return _allowed;

        var result = new List<ScoredCandidate<T>>(_allowed.Count);
        foreach (var id in orderedIds)
            result.Add(_byId[id]);

        var submitted = new HashSet<string>(_submittedIds, StringComparer.Ordinal);
        result.AddRange(_allowed.Where(item => !submitted.Contains(
            // The lookup is safe because Create validated every allowed identity.
            _byId.First(pair => ReferenceEquals(pair.Value, item)).Key)));

        return result;
    }
}
