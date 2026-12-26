using System.Text.Json;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RetrievalBenchmarkReportValidatorTests
{
    private const string Fixture = "alpha|a1:0,a2:3;beta|b1:1,b2:0";

    private static RetrievalQualityMetrics.Result Metrics(
        double precision, double recall, double reciprocalRank, double ndcg) =>
        new(precision, recall, reciprocalRank, ndcg);

    private static RetrievalBenchmarkReport.Report CreateReport() =>
        RetrievalBenchmarkReport.Create(
            "synthetic-v1",
            Fixture,
            3,
            [
                new("beta", Metrics(0.6, 0.5, 1.0, 0.7), Metrics(0.9, 1.0, 1.0, 1.0)),
                new("alpha", Metrics(0.3, 0.5, 0.5, 0.6), Metrics(0.6, 1.0, 1.0, 0.9)),
            ]);

    [Fact]
    public void Validate_AcceptsSerializedRoundTrip()
    {
        var json = RetrievalBenchmarkReport.Serialize(CreateReport());
        var restored = JsonSerializer.Deserialize<RetrievalBenchmarkReport.Report>(json);

        Assert.NotNull(restored);
        RetrievalBenchmarkReportValidator.Validate(restored, Fixture);
    }

    [Fact]
    public void Validate_RejectsUnsupportedSchema()
    {
        var report = CreateReport() with { SchemaVersion = 2 };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(report, Fixture));
    }

    [Fact]
    public void Validate_RejectsNonSyntheticReport()
    {
        var report = CreateReport() with { SyntheticOnly = false };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(report, Fixture));
    }

    [Theory]
    [InlineData("not-a-fingerprint")]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000")]
    public void Validate_RejectsMalformedOrMismatchedFingerprint(string fingerprint)
    {
        var report = CreateReport() with { FixtureSha256 = fingerprint };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(report, Fixture));
    }

    [Fact]
    public void Validate_RejectsChangedKOrMetricDefinitions()
    {
        var report = CreateReport() with { K = 5 };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(report, Fixture));
    }

    [Fact]
    public void Validate_RejectsUnsortedAndDuplicateQueryIds()
    {
        var report = CreateReport();
        var unsorted = report with { Queries = report.Queries.Reverse().ToArray() };
        var duplicate = report with
        {
            Queries = [report.Queries[0], report.Queries[0]],
        };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(unsorted, Fixture));
        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(duplicate, Fixture));
    }

    [Fact]
    public void Validate_RejectsAggregateDrift()
    {
        var report = CreateReport() with
        {
            BaselineAverage = CreateReport().BaselineAverage with { NdcgAtK = 0.99 },
        };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(report, Fixture));
    }

    [Fact]
    public void Validate_RejectsOutOfRangeAndNonFinitePerQueryMetrics()
    {
        var report = CreateReport();
        var invalid = report with
        {
            Queries =
            [
                report.Queries[0] with
                {
                    Baseline = Metrics(double.NaN, 0.5, 0.5, 0.6),
                },
                report.Queries[1],
            ],
        };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(invalid, Fixture));
    }

    [Fact]
    public void Validate_RejectsMissingAggregateAndQueryCollection()
    {
        var report = CreateReport();
        var missingAggregate = report with { RerankedAverage = null! };
        var missingQueries = report with { Queries = null! };

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(missingAggregate, Fixture));
        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportValidator.Validate(missingQueries, Fixture));
    }
}
