<#
.SYNOPSIS
    Creates the draft GitHub release of a version from the packages of the three systems (release.yml's last job).

.DESCRIPTION
    Each runtime's files (from Pack.ps1) are in <Packages>/<runtime>. The files friends pick get plain names; Velopack's
    packages and release lists keep theirs (automatic updates will read them later). The expected files are checked
    before anything is created; with -DryRun, the release is only described. The release's text is
    build/release-notes/<version>.md when it exists (written for the friends, English and French), else GitHub's list
    of changes.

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

# Every file of the release: its path and the name it is published under. Everything is checked before anything moves.
function Get-ReleaseFiles {
    $files = [System.Collections.Generic.List[object]]::new()
    foreach ($installer in $Installers) {
        $folder = Join-Path $Packages $installer.Runtime
        $setup = @(Get-ChildItem $folder -Filter $installer.Pattern -ErrorAction SilentlyContinue)
        if ($setup.Count -ne 1) { throw "Expected one $($installer.Pattern) in $folder, found $($setup.Count)." }
        if (-not (Test-Path (Join-Path $folder $installer.ReleaseList))) { throw "$folder has no $($installer.ReleaseList)." }
        foreach ($file in Get-ChildItem $folder -File) {
            $name = if ($file.FullName -eq $setup[0].FullName) { $installer.FriendlyName } else { $file.Name }
            $files.Add([pscustomobject]@{ Path = $file.FullName; Name = $name })
        }
    }

    foreach ($guide in $Guides) { $files.Add([pscustomobject]@{ Path = (Join-Path $SolutionFolder "build/$guide"); Name = $guide }) }
    $duplicates = @($files | Group-Object Name | Where-Object Count -gt 1 | ForEach-Object Name)
    if ($duplicates.Count -gt 0) { throw "Two files of the release have the same name: $($duplicates -join ', ')." }
    return $files
}

# The installers take their friendly names (in their folders) just before the release is made.
function Rename-Installers {
    param($Files)
    foreach ($file in $Files) {
        if ((Split-Path $file.Path -Leaf) -ne $file.Name) {
            $renamed = Join-Path (Split-Path $file.Path) $file.Name
            Move-Item $file.Path $renamed -Force
            $file.Path = $renamed
        }
    }
}

$version = $Tag.TrimStart('v')
$files = Get-ReleaseFiles
$files | ForEach-Object { Write-Host "  $($_.Name)" }
$notesFile = Join-Path $SolutionFolder "build/release-notes/$version.md"
# @(...) around the if: an if returns a single item unwrapped, and a string splatted to a program goes letter by letter.
$notes = @(if (Test-Path $notesFile) { '--notes-file', $notesFile } else { '--generate-notes' })
if ($DryRun) {
    Write-Host "Dry run: the draft release $Tag would have the $($files.Count) files above (nothing was renamed)."
    Write-Host "Arguments of the text, one per line:"
    $notes | ForEach-Object { Write-Host "  $_" }
    return
}

Rename-Installers $files
$paths = @($files | ForEach-Object Path)

# A version with a label (1.2.0-beta.1) is marked as a pre-release.
$prerelease = @(if ($version.Contains('-')) { '--prerelease' })
gh release create $Tag --draft --verify-tag @notes --title "DM Tools $version" @prerelease @paths
if ($LASTEXITCODE -ne 0) { throw "gh release create failed (exit code $LASTEXITCODE)." }
