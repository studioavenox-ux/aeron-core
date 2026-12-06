using Aeron.Contracts;
using Aeron.Core;
using Aeron.Desktop.Tray;
using Aeron.Desktop.ViewModels;
using Aeron.Infrastructure;
using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// Regression tests for Mission 09 Priority A: the explicit Exit action must always mean a complete,
/// observable shutdown, and a failed shutdown must never be reported as a successful exit.
/// </summary>
public sealed class ExitShutdownTests
{
    private sealed class CountingTray : ISystemTrayService
    {
        public bool IsIconRegistered { get; private set; } = true;
        public int DisposeCallCount { get; private set; }

        public event EventHandler? OpenRequested;
        public event EventHandler? MinimizeToTrayRequested;
        public event EventHandler? ExitRequested;

        public bool Initialize(string tooltipText) => true;

        public void UpdateTooltip(string tooltipText)
        {
        }

        public void Dispose()
        {
            DisposeCallCount++;
            IsIconRegistered = false;
        }
    }

    /// <summary>Lifecycle double whose stop behaviour is controlled per test.</summary>
    private sealed class ScriptedLifecycle : IAppLifecycle
    {
        private readonly Func<Task> _stopBehaviour;
        private int _stopCalls;

        public ScriptedLifecycle(Func<Task> stopBehaviour, AppLifecycleState state)
        {
            _stopBehaviour = stopBehaviour;
            CurrentState = state;
        }

        public int StopCallCount => Volatile.Read(ref _stopCalls);

        public string InstanceId => "exit-test-instance";

        public AppLifecycleState CurrentState { get; private set; }

        public DateTimeOffset? StartedAtUtc => DateTimeOffset.UnixEpoch;

        public CancellationToken ShutdownToken => CancellationToken.None;

        public AeronAppConfig CurrentConfig => AeronAppConfig.CreateDefault();

        public bool IsConfigValid => true;

        public IDisposable RegisterShutdownHook(Func<CancellationToken, Task> shutdownHook) => new NoopDisposable();

        public Task StartAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public async Task StopAsync(string reason = "Normal shutdown")
        {
            Interlocked.Increment(ref _stopCalls);
            await _stopBehaviour().ConfigureAwait(false);
            CurrentState = AppLifecycleState.Stopped;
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

    private sealed class NoopHealth : IFoundationHealthService
    {
        public Task<FoundationHealthSnapshot> CaptureSnapshotAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new FoundationHealthSnapshot(
                "0.1.0",
                ".NET 10",
                "exit-test-instance",
                AppLifecycleState.Running,
                DateTimeOffset.UnixEpoch,
                DateTimeOffset.UnixEpoch,
                Path.GetTempPath(),
                true,
                true,
                true,
                true,
                new DatabaseHealthResult(true, "wal", true, true, 1, 1, "ok"),
                new OsBaselineReport(true, true, 26200, 26200, "Windows 11 25H2", true, "ok")));
    }

    private static async Task<AeronFoundationHost> CreateHostAsync(string tempRoot)
    {
        var host = AeronFoundationHost.Create(AppPaths.FromRoot(tempRoot));
        await host.Lifecycle.StartAsync();
        return host;
    }

