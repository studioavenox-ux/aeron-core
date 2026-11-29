// The RTF control-word stripping below is adapted from Sir Thaddeus
// (https://github.com/raydeStar/sir-thaddeus), packages/document-reader RtfDocumentReader.cs,
// Copyright the Sir Thaddeus authors, Apache License 2.0 (commit 845b50c). Modified for AERON:
// the reader takes bytes, not a file path, and the strict UTF-8 and binary checks are AERON's.
// See THIRD_PARTY_NOTICES.md.

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Aeron.Contracts;

namespace Aeron.Infrastructure.Memory.Documents;

/// <summary>Text formats accepted by AERON document ingestion. Office and PDF formats are not supported yet.</summary>
public enum DocumentTextFormat
{
    PlainText = 0,
    Markdown = 1,
    Csv = 2,
    Rtf = 3
}

/// <summary>Hard limits applied to every ingested document. All values are validated by the caller.</summary>
public sealed record DocumentIngestionLimits(long MaxDocumentBytes, int MaxChunkChars, int MaxChunks);

/// <summary>A document ready to store: metadata plus its chunks.</summary>
public sealed record PreparedDocument(MemoryDocument Document, IReadOnlyList<MemoryChunk> Chunks);

/// <summary>
/// Converts raw bytes of a supported text document into metadata and bounded chunks.
/// Pure and side-effect free: it never touches the filesystem, never executes content, and
/// never truncates silently. Anything over a limit is rejected with a stable error code.
/// </summary>
public static class DocumentIngestion
{
    public const string ErrInvalidDocumentId = "INVALID_DOCUMENT_ID";
    public const string ErrInvalidFileName = "INVALID_FILE_NAME";
    public const string ErrEmpty = "DOCUMENT_EMPTY";
    public const string ErrTooLarge = "DOCUMENT_TOO_LARGE";
    public const string ErrUnsupportedFormat = "UNSUPPORTED_FORMAT";
    public const string ErrBinaryContent = "BINARY_CONTENT";
    public const string ErrInvalidTextEncoding = "INVALID_TEXT_ENCODING";
    public const string ErrNoText = "DOCUMENT_HAS_NO_TEXT";
    public const string ErrTooManyChunks = "DOCUMENT_TOO_MANY_CHUNKS";

    private const int MaxFileNameChars = 256;

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Regex DocumentIdPattern = new("^[A-Za-z0-9][A-Za-z0-9-]{0,63}$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Prepares a document for storage.
    /// </summary>
    /// <param name="content">Exact bytes of the document.</param>
    /// <param name="documentId">Caller-supplied id: letters, digits and hyphens, up to 64 characters.</param>
    /// <param name="fileName">Display name. Only the final path segment is kept, and it is metadata only.</param>
    /// <param name="ingestedAtUtc">Ingestion timestamp.</param>
    /// <param name="limits">Size and chunk limits.</param>
    /// <param name="sensitivity">Sensitivity applied to every chunk.</param>
    public static Result<PreparedDocument> Prepare(
        ReadOnlyMemory<byte> content,
        string documentId,
        string fileName,
        DateTimeOffset ingestedAtUtc,
        DocumentIngestionLimits limits,
        Sensitivity sensitivity)
    {
        ArgumentNullException.ThrowIfNull(documentId);
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(limits);

        if (!DocumentIdPattern.IsMatch(documentId))
        {
            return Fail(ErrInvalidDocumentId, "Document id must be 1 to 64 letters, digits or hyphens.");
        }

        // Keep only the leaf name, so a path such as "..\\..\\x.txt" can never be used as a path.
        var leaf = LeafName(fileName);
        if (string.IsNullOrWhiteSpace(leaf))
        {
            return Fail(ErrInvalidFileName, "A file name is required.");
        }

        if (leaf.Length > MaxFileNameChars)
        {
            leaf = leaf[..MaxFileNameChars];
        }

        if (content.IsEmpty)
        {
            return Fail(ErrEmpty, "The document has no content.");
        }

        if (content.Length > limits.MaxDocumentBytes)
        {
            return Fail(ErrTooLarge, $"The document exceeds the limit of {limits.MaxDocumentBytes} bytes.");
        }

        var format = DetectFormat(leaf);
        if (format is null)
        {
            return Fail(ErrUnsupportedFormat, "Only .txt, .md, .markdown, .csv and .rtf documents are supported.");
        }

        var bytes = content.Span;
        if (bytes.IndexOf((byte)0) >= 0)
        {
            return Fail(ErrBinaryContent, "The document contains binary data and is not treated as text.");
        }

        string decoded;
        try
        {
            decoded = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Fail(ErrInvalidTextEncoding, "The document is not valid UTF-8 text.");
        }

        if (decoded.Length > 0 && decoded[0] == '\uFEFF')
        {
            decoded = decoded[1..];
        }

        var text = format == DocumentTextFormat.Rtf ? StripRtf(decoded) : decoded;
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
        if (text.Length == 0)
        {
            return Fail(ErrNoText, "The document has no readable text.");
        }

        var pieces = DocumentChunker.Split(text, limits.MaxChunkChars);
        if (pieces.Count == 0)
        {
            return Fail(ErrNoText, "The document has no readable text.");
        }

        if (pieces.Count > limits.MaxChunks)
        {
            return Fail(ErrTooManyChunks, $"The document would produce more than {limits.MaxChunks} chunks.");
        }

        var chunks = new List<MemoryChunk>(pieces.Count);
        for (var i = 0; i < pieces.Count; i++)
        {
            chunks.Add(new MemoryChunk
            {
                ChunkId = $"doc:{documentId}:{i:D4}",
                SourceType = "doc",
                SourceRef = documentId,
                Text = pieces[i],
                Sensitivity = sensitivity,
            });
        }

        var document = new MemoryDocument
        {
            DocumentId = documentId,
            Title = leaf,
            MediaType = MediaTypeFor(format.Value),
            Sha256Hex = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
            ByteLength = content.Length,
            ChunkCount = chunks.Count,
            IngestedAtUtc = ingestedAtUtc,
        };

        return Result<PreparedDocument>.Success(new PreparedDocument(document, chunks));
    }

    /// <summary>Returns the final segment of a name, treating both '/' and '\\' as separators on every platform.</summary>
    public static string LeafName(string fileName)
    {
        var trimmed = fileName.Trim();
        var cut = trimmed.LastIndexOfAny(['/', '\\']);
        return cut >= 0 ? trimmed[(cut + 1)..].Trim() : trimmed;
    }

    /// <summary>Maps a declared file name to a supported text format, or null when unsupported.</summary>
    public static DocumentTextFormat? DetectFormat(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".txt" => DocumentTextFormat.PlainText,
            ".md" or ".markdown" => DocumentTextFormat.Markdown,
            ".csv" => DocumentTextFormat.Csv,
            ".rtf" => DocumentTextFormat.Rtf,
            _ => null,
        };
    }

