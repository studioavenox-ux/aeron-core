using System.Runtime.InteropServices;
using Aeron.Contracts;
using Aeron.Infrastructure;
using Aeron.Infrastructure.Memory;
using Aeron.Security;

namespace Aeron.Core;

/// <summary>
/// Captures truthful, empirically verified runtime health data for all Milestone 1 foundation subsystems.
/// </summary>
public sealed class FoundationHealthService : IFoundationHealthService
{
    private readonly IAppPaths _paths;
    private readonly IAppLifecycle _lifecycle;
    private readonly IDatabaseHealthProbe _databaseHealthProbe;
    private readonly IOsBaselineEvaluator _osBaselineEvaluator;
    private readonly IAeronLogger _logger;
    private readonly IClock _clock;

    public FoundationHealthService(
        IAppPaths paths,
        IAppLifecycle lifecycle,
        IDatabaseHealthProbe databaseHealthProbe,
        IOsBaselineEvaluator osBaselineEvaluator,
        IAeronLogger logger,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(databaseHealthProbe);
        ArgumentNullException.ThrowIfNull(osBaselineEvaluator);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(clock);

        _paths = paths;
        _lifecycle = lifecycle;
        _databaseHealthProbe = databaseHealthProbe;
        _osBaselineEvaluator = osBaselineEvaluator;
        _logger = logger;
        _clock = clock;
    }

    public async Task<FoundationHealthSnapshot> CaptureSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var config = _lifecycle.CurrentConfig;
        var database = await _databaseHealthProbe.ProbeAsync(cancellationToken).ConfigureAwait(false);
        var osReport = _osBaselineEvaluator.Evaluate(
            config.Platform.MinimumWindowsBuild,
            config.Platform.MinimumWindowsRelease);

        var version = typeof(FoundationHealthService).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

        return new FoundationHealthSnapshot(
            ApplicationVersion: version,
            RuntimeDescription: RuntimeInformation.FrameworkDescription,
            InstanceId: _lifecycle.InstanceId,
            LifecycleState: _lifecycle.CurrentState,
            CapturedAtUtc: _clock.UtcNow,
            StartedAtUtc: _lifecycle.StartedAtUtc,
            AppDataRootPath: _paths.RootDirectory,
            ConfigValid: _lifecycle.IsConfigValid,
            CloseToTrayEnabled: config.Window.CloseToTray,
            SecurityInvariantsLocked: _lifecycle.IsConfigValid &&
                                      ConfigPolicyValidator.AreSecurityInvariantsLocked(config),
            RedactingLoggerActive: _logger.IsActive,
            Database: database,
            OsBaseline: osReport);
    }
}

/// <summary>
/// Modular composition root wiring AERON Milestone 1 foundation services in deterministic
/// startup and teardown order without exposing persistence internals to the WPF shell.
/// </summary>
public sealed class AeronFoundationHost : IAsyncDisposable
{
    private int _disposed;

    private AeronFoundationHost(
        IAppPaths paths,
        IRedactionFilter redactionFilter,
        IAeronLogger logger,
        ISecureConfigStore configStore,
        ICoreEventBus eventBus,
        IAppLifecycle lifecycle,
        IFoundationHealthService healthService,
        ISecurityPolicy securityPolicy,
        SecurityKernelStartupResult securityKernel,
        MemoryService memory)
    {
        Paths = paths;
        RedactionFilter = redactionFilter;
        Logger = logger;
        ConfigStore = configStore;
        EventBus = eventBus;
        Lifecycle = lifecycle;
        HealthService = healthService;
        SecurityPolicy = securityPolicy;
        SecurityKernel = securityKernel;
        Memory = memory;
    }

    public IAppPaths Paths { get; }
    public IRedactionFilter RedactionFilter { get; }
    public IAeronLogger Logger { get; }
    public ISecureConfigStore ConfigStore { get; }
    public ICoreEventBus EventBus { get; }
    public IAppLifecycle Lifecycle { get; }
    public IFoundationHealthService HealthService { get; }
    /// <summary>
    /// Legacy M2 boundary policy from the Phase B foundation. It evaluates requests with
    /// no trusted identity provider and therefore denies. The production authority path
    /// is <see cref="SecurityKernel"/>; this property remains for the foundation health
    /// surface and its existing regression tests.
    /// </summary>
    public ISecurityPolicy SecurityPolicy { get; }

    /// <summary>
    /// The M2 production security kernel: identity authority, durable audit ledger,
    /// approval engine, action dispatcher, preemption state, and vault scaffolding.
    /// Construction is fail-closed; <see cref="SecurityKernelStartupResult.IsOperational"/>
    /// reports whether the kernel verified at startup.
    /// </summary>
    public SecurityKernelStartupResult SecurityKernel { get; }

