# AERON D2-10 S0 spike helpers. NON-PRODUCTION. Not referenced by Aeron.sln.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Import-MsvcEnvironment {
    # Locate the installed Visual Studio C++ toolchain and import its x64 environment.
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (-not (Test-Path -LiteralPath $vswhere)) { throw 'vswhere.exe not found: Visual Studio C++ toolchain unavailable.' }
    $vsPath = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath | Select-Object -First 1
    if (-not $vsPath) { throw 'No Visual Studio installation with x64 C++ tools was found.' }
    $devCmd = Join-Path $vsPath 'Common7\Tools\VsDevCmd.bat'
    $dump = cmd.exe /d /s /c "`"$devCmd`" -arch=amd64 -host_arch=amd64 -no_logo >nul && set"
    if ($LASTEXITCODE -ne 0) { throw "VsDevCmd failed with exit code $LASTEXITCODE." }
    foreach ($line in $dump) {
        if ($line -match '^([A-Za-z_][A-Za-z0-9_()]*)=(.*)$') {
            [Environment]::SetEnvironmentVariable($Matches[1], $Matches[2], 'Process')
        }
    }
    $null = Get-Command cl.exe -ErrorAction Stop
    $null = Get-Command nmake.exe -ErrorAction Stop
    $null = Get-Command dumpbin.exe -ErrorAction Stop
}

function Get-PinnedSource {
    # Fetch exactly one commit and fail unless HEAD equals the pin.
    param([Parameter(Mandatory)][string]$Url, [Parameter(Mandatory)][string]$Commit, [Parameter(Mandatory)][string]$Dest)
    if (Test-Path -LiteralPath $Dest) { Remove-Item -LiteralPath $Dest -Recurse -Force }
    New-Item -ItemType Directory -Path $Dest | Out-Null
    git -C $Dest init --quiet
    git -C $Dest remote add origin $Url
    git -C $Dest fetch --quiet --depth 1 origin $Commit
    if ($LASTEXITCODE -ne 0) { throw "git fetch failed: $Url @ $Commit" }
    git -C $Dest checkout --quiet FETCH_HEAD
    $head = (git -C $Dest rev-parse HEAD).Trim()
    if ($head -ne $Commit) { throw "Pinned commit mismatch for $Url. Expected $Commit, got $head." }
    return $Dest
}

function Get-Sha256 {
    param([Parameter(Mandatory)][string]$Path)
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Copy-Licences {
    # Copy upstream licence texts beside the artefact and record their hashes.
    param([string]$SourceRoot, [string[]]$Files, [string]$Component, [string]$OutDir)
    $records = @()
    foreach ($file in $Files) {
        $src = Join-Path $SourceRoot $file
        if (-not (Test-Path -LiteralPath $src)) { throw "Licence file missing in upstream checkout: $file" }
        $dst = Join-Path $OutDir ("licence-$Component-" + (Split-Path -Leaf $file))
        Copy-Item -LiteralPath $src -Destination $dst -Force
        $records += [ordered]@{ component = $Component; file = $file; sha256 = (Get-Sha256 $dst) }
    }
    return , $records
}

function Get-ExportNames {
    # Return the symbol names exported by a DLL, via dumpbin.
    param([Parameter(Mandatory)][string]$Dll)
    $text = dumpbin.exe /nologo /exports $Dll | Out-String
    $names = @()
    foreach ($line in ($text -split "`r?`n")) {
        if ($line -match '^\s+\d+\s+[0-9A-F]+\s+[0-9A-F]+\s+(\S+)\s*$') { $names += $Matches[1] }
    }
    return , $names
}

function Get-Dependents {
    param([Parameter(Mandatory)][string]$Dll)
    $text = dumpbin.exe /nologo /dependents $Dll | Out-String
    $deps = @()
    foreach ($line in ($text -split "`r?`n")) {
        if ($line -match '^\s+([A-Za-z0-9_.\-]+\.dll)\s*$') { $deps += $Matches[1] }
    }
    return , $deps
}

function Resolve-ToolPath {
    param([Parameter(Mandatory)][string]$Name)
    $command = Get-Command $Name -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $command) { return '' }
    return [string]$command.Source
}

function Get-ToolchainInfo {
    # Records compiler, linker, SDK, generator and runner identity so independent clean builds can be
    # compared by both output hash and the inputs that may explain any difference.
    $clBanner = (cmd.exe /d /c "cl.exe 2>&1" | Select-Object -First 1)
    $linkBanner = (cmd.exe /d /c "link.exe 2>&1" | Select-Object -First 1)
    $cmakeLine = (cmake --version | Select-Object -First 1)
    $perlLine = try { perl -v | Select-String 'This is perl' | Select-Object -First 1 } catch { '' }
    $clPath = Resolve-ToolPath 'cl.exe'
    $linkPath = Resolve-ToolPath 'link.exe'
    $nmakePath = Resolve-ToolPath 'nmake.exe'
    $dumpbinPath = Resolve-ToolPath 'dumpbin.exe'
    $cmakePath = Resolve-ToolPath 'cmake.exe'
    $perlPath = Resolve-ToolPath 'perl.exe'
    return [ordered]@{
        cl                  = ([string]$clBanner).Trim()
        link                = ([string]$linkBanner).Trim()
        cmake               = ([string]$cmakeLine).Trim()
        perl                = ([string]$perlLine).Trim()
        cl_path             = $clPath
        link_path           = $linkPath
        nmake_path          = $nmakePath
        dumpbin_path        = $dumpbinPath
        cmake_path          = $cmakePath
        perl_path           = $perlPath
        vc_tools_version    = $env:VCToolsVersion
        windows_sdk_version = $env:WindowsSDKVersion
        vs_install_dir      = $env:VSINSTALLDIR
        runner_image        = $env:ImageVersion
        runner_os           = $env:RUNNER_OS
        runner_arch         = $env:RUNNER_ARCH
        os                  = [Environment]::OSVersion.VersionString
        source_date_epoch   = $env:SOURCE_DATE_EPOCH
    }
}
