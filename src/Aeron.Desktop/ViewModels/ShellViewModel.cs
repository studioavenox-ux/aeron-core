using System.Collections.ObjectModel;
using Aeron.Contracts;
using Aeron.Core;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// The AERON application shell.
/// <para>
/// The shell owns the brand rail, the command bar, the reusable contextual
/// intelligence panel, the status bar, and the navigation between the seven
/// screens. It also keeps the Milestone 1 / M2 foundation behaviour alive by
/// holding the existing <see cref="MainWindowViewModel"/>, so close-to-tray,
/// minimise-to-tray, explicit exit, and the health refresh path are unchanged.
/// </para>
/// </summary>
public sealed class ShellViewModel : ObservableObject, IDisposable
{
    private readonly MainWindowViewModel _foundation;
    private readonly SecurityViewModel _security;
    private readonly SecurityKernelStartupResult _startup;
    private readonly IAppLifecycle _lifecycle;
    private readonly Func<MemoryRuntimeStatus> _memoryStatus;
    private readonly IAeronLogger _logger;
    private readonly Action<Action> _uiDispatcher;
    private IShellWindowController? _windowController;
    private readonly IAppPaths _paths;

    private readonly Dictionary<AeronScreenKey, IScreenViewModel> _screens = [];

    private IScreenViewModel _currentScreen;
    private string _screenTitle;
    private string _screenSubtitle;
    private bool _isMaximized;
    private string _versionText = "v0.0.0";
    private string _instanceId = string.Empty;
    private int _disposed;

    public ShellViewModel(
        MainWindowViewModel foundation,
        SecurityViewModel security,
        SecurityKernelStartupResult startup,
        IAppLifecycle lifecycle,
        IFoundationHealthService healthService,
        IAppPaths paths,
        Func<MemoryRuntimeStatus> memoryStatus,
        IAeronLogger logger,
        IShellWindowController? windowController = null,
        Action<Action>? uiDispatcher = null)
    {
        ArgumentNullException.ThrowIfNull(foundation);
        ArgumentNullException.ThrowIfNull(security);
        ArgumentNullException.ThrowIfNull(startup);
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(healthService);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(memoryStatus);
        ArgumentNullException.ThrowIfNull(logger);

        _foundation = foundation;
        _security = security;
        _startup = startup;
        _lifecycle = lifecycle;
        _paths = paths;
        _memoryStatus = memoryStatus;
        _logger = logger;
        _uiDispatcher = uiDispatcher ?? (static action => action());
        _windowController = windowController;

        // The foundation view model owns the lifecycle, tray, and health state. The shell
        // forwards the notifications it needs so the footer and the settings surface
        // never show a stale value.
        _foundation.PropertyChanged += OnFoundationPropertyChanged;

        RuntimePill = new StatusPillViewModel("Starting", StatusTone.Neutral, "Core runtime is starting");
        AiPill = new StatusPillViewModel("Offline", StatusTone.Warning, "AI connection is offline");
        OwnerPill = new StatusPillViewModel("Locked", StatusTone.Warning, "Owner control plane is locked");

        ContextPanel = new ContextPanelViewModel();

        AssistantWorkspace = new AssistantWorkspaceViewModel(
            lifecycle, _memoryStatus, GetAiStatus, GetSecurityStatus, NavigateTo, logger);
        ActiveConversation = new ActiveConversationViewModel(
            lifecycle, GetAiStatus, GetConfig, logger);
        VoiceInterface = new VoiceInterfaceViewModel(
            lifecycle, GetAiStatus, logger);
        Overview = new OverviewDashboardViewModel(
            healthService, lifecycle, _memoryStatus, GetSecurityStatus, logger);
        SecurityDashboard = new SecurityDashboardViewModel(security, startup, logger);
        Activity = new ActivityAuditViewModel(startup, logger);
        Settings = new SystemSettingsViewModel(
            lifecycle, _paths, _memoryStatus, GetSecurityStatus, foundation, logger);

        RegisterScreen(AssistantWorkspace);
        RegisterScreen(ActiveConversation);
        RegisterScreen(VoiceInterface);
        RegisterScreen(Overview);
        RegisterScreen(SecurityDashboard);
        RegisterScreen(Activity);
        RegisterScreen(Settings);

        NavigationItems = [];
        AssistantSurfaceItems = [];
        BuildNavigation();

        _currentScreen = AssistantWorkspace;
        _screenTitle = AssistantWorkspace.Title;
        _screenSubtitle = AssistantWorkspace.Subtitle;

        RefreshCommand = new AsyncRelayCommand(() => RefreshAllAsync(), logger: logger);
        NavigateCommand = new RelayCommand(OnNavigateRequested);
        MinimizeToTrayCommand = new RelayCommand(MinimizeToTray);
        RestoreWindowCommand = new RelayCommand(() => _foundation.RestoreWindow("UserCommand"));
        ToggleMaximizeCommand = new RelayCommand(ToggleMaximize);
        CloseWindowCommand = new RelayCommand(RequestClose);
        ExitApplicationCommand = new AsyncRelayCommand(
            () => _foundation.RequestExitAsync("User requested exit"),
            logger: logger);
    }

