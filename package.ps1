<#
.SYNOPSIS
    Builds the mod (the game plugin and the server part) and makes a zip that extracts straight into an SPT folder.
.PARAMETER SptPath
    Optional. An SPT folder to copy the mod into as well.
.EXAMPLE
    .\package.ps1
.EXAMPLE
    .\package.ps1 -SptPath "C:\Games\SPT"
#>
param([string]$SptPath)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

# Check the target first, so a wrong path fails before anything is built.
if ($SptPath -and -not (Test-Path -LiteralPath (Join-Path $SptPath 'BepInEx'))) {
    throw "No BepInEx folder in '$SptPath'. Point -SptPath at the folder SPT is installed in."
}

$project = Join-Path $root 'src\SuperBuild.Plugin\SuperBuild.Plugin.csproj'
# The plugin compiles against the game's own DLLs, so the build needs an SPT install (default: E:\SPT).
if ($SptPath) { dotnet build $project -c Release --nologo "-p:SptPath=$SptPath" }
else { dotnet build $project -c Release --nologo }
if ($LASTEXITCODE -ne 0) { throw 'The build failed.' }

# The server part (BOSS ammo) compiles against public NuGet packages, so it needs the .NET 10 SDK but not SPT.
$serverProject = Join-Path $root 'src\SuperBuild.Server\SuperBuild.Server.csproj'
dotnet build $serverProject -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'The server part failed to build.' }

$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
$output = Join-Path $root 'src\SuperBuild.Plugin\bin\Release\netstandard2.1'
$dist = Join-Path $root 'dist'
$stage = Join-Path $dist 'stage'
$plugin = Join-Path $stage 'BepInEx\plugins\SuperBuild'
$serverOutput = Join-Path $root 'src\SuperBuild.Server\bin\Release'
$serverFolder = Join-Path $stage 'SPT_Runtime\user\mods\NinjaDevelopment-SuperBuild'

if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $plugin | Out-Null
foreach ($dll in 'SuperBuild.dll', 'SuperBuild.Core.dll') {
    Copy-Item -LiteralPath (Join-Path $output $dll) -Destination $plugin
}
# The BOSS round icons. The plugin finds each one by caliber name (BossAmmo.SlugFor).
$icons = Join-Path $plugin 'icons'
New-Item -ItemType Directory -Force -Path $icons | Out-Null
Copy-Item -Path (Join-Path $root 'assets\boss\boss-*.png') -Destination $icons

New-Item -ItemType Directory -Force -Path $serverFolder | Out-Null
Copy-Item -LiteralPath (Join-Path $serverOutput 'SuperBuild.Server.dll') -Destination $serverFolder

$zip = Join-Path $dist "SuperBuild-$version.zip"
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
# Written entry by entry: Compress-Archive on Windows PowerShell puts backslashes in zip paths,
# which some extract tools do not treat as folders.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in Get-ChildItem -LiteralPath $stage -File -Recurse) {
        $entry = $file.FullName.Substring($stage.Length + 1).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry) | Out-Null
    }
}
finally { $archive.Dispose() }
Write-Host "Created $zip"

# The download page links to this zip on the GitHub Release, so web\index.html needs the same version.
Write-Host "To publish: create GitHub Release v$version and attach this zip"

if ($SptPath) {
    # The mod was called SuperCraft before 1.0.0. Left in place, the old copy would load alongside this one.
    $old = Join-Path $SptPath 'BepInEx\plugins\SuperCraft'
    if (Test-Path -LiteralPath $old) {
        Remove-Item -LiteralPath $old -Recurse -Force
        Write-Host "Removed the old SuperCraft install at $old"
    }
    $target = Join-Path $SptPath 'BepInEx\plugins\SuperBuild'
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    Copy-Item -Path (Join-Path $plugin '*') -Destination $target -Recurse -Force
    Write-Host "Installed to $target"

    $serverTarget = Join-Path $SptPath 'SPT_Runtime\user\mods\NinjaDevelopment-SuperBuild'
    New-Item -ItemType Directory -Force -Path $serverTarget | Out-Null
    Copy-Item -Path (Join-Path $serverFolder '*') -Destination $serverTarget -Force
    Write-Host "Installed the server part to $serverTarget"
}
