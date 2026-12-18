# AERON Season 2 - Mission 06 - T9 Physical APEX Verification Script
# Copyright (c) 2026 Avenox Studio. All Rights Reserved.
#
# PURPOSE
#   Executes the AUTOMATED half of the T9 physical verification checklist for the
#   published AERON executable. It records measurements; it does not assert that
#   the physical machine passed. Every result line is marked with its method:
#     [AUTO]  - measured by this script on the physical machine
#     [MANUAL] - requires human observation; this script only tells the operator what to look for
#
# RESULT STATUS VOCABULARY
#   PASS          the automated assertion held
#   FAIL          the automated assertion ran and did not hold
#   BLOCKED       a prerequisite was not met, so the assertion could not be evaluated
#   NOT VERIFIED  a manual row that a human must still perform
#
# EXIT CODE CONTRACT  (uniform across every mode)
#   0  every automated assertion that could be evaluated held
#   1  the script ran to completion and at least one automated assertion FAILED
#   2  the script could not perform its function: a runtime, executable, environment
#      or output-path prerequisite was missing, or the run aborted on an unexpected error
#
#   A missing PREREQUISITE (operating-system baseline, .NET desktop runtime, the
#   executable itself, the report output path, a process-enumeration failure) is an
#   ENVIRONMENT problem, not an assertion failure, and is reported as BLOCKED.
#   A MANUAL row is never an automated assertion and never influences the exit code.
#
#   Every invalid invocation also exits 2. The parameter contract is enforced in
#   the script body rather than by the PowerShell parameter binder, because a
#   binder rejection happens before the body runs and PowerShell maps it to exit
#   code 1, which would be indistinguishable from a failed assertion.
#
#   ObserveOnly is an assertion, not a report:
#     exactly one AERON instance running -> PASS -> exit 0
#     no AERON instance running           -> FAIL -> exit 1
#     more than one AERON instance        -> FAIL -> exit 1
#   Several unexpected instances are NEVER reported as a successful single-instance
#   observation.
#
# SAFETY CONTRACT
#   * READ-ONLY with respect to the machine and the Windows installation.
#     This script never writes to the application install directory, never installs
#     anything, never changes registry, firewall or Defender settings, never
#     modifies OmniRoute, and never touches the Windows Desktop Runtime.
#   * The ONLY process it starts is the AERON executable you point it at.
#   * It never deletes, moves or rewrites application state.
#   * It reads application state under %LOCALAPPDATA%\Aeron and never writes there.
#   * The ONLY file it creates is the verification report at -OutputPath. If
#     -OutputPath names a directory that does not exist, that directory is created.
#   * It never terminates an AERON instance it did not start. The only process it
#     will ever stop is one it launched itself, and only to clean up after an
#     aborted run.
#
# PREREQUISITE
#   Aeron.Desktop.exe is published framework-dependent (--self-contained false,
#   net10.0-windows) and requires the .NET 10 LTS Windows Desktop Runtime (x64)
#   (Microsoft.WindowsDesktop.App 10.0.x). The base .NET Runtime alone is NOT enough.
#   The script verifies this prerequisite and refuses to proceed if it is absent.
#
# USAGE ON APEX (Windows 11 25H2+, Build >= 26200)
#
#   # 0. Preflight only - verify the runtime, the executable and the machine. No launch.
#   pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
#        -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' `
#        -PreflightOnly
#
#   # 1. Full automated sweep. Starts and stops AERON only. Requires the operator
#   #    to complete the explicit tray Exit before the operator-exit wait expires.
#   pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
#        -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' `
#        -HideRestoreCycles 5 `
#        -OutputPath 'C:\aeron-verify\t9-automated-report.txt'
#
#   # 2. Observe the current state without changing anything (e.g. after a manual
#   #    restore). Exactly one instance must be running; exit 1 otherwise.
#   pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
#        -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' -ObserveOnly
#
#   # 2b. The same, additionally requiring a visible main window (a non-zero window
#   #       handle), which is what a successful restore from the tray must produce.
#   pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
#        -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' `
#        -ObserveOnly -RequireVisibleWindow
#
#   # 3. Resource measurement (idle CPU / working set / GPU) - reuses the M1 helper.
#   pwsh -NoProfile -File scripts/measure-apex-m1.ps1 -SampleSeconds 10
#
#   # 4. SYNTAX CHECK - run this BEFORE the sweep. It parses the script with the real
#   #      PowerShell parser without executing it, so a syntax error cannot waste an
#   #      APEX session.
#   pwsh -NoProfile -Command "$e=$null;$t=$null;[void][System.Management.Automation.Language.Parser]::ParseFile('.\scripts\verify-apex-t9.ps1',[ref]$t,[ref]$e); if($e.Count){$e|ForEach-Object{Write-Host $_.Message}; exit 1}else{Write-Host 'PARSE OK'}"
#
#   # 5. The scripted test suite for this file (runs the real exit-code contract).
#   pwsh -NoProfile -File scripts/test-verify-apex-t9.ps1

