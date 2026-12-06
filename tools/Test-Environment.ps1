# M0 checks only. No installs, cloud writes, or Unity edits.
# -CheckMySQL uses the local credentials file only when it has been configured.
[CmdletBinding()]
param(
    [string]$ProjectPath,
    [string]$EditorPath,
    [switch]$CheckDevice,
    [switch]$DockerSmoke,
    [switch]$CheckMySQL
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$checks = New-Object 'System.Collections.Generic.List[object]'

function Add-Check {
    param([string]$Name, [string]$Status, [string]$Detail, [bool]$Required = $true)
    $row = [pscustomobject]@{ name = $Name; status = $Status; required = $Required; detail = $Detail.Trim() }
    [void]$checks.Add($row)
    Write-Host ('[{0}] {1}: {2}' -f $Status, $Name, $row.detail)
}

function Invoke-NativeCheck {
    param([string]$Executable, [string[]]$CommandArgs)
    $previousPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        $commandOutput = (& $Executable @CommandArgs 2>&1 | ForEach-Object { $_.ToString() } | Out-String) -replace "`0", ''
        $commandCode = $LASTEXITCODE
        return [pscustomobject]@{ code = $commandCode; output = $commandOutput.Trim() }
    } catch {
        return [pscustomobject]@{ code = -1; output = $_.Exception.Message }
    } finally {
        $ErrorActionPreference = $previousPreference
    }
}

Write-Host 'RUNEBOUND M0 - automatic checks; manual acceptance is still required.'

$gitCommand = Get-Command git.exe -ErrorAction SilentlyContinue
if ($gitCommand) {
    $gitVersion = Invoke-NativeCheck $gitCommand.Source @('--version')
    Add-Check 'Git' $(if ($gitVersion.code -eq 0) { 'PASS' } else { 'FAIL' }) $gitVersion.output
    $gitRoot = Invoke-NativeCheck $gitCommand.Source @('-C', $repoRoot, 'rev-parse', '--show-toplevel')
    $rootMatches = $false
    if ($gitRoot.code -eq 0) {
        $rootMatches = [IO.Path]::GetFullPath($gitRoot.output) -eq [IO.Path]::GetFullPath($repoRoot)
    }
    Add-Check 'Repository' $(if ($rootMatches) { 'PASS' } else { 'FAIL' }) $gitRoot.output
} else {
    Add-Check 'Git' 'MISSING' 'Install Git for Windows.'
}

$venvPython = Join-Path $repoRoot '.venv\Scripts\python.exe'
if (Test-Path -LiteralPath $venvPython) {
    $venvCheck = Invoke-NativeCheck $venvPython @('-X', 'utf8', '-c', 'import sys; print(sys.version.split()[0]); print(sys.prefix != sys.base_prefix); raise SystemExit(0 if sys.prefix != sys.base_prefix else 1)')
    Add-Check 'Python venv' $(if ($venvCheck.code -eq 0) { 'PASS' } else { 'FAIL' }) $venvCheck.output
    $pipCheck = Invoke-NativeCheck $venvPython @('-X', 'utf8', '-m', 'pip', '--version')
    Add-Check 'venv pip' $(if ($pipCheck.code -eq 0) { 'PASS' } else { 'FAIL' }) $pipCheck.output
} else {
    Add-Check 'Python venv' 'MISSING' 'Run python -X utf8 -m venv .venv at the repository root.'
}

if (-not $ProjectPath) {
    $projectCandidates = @(Get-ChildItem -LiteralPath $repoRoot -Directory | Where-Object {
        Test-Path -LiteralPath (Join-Path $_.FullName 'ProjectSettings\ProjectVersion.txt')
    })
    $unityFolder = Join-Path $repoRoot 'unity'
    if (Test-Path -LiteralPath $unityFolder) {
        $projectCandidates += @(Get-ChildItem -LiteralPath $unityFolder -Directory | Where-Object {
            Test-Path -LiteralPath (Join-Path $_.FullName 'ProjectSettings\ProjectVersion.txt')
        })
    }
    if ($projectCandidates.Count -eq 1) {
        $ProjectPath = $projectCandidates[0].FullName
    } else {
        Add-Check 'Unity project selection' 'PENDING' 'Pass -ProjectPath when zero or multiple Unity projects are found.'
    }
}

