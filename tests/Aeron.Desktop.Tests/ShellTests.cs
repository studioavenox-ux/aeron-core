using System.IO;
using Aeron.Contracts;
using Aeron.Core;
using Aeron.Desktop.ViewModels;
using Aeron.Infrastructure;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// Mission 07 shell tests. They prove that the seven screens are wired to the real
/// services, that the navigation works, and that every surface reports honest state:
/// no fabricated conversations, providers, agents, memory, or audit records.
/// </summary>
public sealed class ShellTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"aeron-shell-tests-{Guid.NewGuid():N}");

    private AeronFoundationHost? _host;
    private MainWindowViewModel? _foundation;
    private SecurityViewModel? _security;
    private ShellViewModel? _shell;
    private RecordingSystemTrayService? _tray;

    private async Task<ShellViewModel> CreateShellAsync()
    {
        var host = AeronFoundationHost.Create(AppPaths.FromRoot(_root));
        _host = host;
        await host.Lifecycle.StartAsync();

        var tray = new RecordingSystemTrayService();
        tray.Initialize("AERON");
        _tray = tray;

        var foundation = new MainWindowViewModel(
            host.Lifecycle,
            host.HealthService,
            host.EventBus,
            tray,
            host.Logger);
        _foundation = foundation;

        var security = new SecurityViewModel(host.SecurityKernel, host.Logger);
        _security = security;

        var shell = new ShellViewModel(
            foundation,
            security,
            host.SecurityKernel,
            host.Lifecycle,
            host.HealthService,
            host.Paths,
            () => host.MemoryStatus,
            host.Logger);
        _shell = shell;

        await shell.RefreshAllAsync();
        return shell;
    }

    [Fact]
    public async Task Shell_RegistersAllSevenScreensWithFivePrimaryNavigationEntriesAndTwoAssistantSurfaces()
    {
        var shell = await CreateShellAsync();

        Assert.Equal(7, Enum.GetValues<AeronScreenKey>().Length);

        Assert.Equal(5, shell.NavigationItems.Count);
        Assert.Equal(2, shell.AssistantSurfaceItems.Count);
        Assert.Equal(7, shell.NavigationItems.Count + shell.AssistantSurfaceItems.Count);

        var keys = shell.NavigationItems.Concat(shell.AssistantSurfaceItems)
            .Select(static item => item.Key)
            .ToHashSet();

        foreach (var key in Enum.GetValues<AeronScreenKey>())
        {
            Assert.Contains(key, keys);
        }

        // The Stitch navigation order is preserved: workspace, overview, security,
        // activity, settings.
        Assert.Equal(
            new[]
            {
                AeronScreenKey.AssistantWorkspace,
                AeronScreenKey.Overview,
                AeronScreenKey.Security,
                AeronScreenKey.Activity,
                AeronScreenKey.Settings,
            },
            shell.NavigationItems.Select(static item => item.Key).ToArray());

        // The workspace is the primary destination.
        Assert.Equal(AeronScreenKey.AssistantWorkspace, shell.CurrentScreen.Key);
        Assert.True(shell.NavigationItems[0].IsSelected);
    }

    [Fact]
    public async Task Shell_NavigationSwitchesScreenTitleAndContextPanelAndRefreshesLiveState()
    {
        var shell = await CreateShellAsync();

        await shell.NavigateToAsync(AeronScreenKey.Security);
        Assert.Equal(AeronScreenKey.Security, shell.CurrentScreen.Key);
        Assert.Equal(shell.SecurityDashboard.Title, shell.ScreenTitle);
        Assert.Equal("Security intelligence", shell.ContextPanel.Title);
        Assert.True(shell.ContextPanel.HasItems);
        Assert.Contains(shell.NavigationItems, static item => item.Key == AeronScreenKey.Security && item.IsSelected);

        await shell.NavigateToAsync(AeronScreenKey.Activity);
        Assert.Equal("Audit intelligence", shell.ContextPanel.Title);

        await shell.NavigateToAsync(AeronScreenKey.Settings);
        Assert.Equal("Configuration intelligence", shell.ContextPanel.Title);

        await shell.NavigateToAsync(AeronScreenKey.Overview);
        Assert.Equal("Runtime intelligence", shell.ContextPanel.Title);

        await shell.NavigateToAsync(AeronScreenKey.ActiveConversation);
        Assert.Equal("Conversation intelligence", shell.ContextPanel.Title);

        await shell.NavigateToAsync(AeronScreenKey.VoiceInterface);
        Assert.Equal("Voice intelligence", shell.ContextPanel.Title);

        await shell.NavigateToAsync(AeronScreenKey.AssistantWorkspace);
        Assert.Equal("Workspace intelligence", shell.ContextPanel.Title);
    }

    [Fact]
    public async Task Shell_CommandBarReportsTheRealRuntimeAiOwnerAndMemoryState()
    {
        var shell = await CreateShellAsync();

        Assert.Equal("Running", shell.RuntimePill.Text);
        Assert.Equal(StatusTone.Success, shell.RuntimePill.Tone);

        // No inference provider is registered in this build, so the AI link is offline.
        Assert.Equal("Offline", shell.AiPill.Text);
        Assert.Equal(StatusTone.Warning, shell.AiPill.Tone);

        var ai = shell.GetAiStatus();
        Assert.False(ai.IsConnected);
        Assert.Equal("Not configured", ai.ProviderText);
        Assert.Equal("Not configured", ai.ModelText);

        // The Owner control plane is locked: no approved MFA factor is registered.
        Assert.Equal(StatusTone.Warning, shell.OwnerPill.Tone);
        Assert.Contains("Owner", shell.OwnerPill.Text);

        // Persistent production memory stays disabled.
        Assert.Equal("Disabled", shell.MemoryStatus.State);
        Assert.False(shell.MemoryStatus.IsPersistentStorageEnabled);
    }

    [Fact]
    public async Task AssistantWorkspace_ShowsNoConversationsAndKeepsTheComposerDisabled()
    {
        var shell = await CreateShellAsync();

        var workspace = shell.AssistantWorkspace;

        Assert.Empty(workspace.Conversations);
        Assert.False(workspace.CanSendMessage);
        Assert.NotEmpty(workspace.ComposerDisabledReason);
        Assert.Contains("no inference provider", workspace.ComposerDisabledReason, StringComparison.OrdinalIgnoreCase);

        // The capability list states the real availability of every surface.
        Assert.Contains(workspace.Capabilities, static row => row.Name == "Inference" && !row.IsAvailable);
        Assert.Contains(workspace.Capabilities, static row => row.Name == "Voice" && !row.IsAvailable);
        Assert.Contains(workspace.Capabilities, static row => row.Name == "Local memory persistence" && !row.IsAvailable);
    }

    [Fact]
    public async Task ActiveConversation_ShowsAnEmptyTranscriptAndNeverFakesATurn()
    {
        var shell = await CreateShellAsync();

        var conversation = shell.ActiveConversation;

        Assert.Empty(conversation.Transcript);
        Assert.False(conversation.CanSend);
        Assert.Contains("no connected inference provider", conversation.Explanation, StringComparison.OrdinalIgnoreCase);

        // The governing constraints are read from the live configuration.
        Assert.Equal("Enforced", conversation.RemoteOnlyText);
        Assert.Equal("Blocked", conversation.LocalInferenceText);
        Assert.Equal("Blocked", conversation.PaidFallbackText);
    }

    [Fact]
    public async Task VoiceInterface_StaysUnavailableAndNeverFakesACaptureLevel()
    {
        var shell = await CreateShellAsync();

        var voice = shell.VoiceInterface;

        Assert.False(voice.IsAvailable);
        Assert.Equal("Unavailable", voice.StateText);
        Assert.Equal(0, voice.InputLevel);
        Assert.Equal("Not configured", voice.ProviderText);

        Assert.Contains(voice.Components, static row => row.Name == "Microphone capture" && !row.IsAvailable);
        Assert.Contains(voice.Components, static row => row.Name == "Wake word" && !row.IsAvailable);
        Assert.Contains(voice.Components, static row => row.Name == "Speech synthesis" && !row.IsAvailable);
        Assert.Contains(voice.Components, static row => row.Name == "Speech-to-text" && !row.IsAvailable);

        // The contextual panel shows the absence instead of an invented signal.
        await shell.NavigateToAsync(AeronScreenKey.VoiceInterface);
        Assert.False(shell.ContextPanel.HasItems);
        Assert.NotEmpty(shell.ContextPanel.EmptyMessage);
    }

    [Fact]
    public async Task SecurityDashboard_KeepsTheApprovedSurfaceAndTheEmergencyStopRefusesWithoutAnOwnerSession()
    {
        var shell = await CreateShellAsync();

        var dashboard = shell.SecurityDashboard;

        // The dashboard never re-implements security: it exposes the approved view model.
        Assert.Same(shell.Security, dashboard.Security);

        // The Owner control-plane unlock stays unavailable with an explicit reason.
        Assert.False(dashboard.Security.UnlockOwnerSurfaceCommand.CanExecute(null));

        // The emergency stop path is the approved one and must not fake success.
        Assert.False(dashboard.Security.IsEmergencyStopActive);
        dashboard.Security.RequestEmergencyStop();

        Assert.False(dashboard.Security.IsEmergencyStopActive);
        Assert.Contains(
            "authenticated Owner session",
            dashboard.Security.ActionStatusText,
            StringComparison.OrdinalIgnoreCase);

        // The vault and the approval store report their real, unresolved policy state.
        Assert.Contains("Blocked", dashboard.Security.VaultStatusText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ActivityAudit_ReadsTheRealLedgerAndFiltersWithoutFabricatingRecords()
    {
        var shell = await CreateShellAsync();

        var activity = shell.Activity;

        Assert.NotNull(activity);
        Assert.False(string.IsNullOrWhiteSpace(activity.IntegrityText));

        // The kernel appends a startup-verified record, so the ledger is never empty.
        Assert.NotEmpty(activity.Entries);
        Assert.All(activity.Entries, static entry => Assert.True(entry.Sequence > 0));
        Assert.All(activity.Entries, static entry => Assert.False(string.IsNullOrWhiteSpace(entry.Kind)));
        Assert.All(activity.Entries, static entry => Assert.False(string.IsNullOrWhiteSpace(entry.DetailCode)));

        // Filtering narrows the real records; it never invents one.
        activity.FilterText = "StartUpVeRiFiEd";
        Assert.NotEmpty(activity.Entries);
        Assert.All(activity.Entries, static entry => Assert.Contains("startupverified", entry.Kind, StringComparison.OrdinalIgnoreCase));

        activity.FilterText = "this-kind-does-not-exist";
        Assert.Empty(activity.Entries);
        Assert.Contains("filter", activity.EmptyMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SystemSettings_PersistsTheCloseToTrayPreferenceAndKeepsTheInvariantsLocked()
    {
        var shell = await CreateShellAsync();

        var settings = shell.Settings;
        var host = _host!;

        Assert.True(settings.CloseToTray);

        var applied = await settings.ApplyCloseToTrayAsync(false);
        Assert.True(applied);
        Assert.False(settings.CloseToTray);
        Assert.False(shell.Foundation.CloseToTray);
        Assert.False(host.Lifecycle.CurrentConfig.Window.CloseToTray);

        var restored = await settings.ApplyCloseToTrayAsync(true);
        Assert.True(restored);
        Assert.True(settings.CloseToTray);
        Assert.True(host.Lifecycle.CurrentConfig.Window.CloseToTray);

        // The security invariants are read-only and remain enforced.
        Assert.Equal("Enforced", settings.RemoteOnlyText);
        Assert.Equal("Blocked", settings.LocalInferenceText);
        Assert.Equal("Blocked", settings.PaidFallbackText);
        Assert.Equal("Blocked", settings.SkillScriptsText);
        Assert.Equal("Enforced", settings.RedactionText);

        // Persistent production memory stays disabled and is reported as such.
        Assert.Contains("Disabled", settings.MemoryPersistenceText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task OverviewDashboard_ReportsEveryFoundationSubsystemFromTheLiveSnapshot()
    {
        var shell = await CreateShellAsync();

        var overview = shell.Overview;

        Assert.Equal("Running", overview.RuntimeStateText);
        Assert.True(overview.IsDatabaseHealthy);
        Assert.Equal("Healthy", overview.DatabaseStatusText);
        Assert.Contains("Journal:", overview.DatabaseModeText, StringComparison.Ordinal);
        Assert.Contains("Schema v", overview.SchemaVersionText, StringComparison.Ordinal);
        Assert.Contains("Validated", overview.ConfigStatusText, StringComparison.Ordinal);
        Assert.Contains("Enforced", overview.SecurityPolicyText, StringComparison.Ordinal);
        Assert.Contains("Active", overview.LoggerStatusText, StringComparison.Ordinal);

        // Registered agents are zero until the Owner provisions one.
        Assert.Equal("0", overview.AgentCountText);

        Assert.Contains(overview.HealthChecks, static row => row.Name == "Core runtime" && row.IsAvailable);
        Assert.Contains(overview.HealthChecks, static row => row.Name == "AI connection" && !row.IsAvailable);
    }

    [Fact]
    public async Task Shell_WindowControlsDelegateToTheWindowControllerWithoutClosingTheProcess()
    {
        var shell = await CreateShellAsync();
        var host = _host!;
        var tray = _tray!;

        var controller = new RecordingWindowController();
        shell.AttachWindowController(controller);

        shell.ToggleMaximizeCommand.Execute(null);
        Assert.Equal(1, controller.ToggleCount);

        shell.RequestClose();
        Assert.Equal(1, controller.CloseCount);

        // The shell's minimise action goes through the approved foundation path, so the
        // process stays alive and the tray icon survives.
        shell.MinimizeToTray();
        Assert.True(shell.Foundation.IsHiddenToTray);
        Assert.Equal(AppLifecycleState.Running, host.Lifecycle.CurrentState);
        Assert.True(tray.IsIconRegistered);
        Assert.Equal(0, tray.DisposeCallCount);
    }

    public void Dispose()
    {
        _foundation?.Dispose();
        _security?.Dispose();
        _shell?.Dispose();

        if (_host is not null)
        {
            try
            {
                _host.DisposeAsync().GetAwaiter().GetResult();
            }
            catch
            {
                // Best-effort disposal; the assertions already determined the outcome.
            }
        }

        if (Directory.Exists(_root))
        {
            try
            {
                Directory.Delete(_root, recursive: true);
            }
            catch
            {
                // Best-effort cleanup.
            }
        }
    }

    private sealed class RecordingWindowController : IShellWindowController
    {
        public int ToggleCount { get; private set; }

        public int CloseCount { get; private set; }

        public bool IsMaximized { get; private set; }

        public void MinimizeToTray()
        {
        }

        public void ToggleMaximize()
        {
            ToggleCount++;
            IsMaximized = !IsMaximized;
        }

        public void RequestClose() => CloseCount++;
    }
}
