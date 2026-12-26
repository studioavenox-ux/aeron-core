using System.Security.Cryptography;
using System.Text;

namespace Aeron.Infrastructure.Tests;

/// <summary>
/// Independently validates synthetic benchmark report integrity.
/// This validator is test-only and is not used by runtime retrieval.
/// </summary>
internal static class RetrievalBenchmarkReportValidator
{
    private const int SupportedSchemaVersion = 1;
    private const double AggregateTolerance = 1e-10;

    public static void Validate(
        RetrievalBenchmarkReport.Report report,
        string canonicalFixtureDescription)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalFixtureDescription);

        if (report.SchemaVersion != SupportedSchemaVersion)
            throw new InvalidDataException("Unsupported benchmark report schema version.");
        if (string.IsNullOrWhiteSpace(report.FixtureVersion))
            throw new InvalidDataException("Fixture version is required.");
        if (!report.SyntheticOnly)
            throw new InvalidDataException("Only synthetic benchmark reports are accepted.");
        if (report.K <= 0)
            throw new InvalidDataException("K must be positive.");
        if (string.IsNullOrWhiteSpace(report.FixtureSha256) ||
            report.FixtureSha256.Length != 64 ||
            report.FixtureSha256.Any(character => !Uri.IsHexDigit(character)))
            throw new InvalidDataException("Fixture fingerprint must be a 64-character SHA-256 hex value.");

        var expectedFingerprint = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(canonicalFixtureDescription)));
        if (!string.Equals(report.FixtureSha256, expectedFingerprint, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Fixture fingerprint does not match the canonical fixture description.");

        var expectedDefinitions = new[]
        {
            $"Precision@{report.K}",
            $"Recall@{report.K}",
            "ReciprocalRank (reported as per-query RR; corpus average is MRR)",
            $"NDCG@{report.K}",
        };
        if (report.MetricDefinitions is null ||
            !report.MetricDefinitions.SequenceEqual(expectedDefinitions, StringComparer.Ordinal))
            throw new InvalidDataException("Metric definitions do not match the report K and metric contract.");

        if (report.Queries is null || report.Queries.Count == 0)
            throw new InvalidDataException("At least one query report is required.");

        string? previousId = null;
        foreach (var query in report.Queries)
        {
            if (query is null || string.IsNullOrWhiteSpace(query.QueryId))
                throw new InvalidDataException("Query reports must have non-empty IDs.");
            if (previousId is not null &&
                StringComparer.Ordinal.Compare(previousId, query.QueryId) >= 0)
                throw new InvalidDataException("Query IDs must be unique and sorted in ordinal order.");
            ValidateMetrics(query.Baseline);
            ValidateMetrics(query.Reranked);
            previousId = query.QueryId;
        }

        ValidateAggregate(report.BaselineAverage, report.Queries.Select(query => query.Baseline));
        ValidateAggregate(report.RerankedAverage, report.Queries.Select(query => query.Reranked));
    }

    private static void ValidateMetrics(RetrievalQualityMetrics.Result metrics)
    {
        if (metrics is null ||
            !IsUnitInterval(metrics.PrecisionAtK) ||
            !IsUnitInterval(metrics.RecallAtK) ||
            !IsUnitInterval(metrics.ReciprocalRank) ||
            !IsUnitInterval(metrics.NdcgAtK))
            throw new InvalidDataException("Every metric must be finite and within [0, 1].");
    }

    private static void ValidateAggregate(
        RetrievalBenchmarkReport.AggregateMetrics aggregate,
        IEnumerable<RetrievalQualityMetrics.Result> queryMetrics)
    {
        if (aggregate is null ||
            !IsUnitInterval(aggregate.PrecisionAtK) ||
            !IsUnitInterval(aggregate.RecallAtK) ||
            !IsUnitInterval(aggregate.ReciprocalRank) ||
            !IsUnitInterval(aggregate.NdcgAtK))
            throw new InvalidDataException("Aggregate metrics must be finite and within [0, 1].");

        var values = queryMetrics.ToArray();
        RequireClose(aggregate.PrecisionAtK, values.Average(value => value.PrecisionAtK));
        RequireClose(aggregate.RecallAtK, values.Average(value => value.RecallAtK));
        RequireClose(aggregate.ReciprocalRank, values.Average(value => value.ReciprocalRank));
        RequireClose(aggregate.NdcgAtK, values.Average(value => value.NdcgAtK));
    }

    private static bool IsUnitInterval(double value) =>
        double.IsFinite(value) && value is >= 0.0 and <= 1.0;

    private static void RequireClose(double actual, double expected)
    {
        if (Math.Abs(actual - expected) > AggregateTolerance)
            throw new InvalidDataException("Aggregate metrics do not reconcile with per-query values.");
    }
}
