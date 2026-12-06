using System.Windows;
using System.Windows.Controls;
using Aeron.Desktop.ViewModels;

namespace Aeron.Desktop.Controls;

/// <summary>
/// A compact statistic tile used across the AERON screens. The tile is presentation
/// only: it never computes a value and never changes application state.
/// </summary>
public partial class AeronStatTile : UserControl
{
    public AeronStatTile()
    {
        InitializeComponent();
    }

    /// <summary>The small caption above the value.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(AeronStatTile),
        new PropertyMetadata(string.Empty));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>The headline value.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(AeronStatTile),
        new PropertyMetadata(string.Empty));

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Optional supporting line under the value.</summary>
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(
        nameof(Detail),
        typeof(string),
        typeof(AeronStatTile),
        new PropertyMetadata(string.Empty));

    public string Detail
    {
        get => (string)GetValue(DetailProperty);
        set => SetValue(DetailProperty, value);
    }

    /// <summary>The semantic tone of the tile's status dot.</summary>
    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone),
        typeof(StatusTone),
        typeof(AeronStatTile),
        new PropertyMetadata(StatusTone.Neutral));

    public StatusTone Tone
    {
        get => (StatusTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }
}
