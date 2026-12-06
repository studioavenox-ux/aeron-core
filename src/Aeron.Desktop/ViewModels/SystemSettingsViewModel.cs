using System.Collections.ObjectModel;
using Aeron.Contracts;

namespace Aeron.Desktop.ViewModels;

/// <summary>
/// System Settings — configuration, storage, and platform.
/// <para>
/// Only settings that are genuinely writable are presented as writable. The window
/// close behaviour is persisted through the existing approved lifecycle path; every
/// other value is shown read-only with the reason it cannot be edited from the shell.
/// No toggle is decorative and no switch is faked.
/// </para>
/// </summary>
public sealed class SystemSettingsViewModel : ScreenViewModelBase
{
    private readonly IAppLifecycle _lifecycle;
    private readonly IAppPaths _paths;
    private readonly Func<MemoryRuntimeStatus> _memoryStatus;
    private readonly Func<SecurityStatusSnapshot> _securityStatus;
    private readonly MainWindowViewModel _foundation;
    private readonly IAeronLogger _logger;

    private bool _closeToTray = true;
    private bool _suppressWrite;
    private string _startMinimizedText = "Off";
    private string _logLevelText = "Unknown";
    private string _logSizeText = "Unknown";
    private string _logRetentionText = "Unknown";
    private string _remoteOnlyText = "Unknown";
    private string _paidFallbackText = "Unknown";
    private string _localInferenceText = "Unknown";
    private string _skillScriptsText = "Unknown";
    private string _redactionText = "Unknown";
    private string _rootPath = string.Empty;
    private string _configPath = string.Empty;
    private string _databasePath = string.Empty;
    private string _logPath = string.Empty;
    private string _memoryModeText = "Unknown";
    private string _memoryStateText = "Unknown";
    private string _memoryDetailText = string.Empty;
    private string _memoryPersistenceText = "Unknown";
    private string _osBaselineText = "Unknown";
    private string _policyVersionText = "Unknown";
    private string _saveStatusText = string.Empty;

    public SystemSettingsViewModel(
        IAppLifecycle lifecycle,
        IAppPaths paths,
        Func<MemoryRuntimeStatus> memoryStatus,
        Func<SecurityStatusSnapshot> securityStatus,
        MainWindowViewModel foundation,
        IAeronLogger logger)
        : base(
            AeronScreenKey.Settings,
            "System Settings",
            "Live configuration and storage. Only genuinely writable settings are editable.")
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(memoryStatus);
        ArgumentNullException.ThrowIfNull(securityStatus);
        ArgumentNullException.ThrowIfNull(foundation);
        ArgumentNullException.ThrowIfNull(logger);

        _lifecycle = lifecycle;
        _paths = paths;
        _memoryStatus = memoryStatus;
        _securityStatus = securityStatus;
        _foundation = foundation;
        _logger = logger;

        Invariants = [];
        StoragePaths = [];

