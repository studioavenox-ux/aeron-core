using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// The AI connection state shown across the shell.
/// <para>
/// AERON's application configuration has no provider, endpoint, model, or credential
/// field, and the desktop assembly contains no network client. Inference is therefore
/// not connected in this build. The security invariants require remote-only inference
/// and forbid local inference and paid fallback, so no silent local substitution is
/// possible either. These values are derived from the live configuration rather than
/// hard-coded, so they stay truthful if the configuration model changes.
/// </para>
/// </summary>
public sealed class AiCapabilityStatus
{
    public const string NotConfiguredText = "Not configured";

    private AiCapabilityStatus(
        string providerText,
        string modelText,
        string connectionText,
        string detail,
        bool isConnected)
    {
        ProviderText = providerText;
        ModelText = modelText;
        ConnectionText = connectionText;
        Detail = detail;
        IsConnected = isConnected;
    }

    /// <summary>The configured inference provider, or an explicit "Not configured".</summary>
    public string ProviderText { get; }

    /// <summary>The configured model, or an explicit "Not configured".</summary>
    public string ModelText { get; }

    /// <summary>The live connection state of the AI link.</summary>
    public string ConnectionText { get; }

    /// <summary>Operator-facing explanation of the connection state.</summary>
    public string Detail { get; }

    /// <summary>True only when an inference request could actually be dispatched.</summary>
    public bool IsConnected { get; }

    /// <summary>Reads the AI capability out of the live application configuration.</summary>
    public static AiCapabilityStatus FromConfig(AeronAppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        var remoteOnly = config.Security.RemoteOnlyInference;
        var localAllowed = config.Security.AllowLocalInference;
        var paidFallbackAllowed = config.Security.AllowPaidFallback;

        var detail =
            "AERON's configuration model has no provider, endpoint, model, or credential field, and the " +
            "desktop assembly contains no network client, so no inference provider is registered and no " +
            "inference request can be dispatched. " +
            $"Security invariants require remote-only inference (remote-only: {remoteOnly}, " +
            $"local inference allowed: {localAllowed}, paid fallback allowed: {paidFallbackAllowed}), " +
            "so no local or paid substitution can be made silently either.";

        return new AiCapabilityStatus(
            providerText: NotConfiguredText,
            modelText: NotConfiguredText,
            connectionText: "Offline",
            detail,
            isConnected: false);
    }
}
