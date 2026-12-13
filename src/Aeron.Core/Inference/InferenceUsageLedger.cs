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
/// A metadata-only record of one provider attempt. It deliberately contains no prompt, response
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
        ProviderReportedTokenUsage? usage,
        InferenceOperationCategory operationCategory = InferenceOperationCategory.Generation)
    {
        ProviderId = Normalize(providerId, nameof(providerId));
        ModelId = Normalize(modelId, nameof(modelId));
        QuotaPoolId = Normalize(quotaPoolId, nameof(quotaPoolId));
        AttemptId = Normalize(attemptId, nameof(attemptId));

        if (occurredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Attempt timestamp must be UTC.", nameof(occurredAtUtc));
        }

        if (!Enum.IsDefined(operationCategory))
        {
            throw new ArgumentOutOfRangeException(nameof(operationCategory));
        }

        OccurredAtUtc = occurredAtUtc;
        IsSuccessful = isSuccessful;
        Usage = usage;
        OperationCategory = operationCategory;
    }

    public string ProviderId { get; }

    public string ModelId { get; }

    public string QuotaPoolId { get; }

    public string AttemptId { get; }

    public DateTimeOffset OccurredAtUtc { get; }

    public bool IsSuccessful { get; }

    public ProviderReportedTokenUsage? Usage { get; }

    public InferenceOperationCategory OperationCategory { get; }

    private static string Normalize(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var normalized = value.Trim();
        if (normalized.Length > ProviderQuotaPool.MaximumIdentifierLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Identifiers must not exceed {ProviderQuotaPool.MaximumIdentifierLength} characters.");
        }

        return normalized;
    }
}

public enum UsageCompletionResult
{
    Recorded = 0,
    Duplicate = 1
}

/// <summary>
/// Successful token counters for one operation category. ProviderReportedConsumedTokens
/// includes successful and failed attempts because both may consume the shared provider quota.
/// </summary>
public sealed record UsageOperationTotals(
    InferenceOperationCategory OperationCategory,
    long SuccessfulInputTokens,
    long SuccessfulOutputTokens,
    long ProviderReportedConsumedTokens,
    int SuccessfulResponses,
    int UnknownUsageResponses)
{
    public long SuccessfulTokens =>
        SuccessfulInputTokens > long.MaxValue - SuccessfulOutputTokens
            ? long.MaxValue
            : SuccessfulInputTokens + SuccessfulOutputTokens;
}

/// <summary>
/// Snapshot of the current UTC month plus process-lifetime aggregates. The legacy
/// SuccessfulTokens/Input/Output properties intentionally represent Generation only.
/// Other operation categories are exposed in OperationBreakdown and do not inflate the 1B
/// generation target.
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
    bool RequiresQuotaReconciliation,
    bool MonthlySnapshotAvailable,
    IReadOnlyList<UsageOperationTotals> OperationBreakdown,
    IReadOnlyList<UsageOperationTotals> ProcessLifetimeOperationBreakdown,
    long ProcessLifetimeProviderReportedConsumedTokens,
    int ProcessLifetimeUnknownUsageResponses)
{
    public long SuccessfulTokens =>
        SuccessfulInputTokens > long.MaxValue - SuccessfulOutputTokens
            ? long.MaxValue
            : SuccessfulInputTokens + SuccessfulOutputTokens;

    public long ProcessLifetimeSuccessfulGenerationTokens =>
        ProcessLifetimeOperationBreakdown
            .Where(static item => item.OperationCategory == InferenceOperationCategory.Generation)
            .Select(static item => item.SuccessfulTokens)
            .FirstOrDefault();
}

public interface IInferenceUsageLedger
{
    bool TryReserve(
        string reservationId,
        FreeModelRoute route,
        ProviderQuotaPool pool,
        long maximumTokens,
        InferenceOperationCategory operationCategory,
        DateTimeOffset reservedAtUtc);

    UsageCompletionResult CompleteReservation(
        string reservationId,
        ProviderInferenceAttempt attempt);

    bool CancelReservation(string reservationId);

    UsagePoolSnapshot GetSnapshot(string quotaPoolId, DateTimeOffset asOfUtc);
}

