using System.Collections.ObjectModel;

namespace Aeron.Core.Inference;

/// <summary>
/// Capabilities a remote model route has explicitly been verified to support.
/// </summary>
public enum InferenceCapability
{
    GeneralChat = 0,
    Coding = 1,
    Reasoning = 2,
    ToolCalling = 3,
    Vision = 4
}

/// <summary>
/// Bounds capability input enumeration before any collection can grow without limit.
/// The maximum matches the currently defined capability vocabulary; duplicate entries are
/// accepted, but the raw enumerable itself is also bounded to prevent endless duplicate streams.
/// </summary>
internal static class InferenceCapabilityCollection
{
    public const int MaximumCount = 5;

    public static InferenceCapability[] MaterializeBounded(
        IEnumerable<InferenceCapability> source,
        string parameterName)
    {
        ArgumentNullException.ThrowIfNull(source);

        var unique = new HashSet<InferenceCapability>();
        var observed = 0;
        foreach (var capability in source)
        {
            if (observed == MaximumCount)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    $"At most {MaximumCount} capability values may be supplied.");
            }

            observed++;
            if (!Enum.IsDefined(capability))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }

            unique.Add(capability);
        }

        if (unique.Count == 0)
        {
            throw new ArgumentException("At least one capability is required.", parameterName);
        }

        return unique.ToArray();
    }
}

/// <summary>
/// The purpose of one inference request. Only successful Generation usage contributes to the
/// product's 1B-token generation objective; other categories remain separately accounted.
/// </summary>
public enum InferenceOperationCategory
{
    Generation = 0,
    Retrieval = 1,
    Embedding = 2,
    Reranking = 3,
    Other = 4
}

/// <summary>
/// A route is selectable only after its zero-cost status, provider terms, account eligibility,
/// geography and required Owner approvals have been reviewed.
/// </summary>
public enum FreeRouteApprovalStatus
{
    Excluded = 0,
    PendingReview = 1,
    ApprovedZeroCost = 2
}

public enum ProviderRouteConnectionState
{
    Disconnected = 0,
    Connected = 1
}

public enum CatalogEvidenceStatus
{
    Missing = 0,
    Stale = 1,
    Current = 2
}

/// <summary>
/// Quota limits apply to a provider quota pool, not to each model ID. Nullable limits mean
/// the provider has not published a numeric limit; they do not mean unlimited service.
/// </summary>
public sealed class ProviderQuotaPool
{
    public ProviderQuotaPool(
        string poolId,
        long? monthlyTokenLimit,
        int? requestsPerMinuteLimit,
        long? tokensPerMinuteLimit,
        int? maxConcurrentRequests,
        CatalogEvidenceStatus evidenceStatus,
        DateTimeOffset evidenceReviewedAtUtc)
    {
        PoolId = NormalizeIdentifier(poolId, nameof(poolId));
        ValidatePositive(monthlyTokenLimit, nameof(monthlyTokenLimit));
        ValidatePositive(requestsPerMinuteLimit, nameof(requestsPerMinuteLimit));
        ValidatePositive(tokensPerMinuteLimit, nameof(tokensPerMinuteLimit));
        ValidatePositive(maxConcurrentRequests, nameof(maxConcurrentRequests));
        ValidateEvidenceStatus(evidenceStatus);

        if (evidenceReviewedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Quota evidence timestamp must be UTC.", nameof(evidenceReviewedAtUtc));
        }

        MonthlyTokenLimit = monthlyTokenLimit;
        RequestsPerMinuteLimit = requestsPerMinuteLimit;
        TokensPerMinuteLimit = tokensPerMinuteLimit;
        MaxConcurrentRequests = maxConcurrentRequests;
        EvidenceStatus = evidenceStatus;
        EvidenceReviewedAtUtc = evidenceReviewedAtUtc;
    }

    public string PoolId { get; }

    public long? MonthlyTokenLimit { get; }

    public int? RequestsPerMinuteLimit { get; }

    public long? TokensPerMinuteLimit { get; }

    public int? MaxConcurrentRequests { get; }

    public CatalogEvidenceStatus EvidenceStatus { get; }

    public DateTimeOffset EvidenceReviewedAtUtc { get; }

