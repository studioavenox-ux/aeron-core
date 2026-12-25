using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Aeron.Infrastructure.Tests;

/// <summary>
/// Builds stable, synthetic-only benchmark artifacts. This helper is test-only.
/// </summary>
internal static class RetrievalBenchmarkReport
{
    internal sealed record QueryComparison(
        string QueryId,
        RetrievalQualityMetrics.Result Baseline,
        RetrievalQualityMetrics.Result Reranked);

    internal sealed record AggregateMetrics(
        double PrecisionAtK,
        double RecallAtK,
        double ReciprocalRank,
        double NdcgAtK);

    internal sealed record QueryReport(
        string QueryId,
        RetrievalQualityMetrics.Result Baseline,
        RetrievalQualityMetrics.Result Reranked);

    internal sealed record Report(
        int SchemaVersion,
        string FixtureVersion,
        string FixtureSha256,
        bool SyntheticOnly,
        int K,
        IReadOnlyList<string> MetricDefinitions,
        IReadOnlyList<QueryReport> Queries,
        AggregateMetrics BaselineAverage,
        AggregateMetrics RerankedAverage);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    public static Report Create(
        string fixtureVersion,
        string canonicalFixtureDescription,
        int k,
        IReadOnlyList<QueryComparison> comparisons)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fixtureVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalFixtureDescription);
        ArgumentNullException.ThrowIfNull(comparisons);
        if (k <= 0) throw new ArgumentOutOfRangeException(nameof(k));
        if (comparisons.Count == 0)
            throw new ArgumentException("At least one query comparison is required.", nameof(comparisons));
        if (comparisons.Any(item => string.IsNullOrWhiteSpace(item.QueryId) ||
                                    item.Baseline is null || item.Reranked is null))
            throw new ArgumentException("Query comparisons must have IDs and both metric snapshots.", nameof(comparisons));
        if (comparisons.Select(item => item.QueryId).Distinct(StringComparer.Ordinal).Count() != comparisons.Count)
            throw new ArgumentException("Query IDs must be unique.", nameof(comparisons));

        var ordered = comparisons.OrderBy(item => item.QueryId, StringComparer.Ordinal)
            .Select(item => new QueryReport(item.QueryId, item.Baseline, item.Reranked))
            .ToArray();

        var fingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonicalFixtureDescription)));

        return new Report(
            SchemaVersion: 1,
            FixtureVersion: fixtureVersion,
            FixtureSha256: fingerprint,
            SyntheticOnly: true,
            K: k,
            MetricDefinitions:
            [
                $"Precision@{k}",
                $"Recall@{k}",
                "ReciprocalRank (reported as per-query RR; corpus average is MRR)",
                $"NDCG@{k}",
            ],
            Queries: ordered,
            BaselineAverage: Average(ordered.Select(item => item.Baseline)),
            RerankedAverage: Average(ordered.Select(item => item.Reranked)));
    }

    public static string Serialize(Report report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, JsonOptions);
    }

    private static AggregateMetrics Average(IEnumerable<RetrievalQualityMetrics.Result> results)
    {
        var values = results.ToArray();
        return new AggregateMetrics(
            values.Average(item => item.PrecisionAtK),
            values.Average(item => item.RecallAtK),
            values.Average(item => item.ReciprocalRank),
            values.Average(item => item.NdcgAtK));
    }
}
