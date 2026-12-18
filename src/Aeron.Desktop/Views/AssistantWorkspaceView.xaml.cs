using System.Windows;
using System.Windows.Controls;
using Aeron.Desktop.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Assistant Workspace screen. Presentation only; all state comes from
/// <see cref="ViewModels.AssistantWorkspaceViewModel"/>.
/// </summary>
public partial class AssistantWorkspaceView : UserControl
{
    public AssistantWorkspaceView()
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
