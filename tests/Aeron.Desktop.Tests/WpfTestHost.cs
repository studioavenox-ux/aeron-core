using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Threading;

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
    private static readonly object Gate = new();
    private static BlockingCollection<Action>? _queue;
    private static Thread? _thread;
    private static Application? _application;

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
        EnsureThread();

        var completion = new TaskCompletionSource<Application>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Queue(() =>
        {
            try
            {
                if (_application is null)
                {
                    var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

                    // The theme URI is resolved after the application exists so the
                    // pack scheme is already registered.
                    application.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = ThemeUri });

                    _application = application;
                }

                completion.TrySetResult(_application);
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });

        return completion.Task.GetAwaiter().GetResult();
    }

    /// <summary>Runs an action on the shared STA thread and waits for it to finish.</summary>
    public static void Run(Action action)
    {
        EnsureThread();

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

        completion.Task.GetAwaiter().GetResult();
    }

    /// <summary>Runs a function on the shared STA thread and returns its result.</summary>
    public static T Run<T>(Func<T> function)
    {
        EnsureThread();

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

    /// <summary>
    /// Runs an asynchronous function on the shared STA thread and waits for it.
    /// <para>
    /// The dispatcher is pumped while the function is in flight so WPF continuations
    /// that were posted to the UI thread are actually executed. Without the pump the
    /// await inside the function would never resume and the test would hang.
    /// </para>
    /// </summary>
    public static void RunAsync(Func<Task> function)
    {
        ArgumentNullException.ThrowIfNull(function);
        EnsureThread();

        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        Queue(() =>
        {
            var context = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));

            try
            {
                var task = function();

                Pump(task);

                if (task.IsFaulted)
                {
                    completion.TrySetException(task.Exception!.GetBaseException());
                    return;
                }

                if (task.IsCanceled)
                {
                    completion.TrySetCanceled();
                    return;
                }

                completion.TrySetResult();
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(context);
            }
        });

        completion.Task.GetAwaiter().GetResult();
    }

    /// <summary>
    /// Pumps the dispatcher until the task completes. Each frame runs for a short
    /// interval so a queued continuation is processed without spinning the CPU.
    /// </summary>
    private static void Pump(Task task)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;

        while (!task.IsCompleted)
        {
            var frame = new DispatcherFrame();

            var timer = new DispatcherTimer(
                TimeSpan.FromMilliseconds(10),
                DispatcherPriority.Background,
                (_, _) => frame.Continue = false,
                dispatcher);

            timer.Start();

            try
            {
                Dispatcher.PushFrame(frame);
            }
            finally
            {
                timer.Stop();
            }
        }
    }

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
