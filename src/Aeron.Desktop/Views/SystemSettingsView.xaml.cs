using System.Windows.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The System Settings screen. Presentation only; all state comes from
/// <see cref="ViewModels.SystemSettingsViewModel"/>.
/// </summary>
public partial class SystemSettingsView : UserControl
{
    public SystemSettingsView()
    {
        InitializeComponent();
    }
}