$adbPath = $null
if ($ProjectPath) {
    $versionFile = Join-Path $ProjectPath 'ProjectSettings\ProjectVersion.txt'
    if ((Test-Path -LiteralPath $versionFile) -and ((Get-Content -LiteralPath $versionFile -Raw) -match 'm_EditorVersion:\s*(\S+)')) {
        $projectVersion = $Matches[1]
        Add-Check 'Unity project' 'PASS' ('Editor version: ' + $projectVersion)
        if (-not $EditorPath) {
            $EditorPath = Join-Path $env:ProgramFiles ('Unity\Hub\Editor\' + $projectVersion + '\Editor')
        }
        $unityExecutable = Join-Path $EditorPath 'Unity.exe'
        Add-Check 'Unity executable' $(if (Test-Path -LiteralPath $unityExecutable) { 'PASS' } else { 'MISSING' }) $unityExecutable
        $playerRoot = Join-Path $EditorPath 'Data\PlaybackEngines'
        $windowsPlayer = Join-Path $playerRoot 'windowsstandalonesupport'
        Add-Check 'Windows player files' $(if (Test-Path -LiteralPath $windowsPlayer) { 'PASS' } else { 'MISSING' }) 'Presence check only; no Windows build was run.'
        $androidRoot = Join-Path $playerRoot 'AndroidPlayer'
        $adbPath = Join-Path $androidRoot 'SDK\platform-tools\adb.exe'
        if (Test-Path -LiteralPath $adbPath) {
            $adbVersion = Invoke-NativeCheck $adbPath @('version')
            Add-Check 'Android ADB' $(if ($adbVersion.code -eq 0) { 'PASS' } else { 'FAIL' }) $adbVersion.output
        } else {
            Add-Check 'Android ADB' 'MISSING' 'Add Android SDK and NDK Tools for this Editor.'
        }
        $javaPath = Join-Path $androidRoot 'OpenJDK\bin\java.exe'
        if (Test-Path -LiteralPath $javaPath) {
            $javaVersion = Invoke-NativeCheck $javaPath @('-version')
            Add-Check 'Android Java' $(if ($javaVersion.code -eq 0) { 'PASS' } else { 'FAIL' }) $javaVersion.output
        } else {
            Add-Check 'Android Java' 'MISSING' 'Add OpenJDK for this Editor.'
        }
        $ndkProperties = Join-Path $androidRoot 'NDK\source.properties'
        Add-Check 'Android NDK files' $(if (Test-Path -LiteralPath $ndkProperties) { 'PASS' } else { 'MISSING' }) 'Presence check only; no Android build was run.'
    } else {
        Add-Check 'Unity project' 'FAIL' 'ProjectVersion.txt was not found or could not be parsed.'
    }
}

$wslCommand = Get-Command wsl.exe -ErrorAction SilentlyContinue
if ($wslCommand) {
    $wslVersion = Invoke-NativeCheck $wslCommand.Source @('--version')
    Add-Check 'WSL version' $(if ($wslVersion.code -eq 0) { 'PASS' } else { 'PENDING' }) $wslVersion.output $false
    $wslStatus = Invoke-NativeCheck $wslCommand.Source @('--status')
    Add-Check 'WSL status' $(if ($wslStatus.code -eq 0) { 'PASS' } else { 'PENDING' }) $wslStatus.output $false
} else {
    Add-Check 'WSL' 'MISSING' 'Install WSL2 before using the Docker WSL2 backend.'
}

$dockerCommand = Get-Command docker.exe -ErrorAction SilentlyContinue
if (-not $dockerCommand) {
    # A newly installed Desktop may not be visible in an existing process PATH.
    $dockerLocations = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop\resources\bin\docker.exe'),
        (Join-Path $env:ProgramFiles 'Docker\Docker\resources\bin\docker.exe')
    )
    foreach ($dockerLocation in $dockerLocations) {
        if (Test-Path -LiteralPath $dockerLocation) {
            $dockerCommand = [pscustomobject]@{ Source = $dockerLocation }
            break
        }
    }
}
$engineReady = $false
$composeReady = $false
if ($dockerCommand) {
    # Keep credential helpers discoverable in this process after a fresh install.
    # This does not change the user's persistent PATH.
    $dockerBinPath = Split-Path -Parent $dockerCommand.Source
    if (($env:Path -split ';') -notcontains $dockerBinPath) {
        $env:Path = $dockerBinPath + ';' + $env:Path
    }
    $dockerVersion = Invoke-NativeCheck $dockerCommand.Source @('--version')
    Add-Check 'Docker CLI' $(if ($dockerVersion.code -eq 0) { 'PASS' } else { 'FAIL' }) $dockerVersion.output
    $engineVersion = Invoke-NativeCheck $dockerCommand.Source @('info', '--format', '{{.ServerVersion}}')
    $engineReady = $engineVersion.code -eq 0
    Add-Check 'Docker Engine' $(if ($engineReady) { 'PASS' } else { 'FAIL' }) $engineVersion.output
    $composeVersion = Invoke-NativeCheck $dockerCommand.Source @('compose', 'version')
    $composeReady = $composeVersion.code -eq 0
    Add-Check 'Compose plugin' $(if ($composeReady) { 'PASS' } else { 'FAIL' }) $composeVersion.output
} else {
    Add-Check 'Docker Desktop' 'MISSING' 'Docker CLI was not found on PATH or in standard install locations. Install Desktop and open a new terminal.'
}

