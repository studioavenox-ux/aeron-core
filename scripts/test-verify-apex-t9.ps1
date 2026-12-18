# AERON Season 2 - Mission 06 - Test suite for scripts/verify-apex-t9.ps1
# Copyright (c) 2026 Avenox Studio. All Rights Reserved.
#
# PURPOSE
#   Verifies the T9 verification script itself, not the application. It proves:
#     * the script parses with the REAL PowerShell parser (System.Management.Automation.
#       Language.Parser) - not a text-level approximation;
#     * the exit-code contract holds in every mode;
#     * -PreflightOnly never launches AERON;
#     * -ObserveOnly never launches or terminates AERON;
#     * the only file the script creates is the configured verification report;
#     * the script contains no operation that could modify OmniRoute, Windows
#       configuration, the registry, installed software or existing AERON state.
#
#   It never launches the real AERON executable and never touches a real
#   application state directory. A stand-in process (a copy of the system ping
#   utility renamed to a unique test name) is used to exercise the instance-count
#   assertions, and it is always stopped again.
#
# USAGE
#   pwsh -NoProfile -File scripts/test-verify-apex-t9.ps1
#
# EXIT CODES
#   0  every test passed
#   1  at least one test failed
#   2  the suite could not run (the script under test is missing, or no usable
#      .NET runtime was found to satisfy the prerequisite scenarios)

[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$scriptUnderTest = Join-Path (Join-Path $repoRoot 'scripts') 'verify-apex-t9.ps1'

if (-not (Test-Path -LiteralPath $scriptUnderTest -PathType Leaf)) {
    Write-Error "The script under test was not found at '$scriptUnderTest'."
    exit 2
}

# The PowerShell host running this suite is used to launch the script under test.
$pwshExe = (Get-Process -Id $PID).Path

$testProcessName = 'AeronT9Test'
$workDir = Join-Path ([System.IO.Path]::GetTempPath()) ("aeron-t9-test-" + [guid]::NewGuid().ToString('N').Substring(0, 12))
New-Item -ItemType Directory -Path $workDir -Force -ErrorAction Stop | Out-Null

$script:Tests = [System.Collections.Generic.List[object]]::new()
$script:FakeProcesses = [System.Collections.Generic.List[object]]::new()

# ---------------------------------------------------------------------------
# Test helpers
# ---------------------------------------------------------------------------

function Add-Test {
    param(
        [Parameter(Mandatory = $true)][string]$Id,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][bool]$Passed,
        [string]$Detail = ''
    )

    $script:Tests.Add([PSCustomObject]@{
        Id     = $Id
        Test   = $Name
        Result = $(if ($Passed) { 'PASS' } else { 'FAIL' })
        Detail = $Detail
    })
}

function Quote-Arg {
    param([string]$Value)

    if ($null -eq $Value) { return '""' }
    if ($Value -match '[\s"]') { return '"' + ($Value -replace '"', '\"') + '"' }
    return $Value
}

