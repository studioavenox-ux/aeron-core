namespace Aeron.Desktop.ViewModels;

/// <summary>
/// A navigation shortcut on a screen. Quick actions always perform real navigation;
/// none of them is decorative.
/// </summary>
public sealed class QuickActionViewModel : ObservableObject
{
    private readonly Action<AeronScreenKey> _navigate;

    public QuickActionViewModel(string title, string detail, AeronScreenKey target, Action<AeronScreenKey> navigate)
    {
        Title = title;
        Detail = detail;
        Target = target;
        _navigate = navigate;
    }

    public string Title { get; }

    public string Detail { get; }

    public AeronScreenKey Target { get; }

    public void Invoke() => _navigate(Target);
}
