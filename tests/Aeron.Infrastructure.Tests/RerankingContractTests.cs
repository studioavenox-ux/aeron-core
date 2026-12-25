using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RerankingContractTests
{
    private static IReadOnlyList<RerankingCandidate> Candidates =>
    [
        new("candidate-a", "Synthetic passage about astronomy."),
        new("candidate-b", "Synthetic passage about botany."),
    ];

    [Fact]
    public void CandidateValidation_AcceptsBoundedUniqueSyntheticCandidates()
    {
        Assert.True(RerankingContract.TryValidateCandidates(
            "Which passage discusses astronomy?", Candidates, out var error));
        Assert.Equal(string.Empty, error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CandidateValidation_RejectsEmptyQuery(string? query)
    {
        Assert.False(RerankingContract.TryValidateCandidates(query, Candidates, out var error));
        Assert.Equal("RERANK_QUERY_INVALID", error);
    }

    [Fact]
    public void CandidateValidation_RejectsDuplicateIds()
    {
        var candidates = new[]
        {
            new RerankingCandidate("same", "First synthetic passage."),
            new RerankingCandidate("same", "Second synthetic passage."),
        };

        Assert.False(RerankingContract.TryValidateCandidates("query", candidates, out var error));
        Assert.Equal("RERANK_CANDIDATES_INVALID", error);
    }

    [Fact]
    public void CandidateValidation_RejectsEmptyTextAndMoreThanFiftyCandidates()
    {
        Assert.False(RerankingContract.TryValidateCandidates(
            "query", [new RerankingCandidate("id", " ")], out _));

        var oversized = Enumerable.Range(0, RerankingContract.MaxCandidates + 1)
            .Select(i => new RerankingCandidate($"id-{i}", "Synthetic passage."))
            .ToArray();

        Assert.False(RerankingContract.TryValidateCandidates("query", oversized, out var error));
        Assert.Equal("RERANK_CANDIDATES_INVALID", error);
    }

    [Fact]
    public void ScoreValidation_AcceptsExactMappingRegardlessOfResponseOrder()
    {
        var scores = new[]
        {
            new RerankingScore("candidate-b", 0.25),
            new RerankingScore("candidate-a", 1.75),
        };

        Assert.True(RerankingContract.TryValidateScores(
            Candidates, scores, out var validated, out var error));

        Assert.Equal(string.Empty, error);
        Assert.Equal(1.75, validated["candidate-a"]);
        Assert.Equal(0.25, validated["candidate-b"]);
    }

    [Fact]
    public void ScoreValidation_RejectsMissingCandidate()
    {
        var scores = new[] { new RerankingScore("candidate-a", 0.5) };

        Assert.False(RerankingContract.TryValidateScores(
            Candidates, scores, out _, out var error));
        Assert.Equal("RERANK_RESPONSE_INVALID", error);
    }

    [Fact]
    public void ScoreValidation_RejectsDuplicateAndUnknownIds()
    {
        var duplicate = new[]
        {
            new RerankingScore("candidate-a", 0.5),
            new RerankingScore("candidate-a", 0.4),
        };
        var unknown = new[]
        {
            new RerankingScore("candidate-a", 0.5),
            new RerankingScore("not-in-request", 0.4),
        };

        Assert.False(RerankingContract.TryValidateScores(Candidates, duplicate, out _, out _));
        Assert.False(RerankingContract.TryValidateScores(Candidates, unknown, out _, out _));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void ScoreValidation_RejectsNonFiniteScores(double invalidScore)
    {
        var scores = new[]
        {
            new RerankingScore("candidate-a", invalidScore),
            new RerankingScore("candidate-b", 0.1),
        };

        Assert.False(RerankingContract.TryValidateScores(
            Candidates, scores, out _, out var error));
        Assert.Equal("RERANK_RESPONSE_INVALID", error);
    }

    [Fact]
    public void ScoreValidation_DoesNotReplaceOrMutateOriginalCandidateContent()
    {
        var original = Candidates[0];
        var scores = new[]
        {
            new RerankingScore("candidate-a", 0.9),
            new RerankingScore("candidate-b", 0.1),
        };

        Assert.True(RerankingContract.TryValidateScores(Candidates, scores, out _, out _));
        Assert.Equal("Synthetic passage about astronomy.", original.Text);
    }
}
