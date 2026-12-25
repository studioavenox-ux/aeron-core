using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RetrievalBenchmarkReportTests
{
    private static RetrievalQualityMetrics.Result Metrics(
        double precision, double recall, double reciprocalRank, double ndcg) =>
        new(precision, recall, reciprocalRank, ndcg);

    private static RetrievalBenchmarkReport.QueryComparison Alpha() =>
        new("alpha", Metrics(0.3, 0.5, 0.5, 0.6), Metrics(0.6, 1.0, 1.0, 0.9));

    private static RetrievalBenchmarkReport.QueryComparison Beta() =>
        new("beta", Metrics(0.6, 0.5, 1.0, 0.7), Metrics(0.9, 1.0, 1.0, 1.0));

    [Fact]
    public void Create_SortsQueriesAndProducesStableSerializedOutput()
    {
        var first = RetrievalBenchmarkReport.Create(
            "synthetic-v1", "alpha|a1:0,a2:3;beta|b1:1,b2:0", 3, [Beta(), Alpha()]);
        var second = RetrievalBenchmarkReport.Create(
            "synthetic-v1", "alpha|a1:0,a2:3;beta|b1:1,b2:0", 3, [Alpha(), Beta()]);

        Assert.Equal(["alpha", "beta"], first.Queries.Select(item => item.QueryId));
        Assert.Equal(RetrievalBenchmarkReport.Serialize(first), RetrievalBenchmarkReport.Serialize(second));
        Assert.Equal(64, first.FixtureSha256.Length);
        Assert.True(first.SyntheticOnly);
        Assert.Equal(1, first.SchemaVersion);
    }

    [Fact]
    public void Create_AggregatesReconcileWithPerQueryMetrics()
    {
        var report = RetrievalBenchmarkReport.Create(
            "synthetic-v1", "fixed-fixture", 3, [Alpha(), Beta()]);

        Assert.Equal(0.45, report.BaselineAverage.PrecisionAtK, 10);
        Assert.Equal(0.5, report.BaselineAverage.RecallAtK, 10);
        Assert.Equal(0.75, report.BaselineAverage.ReciprocalRank, 10);
        Assert.Equal(0.65, report.BaselineAverage.NdcgAtK, 10);
        Assert.Equal(0.75, report.RerankedAverage.PrecisionAtK, 10);
        Assert.Equal(1.0, report.RerankedAverage.RecallAtK, 10);
        Assert.Equal(1.0, report.RerankedAverage.ReciprocalRank, 10);
        Assert.Equal(0.95, report.RerankedAverage.NdcgAtK, 10);
    }

    [Fact]
    public void Create_FixtureFingerprintChangesWhenCanonicalFixtureChanges()
    {
        var original = RetrievalBenchmarkReport.Create(
            "synthetic-v1", "candidate-a:grade-1", 3, [Alpha()]);
        var changed = RetrievalBenchmarkReport.Create(
            "synthetic-v1", "candidate-a:grade-2", 3, [Alpha()]);

        Assert.NotEqual(original.FixtureSha256, changed.FixtureSha256);
    }

    [Fact]
    public void Create_RejectsDuplicateQueryIds()
    {
        Assert.Throws<ArgumentException>(() => RetrievalBenchmarkReport.Create(
            "synthetic-v1", "fixed-fixture", 3, [Alpha(), Alpha()]));
    }

    [Fact]
    public void Serialize_ContainsSchemaAndSyntheticOnlyBoundary()
    {
        var report = RetrievalBenchmarkReport.Create(
            "synthetic-v1", "fixed-fixture", 3, [Alpha()]);
        var json = RetrievalBenchmarkReport.Serialize(report);

        Assert.Contains("\"SchemaVersion\": 1", json);
        Assert.Contains("\"SyntheticOnly\": true", json);
        Assert.Contains("\"FixtureSha256\"", json);
        Assert.Contains("NDCG@3", json);
    }
}
