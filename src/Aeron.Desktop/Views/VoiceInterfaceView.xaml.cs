using System.Windows.Controls;

namespace Aeron.Desktop.Views;

/// <summary>
/// The Voice Interface screen. Presentation only; all state comes from
/// <see cref="ViewModels.VoiceInterfaceViewModel"/>.
/// </summary>
public partial class VoiceInterfaceView : UserControl
{
    public VoiceInterfaceView()
    {
        InitializeComponent();
    }
}