        SaveWindowPreferenceCommand = new AsyncRelayCommand(
            async () => await ApplyCloseToTrayAsync(CloseToTray).ConfigureAwait(true),
            logger: logger);
    }

    /// <summary>
    /// Persists the close-to-tray preference through the approved lifecycle path. The
    /// setting is only reported as saved when the lifecycle actually accepted it.
    /// </summary>
    public AsyncRelayCommand SaveWindowPreferenceCommand { get; }

    /// <summary>The locked security invariants, each read from the live configuration.</summary>
    public ObservableCollection<ContextPanelItemViewModel> Invariants { get; }

    /// <summary>The resolved on-disk locations, read from the live path resolver.</summary>
    public ObservableCollection<ContextPanelItemViewModel> StoragePaths { get; }

    /// <summary>
    /// Whether closing the window minimises AERON to the system tray. Writing this value
    /// goes through the existing approved persistence path in the foundation view model.
    /// </summary>
    public bool CloseToTray
    {
        get => _closeToTray;
        set
        {
            if (!SetProperty(ref _closeToTray, value) || _suppressWrite)
            {
                return;
            }

            SaveStatusText = "The window preference has changed but has not been applied yet. Choose Apply to write it.";
        }
    }

    /// <summary>Status of the last settings write.</summary>
    public string SaveStatusText
    {
        get => _saveStatusText;
        private set => SetProperty(ref _saveStatusText, value);
    }

    public string StartMinimizedText
    {
        get => _startMinimizedText;
        private set => SetProperty(ref _startMinimizedText, value);
    }

    public string LogLevelText
    {
        get => _logLevelText;
        private set => SetProperty(ref _logLevelText, value);
    }

    public string LogSizeText
    {
        get => _logSizeText;
        private set => SetProperty(ref _logSizeText, value);
    }

    public string LogRetentionText
    {
        get => _logRetentionText;
        private set => SetProperty(ref _logRetentionText, value);
    }

    public string RemoteOnlyText
    {
        get => _remoteOnlyText;
        private set => SetProperty(ref _remoteOnlyText, value);
    }

    public string PaidFallbackText
    {
        get => _paidFallbackText;
        private set => SetProperty(ref _paidFallbackText, value);
    }

    public string LocalInferenceText
    {
        get => _localInferenceText;
        private set => SetProperty(ref _localInferenceText, value);
    }

    public string SkillScriptsText
    {
        get => _skillScriptsText;
        private set => SetProperty(ref _skillScriptsText, value);
    }

    public string RedactionText
    {
        get => _redactionText;
        private set => SetProperty(ref _redactionText, value);
    }

    public string RootPath
    {
        get => _rootPath;
        private set => SetProperty(ref _rootPath, value);
    }

    public string ConfigPath
    {
        get => _configPath;
        private set => SetProperty(ref _configPath, value);
    }

    public string DatabasePath
    {
        get => _databasePath;
        private set => SetProperty(ref _databasePath, value);
    }

    public string LogPath
    {
        get => _logPath;
        private set => SetProperty(ref _logPath, value);
    }

    public string MemoryModeText
    {
        get => _memoryModeText;
        private set => SetProperty(ref _memoryModeText, value);
    }

    public string MemoryStateText
    {
        get => _memoryStateText;
        private set => SetProperty(ref _memoryStateText, value);
    }

    public string MemoryDetailText
    {
        get => _memoryDetailText;
        private set => SetProperty(ref _memoryDetailText, value);
    }

    public string MemoryPersistenceText
    {
        get => _memoryPersistenceText;
        private set => SetProperty(ref _memoryPersistenceText, value);
    }

    public string OsBaselineText
    {
        get => _osBaselineText;
        private set => SetProperty(ref _osBaselineText, value);
    }

    public string PolicyVersionText
    {
        get => _policyVersionText;
        private set => SetProperty(ref _policyVersionText, value);
    }

    /// <summary>
    /// Applies the close-to-tray preference through the approved foundation path and
    /// reports the real outcome. The setting is never reported as saved unless the
    /// lifecycle actually persisted it.
    /// </summary>
    public async Task<bool> ApplyCloseToTrayAsync(bool enabled)
    {
        try
        {
            var result = await _foundation.SetCloseToTrayAsync(enabled).ConfigureAwait(true);

            if (result.IsSuccess)
            {
                SetCloseToTraySilently(enabled);
                SaveStatusText = enabled
                    ? "Saved. Closing the window (X) now minimises AERON to the system tray."
                    : "Saved. Closing the window (X) now exits AERON completely.";
                return true;
            }

            SetCloseToTraySilently(_lifecycle.CurrentConfig.Window.CloseToTray);
            SaveStatusText = $"Not saved: the lifecycle rejected the change ({result.ErrorCode}).";
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(SystemSettingsViewModel), "Failed to persist the window preference.", ex);
            SetCloseToTraySilently(_lifecycle.CurrentConfig.Window.CloseToTray);
            SaveStatusText = "Not saved: the window preference could not be written.";
            return false;
        }
    }

    public override Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var config = _lifecycle.CurrentConfig;

            SetCloseToTraySilently(config.Window.CloseToTray);
            StartMinimizedText = config.Window.StartMinimizedToTray ? "On" : "Off";

            LogLevelText = config.Logging.MinimumLevel.ToString();
            LogSizeText =
                $"{config.Logging.MaxFileBytes.ToString(System.Globalization.CultureInfo.InvariantCulture)} bytes per file";
            LogRetentionText =
                $"{config.Logging.MaxRetainedFiles.ToString(System.Globalization.CultureInfo.InvariantCulture)} file(s) retained";

            RemoteOnlyText = config.Security.RemoteOnlyInference ? "Enforced" : "Violated";
            PaidFallbackText = config.Security.AllowPaidFallback ? "Allowed" : "Blocked";
            LocalInferenceText = config.Security.AllowLocalInference ? "Allowed" : "Blocked";
            SkillScriptsText = config.Security.AllowSkillScripts ? "Allowed" : "Blocked";
            RedactionText = config.Security.RedactLogs ? "Enforced" : "Violated";

            RootPath = _paths.RootDirectory;
            ConfigPath = _paths.ConfigFilePath;
            DatabasePath = _paths.DatabaseFilePath;
            LogPath = _paths.ActiveLogFilePath;

            var memory = _memoryStatus();
            MemoryModeText = memory.Mode;
            MemoryStateText = memory.State;
            MemoryDetailText = memory.Detail;
            MemoryPersistenceText = memory.IsPersistentStorageEnabled
                ? "Enabled"
                : "Disabled (production persistent memory stays disabled until the Owner approves the data-protection decision)";

            var security = _securityStatus();
            PolicyVersionText = security.PolicyVersion;

            OsBaselineText =
                $"{config.Platform.MinimumRequiredRelease} (build {config.Platform.MinimumWindowsBuild.ToString(System.Globalization.CultureInfo.InvariantCulture)} or newer)";

            Invariants.Clear();
            Invariants.Add(new ContextPanelItemViewModel("Remote-only inference", RemoteOnlyText));
            Invariants.Add(new ContextPanelItemViewModel("Paid fallback provider", PaidFallbackText));
            Invariants.Add(new ContextPanelItemViewModel("Local inference", LocalInferenceText));
            Invariants.Add(new ContextPanelItemViewModel("Skill scripts", SkillScriptsText));
            Invariants.Add(new ContextPanelItemViewModel("Log redaction", RedactionText));
            Invariants.Add(new ContextPanelItemViewModel("Policy version", PolicyVersionText, isTechnical: true));

            StoragePaths.Clear();
            StoragePaths.Add(new ContextPanelItemViewModel("Storage root", RootPath, isTechnical: true));
            StoragePaths.Add(new ContextPanelItemViewModel("Configuration", ConfigPath, isTechnical: true));
            StoragePaths.Add(new ContextPanelItemViewModel("Database", DatabasePath, isTechnical: true));
            StoragePaths.Add(new ContextPanelItemViewModel("Active log", LogPath, isTechnical: true));
        }
        catch (Exception ex)
        {
            _logger.LogError(nameof(SystemSettingsViewModel), "Settings refresh failed.", ex);
            SaveStatusText = "The settings could not be read: " + ex.Message;
        }

        return Task.CompletedTask;
    }

    private void SetCloseToTraySilently(bool value)
    {
        _suppressWrite = true;
        try
        {
            SetProperty(ref _closeToTray, value, nameof(CloseToTray));
        }
        finally
        {
            _suppressWrite = false;
        }
    }
}
