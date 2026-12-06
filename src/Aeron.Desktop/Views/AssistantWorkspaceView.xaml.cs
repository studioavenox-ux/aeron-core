using System.Windows.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Assistant Workspace screen. The view is presentation only; every value it
/// renders comes from <see cref="ViewModels.AssistantWorkspaceViewModel"/>.
/// </summary>
public partial class AssistantWorkspaceView : UserControl
{
    public AssistantWorkspaceView()
    {
        InitializeComponent();
    }
}
