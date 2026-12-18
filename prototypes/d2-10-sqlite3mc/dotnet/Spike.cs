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
#:package SQLitePCLRaw.provider.e_sqlcipher@2.1.11
#:package SQLitePCLRaw.provider.e_sqlite3mc@2.1.11

using System.Collections.Concurrent;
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
// Microsoft.Data.Sqlite classifies encryption support by SQLitePCLRaw's provider library name.
// `e_sqlite3` is intentionally classified as unencrypted; expose each candidate under its actual
// provider identity while resolving that import to the isolated, self-built e_sqlite3.dll.
string providerLibraryName = candidate switch
{
    "sqlcipher" => "e_sqlcipher",
    "sqlite3mc" => "e_sqlite3mc",
    _ => throw new ArgumentException($"unsupported candidate: {candidate}"),
};
ISQLite3Provider provider = candidate switch
{
    "sqlcipher" => new SQLite3Provider_e_sqlcipher(),
    "sqlite3mc" => new SQLite3Provider_e_sqlite3mc(),
    _ => throw new ArgumentException($"unsupported candidate: {candidate}"),
};
nint nativeHandle = 0;
NativeLibrary.SetDllImportResolver(provider.GetType().Assembly, (name, _, _) =>
{
    if (!string.Equals(name, providerLibraryName, StringComparison.Ordinal)) return 0;
    nativeHandle = NativeLibrary.Load(dllPath);
    return nativeHandle;
});
raw.SetProvider(provider);

// ---- P: provenance ---------------------------------------------------------------------------
Test("P-01", "Native DLL SHA-256 equals the build manifest", () =>
{
    string actual = Sha256File(dllPath);
    string expected = manifest.GetProperty("dll_sha256").GetString() ?? string.Empty;
    Expect(string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase), $"sha256 {actual} != manifest {expected}");
    return $"sha256={actual}";
});

Test("S-02", "Candidate DLL is the only e_sqlite3.dll module loaded; SQLite version reported", () =>
{
    using var c = Open(":memory:");
    string version = Scalar(c, "SELECT sqlite_version()");
    var modules = LoadedE_sqlite3Modules();
    Expect(modules.Count == 1, $"expected 1 e_sqlite3.dll module, found {modules.Count}: {string.Join("; ", modules)}");
    Expect(string.Equals(modules[0], dllPath, StringComparison.OrdinalIgnoreCase), $"loaded {modules[0]} != {dllPath}");
    return $"sqlite_version={version}; module={modules[0]}; provider={providerLibraryName}";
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
    string connectionString = $"Data Source={p};Password={key};Pooling=False";
    using (var c = new SqliteConnection(connectionString))
    {
        c.Open();
        Exec(c, "CREATE TABLE t(x)");
        Exec(c, "INSERT INTO t VALUES ('ok')");
    }
    using var r = new SqliteConnection(connectionString);
    r.Open();
    string v = Scalar(r, "SELECT x FROM t");
    Expect(v == "ok", $"value={v}");
    return "Password= create + reopen + readback ok";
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

Test("S-09", "Temp store MEMORY is configured; file-level scan is performed separately in S-09b", () =>
{
    using var c = Open(encPath, encKey);
    Exec(c, "PRAGMA temp_store = MEMORY");
    string v = Scalar(c, "PRAGMA temp_store");
    Expect(v == "2", $"temp_store={v}");
    return "temp_store=2 (MEMORY); byte-level evidence is recorded by S-09b";
});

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

// ---- W: guarded PRAGMA-key wrapper, tested separately from the Password= connection-string path. ----
string wKey1 = RandomKey();
string wKey2 = RandomKey();
string wPath = Path.Combine(workDir, "w-guarded.db");

Test("W-01", "Guarded open: create, write, reopen with the same key, read back", () =>
{
    using (var c = OpenGuarded(wPath, wKey1, createNew: true))
    {
        Exec(c, "CREATE TABLE t(x)");
        Exec(c, "INSERT INTO t VALUES ('guard-ok')");
    }
    using var r = OpenGuarded(wPath, wKey1, createNew: false);
    Expect(Scalar(r, "SELECT x FROM t") == "guard-ok", "readback mismatch");
    return "create + reopen + readback ok";
});

Test("W-02", "Guarded open: wrong key refused; exception has no key material, no SQL, no inner exception", () =>
{
    var ex = ExpectGuardedFailure(() => OpenGuarded(wPath, wKey2, createNew: false));
    string text = ex.ToString();
    Expect(!text.Contains(wKey1, StringComparison.Ordinal) && !text.Contains(wKey2, StringComparison.Ordinal), "key material in exception text");
    Expect(ex.InnerException is null, "exception carries an inner exception");
    Expect(ex.SqliteCode == SqliteNotADatabase, $"sqlite code {ex.SqliteCode}");
    return $"refused with sqlite code {ex.SqliteCode}; no key material; no inner exception";
});

Test("W-03", "Guarded open: missing database refused when createNew=false; no file created", () =>
{
    string p = Path.Combine(workDir, "w-missing.db");
    ExpectGuardedFailure(() => OpenGuarded(p, wKey1, createNew: false));
    Expect(!AnySidecarExists(p), "a database file was created");
    return "refused; no file created";
});

Test("W-04", "Guarded open: createNew over an existing file refused; file bytes unchanged", () =>
{
    string before = Sha256File(wPath);
    ExpectGuardedFailure(() => OpenGuarded(wPath, wKey2, createNew: true));
    Expect(Sha256File(wPath) == before, "existing database modified by refused create");
    return "refused; sha256 unchanged";
});

Test("W-05", "Guarded create: new file has no plaintext SQLite header and no plaintext marker", () =>
{
    string p = Path.Combine(workDir, "w-new.db");
    const string marker = "GUARD-MARKER-9C1E";
    using (var c = OpenGuarded(p, RandomKey(), createNew: true))
    {
        Exec(c, "PRAGMA journal_mode = WAL");
        Exec(c, "CREATE TABLE t(x)");
        Exec(c, $"INSERT INTO t VALUES ('{marker}')");
        Exec(c, "PRAGMA wal_checkpoint(TRUNCATE)");
    }
    byte[] head = ReadHead(p, 16);
    byte[] plainHeader = Encoding.ASCII.GetBytes("SQLite format 3\0");
    Expect(!head.AsSpan().SequenceEqual(plainHeader), "plaintext SQLite header present");
    Expect(!FileContains(p, marker), "marker visible in file bytes");
    return "no plaintext header; marker absent";
});

Test("W-06", "Guarded file: a raw unkeyed connection cannot read it", () =>
{
    using var raw = Open(wPath);
    int code = ExpectSqliteError(() => Scalar(raw, "SELECT count(*) FROM t"));
    Expect(code == SqliteNotADatabase, $"code {code}");
    return $"raw open rejected with sqlite code {code}";
});

Test("W-07", "Guarded open: alternating right and wrong keys never grant access or poison later opens", () =>
{
    for (int i = 0; i < 5; i++)
    {
        using (var ok = OpenGuarded(wPath, wKey1, createNew: false))
        {
            Expect(Scalar(ok, "SELECT count(*) FROM t") == "1", "row count mismatch");
        }
        ExpectGuardedFailure(() => OpenGuarded(wPath, wKey2, createNew: false));
    }
    return "5 cycles: correct key read ok; wrong key refused every time";
});

Test("W-08", "Guarded open: empty key refused before any file is touched", () =>
{
    string p = Path.Combine(workDir, "w-emptykey.db");
    ExpectGuardedFailure(() => OpenGuarded(p, "", createNew: true));
    Expect(!AnySidecarExists(p), "file created with empty key");
    return "refused; nothing created";
});

Test("W-09", "Guarded open: managed console output contains no key material during a wrong-key attempt", () =>
{
    var originalOut = Console.Out;
    var originalErr = Console.Error;
    var captured = new StringWriter();
    Console.SetOut(captured);
    Console.SetError(captured);
    try
    {
        ExpectGuardedFailure(() => OpenGuarded(wPath, wKey2, createNew: false));
    }
    finally
    {
        Console.SetOut(originalOut);
        Console.SetError(originalErr);
    }
    string text = captured.ToString();
    Expect(!text.Contains(wKey1, StringComparison.Ordinal) && !text.Contains(wKey2, StringComparison.Ordinal), "key material in managed console output");
    return $"managed console output {text.Length} chars, no key material";
});

Test("W-10", "Pooling probe: a reused native connection cannot grant access with a wrong key", () =>
{
    string p = Path.Combine(workDir, "w-pooling.db");
    string rightKey = RandomKey();
    string wrongKey = RandomKey();
    using (var create = OpenGuarded(p, rightKey, createNew: true))
    {
        Exec(create, "CREATE TABLE t(x)");
        Exec(create, "INSERT INTO t VALUES ('pool-ok')");
    }

    SqliteConnection.ClearAllPools();
    try
    {
        using (var right = OpenWithPooling(p, rightKey))
        {
            Expect(Scalar(right, "SELECT x FROM t") == "pool-ok", "initial pooled correct-key read failed");
        }

        // Key material is deliberately absent from the connection string. Microsoft.Data.Sqlite's
        // pool groups are keyed by connection string, so this repeats the same pool identity while
        // changing only the post-open PRAGMA key; a retained native handle must not grant access.
        int wrongKeyError = -1;
        bool wrongKeyGrantedAccess = false;
        try
        {
            using var wrong = OpenWithPooling(p, wrongKey);
            try
            {
                _ = Scalar(wrong, "SELECT x FROM t");
                wrongKeyGrantedAccess = true;
            }
            catch (SqliteException ex)
            {
                wrongKeyError = ex.SqliteErrorCode;
            }
        }
        catch (SqliteException ex)
        {
            wrongKeyError = ex.SqliteErrorCode;
        }

        using (var recovered = OpenWithPooling(p, rightKey))
        {
            Expect(Scalar(recovered, "SELECT x FROM t") == "pool-ok", "correct key failed after pooled wrong-key attempt");
        }
        Expect(!wrongKeyGrantedAccess, "Pooling=True retained a keyed native handle and granted a wrong-key read");
        return $"Pooling=True probe refused the wrong-key access (sqlite code {wrongKeyError}); correct-key access recovered";
    }
    finally
    {
        SqliteConnection.ClearAllPools();
    }
});

Test("W-11", "Native stderr probe: wrong-key diagnostics do not contain either key", () =>
{
    string script = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fixture))!, "native_wrong_key_probe.py");
    var output = RunPythonCapture(python, script, wKey2, dllPath, wPath);
    Expect(output.ExitCode == 0, $"native wrong-key probe did not reject access (exit {output.ExitCode})");
    string captured = output.StandardOutput + output.StandardError;
    Expect(!captured.Contains(wKey1, StringComparison.Ordinal) && !captured.Contains(wKey2, StringComparison.Ordinal), "key material appeared in child stdout/stderr");
    return $"isolated child rejected wrong key; stdout={output.StandardOutput.Length} chars, native stderr={output.StandardError.Length} chars; neither key present";
});

