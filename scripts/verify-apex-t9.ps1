# AERON Season 2 — Mission 05 — T9 Physical APEX Verification Script
# Copyright (c) 2026 Avenox Studio. All Rights Reserved.
#
# PURPOSE
#   Executes the AUTOMATED half of the T9 physical verification checklist for the
#   published AERON executable. It records measurements; it does not assert that
#   the physical machine passed. Every result line is marked with its method:
#     [AUTO]  - measured by this script on the physical machine
#     [MANUAL] - requires human observation; this script only tells the operator what to look for
#
# SAFETY CONTRACT
#   * READ-ONLY with respect to the machine and the Windows installation.
#     This script never writes to the application install directory, never installs
#     anything, never changes registry or firewall or Defender settings, never
#     modifies OmniRoute, and never touches the Windows Desktop Runtime.
#   * The ONLY process it starts is the AERON executable you point it at.
#   * It never deletes, moves or rewrites application state.
#   * It reads application state under %LOCALAPPDATA%\Aeron and never writes there.
#   * It writes ONE report file, to -OutputPath (default: a temp file). Nothing else.
#     If -OutputPath names a directory that does not exist, that directory is created.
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
#   # 1. Full automated sweep. Starts and stops AERON only.
#   pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
#        -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' `
#        -HideRestoreCycles 5 `
#        -OutputPath 'C:\aeron-verify\t9-automated-report.txt'
#
#   # 2. Observe the current state without changing anything (e.g. after a manual restore).
#   pwsh -NoProfile -File scripts/verify-apex-t9.ps1 `
#        -ExecutablePath 'C:\aeron-verify\Aeron.Desktop.exe' -ObserveOnly
#
#   # 3. Resource measurement (idle CPU / working set / GPU) - reuses the M1 helper.
#   pwsh -NoProfile -File scripts/measure-apex-m1.ps1 -SampleSeconds 10
#
#   # 4. SYNTAX CHECK - run this BEFORE the sweep. It parses the script without
#   #      executing it, so a syntax error cannot waste an APEX session.
#   pwsh -NoProfile -Command "$e=$null;$t=$null;[void][System.Management.Automation.Language.Parser]::ParseFile('.\scripts\verify-apex-t9.ps1',[ref]$t,[ref]$e); if($e.Count){$e|ForEach-Object{Write-Host $_.Message}; exit 1}else{Write-Host 'PARSE OK'}"
#
# EXIT CODES
#   0  - all automated checks completed and every automated assertion passed
#   1  - one or more automated assertions failed (see the report)
#   2  - the script could not run (prerequisite, path or environment problem)

[CmdletBinding()]
param(
    # Path to the published, framework-dependent Aeron.Desktop.exe to verify.
    [Parameter(Mandatory = $true)]
    [string]$ExecutablePath,

    # Number of hide/restore cycles to exercise. 0 disables the cycle test.
    [ValidateRange(0, 50)]
    [int]$HideRestoreCycles = 5,

    # Seconds to wait after each launch before asserting the process is alive and stable.
    [ValidateRange(2, 60)]
    [int]$StartupSettleSeconds = 8,

    # Seconds to wait after requesting a window close before asserting the process survived.
    [ValidateRange(1, 30)]
    [int]$CloseSettleSeconds = 3,

    # Verify the prerequisite and the machine only. Starts nothing.
    [switch]$PreflightOnly,

    # Optional: an OmniRoute installation directory to snapshot for change detection.
    # Read-only. If omitted, the OmniRoute check is reported as MANUAL only.
    [string]$OmniRoutePath,

    # Where to write the machine-readable report. Defaults to a temp file.
    [string]$OutputPath,

    # Do not record the OmniRoute or Documents snapshot comparison.
    [switch]$SkipFolderSnapshot,

    # Observe the current AERON state without launching, stopping or changing anything.
    # Reports the process state and the main-window handle, then exits.
    [switch]$ObserveOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:EmDash = [string][char]0x2014
$script:Invariant = [System.Globalization.CultureInfo]::InvariantCulture
$script:Results = [System.Collections.Generic.List[object]]::new()
$script:ReportWriter = $null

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

function Write-Line {
    param([string]$Text = '')
    Write-Host $Text
    if ($null -ne $script:ReportWriter) { $script:ReportWriter.WriteLine($Text) }
}

# ---------------------------------------------------------------------------
# Environment helpers (all read-only)
# ---------------------------------------------------------------------------

function Get-AeronProcesses {
    @(Get-Process -Name 'Aeron.Desktop' -ErrorAction SilentlyContinue)
}

function Get-AeronStateDir {
    if ([string]::IsNullOrWhiteSpace($env:LOCALAPPDATA)) { return $null }
    $dir = Join-Path $env:LOCALAPPDATA 'Aeron'
    if (Test-Path -LiteralPath $dir) { return $dir }
    return $null
}

function Get-Snapshot {
    param([Parameter(Mandatory = $true)][string]$Root)

    if (-not (Test-Path -LiteralPath $Root)) { return @{} }

    $map = @{}
    foreach ($f in (Get-ChildItem -LiteralPath $Root -Recurse -File -Force -ErrorAction SilentlyContinue)) {
        try {
            $hash = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256 -ErrorAction Stop).Hash
            $map[$f.FullName] = $hash
        }
        catch {
            # OS-locked file. Record it as an unreadable marker rather than failing the run.
            $map[$f.FullName] = '<unreadable>'
        }
    }
    return $map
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
    if (-not (Test-Path -LiteralPath $logDir)) {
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

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path ([System.IO.Path]::GetTempPath()) "aeron-t9-automated-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss', $script:Invariant)).txt"
}
$outDir = Split-Path -Parent $OutputPath
if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }
$script:ReportWriter = [System.IO.StreamWriter]::new($OutputPath, $false, [System.Text.UTF8Encoding]::new($false))

