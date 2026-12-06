Add-Type -AssemblyName System.Drawing

$outDir = 'C:\Users\ROMA\Documents\deepseek-harness\default-workspace\NetWatch\assets'
New-Item -Path $outDir -ItemType Directory -Force | Out-Null
$icoPath = Join-Path $outDir 'netwatch.ico'

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [float]$size
    $r = 0.22 * $s

    # dark rounded tile
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0.02*$s, 0.02*$s, 2*$r, 2*$r, 180, 90)
    $path.AddArc($s - 0.02*$s - 2*$r, 0.02*$s, 2*$r, 2*$r, 270, 90)
    $path.AddArc($s - 0.02*$s - 2*$r, $s - 0.02*$s - 2*$r, 2*$r, 2*$r, 0, 90)
    $path.AddArc(0.02*$s, $s - 0.02*$s - 2*$r, 2*$r, 2*$r, 90, 90)
    $path.CloseFigure()
    $bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 30, 33, 38))
    $g.FillPath($bg, $path)
    $penEdge = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 52, 58, 66), [Math]::Max(1.0, 0.012*$s))
    $g.DrawPath($penEdge, $path)

    # Wi-Fi arcs
    $cx = 0.5 * $s
    $cy = 0.70 * $s
    $colors = @(
        [System.Drawing.Color]::FromArgb(255, 34, 211, 238),
        [System.Drawing.Color]::FromArgb(255, 56, 189, 248),
        [System.Drawing.Color]::FromArgb(255, 96, 165, 250)
    )
    $radii = @(0.13, 0.23, 0.33)
    $penW = [Math]::Max(1.4, 0.075 * $s)
    for ($i = 0; $i -lt 3; $i++) {
        $pen = New-Object System.Drawing.Pen($colors[$i], $penW)
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $rr = $radii[$i] * $s
        $rect = New-Object System.Drawing.RectangleF(($cx - $rr), ($cy - $rr), (2*$rr), (2*$rr))
        $g.DrawArc($pen, $rect, 225, 90)
        $pen.Dispose()
    }

    # center dot
    $dotR = 0.055 * $s
    $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 34, 211, 238))
    $g.FillEllipse($dotBrush, ($cx - $dotR), ($cy - $dotR), (2*$dotR), (2*$dotR))

    # green status dot
    $gx = 0.79 * $s; $gy = 0.79 * $s; $gr = 0.105 * $s
    $ringW = [Math]::Max(1.0, 0.03*$s)
    $ring = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 30, 33, 38), $ringW)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 34, 197, 94))), ($gx-$gr), ($gy-$gr), (2*$gr), (2*$gr))
    $g.DrawEllipse($ring, ($gx-$gr), ($gy-$gr), (2*$gr), (2*$gr))

    $g.Dispose()
    $bmp
}

function Get-IconEntryBytes([System.Drawing.Bitmap]$bmp) {
    $w = $bmp.Width; $h = $bmp.Height
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    # BITMAPINFOHEADER
    $bw.Write([int]40); $bw.Write([int]$w); $bw.Write([int]($h*2)); $bw.Write([int16]1); $bw.Write([int16]32)
    $bw.Write([int]0); $bw.Write([int]($w*$h*4)); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0); $bw.Write([int]0)
    for ($y = $h-1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $w; $x++) {
            $c = $bmp.GetPixel($x, $y)
            $bw.Write([byte]$c.B); $bw.Write([byte]$c.G); $bw.Write([byte]$c.R); $bw.Write([byte]$c.A)
        }
    }
    # AND mask (all zero, padded to 32-bit rows)
    $maskRow = [int]([Math]::Ceiling($w/32.0)*4)
    $zeros = New-Object byte[] ($maskRow * $h)
    $bw.Write($zeros)
    $bw.Flush()
    $bytes = $ms.ToArray()
    $bw.Dispose(); $ms.Dispose()
    ,$bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$entries = @()
foreach ($sz in $sizes) {
    $bmp = New-IconBitmap $sz
    $bytes = Get-IconEntryBytes $bmp
    $bmp.Dispose()
    $entries += [pscustomobject]@{ Size = $sz; Bytes = $bytes }
}

$ico = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ico)
$bw.Write([int16]0); $bw.Write([int16]1); $bw.Write([int16]$entries.Count)
$offset = 6 + 16 * $entries.Count
foreach ($e in $entries) {
    $wb = if ($e.Size -ge 256) { 0 } else { $e.Size }
    $hb = if ($e.Size -ge 256) { 0 } else { $e.Size }
    $bw.Write([byte]$wb); $bw.Write([byte]$hb)
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([int16]1); $bw.Write([int16]32)
    $bw.Write([int]$e.Bytes.Length)
    $bw.Write([int]$offset)
    $offset += $e.Bytes.Length
}
foreach ($e in $entries) { $bw.Write($e.Bytes) }
$bw.Flush()
[System.IO.File]::WriteAllBytes($icoPath, $ico.ToArray())
$bw.Dispose(); $ico.Dispose()

"icon written: $icoPath ($([Math]::Round((Get-Item $icoPath).Length/1KB,1)) KB)"

# preview 256 png
$big = New-IconBitmap 256
$big.Save((Join-Path $outDir 'netwatch-preview.png'), [System.Drawing.Imaging.ImageFormat]::Png)
$big.Dispose()
"preview written"