// ---- S-09: scan every observed database, sidecar, journal and temp file; unreadable files are inconclusive. ----
string tmpRoot = Path.Combine(workDir, "s09-tmp");

Test("S-09a", "Temp FILE: sorter spill files observed mid-query contain no plaintext", () =>
{
    string token = "S09A-PLAINTEXT-MARK";
    string dir = Path.Combine(tmpRoot, "a");
    string dbPath = Path.Combine(workDir, "s09a.db");
    using var c = OpenGuarded(dbPath, RandomKey(), createNew: true);
    Exec(c, "PRAGMA temp_store = FILE");
    Exec(c, "PRAGMA cache_size = -64");
    Exec(c, "CREATE TABLE big(id INTEGER PRIMARY KEY, body TEXT)");
    BulkInsert(c, "big", 60000, token, ownTransaction: true);
    List<FileObservation>? seen = null;
    WithTempDir(dir, () =>
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT body FROM big ORDER BY body";
        using var rd = cmd.ExecuteReader();
        Expect(rd.Read(), "no rows returned");
        seen = ScanTree(dir, token);
    });
    List<FileObservation> observed = seen ?? new List<FileObservation>();
    if (observed.Count == 0) throw new InconclusiveException("no temp files observed; the sorter did not spill");
    ExpectAllReadable(observed, "sorter temp");
    Expect(!observed.Any(f => f.HasToken), "plaintext token found in temp files: " + Describe(observed));
    return "observed mid-query: " + Describe(observed);
});

Test("S-09b", "Temp MEMORY: any temp files observed mid-query contain no plaintext", () =>
{
    string token = "S09B-PLAINTEXT-MARK";
    string dir = Path.Combine(tmpRoot, "b");
    string dbPath = Path.Combine(workDir, "s09b.db");
    using var c = OpenGuarded(dbPath, RandomKey(), createNew: true);
    Exec(c, "PRAGMA temp_store = MEMORY");
    Exec(c, "PRAGMA cache_size = -64");
    Exec(c, "CREATE TABLE big(id INTEGER PRIMARY KEY, body TEXT)");
    BulkInsert(c, "big", 60000, token, ownTransaction: true);
    List<FileObservation>? seen = null;
    WithTempDir(dir, () =>
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT body FROM big ORDER BY body";
        using var rd = cmd.ExecuteReader();
        Expect(rd.Read(), "no rows returned");
        seen = ScanTree(dir, token);
    });
    List<FileObservation> observed = seen ?? new List<FileObservation>();
    ExpectAllReadable(observed, "temp_store=MEMORY");
    Expect(!observed.Any(f => f.HasToken), "plaintext token found in temp files: " + Describe(observed));
    return "observed mid-query: " + Describe(observed);
});

