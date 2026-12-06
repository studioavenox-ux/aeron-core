namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Shared base for the seven AERON screen view models.
/// </summary>
public abstract class ScreenViewModelBase : ObservableObject, IScreenViewModel
{
    protected ScreenViewModelBase(AeronScreenKey key, string title, string subtitle)
    {
        Key = key;
        Title = title;
        Subtitle = subtitle;
    }

    public AeronScreenKey Key { get; }

    public string Title { get; }

    public string Subtitle { get; }

    public abstract Task RefreshAsync(CancellationToken cancellationToken = default);
}
