# AERON D2-10 S0 spike. NON-PRODUCTION. Builds SQLite3 Multiple Ciphers (MIT) from pinned source.
# Output: <OutDir>\e_sqlite3.dll and <OutDir>\manifest.json. No prebuilt binary is downloaded.
param(
    [Parameter(Mandatory)][string]$OutDir,
    [string]$WorkDir = (Join-Path $env:RUNNER_TEMP 'd2-10-build')
)
. (Join-Path $PSScriptRoot 'Common.ps1')

$pin = (Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '..\pins.json') | ConvertFrom-Json).sqlite3mc
New-Item -ItemType Directory -Force -Path $OutDir, $WorkDir | Out-Null

Import-MsvcEnvironment
$src = Get-PinnedSource -Url $pin.url -Commit $pin.commit -Dest (Join-Path $WorkDir 'sqlite3mc')
$head = (git -C $src rev-parse HEAD).Trim()

$build = Join-Path $WorkDir 'sqlite3mc-build'
if (Test-Path -LiteralPath $build) { Remove-Item -LiteralPath $build -Recurse -Force }
$env:SOURCE_DATE_EPOCH = $pin.source_date_epoch
# /Brepro: deterministic PE timestamp and debug directory. No timestamps from the build clock.
cmake -S $src -B $build -A x64 -DSQLITE3MC_BUILD_SHELL=OFF -DSQLITE3MC_STATIC=OFF -DCMAKE_BUILD_TYPE=Release "-DCMAKE_C_FLAGS=/Brepro" "-DCMAKE_SHARED_LINKER_FLAGS=/Brepro"
if ($LASTEXITCODE -ne 0) { throw 'cmake configure failed (SQLite3MC).' }
cmake --build $build --config Release --target sqlite3mc
if ($LASTEXITCODE -ne 0) { throw 'cmake build failed (SQLite3MC).' }

$cacheFile = Join-Path $build 'CMakeCache.txt'
if (-not (Test-Path -LiteralPath $cacheFile)) { throw 'CMakeCache.txt missing; cannot record the configured generator/toolchain.' }
$cacheInputs = @(Get-Content -LiteralPath $cacheFile | Where-Object {
    $_ -match '^(CMAKE_GENERATOR|CMAKE_GENERATOR_INSTANCE|CMAKE_C_COMPILER|CMAKE_C_FLAGS|CMAKE_BUILD_TYPE|CMAKE_VS_WINDOWS_TARGET_PLATFORM_VERSION|CMAKE_MSVC_RUNTIME_LIBRARY):'
} | Sort-Object)
$generatedSources = @()
$generatedFiles = @(Get-ChildItem -LiteralPath $build -Recurse -File | Where-Object { $_.Extension -in @('.c', '.h', '.inc') } | Sort-Object FullName)
foreach ($file in $generatedFiles) {
    $generatedSources += [ordered]@{
        path = [IO.Path]::GetRelativePath($build, $file.FullName)
        sha256 = (Get-Sha256 $file.FullName)
        bytes = $file.Length
        last_write_utc = $file.LastWriteTimeUtc.ToString('o')
    }
}
$cacheHash = Get-Sha256 $cacheFile

$produced = Get-ChildItem -LiteralPath $build -Recurse -Filter 'sqlite3mc.dll' | Select-Object -First 1
if (-not $produced) { throw 'sqlite3mc.dll was not produced.' }
$dll = Join-Path $OutDir 'e_sqlite3.dll'
Copy-Item -LiteralPath $produced.FullName -Destination $dll -Force
$peHeaders = dumpbin.exe /nologo /headers $dll | Out-String
if ($LASTEXITCODE -ne 0) { throw 'dumpbin /headers failed for SQLite3MC DLL.' }
$peTimestamp = (($peHeaders -split "`r?`n") | Where-Object { $_ -match 'time date stamp' } | Select-Object -First 1)
$peTimestamp = ([string]$peTimestamp).Trim()

$exports = Get-ExportNames $dll
$required = @('sqlite3_open_v2', 'sqlite3_key', 'sqlite3_rekey', 'sqlite3_backup_init', 'sqlite3_backup_step', 'sqlite3_backup_finish', 'sqlite3_close_v2', 'sqlite3_exec', 'sqlite3_errmsg')
$missing = @($required | Where-Object { $_ -notin $exports })
if ($missing.Count -gt 0) { throw "Required exports missing from SQLite3MC build: $($missing -join ', ')" }

$licences = Copy-Licences -SourceRoot $src -Files $pin.licence_files -Component 'sqlite3mc' -OutDir $OutDir
$manifest = [ordered]@{
    candidate      = 'sqlite3mc'
    dll_file       = 'e_sqlite3.dll'
    dll_sha256     = (Get-Sha256 $dll)
    source         = [ordered]@{ url = $pin.url; tag = $pin.tag; commit = $head }
    build_system   = 'CMake (upstream CMakeLists.txt), Visual Studio generator, x64, Release'
    crypto_backend = 'built into SQLite3MC (no external crypto library); default cipher per upstream CMake CODEC_TYPE'
    build_evidence = [ordered]@{
        work_directory = $WorkDir
        cmake_cache_sha256 = $cacheHash
        cmake_cache_inputs = $cacheInputs
        generated_sources = $generatedSources
        pe_timestamp_line = $peTimestamp
    }
    toolchain      = Get-ToolchainInfo
    exports_checked = $required
    dependents     = (Get-Dependents $dll)
    licences       = $licences
}
$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $OutDir 'manifest.json') -Encoding utf8
Write-Host "SQLite3MC built: $dll sha256=$($manifest.dll_sha256) commit=$head"
