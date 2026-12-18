using System.ComponentModel;
using System.Windows;
using Aeron.Desktop.Tray;
using Aeron.Desktop.ViewModels;

namespace Aeron.Desktop;

public partial class MainWindow : Window, IShellWindowController
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow(MainWindowViewModel viewModel)
        : this(viewModel, shell: null)
    {
    }

    /// <summary>
    /// Creates the main window for the AERON shell.
    /// </summary>
    /// <param name="viewModel">The foundation view model that owns the lifecycle, tray, and exit behaviour.</param>
    /// <param name="shell">
    /// The Mission 07 shell view model. When null the window keeps the legacy foundation
    /// data context, which is the path the foundation regression tests use.
    /// </param>
    public MainWindow(MainWindowViewModel viewModel, ShellViewModel? shell)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;

        InitializeComponent();

        DataContext = shell ?? (object)viewModel;
        Icon = BrandIconFactory.CreateWindowIcon();

        _viewModel.HideToTrayRequested += OnHideToTrayRequested;
        _viewModel.RestoreWindowRequested += OnRestoreWindowRequested;
        Closed += OnWindowClosed;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        // D-M1-03: Closing (X) minimizes AERON to the system tray when Close-to-Tray is
        // enabled and no explicit exit has started. The process keeps running; the window
        // is hidden, not closed. HandleWindowClosing also returns KeepRunning while an
        // explicit exit is in flight or blocked, so the only visible surface of a shutdown
        // that may still fail is never removed.
        var action = _viewModel.HandleWindowClosing();
        if (action is WindowCloseAction.MinimizeToTray or WindowCloseAction.KeepRunning)
        {
            e.Cancel = true;
            return;
        }

        // Close-to-Tray disabled: cancel the immediate close so lifecycle, SQLite,
        // logger, and system tray shut down deterministically before exiting.
        if (!_viewModel.IsExitCompleted)
        {
            e.Cancel = true;
            _ = _viewModel.RequestExitAsync("Main window closed with CloseToTray disabled");
            return;
        }

        // Shutdown completed (lifecycle Stopped, tray removed): allow the window to close.
        base.OnClosing(e);
    }

    public void RestoreToForeground()
    {
        ShowInTaskbar = true;

        if (!IsVisible)
        {
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        if (!Activate())
        {
            Topmost = true;
            Topmost = false;
            _ = Activate();
        }

        _ = Focus();
    }

    public void HideToSystemTray()
    {
        ShowInTaskbar = false;
        Hide();
    }

    /// <inheritdoc />
    public bool IsMaximized => WindowState == WindowState.Maximized;

    /// <summary>
    /// Attaches the Mission 07 shell as the window's data context. The composition root
    /// calls this after the window exists, because the shell needs the window to provide
    /// the native window controls.
    /// </summary>
    public void AttachShell(ShellViewModel shell)
    {
        ArgumentNullException.ThrowIfNull(shell);
        DataContext = shell;
    }

    /// <inheritdoc />
    public void MinimizeToTray() => HideToSystemTray();

    /// <inheritdoc />
    public void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    /// <inheritdoc />
    public void RequestClose() => Close();

    private void OnHideToTrayRequested(object? sender, EventArgs e) => HideToSystemTray();

    private void OnRestoreWindowRequested(object? sender, EventArgs e) => RestoreToForeground();

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _viewModel.HideToTrayRequested -= OnHideToTrayRequested;
        _viewModel.RestoreWindowRequested -= OnRestoreWindowRequested;
        Closed -= OnWindowClosed;
    }
}
