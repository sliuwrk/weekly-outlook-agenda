param([string]$Output = "$PSScriptRoot\..\src\Agenda.App\app.ico")

Add-Type -AssemblyName System.Drawing

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $path
}

function New-IconPng([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)

    $bgPath = New-RoundedPath 0 0 $s $s ($s * 0.22)
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush ([System.Drawing.Point]::new(0, 0)), ([System.Drawing.Point]::new($s, $s)), ([System.Drawing.Color]::FromArgb(94, 53, 230)), ([System.Drawing.Color]::FromArgb(255, 126, 60))
    $blend = New-Object System.Drawing.Drawing2D.ColorBlend 3
    $blend.Colors = @([System.Drawing.Color]::FromArgb(94, 53, 230), [System.Drawing.Color]::FromArgb(214, 51, 160), [System.Drawing.Color]::FromArgb(255, 126, 60))
    $blend.Positions = @(0, 0.55, 1)
    $bgBrush.InterpolationColors = $blend
    $g.FillPath($bgBrush, $bgPath)

    $sheet = New-RoundedPath ($s * 0.18) ($s * 0.2) ($s * 0.64) ($s * 0.62) ($s * 0.09)
    $g.FillPath([System.Drawing.Brushes]::White, $sheet)
    $g.SetClip($sheet)
    $band = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(70, 40, 180))
    $g.FillRectangle($band, ($s * 0.18), ($s * 0.2), ($s * 0.64), ($s * 0.15))
    $g.ResetClip()

    $colors = @([System.Drawing.Color]::FromArgb(244, 81, 108), [System.Drawing.Color]::FromArgb(255, 145, 0), [System.Drawing.Color]::FromArgb(0, 145, 234))
    for ($i = 0; $i -lt 3; $i++) {
        $brush = New-Object System.Drawing.SolidBrush $colors[$i]
        $bar = New-RoundedPath ($s * 0.26) ($s * (0.41 + 0.13 * $i)) ($s * 0.48) ($s * 0.08) ($s * 0.03)
        $g.FillPath($brush, $bar)
        $brush.Dispose(); $bar.Dispose()
    }
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($size in $sizes) { , (New-IconPng $size) }
$stream = [System.IO.File]::Create($Output)
$writer = New-Object System.IO.BinaryWriter $stream
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $size = $sizes[$i]
    $writer.Write([byte]($size % 256)); $writer.Write([byte]($size % 256))
    $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write($image) }
$writer.Dispose()
Write-Host "Wrote $Output"
