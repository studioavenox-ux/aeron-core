// AERON D2-10 S0 encryption feasibility spike. NON-PRODUCTION. Test-only. Synthetic data only.
// Not referenced by Aeron.sln and not part of the production dependency graph.
// Run (CI): dotnet run spikes/d2-10-sqlcipher/dotnet/Spike.cs -- --candidate <name> --dll <path> ...
//
// Single-file app on purpose: a .csproj here would change the architecture test's project count
// (tests/Aeron.Architecture.Tests asserts exactly 10 projects) and would bring the spike into the
// production CPM graph.
//
// Native library: SQLitePCLRaw 2.1.13 family, the family that Microsoft.Data.Sqlite.Core 10.0.15
// depends on. The DLL is loaded by explicit path through a DllImport resolver, and the loaded
// module list is then checked so the test proves which binary actually ran.
#:property ManagePackageVersionsCentrally=false
#:package Microsoft.Data.Sqlite.Core@10.0.15
#:package SQLitePCLRaw.core@2.1.13
#:package SQLitePCLRaw.provider.e_sqlite3@2.1.13

using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using SQLitePCL;

const string Token = "SPIKE-SYNTHETIC-TOKEN-7F3A";
const string StockToken = "STOCK-TOKEN-A1";
const int SqliteNotADatabase = 26;
const int SqliteAuthorization = 23;

var options = ParseArgs(args);
string candidate = Required(options, "candidate");
string dllPath = Path.GetFullPath(Required(options, "dll"));
string manifestPath = Path.GetFullPath(Required(options, "manifest"));
string outDir = Path.GetFullPath(Required(options, "out"));
string workDir = Path.GetFullPath(Required(options, "workdir"));
string python = Required(options, "python");
string fixture = Path.GetFullPath(Required(options, "fixture"));

Directory.CreateDirectory(outDir);
Directory.CreateDirectory(workDir);
foreach (var stale in Directory.GetFiles(workDir)) File.Delete(stale);

var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath)).RootElement;
var results = new List<Result>();

// ---- Load the candidate native library explicitly -------------------------------------------
nint nativeHandle = 0;
NativeLibrary.SetDllImportResolver(typeof(SQLite3Provider_e_sqlite3).Assembly, (name, _, _) =>
{
    if (name != "e_sqlite3") return 0;
    nativeHandle = NativeLibrary.Load(dllPath);
    return nativeHandle;
});
raw.SetProvider(new SQLite3Provider_e_sqlite3());

// ---- P: provenance ---------------------------------------------------------------------------
Test("P-01", "Native DLL SHA-256 equals the build manifest", () =>
{
    string actual = Sha256File(dllPath);
    string expected = manifest.GetProperty("dll_sha256").GetString() ?? string.Empty;
    Expect(string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase), $"sha256 {actual} != manifest {expected}");
    return $"sha256={actual}";
});

Test("S-02", "Candidate DLL is the only e_sqlite3 module loaded; SQLite version reported", () =>
{
    using var c = Open(":memory:");
    string version = Scalar(c, "SELECT sqlite_version()");
    var modules = LoadedE_sqlite3Modules();
    Expect(modules.Count == 1, $"expected 1 e_sqlite3 module, found {modules.Count}: {string.Join("; ", modules)}");
    Expect(string.Equals(modules[0], dllPath, StringComparison.OrdinalIgnoreCase), $"loaded {modules[0]} != {dllPath}");
    return $"sqlite_version={version}; module={modules[0]}";
});

Test("S-02b", "Candidate identity pragma reports a non-empty value", () =>
{
    using var c = Open(":memory:");
    if (candidate == "sqlcipher")
    {
        string v = Scalar(c, "PRAGMA cipher_version");
        Expect(!string.IsNullOrWhiteSpace(v), "PRAGMA cipher_version empty");
        return $"cipher_version={v}";
    }
    string cipher = Scalar(c, "PRAGMA cipher");
    Expect(!string.IsNullOrWhiteSpace(cipher), "PRAGMA cipher empty");
    return $"cipher={cipher}";
});

