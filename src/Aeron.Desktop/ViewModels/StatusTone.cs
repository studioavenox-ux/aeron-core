namespace Aeron.Desktop.ViewModels;

/// <summary>
/// Semantic tone of a status indicator. The view layer maps the tone onto the
/// design-system palette; the view models never carry colours.
/// </summary>
public enum StatusTone
{
    /// <summary>Neutral information.</summary>
    Neutral = 0,

    /// <summary>Brand accent, used for the active or primary state.</summary>
    Primary = 1,

    /// <summary>Verified healthy state.</summary>
    Success = 2,

    /// <summary>Degraded or attention state.</summary>
    Warning = 3,

    /// <summary>Failed, denied, or unavailable state.</summary>
    Error = 4,
}
