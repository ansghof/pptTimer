Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$S) {
    $bmp = New-Object System.Drawing.Bitmap $S, $S, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)

    function RR([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
        $p = New-Object System.Drawing.Drawing2D.GraphicsPath
        $d = $r * 2
        $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
        $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
        $p.CloseFigure(); return $p
    }

    # Hintergrund: abgerundetes Quadrat mit Farbverlauf
    $bg = RR 0 0 $S $S ($S * 0.23)
    $lg = New-Object System.Drawing.Drawing2D.LinearGradientBrush ((New-Object System.Drawing.PointF 0, 0), (New-Object System.Drawing.PointF $S, $S), [System.Drawing.Color]::FromArgb(255, 96, 150, 255), [System.Drawing.Color]::FromArgb(255, 70, 60, 220))
    $g.FillPath($lg, $bg)

    $cx = $S * 0.5; $cy = $S * 0.57; $R = $S * 0.325

    # Knopf oben + Stiel
    $white = [System.Drawing.Brushes]::White
    $g.FillPath($white, (RR ($cx - $S * 0.085) ($S * 0.095) ($S * 0.17) ($S * 0.075) ($S * 0.03)))
    $g.FillRectangle($white, $cx - $S * 0.03, $S * 0.16, $S * 0.06, $S * 0.07)

    # Zifferblatt: leicht transparente Flaeche + weisser Ring
    $face = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(46, 255, 255, 255))
    $g.FillEllipse($face, $cx - $R, $cy - $R, 2 * $R, 2 * $R)

    # Restzeit-Segment (Tortenstueck) in Bernstein
    $ri = $R * 0.74
    $amber = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 200, 61))
    $g.FillPie($amber, $cx - $ri, $cy - $ri, 2 * $ri, 2 * $ri, -90, 125)

    $ringW = [Math]::Max(1.6, $S * 0.065)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), $ringW
    $g.DrawEllipse($pen, $cx - $R, $cy - $R, 2 * $R, 2 * $R)

    # Zeiger
    $hp = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([Math]::Max(1.6, $S * 0.06))
    $hp.StartCap = 'Round'; $hp.EndCap = 'Round'
    $ang = (-90 + 35) * [Math]::PI / 180
    $g.DrawLine($hp, $cx, $cy, $cx + [Math]::Cos($ang) * $R * 0.72, $cy + [Math]::Sin($ang) * $R * 0.72)
    $g.FillEllipse($white, $cx - $S * 0.04, $cy - $S * 0.04, $S * 0.08, $S * 0.08)

    $g.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = @()
foreach ($s in $sizes) {
    $b = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    if ($s -eq 256) { $b.Save((Join-Path $PSScriptRoot 'icon-preview.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $b.Dispose()
}

$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $dim = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'PptTimer.ico'), $out.ToArray())
'ok'
