param([switch]$WiXLizenzAkzeptiert, [switch]$Offline, [string]$Version="1.1.0", [string]$KatalogVersion="1.0.0")
. "$PSScriptRoot\Umgebung.ps1"
if(!$WiXLizenzAkzeptiert){ throw 'WiX 7 Build-Lizenz beachten: https://docs.firegiant.com/wix/osmf/ . Mit -WiXLizenzAkzeptiert bauen.' }
if($Version -notmatch '^\d+\.\d+\.\d+$'){throw 'Version a.b.c erwartet'}
Push-Location $PSScriptRoot
try {
    $flags = @("-c","Release","-m:1","-p:UseSharedCompilation=false")
    if ($Offline) { $flags += '--no-restore' }
    Invoke-DotnetBuild build Tests/Tests.csproj @flags
    Invoke-DotnetBuild Tests/bin/Release/net10.0-windows/win-x64/Tests.dll
    Invoke-DotnetBuild publish WinForms/WinForms.csproj @flags -r win-x64 --self-contained true "-p:PublishSingleFile=true" "-p:IncludeNativeLibrariesForSelfExtract=true" "-p:DebugType=None" "-p:Version=$Version"
    Invoke-DotnetBuild build Installer/Installer.wixproj @flags "-t:Rebuild" "-p:AcceptEula=wix7" "-p:ProductVersion=$Version"
    New-Item -ItemType Directory -Force Release | Out-Null
    $msi = Get-ChildItem Installer/bin -Recurse -Filter "KOSMOS-$Version-x64.msi" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if(!$msi){throw 'MSI fehlt'}
    Copy-Item -LiteralPath $msi.FullName -Destination Release -Force
    $exe='WinForms/bin/Release/net10.0-windows/win-x64/publish/KOSMOS.exe'
    $temp=Join-Path $PWD 'WinForms/obj/Portable'
    New-Item -ItemType Directory -Force $temp | Out-Null
    Copy-Item -LiteralPath $exe -Destination $temp -Force
    Set-Content -LiteralPath "$temp/portable.flag" -Value 'KOSMOS' -Encoding ascii
    Compress-Archive -LiteralPath "$temp/KOSMOS.exe","$temp/portable.flag","$PWD/Anleitung.md" -DestinationPath "Release/KOSMOS-$Version-Portable.zip" -Force
    & "$PSScriptRoot/Paketdaten.ps1" -ProgrammVersion $Version -KatalogVersion $KatalogVersion
} finally { Pop-Location }
