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

public enum ProviderTermsReviewStatus
{
    Unreviewed = 0,
    Allowed = 1,
    Caution = 2,
    Avoid = 3
}

public enum ProviderProxyUseStatus
{
    Unreviewed = 0,
    Permitted = 1,
    Restricted = 2,
    Prohibited = 3
}

public enum ProviderAccountEligibilityStatus
{
    Unknown = 0,
    VerifiedEligible = 1,
    GuardianConsentRequired = 2,
    Ineligible = 3
}

public enum ProviderRegionEligibilityStatus
{
    Unknown = 0,
    AvailableInUserRegion = 1,
    Restricted = 2
}

public enum ProviderZeroCostStatus
{
    Unknown = 0,
    VerifiedZeroCost = 1,
    PaymentMethodRequired = 2,
    DepositRequired = 3,
    Paid = 4
}

/// <summary>
/// Compliance evidence for one provider. The scheduler selects a provider only when every
/// gate is explicitly positive. Unknown, caution, guardian-required, payment-gated and
/// region-restricted profiles are never treated as eligible.
/// </summary>
public sealed class ProviderEligibilityProfile
{
    public ProviderEligibilityProfile(
        string providerId,
        ProviderTermsReviewStatus termsStatus,
        ProviderProxyUseStatus proxyUseStatus,
        ProviderAccountEligibilityStatus accountEligibilityStatus,
        ProviderRegionEligibilityStatus regionEligibilityStatus,
        ProviderZeroCostStatus zeroCostStatus,
        CatalogEvidenceStatus evidenceStatus,
        DateTimeOffset evidenceReviewedAtUtc,
        Uri officialTermsEvidenceUri,
        Uri officialFreeOfferEvidenceUri)
    {
        ProviderId = ProviderQuotaPool.NormalizeIdentifier(providerId, nameof(providerId));
        ValidateEnum(termsStatus, nameof(termsStatus));
        ValidateEnum(proxyUseStatus, nameof(proxyUseStatus));
        ValidateEnum(accountEligibilityStatus, nameof(accountEligibilityStatus));
        ValidateEnum(regionEligibilityStatus, nameof(regionEligibilityStatus));
        ValidateEnum(zeroCostStatus, nameof(zeroCostStatus));
        ValidateEnum(evidenceStatus, nameof(evidenceStatus));

        if (evidenceReviewedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Provider evidence timestamp must be UTC.", nameof(evidenceReviewedAtUtc));
        }

        ValidateEvidenceUri(officialTermsEvidenceUri, nameof(officialTermsEvidenceUri));
        ValidateEvidenceUri(officialFreeOfferEvidenceUri, nameof(officialFreeOfferEvidenceUri));

        TermsStatus = termsStatus;
        ProxyUseStatus = proxyUseStatus;
        AccountEligibilityStatus = accountEligibilityStatus;
        RegionEligibilityStatus = regionEligibilityStatus;
        ZeroCostStatus = zeroCostStatus;
        EvidenceStatus = evidenceStatus;
        EvidenceReviewedAtUtc = evidenceReviewedAtUtc;
        OfficialTermsEvidenceUri = officialTermsEvidenceUri;
        OfficialFreeOfferEvidenceUri = officialFreeOfferEvidenceUri;
    }

    public string ProviderId { get; }

    public ProviderTermsReviewStatus TermsStatus { get; }

    public ProviderProxyUseStatus ProxyUseStatus { get; }

    public ProviderAccountEligibilityStatus AccountEligibilityStatus { get; }

    public ProviderRegionEligibilityStatus RegionEligibilityStatus { get; }

    public ProviderZeroCostStatus ZeroCostStatus { get; }

    public CatalogEvidenceStatus EvidenceStatus { get; }

    public DateTimeOffset EvidenceReviewedAtUtc { get; }

    public Uri OfficialTermsEvidenceUri { get; }

    public Uri OfficialFreeOfferEvidenceUri { get; }

    internal bool IsEligibleAt(DateTimeOffset nowUtc) =>
        EvidenceStatus == CatalogEvidenceStatus.Current &&
        EvidenceReviewedAtUtc <= nowUtc &&
        TermsStatus == ProviderTermsReviewStatus.Allowed &&
        ProxyUseStatus == ProviderProxyUseStatus.Permitted &&
        AccountEligibilityStatus == ProviderAccountEligibilityStatus.VerifiedEligible &&
        RegionEligibilityStatus == ProviderRegionEligibilityStatus.AvailableInUserRegion &&
        ZeroCostStatus == ProviderZeroCostStatus.VerifiedZeroCost;

