# README 用の画面写真を docs/ に書き出す（ビルド済みの numpad.exe を読み込んで描く）
#   powershell -ExecutionPolicy Bypass -File docs\shots.ps1
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$root = Split-Path $PSScriptRoot
$a = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$root\numpad.exe"))
$any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'
function Get-F($o, $n) { $o.GetType().GetField($n, $any).GetValue($o) }
function Set-F($o, $n, $v) { $o.GetType().GetField($n, $any).SetValue($o, $v) }
function Call($o, $n) { $o.GetType().GetMethod($n, $any).Invoke($o, @()) }
function Wait-UI($ms) { $sw = [Diagnostics.Stopwatch]::StartNew(); while ($sw.ElapsedMilliseconds -lt $ms) { [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 10 } }

# 角丸・影付きで背景に置く
function Save-Framed([Drawing.Bitmap]$src, $path, $blur) {
  $pad = 48; $r = 10
  $out = New-Object Drawing.Bitmap ($src.Width + 2 * $pad), ($src.Height + 2 * $pad)
  $g = [Drawing.Graphics]::FromImage($out); $g.SmoothingMode = 'AntiAlias'; $g.Clear([Drawing.Color]::FromArgb(244, 244, 244))
  function Round($x, $y, $w, $h, $r) { $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90); $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); $p }
  for ($i = 14; $i -ge 1; $i--) { $b = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb([int](5 - $i / 4), 0, 0, 0)); $g.FillPath($b, (Round ($pad - $i) ($pad - $i + 6) ($src.Width + 2 * $i) ($src.Height + 2 * $i) ($r + $i))) }
  $clip = Round $pad $pad $src.Width $src.Height $r; $g.SetClip($clip); $g.DrawImage($src, $pad, $pad, $src.Width, $src.Height); $g.ResetClip()
  $out.Save($path); $g.Dispose(); $out.Dispose()
}
function Snap($form) { $b = New-Object Drawing.Bitmap $form.Width, $form.Height; $form.DrawToBitmap($b, (New-Object Drawing.Rectangle 0, 0, $form.Width, $form.Height)); $b }

$dev = $a.GetType('Native').GetMethod('Pad', $any).Invoke($null, @())
$f = [Activator]::CreateInstance($a.GetType('SettingsForm'), $any, $null, @("$root\config.example.ini", [Action]{}), $null)
$f.SetDevice($dev); $f.Show(); Wait-UI 600
$pad = Get-F $f 'pad'; $mode = Get-F $f 'mode'; $apps = Get-F $f 'apps'; $names = Get-F $f 'appNames'

# 1. 単押しの割り当て（電卓キー）。実機で押している 5 が光っている状態
$pad.Press('5', $true); Wait-UI 200
$s = Snap $f; Save-Framed $s "$PSScriptRoot\screen-main.png"; $s.Dispose(); $pad.Press('5', $false); Wait-UI 700

# 2. 0 を押しながら（0 + 3 = 範囲スクリーンショット）
$mode.Selected = 1; $pad.Chord = $true; Set-F $f 'key' '3'; Call $f 'ShowKey'; Wait-UI 700
$s = Snap $f; Save-Framed $s "$PSScriptRoot\screen-chord.png"; $s.Dispose()

# 3. アプリごとの割り当て（Premiere Pro の 0 + 4）
$apps.Selected = 1; Set-F $f 'app' $names[1]; Set-F $f 'key' '4'; Call $f 'ShowKey'; Wait-UI 700
$s = Snap $f; Save-Framed $s "$PSScriptRoot\screen-app.png"; $s.Dispose()

# 4. デバイスの詳細（固有の ID はぼかす）
$rows = [Activator]::CreateInstance($a.GetType('Rows'), $any, $null, @(, $dev.Info), $null)
$ctor = $a.GetType('Dialog').GetConstructors($any)[0]
$d = $ctor.Invoke(@('デバイスの詳細', $null, $rows, [string[]]@('コピー', '閉じる'), [Windows.Forms.DialogResult[]]@('Yes', 'Cancel')))
$d.Opacity = 1; $d.Show(); Wait-UI 500
$s = Snap $d
$lw = Get-F $rows 'lw'; $rh = Get-F $rows 'rh'; $hide = 'Bluetooth アドレス', 'コンテナ ID', 'インスタンス ID'
for ($i = 0; $i -lt $dev.Info.Count; $i++) {
  if ($hide -notcontains $dev.Info[$i][0]) { continue }
  $x = $rows.Left + $lw; $y = $rows.Top + $i * $rh + 4; $w = $rows.Width - $lw; $h = $rh - 8
  $small = New-Object Drawing.Bitmap ([int]($w / 10)), ([int]($h / 10)); $sg = [Drawing.Graphics]::FromImage($small); $sg.InterpolationMode = 'HighQualityBilinear'
  $sg.DrawImage($s, (New-Object Drawing.Rectangle 0, 0, $small.Width, $small.Height), (New-Object Drawing.Rectangle $x, $y, $w, $h), 'Pixel')
  $g = [Drawing.Graphics]::FromImage($s); $g.InterpolationMode = 'HighQualityBilinear'; $g.DrawImage($small, (New-Object Drawing.Rectangle $x, $y, $w, $h)); $g.Dispose(); $sg.Dispose(); $small.Dispose()
}
Save-Framed $s "$PSScriptRoot\screen-device.png" $true; $s.Dispose()

# ロゴ
$logo = New-Object Drawing.Bitmap 160, 160; $g = [Drawing.Graphics]::FromImage($logo)
$a.GetType('Theme').GetMethod('Mark', $any).Invoke($null, @($g, [Drawing.RectangleF]::new(0, 0, 160, 160), [Drawing.Color]::Black, [Drawing.Color]::White))
$logo.Save("$PSScriptRoot\logo.png")

# トレイのアイコン（残量 100 / 55 / 15 / 未接続）。暗いタスクバーと明るいタスクバー
$draw = $a.GetType('BatteryIcon').GetMethod('Draw', $any); $n = 48
$tray = New-Object Drawing.Bitmap (4 * 72 + 24), 168; $g = [Drawing.Graphics]::FromImage($tray)
$g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(32, 32, 32))), 0, 0, $tray.Width, 84)
$g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(238, 238, 238))), 0, 84, $tray.Width, 84)
$i = 0; foreach ($c in @(@(100, $true), @(55, $true), @(15, $true), @(55, $false))) {
  foreach ($light in $false, $true) { $bm = $draw.Invoke($null, @($n, [int]$c[0], [bool]$c[1], $light)); $g.DrawImage($bm, 24 + $i * 72, 18 + [int]$light * 84, $n, $n); $bm.Dispose() }
  $i++
}
$tray.Save("$PSScriptRoot\tray.png")
'done'
[Environment]::Exit(0)
