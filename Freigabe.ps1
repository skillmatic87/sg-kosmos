# PowerShell 7. Lokale Vorprüfung ohne Netz. Nur -Freigeben schreibt auf GitHub.
param([Parameter(Mandatory)][ValidatePattern('^(v|katalog-)\d+\.\d+\.\d+$')][string]$Tag,[switch]$Freigeben)
. "$PSScriptRoot/Umgebung.ps1"
Push-Location $PSScriptRoot
try {
    $meta=Get-Content 'docs/version.json' -Raw | ConvertFrom-Json
    $v=$meta.Programm.Version
    $k=$meta.Katalog.Version
    $daten=$Tag -ceq "katalog-$k"
    if(!$daten -and $Tag -cne "v$v"){throw 'Tag passt nicht zum Manifest'}
    $repo='skillmatic87/sg-kosmos'
    $api="https://api.github.com/repos/$repo"
    $base="https://github.com/$repo/releases/download/$Tag/"
    $files=[ordered]@{}
    if(!$daten){
        $files["KOSMOS-$v-x64.msi"]=$meta.Programm.Msi
        $files["KOSMOS-$v-Portable.zip"]=$meta.Programm.Portable
    }
    $files["KOSMOS-Rezepte-$k.zip"]=$meta.Katalog.Datei
    $hashes=[ordered]@{}
    foreach($name in $files.Keys){
        $local=Get-Item -LiteralPath "Release/$name"
        $f=$files[$name]
        $hashes[$name]=(Get-FileHash -LiteralPath $local.FullName).Hash
        if($f.Url -cne "$base$name" -or $f.Bytes -ne $local.Length -or $f.Sha256 -ne $hashes[$name]){throw "Paket passt nicht zum Manifest: $name"}
    }
    $sums=@(Get-Content -LiteralPath 'Release/SHA256.txt')
    if($sums.Count -ne $files.Count){throw 'Prüfsummen unvollständig'}
    foreach($name in $files.Keys){
        if($sums -notcontains "$($hashes[$name])  $name"){throw "Prüfsumme fehlt: $name"}
    }
    $hashes['SHA256.txt']=(Get-FileHash 'Release/SHA256.txt').Hash
    Invoke-DotnetBuild Tests/bin/Release/net10.0-windows/win-x64/Tests.dll --paket
    if(!$Freigeben){Write-Output "Paketprüfung $Tag OK. Keine Veröffentlichung.";return}

    $commit=git rev-parse HEAD
    if(!$commit -or (git branch --show-current) -ne 'main' -or (git status --porcelain)){throw 'Sauberen main-Stand verwenden'}
    if($LASTEXITCODE -ne 0){throw 'Git-Status fehlt'}
    $auth=@("protocol=https","host=github.com","username=skillmatic87","") | git credential fill |
        Where-Object { $_.StartsWith('password=') } | ForEach-Object {ConvertTo-SecureString $_.Substring(9) -AsPlainText -Force}
    if(!$auth){throw 'GitHub-Anmeldung nicht verfügbar'}
    $opts=@{Authentication='Bearer';Token=$auth;Headers=@{Accept='application/vnd.github+json'};UserAgent='KOSMOS-Release'}
    $info=Invoke-RestMethod @opts -Uri $api
    if($info.id -ne 1513586057 -or !$info.permissions.push -or $info.private){throw 'Repository oder Zugriffsrechte abweichend'}
    if((Invoke-RestMethod @opts -Uri "$api/commits/main").sha -ne $commit){throw 'Remote-Commit weicht ab'}
    $r=Invoke-RestMethod @opts -Uri "$api/releases/tags/$Tag" -SkipHttpErrorCheck -StatusCodeVariable status
    if($status -eq 404){
        $r=Invoke-RestMethod @opts -Uri "$api/releases?per_page=100" | ForEach-Object { $_ } | Where-Object tag_name -eq $Tag
    }elseif($status -ne 200){throw "Release-Status nicht lesbar: $status"}
    if(!$r){
        $title=if($daten){"KOSMOS – Rezeptkatalog $k"}else{"KOSMOS $v"}
        $notes="Rezeptkatalog $k mit $($meta.Katalog.Anzahl) Varianten für KOSMOS ab Version $($meta.Katalog.Minimum). Die Anwendung lädt das Rezeptpaket bei gewähltem Online-Katalog selbst."
        if(!$daten){
            $notes=@"
[Website](https://skillmatic87.github.io/sg-kosmos/) · [Anleitung](https://github.com/$repo/blob/$Tag/Anleitung.md) · [Versionsverlauf](https://skillmatic87.github.io/sg-kosmos/#versionen)

**Windows x64** – Wähle eine Ausgabe. Beide enthalten die .NET-Laufzeit und funktionieren offline.

- **[Installer]($($meta.Programm.Msi.Url))** – Für dein Windows-Konto mit Startmenüeintrag. Vor einem Update KOSMOS schließen.
- **[Portable ZIP]($($meta.Programm.Portable.Url))** – Vollständig entpacken und KOSMOS.exe starten. Beim Aktualisieren den Ordner Daten behalten.

Unter Extras lässt sich die tägliche Updateprüfung deaktivieren. Programmupdates startest du selbst. Rückmeldungen sind über Hilfe möglich.

$notes

Die Dateien sind nicht digital signiert. [SHA-256-Prüfsummen]($($base)SHA256.txt)
"@
        }
        $body=@{tag_name=$Tag;target_commitish=$commit;name=$title;draft=$true;prerelease=$false;body=$notes} | ConvertTo-Json
        $r=Invoke-RestMethod @opts -Uri "$api/releases" -Method Post -ContentType 'application/json; charset=utf-8' -Body $body
    }
    if(!$r.draft -or $r.target_commitish -ne $commit){throw 'Vorhandenes Release oder anderer Zielcommit. Keine Änderungen.'}
    $id=$r.id
    foreach($name in $hashes.Keys){
        $local=Get-Item -LiteralPath "Release/$name"
        $asset=$r.assets | Where-Object name -eq $name
        if(!$asset){
            Write-Output "Lade $name hoch"
            $asset=Invoke-RestMethod @opts -Method Post -Uri "https://uploads.github.com/repos/$repo/releases/$id/assets?name=$name" -InFile $local.FullName -ContentType 'application/octet-stream'
        }
        if($asset.state -ne 'uploaded' -or $asset.size -ne $local.Length -or $asset.digest -ne ('sha256:'+$hashes[$name])){throw "Dateiprüfung fehlgeschlagen: $name"}
    }
    $r=Invoke-RestMethod @opts -Uri "$api/releases/$id"
    if(!$r.draft -or $r.assets.Count -ne $hashes.Count){throw 'Abweichender Entwurf'}
    foreach($a in $r.assets){
        if(!$hashes.Contains($a.name) -or $a.digest -ne ('sha256:'+$hashes[$a.name])){throw 'Fremde Datei im Entwurf'}
    }
    $body=@{draft=$false;make_latest=if($daten){'false'}else{'true'}} | ConvertTo-Json
    $published=Invoke-RestMethod @opts -Uri "$api/releases/$id" -Method Patch -ContentType 'application/json' -Body $body
    $published | Select-Object html_url,tag_name,draft,prerelease
}finally{Pop-Location}