if ($DockerSmoke -and $engineReady -and $composeReady) {
    $hello = Invoke-NativeCheck $dockerCommand.Source @('run', '--rm', 'hello-world:latest')
    $helloPassed = ($hello.code -eq 0) -and ($hello.output -match 'Hello from Docker!')
    Add-Check 'Docker hello-world' $(if ($helloPassed) { 'PASS' } else { 'FAIL' }) $hello.output
    $smokeFile = Join-Path $PSScriptRoot 'compose.smoke.yml'
    try {
        $composeRun = Invoke-NativeCheck $dockerCommand.Source @('compose', '-p', 'runebound-m0', '-f', $smokeFile, 'up', '--abort-on-container-exit', '--exit-code-from', 'hello')
        $composePassed = ($composeRun.code -eq 0) -and ($composeRun.output -match 'Hello from Docker!')
        Add-Check 'Compose hello-world' $(if ($composePassed) { 'PASS' } else { 'FAIL' }) $composeRun.output
    } finally {
        $cleanup = Invoke-NativeCheck $dockerCommand.Source @('compose', '-p', 'runebound-m0', '-f', $smokeFile, 'down')
        Add-Check 'Compose cleanup' $(if ($cleanup.code -eq 0) { 'PASS' } else { 'FAIL' }) $cleanup.output
    }
} else {
    Add-Check 'Docker runtime smoke' 'PENDING' 'After Engine and Compose are ready, rerun with -DockerSmoke.' $false
}

