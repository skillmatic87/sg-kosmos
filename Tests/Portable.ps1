$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$meta=(Get-Content -LiteralPath "$root/docs/version.json" -Raw | ConvertFrom-Json).Programm
$zip=Join-Path $root "Release/KOSMOS-$($meta.Version)-Portable.zip"
if((Get-FileHash -LiteralPath $zip).Hash -ne $meta.Portable.Sha256){throw 'ZIP-Prüfsumme falsch'}
$test=Join-Path $PSScriptRoot ('bin\Portable-'+[guid]::NewGuid())
$profil=Join-Path $env:LOCALAPPDATA 'SpaceGame-Rezeptbuch\Einstellungen.json'
function Get-ProfilHash {
    if(Test-Path -LiteralPath $profil){return (Get-FileHash -LiteralPath $profil).Hash}
    return 'fehlt'
}
$vorher=Get-ProfilHash
Expand-Archive -LiteralPath $zip -DestinationPath $test
$expected=(Get-FileHash "$root/WinForms/bin/Release/net10.0-windows/win-x64/publish/KOSMOS.exe").Hash
if((Get-FileHash "$test/KOSMOS.exe").Hash -ne $expected -or !(Test-Path "$test/portable.flag")){throw 'Falsche portable Version'}
if((Get-FileHash "$test/Anleitung.md").Hash -ne (Get-FileHash "$root/Anleitung.md").Hash){throw 'Anleitung abweichend'}
New-Item -ItemType Directory -Path "$test/Daten" | Out-Null
Set-Content -LiteralPath "$test/Daten/Einstellungen.json" -Value '{"Automatisch":false,"Favoriten":["Portable-Test"]}'
function Test-Start([string]$ordner){
    $process=Start-Process -FilePath "$ordner/KOSMOS.exe" -WindowStyle Normal -PassThru
    try {
        for($i=0;$i -lt 80;$i++){
            Start-Sleep -Milliseconds 250
            $process.Refresh()
            if($process.HasExited){throw "Start fehlgeschlagen: $($process.ExitCode)"}
            if($process.MainWindowTitle -like "KOSMOS*Rezeptbuch*$($meta.Version)*Portable*" -and $process.Responding){break}
        }
        if($i -eq 80){throw "Fenster fehlt: $($process.MainWindowTitle)"}
        Write-Output "Gestartet: $($process.MainWindowTitle)"
    } finally {
        if(!$process.HasExited -and (!$process.CloseMainWindow() -or !$process.WaitForExit(15000))){throw 'Fenster nicht geschlossen'}
    }
    $e=Get-Content -LiteralPath "$ordner/Daten/Einstellungen.json" -Raw | ConvertFrom-Json
    if($e.Automatisch -or $e.Favoriten -notcontains 'Portable-Test' -or $e.Breite -le 0){throw 'Lokales Profil nicht erhalten'}
    if((Get-ProfilHash) -ne $vorher){throw 'Installiertes Profil verändert'}
}
Test-Start $test
$ziel=$test+'-Umzug'
if((Resolve-Path -LiteralPath $test).Path -ne $test -or (Test-Path -LiteralPath $ziel)){throw 'Ungültiges Testverzeichnis'}
Move-Item -LiteralPath $test -Destination $ziel
Test-Start $ziel
Write-Output 'ZIP, Anleitung, portables Profil und Umzug OK'
