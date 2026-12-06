namespace Aeron.Desktop.ViewModels;

/// <summary>
/// One row in a conversation list. Rows are only ever created from a live
/// conversation source; the workspace shows an explicit empty state instead of
/// sample conversations when no source exists.
/// </summary>
public sealed class ConversationRowViewModel : ObservableObject
{
    private string _title = string.Empty;
    private string _preview = string.Empty;
    private string _timestamp = string.Empty;
    private string _status = string.Empty;

    public ConversationRowViewModel(string title, string preview, string timestamp, string status)
    {
        _title = title;
        _preview = preview;
        _timestamp = timestamp;
        _status = status;
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Preview
    {
        get => _preview;
        set => SetProperty(ref _preview, value);
    }

    public string Timestamp
    {
        get => _timestamp;
        set => SetProperty(ref _timestamp, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