Test("S-09c", "Rollback journal and database file mid-transaction (cache spill): no plaintext", () =>
{
    string token = "S09C-PLAINTEXT-MARK";
    string dbPath = Path.Combine(workDir, "s09c.db");
    string journalPath = dbPath + "-journal";
    using var c = OpenGuarded(dbPath, RandomKey(), createNew: true);
    Exec(c, "PRAGMA journal_mode = DELETE");
    Exec(c, "PRAGMA cache_size = -64");
    Exec(c, "CREATE TABLE j(id INTEGER PRIMARY KEY, body TEXT)");
    Exec(c, "BEGIN");
    BulkInsert(c, "j", 20000, token, ownTransaction: false);
    if (!File.Exists(journalPath) || new FileInfo(journalPath).Length == 0)
    {
        throw new InconclusiveException("no rollback journal observed mid-transaction");
    }
    var observed = new List<FileObservation> { Observe(journalPath, token), Observe(dbPath, token) };
    Exec(c, "ROLLBACK");
    ExpectAllReadable(observed, "rollback-journal");
    Expect(!observed.Any(f => f.HasToken), "plaintext in: " + Describe(observed));
    return "mid-transaction: " + Describe(observed) + "; rolled back";
});

Test("S-09d", "WAL and SHM during uncheckpointed writes: no plaintext", () =>
{
    string token = "S09D-PLAINTEXT-MARK";
    string dbPath = Path.Combine(workDir, "s09d.db");
    using var c = OpenGuarded(dbPath, RandomKey(), createNew: true);
    Exec(c, "PRAGMA journal_mode = WAL");
    Exec(c, "PRAGMA wal_autocheckpoint = 0");
    Exec(c, "CREATE TABLE w(id INTEGER PRIMARY KEY, body TEXT)");
    BulkInsert(c, "w", 5000, token, ownTransaction: true);
    string wal = dbPath + "-wal";
    if (!File.Exists(wal) || new FileInfo(wal).Length == 0)
    {
        throw new InconclusiveException("no WAL observed");
    }
    string shm = dbPath + "-shm";
    if (!File.Exists(shm) || new FileInfo(shm).Length == 0)
    {
        throw new InconclusiveException("no non-empty SHM file observed");
    }
    var observed = new List<FileObservation> { Observe(wal, token), Observe(shm, token), Observe(dbPath, token) };
    ExpectAllReadable(observed, "WAL/SHM/database");
    Expect(!observed.Any(f => f.HasToken), "plaintext in: " + Describe(observed));
    return "uncheckpointed: " + Describe(observed);
});

Test("S-09e", "Online backup: files in the backup directory after the operation contain no plaintext (post-operation only)", () =>
{
    string token = "S09E-PLAINTEXT-MARK";
    string dir = Path.Combine(workDir, "s09e");
    Directory.CreateDirectory(dir);
    string key = RandomKey();
    string srcPath = Path.Combine(dir, "src.db");
    string dstPath = Path.Combine(dir, "dst.db");
    using (var src = OpenGuarded(srcPath, key, createNew: true))
    {
        Exec(src, "CREATE TABLE t(body TEXT)");
        BulkInsert(src, "t", 5000, token, ownTransaction: true);
    }
    using (var src = OpenGuarded(srcPath, key, createNew: false))
    using (var dst = OpenGuarded(dstPath, key, createNew: true))
    {
        src.BackupDatabase(dst);
    }
    var files = ScanTree(dir, token);
    if (files.Count == 0) throw new InconclusiveException("backup directory had no files to scan");
    ExpectAllReadable(files, "post-backup");
    Expect(!files.Any(f => f.HasToken), "plaintext in backup directory: " + Describe(files));
    return "post-operation files: " + Describe(files) + ". In-flight coverage is S-09g.";
});

Test("S-09f", "Concurrent sorts on two keyed connections: temp files observed during overlap contain no plaintext", () =>
{
    string token = "S09F-PLAINTEXT-MARK";
    string dir = Path.Combine(tmpRoot, "f");
    string pathA = Path.Combine(workDir, "s09f-a.db");
    string pathB = Path.Combine(workDir, "s09f-b.db");
    string keyA = RandomKey();
    string keyB = RandomKey();
    using (var ca = OpenGuarded(pathA, keyA, createNew: true))
    {
        Exec(ca, "CREATE TABLE big(id INTEGER PRIMARY KEY, body TEXT)");
        BulkInsert(ca, "big", 40000, token, ownTransaction: true);
    }
    using (var cb = OpenGuarded(pathB, keyB, createNew: true))
    {
        Exec(cb, "CREATE TABLE big(id INTEGER PRIMARY KEY, body TEXT)");
        BulkInsert(cb, "big", 40000, token, ownTransaction: true);
    }
    var seen = new List<FileObservation>();
    var seenLock = new object();
    WithTempDir(dir, () =>
    {
        var t1 = Task.Run(() => SortAll(pathA, keyA));
        var t2 = Task.Run(() => SortAll(pathB, keyB));
        while (!(t1.IsCompleted && t2.IsCompleted))
        {
            var snap = ScanTree(dir, token);
            lock (seenLock) seen.AddRange(snap);
            Thread.Sleep(10);
        }
        Task.WaitAll(t1, t2);
    });
    var unique = seen.GroupBy(f => f.Path, StringComparer.Ordinal)
        .Select(g => new FileObservation(g.Key, g.Max(x => x.Size), g.Any(x => x.HasToken), g.Any(x => x.Readable)))
        .ToList();
    if (unique.Count == 0) throw new InconclusiveException("no temp files observed during overlap");
    ExpectAllReadable(unique, "concurrent-sort temp");
    Expect(!unique.Any(f => f.HasToken), "plaintext token in temp files: " + Describe(unique));
    return $"overlapping sorts; {unique.Count} distinct temp files observed: " + Describe(unique);
});

