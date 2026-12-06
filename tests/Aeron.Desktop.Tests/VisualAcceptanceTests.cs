using System.IO;
using Aeron.Contracts;
using Aeron.Core;
using Aeron.Desktop.Controls;
using Aeron.Desktop.ViewModels;
using Aeron.Infrastructure;
using Aeron.Security;
using Aeron.TestSupport;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// Mission 08 visual-acceptance regression tests.
/// <para>
/// These tests pin the presentation state machine of the Activity and Audit Centre
/// and the truthful behaviour of the conversation surface and the assistant
/// composer. The central rule is that a screen may never show a record list and an
/// empty message at the same time: both surfaces are driven by one state value, and
/// these tests prove that for every state the screen can actually reach.
/// </para>
/// </summary>
public sealed class VisualAcceptanceTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"aeron-visual-acceptance-{Guid.NewGuid():N}");

    private AeronFoundationHost? _host;
    private MainWindowViewModel? _foundation;
    private SecurityViewModel? _security;
    private ShellViewModel? _shell;
    private RecordingSystemTrayService? _tray;

    public void Dispose()
    {
        _foundation?.Dispose();
        _security?.Dispose();
        _shell?.Dispose();
        _tray?.Dispose();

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

        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best-effort temp cleanup.
        }
    }

    // =====================================================================
    // Activity and Audit Centre — the four states the screen can reach.
    // =====================================================================

    [Fact]
    public async Task ActivityAudit_ShowsTheRecordsAndNeverTheEmptyStateWhenTheLedgerHoldsRecords()
    {
        using var kernel = CreateHealthyKernel();
        var viewModel = CreateAuditViewModel(kernel);

        await viewModel.RefreshAsync();

        Assert.Equal(AuditPresentationState.Records, viewModel.PresentationState);
        Assert.True(viewModel.ShowsRecords);
        Assert.False(viewModel.ShowsStateMessage);
        Assert.NotEmpty(viewModel.Entries);
        Assert.Equal(string.Empty, viewModel.EmptyMessage);
        Assert.Equal("Audit records", viewModel.StateTitle);
    }

    [Fact]
    public async Task ActivityAudit_ShowsTheEmptyStateAndNeverTheRecordsWhenNoRecordMatchesTheFilter()
    {
        using var kernel = CreateHealthyKernel();
        var viewModel = CreateAuditViewModel(kernel);

        await viewModel.RefreshAsync();
        Assert.True(viewModel.ShowsRecords);

        viewModel.FilterText = "this-kind-does-not-exist";

        Assert.Equal(AuditPresentationState.Empty, viewModel.PresentationState);
        Assert.False(viewModel.ShowsRecords);
        Assert.True(viewModel.ShowsStateMessage);
        Assert.True(viewModel.IsEmptyState);
        Assert.Empty(viewModel.Entries);
        Assert.Contains("filter", viewModel.EmptyMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("filter", viewModel.StateMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ActivityAudit_ShowsTheUnavailableStateAndNeverTheRecordsWhenTheKernelIsMissing()
    {
        var viewModel = new ActivityAuditViewModel(
            new SecurityKernelStartupResult(null, "unavailable", "synthetic construction failure"),
            new RecordingLogger());

        await viewModel.RefreshAsync();

        Assert.Equal(AuditPresentationState.Unavailable, viewModel.PresentationState);
        Assert.False(viewModel.ShowsRecords);
        Assert.True(viewModel.ShowsStateMessage);
        Assert.True(viewModel.IsUnavailableState);
        Assert.Empty(viewModel.Entries);
        Assert.Equal("Audit trail unavailable", viewModel.StateTitle);
    }

    [Fact]
    public async Task ActivityAudit_WithholdsTheRecordsAndShowsTheIntegrityFailureWhenTheChainDoesNotVerify()
    {
        // A ledger whose records do not link cannot be presented as a healthy trail.
        // The file is written before the kernel is constructed, so the failure is a
        // real verification failure rather than a simulated one.
        var corruptRoot = Path.Combine(_root, "corrupt");
        Directory.CreateDirectory(corruptRoot);
        File.WriteAllBytes(
            Path.Combine(corruptRoot, "audit.auditlog"),
            Enumerable.Repeat((byte)0xFF, DurableAuditLedger.RecordSize).ToArray());

        using var kernel = SecurityKernel.Create(
            KernelHarness.CreateOptions(corruptRoot, SystemClock.Instance));

        var viewModel = CreateAuditViewModel(kernel);

        await viewModel.RefreshAsync();

        Assert.Equal(AuditPresentationState.IntegrityFailure, viewModel.PresentationState);
        Assert.False(viewModel.ShowsRecords);
        Assert.True(viewModel.ShowsStateMessage);
        Assert.True(viewModel.IsIntegrityFailureState);
        Assert.Empty(viewModel.Entries);
        Assert.Equal("Chain integrity failed", viewModel.StateTitle);
        Assert.Equal(StatusTone.Error, viewModel.StateTone);
    }

    [Fact]
    public async Task ActivityAudit_TheRecordsListAndTheStateBlockAreNeverBothVisible()
    {
        using var kernel = CreateHealthyKernel();
        var viewModel = CreateAuditViewModel(kernel);

        var observations = new List<(AuditPresentationState State, bool Records, bool StateMessage)>
        {
            (viewModel.PresentationState, viewModel.ShowsRecords, viewModel.ShowsStateMessage),
        };

        await viewModel.RefreshAsync();
        observations.Add((viewModel.PresentationState, viewModel.ShowsRecords, viewModel.ShowsStateMessage));

        viewModel.FilterText = "no-such-kind";
        observations.Add((viewModel.PresentationState, viewModel.ShowsRecords, viewModel.ShowsStateMessage));

        viewModel.FilterText = string.Empty;
        observations.Add((viewModel.PresentationState, viewModel.ShowsRecords, viewModel.ShowsStateMessage));

        foreach (var observation in observations)
        {
            Assert.NotEqual(observation.Records, observation.StateMessage);
            Assert.Equal(observation.State == AuditPresentationState.Records, observation.Records);
            Assert.Equal(observation.State != AuditPresentationState.Records, observation.StateMessage);
        }

        // The states that were visited are the ones the screen actually uses.
        Assert.Contains(observations, static item => item.State == AuditPresentationState.Records);
        Assert.Contains(observations, static item => item.State == AuditPresentationState.Empty);
    }

    // =====================================================================
    // Conversation and composer truthfulness.
    // =====================================================================

    [Fact]
    public async Task ActiveConversation_TheTranscriptAndTheEmptyStateAreNeverBothVisible()
    {
        var shell = await CreateShellAsync();
        var conversation = shell.ActiveConversation;

        Assert.Empty(conversation.Transcript);
        Assert.False(conversation.ShowsTranscript);
        Assert.True(conversation.ShowsEmptyState);
        Assert.NotEmpty(conversation.EmptyStateMessage);
        Assert.False(conversation.CanSend);
    }

    [Fact]
    public async Task AssistantWorkspace_TheComposerAndSendFollowTheLiveProviderState()
    {
        var shell = await CreateShellAsync();
        var workspace = shell.AssistantWorkspace;

        // No inference provider is registered, so the composer is disabled and the
        // Send control is disabled with it. The reason is stated on the screen, so
        // the disabled control is never a mystery.
        Assert.False(workspace.CanSendMessage);
        Assert.NotEmpty(workspace.ComposerDisabledReason);

        // A send attempt is refused explicitly. The draft survives the refusal, and
        // the status line never claims that a message was handed to a provider.
        workspace.ComposerText = "a message that cannot be sent";
        workspace.SendCommand.Execute(null);

        Assert.Equal("a message that cannot be sent", workspace.ComposerText);
        Assert.Contains("Nothing was sent", workspace.ComposerStatusText, StringComparison.Ordinal);
        Assert.DoesNotContain("handed", workspace.ComposerStatusText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AssistantWorkspace_TheConversationListAndItsEmptyStateAreNeverBothVisible()
    {
        var shell = await CreateShellAsync();
        var workspace = shell.AssistantWorkspace;

        Assert.Empty(workspace.Conversations);
        Assert.True(workspace.ShowsConversationEmpty);
    }

    // =====================================================================
    // Responsive rules.
    // =====================================================================

    [Fact]
    public void Responsive_TheShellFoldsItsChromeAndReflowsItsTilesInsteadOfShrinkingTheText()
    {
        // The contextual intelligence panel and the live status pills are folded away
        // on a narrow shell. Every fact they carry is also on the screens themselves.
        Assert.True(AeronResponsive.ShowsContextPanel(1600));
        Assert.False(AeronResponsive.ShowsContextPanel(1200));

        Assert.True(AeronResponsive.ShowsStatusPills(1600));
        Assert.False(AeronResponsive.ShowsStatusPills(1100));

        // The navigation rail narrows but never disappears: navigation stays reachable.
        Assert.Equal(232d, AeronResponsive.RailWidthFor(1600d, 232d));
        Assert.Equal(AeronResponsive.CompactRailWidth, AeronResponsive.RailWidthFor(1000d, 232d));
        Assert.True(AeronResponsive.CompactRailWidth > 0);

        // The tile grid reflows onto fewer columns. No font size is touched.
        Assert.Equal(4, AeronResponsive.TileColumnsFor(1200));
        Assert.Equal(2, AeronResponsive.TileColumnsFor(700));
        Assert.Equal(1, AeronResponsive.TileColumnsFor(300));
    }

    // =====================================================================
    // Helpers.
    // =====================================================================

    private SecurityKernel CreateHealthyKernel() =>
        SecurityKernel.Create(KernelHarness.CreateOptions(
            Path.Combine(_root, "healthy"),
            SystemClock.Instance));

    private static ActivityAuditViewModel CreateAuditViewModel(SecurityKernel kernel) =>
        new(
            new SecurityKernelStartupResult(kernel, "operational", string.Empty),
            new RecordingLogger());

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

    /// <summary>A logger that records instead of writing, so the tests stay quiet.</summary>
    private sealed class RecordingLogger : IAeronLogger
    {
        public bool IsActive => true;

        public void Configure(AeronLogLevel minimumLevel, long maxFileBytes, int maxRetainedFiles)
        {
        }

        public void Log(
            AeronLogLevel level,
            string category,
            string message,
            IReadOnlyDictionary<string, string?>? properties = null,
            Exception? exception = null)
        {
        }

        public void Flush()
        {
        }

        public void Dispose()
        {
        }
    }
}
