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

        // Divide every gain by the maximum possible gain before summing. This
        // common scale cancels in NDCG and avoids Math.Pow(2, grade) overflow.
        var maxGrade = relevanceGrades.Count == 0 ? 0 : relevanceGrades.Values.Max();
        var dcg = top.Select((id, index) =>
                relevanceGrades.TryGetValue(id, out var grade)
                    ? NormalizedGain(grade, maxGrade) / Math.Log2(index + 2)
                    : 0)
            .Sum();

        var idealGrades = relevanceGrades.Values.OrderByDescending(value => value).Take(k).ToArray();
        var idealDcg = idealGrades.Select((grade, index) =>
                NormalizedGain(grade, maxGrade) / Math.Log2(index + 2))
            .Sum();

        return new Result(
            PrecisionAtK: (double)relevantInTop / k,
            RecallAtK: relevantCount == 0 ? 1.0 : (double)relevantInTop / relevantCount,
            ReciprocalRank: firstRelevantRank < 0 ? 0 : 1.0 / (firstRelevantRank + 1),
            NdcgAtK: idealDcg <= 0 ? 1.0 : dcg / idealDcg);
    }

    private static double NormalizedGain(int grade, int maxGrade)
    {
        if (maxGrade == 0) return 0;
        var maxScale = Math.ScaleB(1.0, -maxGrade);
        var scaledGrade = Math.ScaleB(1.0, grade - maxGrade);
        return (scaledGrade - maxScale) / (1.0 - maxScale);
    }
}
