// AERON-authored architecture guard: memory must stay out of the security trust path.

using Xunit;

namespace Aeron.Architecture.Tests;

public sealed class MemoryIsolationArchitectureTests
{
    private static readonly string RepoRoot = LocateRepositoryRoot();

    private static readonly string[] TrustPathDirectories =
    [
        "src/Aeron.Security",
        "src/Aeron.Contracts",
    ];

    private static readonly string[] ForbiddenMemoryTokens =
    [
        "Aeron.Infrastructure.Memory",
        "IMemoryStore",
        "SqliteMemoryStore",
        "MemoryService",
    ];

    [Fact]
    public void SecurityKernelAndContracts_DoNotReferenceMemory()
    {
        var violations = new List<string>();

        foreach (var relative in TrustPathDirectories)
        {
            var directory = Path.Combine(RepoRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            foreach (var file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
                         .Where(static f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                                            && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)))
            {
                var text = File.ReadAllText(file);
                foreach (var token in ForbiddenMemoryTokens)
                {
                    if (text.Contains(token, StringComparison.Ordinal))
                    {
                        violations.Add($"{Path.GetRelativePath(RepoRoot, file)} references '{token}'");
                    }
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void SecurityKernelProject_DoesNotReferenceInfrastructure()
    {
        var csproj = File.ReadAllText(Path.Combine(RepoRoot, "src", "Aeron.Security", "Aeron.Security.csproj"));

        Assert.DoesNotContain("Aeron.Infrastructure", csproj, StringComparison.Ordinal);
    }

    private static string LocateRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "global.json")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Repository root (global.json) not found.");
    }
}
