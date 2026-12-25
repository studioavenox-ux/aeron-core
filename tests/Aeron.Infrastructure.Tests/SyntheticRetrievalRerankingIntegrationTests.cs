using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

/// <summary>
/// Synthetic end-to-end contract tests for the retrieval-to-reranking boundary.
/// No user memory, persistence, provider, network, or production registration is used.
/// </summary>
public sealed class SyntheticRetrievalRerankingIntegrationTests
{
    private sealed record SyntheticMemory(string Id, string Text, string Provenance);

    private static ScoredCandidate<SyntheticMemory> Candidate(
        string id,
        RelevanceDecision decision = RelevanceDecision.Allow) =>
        new()
        {
            Item = new SyntheticMemory(id, $"Synthetic memory passage {id}.", $"synthetic://{id}"),
            Score = 0.5,
            LexicalScore = 0.5,
            RecencyScore = 0.5,
            SimilarityScore = 0,
            Decision = decision,
        };

    private sealed class FakeReranker(
        Func<string, IReadOnlyList<RerankingCandidate>, CancellationToken, Task<IReadOnlyList<RerankingScore>>> execute)
        : IReranker
    {
        public Task<IReadOnlyList<RerankingScore>> RerankAsync(
            string query,
            IReadOnlyList<RerankingCandidate> candidates,
            CancellationToken cancellationToken = default) =>
            execute(query, candidates, cancellationToken);
    }

    [Fact]
    public async Task FullFlow_UsesOnlyAllowedSyntheticMemories_AndMapsBackToOriginalRecords()
    {
        var first = Candidate("memory-a");
        var silent = Candidate("memory-silent", RelevanceDecision.AllowSilent);
        var blocked = Candidate("memory-blocked", RelevanceDecision.Block);
        var second = Candidate("memory-b");
        var third = Candidate("memory-c");
        IReadOnlyList<ScoredCandidate<SyntheticMemory>> retrievalOutput =
            [first, silent, blocked, second, third];

        var reranker = new FakeReranker((query, submitted, _) =>
        {
            Assert.Equal("synthetic retrieval query", query);
            Assert.Equal(new[] { "memory-a", "memory-b", "memory-c" },
                submitted.Select(candidate => candidate.CandidateId));
            Assert.All(submitted, candidate => Assert.StartsWith("Synthetic memory passage", candidate.Content));
            return Task.FromResult<IReadOnlyList<RerankingScore>>(
            [
                new("memory-c", 0.99),
                new("memory-a", 0.75),
                new("memory-b", 0.10),
            ]);
        });

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic retrieval query", retrievalOutput,
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Applied, result.Outcome);
        Assert.Equal(new[] { "memory-c", "memory-a", "memory-b" },
            result.Candidates.Select(candidate => candidate.Item.Id));
        Assert.Same(third, result.Candidates[0]);
        Assert.Same(first, result.Candidates[1]);
        Assert.Same(second, result.Candidates[2]);
        Assert.DoesNotContain(result.Candidates, candidate =>
            candidate.Item.Id is "memory-silent" or "memory-blocked");
        Assert.All(result.Candidates, candidate =>
            Assert.StartsWith("synthetic://", candidate.Item.Provenance));
    }

    [Fact]
    public async Task FullFlow_EnforcesFiftyItemSubmissionCap_AndKeepsRemainderStable()
    {
        var input = Enumerable.Range(0, 53).Select(index => Candidate($"memory-{index:D2}")).ToArray();
        var reranker = new FakeReranker((_, submitted, _) =>
        {
            Assert.Equal(50, submitted.Count);
            Assert.Equal("memory-00", submitted[0].CandidateId);
            Assert.Equal("memory-49", submitted[^1].CandidateId);
            return Task.FromResult<IReadOnlyList<RerankingScore>>(
                submitted.Reverse().Select((candidate, index) =>
                    new RerankingScore(candidate.CandidateId, 1.0 - index / 100.0)).ToArray());
        });

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", input,
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Applied, result.Outcome);
        Assert.Equal(53, result.Candidates.Count);
        Assert.Equal(new[] { "memory-52", "memory-51", "memory-50" },
            result.Candidates.TakeLast(3).Select(candidate => candidate.Item.Id));
        Assert.Equal(50, result.Candidates.Take(50).Select(candidate => candidate.Item.Id).Distinct().Count());
    }

    [Fact]
    public async Task FullFlow_TimeoutReturnsOriginalAllowedOrder()
    {
        var input = new[] { Candidate("a"), Candidate("b") };
        var reranker = new FakeReranker(async (_, _, _) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, CancellationToken.None);
            return [];
        });

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", input,
            item => item.Id, item => item.Text, TimeSpan.FromMilliseconds(25));

        Assert.Equal(RerankingOutcome.TimedOut, result.Outcome);
        Assert.Equal(new[] { "a", "b" }, result.Candidates.Select(candidate => candidate.Item.Id));
        Assert.Same(input[0], result.Candidates[0]);
        Assert.Same(input[1], result.Candidates[1]);
    }

    [Fact]
    public async Task FullFlow_RerankerFailureFallsBackWithoutChangingMemoryRecords()
    {
        var input = new[] { Candidate("a"), Candidate("b") };
        var reranker = new FakeReranker((_, _, _) =>
            Task.FromException<IReadOnlyList<RerankingScore>>(new InvalidOperationException("synthetic failure")));

        var result = await RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", input,
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Failed, result.Outcome);
        Assert.Same(input[0], result.Candidates[0]);
        Assert.Same(input[1], result.Candidates[1]);
        Assert.Equal("synthetic://a", result.Candidates[0].Item.Provenance);
        Assert.Equal("Synthetic memory passage b.", result.Candidates[1].Item.Text);
    }

    [Fact]
    public async Task FullFlow_DisabledRerankerStillReturnsOnlyAllowedCandidates()
    {
        var allowed = Candidate("allowed");
        var silent = Candidate("silent", RelevanceDecision.AllowSilent);
        var blocked = Candidate("blocked", RelevanceDecision.Block);

        var result = await RerankingPipeline.ExecuteAsync(
            null, "synthetic query", [allowed, silent, blocked],
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Disabled, result.Outcome);
        Assert.Single(result.Candidates);
        Assert.Same(allowed, result.Candidates[0]);
    }

    [Fact]
    public async Task FullFlow_CallerCancellationPropagates()
    {
        using var cancellation = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reranker = new FakeReranker(async (_, _, _) =>
        {
            entered.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, CancellationToken.None);
            return [];
        });

        var pending = RerankingPipeline.ExecuteAsync(
            reranker, "synthetic query", [Candidate("a")],
            item => item.Id, item => item.Text, TimeSpan.FromSeconds(5), cancellation.Token);

        await entered.Task.WaitAsync(TimeSpan.FromSeconds(1));
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }
}
