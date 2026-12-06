using System.Windows;
using System.Windows.Controls;
using Aeron.Desktop.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Security Dashboard screen. The Emergency Stop and Owner unlock controls are
/// bound directly to the existing approved <see cref="ViewModels.SecurityViewModel"/>,
/// so no security boundary is re-implemented or weakened here.
/// </summary>
public partial class SecurityDashboardView : UserControl
{
    public SecurityDashboardView()
    {
        InitializeComponent();
    }

    private void OnViewSizeChanged(object sender, SizeChangedEventArgs e) =>
        AeronResponsive.ApplyTileColumns(TileRow, e.NewSize.Width);

    /// <summary>
    /// Reflows the tile row for the available width. The tiles move onto fewer
    /// columns rather than being compressed, so no label has to shrink.
    /// </summary>
    public void ApplyResponsiveLayout(double contentWidth) =>
        AeronResponsive.ApplyTileColumns(TileRow, contentWidth);
}
