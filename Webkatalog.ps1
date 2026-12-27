# Nur den Rezeptbestand und einen Symbolbogen aus dem geprüften Archiv übernehmen.
$ErrorActionPreference='Stop'
$zip=[IO.Compression.ZipFile]::OpenRead("$PSScriptRoot/WinForms/Katalog.zip")
try {
    function Read-KatalogJson([string]$name) {
        $reader=[IO.StreamReader]::new($zip.GetEntry($name).Open())
        try { $reader.ReadToEnd() | ConvertFrom-Json -AsHashtable } finally { $reader.Dispose() }
    }
    $rows=@(Read-KatalogJson 'Rezepte.json')
    $index=Read-KatalogJson 'Suchbilder/index.json'
    $data=[ordered]@{items=$index.items;kategorien=$index.kategorien;rezepte=$rows}
    $json=$data | ConvertTo-Json -Depth 9 -Compress
    Set-Content -LiteralPath "$PSScriptRoot/docs/katalog.js" -Value ("const katalogDaten = "+$json.Replace('<','\u003c')+";") -Encoding utf8NoBOM
    [IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('Suchbilder/symbole-48.png'),"$PSScriptRoot/docs/symbole.png",$true)
    Write-Output "$($rows.Count) Rezepte und $($index.items.Count) Materialsymbole"
} finally { $zip.Dispose() }
