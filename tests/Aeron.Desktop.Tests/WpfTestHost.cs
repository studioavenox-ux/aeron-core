using System.Collections.Concurrent;
using System.Windows;

namespace Aeron.Desktop.Tests;

/// <summary>
/// A single, dedicated STA thread that owns the WPF <see cref="Application"/> used by
/// the desktop tests.
/// <para>
/// WPF allows only one <see cref="Application"/> per AppDomain and every WPF object
/// is thread affine, so the whole desktop test suite funnels its WPF work through
/// this host. Tests that need a window, a view, or a rendered screenshot therefore
/// share one dispatcher and one resource dictionary.
/// </para>
/// </summary>
internal static class WpfTestHost
{
    /// <summary>
    /// The longest a single UI-thread action may take before the host reports a
    /// timeout. A wedged dispatcher must fail the test, not stall the pipeline.
    /// </summary>
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(60);

    private static readonly object Gate = new();
    private static BlockingCollection<Action>? _queue;
    private static Thread? _thread;
    private static Application? _application;
    private static volatile bool _faulted;

    /// <summary>
    /// The pack URI of the single AERON design-system dictionary that the whole shell
    /// loads. The application dictionary is the only entry point, exactly as it is in
    /// production.
    /// <para>
    /// The URI is built lazily rather than in a field initializer. WPF registers the
    /// <c>pack</c> URI scheme when the application type is first used, so the URI is
    /// only parseable once an <see cref="Application"/> exists in the process.
    /// </para>
    /// </summary>
    public static Uri ThemeUri => LazyThemeUri.Value;

    private static readonly Lazy<Uri> LazyThemeUri = new(
        static () => new Uri(
            "pack://application:,,,/Aeron.Desktop;component/Themes/FoundationDark.xaml",
            UriKind.Absolute),
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Creates the shared WPF application with the AERON design system loaded, or
    /// returns the existing one. Must be called from a non-STA thread.
    /// </summary>
    public static Application EnsureApplication()
    {
        EnsureUsable();
        EnsureThread();

        // The host must be re-entrant: a test that already runs on the UI thread may
        // ask for the application again. Queueing that request would deadlock the
        // thread that has to service it.
        if (IsOnHostThread)
        {
            return EnsureApplicationCore();
        }

        var completion = new TaskCompletionSource<Application>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Queue(() =>
        {
            try
            {
                completion.TrySetResult(EnsureApplicationCore());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });

        return completion.Task.GetAwaiter().GetResult();
    }

    /// <summary>
    /// Creates the shared application and loads the AERON design system into it.
    /// Must run on the UI thread.
    /// </summary>
    private static Application EnsureApplicationCore()
    {
        if (_application is null)
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

            // The theme URI is resolved after the application exists so the pack
            // scheme is already registered.
            application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = ThemeUri });

            _application = application;
        }

        return _application;
    }

    /// <summary>Runs an action on the shared STA thread and waits for it to finish.</summary>
    public static void Run(Action action, TimeSpan? timeout = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        EnsureUsable();
        EnsureThread();

        // Re-entrant call: the caller already owns the UI thread.
        if (IsOnHostThread)
        {
            action();
            return;
        }

        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Queue(() =>
        {
            try
            {
                action();
                completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });

        // A bounded wait turns a wedged UI thread into a test failure instead of a
        // stalled CI run. Once the thread has failed it is never used again, so a
        // single wedge cannot multiply into a long stall.
        var effective = timeout ?? DefaultTimeout;

        if (!completion.Task.Wait(effective))
        {
            _faulted = true;
            throw new TimeoutException(
                $"The shared WPF thread did not complete the action within {effective.TotalSeconds:0}s.");
        }

        completion.Task.GetAwaiter().GetResult();
    }

    /// <summary>Runs a function on the shared STA thread and returns its result.</summary>
    public static T Run<T>(Func<T> function)
    {
        EnsureUsable();
        EnsureThread();

        // Re-entrant call: the caller already owns the UI thread.
        if (IsOnHostThread)
        {
            return function();
        }

        var completion = new TaskCompletionSource<T>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Queue(() =>
        {
            try
            {
                completion.TrySetResult(function());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });

        return completion.Task.GetAwaiter().GetResult();
    }

    private static void EnsureUsable()
    {
        if (_faulted)
        {
            throw new InvalidOperationException(
                "The shared WPF thread previously failed and can no longer be used. "
                + "The remaining UI tests are skipped so the pipeline fails fast.");
        }
    }

    /// <summary>True when the caller already runs on the shared UI thread.</summary>
    private static bool IsOnHostThread => Thread.CurrentThread == _thread;

    private static void Queue(Action action)
    {
        var queue = _queue;
        if (queue is null)
        {
            throw new InvalidOperationException("The WPF test thread has not been started.");
        }

        queue.Add(action);
    }

    private static void EnsureThread()
    {
        if (_thread is not null)
        {
            return;
        }

        lock (Gate)
        {
            if (_thread is not null)
            {
                return;
            }

            var queue = new BlockingCollection<Action>();
            _queue = queue;

            var thread = new Thread(() =>
            {
                foreach (var action in queue.GetConsumingEnumerable())
                {
                    try
                    {
                        action();
                    }
                    catch (Exception)
                    {
                        // The failure is reported to the caller through its own task.
                    }
                }
            })
            {
                IsBackground = true,
                Name = "aeron-wpf-test-host"
            };

            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            _thread = thread;
        }
    }
}