if ($CheckDevice -and $adbPath -and (Test-Path -LiteralPath $adbPath)) {
    $deviceList = Invoke-NativeCheck $adbPath @('devices', '-l')
    $authorizedDevices = @($deviceList.output -split "`r?`n" | Where-Object { $_ -match '^\S+\s+device(?:\s|$)' })
    if (($deviceList.code -eq 0) -and ($authorizedDevices.Count -eq 1)) {
        $phoneModel = Invoke-NativeCheck $adbPath @('shell', 'getprop', 'ro.product.model')
        $phoneAndroid = Invoke-NativeCheck $adbPath @('shell', 'getprop', 'ro.build.version.release')
        $phoneReady = ($phoneModel.code -eq 0) -and ($phoneAndroid.code -eq 0)
        Add-Check 'Android device' $(if ($phoneReady) { 'PASS' } else { 'FAIL' }) ('Authorized device count=1; model=' + $phoneModel.output + '; Android=' + $phoneAndroid.output)
        $arPackage = Invoke-NativeCheck $adbPath @('shell', 'pm', 'path', 'com.google.ar.core')
        $packagePresent = ($arPackage.code -eq 0) -and ($arPackage.output -match 'package:')
        Add-Check 'Google Play Services for AR' $(if ($packagePresent) { 'PASS' } else { 'PENDING' }) 'Package presence only; AR plane detection has not been tested.'
    } else {
        Add-Check 'Android device' 'PENDING' 'Connect one authorized device. Unlock phone and accept RSA. Serial numbers are not saved.'
    }
} else {
    Add-Check 'Android device' 'PENDING' 'Connect POCO X4 GT and rerun with -CheckDevice.' $false
}

$manualPending = @('MySQL authentication and write/read', 'Android device connection deferred by user', 'Cloud account readiness', 'User acceptance before M1')
$decisionsPath = Join-Path $repoRoot 'docs\M0_DECISIONS.json'
if (Test-Path -LiteralPath $decisionsPath) {
    $decisions = Get-Content -LiteralPath $decisionsPath -Raw | ConvertFrom-Json
    if ($decisions.unity.editor_version -eq $projectVersion -and $decisions.unity.play_stop_confirmed) {
        Add-Check 'Unity Play/Stop confirmation' 'PASS' ('User-reported, not independently automated. Editor: ' + $decisions.unity.editor_version) $false
    }
}
if ($CheckMySQL -and (Test-Path -LiteralPath $venvPython)) {
    $mysqlTool = Join-Path $PSScriptRoot 'MySQL-Environment.py'
    $mysqlConfigured = Test-Path -LiteralPath (Join-Path $repoRoot '.env.mysql.local')
    $mysqlMode = $(if ($mysqlConfigured) { 'verify' } else { 'probe' })
    $mysqlResult = Invoke-NativeCheck $venvPython @('-X', 'utf8', $mysqlTool, $mysqlMode)
    Add-Check 'MySQL local server' $(if ($mysqlResult.code -eq 0) { 'PASS' } else { 'FAIL' }) $mysqlResult.output
    if ($mysqlConfigured -and $mysqlResult.code -eq 0) {
        $manualPending = @($manualPending | Where-Object { $_ -ne 'MySQL authentication and write/read' })
    } elseif (-not $mysqlConfigured) {
        Add-Check 'MySQL authentication and write/read' 'PENDING' 'Run MySQL-Environment.py configure in your own terminal; no password is requested in chat.'
    }
}
$failures = @($checks | Where-Object { $_.required -and $_.status -ne 'PASS' })
$report = [ordered]@{
    checked_at_utc = [DateTime]::UtcNow.ToString('o')
    milestone = 'M0'
    automatic_checks_passed = ($failures.Count -eq 0)
    milestone_accepted = $false
    checks = @($checks.ToArray())
    manual_pending = $manualPending
}
$reportFolder = Join-Path $repoRoot 'evidence\local'
[void](New-Item -ItemType Directory -Force -Path $reportFolder)
$reportPath = Join-Path $reportFolder 'environment-latest.json'
$report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $reportPath -Encoding UTF8
Write-Host ('Report: ' + $reportPath)
Write-Host ('Required automatic checks still unresolved: ' + $failures.Count)
Write-Host 'M0 is NOT accepted automatically. No game/backend/ML/AR/build completion is implied.'
if ($failures.Count -gt 0) { exit 1 }
exit 0