/// <summary>
/// Thread-safe, process-local usage ledger with hard collection bounds. Durable accounting
/// requires a separately approved storage and data-protection design.
/// </summary>
public sealed class InMemoryInferenceUsageLedger : IInferenceUsageLedger
{
    public const int MaximumActiveReservations = 256;
    public const int MaximumReservationsPerProvider = 32;
    public const int MaximumRateSamplesPerPool = 1024;
    public const int MaximumIdempotencyEntries = 4096;
    public static readonly TimeSpan IdempotencyRetention = TimeSpan.FromMinutes(10);

    private readonly object _sync = new();
    private readonly Dictionary<string, Reservation> _reservations = new(StringComparer.Ordinal);
    private readonly Dictionary<AttemptKey, IdempotencyEntry> _attempts = new(new AttemptKeyComparer());
    private readonly Dictionary<string, PoolState> _poolStates = new(StringComparer.OrdinalIgnoreCase);

    public bool TryReserve(
        string reservationId,
        FreeModelRoute route,
        ProviderQuotaPool pool,
        long maximumTokens,
        InferenceOperationCategory operationCategory,
        DateTimeOffset reservedAtUtc)
    {
        ValidateIdentifier(reservationId, nameof(reservationId));
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(pool);

        if (maximumTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumTokens));
        }

        if (!Enum.IsDefined(operationCategory))
        {
            throw new ArgumentOutOfRangeException(nameof(operationCategory));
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
            PruneExpiredAttempts(reservedAtUtc);

            if (_reservations.ContainsKey(reservationId) ||
                _reservations.Count >= MaximumActiveReservations ||
                _attempts.Count + _reservations.Count >= MaximumIdempotencyEntries)
            {
                return false;
            }

            var providerReservations = _reservations.Values.Count(reservation =>
                StringComparer.OrdinalIgnoreCase.Equals(reservation.ProviderId, route.ProviderId));
            if (providerReservations >= MaximumReservationsPerProvider)
            {
                return false;
            }

            if (!TryGetOrCreatePoolState(pool.PoolId, reservedAtUtc, out var state))
            {
                return false;
            }

            if (!state.AdvanceMonth(reservedAtUtc.Year, reservedAtUtc.Month))
            {
                return false;
            }

            var poolReservations = _reservations.Values
                .Where(reservation => StringComparer.OrdinalIgnoreCase.Equals(reservation.PoolId, pool.PoolId))
                .ToArray();

            if (pool.MaxConcurrentRequests.HasValue &&
                poolReservations.Length >= pool.MaxConcurrentRequests.Value)
            {
                return false;
            }

            // A reservation made before UTC month rollover may still complete and consume
            // quota in the new month. Conservatively count every outstanding reservation
            // against the current month's available capacity until its outcome is known.
            var reservedAgainstCurrentMonth = poolReservations
                .Aggregate(0L, static (total, reservation) => SaturatingAdd(total, reservation.MaximumTokens));

            if (pool.MonthlyTokenLimit.HasValue)
            {
                if (state.Monthly.RequiresQuotaReconciliation)
                {
                    return false;
                }

                var alreadyAllocated = SaturatingAdd(
                    state.Monthly.ProviderReportedConsumedTokens,
                    reservedAgainstCurrentMonth);
                if (alreadyAllocated > pool.MonthlyTokenLimit.Value ||
                    maximumTokens > pool.MonthlyTokenLimit.Value - alreadyAllocated)
                {
                    return false;
                }
            }

            var trackRate = pool.RequestsPerMinuteLimit.HasValue || pool.TokensPerMinuteLimit.HasValue;
            PruneRateSamples(state, reservedAtUtc);
            var trackedPoolReservations = poolReservations.Count(static reservation => reservation.TrackRateSample);

            if (trackRate &&
                state.RecentRateSamples.Count + trackedPoolReservations >= MaximumRateSamplesPerPool)
            {
                return false;
            }

            if (pool.RequestsPerMinuteLimit.HasValue &&
                state.RecentRateSamples.Count + trackedPoolReservations >= pool.RequestsPerMinuteLimit.Value)
            {
                return false;
            }

            if (pool.TokensPerMinuteLimit.HasValue)
            {
                if (state.RecentRateSamples.Any(static sample => sample.Tokens is null))
                {
                    return false;
                }

                var recentConsumed = state.RecentRateSamples.Aggregate(
                    0L,
                    static (total, sample) => SaturatingAdd(total, sample.Tokens!.Value));
                var recentReserved = poolReservations
                    .Where(static reservation => reservation.TrackRateSample)
                    .Aggregate(0L, static (total, reservation) => SaturatingAdd(total, reservation.MaximumTokens));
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
                    operationCategory,
                    reservedAtUtc,
                    trackRate));
            return true;
        }
    }

    public UsageCompletionResult CompleteReservation(
        string reservationId,
        ProviderInferenceAttempt attempt)
    {
        ValidateIdentifier(reservationId, nameof(reservationId));
        ArgumentNullException.ThrowIfNull(attempt);

        lock (_sync)
        {
            var attemptKey = new AttemptKey(attempt.ProviderId, attempt.AttemptId);
            if (_attempts.TryGetValue(attemptKey, out var existingEntry))
            {
                if (existingEntry.Attempt != attempt)
                {
                    throw new InvalidOperationException(
                        "The provider attempt ID already exists with different usage data.");
                }

                // A caller may retry the same completion after the original result was lost.
                // The first completion has already removed its reservation, so check the
                // bounded idempotency record before requiring an active reservation.
                if (_reservations.TryGetValue(reservationId, out var duplicateReservation))
                {
                    ValidateReservationMatchesAttempt(duplicateReservation, attempt);
                    _reservations.Remove(reservationId);
                }

                return UsageCompletionResult.Duplicate;
            }

            if (!_reservations.TryGetValue(reservationId, out var reservation))
            {
                throw new InvalidOperationException($"Reservation '{reservationId}' does not exist.");
            }

            ValidateReservationMatchesAttempt(reservation, attempt);

            var state = _poolStates[NormalizePoolId(attempt.QuotaPoolId)];
            state.ProcessLifetime.Record(attempt);

            if (!state.AdvanceMonth(attempt.OccurredAtUtc.Year, attempt.OccurredAtUtc.Month))
            {
                // A late response for an older month cannot be represented in the single
                // bounded current-month bucket. Keep lifetime totals, mark monthly accounting
                // incomplete, and fail closed for further quota-limited selections.
                state.Monthly.RequiresQuotaReconciliation = true;
            }
            else
            {
                state.Monthly.Record(attempt);
            }

            if (reservation.TrackRateSample)
            {
                state.RecentRateSamples.Add(new RateSample(
                    attempt.OccurredAtUtc,
                    attempt.Usage?.TotalTokens));
            }

            _attempts.Add(
                attemptKey,
                new IdempotencyEntry(attempt, attempt.OccurredAtUtc + IdempotencyRetention));
            _reservations.Remove(reservationId);
            return UsageCompletionResult.Recorded;
        }
    }

    private static void ValidateReservationMatchesAttempt(
        Reservation reservation,
        ProviderInferenceAttempt attempt)
    {
        if (!StringComparer.OrdinalIgnoreCase.Equals(reservation.PoolId, attempt.QuotaPoolId) ||
            !StringComparer.OrdinalIgnoreCase.Equals(reservation.ProviderId, attempt.ProviderId) ||
            !StringComparer.OrdinalIgnoreCase.Equals(reservation.ModelId, attempt.ModelId) ||
            reservation.OperationCategory != attempt.OperationCategory)
        {
            throw new InvalidOperationException(
                "Provider attempt identity or operation category does not match its reserved route.");
        }
    }

    public bool CancelReservation(string reservationId)
    {
        ValidateIdentifier(reservationId, nameof(reservationId));

        lock (_sync)
        {
            return _reservations.Remove(reservationId);
        }
    }

    public UsagePoolSnapshot GetSnapshot(string quotaPoolId, DateTimeOffset asOfUtc)
    {
        ValidateIdentifier(quotaPoolId, nameof(quotaPoolId));
        EnsureUtc(asOfUtc, nameof(asOfUtc));

        lock (_sync)
        {
            if (!_poolStates.TryGetValue(NormalizePoolId(quotaPoolId), out var state))
            {
                return CreateEmptySnapshot(quotaPoolId, asOfUtc.Year, asOfUtc.Month);
            }

            var monthlyAvailable = state.AdvanceMonth(asOfUtc.Year, asOfUtc.Month);
            // Outstanding reservations from the prior UTC month can still complete now
            // and consume this month's quota. Reflect all pending pool reservations so the
            // snapshot agrees with the conservative admission check.
            var reserved = monthlyAvailable
                ? _reservations.Values
                    .Where(reservation =>
                        StringComparer.OrdinalIgnoreCase.Equals(reservation.PoolId, quotaPoolId))
                    .Aggregate(0L, static (total, reservation) => SaturatingAdd(total, reservation.MaximumTokens))
                : 0L;

            var monthly = monthlyAvailable
                ? state.Monthly.ToSnapshots()
                : EmptyOperationSnapshots();
            var processLifetime = state.ProcessLifetime.ToSnapshots();
            var generation = monthly.First(static item =>
                item.OperationCategory == InferenceOperationCategory.Generation);

            return new UsagePoolSnapshot(
                quotaPoolId,
                asOfUtc.Year,
                asOfUtc.Month,
                generation.SuccessfulInputTokens,
                generation.SuccessfulOutputTokens,
                monthlyAvailable ? state.Monthly.ProviderReportedConsumedTokens : 0,
                reserved,
                monthlyAvailable ? state.Monthly.SuccessfulResponses : 0,
                monthlyAvailable ? state.Monthly.UnknownUsageResponses : 0,
                !monthlyAvailable || state.Monthly.RequiresQuotaReconciliation,
                monthlyAvailable,
                monthly,
                processLifetime,
                state.ProcessLifetime.ProviderReportedConsumedTokens,
                state.ProcessLifetime.UnknownUsageResponses);
        }
    }

    private bool TryGetOrCreatePoolState(string poolId, DateTimeOffset nowUtc, out PoolState state)
    {
        var normalized = NormalizePoolId(poolId);
        if (_poolStates.TryGetValue(normalized, out state!))
        {
            return true;
        }

        if (_poolStates.Count >= FreeRouteCatalog.MaximumQuotaPools)
        {
            state = null!;
            return false;
        }

        state = new PoolState(nowUtc.Year, nowUtc.Month);
        _poolStates.Add(normalized, state);
        return true;
    }

    private void PruneExpiredAttempts(DateTimeOffset nowUtc)
    {
        foreach (var key in _attempts
                     .Where(pair => pair.Value.RetainUntilUtc <= nowUtc)
                     .Select(static pair => pair.Key)
                     .ToArray())
        {
            _attempts.Remove(key);
        }
    }

    private static void PruneRateSamples(PoolState state, DateTimeOffset nowUtc)
    {
        var cutoff = nowUtc.AddMinutes(-1);
        state.RecentRateSamples.RemoveAll(sample => sample.OccurredAtUtc < cutoff);
    }

    private static UsagePoolSnapshot CreateEmptySnapshot(string poolId, int year, int month)
    {
        var empty = EmptyOperationSnapshots();
        return new UsagePoolSnapshot(
            poolId,
            year,
            month,
            0,
            0,
            0,
            0,
            0,
            0,
            false,
            true,
            empty,
            EmptyOperationSnapshots(),
            0,
            0);
    }

    private static IReadOnlyList<UsageOperationTotals> EmptyOperationSnapshots() =>
        Array.AsReadOnly(Enum.GetValues<InferenceOperationCategory>()
            .Select(category => new UsageOperationTotals(category, 0, 0, 0, 0, 0))
            .ToArray());

    private static string NormalizePoolId(string poolId) => poolId.Trim().ToUpperInvariant();

    private static void ValidateIdentifier(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        // Validate the raw key length because the original value is retained by the
        // reservation dictionary. Measuring only the trimmed value permits arbitrarily
        // large whitespace prefixes/suffixes to bypass the memory bound.
        if (value.Length > ProviderQuotaPool.MaximumIdentifierLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Identifiers must not exceed {ProviderQuotaPool.MaximumIdentifierLength} characters including whitespace.");
        }
    }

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

    private sealed class PoolState(int year, int month)
    {
        public MonthlyCounters Monthly { get; private set; } = new(year, month);

        public LifetimeCounters ProcessLifetime { get; } = new();

        public List<RateSample> RecentRateSamples { get; } = [];

        public bool AdvanceMonth(int year, int month)
        {
            var requestedPeriod = year * 12 + month;
            var currentPeriod = Monthly.Year * 12 + Monthly.Month;
            if (requestedPeriod < currentPeriod)
            {
                return false;
            }

            if (requestedPeriod > currentPeriod)
            {
                Monthly = new MonthlyCounters(year, month);
            }

            return true;
        }
    }

    private sealed class MonthlyCounters(int year, int month) : UsageCounters
    {
        public int Year { get; } = year;

        public int Month { get; } = month;
    }

    private sealed class LifetimeCounters : UsageCounters
    {
    }

    private abstract class UsageCounters
    {
        private readonly OperationCounters[] _operations =
            Enum.GetValues<InferenceOperationCategory>()
                .Select(static _ => new OperationCounters())
                .ToArray();

        public long ProviderReportedConsumedTokens { get; private set; }

        public int SuccessfulResponses { get; private set; }

        public int UnknownUsageResponses { get; private set; }

        public bool RequiresQuotaReconciliation { get; set; }

        public void Record(ProviderInferenceAttempt attempt)
        {
            var operation = _operations[(int)attempt.OperationCategory];
            if (attempt.IsSuccessful)
            {
                SuccessfulResponses = SaturatingIncrement(SuccessfulResponses);
                operation.SuccessfulResponses = SaturatingIncrement(operation.SuccessfulResponses);
            }

            if (attempt.Usage is { } usage)
            {
                ProviderReportedConsumedTokens = SaturatingAdd(
                    ProviderReportedConsumedTokens,
                    usage.TotalTokens);
                operation.ProviderReportedConsumedTokens = SaturatingAdd(
                    operation.ProviderReportedConsumedTokens,
                    usage.TotalTokens);

                if (attempt.IsSuccessful)
                {
                    operation.SuccessfulInputTokens = SaturatingAdd(
                        operation.SuccessfulInputTokens,
                        usage.InputTokens);
                    operation.SuccessfulOutputTokens = SaturatingAdd(
                        operation.SuccessfulOutputTokens,
                        usage.OutputTokens);
                }
            }
            else
            {
                UnknownUsageResponses = SaturatingIncrement(UnknownUsageResponses);
                operation.UnknownUsageResponses = SaturatingIncrement(operation.UnknownUsageResponses);
                RequiresQuotaReconciliation = true;
            }
        }

        public IReadOnlyList<UsageOperationTotals> ToSnapshots()
        {
            var snapshots = new UsageOperationTotals[_operations.Length];
            for (var index = 0; index < _operations.Length; index++)
            {
                var operation = _operations[index];
                snapshots[index] = new UsageOperationTotals(
                    (InferenceOperationCategory)index,
                    operation.SuccessfulInputTokens,
                    operation.SuccessfulOutputTokens,
                    operation.ProviderReportedConsumedTokens,
                    operation.SuccessfulResponses,
                    operation.UnknownUsageResponses);
            }

            return Array.AsReadOnly(snapshots);
        }
    }

    private sealed class OperationCounters
    {
        public long SuccessfulInputTokens { get; set; }

        public long SuccessfulOutputTokens { get; set; }

        public long ProviderReportedConsumedTokens { get; set; }

        public int SuccessfulResponses { get; set; }

        public int UnknownUsageResponses { get; set; }
    }

    private sealed record Reservation(
        string ProviderId,
        string ModelId,
        string PoolId,
        long MaximumTokens,
        InferenceOperationCategory OperationCategory,
        DateTimeOffset ReservedAtUtc,
        bool TrackRateSample);

    private sealed record RateSample(DateTimeOffset OccurredAtUtc, long? Tokens);

    private sealed record IdempotencyEntry(
        ProviderInferenceAttempt Attempt,
        DateTimeOffset RetainUntilUtc);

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

    private static int SaturatingIncrement(int value) =>
        value == int.MaxValue ? int.MaxValue : value + 1;
}
