using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Aeron.Core;
using Aeron.Desktop.ViewModels;
using Aeron.Desktop.Views;
using Aeron.Infrastructure;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// The Mission 07 visual evidence harness. It renders every screen of the real shell
/// at the three required viewport sizes and at two elevated DPI scales, and writes the
/// PNGs under <c>artifacts/screenshots</c> so they can be reviewed and published as a
/// CI artifact.
/// <para>
/// The harness renders the actual <see cref="ShellView"/> with the actual view models
/// backed by the actual services. Nothing is stubbed for the screenshot.
/// </para>
/// <para>
/// The live state is read on the test thread and the rendering happens on the shared
/// WPF thread. Screen selection is done on the WPF thread as well, so every binding
/// update is raised on the thread that owns the visual tree and the render is
/// deterministic.
/// </para>
/// </summary>
[Collection(WpfCollection.Name)]
public sealed class ScreenshotTests : IDisposable
{
    private static readonly (int Width, int Height)[] ViewportSizes =
    [
        (1600, 1000),
        (1440, 900),
        (1280, 800),
    ];

    /// <summary>
    /// The whole render batch shares one UI-thread action, so the batch cannot be
    /// interleaved with another test's UI work and cannot wedge the pipeline for
    /// longer than the single timeout allows.
    /// </summary>
    private static readonly TimeSpan RenderTimeout = TimeSpan.FromMinutes(8);

    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"aeron-screenshot-tests-{Guid.NewGuid():N}");

    private readonly string _outputDirectory;

    public ScreenshotTests()
    {
        _outputDirectory = Path.Combine(LocateRepositoryRoot(), "artifacts", "screenshots");
        Directory.CreateDirectory(_outputDirectory);
    }

    [Fact]
    public async Task Screenshots_CaptureEveryScreenAtEveryRequiredViewportSize()
    {
        WpfTestHost.EnsureApplication();

        await using var host = AeronFoundationHost.Create(AppPaths.FromRoot(_root));
        await host.Lifecycle.StartAsync();

        using var tray = new RecordingSystemTrayService();
        tray.Initialize("AERON");

        using var foundation = new MainWindowViewModel(
            host.Lifecycle,
            host.HealthService,
            host.EventBus,
            tray,
            host.Logger);

        using var security = new SecurityViewModel(host.SecurityKernel, host.Logger);

        using var shell = new ShellViewModel(
            foundation,
            security,
            host.SecurityKernel,
            host.Lifecycle,
            host.HealthService,
            host.Paths,
            () => host.MemoryStatus,
            host.Logger);

        await shell.RefreshAllAsync();

        var captured = 0;

        WpfTestHost.Run(
            () =>
            {
                foreach (var screen in Enum.GetValues<AeronScreenKey>())
                {
                    foreach (var (width, height) in ViewportSizes)
                    {
                        var path = Path.Combine(
                            _outputDirectory,
                            $"{screen.ToString().ToLowerInvariant()}-{width}x{height}.png");

                        Render(shell, screen, width, height, 96, path);
                        captured++;
                    }
                }

                // Elevated DPI renders prove the layout survives scaling: the logical
                // viewport shrinks while the pixel surface stays the same.
                foreach (var (dpi, scale) in new[] { (144, 150), (192, 200) })
                {
                    var logicalWidth = 1600 / (dpi / 96d);
                    var logicalHeight = 1000 / (dpi / 96d);

                    var path = Path.Combine(
                        _outputDirectory,
                        $"assistantworkspace-1600x1000-dpi{scale}.png");

                    Render(
                        shell,
                        AeronScreenKey.AssistantWorkspace,
                        logicalWidth,
                        logicalHeight,
                        dpi,
                        path);

                    captured++;
                }
            },
            RenderTimeout);

        Assert.Equal((Enum.GetValues<AeronScreenKey>().Length * ViewportSizes.Length) + 2, captured);
    }

    private static void Render(
        ShellViewModel shell,
        AeronScreenKey screen,
        double width,
        double height,
        double dpi,
        string path)
    {
        // The screen is selected on the WPF thread so every binding update is raised
        // on the thread that owns the visual tree.
        shell.SelectScreen(screen);

        var view = new ShellView
        {
            DataContext = shell,
            Width = width,
            Height = height
        };

        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();

        var pixelWidth = (int)Math.Round(width * dpi / 96d);
        var pixelHeight = (int)Math.Round(height * dpi / 96d);

        var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(view);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using (var stream = File.Create(path))
        {
            encoder.Save(stream);
        }

        // A blank frame would mean the shell never painted. Verify the render carries
        // real content before the file is accepted as evidence.
        var probe = new byte[pixelWidth * pixelHeight * 4];
        bitmap.CopyPixels(probe, pixelWidth * 4, 0);

        var distinct = new HashSet<int>();
        for (var index = 0; index < probe.Length; index += 4)
        {
            distinct.Add((probe[index] << 16) | (probe[index + 1] << 8) | probe[index + 2]);
            if (distinct.Count > 8)
            {
                break;
            }
        }

        Assert.True(
            distinct.Count > 2,
            $"The rendered frame for '{screen}' at {width}x{height} is blank.");

        // Release the binding subscriptions before the next render replaces the view.
        view.DataContext = null;
    }

    public void Dispose()
    {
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

    private static string LocateRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Aeron.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Unable to locate the AERON repository root.");
    }
}
