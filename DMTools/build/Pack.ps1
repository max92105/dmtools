<#
.SYNOPSIS
    Builds the DM Tools installer of one system: artifacts/installer/<runtime>/.

.DESCRIPTION
    Publishes the app self-contained (no .NET to install) for the runtime, then packs it with Velopack (vpk, pinned in
    dotnet-tools.json): a Setup.exe on Windows, a .pkg on macOS (made on a Mac only), an .AppImage on Linux. The same
    script runs in CI (build.yml, release.yml) and by hand, in Windows PowerShell or PowerShell 7. Installing a newer
    package over an installed copy updates it; the user's data (UserFolders) is never in the install folder.

.PARAMETER Runtime
    win-x64, osx-arm64 (Apple Silicon), osx-x64 (Intel Macs) or linux-x64.

.PARAMETER Version
    The version to release: 1.2.0, or with a label, 1.2.0-beta.1. Its numbers must be the VersionPrefix of
    Directory.Build.props (the next release). Default: VersionPrefix-dev, a package for testing.

.EXAMPLE
    ./build/Pack.ps1 -Runtime win-x64 -Version 1.2.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('win-x64', 'osx-arm64', 'osx-x64', 'linux-x64')]
    [string] $Runtime,

    [string] $Version
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# Frozen: Velopack recognises an installed copy, and later its update feed, by these. Never "DMTools" as the id:
# uninstalling deletes %LocalAppData%\<id> on Windows, and %LocalAppData%\DMTools holds the user's database. Each
# system and processor has its own channel (Windows keeps the default "win" of the copies installed since phase 3).
$PackId = 'DMToolsApp'
$AppTitle = 'DM Tools'
$BundleId = 'io.github.max92105.dmtools'
# The macOS app's name in Applications, the Finder and Launchpad (Velopack would name it after the packId).
$MacBundleName = 'DM Tools.app'
$Channels = @{ 'win-x64' = 'win'; 'osx-arm64' = 'osx-arm64'; 'osx-x64' = 'osx-x64'; 'linux-x64' = 'linux-x64' }

$SolutionFolder = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$Project = Join-Path $SolutionFolder 'src/DMTools.App/DMTools.App.csproj'
$WindowsIcon = Join-Path $SolutionFolder 'src/DMTools.App/Assets/DMTools.ico'
$PngIcon = Join-Path $SolutionFolder 'build/icons/DMTools.png'
$PublishFolder = Join-Path $SolutionFolder "artifacts/publish/$Runtime"
$InstallerFolder = Join-Path $SolutionFolder "artifacts/installer/$Runtime"
$BundleFolder = Join-Path $SolutionFolder "artifacts/bundle/$Runtime"
$IsWindowsRuntime = $Runtime.StartsWith('win-')
$IsMacRuntime = $Runtime.StartsWith('osx-')
$IsLinuxRuntime = $Runtime.StartsWith('linux-')
$MainExecutable = if ($IsWindowsRuntime) { 'DMTools.exe' } else { 'DMTools' }
# Not installed: debugging symbols (vpk's default) and the code documentation of DM Tools' own assemblies.
$Excluded = '.*\.pdb|DMTools(\..+)?\.xml'

