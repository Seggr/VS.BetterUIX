using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Cairo helpers of the Mods screen restyle (FEAT-0063): visuals, one-line text, elision, the drop-down chevron, and the theme fonts.
/// Everything is drawn into textures baked at compose time (the menu has no per-frame Cairo); the BetterUIX runtime draws only the
/// animated parts (card surfaces, switches) when it is available.
/// </summary>
internal static class ModsPaint
{
    /// <summary>ASCII ellipsis (Cairo's toy font API does no glyph fallback; BetterMods uses the same).</summary>
    public const string Ellipsis = "...";

    /// <summary>The menu GUI scale: <see cref="MainMenuUi.GuiScale"/>, the one menu-side accessor (STYLE-GUIDE §9.1).</summary>
    public static double Scale => MainMenuUi.GuiScale;

    public static double Scaled(double unscaled) => unscaled * Scale;

    /// <summary>Paints a visual (fill, border, radius; unscaled lengths) into the context.</summary>
    public static void Fill(Context ctx, in UixVisual visual, double x, double y, double w, double h)
        => LegacyRestyle.FillVisual(ctx, visual, x, y, w, h, Scale);

    /// <summary>The body font of the theme at <paramref name="size"/> (unscaled) in <paramref name="color"/>.</summary>
    public static CairoFont Font(UixTheme theme, float size, UixFontWeight weight, UixColor color)
        => UixFonts.Create(theme.Typography, size, weight, color);

    /// <summary>One line of text whose ink band is centred on <paramref name="centreY"/> (BetterMods' DrawLineCentred).</summary>
    public static void Line(Context ctx, CairoFont font, string text, double x, double centreY)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        ctx.Save();
        try
        {
            font.SetupContext(ctx);
            FontExtents extents = ctx.FontExtents;
            double baseline = centreY - (extents.Ascent + extents.Descent) / 2.0 + extents.Ascent;
            ctx.MoveTo(x, UixPixel.RoundHalfUp(baseline));
            ctx.ShowText(text);
        }
        finally
        {
            ctx.Restore();
        }
    }

    /// <summary>One line centred in a box.</summary>
    public static void LineCentred(Context ctx, CairoFont font, string text, double x, double y, double w, double h)
        => Line(ctx, font, text, x + Math.Max(0, (w - Width(font, text)) / 2), y + h / 2);

    /// <summary>Text advance in px.</summary>
    public static double Width(CairoFont font, string text) => string.IsNullOrEmpty(text) ? 0 : font.GetTextExtents(text).XAdvance;

    /// <summary>Ascent + descent of the font (the ink band).</summary>
    public static double InkHeight(CairoFont font)
    {
        FontExtents e = font.GetFontExtents();
        return e.Ascent + e.Descent;
    }

    /// <summary><paramref name="text"/> cut to <paramref name="maxPx"/> with an ASCII ellipsis (binary chop).</summary>
    public static string Elide(string text, CairoFont font, double maxPx)
    {
        if (string.IsNullOrEmpty(text) || Width(font, text) <= maxPx)
        {
            return text ?? "";
        }
        if (maxPx <= Width(font, Ellipsis))
        {
            return "";
        }
        int low = 0;
        int high = text.Length;
        while (low < high)
        {
            int mid = (low + high + 1) / 2;
            if (Width(font, text[..mid] + Ellipsis) <= maxPx)
            {
                low = mid;
            }
            else
            {
                high = mid - 1;
            }
        }
        return low <= 0 ? Ellipsis : text[..low].TrimEnd() + Ellipsis;
    }

    /// <summary>A small filled down chevron (the drop-down arrow), centred on (<paramref name="cx"/>, <paramref name="cy"/>).</summary>
    public static void Chevron(Context ctx, double cx, double cy, double width, UixColor color)
    {
        double h = width * 0.55;
        ctx.Save();
        try
        {
            ctx.NewPath();
            ctx.MoveTo(cx - width / 2, cy - h / 2);
            ctx.LineTo(cx + width / 2, cy - h / 2);
            ctx.LineTo(cx, cy + h / 2);
            ctx.ClosePath();
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.Fill();
        }
        finally
        {
            ctx.Restore();
        }
    }

    /// <summary>Uploads a surface into a GL texture id (replacing <paramref name="textureId"/>, deleting the old one).</summary>
    public static void Upload(ICoreClientAPI api, ImageSurface surface, ref int textureId)
    {
        int old = textureId;
        textureId = api.Gui.LoadCairoTexture(surface, true);
        if (old != 0 && old != textureId)
        {
            api.Render.GLDeleteTexture(old);
        }
    }

    /// <summary>A fully transparent texture (a vanilla overlay BetterUIX draws itself instead).</summary>
    public static void UploadBlank(ICoreClientAPI api, ref int textureId)
    {
        using var surface = new ImageSurface(Format.Argb32, 2, 2);
        Upload(api, surface, ref textureId);
    }

    /// <summary>A UixRect from doubles.</summary>
    public static UixRect Rect(double x, double y, double w, double h) => new((float)x, (float)y, (float)Math.Max(0, w), (float)Math.Max(0, h));
}
