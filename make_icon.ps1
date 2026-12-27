$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-HeartBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = $size / 32.0
    $pad = [float](1.2 * $s)
    $diam = [float](29.6 * $s)

    $bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 0x34, 0x15, 0x39))
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 0xE8, 0x79, 0xF9), [float](2.1 * $s))
    $g.FillEllipse($bg, $pad, $pad, $diam, $diam)
    $g.DrawEllipse($pen, $pad, $pad, $diam, $diam)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddBezier([float](16*$s), [float](24.2*$s), [float](6*$s), [float](17*$s), [float](7*$s), [float](9*$s), [float](13*$s), [float](10*$s))
    $path.AddBezier([float](13*$s), [float](10*$s), [float](15*$s), [float](10*$s), [float](16*$s), [float](12*$s), [float](16*$s), [float](13*$s))
    $path.AddBezier([float](16*$s), [float](13*$s), [float](16*$s), [float](12*$s), [float](17*$s), [float](10*$s), [float](19*$s), [float](10*$s))
    $path.AddBezier([float](19*$s), [float](10*$s), [float](25*$s), [float](9*$s), [float](26*$s), [float](17*$s), [float](16*$s), [float](24.2*$s))

    $heart = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 0xF4, 0x72, 0xB6))
    $g.FillPath($heart, $path)

    $heart.Dispose(); $path.Dispose(); $pen.Dispose(); $bg.Dispose(); $g.Dispose()
    return $bmp
}

$sizes = @(16, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($sz in $sizes) {
    $b = New-HeartBitmap $sz
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,@($sz, $ms.ToArray())
    $ms.Dispose(); $b.Dispose()
}

$outPath = "C:\Users\nayel\.gemini\antigravity\scratch\miamor-app\ForHoney.ico"
$fs = [System.IO.File]::Create($outPath)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header
$bw.Write([UInt16]0) # reserved
$bw.Write([UInt16]1) # type: ICO
$bw.Write([UInt16]$pngs.Count)

$offset = 6 + (16 * $pngs.Count)
foreach ($entry in $pngs) {
    $sz = $entry[0]
    $bytes = $entry[1]
    $w = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($w)
    $bw.Write($w)
    $bw.Write([byte]0) # colors
    $bw.Write([byte]0) # reserved
    $bw.Write([UInt16]1) # planes
    $bw.Write([UInt16]32) # bpp
    $bw.Write([UInt32]$bytes.Length)
    $bw.Write([UInt32]$offset)
    $offset += $bytes.Length
}
foreach ($entry in $pngs) {
    $bw.Write($entry[1])
}
$bw.Flush(); $bw.Close(); $fs.Close()
Write-Host "Icono generado en: $outPath ($((Get-Item $outPath).Length) bytes)"