Test("S-03", "FTS5 available: create, insert, MATCH", () =>
{
    using var c = Open(Path.Combine(workDir, "fts-plain.db"));
    Exec(c, "CREATE VIRTUAL TABLE docs USING fts5(body)");
    Exec(c, "INSERT INTO docs(body) VALUES ('alpha beta gamma')");
    long n = Convert.ToInt64(Scalar(c, "SELECT count(*) FROM docs WHERE docs MATCH 'beta'"), CultureInfo.InvariantCulture);
    Expect(n == 1, $"MATCH count {n}");
    return "fts5 MATCH count=1";
});

// ---- Scanner self-test: a positive control so a "token absent" result means something --------
Test("S-00", "Byte scanner positive control: stock-SQLite plaintext token IS found", () =>
{
    string stock = Path.Combine(workDir, "stock.db");
    RunPython(python, fixture, "create", stock);
    Expect(FileContains(stock, StockToken), "control token not found in plaintext file");
    return "control token found";
});

// ---- U: unkeyed compatibility with stock SQLite ----------------------------------------------
Test("S-04a", "Unkeyed: reads a WAL database created by stock SQLite (CPython)", () =>
{
    using var c = Open(Path.Combine(workDir, "stock.db"));
    long rows = Convert.ToInt64(Scalar(c, "SELECT count(*) FROM legacy"), CultureInfo.InvariantCulture);
    Expect(rows == 3, $"rows={rows}");
    string sample = Scalar(c, "SELECT body FROM legacy WHERE id = 1");
    Expect(sample == StockToken, $"sample={sample}");
    return "rows=3";
});

Test("S-04b", "Unkeyed: stock SQLite (CPython) reads a WAL database created by the candidate", () =>
{
    string plain = Path.Combine(workDir, "plain.db");
    using (var c = Open(plain))
    {
        Exec(c, "PRAGMA journal_mode=WAL");
        Exec(c, "CREATE TABLE aeron_plain(id INTEGER PRIMARY KEY, body TEXT)");
        Exec(c, "INSERT INTO aeron_plain(body) VALUES ('p1'), ('p2'), ('p3')");
    }
    string verdict = RunPython(python, fixture, "verify", plain, "aeron_plain", "3");
    return verdict;
});

// ---- E: encryption at rest and reopen -------------------------------------------------------
string encKey = RandomKey();
string encPath = Path.Combine(workDir, "enc.db");

Test("S-05a", "Keyed: create, FTS5, checkpoint; token absent from database file bytes", () =>
{
    using (var c = Open(encPath, encKey))
    {
        Exec(c, "PRAGMA journal_mode=WAL");
        Exec(c, "CREATE VIRTUAL TABLE docs USING fts5(body)");
        Exec(c, $"INSERT INTO docs(body) VALUES ('{Token} alpha')");
        Exec(c, "PRAGMA wal_checkpoint(TRUNCATE)");
    }
    Expect(!FileContains(encPath, Token), "token visible in encrypted database file");
    return $"file bytes={FileLength(encPath)}; token absent";
});

Test("S-05b", "Keyed WAL: token absent from -wal bytes before checkpoint", () =>
{
    string p = Path.Combine(workDir, "enc-wal.db");
    string walPath = p + "-wal";
    using var c = Open(p, RandomKey());
    Exec(c, "PRAGMA journal_mode=WAL");
    Exec(c, "PRAGMA wal_autocheckpoint=0");
    Exec(c, "CREATE VIRTUAL TABLE docs USING fts5(body)");
    Exec(c, $"INSERT INTO docs(body) VALUES ('{Token} beta')");
    long walLength = FileLength(walPath);
    Expect(walLength > 512, $"WAL too small to be meaningful: {walLength} bytes");
    Expect(!FileContains(walPath, Token), "token visible in WAL bytes");
    return $"wal bytes={walLength}; token absent";
});

Test("S-05c", "Microsoft.Data.Sqlite Password= keyword opens and reads a keyed database", () =>
{
    string p = Path.Combine(workDir, "enc-mds.db");
    string key = RandomKey();
    using (var c = new SqliteConnection($"Data Source={p};Password={key};Pooling=False"))
    {
        c.Open();
        Exec(c, "CREATE TABLE t(x)");
        Exec(c, "INSERT INTO t VALUES ('ok')");
    }
    using var r = Open(p, key);
    string v = Scalar(r, "SELECT x FROM t");
    Expect(v == "ok", $"value={v}");
    return "Password= round trip ok";
});

