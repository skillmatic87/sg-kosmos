# Erst nach erfolgreichem Build ausführen. Für reine Datenupdates die bestehenden App-Links erhalten.
param([Parameter(Mandatory)][string]$KatalogVersion,[string]$ProgrammVersion,[string]$Minimum='1.1.0')
$ErrorActionPreference='Stop'
if($KatalogVersion -notmatch '^\d+\.\d+\.\d+$' -or $Minimum -notmatch '^\d+\.\d+\.\d+$'){throw 'Ungültige Katalogversion'}
$tag=if($ProgrammVersion){"v$ProgrammVersion"}else{"katalog-$KatalogVersion"}
if($tag -notmatch '^(katalog-|v)\d+\.\d+\.\d+$'){throw 'Ungültiger Tag'}
$release=Join-Path $PSScriptRoot 'Release'
New-Item -ItemType Directory -Force $release | Out-Null
$liste=[Collections.Generic.List[string]]::new()
function Get-PaketInfo([string]$datei){
    $path=Join-Path $release $datei
    $sha=(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    $liste.Add("$sha  $datei")
    return [ordered]@{Url="https://github.com/skillmatic87/sg-kosmos/releases/download/$tag/$datei";Bytes=(Get-Item -LiteralPath $path).Length;Sha256=$sha}
}
if($ProgrammVersion){
    $programm=[ordered]@{Version=$ProgrammVersion;Msi=(Get-PaketInfo "KOSMOS-$ProgrammVersion-x64.msi");Portable=(Get-PaketInfo "KOSMOS-$ProgrammVersion-Portable.zip")}
}else{
    $bisher=Get-Content -LiteralPath "$PSScriptRoot/docs/version.json" -Raw -Encoding utf8 | ConvertFrom-Json
    if([version]$bisher.Katalog.Version -ge [version]$KatalogVersion){throw 'Katalogversion muss steigen.'}
    $programm=$bisher.Programm
}
$name="KOSMOS-Rezepte-$KatalogVersion.zip"
Copy-Item -LiteralPath "$PSScriptRoot/WinForms/Katalog.zip" -Destination "$release/$name" -Force
$zip=[IO.Compression.ZipFile]::OpenRead("$release/$name")
try{
    $reader=[IO.StreamReader]::new($zip.GetEntry('Rezepte.json').Open())
    try{$zahl=($reader.ReadToEnd() | ConvertFrom-Json).Count}finally{$reader.Dispose()}
}finally{$zip.Dispose()}
& "$PSScriptRoot/Webkatalog.ps1"
& "$PSScriptRoot/Browserplaner.ps1"
$katalog=[ordered]@{Version=$KatalogVersion;Minimum=$Minimum;Datei=(Get-PaketInfo $name);Anzahl=$zahl}
[ordered]@{Schema=1;Programm=$programm;Katalog=$katalog} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$PSScriptRoot/docs/version.json" -Encoding utf8NoBOM
Set-Content -LiteralPath "$release/SHA256.txt" -Value $liste -Encoding ascii
$liste
