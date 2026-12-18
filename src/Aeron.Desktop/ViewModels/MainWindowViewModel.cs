using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Aeron.Contracts;
using Aeron.Desktop.Tray;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Decision produced when the user clicks the main window close button (X).
/// </summary>
public enum WindowCloseAction
{
    MinimizeToTray = 0,

    /// <summary>The window may close: explicit exit has completed (or close-to-tray is off and the caller routes to exit).</summary>
    AllowShutdown = 1,

    /// <summary>An explicit exit is in flight or blocked. The window must stay open and visible.</summary>
    KeepRunning = 2
}

/// <summary>
/// MVVM presentation state for AERON's Milestone 1 Foundation window.
/// Contains zero direct SQLite, filesystem, or network dependencies and keeps all
/// close-to-tray, activation, and exit state transitions independently unit-testable.
/// </summary>
public sealed class MainWindowViewModel : INotifyPropertyChanged, IDisposable
{
    /// <summary>
    /// How long the explicit Exit waits for the single lifecycle stop before telling the owner that
    /// shutdown is still in progress. The stop is NOT cancelled on timeout (IAppLifecycle has no
    /// cancellation); its eventual outcome is observed and applied exactly once.
    /// </summary>
    public static readonly TimeSpan DefaultExitStopTimeout = TimeSpan.FromSeconds(15);

    private readonly IAppLifecycle _lifecycle;
    private readonly IFoundationHealthService _healthService;
    private readonly ICoreEventBus _eventBus;
    private readonly ISystemTrayService _trayService;
    private readonly IAeronLogger _logger;
    private readonly Action<Action> _uiDispatcher;
    private readonly List<IDisposable> _subscriptions = [];

    private string _applicationVersion = "0.1.0";
    private string _runtimeDescription = ".NET 10";
    private string _instanceId = string.Empty;
    private string _lifecycleStateText = AppLifecycleState.Uninitialized.ToString();
    private string _startedAtDisplay = "Pending";
    private string _lastCheckedDisplay = "Pending";
    private string _appDataRootPath = string.Empty;
    private string _configStatusText = "Validating";
    private string _databaseStatusText = "Initializing";
    private string _databaseModeText = "WAL / FK=ON";
    private string _schemaVersionText = "v1";
    private string _loggerStatusText = "Active (Redaction Enforced)";
    private string _securityPolicyText = "Locked (Remote-Only · Zero Paid/Local Fallback · No v1 Skill Scripts)";
    private string _osBaselineBadgeText = "Checking";
    private string _osBaselineSummary = string.Empty;
    private string _statusMessage = "Initializing AERON foundation...";
    private string _exitStatusText = string.Empty;
    private bool _meetsOsBaseline = true;
    private bool _isDatabaseHealthy;
    private bool _areSecurityInvariantsLocked;
    private bool _closeToTray = true;
    private bool _isHiddenToTray;
    private bool _isWindowVisible = true;
    private bool _suppressCloseToTraySave;
    private readonly object _exitLock = new();
    private readonly TimeSpan _exitStopTimeout;
    private Task? _lifecycleStop;      // the single lifecycle stop operation of the current attempt
    private Task? _appliedStop;        // the last stop operation whose outcome has been applied
    private bool _stopStarting;        // a stop is being issued; re-entrant requests must not start another
    private bool _exitRequested;       // an explicit exit has started and has not been withdrawn
    private bool _exitCompleted;       // lifecycle reached Stopped; shutdown has been authorized
    private bool _retryAllowed;        // the last failed stop left the lifecycle Running, so a fresh stop is safe
    private int _disposed;

    public MainWindowViewModel(
        IAppLifecycle lifecycle,
        IFoundationHealthService healthService,
        ICoreEventBus eventBus,
        ISystemTrayService trayService,
        IAeronLogger logger,
        Action<Action>? uiDispatcher = null,
        SecurityViewModel? security = null,
        TimeSpan? exitStopTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(healthService);
        ArgumentNullException.ThrowIfNull(eventBus);
        ArgumentNullException.ThrowIfNull(trayService);
        ArgumentNullException.ThrowIfNull(logger);

        _lifecycle = lifecycle;
        _healthService = healthService;
        _eventBus = eventBus;
        _trayService = trayService;
        _logger = logger;
        _uiDispatcher = uiDispatcher ?? (static action => action());
        Security = security;
        _exitStopTimeout = exitStopTimeout ?? DefaultExitStopTimeout;
        if (_exitStopTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(exitStopTimeout), "Exit timeout must be positive.");
        }