    private static void ValidatePositive(long? value, string parameterName)
    {
        if (value is <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "A published quota limit must be greater than zero.");
        }
    }

    private static void ValidatePositive(int? value, string parameterName)
    {
        if (value is <= 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, "A published quota limit must be greater than zero.");
        }
    }

    private static void ValidateEvidenceStatus(CatalogEvidenceStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }
    }

    public const int MaximumIdentifierLength = 128;

    internal static string NormalizeIdentifier(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var normalized = value.Trim();
        if (normalized.Length > MaximumIdentifierLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Identifiers must not exceed {MaximumIdentifierLength} characters.");
        }

        return normalized;
    }
}

/// <summary>
/// Metadata for a single model route. This record contains no endpoint, credential, prompt,
/// or response-body data.
/// </summary>
public sealed class FreeModelRoute
{
    public FreeModelRoute(
        string providerId,
        string modelId,
        string quotaPoolId,
        IEnumerable<InferenceCapability> capabilities,
        int maxContextTokens,
        int routingPriority,
        FreeRouteApprovalStatus approvalStatus,
        ProviderRouteConnectionState connectionState,
        CatalogEvidenceStatus evidenceStatus,
        DateTimeOffset evidenceReviewedAtUtc)
    {
        ProviderId = ProviderQuotaPool.NormalizeIdentifier(providerId, nameof(providerId));
        ModelId = ProviderQuotaPool.NormalizeIdentifier(modelId, nameof(modelId));
        QuotaPoolId = ProviderQuotaPool.NormalizeIdentifier(quotaPoolId, nameof(quotaPoolId));
        var normalizedCapabilities = InferenceCapabilityCollection.MaterializeBounded(
            capabilities,
            nameof(capabilities));

        if (maxContextTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxContextTokens));
        }

        if (routingPriority is < 0 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(routingPriority));
        }

        if (!Enum.IsDefined(approvalStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(approvalStatus));
        }

        if (!Enum.IsDefined(connectionState))
        {
            throw new ArgumentOutOfRangeException(nameof(connectionState));
        }

        if (!Enum.IsDefined(evidenceStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(evidenceStatus));
        }

        if (evidenceReviewedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Route evidence timestamp must be UTC.", nameof(evidenceReviewedAtUtc));
        }

        Capabilities = new ReadOnlyCollection<InferenceCapability>(normalizedCapabilities);
        MaxContextTokens = maxContextTokens;
        RoutingPriority = routingPriority;
        ApprovalStatus = approvalStatus;
        ConnectionState = connectionState;
        EvidenceStatus = evidenceStatus;
        EvidenceReviewedAtUtc = evidenceReviewedAtUtc;
    }

    public string ProviderId { get; }

    public string ModelId { get; }

    public string QuotaPoolId { get; }

    public IReadOnlyList<InferenceCapability> Capabilities { get; }

    public int MaxContextTokens { get; }

    /// <summary>Lower values are preferred; equal priorities are balanced by quota utilization.</summary>
    public int RoutingPriority { get; }

    public FreeRouteApprovalStatus ApprovalStatus { get; }

    public ProviderRouteConnectionState ConnectionState { get; }

    public CatalogEvidenceStatus EvidenceStatus { get; }

    public DateTimeOffset EvidenceReviewedAtUtc { get; }

    internal bool Supports(InferenceTaskRequirements requirements) =>
        MaxContextTokens >= requirements.RequiredContextTokens &&
        requirements.RequiredCapabilities.All(Capabilities.Contains);
}

/// <summary>
/// Immutable catalog snapshot. Shared quota pools are represented exactly once and routes
/// refer to the shared pool by ID.
/// </summary>
public sealed class FreeRouteCatalog
{
    public const int MaximumQuotaPools = 256;
    public const int MaximumRoutes = 2048;

    private readonly IReadOnlyDictionary<string, ProviderQuotaPool> _pools;