# Run the script under test as a child process and capture its real exit code.
function Invoke-T9 {
    param([string[]]$Arguments)

    $token = [guid]::NewGuid().ToString('N')
    $outFile = Join-Path $workDir "stdout-$token.txt"
    $errFile = Join-Path $workDir "stderr-$token.txt"

    $allArgs = @('-NoProfile', '-NonInteractive', '-File', $scriptUnderTest) + $Arguments
    $argString = (($allArgs | ForEach-Object { Quote-Arg $_ }) -join ' ')

    $proc = Start-Process -FilePath $pwshExe -ArgumentList $argString -Wait -PassThru -NoNewWindow `
        -RedirectStandardOutput $outFile -RedirectStandardError $errFile
    $code = $proc.ExitCode

    $stdout = ''
    $stderr = ''
    if (Test-Path -LiteralPath $outFile) {
        $content = Get-Content -LiteralPath $outFile -Raw -ErrorAction SilentlyContinue
        if ($null -ne $content) { $stdout = $content }
    }
    if (Test-Path -LiteralPath $errFile) {
        $content = Get-Content -LiteralPath $errFile -Raw -ErrorAction SilentlyContinue
        if ($null -ne $content) { $stderr = $content }
    }

    return [PSCustomObject]@{ ExitCode = $code; Stdout = $stdout; Stderr = $stderr }
}

# Parse the machine-readable RESULT|<id>|<method>|<status>|<evidence> block.
function Read-ReportResults {
    param([string]$Path)

    $map = @{}
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { return $map }

    foreach ($line in (Get-Content -LiteralPath $Path -ErrorAction SilentlyContinue)) {
        if ($line -like 'RESULT|*') {
            $parts = $line -split '\|', 5
            if ($parts.Count -ge 4) {
                $map[$parts[1]] = [PSCustomObject]@{
                    Id       = $parts[1]
                    Method   = $parts[2]
                    Status   = $parts[3]
                    Evidence = $(if ($parts.Count -ge 5) { $parts[4] } else { '' })
                }
            }
        }
    }
    return $map
}

# Append any child-process stderr to a test detail, so a failure is diagnosable
# from the CI log alone.
function Format-RunDetail {
    param([string]$Base, $Run)

    if ($null -eq $Run) { return $Base }
    if ([string]::IsNullOrWhiteSpace($Run.Stderr)) { return $Base }
    $trimmed = $Run.Stderr.Trim()
    if ($trimmed.Length -gt 400) { $trimmed = $trimmed.Substring(0, 400) + '...' }
    return "$Base | stderr: $trimmed"
}

function Get-FakeProcessCount {
    @(Get-Process -Name $testProcessName -ErrorAction SilentlyContinue).Count
}

function Start-FakeProcess {
    $token = [guid]::NewGuid().ToString('N')
    $outFile = Join-Path $workDir "stand-in-$token.out"
    $errFile = Join-Path $workDir "stand-in-$token.err"
    $proc = Start-Process -FilePath $script:FakeExecutable -ArgumentList '-n 600 127.0.0.1' -PassThru `
        -RedirectStandardOutput $outFile -RedirectStandardError $errFile
    $script:FakeProcesses.Add($proc)
    # Give the process a moment to appear in the process table.
    $deadline = (Get-Date).AddSeconds(10)
    while ((Get-Date) -lt $deadline) {
        if ((Get-FakeProcessCount) -ge 1) { break }
        Start-Sleep -Milliseconds 200
    }
    return $proc
}

function Stop-FakeProcesses {
    foreach ($p in $script:FakeProcesses) {
        try { Stop-Process -Id $p.Id -Force -ErrorAction Stop } catch { }
    }
    $script:FakeProcesses.Clear()
}

# Detect an installed .NET runtime the same way the script under test does:
# the dotnet host first, then the shared framework directory.
function Find-PresentRuntime {
    $found = [System.Collections.Generic.List[string]]::new()

    $dotnetCmd = Get-Command -Name 'dotnet' -CommandType Application -ErrorAction SilentlyContinue
    if ($null -ne $dotnetCmd) {
        try {
            foreach ($line in @(& $dotnetCmd.Source --list-runtimes 2>$null)) {
                $trimmed = "$line".Trim()
                if ($trimmed -match '^(\S+)\s+(\S+)') { $found.Add("$($Matches[1])|$($Matches[2])") }
            }
        }
        catch { }
    }

    if ($found.Count -eq 0) {
        $programFiles = $env:ProgramFiles
        if (-not [string]::IsNullOrWhiteSpace($programFiles)) {
            $sharedRoot = Join-Path (Join-Path $programFiles 'dotnet') 'shared'
            if (Test-Path -LiteralPath $sharedRoot -PathType Container) {
                try {
                    foreach ($framework in (Get-ChildItem -LiteralPath $sharedRoot -Directory -ErrorAction SilentlyContinue)) {
                        foreach ($version in (Get-ChildItem -LiteralPath $framework.FullName -Directory -ErrorAction SilentlyContinue)) {
                            $found.Add("$($framework.Name)|$($version.Name)")
                        }
                    }
                }
                catch { }
            }
        }
    }

    return @($found)
}