Test("S-06", "Wrong key rejected on first read (SQLITE_NOTADB)", () =>
{
    using var c = Open(encPath, RandomKey());
    int code = ExpectSqliteError(() => Scalar(c, "SELECT count(*) FROM docs"));
    Expect(code == SqliteNotADatabase, $"error code {code}");
    return $"sqlite error code={code}";
});

Test("S-07", "Unkeyed open of encrypted file rejected (SQLITE_NOTADB)", () =>
{
    using var c = Open(encPath);
    int code = ExpectSqliteError(() => Scalar(c, "SELECT count(*) FROM docs"));
    Expect(code == SqliteNotADatabase, $"error code {code}");
    return $"sqlite error code={code}";
});

Test("S-08", "Rekey: old key rejected after PRAGMA rekey, new key reads", () =>
{
    string p = Path.Combine(workDir, "enc-rekey.db");
    string oldKey = RandomKey();
    string newKey = RandomKey();
    using (var c = Open(p, oldKey))
    {
        Exec(c, "CREATE TABLE t(x)");
        Exec(c, "INSERT INTO t VALUES ('rk')");
        Exec(c, $"PRAGMA rekey = '{newKey}'");
    }
    using (var oldConn = Open(p, oldKey))
    {
        int code = ExpectSqliteError(() => Scalar(oldConn, "SELECT x FROM t"));
        Expect(code == SqliteNotADatabase, $"old key error code {code}");
    }
    using var newConn = Open(p, newKey);
    string v = Scalar(newConn, "SELECT x FROM t");
    Expect(v == "rk", $"new key value={v}");
    return "old key rejected; new key reads";
});

Test("S-09", "Temp store set to MEMORY (pragma only; temp-file bytes NOT scanned)", () =>
{
    using var c = Open(encPath, encKey);
    Exec(c, "PRAGMA temp_store = MEMORY");
    string v = Scalar(c, "PRAGMA temp_store");
    Expect(v == "2", $"temp_store={v}");
    return "temp_store=2 (MEMORY); temp files not inspected";
}, partial: true);

Test("S-10", "Durability: synchronous=FULL reads back as 2", () =>
{
    using var c = Open(encPath, encKey);
    Exec(c, "PRAGMA synchronous = FULL");
    string v = Scalar(c, "PRAGMA synchronous");
    Expect(v == "2", $"synchronous={v}");
    return "synchronous=2 (FULL)";
});

Test("S-11", "No licence gate: keyed round trip with no licence PRAGMA; no SQLITE_AUTH (23)", () =>
{
    using var c = Open(encPath, encKey);
    int code = 0;
    try { Scalar(c, "SELECT count(*) FROM docs"); }
    catch (SqliteException ex) { code = ex.SqliteErrorCode; }
    Expect(code != SqliteAuthorization, "SQLITE_AUTH observed");
    Expect(code == 0, $"unexpected error {code}");
    return "keyed read ok; no SQLITE_AUTH";
});

Test("S-12", "Licence record present in build manifest with SHA-256 per file", () =>
{
    var licences = manifest.GetProperty("licences").EnumerateArray().ToList();
    Expect(licences.Count > 0, "no licence entries");
    foreach (var l in licences)
    {
        Expect(l.TryGetProperty("sha256", out var h) && h.GetString()?.Length == 64, "licence entry missing sha256");
    }
    return string.Join(", ", licences.Select(l => $"{l.GetProperty("component").GetString()}:{l.GetProperty("file").GetString()}"));
});

// ---- B: encrypted backup and restore (local only) --------------------------------------------
string bkKey = RandomKey();
string bkSrc = Path.Combine(workDir, "bk-src.db");
string bkBackup = Path.Combine(workDir, "bk-backup.db");
string bkRestored = Path.Combine(workDir, "bk-restored.db");

Test("B-01", "Online backup of keyed database to keyed destination", () =>
{
    using var src = Open(bkSrc, bkKey);
    Exec(src, "PRAGMA journal_mode=WAL");
    Exec(src, "CREATE VIRTUAL TABLE docs USING fts5(body)");
    Exec(src, $"INSERT INTO docs(body) VALUES ('{Token} gamma')");
    using var dst = Open(bkBackup, bkKey);
    src.BackupDatabase(dst);
    return "backup written";
});

