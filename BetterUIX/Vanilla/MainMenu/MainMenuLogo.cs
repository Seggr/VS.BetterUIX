using System;
using System.IO;
using System.Runtime.InteropServices;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The BetterUIX title image of the home screen and the home layer: <c>assets/betteruix/textures/gui/mainmenu/title.png</c>, the
/// user's "Vintage Story" wordmark on the same transparent 2322 x 1187 canvas as the earlier tree logo <c>logo.png</c>, so the title
/// lands where it was (user request 2026-12-09). Read next to the mod dll (the game unpacks a zip mod
/// fully, and mod assets are not in the asset manager before the first world), decoded the way vanilla loads its logo
/// (<c>Platform.CreateBitmapFromPng</c> -> Cairo <c>ImageSurface</c>) once and kept for the process. The decoder yields straight
/// alpha and the game's <c>ImageSurface.Image</c> extension copies it unchanged (checked in cairo-sharp / VintagestoryAPI 1.22.7),
/// so the pixels are premultiplied here (<see cref="UixPixelAlpha.Premultiply"/>) before anything filters or uploads them, else
/// anti-aliased edges render too bright. The shipped PNG has real transparency; a logo without it on a flat background colour is
/// still colour-keyed (<see cref="UixChromaKey"/>, a no-op for an image with transparent corners). <see cref="CreateTexture"/> bakes it at the exact displayed size with Cairo's best filter (a
/// GL-scaled large texture would alias without mipmaps). Missing / unreadable file: no logo (logged once).
/// </summary>
internal static class MainMenuLogo
{
    public const string RelativePath = "assets/betteruix/textures/gui/mainmenu/title.png";

    /// <summary>Aspect (width / height) of the shipped title image (2322 x 1187 canvas), used while the file is missing so the
    /// layout does not jump.</summary>
    public const float FallbackAspect = 2322f / 1187f;

    private static readonly object Gate = new();
    private static ImageSurface? source;
    private static bool attempted;

    /// <summary>The logo file's full path, or null when the mod's location is unknown.</summary>
    public static string? FilePath
    {
        get
        {
            string location = typeof(MainMenuLogo).Assembly.Location;
            string? dir = string.IsNullOrEmpty(location) ? null : System.IO.Path.GetDirectoryName(location);
            return dir is null ? null : System.IO.Path.Combine(dir, RelativePath.Replace('/', System.IO.Path.DirectorySeparatorChar));
        }
    }

    /// <summary>Width / height of the loaded logo, or <see cref="FallbackAspect"/> when there is none.</summary>
    public static float Aspect(ILogger logger)
    {
        ImageSurface? logo = Source(logger);
        return logo is { Width: > 0, Height: > 0 } ? logo.Width / (float)logo.Height : FallbackAspect;
    }

    /// <summary>
    /// A new texture <paramref name="width"/> x <paramref name="height"/> render pixels (premultiplied) with the whole logo canvas
    /// scaled uniformly to fit and centred, or null when there is no logo or the size is empty.
    /// </summary>
    public static LoadedTexture? CreateTexture(ICoreClientAPI api, ILogger logger, int width, int height)
    {
        ImageSurface? logo = Source(logger);
        if (logo is null || width <= 0 || height <= 0)
        {
            return null;
        }
        using var surface = new ImageSurface(Format.Argb32, width, height);
        using (var ctx = new Context(surface))
        {
            // One factor for both axes (contain), centred: the image's aspect ratio always holds, even when the rounded bounds
            // (or a layout using the fallback aspect) differ from it.
            double k = Math.Min(width / (double)logo.Width, height / (double)logo.Height);
            ctx.Translate((width - logo.Width * k) / 2.0, (height - logo.Height * k) / 2.0);
            ctx.Scale(k, k);
            using var pattern = new SurfacePattern(logo);
            pattern.Filter = Filter.Best;
            ctx.SetSource(pattern);
            ctx.Paint();
        }
        var texture = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        return texture;
    }

    /// <summary>Frees the decoded logo (patches removed); the next use loads it again.</summary>
    public static void Reset()
    {
        lock (Gate)
        {
            source?.Dispose();
            source = null;
            attempted = false;
        }
    }

    private static ImageSurface? Source(ILogger logger)
    {
        lock (Gate)
        {
            if (attempted)
            {
                return source;
            }
            attempted = true;
            string? path = FilePath;
            if (path is null || !File.Exists(path))
            {
                logger.Notification("[BetterUIX] Main menu logo not found at {0}; the menu shows no logo.", path ?? RelativePath);
                return null;
            }
            try
            {
                byte[] data = File.ReadAllBytes(path);
                BitmapRef bitmap = ScreenManager.Platform.CreateBitmapFromPng(data, data.Length);
                ImageSurface surface;
                try
                {
                    surface = new ImageSurface(Format.Argb32, bitmap.Width, bitmap.Height);
                    surface.Image(bitmap, 0, 0, bitmap.Width, bitmap.Height);
                }
                finally
                {
                    bitmap.Dispose();
                }
                PrepareAlpha(surface, logger);
                source = surface;
            }
            catch (Exception ex)
            {
                logger.Warning("[BetterUIX] Main menu logo could not be loaded from {0}; the menu shows no logo: {1}", path, ex.Message);
            }
            return source;
        }
    }

    /// <summary>
    /// Premultiplies the freshly decoded (straight alpha) pixels, then colour-keys a flat, opaque background (fallback for a logo
    /// without transparency; no-op otherwise). Runs once, right after <c>Image()</c> and before the surface is scaled or uploaded;
    /// the key only touches opaque pixels, which premultiplying leaves alone, so the two do not interfere.
    /// </summary>
    private static void PrepareAlpha(ImageSurface surface, ILogger logger)
    {
        surface.Flush();
        int width = surface.Width;
        int height = surface.Height;
        int stride = surface.Stride;
        var pixels = new byte[stride * height];
        Marshal.Copy(surface.DataPtr, pixels, 0, pixels.Length);
        int premultiplied = UixPixelAlpha.Premultiply(pixels, width, height, stride);
        int keyed = UixChromaKey.ShouldKey(pixels, width, height, stride)
            ? UixChromaKey.Apply(pixels, width, height, stride, pixels[0], pixels[1], pixels[2])
            : 0;
        logger.Debug("[BetterUIX] Main menu logo: premultiplied {0} straight-alpha pixels, colour-keyed {1}.", premultiplied, keyed);
        if (premultiplied > 0 || keyed > 0)
        {
            Marshal.Copy(pixels, 0, surface.DataPtr, pixels.Length);
            surface.MarkDirty();
        }
    }
}