[CmdletBinding()]
param(
    # Path to the published, framework-dependent Aeron.Desktop.exe to verify.
    # Validated in the script body, not by the parameter binder, so that every
    # invalid invocation exits 2 (the script could not run) rather than 1.
    [string]$ExecutablePath,

    # Number of hide/restore cycles to exercise. 0 disables the cycle test.
    # Valid range: 0-50.
    [string]$HideRestoreCycles = '5',

    # Seconds to wait after each launch before asserting the process is alive and stable.
    # Valid range: 2-60.
    [string]$StartupSettleSeconds = '8',

    # Seconds to wait after requesting a window close before asserting the process survived.
    # Valid range: 1-30.
    [string]$CloseSettleSeconds = '3',

    # Seconds to wait for the operator to perform the explicit tray Exit. 0 disables
    # the wait, in which case the clean-shutdown assertion is evaluated immediately.
    # Valid range: 0-900.
    [string]$OperatorExitWaitSeconds = '120',

    # Verify the prerequisite and the machine only. Starts nothing.
    [switch]$PreflightOnly,

    # Observe the current AERON state without launching, stopping or changing anything.
    [switch]$ObserveOnly,

    # In ObserveOnly mode, also require a visible main window (a non-zero handle).
    [switch]$RequireVisibleWindow,

    # Do not record the OmniRoute or Documents snapshot comparison.
    [switch]$SkipFolderSnapshot,

    # Optional: an OmniRoute installation directory to snapshot for change detection.
    # Read-only. If omitted, the OmniRoute check is reported as MANUAL only.
    [string]$OmniRoutePath,

    # Where to write the machine-readable report. Defaults to a temp file.
    [string]$OutputPath,

    # The operating-system build the T9 checklist requires. Parameterised so that the
    # scripted test suite can evaluate the contract on a non-APEX runner.
    # Valid range: 0-65535 (the largest possible Windows build number).
    [string]$MinimumOsBuild = '26200',

    # The desktop runtime the published executable requires, and the version prefix
    # that satisfies it. Parameterised for the same reason as -MinimumOsBuild.
    [string]$RequiredRuntimeName = 'Microsoft.WindowsDesktop.App',

    [string]$RequiredRuntimeVersionPrefix = '10.0.',

    # The process name of the application under verification.
    [string]$ProcessName = 'Aeron.Desktop',

    # The folder name the application uses under %LOCALAPPDATA%.
    [string]$StateDirectoryName = 'Aeron'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:Invariant = [System.Globalization.CultureInfo]::InvariantCulture
$script:Results = [System.Collections.Generic.List[object]]::new()
$script:ReportWriter = $null
$script:ReportPath = ''
$script:StartedProcessIds = [System.Collections.Generic.List[int]]::new()
$script:CompletedNormally = $false

# ---------------------------------------------------------------------------
# Result recording
# ---------------------------------------------------------------------------

function Add-Result {
    param(
        [Parameter(Mandatory = $true)][string]$Id,
        [Parameter(Mandatory = $true)][string]$Item,
        [Parameter(Mandatory = $true)][ValidateSet('AUTO', 'MANUAL')][string]$Method,
        [Parameter(Mandatory = $true)][string]$Status,
        [Parameter(Mandatory = $true)][string]$Evidence,
        [string]$ManualAction = ''
    )

    $script:Results.Add([PSCustomObject]@{
        Id       = $Id
        Item     = $Item
        Method   = $Method
        Status   = $Status
        Evidence = $Evidence
        Manual   = $ManualAction
    })
}

# Parse and range-check a numeric parameter. Every problem is collected rather
# than thrown, so the caller can report all of them at once.
function Convert-ToBoundedInt {
    param(
        [string]$Value,
        [int]$Min,
        [int]$Max,
        [string]$Name,
        [System.Collections.Generic.List[string]]$Problems
    )

    $parsed = 0
    if ([string]::IsNullOrWhiteSpace($Value)) {
        $Problems.Add("-$Name must be an integer between $Min and $Max; it was empty.")
        return $Min
    }
    if (-not [int]::TryParse($Value.Trim(), [ref]$parsed)) {
        $Problems.Add("-$Name must be an integer between $Min and $Max; got '$Value'.")
        return $Min
    }
    if ($parsed -lt $Min -or $parsed -gt $Max) {
        $Problems.Add("-$Name must be between $Min and $Max; got $parsed.")
        return $Min
    }
    return $parsed
}

# The parameter contract is enforced here, in the script body, and not by the
# PowerShell parameter binder. A binder rejection happens before the body runs
# and PowerShell maps it to exit code 1, which is indistinguishable from a
# failed assertion. Validating here means EVERY invalid invocation exits 2:
# the script could not perform its function.
function Add-ParameterProblems {
    param([System.Collections.Generic.List[string]]$Problems)

    if ([string]::IsNullOrWhiteSpace($ExecutablePath)) {
        $Problems.Add('-ExecutablePath must be a non-empty path to the published Aeron.Desktop.exe.')
    }
    if ([string]::IsNullOrWhiteSpace($RequiredRuntimeName)) {
        $Problems.Add('-RequiredRuntimeName must not be empty.')
    }
    if ([string]::IsNullOrWhiteSpace($RequiredRuntimeVersionPrefix)) {
        $Problems.Add('-RequiredRuntimeVersionPrefix must not be empty.')
    }
    if ([string]::IsNullOrWhiteSpace($ProcessName)) {
        $Problems.Add('-ProcessName must not be empty.')
    }
    if ([string]::IsNullOrWhiteSpace($StateDirectoryName)) {
        $Problems.Add('-StateDirectoryName must not be empty.')
    }

    $null = Convert-ToBoundedInt -Value $HideRestoreCycles -Min 0 -Max 50 -Name 'HideRestoreCycles' -Problems $Problems
    $null = Convert-ToBoundedInt -Value $StartupSettleSeconds -Min 2 -Max 60 -Name 'StartupSettleSeconds' -Problems $Problems
    $null = Convert-ToBoundedInt -Value $CloseSettleSeconds -Min 1 -Max 30 -Name 'CloseSettleSeconds' -Problems $Problems
    $null = Convert-ToBoundedInt -Value $OperatorExitWaitSeconds -Min 0 -Max 900 -Name 'OperatorExitWaitSeconds' -Problems $Problems
    $null = Convert-ToBoundedInt -Value $MinimumOsBuild -Min 0 -Max 65535 -Name 'MinimumOsBuild' -Problems $Problems
}

function Write-Line {
    param([string]$Text = '')
    Write-Host $Text
    if ($null -ne $script:ReportWriter) { $script:ReportWriter.WriteLine($Text) }
}

function Write-ResultTable {
    $text = ($script:Results | Format-Table -AutoSize -Wrap | Out-String -Width 220)
    if (-not [string]::IsNullOrWhiteSpace($text)) { Write-Line $text }
}

# Writes to the report only, never to the console. Used for the machine-readable
# block so that a stable, unwrapped, parseable record exists alongside the
# human-readable table.
function Write-ReportOnly {
    param([string]$Text = '')
    if ($null -ne $script:ReportWriter) { $script:ReportWriter.WriteLine($Text) }
}

# One stable line per result:
#   RESULT|<id>|<method>|<status>|<evidence with newlines and pipes flattened>
# The pipe is flattened so that the line cannot be ambiguous to a parser.
function Write-MachineSummary {
    Write-ReportOnly '=== MACHINE-READABLE SUMMARY ==='
    foreach ($r in $script:Results) {
        $evidence = ("$($r.Evidence)" -replace '[\r\n]+', ' ' -replace '\|', '/')
        Write-ReportOnly "RESULT|$($r.Id)|$($r.Method)|$($r.Status)|$evidence"
    }
    Write-ReportOnly '=== END MACHINE-READABLE SUMMARY ==='
}

# ---------------------------------------------------------------------------
# Environment helpers (all read-only)
# ---------------------------------------------------------------------------

function Get-AeronProcesses {
    @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue)
}

function Get-AeronStateDir {
    if ([string]::IsNullOrWhiteSpace($env:LOCALAPPDATA)) { return $null }
    $dir = Join-Path $env:LOCALAPPDATA $StateDirectoryName
    if (Test-Path -LiteralPath $dir -PathType Container) { return $dir }
    return $null
}

