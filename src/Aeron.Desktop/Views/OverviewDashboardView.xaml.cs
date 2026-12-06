using System.Windows.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Overview Dashboard screen. Presentation only; all state comes from
/// <see cref="ViewModels.OverviewDashboardViewModel"/>.
/// </summary>
public partial class OverviewDashboardView : UserControl
{
    public OverviewDashboardView()
    {
        InitializeComponent();
    }
}