    /// <summary>The existing foundation view model. Preserved behaviour lives here.</summary>
    public MainWindowViewModel Foundation => _foundation;

    /// <summary>The approved security surface used by the Security Dashboard.</summary>
    public SecurityViewModel Security => _security;

    public AssistantWorkspaceViewModel AssistantWorkspace { get; }

    public ActiveConversationViewModel ActiveConversation { get; }

    public VoiceInterfaceViewModel VoiceInterface { get; }

    public OverviewDashboardViewModel Overview { get; }

    public SecurityDashboardViewModel SecurityDashboard { get; }

    public ActivityAuditViewModel Activity { get; }

    public SystemSettingsViewModel Settings { get; }

    /// <summary>The primary navigation rail.</summary>
    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    /// <summary>The assistant sub-surfaces, shown as a separate group in the rail.</summary>
    public ObservableCollection<NavigationItemViewModel> AssistantSurfaceItems { get; }

    /// <summary>The reusable contextual intelligence panel docked to the right.</summary>
    public ContextPanelViewModel ContextPanel { get; }

    public AsyncRelayCommand RefreshCommand { get; }

    public RelayCommand NavigateCommand { get; }

    public RelayCommand MinimizeToTrayCommand { get; }

    public RelayCommand RestoreWindowCommand { get; }

    public RelayCommand ToggleMaximizeCommand { get; }

    public RelayCommand CloseWindowCommand { get; }

    public AsyncRelayCommand ExitApplicationCommand { get; }

    /// <summary>The screen currently shown in the content area.</summary>
    public IScreenViewModel CurrentScreen
    {
        get => _currentScreen;
        private set => SetProperty(ref _currentScreen, value);
    }

    public string ScreenTitle
    {
        get => _screenTitle;
        private set => SetProperty(ref _screenTitle, value);
    }

    public string ScreenSubtitle
    {
        get => _screenSubtitle;
        private set => SetProperty(ref _screenSubtitle, value);
    }

    /// <summary>True while the host window is maximised.</summary>
    public bool IsMaximized
    {
        get => _isMaximized;
        private set => SetProperty(ref _isMaximized, value);
    }

    /// <summary>Core runtime state shown in the command bar.</summary>
    public StatusPillViewModel RuntimePill { get; }

    /// <summary>AI connection state shown in the command bar.</summary>
    public StatusPillViewModel AiPill { get; }

    /// <summary>Owner authority state shown in the command bar.</summary>
    public StatusPillViewModel OwnerPill { get; }

    public string VersionText
    {
        get => _versionText;
        private set => SetProperty(ref _versionText, value);
    }

    public string InstanceId
    {
        get => _instanceId;
        private set => SetProperty(ref _instanceId, value);
    }

