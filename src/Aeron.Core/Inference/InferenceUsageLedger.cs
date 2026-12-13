namespace Aeron.Core.Inference;

/// <summary>
/// Token counts explicitly reported by a provider. Cached input is a sub-count of input and
/// is never added to the input-plus-output total a second time.
/// </summary>
public sealed record ProviderReportedTokenUsage
{
    public ProviderReportedTokenUsage(
        long inputTokens,
        long outputTokens,
        long? cachedInputTokens = null,
        long? reportedTotalTokens = null)
    {
        if (inputTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(inputTokens));
        }

        if (outputTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(outputTokens));
        }

        if (cachedInputTokens is < 0 || cachedInputTokens > inputTokens)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cachedInputTokens),
                "Cached input tokens must be between zero and total input tokens.");
        }

        var total = checked(inputTokens + outputTokens);
        if (reportedTotalTokens is < 0 || (reportedTotalTokens.HasValue && reportedTotalTokens.Value != total))
        {
            throw new ArgumentOutOfRangeException(
                nameof(reportedTotalTokens),
                "Provider-reported total must equal input plus output tokens.");
        }

        InputTokens = inputTokens;
        OutputTokens = outputTokens;
        CachedInputTokens = cachedInputTokens;
        TotalTokens = total;
    }

    public long InputTokens { get; }

    public long OutputTokens { get; }

    public long? CachedInputTokens { get; }

    public long TotalTokens { get; }
}

/// <summary>
/// A metadata-only record of a provider attempt. It deliberately contains no prompt, response
/// body, endpoint, credential, authorization header, or private file content.
/// </summary>
public sealed record ProviderInferenceAttempt
{
    public ProviderInferenceAttempt(
        string providerId,
        string modelId,
        string quotaPoolId,
        string attemptId,
        DateTimeOffset occurredAtUtc,
        bool isSuccessful,
        ProviderReportedTokenUsage? usage)
    {
        ProviderId = Normalize(providerId, nameof(providerId));
        ModelId = Normalize(modelId, nameof(modelId));
        QuotaPoolId = Normalize(quotaPoolId, nameof(quotaPoolId));
        AttemptId = Normalize(attemptId, nameof(attemptId));

        if (occurredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Attempt timestamp must be UTC.", nameof(occurredAtUtc));
        }

        OccurredAtUtc = occurredAtUtc;
        IsSuccessful = isSuccessful;
        Usage = usage;
    }

    public string ProviderId { get; }

    public string ModelId { get; }

    public string QuotaPoolId { get; }

    public string AttemptId { get; }

    public DateTimeOffset OccurredAtUtc { get; }

    public bool IsSuccessful { get; }

    public ProviderReportedTokenUsage? Usage { get; }

    private static string Normalize(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return value.Trim();
    }
}

public enum UsageCompletionResult
{
    Recorded = 0,
    Duplicate = 1
}

/// <summary>
/// Monthly view of one provider quota pool. SuccessfulTokens excludes failed attempts.
/// ProviderReportedConsumedTokens includes reported usage from both successful and failed
/// attempts because both may consume a provider allowance.
/// </summary>
public sealed record UsagePoolSnapshot(
    string QuotaPoolId,
    int Year,
    int Month,
    long SuccessfulInputTokens,
    long SuccessfulOutputTokens,
    long ProviderReportedConsumedTokens,
    long ReservedTokens,
    int SuccessfulResponses,
    int UnknownUsageResponses,
    bool RequiresQuotaReconciliation)
{
    public long SuccessfulTokens =>
        SuccessfulInputTokens > long.MaxValue - SuccessfulOutputTokens
            ? long.MaxValue
            : SuccessfulInputTokens + SuccessfulOutputTokens;
}

public interface IInferenceUsageLedger
{
    bool TryReserve(
        string reservationId,
        FreeModelRoute route,
        ProviderQuotaPool pool,
        long maximumTokens,
        DateTimeOffset reservedAtUtc);

