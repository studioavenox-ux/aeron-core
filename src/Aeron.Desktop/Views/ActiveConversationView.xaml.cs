using System.Windows.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Active Conversation screen. Presentation only; all state comes from
/// <see cref="ViewModels.ActiveConversationViewModel"/>.
/// </summary>
public partial class ActiveConversationView : UserControl
{
    public ActiveConversationView()
    {
        InitializeComponent();
    }
}