Test("B-02", "Backup file bytes do not contain the synthetic token", () =>
{
    Expect(File.Exists(bkBackup), "backup file missing");
    Expect(!FileContains(bkBackup, Token), "token visible in backup bytes");
    return $"backup bytes={FileLength(bkBackup)}; token absent";
});

Test("B-03", "Restore: copy backup, open with key, integrity_check ok, FTS5 MATCH", () =>
{
    File.Copy(bkBackup, bkRestored, overwrite: true);
    using var c = Open(bkRestored, bkKey);
    string integrity = Scalar(c, "PRAGMA integrity_check");
    Expect(integrity == "ok", $"integrity_check={integrity}");
    long n = Convert.ToInt64(Scalar(c, "SELECT count(*) FROM docs WHERE docs MATCH 'gamma'"), CultureInfo.InvariantCulture);
    Expect(n == 1, $"MATCH count {n}");
    return "integrity ok; MATCH count=1";
});

Test("B-04", "Backup with wrong key rejected", () =>
{
    using var c = Open(bkRestored, RandomKey());
    int code = ExpectSqliteError(() => Scalar(c, "SELECT count(*) FROM docs"));
    Expect(code == SqliteNotADatabase, $"error code {code}");
    return $"sqlite error code={code}";
});

// ---- D: dependency and native-collision checks -----------------------------------------------
Test("D-01", "No second native SQLite loaded (no bundle_e_sqlite3 or SourceGear build)", () =>
{
    var names = AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetName().Name ?? string.Empty)
        .Where(n => n.Contains("SQLitePCLRaw", StringComparison.OrdinalIgnoreCase)
                 || n.Contains("Microsoft.Data.Sqlite", StringComparison.OrdinalIgnoreCase)
                 || n.Contains("SourceGear", StringComparison.OrdinalIgnoreCase))
        .OrderBy(n => n, StringComparer.Ordinal)
        .ToList();
    Expect(!names.Any(n => n.Contains("SourceGear", StringComparison.OrdinalIgnoreCase)), "SourceGear assembly loaded");
    Expect(!names.Any(n => n.Contains("bundle", StringComparison.OrdinalIgnoreCase)), "bundle assembly loaded");
    Expect(LoadedE_sqlite3Modules().Count == 1, "more than one e_sqlite3 module loaded");
    return string.Join(", ", names);
});

// ---- Output ----------------------------------------------------------------------------------
int failures = results.Count(r => r.Status == "FAIL");
int partials = results.Count(r => r.Partial);
string summaryPath = Path.Combine(outDir, "summary.md");
var sb = new StringBuilder();
sb.AppendLine($"# D2-10 S0 spike results: {candidate}");
sb.AppendLine();
sb.AppendLine("NON-PRODUCTION. Synthetic data only. Evidence only for the CI run that produced this file.");
sb.AppendLine();
sb.AppendLine($"- DLL: `{dllPath}`");
sb.AppendLine($"- Passed: {results.Count(r => r.Status == "PASS")} / {results.Count}; failed: {failures}; partial: {partials}");
sb.AppendLine();
sb.AppendLine("| ID | Test | Status | Detail |");
sb.AppendLine("|---|---|---|---|");
foreach (var r in results)
{
    string status = r.Status + (r.Partial ? " (partial)" : string.Empty);
    sb.AppendLine($"| {r.Id} | {r.Name} | {status} | {r.Detail.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ")} |");
}
File.WriteAllText(summaryPath, sb.ToString());
// Hand-written JSON: reflection-based JsonSerializer.Serialize<T> trips the trim/AOT analyzers,
// which this repo treats as errors. The spike needs neither trimming nor AOT.
File.WriteAllText(Path.Combine(outDir, "results.json"), ResultsToJson(results));
Console.WriteLine(sb.ToString());
return failures == 0 ? 0 : 1;

// ==== helpers ================================================================================

void Test(string id, string name, Func<string> body, bool partial = false)
{
    try
    {
        string detail = body();
        results.Add(new Result(id, name, "PASS", detail, partial));
    }
    catch (Exception ex)
    {
        results.Add(new Result(id, name, "FAIL", $"{ex.GetType().Name}: {ex.Message}", partial));
    }
}

static void Expect(bool condition, string message)
{
    if (!condition) throw new SpikeAssertionException(message);
}

static int ExpectSqliteError(Func<string> action)
{
    try
    {
        action();
    }
    catch (SqliteException ex)
    {
        return ex.SqliteErrorCode;
    }
    throw new SpikeAssertionException("expected SqliteException, none thrown");
}