    UsageCompletionResult CompleteReservation(
        string reservationId,
        ProviderInferenceAttempt attempt);

    bool CancelReservation(string reservationId);

    UsagePoolSnapshot GetSnapshot(string quotaPoolId, DateTimeOffset asOfUtc);
}

/// <summary>
/// Thread-safe, process-local usage ledger. It is deliberately not wired to application startup
/// and does not claim persistence across restarts. Durable accounting requires a separately
/// approved storage and data-protection design.
/// </summary>
public sealed class InMemoryInferenceUsageLedger : IInferenceUsageLedger
{
    private readonly object _sync = new();
    private readonly Dictionary<string, Reservation> _reservations = new(StringComparer.Ordinal);
    private readonly Dictionary<AttemptKey, ProviderInferenceAttempt> _attempts = new(new AttemptKeyComparer());
    private readonly Dictionary<PoolPeriodKey, MonthlyState> _monthlyStates = new();
    private readonly Dictionary<string, List<ProviderInferenceAttempt>> _recentAttempts =
        new(StringComparer.OrdinalIgnoreCase);

    public bool TryReserve(
        string reservationId,
        FreeModelRoute route,
        ProviderQuotaPool pool,
        long maximumTokens,
        DateTimeOffset reservedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reservationId);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(pool);

