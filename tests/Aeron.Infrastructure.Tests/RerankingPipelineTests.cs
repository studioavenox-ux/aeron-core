using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RerankingPipelineTests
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

    private sealed class DelegateReranker(
        Func<string, IReadOnlyList<RerankingCandidate>, CancellationToken, Task<IReadOnlyList<RerankingScore>>> run)
        : IReranker
    {
        public Task<IReadOnlyList<RerankingScore>> RerankAsync(
            string query,
            IReadOnlyList<RerankingCandidate> candidates,
            CancellationToken cancellationToken = default) =>
            run(query, candidates, cancellationToken);
    }

    [Fact]
    public async Task ExecuteAsync_OnlySendsAllowCandidates_AndReturnsOriginalObjects()
    {
        var allowedA = Candidate("a", RelevanceDecision.Allow);
        var silent = Candidate("silent", RelevanceDecision.AllowSilent);
        var blocked = Candidate("blocked", RelevanceDecision.Block);
        var allowedB = Candidate("b", RelevanceDecision.Allow);
        IReadOnlyList<ScoredCandidate<Item>> input = [allowedA, silent, blocked, allowedB];

        var reranker = new DelegateReranker((_, candidates, _) =>
        {
            Assert.Equal(new[] { "a", "b" }, candidates.Select(candidate => candidate.CandidateId));
            return Task.FromResult<IReadOnlyList<RerankingScore>>(
            [
                new("b", 0.9),
                new("a", 0.1),
            ]);
        });

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", input, item => item.Id, item => item.Text,
            TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Applied, result.Outcome);
        Assert.Equal(2, result.Candidates.Count);
        Assert.Same(allowedB, result.Candidates[0]);
        Assert.Same(allowedA, result.Candidates[1]);
        Assert.DoesNotContain(result.Candidates, item => ReferenceEquals(item, silent) || ReferenceEquals(item, blocked));
    }

    [Fact]
    public async Task ExecuteAsync_NoAllowedCandidates_DoesNotCallReranker()
    {
        var called = false;
        var reranker = new DelegateReranker((_, _, _) =>
        {
            called = true;
            return Task.FromResult<IReadOnlyList<RerankingScore>>([]);
        });

        var result = await RerankingPipeline.ExecuteAsync(
            reranker,
            "synthetic query",
            [Candidate("silent", RelevanceDecision.AllowSilent), Candidate("blocked", RelevanceDecision.Block)],
            item => item.Id,
            item => item.Text,
            TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Disabled, result.Outcome);
        Assert.Empty(result.Candidates);
        Assert.False(called);
    }

    [Fact]
    public async Task ExecuteAsync_InvalidAllowedCandidate_DisablesRerankingAndPreservesOriginalAllowedItems()
    {
        var valid = Candidate("valid", RelevanceDecision.Allow);
        var invalid = Candidate("invalid", RelevanceDecision.Allow, " ");
        var called = false;
        var reranker = new DelegateReranker((_, _, _) =>
        {
            called = true;
            return Task.FromResult<IReadOnlyList<RerankingScore>>([]);
        });

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", [valid, invalid],
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.InvalidInput, result.Outcome);
        Assert.Equal(new[] { valid, invalid }, result.Candidates);
        Assert.False(called);
    }

    [Fact]
    public async Task ExecuteAsync_InvalidProviderResponse_FallsBackToOriginalAllowedOrder()
    {
        var first = Candidate("a", RelevanceDecision.Allow);
        var second = Candidate("b", RelevanceDecision.Allow);
        var reranker = new DelegateReranker((_, _, _) =>
            Task.FromResult<IReadOnlyList<RerankingScore>>(
            [
                new("a", 0.9),
                new("unknown", 0.1),
            ]));

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", [first, second],
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Failed, result.Outcome);
        Assert.Same(first, result.Candidates[0]);
        Assert.Same(second, result.Candidates[1]);
    }

    [Fact]
    public async Task ExecuteAsync_NullRerankerReturnsAllowedCandidatesInOriginalOrder()
    {
        var allowed = Candidate("a", RelevanceDecision.Allow);
        var blocked = Candidate("b", RelevanceDecision.Block);

        var result = await RerankingPipeline.ExecuteAsync(
            null, "synthetic query", [allowed, blocked],
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Disabled, result.Outcome);
        Assert.Single(result.Candidates);
        Assert.Same(allowed, result.Candidates[0]);
    }

    [Fact]
    public async Task ExecuteAsync_CallerCancellationPropagates()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            RerankingPipeline.ExecuteAsync(
                null, "synthetic query", [Candidate("a", RelevanceDecision.Allow)],
                item => item.Id, item => item.Text, TimeSpan.FromSeconds(1), source.Token));
    }
}