        _instanceId = lifecycle.InstanceId;
        _lifecycleStateText = lifecycle.CurrentState.ToString();
        _closeToTray = lifecycle.CurrentConfig.Window.CloseToTray;

        RefreshCommand = new AsyncRelayCommand(() => RefreshHealthAsync(), logger: _logger);
        MinimizeToTrayCommand = new RelayCommand(MinimizeToTray);
        RestoreWindowCommand = new RelayCommand(() => RestoreWindow("UserCommand"));
        ExitApplicationCommand = new AsyncRelayCommand(() => RequestExitAsync("User requested exit"), logger: _logger);

        _trayService.OpenRequested += OnTrayOpenRequested;
        _trayService.MinimizeToTrayRequested += OnTrayMinimizeRequested;
        _trayService.ExitRequested += OnTrayExitRequested;

        _subscriptions.Add(_eventBus.Subscribe<LifecycleStateChangedEvent>(OnLifecycleStateChanged));
        _subscriptions.Add(_eventBus.Subscribe<WindowActivationRequestedEvent>(OnActivationRequested));
        _subscriptions.Add(_eventBus.Subscribe<ConfigurationUpdatedEvent>(OnConfigurationUpdated));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? HideToTrayRequested;
    public event EventHandler? RestoreWindowRequested;
    public event EventHandler? ShutdownApplicationRequested;

    /// <summary>
    /// M2 Owner security surface. Null only in foundation-only test constructions; the
    /// production shell always supplies one so security status is never hidden.
    /// </summary>
    public SecurityViewModel? Security { get; }

    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand MinimizeToTrayCommand { get; }
    public RelayCommand RestoreWindowCommand { get; }
    public AsyncRelayCommand ExitApplicationCommand { get; }

