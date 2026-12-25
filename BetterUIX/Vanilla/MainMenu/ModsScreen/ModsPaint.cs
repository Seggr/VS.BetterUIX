using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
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
    /// <summary>
    /// The ellipsis: U+2026 (<see cref="UixTextFit.Ellipsis"/>, STYLE-GUIDE §6, TY-06). The texts are drawn with the theme face
    /// (Alegreya Sans, or the game font as the fallback), which both have the glyph; the ASCII "..." is retired.
    /// </summary>
    public const string Ellipsis = UixTextFit.Ellipsis;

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

    /// <summary>
    /// <paramref name="text"/> cut to <paramref name="maxPx"/> with the ellipsis (<see cref="UixTextFit.Truncate"/>, the one fit
    /// helper, text-element safe); "" when not even the ellipsis fits.
    /// </summary>
    public static string Elide(string text, CairoFont font, double maxPx) => Elide(text, font, maxPx, out _);

    /// <summary>
    /// <see cref="Elide(string, CairoFont, double)"/>, telling whether the text was cut (<paramref name="cut"/>): the caller then
    /// records the drawn rect with the full text for a tooltip (<see cref="ModsTextTips"/>, never truncate silently).
    /// </summary>
    public static string Elide(string text, CairoFont font, double maxPx, out bool cut)
    {
        cut = false;
        if (string.IsNullOrEmpty(text) || Width(font, text) <= maxPx)
        {
            return text ?? "";
        }
        cut = true;
        return UixTextFit.Truncate(text, (float)maxPx, s => (float)Width(font, s));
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

    /// <summary>
    /// A stroked icon of <paramref name="size"/> device px with its top left corner at (<paramref name="x"/>, <paramref name="y"/>);
    /// <paramref name="stroke"/> is in the icon's own 24-unit box (R3).
    /// </summary>
    public static void Icon(Context ctx, UixIcon icon, double x, double y, double size, UixColor color, double stroke = 2.0)
    {
        IReadOnlyList<UixPathCommand>? commands = UixIconPaths.Commands(icon);
        if (commands is null)
        {
            return;
        }
        ctx.Save();
        try
        {
            ctx.Translate(x, y);
            ctx.Scale(size / 24.0, size / 24.0);
            ctx.LineCap = LineCap.Round;
            ctx.LineJoin = LineJoin.Round;
            ctx.LineWidth = UixIconScale.ViewBoxStroke(stroke, (float)size); // R3 stroke (TY-09)
            ctx.NewPath();
            foreach (UixPathCommand c in commands)
            {
                switch (c.Op)
                {
                    case UixPathOp.MoveTo:
                        ctx.MoveTo(c.X, c.Y);
                        break;
                    case UixPathOp.LineTo:
                        ctx.LineTo(c.X, c.Y);
                        break;
                    case UixPathOp.CubicTo:
                        ctx.CurveTo(c.X1, c.Y1, c.X2, c.Y2, c.X, c.Y);
                        break;
                    case UixPathOp.Close:
                        ctx.ClosePath();
                        break;
                    case UixPathOp.Circle:
                        ctx.NewSubPath();
                        ctx.Arc(c.X, c.Y, c.X1, 0, 2 * Math.PI);
                        ctx.ClosePath();
                        break;
                }
            }
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.Stroke();
        }
        finally
        {
            ctx.Restore();
        }
    }

    /// <summary>The X of a close button: two strokes in a square of <paramref name="size"/> device px.</summary>
    public static void CloseMark(Context ctx, double x, double y, double size, UixColor color)
    {
        double arm = size * 0.22;
        double cx = x + size / 2;
        double cy = y + size / 2;
        ctx.Save();
        try
        {
            ctx.NewPath();
            ctx.MoveTo(cx - arm, cy - arm);
            ctx.LineTo(cx + arm, cy + arm);
            ctx.MoveTo(cx + arm, cy - arm);
            ctx.LineTo(cx - arm, cy + arm);
            ctx.LineCap = LineCap.Round;
            ctx.LineWidth = UixPixel.Line((float)(size / 12), 1f); // size is device px already
            ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
            ctx.Stroke();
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
