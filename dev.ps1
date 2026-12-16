<#
.SYNOPSIS
    Build and test the .NET version inside Docker; no .NET SDK is installed on the host.
.EXAMPLE
    ./dev.ps1 test      # dotnet test
    ./dev.ps1 build     # dotnet build
    ./dev.ps1 publish   # self-contained RealHoliday.exe for Windows in publish/win-x64
    ./dev.ps1 shell     # interactive shell in the container
#>
param(
    [ValidateSet('build', 'test', 'publish', 'shell')]
    [string]$Command = 'test'
)

$ErrorActionPreference = 'Stop'
$image = 'mcr.microsoft.com/dotnet/sdk:10.0'
# NuGet cache lives in a Docker volume, not in the user profile.
$dockerArgs = @('run', '--rm', '-v', "${PSScriptRoot}:/src", '-w', '/src',
    '-v', 'realholiday-nuget:/root/.nuget/packages',
    '-e', 'DOTNET_CLI_TELEMETRY_OPTOUT=1', '-e', 'DOTNET_NOLOGO=1')
$publishDir = Join-Path $PSScriptRoot 'publish\win-x64'

switch ($Command) {
    'build'   { $run = @('dotnet', 'build', 'RealHoliday.slnx') }
    # dotnet test builds only test projects; build the whole solution first so App errors are caught.
    'test'    { $run = @('sh', '-c', 'dotnet build RealHoliday.slnx && dotnet test --solution RealHoliday.slnx --no-build') }
    'publish' { $run = @('dotnet', 'publish', 'src/RealHoliday.App/RealHoliday.App.csproj',
                    '-c', 'Release', '-r', 'win-x64', '--self-contained',
                    '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
                    '-p:EnableCompressionInSingleFile=true', '-p:DebugType=none',
                    '-o', 'publish/win-x64') }
    'shell'   { $dockerArgs += '-it'; $run = @('bash') }
}

& docker @dockerArgs $image @run
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if ($Command -eq 'publish') {
    # Native SkiaSharp/HarfBuzz symbols come from NuGet packages and are not needed to run.
    Get-ChildItem -LiteralPath $publishDir -Filter *.pdb | Remove-Item
    Write-Host "Done: $publishDir\RealHoliday.exe. Put option.ini and event files next to it."
}
