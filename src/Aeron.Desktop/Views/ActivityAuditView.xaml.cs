using System.Windows.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Activity and Audit Centre screen. Presentation only; all state comes from
/// <see cref="ViewModels.ActivityAuditViewModel"/>.
/// </summary>
public partial class ActivityAuditView : UserControl
{
    public ActivityAuditView()
    {
        InitializeComponent();
    }
}
