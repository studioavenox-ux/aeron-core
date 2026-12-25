using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RerankingExecutorTests
{
    private static readonly IReadOnlyList<RerankingCandidate> Candidates =
    [
        new("candidate-a", "Synthetic astronomy passage."),
        new("candidate-b", "Synthetic botany passage."),
    ];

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
    public async Task NullReranker_ReturnsOriginalOrderAsDisabled()
    {
        var result = await RerankingExecutor.ExecuteAsync(
            null, "synthetic query", Candidates, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Disabled, result.Outcome);
        Assert.Equal(Candidates.Select(c => c.CandidateId), result.Candidates.Select(c => c.CandidateId));
    }

    [Fact]
    public async Task ValidScores_ReorderCandidatesWithoutChangingTheirContent()
    {
        var reranker = new DelegateReranker((_, _, _) =>
            Task.FromResult<IReadOnlyList<RerankingScore>>(
            [
                new("candidate-b", 0.9),
                new("candidate-a", 0.2),
            ]));

        var result = await RerankingExecutor.ExecuteAsync(
            reranker, "synthetic query", Candidates, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Applied, result.Outcome);
        Assert.Equal("candidate-b", result.Candidates[0].CandidateId);
        Assert.Equal("Synthetic botany passage.", result.Candidates[0].Text);
        Assert.Equal("Synthetic astronomy passage.", Candidates[0].Text);
    }

    [Fact]
    public async Task InvalidProviderResponse_FallsBackToOriginalOrder()
    {
        var reranker = new DelegateReranker((_, _, _) =>
            Task.FromResult<IReadOnlyList<RerankingScore>>(
            [
                new("candidate-a", 0.9),
                new("unknown-id", 0.1),
            ]));

        var result = await RerankingExecutor.ExecuteAsync(
            reranker, "synthetic query", Candidates, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Failed, result.Outcome);
        Assert.Equal(Candidates.Select(c => c.CandidateId), result.Candidates.Select(c => c.CandidateId));
    }

    [Fact]
    public async Task ProviderException_FallsBackToOriginalOrder()
    {
        var reranker = new DelegateReranker((_, _, _) =>
            Task.FromException<IReadOnlyList<RerankingScore>>(new InvalidOperationException("synthetic failure")));

        var result = await RerankingExecutor.ExecuteAsync(
            reranker, "synthetic query", Candidates, TimeSpan.FromSeconds(1));

        Assert.Equal(RerankingOutcome.Failed, result.Outcome);
        Assert.Equal(Candidates.Select(c => c.CandidateId), result.Candidates.Select(c => c.CandidateId));
    }

    [Fact]
    public async Task NonCooperativeReranker_IsBoundedByHardTimeout()
    {
        var neverCompletes = new TaskCompletionSource<IReadOnlyList<RerankingScore>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var reranker = new DelegateReranker((_, _, _) => neverCompletes.Task);

        var result = await RerankingExecutor.ExecuteAsync(
            reranker, "synthetic query", Candidates, TimeSpan.FromMilliseconds(20));

        Assert.Equal(RerankingOutcome.TimedOut, result.Outcome);
        Assert.Equal(Candidates.Select(c => c.CandidateId), result.Candidates.Select(c => c.CandidateId));
    }

    [Fact]
    public async Task CallerCancellation_IsPropagatedRatherThanSilentlyFallback()
    {
        using var source = new CancellationTokenSource();
        var reranker = new DelegateReranker(async (_, _, token) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
            return Array.Empty<RerankingScore>();
        });

        source.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            RerankingExecutor.ExecuteAsync(
                reranker, "synthetic query", Candidates, TimeSpan.FromSeconds(1), source.Token));
    }

    [Fact]
    public async Task InvalidTimeout_IsRejectedWithoutCallingReranker()
    {
        var called = false;
        var reranker = new DelegateReranker((_, _, _) =>
        {
            called = true;
            return Task.FromResult<IReadOnlyList<RerankingScore>>([]);
        });

        var result = await RerankingExecutor.ExecuteAsync(
            reranker, "synthetic query", Candidates, TimeSpan.Zero);

        Assert.Equal(RerankingOutcome.InvalidInput, result.Outcome);
        Assert.False(called);
        Assert.Equal(Candidates.Select(c => c.CandidateId), result.Candidates.Select(c => c.CandidateId));
    }
}
