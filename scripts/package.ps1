param(
    [string] $Configuration = "Release",
    [string] $PlayniteInstallDir = "$env:LOCALAPPDATA\Playnite",
    [string] $MSBuildPath = ""
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root "SteamUpdateChecker.sln"
$projectOutput = Join-Path $root "src\SteamUpdateChecker\bin\$Configuration"
$dist = Join-Path $root "dist"
$packageDir = Join-Path $dist "SteamUpdateChecker"
$packagePath = Join-Path $dist "SteamUpdateChecker.pext"
$zipPath = Join-Path $dist "SteamUpdateChecker.zip"

function Find-MSBuild {
    param([string] $ExplicitPath)

    if ($ExplicitPath -and (Test-Path $ExplicitPath)) {
        return $ExplicitPath
    }

    $vswhere = "C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) {
            return $found
        }
    }

    $candidates = @(
        "C:\Program Files\Microsoft Visual Studio\2026\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2026\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
        "C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
    )

    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) {
            return $candidate
        }
    }

    $command = Get-Command MSBuild.exe -ErrorAction SilentlyContinue
    if ($command) {
        return $command.Source
    }

    throw "MSBuild was not found. Install Visual Studio Build Tools with .NET Framework 4.6.2 targeting pack, or pass -MSBuildPath."
}

$msbuild = Find-MSBuild $MSBuildPath

& $msbuild $solution /p:Configuration=$Configuration /p:PlayniteInstallDir="$PlayniteInstallDir" /p:UseSharedCompilation=false /m
if ($LASTEXITCODE -ne 0) {
    throw "MSBuild failed with exit code $LASTEXITCODE"
}

$distFullPath = [System.IO.Path]::GetFullPath($dist)
$packageDirFullPath = [System.IO.Path]::GetFullPath($packageDir)
if (!$packageDirFullPath.StartsWith($distFullPath, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to remove package directory outside dist: $packageDirFullPath"
}

if (Test-Path $packageDir) {
    Remove-Item $packageDir -Recurse -Force
}

New-Item -ItemType Directory -Force $packageDir | Out-Null
Copy-Item (Join-Path $projectOutput "SteamUpdateChecker.dll") $packageDir
Copy-Item (Join-Path $projectOutput "extension.yaml") $packageDir

if (Test-Path $packagePath) {
    Remove-Item $packagePath -Force
}

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

Compress-Archive -Path (Join-Path $packageDir "*") -DestinationPath $zipPath
Move-Item -LiteralPath $zipPath -Destination $packagePath
Write-Host "Package created: $packagePath"
