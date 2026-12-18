namespace Aeron.Desktop.ViewModels;

/// <summary>
/// The window operations the shell needs. Implemented by the main window so the
/// shell can offer real native window controls without referencing WPF window types.
/// </summary>
public interface IShellWindowController
{
    /// <summary>True while the window is maximised.</summary>
    bool IsMaximized { get; }

    /// <summary>Hides the window to the Windows notification area.</summary>
    void MinimizeToTray();

    /// <summary>Toggles between maximised and restored state.</summary>
    void ToggleMaximize();

    /// <summary>
    /// Requests a window close. The window applies the approved close-to-tray policy:
    /// it hides to the tray when that preference is enabled, and performs a clean
    /// shutdown when it is not.
    /// </summary>
    void RequestClose();
}
