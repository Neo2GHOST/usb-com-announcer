# Builds the release package: dist\OznameniHW-<version>-win-x64.zip
# (self-contained single-file exe, no .NET installation needed on the target computer).
param([string]$Version)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$proj = Join-Path $root 'src\OznameniHW\OznameniHW.csproj'
if (-not $Version) {
    $Version = ([xml](Get-Content $proj)).Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1
}
$dist = Join-Path $root 'dist'
$name = "OznameniHW-$Version-win-x64"
$out = Join-Path $dist $name
$zip = Join-Path $dist "$name.zip"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish $proj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o $out -nologo
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }

Copy-Item (Join-Path $root 'docs\NAVOD.md') (Join-Path $out 'NAVOD.txt')
Copy-Item (Join-Path $root 'docs\GUIDE.md') (Join-Path $out 'GUIDE.txt')
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $out 'LICENSE.txt')
Set-Content -Path (Join-Path $out 'Instalovat.cmd') -Encoding ascii -Value @'
@echo off
rem Installs Oznameni HW-USB-COM for the current user (no administrator rights needed).
start "" "%~dp0OznameniHW.exe" --install
'@

Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zip
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash
Write-Host "Package: $zip"
Write-Host ("Size: {0:N1} MB  SHA256: {1}" -f ((Get-Item $zip).Length / 1MB), $hash)
