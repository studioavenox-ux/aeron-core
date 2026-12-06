using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Aeron.Contracts;
using Aeron.Core;
using Aeron.Desktop.ViewModels;
using Aeron.Infrastructure;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// Mission 09 Priority A regression tests. The explicit Exit action must be a single, observable
/// shutdown: never minimized to tray, never reported as exited before the lifecycle is Stopped,
/// never double-stopped, and never left as a hidden process after a failed or slow stop.
/// </summary>
public sealed class ExitShutdownTests
{
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(75);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Lifecycle double with a scripted StopAsync. It records call count and the maximum number of
    /// StopAsync operations ever in flight at once, so "no concurrent stop" is asserted directly.
    /// </summary>
    private sealed class ScriptedLifecycle : IAppLifecycle
    {
        private readonly object _gate = new();
        private readonly Func<ScriptedLifecycle, Task> _stopScript;
        private int _stopCalls;
        private int _inFlight;
        private int _maxInFlight;

        public ScriptedLifecycle(AppLifecycleState initialState, Func<ScriptedLifecycle, Task> stopScript)
        {
            _stopScript = stopScript;
            CurrentState = initialState;
        }

        public int StopCallCount
        {
            get
            {
                lock (_gate)
                {
                    return _stopCalls;
                }
            }
        }

        public int MaxConcurrentStopCalls
        {
            get
            {
                lock (_gate)
                {
                    return _maxInFlight;
                }
            }
        }

        public string InstanceId => "exit-test-instance";

        public AppLifecycleState CurrentState { get; private set; }

        public DateTimeOffset? StartedAtUtc => DateTimeOffset.UnixEpoch;

        public CancellationToken ShutdownToken => CancellationToken.None;

        public AeronAppConfig CurrentConfig => AeronAppConfig.CreateDefault();

        public bool IsConfigValid => true;

        public void SetState(AppLifecycleState state) => CurrentState = state;

        public IDisposable RegisterShutdownHook(Func<CancellationToken, Task> shutdownHook) => new NoopDisposable();

        public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public async Task StopAsync(string reason = "Normal shutdown")
        {
            lock (_gate)
            {
                _stopCalls++;
                _inFlight++;
                _maxInFlight = Math.Max(_maxInFlight, _inFlight);
            }

            try
            {
                await _stopScript(this).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    _inFlight--;
                }
            }
        }

        public void TriggerEmergencyStop(string reason)
        {
        }

        public Task<Result> UpdateCloseToTrayAsync(bool closeToTray, CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success());

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private sealed class NoopDisposable : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly string _tempRoot;
        private readonly AeronFoundationHost _host;

        private Fixture(string tempRoot, AeronFoundationHost host, ScriptedLifecycle lifecycle)
        {
            _tempRoot = tempRoot;
            _host = host;
            Lifecycle = lifecycle;
            Tray = new RecordingSystemTrayService();
            Assert.True(Tray.Initialize("AERON"));
        }

        public ScriptedLifecycle Lifecycle { get; }

        public RecordingSystemTrayService Tray { get; }

        public MainWindowViewModel ViewModel { get; private set; } = null!;

        public int ShutdownRaisedCount { get; private set; }

        public int HideToTrayCount { get; private set; }

        public int RestoreCount { get; private set; }