    public string ApplicationVersion
    {
        get => _applicationVersion;
        private set => SetProperty(ref _applicationVersion, value);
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

    public string LifecycleStateText
    {
        get => _lifecycleStateText;
        private set => SetProperty(ref _lifecycleStateText, value);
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

    public string AppDataRootPath
    {
        get => _appDataRootPath;
        private set => SetProperty(ref _appDataRootPath, value);
    }

    public string ConfigStatusText
    {
        get => _configStatusText;
        private set => SetProperty(ref _configStatusText, value);
    }

    public string DatabaseStatusText
    {
        get => _databaseStatusText;
        private set => SetProperty(ref _databaseStatusText, value);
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

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool MeetsOsBaseline
    {
        get => _meetsOsBaseline;
        private set => SetProperty(ref _meetsOsBaseline, value);
    }

    public bool IsDatabaseHealthy
    {
        get => _isDatabaseHealthy;
        private set => SetProperty(ref _isDatabaseHealthy, value);
    }

    public bool AreSecurityInvariantsLocked
    {
        get => _areSecurityInvariantsLocked;
        private set => SetProperty(ref _areSecurityInvariantsLocked, value);
    }

    public bool CloseToTray
    {
        get => _closeToTray;
        set
        {
            if (!SetProperty(ref _closeToTray, value) || _suppressCloseToTraySave)
            {
                return;
            }

            _ = PersistCloseToTrayPreferenceAsync(value);
        }
    }

    public bool IsHiddenToTray
    {
        get => _isHiddenToTray;
        private set => SetProperty(ref _isHiddenToTray, value);
    }

    public bool IsWindowVisible
    {
        get => _isWindowVisible;
        private set => SetProperty(ref _isWindowVisible, value);
    }

    /// <summary>True once an explicit exit has started (in flight, blocked, or completed).</summary>
    public bool IsExplicitExitInProgress
    {
        get
        {
            lock (_exitLock)
            {
                return _exitRequested;
            }
        }
    }

    /// <summary>True only after lifecycle reached Stopped and shutdown was authorized.</summary>
    public bool IsExitCompleted
    {
        get
        {
            lock (_exitLock)
            {
                return _exitCompleted;
            }
        }
    }

    /// <summary>Truthful, redacted exit status (in progress, still running, or failed). Empty when idle.</summary>
    public string ExitStatusText
    {
        get => _exitStatusText;
        private set => SetProperty(ref _exitStatusText, value);
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await RefreshHealthAsync(cancellationToken).ConfigureAwait(true);

        if (_lifecycle.CurrentConfig.Window.StartMinimizedToTray)
        {
            MinimizeToTray();
        }
        else
        {
            StatusMessage = "AERON Milestone 1 foundation ready. Closing (X) minimizes to the system tray.";
        }
    }

    public async Task RefreshHealthAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = await _healthService.CaptureSnapshotAsync(cancellationToken).ConfigureAwait(false);
        _uiDispatcher(() =>
        {
            ApplySnapshot(snapshot);
            Security?.Refresh();
        });
    }

    public async Task<Result> SetCloseToTrayAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        var result = await _lifecycle.UpdateCloseToTrayAsync(enabled, cancellationToken).ConfigureAwait(false);
        _uiDispatcher(() =>
        {
            if (result.IsSuccess)
            {
                SetCloseToTraySilently(enabled);
                StatusMessage = enabled
                    ? "Close button (X) set to minimize AERON to the system tray."
                    : "Close button (X) set to exit AERON completely.";
            }
            else
            {
                SetCloseToTraySilently(_lifecycle.CurrentConfig.Window.CloseToTray);
                StatusMessage = $"Could not save window preference ({result.ErrorCode}).";
            }
        });

        return result;
    }

    /// <summary>
    /// Evaluates window close behavior per D-M1-03: hides to system tray when CloseToTray is enabled
    /// and explicit exit has not been requested; allows full shutdown otherwise.
    /// </summary>
    public WindowCloseAction HandleWindowClosing()
    {
        bool completed;
        bool requested;
        lock (_exitLock)
        {
            completed = _exitCompleted;
            requested = _exitRequested;
        }

        if (completed)
        {
            return WindowCloseAction.AllowShutdown;
        }

        // An exit that has started but not completed must never be defeated by closing the window:
        // closing would remove the only visible surface of a shutdown that may still fail.
        if (requested)
        {
            return WindowCloseAction.KeepRunning;
        }

        if (!CloseToTray)
        {
            // Not an authorization: the window layer must route this into RequestExitAsync
            // and close only after IsExitCompleted (see MainWindow.OnClosing).
            return WindowCloseAction.AllowShutdown;
        }

        MinimizeToTray();
        return WindowCloseAction.MinimizeToTray;
    }

    public void MinimizeToTray()
    {
        if (IsExplicitExitInProgress)
        {
            return;
        }

        IsHiddenToTray = true;
        IsWindowVisible = false;
        StatusMessage = "Running quietly in the Windows system tray.";
        _trayService.UpdateTooltip("AERON — Running in System Tray");
        _logger.LogInfo(nameof(MainWindowViewModel), "Main window minimized to system tray.");
        HideToTrayRequested?.Invoke(this, EventArgs.Empty);
    }

    public void RestoreWindow(string source)
    {
        if (IsExitCompleted)
        {
            return;
        }

        IsHiddenToTray = false;
        IsWindowVisible = true;
        StatusMessage = "AERON foundation active.";
        _trayService.UpdateTooltip("AERON — Foundation Running");
        _logger.LogInfo(
            nameof(MainWindowViewModel),
            "Main window restored to foreground.",
            new Dictionary<string, string?> { ["source"] = source });
        RestoreWindowRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Performs the explicit, complete application shutdown (Exit button, tray Exit, or window close
    /// with CloseToTray disabled). Never minimizes to tray.
    /// <para>
    /// Single-operation design: at most one <see cref="IAppLifecycle.StopAsync"/> is outstanding per
    /// attempt. Duplicate and in-flight requests join that operation and never start another.
    /// The tray icon is removed and <see cref="ShutdownApplicationRequested"/> is raised only after the
    /// lifecycle reports <see cref="AppLifecycleState.Stopped"/>. A stop that exceeds the timeout keeps
    /// running; if it later succeeds the exit completes once, and if it later fails the outcome is
    /// recorded and shown. Retry is offered only when the failed stop left the lifecycle Running.
    /// </para>
    /// </summary>
    /// <returns>True only when this call observed a completed shutdown; false otherwise.</returns>
    public async Task<bool> RequestExitAsync(string reason = "Exit requested")
    {
        var effectiveReason = string.IsNullOrWhiteSpace(reason) ? "Exit requested" : reason;
        Task? stop = null;
        var joined = false;
        var startNew = false;
        var blocked = false;
        AppLifecycleState blockedState = AppLifecycleState.Uninitialized;

        lock (_exitLock)
        {
            if (_exitCompleted)
            {
                return false;
            }

            if (_stopStarting)
            {
                joined = true;
            }
            else if (_lifecycleStop is not null && !ReferenceEquals(_appliedStop, _lifecycleStop))
            {
                // A stop is already outstanding (in flight, or finished but not yet applied by its
                // original caller). Never start a second one; the original caller owns the outcome.
                joined = true;
            }
            else if (_lifecycleStop is null || _retryAllowed)
            {
                startNew = true;
                _stopStarting = true;
                _exitRequested = true;
                _retryAllowed = false;
            }
            else
            {
                blocked = true;
                blockedState = _lifecycle.CurrentState;
            }
        }

        if (joined)
        {
            ReportExitStatus(InProgressMessage, restoreWindow: true);
            return false;
        }

        if (blocked)
        {
            ReportExitStatus(BlockedExitMessage(blockedState), restoreWindow: true);
            return false;
        }

        if (startNew)
        {
            _uiDispatcher(() =>
            {
                StatusMessage = "Shutting down AERON cleanly...";
                ExitStatusText = string.Empty;
            });

            var newStop = StopLifecycleAsync(effectiveReason);
            lock (_exitLock)
            {
                _lifecycleStop = newStop;
                _stopStarting = false;
            }

            stop = newStop;
        }

        if (stop is null)
        {
            return false;
        }

        var finished = await Task.WhenAny(stop, Task.Delay(_exitStopTimeout)).ConfigureAwait(false);
        if (!ReferenceEquals(finished, stop))
        {
            // Timed out. The operation is NOT cancelled; observe its eventual outcome exactly once.
            _ = stop.ContinueWith(ObserveLateStopOutcome, TaskScheduler.Default);
            ReportExitStatus(InProgressMessage, restoreWindow: true);
            return false;
        }

        return ApplyStopOutcome(stop);
    }

    private async Task StopLifecycleAsync(string reason)
    {
        // The async method captures synchronous throws from StopAsync into the returned task.
        await _lifecycle.StopAsync(reason).ConfigureAwait(false);
    }

    /// <summary>
    /// Applies the outcome of one stop operation exactly once. Idempotent for the same operation.
    /// Side effects (tray removal, shutdown authorization) happen only on success, and outside the lock.
    /// </summary>
    private bool ApplyStopOutcome(Task stop)
    {
        if (!stop.IsCompleted)
        {
            return false;
        }

        bool succeeded = false;
        bool retryable = false;
        var state = AppLifecycleState.Uninitialized;

        lock (_exitLock)
        {
            if (!ReferenceEquals(_lifecycleStop, stop) || ReferenceEquals(_appliedStop, stop))
            {
                // Stale or already-applied operation: report the current truth without side effects.
                return _exitCompleted;
            }

            _appliedStop = stop;
            state = _lifecycle.CurrentState;
            succeeded = stop.IsCompletedSuccessfully && state == AppLifecycleState.Stopped;
            retryable = !succeeded && state == AppLifecycleState.Running;

            if (succeeded)
            {
                _exitCompleted = true;
            }
            else if (retryable)
            {
                // The lifecycle is still Running, so a fresh stop attempt is safe.
                _exitRequested = false;
                _retryAllowed = true;
            }
        }

        if (succeeded)
        {
            // Remove the tray icon only after the lifecycle has stopped, so no ghost icon remains.
            _trayService.Dispose();

            _uiDispatcher(() =>
            {
                LifecycleStateText = AppLifecycleState.Stopped.ToString();
                ExitStatusText = string.Empty;
                StatusMessage = "AERON shutdown complete.";
                ShutdownApplicationRequested?.Invoke(this, EventArgs.Empty);
            });
            return true;
        }

        _logger.LogError(
            nameof(MainWindowViewModel),
            $"Explicit exit did not complete. Lifecycle state: {state}.",
            stop.Exception);

        ReportExitStatus(
            retryable
                ? "AERON did not exit: shutdown failed before the lifecycle stopped. AERON is still running; press Exit to retry."
                : BlockedExitMessage(state),
            restoreWindow: true);
        return false;
    }

    private void ObserveLateStopOutcome(Task completed)
    {
        try
        {
            ApplyStopOutcome(completed);
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(MainWindowViewModel), "Late shutdown outcome handling failed.", ex);
        }
    }

    private const string InProgressMessage =
        "Shutdown is still in progress. AERON has not exited yet and will close only after shutdown completes.";

    private static string BlockedExitMessage(AppLifecycleState state) =>
        $"AERON did not exit: shutdown failed and the lifecycle is in state '{state}', which is not safe to retry. " +
        "AERON remains open; restart AERON to complete shutdown.";

    private void ReportExitStatus(string message, bool restoreWindow)
    {
        _uiDispatcher(() =>
        {
            LifecycleStateText = _lifecycle.CurrentState.ToString();
            ExitStatusText = message;
            StatusMessage = message;
            if (restoreWindow && IsHiddenToTray)
            {
                IsHiddenToTray = false;
                IsWindowVisible = true;
                RestoreWindowRequested?.Invoke(this, EventArgs.Empty);
            }
        });
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _trayService.OpenRequested -= OnTrayOpenRequested;
        _trayService.MinimizeToTrayRequested -= OnTrayMinimizeRequested;
        _trayService.ExitRequested -= OnTrayExitRequested;

        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
        _trayService.Dispose();
    }

    private void ApplySnapshot(FoundationHealthSnapshot snapshot)
    {
        ApplicationVersion = $"v{snapshot.ApplicationVersion}";
        RuntimeDescription = snapshot.RuntimeDescription;
        InstanceId = snapshot.InstanceId;
        LifecycleStateText = snapshot.LifecycleState.ToString();
        StartedAtDisplay = snapshot.StartedAtUtc?.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture)
                           ?? "Not started";
        LastCheckedDisplay = snapshot.CapturedAtUtc.UtcDateTime.ToString("HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
        AppDataRootPath = snapshot.AppDataRootPath;
        ConfigStatusText = snapshot.ConfigValid
            ? "Validated (User-ACL Isolated · Secret-Free)"
            : "Validation Failed (Fail-Closed)";

        SetCloseToTraySilently(snapshot.CloseToTrayEnabled);

        IsDatabaseHealthy = snapshot.Database.IsHealthy;
        DatabaseStatusText = snapshot.Database.IsHealthy ? "Healthy (Verified)" : "Attention Required";
        DatabaseModeText =
            $"Journal: {snapshot.Database.JournalMode.ToUpperInvariant()} · Foreign Keys: {(snapshot.Database.ForeignKeysEnabled ? "ON" : "OFF")}";
        SchemaVersionText =
            $"Schema v{snapshot.Database.LatestSchemaVersion.ToString(CultureInfo.InvariantCulture)} ({snapshot.Database.AppliedMigrationCount.ToString(CultureInfo.InvariantCulture)} checksum-verified migration)";

        LoggerStatusText = snapshot.RedactingLoggerActive
            ? "Active (JSONL · Mandatory Redaction · Size Rotation)"
            : "Inactive";

        AreSecurityInvariantsLocked = snapshot.SecurityInvariantsLocked;
        SecurityPolicyText = snapshot.SecurityInvariantsLocked
            ? "Enforced (Remote-Only · Zero Paid/Local Fallback · Zero v1 Skill Scripts)"
            : "Policy Violation Detected";

        MeetsOsBaseline = snapshot.OsBaseline.MeetsMinimumBaseline;
        OsBaselineBadgeText = snapshot.OsBaseline.MeetsMinimumBaseline
            ? "OS BASELINE COMPLIANT"
            : "BELOW MINIMUM OS BASELINE";
        OsBaselineSummary = snapshot.OsBaseline.Summary;
    }

    private async Task PersistCloseToTrayPreferenceAsync(bool enabled)
    {
        try
        {
            await SetCloseToTrayAsync(enabled).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(MainWindowViewModel), "Failed to update CloseToTray preference.", ex);
        }
    }

    private void SetCloseToTraySilently(bool value)
    {
        _suppressCloseToTraySave = true;
        try
        {
            SetProperty(ref _closeToTray, value, nameof(CloseToTray));
        }
        finally
        {
            _suppressCloseToTraySave = false;
        }
    }

    private void OnTrayOpenRequested(object? sender, EventArgs e) =>
        _uiDispatcher(() => RestoreWindow("SystemTray"));

    private void OnTrayMinimizeRequested(object? sender, EventArgs e) =>
        _uiDispatcher(MinimizeToTray);

    private async void OnTrayExitRequested(object? sender, EventArgs e)
    {
        try
        {
            await RequestExitAsync("System tray Exit command").ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(MainWindowViewModel), "Tray exit handler failed.", ex);
        }
    }

    private void OnLifecycleStateChanged(LifecycleStateChangedEvent evt) =>
        _uiDispatcher(() => LifecycleStateText = evt.CurrentState.ToString());

    private void OnActivationRequested(WindowActivationRequestedEvent evt) =>
        _uiDispatcher(() => RestoreWindow(evt.Source));

    private void OnConfigurationUpdated(ConfigurationUpdatedEvent evt) =>
        _uiDispatcher(() => SetCloseToTraySilently(evt.CloseToTray));

    private bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(storage, value))
        {
            return false;
        }

        storage = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
