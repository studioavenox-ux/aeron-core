using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Aeron.Desktop.ViewModels;

namespace Aeron.Desktop.Views;

/// <summary>
/// The AERON shell: navigation rail, command bar, contextual intelligence panel, and
/// the screen host. Presentation only; every value comes from
/// <see cref="ShellViewModel"/>.
/// </summary>
public partial class ShellView : UserControl
{
    public ShellView()
    {
        InitializeComponent();

        // The window uses custom chrome, so the system caption height is zero and the
        // shell owns the drag gesture. Only the command bar drags the window: the
        // buttons and the navigation rail must keep their own behaviour.
        CommandBar.PreviewMouseLeftButtonDown += OnCommandBarPreviewMouseLeftButtonDown;
    }

    /// <summary>
    /// Binds the shell to its view model. Kept separate from the constructor so the
    /// composition root can attach the shell after the window exists.
    /// </summary>
    public void Attach(ShellViewModel shell)
    {
        ArgumentNullException.ThrowIfNull(shell);
        DataContext = shell;
    }

    private void OnCommandBarPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        // A double click on the command bar toggles the maximised state, matching the
        // native Windows behaviour the custom chrome replaces.
        if (e.ClickCount == 2)
        {
            ToggleMaximise();
            e.Handled = true;
            return;
        }

        var window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        // Dragging a maximised window would leave it stuck at the wrong size, so the
        // gesture restores it first.
        if (window.WindowState == WindowState.Maximized)
        {
            window.WindowState = WindowState.Normal;
        }

        try
        {
            window.DragMove();
        }
        catch (InvalidOperationException)
        {
            // DragMove throws when the mouse button is already released. The window is
            // left in a valid state, so the gesture is simply abandoned.
        }
    }

    private void ToggleMaximise()
    {
        var window = Window.GetWindow(this);
        if (window is null)
        {
            return;
        }

        window.WindowState = window.WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }
}
