using Aeron.Desktop.Tray;

namespace Aeron.Desktop.Tests;

/// <summary>
/// A tray double for the Mission 07 shell tests. It records the calls the shell makes
/// so the notification-area behaviour can be asserted without touching the Windows
/// notification area.
/// </summary>
internal sealed class RecordingSystemTrayService : ISystemTrayService
{
    public bool IsIconRegistered { get; private set; }

    public int DisposeCallCount { get; private set; }

    public string LastTooltip { get; private set; } = string.Empty;

    public event EventHandler? OpenRequested;

    public event EventHandler? MinimizeToTrayRequested;

    public event EventHandler? ExitRequested;

    public bool Initialize(string tooltipText)
    {
        IsIconRegistered = true;
        LastTooltip = tooltipText;
        return true;
    }

    public void UpdateTooltip(string tooltipText)
    {
        if (IsIconRegistered)
        {
            LastTooltip = tooltipText;
        }
    }

    public void RaiseOpen() => OpenRequested?.Invoke(this, EventArgs.Empty);

    public void RaiseMinimize() => MinimizeToTrayRequested?.Invoke(this, EventArgs.Empty);

    public void RaiseExit() => ExitRequested?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        DisposeCallCount++;
        IsIconRegistered = false;
    }
}
