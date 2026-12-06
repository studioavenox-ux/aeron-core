// AERON-authored tests for memory composition and lifecycle integration.
// Synthetic data only. Storage is in memory; no memory data is written to the app data root.

using Aeron.Contracts;
using Aeron.Infrastructure;
using Aeron.Infrastructure.Memory;
using Xunit;

namespace Aeron.Core.Tests;

public sealed class MemoryLifecycleTests
{
    private static string NewRoot() =>
        Path.Combine(Path.GetTempPath(), $"aeron-memory-lifecycle-{Guid.NewGuid():N}");

    [Fact]
    public async Task Composition_ExposesMemory_DisabledByDefault_AndStartsWithLifecycle()
    {
        await using var host = AeronFoundationHost.Create(AppPaths.FromRoot(NewRoot()));

        Assert.Equal(MemoryServiceState.NotStarted, host.Memory.State);

        await host.Lifecycle.StartAsync();

        Assert.Equal(AppLifecycleState.Running, host.Lifecycle.CurrentState);
        Assert.Equal(MemoryServiceState.Disabled, host.Memory.State);

        var ingest = await host.Memory.IngestTextDocumentAsync(
            new byte[] { 0x41 }, "doc-a", "a.txt");
        Assert.Equal("MEMORY_UNAVAILABLE", ingest.ErrorCode);
    }

    [Fact]
    public async Task Shutdown_DisposesMemoryThroughLifecycleHook()
    {
        await using var host = AeronFoundationHost.Create(AppPaths.FromRoot(NewRoot()));
        await host.Lifecycle.StartAsync();

        await host.Lifecycle.StopAsync("test shutdown");

        Assert.Equal(AppLifecycleState.Stopped, host.Lifecycle.CurrentState);
        Assert.Equal(MemoryServiceState.Stopped, host.Memory.State);
    }

    [Fact]
    public async Task FailingOptionalStep_DoesNotFaultLifecycle_OrSecurityKernel()
    {
        await using var host = AeronFoundationHost.Create(AppPaths.FromRoot(NewRoot()));
        var kernelOperationalBefore = host.SecurityKernel.IsOperational;

        var lifecycle = Assert.IsType<AppLifecycleCoordinator>(host.Lifecycle);
        var exceptionStepRan = false;
        var failureStepRan = false;
        lifecycle.RegisterOptionalStartupStep("throws", _ =>
        {
            exceptionStepRan = true;
            throw new InvalidOperationException("synthetic memory fault");
        });
        lifecycle.RegisterOptionalStartupStep("fails", _ =>
        {
            failureStepRan = true;
            return Task.FromResult(Result.Failure("SYNTHETIC_FAILURE", "synthetic failure"));
        });

        await host.Lifecycle.StartAsync();

        Assert.True(exceptionStepRan);
        Assert.True(failureStepRan);
        Assert.Equal(AppLifecycleState.Running, host.Lifecycle.CurrentState);
        Assert.Equal(kernelOperationalBefore, host.SecurityKernel.IsOperational);
    }

    [Fact]
    public async Task OptionalStep_CannotBeRegisteredAfterStartup()
    {
        await using var host = AeronFoundationHost.Create(AppPaths.FromRoot(NewRoot()));
        await host.Lifecycle.StartAsync();

        var lifecycle = Assert.IsType<AppLifecycleCoordinator>(host.Lifecycle);

        Assert.Throws<InvalidOperationException>(() =>
            lifecycle.RegisterOptionalStartupStep("late", _ => Task.FromResult(Result.Success())));
    }

    [Fact]
    public async Task CancelledStartup_IsNotSwallowedByOptionalStep()
    {
        await using var host = AeronFoundationHost.Create(AppPaths.FromRoot(NewRoot()));
        var lifecycle = Assert.IsType<AppLifecycleCoordinator>(host.Lifecycle);
        using var cts = new CancellationTokenSource();
        lifecycle.RegisterOptionalStartupStep("cancels", async ct =>
        {
            await cts.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return Result.Success();
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => host.Lifecycle.StartAsync(cts.Token));
    }
}
