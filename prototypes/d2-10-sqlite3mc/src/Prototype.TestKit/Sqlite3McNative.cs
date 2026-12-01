// AERON D2-10 S0.3 prototype. NON-PRODUCTION. Test harness only.
// Registers a caller-supplied SQLite3MC native library under the provider identity that
// Microsoft.Data.Sqlite 10.0.15 classifies as encryption-capable, then freezes the provider.

using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace Aeron.Prototypes.D210;

/// <summary>Identity of the native library that actually served the tests.</summary>
public sealed record NativeIdentity(
    string DllPath,
    string Sha256,
    string ProviderLibraryName,
    string SqliteVersion,
    string CipherName,
    IReadOnlyList<string> LoadedSqliteModules);

/// <summary>
/// Loads one specific SQLite3MC DLL by absolute path and makes it the process-wide SQLite provider.
/// </summary>
/// <remarks>
/// Microsoft.Data.Sqlite decides whether <c>Password=</c> is allowed and whether a provider is
/// encryption-capable by the SQLitePCLRaw provider library name (upstream
/// <c>SQLitePCLExtensions</c> at v10.0.15). The generic <c>e_sqlite3</c> identity is classified as
/// unencrypted, so this prototype registers the candidate under <c>e_sqlite3mc</c> while resolving
/// that import to a specific absolute file. This is the S0.2 mechanism, reused unchanged.
/// </remarks>
public static class Sqlite3McNative
{
    public const string ProviderLibraryName = "e_sqlite3mc";

    private static readonly object Gate = new();
    private static NativeIdentity? _identity;

    public static NativeIdentity Identity =>
        Volatile.Read(ref _identity)
        ?? throw new InvalidOperationException("SQLite3MC has not been initialised in this process.");

    /// <summary>
    /// Initialises the process. Idempotent: later calls return the first identity. A second call with a
    /// different path is refused rather than silently ignored, because a swap would invalidate every
    /// result already recorded.
    /// </summary>
    public static NativeIdentity Initialize(string dllPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dllPath);

        lock (Gate)
        {
            if (_identity is not null)
            {
                return string.Equals(_identity.DllPath, dllPath, StringComparison.OrdinalIgnoreCase)
                    ? _identity
                    : throw new InvalidOperationException(
                        "SQLite3MC is already initialised from a different path; refusing to swap the process provider.");
            }

            var fullPath = Path.GetFullPath(dllPath);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException("The SQLite3MC native library was not found.", fullPath);
            }

            var sha256 = Sha256File(fullPath);

            // Microsoft.Data.Sqlite's static constructor calls SQLitePCL.Batteries_V2.Init() when a bundle
            // assembly is present. No bundle is referenced here, so the type stays untouched until we set
            // the provider ourselves. If a bundle ever appears, this check fails loudly instead of letting
            // a stock SQLite silently serve the tests.
            var bundles = AppDomain.CurrentDomain.GetAssemblies()
                .Where(static a => a.GetName().Name?.Contains("batteries", StringComparison.OrdinalIgnoreCase) == true)
                .Select(static a => a.GetName().Name!)
                .ToArray();
            if (bundles.Length != 0)
            {
                throw new InvalidOperationException(
                    "A SQLitePCLRaw bundle assembly is loaded (" + string.Join(", ", bundles) +
                    "); the prototype would not be testing SQLite3MC.");
            }

            // The provider's own assembly performs the DllImport of "e_sqlite3mc". Resolve that exact name
            // to the absolute path supplied by the caller.
            var providerType = typeof(SQLite3Provider_e_sqlite3mc);
            NativeLibrary.SetDllImportResolver(providerType.Assembly, (name, _, _) =>
                string.Equals(name, ProviderLibraryName, StringComparison.Ordinal)
                    ? NativeLibrary.Load(fullPath)
                    : IntPtr.Zero);

            raw.SetProvider(new SQLite3Provider_e_sqlite3mc());

            // Paste in: no later bundle init or provider replacement can change what ran.
            raw.FreezeProvider();

