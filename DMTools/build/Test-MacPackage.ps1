<#
.SYNOPSIS
    Checks a macOS package made by Pack.ps1 (on a Mac): its bundle, its Info.plist, the signature of its program, and,
    with -Run, that the app starts from the bundle and shows a stat block preview (DMTools --smoke).

.DESCRIPTION
    The .pkg is expanded into artifacts/check/<runtime>; nothing is installed. Run by CI after each macOS pack: nobody
    here has a Mac, so this is the check made before a friend tries the package.

.EXAMPLE
    ./build/Test-MacPackage.ps1 -Runtime osx-arm64 -Run
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('osx-arm64', 'osx-x64')]
    [string] $Runtime,

    # Starts the app from the bundle (an Intel build runs under Rosetta on Apple Silicon).
    [switch] $Run
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$SolutionFolder = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$InstallerFolder = Join-Path $SolutionFolder "artifacts/installer/$Runtime"
$CheckFolder = Join-Path $SolutionFolder "artifacts/check/$Runtime"
$SmokeTimeLimit = [TimeSpan]::FromMinutes(2)

function Invoke-Tool {
    param([string] $Command, [string[]] $Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "'$Command $($Arguments -join ' ')' failed (exit code $LASTEXITCODE)." }
}

function Expand-Package {
    $package = @(Get-ChildItem $InstallerFolder -Filter '*.pkg')
    if ($package.Count -ne 1) { throw "Expected one .pkg in $InstallerFolder, found $($package.Count)." }
    if (Test-Path $CheckFolder) { Remove-Item $CheckFolder -Recurse -Force }
    Invoke-Tool pkgutil @('--expand-full', $package[0].FullName, $CheckFolder)
    $bundle = @(Get-ChildItem $CheckFolder -Directory -Recurse -Filter '*.app' | Where-Object { $_.FullName -notmatch '\.app/.+\.app' })
    if ($bundle.Count -eq 0) { throw "No .app bundle in $($package[0].Name)." }
    return $bundle[0].FullName
}

function Test-Bundle {
    param([string] $Bundle)
    $plist = Join-Path $Bundle 'Contents/Info.plist'
    Write-Host "--- $plist"
    Invoke-Tool plutil @('-p', $plist)
    $program = Join-Path $Bundle 'Contents/MacOS/DMTools'
    if (-not (Test-Path $program)) { throw "The bundle has no program at $program." }
    Write-Host "--- signature of $program"
    Invoke-Tool codesign @('--verify', '--verbose=2', $program)
    # Informative only: an app without an Apple Developer identity is expected to be rejected here.
    Write-Host '--- Gatekeeper assessment (expected: rejected, opened with "Open Anyway")'
    & spctl --assess --verbose=4 $Bundle
    return $program
}

function Invoke-Smoke {
    param([string] $Program)
    $log = Join-Path $CheckFolder 'smoke.log'
    $process = Start-Process $Program -ArgumentList '--smoke' -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru
    if (-not $process.WaitForExit([int]$SmokeTimeLimit.TotalMilliseconds)) {
        Stop-Process -Id $process.Id -Force
        throw "The app did not finish its smoke run within $SmokeTimeLimit."
    }
    Get-Content $log, "$log.err" -ErrorAction SilentlyContinue | Write-Host
    if ($process.ExitCode -ne 0) { throw "The smoke run failed (exit code $($process.ExitCode))." }
}

$bundle = Expand-Package
$program = Test-Bundle $bundle
if ($Run) { Invoke-Smoke $program }
Write-Host "$Runtime package checked: $bundle"
