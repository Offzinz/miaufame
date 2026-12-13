# Gera o icone do MiauFrame (icon.ico multi-size + miaufame-icon.png 512).
# Desenho: gatinho com helmet estilo Warframe (orelhas, olhos rasgados, "M" na testa).
# Uso: powershell -ExecutionPolicy Bypass -File .\gerar-icone.ps1
$ErrorActionPreference = "Stop"
Set-Location (Split-Path -Path $MyInvocation.MyCommand.Path -Parent)
Add-Type -AssemblyName System.Drawing

$S = 1024
$master = New-Object System.Drawing.Bitmap $S, $S
$g = [System.Drawing.Graphics]::FromImage($master)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic

# fundo: quadrado arredondado com gradiente escuro -> teal
$rect = New-Object System.Drawing.Rectangle 6, 6, ($S - 12), ($S - 12)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 190
$path.AddArc($rect.X, $rect.Y, $r * 2, $r * 2, 180, 90)
$path.AddArc($rect.Right - $r * 2, $rect.Y, $r * 2, $r * 2, 270, 90)
$path.AddArc($rect.Right - $r * 2, $rect.Bottom - $r * 2, $r * 2, $r * 2, 0, 90)
$path.AddArc($rect.X, $rect.Bottom - $r * 2, $r * 2, $r * 2, 90, 90)
$path.CloseFigure()
$c1 = [System.Drawing.Color]::FromArgb(255, 11, 24, 38)
$c2 = [System.Drawing.Color]::FromArgb(255, 15, 118, 110)
$brushBg = [System.Drawing.Drawing2D.LinearGradientBrush]::new($rect, $c1, $c2, [System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal)
$g.FillPath($brushBg, $path)

# brilho central suave
$glowBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(55, 45, 212, 191))
$g.FillEllipse($glowBrush, 140, 170, 744, 744)

# anel interno accent
$ringRect = New-Object System.Drawing.Rectangle 40, 40, ($S - 80), ($S - 80)
$ringPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(140, 45, 212, 191)), 9
$ringPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$rr = 160
$ringPath.AddArc($ringRect.X, $ringRect.Y, $rr * 2, $rr * 2, 180, 90)
$ringPath.AddArc($ringRect.Right - $rr * 2, $ringRect.Y, $rr * 2, $rr * 2, 270, 90)
$ringPath.AddArc($ringRect.Right - $rr * 2, $ringRect.Bottom - $rr * 2, $rr * 2, $rr * 2, 0, 90)
$ringPath.AddArc($ringRect.X, $ringRect.Bottom - $rr * 2, $rr * 2, $rr * 2, 90, 90)
$ringPath.CloseFigure()
$g.DrawPath($ringPen, $ringPath)

function Pt([int]$x, [int]$y) { return New-Object System.Drawing.Point $x, $y }
$white = [System.Drawing.Color]::FromArgb(255, 244, 248, 248)
$brushWhite = New-Object System.Drawing.SolidBrush $white

# orelhas
$g.FillPolygon($brushWhite, [System.Drawing.Point[]]@( (Pt 318 420), (Pt 388 158), (Pt 522 352) ))
$g.FillPolygon($brushWhite, [System.Drawing.Point[]]@( (Pt 706 420), (Pt 636 158), (Pt 502 352) ))
$teal = [System.Drawing.Color]::FromArgb(255, 20, 184, 166)
$brushTeal = New-Object System.Drawing.SolidBrush $teal
$g.FillPolygon($brushTeal, [System.Drawing.Point[]]@( (Pt 366 372), (Pt 402 248), (Pt 472 350) ))
$g.FillPolygon($brushTeal, [System.Drawing.Point[]]@( (Pt 658 372), (Pt 622 248), (Pt 552 350) ))

# cabeca
$headBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new((New-Object System.Drawing.Rectangle 252, 320, 520, 480), $white, [System.Drawing.Color]::FromArgb(255, 196, 240, 232), [System.Drawing.Drawing2D.LinearGradientMode]::Vertical)
$g.FillEllipse($headBrush, 252, 320, 520, 480)

# marca "M" estilo lotus na testa
$g.FillPolygon($brushTeal, [System.Drawing.Point[]]@( (Pt 512 492), (Pt 448 408), (Pt 448 502), (Pt 512 450), (Pt 576 502), (Pt 576 408) ))

# olhos rasgados (Warframe)
$dark = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 9, 18, 30))
foreach ($eye in @(@(424, 592, -14), @(600, 592, 14))) {
    $state = $g.Save()
    $g.TranslateTransform($eye[0], $eye[1])
    $g.RotateTransform($eye[2])
    $g.FillEllipse($dark, -58, -19, 116, 38)
    $g.Restore($state)
}

# nariz + boca
$g.FillPolygon($brushTeal, [System.Drawing.Point[]]@( (Pt 486 646), (Pt 538 646), (Pt 512 678) ))
$mouthPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 9, 18, 30)), 11
$mouthPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
$mouthPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
$g.DrawArc($mouthPen, 458, 672, 58, 38, 20, 140)
$g.DrawArc($mouthPen, 508, 672, 58, 38, 20, 140)

$g.Dispose()

# exporta PNG 512 (logo do repo)
$png512 = New-Object System.Drawing.Bitmap 512, 512
$g2 = [System.Drawing.Graphics]::FromImage($png512)
$g2.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g2.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g2.DrawImage($master, (New-Object System.Drawing.Rectangle 0, 0, 512, 512))
$g2.Dispose()
$png512.Save((Join-Path (Get-Location) "miaufame-icon.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$png512.Dispose()

# monta icon.ico multi-size (PNG interno por tamanho)
$sizes = @(256, 128, 64, 48, 32, 24, 16)
$pngs = @()
foreach ($sz in $sizes) {
    $b = New-Object System.Drawing.Bitmap $sz, $sz
    $gx = [System.Drawing.Graphics]::FromImage($b)
    $gx.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $gx.DrawImage($master, (New-Object System.Drawing.Rectangle 0, 0, $sz, $sz))
    $gx.Dispose()
    $ms = New-Object IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $b.Dispose()
    $pngs += $ms.ToArray()
    $ms.Dispose()
}
$master.Dispose()

$out = New-Object IO.MemoryStream
$bw = New-Object IO.BinaryWriter $out
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $bw.Write([byte]$(if ($sz -eq 256) { 0 } else { $sz }))
    $bw.Write([byte]$(if ($sz -eq 256) { 0 } else { $sz }))
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([uint16]1); $bw.Write([uint16]32)
    $bw.Write([uint32]$pngs[$i].Length)
    $bw.Write([uint32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Flush()
[IO.File]::WriteAllBytes((Join-Path (Get-Location) "icon.ico"), $out.ToArray())
$bw.Dispose(); $out.Dispose()
Write-Host "icon.ico e miaufame-icon.png gerados."