        if (maximumTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumTokens));
        }

        EnsureUtc(reservedAtUtc, nameof(reservedAtUtc));

        if (!StringComparer.OrdinalIgnoreCase.Equals(route.QuotaPoolId, pool.PoolId))
        {
            throw new ArgumentException("Route and quota pool IDs do not match.", nameof(pool));
        }

        if (route.ApprovalStatus != FreeRouteApprovalStatus.ApprovedZeroCost ||
            route.ConnectionState != ProviderRouteConnectionState.Connected ||
            route.EvidenceStatus != CatalogEvidenceStatus.Current ||
            route.EvidenceReviewedAtUtc > reservedAtUtc ||
            pool.EvidenceStatus != CatalogEvidenceStatus.Current ||
            pool.EvidenceReviewedAtUtc > reservedAtUtc)
        {
            return false;
        }

        lock (_sync)
        {
            if (_reservations.ContainsKey(reservationId))
            {
                return false;
            }

            var period = new PoolPeriodKey(NormalizePoolId(pool.PoolId), reservedAtUtc.Year, reservedAtUtc.Month);
            var monthlyState = GetMonthlyState(period);
            var activeReservations = _reservations.Values
                .Where(reservation => StringComparer.OrdinalIgnoreCase.Equals(reservation.PoolId, pool.PoolId))
                .ToArray();

            var reservedInMonth = activeReservations
                .Where(reservation => reservation.ReservedAtUtc.Year == reservedAtUtc.Year &&
                                      reservation.ReservedAtUtc.Month == reservedAtUtc.Month)
                .Aggregate(0L, static (total, reservation) => SaturatingAdd(total, reservation.MaximumTokens));

            if (pool.MonthlyTokenLimit.HasValue)
            {
                if (monthlyState.RequiresQuotaReconciliation)
                {
                    return false;
                }

                var alreadyAllocated = SaturatingAdd(monthlyState.ProviderReportedConsumedTokens, reservedInMonth);
                if (alreadyAllocated > pool.MonthlyTokenLimit.Value ||
                    maximumTokens > pool.MonthlyTokenLimit.Value - alreadyAllocated)
                {
                    return false;
                }
            }

            if (pool.MaxConcurrentRequests.HasValue &&
                activeReservations.Length >= pool.MaxConcurrentRequests.Value)
            {
                return false;
            }

            var recent = GetRecentAttempts(pool.PoolId, reservedAtUtc);
            var recentReservations = activeReservations
                .Where(reservation => reservation.ReservedAtUtc >= reservedAtUtc.AddMinutes(-1) &&
                                      reservation.ReservedAtUtc <= reservedAtUtc)
                .ToArray();

            if (pool.RequestsPerMinuteLimit.HasValue &&
                recent.Count + recentReservations.Length >= pool.RequestsPerMinuteLimit.Value)
            {
                return false;
            }

            if (pool.TokensPerMinuteLimit.HasValue)
            {
                if (recent.Any(static attempt => attempt.Usage is null))
                {
                    return false;
                }

                var recentConsumed = recent.Aggregate(
                    0L,
                    static (total, attempt) => SaturatingAdd(total, attempt.Usage!.TotalTokens));
                var recentReserved = recentReservations.Aggregate(
                    0L,
                    static (total, reservation) => SaturatingAdd(total, reservation.MaximumTokens));
                var recentAllocated = SaturatingAdd(recentConsumed, recentReserved);

                if (recentAllocated > pool.TokensPerMinuteLimit.Value ||
                    maximumTokens > pool.TokensPerMinuteLimit.Value - recentAllocated)
                {
                    return false;
                }
            }

            _reservations.Add(
                reservationId,
                new Reservation(
                    route.ProviderId,
                    route.ModelId,
                    pool.PoolId,
                    maximumTokens,
                    reservedAtUtc));
            return true;
        }
    }

    public UsageCompletionResult CompleteReservation(
        string reservationId,
        ProviderInferenceAttempt attempt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reservationId);
        ArgumentNullException.ThrowIfNull(attempt);

        lock (_sync)
        {
            if (!_reservations.TryGetValue(reservationId, out var reservation))
            {
                throw new InvalidOperationException($"Reservation '{reservationId}' does not exist.");
            }

            if (!StringComparer.OrdinalIgnoreCase.Equals(reservation.PoolId, attempt.QuotaPoolId) ||
                !StringComparer.OrdinalIgnoreCase.Equals(reservation.ProviderId, attempt.ProviderId) ||
                !StringComparer.OrdinalIgnoreCase.Equals(reservation.ModelId, attempt.ModelId))
            {
                throw new InvalidOperationException(
                    "Provider attempt identity does not match its reserved route and quota pool.");
            }

            var attemptKey = new AttemptKey(attempt.ProviderId, attempt.AttemptId);
            if (_attempts.TryGetValue(attemptKey, out var existingAttempt))
            {
                if (existingAttempt != attempt)
                {
                    throw new InvalidOperationException(
                        "The provider attempt ID already exists with different usage data.");
                }

                _reservations.Remove(reservationId);
                return UsageCompletionResult.Duplicate;
            }

            var period = new PoolPeriodKey(
                NormalizePoolId(attempt.QuotaPoolId),
                attempt.OccurredAtUtc.Year,
                attempt.OccurredAtUtc.Month);
            var monthlyState = GetMonthlyState(period);

            if (attempt.IsSuccessful)
            {
                monthlyState.SuccessfulResponses++;
            }

            if (attempt.Usage is { } usage)
            {
                monthlyState.ProviderReportedConsumedTokens =
                    SaturatingAdd(monthlyState.ProviderReportedConsumedTokens, usage.TotalTokens);

                if (attempt.IsSuccessful)
                {
                    monthlyState.SuccessfulInputTokens =
                        SaturatingAdd(monthlyState.SuccessfulInputTokens, usage.InputTokens);
                    monthlyState.SuccessfulOutputTokens =
                        SaturatingAdd(monthlyState.SuccessfulOutputTokens, usage.OutputTokens);
                }
            }
            else
            {
                monthlyState.UnknownUsageResponses++;
                monthlyState.RequiresQuotaReconciliation = true;
            }

            _attempts.Add(attemptKey, attempt);
            if (!_recentAttempts.TryGetValue(attempt.QuotaPoolId, out var recent))
            {
                recent = [];
                _recentAttempts.Add(attempt.QuotaPoolId, recent);
            }

            recent.Add(attempt);
            _reservations.Remove(reservationId);
            return UsageCompletionResult.Recorded;
        }
    }

    public bool CancelReservation(string reservationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reservationId);

        lock (_sync)
        {
            return _reservations.Remove(reservationId);
        }
    }

    public UsagePoolSnapshot GetSnapshot(string quotaPoolId, DateTimeOffset asOfUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(quotaPoolId);
        EnsureUtc(asOfUtc, nameof(asOfUtc));

        lock (_sync)
        {
            var normalizedPoolId = NormalizePoolId(quotaPoolId);
            var period = new PoolPeriodKey(normalizedPoolId, asOfUtc.Year, asOfUtc.Month);
            var state = GetMonthlyState(period);
            var reserved = _reservations.Values
                .Where(reservation =>
                    StringComparer.OrdinalIgnoreCase.Equals(reservation.PoolId, quotaPoolId) &&
                    reservation.ReservedAtUtc.Year == asOfUtc.Year &&
                    reservation.ReservedAtUtc.Month == asOfUtc.Month)
                .Aggregate(0L, static (total, reservation) => SaturatingAdd(total, reservation.MaximumTokens));

            return new UsagePoolSnapshot(
                quotaPoolId,
                asOfUtc.Year,
                asOfUtc.Month,
                state.SuccessfulInputTokens,
                state.SuccessfulOutputTokens,
                state.ProviderReportedConsumedTokens,
                reserved,
                state.SuccessfulResponses,
                state.UnknownUsageResponses,
                state.RequiresQuotaReconciliation);
        }
    }

    private List<ProviderInferenceAttempt> GetRecentAttempts(string poolId, DateTimeOffset nowUtc)
    {
        if (!_recentAttempts.TryGetValue(poolId, out var attempts))
        {
            attempts = [];
            _recentAttempts.Add(poolId, attempts);
            return attempts;
        }

        var cutoff = nowUtc.AddMinutes(-1);
        // Future-dated provider timestamps are retained conservatively rather than allowing
        // clock skew to make a recent request disappear from rate-limit accounting.
        attempts.RemoveAll(attempt => attempt.OccurredAtUtc < cutoff);
        return attempts;
    }

    private MonthlyState GetMonthlyState(PoolPeriodKey period)
    {
        if (!_monthlyStates.TryGetValue(period, out var state))
        {
            state = new MonthlyState();
            _monthlyStates.Add(period, state);
        }

        return state;
    }

    private static string NormalizePoolId(string poolId) => poolId.Trim().ToUpperInvariant();

    private static long SaturatingAdd(long left, long right)
    {
        if (right > 0 && left > long.MaxValue - right)
        {
            return long.MaxValue;
        }

        return left + right;
    }

    private static void EnsureUtc(DateTimeOffset value, string parameterName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
        }
    }

    private sealed record Reservation(
        string ProviderId,
        string ModelId,
        string PoolId,
        long MaximumTokens,
        DateTimeOffset ReservedAtUtc);

    private sealed class MonthlyState
    {
        public long SuccessfulInputTokens { get; set; }

        public long SuccessfulOutputTokens { get; set; }

        public long ProviderReportedConsumedTokens { get; set; }

        public int SuccessfulResponses { get; set; }

        public int UnknownUsageResponses { get; set; }

        public bool RequiresQuotaReconciliation { get; set; }
    }

    private readonly record struct PoolPeriodKey(string PoolId, int Year, int Month);

    private readonly record struct AttemptKey(string ProviderId, string AttemptId);

    private sealed class AttemptKeyComparer : IEqualityComparer<AttemptKey>
    {
        public bool Equals(AttemptKey x, AttemptKey y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.ProviderId, y.ProviderId) &&
            StringComparer.Ordinal.Equals(x.AttemptId, y.AttemptId);

        public int GetHashCode(AttemptKey obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.ProviderId),
                StringComparer.Ordinal.GetHashCode(obj.AttemptId));
    }
}