            if (!string.Equals(raw.GetNativeLibraryName(), ProviderLibraryName, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Provider identity is '" + raw.GetNativeLibraryName() + "', expected '" + ProviderLibraryName + "'.");
            }

            string version;
            string cipher;
            using (var probe = new SqliteConnection("Data Source=:memory:"))
            {
                probe.Open();
                version = Scalar(probe, "SELECT sqlite_version()");
                cipher = Scalar(probe, "PRAGMA cipher");
            }

            var modules = LoadedSqliteModules();
            var identity = new NativeIdentity(fullPath, sha256, ProviderLibraryName, version, cipher, modules);
            Volatile.Write(ref _identity, identity);
            return identity;
        }
    }

    /// <summary>Every loaded module whose file name contains "e_sqlite3" (covers e_sqlite3.dll and e_sqlite3mc.dll).</summary>
    public static IReadOnlyList<string> LoadedSqliteModules()
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        // Native images only, and the reason is not cosmetic. The managed provider assembly is called
        // SQLitePCLRaw.provider.e_sqlite3mc.dll, so a naive "contains e_sqlite3" filter reports a MANAGED
        // assembly as if it were the SQLite engine. Managed assemblies are compiled IL and carry a PE header
        // with the IL-only (0x20) characteristic; native images do not. Filtering on that keeps this list
        // to actual engines, which is the only thing engine-identity assertions may look at.
        return Process.GetCurrentProcess().Modules
            .Cast<ProcessModule>()
            .Select(static m => m.FileName)
            .Where(static f => !string.IsNullOrEmpty(f) &&
                               Path.GetFileName(f).Contains("e_sqlite3", StringComparison.OrdinalIgnoreCase) &&
                               IsNativeImage(f))
            .OrderBy(static f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>
    /// True when the file is a native image rather than a .NET assembly.
    /// </summary>
    /// <remarks>
    /// My first attempt read bit 0x20 of the COFF Characteristics field and called it "IL-only". That bit
    /// is IMAGE_FILE_LARGE_ADDRESS_AWARE, and a normal native DLL sets it, so every engine was filtered
    /// out and the module list came back empty. The IL-only flag lives in the CLR header, not there.
    ///
    /// <see cref="AssemblyName.GetAssemblyName(string)"/> reads assembly metadata without loading or
    /// executing the file: it succeeds for managed assemblies and throws <see cref="BadImageFormatException"/>
    /// for native images. That is the documented way to ask this question, and it cannot be fooled by a
    /// filename.
    /// </remarks>
    private static bool IsNativeImage(string path)
    {
        try
        {
            _ = AssemblyName.GetAssemblyName(path);
            return false;
        }
        catch (BadImageFormatException)
        {
            return true;
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static IReadOnlyList<string> LoadedSqliteModules()
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        // Native images only, and the reason is not cosmetic. The managed provider assembly is called
        // SQLitePCLRaw.provider.e_sqlite3mc.dll, so a naive "contains e_sqlite3" filter reports a MANAGED
        // assembly as if it were the SQLite engine. Managed assemblies are compiled IL and carry a PE header
        // with the IL-only (0x20) characteristic; native images do not. Filtering on that keeps this list
        // to actual engines, which is the only thing engine-identity assertions may look at.
        return Process.GetCurrentProcess().Modules
            .Cast<ProcessModule>()
            .Select(static m => m.FileName)
            .Where(static f => !string.IsNullOrEmpty(f) &&
                               Path.GetFileName(f).Contains("e_sqlite3", StringComparison.OrdinalIgnoreCase) &&
                               IsNativeImage(f))
            .OrderBy(static f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>True when the file is a native PE image rather than a .NET assembly (IL-only flag clear).</summary>
    private static bool IsNativeImage(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new BinaryReader(stream);
            if (stream.Length < 0x40 || reader.ReadUInt16() != 0x5A4D)
            {
                return false;
            }

            stream.Position = 0x3C;
            var peOffset = reader.ReadInt32();
            if (peOffset <= 0 || peOffset + 0x18 > stream.Length)
            {
                return false;
            }

            stream.Position = peOffset + 0x16;
            const ushort IlOnly = 0x20;
            return (reader.ReadUInt16() & IlOnly) == 0;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>The provider the process is actually bound to, as SQLitePCL reports it.</summary>
    public static string BoundProviderName() => SQLitePCL.raw.GetNativeLibraryName();

    /// <summary>
    /// Attempts to replace the bound provider and reports whether the binding changed. It must not:
    /// SQLitePCL freezes its provider on first use, which is why a bundle's <c>Batteries_V2.Init()</c>
    /// cannot swap the engine under a running process.
    /// </summary>
    /// <remarks>
    /// The stock <c>SQLite3Provider_e_sqlite3</c> is deliberately not referenced here. That type ships in
    /// SQLitePCLRaw.provider.e_sqlite3 and is absent by design: naming it would mean the prototype needs
    /// the stock provider's assembly to prove it is not using it. A second instance of the SQLite3MC
    /// provider is the honest substitute - same freeze rule, no extra package, and no chance of this
    /// test passing because the stock engine happened to be present.
    /// </remarks>
    public static bool TryReplaceProvider()
    {
        var before = BoundProviderName();
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_e_sqlite3mc());
        return !string.Equals(before, BoundProviderName(), StringComparison.Ordinal);
    }

    public static string Scalar(SqliteConnection connection, string sql)
    {
        ArgumentNullException.ThrowIfNull(connection);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(command.ExecuteScalar(), CultureInfo.InvariantCulture) ?? string.Empty;
    }

    public static void Exec(SqliteConnection connection, string sql)
    {
        ArgumentNullException.ThrowIfNull(connection);
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public static string Sha256File(string path)
    {
        // Share read/write/delete: a hash taken while SQLite holds the file must not fail on a sharing violation.
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    /// <summary>A fresh 256-bit hex key per run. Never stored, never logged.</summary>
    public static string NewKey() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
}