Test("S-09g", "Online backup in progress: scan every observed destination, sidecar and temporary file", () =>
{
    const string token = "S09G-PLAINTEXT-MARK";
    string dir = Path.Combine(workDir, "s09g");
    Directory.CreateDirectory(dir);
    string key = RandomKey();
    string srcPath = Path.Combine(dir, "src.db");
    string dstPath = Path.Combine(dir, "dst.db");
    using (var source = OpenGuarded(srcPath, key, createNew: true))
    {
        CreateLargeBackupPayloads(source, token, 16_384, 2_048);
    }
    using (var destination = OpenGuarded(dstPath, key, createNew: true))
    {
        Exec(destination, "CREATE TABLE prior(value TEXT)");
        Exec(destination, "INSERT INTO prior VALUES ('prior-state')");
    }

    var observed = new ConcurrentDictionary<string, FileObservation>(StringComparer.OrdinalIgnoreCase);
    var inFlightObserved = new ConcurrentDictionary<string, FileObservation>(StringComparer.OrdinalIgnoreCase);
    var eventPaths = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
    int watcherErrors = 0;
    int completeInFlightScans = 0;
    long elapsedMilliseconds = 0;
    WithTempDir(dir, () =>
    {
        using var source = OpenGuarded(srcPath, key, createNew: false);
        using var destination = OpenGuarded(dstPath, key, createNew: false);
        using var watcher = new FileSystemWatcher(dir)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName,
            InternalBufferSize = 64 * 1024,
        };
        watcher.Created += (_, e) => eventPaths.TryAdd(e.FullPath, 0);
        watcher.Renamed += (_, e) => eventPaths.TryAdd(e.FullPath, 0);
        watcher.Error += (_, _) => Interlocked.Exchange(ref watcherErrors, 1);
        watcher.EnableRaisingEvents = true;

        var timer = Stopwatch.StartNew();
        var backup = Task.Run(() => source.BackupDatabase(destination));
        while (!backup.IsCompleted)
        {
            bool runningBeforeScan = !backup.IsCompleted;
            var snapshot = ScanTree(dir, token);
            foreach (var file in snapshot)
            {
                observed.AddOrUpdate(file.Path, file, (_, prior) => MergeObservation(prior, file));
            }
            if (runningBeforeScan && !backup.IsCompleted)
            {
                Interlocked.Increment(ref completeInFlightScans);
                foreach (var file in snapshot)
                {
                    inFlightObserved.AddOrUpdate(file.Path, file, (_, prior) => MergeObservation(prior, file));
                }
            }
            Thread.Sleep(2);
        }
        backup.GetAwaiter().GetResult();
        timer.Stop();
        elapsedMilliseconds = timer.ElapsedMilliseconds;
        Thread.Sleep(20); // allow queued file-system notifications to drain before disabling the watcher
        watcher.EnableRaisingEvents = false;

        foreach (string path in eventPaths.Keys)
        {
            if (Directory.Exists(path)) continue;
            var file = ObserveTreePath(dir, path, token);
            observed.AddOrUpdate(file.Path, file, (_, prior) => MergeObservation(prior, file));
        }
        foreach (var file in ScanTree(dir, token))
        {
            observed.AddOrUpdate(file.Path, file, (_, prior) => MergeObservation(prior, file));
        }
    });

    if (watcherErrors != 0) throw new InconclusiveException("FileSystemWatcher overflow/error; not every in-flight path can be trusted");
    if (completeInFlightScans == 0) throw new InconclusiveException("backup completed before a complete in-flight file scan");
    var inFlightFiles = inFlightObserved.Values.OrderBy(f => f.Path, StringComparer.Ordinal).ToList();
    ExpectAllReadable(inFlightFiles, "in-flight backup");
    var missedEvents = eventPaths.Keys
        .Where(path => !Directory.Exists(path))
        .Select(path => Path.GetRelativePath(dir, path))
        .Where(relative => !inFlightObserved.ContainsKey(relative))
        .ToList();
    if (missedEvents.Count > 0)
    {
        throw new InconclusiveException("filesystem-observed files were not byte-scanned while backup was active: " + string.Join(", ", missedEvents));
    }
    if (!inFlightFiles.Any(f => string.Equals(f.Path, "dst.db", StringComparison.OrdinalIgnoreCase) && f.Readable))
    {
        throw new InconclusiveException("destination database was not read during the backup window");
    }
    var unique = observed.Values.OrderBy(f => f.Path, StringComparer.Ordinal).ToList();
    ExpectAllReadable(unique, "backup-in-progress");
    Expect(!unique.Any(f => f.HasToken), "plaintext token in backup files: " + Describe(unique));
    int tempFiles = unique.Count(f => Path.GetFileName(f.Path).StartsWith("etilqs_", StringComparison.OrdinalIgnoreCase)
                                      || f.Path.Contains(".tmp", StringComparison.OrdinalIgnoreCase));
    return $"duration={elapsedMilliseconds} ms; in-flight scans={completeInFlightScans}; filesystem paths={eventPaths.Count}; temp-like files={tempFiles}; " + Describe(unique);
});

// ---- R: process-kill recovery tests. These do not emulate loss of machine power. ----
string rDb = Path.Combine(workDir, "r-crash.db");
string rKey = RandomKey();
string rProgress = Path.Combine(workDir, "r-progress.txt");
string childScript = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fixture))!, "crash_child.py");
string rBackup = Path.Combine(workDir, "r-backup.db");
string rRestored = Path.Combine(workDir, "r-restored.db");
long rRowsAfterFirstCycle = 0;
long rBackupRows = -1;

Test("R-01", "Kill mid-transaction (uncommitted batch open): recovery keeps exactly the committed rows; wrong key does not modify files", () =>
{
    long batches = RunCrashCycle(python, childScript, dllPath, rDb, rKey, rProgress, 40,
        text => text.Contains("OPEN_TXN", StringComparison.Ordinal));
    rRowsAfterFirstCycle = batches * 50;
    long walBefore = File.Exists(rDb + "-wal") ? new FileInfo(rDb + "-wal").Length : -1;
    string dbHashBefore = Sha256File(rDb);
    string walHashBefore = File.Exists(rDb + "-wal") ? Sha256File(rDb + "-wal") : "none";
    ExpectGuardedFailure(() => OpenGuarded(rDb, RandomKey(), createNew: false));
    Expect(Sha256File(rDb) == dbHashBefore, "wrong-key attempt modified the database file");
    string walHashAfter = File.Exists(rDb + "-wal") ? Sha256File(rDb + "-wal") : "none";
    Expect(walHashAfter == walHashBefore, "wrong-key attempt modified the WAL file");
    using var c = OpenGuarded(rDb, rKey, createNew: false);
    Expect(Scalar(c, "PRAGMA integrity_check") == "ok", "integrity_check not ok after recovery");
    long n = CountRows(c);
    Expect(n == rRowsAfterFirstCycle, $"rows {n} != committed {rRowsAfterFirstCycle}");
    return $"WAL before recovery {walBefore} B; wrong key refused, db and wal sha256 unchanged; integrity ok; rows {n} = {batches} committed batches; open batch absent";
});

Test("R-02", "Kill during the commit loop (timing unknown): rows are whole batches within one batch of the last reported commit", () =>
{
    string db2 = Path.Combine(workDir, "r-crash-loop.db");
    string key2 = RandomKey();
    string prog2 = Path.Combine(workDir, "r-progress-loop.txt");
    long reported = RunCrashCycle(python, childScript, dllPath, db2, key2, prog2, 100000,
        text => CountCommitLines(text) >= 5);
    using var c = OpenGuarded(db2, key2, createNew: false);
    Expect(Scalar(c, "PRAGMA integrity_check") == "ok", "integrity_check not ok after recovery");
    long n = CountRows(c);
    Expect(n % 50 == 0, $"rows {n} is not a whole number of batches");
    Expect(n >= 50 * reported && n <= 50 * (reported + 1), $"rows {n} outside [{50 * reported}, {50 * (reported + 1)}] for reported {reported}");
    return $"killed with {reported} batches reported; recovered rows {n} (= {n / 50} whole batches); integrity ok";
});

