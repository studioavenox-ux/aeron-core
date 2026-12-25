using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RerankingCandidateSetTests
{
    private sealed record Item(string Id, string Text);

    private static ScoredCandidate<Item> Candidate(
        string id,
        RelevanceDecision decision,
        string? text = null) =>
        new()
        {
            Item = new Item(id, text ?? $"Synthetic passage {id}."),
            Score = 1,
            Decision = decision,
        };

    [Fact]
    public void Create_ExposesOnlyCandidatesAlreadyAllowedByRelevanceGate()
    {
        var source = new[]
        {
            Candidate("allowed", RelevanceDecision.Allow),
            Candidate("silent", RelevanceDecision.AllowSilent),
            Candidate("blocked", RelevanceDecision.Block),
        };

        var set = RerankingCandidateSet<Item>.Create(source, item => item.Id, item => item.Text);

        Assert.True(set.IsValid);
        var candidate = Assert.Single(set.Candidates);
        Assert.Equal("allowed", candidate.CandidateId);
    }

    [Fact]
    public void ApplyOrder_ReordersOriginalScoredItems_WithoutTrustingReturnedText()
    {
        var first = Candidate("a", RelevanceDecision.Allow, "Original A");
        var second = Candidate("b", RelevanceDecision.Allow, "Original B");
        var set = RerankingCandidateSet<Item>.Create([first, second], item => item.Id, item => item.Text);

        var result = set.ApplyOrder(
        [
            new RerankingCandidate("b", "Untrusted replacement B"),
            new RerankingCandidate("a", "Untrusted replacement A"),
        ]);

        Assert.Same(second, result[0]);
        Assert.Same(first, result[1]);
        Assert.Equal("Original B", result[0].Item.Text);
        Assert.Equal(RelevanceDecision.Allow, result[0].Decision);
    }

    [Fact]
    public void ApplyOrder_IncompleteOrUnknownPermutation_FallsBackToOriginalAllowedOrder()
    {
        var first = Candidate("a", RelevanceDecision.Allow);
        var second = Candidate("b", RelevanceDecision.Allow);
        var set = RerankingCandidateSet<Item>.Create([first, second], item => item.Id, item => item.Text);

        var result = set.ApplyOrder([new RerankingCandidate("unknown", "Synthetic")]);

        Assert.Same(first, result[0]);
        Assert.Same(second, result[1]);
    }

    [Fact]
    public void Create_DuplicateAllowedIdentity_DisablesRerankingForTheSet()
    {
        var source = new[]
        {
            Candidate("duplicate", RelevanceDecision.Allow),
            Candidate("duplicate", RelevanceDecision.Allow),
        };

        var set = RerankingCandidateSet<Item>.Create(source, item => item.Id, item => item.Text);

        Assert.False(set.IsValid);
        Assert.Empty(set.Candidates);
        Assert.Equal(source, set.ApplyOrder([]));
    }

    [Fact]
    public void Create_EmptyAllowedSet_IsValidAndEmpty()
    {
        var set = RerankingCandidateSet<Item>.Create(
            [Candidate("blocked", RelevanceDecision.Block)],
            item => item.Id,
            item => item.Text);

        Assert.True(set.IsValid);
        Assert.Empty(set.Candidates);
        Assert.Empty(set.ApplyOrder([]));
    }

    [Fact]
    public void Create_CapsSubmittedCandidatesAtFifty_AndPreservesRemainderOrder()
    {
        var source = Enumerable.Range(0, 51)
            .Select(index => Candidate($"id-{index}", RelevanceDecision.Allow))
            .ToArray();
        var set = RerankingCandidateSet<Item>.Create(source, item => item.Id, item => item.Text);

        Assert.Equal(50, set.Candidates.Count);

        var reversed = set.Candidates.Reverse().ToArray();
        var result = set.ApplyOrder(reversed);

        Assert.Equal("id-49", result[0].Item.Id);
        Assert.Equal("id-0", result[49].Item.Id);
        Assert.Equal("id-50", result[50].Item.Id);
    }

    [Fact]
    public void Create_InvalidAllowedContent_DisablesRerankingWithoutDroppingAllowedItems()
    {
        var source = new[]
        {
            Candidate("valid", RelevanceDecision.Allow),
            Candidate("invalid", RelevanceDecision.Allow, " "),
        };

        var set = RerankingCandidateSet<Item>.Create(source, item => item.Id, item => item.Text);

        Assert.False(set.IsValid);
        Assert.Empty(set.Candidates);
        Assert.Equal(source, set.ApplyOrder([]));
    }
}