    private static string MediaTypeFor(DocumentTextFormat format) => format switch
    {
        DocumentTextFormat.PlainText => "text/plain",
        DocumentTextFormat.Markdown => "text/markdown",
        DocumentTextFormat.Csv => "text/csv",
        DocumentTextFormat.Rtf => "application/rtf",
        _ => "application/octet-stream",
    };

    /// <summary>Removes RTF control words and braces, keeping paragraph breaks as newlines.</summary>
    private static string StripRtf(string rtf)
    {
        var text = rtf;
        text = Regex.Replace(text, @"\\par[d]?", "\n");
        text = Regex.Replace(text, @"\\'[0-9a-fA-F]{2}", string.Empty);
        text = Regex.Replace(text, @"\\[a-zA-Z]+-?\d* ?", string.Empty);
        text = Regex.Replace(text, "[{}]", string.Empty);
        text = Regex.Replace(text, @"\n{3,}", "\n\n");
        return text.Trim();
    }

    private static Result<PreparedDocument> Fail(string code, string message) =>
        Result<PreparedDocument>.Failure(code, message);
}

/// <summary>
/// Splits text into chunks no longer than a maximum length. Splits on blank lines first, then
/// packs paragraphs, then splits overlong paragraphs at whitespace where possible. Deterministic.
/// </summary>
public static class DocumentChunker
{
    private static readonly Regex BlankLine = new(@"\n\s*\n", RegexOptions.CultureInvariant);
    private static readonly char[] Whitespace = [' ', '\t', '\n'];

    public static IReadOnlyList<string> Split(string text, int maxChars)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (maxChars < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxChars), "maxChars must be at least 1.");
        }

        var output = new List<string>();
        var current = new StringBuilder();

        void Flush()
        {
            if (current.Length > 0)
            {
                output.Add(current.ToString());
                current.Clear();
            }
        }

        foreach (var raw in BlankLine.Split(text))
        {
            var paragraph = raw.Trim();
            if (paragraph.Length == 0)
            {
                continue;
            }

            if (paragraph.Length > maxChars)
            {
                Flush();
                foreach (var piece in SplitLong(paragraph, maxChars))
                {
                    output.Add(piece);
                }

                continue;
            }

            var joinedLength = current.Length == 0 ? paragraph.Length : current.Length + 2 + paragraph.Length;
            if (joinedLength > maxChars)
            {
                Flush();
            }

            if (current.Length > 0)
            {
                current.Append("\n\n");
            }

            current.Append(paragraph);
        }

        Flush();
        return output;
    }

    private static IEnumerable<string> SplitLong(string paragraph, int maxChars)
    {
        var position = 0;
        while (position < paragraph.Length)
        {
            var remaining = paragraph.Length - position;
            if (remaining <= maxChars)
            {
                var tail = paragraph[position..].Trim();
                if (tail.Length > 0)
                {
                    yield return tail;
                }

                yield break;
            }

            var cut = maxChars;
            var lastSpace = paragraph.LastIndexOfAny(Whitespace, position + maxChars - 1, maxChars / 2);
            if (lastSpace >= position + maxChars / 2)
            {
                cut = lastSpace + 1 - position;
            }

            var piece = paragraph.Substring(position, cut).Trim();
            if (piece.Length > 0)
            {
                yield return piece;
            }

            position += cut;
        }
    }
}
