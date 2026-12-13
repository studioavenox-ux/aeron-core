using Aeron.Contracts;
using Aeron.Core.Inference;
using Xunit;

namespace Aeron.Core.Tests.Inference;

public sealed class FreeModelSchedulerTests
{
    private static readonly DateTimeOffset BaselineUtc =
        new(2026, 12, 13, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Scheduler_SelectsOnlyApprovedConnectedAndCurrentFreeRoutes()
    {
        var pool = NewPool("shared-pool");
        var valid = NewRoute("provider-a", "model-valid", "shared-pool");
        var pending = NewRoute(
            "provider-b",
            "model-pending",
            "shared-pool",
            approval: FreeRouteApprovalStatus.PendingReview);
        var disconnected = NewRoute(
            "provider-c",
            "model-disconnected",
            "shared-pool",
            connection: ProviderRouteConnectionState.Disconnected);
        var stale = NewRoute(
            "provider-d",
            "model-stale",
            "shared-pool",
            evidence: CatalogEvidenceStatus.Stale);

        var scheduler = NewScheduler([pool], [pending, disconnected, stale, valid], new TestClock(BaselineUtc));

        var result = scheduler.TrySelect(Requirements(), "request-1");

        Assert.True(result.IsSuccess);
        Assert.Equal("provider-a", result.Selection!.Route.ProviderId);
        Assert.Equal("model-valid", result.Selection.Route.ModelId);
    }

    [Fact]
    public void Scheduler_RejectsRoutesThatDoNotMeetCapabilityOrContextRequirements()
    {
        var pool = NewPool("pool");
        var route = NewRoute(
            "provider",
            "coding-model",
            "pool",
            capabilities: [InferenceCapability.Coding],
            maxContextTokens: 2048);
        var scheduler = NewScheduler([pool], [route], new TestClock(BaselineUtc));
        var requirements = new InferenceTaskRequirements(
            [InferenceCapability.GeneralChat],
            requiredContextTokens: 4096,
            maximumReservationTokens: 100);

        var result = scheduler.TrySelect(requirements, "request-1");

        Assert.False(result.IsSuccess);
        Assert.Equal(
            FreeRouteSelectionFailureReason.NoRouteMatchesTaskRequirements,
            result.FailureReason);
    }

    [Fact]
    public void SharedQuotaPool_PreventsTwoModelIdsFromOverbookingTheSameMonthlyAllowance()
    {
        var pool = NewPool("shared-pool", monthlyLimit: 100);
        var routes = new[]
        {
            NewRoute("provider", "model-a", "shared-pool"),
            NewRoute("provider", "model-b", "shared-pool", priority: 1)
        };
        var ledger = new InMemoryInferenceUsageLedger();
        var scheduler = NewScheduler([pool], routes, new TestClock(BaselineUtc), ledger);

        var first = scheduler.TrySelect(Requirements(maximumTokens: 60), "request-1");
        var second = scheduler.TrySelect(Requirements(maximumTokens: 50), "request-2");

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        Assert.Equal(FreeRouteSelectionFailureReason.QuotaOrRateLimitUnavailable, second.FailureReason);
        Assert.Equal(60, ledger.GetSnapshot("shared-pool", BaselineUtc).ReservedTokens);
    }

    [Fact]
    public void Ledger_CountsFailedAttemptConsumptionButOnlySuccessfulResponsesTowardUsefulTokens()
    {
        var pool = NewPool("pool", monthlyLimit: 1000);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var failedSelection = scheduler.TrySelect(Requirements(), "failed-request");
        Assert.True(failedSelection.IsSuccess);
        ledger.CompleteReservation(
            failedSelection.Selection!.ReservationId,
            NewAttempt(
                "provider",
                "model",
                "pool",
                "attempt-failed",
                BaselineUtc,
                isSuccessful: false,
                new ProviderReportedTokenUsage(20, 5)));

        var successfulSelection = scheduler.TrySelect(Requirements(), "successful-request");
        Assert.True(successfulSelection.IsSuccess);
        ledger.CompleteReservation(
            successfulSelection.Selection!.ReservationId,
            NewAttempt(
                "provider",
                "model",
                "pool",
                "attempt-success",
                BaselineUtc.AddSeconds(2),
                isSuccessful: true,
                new ProviderReportedTokenUsage(10, 20)));

        var snapshot = ledger.GetSnapshot("pool", BaselineUtc);

        Assert.Equal(30, snapshot.SuccessfulTokens);
        Assert.Equal(55, snapshot.ProviderReportedConsumedTokens);
        Assert.Equal(1, snapshot.SuccessfulResponses);
    }

    [Fact]
    public void CachedInputTokens_AreIncludedOnlyOnceInProviderReportedTotals()
    {
        var usage = new ProviderReportedTokenUsage(
            inputTokens: 100,
            outputTokens: 50,
            cachedInputTokens: 80,
            reportedTotalTokens: 150);

        Assert.Equal(100, usage.InputTokens);
        Assert.Equal(80, usage.CachedInputTokens);
        Assert.Equal(150, usage.TotalTokens);
    }

    [Fact]
    public void MissingProviderUsage_IsRecordedAsUnknownAndBlocksDocumentedMonthlyQuota()
    {
        var pool = NewPool("pool", monthlyLimit: 1000);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var selection = scheduler.TrySelect(Requirements(), "request-1");
        Assert.True(selection.IsSuccess);
        ledger.CompleteReservation(
            selection.Selection!.ReservationId,
            NewAttempt("provider", "model", "pool", "attempt-1", BaselineUtc, true, usage: null));

        var snapshot = ledger.GetSnapshot("pool", BaselineUtc);
        var nextSelection = scheduler.TrySelect(Requirements(), "request-2");

        Assert.Equal(1, snapshot.UnknownUsageResponses);
        Assert.True(snapshot.RequiresQuotaReconciliation);
        Assert.Equal(0, snapshot.SuccessfulTokens);
        Assert.False(nextSelection.IsSuccess);
        Assert.Equal(FreeRouteSelectionFailureReason.QuotaOrRateLimitUnavailable, nextSelection.FailureReason);
    }

    [Fact]
    public void Scheduler_EnforcesRequestTokenAndConcurrencyLimitsWithRollingMinuteWindow()
    {
        var pool = NewPool(
            "pool",
            monthlyLimit: 1000,
            requestsPerMinute: 1,
            tokensPerMinute: 100,
            maxConcurrent: 1);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var first = scheduler.TrySelect(Requirements(maximumTokens: 80), "request-1");
        var blockedWhileReserved = scheduler.TrySelect(Requirements(maximumTokens: 10), "request-2");

        Assert.True(first.IsSuccess);
        Assert.False(blockedWhileReserved.IsSuccess);

        ledger.CompleteReservation(
            first.Selection!.ReservationId,
            NewAttempt(
                "provider",
                "model",
                "pool",
                "attempt-1",
                BaselineUtc,
                isSuccessful: true,
                new ProviderReportedTokenUsage(40, 30)));

        var blockedByRollingMinute = scheduler.TrySelect(Requirements(maximumTokens: 10), "request-3");
        Assert.False(blockedByRollingMinute.IsSuccess);

        clock.UtcNow = BaselineUtc.AddSeconds(61);
        var availableAfterWindow = scheduler.TrySelect(Requirements(maximumTokens: 80), "request-4");

        Assert.True(availableAfterWindow.IsSuccess);
    }

    [Fact]
    public void DuplicateProviderAttempt_IsIdempotentAndDoesNotDoubleCount()
    {
        var pool = NewPool("pool", monthlyLimit: 1000);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var first = scheduler.TrySelect(Requirements(), "request-1");
        Assert.True(first.IsSuccess);
        var attempt = NewAttempt(
            "provider",
            "model",
            "pool",
            "same-attempt",
            BaselineUtc,
            isSuccessful: true,
            new ProviderReportedTokenUsage(5, 5));
        Assert.Equal(
            UsageCompletionResult.Recorded,
            ledger.CompleteReservation(first.Selection!.ReservationId, attempt));

        // Simulate the original completion result being lost by the caller.
        Assert.Equal(
            UsageCompletionResult.Duplicate,
            ledger.CompleteReservation(first.Selection.ReservationId, attempt));

        var second = scheduler.TrySelect(Requirements(), "request-2");
        Assert.True(second.IsSuccess);
        Assert.Equal(
            UsageCompletionResult.Duplicate,
            ledger.CompleteReservation(second.Selection!.ReservationId, attempt));

        var snapshot = ledger.GetSnapshot("pool", BaselineUtc);
        Assert.Equal(10, snapshot.SuccessfulTokens);
        Assert.Equal(1, snapshot.SuccessfulResponses);
        Assert.Equal(0, snapshot.ReservedTokens);
    }

    [Fact]
    public void CancelledReservation_ReleasesMonthlyQuotaCapacity()
    {
        var pool = NewPool("pool", monthlyLimit: 100);
        var ledger = new InMemoryInferenceUsageLedger();
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], new TestClock(BaselineUtc), ledger);