        public static Fixture Create(
            AppLifecycleState initialState,
            Func<ScriptedLifecycle, Task> stopScript,
            TimeSpan? exitStopTimeout = null)
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), $"aeron-exit-tests-{Guid.NewGuid():N}");
            var host = AeronFoundationHost.Create(AppPaths.FromRoot(tempRoot));
            var lifecycle = new ScriptedLifecycle(initialState, stopScript);
            var fixture = new Fixture(tempRoot, host, lifecycle);
            fixture.ViewModel = new MainWindowViewModel(
                lifecycle,
                host.HealthService,
                host.EventBus,
                fixture.Tray,
                host.Logger,
                uiDispatcher: null,
                security: null,
                exitStopTimeout: exitStopTimeout ?? WaitLimit);

            fixture.ViewModel.ShutdownApplicationRequested += (_, _) => fixture.ShutdownRaisedCount++;
            fixture.ViewModel.HideToTrayRequested += (_, _) => fixture.HideToTrayCount++;
            fixture.ViewModel.RestoreWindowRequested += (_, _) => fixture.RestoreCount++;
            return fixture;
        }

        public async ValueTask DisposeAsync()
        {
            ViewModel.Dispose();
            await _host.DisposeAsync().ConfigureAwait(false);
            TryDeleteDirectory(_tempRoot);
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch (IOException)
            {
                // Best-effort temp cleanup; the directory is unique per test.
            }
        }
    }

    private static Task StopNow(ScriptedLifecycle lifecycle)
    {
        lifecycle.SetState(AppLifecycleState.Stopped);
        return Task.CompletedTask;
    }

    private static Task FailWhileRunning() =>
        Task.FromException(new InvalidOperationException("simulated pre-transition fault"));

    private static Task FailWhileStopping(ScriptedLifecycle lifecycle)
    {
        lifecycle.SetState(AppLifecycleState.Stopping);
        return Task.FromException(new InvalidOperationException("simulated mid-shutdown fault"));
    }

    private static Func<ScriptedLifecycle, Task> Gated(Task gate, Func<ScriptedLifecycle, Task> afterGate) =>
        async lifecycle =>
        {
            await gate.ConfigureAwait(false);
            await afterGate(lifecycle).ConfigureAwait(false);
        };

    /// <summary>Waits until a status change matches the predicate, so late, off-request outcomes can be asserted.</summary>
    private static async Task WaitForStatusAsync(MainWindowViewModel vm, Func<string, bool> predicate)
    {
        var matched = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Handler(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.ExitStatusText) && predicate(vm.ExitStatusText))
            {
                matched.TrySetResult();
            }
        }

        vm.PropertyChanged += Handler;
        try
        {
            if (predicate(vm.ExitStatusText))
            {
                return;
            }

            await matched.Task.WaitAsync(WaitLimit).ConfigureAwait(false);
        }
        finally
        {
            vm.PropertyChanged -= Handler;
        }
    }

    [Fact]
    public async Task Exit_Succeeds_RemovesTray_StopsLifecycle_AndRaisesShutdownOnce_WithCloseToTrayEnabled()
    {
        await using var fixture = Fixture.Create(AppLifecycleState.Running, StopNow);
        var vm = fixture.ViewModel;
        Assert.True(vm.CloseToTray);

        var exited = await vm.RequestExitAsync("explicit exit");

        Assert.True(exited);
        Assert.True(vm.IsExitCompleted);
        Assert.True(vm.IsExplicitExitInProgress);
        Assert.Equal(AppLifecycleState.Stopped, fixture.Lifecycle.CurrentState);
        Assert.Equal(1, fixture.Lifecycle.StopCallCount);
        Assert.Equal(1, fixture.Tray.DisposeCallCount);
        Assert.False(fixture.Tray.IsIconRegistered);
        Assert.Equal(1, fixture.ShutdownRaisedCount);
        Assert.Equal(0, fixture.HideToTrayCount);
        Assert.Equal(string.Empty, vm.ExitStatusText);

        // A completed exit authorizes window close, even though CloseToTray is enabled.
        Assert.Equal(WindowCloseAction.AllowShutdown, vm.HandleWindowClosing());
    }

    [Fact]
    public async Task Exit_DuplicateRequests_NeverStartASecondStop_AndTeardownRunsOnce()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = Fixture.Create(AppLifecycleState.Running, Gated(release.Task, StopNow));
        var vm = fixture.ViewModel;

        var first = vm.RequestExitAsync("first");
        var duplicate1 = await vm.RequestExitAsync("duplicate 1");
        var duplicate2 = await vm.RequestExitAsync("duplicate 2");

        Assert.False(duplicate1);
        Assert.False(duplicate2);

        release.SetResult();
        Assert.True(await first);

        Assert.Equal(1, fixture.Lifecycle.StopCallCount);
        Assert.Equal(1, fixture.Lifecycle.MaxConcurrentStopCalls);
        Assert.Equal(1, fixture.Tray.DisposeCallCount);
        Assert.Equal(1, fixture.ShutdownRaisedCount);
    }

    [Fact]
    public async Task Exit_WhenStopThrowsWhileLifecycleRunning_IsRecoverable_KeepsTrayAndWindow()
    {
        await using var fixture = Fixture.Create(AppLifecycleState.Running, _ => FailWhileRunning());
        var vm = fixture.ViewModel;

        var exited = await vm.RequestExitAsync("failing exit");

        Assert.False(exited);
        Assert.False(vm.IsExitCompleted);
        Assert.False(vm.IsExplicitExitInProgress);
        Assert.Equal(0, fixture.Tray.DisposeCallCount);
        Assert.True(fixture.Tray.IsIconRegistered);
        Assert.Equal(0, fixture.ShutdownRaisedCount);
        Assert.Contains("did not exit", vm.ExitStatusText, StringComparison.Ordinal);
        Assert.Contains("press Exit to retry", vm.ExitStatusText, StringComparison.Ordinal);

        // The raw exception text is never shown to the owner.
        Assert.DoesNotContain("simulated pre-transition fault", vm.ExitStatusText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Exit_WhenStopThrowsAndLifecycleIsStopping_RetryIsBlocked_AndWindowStaysOpen()
    {
        await using var fixture = Fixture.Create(AppLifecycleState.Running, FailWhileStopping);
        var vm = fixture.ViewModel;

        Assert.False(await vm.RequestExitAsync("failing exit"));
        Assert.Equal(AppLifecycleState.Stopping, fixture.Lifecycle.CurrentState);
        Assert.True(vm.IsExplicitExitInProgress);
        Assert.Equal(WindowCloseAction.KeepRunning, vm.HandleWindowClosing());

        // Retrying against a lifecycle that is not Running must not issue another stop.
        Assert.False(await vm.RequestExitAsync("retry against stopping lifecycle"));
        Assert.Equal(1, fixture.Lifecycle.StopCallCount);
        Assert.Equal(0, fixture.Tray.DisposeCallCount);
        Assert.Equal(0, fixture.ShutdownRaisedCount);
        Assert.Contains("restart AERON", vm.ExitStatusText, StringComparison.Ordinal);
        Assert.DoesNotContain("simulated mid-shutdown fault", vm.ExitStatusText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Exit_WhenStopTimesOut_ReportsInProgress_AndDoesNotClaimExit()
    {
        var neverReleased = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = Fixture.Create(
            AppLifecycleState.Running,
            Gated(neverReleased.Task, StopNow),
            exitStopTimeout: ShortTimeout);
        var vm = fixture.ViewModel;

        try
        {
            var exited = await vm.RequestExitAsync("slow exit");

            Assert.False(exited);
            Assert.False(vm.IsExitCompleted);
            Assert.True(vm.IsExplicitExitInProgress);
            Assert.Contains("still in progress", vm.ExitStatusText, StringComparison.Ordinal);
            Assert.Equal(0, fixture.Tray.DisposeCallCount);
            Assert.True(fixture.Tray.IsIconRegistered);
            Assert.Equal(0, fixture.ShutdownRaisedCount);

            // While the original stop is still running, a request must join it, not start another.
            Assert.False(await vm.RequestExitAsync("second request during timeout"));
            Assert.Equal(1, fixture.Lifecycle.StopCallCount);
            Assert.Equal(1, fixture.Lifecycle.MaxConcurrentStopCalls);

            // The window cannot be closed or minimized while shutdown is still in progress.
            Assert.Equal(WindowCloseAction.KeepRunning, vm.HandleWindowClosing());
        }
        finally
        {
            // Let the detached operation finish so the test leaves no pending work behind.
            neverReleased.TrySetResult();
        }
    }

    [Fact]
    public async Task Exit_TimedOutStopCompletesLater_CompletesExitExactlyOnce()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = Fixture.Create(
            AppLifecycleState.Running,
            Gated(release.Task, StopNow),
            exitStopTimeout: ShortTimeout);
        var vm = fixture.ViewModel;

        var shutdownSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.ShutdownApplicationRequested += (_, _) => shutdownSignal.TrySetResult();

        Assert.False(await vm.RequestExitAsync("slow exit"));
        Assert.Equal(0, fixture.ShutdownRaisedCount);

        release.SetResult();
        await shutdownSignal.Task.WaitAsync(WaitLimit);

        Assert.True(vm.IsExitCompleted);
        Assert.Equal(AppLifecycleState.Stopped, fixture.Lifecycle.CurrentState);
        Assert.Equal(1, fixture.Tray.DisposeCallCount);
        Assert.Equal(1, fixture.ShutdownRaisedCount);
        Assert.Equal(string.Empty, vm.ExitStatusText);
        Assert.Equal(1, fixture.Lifecycle.StopCallCount);
    }

    [Fact]
    public async Task Exit_TimedOutStopFailsLater_IsReportedTruthfully_AndNotRetriedBlindly()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = Fixture.Create(
            AppLifecycleState.Running,
            Gated(release.Task, FailWhileStopping),
            exitStopTimeout: ShortTimeout);
        var vm = fixture.ViewModel;

        Assert.False(await vm.RequestExitAsync("slow failing exit"));

        var statusUpdated = WaitForStatusAsync(vm, text => text.Contains("restart AERON", StringComparison.Ordinal));
        release.SetResult();
        await statusUpdated;

        Assert.False(vm.IsExitCompleted);
        Assert.True(vm.IsExplicitExitInProgress);
        Assert.Equal(0, fixture.ShutdownRaisedCount);
        Assert.Equal(0, fixture.Tray.DisposeCallCount);

        Assert.False(await vm.RequestExitAsync("retry after late failure"));
        Assert.Equal(1, fixture.Lifecycle.StopCallCount);
    }

    [Fact]
    public async Task Exit_RetryAfterGenuinelyRecoverableFailure_Succeeds()
    {
        var attempts = 0;
        await using var fixture = Fixture.Create(
            AppLifecycleState.Running,
            lifecycle => ++attempts == 1 ? FailWhileRunning() : StopNow(lifecycle));
        var vm = fixture.ViewModel;

        Assert.False(await vm.RequestExitAsync("first attempt"));
        Assert.Equal(AppLifecycleState.Running, fixture.Lifecycle.CurrentState);

        Assert.True(await vm.RequestExitAsync("retry"));

        Assert.Equal(2, fixture.Lifecycle.StopCallCount);
        Assert.Equal(1, fixture.Tray.DisposeCallCount);
        Assert.Equal(1, fixture.ShutdownRaisedCount);
        Assert.Equal(AppLifecycleState.Stopped, fixture.Lifecycle.CurrentState);
    }

    [Fact]
    public async Task TrayExit_UsesSameExitPath_AndTrayMinimizeNeverExits()
    {
        await using var fixture = Fixture.Create(AppLifecycleState.Running, StopNow);
        var vm = fixture.ViewModel;
        Assert.True(fixture.Tray.Initialize("AERON"));

        fixture.Tray.RaiseMinimize();
        Assert.Equal(1, fixture.HideToTrayCount);
        Assert.Equal(0, fixture.ShutdownRaisedCount);
        Assert.Equal(AppLifecycleState.Running, fixture.Lifecycle.CurrentState);

        var shutdownSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        vm.ShutdownApplicationRequested += (_, _) => shutdownSignal.TrySetResult();

        fixture.Tray.RaiseExit();
        await shutdownSignal.Task.WaitAsync(WaitLimit);

        Assert.Equal(AppLifecycleState.Stopped, fixture.Lifecycle.CurrentState);
        Assert.Equal(1, fixture.Tray.DisposeCallCount);
        Assert.Equal(1, fixture.ShutdownRaisedCount);
    }

    [Fact]
    public async Task WindowClose_WhileExitInFlight_KeepsWindowOpen_AndNeverMinimizesOrCloses()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var fixture = Fixture.Create(AppLifecycleState.Running, Gated(release.Task, StopNow));
        var vm = fixture.ViewModel;
        Assert.True(vm.CloseToTray);

        var exit = vm.RequestExitAsync("exit");

        // Closing (X) during the exit must not hide to tray or let the window disappear.
        Assert.Equal(WindowCloseAction.KeepRunning, vm.HandleWindowClosing());
        Assert.Equal(0, fixture.HideToTrayCount);

        release.SetResult();
        Assert.True(await exit);
        Assert.Equal(WindowCloseAction.AllowShutdown, vm.HandleWindowClosing());
    }

    [Fact]
    public async Task Exit_WithCloseToTrayEnabled_DoesNotMinimizeToTray()
    {
        await using var fixture = Fixture.Create(AppLifecycleState.Running, StopNow);
        var vm = fixture.ViewModel;
        Assert.True(vm.CloseToTray);

        Assert.True(await vm.RequestExitAsync("explicit exit with close-to-tray on"));

        Assert.Equal(0, fixture.HideToTrayCount);
        Assert.False(vm.IsHiddenToTray);
        Assert.Equal(1, fixture.ShutdownRaisedCount);
    }
}
