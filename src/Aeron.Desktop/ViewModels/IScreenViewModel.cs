namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Contract every AERON screen view model implements. The shell navigates by
/// <see cref="Key"/> and refreshes by <see cref="RefreshAsync"/> so screens stay
/// independent of one another.
/// </summary>
public interface IScreenViewModel
{
    /// <summary>The navigation identity of this screen.</summary>
    AeronScreenKey Key { get; }

    /// <summary>Screen title shown in the page header.</summary>
    string Title { get; }

    /// <summary>One-line description shown under the screen title.</summary>
    string Subtitle { get; }

    /// <summary>
    /// Re-reads live state. Implementations must never fabricate data and must
    /// surface an explicit empty or unavailable state when a source is unavailable.
    /// </summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
