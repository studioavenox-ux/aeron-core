// AERON D2-10 S0.3 prototype. NON-PRODUCTION. Test harness only.
// File-level evidence helpers: plaintext scanning, headers, hashing.

using System.Text;

namespace Aeron.Prototypes.D210;

/// <summary>A synthetic marker planted in test data so plaintext leakage is detectable by byte scan.</summary>
public static class Synthetic
{
    public const string MemoryToken = "S0-3-MEMORY-TOKEN-A1B2";
    public const string FoundationToken = "S0-3-FOUNDATION-TOKEN-C3D4";
    public const string BackupToken = "S0-3-BACKUP-TOKEN-E5F6";

    public static readonly byte[] PlaintextSqliteHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");
}

public static class FileScan
{
    /// <summary>True when the bytes of <paramref name="path"/> contain <paramref name="text"/> (UTF-8).</summary>
    public static bool Contains(string path, string text)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        var needle = Encoding.UTF8.GetBytes(text);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray().AsSpan().IndexOf(needle.AsSpan()) >= 0;
    }

    /// <summary>Every sidecar path for a database, whether or not it exists.</summary>
    public static IEnumerable<string> DatabaseFileSet(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        yield return fullPath;
        yield return fullPath + "-wal";
        yield return fullPath + "-shm";
        yield return fullPath + "-journal";
    }

    /// <summary>Any token found in any existing database file. Empty when the store is clean.</summary>
    public static IReadOnlyList<string> FindTokenInDatabaseFiles(string databasePath, params string[] tokens)
    {
        var hits = new List<string>();
        foreach (var file in DatabaseFileSet(databasePath))
        {
            if (!File.Exists(file))
            {
                continue;
            }

            foreach (var token in tokens)
            {
                if (Contains(file, token))
                {
                    hits.Add(Path.GetFileName(file) + ":" + token);
                }
            }
        }

        return hits;
    }

    /// <summary>First 16 bytes of the file, or empty when it does not exist.</summary>
    public static byte[] ReadHead(string path, int count)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var buffer = new byte[count];
        var read = stream.Read(buffer, 0, count);
        return buffer[..read];
    }

    public static bool HasPlaintextSqliteHeader(string path) =>
        ReadHead(path, Synthetic.PlaintextSqliteHeader.Length).AsSpan()
            .SequenceEqual(Synthetic.PlaintextSqliteHeader);

    public static long Length(string path) => File.Exists(path) ? new FileInfo(path).Length : -1;
}
