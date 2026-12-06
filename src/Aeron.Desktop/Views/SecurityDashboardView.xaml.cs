using System.Windows.Controls;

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
}