Test("R-03", "Backup after recovery is consistent (integrity ok, row count equal)", () =>
{
    using (var src = OpenGuarded(rDb, rKey, createNew: false))
    using (var dst = OpenGuarded(rBackup, rKey, createNew: true))
    {
        src.BackupDatabase(dst);
    }
    using var v = OpenGuarded(rBackup, rKey, createNew: false);
    Expect(Scalar(v, "PRAGMA integrity_check") == "ok", "backup integrity_check not ok");
    rBackupRows = CountRows(v);
    Expect(rBackupRows == rRowsAfterFirstCycle, $"backup rows {rBackupRows} != {rRowsAfterFirstCycle}");
    return $"backup integrity ok; rows {rBackupRows} equal to source";
});

Test("R-04", "Restore: a copy of the backup opens with the key, integrity ok, row count equal", () =>
{
    Expect(rBackupRows >= 0, "R-03 did not produce a backup");
    File.Copy(rBackup, rRestored, overwrite: true);
    using var r = OpenGuarded(rRestored, rKey, createNew: false);
    Expect(Scalar(r, "PRAGMA integrity_check") == "ok", "restored integrity_check not ok");
    long n = CountRows(r);
    Expect(n == rBackupRows, $"restored rows {n} != backup rows {rBackupRows}");
    return $"restored integrity ok; rows {n}";
});

Test("R-05", "Second crash cycle on the recovered database resumes with exact counts", () =>
{
    long before;
    using (var pre = OpenGuarded(rDb, rKey, createNew: false)) before = CountRows(pre);
    long batches = RunCrashCycle(python, childScript, dllPath, rDb, rKey, rProgress, 20,
        text => text.Contains("OPEN_TXN", StringComparison.Ordinal));
    using var c = OpenGuarded(rDb, rKey, createNew: false);
    Expect(Scalar(c, "PRAGMA integrity_check") == "ok", "integrity_check not ok after second recovery");
    long n = CountRows(c);
    Expect(n == before + batches * 50, $"rows {n} != {before} + {batches * 50}");
    return $"before {before}; second cycle {batches} batches; after recovery {n}; open batch absent";
});

Test("R-06", "Rollback: an aborted transaction leaves the committed state unchanged", () =>
{
    using var c = OpenGuarded(rDb, rKey, createNew: false);
    long before = CountRows(c);
    Exec(c, "BEGIN");
    Exec(c, "INSERT INTO log(body) VALUES ('rollback-probe')");
    Exec(c, "ROLLBACK");
    long after = CountRows(c);
    Expect(after == before, $"rows changed by rollback: {before} -> {after}");
    return $"rows {before} unchanged after rollback";
});

Test("R-07", "Wrong-key stage diagnosis: which step changes the database or WAL bytes (raw connection, no wrapper)", () =>
{
    string db7 = Path.Combine(workDir, "r-stage.db");
    string walPath = db7 + "-wal";
    string key7 = RandomKey();
    string wrong7 = RandomKey();
    RunCrashCycle(python, childScript, dllPath, db7, key7, Path.Combine(workDir, "r-stage-progress.txt"), 10,
        t => t.Contains("OPEN_TXN", StringComparison.Ordinal));
    string snapshot = Path.Combine(workDir, "r-stage-before.bin");
    File.Copy(db7, snapshot, overwrite: true);
    string Fp() => $"db={FileHashOrNone(db7)} wal={FileHashOrNone(walPath)}";
    string initial = Fp();
    var steps = new List<(string Stage, string Fingerprint)>();
    using (var raw = Open(db7))
    {
        steps.Add(("after open (no key)", Fp()));
        Exec(raw, "PRAGMA key = " + SqlQuote(wrong7));
        steps.Add(("after wrong PRAGMA key", Fp()));
        try
        {
            Scalar(raw, "SELECT count(*) FROM log");
            steps.Add(("read unexpectedly succeeded", Fp()));
        }
        catch (SqliteException ex)
        {
            steps.Add(($"after failed read (sqlite {ex.SqliteErrorCode}), connection still open", Fp()));
        }
    }
    steps.Add(("after dispose", Fp()));
    var firstChange = steps.FirstOrDefault(st => st.Fingerprint != initial);
    string trace = string.Join(" | ", steps.Select(st => st.Stage + ": " + (st.Fingerprint == initial ? "unchanged" : "CHANGED")));
    // Integrity after the wrong-key session, checked with the correct key (information, and part of the verdict).
    string afterCorrectKey;
    try
    {
        using var ok = OpenGuarded(db7, key7, createNew: false);
        afterCorrectKey = $"correct-key reopen: integrity_check={Scalar(ok, "PRAGMA integrity_check")}, rows={CountRows(ok)}";
    }
    catch (Exception openEx)
    {
        afterCorrectKey = "correct-key reopen FAILED: " + openEx.GetType().Name;
    }
    if (firstChange.Stage is not null)
    {
        throw new SpikeAssertionException($"first change at '{firstChange.Stage}'; {ByteDiff(snapshot, db7)}; {afterCorrectKey}; trace: {trace}");
    }
    if (!afterCorrectKey.Contains("integrity_check=ok", StringComparison.Ordinal))
    {
        throw new SpikeAssertionException($"no change in bytes, but {afterCorrectKey}");
    }
    return $"no change at any step: {trace}; {afterCorrectKey}";
});

Test("R-08", "Control for R-07: same sequence with the CORRECT key; does closing a correctly keyed session change the files?", () =>
{
    string db8 = Path.Combine(workDir, "r-control.db");
    string walPath8 = db8 + "-wal";
    string key8 = RandomKey();
    RunCrashCycle(python, childScript, dllPath, db8, key8, Path.Combine(workDir, "r-control-progress.txt"), 10,
        t => t.Contains("OPEN_TXN", StringComparison.Ordinal));
    string snapshot8 = Path.Combine(workDir, "r-control-before.bin");
    File.Copy(db8, snapshot8, overwrite: true);
    string Fp8() => $"db={FileHashOrNone(db8)} wal={FileHashOrNone(walPath8)}";
    string initial8 = Fp8();
    string afterOpen8;
    using (var good = OpenGuarded(db8, key8, createNew: false))
    {
        afterOpen8 = "correct-key read ok, rows " + CountRows(good);
    }
    string afterDispose8 = Fp8();
    bool changed8 = afterDispose8 != initial8;
    string diag8 = changed8 ? ByteDiff(snapshot8, db8) : "no change";
    return $"correct-key session: {afterOpen8}; bytes after dispose: {(changed8 ? "CHANGED" : "unchanged")}; {diag8}";
});

