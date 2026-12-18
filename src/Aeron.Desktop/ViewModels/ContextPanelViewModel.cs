using System.Collections.ObjectModel;

namespace Aeron.Desktop.ViewModels;

/// <summary>One labelled fact inside the contextual intelligence panel.</summary>
public sealed class ContextPanelItemViewModel : ObservableObject
{
    private string _label = string.Empty;
    private string _value = string.Empty;
    private bool _isTechnical;

    public ContextPanelItemViewModel(string label, string value, bool isTechnical = false)
    {
        _label = label;
        _value = value;
        _isTechnical = isTechnical;
    }

    public string Label
    {
        get => _label;
        set => SetProperty(ref _label, value);
    }

    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    /// <summary>True when the value is an identifier or metric rendered in the mono face.</summary>
    public bool IsTechnical
    {
        get => _isTechnical;
        set => SetProperty(ref _isTechnical, value);
    }
}

/// <summary>
/// The reusable contextual intelligence panel that docks to the right of every screen.
///
/// The panel never invents content: each screen populates it from the live services
/// (foundation health, security kernel, memory service, configuration). When a screen has
/// no live data to show, it sets <see cref="EmptyMessage"/> instead of leaving stale or
/// fabricated values on screen.
/// </summary>
public sealed class ContextPanelViewModel : ObservableObject
{
    private string _title = "Intelligence";
    private string _summary = string.Empty;
    private string _emptyMessage = string.Empty;
    private StatusTone _tone = StatusTone.Neutral;

    public ContextPanelViewModel()
    {
        Items = [];
    }

    /// <summary>Section title, e.g. "Runtime intelligence".</summary>
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    /// <summary>One-line summary of what the panel is reporting.</summary>
    public string Summary
    {
        get => _summary;
        set => SetProperty(ref _summary, value);
    }

    /// <summary>
    /// Shown instead of the item list when there is nothing real to report. Empty means
    /// "the list is authoritative".
    /// </summary>
    public string EmptyMessage
    {
        get => _emptyMessage;
        set
        {
            if (SetProperty(ref _emptyMessage, value))
            {
                OnPropertyChanged(nameof(HasItems));
            }
        }
    }

    /// <summary>Tone of the panel accent.</summary>
    public StatusTone Tone
    {
        get => _tone;
        set => SetProperty(ref _tone, value);
    }

    public ObservableCollection<ContextPanelItemViewModel> Items { get; }

    /// <summary>True when the panel has at least one live fact to display.</summary>
    public bool HasItems => Items.Count > 0;

    /// <summary>Replaces the panel content with a fresh set of live facts.</summary>
    public void SetItems(string title, string summary, StatusTone tone, IEnumerable<ContextPanelItemViewModel> items)
    {
        Title = title;
        Summary = summary;
        Tone = tone;

        Items.Clear();
        foreach (var item in items)
        {
            Items.Add(item);
        }

        EmptyMessage = Items.Count == 0
            ? "No live data is available for this surface."
            : string.Empty;

        OnPropertyChanged(nameof(HasItems));
    }

    /// <summary>Shows an explicit empty state with a truthful explanation.</summary>
    public void SetEmpty(string title, string summary, string emptyMessage, StatusTone tone = StatusTone.Neutral)
    {
        Title = title;
        Summary = summary;
        Tone = tone;

        Items.Clear();
        EmptyMessage = emptyMessage;

        OnPropertyChanged(nameof(HasItems));
    }
}
