# Nur für einen Test ohne vorhandene Installation.
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$log=Join-Path $PSScriptRoot 'bin\KOSMOS-Installer'
$old=Join-Path $root 'Release\SpaceGame-Rezeptbuch-1.0.0-x64.msi'
$new=Join-Path $root 'Release\KOSMOS-1.0.1-x64.msi'
$app=Join-Path $env:LOCALAPPDATA 'Programs\KOSMOS\KOSMOS.exe'
$start=Join-Path ([Environment]::GetFolderPath('Programs')) 'KOSMOS.lnk'
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'KOSMOS.lnk'
$settings=Join-Path $env:LOCALAPPDATA 'SpaceGame-Rezeptbuch\Einstellungen.json'
$published=Join-Path $root 'WinForms\bin\Release\net10.0-windows\win-x64\publish\KOSMOS.exe'
$expected=(Get-FileHash $published).Hash
$backup=Join-Path $log 'Reparaturtest.exe'
New-Item -ItemType Directory -Force $log | Out-Null
$oldApp=Join-Path $env:LOCALAPPDATA 'Programs\SpaceGame-Rezeptbuch\SpaceGame.Rezeptbuch.exe'
$oldStart=Join-Path ([Environment]::GetFolderPath('Programs')) 'SpaceGame Rezeptbuch.lnk'
$oldDesktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'SpaceGame Rezeptbuch.lnk'
foreach($file in @((Split-Path $app),(Split-Path $oldApp),$oldStart,$oldDesktop,'HKCU:\Software\KOSMOS\Installer',$start,$desktop,$settings,$backup,'HKCU:\Software\SpaceGame-Rezeptbuch')){
    if(Test-Path -LiteralPath $file){throw "Vorhandene Installation oder Daten, Abbruch: $file"}
}
foreach($file in @($old,$new)){if(!(Test-Path -LiteralPath $file)){throw "Fehlendes Testpaket: $file"}}
function Invoke-RezeptMsi([string]$name,[string]$option,[string]$path,[string]$extra='') {
    $out=Join-Path $log "$name.log"
    $arguments='{0} "{1}" /qn /norestart /L*v "{2}" {3}' -f $option,$path,$out,$extra
    $process=Start-Process -FilePath "$env:WINDIR\System32\msiexec.exe" -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
    if($process.ExitCode -ne 0){throw "$name fehlgeschlagen: $($process.ExitCode), $out"}
    Write-Output "$name OK"
}
function Test-RezeptInstall([bool]$hasDesktop,[bool]$current) {
    if(!(Test-Path -LiteralPath $app)){throw "Programm fehlt: $app"}
    if($current -and ((Get-FileHash $app).Hash -ne $expected)){throw 'Dateistand abweichend'}
    if((Test-Path -LiteralPath $desktop) -ne $hasDesktop){throw 'Desktopauswahl falsch'}
    $shell=New-Object -ComObject WScript.Shell
    foreach($link in @($start,$desktop)){
        if($link -eq $desktop -and !$hasDesktop){continue}
        if(!(Test-Path -LiteralPath $link) -or $shell.CreateShortcut($link).TargetPath -ne $app){throw "Fehlerhafter Link: $link"}
    }
    Write-Output "Installation und Verknüpfungen OK, Desktop=$hasDesktop"
}
function Test-RezeptRemoved {
    foreach($f in @($app,$desktop,$start)){if(Test-Path -LiteralPath $f){throw "Deinstallation unvollständig: $f"}}
}
Invoke-RezeptMsi 'vorversion' '/i' $old 'ADDLOCAL=Rezeptbuch,DesktopSymbol'
foreach($f in @($oldApp,$oldStart,$oldDesktop)){if(!(Test-Path -LiteralPath $f)){throw "Vorversion unvollständig: $f"}}
Invoke-RezeptMsi 'upgrade' '/i' $new
foreach($f in @($oldApp,$oldStart,$oldDesktop)){if(Test-Path -LiteralPath $f){throw "Alte Datei verblieben: $f"}}
Test-RezeptInstall $true $true
if((Resolve-Path -LiteralPath $app).Path -ne $app){throw 'Unerwarteter Installationspfad'}
Move-Item -LiteralPath $app -Destination $backup
Invoke-RezeptMsi 'reparatur' '/fa' $new
Test-RezeptInstall $true $true
Invoke-RezeptMsi 'entfernen' '/x' $new
Test-RezeptRemoved
Invoke-RezeptMsi 'standard' '/i' $new
Test-RezeptInstall $false $true
$process=Start-Process -FilePath $app -WindowStyle Normal -PassThru
for($i=0;$i -lt 60;$i++){
    Start-Sleep -Milliseconds 250
    $process.Refresh()
    if($process.HasExited){throw "Start fehlgeschlagen: $($process.ExitCode)"}
    if($process.MainWindowTitle -like 'KOSMOS*Rezeptbuch*' -and $process.Responding){break}
}
if($process.MainWindowTitle -notlike 'KOSMOS*Rezeptbuch*'){throw "Fenster fehlt: $($process.MainWindowTitle)"}
Write-Output "Gestartet: $($process.MainWindowTitle)"
if(!$process.CloseMainWindow() -or !$process.WaitForExit(15000)){throw 'Fenster nicht geschlossen'}
$before=(Get-FileHash $settings).Hash
Invoke-RezeptMsi 'deinstallation' '/x' $new
Test-RezeptRemoved
if((Get-FileHash $settings).Hash -ne $before){throw 'Einstellungen verändert'}
Write-Output 'Deinstallation und Erhalt der Einstellungen OK'