try {
    Write-Line "AERON - T9 AUTOMATED VERIFICATION REPORT"
    Write-Line "Generated (UTC) : $((Get-Date).ToUniversalTime().ToString('o', $script:Invariant))"
    Write-Line "Host            : $env:COMPUTERNAME"
    $osInfo = $null
    try { $osInfo = Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction Stop } catch { $osInfo = $null }
    $osCaption = if ($null -ne $osInfo) { "$($osInfo.Caption) build $($osInfo.BuildNumber)" } else { 'unavailable' }
    Write-Line "OS              : $osCaption"
    Write-Line "Executable      : $ExecutablePath"
    Write-Line ""
    Write-Line "This report contains AUTOMATED observations only. Items marked [MANUAL] still"
    Write-Line "require human observation on the physical APEX machine. A run of this script"
    Write-Line "is NOT a substitute for the manual checklist."
    Write-Line ""

    # -----------------------------------------------------------------------
    # OBSERVE ONLY - read the current state and exit. Starts nothing.
    # -----------------------------------------------------------------------
    if ($ObserveOnly) {
        Write-Line "=== OBSERVE ONLY (no process started, nothing changed) ==="
        $observed = Get-AeronProcesses
        if ($observed.Count -eq 0) {
            Write-Line "Aeron.Desktop is NOT running."
            Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'FAIL' `
                -Evidence 'No Aeron.Desktop process is running.'
        }
        else {
            foreach ($p in $observed) {
                $p.Refresh()
                $handle = $p.MainWindowHandle.ToInt64()
                $visible = if ($handle -eq 0) { 'no visible main window (hidden to tray)' } else { "visible main window (handle $handle)" }
                Write-Line "PID $($p.Id): $visible"
                Add-Result -Id 'T9-OBS' -Item 'Current AERON process state' -Method 'AUTO' -Status 'PASS' `
                    -Evidence "PID $($p.Id); $visible; process count=$($observed.Count)"
            }
        }
        $script:Results | Format-Table -AutoSize -Wrap | Out-String -Width 200 | ForEach-Object { Write-Line $_ }
        Write-Line ""
        Write-Line "Report written to: $OutputPath"
        exit 0
    }

    # -----------------------------------------------------------------------
    # PREFLIGHT
    # -----------------------------------------------------------------------
    Write-Line "=== PREFLIGHT ==="

    $osBuild = [System.Environment]::OSVersion.Version.Build
    $osCompliant = $osBuild -ge 26200
    Add-Result -Id 'T9-01a' -Item 'Machine OS baseline (Windows 11 25H2+, Build >= 26200)' -Method 'AUTO' `
        -Status $(if ($osCompliant) { 'PASS' } else { 'FAIL' }) `
        -Evidence "Build $osBuild $(if ($osCompliant) { '(compliant)' } else { '(below minimum 26200)' })"

    $desktopRuntime = @()
    $dotnetCmd = Get-Command -Name 'dotnet' -CommandType Application -ErrorAction SilentlyContinue
    if ($null -ne $dotnetCmd) {
        $rawRuntimes = @(& $dotnetCmd.Source --list-runtimes 2>$null)
        $desktopRuntime = @($rawRuntimes | Where-Object { $_ -match '^Microsoft\.WindowsDesktop\.App 10\.0\.' })
    }
    $runtimeOk = $desktopRuntime.Count -gt 0
    Add-Result -Id 'T9-01b' -Item '.NET 10 Windows Desktop Runtime (x64) present' -Method 'AUTO' `
        -Status $(if ($runtimeOk) { 'PASS' } else { 'FAIL' }) `
        -Evidence $(if ($runtimeOk) { ($desktopRuntime -join ' | ') } else { 'Microsoft.WindowsDesktop.App 10.0.x NOT FOUND - install the Windows Desktop Runtime (x64)' })

    $exeOk = Test-Path -LiteralPath $ExecutablePath -PathType Leaf
    Add-Result -Id 'T9-01c' -Item 'Published executable present' -Method 'AUTO' `
        -Status $(if ($exeOk) { 'PASS' } else { 'FAIL' }) `
        -Evidence $ExecutablePath

    $exeInfo = $null
    if ($exeOk) {
        $exeInfo = Get-Item -LiteralPath $ExecutablePath
        $exeHash = (Get-FileHash -LiteralPath $ExecutablePath -Algorithm SHA256).Hash
        Add-Result -Id 'T9-01d' -Item 'Executable identity (SHA-256) for the record' -Method 'AUTO' `
            -Status 'PASS' -Evidence "sha256=$exeHash size=$($exeInfo.Length)B modified=$($exeInfo.LastWriteTimeUtc.ToString('o', $script:Invariant))"
    }

    if (-not ($exeOk -and $runtimeOk)) {
        Write-Line "Preflight failed. Refusing to continue."
        Add-Result -Id 'T9-00' -Item 'Preflight gate' -Method 'AUTO' -Status 'FAIL' -Evidence 'Executable or runtime missing; no launch attempted.'
        $script:Results | Format-Table -AutoSize -Wrap | Out-String -Width 200 | ForEach-Object { Write-Line $_ }
        Write-Line ""
        Write-Line "Report written to: $OutputPath"
        exit 2
    }

    if ($PreflightOnly) {
        Write-Line "Preflight only requested - no process was started."
        Add-Result -Id 'T9-00' -Item 'Preflight-only run' -Method 'AUTO' -Status 'PASS' -Evidence 'Runtime and executable verified; no launch performed.'
    }
    else {

        # -------------------------------------------------------------------
        # BASELINE FOLDER SNAPSHOT (read-only)
        # -------------------------------------------------------------------
        $documentsPath = if ([string]::IsNullOrWhiteSpace($env:USERPROFILE)) { $null } else { Join-Path $env:USERPROFILE 'Documents' }
        if ([string]::IsNullOrWhiteSpace($documentsPath) -or -not (Test-Path -LiteralPath $documentsPath)) {
            $documentsPath = $null
        }
        $documentsBefore = $null
        $omniBefore = $null

        if (-not $SkipFolderSnapshot -and $null -ne $documentsPath) {
            $documentsBefore = Get-Snapshot -Root $documentsPath
            if (-not [string]::IsNullOrWhiteSpace($OmniRoutePath) -and (Test-Path -LiteralPath $OmniRoutePath)) {
                $omniBefore = Get-Snapshot -Root $OmniRoutePath
            }
        }

        # -------------------------------------------------------------------
        # T9-02  APPLICATION STARTUP
        # -------------------------------------------------------------------
        Write-Line ""
        Write-Line "=== LIFECYCLE ==="

        $preExisting = Get-AeronProcesses
        if ($preExisting.Count -gt 0) {
            Write-Line "WARNING: $($preExisting.Count) AERON process(es) already running. Close them first for a clean test."
            Add-Result -Id 'T9-02a' -Item 'Clean starting state' -Method 'AUTO' -Status 'FAIL' `
                -Evidence "$($preExisting.Count) pre-existing Aeron.Desktop process(es) detected (PIDs: $(($preExisting | ForEach-Object { $_.Id }) -join ', '))"
        }
        else {
            Add-Result -Id 'T9-02a' -Item 'Clean starting state' -Method 'AUTO' -Status 'PASS' -Evidence 'No Aeron.Desktop process was running before the test.'
        }

        $proc = Start-Process -FilePath $ExecutablePath -PassThru
        Start-Sleep -Seconds $StartupSettleSeconds
        $running = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue

        $startupOk = $null -ne $running
        $windowHandle = 0
        if ($startupOk) {
            $running.Refresh()
            $windowHandle = $running.MainWindowHandle.ToInt64()
        }
        Add-Result -Id 'T9-02b' -Item 'Application starts and stays alive' -Method 'AUTO' `
            -Status $(if ($startupOk) { 'PASS' } else { 'FAIL' }) `
            -Evidence "PID $($proc.Id) started; alive after ${StartupSettleSeconds}s = $startupOk; main window handle = $windowHandle"

        Add-Result -Id 'T9-02c' -Item 'Rendering, DPI clarity, OS baseline banner, no console/browser window, no firewall prompt' `
            -Method 'MANUAL' -Status 'NOT VERIFIED' -Evidence 'Not observable from a script.' `
            -ManualAction 'Look at the screen: crisp native dark window, no console window, no firewall dialog, banner reports compliant.'

        $stateDir = Get-AeronStateDir
        if ($stateDir) {
            $cfg = Join-Path $stateDir 'config'
            $data = Join-Path $stateDir 'data'
            $logs = Join-Path $stateDir 'logs'
            $cfgOk = Test-Path -LiteralPath $cfg
            $dataOk = Test-Path -LiteralPath $data
            $logsOk = Test-Path -LiteralPath $logs
            Add-Result -Id 'T9-02d' -Item 'Application state directories created under %LOCALAPPDATA%\Aeron' -Method 'AUTO' `
                -Status $(if ($cfgOk -and $dataOk -and $logsOk) { 'PASS' } else { 'FAIL' }) `
                -Evidence "config=$cfgOk data=$dataOk logs=$logsOk (root: $stateDir)"
        }
        else {
            Add-Result -Id 'T9-02d' -Item 'Application state directories created under %LOCALAPPDATA%\Aeron' -Method 'AUTO' `
                -Status 'FAIL' -Evidence 'No %LOCALAPPDATA%\Aeron directory found after launch.'
        }

        # -------------------------------------------------------------------
        # T9-03  CLOSE WITH X  (CloseMainWindow sends WM_CLOSE - the same message
        #         the X button sends, so this exercises the real close path.)
        # -------------------------------------------------------------------
        if ($startupOk) {
            $closed = $running.CloseMainWindow()
            Start-Sleep -Seconds $CloseSettleSeconds
            $after = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
            $survived = $null -ne $after
            $hidden = $true
            $afterHandle = 0
            if ($survived) {
                $after.Refresh()
                $afterHandle = $after.MainWindowHandle.ToInt64()
                $hidden = ($afterHandle -eq 0)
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
                -ManualAction 'Double-click the tray icon (or right-click > Open AERON). The window must come back to the foreground, then run: pwsh -NoProfile -File scripts/verify-apex-t9.ps1 -ExecutablePath <path> -ObserveOnly to confirm the window handle is non-zero.'

            # -------------------------------------------------------------------
            # T9-05  REPEATED HIDE / RESTORE CYCLES
            # -------------------------------------------------------------------
            if ($HideRestoreCycles -gt 0) {
                $cycleFailures = @()
                for ($i = 1; $i -le $HideRestoreCycles; $i++) {
                    $p = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
                    if ($null -eq $p) { $cycleFailures += "cycle $i : process gone"; continue }
                    $p.Refresh()
                    if ($p.MainWindowHandle.ToInt64() -eq 0) {
                        $cycleFailures += "cycle $i : window was already hidden before the close request"
                        continue
                    }
                    [void]$p.CloseMainWindow()
                    Start-Sleep -Seconds $CloseSettleSeconds
                    $p2 = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
                    if ($null -eq $p2) { $cycleFailures += "cycle $i : process exited"; continue }
                    $p2.Refresh()
                    if ($p2.MainWindowHandle.ToInt64() -ne 0) { $cycleFailures += "cycle $i : window did not hide" }
                    # Operator restores between cycles; the script records the next cycle.
                    Start-Sleep -Seconds 1
                }
                $procCount = (Get-AeronProcesses).Count
                Add-Result -Id 'T9-05a' -Item 'Repeated hide/restore cycles keep the process alive with no duplicate instances' -Method 'AUTO' `
                    -Status $(if ($cycleFailures.Count -eq 0 -and $procCount -eq 1) { 'PASS' } else { 'FAIL' }) `
                    -Evidence "$HideRestoreCycles close cycles requested; failures=$($cycleFailures.Count); Aeron.Desktop process count=$procCount $(if ($cycleFailures.Count) { '; detail: ' + ($cycleFailures -join '; ') } else { '' })"

                Add-Result -Id 'T9-05b' -Item 'No duplicate tray icons across repeated cycles' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                    -Evidence 'Not observable from a script.' `
                    -ManualAction 'After the cycles, confirm the notification area contains exactly ONE AERON icon.'
            }

            # -------------------------------------------------------------------
            # T9-06  SINGLE INSTANCE
            # -------------------------------------------------------------------
            $second = Start-Process -FilePath $ExecutablePath -PassThru
            $secondExited = $second.WaitForExit(20000)
            $secondCode = $null
            if ($secondExited) { $secondCode = $second.ExitCode }
            $firstAlive = $null -ne (Get-Process -Id $proc.Id -ErrorAction SilentlyContinue)
            Add-Result -Id 'T9-06a' -Item 'Second launch exits immediately with code 0 and does not create a second instance' -Method 'AUTO' `
                -Status $(if ($secondExited -and ($secondCode -eq 0) -and $firstAlive) { 'PASS' } else { 'FAIL' }) `
                -Evidence "second instance exited within 20s=$secondExited exitCode=$secondCode; first instance still alive=$firstAlive; Aeron.Desktop process count=$((Get-AeronProcesses).Count)"

            Add-Result -Id 'T9-06b' -Item 'The existing window restores to the foreground on second launch' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                -Evidence 'Foreground activation is not observable from a script.' `
                -ManualAction 'With AERON hidden in the tray, launch it again and confirm the existing window comes to the foreground.'
        }

        # -------------------------------------------------------------------
        # T9-07 / T9-08  EXPLICIT EXIT AND RELIABILITY
        # -------------------------------------------------------------------
        $proc = Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
        if ($null -ne $proc) {
            # The operator is asked to use the tray menu. Offer a scripted alternative
            # only if the operator passes -ForceExit so this is never silent.
            Add-Result -Id 'T9-07a' -Item 'Explicit Exit (tray menu) removes the tray icon and leaves no lingering process' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                -Evidence 'Script cannot click the tray context menu.' `
                -ManualAction 'Right-click the tray icon > Exit AERON. Then confirm: icon gone immediately, no ghost icon, and zero Aeron.Desktop entries in Task Manager.'
        }

        $remaining = Get-AeronProcesses
        Add-Result -Id 'T9-08a' -Item 'Clean shutdown state after the operator performs the explicit exit' -Method 'AUTO' `
            -Status $(if ($remaining.Count -eq 0) { 'PASS' } else { 'FAIL' }) `
            -Evidence "Aeron.Desktop processes still running after the explicit exit step: $($remaining.Count) $(if ($remaining.Count) { '(PIDs: ' + (($remaining | ForEach-Object { $_.Id }) -join ', ') + ')' } else { '' })"

        Add-Result -Id 'T9-08b' -Item 'Repeated cold start / exit cycles leave no orphan processes' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'Requires operator-driven restarts.' `
            -ManualAction 'Start and exit AERON three more times; after each exit confirm zero Aeron.Desktop processes and exactly one tray icon while running.'

        # -------------------------------------------------------------------
        # T9-09 / T9-10 / T9-11  RESOURCE MEASUREMENT
        # -------------------------------------------------------------------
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

        # -------------------------------------------------------------------
        # T9-12  LOGS AND ERROR HANDLING
        # -------------------------------------------------------------------
        Write-Line ""
        Write-Line "=== LOGS AND ERROR HANDLING ==="

        $stateDir2 = Get-AeronStateDir
        if ($stateDir2) {
            $findings = Get-LogFindings -StateDir $stateDir2
            Add-Result -Id 'T9-12a' -Item 'Application log is written' -Method 'AUTO' `
                -Status $(if ($findings.Found -and $findings.Total -gt 0) { 'PASS' } else { 'FAIL' }) `
                -Evidence "log dir=$($findings.Path); files with content: $($findings.Sample -join '; '); total lines=$($findings.Total)"

            Add-Result -Id 'T9-12b' -Item 'No unhandled exceptions or Error/Fatal log entries' -Method 'AUTO' `
                -Status $(if ($findings.Total -gt 0 -and $findings.ErrorCount -eq 0 -and $findings.Unhandled -eq 0) { 'PASS' } else { 'FAIL' }) `
                -Evidence "Error/Fatal/Critical entries=$($findings.ErrorCount); unhandled-exception matches=$($findings.Unhandled); total lines=$($findings.Total)"
        }
        else {
            Add-Result -Id 'T9-12a' -Item 'Application log is written' -Method 'AUTO' -Status 'FAIL' -Evidence 'No %LOCALAPPDATA%\Aeron directory found.'
            Add-Result -Id 'T9-12b' -Item 'No unhandled exceptions or Error/Fatal log entries' -Method 'AUTO' -Status 'FAIL' -Evidence 'No log directory found.'
        }

        Add-Result -Id 'T9-12c' -Item 'Error handling is graceful (no crash, no silent hang)' -Method 'MANUAL' -Status 'NOT VERIFIED' `
            -Evidence 'Requires human judgement about behaviour.' `
            -ManualAction 'Review the log tail for readable, non-crashing messages. Confirm the UI reports failures rather than dying silently.'

        # -------------------------------------------------------------------
        # FOLDER-LEVEL NON-INTERFERENCE
        # -------------------------------------------------------------------
        if (-not $SkipFolderSnapshot -and $null -ne $documentsPath) {
            $documentsAfter = Get-Snapshot -Root $documentsPath
            $docDiff = Compare-Snapshot -Before $documentsBefore -After $documentsAfter
            Add-Result -Id 'T9-05c' -Item 'Zero files written to the Documents folder' -Method 'AUTO' `
                -Status $(if ($docDiff.Added.Count -eq 0 -and $docDiff.Removed.Count -eq 0 -and $docDiff.Modified.Count -eq 0) { 'PASS' } else { 'FAIL' }) `
                -Evidence "root=$documentsPath; added=$($docDiff.Added.Count); removed=$($docDiff.Removed.Count); modified=$($docDiff.Modified.Count) $(if ($docDiff.Added.Count) { '; added: ' + ($docDiff.Added -join ', ') } else { '' })"

            if ($null -ne $omniBefore) {
                $omniAfter = Get-Snapshot -Root $OmniRoutePath
                $omniDiff = Compare-Snapshot -Before $omniBefore -After $omniAfter
                Add-Result -Id 'T9-05d' -Item 'Zero files written to the OmniRoute installation directory' -Method 'AUTO' `
                    -Status $(if ($omniDiff.Added.Count -eq 0 -and $omniDiff.Removed.Count -eq 0 -and $omniDiff.Modified.Count -eq 0) { 'PASS' } else { 'FAIL' }) `
                    -Evidence "root=$OmniRoutePath; added=$($omniDiff.Added.Count); removed=$($omniDiff.Removed.Count); modified=$($omniDiff.Modified.Count)"
            }
            else {
                Add-Result -Id 'T9-05d' -Item 'Zero files written to the OmniRoute installation directory' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                    -Evidence 'No OmniRoute path was supplied, or the path does not exist.' `
                    -ManualAction 'Re-run with -OmniRoutePath pointing at the real OmniRoute install directory, and confirm the OmniRoute service stays healthy.'
            }
        }
        else {
            Add-Result -Id 'T9-05c' -Item 'Zero files written to the Documents folder' -Method 'MANUAL' -Status 'NOT VERIFIED' `
                -Evidence 'Folder snapshot was skipped.' -ManualAction 'Compare the Documents folder before and after manually.'
        }
    }

    # -----------------------------------------------------------------------
    # SUMMARY
    # -----------------------------------------------------------------------
    Write-Line ""
    Write-Line "=== RESULTS ==="
    $script:Results | Format-Table -AutoSize -Wrap | Out-String -Width 200 | ForEach-Object { Write-Line $_ }

    $autoFails = @($script:Results | Where-Object { $_.Method -eq 'AUTO' -and $_.Status -eq 'FAIL' })
    $manualPending = @($script:Results | Where-Object { $_.Method -eq 'MANUAL' -and $_.Status -eq 'NOT VERIFIED' })

    Write-Line ""
    Write-Line "AUTOMATED assertions failed : $($autoFails.Count)"
    Write-Line "MANUAL items still to verify : $($manualPending.Count)"
    Write-Line ""
    Write-Line "REMINDER: a green automated sweep is NOT a T9 pass. Every MANUAL row above must be"
    Write-Line "performed and recorded by a human on the physical APEX machine, and the recorded"
    Write-Line "values must be the measured values, not expected ones."
    Write-Line ""
    Write-Line "Report written to: $OutputPath"

    if ($autoFails.Count -gt 0) { exit 1 }
    exit 0
}
finally {
    if ($null -ne $script:ReportWriter) {
        $script:ReportWriter.Flush()
        $script:ReportWriter.Dispose()
        $script:ReportWriter = $null
    }
}
