$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$assetsDir = Join-Path $PSScriptRoot "assets"
New-Item -ItemType Directory -Force $assetsDir | Out-Null

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

$S = 512
$bmp = New-Object System.Drawing.Bitmap($S, $S, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$g.Clear([System.Drawing.Color]::Transparent)

# 1. Apple Squircle backdrop (midnight blue -> deep indigo)
$pad = 24
$w = $S - 2 * $pad
$bgPath = New-RoundedRectPath $pad $pad $w $w 108
$grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.PointF(0, $pad)),
    (New-Object System.Drawing.PointF($S, ($S - $pad))),
    [System.Drawing.Color]::FromArgb(255, 22, 32, 68),
    [System.Drawing.Color]::FromArgb(255, 58, 38, 122)
)
$g.FillPath($grad, $bgPath)
$rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(110, 140, 195, 255), 5)
$g.DrawPath($rimPen, $bgPath)

# 2. Neon cyan radio waves above ears
$wPen1 = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(145, 56, 189, 248), 11)
$wPen1.StartCap = [System.Drawing.Drawing2D.LineCap]::Round; $wPen1.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$wPen2 = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 56, 189, 248), 13)
$wPen2.StartCap = [System.Drawing.Drawing2D.LineCap]::Round; $wPen2.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawArc($wPen1, 66, 60, 380, 380, 220, 100)
$g.DrawArc($wPen2, 106, 100, 300, 300, 225, 90)

# 3. Sleek Kuroneko (Black Cat) silhouette
$catBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 16, 17, 25))
$earInBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, 54, 68, 120))
$catRim = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(155, 96, 165, 250), 5)

$lEar = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(132, 255)),
    (New-Object System.Drawing.PointF(122, 126)),
    (New-Object System.Drawing.PointF(226, 200))
)
$rEar = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(380, 255)),
    (New-Object System.Drawing.PointF(390, 126)),
    (New-Object System.Drawing.PointF(286, 200))
)
$g.FillPolygon($catBr, $lEar); $g.FillPolygon($catBr, $rEar)
$g.DrawPolygon($catRim, $lEar); $g.DrawPolygon($catRim, $rEar)

$lEarIn = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(144, 232)),
    (New-Object System.Drawing.PointF(139, 158)),
    (New-Object System.Drawing.PointF(202, 206))
)
$rEarIn = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(368, 232)),
    (New-Object System.Drawing.PointF(373, 158)),
    (New-Object System.Drawing.PointF(310, 206))
)
$g.FillPolygon($earInBr, $lEarIn); $g.FillPolygon($earInBr, $rEarIn)

# Head
$g.FillEllipse($catBr, 116, 186, 280, 238)
$g.DrawEllipse($catRim, 116, 186, 280, 238)

# Golden glowing eyes
$eyeBr1 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 196, 36))
$eyeBr2 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 232, 108))
$pupBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 15, 17, 26))
$whtBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
foreach ($cx in @(198, 314)) {
    $g.FillEllipse($eyeBr1, ($cx - 36), 266, 72, 48)
    $g.FillEllipse($eyeBr2, ($cx - 28), 272, 56, 36)
    $g.FillEllipse($pupBr, ($cx - 9), 271, 18, 38)
    $g.FillEllipse($whtBr, ($cx - 17), 276, 12, 12)
}

# Nose & smile
$noseBr = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 138, 160))
$nose = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(243, 332)),
    (New-Object System.Drawing.PointF(269, 332)),
    (New-Object System.Drawing.PointF(256, 348))
)
$g.FillPolygon($noseBr, $nose)
$mPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(215, 220, 232, 250), 6)
$mPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round; $mPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawArc($mPen, 228, 340, 28, 22, 10, 155)
$g.DrawArc($mPen, 256, 340, 28, 22, 15, 155)

# Cyan whiskers
$whPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(210, 125, 211, 252), 5.5)
$whPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round; $whPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawLine($whPen, 182, 322, 118, 308); $g.DrawLine($whPen, 180, 342, 116, 346)
$g.DrawLine($whPen, 330, 322, 394, 308); $g.DrawLine($whPen, 332, 342, 396, 346)
$g.Dispose()

# Pack multi-size PNG-in-ICO (16, 24, 32, 48, 64, 128, 256)
$sizes = @(16, 24, 32, 48, 64, 128, 256)
$frames = @()
foreach ($sz in $sizes) {
    $rb = New-Object System.Drawing.Bitmap($sz, $sz, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $rg = [System.Drawing.Graphics]::FromImage($rb)
    $rg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $rg.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $rg.DrawImage($bmp, 0, 0, $sz, $sz)
    $rg.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $rb.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $frames += ,@($sz, $ms.ToArray())
    $ms.Dispose(); $rb.Dispose()
}
$bmp.Dispose()

$icoPath = Join-Path $assetsDir "heimao.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$frames.Count)
$offset = 6 + 16 * $frames.Count
foreach ($fr in $frames) {
    $sz = $fr[0]; $bytes = $fr[1]
    $b = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($b); $bw.Write($b); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$bytes.Length); $bw.Write([uint32]$offset)
    $offset += $bytes.Length
}
foreach ($fr in $frames) { $bw.Write($fr[1]) }
$bw.Dispose(); $fs.Dispose()
Write-Host ("Generated ICO: " + $icoPath + " (" + (Get-Item $icoPath).Length + " bytes, " + $frames.Count + " sizes)")
