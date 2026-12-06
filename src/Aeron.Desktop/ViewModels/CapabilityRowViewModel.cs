namespace Aeron.Desktop.ViewModels;

/// <summary>
/// One capability row on a screen. Capabilities are reported from verifiable
/// repository facts, never from a wish list: a capability that is not implemented
/// in this build is shown as unavailable, together with the reason.
/// </summary>
public sealed class CapabilityRowViewModel : ObservableObject
{
    private string _name = string.Empty;
    private string _detail = string.Empty;
    private StatusTone _tone = StatusTone.Neutral;
    private bool _isAvailable;

    public CapabilityRowViewModel(string name, string detail, StatusTone tone, bool isAvailable)
    {
        _name = name;
        _detail = detail;
        _tone = tone;
        _isAvailable = isAvailable;
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Detail
    {
        get => _detail;
        set => SetProperty(ref _detail, value);
    }

    public StatusTone Tone
    {
        get => _tone;
        set => SetProperty(ref _tone, value);
    }

    /// <summary>True only when the capability genuinely works in this build.</summary>
    public bool IsAvailable
    {
        get => _isAvailable;
        set => SetProperty(ref _isAvailable, value);
    }

    /// <summary>Short state word shown in the status column.</summary>
    public string StateText => IsAvailable ? "Available" : "Unavailable";
}
