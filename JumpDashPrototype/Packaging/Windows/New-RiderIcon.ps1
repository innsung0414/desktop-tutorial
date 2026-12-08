param(
    [Parameter(Mandatory = $true)][string] $SpritePath,
    [Parameter(Mandatory = $true)][string] $PngPath,
    [Parameter(Mandatory = $true)][string] $IcoPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedTile([int] $Inset, [int] $Radius) {
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $diameter = $Radius * 2
    $end = 512 - $Inset - $diameter
    $path.AddArc($Inset, $Inset, $diameter, $diameter, 180, 90)
    $path.AddArc($end, $Inset, $diameter, $diameter, 270, 90)
    $path.AddArc($end, $end, $diameter, $diameter, 0, 90)
    $path.AddArc($Inset, $end, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function Set-Quality($Graphics) {
    $Graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $Graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $Graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $Graphics.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
}

$source = [Drawing.Bitmap]::new((Resolve-Path -LiteralPath $SpritePath).Path)
$canvas = [Drawing.Bitmap]::new(512, 512, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [Drawing.Graphics]::FromImage($canvas)
$tile = New-RoundedTile 14 113
$inner = New-RoundedTile 28 99
$background = [Drawing.Drawing2D.LinearGradientBrush]::new(
    [Drawing.Rectangle]::new(0, 0, 512, 512), [Drawing.Color]::FromArgb(9, 23, 48),
    [Drawing.Color]::FromArgb(17, 109, 144), 38.0)
$rim = [Drawing.Pen]::new([Drawing.Color]::FromArgb(255, 8, 21, 41), 8)
$innerRim = [Drawing.Pen]::new([Drawing.Color]::FromArgb(140, 103, 221, 247), 3)
try {
    Set-Quality $graphics
    $graphics.Clear([Drawing.Color]::Transparent)
    $graphics.FillPath($background, $tile)
    $graphics.DrawPath($rim, $tile)
    $graphics.DrawPath($innerRim, $inner)

    # Keep the original rider and board together in the icon.
    $crop = [Drawing.Rectangle]::new(44, 155, 1198, 1020)
    $target = [Drawing.Rectangle]::new(36, 68, 440, 375)
    $graphics.DrawImage($source, $target, $crop, [Drawing.GraphicsUnit]::Pixel)
    $canvas.Save($PngPath, [Drawing.Imaging.ImageFormat]::Png)

    # Legacy ICO DIB frames are accepted by NSIS and Windows Explorer.
    $sizes = @(16, 24, 32, 48, 64, 128, 256)
    $frames = foreach ($size in $sizes) {
        $frame = [Drawing.Bitmap]::new($size, $size, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $scale = [Drawing.Graphics]::FromImage($frame)
        $data = [IO.MemoryStream]::new()
        $writer = [IO.BinaryWriter]::new($data)
        try {
            Set-Quality $scale
            $scale.Clear([Drawing.Color]::Transparent)
            $scale.DrawImage($canvas, [Drawing.Rectangle]::new(0, 0, $size, $size))
            $maskStride = 4 * [int][Math]::Ceiling($size / 32.0)
            $writer.Write([int]40)
            $writer.Write([int]$size)
            $writer.Write([int](2 * $size))
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([int]0)
            $writer.Write([int](($size * 4 + $maskStride) * $size))
            for ($i = 0; $i -lt 4; $i++) { $writer.Write([int]0) }
            for ($y = $size - 1; $y -ge 0; $y--) {
                for ($x = 0; $x -lt $size; $x++) {
                    $pixel = $frame.GetPixel($x, $y)
                    $writer.Write([byte]$pixel.B)
                    $writer.Write([byte]$pixel.G)
                    $writer.Write([byte]$pixel.R)
                    $writer.Write([byte]$pixel.A)
                }
            }
            for ($y = $size - 1; $y -ge 0; $y--) {
                $mask = [byte[]]::new($maskStride)
                for ($x = 0; $x -lt $size; $x++) {
                    if ($frame.GetPixel($x, $y).A -eq 0) {
                        $index = $x -shr 3
                        $mask[$index] = $mask[$index] -bor (0x80 -shr ($x -band 7))
                    }
                }
                $writer.Write($mask)
            }
            [pscustomobject]@{ Size = $size; Bytes = $data.ToArray() }
        } finally {
            $writer.Dispose()
            $scale.Dispose()
            $frame.Dispose()
        }
    }
    $file = [IO.BinaryWriter]::new([IO.File]::Create($IcoPath))
    try {
        $file.Write([uint16]0)
        $file.Write([uint16]1)
        $file.Write([uint16]$frames.Count)
        $offset = 6 + 16 * $frames.Count
        foreach ($frame in $frames) {
            $dimension = [byte]($frame.Size -band 255)
            $file.Write($dimension)
            $file.Write($dimension)
            $file.Write([uint16]0)
            $file.Write([uint16]1)
            $file.Write([uint16]32)
            $file.Write([int]$frame.Bytes.Length)
            $file.Write([int]$offset)
            $offset += $frame.Bytes.Length
        }
        foreach ($frame in $frames) { $file.Write([byte[]]$frame.Bytes) }
    } finally { $file.Dispose() }
} finally {
    $innerRim.Dispose()
    $rim.Dispose()
    $background.Dispose()
    $inner.Dispose()
    $tile.Dispose()
    $graphics.Dispose()
    $canvas.Dispose()
    $source.Dispose()
}
