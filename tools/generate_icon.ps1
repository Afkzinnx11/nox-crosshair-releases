$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

$ToolsDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir = Split-Path -Parent $ToolsDir
$AssetsDir = Join-Path $RootDir 'assets'
$VerifyDir = Join-Path $RootDir 'verify'

if (-not (Test-Path $AssetsDir)) { New-Item -ItemType Directory -Path $AssetsDir | Out-Null }
if (-not (Test-Path $VerifyDir)) { New-Item -ItemType Directory -Path $VerifyDir | Out-Null }

function New-RoundedRectPath {
    param([float]$x, [float]$y, [float]$w, [float]$h, [float]$r)
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2.0
    if ($d -le 0) {
        $path.AddRectangle([System.Drawing.RectangleF]::new($x, $y, $w, $h))
        return $path
    }
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-NoxIconBitmap {
    param([int]$Size)

    $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)

        $s = [float]$Size
        $pad = [Math]::Max(1.0, $s * 0.045)
        $boxSize = $s - ($pad * 2.0)
        $corner = $boxSize * 0.24

        # Fundo squircle escuro metalico
        $bgPath = New-RoundedRectPath -x $pad -y $pad -w $boxSize -h $boxSize -r $corner
        $bgRect = [System.Drawing.RectangleF]::new($pad, $pad, $boxSize, $boxSize)
        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $bgRect,
            [System.Drawing.Color]::FromArgb(255, 22, 30, 44),
            [System.Drawing.Color]::FromArgb(255, 10, 14, 20),
            [System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal
        )
        $g.FillPath($bgBrush, $bgPath)

        # Glow radial verde neon sutil no centro
        $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $glowInset = $s * 0.14
        $glowPath.AddEllipse($glowInset, $glowInset, $s - ($glowInset * 2.0), $s - ($glowInset * 2.0))
        $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
        $pgb.CenterColor = [System.Drawing.Color]::FromArgb(65, 0, 230, 118)
        $pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 0, 230, 118))
        $g.FillPath($pgb, $glowPath)

        # Borda chanfrada metalica
        $borderWidth = [Math]::Max(1.0, $s * 0.032)
        $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(220, 56, 74, 98), $borderWidth)
        $g.DrawPath($borderPen, $bgPath)

        # Destaque sutil no topo interno (efeito vidro/metal)
        if ($Size -ge 32) {
            [float]$hiThick = [Math]::Max(1.0, $s * 0.015)
            $hiPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(40, 255, 255, 255), $hiThick)
            $g.DrawLine($hiPen, $pad + $corner, $pad + $borderWidth, $s - $pad - $corner, $pad + $borderWidth)
            $hiPen.Dispose()
        }

        $cx = $s * 0.5
        $cy = $s * 0.5

        # Escala proporcional (encorpa levemente em 16px e 32px para leitura nitida)
        $boost = if ($Size -le 16) { 1.45 } elseif ($Size -le 32) { 1.22 } else { 1.0 }
        $ringRadius = $s * 0.285
        $ringThick = [Math]::Max(1.4, $s * 0.058 * $boost)
        $armThick = [Math]::Max(1.5, $s * 0.062 * $boost)
        $innerGap = $s * 0.095
        $armOuter = $s * 0.355
        $dotRadius = [Math]::Max(1.3, $s * 0.052 * $boost)

        # Sombra do reticulo para profundidade
        if ($Size -ge 32) {
            [float]$shThick = $ringThick + ($s * 0.025)
            $shadowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 0, 0, 0), $shThick)
            $shadowPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
            $shadowPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
            $ringRectSh = [System.Drawing.RectangleF]::new($cx - $ringRadius, $cy - $ringRadius + ($s * 0.015), $ringRadius * 2.0, $ringRadius * 2.0)
            foreach ($ang in @(22, 112, 202, 292)) {
                $g.DrawArc($shadowPen, $ringRectSh, $ang, 46)
            }
            $shadowPen.Dispose()
        }

        # Brush gradiente neon para o reticulo
        $neonRect = [System.Drawing.RectangleF]::new($cx - $armOuter, $cy - $armOuter, $armOuter * 2.0, $armOuter * 2.0)
        $neonBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $neonRect,
            [System.Drawing.Color]::FromArgb(255, 85, 255, 165),
            [System.Drawing.Color]::FromArgb(255, 0, 210, 105),
            [System.Drawing.Drawing2D.LinearGradientMode]::Vertical
        )

        # Anel externo segmentado em 4 arcos (deixa cruz central respirar)
        $ringPen = New-Object System.Drawing.Pen($neonBrush, $ringThick)
        $ringPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $ringPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $ringRect = [System.Drawing.RectangleF]::new($cx - $ringRadius, $cy - $ringRadius, $ringRadius * 2.0, $ringRadius * 2.0)
        foreach ($ang in @(22, 112, 202, 292)) {
            $g.DrawArc($ringPen, $ringRect, $ang, 46)
        }

        # 4 hastes cardinais de precisao
        $armPen = New-Object System.Drawing.Pen($neonBrush, $armThick)
        $armPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $armPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($armPen, $cx - $armOuter, $cy, $cx - $innerGap, $cy)
        $g.DrawLine($armPen, $cx + $innerGap, $cy, $cx + $armOuter, $cy)
        $g.DrawLine($armPen, $cx, $cy - $armOuter, $cx, $cy - $innerGap)
        $g.DrawLine($armPen, $cx, $cy + $innerGap, $cx, $cy + $armOuter)

        # Ponto central branco-esverdeado brilhante
        $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 225, 255, 238))
        $g.FillEllipse($dotBrush, $cx - $dotRadius, $cy - $dotRadius, $dotRadius * 2.0, $dotRadius * 2.0)

        $dotBrush.Dispose()
        $armPen.Dispose()
        $ringPen.Dispose()
        $neonBrush.Dispose()
        $borderPen.Dispose()
        $pgb.Dispose()
        $glowPath.Dispose()
        $bgBrush.Dispose()
        $bgPath.Dispose()
    }
    finally {
        $g.Dispose()
    }

    return $bmp
}

