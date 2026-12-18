using System.Windows;
using System.Windows.Controls;
using Aeron.Desktop.ViewModels;

namespace Aeron.Desktop.Controls;

/// <summary>
/// The shared empty / unavailable state block. It states what is missing and why,
/// so an empty surface is always an explicit statement rather than a blank area.
/// </summary>
public partial class AeronEmptyState : UserControl
{
    public AeronEmptyState()
    {
        InitializeComponent();
    }

    /// <summary>The headline of the empty state.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(AeronEmptyState),
        new PropertyMetadata(string.Empty));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>The explanation shown under the headline.</summary>
    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message),
        typeof(string),
        typeof(AeronEmptyState),
        new PropertyMetadata(string.Empty));

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <summary>The semantic tone of the state marker.</summary>
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone),
        typeof(StatusTone),
        typeof(AeronEmptyState),
        new PropertyMetadata(StatusTone.Warning));

    public StatusTone Tone
    {
        get => (StatusTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }
}
