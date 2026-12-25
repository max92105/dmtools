<#
.SYNOPSIS
    Creates the draft GitHub release of a version from the packages of the three systems (release.yml's last job).

.DESCRIPTION
    Each runtime's files (from Pack.ps1) are in <Packages>/<runtime>. The files friends pick get plain names; Velopack's
    packages and release lists keep theirs (automatic updates will read them later). The expected files are checked
    before anything is created; with -DryRun, the release is only described.

.EXAMPLE
    ./build/New-DraftRelease.ps1 -Tag v1.2.0 -Packages artifacts/packages
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Tag,
    [Parameter(Mandatory)] [string] $Packages,
    [switch] $DryRun
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$SolutionFolder = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

# Each runtime's installer, the name friends see, and the release list every update reads.
$Installers = @(
    @{ Runtime = 'win-x64'; Pattern = '*-Setup.exe'; FriendlyName = 'DM-Tools-Windows-Setup.exe'; ReleaseList = 'releases.win.json' }
    @{ Runtime = 'osx-arm64'; Pattern = '*-Setup.pkg'; FriendlyName = 'DM-Tools-Mac-Apple-chip.pkg'; ReleaseList = 'releases.osx-arm64.json' }
    @{ Runtime = 'osx-x64'; Pattern = '*-Setup.pkg'; FriendlyName = 'DM-Tools-Mac-Intel.pkg'; ReleaseList = 'releases.osx-x64.json' }
    @{ Runtime = 'linux-x64'; Pattern = '*.AppImage'; FriendlyName = 'DM-Tools-Linux.AppImage'; ReleaseList = 'releases.linux-x64.json' }
)
$Guides = @('INSTALL-Windows.md', 'INSTALL-Windows.fr.md', 'INSTALL-macOS.md', 'INSTALL-macOS.fr.md', 'INSTALL-Linux.md', 'INSTALL-Linux.fr.md')

function Get-ReleaseFiles {
    $files = [System.Collections.Generic.List[string]]::new()
    foreach ($installer in $Installers) {
        $folder = Join-Path $Packages $installer.Runtime
        $setup = @(Get-ChildItem $folder -Filter $installer.Pattern -ErrorAction SilentlyContinue)
        if ($setup.Count -ne 1) { throw "Expected one $($installer.Pattern) in $folder, found $($setup.Count)." }
        if (-not (Test-Path (Join-Path $folder $installer.ReleaseList))) { throw "$folder has no $($installer.ReleaseList)." }
        $friendly = Join-Path $folder $installer.FriendlyName
        Move-Item $setup[0].FullName $friendly -Force
        $files.AddRange([string[]]@(Get-ChildItem $folder -File | ForEach-Object FullName))
    }

    foreach ($guide in $Guides) { $files.Add((Join-Path $SolutionFolder "build/$guide")) }
    $duplicates = @($files | Group-Object { Split-Path $_ -Leaf } | Where-Object Count -gt 1 | ForEach-Object Name)
    if ($duplicates.Count -gt 0) { throw "Two files of the release have the same name: $($duplicates -join ', ')." }
    return $files
}

$version = $Tag.TrimStart('v')
$files = Get-ReleaseFiles
$files | ForEach-Object { Write-Host "  $(Split-Path $_ -Leaf)" }
if ($DryRun) {
    Write-Host "Dry run: the draft release $Tag would have the $($files.Count) files above."
    return
}

# A version with a label (1.2.0-beta.1) is marked as a pre-release.
$prerelease = if ($version.Contains('-')) { @('--prerelease') } else { @() }
gh release create $Tag --draft --verify-tag --generate-notes --title "DM Tools $version" @prerelease @files
if ($LASTEXITCODE -ne 0) { throw "gh release create failed (exit code $LASTEXITCODE)." }
