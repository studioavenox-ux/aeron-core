using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RetrievalBenchmarkAdversarialTests
{
    [Fact]
    public void Calculate_ExtremeIntegerGradesRemainFiniteAndBounded()
    {
        var grades = new Dictionary<string, int>
        {
            ["maximum"] = int.MaxValue,
            ["near-maximum"] = int.MaxValue - 1,
        };

        var result = RetrievalQualityMetrics.Calculate(
            ["near-maximum", "maximum"],
            grades,
            2);

        Assert.True(double.IsFinite(result.NdcgAtK));
        Assert.InRange(result.NdcgAtK, 0.0, 1.0);
        Assert.Equal(1.0, RetrievalQualityMetrics.Calculate(
            ["maximum", "near-maximum"], grades, 2).NdcgAtK, 10);
    }

    [Fact]
    public void Calculate_ExtremeGradeDoesNotProduceNaNWhenOnlyOneJudgmentExists()
    {
        var grades = new Dictionary<string, int> { ["only"] = int.MaxValue };

        var result = RetrievalQualityMetrics.Calculate(["only"], grades, 1);

        Assert.Equal(1.0, result.NdcgAtK);
        Assert.True(double.IsFinite(result.PrecisionAtK));
        Assert.True(double.IsFinite(result.RecallAtK));
    }

    [Theory]
    [InlineData(double.NaN, 0.5, 0.5, 0.5)]
    [InlineData(double.PositiveInfinity, 0.5, 0.5, 0.5)]
    [InlineData(0.5, double.NegativeInfinity, 0.5, 0.5)]
    [InlineData(0.5, 0.5, -0.01, 0.5)]
    [InlineData(0.5, 0.5, 0.5, 1.01)]
    public void Report_RejectsNonFiniteOrOutOfRangeMetricValues(
        double precision, double recall, double reciprocalRank, double ndcg)
    {
        var invalid = new RetrievalQualityMetrics.Result(
            precision, recall, reciprocalRank, ndcg);
        var comparison = new RetrievalBenchmarkReport.QueryComparison(
            "query", invalid, new RetrievalQualityMetrics.Result(0.5, 0.5, 0.5, 0.5));

        Assert.Throws<ArgumentException>(() => RetrievalBenchmarkReport.Create(
            "synthetic-v1", "fixed-fixture", 3, [comparison]));
    }

    [Fact]
    public void Report_RejectsNullComparisonEntry()
    {
        var comparisons = new RetrievalBenchmarkReport.QueryComparison[] { null! };

        Assert.Throws<ArgumentException>(() => RetrievalBenchmarkReport.Create(
            "synthetic-v1", "fixed-fixture", 3, comparisons));
    }
}
