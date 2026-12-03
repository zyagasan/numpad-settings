# デモ動画を録る: 常駐中のアプリを止め、--demo で台本どおりに動かして窓の範囲だけを録画する
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$ffmpeg = (Get-Command ffmpeg).Source
New-Item -ItemType Directory -Force demo | Out-Null
Remove-Item demo-rect.txt -ErrorAction SilentlyContinue
Get-Process numpad -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$app = Start-Process .\numpad.exe -ArgumentList '--demo' -WorkingDirectory $PSScriptRoot -PassThru
while (-not (Test-Path demo-rect.txt)) { Start-Sleep -Milliseconds 50 }
$x, $y, $w, $h = (Get-Content demo-rect.txt).Split(' ')
& $ffmpeg -y -loglevel error -f gdigrab -framerate 30 -draw_mouse 0 -offset_x $x -offset_y $y -video_size "${w}x${h}" -i desktop `
  -t 27 -c:v libx264 -preset slow -crf 16 -pix_fmt yuv420p -movflags +faststart demo\numpad-demo.mp4
Stop-Process -Id $app.Id -Force
Remove-Item demo-rect.txt
Start-Process .\numpad.exe -ArgumentList '--tray' -WorkingDirectory $PSScriptRoot # いつもの常駐に戻す
Get-Item demo\numpad-demo.mp4 | Select-Object FullName, Length
