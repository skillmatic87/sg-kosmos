$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_NOLOGO='1'
if (Test-Path "$PSScriptRoot\.tools\dotnet\dotnet.exe") {
    $env:DOTNET_ROOT="$PSScriptRoot\.tools\dotnet"
    $env:Path="$env:DOTNET_ROOT;$env:Path"
    $env:DOTNET_CLI_HOME="$PSScriptRoot\.tools\home"
    $env:NUGET_PACKAGES="$PSScriptRoot\.tools\packages"
}
function Invoke-DotnetBuild {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet fehlgeschlagen ($LASTEXITCODE)" }
}