    private static void ValidateEnum<TEnum>(TEnum value, string parameterName)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private static void ValidateEvidenceUri(Uri uri, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri ||
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Provider evidence must use an absolute HTTPS URI.", parameterName);
        }
    }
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

    internal static string NormalizeIdentifier(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return value.Trim();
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
        ArgumentNullException.ThrowIfNull(capabilities);

        var normalizedCapabilities = capabilities.Distinct().ToArray();
        if (normalizedCapabilities.Length == 0)
        {
            throw new ArgumentException("At least one verified capability is required.", nameof(capabilities));
        }

        if (normalizedCapabilities.Any(static capability => !Enum.IsDefined(capability)))
        {
            throw new ArgumentOutOfRangeException(nameof(capabilities));
        }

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
    private readonly IReadOnlyDictionary<string, ProviderQuotaPool> _pools;
    private readonly IReadOnlyDictionary<string, ProviderEligibilityProfile> _providers;

    public FreeRouteCatalog(
        string catalogVersion,
        DateTimeOffset createdAtUtc,
        IEnumerable<ProviderQuotaPool> quotaPools,
        IEnumerable<ProviderEligibilityProfile> providerProfiles,
        IEnumerable<FreeModelRoute> routes)
    {
        CatalogVersion = ProviderQuotaPool.NormalizeIdentifier(catalogVersion, nameof(catalogVersion));

        if (createdAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Catalog timestamp must be UTC.", nameof(createdAtUtc));
        }

        ArgumentNullException.ThrowIfNull(quotaPools);
        ArgumentNullException.ThrowIfNull(providerProfiles);
        ArgumentNullException.ThrowIfNull(routes);

        var poolList = quotaPools.ToArray();
        var providerList = providerProfiles.ToArray();
        var routeList = routes.ToArray();

        if (poolList.Length == 0)
        {
            throw new ArgumentException("At least one quota pool is required.", nameof(quotaPools));
        }

        if (providerList.Length == 0)
        {
            throw new ArgumentException("At least one provider eligibility profile is required.", nameof(providerProfiles));
        }

        if (routeList.Length == 0)
        {
            throw new ArgumentException("At least one model route is required.", nameof(routes));
        }

        var providerMap = new Dictionary<string, ProviderEligibilityProfile>(StringComparer.OrdinalIgnoreCase);
        foreach (var provider in providerList)
        {
            ArgumentNullException.ThrowIfNull(provider);
            if (!providerMap.TryAdd(provider.ProviderId, provider))
            {
                throw new ArgumentException($"Duplicate provider profile ID '{provider.ProviderId}'.", nameof(providerProfiles));
            }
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

            if (!providerMap.ContainsKey(route.ProviderId))
            {
                throw new ArgumentException(
                    $"Route '{route.ProviderId}/{route.ModelId}' has no provider eligibility profile.",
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
        ProviderProfiles = Array.AsReadOnly(providerList);
        Routes = Array.AsReadOnly(routeList);
        _pools = new ReadOnlyDictionary<string, ProviderQuotaPool>(poolMap);
        _providers = new ReadOnlyDictionary<string, ProviderEligibilityProfile>(providerMap);
    }

    public string CatalogVersion { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public IReadOnlyList<ProviderQuotaPool> QuotaPools { get; }

    public IReadOnlyList<ProviderEligibilityProfile> ProviderProfiles { get; }

    public IReadOnlyList<FreeModelRoute> Routes { get; }

    public ProviderQuotaPool GetPool(string poolId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(poolId);
        return _pools.TryGetValue(poolId.Trim(), out var pool)
            ? pool
            : throw new KeyNotFoundException($"Quota pool '{poolId}' is not present in catalog '{CatalogVersion}'.");
    }

    public ProviderEligibilityProfile GetProvider(string providerId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        return _providers.TryGetValue(providerId.Trim(), out var provider)
            ? provider
            : throw new KeyNotFoundException($"Provider '{providerId}' is not present in catalog '{CatalogVersion}'.");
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
        long maximumReservationTokens)
    {
        ArgumentNullException.ThrowIfNull(requiredCapabilities);
        var capabilities = requiredCapabilities.Distinct().ToArray();

        if (capabilities.Length == 0)
        {
            throw new ArgumentException("At least one task capability is required.", nameof(requiredCapabilities));
        }

        if (capabilities.Any(static capability => !Enum.IsDefined(capability)))
        {
            throw new ArgumentOutOfRangeException(nameof(requiredCapabilities));
        }

        if (requiredContextTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredContextTokens));
        }

        if (maximumReservationTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumReservationTokens));
        }

        RequiredCapabilities = Array.AsReadOnly(capabilities);
        RequiredContextTokens = requiredContextTokens;
        MaximumReservationTokens = maximumReservationTokens;
    }

    public IReadOnlyList<InferenceCapability> RequiredCapabilities { get; }

    public int RequiredContextTokens { get; }

    public long MaximumReservationTokens { get; }
}