    /// <summary>
    /// AERON memory service. Disabled by default (fail-closed, see D2-10). It runs as an isolated optional
    /// startup step, is not part of the security kernel's trust path, and never throws into the shell.
    /// </summary>
    public MemoryService Memory { get; }

    /// <summary>
    /// Live memory status projected onto the contracts assembly so the WPF shell can show
    /// the real memory state without referencing the infrastructure assembly. The projection
    /// is computed on demand: it never caches a stale value and never claims persistent
    /// storage that the service does not have.
    /// </summary>
    public MemoryRuntimeStatus MemoryStatus => DescribeMemory(Memory);

    /// <summary>
    /// Projects the live memory service onto <see cref="MemoryRuntimeStatus"/>.
    /// </summary>
    private static MemoryRuntimeStatus DescribeMemory(MemoryService memory)
    {
        var options = memory.Options;
        var state = memory.State;

        var mode = options.Mode.ToString();
        var stateText = state.ToString();

        var detail = state switch
        {
            MemoryServiceState.Disabled =>
                "Memory is disabled by configuration (fail-closed default). No document is ingested, stored, or retrieved.",
            MemoryServiceState.Running when options.Mode == MemoryStorageMode.EphemeralInMemory =>
                "Memory is running in ephemeral in-process mode. Nothing is written to disk and nothing survives a restart.",
            MemoryServiceState.Running =>
                "Memory is running. No durable storage mode is approved, so nothing is persisted.",
            MemoryServiceState.Faulted =>
                "Memory faulted during startup and is unavailable. Every memory operation fails closed.",
            MemoryServiceState.Stopped =>
                "Memory has stopped.",
            _ =>
                "Memory has not started yet."
        };

        return new MemoryRuntimeStatus(
            mode,
            stateText,
            detail,
            // AERON ships no file-backed memory mode: persistent production memory is
            // blocked by the unresolved data-protection decision and must stay disabled.
            IsPersistentStorageEnabled: false);
    }

    public static AeronFoundationHost Create(IAppPaths? customPaths = null, IClock? customClock = null)
    {
        var paths = customPaths ?? AppPaths.CreateDefault();
        var clock = customClock ?? SystemClock.Instance;
        var redactionFilter = new RedactionFilter();
        var logger = new RedactingLogger(paths, redactionFilter, clock);
        var validator = new ConfigPolicyValidator(redactionFilter);
        var configStore = new SecureConfigStore(paths, validator, redactionFilter, logger);
        var connectionFactory = new SqliteConnectionFactory(paths);
        var migrationRunner = new SqliteMigrationRunner(connectionFactory, clock, logger);
        var databaseService = new SqliteDatabaseService(connectionFactory, migrationRunner, redactionFilter);
        var osEvaluator = new OsBaselineEvaluator();
        var eventBus = new CoreEventBus(logger);
        var lifecycle = new AppLifecycleCoordinator(
            paths,
            configStore,
            databaseService,
            databaseService,
            databaseService,
            eventBus,
            logger,
            clock);
        var healthService = new FoundationHealthService(
            paths,
            lifecycle,
            databaseService,
            osEvaluator,
            logger,
            clock);

        // Memory: constructed here, started as an isolated optional step after Running, and disposed
        // through a shutdown hook. Disabled by default. Its failures cannot fault the lifecycle or the kernel.
        var memory = new MemoryService(MemoryOptions.Default, logger, clock);
        lifecycle.RegisterOptionalStartupStep(nameof(MemoryService), ct => memory.StartAsync(ct));
        lifecycle.RegisterShutdownHook(ct => memory.DisposeAsync().AsTask());

        // M2 security kernel: wired before the lifecycle starts so no operation can run
        // against an unverified audit chain. A broken chain yields an unhealthy kernel that
        // denies everything rather than a fallback path.
        var securityKernel = SecurityComposition.CreateKernel(paths, clock, redactionFilter);

        logger.LogInfo(
            nameof(AeronFoundationHost),
            securityKernel.IsOperational
                ? "M2 security kernel verified and operational."
                : "M2 security kernel is not operational; security-dependent operations are denied.",
            new Dictionary<string, string?>
            {
                ["kernelOperational"] = securityKernel.IsOperational ? "true" : "false",
                ["assetVerified"] = securityKernel.Kernel is not null ? "constructed" : "unavailable"
            });

        return new AeronFoundationHost(
            paths,
            redactionFilter,
            logger,
            configStore,
            eventBus,
            lifecycle,
            healthService,
            // Legacy boundary policy: no trusted identity provider is registered here, so
            // it denies. Production authority flows through SecurityKernel instead.
            new PolicyDecisionEngine(identityProvider: null, grants: null),
            securityKernel,
            memory);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        await Lifecycle.DisposeAsync().ConfigureAwait(false);
        SecurityKernel.Kernel?.Dispose();
        Logger.Flush();
        Logger.Dispose();
    }
}
