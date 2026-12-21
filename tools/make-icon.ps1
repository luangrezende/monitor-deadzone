# Draws src/MonitorDeadzone/Assets/app.ico: a monitor with black side bars over the screen.
# Run: powershell -NoProfile -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\src\MonitorDeadzone\Assets\app.ico'
$sizes = 16, 24, 32, 48, 64, 256
$pngs = foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $u = $s / 16.0
    $bezel = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 32, 32, 32))
    $screen = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 45, 108, 181))
    $bar = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::Black)
    $dead = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 229, 72, 77))
    $g.FillRectangle($bezel, 0, 1.5 * $u, 16 * $u, 10.5 * $u)
    $g.FillRectangle($screen, 1 * $u, 2.5 * $u, 14 * $u, 8.5 * $u)
    $g.FillRectangle($bar, 1 * $u, 2.5 * $u, 2.5 * $u, 8.5 * $u)
    $g.FillRectangle($bar, 12.5 * $u, 2.5 * $u, 2.5 * $u, 8.5 * $u)
    $g.FillRectangle($dead, 1.8 * $u, 2.5 * $u, [Math]::Max(1, 0.7 * $u), 8.5 * $u)
    $g.FillRectangle($dead, 13.5 * $u, 2.5 * $u, [Math]::Max(1, 0.7 * $u), 8.5 * $u)
    $g.FillRectangle($bezel, 6 * $u, 12 * $u, 4 * $u, 1.5 * $u)
    $g.FillRectangle($bezel, 4 * $u, 13.5 * $u, 8 * $u, 1.2 * $u)
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}
$fs = [System.IO.File]::Create($out)
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $len = $pngs[$i].Length
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256)); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$len); $w.Write([uint32]$offset)
    $offset += $len
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
Write-Output "wrote $out"
