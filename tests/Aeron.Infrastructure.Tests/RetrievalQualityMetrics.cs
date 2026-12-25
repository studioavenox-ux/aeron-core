namespace Aeron.Infrastructure.Tests;

/// <summary>
/// Deterministic information-retrieval metrics for synthetic regression fixtures.
/// This helper is test-only and is not part of runtime retrieval.
/// </summary>
internal static class RetrievalQualityMetrics
{
    internal sealed record Result(double PrecisionAtK, double RecallAtK, double ReciprocalRank, double NdcgAtK);

    public static Result Calculate(
        IReadOnlyList<string> rankedIds,
        IReadOnlyDictionary<string, int> relevanceGrades,
        int k)
    {
        ArgumentNullException.ThrowIfNull(rankedIds);
        ArgumentNullException.ThrowIfNull(relevanceGrades);
        if (k <= 0) throw new ArgumentOutOfRangeException(nameof(k));
        if (rankedIds.Any(string.IsNullOrWhiteSpace) ||
            rankedIds.Distinct(StringComparer.Ordinal).Count() != rankedIds.Count)
            throw new ArgumentException("Ranked candidate IDs must be non-empty and unique.", nameof(rankedIds));
        if (relevanceGrades.Any(pair => string.IsNullOrWhiteSpace(pair.Key) || pair.Value < 0))
            throw new ArgumentException("Relevance grades must have non-empty IDs and non-negative values.", nameof(relevanceGrades));

        var top = rankedIds.Take(k).ToArray();
        var relevantCount = relevanceGrades.Count(pair => pair.Value > 0);
        var relevantInTop = top.Count(id => relevanceGrades.TryGetValue(id, out var grade) && grade > 0);
        var firstRelevantRank = Array.FindIndex(top,
            id => relevanceGrades.TryGetValue(id, out var grade) && grade > 0);

        var dcg = top.Select((id, index) =>
                relevanceGrades.TryGetValue(id, out var grade)
                    ? (Math.Pow(2, grade) - 1) / Math.Log2(index + 2)
                    : 0)
            .Sum();

        var idealGrades = relevanceGrades.Values.OrderByDescending(value => value).Take(k).ToArray();
        var idealDcg = idealGrades.Select((grade, index) =>
                (Math.Pow(2, grade) - 1) / Math.Log2(index + 2))
            .Sum();

        return new Result(
            PrecisionAtK: (double)relevantInTop / k,
            RecallAtK: relevantCount == 0 ? 1.0 : (double)relevantInTop / relevantCount,
            ReciprocalRank: firstRelevantRank < 0 ? 0 : 1.0 / (firstRelevantRank + 1),
            NdcgAtK: idealDcg <= 0 ? 1.0 : dcg / idealDcg);
    }
}