# Resolve the installed desktop runtime. Reads the dotnet host first, then falls
# back to the shared framework directory so that a runtime-only installation (with
# no SDK and no dotnet host on PATH) is still detected.
function Get-DesktopRuntime {
    param(
        [string]$RuntimeName = 'Microsoft.WindowsDesktop.App',
        [string]$VersionPrefix = '10.0.'
    )

    $found = [System.Collections.Generic.List[string]]::new()

    $dotnetCmd = Get-Command -Name 'dotnet' -CommandType Application -ErrorAction SilentlyContinue
    if ($null -ne $dotnetCmd) {
        try {
            foreach ($line in @(& $dotnetCmd.Source --list-runtimes 2>$null)) {
                $trimmed = "$line".Trim()
                if ($trimmed.StartsWith("$RuntimeName $VersionPrefix")) { $found.Add($trimmed) }
            }
        }
        catch {
            # A broken dotnet host must not abort the run; the fallback below decides.
        }
    }

    if ($found.Count -eq 0) {
        $dotnetRoot = $env:DOTNET_ROOT
        if ([string]::IsNullOrWhiteSpace($dotnetRoot)) {
            $programFiles = $env:ProgramFiles
            if (-not [string]::IsNullOrWhiteSpace($programFiles)) { $dotnetRoot = Join-Path $programFiles 'dotnet' }
        }
        if (-not [string]::IsNullOrWhiteSpace($dotnetRoot)) {
            $shared = Join-Path (Join-Path $dotnetRoot 'shared') $RuntimeName
            if (Test-Path -LiteralPath $shared -PathType Container) {
                try {
                    foreach ($dir in (Get-ChildItem -LiteralPath $shared -Directory -ErrorAction SilentlyContinue)) {
                        if ($dir.Name.StartsWith($VersionPrefix)) { $found.Add("$RuntimeName $($dir.Name) [shared framework]") }
                    }
                }
                catch {
                    # Unreadable shared framework directory.
                }
            }
        }
    }

    return $found
}

