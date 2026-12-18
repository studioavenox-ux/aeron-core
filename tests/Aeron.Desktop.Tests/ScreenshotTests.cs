using System.IO;
using System.Text.Json;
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
/// The Mission 08 visual evidence harness. It renders every screen of the real shell
/// at the three required viewport sizes and at two elevated DPI scales, and writes the
/// PNGs under <c>artifacts/screenshots</c> so they can be reviewed and published as a
/// CI artifact.
/// <para>
/// The harness renders the actual <see cref="ShellView"/> with the actual view models
/// backed by the actual services. Nothing is stubbed for the screenshot.
/// </para>
/// <para>
/// A rendered PNG proves that something was painted. It does not prove that the
/// layout was right, so every frame is also audited: the shell must be laid out at
/// the requested logical size, nothing may reach outside it, no text run may paint
/// outside the space it was given, and the frame must carry real content. The audit
/// result is written next to the frames as machine-readable evidence.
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
    /// The elevated scale renders. The logical viewport shrinks while the pixel
    /// surface stays the same, which is exactly what a 150% or 200% display scale
    /// does to the shell.
    /// </summary>
    private static readonly (double LogicalWidth, double LogicalHeight, double Dpi, int Scale)[] ScaleSizes =
    [
        (1600d / 1.5d, 1000d / 1.5d, 144d, 150),
        (1600d / 2d, 1000d / 2d, 192d, 200),
    ];

    /// <summary>
    /// The whole render batch shares one UI-thread action, so the batch cannot be
    /// interleaved with another test's UI work and cannot wedge the pipeline for
    /// longer than the single timeout allows.
    /// </summary>
    private static readonly TimeSpan RenderTimeout = TimeSpan.FromMinutes(12);

    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        $"aeron-screenshot-tests-{Guid.NewGuid():N}");

    private readonly string _outputDirectory;
    private readonly string _reportPath;

    public ScreenshotTests()
    {
        var repositoryRoot = LocateRepositoryRoot();
        _outputDirectory = Path.Combine(repositoryRoot, "artifacts", "screenshots");
        _reportPath = Path.Combine(repositoryRoot, "artifacts", "mission08", "layout-report.json");

        Directory.CreateDirectory(_outputDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(_reportPath)!);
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

        var captures = new List<LayoutAuditEntry>();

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

                        captures.Add(Render(
                            shell,
                            screen,
                            width,
                            height,
                            96,
                            path,
                            $"{width}x{height}"));
                    }

                    // The elevated DPI renders prove the layout survives scaling: the
                    // logical viewport shrinks while the pixel surface stays the same.
                    foreach (var (logicalWidth, logicalHeight, dpi, scale) in ScaleSizes)
                    {
                        var name =
                            $"{screen.ToString().ToLowerInvariant()}-" +
                            $"{Math.Round(logicalWidth)}x{Math.Round(logicalHeight)}-dpi{scale}.png";

                        var path = Path.Combine(_outputDirectory, name);

                        captures.Add(Render(
                            shell,
                            screen,
                            logicalWidth,
                            logicalHeight,
                            dpi,
                            path,
                            $"{Math.Round(logicalWidth)}x{Math.Round(logicalHeight)}@{scale}%"));
                    }
                }
            },
            RenderTimeout);

        // Every screen is rendered at every viewport size and at every elevated scale.
        var expected = Enum.GetValues<AeronScreenKey>().Length *
            (ViewportSizes.Length + ScaleSizes.Length);

        Assert.Equal(expected, captures.Count);

        WriteReport(captures);

        // Every frame must be free of layout defects. The findings are reported
        // together so one run shows every problem rather than only the first.
        var defects = captures
            .Where(static entry => !entry.IsClean)
            .SelectMany(static entry => entry.Findings.Select(finding => $"{entry.Screen} {entry.Viewport}: {finding}"))
            .ToArray();

        if (defects.Length > 0)
        {
            // The defects are listed in the failure message so one run shows every
            // problem rather than only the first.
            throw new InvalidOperationException(
                "The rendered shell has layout defects:" + Environment.NewLine +
                string.Join(Environment.NewLine, defects));
        }
    }

    private static LayoutAuditEntry Render(
        ShellViewModel shell,
        AeronScreenKey screen,
        double width,
        double height,
        double dpi,
        string path,
        string viewport)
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

        // The shell folds its chrome on a narrow surface. The responsive layout is
        // applied explicitly so the frame is taken from the settled layout rather
        // than from the layout the first arrange happened to produce.
        view.ApplyResponsiveLayout(width);
        view.UpdateLayout();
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

        // The rendered frame is read back so the audit can prove that the surface
        // carries content and not just the canvas colour.
        var probe = new byte[pixelWidth * pixelHeight * 4];
        bitmap.CopyPixels(probe, pixelWidth * 4, 0);

        var entry = LayoutAudit.Inspect(
            screen.ToString(),
            viewport,
            view,
            width,
            height,
            dpi,
            pixelWidth,
            pixelHeight,
            probe);

        // Release the binding subscriptions before the next render replaces the view.
        view.DataContext = null;

        return entry;
    }

    private void WriteReport(IReadOnlyList<LayoutAuditEntry> captures)
    {
        var payload = new
        {
            generatedUtc = DateTimeOffset.UtcNow.ToString("O"),
            renderCount = captures.Count,
            cleanCount = captures.Count(static entry => entry.IsClean),
            renders = captures.Select(static entry => new
            {
                entry.Screen,
                entry.Viewport,
                entry.LogicalWidth,
                entry.LogicalHeight,
                entry.Dpi,
                entry.PixelWidth,
                entry.PixelHeight,
                entry.ElementCount,
                entry.DistinctColours,
                entry.PaintedPercent,
                entry.IsClean,
                entry.Findings
            }).ToArray()
        };

        File.WriteAllText(
            _reportPath,
            JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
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
