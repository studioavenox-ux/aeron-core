using System.IO;
using System.Windows;
using System.Windows.Media;
using Aeron.Desktop.ViewModels;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// Verifies that the AERON shell uses exactly one design system, that the palette
/// matches the approved Stitch specification, and that no web technology, remote font,
/// or Tailwind artefact has crept into the native application.
/// </summary>
[Collection(WpfCollection.Name)]
public sealed class DesignSystemTests
{
    private static readonly string RepositoryRoot = LocateRepositoryRoot();

    /// <summary>
    /// The approved AERON palette, translated from the Stitch export. Every value is
    /// asserted against the loaded resource dictionary so a palette drift fails the
    /// build instead of shipping silently.
    /// </summary>
    public static TheoryData<string, string> ExpectedPalette => new()
    {
        { "AeronSurfaceCanvasBrush", "#080B10" },
        { "AeronSurfaceBaseBrush", "#101722" },
        { "AeronSurfaceElevatedBrush", "#151E2B" },
        { "AeronSurfaceRaisedBrush", "#1B2636" },
        { "AeronPrimaryBrush", "#00D9FF" },
        { "AeronTextPrimaryBrush", "#F1F5F9" },
        { "AeronTextSecondaryBrush", "#B9C5D0" },
        { "AeronTextMutedBrush", "#8996A7" },
        { "AeronSuccessBrush", "#34D399" },
        { "AeronWarningBrush", "#FEBB29" },
        { "AeronErrorBrush", "#FF5449" },
        { "AeronOutlineBrush", "#546063" },
        { "AeronOutlineVariantBrush", "#253237" },
    };

    /// <summary>
    /// The Milestone 1 resource keys are kept as a compatibility layer. They must stay
    /// aligned with the design system, otherwise the shell would carry two palettes.
    /// </summary>
    public static TheoryData<string, string> ExpectedLegacyAliases => new()
    {
        { "AeronWindowBackgroundBrush", "#080B10" },
        { "AeronHeaderBackgroundBrush", "#101722" },
        { "AeronCardBackgroundBrush", "#151E2B" },
        { "AeronBorderBrush", "#253237" },
        { "AeronAccentBrush", "#00D9FF" },
        { "AeronDangerBrush", "#FF5449" },
        { "AeronButtonBackgroundBrush", "#1B2636" },
        { "AeronButtonHoverBrush", "#151E2B" },
        { "AeronButtonPressedBrush", "#080B10" },
    };

    [Theory]
    [MemberData(nameof(ExpectedPalette))]
    public void DesignSystem_ExposesTheApprovedStitchPalette(string key, string expectedHex)
    {
        var brush = FindResource(key) as SolidColorBrush;

        Assert.NotNull(brush);
        Assert.Equal(expectedHex, ToHex(brush!.Color));
    }

    [Theory]
    [MemberData(nameof(ExpectedLegacyAliases))]
    public void DesignSystem_LegacyFoundationKeysMapOntoTheCurrentTokens(string key, string expectedHex)
    {
        var brush = FindResource(key) as SolidColorBrush;

        Assert.NotNull(brush);
        Assert.Equal(expectedHex, ToHex(brush!.Color));
    }