# A bounded, reparse-point-safe walk. It never follows junctions or symlinks, so it
# cannot loop or wander outside the requested root, and it stops at -MaxFiles so a
# very large tree cannot stall an APEX session.
function Get-Snapshot {
    param(
        [Parameter(Mandatory = $true)][string]$Root,
        [string[]]$Exclude = @(),
        [int]$MaxFiles = 20000
    )

    $map = @{}

    if (-not (Test-Path -LiteralPath $Root -PathType Container)) {
        return [PSCustomObject]@{ Root = $Root; Exists = $false; Files = $map; Truncated = $false; FileCount = 0 }
    }

    $stack = [System.Collections.Generic.Stack[string]]::new()
    $stack.Push($Root)
    $truncated = $false

    while ($stack.Count -gt 0 -and -not $truncated) {
        $dir = $stack.Pop()
        $entries = @()
        try { $entries = @(Get-ChildItem -LiteralPath $dir -Force -ErrorAction SilentlyContinue) } catch { $entries = @() }

        foreach ($entry in $entries) {
            if ($entry.PSIsContainer) {
                if (($entry.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -eq 0) { $stack.Push($entry.FullName) }
            }
            else {
                if ($map.Count -ge $MaxFiles) { $truncated = $true; break }
                $map[$entry.FullName] = ''
            }
        }
    }

    foreach ($key in @($map.Keys)) {
        if ($Exclude -contains $key) { $map.Remove($key); continue }
        try {
            $map[$key] = (Get-FileHash -LiteralPath $key -Algorithm SHA256 -ErrorAction Stop).Hash
        }
        catch {
            # OS-locked file. Record it as an unreadable marker rather than failing the run.
            $map[$key] = '<unreadable>'
        }
    }

    return [PSCustomObject]@{
        Root      = $Root
        Exists    = $true
        Files     = $map
        Truncated = $truncated
        FileCount = $map.Count
    }
}

function Compare-Snapshot {
    param(
        [Parameter(Mandatory = $true)][hashtable]$Before,
        [Parameter(Mandatory = $true)][hashtable]$After
    )

    $added = @($After.Keys | Where-Object { -not $Before.ContainsKey($_) })
    $removed = @($Before.Keys | Where-Object { -not $After.ContainsKey($_) })
    $modified = @($After.Keys | Where-Object {
            $Before.ContainsKey($_) -and $Before[$_] -ne $After[$_]
        })
    return [PSCustomObject]@{ Added = $added; Removed = $removed; Modified = $modified }
}

function Get-LogFindings {
    param([Parameter(Mandatory = $true)][string]$StateDir)

    $logDir = Join-Path $StateDir 'logs'
    if (-not (Test-Path -LiteralPath $logDir -PathType Container)) {
        return [PSCustomObject]@{ Found = $false; Path = $logDir; Total = 0; ErrorCount = 0; Unhandled = 0; Sample = @() }
    }

    $files = @(Get-ChildItem -LiteralPath $logDir -File -Filter '*.jsonl' -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending)
    $total = 0; $errorCount = 0; $unhandled = 0; $sample = @()

    foreach ($f in $files) {
        try {
            $lines = @(Get-Content -LiteralPath $f.FullName -ErrorAction Stop)
        }
        catch {
            $sample += "UNREADABLE: $($f.Name)"
            continue
        }
        $total += $lines.Count
        foreach ($ln in $lines) {
            if ($ln -match '"level"\s*:\s*"(Error|Fatal|Critical)"') { $errorCount++ }
            if ($ln -match '(?i)unhandled exception|first chance exception') { $unhandled++ }
        }
        if ($sample.Count -lt 5) { $sample += "$($f.Name): $($lines.Count) line(s)" }
    }

    return [PSCustomObject]@{
        Found      = ($files.Count -gt 0)
        Path       = $logDir
        Total      = $total
        ErrorCount = $errorCount
        Unhandled  = $unhandled
        Sample     = $sample
    }
}

# ---------------------------------------------------------------------------
# Report file
# ---------------------------------------------------------------------------

function Resolve-ReportPath {
    param([string]$Path)

    if ([string]::IsNullOrWhiteSpace($Path)) {
        $name = "aeron-t9-automated-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss', $script:Invariant)).txt"
        return (Join-Path ([System.IO.Path]::GetTempPath()) $name)
    }

    $full = [System.IO.Path]::GetFullPath($Path)
    $dir = [System.IO.Path]::GetDirectoryName($full)
    if ([string]::IsNullOrWhiteSpace($dir)) { $dir = (Get-Location).Path }

    if (-not (Test-Path -LiteralPath $dir -PathType Container)) {
        New-Item -ItemType Directory -Path $dir -Force -ErrorAction Stop | Out-Null
    }

    if (Test-Path -LiteralPath $full -PathType Container) {
        throw "The output path '$full' is a directory, not a file."
    }

    return $full
}

function Close-Report {
    if ($null -ne $script:ReportWriter) {
        try { $script:ReportWriter.Flush() } catch { }
        try { $script:ReportWriter.Dispose() } catch { }
        $script:ReportWriter = $null
    }
}

# The report must exist and must not be empty. A run that cannot record its own
# findings has not succeeded, whatever its assertions said.
function Test-ReportWritten {
    try {
        if (-not (Test-Path -LiteralPath $script:ReportPath -PathType Leaf)) { return $false }
        return ((Get-Item -LiteralPath $script:ReportPath).Length -gt 0)
    }
    catch {
        return $false
    }
}

# Stop only the processes this script started. Used to clean up after an aborted
# run so that a stray instance is never left behind.
function Stop-StartedProcesses {
    foreach ($targetPid in $script:StartedProcessIds) {
        $existing = Get-Process -Id $targetPid -ErrorAction SilentlyContinue
        if ($null -ne $existing) {
            try { Stop-Process -Id $targetPid -Force -ErrorAction Stop } catch { }
        }
    }
    $script:StartedProcessIds.Clear()
}

# ===========================================================================
# MAIN FLOW
# ===========================================================================

try {
    # -----------------------------------------------------------------------
    # Parameter and mode validation. An invalid invocation is a usage problem:
    # the script could not perform its function, so it exits 2.
    # -----------------------------------------------------------------------
    $parameterProblems = [System.Collections.Generic.List[string]]::new()
    Add-ParameterProblems -Problems $parameterProblems
    if ($parameterProblems.Count -gt 0) {
        Write-Host "FATAL: the invocation is invalid."
        foreach ($problem in $parameterProblems) { Write-Host "  INVALID PARAMETER: $problem" }
        Write-Host "The script cannot run. Exit 2."
        exit 2
    }

    $cyclesToRun = Convert-ToBoundedInt -Value $HideRestoreCycles -Min 0 -Max 50 -Name 'HideRestoreCycles' -Problems $parameterProblems
    $startupWait = Convert-ToBoundedInt -Value $StartupSettleSeconds -Min 2 -Max 60 -Name 'StartupSettleSeconds' -Problems $parameterProblems
    $closeWait = Convert-ToBoundedInt -Value $CloseSettleSeconds -Min 1 -Max 30 -Name 'CloseSettleSeconds' -Problems $parameterProblems
    $operatorExitWait = Convert-ToBoundedInt -Value $OperatorExitWaitSeconds -Min 0 -Max 900 -Name 'OperatorExitWaitSeconds' -Problems $parameterProblems
    $osBaseline = Convert-ToBoundedInt -Value $MinimumOsBuild -Min 0 -Max 65535 -Name 'MinimumOsBuild' -Problems $parameterProblems

    if ($PreflightOnly -and $ObserveOnly) {
        Write-Host "FATAL: -PreflightOnly and -ObserveOnly are mutually exclusive."
        exit 2
    }

    # -----------------------------------------------------------------------
    # Open the report. A report that cannot be created is an environment
    # failure, not an assertion failure.
    # -----------------------------------------------------------------------
    try {
        $script:ReportPath = Resolve-ReportPath -Path $OutputPath
        $script:ReportWriter = [System.IO.StreamWriter]::new($script:ReportPath, $false, [System.Text.UTF8Encoding]::new($false))
    }
    catch {
        Write-Host "FATAL: the verification report could not be created. $($_.Exception.Message)"
        Write-Host "The script cannot record its findings without a report. Exit 2."
        exit 2
    }

    $mode = 'FULL SWEEP'
    if ($PreflightOnly) { $mode = 'PREFLIGHT ONLY' }
    elseif ($ObserveOnly) { $mode = 'OBSERVE ONLY' }

    Write-Line "AERON - T9 AUTOMATED VERIFICATION REPORT"
    Write-Line "Generated (UTC) : $((Get-Date).ToUniversalTime().ToString('o', $script:Invariant))"
    Write-Line "Host            : $env:COMPUTERNAME"
    $osInfo = $null
    try { $osInfo = Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction Stop } catch { $osInfo = $null }
    $osCaption = if ($null -ne $osInfo) { "$($osInfo.Caption) build $($osInfo.BuildNumber)" } else { 'unavailable' }
    Write-Line "OS              : $osCaption"
    Write-Line "Executable      : $ExecutablePath"
    Write-Line "Mode            : $mode"
    Write-Line ""
    Write-Line "This report contains AUTOMATED observations only. Items marked [MANUAL] still"
    Write-Line "require human observation on the physical APEX machine. A run of this script"
    Write-Line "is NOT a substitute for the manual checklist."
    Write-Line ""

    # -----------------------------------------------------------------------
    # PREFLIGHT - prerequisites. A missing prerequisite is an environment
    # problem and is reported as BLOCKED, never as an assertion failure.
    # -----------------------------------------------------------------------
    Write-Line "=== PREFLIGHT ==="

    $preflightProblems = [System.Collections.Generic.List[string]]::new()

    $osBuild = [System.Environment]::OSVersion.Version.Build
    $osCompliant = ($osBuild -ge $osBaseline)
    if (-not $osCompliant) {
        $preflightProblems.Add("The operating system build is $osBuild; the T9 checklist requires build $osBaseline or newer.")
    }
    Add-Result -Id 'T9-01a' -Item "Machine OS baseline (Build >= $osBaseline)" -Method 'AUTO' `
        -Status $(if ($osCompliant) { 'PASS' } else { 'BLOCKED' }) `
        -Evidence "Build $osBuild $(if ($osCompliant) { '(compliant)' } else { '(PREREQUISITE NOT MET - requires build ' + $osBaseline + ' or newer)' })"

    $desktopRuntime = @(Get-DesktopRuntime -RuntimeName $RequiredRuntimeName -VersionPrefix $RequiredRuntimeVersionPrefix)
    $runtimeOk = ($desktopRuntime.Count -gt 0)
    if (-not $runtimeOk) {
        $preflightProblems.Add("$RequiredRuntimeName $RequiredRuntimeVersionPrefix* is NOT installed. The published executable is framework-dependent and needs the Windows Desktop Runtime (x64).")
    }
    Add-Result -Id 'T9-01b' -Item "$RequiredRuntimeName $RequiredRuntimeVersionPrefix* (Windows Desktop Runtime, x64) present" -Method 'AUTO' `
        -Status $(if ($runtimeOk) { 'PASS' } else { 'BLOCKED' }) `
        -Evidence $(if ($runtimeOk) { ($desktopRuntime -join ' | ') } else { 'NOT FOUND - install the Windows Desktop Runtime (x64)' })

    $exeOk = (Test-Path -LiteralPath $ExecutablePath -PathType Leaf)
    if (-not $exeOk) {
        $preflightProblems.Add("The executable '$ExecutablePath' does not exist.")
    }
    Add-Result -Id 'T9-01c' -Item 'Published executable present' -Method 'AUTO' `
        -Status $(if ($exeOk) { 'PASS' } else { 'BLOCKED' }) `
        -Evidence $ExecutablePath

    if ($exeOk) {
        try {
            $exeInfo = Get-Item -LiteralPath $ExecutablePath -ErrorAction Stop
            $exeHash = (Get-FileHash -LiteralPath $ExecutablePath -Algorithm SHA256 -ErrorAction Stop).Hash
            Add-Result -Id 'T9-01d' -Item 'Executable identity (SHA-256) for the record' -Method 'AUTO' `
                -Status 'PASS' -Evidence "sha256=$exeHash size=$($exeInfo.Length)B modified=$($exeInfo.LastWriteTimeUtc.ToString('o', $script:Invariant))"
        }
        catch {
            $preflightProblems.Add("The executable '$ExecutablePath' could not be read: $($_.Exception.Message)")
            Add-Result -Id 'T9-01d' -Item 'Executable identity (SHA-256) for the record' -Method 'AUTO' `
                -Status 'BLOCKED' -Evidence "The executable could not be read: $($_.Exception.Message)"
        }
    }

    if ($preflightProblems.Count -gt 0) {
        Write-Line ""
        Write-Line "Preflight failed. Refusing to continue. No process was started."
        foreach ($problem in $preflightProblems) { Write-Line "  PREREQUISITE NOT MET: $problem" }
        Add-Result -Id 'T9-00' -Item 'Preflight gate' -Method 'AUTO' -Status 'BLOCKED' `
            -Evidence 'One or more prerequisites were not met; no launch attempted.'
        Write-ResultTable
        Write-MachineSummary
        Write-Line ""
        Write-Line "Report written to: $script:ReportPath"
        Close-Report
        if (-not (Test-ReportWritten)) {
            Write-Host "FATAL: the verification report was not written to '$script:ReportPath'."
            $script:CompletedNormally = $true
            exit 2
        }
        $script:CompletedNormally = $true
        exit 2
    }

    # -----------------------------------------------------------------------
    # OBSERVE ONLY - read the current state. Starts nothing, stops nothing.
    # -----------------------------------------------------------------------
    if ($ObserveOnly) {
        Write-Line ""
        Write-Line "=== OBSERVE ONLY (no process started, nothing terminated) ==="

        $observed = @(Get-AeronProcesses)
        $count = $observed.Count

        if ($count -eq 0) {
            Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'FAIL' `
                -Evidence "No $ProcessName process is running. A single running instance is required for a successful observation."
            Write-Line "No $ProcessName process is running."
        }
        elseif ($count -eq 1) {
            $handle = 0
            $refreshed = $false
            try {
                $observed[0].Refresh()
                $handle = $observed[0].MainWindowHandle.ToInt64()
                $refreshed = $true
            }
            catch {
                $handle = 0
            }

            $windowState = if ($handle -eq 0) { 'no visible main window (hidden to tray)' } else { "visible main window (handle $handle)" }

            if ($RequireVisibleWindow -and $handle -eq 0) {
                Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'FAIL' `
                    -Evidence "PID $($observed[0].Id); $windowState; process count=$count. -RequireVisibleWindow was requested and the main window handle is 0."
            }
            else {
                Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'PASS' `
                    -Evidence "PID $($observed[0].Id); $windowState; process count=$count; window handle readable=$refreshed"
            }

            Write-Line "PID $($observed[0].Id): $windowState"
        }
        else {
            $pids = (($observed | ForEach-Object { $_.Id }) -join ', ')
            Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'FAIL' `
                -Evidence "Expected exactly 1 $ProcessName process, found $count (PIDs: $pids). Multiple instances are NOT a successful single-instance observation."
            Write-Line "Expected exactly 1 $ProcessName process, found $count (PIDs: $pids)."
        }

        Write-ResultTable
        Write-MachineSummary
        Write-Line ""
        Write-Line "Report written to: $script:ReportPath"
        Close-Report

        if (-not (Test-ReportWritten)) {
            Write-Host "FATAL: the verification report was not written to '$script:ReportPath'."
            $script:CompletedNormally = $true
            exit 2
        }

        $observeFails = @($script:Results | Where-Object { $_.Method -eq 'AUTO' -and $_.Status -eq 'FAIL' })
        $script:CompletedNormally = $true
        if ($observeFails.Count -gt 0) { exit 1 }
        exit 0
    }

    # -----------------------------------------------------------------------
    # PREFLIGHT ONLY - the prerequisites are verified above; nothing else runs.
    # -----------------------------------------------------------------------
    if ($PreflightOnly) {
        Write-Line ""
        Write-Line "Preflight only requested - no process was started."
        Add-Result -Id 'T9-00' -Item 'Preflight-only run' -Method 'AUTO' -Status 'PASS' `
            -Evidence 'Runtime and executable verified; no launch performed.'
        Write-ResultTable
        Write-MachineSummary
        Write-Line ""
        Write-Line "Report written to: $script:ReportPath"
        Close-Report
        if (-not (Test-ReportWritten)) {
            Write-Host "FATAL: the verification report was not written to '$script:ReportPath'."
            $script:CompletedNormally = $true
            exit 2
        }
        $script:CompletedNormally = $true
        exit 0
    }

    # -----------------------------------------------------------------------
    # FULL SWEEP
    # -----------------------------------------------------------------------

    # Baseline folder snapshots (read-only). The two snapshots are independent:
    # an OmniRoute path can be supplied even when the Documents folder is absent.
    $documentsPath = $null
    if (-not [string]::IsNullOrWhiteSpace($env:USERPROFILE)) {
        $candidate = Join-Path $env:USERPROFILE 'Documents'
        if (Test-Path -LiteralPath $candidate -PathType Container) { $documentsPath = $candidate }
    }

    $documentsBefore = $null
    $omniBefore = $null
    $omniRoot = $null

    if (-not $SkipFolderSnapshot) {
        if ($null -ne $documentsPath) {
            $documentsBefore = Get-Snapshot -Root $documentsPath -Exclude @($script:ReportPath)
        }
        if (-not [string]::IsNullOrWhiteSpace($OmniRoutePath) -and (Test-Path -LiteralPath $OmniRoutePath -PathType Container)) {
            $omniRoot = (Resolve-Path -LiteralPath $OmniRoutePath).Path
            $omniBefore = Get-Snapshot -Root $omniRoot -Exclude @($script:ReportPath)
        }
    }

    Write-Line ""
    Write-Line "=== LIFECYCLE ==="

    $preExisting = @(Get-AeronProcesses)
    if ($preExisting.Count -gt 0) {
        Write-Line "WARNING: $($preExisting.Count) $ProcessName process(es) already running. Close them first for a clean test."
        Add-Result -Id 'T9-02a' -Item 'Clean starting state' -Method 'AUTO' -Status 'FAIL' `
            -Evidence "$($preExisting.Count) pre-existing $ProcessName process(es) detected (PIDs: $(($preExisting | ForEach-Object { $_.Id }) -join ', '))"
    }
    else {
        Add-Result -Id 'T9-02a' -Item 'Clean starting state' -Method 'AUTO' -Status 'PASS' `
            -Evidence "No $ProcessName process was running before the test."
    }

    try {
        $proc = Start-Process -FilePath $ExecutablePath -PassThru -ErrorAction Stop
        $script:StartedProcessIds.Add($proc.Id)
    }
    catch {
        Write-Line ""
        Write-Line "FATAL: the executable could not be started. $($_.Exception.Message)"
        Add-Result -Id 'T9-02b' -Item 'Application starts and stays alive' -Method 'AUTO' -Status 'BLOCKED' `
            -Evidence "The executable could not be started: $($_.Exception.Message)"
        Write-ResultTable
        Write-MachineSummary
        Write-Line ""
        Write-Line "Report written to: $script:ReportPath"
        Close-Report
        if (-not (Test-ReportWritten)) {
            Write-Host "FATAL: the verification report was not written to '$script:ReportPath'."
            $script:CompletedNormally = $true
            exit 2
        }
        $script:CompletedNormally = $true
        exit 2
    }

    Start-Sleep -Seconds $startupWait
    $running = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue

    $startupOk = ($null -ne $running)
    $windowHandle = 0
    if ($startupOk) {
        try {
            $running.Refresh()
            $windowHandle = $running.MainWindowHandle.ToInt64()
        }
        catch {
            $windowHandle = 0
        }
    }
    Add-Result -Id 'T9-02b' -Item 'Application starts and stays alive' -Method 'AUTO' `
        -Status $(if ($startupOk) { 'PASS' } else { 'FAIL' }) `
        -Evidence "PID $($proc.Id) started; alive after ${StartupSettleSeconds}s = $startupOk; main window handle = $windowHandle"

    Add-Result -Id 'T9-02c' -Item 'Rendering, DPI clarity, OS baseline banner, no console/browser window, no firewall prompt' `
        -Method 'MANUAL' -Status 'NOT VERIFIED' -Evidence 'Not observable from a script.' `
        -ManualAction 'Look at the screen: crisp native dark window, no console window, no firewall dialog, banner reports compliant.'

    $stateDir = Get-AeronStateDir
    if ($null -ne $stateDir) {
        $cfg = Join-Path $stateDir 'config'
        $data = Join-Path $stateDir 'data'
        $logs = Join-Path $stateDir 'logs'
        $cfgOk = (Test-Path -LiteralPath $cfg -PathType Container)
        $dataOk = (Test-Path -LiteralPath $data -PathType Container)
        $logsOk = (Test-Path -LiteralPath $logs -PathType Container)
        Add-Result -Id 'T9-02d' -Item "Application state directories created under %LOCALAPPDATA%\\$StateDirectoryName" -Method 'AUTO' `
            -Status $(if ($cfgOk -and $dataOk -and $logsOk) { 'PASS' } else { 'FAIL' }) `
            -Evidence "config=$cfgOk data=$dataOk logs=$logsOk (root: $stateDir)"
    }
    else {
        Add-Result -Id 'T9-02d' -Item "Application state directories created under %LOCALAPPDATA%\\$StateDirectoryName" -Method 'AUTO' `
            -Status 'FAIL' -Evidence "No %LOCALAPPDATA%\\$StateDirectoryName directory found after launch."
    }

    # -----------------------------------------------------------------------
    # T9-03  CLOSE WITH X  (CloseMainWindow sends WM_CLOSE - the same message
    #         the X button sends, so this exercises the real close path.)
    # -----------------------------------------------------------------------
    if ($startupOk) {
        $closed = $false
        try { $closed = $running.CloseMainWindow() } catch { $closed = $false }
        Start-Sleep -Seconds $closeWait
        $after = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
        $survived = ($null -ne $after)
        $hidden = $true
        $afterHandle = 0
        if ($survived) {
            try {
                $after.Refresh()
                $afterHandle = $after.MainWindowHandle.ToInt64()
                $hidden = ($afterHandle -eq 0)
            }
            catch {
                $hidden = $false
            }
        }
        Add-Result -Id 'T9-03a' -Item 'X (close) hides to tray and does NOT exit' -Method 'AUTO' `
            -Status $(if ($closed -and $survived -and $hidden) { 'PASS' } else { 'FAIL' }) `
            -Evidence "CloseMainWindow requested=$closed; process alive after close=$survived; main window handle after close=$afterHandle (0 = hidden, no visible window)"

        Add-Result -Id 'T9-03b' -Item 'Tray icon visible in the notification area / overflow' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'Not observable from a script.' `
            -ManualAction 'Look at the taskbar notification area (and its overflow flyout): the AERON icon must be present with a tooltip.'

        # -------------------------------------------------------------------
        # T9-04  RESTORE FROM TRAY  (the operator restores; the script observes)
        # -------------------------------------------------------------------
        Add-Result -Id 'T9-04a' -Item 'Restore from tray (double-click icon or Open AERON)' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'The script cannot click the tray icon.' `
            -ManualAction "Double-click the tray icon (or right-click > Open AERON). The window must come back to the foreground, then run: pwsh -NoProfile -File scripts/verify-apex-t9.ps1 -ExecutablePath <path> -ObserveOnly -RequireVisibleWindow to confirm the window handle is non-zero (exit 0)."

        # -------------------------------------------------------------------
        # T9-05  REPEATED HIDE / RESTORE CYCLES
        # -------------------------------------------------------------------
        if ($cyclesToRun -gt 0) {
            $cycleFailures = @()
            for ($i = 1; $i -le $cyclesToRun; $i++) {
                $p = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
                if ($null -eq $p) { $cycleFailures += "cycle $i : process gone"; continue }
                try { $p.Refresh() } catch { $cycleFailures += "cycle $i : process unreadable"; continue }
                if ($p.MainWindowHandle.ToInt64() -eq 0) {
                    $cycleFailures += "cycle $i : window was already hidden before the close request"
                    continue
                }
                [void]$p.CloseMainWindow()
                Start-Sleep -Seconds $closeWait
                $p2 = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
                if ($null -eq $p2) { $cycleFailures += "cycle $i : process exited"; continue }
                try { $p2.Refresh() } catch { $cycleFailures += "cycle $i : process unreadable after close"; continue }
                if ($p2.MainWindowHandle.ToInt64() -ne 0) { $cycleFailures += "cycle $i : window did not hide" }
                Start-Sleep -Seconds 1
            }
            $procCount = @(Get-AeronProcesses).Count
            Add-Result -Id 'T9-05a' -Item 'Repeated hide/restore cycles keep the process alive with no duplicate instances' -Method 'AUTO' `
                -Status $(if ($cycleFailures.Count -eq 0 -and $procCount -eq 1) { 'PASS' } else { 'FAIL' }) `
                -Evidence "$cyclesToRun close cycles requested; failures=$($cycleFailures.Count); $ProcessName process count=$procCount $(if ($cycleFailures.Count) { '; detail: ' + ($cycleFailures -join '; ') } else { '' })"

            Add-Result -Id 'T9-05b' -Item 'No duplicate tray icons across repeated cycles' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                -Evidence 'Not observable from a script.' `
                -ManualAction 'After the cycles, confirm the notification area contains exactly ONE AERON icon.'
        }

        # -------------------------------------------------------------------
        # T9-06  SINGLE INSTANCE
        # -------------------------------------------------------------------
        $second = $null
        $secondExited = $false
        $secondCode = $null
        try {
            $second = Start-Process -FilePath $ExecutablePath -PassThru -ErrorAction Stop
            $script:StartedProcessIds.Add($second.Id)
            $secondExited = $second.WaitForExit(20000)
            if ($secondExited) { $secondCode = $second.ExitCode }
        }
        catch {
            $secondExited = $false
        }

        $firstAlive = ($null -ne (Get-Process -Id $proc.Id -ErrorAction SilentlyContinue))
        $instanceCount = @(Get-AeronProcesses).Count

        # If the second instance did not exit it is a stray process this script
        # started; stop it so it cannot corrupt the rest of the run.
        if ($null -ne $second -and -not $secondExited) {
            try { Stop-Process -Id $second.Id -Force -ErrorAction Stop } catch { }
            $script:StartedProcessIds.Remove($second.Id) | Out-Null
            $instanceCount = @(Get-AeronProcesses).Count
        }

        Add-Result -Id 'T9-06a' -Item 'Second launch exits immediately with code 0 and does not create a second instance' -Method 'AUTO' `
            -Status $(if ($secondExited -and ($secondCode -eq 0) -and $firstAlive -and $instanceCount -eq 1) { 'PASS' } else { 'FAIL' }) `
            -Evidence "second instance exited within 20s=$secondExited exitCode=$secondCode; first instance still alive=$firstAlive; $ProcessName process count=$instanceCount"

        Add-Result -Id 'T9-06b' -Item 'The existing window restores to the foreground on second launch' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'Foreground activation is not observable from a script.' `
            -ManualAction 'With AERON hidden in the tray, launch it again and confirm the existing window comes to the foreground.'
    }

    # -----------------------------------------------------------------------
    # T9-07 / T9-08  EXPLICIT EXIT AND RELIABILITY
    # -----------------------------------------------------------------------
    $stillRunning = @(Get-AeronProcesses)
    if ($stillRunning.Count -gt 0) {
        Add-Result -Id 'T9-07a' -Item 'Explicit Exit (tray menu) removes the tray icon and leaves no lingering process' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'Script cannot click the tray context menu.' `
            -ManualAction 'Right-click the tray icon > Exit AERON. Then confirm: icon gone immediately, no ghost icon, and zero Aeron.Desktop entries in Task Manager.'

        if ($operatorExitWait -gt 0) {
            Write-Line ""
            Write-Line ">>> OPERATOR ACTION: right-click the AERON tray icon and choose 'Exit AERON'."
            Write-Line ">>> Waiting up to $operatorExitWait seconds for the process to exit."
            $deadline = (Get-Date).AddSeconds($operatorExitWait)
            while ((Get-Date) -lt $deadline) {
                if (@(Get-AeronProcesses).Count -eq 0) { break }
                Start-Sleep -Seconds 2
            }
        }
        else {
            Write-Line ""
            Write-Line ">>> Operator exit wait disabled (-OperatorExitWaitSeconds 0)."
        }
    }

    $remaining = @(Get-AeronProcesses)
    Add-Result -Id 'T9-08a' -Item 'Clean shutdown state after the operator performs the explicit exit' -Method 'AUTO' `
        -Status $(if ($remaining.Count -eq 0) { 'PASS' } else { 'FAIL' }) `
        -Evidence "$ProcessName processes still running after the explicit exit step: $($remaining.Count) $(if ($remaining.Count) { '(PIDs: ' + (($remaining | ForEach-Object { $_.Id }) -join ', ') + ')' } else { '' })"

    Add-Result -Id 'T9-08b' -Item 'Repeated cold start / exit cycles leave no orphan processes' -Method 'MANUAL' -Status 'NOT VERIFIED' `
        -Evidence 'Requires operator-driven restarts.' `
        -ManualAction 'Start and exit AERON three more times; after each exit confirm zero Aeron.Desktop processes and exactly one tray icon while running.'

    # -----------------------------------------------------------------------
    # T9-09 / T9-10 / T9-11  RESOURCE MEASUREMENT
    # -----------------------------------------------------------------------
    Write-Line ""
    Write-Line "=== RESOURCE MEASUREMENT (delegate) ==="

    Add-Result -Id 'T9-09a' -Item 'Idle CPU usage (target < 1.0%)' -Method 'MANUAL' -Status 'NOT VERIFIED' `
        -Evidence 'Measured by scripts/measure-apex-m1.ps1, which needs a running, settled instance.' `
        -ManualAction 'Launch AERON, wait 60s with no input, then run: pwsh -NoProfile -File scripts/measure-apex-m1.ps1 -SampleSeconds 10. Record the IdleCpuPercent value verbatim.'

    Add-Result -Id 'T9-10a' -Item 'Idle memory consumption (working set, target <= 120 MB)' -Method 'MANUAL' -Status 'NOT VERIFIED' `
        -Evidence 'Measured by scripts/measure-apex-m1.ps1.' `
        -ManualAction 'Same command as T9-09a. Record WorkingSetMB and PrivateMemoryMB verbatim. Do not round or restate an approved figure.'

    Add-Result -Id 'T9-11a' -Item 'GPU utilisation reporting' -Method 'MANUAL' -Status 'NOT VERIFIED' `
        -Evidence 'Reported by scripts/measure-apex-m1.ps1 as IntegratedGpuUsage.' `
        -ManualAction 'If IntegratedGpuUsage reports "N/A - verify manually in Task Manager", DO NOT record 0%. Open Task Manager > Performance > GPU, read the Aeron.Desktop engine figure, and record it verbatim.'

    # -----------------------------------------------------------------------
    # T9-12  LOGS AND ERROR HANDLING
    # -----------------------------------------------------------------------
    Write-Line ""
    Write-Line "=== LOGS AND ERROR HANDLING ==="

    $stateDir2 = Get-AeronStateDir
    if ($null -ne $stateDir2) {
        $findings = Get-LogFindings -StateDir $stateDir2
        Add-Result -Id 'T9-12a' -Item 'Application log is written' -Method 'AUTO' `
            -Status $(if ($findings.Found -and $findings.Total -gt 0) { 'PASS' } else { 'FAIL' }) `
            -Evidence "log dir=$($findings.Path); files with content: $($findings.Sample -join '; '); total lines=$($findings.Total)"

        Add-Result -Id 'T9-12b' -Item 'No unhandled exceptions or Error/Fatal log entries' -Method 'AUTO' `
            -Status $(if ($findings.Total -gt 0 -and $findings.ErrorCount -eq 0 -and $findings.Unhandled -eq 0) { 'PASS' } else { 'FAIL' }) `
            -Evidence "Error/Fatal/Critical entries=$($findings.ErrorCount); unhandled-exception matches=$($findings.Unhandled); total lines=$($findings.Total)"
    }
    else {
        Add-Result -Id 'T9-12a' -Item 'Application log is written' -Method 'AUTO' -Status 'FAIL' `
            -Evidence "No %LOCALAPPDATA%\\$StateDirectoryName directory found."
        Add-Result -Id 'T9-12b' -Item 'No unhandled exceptions or Error/Fatal log entries' -Method 'AUTO' -Status 'FAIL' `
            -Evidence 'No log directory found.'
    }

    Add-Result -Id 'T9-12c' -Item 'Error handling is graceful (no crash, no silent hang)' -Method 'MANUAL' -Status 'NOT VERIFIED' `
        -Evidence 'Requires human judgement about behaviour.' `
        -ManualAction 'Review the log tail for readable, non-crashing messages. Confirm the UI reports failures rather than dying silently.'

    # -----------------------------------------------------------------------
    # FOLDER-LEVEL NON-INTERFERENCE
    # -----------------------------------------------------------------------
    if (-not $SkipFolderSnapshot -and $null -ne $documentsPath) {
        $documentsAfter = Get-Snapshot -Root $documentsPath -Exclude @($script:ReportPath)
        $docDiff = Compare-Snapshot -Before $documentsBefore.Files -After $documentsAfter.Files
        Add-Result -Id 'T9-05c' -Item 'Zero files written to the Documents folder' -Method 'AUTO' `
            -Status $(if ($docDiff.Added.Count -eq 0 -and $docDiff.Removed.Count -eq 0 -and $docDiff.Modified.Count -eq 0) { 'PASS' } else { 'FAIL' }) `
            -Evidence "root=$documentsPath; added=$($docDiff.Added.Count); removed=$($docDiff.Removed.Count); modified=$($docDiff.Modified.Count) $(if ($docDiff.Added.Count) { '; added: ' + ($docDiff.Added -join ', ') } else { '' })"

        if ($null -ne $omniBefore) {
            $omniAfter = Get-Snapshot -Root $omniRoot -Exclude @($script:ReportPath)
            $omniDiff = Compare-Snapshot -Before $omniBefore.Files -After $omniAfter.Files
            Add-Result -Id 'T9-05d' -Item 'Zero files written to the OmniRoute installation directory' -Method 'AUTO' `
                -Status $(if ($omniDiff.Added.Count -eq 0 -and $omniDiff.Removed.Count -eq 0 -and $omniDiff.Modified.Count -eq 0) { 'PASS' } else { 'FAIL' }) `
                -Evidence "root=$omniRoot; added=$($omniDiff.Added.Count); removed=$($omniDiff.Removed.Count); modified=$($omniDiff.Modified.Count)"
        }
        else {
            Add-Result -Id 'T9-05d' -Item 'Zero files written to the OmniRoute installation directory' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                -Evidence 'No OmniRoute path was supplied, or the path does not exist.' `
                -ManualAction 'Re-run with -OmniRoutePath pointing at the real OmniRoute install directory, and confirm the OmniRoute service stays healthy.'
        }
    }
    else {
        Add-Result -Id 'T9-05c' -Item 'Zero files written to the Documents folder' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'Folder snapshot was skipped, or the Documents folder does not exist.' `
            -ManualAction 'Compare the Documents folder before and after manually.'
    }

    # -----------------------------------------------------------------------
    # SUMMARY
    # -----------------------------------------------------------------------
    Write-Line ""
    Write-Line "=== RESULTS ==="
    Write-ResultTable
    Write-MachineSummary

    $autoFails = @($script:Results | Where-Object { $_.Method -eq 'AUTO' -and $_.Status -eq 'FAIL' })
    $autoBlocked = @($script:Results | Where-Object { $_.Method -eq 'AUTO' -and $_.Status -eq 'BLOCKED' })
    $manualPending = @($script:Results | Where-Object { $_.Method -eq 'MANUAL' -and $_.Status -eq 'NOT VERIFIED' })

    Write-Line ""
    Write-Line "AUTOMATED assertions failed  : $($autoFails.Count)"
    Write-Line "AUTOMATED assertions blocked : $($autoBlocked.Count)"
    Write-Line "MANUAL items still to verify  : $($manualPending.Count)"
    Write-Line ""
    Write-Line "REMINDER: a green automated sweep is NOT a T9 pass. Every MANUAL row above must be"
    Write-Line "performed and recorded by a human on the physical APEX machine, and the recorded"
    Write-Line "values must be the measured values, not expected ones."
    Write-Line ""
    Write-Line "Report written to: $script:ReportPath"

    Close-Report

    # Report generation validation: the report must exist and must not be empty.
    $reportOk = $false
    try {
        $reportOk = (Test-Path -LiteralPath $script:ReportPath -PathType Leaf) -and ((Get-Item -LiteralPath $script:ReportPath).Length -gt 0)
    }
    catch {
        $reportOk = $false
    }
    if (-not $reportOk) {
        Write-Host "FATAL: the verification report was not written to '$script:ReportPath'."
        $script:CompletedNormally = $true
        exit 2
    }

    $script:CompletedNormally = $true
    if ($autoFails.Count -gt 0) { exit 1 }
    exit 0
}
catch {
    $message = $_.Exception.Message
    Write-Host "FATAL: the verification run aborted unexpectedly. $message"
    try { Write-Line "FATAL: the verification run aborted unexpectedly. $message" } catch { }
    try { Write-MachineSummary } catch { }
    Close-Report
    # Deliberately NOT marking the run as normally completed: the finally block
    # must clean up the instance this script started before it exits.
    exit 2
}
finally {
    # Clean up only what this script started, and only when the run did not
    # complete normally. A normal completion leaves the machine as the operator
    # left it.
    if (-not $script:CompletedNormally) { Stop-StartedProcesses }
    Close-Report
}
