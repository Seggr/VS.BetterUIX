#Requires -Version 7
<#
.SYNOPSIS
    Builds the mod DB screenshots in docs/moddb/screenshots/ from the raw captures in screenshots-src/.

.DESCRIPTION
    Each entry in $Shots names a raw capture (screenshots-src/, git-ignored), the output file name the
    description links to (screenshots/, committed), a crop rectangle in source pixels (x, y, width,
    height; $null keeps the whole capture), the longest side allowed (never upscaled) and the format:
    'jpg' with a quality for 3D scenes, 'png' for flat UI.

    Crops trim to the window plus a few pixels of the world around its rounded corners. Scaling uses
    high-quality bicubic filtering; output is 24-bit (no alpha), so PNGs stay small.

    The file names are linked from description.html at
    https://raw.githubusercontent.com/Seggr/VS.BetterUIX/main/docs/moddb/screenshots/<file>
    - once pushed, keep them (see listing.md).

.PARAMETER Compare
    Also report what the other format would weigh for each shot (writes nothing extra to the repo).

.EXAMPLE
    pwsh -File docs/moddb/make-screenshots.ps1
    pwsh -File docs/moddb/make-screenshots.ps1 -Compare
#>
[CmdletBinding()]
param(
    [switch]$Compare
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$srcDir = Join-Path $PSScriptRoot 'screenshots-src'
$outDir = Join-Path $PSScriptRoot 'screenshots'

# Source            -> Out                          Crop (x, y, w, h)      MaxSide Format Quality
$Shots = @(
    @{ Src = 'Screenshot 2026-12-09 214607.png'; Out = '01-main-menu.jpg';          Crop = $null;                 Max = 1920; Fmt = 'jpg'; Q = 86 }
    @{ Src = 'Screenshot 2026-12-09 214806.png'; Out = '02-worlds.jpg';             Crop = @(2, 16, 1249, 945);   Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 214855.png'; Out = '03-loading.jpg';            Crop = $null;                 Max = 1920; Fmt = 'jpg'; Q = 88 }
    @{ Src = 'Screenshot 2026-12-09 215020.png'; Out = '04-creative-inventory.jpg'; Crop = @(3, 2, 1347, 769);    Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 215055.png'; Out = '05-handbook.jpg';           Crop = @(0, 2, 1019, 885);    Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 215234.png'; Out = '06-commands-handbook.jpg';  Crop = @(7, 3, 1025, 891);    Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 214655.png'; Out = '07-settings.jpg';           Crop = @(26, 28, 1321, 1033); Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 214959.png'; Out = '08-hud.jpg';                Crop = $null;                 Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 214738.png'; Out = '09-theme-setting.png';      Crop = @(24, 12, 1012, 120);  Max = 1920; Fmt = 'png' }
    @{ Src = 'Screenshot 2026-12-09 215401.png'; Out = '10-showcase.jpg';           Crop = @(10, 13, 1249, 891);  Max = 1920; Fmt = 'jpg'; Q = 90 }
    @{ Src = 'Screenshot 2026-12-09 221856.png'; Out = '11-login.jpg';              Crop = @(0, 80, 1967, 1106);  Max = 1920; Fmt = 'jpg'; Q = 88 }
    @{ Src = 'Screenshot 2026-12-11 200555.png'; Out = '12-font-weight.jpg';        Crop = $null;                 Max = 1920; Fmt = 'jpg'; Q = 90 }
)

function Save-Image([System.Drawing.Bitmap]$bmp, [string]$path, [string]$fmt, [int]$quality) {
    if ($fmt -eq 'jpg') {
        $codec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
        $params = New-Object System.Drawing.Imaging.EncoderParameters 1
        $params.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]$quality)
        $bmp.Save($path, $codec, $params)
        $params.Dispose()
    } else {
        $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    }
}

New-Item -ItemType Directory -Force $outDir | Out-Null

foreach ($s in $Shots) {
    $srcPath = Join-Path $srcDir $s.Src
    if (-not (Test-Path -LiteralPath $srcPath)) { Write-Warning "Missing source: $srcPath"; continue }

    $src = [System.Drawing.Image]::FromFile($srcPath)
    try {
        $crop = if ($s.Crop) { [System.Drawing.Rectangle]::new($s.Crop[0], $s.Crop[1], $s.Crop[2], $s.Crop[3]) }
                else { [System.Drawing.Rectangle]::new(0, 0, $src.Width, $src.Height) }
        $scale = [Math]::Min(1.0, $s.Max / [double][Math]::Max($crop.Width, $crop.Height))
        $w = [int][Math]::Round($crop.Width * $scale)
        $h = [int][Math]::Round($crop.Height * $scale)

        $bmp = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CompositingMode = 'SourceCopy'
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'HighQuality'
        $g.SmoothingMode = 'HighQuality'
        $attrs = New-Object System.Drawing.Imaging.ImageAttributes
        $attrs.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)   # no dark fringe at the edges
        $g.DrawImage($src, [System.Drawing.Rectangle]::new(0, 0, $w, $h), $crop.X, $crop.Y, $crop.Width, $crop.Height, 'Pixel', $attrs)
        $g.Dispose(); $attrs.Dispose()

        $outPath = Join-Path $outDir $s.Out
        $q = if ($s.Q) { $s.Q } else { 90 }
        Save-Image $bmp $outPath $s.Fmt $q
        $line = '{0,-28} {1,5} x {2,-5} {3,9:N0} bytes' -f $s.Out, $w, $h, (Get-Item -LiteralPath $outPath).Length

        if ($Compare) {
            $alt = if ($s.Fmt -eq 'jpg') { 'png' } else { 'jpg' }
            $tmp = Join-Path ([System.IO.Path]::GetTempPath()) ("uix-shot-compare." + $alt)
            Save-Image $bmp $tmp $alt 90
            $line += '   ({0} would be {1:N0})' -f $alt, (Get-Item -LiteralPath $tmp).Length
            Remove-Item -LiteralPath $tmp
        }
        $bmp.Dispose()
        Write-Host $line
    } finally {
        $src.Dispose()
    }
}
