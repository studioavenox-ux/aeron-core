# AERON D2-10 S0 spike. NON-PRODUCTION. Builds SQLCipher Community (BSD-3-Clause) from pinned source.
# Crypto backend: OpenSSL (Apache-2.0), built statically from pinned source.
# This is NOT a Zetetic-supported or Zetetic-signed binary. Output: <OutDir>\e_sqlite3.dll and manifest.json.
param(
    [Parameter(Mandatory)][string]$OutDir,
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'd2-10-build')
)
. (Join-Path $PSScriptRoot 'Common.ps1')

$pins = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\pins.json') | ConvertFrom-Json
$sqc = $pins.sqlcipher
$ssl = $pins.openssl
New-Item -ItemType Directory -Force -Path $OutDir, $WorkDir | Out-Null

Import-MsvcEnvironment
$perl = Get-Command perl.exe -ErrorAction Stop
Write-Host "perl: $($perl.Source)"

# 1. OpenSSL, static, from pinned source. No-asm avoids a NASM dependency.
# Fixed build date: OpenSSL embeds a built-on date. SOURCE_DATE_EPOCH pins it.
$env:SOURCE_DATE_EPOCH = $ssl.source_date_epoch
$sslSrc = Get-PinnedSource -Url $ssl.url -Commit $ssl.commit -Dest (Join-Path $WorkDir 'openssl')
$sslHead = (git -C $sslSrc rev-parse HEAD).Trim()
Push-Location $sslSrc
try {
    perl Configure VC-WIN64A no-asm no-shared no-tests no-docs
    if ($LASTEXITCODE -ne 0) { throw 'OpenSSL Configure failed.' }
    nmake.exe /nologo build_libs
    if ($LASTEXITCODE -ne 0) { throw 'OpenSSL nmake build_libs failed.' }
} finally { Pop-Location }
$libcrypto = Join-Path $sslSrc 'libcrypto.lib'
if (-not (Test-Path -LiteralPath $libcrypto)) { throw 'libcrypto.lib was not produced.' }
$sslInclude = Join-Path $sslSrc 'include'
$libcryptoHash = Get-Sha256 $libcrypto
$buildinfPath = Join-Path $sslSrc 'include\crypto\buildinf.h'
$buildinfHash = if (Test-Path -LiteralPath $buildinfPath) { Get-Sha256 $buildinfPath } else { 'not-generated' }

