using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Aeron.Desktop.Controls;
using Aeron.Desktop.ViewModels;

namespace Aeron.Desktop.Views;

/// <summary>
/// The AERON shell: navigation rail, command bar, contextual intelligence panel, and
/// the screen host. Presentation only; every value comes from
/// <see cref="ShellViewModel"/>.
/// </summary>
public partial class ShellView : UserControl
{
    /// <summary>The rail width declared by the design system.</summary>
    private readonly double _fullRailWidth;

    public ShellView()
    {
        InitializeComponent();

        // The window uses custom chrome, so the system caption height is zero and the
        // shell owns the drag gesture. Only the command bar drags the window: the
        // buttons and the navigation rail must keep their own behaviour.
        CommandBar.PreviewMouseLeftButtonDown += OnCommandBarPreviewMouseLeftButtonDown;

        // The rail width comes from the design system. It is captured once so the
        // responsive layout can fall back to it after a narrow window grows again.
        _fullRailWidth = NavRail.Width;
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

    /// <summary>
    /// Applies the shell's responsive layout for a given shell width.
    /// <para>
    /// The shell never shrinks the text to fit. When the window is too narrow for the
    /// contextual intelligence panel or the live status pills, those elements are
    /// folded away and the screen host keeps the space. Every fact they carry is
    /// also carried by the screens themselves, so nothing is lost.
    /// </para>
    /// </summary>
    public void ApplyResponsiveLayout(double shellWidth)
    {
        ContextPanel.Visibility = AeronResponsive.ShowsContextPanel(shellWidth)
            ? Visibility.Visible
            : Visibility.Collapsed;

        StatusPills.Visibility = AeronResponsive.ShowsStatusPills(shellWidth)
            ? Visibility.Visible
            : Visibility.Collapsed;

        NavRail.Width = AeronResponsive.RailWidthFor(shellWidth, _fullRailWidth);
    }

    private void OnShellSizeChanged(object sender, SizeChangedEventArgs e) =>
        ApplyResponsiveLayout(e.NewSize.Width);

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
