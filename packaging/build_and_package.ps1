Param(
  [string]$Configuration = "Release",
  [string]$Runtime = "win-x64",
  [switch]$SelfContained = $true,
  [string]$Version = "0.1.0",
  [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"

# Resolve paths
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projDir = Join-Path $root "..\AutoSkip"
Set-Location $projDir

# Override version in package name (not modifying csproj)
$publishDir = Join-Path $projDir "bin\$Configuration\net6.0-windows\$Runtime\publish"

Write-Host "Restoring and publishing ($Runtime, $Configuration, SelfContained=$SelfContained)" -ForegroundColor Cyan

$props = @(
  "/p:PublishSingleFile=true",
  "/p:PublishTrimmed=false"
)
if ($SelfContained) { $props += "/p:SelfContained=true" } else { $props += "/p:SelfContained=false" }

dotnet restore
dotnet publish .\AutoSkip.csproj -r $Runtime -c $Configuration $props

if (!(Test-Path $publishDir)) { throw "Publish directory not found: $publishDir" }

# Staging folder
$stage = Join-Path $projDir "_package"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

# Copy payload
Copy-Item "$publishDir\AutoSkip.exe" $stage -Force
Copy-Item "$projDir\rules.json" $stage -Force
Copy-Item "$projDir\USAGE.zh-CN.md" $stage -Force
Copy-Item "$projDir\README.md" $stage -Force -ErrorAction SilentlyContinue
Copy-Item "$projDir\Start_AutoSkip_*.bat" $stage -Force

# Zip name
$zipName = "AutoSkip_${Runtime}_v$Version.zip"
$zipPath = Join-Path $projDir $zipName
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zipPath)

Write-Host "Package created: $zipPath" -ForegroundColor Green

# Copy to Desktop if available
try {
  if ([Environment]::OSVersion.Platform -eq 'Win32NT') {
    $desktop = [Environment]::GetFolderPath('Desktop')
    if ($OutputDir -and (Test-Path $OutputDir)) { $desktop = $OutputDir }
    Copy-Item $zipPath (Join-Path $desktop $zipName) -Force
    Write-Host "Copied to desktop: $(Join-Path $desktop $zipName)" -ForegroundColor Green
  }
} catch { }

Write-Host "Done." -ForegroundColor Cyan

