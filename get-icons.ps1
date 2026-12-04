# Необязательно: скачать Remix Icon локально, чтобы значки работали без интернета.
# Запусти один раз ДО сборки (папка ui\remixicon попадёт в publish).
$d = Join-Path $PSScriptRoot "ui\remixicon"
New-Item -ItemType Directory -Force $d | Out-Null
$b = "https://cdn.jsdelivr.net/npm/remixicon@4.3.0/fonts"
"remixicon.css","remixicon.woff2","remixicon.woff","remixicon.ttf" | ForEach-Object {
    Invoke-WebRequest "$b/$_" -OutFile (Join-Path $d $_)
}
Write-Host "Готово: $d"