    private static string NewTempRoot() =>
        Path.Combine(Path.GetTempPath(), $"aeron-exit-tests-{Guid.NewGuid():N}");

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
            // Best-effort temp cleanup.
        }
    }

    [Fact]
    public async Task Exit_Succeeds_RemovesTray_StopsLifecycle_AndRequestsProcessShutdown()
    {
        var tempRoot = NewTempRoot();
        try
        {
            await using var host = await CreateHostAsync(tempRoot);
            var lifecycle = new ScriptedLifecycle(() => Task.CompletedTask, AppLifecycleState.Running);
            var tray = new CountingTray();
            var hideCount = 0;
            var shutdownCount = 0;

            using var vm = new MainWindowViewModel(lifecycle, new NoopHealth(), host.EventBus, tray, host.Logger);
            vm.HideToTrayRequested += (_, _) => hideCount++;
            vm.ShutdownApplicationRequested += (_, _) => shutdownCount++;

            var exited = await vm.RequestExitAsync("test exit");

            Assert.True(exited);
            Assert.True(vm.IsExplicitExitInProgress);
            Assert.Equal(0, hideCount);
            Assert.Equal(1, tray.DisposeCallCount);
            Assert.False(tray.IsIconRegistered);
            Assert.Equal(AppLifecycleState.Stopped, lifecycle.CurrentState);
            Assert.Equal(1, shutdownCount);
            Assert.Equal(string.Empty, vm.ExitErrorText);
        }
        finally
        {
            TryDeleteDirectory(tempRoot);
        }
    }

    [Fact]
    public async Task Exit_DuplicateRequests_RunTeardownExactlyOnce()
    {
        var tempRoot = NewTempRoot();
        try
        {
            await using var host = await CreateHostAsync(tempRoot);
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var lifecycle = new ScriptedLifecycle(() => gate.Task, AppLifecycleState.Running);
            var tray = new CountingTray();
            var shutdownCount = 0;

            using var vm = new MainWindowViewModel(lifecycle, new NoopHealth(), host.EventBus, tray, host.Logger);
            vm.ShutdownApplicationRequested += (_, _) => Interlocked.Increment(ref shutdownCount);

            var first = vm.RequestExitAsync("first");
            var second = await vm.RequestExitAsync("second");
            var third = await vm.RequestExitAsync("third");

            Assert.False(second);
            Assert.False(third);

            gate.SetResult();
            Assert.True(await first);

            Assert.Equal(1, lifecycle.StopCallCount);
            Assert.Equal(1, tray.DisposeCallCount);
            Assert.Equal(1, shutdownCount);
        }
        finally
        {
            TryDeleteDirectory(tempRoot);
        }
    }

    [Fact]
    public async Task Exit_WhenLifecycleStopFails_DoesNotFalselyExit_KeepsTrayAndWindowRecoverable()
    {
        var tempRoot = NewTempRoot();
        try
        {
            await using var host = await CreateHostAsync(tempRoot);
            var lifecycle = new ScriptedLifecycle(
                () => throw new InvalidOperationException("simulated teardown fault"),
                AppLifecycleState.Running);
            var tray = new CountingTray();
            var restoreCount = 0;
            var shutdownCount = 0;

            using var vm = new MainWindowViewModel(lifecycle, new NoopHealth(), host.EventBus, tray, host.Logger);
            vm.RestoreWindowRequested += (_, _) => restoreCount++;
            vm.ShutdownApplicationRequested += (_, _) => shutdownCount++;

            var exited = await vm.RequestExitAsync("failing exit");

            Assert.False(exited);
            Assert.Equal(0, shutdownCount);
            Assert.Equal(0, tray.DisposeCallCount);
            Assert.True(tray.IsIconRegistered);
            Assert.False(vm.IsExplicitExitInProgress);
            Assert.True(vm.IsWindowVisible);
            Assert.False(vm.IsHiddenToTray);
            Assert.Equal(1, restoreCount);
            Assert.False(string.IsNullOrWhiteSpace(vm.ExitErrorText));
            Assert.Contains("did not exit", vm.ExitErrorText, StringComparison.Ordinal);
            Assert.DoesNotContain("simulated teardown fault", vm.ExitErrorText, StringComparison.Ordinal);
        }
        finally
        {
            TryDeleteDirectory(tempRoot);
        }
    }

    [Fact]
    public async Task Exit_AfterFailure_CanBeRetried()
    {
        var tempRoot = NewTempRoot();
        try
        {
            await using var host = await CreateHostAsync(tempRoot);
            var attempts = 0;
            var lifecycle = new ScriptedLifecycle(
                () => ++attempts == 1
                    ? throw new InvalidOperationException("transient fault")
                    : Task.CompletedTask,
                AppLifecycleState.Running);
            var tray = new CountingTray();

            using var vm = new MainWindowViewModel(lifecycle, new NoopHealth(), host.EventBus, tray, host.Logger);

            Assert.False(await vm.RequestExitAsync("first attempt"));
            Assert.True(await vm.RequestExitAsync("retry"));
            Assert.Equal(1, tray.DisposeCallCount);
            Assert.Equal(AppLifecycleState.Stopped, lifecycle.CurrentState);
        }
        finally
        {
            TryDeleteDirectory(tempRoot);
        }
    }
}