        var first = scheduler.TrySelect(Requirements(maximumTokens: 80), "request-1");
        Assert.True(first.IsSuccess);
        Assert.True(scheduler.CancelSelection(first.Selection!));

        var next = scheduler.TrySelect(Requirements(maximumTokens: 80), "request-2");

        Assert.True(next.IsSuccess);
        Assert.Equal(80, ledger.GetSnapshot("pool", BaselineUtc).ReservedTokens);
    }

    [Fact]
    public void Ledger_RejectsCompletionFromAProviderOrModelDifferentFromTheReservedRoute()
    {
        var pool = NewPool("pool", monthlyLimit: 1000);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var selection = scheduler.TrySelect(Requirements(), "request-1");
        Assert.True(selection.IsSuccess);

        var mismatchedAttempt = NewAttempt(
            "different-provider",
            "different-model",
            "pool",
            "attempt-1",
            BaselineUtc,
            isSuccessful: true,
            new ProviderReportedTokenUsage(10, 10));

        var selected = selection.Selection!;
        Assert.Throws<InvalidOperationException>(
            () => ledger.CompleteReservation(selected.ReservationId, mismatchedAttempt));
        Assert.Equal(100, ledger.GetSnapshot("pool", BaselineUtc).ReservedTokens);

        var correctAttempt = NewAttempt(
            "provider",
            "model",
            "pool",
            "attempt-1",
            BaselineUtc,
            isSuccessful: true,
            new ProviderReportedTokenUsage(10, 10));
        ledger.CompleteReservation(selected.ReservationId, correctAttempt);

        Assert.Equal(20, ledger.GetSnapshot("pool", BaselineUtc).SuccessfulTokens);
    }

    [Fact]
    public void UnquantifiedPool_IsSelectableButNeverPresentedAsHavingPublishedMonthlyCapacity()
    {
        var pool = NewPool("uncapped-pool", monthlyLimit: null);
        var scheduler = NewScheduler(
            [pool],
            [NewRoute("provider", "model", "uncapped-pool")],
            new TestClock(BaselineUtc));

        var result = scheduler.TrySelect(Requirements(), "request-1");

        Assert.True(result.IsSuccess);
        Assert.True(result.Selection!.MonthlyQuotaIsUnquantified);
    }

    [Fact]
    public void PoolConcurrencyLimit_RejectsReservationsUntilOneCompletesOrIsCancelled()
    {
        var pool = NewPool("pool", monthlyLimit: null, maxConcurrent: 1);
        var route = NewRoute("provider", "model", "pool");
        var ledger = new InMemoryInferenceUsageLedger();

        Assert.True(ledger.TryReserve(
            "concurrent-1",
            route,
            pool,
            10,
            InferenceOperationCategory.Generation,
            BaselineUtc));

        Assert.False(ledger.TryReserve(
            "concurrent-2",
            route,
            pool,
            10,
            InferenceOperationCategory.Generation,
            BaselineUtc.AddSeconds(1)));

        Assert.True(ledger.CancelReservation("concurrent-1"));
        Assert.True(ledger.TryReserve(
            "concurrent-3",
            route,
            pool,
            10,
            InferenceOperationCategory.Generation,
            BaselineUtc.AddSeconds(2)));
    }

    [Fact]
    public void PreRolloverReservation_IsCountedAgainstNewMonthUntilOutcomeIsKnown()
    {
        var start = new DateTimeOffset(2026, 12, 31, 23, 59, 30, TimeSpan.Zero);
        var completed = new DateTimeOffset(2027, 1, 1, 0, 0, 5, TimeSpan.Zero);
        var pool = NewPool("pool", monthlyLimit: 100);
        var route = NewRoute("provider", "model", "pool");
        var ledger = new InMemoryInferenceUsageLedger();

        Assert.True(ledger.TryReserve(
            "december-pending",
            route,
            pool,
            80,
            InferenceOperationCategory.Generation,
            start));

        var clock = new TestClock(completed);
        var scheduler = NewScheduler([pool], [route], clock, ledger);
        var blocked = scheduler.TrySelect(Requirements(maximumTokens: 30), "january-request-1");

        Assert.False(blocked.IsSuccess);
        Assert.Equal(80, ledger.GetSnapshot("pool", completed).ReservedTokens);

        Assert.Equal(
            UsageCompletionResult.Recorded,
            ledger.CompleteReservation(
                "december-pending",
                NewAttempt(
                    "provider",
                    "model",
                    "pool",
                    "completed-in-january",
                    completed,
                    isSuccessful: true,
                    new ProviderReportedTokenUsage(40, 30))));

        Assert.Equal(70, ledger.GetSnapshot("pool", completed).ProviderReportedConsumedTokens);
        var allowed = scheduler.TrySelect(Requirements(maximumTokens: 30), "january-request-2");

        Assert.True(allowed.IsSuccess);
        Assert.Equal(30, ledger.GetSnapshot("pool", completed).ReservedTokens);
    }

    [Fact]
    public void AttemptCompletedAcrossMonthBoundary_IsAccountedInProviderResponseMonth()
    {
        var start = new DateTimeOffset(2026, 12, 31, 23, 59, 30, TimeSpan.Zero);
        var completed = new DateTimeOffset(2027, 1, 1, 0, 0, 5, TimeSpan.Zero);
        var pool = NewPool("pool", monthlyLimit: 1000);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(start);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var selection = scheduler.TrySelect(Requirements(), "request-1");
        Assert.True(selection.IsSuccess);
        ledger.CompleteReservation(
            selection.Selection!.ReservationId,
            NewAttempt(
                "provider",
                "model",
                "pool",
                "attempt-after-midnight",
                completed,
                isSuccessful: true,
                new ProviderReportedTokenUsage(20, 10)));

        Assert.Equal(0, ledger.GetSnapshot("pool", start).ReservedTokens);
        Assert.Equal(30, ledger.GetSnapshot("pool", completed).SuccessfulTokens);
    }

    [Fact]
    public void Ledger_SeparatesOperationCategoriesAndPreservesProcessLifetimeAcrossMonthRollover()
    {
        var pool = NewPool("pool", monthlyLimit: 10_000);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var retrieval = scheduler.TrySelect(
            Requirements(operationCategory: InferenceOperationCategory.Retrieval),
            "retrieval-request");
        Assert.True(retrieval.IsSuccess);
        ledger.CompleteReservation(
            retrieval.Selection!.ReservationId,
            NewAttempt(
                "provider", "model", "pool", "retrieval-attempt", BaselineUtc, true,
                new ProviderReportedTokenUsage(8, 2),
                InferenceOperationCategory.Retrieval));

        var generation = scheduler.TrySelect(Requirements(), "generation-request");
        Assert.True(generation.IsSuccess);
        ledger.CompleteReservation(
            generation.Selection!.ReservationId,
            NewAttempt(
                "provider", "model", "pool", "generation-attempt", BaselineUtc.AddSeconds(1), true,
                new ProviderReportedTokenUsage(10, 5)));

        var december = ledger.GetSnapshot("pool", BaselineUtc);
        Assert.Equal(15, december.SuccessfulTokens);
        Assert.Equal(
            10,
            december.OperationBreakdown.Single(x =>
                x.OperationCategory == InferenceOperationCategory.Retrieval).SuccessfulTokens);
        Assert.Equal(15, december.ProcessLifetimeSuccessfulGenerationTokens);

        clock.UtcNow = new DateTimeOffset(2027, 1, 1, 0, 0, 1, TimeSpan.Zero);
        var january = ledger.GetSnapshot("pool", clock.UtcNow);

        Assert.Equal(0, january.SuccessfulTokens);
        Assert.Equal(15, january.ProcessLifetimeSuccessfulGenerationTokens);
        Assert.True(january.MonthlySnapshotAvailable);

        var nextGeneration = scheduler.TrySelect(Requirements(), "january-generation");
        Assert.True(nextGeneration.IsSuccess);
        ledger.CompleteReservation(
            nextGeneration.Selection!.ReservationId,
            NewAttempt(
                "provider", "model", "pool", "january-attempt", clock.UtcNow, true,
                new ProviderReportedTokenUsage(2, 3)));

        var updatedJanuary = ledger.GetSnapshot("pool", clock.UtcNow);
        Assert.Equal(5, updatedJanuary.SuccessfulTokens);
        Assert.Equal(20, updatedJanuary.ProcessLifetimeSuccessfulGenerationTokens);
    }

    [Fact]
    public void Ledger_RejectsAttemptWithOperationCategoryDifferentFromReservation()
    {
        var pool = NewPool("pool");
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);

        var selected = scheduler.TrySelect(
            Requirements(operationCategory: InferenceOperationCategory.Reranking),
            "rerank-request");
        Assert.True(selected.IsSuccess);

        var wrongCategory = NewAttempt(
            "provider", "model", "pool", "attempt-1", BaselineUtc, true,
            new ProviderReportedTokenUsage(5, 5),
            InferenceOperationCategory.Generation);

        Assert.Throws<InvalidOperationException>(() =>
            ledger.CompleteReservation(selected.Selection!.ReservationId, wrongCategory));
        Assert.Equal(100, ledger.GetSnapshot("pool", BaselineUtc).ReservedTokens);
    }

    [Fact]
    public void Ledger_BoundsActiveReservationsGloballyAndPerProvider()
    {
        var pool = NewPool("pool", monthlyLimit: null);
        var ledger = new InMemoryInferenceUsageLedger();

        for (var index = 0; index < InMemoryInferenceUsageLedger.MaximumActiveReservations; index++)
        {
            var route = NewRoute($"provider-{index}", "model", "pool");
            Assert.True(ledger.TryReserve(
                $"global-{index}", route, pool, 1, InferenceOperationCategory.Generation, BaselineUtc));
        }

        Assert.False(ledger.TryReserve(
            "global-overflow",
            NewRoute("provider-overflow", "model", "pool"),
            pool,
            1,
            InferenceOperationCategory.Generation,
            BaselineUtc));

        var providerLedger = new InMemoryInferenceUsageLedger();
        var sameProviderRoute = NewRoute("same-provider", "model", "pool");
        for (var index = 0; index < InMemoryInferenceUsageLedger.MaximumReservationsPerProvider; index++)
        {
            Assert.True(providerLedger.TryReserve(
                $"provider-{index}",
                sameProviderRoute,
                pool,
                1,
                InferenceOperationCategory.Generation,
                BaselineUtc));
        }

        Assert.False(providerLedger.TryReserve(
            "provider-overflow",
            sameProviderRoute,
            pool,
            1,
            InferenceOperationCategory.Generation,
            BaselineUtc));
    }

    [Fact]
    public void Ledger_BoundsRollingRateHistoryAndFailsClosedAtCapacity()
    {
        var pool = NewPool(
            "pool",
            monthlyLimit: null,
            requestsPerMinute: 100_000);
        var ledger = new InMemoryInferenceUsageLedger();
        var route = NewRoute("provider", "model", "pool");

        for (var index = 0; index < InMemoryInferenceUsageLedger.MaximumRateSamplesPerPool; index++)
        {
            var at = BaselineUtc.AddMilliseconds(index);
            var reservationId = $"rate-reservation-{index}";
            Assert.True(ledger.TryReserve(
                reservationId,
                route,
                pool,
                1,
                InferenceOperationCategory.Generation,
                at));
            Assert.Equal(
                UsageCompletionResult.Recorded,
                ledger.CompleteReservation(
                    reservationId,
                    NewAttempt(
                        "provider",
                        "model",
                        "pool",
                        $"rate-attempt-{index}",
                        at,
                        true,
                        new ProviderReportedTokenUsage(1, 1))));
        }

        Assert.False(ledger.TryReserve(
            "rate-overflow",
            route,
            pool,
            1,
            InferenceOperationCategory.Generation,
            BaselineUtc.AddSeconds(1)));
    }

    [Fact]
    public void Ledger_DeduplicatesAttemptsWithinBoundedTenMinuteRetryWindow()
    {
        var pool = NewPool("pool", monthlyLimit: null);
        var ledger = new InMemoryInferenceUsageLedger();
        var clock = new TestClock(BaselineUtc);
        var scheduler = NewScheduler([pool], [NewRoute("provider", "model", "pool")], clock, ledger);
        var attempt = NewAttempt(
            "provider", "model", "pool", "stable-attempt-id", BaselineUtc, true,
            new ProviderReportedTokenUsage(5, 5));

        var first = scheduler.TrySelect(Requirements(), "first-request");
        Assert.True(first.IsSuccess);
        Assert.Equal(
            UsageCompletionResult.Recorded,
            ledger.CompleteReservation(first.Selection!.ReservationId, attempt));

        clock.UtcNow = BaselineUtc.AddMinutes(9);
        var retry = scheduler.TrySelect(Requirements(), "retry-request");
        Assert.True(retry.IsSuccess);
        Assert.Equal(
            UsageCompletionResult.Duplicate,
            ledger.CompleteReservation(retry.Selection!.ReservationId, attempt));
        Assert.Equal(10, ledger.GetSnapshot("pool", clock.UtcNow).ProcessLifetimeSuccessfulGenerationTokens);

        clock.UtcNow = BaselineUtc.AddMinutes(11);
        var outsideWindow = scheduler.TrySelect(Requirements(), "outside-window-request");
        Assert.True(outsideWindow.IsSuccess);
        Assert.Equal(
            UsageCompletionResult.Recorded,
            ledger.CompleteReservation(outsideWindow.Selection!.ReservationId, attempt));
        Assert.Equal(20, ledger.GetSnapshot("pool", clock.UtcNow).ProcessLifetimeSuccessfulGenerationTokens);
    }

    [Fact]
    public void Catalog_RejectsPoolAndIdentifierCountsAboveHardBounds()
    {
        var tooManyPools = Enumerable.Range(0, FreeRouteCatalog.MaximumQuotaPools + 1)
            .Select(index => NewPool($"pool-{index}"))
            .ToArray();
        var route = NewRoute("provider", "model", "pool-0");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FreeRouteCatalog("too-many", BaselineUtc, tooManyPools, [route]));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProviderQuotaPool(
                new string('p', ProviderQuotaPool.MaximumIdentifierLength + 1),
                100,
                null,
                null,
                null,
                CatalogEvidenceStatus.Current,
                BaselineUtc));
    }

    [Fact]
    public void Ledger_BoundsIdempotencyRecordsAndPrunesOnlyAfterRetentionExpires()
    {
        var pool = NewPool("pool", monthlyLimit: null);
        var ledger = new InMemoryInferenceUsageLedger();
        var route = NewRoute("provider", "model", "pool");

        for (var index = 0; index < InMemoryInferenceUsageLedger.MaximumIdempotencyEntries; index++)
        {
            var reservationId = $"idempotency-reservation-{index}";
            Assert.True(ledger.TryReserve(
                reservationId,
                route,
                pool,
                1,
                InferenceOperationCategory.Generation,
                BaselineUtc));

            var attempt = NewAttempt(
                "provider",
                "model",
                "pool",
                $"idempotency-attempt-{index}",
                BaselineUtc,
                true,
                new ProviderReportedTokenUsage(1, 1));

            Assert.Equal(
                UsageCompletionResult.Recorded,
                ledger.CompleteReservation(reservationId, attempt));
        }

        Assert.False(ledger.TryReserve(
            "idempotency-capacity-reached",
            route,
            pool,
            1,
            InferenceOperationCategory.Generation,
            BaselineUtc));

        var afterRetention = BaselineUtc.Add(InMemoryInferenceUsageLedger.IdempotencyRetention)
            .AddTicks(1);
        Assert.True(ledger.TryReserve(
            "idempotency-expired-slots-reused",
            route,
            pool,
            1,
            InferenceOperationCategory.Generation,
            afterRetention));
    }

    [Fact]
    public void Ledger_RejectsRawReservationIdLengthEvenWhenTrimmedValueIsShort()
    {
        var pool = NewPool("pool", monthlyLimit: null);
        var route = NewRoute("provider", "model", "pool");
        var ledger = new InMemoryInferenceUsageLedger();
        var oversizedRawId = new string(' ', ProviderQuotaPool.MaximumIdentifierLength) + "x";

        Assert.Equal(1, oversizedRawId.Trim().Length);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ledger.TryReserve(
                oversizedRawId,
                route,
                pool,
                1,
                InferenceOperationCategory.Generation,
                BaselineUtc));
    }

    [Fact]
    public void Catalog_StopsEnumeratingPoolsImmediatelyAfterMaximumPlusOne()
    {
        var yielded = 0;

        IEnumerable<ProviderQuotaPool> OversizedPools()
        {
            for (var index = 0; ; index++)
            {
                yielded++;
                yield return NewPool($"pool-{index}");
            }
        }

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FreeRouteCatalog(
                "oversized-pools",
                BaselineUtc,
                OversizedPools(),
                []));

        Assert.Equal(FreeRouteCatalog.MaximumQuotaPools + 1, yielded);
    }

    [Fact]
    public void Catalog_StopsEnumeratingRoutesImmediatelyAfterMaximumPlusOne()
    {
        var yielded = 0;
        var pool = NewPool("pool");

        IEnumerable<FreeModelRoute> OversizedRoutes()
        {
            for (var index = 0; ; index++)
            {
                yielded++;
                yield return NewRoute("provider", $"model-{index}", "pool");
            }
        }

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FreeRouteCatalog(
                "oversized-routes",
                BaselineUtc,
                [pool],
                OversizedRoutes()));

        Assert.Equal(FreeRouteCatalog.MaximumRoutes + 1, yielded);
    }

    [Fact]
    public void Route_StopsEnumeratingCapabilitiesAtMaximumPlusOne()
    {
        var yielded = 0;

        IEnumerable<InferenceCapability> OversizedCapabilities()
        {
            for (var index = 0; ; index++)
            {
                yielded++;
                yield return (InferenceCapability)index;
            }
        }

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            NewRoute(
                "provider",
                "model",
                "pool",
                capabilities: OversizedCapabilities()));

        Assert.Equal(InferenceCapabilityCollection.MaximumCount + 1, yielded);
    }

    [Fact]
    public void Requirements_StopEnumeratingCapabilitiesAtMaximumPlusOne()
    {
        var yielded = 0;

        IEnumerable<InferenceCapability> OversizedCapabilities()
        {
            for (var index = 0; ; index++)
            {
                yielded++;
                yield return (InferenceCapability)index;
            }
        }

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new InferenceTaskRequirements(
                OversizedCapabilities(),
                requiredContextTokens: 1024,
                maximumReservationTokens: 100));

        Assert.Equal(InferenceCapabilityCollection.MaximumCount + 1, yielded);
    }

    [Fact]
    public void CapabilityCollections_RejectUndefinedValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            NewRoute(
                "provider",
                "model",
                "pool",
                capabilities: [(InferenceCapability)999]));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new InferenceTaskRequirements(
                [(InferenceCapability)999],
                requiredContextTokens: 1024,
                maximumReservationTokens: 100));
    }

    private static FreeModelScheduler NewScheduler(
        IEnumerable<ProviderQuotaPool> pools,
        IEnumerable<FreeModelRoute> routes,
        TestClock clock,
        InMemoryInferenceUsageLedger? ledger = null)
    {
        var actualLedger = ledger ?? new InMemoryInferenceUsageLedger();
        var catalog = new FreeRouteCatalog("test-catalog", clock.UtcNow, pools, routes);
        return new FreeModelScheduler(catalog, actualLedger, clock);
    }

    private static ProviderQuotaPool NewPool(
        string poolId,
        long? monthlyLimit = 10_000,
        int? requestsPerMinute = null,
        long? tokensPerMinute = null,
        int? maxConcurrent = null) =>
        new(
            poolId,
            monthlyLimit,
            requestsPerMinute,
            tokensPerMinute,
            maxConcurrent,
            CatalogEvidenceStatus.Current,
            BaselineUtc.AddDays(-1));

    private static FreeModelRoute NewRoute(
        string providerId,
        string modelId,
        string poolId,
        IEnumerable<InferenceCapability>? capabilities = null,
        int maxContextTokens = 32_768,
        int priority = 0,
        FreeRouteApprovalStatus approval = FreeRouteApprovalStatus.ApprovedZeroCost,
        ProviderRouteConnectionState connection = ProviderRouteConnectionState.Connected,
        CatalogEvidenceStatus evidence = CatalogEvidenceStatus.Current) =>
        new(
            providerId,
            modelId,
            poolId,
            capabilities ?? [InferenceCapability.GeneralChat],
            maxContextTokens,
            priority,
            approval,
            connection,
            evidence,
            BaselineUtc.AddDays(-1));

    private static InferenceTaskRequirements Requirements(
        long maximumTokens = 100,
        InferenceOperationCategory operationCategory = InferenceOperationCategory.Generation) =>
        new(
            [InferenceCapability.GeneralChat],
            requiredContextTokens: 1024,
            maximumReservationTokens: maximumTokens,
            operationCategory: operationCategory);

    private static ProviderInferenceAttempt NewAttempt(
        string providerId,
        string modelId,
        string poolId,
        string attemptId,
        DateTimeOffset occurredAtUtc,
        bool isSuccessful,
        ProviderReportedTokenUsage? usage,
        InferenceOperationCategory operationCategory = InferenceOperationCategory.Generation) =>
        new(providerId, modelId, poolId, attemptId, occurredAtUtc, isSuccessful, usage, operationCategory);

    private sealed class TestClock(DateTimeOffset initialUtc) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initialUtc;
    }
}
