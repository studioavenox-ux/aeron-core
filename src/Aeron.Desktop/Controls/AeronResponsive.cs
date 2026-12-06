using System.Windows.Controls.Primitives;

namespace Aeron.Desktop.Controls;

/// <summary>
/// The AERON responsive breakpoints.
/// <para>
/// The shell and every screen share these numbers, so a layout decision made in one
/// place is the same decision everywhere. The rules are expressed against the
/// available width rather than against a particular window size, because the shell has
/// to survive a 200% display scale, a snapped window, and a maximised monitor without
/// ever clipping or overflowing its own content.
/// </para>
/// <para>
/// The rule throughout is <em>reflow, never shrink</em>: when the available width
/// falls, the layout gives whole elements less room or moves them onto another row.
/// No font size is reduced to make a layout fit, because a screen that has to be read
/// at 8pt is a screen that has failed.
/// </para>
/// </summary>
public static class AeronResponsive
{
    /// <summary>
    /// Below this shell width the contextual intelligence panel is folded away and the
    /// screen host keeps the space. The panel duplicates information that the screens
    /// already carry, so folding it costs no facts.
    /// </summary>
    public const double ContextPanelBreakpoint = 1280d;

    /// <summary>
    /// Below this shell width the live status pills are folded away. The same three
    /// facts are shown on the screens themselves, so nothing is lost.
    /// </summary>
    public const double StatusPillsBreakpoint = 1180d;

    /// <summary>Below this shell width the navigation rail uses its compact width.</summary>
    public const double CompactRailBreakpoint = 1120d;

    /// <summary>The compact width of the navigation rail.</summary>
    public const double CompactRailWidth = 200d;

    /// <summary>At or above this content width four equal tiles fit on one row.</summary>
    public const double WideTileBreakpoint = 780d;

    /// <summary>At or above this content width two equal tiles fit on one row.</summary>
    public const double MediumTileBreakpoint = 420d;

    /// <summary>
    /// Chooses how many equal-width tiles fit on one row at the given content width.
    /// The tile grid reflows onto fewer columns instead of compressing the content.
    /// </summary>
    public static int TileColumnsFor(double contentWidth)
    {
        if (contentWidth >= WideTileBreakpoint)
        {
            return 4;
        }

        if (contentWidth >= MediumTileBreakpoint)
        {
            return 2;
        }

        return 1;
    }

    /// <summary>
    /// True when the contextual intelligence panel fits beside the screen host at the
    /// given shell width.
    /// </summary>
    public static bool ShowsContextPanel(double shellWidth) => shellWidth >= ContextPanelBreakpoint;

    /// <summary>
    /// True when the live status pills fit in the command bar at the given shell width.
    /// </summary>
    public static bool ShowsStatusPills(double shellWidth) => shellWidth >= StatusPillsBreakpoint;

    /// <summary>
    /// The navigation rail width for the given shell width.
    /// </summary>
    public static double RailWidthFor(double shellWidth, double fullWidth) =>
        shellWidth >= CompactRailBreakpoint ? fullWidth : CompactRailWidth;

    /// <summary>
    /// Reflows a tile row so that it shows the number of equal tiles that actually
    /// fits the available width. The tiles move onto another row instead of being
    /// squeezed, so no label has to be made smaller to fit.
    /// </summary>
    public static void ApplyTileColumns(UniformGrid? row, double contentWidth)
    {
        if (row is null)
        {
            return;
        }

        var columns = TileColumnsFor(contentWidth);

        if (row.Columns != columns)
        {
            row.Columns = columns;
        }
    }
}
