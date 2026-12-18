// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// Process-wide configuration for the prototype suite. The native DLL path is supplied by the workflow
// (the library built from the pinned SQLite3MC commit on the runner), never downloaded.

using System.Runtime.CompilerServices;
using Xunit;

namespace Aeron.Prototypes.D210.Tests;

/// <summary>
/// Initialises SQLite3MC exactly once for the whole test process and exposes a per-test workspace.
/// </summary>
/// <remarks>
/// Initialisation is a module initializer rather than a fixture on purpose. xUnit runs test classes in
/// parallel by default, and the native provider is process-global: a lazy fixture would let two classes
/// race on <c>raw.SetProvider</c>. A module initializer runs before any test can start.
/// </remarks>
public static class PrototypeEnvironment
{
    private static readonly object Gate = new();
    private static Exception? _failure;

    [ModuleInitializer]
    internal static void Initialize()
    {
        lock (Gate)
        {
            try
            {
                var dllPath = Environment.GetEnvironmentVariable("AERON_S0_3_NATIVE_DLL");
                if (string.IsNullOrWhiteSpace(dllPath))
                {
                    throw new InvalidOperationException(
                        "AERON_S0_3_NATIVE_DLL is required. The workflow must build SQLite3MC from the pinned " +
                        "commit and pass the resulting absolute path; the prototype never downloads a binary.");
                }

                Sqlite3McNative.Initialize(dllPath);
            }
            catch (Exception ex)
            {
                // Re-thrown from every test so the failure is visible per test rather than as a silent skip.
                _failure = ex;
            }
        }
    }

    public static void RequireInitialised()
    {
        if (_failure is not null)
        {
            throw new InvalidOperationException("SQLite3MC initialisation failed; no test result is meaningful.", _failure);
        }

        _ = Sqlite3McNative.Identity;
    }
}

/// <summary>Base class that refuses to run any test if the native provider never initialised.</summary>
public abstract class PrototypeTestBase
{
    protected PrototypeTestBase() => PrototypeEnvironment.RequireInitialised();
}
