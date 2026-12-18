namespace Aeron.Desktop.ViewModels;

/// <summary>
/// A single transcript turn. Turns exist only when a live conversation source
/// supplies them; AERON currently has none.
/// </summary>
public sealed class ConversationTurnViewModel : ObservableObject
{
    private string _author = string.Empty;
    private string _body = string.Empty;
    private string _timestamp = string.Empty;
    private bool _isFromOwner;

    public ConversationTurnViewModel(string author, string body, string timestamp, bool isFromOwner)
    {
        _author = author;
        _body = body;
        _timestamp = timestamp;
        _isFromOwner = isFromOwner;
    }

    public string Author
    {
        get => _author;
        set => SetProperty(ref _author, value);
    }

    public string Body
    {
        get => _body;
        set => SetProperty(ref _body, value);
    }

    public string Timestamp
    {
        get => _timestamp;
        set => SetProperty(ref _timestamp, value);
    }

    public bool IsFromOwner
    {
        get => _isFromOwner;
        set => SetProperty(ref _isFromOwner, value);
    }
}
