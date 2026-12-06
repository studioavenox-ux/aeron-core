using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Aeron.Desktop.Tests;

/// <summary>One frame of the Mission 08 layout evidence.</summary>
internal sealed record LayoutAuditEntry(
    string Screen,
    string Viewport,
    double LogicalWidth,
    double LogicalHeight,
    double Dpi,
    int PixelWidth,
    int PixelHeight,
    int ElementCount,
    int DistinctColours,
    double PaintedPercent,
    IReadOnlyList<string> Findings)
{
    /// <summary>True when the frame has no layout defect at all.</summary>
    public bool IsClean => Findings.Count == 0;
}

/// <summary>
/// The Mission 08 layout auditor.
/// <para>
/// A rendered PNG proves that something was painted. It does not prove that the
/// layout was correct. This auditor reads the live visual tree of the shell at the
/// moment it is rendered and answers the questions a visual acceptance pass has to
/// answer: was the surface laid out at the requested logical size, does any element
/// reach outside the shell, does any text run paint outside the space it was given,
/// and did the frame actually carry content.
/// </para>
/// </summary>
internal static class LayoutAudit
{
    /// <summary>The AERON canvas colour, taken from the design system token file.</summary>
    private const byte CanvasBlue = 0x10;
    private const byte CanvasGreen = 0x0B;
    private const byte CanvasRed = 0x08;

    /// <summary>The slack, in device-independent pixels, allowed for rounding.</summary>
    public const double Tolerance = 1.5;

    /// <summary>Inspects a rendered shell and returns everything the report needs.</summary>
    public static LayoutAuditEntry Inspect(
        string screen,
        string viewport,
        FrameworkElement root,
        double logicalWidth,
        double logicalHeight,
        double dpi,
        int pixelWidth,
        int pixelHeight,
        byte[] pixels)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(pixels);

        var findings = new List<string>();
        var elementCount = 0;

        // 1. The surface must have been laid out at the requested logical size. This
        //    is the DPI check: the logical viewport shrinks as the scale rises.
        if (Math.Abs(root.ActualWidth - logicalWidth) > Tolerance ||
            Math.Abs(root.ActualHeight - logicalHeight) > Tolerance)
        {
            findings.Add(
                $"the shell was laid out at {root.ActualWidth:0.#}x{root.ActualHeight:0.#} " +
                $"instead of {logicalWidth:0.#}x{logicalHeight:0.#}");
        }

        // 2. The pixel surface must match the requested scale.
        var expectedPixelWidth = (int)Math.Round(logicalWidth * dpi / 96d);
        var expectedPixelHeight = (int)Math.Round(logicalHeight * dpi / 96d);

        if (pixelWidth != expectedPixelWidth || pixelHeight != expectedPixelHeight)
        {
            findings.Add(
                $"the render is {pixelWidth}x{pixelHeight}px instead of " +
                $"{expectedPixelWidth}x{expectedPixelHeight}px at {dpi:0}dpi");
        }

        // 3. Nothing may be laid out outside the shell, and no text run may paint
        //    outside the space it was given.
        foreach (var element in Descendants(root))
        {
            if (element is not FrameworkElement framework ||
                framework.Visibility != Visibility.Visible ||
                framework.RenderSize.Width <= 0 ||
                framework.RenderSize.Height <= 0)
            {
                continue;
            }

            if (HasHorizontallyScrollableAncestor(framework, root))
            {
                continue;
            }

            elementCount++;

            var bounds = framework.TransformToAncestor(root).TransformBounds(
                new Rect(0, 0, framework.RenderSize.Width, framework.RenderSize.Height));

            if (bounds.Right > root.ActualWidth + Tolerance)
            {
                findings.Add(
                    $"'{Describe(framework)}' reaches {bounds.Right:0.#}px, past the " +
                    $"{root.ActualWidth:0.#}px shell width");
            }

            if (bounds.Left < -Tolerance)
            {
                findings.Add(
                    $"'{Describe(framework)}' starts at {bounds.Left:0.#}px, before the shell origin");
            }

            // A text run that neither wraps nor trims paints outside its own slot.
            if (framework is TextBlock text &&
                text.TextWrapping == TextWrapping.NoWrap &&
                text.TextTrimming == TextTrimming.None &&
                text.DesiredSize.Width > framework.ActualWidth + Tolerance)
            {
                findings.Add(
                    $"the text '{Shorten(text.Text)}' in {Describe(text)} needs " +
                    $"{text.DesiredSize.Width:0.#}px but only has {framework.ActualWidth:0.#}px");
            }
        }

        // 4. The frame must carry real content, not just the canvas colour.
        var distinctColours = new HashSet<int>();
        var painted = 0;
        var sampled = 0;

        for (var y = 0; y < pixelHeight; y += 4)
        {
            for (var x = 0; x < pixelWidth; x += 4)
            {
                var index = ((y * pixelWidth) + x) * 4;

                if (index + 3 >= pixels.Length)
                {
                    continue;
                }

                var blue = pixels[index];
                var green = pixels[index + 1];
                var red = pixels[index + 2];

                distinctColours.Add((red << 16) | (green << 8) | blue);
                sampled++;

                if (blue != CanvasBlue || green != CanvasGreen || red != CanvasRed)
                {
                    painted++;
                }
            }
        }

        var paintedPercent = sampled == 0 ? 0d : painted * 100d / sampled;

        if (distinctColours.Count < 4)
        {
            findings.Add($"the frame carries only {distinctColours.Count} distinct colours");
        }

        if (paintedPercent < 5d)
        {
            findings.Add($"only {paintedPercent:0.#}% of the frame is painted");
        }

        return new LayoutAuditEntry(
            screen,
            viewport,
            logicalWidth,
            logicalHeight,
            dpi,
            pixelWidth,
            pixelHeight,
            elementCount,
            distinctColours.Count,
            paintedPercent,
            findings);
    }

    /// <summary>Walks the visual tree below the given root.</summary>
    public static IEnumerable<FrameworkElement> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);

        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(root, index) is FrameworkElement child)
            {
                yield return child;

                foreach (var descendant in Descendants(child))
                {
                    yield return descendant;
                }
            }
        }
    }

    /// <summary>
    /// True when the element sits inside a scroll viewer that can scroll sideways.
    /// Content in such a region is allowed to be wider than the shell, because the
    /// user can bring it into view.
    /// </summary>
    public static bool HasHorizontallyScrollableAncestor(DependencyObject element, DependencyObject root)
    {
        var current = VisualTreeHelper.GetParent(element);

        while (current is not null && !ReferenceEquals(current, root))
        {
            if (current is ScrollViewer viewer && viewer.ScrollableWidth > 0)
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private static string Describe(FrameworkElement element) =>
        string.IsNullOrWhiteSpace(element.Name)
            ? element.GetType().Name
            : element.GetType().Name + " '" + element.Name + "'";

    private static string Shorten(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return text.Length <= 40 ? text : text[..40] + "...";
    }
}