static Dictionary<string, string> ParseArgs(string[] argv)
{
    var map = new Dictionary<string, string>(StringComparer.Ordinal);
    for (int i = 0; i + 1 < argv.Length; i += 2)
    {
        if (!argv[i].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"expected --option, got {argv[i]}");
        map[argv[i][2..]] = argv[i + 1];
    }
    return map;
}

static string Required(Dictionary<string, string> map, string key)
{
    if (!map.TryGetValue(key, out var v) || string.IsNullOrWhiteSpace(v)) throw new ArgumentException($"missing --{key}");
    return v;
}

static SqliteConnection Open(string path, string? key = null)
{
    // Pooling disabled: a pooled, previously keyed connection must never answer a wrong-key or unkeyed check.
    var csb = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false };
    var c = new SqliteConnection(csb.ToString());
    c.Open();
    if (key is not null) Exec(c, $"PRAGMA key = '{key}'");
    return c;
}

static void Exec(SqliteConnection c, string sql)
{
    using var cmd = c.CreateCommand();
    cmd.CommandText = sql;
    cmd.ExecuteNonQuery();
}

static string Scalar(SqliteConnection c, string sql)
{
    using var cmd = c.CreateCommand();
    cmd.CommandText = sql;
    return cmd.ExecuteScalar()?.ToString() ?? string.Empty;
}

static string RandomKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

static string Sha256File(string path)
{
    using var fs = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(fs)).ToLowerInvariant();
}

static long FileLength(string path) => File.Exists(path) ? new FileInfo(path).Length : -1;

static bool FileContains(string path, string text)
{
    byte[] needle = Encoding.UTF8.GetBytes(text);
    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    using var ms = new MemoryStream();
    fs.CopyTo(ms);
    ReadOnlySpan<byte> haystack = ms.ToArray();
    return haystack.IndexOf(needle.AsSpan()) >= 0;
}

static string RunPython(string python, string script, params string[] args)
{
    var psi = new ProcessStartInfo(python)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    psi.ArgumentList.Add(script);
    foreach (var a in args) psi.ArgumentList.Add(a);
    using var p = Process.Start(psi) ?? throw new SpikeAssertionException("could not start python");
    string stdout = p.StandardOutput.ReadToEnd().Trim();
    string stderr = p.StandardError.ReadToEnd().Trim();
    p.WaitForExit();
    Expect(p.ExitCode == 0, $"python exit {p.ExitCode}: {stdout} {stderr}");
    return stdout;
}

static List<string> LoadedE_sqlite3Modules()
{
    return Process.GetCurrentProcess().Modules.Cast<ProcessModule>()
        .Where(m => string.Equals(Path.GetFileName(m.FileName), "e_sqlite3.dll", StringComparison.OrdinalIgnoreCase))
        .Select(m => m.FileName)
        .ToList();
}

static string ResultsToJson(List<Result> items)
{
    var sb = new StringBuilder();
    sb.Append("[\n");
    for (int i = 0; i < items.Count; i++)
    {
        var r = items[i];
        sb.Append("  {\"Id\": ").Append(JsonStr(r.Id))
          .Append(", \"Name\": ").Append(JsonStr(r.Name))
          .Append(", \"Status\": ").Append(JsonStr(r.Status))
          .Append(", \"Detail\": ").Append(JsonStr(r.Detail))
          .Append(", \"Partial\": ").Append(r.Partial ? "true" : "false")
          .Append('}');
        sb.Append(i + 1 < items.Count ? ",\n" : "\n");
    }
    sb.Append("]\n");
    return sb.ToString();
}

static string JsonStr(string value)
{
    var sb = new StringBuilder(value.Length + 2).Append('"');
    foreach (char ch in value)
    {
        switch (ch)
        {
            case '"': sb.Append("\\\""); break;
            case '\\': sb.Append("\\\\"); break;
            case '\n': sb.Append("\\n"); break;
            case '\r': sb.Append("\\r"); break;
            case '\t': sb.Append("\\t"); break;
            default:
                if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(ch);
                break;
        }
    }
    return sb.Append('"').ToString();
}

internal sealed record Result(string Id, string Name, string Status, string Detail, bool Partial);

internal sealed class SpikeAssertionException(string message) : Exception(message);
