# アプリのアイコン（黒タイルに白いテンキー記号）を app.ico に書き出す。形は Theme.Mark と同じ 32 格子
Add-Type -AssemblyName System.Drawing
$keys32 = @(@(8,5,4), @(14,5,4), @(20,5,4), @(8,11,4), @(14,11,4), @(20,11,4), @(8,17,4), @(14,17,4), @(20,17,4), @(8,23,10), @(20,23,4))
$keys16 = @(@(4,2,2), @(7,2,2), @(10,2,2), @(4,5,2), @(7,5,2), @(10,5,2), @(4,8,2), @(7,8,2), @(10,8,2), @(4,11,5), @(10,11,2))
function RoundPath($x, $y, $w, $h, $r) {
  $p = New-Object System.Drawing.Drawing2D.GraphicsPath; $d = 2 * $r
  $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
  $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); $p
}
$frames = foreach ($n in 16, 32, 48, 256) {
  $b = New-Object System.Drawing.Bitmap $n, $n; $g = [System.Drawing.Graphics]::FromImage($b)
  $g.SmoothingMode = 'AntiAlias'
  $g.FillPath([System.Drawing.Brushes]::Black, (RoundPath 0 0 ($n - 0.5) ($n - 0.5) ($n * 7 / 32)))
  if ($n -le 32) { # 小さいサイズは画素に合わせて角を立てる
    $g.SmoothingMode = 'None'
    $set = $keys32; $h = 4; if ($n -eq 16) { $set = $keys16; $h = 2 }
    foreach ($k in $set) { $g.FillRectangle([System.Drawing.Brushes]::White, $k[0], $k[1], $k[2], $h) }
  } else {
    $u = $n / 32
    foreach ($k in $keys32) { $g.FillPath([System.Drawing.Brushes]::White, (RoundPath ($k[0] * $u) ($k[1] * $u) ($k[2] * $u) (4 * $u) $u)) }
  }
  $g.Dispose(); $ms = New-Object IO.MemoryStream
  if ($n -ge 256) { $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png) }
  else { # 256 未満は BMP 形式（.NET の Icon が PNG を読めないため）
    $w2 = New-Object IO.BinaryWriter $ms
    $w2.Write([uint32]40); $w2.Write([int32]$n); $w2.Write([int32]($n * 2)); $w2.Write([uint16]1); $w2.Write([uint16]32)
    $w2.Write([uint32]0); $w2.Write([uint32]0); $w2.Write([int32]0); $w2.Write([int32]0); $w2.Write([uint32]0); $w2.Write([uint32]0)
    for ($y = $n - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $n; $x++) { $c = $b.GetPixel($x, $y); $w2.Write([byte]$c.B); $w2.Write([byte]$c.G); $w2.Write([byte]$c.R); $w2.Write([byte]$c.A) } }
    $w2.Write((New-Object byte[] ([math]::Ceiling($n / 32) * 4 * $n)))
  }
  $b.Dispose()
  , @($n, $ms.ToArray())
}
$out = New-Object IO.MemoryStream; $bw = New-Object IO.BinaryWriter $out
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$frames.Count)
$off = 6 + 16 * $frames.Count
foreach ($f in $frames) {
  $sz = if ($f[0] -ge 256) { 0 } else { $f[0] }
  $bw.Write([byte]$sz); $bw.Write([byte]$sz); $bw.Write([byte]0); $bw.Write([byte]0)
  $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$f[1].Length); $bw.Write([uint32]$off); $off += $f[1].Length
}
foreach ($f in $frames) { $bw.Write([byte[]]$f[1]) }
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'app.ico'), $out.ToArray())
