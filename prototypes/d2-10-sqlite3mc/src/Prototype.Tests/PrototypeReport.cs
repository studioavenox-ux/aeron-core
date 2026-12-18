// AERON D2-10 S0.3 prototype. NON-PRODUCTION.
// Lives in the test project because it only reads TRX output and must not pull the native provider in.
// Turns the TRX results of the prototype suite into readable evidence plus a machine summary.

using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace Aeron.Prototypes.D210.Tests;

public sealed record PrototypeCase(string Name, string Outcome, double DurationSeconds, string ErrorMessage);

public static class PrototypeReport
{
    /// <summary>Parses every .trx under <paramref name="resultsDirectory"/> and writes Markdown + CSV.</summary>
    public static (int Total, int Passed, int Failed) Write(string resultsDirectory, string outputDirectory, string dllPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resultsDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        Directory.CreateDirectory(outputDirectory);

        var cases = new List<PrototypeCase>();
        if (Directory.Exists(resultsDirectory))
        {
            foreach (var trx in Directory.GetFiles(resultsDirectory, "*.trx", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                cases.AddRange(ParseTrx(trx));
            }
        }

        var passed = cases.Count(c => c.Outcome.Equals("Passed", StringComparison.OrdinalIgnoreCase));
        // An empty result set is a failure, not a clean run: a missing TRX must never look like success.
        var failed = cases.Count == 0 ? 1 : cases.Count - passed;

        var identity = DescribeIdentity(dllPath);

        WriteMarkdown(Path.Combine(outputDirectory, "summary.md"), cases, passed, failed, identity);
        WriteCsv(Path.Combine(outputDirectory, "results.csv"), cases);

        return (cases.Count, passed, failed);
    }

    private static string DescribeIdentity(string dllPath)
    {
        var builder = new StringBuilder();
        builder.AppendLine("- Native library: `" + dllPath + "`");

        if (File.Exists(dllPath))
        {
            builder.AppendLine("- Native SHA-256: `" + Sha256(dllPath) + "`");
            builder.AppendLine("- Native size: " + new FileInfo(dllPath).Length.ToString(CultureInfo.InvariantCulture) + " bytes");
        }
        else
        {
            builder.AppendLine("- Native library: **missing at report time**");
        }

        return builder.ToString();
    }

    private static string Sha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(stream));
    }

    private static IEnumerable<PrototypeCase> ParseTrx(string trxPath)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(trxPath);
        }
        catch (System.Xml.XmlException)
        {
            yield break;
        }

        var definitions = document.Descendants()
            .Where(static e => e.Name.LocalName == "UnitTest")
            .ToDictionary(
                static e => e.Attribute("id")?.Value ?? string.Empty,
                static e => e.Attribute("name")?.Value ?? string.Empty);

        foreach (var result in document.Descendants().Where(static e => e.Name.LocalName == "UnitTestResult"))
        {
            var testId = result.Attribute("testId")?.Value ?? string.Empty;
            var name = definitions.TryGetValue(testId, out var mapped) && !string.IsNullOrEmpty(mapped)
                ? mapped
                : result.Attribute("testName")?.Value ?? testId;
            var outcome = result.Attribute("outcome")?.Value ?? "Unknown";
            var duration = double.TryParse(result.Attribute("duration")?.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 0.0;

            var error = result.Descendants().FirstOrDefault(static e => e.Name.LocalName == "Message")?.Value ?? string.Empty;
            foreach (var lineBreak in new[] { "\r\n", "\n", "\r" })
            {
                error = error.Replace(lineBreak, " ", StringComparison.Ordinal);
            }

            yield return new PrototypeCase(name, outcome, duration, error.Length > 500 ? error[..500] : error);
        }
    }

    private static void WriteMarkdown(string path, IReadOnlyList<PrototypeCase> cases, int passed, int failed, string identity)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# D2-10 S0.3 — SQLite3MC integration prototype results");
        builder.AppendLine();
        builder.AppendLine("> NON-PRODUCTION. Synthetic data only. This is feasibility evidence, not an approval.");
        builder.AppendLine("> D2-10 remains UNRESOLVED; production memory persistence remains disabled.");
        builder.AppendLine();
        builder.AppendLine("| | |");
        builder.AppendLine("|---|---|");
        builder.AppendLine("| Tests | " + cases.Count.ToString(CultureInfo.InvariantCulture) + " |");
        builder.AppendLine("| Passed | " + passed.ToString(CultureInfo.InvariantCulture) + " |");
        builder.AppendLine("| Failed | " + failed.ToString(CultureInfo.InvariantCulture) + " |");
        builder.AppendLine(identity);
        builder.AppendLine();
        builder.AppendLine("| Test | Outcome | Duration (s) | Detail |");
        builder.AppendLine("|---|---|---|---|");

        foreach (var testCase in cases.OrderBy(static c => c.Name, StringComparer.Ordinal))
        {
            builder.Append("| `").Append(testCase.Name).Append("` | ")
                .Append(testCase.Outcome).Append(" | ")
                .Append(testCase.DurationSeconds.ToString("0.000", CultureInfo.InvariantCulture)).Append(" | ")
                .Append(testCase.ErrorMessage.Replace("|", "\\|", StringComparison.Ordinal))
                .AppendLine(" |");
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    private static void WriteCsv(string path, IReadOnlyList<PrototypeCase> cases)
    {
        var builder = new StringBuilder("test,outcome,duration_seconds,error\n");
        foreach (var testCase in cases.OrderBy(static c => c.Name, StringComparer.Ordinal))
        {
            builder.Append(Csv(testCase.Name)).Append(',')
                .Append(Csv(testCase.Outcome)).Append(',')
                .Append(testCase.DurationSeconds.ToString("0.000", CultureInfo.InvariantCulture)).Append(',')
                .Append(Csv(testCase.ErrorMessage)).Append('\n');
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    /// <summary>Compact text for CI annotations (job logs are not readable outside GitHub).</summary>
    private static void WriteAnnotations(string path, IReadOnlyList<PrototypeCase> cases, int passed, int failed, string identity)
    {
        var builder = new StringBuilder();
        builder.AppendLine("S0.3 SQLite3MC integration: passed=" + passed.ToString(CultureInfo.InvariantCulture) +
                           " failed=" + failed.ToString(CultureInfo.InvariantCulture) +
                           " total=" + cases.Count.ToString(CultureInfo.InvariantCulture));
        builder.Append(identity);
        foreach (var testCase in cases.Where(static c => !c.Outcome.Equals("Passed", StringComparison.OrdinalIgnoreCase)))
        {
            builder.AppendLine("FAIL " + testCase.Name + " :: " + testCase.ErrorMessage);
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }
}