try {
    # -----------------------------------------------------------------------
    # T-01  REAL POWER-SHELL PARSER VALIDATION
    # -----------------------------------------------------------------------
    $tokens = $null
    $parseErrors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($scriptUnderTest, [ref]$tokens, [ref]$parseErrors)
    $parseErrorCount = 0
    $parseMessages = @()
    if ($null -ne $parseErrors) {
        $parseErrorCount = @($parseErrors).Count
        foreach ($err in @($parseErrors)) { $parseMessages += $err.Message }
    }
    Add-Test -Id 'T-01' -Name 'The script under test parses with the real PowerShell parser' `
        -Passed ($parseErrorCount -eq 0) `
        -Detail $(if ($parseErrorCount -eq 0) { '0 parse errors' } else { "$parseErrorCount parse errors: " + ($parseMessages -join ' | ') })

    $selfTokens = $null
    $selfErrors = $null
    [void][System.Management.Automation.Language.Parser]::ParseFile($PSCommandPath, [ref]$selfTokens, [ref]$selfErrors)
    $selfErrorCount = 0
    if ($null -ne $selfErrors) { $selfErrorCount = @($selfErrors).Count }
    Add-Test -Id 'T-02' -Name 'This test suite parses with the real PowerShell parser' `
        -Passed ($selfErrorCount -eq 0) -Detail "$selfErrorCount parse errors"

    # -----------------------------------------------------------------------
    # Prepare the stand-in executable and the runtime arguments.
    # -----------------------------------------------------------------------
    $script:FakeExecutable = Join-Path $workDir "$testProcessName.exe"
    $pingSource = Join-Path $env:SystemRoot 'System32\ping.exe'
    if (-not (Test-Path -LiteralPath $pingSource -PathType Leaf)) {
        Write-Error "The stand-in utility 'ping.exe' was not found; the suite cannot run."
        exit 2
    }
    Copy-Item -LiteralPath $pingSource -Destination $script:FakeExecutable -Force -ErrorAction Stop

    $presentRuntimes = @(Find-PresentRuntime)
    if ($presentRuntimes.Count -eq 0) {
        Write-Error 'No usable .NET runtime was found; the prerequisite scenarios cannot be evaluated.'
        exit 2
    }

    $desktopRuntime = @($presentRuntimes | Where-Object { $_ -like 'Microsoft.WindowsDesktop.App|10.0.*' })
    $anyRuntime = @($presentRuntimes | Where-Object { $_ -like '*|10.0.*' })
    if ($anyRuntime.Count -eq 0) { $anyRuntime = $presentRuntimes }

    $chosen = $anyRuntime[0]
    $runtimeName = ($chosen -split '\|')[0]
    $runtimeVersion = ($chosen -split '\|')[1]
    $runtimeVersionPrefix = $runtimeVersion
    if ($runtimeVersion -match '^(\d+\.\d+\.)') { $runtimeVersionPrefix = $Matches[1] }

    # When the desktop runtime is installed the DEFAULT requirement is used, so the
    # documented production path is exercised. Otherwise an equivalent override is
    # used and the difference is recorded in the test detail.
    if ($desktopRuntime.Count -gt 0) {
        $runtimeArgs = @()
        $runtimeMode = 'default requirement (Microsoft.WindowsDesktop.App 10.0.*) satisfied on this machine'
    }
    else {
        $runtimeArgs = @('-RequiredRuntimeName', $runtimeName, '-RequiredRuntimeVersionPrefix', $runtimeVersionPrefix)
        $runtimeMode = "default requirement NOT satisfied on this machine; overridden to $runtimeName $runtimeVersionPrefix*"
    }

    $osArgs = @('-MinimumOsBuild', '0')
    $processArgs = @('-ProcessName', $testProcessName)
    $baseArgs = @('-ExecutablePath', $script:FakeExecutable) + $runtimeArgs + $osArgs + $processArgs

    Write-Host "Stand-in process name : $testProcessName"
    Write-Host "Runtime scenario      : $runtimeMode"
    Write-Host ""

    # -----------------------------------------------------------------------
    # T-03  OBSERVE ONLY WITH NO PROCESS  ->  exit 1
    # -----------------------------------------------------------------------
    $before = Get-FakeProcessCount
    $report03 = Join-Path $workDir 't03-no-process.txt'
    $run03 = Invoke-T9 -Arguments ($baseArgs + @('-ObserveOnly', '-OutputPath', $report03))
    $res03 = Read-ReportResults -Path $report03
    $obs03 = $null
    if ($res03.ContainsKey('T9-OBS')) { $obs03 = $res03['T9-OBS'] }
    $ok03 = ($run03.ExitCode -eq 1) -and ($null -ne $obs03) -and ($obs03.Status -eq 'FAIL') -and
    ($obs03.Evidence -like '*No AeronT9Test process is running*') -and ((Get-FakeProcessCount) -eq $before)
    Add-Test -Id 'T-03' -Name 'ObserveOnly with no running process reports FAIL and exits 1' -Passed $ok03 `
        -Detail (Format-RunDetail -Base "exit=$($run03.ExitCode) status=$(if ($null -ne $obs03) { $obs03.Status } else { 'n/a' }) evidence=$(if ($null -ne $obs03) { $obs03.Evidence } else { 'no T9-OBS row' })" -Run $run03)

    # -----------------------------------------------------------------------
    # T-04  OBSERVE ONLY WITH ONE PROCESS  ->  exit 0, and nothing is terminated
    # -----------------------------------------------------------------------
    $one = Start-FakeProcess
    $report04 = Join-Path $workDir 't04-one-process.txt'
    $run04 = Invoke-T9 -Arguments ($baseArgs + @('-ObserveOnly', '-OutputPath', $report04))
    $res04 = Read-ReportResults -Path $report04
    $obs04 = $null
    if ($res04.ContainsKey('T9-OBS')) { $obs04 = $res04['T9-OBS'] }
    $alive04 = ($null -ne (Get-Process -Id $one.Id -ErrorAction SilentlyContinue))
    $count04 = Get-FakeProcessCount
    $ok04 = ($run04.ExitCode -eq 0) -and ($null -ne $obs04) -and ($obs04.Status -eq 'PASS') -and $alive04 -and ($count04 -eq 1)
    Add-Test -Id 'T-04' -Name 'ObserveOnly with exactly one running process reports PASS and exits 0' -Passed $ok04 `
        -Detail (Format-RunDetail -Base "exit=$($run04.ExitCode) status=$(if ($null -ne $obs04) { $obs04.Status } else { 'n/a' }) processStillAlive=$alive04 processCount=$count04" -Run $run04)

    # -----------------------------------------------------------------------
    # T-05  OBSERVE ONLY NEVER LAUNCHES OR TERMINATES AERON
    # -----------------------------------------------------------------------
    $countBefore05 = Get-FakeProcessCount
    $report05 = Join-Path $workDir 't05-read-only.txt'
    $run05 = Invoke-T9 -Arguments ($baseArgs + @('-ObserveOnly', '-OutputPath', $report05))
    $countAfter05 = Get-FakeProcessCount
    $ok05 = ($countBefore05 -eq $countAfter05) -and ($countAfter05 -ge 1)
    Add-Test -Id 'T-05' -Name 'ObserveOnly neither launches nor terminates an instance' -Passed $ok05 `
        -Detail "processCount before=$countBefore05 after=$countAfter05 exit=$($run05.ExitCode)"

    Stop-FakeProcesses
    Start-Sleep -Milliseconds 500

    # -----------------------------------------------------------------------
    # T-06  OBSERVE ONLY WITH MULTIPLE PROCESSES  ->  exit 1
    # -----------------------------------------------------------------------
    $null = Start-FakeProcess
    $null = Start-FakeProcess
    $count06 = Get-FakeProcessCount
    $report06 = Join-Path $workDir 't06-many-processes.txt'
    $run06 = Invoke-T9 -Arguments ($baseArgs + @('-ObserveOnly', '-OutputPath', $report06))
    $res06 = Read-ReportResults -Path $report06
    $obs06 = $null
    if ($res06.ContainsKey('T9-OBS')) { $obs06 = $res06['T9-OBS'] }
    $ok06 = ($run06.ExitCode -eq 1) -and ($null -ne $obs06) -and ($obs06.Status -eq 'FAIL') -and
    ($obs06.Evidence -like '*found*') -and ($obs06.Evidence -like '*NOT a successful single-instance observation*')
    Add-Test -Id 'T-06' -Name 'ObserveOnly with multiple running instances reports FAIL and exits 1' -Passed $ok06 `
        -Detail (Format-RunDetail -Base "exit=$($run06.ExitCode) processCountBefore=$count06 status=$(if ($null -ne $obs06) { $obs06.Status } else { 'n/a' }) evidence=$(if ($null -ne $obs06) { $obs06.Evidence } else { 'no T9-OBS row' })" -Run $run06)

    Stop-FakeProcesses
    Start-Sleep -Milliseconds 500

    # -----------------------------------------------------------------------
    # T-07  PREFLIGHT SUCCESS  ->  exit 0
    # -----------------------------------------------------------------------
    $report07 = Join-Path $workDir 't07-preflight-success.txt'
    $run07 = Invoke-T9 -Arguments ($baseArgs + @('-PreflightOnly', '-OutputPath', $report07))
    $res07 = Read-ReportResults -Path $report07
    $gate07 = $null
    if ($res07.ContainsKey('T9-00')) { $gate07 = $res07['T9-00'] }
    $ok07 = ($run07.ExitCode -eq 0) -and ($null -ne $gate07) -and ($gate07.Status -eq 'PASS')
    Add-Test -Id 'T-07' -Name 'Preflight success reports PASS and exits 0' -Passed $ok07 `
        -Detail (Format-RunDetail -Base "exit=$($run07.ExitCode) gate=$(if ($null -ne $gate07) { $gate07.Status } else { 'n/a' })" -Run $run07)

    # -----------------------------------------------------------------------
    # T-08  PREFLIGHTONLY NEVER LAUNCHES AERON
    # -----------------------------------------------------------------------
    $countBefore08 = Get-FakeProcessCount
    $report08 = Join-Path $workDir 't08-preflight-no-launch.txt'
    $run08 = Invoke-T9 -Arguments ($baseArgs + @('-PreflightOnly', '-OutputPath', $report08))
    $countAfter08 = Get-FakeProcessCount
    $ok08 = ($countBefore08 -eq $countAfter08) -and ($run08.ExitCode -eq 0)
    Add-Test -Id 'T-08' -Name 'PreflightOnly never launches an instance' -Passed $ok08 `
        -Detail "processCount before=$countBefore08 after=$countAfter08 exit=$($run08.ExitCode)"

    # -----------------------------------------------------------------------
    # T-09  PREFLIGHT FAILURE (OPERATING-SYSTEM BASELINE)  ->  exit 2
    # -----------------------------------------------------------------------
    $report09 = Join-Path $workDir 't09-preflight-failure.txt'
    # 65535 is the largest possible Windows build number, so no real machine can
    # meet it. It is inside the documented valid range, so this exercises the
    # unmet-prerequisite path rather than the invalid-parameter path.
    $run09 = Invoke-T9 -Arguments (@('-ExecutablePath', $script:FakeExecutable) + $runtimeArgs +
        @('-MinimumOsBuild', '65535', '-ProcessName', $testProcessName, '-PreflightOnly', '-OutputPath', $report09))
    $res09 = Read-ReportResults -Path $report09
    $osRow09 = $null
    if ($res09.ContainsKey('T9-01a')) { $osRow09 = $res09['T9-01a'] }
    $ok09 = ($run09.ExitCode -eq 2) -and ($null -ne $osRow09) -and ($osRow09.Status -eq 'BLOCKED')
    Add-Test -Id 'T-09' -Name 'Preflight failure reports BLOCKED and exits 2' -Passed $ok09 `
        -Detail (Format-RunDetail -Base "exit=$($run09.ExitCode) osRow=$(if ($null -ne $osRow09) { $osRow09.Status } else { 'n/a' })" -Run $run09)

    # -----------------------------------------------------------------------
    # T-10  MISSING EXECUTABLE  ->  exit 2
    # -----------------------------------------------------------------------
    $missingExe = Join-Path $workDir 'no-such-directory\Aeron.Desktop.exe'
    $report10 = Join-Path $workDir 't10-missing-executable.txt'
    $run10 = Invoke-T9 -Arguments (@('-ExecutablePath', $missingExe) + $runtimeArgs +
        @('-MinimumOsBuild', '0', '-ProcessName', $testProcessName, '-PreflightOnly', '-OutputPath', $report10))
    $res10 = Read-ReportResults -Path $report10
    $exeRow10 = $null
    if ($res10.ContainsKey('T9-01c')) { $exeRow10 = $res10['T9-01c'] }
    $ok10 = ($run10.ExitCode -eq 2) -and ($null -ne $exeRow10) -and ($exeRow10.Status -eq 'BLOCKED')
    Add-Test -Id 'T-10' -Name 'A missing executable reports BLOCKED and exits 2' -Passed $ok10 `
        -Detail (Format-RunDetail -Base "exit=$($run10.ExitCode) exeRow=$(if ($null -ne $exeRow10) { $exeRow10.Status } else { 'n/a' })" -Run $run10)

    # -----------------------------------------------------------------------
    # T-11  MISSING RUNTIME  ->  exit 2
    # -----------------------------------------------------------------------
    $report11 = Join-Path $workDir 't11-missing-runtime.txt'
    $run11 = Invoke-T9 -Arguments (@('-ExecutablePath', $script:FakeExecutable) +
        @('-RequiredRuntimeName', 'Aeron.T9.NoSuchRuntime', '-RequiredRuntimeVersionPrefix', '0.0.',
            '-MinimumOsBuild', '0', '-ProcessName', $testProcessName, '-PreflightOnly', '-OutputPath', $report11))
    $res11 = Read-ReportResults -Path $report11
    $rtRow11 = $null
    if ($res11.ContainsKey('T9-01b')) { $rtRow11 = $res11['T9-01b'] }
    $ok11 = ($run11.ExitCode -eq 2) -and ($null -ne $rtRow11) -and ($rtRow11.Status -eq 'BLOCKED')
    Add-Test -Id 'T-11' -Name 'A missing runtime reports BLOCKED and exits 2' -Passed $ok11 `
        -Detail (Format-RunDetail -Base "exit=$($run11.ExitCode) runtimeRow=$(if ($null -ne $rtRow11) { $rtRow11.Status } else { 'n/a' })" -Run $run11)

    # -----------------------------------------------------------------------
    # T-12  OUTPUT PATH IS AN EXISTING DIRECTORY  ->  exit 2
    # -----------------------------------------------------------------------
    $run12 = Invoke-T9 -Arguments ($baseArgs + @('-PreflightOnly', '-OutputPath', $workDir))
    $ok12 = ($run12.ExitCode -eq 2) -and ((($run12.Stdout + $run12.Stderr)) -like '*FATAL*')
    Add-Test -Id 'T-12' -Name 'An output path that is a directory exits 2 with a clear message' -Passed $ok12 `
        -Detail (Format-RunDetail -Base "exit=$($run12.ExitCode) stdout=$($run12.Stdout.Trim())" -Run $run12)

    # -----------------------------------------------------------------------
    # T-13  OUTPUT DIRECTORY CANNOT BE CREATED  ->  exit 2
    # -----------------------------------------------------------------------
    $blockerFile = Join-Path $workDir 'blocker.txt'
    Set-Content -LiteralPath $blockerFile -Value 'not a directory' -ErrorAction Stop
    $unreachable = Join-Path (Join-Path $blockerFile 'child') 'report.txt'
    $run13 = Invoke-T9 -Arguments ($baseArgs + @('-PreflightOnly', '-OutputPath', $unreachable))
    $ok13 = ($run13.ExitCode -eq 2) -and ((($run13.Stdout + $run13.Stderr)) -like '*FATAL*')
    Add-Test -Id 'T-13' -Name 'An output directory that cannot be created exits 2 with a clear message' -Passed $ok13 `
        -Detail (Format-RunDetail -Base "exit=$($run13.ExitCode) stdout=$($run13.Stdout.Trim())" -Run $run13)

    # -----------------------------------------------------------------------
    # T-14  ONLY THE REPORT FILE IS CREATED
    # -----------------------------------------------------------------------
    $isolatedDir = Join-Path $workDir 'isolated'
    New-Item -ItemType Directory -Path $isolatedDir -Force -ErrorAction Stop | Out-Null
    $report14 = Join-Path $isolatedDir 'report.txt'
    $run14 = Invoke-T9 -Arguments ($baseArgs + @('-PreflightOnly', '-OutputPath', $report14))
    $created = @(Get-ChildItem -LiteralPath $isolatedDir -Recurse -File -Force -ErrorAction SilentlyContinue)
    $ok14 = ($run14.ExitCode -eq 0) -and ($created.Count -eq 1) -and ($created[0].Name -eq 'report.txt')
    Add-Test -Id 'T-14' -Name 'The only file the script creates is the configured report' -Passed $ok14 `
        -Detail (Format-RunDetail -Base "exit=$($run14.ExitCode) filesCreated=$($created.Count) names=$(($created | ForEach-Object { $_.Name }) -join ',')" -Run $run14)

    # -----------------------------------------------------------------------
    # T-15  SECURITY INVARIANTS (STATIC)
    # -----------------------------------------------------------------------
    $source = Get-Content -LiteralPath $scriptUnderTest -Raw -ErrorAction Stop
    $forbidden = @(
        @{ Name = 'registry write'; Pattern = '(?i)\b(Set-ItemProperty|New-ItemProperty|Remove-ItemProperty|Clear-ItemProperty)\b' },
        @{ Name = 'destructive filesystem operation'; Pattern = '(?i)\b(Remove-Item|Move-Item|Rename-Item|Copy-Item)\b' },
        @{ Name = 'arbitrary file write'; Pattern = '(?i)\b(Set-Content|Add-Content|Out-File|Export-Csv|Export-Clixml)\b' },
        @{ Name = 'firewall change'; Pattern = '(?i)\b(New-NetFirewallRule|Set-NetFirewallProfile|Set-NetFirewallRule|New-NetFirewallProfile)\b' },
        @{ Name = 'defender change'; Pattern = '(?i)\b(Set-MpPreference|Add-MpPreference|Remove-MpPreference)\b' },
        @{ Name = 'software installation'; Pattern = '(?i)\b(winget|choco|scoop|msiexec|Install-Package|Install-Module)\b' },
        @{ Name = 'network access'; Pattern = '(?i)\b(Invoke-WebRequest|Invoke-RestMethod|Start-BitsTransfer|WebClient|TcpClient)\b' },
        @{ Name = 'dynamic code execution'; Pattern = '(?i)\b(Invoke-Expression)\b|\biex\b' },
        @{ Name = 'credential access'; Pattern = '(?i)\bGet-Credential\b|\$env:[A-Za-z_]*(PASSWORD|PASSWD|TOKEN|SECRET|APIKEY|API_KEY)' },
        @{ Name = 'service control'; Pattern = '(?i)\b(Start-Service|Stop-Service|Set-Service|Restart-Service)\b' },
        @{ Name = 'process stopped by name'; Pattern = '(?i)Stop-Process[^\r\n]*-Name' }
    )

    $violations = @()
    foreach ($rule in $forbidden) {
        if ($source -match $rule.Pattern) { $violations += $rule.Name }
    }
    Add-Test -Id 'T-15' -Name 'The script contains no operation that could modify the machine' -Passed ($violations.Count -eq 0) `
        -Detail $(if ($violations.Count -eq 0) { "all $($forbidden.Count) prohibited-operation classes absent" } else { 'found: ' + ($violations -join ', ') })

    # -----------------------------------------------------------------------
    # T-16  EVERY STARTED PROCESS IS THE EXECUTABLE UNDER TEST
    # -----------------------------------------------------------------------
    $startLines = @(Get-Content -LiteralPath $scriptUnderTest -ErrorAction Stop | Where-Object { $_ -match 'Start-Process' })
    $badStarts = @($startLines | Where-Object { $_ -notmatch '\$ExecutablePath' })
    Add-Test -Id 'T-16' -Name 'The only process the script starts is the executable under test' -Passed ($badStarts.Count -eq 0) `
        -Detail "startProcess occurrences=$($startLines.Count) unrelated=$($badStarts.Count)"

    # -----------------------------------------------------------------------
    # T-17  NEW-ITEM IS USED ONLY TO CREATE THE REPORT DIRECTORY
    # -----------------------------------------------------------------------
    $newItemLines = @(Get-Content -LiteralPath $scriptUnderTest -ErrorAction Stop | Where-Object { $_ -match 'New-Item' })
    $badNewItems = @($newItemLines | Where-Object { $_ -notmatch '-ItemType\s+Directory' })
    Add-Test -Id 'T-17' -Name 'New-Item is used only to create the report directory' -Passed ($badNewItems.Count -eq 0) `
        -Detail "New-Item occurrences=$($newItemLines.Count) unrelated=$($badNewItems.Count)"

    # -----------------------------------------------------------------------
    # T-18  THE EXIT-CODE CONTRACT IS DOCUMENTED IN THE SCRIPT
    # -----------------------------------------------------------------------
    $contractOk = ($source -like '*EXIT CODE CONTRACT*') -and ($source -like '*exit 2*') -and
    ($source -like '*Multiple instances are NOT a successful single-instance observation*')
    Add-Test -Id 'T-18' -Name 'The exit-code contract is documented in the script header' -Passed $contractOk `
        -Detail 'exit code contract, and the multi-instance rule, are stated in the header'

    # -----------------------------------------------------------------------
    # T-19  AN OUT-OF-RANGE PARAMETER  ->  exit 2, not 1
    # -----------------------------------------------------------------------
    $report19 = Join-Path $workDir 't19-invalid-parameter.txt'
    $run19 = Invoke-T9 -Arguments (@('-ExecutablePath', $script:FakeExecutable) +
        @('-HideRestoreCycles', '999', '-PreflightOnly', '-OutputPath', $report19))
    $ok19 = ($run19.ExitCode -eq 2) -and ((($run19.Stdout + $run19.Stderr)) -like '*INVALID PARAMETER*')
    Add-Test -Id 'T-19' -Name 'An out-of-range parameter exits 2, not 1' -Passed $ok19 `
        -Detail (Format-RunDetail -Base "exit=$($run19.ExitCode) stdout=$($run19.Stdout.Trim())" -Run $run19)

    # -----------------------------------------------------------------------
    # T-20  A MISSING REQUIRED PARAMETER  ->  exit 2, not 1
    # -----------------------------------------------------------------------
    $report20 = Join-Path $workDir 't20-missing-parameter.txt'
    $run20 = Invoke-T9 -Arguments (@('-PreflightOnly', '-OutputPath', $report20))
    $ok20 = ($run20.ExitCode -eq 2) -and ((($run20.Stdout + $run20.Stderr)) -like '*INVALID PARAMETER*')
    Add-Test -Id 'T-20' -Name 'A missing required parameter exits 2, not 1' -Passed $ok20 `
        -Detail (Format-RunDetail -Base "exit=$($run20.ExitCode) stdout=$($run20.Stdout.Trim())" -Run $run20)

    # -----------------------------------------------------------------------
    # SUMMARY
    # -----------------------------------------------------------------------
    Write-Host ""
    Write-Host "=== AERON T9 VERIFICATION SCRIPT TEST SUITE ==="
    Write-Host ""
    foreach ($t in $script:Tests) {
        $mark = if ($t.Result -eq 'PASS') { 'PASS' } else { 'FAIL' }
        Write-Host ("  [{0}] {1,-4} {2}" -f $mark, $t.Id, $t.Test)
        if ($t.Result -eq 'FAIL') { Write-Host ("           {0}" -f $t.Detail) }
        else { Write-Host ("           {0}" -f $t.Detail) }
    }

    $failed = @($script:Tests | Where-Object { $_.Result -eq 'FAIL' })
    Write-Host ""
    Write-Host "Tests run    : $($script:Tests.Count)"
    Write-Host "Tests passed : $($script:Tests.Count - $failed.Count)"
    Write-Host "Tests failed : $($failed.Count)"
    Write-Host ""

    if ($failed.Count -gt 0) {
        Write-Error "AERON T9 verification script test suite FAILED."
        exit 1
    }

    Write-Host "AERON T9 verification script test suite PASSED."
    exit 0
}
finally {
    Stop-FakeProcesses
    try {
        if (Test-Path -LiteralPath $workDir) { Remove-Item -LiteralPath $workDir -Recurse -Force -ErrorAction SilentlyContinue }
    }
    catch { }
}
