using Aeron.Contracts;

namespace Aeron.Core.Inference;

public enum FreeRouteSelectionFailureReason
{
    NoApprovedConnectedRoute = 0,
    NoRouteMatchesTaskRequirements = 1,
    QuotaOrRateLimitUnavailable = 2
}

public sealed record FreeRouteSelection(
    FreeModelRoute Route,
    string ReservationId,
    long ReservedMaximumTokens,
    bool MonthlyQuotaIsUnquantified);

public sealed class FreeRouteSelectionResult
{
    private FreeRouteSelectionResult(
        FreeRouteSelection? selection,
        FreeRouteSelectionFailureReason? failureReason)
    {
        Selection = selection;
        FailureReason = failureReason;
    }

    public bool IsSuccess => Selection is not null;

    public FreeRouteSelection? Selection { get; }

    public FreeRouteSelectionFailureReason? FailureReason { get; }

    public static FreeRouteSelectionResult Success(FreeRouteSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return new FreeRouteSelectionResult(selection, null);
    }

    public static FreeRouteSelectionResult Failure(FreeRouteSelectionFailureReason reason)
    {
        if (!Enum.IsDefined(reason))
        {
            throw new ArgumentOutOfRangeException(nameof(reason));
        }

        return new FreeRouteSelectionResult(null, reason);
    }
}

/// <summary>
/// Deterministic, offline-only scheduler for catalogued free model routes. Selection reserves
/// quota in the process-local ledger; it does not perform network I/O or contact providers.
/// </summary>
public sealed class FreeModelScheduler
{
    private readonly FreeRouteCatalog _catalog;
    private readonly IInferenceUsageLedger _usageLedger;
    private readonly IClock _clock;

    public FreeModelScheduler(
        FreeRouteCatalog catalog,
        IInferenceUsageLedger usageLedger,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(usageLedger);
        ArgumentNullException.ThrowIfNull(clock);

        _catalog = catalog;
        _usageLedger = usageLedger;
        _clock = clock;
    }

    public FreeRouteSelectionResult TrySelect(
        InferenceTaskRequirements requirements,
        string reservationId)
    {
        ArgumentNullException.ThrowIfNull(requirements);
        ArgumentException.ThrowIfNullOrWhiteSpace(reservationId);

        var nowUtc = _clock.UtcNow;
        if (nowUtc.Offset != TimeSpan.Zero)
        {
            throw new InvalidOperationException("The configured clock must return UTC timestamps.");
        }

        if (_catalog.CreatedAtUtc > nowUtc)
        {
            return FreeRouteSelectionResult.Failure(
                FreeRouteSelectionFailureReason.NoApprovedConnectedRoute);
        }

        var approvedConnectedRoutes = _catalog.Routes
            .Where(route =>
                route.ApprovalStatus == FreeRouteApprovalStatus.ApprovedZeroCost &&
                route.ConnectionState == ProviderRouteConnectionState.Connected &&
                route.EvidenceStatus == CatalogEvidenceStatus.Current &&
                route.EvidenceReviewedAtUtc <= nowUtc &&
                _catalog.GetProvider(route.ProviderId).IsEligibleAt(nowUtc))
            .Where(route =>
            {
                var pool = _catalog.GetPool(route.QuotaPoolId);
                return pool.EvidenceStatus == CatalogEvidenceStatus.Current &&
                       pool.EvidenceReviewedAtUtc <= nowUtc;
            })
            .ToArray();

        if (approvedConnectedRoutes.Length == 0)
        {
            return FreeRouteSelectionResult.Failure(
                FreeRouteSelectionFailureReason.NoApprovedConnectedRoute);
        }

        var matchingRoutes = approvedConnectedRoutes
            .Where(route => route.Supports(requirements))
            .OrderBy(static route => route.RoutingPriority)
            .ThenBy(route => GetQuotaUtilization(route, nowUtc))
            .ThenBy(static route => route.ProviderId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static route => route.ModelId, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (matchingRoutes.Length == 0)
        {
            return FreeRouteSelectionResult.Failure(
                FreeRouteSelectionFailureReason.NoRouteMatchesTaskRequirements);
        }

        foreach (var route in matchingRoutes)
        {
            var pool = _catalog.GetPool(route.QuotaPoolId);
            if (!_usageLedger.TryReserve(
                    reservationId,
                    route,
                    pool,
                    requirements.MaximumReservationTokens,
                    nowUtc))
            {
                continue;
            }

            return FreeRouteSelectionResult.Success(
                new FreeRouteSelection(
                    route,
                    reservationId,
                    requirements.MaximumReservationTokens,
                    pool.MonthlyTokenLimit is null));
        }

        return FreeRouteSelectionResult.Failure(
            FreeRouteSelectionFailureReason.QuotaOrRateLimitUnavailable);
    }

    /// <summary>
    /// Releases a selection only when no provider request has been dispatched. Once a request
    /// reaches a provider, its success or failure must be recorded as an attempt instead.
    /// </summary>
    public bool CancelSelection(FreeRouteSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return _usageLedger.CancelReservation(selection.ReservationId);
    }

    private double GetQuotaUtilization(FreeModelRoute route, DateTimeOffset nowUtc)
    {
        var pool = _catalog.GetPool(route.QuotaPoolId);
        if (!pool.MonthlyTokenLimit.HasValue)
        {
            // Unquantified pools are not treated as unlimited and are considered only after
            // routes with published monthly limits at the same routing priority.
            return double.MaxValue;
        }

        var snapshot = _usageLedger.GetSnapshot(pool.PoolId, nowUtc);
        if (snapshot.RequiresQuotaReconciliation)
        {
            return double.MaxValue;
        }

        var allocated = (double)snapshot.ProviderReportedConsumedTokens + snapshot.ReservedTokens;
        return Math.Clamp(allocated / pool.MonthlyTokenLimit.Value, 0d, 1d);
    }
}
