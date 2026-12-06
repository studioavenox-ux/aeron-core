using System.Collections.ObjectModel;
using Aeron.Contracts;
using Aeron.Core;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Security Dashboard — the Owner security surface.
/// <para>
/// This screen does not re-implement any security behaviour. It presents the existing,
/// approved <see cref="SecurityViewModel"/> — the same kernel calls, the same emergency
/// stop path, the same approval and vault semantics, and the same redacted audit view —
/// and adds presentation-only context around it. Nothing here can widen a boundary.
/// </para>
/// </summary>
public sealed class SecurityDashboardViewModel : ScreenViewModelBase
{
    private readonly SecurityViewModel _security;
    private readonly SecurityKernelStartupResult _startup;
    private readonly IAeronLogger _logger;

    private string _kernelStatusText = "Unknown";
    private StatusTone _kernelTone = StatusTone.Neutral;
    private string _kernelDiagnostic = string.Empty;
    private string _preemptionText = "Unknown";
    private StatusTone _preemptionTone = StatusTone.Neutral;

    public SecurityDashboardViewModel(
        SecurityViewModel security,
        SecurityKernelStartupResult startup,
        IAeronLogger logger)
        : base(
            AeronScreenKey.Security,
            "Security Dashboard",
            "Owner authority, approvals, the audit chain, and the emergency stop. Bound to the approved kernel.")
    {
        ArgumentNullException.ThrowIfNull(security);
        ArgumentNullException.ThrowIfNull(startup);
        ArgumentNullException.ThrowIfNull(logger);

        _security = security;
        _startup = startup;
        _logger = logger;

        Boundaries = [];
    }

    /// <summary>
    /// The existing approved security view model. The Emergency Stop button, the Owner
    /// unlock attempt, and the audit list are bound directly to it, so the approved
    /// implementation and its confirmation semantics are preserved exactly.
    /// </summary>
    public SecurityViewModel Security => _security;

    /// <summary>The boundaries this build enforces, each reported from live state.</summary>
    public ObservableCollection<CapabilityRowViewModel> Boundaries { get; }

    public string KernelStatusText
    {
        get => _kernelStatusText;
        private set => SetProperty(ref _kernelStatusText, value);
    }

    public StatusTone KernelTone
    {
        get => _kernelTone;
        private set => SetProperty(ref _kernelTone, value);
    }

    public string KernelDiagnostic
    {
        get => _kernelDiagnostic;
        private set => SetProperty(ref _kernelDiagnostic, value);
    }

    public string PreemptionText
    {
        get => _preemptionText;
        private set => SetProperty(ref _preemptionText, value);
    }

    public StatusTone PreemptionTone
    {
        get => _preemptionTone;
        private set => SetProperty(ref _preemptionTone, value);
    }

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // The approved view model owns its own refresh; calling it here keeps the
            // dashboard and the security surface in step without duplicating kernel logic.
            _security.Refresh();

            KernelStatusText = _startup.StatusText;
            KernelTone = _startup.IsOperational ? StatusTone.Success : StatusTone.Warning;
            KernelDiagnostic = _startup.Diagnostic;

            PreemptionText = _security.IsEmergencyStopActive
                ? "Emergency stop engaged — authentication, approvals, and dispatch are suspended."
                : "Emergency stop not engaged.";
            PreemptionTone = _security.IsEmergencyStopActive ? StatusTone.Error : StatusTone.Success;

            RefreshBoundaries();
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(SecurityDashboardViewModel), "Security dashboard refresh failed.", ex);
            KernelStatusText = "Unavailable";
            KernelTone = StatusTone.Error;
            KernelDiagnostic = ex.Message;
        }

        return Task.CompletedTask;
    }

    private void RefreshBoundaries()
    {
        Boundaries.Clear();

        Boundaries.Add(new CapabilityRowViewModel(
            "Owner authentication",
            _security.OwnerStatusDetail,
            _security.IsOwnerSurfaceUnlocked ? StatusTone.Success : StatusTone.Warning,
            isAvailable: _security.IsOwnerSurfaceUnlocked));

        Boundaries.Add(new CapabilityRowViewModel(
            "Audit ledger",
            _security.AuditStatusText + " — " + _security.AuditDetailText,
            _security.AuditStatusText.StartsWith("Verified", StringComparison.Ordinal)
                ? StatusTone.Success
                : StatusTone.Error,
            isAvailable: _security.AuditStatusText.StartsWith("Verified", StringComparison.Ordinal)));

        Boundaries.Add(new CapabilityRowViewModel(
            "Approval store",
            _security.ApprovalStatusText,
            _security.ApprovalStatusText.StartsWith("Durable", StringComparison.Ordinal)
                ? StatusTone.Success
                : StatusTone.Warning,
            isAvailable: _security.ApprovalStatusText.StartsWith("Durable", StringComparison.Ordinal)));

        Boundaries.Add(new CapabilityRowViewModel(
            "Credential vault",
            _security.VaultStatusText,
            StatusTone.Warning,
            isAvailable: false));

        Boundaries.Add(new CapabilityRowViewModel(
            "Emergency stop",
            _security.EmergencyStopText,
            _security.IsEmergencyStopActive ? StatusTone.Error : StatusTone.Success,
            isAvailable: true));
    }
}
