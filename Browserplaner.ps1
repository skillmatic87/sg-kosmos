# Die portable HTML-Datei braucht weder Server noch Internet.
$ErrorActionPreference='Stop'
$base="$PSScriptRoot/docs"
$html=Get-Content -LiteralPath "$base/index.html" -Raw
$css=Get-Content -LiteralPath "$base/planer.css" -Raw
$img=[Convert]::ToBase64String([IO.File]::ReadAllBytes("$base/symbole.png"))
$css=$css.Replace('url(symbole.png)',"url(data:image/png;base64,$img)")
$html=$html.Replace('<link rel="stylesheet" href="planer.css">',"<style>$css</style>")
$js=foreach($name in 'katalog.js','plan.js','planer.js'){
    $html=$html.Replace(('<script defer src="{0}"></script>' -f $name),'')
    $code=Get-Content -LiteralPath "$base/$name" -Raw
    "<script>$code</script>"
}
$html=$html.Replace('</body>',($js -join [Environment]::NewLine)+'</body>')
New-Item -ItemType Directory -Force "$PSScriptRoot/Release" | Out-Null
Set-Content -LiteralPath "$PSScriptRoot/Release/KOSMOS-Planer.html" -Value $html -Encoding utf8NoBOM
