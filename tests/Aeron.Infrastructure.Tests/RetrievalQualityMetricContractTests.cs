using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RetrievalQualityMetricContractTests
{
    [Fact]
    public void Calculate_UsesJudgedRelevantSetAndTreatsUnjudgedResultsAsNonRelevant()
    {
        var grades = new Dictionary<string, int>
        {
            ["relevant-low"] = 1,
            ["irrelevant"] = 0,
            ["relevant-high"] = 3,
        };

        var result = RetrievalQualityMetrics.Calculate(
            ["unjudged-result", "relevant-low", "irrelevant", "relevant-high"],
            grades,
            3);

        Assert.Equal(1.0 / 3.0, result.PrecisionAtK, 10);
        Assert.Equal(1.0 / 2.0, result.RecallAtK, 10);
        Assert.Equal(1.0 / 2.0, result.ReciprocalRank, 10);

        var expectedDcg = 1.0 / Math.Log2(3.0);
        var expectedIdcg = 7.0 + 1.0 / Math.Log2(3.0);
        Assert.Equal(expectedDcg / expectedIdcg, result.NdcgAtK, 10);
    }

    [Fact]
    public void Calculate_WhenKExceedsReturnedCount_UsesKAsPrecisionDenominator()
    {
        var grades = new Dictionary<string, int>
        {
            ["returned-relevant"] = 2,
            ["not-returned-relevant"] = 1,
        };

        var result = RetrievalQualityMetrics.Calculate(
            ["returned-relevant"],
            grades,
            3);

        Assert.Equal(1.0 / 3.0, result.PrecisionAtK, 10);
        Assert.Equal(1.0 / 2.0, result.RecallAtK, 10);
        Assert.Equal(1.0, result.ReciprocalRank, 10);

        var expectedDcg = 3.0;
        var expectedIdcg = 3.0 + 1.0 / Math.Log2(3.0);
        Assert.Equal(expectedDcg / expectedIdcg, result.NdcgAtK, 10);
    }

    [Fact]
    public void Calculate_WhenNoRelevantItemIsRetrieved_ReturnsZeroRecallAndReciprocalRank()
    {
        var grades = new Dictionary<string, int>
        {
            ["relevant-but-missing"] = 2,
            ["returned-zero"] = 0,
        };

        var result = RetrievalQualityMetrics.Calculate(
            ["unjudged", "returned-zero"],
            grades,
            2);

        Assert.Equal(0.0, result.PrecisionAtK);
        Assert.Equal(0.0, result.RecallAtK);
        Assert.Equal(0.0, result.ReciprocalRank);
        Assert.Equal(0.0, result.NdcgAtK);
    }

    [Fact]
    public void Calculate_RejectsNonPositiveCutoff()
    {
        var grades = new Dictionary<string, int> { ["a"] = 1 };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RetrievalQualityMetrics.Calculate(["a"], grades, 0));
    }

    [Fact]
    public void Calculate_RejectsNegativeRelevanceGrades()
    {
        var grades = new Dictionary<string, int> { ["a"] = -1 };

        Assert.Throws<ArgumentException>(() =>
            RetrievalQualityMetrics.Calculate(["a"], grades, 1));
    }
}
