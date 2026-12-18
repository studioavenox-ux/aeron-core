using Aeron.Contracts;

namespace Aeron.Infrastructure.Tests;

/// <summary>Silent logger for memory tests. Synthetic data only; nothing is written.</summary>
internal sealed class NullAeronLogger : IAeronLogger
{
    public bool IsActive => false;

    public void Configure(AeronLogLevel minimumLevel, long maxFileBytes, int maxRetainedFiles)
    {
    }

    public void Log(
        AeronLogLevel level,
        string category,
        string message,
        IReadOnlyDictionary<string, string?>? properties = null,
        Exception? exception = null)
    {
    }

    public void Flush()
    {
    }

    public void Dispose()
    {
    }
}