# 2. SQLCipher: pinned source, amalgamation via upstream nmake target, then one cl link.
$env:SOURCE_DATE_EPOCH = $sqc.source_date_epoch
$sqcSrc = Get-PinnedSource -Url $sqc.url -Commit $sqc.commit -Dest (Join-Path $WorkDir 'sqlcipher')
$sqcHead = (git -C $sqcSrc rev-parse HEAD).Trim()
$codecOptions = '-DSQLITE_HAS_CODEC=1 -DSQLCIPHER_CRYPTO_OPENSSL=1 -DSQLITE_TEMP_STORE=2 -DSQLITE_EXTRA_INIT=sqlcipher_extra_init -DSQLITE_EXTRA_SHUTDOWN=sqlcipher_extra_shutdown -DSQLITE_ENABLE_FTS5=1 -DSQLITE_THREADSAFE=1'
Push-Location $sqcSrc
try {
    nmake.exe /nologo /f Makefile.msc sqlite3.c "OPTIONS=$codecOptions"
    if ($LASTEXITCODE -ne 0) { throw 'SQLCipher amalgamation (nmake sqlite3.c) failed.' }
    if (-not (Select-String -LiteralPath 'sqlite3.c' -Pattern 'sqlcipher_extra_init' -Quiet)) {
        throw 'Generated sqlite3.c does not contain the SQLCipher init hook.'
    }
    $generatedFile = Get-Item -LiteralPath (Join-Path $sqcSrc 'sqlite3.c')
    $generatedSources = @([ordered]@{
        path = 'sqlite3.c'
        sha256 = (Get-Sha256 $generatedFile.FullName)
        bytes = $generatedFile.Length
        last_write_utc = $generatedFile.LastWriteTimeUtc.ToString('o')
    })
    $defines = @(
        '/DSQLITE_HAS_CODEC=1', '/DSQLCIPHER_CRYPTO_OPENSSL=1', '/DSQLITE_TEMP_STORE=2',
        '/DSQLITE_EXTRA_INIT=sqlcipher_extra_init', '/DSQLITE_EXTRA_SHUTDOWN=sqlcipher_extra_shutdown',
        '/DSQLITE_ENABLE_FTS5=1', '/DSQLITE_THREADSAFE=1', '/DSQLITE_API=__declspec(dllexport)', '/Brepro'
    )
    $dllTmp = Join-Path $WorkDir 'sqlcipher-out\e_sqlite3.dll'
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dllTmp) | Out-Null
    $objDir = Split-Path -Parent $dllTmp
    cl.exe /nologo /LD /O2 /MD /W3 $defines "/I$sslInclude" 'sqlite3.c' "/Fe$dllTmp" "/Fo$objDir\sqlite3.obj" `
        /link /Brepro $libcrypto ws2_32.lib crypt32.lib advapi32.lib user32.lib
    if ($LASTEXITCODE -ne 0) { throw 'cl.exe link of SQLCipher DLL failed.' }
} finally { Pop-Location }

$dll = Join-Path $OutDir 'e_sqlite3.dll'
Copy-Item -LiteralPath $dllTmp -Destination $dll -Force
$peHeaders = dumpbin.exe /nologo /headers $dll | Out-String
if ($LASTEXITCODE -ne 0) { throw 'dumpbin /headers failed for SQLCipher DLL.' }
$peTimestamp = (($peHeaders -split "`r?`n") | Where-Object { $_ -match 'time date stamp' } | Select-Object -First 1)
$peTimestamp = ([string]$peTimestamp).Trim()

$exports = Get-ExportNames $dll
$required = @('sqlite3_open_v2', 'sqlite3_key', 'sqlite3_rekey', 'sqlite3_backup_init', 'sqlite3_backup_step', 'sqlite3_backup_finish', 'sqlite3_close_v2', 'sqlite3_exec', 'sqlite3_errmsg')
$missing = @($required | Where-Object { $_ -notin $exports })
if ($missing.Count -gt 0) { throw "Required exports missing from SQLCipher build: $($missing -join ', ')" }
$dependents = Get-Dependents $dll
$cryptoDlls = @($dependents | Where-Object { $_ -match '^(libcrypto|libssl)' })
if ($cryptoDlls.Count -gt 0) { throw "Build is not self-contained; depends on $($cryptoDlls -join ', ')" }

$licences = @()
$licences += Copy-Licences -SourceRoot $sqcSrc -Files $sqc.licence_files -Component 'sqlcipher' -OutDir $OutDir
$licences += Copy-Licences -SourceRoot $sslSrc -Files $ssl.licence_files -Component 'openssl' -OutDir $OutDir

$manifest = [ordered]@{
    candidate       = 'sqlcipher'
    dll_file        = 'e_sqlite3.dll'
    dll_sha256      = (Get-Sha256 $dll)
    source          = [ordered]@{ url = $sqc.url; tag = $sqc.tag; commit = $sqcHead }
    crypto_provider = [ordered]@{ name = 'OpenSSL (static)'; url = $ssl.url; tag = $ssl.tag; commit = $sslHead; linkage = 'static, no-asm, no-shared' }
    build           = 'nmake (upstream Makefile.msc) for amalgamation; cl.exe /LD for the DLL, /O2 /MD'
    options         = $codecOptions
    build_evidence  = [ordered]@{
        work_directory = $WorkDir
        generated_sources = $generatedSources
        openssl_libcrypto_sha256 = $libcryptoHash
        openssl_buildinf_sha256 = $buildinfHash
        pe_timestamp_line = $peTimestamp
    }
    exports_checked = $required
    dependents      = $dependents
    licences        = $licences
    toolchain       = Get-ToolchainInfo
}
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $OutDir 'manifest.json') -Encoding utf8
Write-Host "SQLCipher built: $dll sha256=$($manifest.dll_sha256) sqlcipher=$sqcHead openssl=$sslHead"
