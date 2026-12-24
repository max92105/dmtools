<#
.SYNOPSIS
    Builds the Windows installer of DM Tools: artifacts/installer/DMToolsApp-win-Setup.exe.

.DESCRIPTION
    Publishes the WPF application self-contained (no .NET to install), then packs it with Velopack (vpk, pinned in
    dotnet-tools.json). The same script runs in CI (release.yml) and by hand. Running a newer Setup.exe over an
    installed copy updates it; the user's data (%LocalAppData%\DMTools) is never in the install folder.

.PARAMETER Version
    The version to release: 1.2.0, or with a label, 1.2.0-beta.1. Its numbers must be the VersionPrefix of
    Directory.Build.props (the next release). Default: VersionPrefix-dev, an installer for testing.

.EXAMPLE
    ./build/Pack-Windows.ps1 -Version 1.2.0
#>
[CmdletBinding()]
param(
    [string] $Version
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Frozen: Velopack recognises an installed copy, and later its update feed, by these. Never "DMTools" as the id:
# uninstalling deletes %LocalAppData%\<id>, and %LocalAppData%\DMTools holds the user's database.
$PackId = 'DMToolsApp'
$Runtime = 'win-x64'
$AppTitle = 'DM Tools'
$MainExecutable = 'DMTools.exe'

$SolutionFolder = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Project = Join-Path $SolutionFolder 'legacy\DMTools.Wpf\DMTools.csproj'
$Icon = Join-Path $SolutionFolder 'legacy\DMTools.Wpf\Ressource\DNDIcon.ico'
$PublishFolder = Join-Path $SolutionFolder 'artifacts\publish'
$InstallerFolder = Join-Path $SolutionFolder 'artifacts\installer'

function Invoke-Tool {
    param([string] $Command, [string[]] $Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "'$Command $($Arguments -join ' ')' failed (exit code $LASTEXITCODE)." }
}

# The value of one MSBuild element or attribute of a file of the solution, or a clear error when it is missing.
function Get-MSBuildValue {
    param([string] $FileName, [string] $XPath)
    [xml] $document = Get-Content (Join-Path $SolutionFolder $FileName)
    $node = $document.SelectSingleNode($XPath)
    if (-not $node) { throw "$FileName has no $XPath." }
    # An attribute's text is its Value (its InnerText reads empty in Windows PowerShell 5.1).
    if ($node -is [System.Xml.XmlAttribute]) { return $node.Value }
    return $node.InnerText
}

function Get-VersionPrefix {
    return Get-MSBuildValue 'Directory.Build.props' '/Project/PropertyGroup/VersionPrefix'
}

function Resolve-ReleaseVersion {
    param([string] $RequestedVersion)
    $prefix = Get-VersionPrefix
    if (-not $RequestedVersion) { return "$prefix-dev" }
    if ($RequestedVersion -notmatch '^(\d+\.\d+\.\d+)(-[0-9A-Za-z.-]+)?$') {
        throw "'$RequestedVersion' is not a version such as 1.2.0 or 1.2.0-beta.1."
    }
    if ($Matches[1] -ne $prefix) {
        throw "Version $RequestedVersion does not match VersionPrefix $prefix in Directory.Build.props: change one of them."
    }
    return $RequestedVersion
}

function Assert-VpkMatchesVelopack {
    $library = Get-MSBuildValue 'Directory.Packages.props' "/Project/ItemGroup/PackageVersion[@Include='Velopack']/@Version"
    $tool = (Get-Content (Join-Path $SolutionFolder 'dotnet-tools.json') -Raw | ConvertFrom-Json).tools.vpk.version
    if ($library -ne $tool) {
        throw "vpk $tool (dotnet-tools.json) differs from the Velopack package $library (Directory.Packages.props)."
    }
}

# A folder that could not be emptied (a file still open) stops the script: old files would be packed with the new ones.
function Clear-Folder {
    param([string] $Folder)
    if (Test-Path $Folder) { Remove-Item $Folder -Recurse -Force }
}

function Publish-Application {
    param([string] $ReleaseVersion)
    Clear-Folder $PublishFolder
    Invoke-Tool dotnet @('publish', $Project, '-c', 'Release', '-r', $Runtime, '--self-contained', 'true',
        "-p:Version=$ReleaseVersion", '-o', $PublishFolder)
}

# A clone without Git LFS has a small text pointer instead of the database: installing that would give friends no data.
function Assert-PublishedDatabase {
    $database = Join-Path $PublishFolder 'Database\DmToolDatabase.db'
    if (-not (Test-Path $database)) { throw "The published application has no database ($database)." }
    if ((Get-Item $database).Length -lt 1MB) {
        throw "$database is a Git LFS pointer, not the database: run 'git lfs pull'."
    }
}

function New-Installer {
    param([string] $ReleaseVersion)
    # Emptied first: vpk refuses a version that is not newer than a release already in its output folder.
    Clear-Folder $InstallerFolder
    Invoke-Tool dotnet @('tool', 'restore')
    Invoke-Tool dotnet @('vpk', 'pack', '--skip-updates',
        '--packId', $PackId, '--packVersion', $ReleaseVersion, '--packDir', $PublishFolder, '--runtime', $Runtime,
        '--mainExe', $MainExecutable, '--packTitle', $AppTitle, '--packAuthors', $AppTitle, '--icon', $Icon,
        '--framework', 'webview2', '--noPortable', '--outputDir', $InstallerFolder)
}

Push-Location $SolutionFolder
try {
    $releaseVersion = Resolve-ReleaseVersion $Version
    Assert-VpkMatchesVelopack
    Publish-Application $releaseVersion
    Assert-PublishedDatabase
    New-Installer $releaseVersion

    $setup = Get-Item (Join-Path $InstallerFolder "$PackId-win-Setup.exe")
    Write-Host ("DM Tools {0}: {1} ({2:N0} MB)" -f $releaseVersion, $setup.FullName, ($setup.Length / 1MB))
}
finally {
    Pop-Location
}
