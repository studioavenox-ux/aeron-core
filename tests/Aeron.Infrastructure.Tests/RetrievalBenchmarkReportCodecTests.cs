using System.Text.Json;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class RetrievalBenchmarkReportCodecTests
{
    private const string Fixture = "codec-alpha|a1:0,a2:2;codec-beta|b1:1,b2:0";

    private static RetrievalQualityMetrics.Result Metrics(
        double precision, double recall, double reciprocalRank, double ndcg) =>
        new(precision, recall, reciprocalRank, ndcg);

    private static RetrievalBenchmarkReport.Report CreateReport() =>
        RetrievalBenchmarkReport.Create(
            "synthetic-codec-v1",
            Fixture,
            2,
            [
                new("beta", Metrics(0.5, 0.5, 1.0, 0.6), Metrics(1.0, 1.0, 1.0, 1.0)),
                new("alpha", Metrics(0.5, 0.5, 0.5, 0.7), Metrics(1.0, 1.0, 1.0, 1.0)),
            ]);

    [Fact]
    public void DeserializeAndValidate_AcceptsValidSerializedReport()
    {
        var json = RetrievalBenchmarkReport.Serialize(CreateReport());

        var report = RetrievalBenchmarkReportCodec.DeserializeAndValidate(json, Fixture);

        Assert.Equal(2, report.Queries.Count);
        Assert.Equal("alpha", report.Queries[0].QueryId);
        Assert.True(report.SyntheticOnly);
    }

    [Fact]
    public void DeserializeAndValidate_RejectsDuplicateProperties()
    {
        var json = RetrievalBenchmarkReport.Serialize(CreateReport())
            .Replace("\"SchemaVersion\": 1", "\"SchemaVersion\": 1,\n  \"SchemaVersion\": 1", StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate(json, Fixture));
    }

    [Fact]
    public void DeserializeAndValidate_RejectsUnknownProperties()
    {
        var json = RetrievalBenchmarkReport.Serialize(CreateReport());
        var tampered = json.Replace("{", "{\n  \"Unexpected\": true,", StringComparison.Ordinal);

        Assert.Throws<JsonException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate(tampered, Fixture));
    }

    [Fact]
    public void DeserializeAndValidate_RejectsNonObjectRoot()
    {
        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate("[]", Fixture));
    }

    [Fact]
    public void DeserializeAndValidate_RejectsOversizedDocumentsBeforeParsing()
    {
        var oversized = "x" + new string(' ', RetrievalBenchmarkReportCodec.MaximumDocumentBytes);

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate(oversized, Fixture));
    }

    [Fact]
    public void DeserializeAndValidate_RejectsExcessiveJsonDepth()
    {
        var deeplyNested = new string('[', 18) + "0" + new string(']', 18);

        Assert.Throws<JsonReaderException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate(deeplyNested, Fixture));
    }

    [Fact]
    public void DeserializeAndValidate_RejectsMalformedJson()
    {
        Assert.Throws<JsonReaderException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate("{", Fixture));
    }

    [Fact]
    public void DeserializeAndValidate_ValidatesTheDecodedReport()
    {
        var json = RetrievalBenchmarkReport.Serialize(CreateReport())
            .Replace("\"SyntheticOnly\": true", "\"SyntheticOnly\": false", StringComparison.Ordinal);

        Assert.Throws<InvalidDataException>(() =>
            RetrievalBenchmarkReportCodec.DeserializeAndValidate(json, Fixture));
    }
}
