# Aktualisiert nur den mitgelieferten Bestand aus dem überprüften Sammler-Export.
param([string]$Quelle = (Split-Path $PSScriptRoot))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$rows = Get-Content -LiteralPath "$Quelle\Rezepte.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$files = @('Rezepte.json','Suchbilder/index.json') + @(Get-ChildItem "$Quelle\Suchbilder" -Filter 'symbole-*.png' | ForEach-Object {"Suchbilder/$($_.Name)"}) + @($rows.bild)
$zipPath = "$PSScriptRoot\WinForms\Katalog.zip"
$zip = [IO.Compression.ZipFile]::Open("$zipPath.tmp",[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($path in $files) {
        if ($path -match '(^/|:|\\|\.\.)') {throw "Pfad unzulässig: $path"}
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$Quelle\$path",$path) | Out-Null
    }
} finally { $zip.Dispose() }
Move-Item -LiteralPath "$zipPath.tmp" -Destination $zipPath -Force
$index = Get-Content -LiteralPath "$Quelle\Suchbilder\index.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$i = [Array]::IndexOf($index.items,'Frachtraumerweiterung II')
$ico = [IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\WinForms\Rezeptbuch.ico"))
try {
    $sizes = @(20,32,48,80,120)
    $ico.Write([byte[]](0,0,1,0,5,0))
    $offset = 6+16*$sizes.Count
    $images = foreach($size in $sizes) {
        $bmp = [Drawing.Bitmap]::new("$Quelle\Suchbilder\symbole-$size.png")
        $rect = [Drawing.Rectangle]::new(($i%12)*$size,[math]::Floor($i/12)*$size,$size,$size)
        $tile = $bmp.Clone($rect,$bmp.PixelFormat)
        $ms = [IO.MemoryStream]::new()
        $tile.Save($ms,[Drawing.Imaging.ImageFormat]::Png)
        $ico.Write([byte[]]($size,$size,0,0,1,0,32,0))
        $ico.Write([int]$ms.Length)
        $ico.Write([int]$offset)
        $offset += $ms.Length
        ,$ms.ToArray()
        $ms.Dispose()
        $tile.Dispose()
        $bmp.Dispose()
    }
    foreach ($img in $images) { $ico.Write([byte[]]$img) }
} finally { $ico.Dispose() }
