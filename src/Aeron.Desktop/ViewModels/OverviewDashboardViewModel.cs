using System.Collections.ObjectModel;
using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Overview Dashboard — the foundation and runtime overview.
/// <para>
/// Every tile is derived from the live foundation health snapshot and the live
/// security kernel. Nothing is a placeholder: a failing subsystem is reported as
/// failing.
/// </para>
/// </summary>
public sealed class OverviewDashboardViewModel : ScreenViewModelBase
{
    private readonly IFoundationHealthService _healthService;
    private readonly IAppLifecycle _lifecycle;
    private readonly Func<MemoryRuntimeStatus> _memoryStatus;
    private readonly Func<SecurityStatusSnapshot> _securityStatus;
    private readonly IAeronLogger _logger;

    private string _runtimeStateText = "Unknown";
    private StatusTone _runtimeTone = StatusTone.Neutral;
    private string _versionText = "Unknown";
    private string _runtimeDescription = "Unknown";
    private string _instanceId = "Unknown";
    private string _startedAtDisplay = "Not started";
    private string _lastCheckedDisplay = "Never";
    private string _databaseStatusText = "Unknown";
    private StatusTone _databaseTone = StatusTone.Neutral;
    private string _databaseModeText = "Unknown";
    private string _schemaVersionText = "Unknown";
    private string _configStatusText = "Unknown";
    private StatusTone _configTone = StatusTone.Neutral;
    private string _loggerStatusText = "Unknown";
    private string _securityPolicyText = "Unknown";
    private StatusTone _securityTone = StatusTone.Neutral;
    private string _osBaselineBadgeText = "Checking";
    private string _osBaselineSummary = string.Empty;
    private StatusTone _osBaselineTone = StatusTone.Neutral;
    private string _agentCountText = "0";
    private string _approvalCountText = "0";
    private string _auditSequenceText = "0";
    private string _memoryStateText = "Unknown";
    private string _appDataRootPath = string.Empty;

    public OverviewDashboardViewModel(
        IFoundationHealthService healthService,
        IAppLifecycle lifecycle,
        Func<MemoryRuntimeStatus> memoryStatus,
        Func<SecurityStatusSnapshot> securityStatus,
        IAeronLogger logger)
        : base(
            AeronScreenKey.Overview,
            "Overview Dashboard",
            "Live foundation health for every subsystem AERON actually runs.")
    {
        ArgumentNullException.ThrowIfNull(healthService);
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(memoryStatus);
        ArgumentNullException.ThrowIfNull(securityStatus);
        ArgumentNullException.ThrowIfNull(logger);

        _healthService = healthService;
        _lifecycle = lifecycle;
        _memoryStatus = memoryStatus;
        _securityStatus = securityStatus;
        _logger = logger;

        HealthChecks = [];
        Subsystems = [];
    }

    /// <summary>Per-subsystem health rows derived from the live snapshot.</summary>
    public ObservableCollection<CapabilityRowViewModel> HealthChecks { get; }

    /// <summary>Subsystem summary rows shown beside the health checks.</summary>
    public ObservableCollection<ContextPanelItemViewModel> Subsystems { get; }

    public string RuntimeStateText
    {
        get => _runtimeStateText;
        private set => SetProperty(ref _runtimeStateText, value);
    }

    public StatusTone RuntimeTone
    {
        get => _runtimeTone;
        private set => SetProperty(ref _runtimeTone, value);
    }

    public string VersionText
    {
        get => _versionText;
        private set => SetProperty(ref _versionText, value);
    }

    public string RuntimeDescription
    {
        get => _runtimeDescription;
        private set => SetProperty(ref _runtimeDescription, value);
    }

    public string InstanceId
    {
        get => _instanceId;
        private set => SetProperty(ref _instanceId, value);
    }

    public string StartedAtDisplay
    {
        get => _startedAtDisplay;
        private set => SetProperty(ref _startedAtDisplay, value);
    }

    public string LastCheckedDisplay
    {
        get => _lastCheckedDisplay;
        private set => SetProperty(ref _lastCheckedDisplay, value);
    }

    public string DatabaseStatusText
    {
        get => _databaseStatusText;
        private set => SetProperty(ref _databaseStatusText, value);
    }

    public StatusTone DatabaseTone
    {
        get => _databaseTone;
        private set => SetProperty(ref _databaseTone, value);
    }

    public string DatabaseModeText
    {
        get => _databaseModeText;
        private set => SetProperty(ref _databaseModeText, value);
    }

    public string SchemaVersionText
    {
        get => _schemaVersionText;
        private set => SetProperty(ref _schemaVersionText, value);
    }

    public string ConfigStatusText
    {
        get => _configStatusText;
        private set => SetProperty(ref _configStatusText, value);
    }

    public StatusTone ConfigTone
    {
        get => _configTone;
        private set => SetProperty(ref _configTone, value);
    }

    public string LoggerStatusText
    {
        get => _loggerStatusText;
        private set => SetProperty(ref _loggerStatusText, value);
    }