Test("R-09", "Kill an incremental backup mid-copy; reopen, recover, and restore a complete database", () =>
{
    const int payloadRows = 16_384;
    const string token = "R09-BACKUP-PLAINTEXT-MARK";
    string dir = Path.Combine(workDir, "r09-interrupted-backup");
    Directory.CreateDirectory(dir);
    string key = RandomKey();
    string sourcePath = Path.Combine(dir, "source.db");
    string destinationPath = Path.Combine(dir, "destination.db");
    string restoredPath = Path.Combine(dir, "restored.db");
    string progressPath = Path.Combine(dir, "backup-progress.txt");
    string backupChild = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fixture))!, "backup_crash_child.py");

    using (var source = OpenGuarded(sourcePath, key, createNew: true))
    {
        Exec(source, "PRAGMA journal_mode = DELETE");
        CreateLargeBackupPayloads(source, token, payloadRows, 2_048);
    }
    using (var destination = OpenGuarded(destinationPath, key, createNew: true))
    {
        Exec(destination, "PRAGMA journal_mode = DELETE");
        Exec(destination, "CREATE TABLE prior(value TEXT)");
        Exec(destination, "INSERT INTO prior VALUES ('prior-state')");
    }

    int copiedPages = RunInterruptedBackup(python, backupChild, dllPath, sourcePath, destinationPath, key, progressPath, targetPages: 16);
    var interruptedFiles = ScanTree(dir, token);
    ExpectAllReadable(interruptedFiles, "interrupted-backup");
    Expect(!interruptedFiles.Any(f => f.HasToken), "plaintext token in interrupted-backup files: " + Describe(interruptedFiles));

    long sourceRows;
    using (var source = OpenGuarded(sourcePath, key, createNew: false))
    {
        Expect(Scalar(source, "PRAGMA integrity_check") == "ok", "source integrity failed after backup process kill");
        sourceRows = Convert.ToInt64(Scalar(source, "SELECT count(*) FROM payloads"), CultureInfo.InvariantCulture);
        Expect(sourceRows == payloadRows, $"source rows {sourceRows} != {payloadRows}");
    }

    string destinationState;
    using (var destination = OpenGuarded(destinationPath, key, createNew: false))
    {
        Expect(Scalar(destination, "PRAGMA integrity_check") == "ok", "destination integrity failed after interrupted backup recovery");
        bool priorTable = TableExists(destination, "prior");
        bool payloadTable = TableExists(destination, "payloads");
        if (priorTable && !payloadTable)
        {
            Expect(Scalar(destination, "SELECT value FROM prior") == "prior-state", "pre-backup destination state changed");
            destinationState = "old destination transaction recovered";
        }
        else if (!priorTable && payloadTable)
        {
            long copiedRows = Convert.ToInt64(Scalar(destination, "SELECT count(*) FROM payloads"), CultureInfo.InvariantCulture);
            Expect(copiedRows == payloadRows, $"interrupted destination is partial: {copiedRows} of {payloadRows} rows");
            destinationState = "complete source snapshot was committed before termination";
        }
        else
        {
            throw new SpikeAssertionException("destination is neither the prior complete state nor a complete source snapshot");
        }
    }

    using (var source = OpenGuarded(sourcePath, key, createNew: false))
    using (var restored = OpenGuarded(restoredPath, key, createNew: true))
    {
        source.BackupDatabase(restored);
    }
    using (var restored = OpenGuarded(restoredPath, key, createNew: false))
    {
        Expect(Scalar(restored, "PRAGMA integrity_check") == "ok", "restored database integrity failed");
        long restoredRows = Convert.ToInt64(Scalar(restored, "SELECT count(*) FROM payloads"), CultureInfo.InvariantCulture);
        Expect(restoredRows == sourceRows, $"restored rows {restoredRows} != source rows {sourceRows}");
    }
    return $"killed after {copiedPages} copied pages; source intact; destination {destinationState}; restored {sourceRows} rows; encrypted file scan found no token";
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
sb.AppendLine($"- Passed: {results.Count(r => r.Status == "PASS")} / {results.Count}; failed: {failures}; inconclusive: {results.Count(r => r.Status == "INCONCLUSIVE")}; partial: {partials}");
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
return failures == 0 && results.All(r => r.Status != "INCONCLUSIVE") && partials == 0 ? 0 : 1;

// ==== helpers ================================================================================

