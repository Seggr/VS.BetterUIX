#Requires -Version 7
<#
.SYNOPSIS
    Builds the ModDB logo images for BetterUIX from the dark Vintage Story art the mod ships.

.DESCRIPTION
    Source: BetterUIX/assets/betteruix/textures/gui/mainmenu/login-background.png (2322 x 1187, the dark
    art on a flat #2f2824 field, used by the themed login / update screens).

    The art's content (the "Vintage Story" title and the tree) is found by scanning for pixels that differ
    from the flat edge colour, then drawn "contain" (scaled uniformly, never stretched or cropped) on a
    canvas filled with that edge colour, so the padding is seamless. A subtle radial vignette darkens the
    corners. The wordmark variants add "BetterUIX" under the art in the theme's heading face
    (Alegreya Sans Bold, BetterUIX/assets/betteruix/fonts, OFL): "Better" in white with a black outline
    (matching the art's title lettering) and "UIX" in the theme's bronze primary (#b07a43, lightened).

    ModDB wants the logo at 480 x 480 or 480 x 320 (see BetterMods docs/moddb/listing.md); it is uploaded
    as a screenshot and then selected as the logo. 480 x 320 matches the listing cards.

    Outputs (docs/moddb/):
        logo-480x320.png         3:2, wordmark      (recommended ModDB logo; listing-card shape)
        logo-480x480.png         square, wordmark   (alternative ModDB logo)
        logo-480x320-plain.png   3:2, art only
        logo-480x480-plain.png   square, art only
    With -PreviewDir, also writes the same files plus 128 px downscales (128x128 square, 192x128 3:2)
    into that folder to judge legibility at small sizes.

.EXAMPLE
    pwsh docs/moddb/make-logo.ps1
    pwsh docs/moddb/make-logo.ps1 -PreviewDir $env:TEMP\logo-preview
#>
[CmdletBinding()]
param(
    [string]$PreviewDir
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$repo    = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$srcPath = Join-Path $repo 'BetterUIX\assets\betteruix\textures\gui\mainmenu\login-background.png'
$fontPath = Join-Path $repo 'BetterUIX\assets\betteruix\fonts\AlegreyaSans-Bold.ttf'
$outDir  = $PSScriptRoot

# Pixel helpers compiled once (PowerShell loops over ~2.7 M pixels would be far too slow).
if (-not ('UixLogoPixels' -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing.Common, System.Drawing.Primitives -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class UixLogoPixels
{
    static byte[] Read(Bitmap bmp, out BitmapData data)
    {
        data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var buf = new byte[data.Stride * bmp.Height];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        return buf;
    }

    /// <summary>Bounding box of pixels that differ from <paramref name="bg"/> by more than <paramref name="tol"/> per channel.</summary>
    public static Rectangle ContentBounds(Bitmap bmp, Color bg, int tol)
    {
        BitmapData d; var buf = Read(bmp, out d);
        int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < bmp.Height; y++)
        {
            int row = y * d.Stride;
            for (int x = 0; x < bmp.Width; x++)
            {
                int i = row + x * 4;
                if (Math.Abs(buf[i] - bg.B) > tol || Math.Abs(buf[i + 1] - bg.G) > tol || Math.Abs(buf[i + 2] - bg.R) > tol)
                {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
            }
        }
        bmp.UnlockBits(d);
        return maxX < 0 ? Rectangle.Empty : Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    /// <summary>Radial vignette: darkens by up to <paramref name="strength"/> from <paramref name="inner"/> to the corners (radii as a fraction of the half-diagonal).</summary>
    public static void Vignette(Bitmap bmp, double strength, double inner)
    {
        BitmapData d; var buf = Read(bmp, out d);
        double cx = bmp.Width / 2.0, cy = bmp.Height / 2.0, half = Math.Sqrt(cx * cx + cy * cy);
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                double dx = x + 0.5 - cx, dy = y + 0.5 - cy;
                double t = (Math.Sqrt(dx * dx + dy * dy) / half - inner) / (1.0 - inner);
                if (t <= 0) continue;
                if (t > 1) t = 1;
                double k = 1.0 - strength * t * t * (3 - 2 * t);
                int i = y * d.Stride + x * 4;
                buf[i] = (byte)(buf[i] * k); buf[i + 1] = (byte)(buf[i + 1] * k); buf[i + 2] = (byte)(buf[i + 2] * k);
            }
        }
        Marshal.Copy(buf, 0, d.Scan0, buf.Length);
        bmp.UnlockBits(d);
    }
}
'@
}

$edge   = [System.Drawing.ColorTranslator]::FromHtml('#2f2824')   # art edge colour (mainmenu.login.background)
$white  = [System.Drawing.Color]::FromArgb(255, 250, 246, 240)
$bronze = [System.Drawing.ColorTranslator]::FromHtml('#c8904f')   # theme primary #b07a43, lightened for contrast on #2f2824
$ink    = [System.Drawing.Color]::FromArgb(255, 12, 9, 7)

$src = [System.Drawing.Bitmap]::new($srcPath)
$bounds = [UixLogoPixels]::ContentBounds($src, $edge, 6)
Write-Host ("Source {0}x{1}, content {2},{3} {4}x{5}" -f $src.Width, $src.Height, $bounds.X, $bounds.Y, $bounds.Width, $bounds.Height)

$fonts = [System.Drawing.Text.PrivateFontCollection]::new()
$fonts.AddFontFile($fontPath)
$family = $fonts.Families[0]

function New-Logo([int]$W, [int]$H, [bool]$Wordmark) {
    $bmp = [System.Drawing.Bitmap]::new($W, $H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g.CompositingQuality = 'HighQuality'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.Clear($edge)

    $pad = [Math]::Round([Math]::Min($W, $H) * 0.06)
    $band = 0
    if ($Wordmark) { $band = [Math]::Round($H * $(if ($W -eq $H) { 0.20 } else { 0.24 })) }

    # Art: contain the content box in the area above the wordmark band.
    $areaW = $W - 2 * $pad
    $areaH = $H - 2 * $pad - $band
    $s = [Math]::Min($areaW / $bounds.Width, $areaH / $bounds.Height)
    $dw = $bounds.Width * $s; $dh = $bounds.Height * $s
    $dx = ($W - $dw) / 2
    $dy = $pad + ($areaH - $dh) / 2
    if (-not $Wordmark) { $dy = ($H - $dh) / 2 }
    $attrs = [System.Drawing.Imaging.ImageAttributes]::new()
    $attrs.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)   # no dark fringe at the scaled edges
    $g.DrawImage($src, [System.Drawing.Rectangle]::new([int][Math]::Round($dx), [int][Math]::Round($dy), [int][Math]::Round($dw), [int][Math]::Round($dh)),
        $bounds.X, $bounds.Y, $bounds.Width, $bounds.Height, [System.Drawing.GraphicsUnit]::Pixel, $attrs)
    $g.Dispose()

    [UixLogoPixels]::Vignette($bmp, 0.45, 0.45)

    if ($Wordmark) {
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'
        $fmt = [System.Drawing.StringFormat]::GenericTypographic

        # Size the em so the cap height fills ~62% of the band and the word fits 82% of the width.
        $parts = @(@{ Text = 'Better'; Fill = $white }, @{ Text = 'UIX'; Fill = $bronze })
        $em = 100.0
        $measure = {
            param($size)
            $total = 0.0; $paths = @()
            foreach ($p in $parts) {
                $gp = [System.Drawing.Drawing2D.GraphicsPath]::new()
                $gp.AddString($p.Text, $family, [int][System.Drawing.FontStyle]::Bold, $size, [System.Drawing.PointF]::new(0, 0), $fmt)
                $paths += , @($gp, $p.Fill)
            }
            return , $paths
        }
        $probe = & $measure $em
        $wTotal = 0.0; $top = [double]::MaxValue; $bot = 0.0
        foreach ($pp in $probe) { $r = $pp[0].GetBounds(); $wTotal += $r.Width; $top = [Math]::Min($top, $r.Top); $bot = [Math]::Max($bot, $r.Bottom) }
        $gap = $em * 0.06
        $wTotal += $gap
        $k = [Math]::Min(($band * 0.62) / ($bot - $top), ($W * 0.82) / $wTotal)
        $em *= $k
        $paths = & $measure $em
        $widths = @(); $top = [double]::MaxValue; $bot = 0.0
        foreach ($pp in $paths) { $r = $pp[0].GetBounds(); $widths += $r; $top = [Math]::Min($top, $r.Top); $bot = [Math]::Max($bot, $r.Bottom) }
        $gap = $em * 0.06
        $total = $widths[0].Width + $gap + $widths[1].Width
        $x = ($W - $total) / 2
        $bandTop = $H - $pad - $band
        $y = $bandTop + ($band - ($bot - $top)) / 2 - $top + $band * 0.04

        $outline = [Math]::Max(1.5, $em * 0.07)
        $shadowOffset = [Math]::Max(1.0, $em * 0.035)
        for ($i = 0; $i -lt 2; $i++) {
            $gp = $paths[$i][0]; $fill = $paths[$i][1]
            $m = [System.Drawing.Drawing2D.Matrix]::new()
            $m.Translate([float]($x - $widths[$i].Left), [float]$y)
            $gp.Transform($m)

            $shadow = $gp.Clone()
            $ms = [System.Drawing.Drawing2D.Matrix]::new(); $ms.Translate([float]$shadowOffset, [float]$shadowOffset); $shadow.Transform($ms)
            $shadowBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(150, 0, 0, 0))
            $g.FillPath($shadowBrush, $shadow)

            $pen = [System.Drawing.Pen]::new($ink, [float]$outline)
            $pen.LineJoin = 'Round'
            $g.DrawPath($pen, $gp)
            $g.FillPath([System.Drawing.SolidBrush]::new($fill), $gp)
            $x += $widths[$i].Width + $gap
        }
        $g.Dispose()
    }
    return $bmp
}

function Save-Scaled([System.Drawing.Bitmap]$bmp, [int]$w, [int]$h, [string]$path) {
    $small = [System.Drawing.Bitmap]::new($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($small)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
    $attrs = [System.Drawing.Imaging.ImageAttributes]::new()
    $attrs.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
    $g.DrawImage($bmp, [System.Drawing.Rectangle]::new(0, 0, $w, $h), 0, 0, $bmp.Width, $bmp.Height, [System.Drawing.GraphicsUnit]::Pixel, $attrs)
    $g.Dispose()
    $small.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $small.Dispose()
}

if ($PreviewDir) { New-Item -ItemType Directory -Force $PreviewDir | Out-Null }

$variants = @(
    @{ W = 480; H = 320; Wordmark = $true;  Name = 'logo-480x320.png' },
    @{ W = 480; H = 480; Wordmark = $true;  Name = 'logo-480x480.png' },
    @{ W = 480; H = 320; Wordmark = $false; Name = 'logo-480x320-plain.png' },
    @{ W = 480; H = 480; Wordmark = $false; Name = 'logo-480x480-plain.png' }
)
foreach ($v in $variants) {
    $bmp = New-Logo $v.W $v.H $v.Wordmark
    $out = Join-Path $outDir $v.Name
    $bmp.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Host ("{0}  {1}x{2}  {3:N0} bytes" -f $out, $bmp.Width, $bmp.Height, (Get-Item $out).Length)
    if ($PreviewDir) {
        $bmp.Save((Join-Path $PreviewDir $v.Name), [System.Drawing.Imaging.ImageFormat]::Png)
        $sw = [int]([Math]::Round(128.0 * $v.W / $v.H))
        $smallName = $v.Name -replace '^logo-\d+x\d+', ("logo-{0}x128" -f $sw)
        Save-Scaled $bmp $sw 128 (Join-Path $PreviewDir $smallName)
    }
    $bmp.Dispose()
}
$src.Dispose()
