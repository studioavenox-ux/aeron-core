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

    [Theory]
    [InlineData(ProviderTermsReviewStatus.Caution, ProviderProxyUseStatus.Permitted, ProviderAccountEligibilityStatus.VerifiedEligible, ProviderRegionEligibilityStatus.AvailableInUserRegion, ProviderZeroCostStatus.VerifiedZeroCost, CatalogEvidenceStatus.Current)]
    [InlineData(ProviderTermsReviewStatus.Allowed, ProviderProxyUseStatus.Restricted, ProviderAccountEligibilityStatus.VerifiedEligible, ProviderRegionEligibilityStatus.AvailableInUserRegion, ProviderZeroCostStatus.VerifiedZeroCost, CatalogEvidenceStatus.Current)]
    [InlineData(ProviderTermsReviewStatus.Allowed, ProviderProxyUseStatus.Permitted, ProviderAccountEligibilityStatus.GuardianConsentRequired, ProviderRegionEligibilityStatus.AvailableInUserRegion, ProviderZeroCostStatus.VerifiedZeroCost, CatalogEvidenceStatus.Current)]
    [InlineData(ProviderTermsReviewStatus.Allowed, ProviderProxyUseStatus.Permitted, ProviderAccountEligibilityStatus.VerifiedEligible, ProviderRegionEligibilityStatus.Restricted, ProviderZeroCostStatus.VerifiedZeroCost, CatalogEvidenceStatus.Current)]
    [InlineData(ProviderTermsReviewStatus.Allowed, ProviderProxyUseStatus.Permitted, ProviderAccountEligibilityStatus.VerifiedEligible, ProviderRegionEligibilityStatus.AvailableInUserRegion, ProviderZeroCostStatus.PaymentMethodRequired, CatalogEvidenceStatus.Current)]
    [InlineData(ProviderTermsReviewStatus.Allowed, ProviderProxyUseStatus.Permitted, ProviderAccountEligibilityStatus.VerifiedEligible, ProviderRegionEligibilityStatus.AvailableInUserRegion, ProviderZeroCostStatus.VerifiedZeroCost, CatalogEvidenceStatus.Stale)]
    public void Scheduler_RejectsProviderWhenAnyComplianceGateIsNotExplicitlySatisfied(
        ProviderTermsReviewStatus terms,
        ProviderProxyUseStatus proxy,
        ProviderAccountEligibilityStatus account,
        ProviderRegionEligibilityStatus region,
        ProviderZeroCostStatus cost,
        CatalogEvidenceStatus evidence)
    {
        var pool = NewPool("pool");
        var provider = NewProvider(
            "provider",
            termsStatus: terms,
            proxyUseStatus: proxy,
            accountEligibilityStatus: account,
            regionEligibilityStatus: region,
            zeroCostStatus: cost,
            evidenceStatus: evidence);
        var scheduler = NewScheduler(
            [pool],
            [NewRoute("provider", "model", "pool")],
            new TestClock(BaselineUtc),
            providerProfiles: [provider]);

        var result = scheduler.TrySelect(Requirements(), "request-1");

        Assert.False(result.IsSuccess);
        Assert.Equal(FreeRouteSelectionFailureReason.NoApprovedConnectedRoute, result.FailureReason);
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

    private static FreeModelScheduler NewScheduler(
        IEnumerable<ProviderQuotaPool> pools,
        IEnumerable<FreeModelRoute> routes,
        TestClock clock,
        InMemoryInferenceUsageLedger? ledger = null,
        IEnumerable<ProviderEligibilityProfile>? providerProfiles = null)
    {
        var actualLedger = ledger ?? new InMemoryInferenceUsageLedger();
        var routeList = routes.ToArray();
        var profiles = providerProfiles ?? routeList
            .Select(static route => route.ProviderId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(static providerId => NewProvider(providerId))
            .ToArray();
        var catalog = new FreeRouteCatalog("test-catalog", clock.UtcNow, pools, profiles, routeList);
        return new FreeModelScheduler(catalog, actualLedger, clock);
    }

    private static ProviderEligibilityProfile NewProvider(
        string providerId,
        ProviderTermsReviewStatus termsStatus = ProviderTermsReviewStatus.Allowed,
        ProviderProxyUseStatus proxyUseStatus = ProviderProxyUseStatus.Permitted,
        ProviderAccountEligibilityStatus accountEligibilityStatus = ProviderAccountEligibilityStatus.VerifiedEligible,
        ProviderRegionEligibilityStatus regionEligibilityStatus = ProviderRegionEligibilityStatus.AvailableInUserRegion,
        ProviderZeroCostStatus zeroCostStatus = ProviderZeroCostStatus.VerifiedZeroCost,
        CatalogEvidenceStatus evidenceStatus = CatalogEvidenceStatus.Current) =>
        new(
            providerId,
            termsStatus,
            proxyUseStatus,
            accountEligibilityStatus,
            regionEligibilityStatus,
            zeroCostStatus,
            evidenceStatus,
            BaselineUtc.AddDays(-1),
            new Uri("https://provider.example/terms"),
            new Uri("https://provider.example/free-offer"));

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

    private static InferenceTaskRequirements Requirements(long maximumTokens = 100) =>
        new([InferenceCapability.GeneralChat], requiredContextTokens: 1024, maximumReservationTokens: maximumTokens);

    private static ProviderInferenceAttempt NewAttempt(
        string providerId,
        string modelId,
        string poolId,
        string attemptId,
        DateTimeOffset occurredAtUtc,
        bool isSuccessful,
        ProviderReportedTokenUsage? usage) =>
        new(providerId, modelId, poolId, attemptId, occurredAtUtc, isSuccessful, usage);

    private sealed class TestClock(DateTimeOffset initialUtc) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initialUtc;
    }
}
