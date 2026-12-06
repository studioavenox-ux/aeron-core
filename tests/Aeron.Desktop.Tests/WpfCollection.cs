using Xunit;

namespace Aeron.Desktop.Tests;

/// <summary>
/// The xUnit collection that owns the shared WPF thread.
/// <para>
/// WPF allows a single <see cref="System.Windows.Application"/> per AppDomain and
/// every WPF object is thread affine, so the tests that touch the WPF thread run
/// one after another instead of racing each other for it.
/// </para>
/// </summary>
[CollectionDefinition(Name)]
public sealed class WpfCollection
{
    /// <summary>The collection name used by the WPF-facing test classes.</summary>
    public const string Name = "aeron-wpf";
}