# The tool's output goes to the console, never into a function's return value.
function Invoke-Tool {
    param([string] $Command, [string[]] $Arguments)
    & $Command @Arguments | Out-Host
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

function Resolve-ReleaseVersion {
    param([string] $RequestedVersion)
    $prefix = Get-MSBuildValue 'Directory.Build.props' '/Project/PropertyGroup/VersionPrefix'
    if (-not $RequestedVersion) { return "$prefix-dev" }
    if ($RequestedVersion -notmatch '^(\d+\.\d+\.\d+)(-[0-9A-Za-z.-]+)?$') {
        throw "'$RequestedVersion' is not a version such as 1.2.0 or 1.2.0-beta.1."
    }
    if ($Matches[1] -ne $prefix) {
        throw "Version $RequestedVersion does not match VersionPrefix $prefix in Directory.Build.props: change one of them."
    }
    return $RequestedVersion
}

function Assert-CanPackHere {
    # macOS packages need Apple's tools (codesign, pkgbuild); Windows and Linux packages can be made anywhere.
    $onMac = (Get-Variable IsMacOS -ValueOnly -ErrorAction SilentlyContinue) -eq $true
    if ($IsMacRuntime -and -not $onMac) { throw "A macOS package ($Runtime) can only be made on a Mac." }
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
    $database = Join-Path $PublishFolder 'Database/DmToolDatabase.db'
    if (-not (Test-Path $database)) { throw "The published application has no database ($database)." }
    if ((Get-Item $database).Length -lt 1MB) {
        throw "$database is a Git LFS pointer, not the database: run 'git lfs pull'."
    }
}

# The macOS app bundle, named "DM Tools.app", ad-hoc signed as a whole: without an Apple Developer identity Velopack signs
# nothing, and Apple Silicon runs no program without a signature. The friend opens the package once with "Open Anyway",
# then the app runs.
function New-MacBundle {
    param([string] $ReleaseVersion)
    Clear-Folder $BundleFolder
    Invoke-Tool dotnet (@('vpk', 'bundle', '--skip-updates') + (Get-CommonArguments $ReleaseVersion $PublishFolder $BundleFolder) +
        @('--icon', (New-MacIcon), '--bundleId', $BundleId, '--exclude', $Excluded))
    $made = @(Get-ChildItem $BundleFolder -Directory -Filter '*.app')
    if ($made.Count -ne 1) { throw "Expected one .app bundle in $BundleFolder, found $($made.Count)." }
    $bundle = Join-Path $BundleFolder $MacBundleName
    Move-Item $made[0].FullName $bundle
    Invoke-Tool codesign @('--force', '--deep', '--sign', '-', $bundle)
    return $bundle
}

# The macOS icon (.icns), made from the PNG with the tools every Mac has.
function New-MacIcon {
    $iconSet = Join-Path $SolutionFolder 'artifacts/DMTools.iconset'
    Clear-Folder $iconSet
    New-Item -ItemType Directory $iconSet | Out-Null
    foreach ($size in 16, 32, 128, 256, 512) {
        Invoke-Tool sips @('-z', "$size", "$size", $PngIcon, '--out', (Join-Path $iconSet "icon_${size}x${size}.png"))
        $double = 2 * $size
        Invoke-Tool sips @('-z', "$double", "$double", $PngIcon, '--out', (Join-Path $iconSet "icon_${size}x${size}@2x.png"))
    }
    $icon = Join-Path $SolutionFolder 'artifacts/DMTools.icns'
    Invoke-Tool iconutil @('-c', 'icns', $iconSet, '-o', $icon)
    return $icon
}

function Get-SystemArguments {
    if ($IsWindowsRuntime) { return @('--icon', $WindowsIcon, '--framework', 'webview2', '--noPortable', '--exclude', $Excluded) }
    if ($IsMacRuntime) { return @('--noPortable') }
    return @('--icon', $PngIcon, '--categories', 'Game', '--exclude', $Excluded)
}

# What every vpk command of this script is given: the app, its version, the folders.
function Get-CommonArguments {
    param([string] $ReleaseVersion, [string] $From, [string] $To)
    return @('--packId', $PackId, '--packVersion', $ReleaseVersion, '--packDir', $From, '--runtime', $Runtime,
        '--channel', $Channels[$Runtime], '--mainExe', $MainExecutable, '--packTitle', $AppTitle, '--packAuthors', $AppTitle,
        '--outputDir', $To)
}

# vpk packs for the system it runs on; another system's package is asked for by name ("[linux]").
function Get-VpkDirective {
    $onLinux = (Get-Variable IsLinux -ValueOnly -ErrorAction SilentlyContinue) -eq $true
    $onWindows = -not ((Get-Variable IsLinux -ValueOnly -ErrorAction SilentlyContinue) -or (Get-Variable IsMacOS -ValueOnly -ErrorAction SilentlyContinue))
    if ($IsLinuxRuntime -and -not $onLinux) { return @('[linux]') }
    if ($IsWindowsRuntime -and -not $onWindows) { return @('[win]') }
    return @()
}

function New-Package {
    param([string] $ReleaseVersion)
    # Emptied first: vpk refuses a version that is not newer than a release already in its output folder.
    Clear-Folder $InstallerFolder
    Invoke-Tool dotnet @('tool', 'restore')
    # On macOS the package is made from the signed bundle (a folder ending in .app keeps its name in the package).
    $from = if ($IsMacRuntime) { New-MacBundle $ReleaseVersion } else { $PublishFolder }
    $arguments = @('vpk') + (Get-VpkDirective) + @('pack', '--skip-updates') +
        (Get-CommonArguments $ReleaseVersion $from $InstallerFolder) + (Get-SystemArguments)
    Invoke-Tool dotnet $arguments
}

Push-Location $SolutionFolder
try {
    $releaseVersion = Resolve-ReleaseVersion $Version
    Assert-CanPackHere
    Assert-VpkMatchesVelopack
    Publish-Application $releaseVersion
    Assert-PublishedDatabase
    New-Package $releaseVersion

    foreach ($file in Get-ChildItem $InstallerFolder -File) {
        Write-Host ("DM Tools {0} ({1}): {2} ({3:N0} MB)" -f $releaseVersion, $Runtime, $file.FullName, ($file.Length / 1MB))
    }
}
finally {
    Pop-Location
}