    /// <summary>The status line shown in the shell footer.</summary>
    public string StatusMessage => _foundation.StatusMessage;

    /// <summary>The last health check timestamp shown in the shell footer.</summary>
    public string LastCheckedDisplay => _foundation.LastCheckedDisplay;

    /// <summary>
    /// Reads the live AI capability from the current configuration.
    /// </summary>
    public AiCapabilityStatus GetAiStatus() => AiCapabilityStatus.FromConfig(GetConfig());

    /// <summary>
    /// Reads the live security status from the kernel. When the kernel could not be
    /// constructed, an explicit unavailable snapshot is returned.
    /// </summary>
    public SecurityStatusSnapshot GetSecurityStatus()
    {
        var kernel = _startup.Kernel;

        if (kernel is null)
        {
            return ShellSecurityStatus.Unavailable(
                string.IsNullOrWhiteSpace(_startup.Diagnostic)
                    ? "The security kernel is unavailable; all security-dependent operations are denied."
                    : _startup.Diagnostic,
                DateTimeOffset.UtcNow);
        }

        try
        {
            return kernel.CaptureStatus();
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(ShellViewModel), "Security status capture failed.", ex);
            return ShellSecurityStatus.Unavailable(ex.Message, DateTimeOffset.UtcNow);
        }
    }

    /// <summary>The live application configuration.</summary>
    public AeronAppConfig GetConfig() => _lifecycle.CurrentConfig;

    /// <summary>The live storage paths.</summary>
    public IAppPaths GetPaths() => _paths;

    /// <summary>The live memory status. Persistent production memory stays disabled.</summary>
    public MemoryRuntimeStatus MemoryStatus => _memoryStatus();

    /// <summary>
    /// Attaches the host window so the shell can offer native window controls. The
    /// composition root calls this after the window exists.
    /// </summary>
    public void AttachWindowController(IShellWindowController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        _windowController = controller;
        IsMaximized = controller.IsMaximized;
    }

    /// <summary>Navigates to a screen and refreshes it against live state.</summary>
    public void NavigateTo(AeronScreenKey key) => _ = NavigateToAsync(key);

    /// <summary>
    /// Selects a screen and updates the shell chrome synchronously. The screen
    /// identity, the navigation selection, and the contextual panel change before
    /// the screen's own data is re-read, so the shell never shows a stale panel
    /// while a screen is still loading.
    /// <para>
    /// This is the synchronous half of <see cref="NavigateToAsync"/>. It is the entry
    /// point the visual-evidence harness uses, because it must be able to switch
    /// screens on the UI thread without pumping a dispatcher.
    /// </para>
    /// </summary>
    public void SelectScreen(AeronScreenKey key)
    {
        if (!_screens.TryGetValue(key, out var screen))
        {
            return;
        }

        CurrentScreen = screen;
        ScreenTitle = screen.Title;
        ScreenSubtitle = screen.Subtitle;

        foreach (var item in NavigationItems)
        {
            item.IsSelected = item.Key == key;
        }

        foreach (var item in AssistantSurfaceItems)
        {
            item.IsSelected = item.Key == key;
        }

        UpdateContextPanel();
    }

    /// <summary>
    /// Navigates to a screen and awaits the refresh of that screen against live state.
    /// The screen identity and the contextual panel update synchronously so the shell
    /// never shows a stale panel while the screen is still loading.
    /// </summary>
    public async Task NavigateToAsync(AeronScreenKey key)
    {
        SelectScreen(key);

        await RefreshCurrentAsync().ConfigureAwait(true);
    }

    /// <summary>Refreshes every screen and the command bar from live services.</summary>
    public async Task RefreshAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _foundation.RefreshHealthAsync(cancellationToken).ConfigureAwait(true);

            foreach (var screen in _screens.Values)
            {
                await screen.RefreshAsync(cancellationToken).ConfigureAwait(true);
            }

            _uiDispatcher(() =>
            {
                UpdateCommandBarState();
                UpdateContextPanel();
                OnPropertyChanged(nameof(StatusMessage));
                OnPropertyChanged(nameof(LastCheckedDisplay));
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(ShellViewModel), "Shell refresh failed.", ex);
            _uiDispatcher(() =>
            {
                RuntimePill.Text = "Unavailable";
                RuntimePill.Tone = StatusTone.Error;
                RuntimePill.AccessibilityDescription = "Core runtime state is unavailable";
            });
        }
    }

    private async Task RefreshCurrentAsync()
    {
        try
        {
            await _currentScreen.RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(ShellViewModel), "Screen refresh failed.", ex);
        }

        _uiDispatcher(UpdateContextPanel);
    }

    private void UpdateCommandBarState()
    {
        var lifecycleState = _lifecycle.CurrentState;

        RuntimePill.Text = lifecycleState.ToString();
        RuntimePill.Tone = lifecycleState switch
        {
            AppLifecycleState.Running => StatusTone.Success,
            AppLifecycleState.Faulted => StatusTone.Error,
            AppLifecycleState.Stopping or AppLifecycleState.Stopped => StatusTone.Warning,
            _ => StatusTone.Neutral
        };
        RuntimePill.AccessibilityDescription = $"Core runtime is {lifecycleState}";

        var ai = GetAiStatus();
        AiPill.Text = ai.ConnectionText;
        AiPill.Tone = ai.IsConnected ? StatusTone.Success : StatusTone.Warning;
        AiPill.AccessibilityDescription = $"AI connection is {ai.ConnectionText}. Provider {ai.ProviderText}.";

        var security = GetSecurityStatus();
        OwnerPill.Text = security.OwnerSessionActive
            ? "Owner active"
            : security.OwnerEnrolled
                ? "Owner enrolled"
                : "Owner locked";
        OwnerPill.Tone = security.OwnerSessionActive ? StatusTone.Success : StatusTone.Warning;
        OwnerPill.AccessibilityDescription =
            security.OwnerSessionActive
                ? "An Owner session is active"
                : "No authenticated Owner session is active";

        VersionText = $"v{_foundation.ApplicationVersion.TrimStart('v')}";
        InstanceId = _foundation.InstanceId;
        IsMaximized = _windowController?.IsMaximized ?? false;
    }

    /// <summary>
    /// Rebuilds the contextual intelligence panel for the current screen. Every entry
    /// comes from a live service; the panel never carries a stale or invented value.
    /// </summary>
    public void UpdateContextPanel()
    {
        var security = GetSecurityStatus();
        var ai = GetAiStatus();
        var memory = _memoryStatus();

        switch (CurrentScreen.Key)
        {
            case AeronScreenKey.AssistantWorkspace:
                ContextPanel.SetItems(
                    "Workspace intelligence",
                    "Live capability state for the assistant workspace.",
                    StatusTone.Primary,
                    [
                        new ContextPanelItemViewModel("Core runtime", RuntimePill.Text),
                        new ContextPanelItemViewModel("AI connection", ai.ConnectionText),
                        new ContextPanelItemViewModel("Provider", ai.ProviderText),
                        new ContextPanelItemViewModel("Model", ai.ModelText),
                        new ContextPanelItemViewModel("Owner", OwnerPill.Text),
                        new ContextPanelItemViewModel("Registered agents", security.RegisteredAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Memory", $"{memory.State} · {memory.Mode}"),
                        new ContextPanelItemViewModel("Audit sequence", security.AuditLastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture), isTechnical: true)
                    ]);
                break;

            case AeronScreenKey.ActiveConversation:
                ContextPanel.SetItems(
                    "Conversation intelligence",
                    "The provider and policy that would govern a live conversation.",
                    ai.IsConnected ? StatusTone.Success : StatusTone.Warning,
                    [
                        new ContextPanelItemViewModel("Provider", ai.ProviderText),
                        new ContextPanelItemViewModel("Model", ai.ModelText),
                        new ContextPanelItemViewModel("Connection", ai.ConnectionText),
                        new ContextPanelItemViewModel("Policy version", security.PolicyVersion, isTechnical: true),
                        new ContextPanelItemViewModel("Remote-only inference", "Enforced"),
                        new ContextPanelItemViewModel("Local inference", "Blocked"),
                        new ContextPanelItemViewModel("Paid fallback", "Blocked")
                    ]);
                break;

            case AeronScreenKey.VoiceInterface:
                ContextPanel.SetEmpty(
                    "Voice intelligence",
                    "No voice capability is registered, so there is no live signal to report.",
                    "Voice capture, wake word, synthesis, and transcription are all unavailable in this build. "
                    + "The panel stays empty rather than showing an invented signal.",
                    StatusTone.Warning);
                break;

            case AeronScreenKey.Overview:
                ContextPanel.SetItems(
                    "Runtime intelligence",
                    "Live foundation telemetry for this installation.",
                    StatusTone.Primary,
                    [
                        new ContextPanelItemViewModel("Application", VersionText),
                        new ContextPanelItemViewModel("Runtime", _foundation.RuntimeDescription, isTechnical: true),
                        new ContextPanelItemViewModel("Instance id", InstanceId, isTechnical: true),
                        new ContextPanelItemViewModel("Lifecycle", _lifecycle.CurrentState.ToString()),
                        new ContextPanelItemViewModel("Registered agents", security.RegisteredAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Pending approvals", security.PendingApprovals.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Audit sequence", security.AuditLastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture), isTechnical: true),
                        new ContextPanelItemViewModel("Memory", $"{memory.State} · {memory.Mode}"),
                        new ContextPanelItemViewModel("Policy version", security.PolicyVersion, isTechnical: true)
                    ]);
                break;

            case AeronScreenKey.Security:
                ContextPanel.SetItems(
                    "Security intelligence",
                    "Live authority, approval, and audit state.",
                    security.AuditStatus == SecuritySubsystemStatus.Healthy ? StatusTone.Success : StatusTone.Error,
                    [
                        new ContextPanelItemViewModel("Kernel", _startup.IsOperational ? "Operational" : "Fail-closed"),
                        new ContextPanelItemViewModel("Policy version", security.PolicyVersion, isTechnical: true),
                        new ContextPanelItemViewModel("Owner enrolled", security.OwnerEnrolled ? "Yes" : "No"),
                        new ContextPanelItemViewModel("Owner session", security.OwnerSessionActive ? "Active" : "None"),
                        new ContextPanelItemViewModel("Active sessions", security.ActiveSessionCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Registered agents", security.RegisteredAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Revoked agents", security.RevokedAgentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Pending approvals", security.PendingApprovals.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Audit status", security.AuditStatus.ToString()),
                        new ContextPanelItemViewModel("Audit sequence", security.AuditLastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture), isTechnical: true),
                        new ContextPanelItemViewModel("Emergency stop", security.EmergencyStopActive ? "Engaged" : "Not engaged")
                    ]);
                break;

            case AeronScreenKey.Activity:
                ContextPanel.SetItems(
                    "Audit intelligence",
                    "Integrity state of the durable, hash-chained ledger.",
                    StatusTone.Primary,
                    [
                        new ContextPanelItemViewModel("Integrity", Activity.IntegrityText),
                        new ContextPanelItemViewModel("Last sequence", Activity.LastSequenceText, isTechnical: true),
                        new ContextPanelItemViewModel("Records shown", Activity.RecordCountText),
                        new ContextPanelItemViewModel("Checkpoint anchor", Activity.CheckpointText),
                        new ContextPanelItemViewModel("Ledger kind", "Append-only, hash-chained", isTechnical: true),
                        new ContextPanelItemViewModel("Free text", "Never recorded")
                    ]);
                break;

            case AeronScreenKey.Settings:
                ContextPanel.SetItems(
                    "Configuration intelligence",
                    "The live configuration backing this installation.",
                    StatusTone.Primary,
                    [
                        new ContextPanelItemViewModel("Schema version", GetConfig().SchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                        new ContextPanelItemViewModel("Close to tray", Settings.CloseToTray ? "Enabled" : "Disabled"),
                        new ContextPanelItemViewModel("Log level", Settings.LogLevelText),
                        new ContextPanelItemViewModel("Memory", Settings.MemoryStateText),
                        new ContextPanelItemViewModel("OS baseline", Settings.OsBaselineText),
                        new ContextPanelItemViewModel("Policy version", security.PolicyVersion, isTechnical: true)
                    ]);
                break;

            default:
                ContextPanel.SetEmpty("Intelligence", "No data source is attached to this screen.", "Nothing to report.");
                break;
        }
    }

    /// <summary>Hides the window to the notification area through the approved path.</summary>
    public void MinimizeToTray() => _foundation.MinimizeToTray();

    /// <summary>Toggles the host window between maximised and restored.</summary>
    public void ToggleMaximize()
    {
        _windowController?.ToggleMaximize();
        IsMaximized = _windowController?.IsMaximized ?? false;
    }

    /// <summary>
    /// Requests a window close. The window applies the approved close-to-tray policy;
    /// the shell never closes the window directly.
    /// </summary>
    public void RequestClose()
    {
        if (_windowController is not null)
        {
            _windowController.RequestClose();
            return;
        }

        _ = _foundation.RequestExitAsync("Shell close requested");
    }

    private void RegisterScreen(IScreenViewModel screen) => _screens[screen.Key] = screen;

    private void BuildNavigation()
    {
        NavigationItems.Add(new NavigationItemViewModel(
            AeronScreenKey.AssistantWorkspace, "Assistant Workspace", NavigateTo));
        NavigationItems.Add(new NavigationItemViewModel(
            AeronScreenKey.Overview, "Overview", NavigateTo));
        NavigationItems.Add(new NavigationItemViewModel(
            AeronScreenKey.Security, "Security", NavigateTo));
        NavigationItems.Add(new NavigationItemViewModel(
            AeronScreenKey.Activity, "Activity & Audit", NavigateTo));
        NavigationItems.Add(new NavigationItemViewModel(
            AeronScreenKey.Settings, "Settings", NavigateTo));

        AssistantSurfaceItems.Add(new NavigationItemViewModel(
            AeronScreenKey.ActiveConversation, "Active Conversation", NavigateTo));
        AssistantSurfaceItems.Add(new NavigationItemViewModel(
            AeronScreenKey.VoiceInterface, "Voice Interface", NavigateTo));

        NavigationItems[0].IsSelected = true;
    }

    private void OnNavigateRequested(object? parameter)
    {
        switch (parameter)
        {
            case AeronScreenKey key:
                NavigateTo(key);
                break;
            case NavigationItemViewModel item:
                NavigateTo(item.Key);
                break;
            case string text when Enum.TryParse(text, ignoreCase: true, out AeronScreenKey parsed):
                NavigateTo(parsed);
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Disposes the shell. The foundation and security view models are owned by the
    /// composition root, so the shell does not dispose them here.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _foundation.PropertyChanged -= OnFoundationPropertyChanged;

        foreach (var screen in _screens.Values)
        {
            if (screen is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }

    private void OnFoundationPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainWindowViewModel.StatusMessage)
            or nameof(MainWindowViewModel.LastCheckedDisplay)
            or nameof(MainWindowViewModel.ApplicationVersion)
            or nameof(MainWindowViewModel.InstanceId))
        {
            OnPropertyChanged(e.PropertyName);
            return;
        }

        if (e.PropertyName == nameof(MainWindowViewModel.CloseToTray))
        {
            _ = Settings.RefreshAsync();
        }
    }
}
