namespace Aeron.Desktop.ViewModels;

/// <summary>
/// A navigation rail entry. The shell owns the selection state; the item only
/// reports it and raises the navigation request.
/// </summary>
public sealed class NavigationItemViewModel : ObservableObject
{
    private readonly Action<AeronScreenKey> _navigate;
    private bool _isSelected;
    private bool _isEnabled = true;

    public NavigationItemViewModel(AeronScreenKey key, string title, Action<AeronScreenKey> navigate)
    {
        Key = key;
        Title = title;
        _navigate = navigate;
    }

    public AeronScreenKey Key { get; }

    public string Title { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool IsEnabled
    {
        get => _isEnabled;
        set => SetProperty(ref _isEnabled, value);
    }

    /// <summary>Requests navigation to this entry.</summary>
    public void Invoke() => _navigate(Key);
}
