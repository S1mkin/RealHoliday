[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'PRealHoliday_XE3.dproj'

if (-not (Test-Path -LiteralPath $project)) {
    throw "Delphi project not found: $project"
}

$dcc32 = (Get-Command dcc32.exe -ErrorAction SilentlyContinue).Source
if (-not $dcc32 -and $env:BDS) {
    $candidate = Join-Path $env:BDS 'bin\dcc32.exe'
    if (Test-Path -LiteralPath $candidate) {
        $dcc32 = $candidate
    }
}

if (-not $dcc32) {
    throw 'Delphi XE3 compiler not found. Install Delphi XE3 or set BDS to its installation directory.'
}

# The .dproj imports Delphi build targets from $(BDS).
if (-not $env:BDS) {
    $env:BDS = Split-Path (Split-Path $dcc32)
}

$msbuild = (Get-Command MSBuild.exe -ErrorAction SilentlyContinue).Source
if (-not $msbuild) {
    $candidate = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\MSBuild.exe'
    if (Test-Path -LiteralPath $candidate) {
        $msbuild = $candidate
    }
}

if (-not $msbuild) {
    throw 'MSBuild.exe not found. Install the MSBuild tools included with Delphi XE3.'
}

& $msbuild $project /t:Build /p:Config=$Configuration /p:Platform=Win32 /v:minimal
if ($LASTEXITCODE -ne 0) {
    throw "Delphi build failed with exit code $LASTEXITCODE."
}

Write-Host "Built $Configuration Win32 successfully."
