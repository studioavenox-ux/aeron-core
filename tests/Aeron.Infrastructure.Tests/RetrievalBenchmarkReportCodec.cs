using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Aeron.Infrastructure.Tests;

/// <summary>
/// Applies a strict, bounded JSON boundary before independent benchmark report validation.
/// This codec is test-only and accepts synthetic benchmark artifacts only.
/// </summary>
internal static class RetrievalBenchmarkReportCodec
{
    internal const int MaximumDocumentBytes = 256 * 1024;
    private const int MaximumJsonDepth = 16;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = MaximumJsonDepth,
    };

    public static RetrievalBenchmarkReport.Report DeserializeAndValidate(
        string json,
        string canonicalFixtureDescription)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        ArgumentException.ThrowIfNullOrWhiteSpace(canonicalFixtureDescription);

        if (Encoding.UTF8.GetByteCount(json) > MaximumDocumentBytes)
            throw new InvalidDataException("Benchmark report JSON exceeds the maximum document size.");

        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = false,
            CommentHandling = JsonCommentHandling.Disallow,
            MaxDepth = MaximumJsonDepth,
        });

        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Benchmark report JSON root must be an object.");

        RejectDuplicateProperties(document.RootElement);

        var report = JsonSerializer.Deserialize<RetrievalBenchmarkReport.Report>(json, JsonOptions)
            ?? throw new InvalidDataException("Benchmark report JSON produced a null report.");

        RetrievalBenchmarkReportValidator.Validate(report, canonicalFixtureDescription);
        return report;
    }

    private static void RejectDuplicateProperties(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                {
                    if (!names.Add(property.Name))
                        throw new InvalidDataException($"Duplicate JSON property '{property.Name}' is not allowed.");
                    RejectDuplicateProperties(property.Value);
                }
                break;
            }
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                    RejectDuplicateProperties(item);
                break;
        }
    }
}
