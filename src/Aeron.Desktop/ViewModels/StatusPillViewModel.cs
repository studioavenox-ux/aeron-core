namespace Aeron.Desktop.ViewModels;

/// <summary>
/// A compact labelled status indicator shown in the command bar and on cards.
/// The text always reflects real runtime state; the tone only describes that state.
/// </summary>
public sealed class StatusPillViewModel : ObservableObject
{
    private string _text = string.Empty;
    private StatusTone _tone = StatusTone.Neutral;
    private string _accessibilityDescription = string.Empty;

    public StatusPillViewModel(string text, StatusTone tone, string? accessibilityDescription = null)
    {
        _text = text;
        _tone = tone;
        _accessibilityDescription = accessibilityDescription ?? text;
    }

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public StatusTone Tone
    {
        get => _tone;
        set => SetProperty(ref _tone, value);
    }

    /// <summary>Screen-reader text for the pill. Defaults to the visible text.</summary>
    public string AccessibilityDescription
    {
        get => _accessibilityDescription;
        set => SetProperty(ref _accessibilityDescription, value);
    }
}