void Test(string id, string name, Func<string> body, bool partial = false)
{
    try
    {
        string detail = body();
        results.Add(new Result(id, name, "PASS", detail, partial));
    }
    catch (InconclusiveException ex)
    {
        results.Add(new Result(id, name, "INCONCLUSIVE", ex.Message, partial));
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

static SqliteConnection OpenWithPooling(string path, string key)
{
    var csb = new SqliteConnectionStringBuilder
    {
        DataSource = Path.GetFullPath(path),
        Mode = SqliteOpenMode.ReadWrite,
        Pooling = true,
    };
    var connection = new SqliteConnection(csb.ToString());
    try
    {
        connection.Open();
        Exec(connection, "PRAGMA key = " + SqlQuote(key));
        return connection;
    }
    catch
    {
        connection.Dispose();
        throw;
    }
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
    // Share read/write/delete: a hash taken while SQLite holds the file must not fail on a sharing violation.
    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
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

static ProcessOutput RunPythonCapture(string python, string script, string key, params string[] args)
{
    var psi = new ProcessStartInfo(python)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    psi.ArgumentList.Add(script);
    foreach (var a in args) psi.ArgumentList.Add(a);
    psi.Environment["SPIKE_KEY"] = key; // never put key material on the process command line
    using var p = Process.Start(psi) ?? throw new SpikeAssertionException("could not start isolated native probe");
    Task<string> stdout = p.StandardOutput.ReadToEndAsync();
    Task<string> stderr = p.StandardError.ReadToEndAsync();
    if (!p.WaitForExit(30_000))
    {
        try { p.Kill(entireProcessTree: true); } catch { }
        try { p.WaitForExit(); } catch { }
        throw new SpikeAssertionException("isolated native probe timed out");
    }
    return new ProcessOutput(p.ExitCode, stdout.GetAwaiter().GetResult(), stderr.GetAwaiter().GetResult());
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

// ---- Controlled keyed-open wrapper (separate PRAGMA-key path) --------------------------------
// Policy checks run before database access. A new path is exclusively reserved as an empty file,
// then opened in ReadWrite-only mode (never ReadWriteCreate). PRAGMA key is the first SQL statement;
// a verifying read succeeds before the connection is returned. Pooling is disabled.
// Failure messages intentionally omit the SQL, path, key, and native inner exception.
static SqliteConnection OpenGuarded(string path, string key, bool createNew)
{
    if (string.IsNullOrEmpty(key)) throw new GuardedOpenException(-1, "guarded open refused: empty key");
    string fullPath = Path.GetFullPath(path);
    bool createdByThisCall = false;
    FileStream? reservation = null;
    SqliteConnection? connection = null;

    void CleanupReservedFiles()
    {
        try { reservation?.Dispose(); } catch { }
        reservation = null;
        foreach (string candidate in new[] { fullPath, fullPath + "-wal", fullPath + "-shm", fullPath + "-journal" })
        {
            try { if (File.Exists(candidate)) File.Delete(candidate); } catch { }
        }
    }

    try
    {
        if (createNew)
        {
            // CreateNew is atomic: a race cannot turn this into an open/overwrite of an existing file.
            reservation = new FileStream(fullPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.ReadWrite);
            createdByThisCall = true;
        }
        else if (!File.Exists(fullPath))
        {
            throw new GuardedOpenException(-1, "guarded open refused: database does not exist");
        }

        var csb = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Mode = SqliteOpenMode.ReadWrite, // never create implicitly if a path disappears after the preflight
            Pooling = false,
        };
        connection = new SqliteConnection(csb.ToString());
        connection.Open();
        using (var keyCmd = connection.CreateCommand())
        {
            keyCmd.CommandText = "PRAGMA key = " + SqlQuote(key);
            keyCmd.ExecuteNonQuery();
        }
        using (var verify = connection.CreateCommand())
        {
            verify.CommandText = "SELECT count(*) FROM sqlite_master";
            verify.ExecuteScalar();
        }

        SqliteConnection opened = connection;
        connection = null;
        return opened;
    }
    catch (GuardedOpenException)
    {
        try { connection?.Dispose(); } catch { }
        if (createdByThisCall) CleanupReservedFiles();
        throw;
    }
    catch (SqliteException ex)
    {
        try { connection?.Dispose(); } catch { }
        if (createdByThisCall) CleanupReservedFiles();
        throw new GuardedOpenException(ex.SqliteErrorCode, $"guarded open failed (sqlite error {ex.SqliteErrorCode})");
    }
    catch (IOException)
    {
        try { connection?.Dispose(); } catch { }
        if (createdByThisCall) CleanupReservedFiles();
        throw new GuardedOpenException(-1, "guarded open refused: database path is unavailable or already exists");
    }
    catch
    {
        try { connection?.Dispose(); } catch { }
        if (createdByThisCall) CleanupReservedFiles();
        throw new GuardedOpenException(-1, "guarded open failed");
    }
    finally
    {
        try { reservation?.Dispose(); } catch { }
    }
}

static string SqlQuote(string value) => "'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

static GuardedOpenException ExpectGuardedFailure(Func<SqliteConnection> open)
{
    try
    {
        using var c = open();
    }
    catch (GuardedOpenException ex)
    {
        return ex;
    }
    throw new SpikeAssertionException("guarded open unexpectedly succeeded");
}

static bool AnySidecarExists(string p) =>
    File.Exists(p) || File.Exists(p + "-wal") || File.Exists(p + "-shm") || File.Exists(p + "-journal");

static byte[] ReadHead(string path, int n)
{
    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    var buf = new byte[n];
    int read = fs.Read(buf, 0, n);
    return buf[..read];
}

static long CountRows(SqliteConnection c) => Convert.ToInt64(Scalar(c, "SELECT count(*) FROM log"), CultureInfo.InvariantCulture);

static void BulkInsert(SqliteConnection c, string table, int rows, string token, bool ownTransaction)
{
    if (ownTransaction) Exec(c, "BEGIN");
    using var cmd = c.CreateCommand();
    cmd.CommandText = $"INSERT INTO {table}(body) VALUES (@b)";
    cmd.Parameters.AddWithValue("@b", string.Empty);
    for (int i = 0; i < rows; i++)
    {
        cmd.Parameters["@b"].Value = token + "-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "-" + i.ToString(CultureInfo.InvariantCulture);
        cmd.ExecuteNonQuery();
    }
    if (ownTransaction) Exec(c, "COMMIT");
}

static void SortAll(string path, string key)
{
    using var c = OpenGuarded(path, key, createNew: false);
    Exec(c, "PRAGMA temp_store = FILE");
    Exec(c, "PRAGMA cache_size = -64");
    using var cmd = c.CreateCommand();
    cmd.CommandText = "SELECT body FROM big ORDER BY body";
    using var rd = cmd.ExecuteReader();
    while (rd.Read())
    {
    }
}

static void WithTempDir(string dir, Action body)
{
    Directory.CreateDirectory(dir);
    string? oldTmp = Environment.GetEnvironmentVariable("TMP");
    string? oldTemp = Environment.GetEnvironmentVariable("TEMP");
    Environment.SetEnvironmentVariable("TMP", dir);
    Environment.SetEnvironmentVariable("TEMP", dir);
    try
    {
        body();
    }
    finally
    {
        Environment.SetEnvironmentVariable("TMP", oldTmp);
        Environment.SetEnvironmentVariable("TEMP", oldTemp);
    }
}

static List<FileObservation> ScanTree(string dir, string token)
{
    var list = new List<FileObservation>();
    if (!Directory.Exists(dir)) return list;
    foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
    {
        try
        {
            list.Add(new FileObservation(Path.GetRelativePath(dir, f), new FileInfo(f).Length, FileContains(f, token)));
        }
        catch (IOException)
        {
            // A transient file that disappeared before its bytes were read is not evidence of confidentiality.
            list.Add(new FileObservation(Path.GetRelativePath(dir, f), -1, false, Readable: false));
        }
        catch (UnauthorizedAccessException)
        {
            list.Add(new FileObservation(Path.GetRelativePath(dir, f), -1, false, Readable: false));
        }
    }
    return list;
}

static FileObservation Observe(string path, string token)
{
    if (!File.Exists(path)) return new FileObservation(Path.GetFileName(path), -1, false, Readable: false);
    return new FileObservation(Path.GetFileName(path), new FileInfo(path).Length, FileContains(path, token));
}

static FileObservation ObserveTreePath(string root, string path, string token)
{
    string relative = Path.GetRelativePath(root, path);
    try
    {
        if (!File.Exists(path)) return new FileObservation(relative, -1, false, Readable: false);
        return Observe(path, token) with { Path = relative };
    }
    catch (IOException)
    {
        return new FileObservation(relative, -1, false, Readable: false);
    }
    catch (UnauthorizedAccessException)
    {
        return new FileObservation(relative, -1, false, Readable: false);
    }
}

static FileObservation MergeObservation(FileObservation first, FileObservation next) =>
    new(first.Path, Math.Max(first.Size, next.Size), first.HasToken || next.HasToken, first.Readable || next.Readable);

static void ExpectAllReadable(List<FileObservation> files, string surface)
{
    var unreadable = files.Where(f => !f.Readable).ToList();
    if (unreadable.Count > 0)
    {
        throw new InconclusiveException($"could not scan every {surface} file: " + Describe(unreadable));
    }
}

static string Describe(List<FileObservation> files) =>
    files.Count == 0
        ? "0 files"
        : $"{files.Count} files: " + string.Join("; ", files.Select(f => $"{f.Path} ({f.Size} B, readable={(f.Readable ? "yes" : "no")}, token={(f.HasToken ? "YES" : "no")})"));

static string ReadTextShared(string path)
{
    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    using var sr = new StreamReader(fs);
    return sr.ReadToEnd();
}

static int CountCommitLines(string text) => text.Split('\n').Count(l => l.TrimStart().StartsWith("COMMIT ", StringComparison.Ordinal));

static long BatchesReported(string text)
{
    long last = 0;
    foreach (var line in text.Split('\n'))
    {
        var t = line.Trim();
        if (t.StartsWith("COMMIT ", StringComparison.Ordinal)
            && long.TryParse(t[7..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var k))
        {
            last = k;
        }
    }
    return last;
}

static void CreateLargeBackupPayloads(SqliteConnection connection, string marker, int rows, int payloadBytes)
{
    if (rows <= 0 || payloadBytes <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
    Exec(connection, "CREATE TABLE payloads(marker TEXT NOT NULL, body BLOB NOT NULL)");
    using var command = connection.CreateCommand();
    command.CommandText = $"WITH RECURSIVE seq(n) AS (VALUES (1) UNION ALL SELECT n + 1 FROM seq WHERE n < {rows}) INSERT INTO payloads(marker, body) SELECT $marker, randomblob({payloadBytes}) FROM seq";
    command.Parameters.AddWithValue("$marker", marker);
    command.ExecuteNonQuery();
}

static bool TableExists(SqliteConnection connection, string tableName)
{
    using var command = connection.CreateCommand();
    command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type = 'table' AND name = $name";
    command.Parameters.AddWithValue("$name", tableName);
    return Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
}

static int CountCopiedBackupPages(string text)
{
    int maximum = 0;
    foreach (string line in text.Split('\n'))
    {
        int marker = line.IndexOf("copied=", StringComparison.Ordinal);
        if (marker >= 0)
        {
            int start = marker + "copied=".Length;
            int end = start;
            while (end < line.Length && char.IsAsciiDigit(line[end])) end++;
            if (int.TryParse(line.AsSpan(start, end - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out int copied))
            {
                maximum = Math.Max(maximum, copied);
            }
        }
    }
    return maximum;
}

// Kills the helper only after at least targetPages have been copied, proving the backup was in progress.
// The key is passed in the environment and never appears in argv or diagnostic text.
static int RunInterruptedBackup(string python, string script, string dll, string source, string destination, string key, string progress, int targetPages)
{
    if (File.Exists(progress)) File.Delete(progress);
    var psi = new ProcessStartInfo(python)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };
    psi.ArgumentList.Add(script);
    psi.ArgumentList.Add(dll);
    psi.ArgumentList.Add(source);
    psi.ArgumentList.Add(destination);
    psi.ArgumentList.Add(progress);
    psi.Environment["SPIKE_KEY"] = key;
    using var process = Process.Start(psi) ?? throw new SpikeAssertionException("could not start interrupted-backup child");
    Task<string> stdout = process.StandardOutput.ReadToEndAsync();
    Task<string> stderr = process.StandardError.ReadToEndAsync();
    var deadline = DateTime.UtcNow.AddSeconds(120);
    while (true)
    {
        string text = File.Exists(progress) ? ReadTextShared(progress) : string.Empty;
        if (text.Contains("BACKUP_DONE", StringComparison.Ordinal))
        {
            throw new InconclusiveException("backup completed before the requested interruption point");
        }
        if (process.HasExited)
        {
            throw new SpikeAssertionException($"interrupted-backup child exited before the kill point (exit {process.ExitCode})");
        }
        int copiedPages = CountCopiedBackupPages(text);
        if (copiedPages >= targetPages)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            _ = stdout.GetAwaiter().GetResult();
            _ = stderr.GetAwaiter().GetResult();
            return copiedPages;
        }
        if (DateTime.UtcNow > deadline)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            try { process.WaitForExit(); } catch { }
            _ = stdout.GetAwaiter().GetResult();
            _ = stderr.GetAwaiter().GetResult();
            throw new SpikeAssertionException("timeout waiting for a partial backup to reach the kill point");
        }
        Thread.Sleep(10);
    }
}

// Starts the crash child, waits until ready(progress) is true, then kills the process tree (TerminateProcess).
// The key is passed in the environment, never on the command line. Returns batches reported before the kill.
static long RunCrashCycle(string python, string script, string dll, string db, string key, string progress, int batches, Func<string, bool> ready)
{
    if (File.Exists(progress)) File.Delete(progress);
    var psi = new ProcessStartInfo(python) { UseShellExecute = false };
    psi.ArgumentList.Add(script);
    psi.ArgumentList.Add(dll);
    psi.ArgumentList.Add(db);
    psi.ArgumentList.Add(progress);
    psi.ArgumentList.Add(batches.ToString(CultureInfo.InvariantCulture));
    psi.Environment["SPIKE_KEY"] = key;
    using var p = Process.Start(psi) ?? throw new SpikeAssertionException("could not start crash child");
    var deadline = DateTime.UtcNow.AddSeconds(150);
    while (true)
    {
        string text = File.Exists(progress) ? ReadTextShared(progress) : string.Empty;
        if (ready(text)) break;
        if (p.HasExited) throw new SpikeAssertionException($"crash child exited early with code {p.ExitCode}");
        if (DateTime.UtcNow > deadline)
        {
            p.Kill(entireProcessTree: true);
            throw new SpikeAssertionException("timeout waiting for the kill point");
        }
        Thread.Sleep(20);
    }
    p.Kill(entireProcessTree: true);
    p.WaitForExit();
    return BatchesReported(ReadTextShared(progress));
}

static string FileHashOrNone(string p) => File.Exists(p) ? Sha256File(p) : "none";

static string ByteDiff(string a, string b)
{
    byte[] x = File.ReadAllBytes(a);
    byte[] y = File.ReadAllBytes(b);
    int n = Math.Min(x.Length, y.Length);
    int diffs = 0;
    int first = -1;
    for (int i = 0; i < n; i++)
    {
        if (x[i] != y[i])
        {
            diffs++;
            if (first < 0) first = i;
        }
    }
    return $"sizes {x.Length} vs {y.Length}; differing bytes in common range {diffs}; first differing offset {first}";
}

internal sealed record FileObservation(string Path, long Size, bool HasToken, bool Readable = true);

internal sealed record ProcessOutput(int ExitCode, string StandardOutput, string StandardError);

internal sealed class InconclusiveException(string message) : Exception(message);

internal sealed class GuardedOpenException(int sqliteCode, string message) : Exception(message)
{
    public int SqliteCode { get; } = sqliteCode;
}

internal sealed record Result(string Id, string Name, string Status, string Detail, bool Partial);

internal sealed class SpikeAssertionException(string message) : Exception(message);