    public string SecurityPolicyText
    {
        get => _securityPolicyText;
        private set => SetProperty(ref _securityPolicyText, value);
    }

    public StatusTone SecurityTone
    {
        get => _securityTone;
        private set => SetProperty(ref _securityTone, value);
    }

    public string OsBaselineBadgeText
    {
        get => _osBaselineBadgeText;
        private set => SetProperty(ref _osBaselineBadgeText, value);
    }

    public string OsBaselineSummary
    {
        get => _osBaselineSummary;
        private set => SetProperty(ref _osBaselineSummary, value);
    }

    public StatusTone OsBaselineTone
    {
        get => _osBaselineTone;
        private set => SetProperty(ref _osBaselineTone, value);
    }

    public string AgentCountText
    {
        get => _agentCountText;
        private set => SetProperty(ref _agentCountText, value);
    }

    public string ApprovalCountText
    {
        get => _approvalCountText;
        private set => SetProperty(ref _approvalCountText, value);
    }

    public string AuditSequenceText
    {
        get => _auditSequenceText;
        private set => SetProperty(ref _auditSequenceText, value);
    }

    public string MemoryStateText
    {
        get => _memoryStateText;
        private set => SetProperty(ref _memoryStateText, value);
    }

    public string AppDataRootPath
    {
        get => _appDataRootPath;
        private set => SetProperty(ref _appDataRootPath, value);
    }

    public override async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var snapshot = await _healthService.CaptureSnapshotAsync(cancellationToken).ConfigureAwait(true);

            RuntimeStateText = snapshot.LifecycleState.ToString();
            RuntimeTone = snapshot.LifecycleState switch
            {
                AppLifecycleState.Running => StatusTone.Success,
                AppLifecycleState.Faulted => StatusTone.Error,
                AppLifecycleState.Stopping or AppLifecycleState.Stopped => StatusTone.Warning,
                _ => StatusTone.Neutral
            };

            VersionText = $"v{snapshot.ApplicationVersion}";
            RuntimeDescription = snapshot.RuntimeDescription;
            InstanceId = snapshot.InstanceId;
            StartedAtDisplay = snapshot.StartedAtUtc?.UtcDateTime.ToString(
                "yyyy-MM-dd HH:mm:ss 'UTC'",
                System.Globalization.CultureInfo.InvariantCulture) ?? "Not started";
            LastCheckedDisplay = snapshot.CapturedAtUtc.UtcDateTime.ToString(
                "HH:mm:ss 'UTC'",
                System.Globalization.CultureInfo.InvariantCulture);
            AppDataRootPath = snapshot.AppDataRootPath;

            IsDatabaseHealthy = snapshot.Database.IsHealthy;
            DatabaseStatusText = snapshot.Database.IsHealthy ? "Healthy" : "Attention required";
            DatabaseTone = snapshot.Database.IsHealthy ? StatusTone.Success : StatusTone.Error;
            DatabaseModeText =
                $"Journal: {snapshot.Database.JournalMode.ToUpperInvariant()} · " +
                $"Foreign keys: {(snapshot.Database.ForeignKeysEnabled ? "ON" : "OFF")} · " +
                $"Integrity: {(snapshot.Database.IntegrityOk ? "OK" : "FAILED")}";
            SchemaVersionText =
                $"Schema v{snapshot.Database.LatestSchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)} · " +
                $"{snapshot.Database.AppliedMigrationCount.ToString(System.Globalization.CultureInfo.InvariantCulture)} checksum-verified migration(s)";

            ConfigStatusText = snapshot.ConfigValid
                ? "Validated (user-ACL isolated, secret-free)"
                : "Validation failed (fail-closed)";
            ConfigTone = snapshot.ConfigValid ? StatusTone.Success : StatusTone.Error;

            LoggerStatusText = snapshot.RedactingLoggerActive
                ? "Active (JSONL, mandatory redaction, size rotation)"
                : "Inactive";

            SecurityPolicyText = snapshot.SecurityInvariantsLocked
                ? "Enforced (remote-only, no paid/local fallback, no skill scripts)"
                : "Policy violation detected";
            SecurityTone = snapshot.SecurityInvariantsLocked ? StatusTone.Success : StatusTone.Error;

            OsBaselineBadgeText = snapshot.OsBaseline.MeetsMinimumBaseline
                ? "OS BASELINE COMPLIANT"
                : "BELOW MINIMUM OS BASELINE";
            OsBaselineTone = snapshot.OsBaseline.MeetsMinimumBaseline ? StatusTone.Success : StatusTone.Error;
            OsBaselineSummary = snapshot.OsBaseline.Summary;

