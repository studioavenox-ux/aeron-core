// AERON-authored tests for document ingestion. All inputs are synthetic and in memory.

using System.Security.Cryptography;
using System.Text;
using Aeron.Contracts;
using Aeron.Infrastructure.Memory;
using Aeron.Infrastructure.Memory.Documents;
using Xunit;

namespace Aeron.Infrastructure.Tests;

public sealed class DocumentIngestionTests
{
    private static readonly DocumentIngestionLimits DefaultLimits = new(1024 * 1024, 1200, 500);
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 0, 0, 0, TimeSpan.Zero);

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    private static Result<PreparedDocument> Prepare(
        ReadOnlyMemory<byte> content,
        string id = "doc-1",
        string fileName = "notes.txt",
        DocumentIngestionLimits? limits = null,
        Sensitivity sensitivity = Sensitivity.Personal) =>
        DocumentIngestion.Prepare(content, id, fileName, Now, limits ?? DefaultLimits, sensitivity);

    [Fact]
    public void PlainText_ProducesMetadataDigestAndDocumentScopedChunks()
    {
        var bytes = Utf8("Alpha paragraph.\n\nBeta paragraph.");

        var result = Prepare(bytes);

        Assert.True(result.IsSuccess);
        var doc = result.Value.Document;
        Assert.Equal("doc-1", doc.DocumentId);
        Assert.Equal("notes.txt", doc.Title);
        Assert.Equal("text/plain", doc.MediaType);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(), doc.Sha256Hex);
        Assert.Equal(bytes.Length, doc.ByteLength);
        Assert.Equal(Now, doc.IngestedAtUtc);

        var chunk = Assert.Single(result.Value.Chunks);
        Assert.Equal("doc:doc-1:0000", chunk.ChunkId);
        Assert.Equal("doc", chunk.SourceType);
        Assert.Equal("doc-1", chunk.SourceRef);
        Assert.Equal(Sensitivity.Personal, chunk.Sensitivity);
        Assert.Contains("Alpha paragraph.", chunk.Text);
        Assert.Contains("Beta paragraph.", chunk.Text);
        Assert.Equal(1, doc.ChunkCount);
    }

    [Theory]
    [InlineData("readme.md", "text/markdown")]
    [InlineData("guide.markdown", "text/markdown")]
    [InlineData("table.csv", "text/csv")]
    [InlineData("letter.rtf", "application/rtf")]
    [InlineData("NOTES.TXT", "text/plain")]
    public void SupportedExtensions_AreAcceptedWithCorrectMediaType(string fileName, string mediaType)
    {
        var result = Prepare(Utf8("Some synthetic content."), fileName: fileName);

        Assert.True(result.IsSuccess);
        Assert.Equal(mediaType, result.Value.Document.MediaType);
    }

    [Theory]
    [InlineData("payload.exe")]
    [InlineData("report.pdf")]
    [InlineData("sheet.xlsx")]
    [InlineData("noextension")]
    public void UnsupportedFormats_AreRejected(string fileName)
    {
        var result = Prepare(Utf8("Synthetic content."), fileName: fileName);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrUnsupportedFormat, result.ErrorCode);
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("a/b")]
    [InlineData("a b")]
    [InlineData("-leading")]
    [InlineData("")]
    [InlineData("doc:colon")]
    public void InvalidDocumentIds_AreRejected(string id)
    {
        var result = Prepare(Utf8("Synthetic content."), id: id);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrInvalidDocumentId, result.ErrorCode);
    }

    [Fact]
    public void DocumentIdOfMaximumLength_IsAccepted()
    {
        var result = Prepare(Utf8("Synthetic content."), id: new string('a', 64));

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("..\\..\\secret\\plan.md", "plan.md")]
    [InlineData("C:\\temp\\plan.md", "plan.md")]
    [InlineData("dir/sub/readme.txt", "readme.txt")]
    public void FileNameDirectories_AreDiscarded_SoNamesCannotActAsPaths(string fileName, string expectedTitle)
    {
        var result = Prepare(Utf8("Synthetic content."), fileName: fileName);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedTitle, result.Value.Document.Title);
    }

    [Fact]
    public void BinaryContentWithNulBytes_IsRejectedEvenWithTextExtension()
    {
        var bytes = new byte[] { 0x48, 0x69, 0x00, 0x21 };

        var result = Prepare(bytes);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrBinaryContent, result.ErrorCode);
    }

    [Fact]
    public void InvalidUtf8_IsRejected_NotSilentlyReplaced()
    {
        var bytes = new byte[] { 0xC3, 0x28 };

        var result = Prepare(bytes);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrInvalidTextEncoding, result.ErrorCode);
    }

    [Fact]
    public void EmptyDocument_IsRejected()
    {
        var result = Prepare(ReadOnlyMemory<byte>.Empty);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrEmpty, result.ErrorCode);
    }

    [Fact]
    public void DocumentOverByteLimit_IsRejected_NotTruncated()
    {
        var limits = new DocumentIngestionLimits(MaxDocumentBytes: 10, MaxChunkChars: 1200, MaxChunks: 500);

        var result = Prepare(Utf8("01234567890"), limits: limits);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrTooLarge, result.ErrorCode);
    }

    [Fact]
    public void WhitespaceOnlyDocument_HasNoReadableText()
    {
        var result = Prepare(Utf8("   \n\n \t "));

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrNoText, result.ErrorCode);
    }

    [Fact]
    public void DocumentExceedingChunkBudget_IsRejected_NotSilentlyDropped()
    {
        var paragraphs = string.Join("\n\n", Enumerable.Range(0, 5).Select(i => new string((char)('a' + i), 90)));
        var limits = new DocumentIngestionLimits(1024 * 1024, MaxChunkChars: 100, MaxChunks: 2);

        var result = Prepare(Utf8(paragraphs), limits: limits);

        Assert.True(result.IsFailure);
        Assert.Equal(DocumentIngestion.ErrTooManyChunks, result.ErrorCode);
    }

    [Fact]
    public void Utf8ByteOrderMark_IsStrippedBeforeChunking()
    {
        var bytes = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Utf8("Hello there.")).ToArray();

        var result = Prepare(bytes);

        Assert.True(result.IsSuccess);
        Assert.Equal("Hello there.", result.Value.Chunks[0].Text);
    }

    [Fact]
    public void RtfControlWords_AreStripped_LeavingReadableText()
    {
        const string rtf = @"{\rtf1\ansi Hello\par World}";

        var result = Prepare(Utf8(rtf), fileName: "letter.rtf");

        Assert.True(result.IsSuccess);
        var text = result.Value.Chunks[0].Text;
        Assert.Contains("Hello", text);
        Assert.Contains("World", text);
        Assert.DoesNotContain("rtf1", text);
        Assert.DoesNotContain("\\", text);
        Assert.DoesNotContain("{", text);
    }

    [Fact]
    public void SensitivityIsAppliedToEveryChunk()
    {
        var result = Prepare(Utf8("One.\n\nTwo."), sensitivity: Sensitivity.Public);

        Assert.True(result.IsSuccess);
        Assert.All(result.Value.Chunks, c => Assert.Equal(Sensitivity.Public, c.Sensitivity));
    }

    [Fact]
    public void Chunker_NeverExceedsMaximum_AndPreservesEveryWord()
    {
        var text = string.Concat(Enumerable.Repeat("word ", 500)).Trim();

        var pieces = DocumentChunker.Split(text, 200);

        Assert.All(pieces, p => Assert.True(p.Length <= 200, $"chunk of {p.Length} chars exceeds 200"));
        var words = pieces.SelectMany(p => p.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
        Assert.Equal(500, words.Count);
        Assert.All(words, w => Assert.Equal("word", w));
    }

    [Fact]
    public void Chunker_PacksShortParagraphsTogetherWithinLimit()
    {
        var pieces = DocumentChunker.Split("aaaaaaaaaa\n\nbbbbbbbbbb\n\ncccccccccc", 100);

        var only = Assert.Single(pieces);
        Assert.Equal("aaaaaaaaaa\n\nbbbbbbbbbb\n\ncccccccccc", only);
    }

    [Fact]
    public void Chunker_IsDeterministic()
    {
        var text = string.Join(" ", Enumerable.Range(0, 300).Select(i => $"token{i}"));

        Assert.Equal(DocumentChunker.Split(text, 150), DocumentChunker.Split(text, 150));
    }

    [Theory]
    [InlineData("dir\\file.txt", "file.txt")]
    [InlineData("dir/file.txt", "file.txt")]
    [InlineData("file.txt", "file.txt")]
    [InlineData("  spaced.txt  ", "spaced.txt")]
    public void LeafName_HandlesBothSeparators(string input, string expected)
    {
        Assert.Equal(expected, DocumentIngestion.LeafName(input));
    }
}
