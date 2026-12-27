param([switch]$WiXLizenzAkzeptiert, [switch]$Offline, [string]$Version="1.0.1")
. "$PSScriptRoot\Umgebung.ps1"
if(!$WiXLizenzAkzeptiert){ throw 'WiX 7 Build-Lizenz beachten: https://docs.firegiant.com/wix/osmf/ . Mit -WiXLizenzAkzeptiert bauen.' }
if($Version -notmatch '^\d+\.\d+\.\d+$'){throw 'Version a.b.c erwartet'}
Push-Location $PSScriptRoot
try {
    $flags = @("-c","Release","-m:1","-p:UseSharedCompilation=false")
    if ($Offline) { $flags += '--no-restore' }
    Invoke-DotnetBuild publish WinForms/WinForms.csproj @flags -r win-x64 --self-contained true "-p:PublishSingleFile=true" "-p:IncludeNativeLibrariesForSelfExtract=true" "-p:DebugType=None" "-p:Version=$Version"
    Invoke-DotnetBuild build Installer/Installer.wixproj @flags "-t:Rebuild" "-p:AcceptEula=wix7" "-p:ProductVersion=$Version"
    New-Item -ItemType Directory -Force Release | Out-Null
    $msi = Get-ChildItem Installer/bin -Recurse -Filter "KOSMOS-$Version-x64.msi" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if(!$msi){throw 'MSI fehlt'}
    Copy-Item -LiteralPath $msi.FullName -Destination Release -Force
    Get-FileHash "Release\$($msi.Name)" -Algorithm SHA256
} finally { Pop-Location }