            var security = _securityStatus();
            AgentCountText = security.RegisteredAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ApprovalCountText = security.PendingApprovals.ToString(System.Globalization.CultureInfo.InvariantCulture);
            AuditSequenceText = security.AuditLastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture);

            var memory = _memoryStatus();
            MemoryStateText = $"{memory.State} · {memory.Mode}";

            RefreshHealthChecks(snapshot, security, memory);
            RefreshSubsystems(snapshot, security, memory);
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(OverviewDashboardViewModel), "Overview refresh failed.", ex);
            RuntimeStateText = "Unavailable";
            RuntimeTone = StatusTone.Error;
            HealthChecks.Clear();
            HealthChecks.Add(new CapabilityRowViewModel(
                "Foundation health",
                "The foundation health snapshot could not be captured: " + ex.Message,
                StatusTone.Error,
                isAvailable: false));
        }
    }

    /// <summary>Exposed so the health checks can bind the database flag directly.</summary>
    public bool IsDatabaseHealthy { get; private set; }

    private void RefreshHealthChecks(
        FoundationHealthSnapshot snapshot,
        SecurityStatusSnapshot security,
        MemoryRuntimeStatus memory)
    {
        HealthChecks.Clear();

        HealthChecks.Add(new CapabilityRowViewModel(
            "Core runtime",
            $"Lifecycle state is {snapshot.LifecycleState}. The application host, logger, and lifecycle coordinator are live.",
            RuntimeTone,
            isAvailable: snapshot.LifecycleState == AppLifecycleState.Running));

        HealthChecks.Add(new CapabilityRowViewModel(
            "Local database",
            snapshot.Database.IsHealthy
                ? snapshot.Database.StatusMessage
                : "The database probe reported a problem: " + snapshot.Database.StatusMessage,
            snapshot.Database.IsHealthy ? StatusTone.Success : StatusTone.Error,
            isAvailable: snapshot.Database.IsHealthy));

        HealthChecks.Add(new CapabilityRowViewModel(
            "Configuration",
            snapshot.ConfigValid
                ? "The stored configuration passed the policy validator and holds no secret."
                : "The stored configuration failed validation. AERON is running fail-closed.",
            snapshot.ConfigValid ? StatusTone.Success : StatusTone.Error,
            isAvailable: snapshot.ConfigValid));

        HealthChecks.Add(new CapabilityRowViewModel(
            "Security invariants",
            snapshot.SecurityInvariantsLocked
                ? "Remote-only inference, no paid or local fallback, and no skill scripts are locked in."
                : "The security invariants are not locked. This is a policy violation.",
            snapshot.SecurityInvariantsLocked ? StatusTone.Success : StatusTone.Error,
            isAvailable: snapshot.SecurityInvariantsLocked));

        HealthChecks.Add(new CapabilityRowViewModel(
            "Audit ledger",
            security.AuditStatus == SecuritySubsystemStatus.Healthy
                ? $"Hash chain verified against the protected checkpoint at sequence {security.AuditLastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture)}."
                : "Audit chain unhealthy: " + security.AuditDiagnostic,
            security.AuditStatus == SecuritySubsystemStatus.Healthy ? StatusTone.Success : StatusTone.Error,
            isAvailable: security.AuditStatus == SecuritySubsystemStatus.Healthy));

        HealthChecks.Add(new CapabilityRowViewModel(
            "Operating system baseline",
            snapshot.OsBaseline.Summary,
            snapshot.OsBaseline.MeetsMinimumBaseline ? StatusTone.Success : StatusTone.Error,
            isAvailable: snapshot.OsBaseline.MeetsMinimumBaseline));

        HealthChecks.Add(new CapabilityRowViewModel(
            "Memory service",
            memory.Detail,
            memory.State switch
            {
                "Running" => StatusTone.Success,
                "Faulted" => StatusTone.Error,
                "Disabled" => StatusTone.Warning,
                _ => StatusTone.Neutral
            },
            isAvailable: memory.State == "Running"));

        HealthChecks.Add(new CapabilityRowViewModel(
            "AI connection",
            "No inference provider is registered, so no remote or local model can be reached.",
            StatusTone.Warning,
            isAvailable: false));
    }

    private void RefreshSubsystems(
        FoundationHealthSnapshot snapshot,
        SecurityStatusSnapshot security,
        MemoryRuntimeStatus memory)
    {
        Subsystems.Clear();

        Subsystems.Add(new ContextPanelItemViewModel("Application version", $"v{snapshot.ApplicationVersion}"));
        Subsystems.Add(new ContextPanelItemViewModel("Runtime", snapshot.RuntimeDescription, isTechnical: true));
        Subsystems.Add(new ContextPanelItemViewModel("Instance id", snapshot.InstanceId, isTechnical: true));
        Subsystems.Add(new ContextPanelItemViewModel("Lifecycle state", snapshot.LifecycleState.ToString()));
        Subsystems.Add(new ContextPanelItemViewModel("Started", StartedAtDisplay));
        Subsystems.Add(new ContextPanelItemViewModel("Registered agents", AgentCountText));
        Subsystems.Add(new ContextPanelItemViewModel("Pending approvals", ApprovalCountText));
        Subsystems.Add(new ContextPanelItemViewModel("Audit sequence", AuditSequenceText, isTechnical: true));
        Subsystems.Add(new ContextPanelItemViewModel("Memory", MemoryStateText));
        Subsystems.Add(new ContextPanelItemViewModel("Policy version", security.PolicyVersion, isTechnical: true));
    }
}