    public FreeRouteCatalog(
        string catalogVersion,
        DateTimeOffset createdAtUtc,
        IEnumerable<ProviderQuotaPool> quotaPools,
        IEnumerable<FreeModelRoute> routes)
    {
        CatalogVersion = ProviderQuotaPool.NormalizeIdentifier(catalogVersion, nameof(catalogVersion));

        if (createdAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Catalog timestamp must be UTC.", nameof(createdAtUtc));
        }

        ArgumentNullException.ThrowIfNull(quotaPools);
        ArgumentNullException.ThrowIfNull(routes);

        var poolList = MaterializeBounded(
            quotaPools,
            MaximumQuotaPools,
            nameof(quotaPools),
            "quota pools");
        var routeList = MaterializeBounded(
            routes,
            MaximumRoutes,
            nameof(routes),
            "model routes");

        if (poolList.Length == 0)
        {
            throw new ArgumentException("At least one quota pool is required.", nameof(quotaPools));
        }

        if (poolList.Length > MaximumQuotaPools)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quotaPools),
                $"A catalog may contain at most {MaximumQuotaPools} quota pools.");
        }

        if (routeList.Length == 0)
        {
            throw new ArgumentException("At least one model route is required.", nameof(routes));
        }

        if (routeList.Length > MaximumRoutes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(routes),
                $"A catalog may contain at most {MaximumRoutes} model routes.");
        }

        var poolMap = new Dictionary<string, ProviderQuotaPool>(StringComparer.OrdinalIgnoreCase);
        foreach (var pool in poolList)
        {
            ArgumentNullException.ThrowIfNull(pool);
            if (!poolMap.TryAdd(pool.PoolId, pool))
            {
                throw new ArgumentException($"Duplicate quota pool ID '{pool.PoolId}'.", nameof(quotaPools));
            }
        }

        var routeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var route in routeList)
        {
            ArgumentNullException.ThrowIfNull(route);

            if (!poolMap.ContainsKey(route.QuotaPoolId))
            {
                throw new ArgumentException(
                    $"Route '{route.ProviderId}/{route.ModelId}' references unknown quota pool '{route.QuotaPoolId}'.",
                    nameof(routes));
            }

            var routeKey = $"{route.ProviderId}\u001f{route.ModelId}";
            if (!routeKeys.Add(routeKey))
            {
                throw new ArgumentException(
                    $"Duplicate route '{route.ProviderId}/{route.ModelId}'.",
                    nameof(routes));
            }
        }

        CreatedAtUtc = createdAtUtc;
        QuotaPools = Array.AsReadOnly(poolList);
        Routes = Array.AsReadOnly(routeList);
        _pools = new ReadOnlyDictionary<string, ProviderQuotaPool>(poolMap);
    }

    private static T[] MaterializeBounded<T>(
        IEnumerable<T> source,
        int maximumCount,
        string parameterName,
        string itemName)
    {
        var items = new List<T>(maximumCount);
        foreach (var item in source)
        {
            if (items.Count == maximumCount)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    $"A catalog may contain at most {maximumCount} {itemName}.");
            }

            items.Add(item);
        }

        return items.ToArray();
    }

    public string CatalogVersion { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public IReadOnlyList<ProviderQuotaPool> QuotaPools { get; }

    public IReadOnlyList<FreeModelRoute> Routes { get; }

    public ProviderQuotaPool GetPool(string poolId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(poolId);
        return _pools.TryGetValue(poolId.Trim(), out var pool)
            ? pool
            : throw new KeyNotFoundException($"Quota pool '{poolId}' is not present in catalog '{CatalogVersion}'.");
    }
}

/// <summary>
/// Requirements for one inference task. MaximumReservationTokens is a routing budget, not
/// a claim about actual usage; only provider-reported usage is later recorded.
/// </summary>
public sealed class InferenceTaskRequirements
{
    public InferenceTaskRequirements(
        IEnumerable<InferenceCapability> requiredCapabilities,
        int requiredContextTokens,
        long maximumReservationTokens,
        InferenceOperationCategory operationCategory = InferenceOperationCategory.Generation)
    {
        var capabilities = InferenceCapabilityCollection.MaterializeBounded(
            requiredCapabilities,
            nameof(requiredCapabilities));

        if (requiredContextTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredContextTokens));
        }

        if (maximumReservationTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumReservationTokens));
        }

        if (!Enum.IsDefined(operationCategory))
        {
            throw new ArgumentOutOfRangeException(nameof(operationCategory));
        }

        RequiredCapabilities = Array.AsReadOnly(capabilities);
        RequiredContextTokens = requiredContextTokens;
        MaximumReservationTokens = maximumReservationTokens;
        OperationCategory = operationCategory;
    }

    public IReadOnlyList<InferenceCapability> RequiredCapabilities { get; }

    public int RequiredContextTokens { get; }

    public long MaximumReservationTokens { get; }

    public InferenceOperationCategory OperationCategory { get; }
}
