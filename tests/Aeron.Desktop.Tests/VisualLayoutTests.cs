using System.IO;
using System.Windows;
using System.Windows.Media;
using Aeron.Contracts;
using Aeron.Core;
using Aeron.Desktop.ViewModels;
using Aeron.Desktop.Views;
using Aeron.Infrastructure;
using Aeron.Security;
using Aeron.TestSupport;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// Mission 08 layout regression tests. They render the real views on the shared WPF
/// thread and assert the two things a visual acceptance pass cannot compromise: the
/// state-dependent surfaces are mutually exclusive, and the shell folds its chrome
/// instead of clipping its content.
/// </summary>
[Collection(WpfCollection.Name)]
public sealed class VisualLayoutTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"aeron-visual-layout-{Guid.NewGuid():N}");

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

    [Fact]
    public void ActivityAuditView_RendersTheRecordsAndNeverTheEmptyStateAtTheSameTime()
    {
        WpfTestHost.EnsureApplication();

        using var kernel = SecurityKernel.Create(
            KernelHarness.CreateOptions(Path.Combine(_root, "records"), SystemClock.Instance));

        var populated = new ActivityAuditViewModel(
            new SecurityKernelStartupResult(kernel, "operational", string.Empty),
            new NullLogger());

        populated.RefreshAsync().GetAwaiter().GetResult();

        var filtered = new ActivityAuditViewModel(
            new SecurityKernelStartupResult(kernel, "operational", string.Empty),
            new NullLogger());

        filtered.RefreshAsync().GetAwaiter().GetResult();
        filtered.FilterText = "no-such-kind";

        WpfTestHost.Run(() =>
        {
            var withRecords = new ActivityAuditView
            {
                DataContext = populated,
                Width = 1200,
                Height = 800
            };

            withRecords.Measure(new Size(1200, 800));
            withRecords.Arrange(new Rect(0, 0, 1200, 800));
            withRecords.UpdateLayout();

            Assert.Equal(Visibility.Visible, withRecords.RecordsList.Visibility);
            Assert.Equal(Visibility.Collapsed, withRecords.StateBlock.Visibility);

            var withoutRecords = new ActivityAuditView
            {
                DataContext = filtered,
                Width = 1200,
                Height = 800
            };

            withoutRecords.Measure(new Size(1200, 800));
            withoutRecords.Arrange(new Rect(0, 0, 1200, 800));
            withoutRecords.UpdateLayout();

            Assert.Equal(Visibility.Collapsed, withoutRecords.RecordsList.Visibility);
            Assert.Equal(Visibility.Visible, withoutRecords.StateBlock.Visibility);
        });
    }

    [Fact]
    public async Task ActiveConversationView_RendersTheEmptyStateAndNeverTheTranscript()
    {
        WpfTestHost.EnsureApplication();

        var shell = await CreateShellAsync();
        var viewModel = shell.ActiveConversation;

        WpfTestHost.Run(() =>
        {
            var view = new ActiveConversationView
            {
                DataContext = viewModel,
                Width = 1200,
                Height = 800
            };

            view.Measure(new Size(1200, 800));
            view.Arrange(new Rect(0, 0, 1200, 800));
            view.UpdateLayout();

            Assert.Equal(Visibility.Collapsed, view.TranscriptList.Visibility);
            Assert.Equal(Visibility.Visible, view.TranscriptEmptyState.Visibility);
        });
    }

    [Fact]
    public void Shell_FoldsTheContextPanelAndStatusPillsWhenTheWindowIsNarrow()
    {
        WpfTestHost.EnsureApplication();

        WpfTestHost.Run(() =>
        {
            var shell = new ShellView
            {
                Width = 1600,
                Height = 1000
            };

            shell.Measure(new Size(1600, 1000));
            shell.Arrange(new Rect(0, 0, 1600, 1000));
            shell.UpdateLayout();

            shell.ApplyResponsiveLayout(1600);

            Assert.Equal(Visibility.Visible, shell.ContextPanel.Visibility);
            Assert.Equal(Visibility.Visible, shell.StatusPills.Visibility);

            shell.ApplyResponsiveLayout(1000);

            Assert.Equal(Visibility.Collapsed, shell.ContextPanel.Visibility);
            Assert.Equal(Visibility.Collapsed, shell.StatusPills.Visibility);

            // The navigation rail narrows but is never removed.
            Assert.True(shell.NavRail.Width > 0);
            Assert.Equal(Visibility.Visible, shell.NavRail.Visibility);
        });
    }

    [Fact]
    public async Task Shell_NeverLaysOutAnythingOutsideItsOwnBounds()
    {
        WpfTestHost.EnsureApplication();

        var shell = await CreateShellAsync();

        WpfTestHost.Run(() =>
        {
            var view = new ShellView
            {
                DataContext = shell,
                Width = 1000,
                Height = 800
            };

            view.Measure(new Size(1000, 800));
            view.Arrange(new Rect(0, 0, 1000, 800));
            view.UpdateLayout();
            view.ApplyResponsiveLayout(1000);
            view.UpdateLayout();

            foreach (var element in Descendants(view))
            {
                if (element.Visibility != Visibility.Visible)
                {
                    continue;
                }

                if (element.RenderSize.Width <= 0 || element.RenderSize.Height <= 0)
                {
                    continue;
                }

                var bounds = element.TransformToAncestor(view).TransformBounds(
                    new Rect(0, 0, element.RenderSize.Width, element.RenderSize.Height));

                Assert.True(
                    bounds.Right <= view.ActualWidth + 1,
                    $"'{element.GetType().Name}' reaches {bounds.Right:0.#}px, past the {view.ActualWidth:0.#}px shell width.");

                Assert.True(
                    bounds.Left >= -1,
                    $"'{element.GetType().Name}' starts at {bounds.Left:0.#}px, before the shell origin.");
            }
        });
    }

    /// <summary>Walks the visual tree below the given root.</summary>
    private static IEnumerable<FrameworkElement> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);

        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(root, index) is not FrameworkElement child)
            {
                continue;
            }

            yield return child;

            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }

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

    /// <summary>A logger that writes nothing.</summary>
    private sealed class NullLogger : IAeronLogger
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
