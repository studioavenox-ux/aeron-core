using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

/// <summary>
/// Regression benchmark over fixed, synthetic retrieval queries. The benchmark
/// exercises the actual opt-in pipeline with a deterministic fake reranker.
/// </summary>
public sealed class RetrievalQualityBenchmarkTests
{
    private sealed record Item(string Id, string Text);

    private sealed record Scenario(
        string Query,
        IReadOnlyList<ScoredCandidate<Item>> Candidates,
        IReadOnlyDictionary<string, int> Grades,
        IReadOnlyDictionary<string, double> RerankScores);

    private sealed class FixtureReranker(
        IReadOnlyDictionary<string, double> scores) : IReranker
    {
        public Task<IReadOnlyList<RerankingScore>> RerankAsync(
            string query,
            IReadOnlyList<RerankingCandidate> candidates,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<RerankingScore> result = candidates
                .Select(candidate => new RerankingScore(candidate.CandidateId, scores[candidate.CandidateId]))
                .ToArray();
            return Task.FromResult(result);
        }
    }

    private static ScoredCandidate<Item> Candidate(string id) => new()
    {
        Item = new Item(id, $"Synthetic benchmark passage for {id}."),
        Score = 0.5,
        LexicalScore = 0.5,
        RecencyScore = 0.5,
        SimilarityScore = 0.5,
        Decision = RelevanceDecision.Allow,
    };

    private static IReadOnlyList<Scenario> CreateCorpus() =>
    [
        new(
            "synthetic query alpha",
            [Candidate("a1"), Candidate("a2"), Candidate("a3"), Candidate("a4")],
            new Dictionary<string, int> { ["a1"] = 0, ["a2"] = 3, ["a3"] = 2, ["a4"] = 0 },
            new Dictionary<string, double> { ["a1"] = 0.1, ["a2"] = 0.9, ["a3"] = 0.7, ["a4"] = 0.0 }),
        new(
            "synthetic query beta",
            [Candidate("b1"), Candidate("b2"), Candidate("b3"), Candidate("b4")],
            new Dictionary<string, int> { ["b1"] = 1, ["b2"] = 0, ["b3"] = 3, ["b4"] = 2 },
            new Dictionary<string, double> { ["b1"] = 0.4, ["b2"] = 0.1, ["b3"] = 0.9, ["b4"] = 0.7 }),
        new(
            "synthetic query gamma",
            [Candidate("c1"), Candidate("c2"), Candidate("c3"), Candidate("c4")],
            new Dictionary<string, int> { ["c1"] = 0, ["c2"] = 1, ["c3"] = 0, ["c4"] = 2 },
            new Dictionary<string, double> { ["c1"] = 0.1, ["c2"] = 0.6, ["c3"] = 0.0, ["c4"] = 0.9 }),
    ];

    [Fact]
    public async Task SyntheticCorpus_RerankedNdcgAndMrrDoNotRegressAgainstBaseline()
    {
        const int k = 3;
        var baselineNdcg = new List<double>();
        var rerankedNdcg = new List<double>();
        var baselineMrr = new List<double>();
        var rerankedMrr = new List<double>();
        var reportRows = new List<RetrievalBenchmarkReport.QueryComparison>();

        foreach (var scenario in CreateCorpus())
        {
            var baselineIds = scenario.Candidates.Select(candidate => candidate.Item.Id).ToArray();
            var baseline = RetrievalQualityMetrics.Calculate(baselineIds, scenario.Grades, k);

            var reranked = await RerankingPipeline.ExecuteAsync(
                new FixtureReranker(scenario.RerankScores),
                scenario.Query,
                scenario.Candidates,
                item => item.Id,
                item => item.Text,
                TimeSpan.FromSeconds(1));

            Assert.Equal(RerankingOutcome.Applied, reranked.Outcome);
            var rerankedIds = reranked.Candidates.Select(candidate => candidate.Item.Id).ToArray();
            var measured = RetrievalQualityMetrics.Calculate(rerankedIds, scenario.Grades, k);
            reportRows.Add(new RetrievalBenchmarkReport.QueryComparison(scenario.Query, baseline, measured));

            Assert.True(measured.NdcgAtK >= baseline.NdcgAtK,
                $"{scenario.Query}: NDCG@{k} regressed from {baseline.NdcgAtK:F4} to {measured.NdcgAtK:F4}.");
            Assert.True(measured.ReciprocalRank >= baseline.ReciprocalRank,
                $"{scenario.Query}: MRR regressed from {baseline.ReciprocalRank:F4} to {measured.ReciprocalRank:F4}.");

            baselineNdcg.Add(baseline.NdcgAtK);
            rerankedNdcg.Add(measured.NdcgAtK);
            baselineMrr.Add(baseline.ReciprocalRank);
            rerankedMrr.Add(measured.ReciprocalRank);
        }

        Assert.True(rerankedNdcg.Average() > baselineNdcg.Average());
        Assert.True(rerankedMrr.Average() > baselineMrr.Average());

        var report = RetrievalBenchmarkReport.Create(
            "mission-28-corpus-v1",
            "alpha|a1:0,a2:3,a3:2,a4:0;beta|b1:1,b2:0,b3:3,b4:2;gamma|c1:0,c2:1,c3:0,c4:2",
            k,
            reportRows);
        Assert.Equal(3, report.Queries.Count);
        Assert.Equal(baselineNdcg.Average(), report.BaselineAverage.NdcgAtK, 10);
        Assert.Equal(rerankedNdcg.Average(), report.RerankedAverage.NdcgAtK, 10);
        Assert.Equal(RetrievalBenchmarkReport.Serialize(report),
            RetrievalBenchmarkReport.Serialize(RetrievalBenchmarkReport.Create(
                "mission-28-corpus-v1",
                "alpha|a1:0,a2:3,a3:2,a4:0;beta|b1:1,b2:0,b3:3,b4:2;gamma|c1:0,c2:1,c3:0,c4:2",
                k,
                reportRows)));
    }

    [Fact]
    public void Metrics_PerfectRankingHasUnitNdcgRecallAndReciprocalRank()
    {
        var grades = new Dictionary<string, int>
        {
            ["high"] = 3,
            ["medium"] = 2,
            ["low"] = 1,
            ["irrelevant"] = 0,
        };

        var result = RetrievalQualityMetrics.Calculate(
            ["high", "medium", "low", "irrelevant"], grades, 3);

        Assert.Equal(1.0, result.PrecisionAtK, 10);
        Assert.Equal(1.0, result.RecallAtK, 10);
        Assert.Equal(1.0, result.ReciprocalRank, 10);
        Assert.Equal(1.0, result.NdcgAtK, 10);
    }

    [Fact]
    public void Metrics_RejectDuplicateCandidateIds()
    {
        var grades = new Dictionary<string, int> { ["a"] = 1 };

        Assert.Throws<ArgumentException>(() =>
            RetrievalQualityMetrics.Calculate(["a", "a"], grades, 2));
    }

    [Fact]
    public void Metrics_EmptyRelevantSetUsesNeutralRecallAndNdcg()
    {
        var grades = new Dictionary<string, int> { ["a"] = 0, ["b"] = 0 };

        var result = RetrievalQualityMetrics.Calculate(["a", "b"], grades, 2);

        Assert.Equal(0.0, result.PrecisionAtK);
        Assert.Equal(1.0, result.RecallAtK);
        Assert.Equal(0.0, result.ReciprocalRank);
        Assert.Equal(1.0, result.NdcgAtK);
    }
}