$sizes = @(16, 32, 48, 64, 128, 256)
$pngBlobs = @{}

foreach ($sz in $sizes) {
    $bmp = Render-NoxIconBitmap -Size $sz
    try {
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngBlobs[$sz] = $ms.ToArray()
        $ms.Dispose()
    }
    finally {
        $bmp.Dispose()
    }
}

$icoPath = Join-Path $AssetsDir 'nox_icon.ico'
$fs = New-Object System.IO.FileStream($icoPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
$bw = New-Object System.IO.BinaryWriter($fs)
try {
    # Header ICO (6 bytes)
    $bw.Write([uint16]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]$sizes.Count)

    $offset = 6 + (16 * $sizes.Count)
    foreach ($sz in $sizes) {
        $bDim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
        $blob = $pngBlobs[$sz]
        $bw.Write($bDim)
        $bw.Write($bDim)
        $bw.Write([byte]0)
        $bw.Write([byte]0)
        $bw.Write([uint16]1)
        $bw.Write([uint16]32)
        $bw.Write([uint32]$blob.Length)
        $bw.Write([uint32]$offset)
        $offset += $blob.Length
    }

    foreach ($sz in $sizes) {
        $bw.Write($pngBlobs[$sz])
    }
}
finally {
    $bw.Close()
    $fs.Close()
}

# Preview visual em varios tamanhos (fundo escuro + fundo claro)
$prevBmp = New-Object System.Drawing.Bitmap(620, 320, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$pg = [System.Drawing.Graphics]::FromImage($prevBmp)
try {
    $pg.Clear([System.Drawing.Color]::FromArgb(16, 20, 26))
    $lightBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 236, 242))
    $pg.FillRectangle($lightBrush, 310, 0, 310, 320)
    $lightBrush.Dispose()

    $font = New-Object System.Drawing.Font('Segoe UI', 10, [System.Drawing.FontStyle]::Bold)
    $bWhite = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $bDark = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(20, 24, 30))

    $pg.DrawString('NOX Crosshair Pro — Icone (Escuro)', $font, $bWhite, 16, 12)
    $pg.DrawString('NOX Crosshair Pro — Icone (Claro)', $font, $bDark, 326, 12)

    $b256 = Render-NoxIconBitmap -Size 256
    $b64 = Render-NoxIconBitmap -Size 64
    $b32 = Render-NoxIconBitmap -Size 32
    $b16 = Render-NoxIconBitmap -Size 16

    try {
        # Lado escuro
        $pg.DrawImage($b256, 20, 48, 170, 170)
        $pg.DrawImage($b64, 210, 56, 64, 64)
        $pg.DrawImage($b32, 226, 138, 32, 32)
        $pg.DrawImage($b16, 234, 188, 16, 16)

        # Lado claro
        $pg.DrawImage($b256, 330, 48, 170, 170)
        $pg.DrawImage($b64, 520, 56, 64, 64)
        $pg.DrawImage($b32, 536, 138, 32, 32)
        $pg.DrawImage($b16, 544, 188, 16, 16)
    }
    finally {
        $b256.Dispose(); $b64.Dispose(); $b32.Dispose(); $b16.Dispose()
    }

    $bDark.Dispose()
    $bWhite.Dispose()
    $font.Dispose()

    $prevPath = Join-Path $VerifyDir 'icon_preview.png'
    $prevBmp.Save($prevPath, [System.Drawing.Imaging.ImageFormat]::Png)
}
finally {
    $pg.Dispose()
    $prevBmp.Dispose()
}

Write-Host "ICON_GENERATED=$icoPath"