    [Fact]
    public void DesignSystem_DeclaresBrandFontsWithLocalWindowsFallbacksAndNoRemoteDownload()
    {
        AssertFont("AeronFontDisplay", "Red Hat Text", "Segoe UI");
        AssertFont("AeronFontBody", "Instrument Sans", "Segoe UI");
        AssertFont("AeronFontMono", "Source Code Pro", "Consolas");

        void AssertFont(string key, string brandFace, string fallback)
        {
            var family = FindResource(key) as FontFamily;
            Assert.NotNull(family);
            var source = family!.Source;
            Assert.Contains(brandFace, source, StringComparison.Ordinal);
            Assert.Contains(fallback, source, StringComparison.Ordinal);
            Assert.DoesNotContain("http", source, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("https", source, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void DesignSystem_ExposesTheApprovedRadiiAndMotionDurations()
    {
        Assert.Equal(new CornerRadius(4), Assert.IsType<CornerRadius>(FindResource("AeronRadiusSm")));
        Assert.Equal(new CornerRadius(8), Assert.IsType<CornerRadius>(FindResource("AeronRadiusMd")));
        Assert.Equal(new CornerRadius(10), Assert.IsType<CornerRadius>(FindResource("AeronRadiusLg")));
        Assert.Equal(new CornerRadius(12), Assert.IsType<CornerRadius>(FindResource("AeronRadiusXl")));
        Assert.Equal(new CornerRadius(16), Assert.IsType<CornerRadius>(FindResource("AeronRadiusXxl")));

        var state = Assert.IsType<Duration>(FindResource("AeronStateTransition"));
        var panel = Assert.IsType<Duration>(FindResource("AeronPanelTransition"));

        Assert.Equal(TimeSpan.FromMilliseconds(120), state.TimeSpan);
        Assert.Equal(TimeSpan.FromMilliseconds(200), panel.TimeSpan);
    }

    [Fact]
    public void ApplicationShell_UsesExactlyOneDesignSystemEntryPoint()
    {
        var appXaml = Path.Combine(RepositoryRoot, "src", "Aeron.Desktop", "App.xaml");
        var text = File.ReadAllText(appXaml);

        var merged = System.Text.RegularExpressions.Regex.Matches(text, "Source\\s*=\\s*\"([^\"]+)\"");

        Assert.Single(merged);
        Assert.Equal("Themes/FoundationDark.xaml", merged[0].Groups[1].Value);
    }

    [Fact]
    public void DesktopProject_ContainsNoWebTechnologyRemoteFontOrTailwindArtefact()
    {
        string[] forbidden =
        [
            "tailwind",
            "cdn.",
            "fonts.googleapis.com",
            "unpkg.com",
            "jsdelivr",
            "WebView2",
            "Microsoft.Web.WebView",
            "WebBrowser",
            "System.Windows.Forms",
            "WebKit",
            "CefSharp",
        ];

        var desktopRoot = Path.Combine(RepositoryRoot, "src", "Aeron.Desktop");

        var files = Directory
            .GetFiles(desktopRoot, "*.*", SearchOption.AllDirectories)
            .Where(static path => !IsBuildOutput(path))
            .Where(static path =>
                path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                path.EndsWith(".props", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);

            foreach (var term in forbidden)
            {
                Assert.False(
                    text.Contains(term, StringComparison.OrdinalIgnoreCase),
                    $"'{Path.GetFileName(file)}' contains the forbidden term '{term}'.");
            }

            // The only URLs allowed in the native project are the WPF XML namespace
            // declarations, which are identifiers rather than network locations.
            foreach (System.Text.RegularExpressions.Match match in
                     System.Text.RegularExpressions.Regex.Matches(text, "https?://[^\"'\\s]+"))
            {
                var url = match.Value;
                Assert.True(
                    url.Contains("schemas.microsoft.com", StringComparison.Ordinal) ||
                    url.Contains("www.w3.org", StringComparison.Ordinal),
                    $"'{Path.GetFileName(file)}' references the remote location '{url}'.");
            }
        }
    }

    [Fact]
    public void DesignSystem_ProvidesTheSevenApprovedScreensAndTheirViewModels()
    {
        string[] expectedViews =
        [
            "AssistantWorkspaceView",
            "ActiveConversationView",
            "VoiceInterfaceView",
            "OverviewDashboardView",
            "SecurityDashboardView",
            "ActivityAuditView",
            "SystemSettingsView",
        ];

        var viewDirectory = Path.Combine(RepositoryRoot, "src", "Aeron.Desktop", "Views");
        var present = Directory.GetFiles(viewDirectory, "*.xaml")
            .Select(Path.GetFileNameWithoutExtension)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var view in expectedViews)
        {
            Assert.Contains(view, present);
        }

        // The shell view hosts all seven screens.
        Assert.Contains("ShellView", present);

        // Every screen key has a view model.
        var modelNames = Enum.GetNames<AeronScreenKey>();
        Assert.Equal(7, modelNames.Length);

        var viewModelDirectory = Path.Combine(RepositoryRoot, "src", "Aeron.Desktop", "ViewModels");
        var modelSources = string.Join(
            "\n",
            Directory.GetFiles(viewModelDirectory, "*.cs").Select(File.ReadAllText));

        foreach (var key in modelNames)
        {
            Assert.Contains($"AeronScreenKey.{key}", modelSources, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void DesignSystem_ExposesTheReusableContextPanelAndSharedTileControls()
    {
        Assert.NotNull(FindResource("AeronCapabilityRowTemplate"));
        Assert.NotNull(FindResource("AeronAuditRowTemplate"));
        Assert.NotNull(FindResource("AeronStatusPillStyle"));
        Assert.NotNull(FindResource("AeronToggleSwitchStyle"));
        Assert.NotNull(FindResource("AeronScrollViewerStyle"));

        var panel = new ContextPanelViewModel();
        Assert.False(panel.HasItems);
        panel.SetEmpty("Title", "Summary", "Nothing to report.");
        Assert.False(panel.HasItems);
        Assert.Equal("Nothing to report.", panel.EmptyMessage);

        panel.SetItems("Title", "Summary", StatusTone.Success, [new ContextPanelItemViewModel("Key", "Value")]);
        Assert.True(panel.HasItems);
        Assert.Equal(string.Empty, panel.EmptyMessage);
        Assert.Single(panel.Items);
    }

    /// <summary>
    /// Resolves a resource from the shared WPF application. The lookup runs on the
    /// shared STA thread because WPF objects are thread affine.
    /// </summary>
    private static object? FindResource(string key)
    {
        var application = WpfTestHost.EnsureApplication();
        return WpfTestHost.Run<object?>(() => application.TryFindResource(key));
    }

    private static string ToHex(Color color) =>
        $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static bool IsBuildOutput(string path)
    {
        var separator = Path.DirectorySeparatorChar;
        return path.Contains($"{separator}bin{separator}", StringComparison.OrdinalIgnoreCase) ||
               path.Contains($"{separator}obj{separator}", StringComparison.OrdinalIgnoreCase) ||
               path.Contains($"{separator}artifacts{separator}", StringComparison.OrdinalIgnoreCase);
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
