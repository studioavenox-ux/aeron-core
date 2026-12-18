// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// Entry point for the evidence renderer.
//
// A project that is also an xUnit test assembly normally compiles a static Main that xUnit's VSTest
// adapter ignores when it hosts the tests. The workflow uses it after the suite:
//     dotnet run --project Prototype.Tests.csproj -- --report <trxDir> <outDir> <nativeDllPath>
// Without arguments it returns 0 without touching the SQLite provider, so it can never interfere
// with a test run in the same process.

namespace Aeron.Prototypes.D210.Tests;

public static class PrototypeEntryPoint
{
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            return 0;
        }

        if (args.Length == 4 && string.Equals(args[0], "--report", StringComparison.Ordinal))
        {
            var (total, passed, failed) = PrototypeReport.Write(args[1], args[2], args[3]);
            Console.WriteLine($"S0.3 evidence: total={total} passed={passed} failed={failed}");
            return failed == 0 ? 0 : 2;
        }

        Console.Error.WriteLine(
            "Usage: --report <trxDirectory> <outputDirectory> <nativeDllPath>");
        return 64;
    }
}
