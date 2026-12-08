using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Cairo painter of themed key hints (gap element <c>hotkey</c>): key chips at exactly vanilla's
/// <c>HotkeyComponent.DrawHotkey</c> geometry (<see cref="UixKeyHintLayout.Chip"/>), the interaction-help line pill and the
/// round item well at its start. Draws into a static compose / texture context (render pixels), so vanilla's
/// <c>transparentCenter</c> GUI shader uniform still applies to the result. Harmony-free; the mod's tier-B patches call it.
/// </summary>
public static class UixKeyHint
{
    /// <summary>
    /// Draws one themed key chip (with a muted "+" before it when <paramref name="x"/> &gt; <paramref name="lineStart"/>, see
    /// <see cref="UixKeyHintLayout.HasSeparator"/>) where vanilla's <c>HotkeyComponent.DrawHotkey</c> would, and returns
    /// vanilla's advance. <paramref name="font"/> must already be set up on <paramref name="ctx"/> (the callers do). The label
    /// is drawn in the theme text colour.
    /// </summary>
    public static double DrawHotkey(ICoreClientAPI capi, UixTheme theme, string keycode, double x, double y, Context ctx, CairoFont font,
        double lineHeight, double textHeight, double plusWidth, double symbolSpacing, double leftRightPadding, double lineStart = 0.0)
    {
        ArgumentNullException.ThrowIfNull(capi);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(font);
        double scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        string label = keycode ?? "";
        double textWidth = font.GetTextExtents(label).Width;
        UixKeyChipGeometry g = UixKeyHintLayout.Chip(x, y, textWidth, lineHeight, textHeight, plusWidth, symbolSpacing, leftRightPadding, scale,
            lineStart);
        if (g.HasPlus)
        {
            DrawText(capi, ctx, font, "+", g.PlusX, g.PlusY, UixKeyHintStyles.Plus(theme));
        }
        PaintChip(ctx, theme, g.Chip, scale);
        DrawText(capi, ctx, font, label, g.TextX, g.TextY, theme.Colors.Text);
        return g.Advance;
    }

    /// <summary>
    /// Paints a key chip (fill, 1 px border, 2 px bottom edge: the key-cap look) into <paramref name="rect"/> (render pixels).
    /// </summary>
    public static void PaintChip(Context ctx, UixTheme theme, UixRect rect, double scale)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(theme);
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }
        UixVisual chip = UixKeyHintStyles.Chip(theme);
        double s = UixPixel.SafeScale(scale);
        double r = Math.Min(chip.Radius * s, Math.Min(rect.Width, rect.Height) * 0.5);
        double b = Math.Max(1.0, chip.BorderWidth * s);
        UixColor border = chip.BorderColor;
        UixColor fill = chip.FillFrom;

        ctx.NewPath();
        UixCairo.RoundedRect(ctx, rect.X, rect.Y, rect.Width, rect.Height, r);
        ctx.SetSourceRGBA(fill.R, fill.G, fill.B, fill.A);
        ctx.Fill();

        ctx.NewPath();
        UixCairo.RoundedRect(ctx, rect.X + b * 0.5, rect.Y + b * 0.5, Math.Max(0, rect.Width - b), Math.Max(0, rect.Height - b), Math.Max(0, r - b * 0.5));
        ctx.SetSourceRGBA(border.R, border.G, border.B, border.A);
        ctx.LineWidth = b;
        ctx.Stroke();

        // The thicker bottom edge of a key cap.
        double extra = Math.Max(0, UixKeyHintLayout.ChipBottomBorder * s - b);
        if (extra > 0)
        {
            double y = rect.Bottom - b - extra * 0.5;
            ctx.NewPath();
            ctx.MoveTo(rect.X + r, y);
            ctx.LineTo(rect.Right - r, y);
            ctx.LineWidth = extra;
            ctx.Stroke();
        }
        ctx.NewPath();
    }

    /// <summary>
    /// Paints the help-line pill UNDER what is already drawn in <paramref name="rect"/> (Cairo DEST_OVER), so it can be added
    /// after the line's content once its width is known. Fully rounded.
    /// </summary>
    public static void PaintPillBehind(Context ctx, UixTheme theme, UixRect rect)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(theme);
        if (rect.Width <= 0f || rect.Height <= 0f)
        {
            return;
        }
        UixColor fill = UixKeyHintStyles.Pill(theme).FillFrom;
        Operator previous = ctx.Operator;
        ctx.Operator = Operator.DestOver;
        ctx.NewPath();
        UixCairo.RoundedRect(ctx, rect.X, rect.Y, rect.Width, rect.Height, rect.Height * 0.5);
        ctx.SetSourceRGBA(fill.R, fill.G, fill.B, fill.A);
        ctx.Fill();
        ctx.Operator = previous;
        ctx.NewPath();
    }

    /// <summary>The round item well at the start of a help line (a normal slot well), <paramref name="size"/> wide at (x, y).</summary>
    public static void PaintItemWell(Context ctx, UixTheme theme, double x, double y, double size, double scale)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(theme);
        if (size <= 0)
        {
            return;
        }
        double s = UixPixel.SafeScale(scale);
        UixVisual well = UixItemTooltipStyles.Well(theme) with { Radius = (float)(size * 0.5 / s) };
        UixCairo.FillVisual(ctx, well, x, y, size, size, s);
    }

    /// <summary>Draws one text line in <paramref name="color"/> (a stroked font is cloned with that fill colour).</summary>
    public static void DrawText(ICoreClientAPI capi, Context ctx, CairoFont font, string text, double x, double y, UixColor color)
    {
        ArgumentNullException.ThrowIfNull(capi);
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(font);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        if (font.StrokeWidth > 0)
        {
            CairoFont tinted = font.Clone().WithColor(color.ToDoubles());
            capi.Gui.Text.DrawTextLine(ctx, tinted, text, x, y);
            return;
        }
        ctx.SetSourceRGBA(color.R, color.G, color.B, color.A);
        capi.Gui.Text.DrawTextLine(ctx, font, text, x, y);
    }
}

/// <summary>Small Cairo helpers for static (baked) themed drawing in render pixels.</summary>
public static class UixCairo
{
    /// <summary>Appends a rounded rectangle sub-path (radius clamped to half the shorter side).</summary>
    public static void RoundedRect(Context ctx, double x, double y, double w, double h, double r)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        r = Math.Max(0, Math.Min(r, Math.Min(w, h) * 0.5));
        ctx.NewSubPath();
        ctx.Arc(x + w - r, y + r, r, -Math.PI / 2, 0);
        ctx.Arc(x + w - r, y + h - r, r, 0, Math.PI / 2);
        ctx.Arc(x + r, y + h - r, r, Math.PI / 2, Math.PI);
        ctx.Arc(x + r, y + r, r, Math.PI, 1.5 * Math.PI);
        ctx.ClosePath();
    }

    /// <summary>
    /// Paints <paramref name="visual"/> (vertical gradient fill, hairline border inside the rect, radius; no shadow) at
    /// (<paramref name="x"/>, <paramref name="y"/>) of <paramref name="w"/> x <paramref name="h"/> render pixels; the visual's
    /// lengths are unscaled and multiplied by <paramref name="scale"/>. Pixel-snapped (STYLE-GUIDE R2, R3, R5): the rect's
    /// edges are rounded half up, the border is <see cref="UixPixel.Line"/> wide and stroked on the path inset by half its width.
    /// </summary>
    public static void FillVisual(Context ctx, in UixVisual visual, double x, double y, double w, double h, double scale)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        double left = UixPixel.RoundHalfUp(x);
        double top = UixPixel.RoundHalfUp(y);
        w = UixPixel.RoundHalfUp(x + w) - left;
        h = UixPixel.RoundHalfUp(y + h) - top;
        x = left;
        y = top;
        if (w <= 0 || h <= 0)
        {
            return;
        }
        double opacity = Math.Clamp(visual.Opacity, 0f, 1f);
        double r = Math.Max(0, Math.Min(visual.Radius * scale, Math.Min(w, h) * 0.5));
        ctx.NewPath();
        RoundedRect(ctx, x, y, w, h, r);
        using (var gradient = new LinearGradient(x, y, x, y + h))
        {
            gradient.AddColorStop(0, new Color(visual.FillFrom.R, visual.FillFrom.G, visual.FillFrom.B, visual.FillFrom.A * opacity));
            gradient.AddColorStop(1, new Color(visual.FillTo.R, visual.FillTo.G, visual.FillTo.B, visual.FillTo.A * opacity));
            ctx.SetSource(gradient);
            ctx.Fill();
        }
        double bw = UixPixel.Line(visual.BorderWidth, (float)scale);
        if (bw > 0 && visual.BorderColor.A > 0f)
        {
            double inset = UixPixel.StrokeInset(bw);
            ctx.NewPath();
            RoundedRect(ctx, x + inset, y + inset, Math.Max(0, w - 2 * inset), Math.Max(0, h - 2 * inset), Math.Max(0, r - inset));
            UixColor border = visual.BorderColor;
            ctx.SetSourceRGBA(border.R, border.G, border.B, border.A * opacity);
            ctx.LineWidth = bw;
            ctx.Stroke();
        }
        ctx.NewPath();
    }

    /// <summary>
    /// Appends the outline of <paramref name="rect"/> with per-corner <paramref name="radii"/> and <paramref name="cuts"/> (a cut
    /// wins over a radius on the same corner; both clamped to half the shorter side), the same outline the SDF shader draws.
    /// </summary>
    public static void ShapePath(Context ctx, UixRect rect, UixCornerRadii radii, UixCornerCuts cuts)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        double x = rect.X, y = rect.Y, w = Math.Max(0f, rect.Width), h = Math.Max(0f, rect.Height);
        UixCornerRadii r = radii.ClampTo(rect.Width, rect.Height);
        UixCornerCuts c = cuts.ClampTo(rect.Width, rect.Height);
        ctx.NewSubPath();
        // Top-left, then clockwise.
        if (c.TopLeft > 0f) { ctx.MoveTo(x, y + c.TopLeft); ctx.LineTo(x + c.TopLeft, y); }
        else if (r.TopLeft > 0f) { ctx.Arc(x + r.TopLeft, y + r.TopLeft, r.TopLeft, Math.PI, 1.5 * Math.PI); }
        else { ctx.MoveTo(x, y); }
        if (c.TopRight > 0f) { ctx.LineTo(x + w - c.TopRight, y); ctx.LineTo(x + w, y + c.TopRight); }
        else if (r.TopRight > 0f) { ctx.Arc(x + w - r.TopRight, y + r.TopRight, r.TopRight, -Math.PI / 2, 0); }
        else { ctx.LineTo(x + w, y); }
        if (c.BottomRight > 0f) { ctx.LineTo(x + w, y + h - c.BottomRight); ctx.LineTo(x + w - c.BottomRight, y + h); }
        else if (r.BottomRight > 0f) { ctx.Arc(x + w - r.BottomRight, y + h - r.BottomRight, r.BottomRight, 0, Math.PI / 2); }
        else { ctx.LineTo(x + w, y + h); }
        if (c.BottomLeft > 0f) { ctx.LineTo(x + c.BottomLeft, y + h); ctx.LineTo(x, y + h - c.BottomLeft); }
        else if (r.BottomLeft > 0f) { ctx.Arc(x + r.BottomLeft, y + h - r.BottomLeft, r.BottomLeft, Math.PI / 2, Math.PI); }
        else { ctx.LineTo(x, y + h); }
        ctx.ClosePath();
    }

    /// <summary>
    /// Paints one SDF draw call with Cairo (for places without the shader, e.g. the main menu): soft drop shadow (a few widening
    /// passes), the fill gradient at its CSS angle, the edge vignette, and the border inside the outline, all times
    /// <see cref="UixShapeStyle.Opacity"/>. Render pixels of the target surface. Pixel-snapped (STYLE-GUIDE R2, R3, R5): the rect
    /// is edge-snapped (a no-op for rects from <see cref="UixVisual.ToShapeStyle(UixRect, UixTheme, float)"/>), the border width
    /// is rounded half up to at least 1 px and stroked on the outline inset by half its width.
    /// </summary>
    public static void FillShape(Context ctx, in UixShapeStyle shape)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        UixRect r = UixPixel.Snap(shape.Rect);
        if (r.Width <= 0f || r.Height <= 0f || shape.IsInvisible)
        {
            return;
        }
        double opacity = Math.Clamp(shape.Opacity, 0f, 1f);
        ctx.Save();
        ctx.Antialias = Antialias.Best;
        ctx.NewPath();

        if (shape.ShadowColor.A > 0f)
        {
            // Three passes from wide and faint to tight, approximating the shader's gaussian edge.
            const int passes = 3;
            float blur = Math.Max(0f, shape.ShadowBlur);
            for (int i = passes; i >= 1; i--)
            {
                float grow = blur * i / passes * 0.5f;
                UixRect sr = r.Offset(shape.ShadowOffsetX, shape.ShadowOffsetY).Inflate(grow);
                ShapePath(ctx, sr, Grow(shape.Radii, grow), shape.Cuts.Offset(grow));
                SetColor(ctx, shape.ShadowColor, opacity / passes);
                ctx.Fill();
            }
        }

        if (shape.FillFrom.A > 0f || shape.FillTo.A > 0f)
        {
            ShapePath(ctx, r, shape.Radii, shape.Cuts);
            (float dx, float dy) = UixShapeStyle.GradientDirection(shape.GradientAngleDegrees);
            double half = (Math.Abs(r.Width * dx) + Math.Abs(r.Height * dy)) * 0.5;
            using (var gradient = new LinearGradient(r.CenterX - dx * half, r.CenterY - dy * half, r.CenterX + dx * half, r.CenterY + dy * half))
            {
                gradient.AddColorStop(0, ToColor(shape.FillFrom, opacity));
                gradient.AddColorStop(1, ToColor(shape.FillTo, opacity));
                ctx.SetSource(gradient);
                ctx.FillPreserve();
            }
            if (shape.VignetteColor.A > 0f)
            {
                // Edge darkening: an elliptical radial gradient, clear inside the vignette range, the vignette colour at the edge.
                float range = Math.Clamp(shape.VignetteRange > 0f ? shape.VignetteRange : UixShapeStyle.DefaultVignetteRange, 0.01f, 1f);
                ctx.Save();
                ctx.Clip();
                ctx.Translate(r.CenterX, r.CenterY);
                ctx.Scale(Math.Max(1e-3, r.Width * 0.5), Math.Max(1e-3, r.Height * 0.5));
                using (var vignette = new RadialGradient(0, 0, Math.Max(0.0, 1.0 - range), 0, 0, Math.Sqrt(2.0)))
                {
                    vignette.AddColorStop(0, ToColor(shape.VignetteColor.WithAlpha(0f), opacity));
                    vignette.AddColorStop(1, ToColor(shape.VignetteColor, opacity));
                    ctx.SetSource(vignette);
                    ctx.Paint();
                }
                ctx.Restore();
            }
            ctx.NewPath();
        }

        float bw = UixPixel.Line(shape.BorderWidth, 1f);
        if (bw > 0f && shape.BorderColor.A > 0f)
        {
            float inset = UixPixel.StrokeInset(bw);
            ShapePath(ctx, r.Inflate(-inset), Grow(shape.Radii, -inset), shape.Cuts.Offset(-inset));
            SetColor(ctx, shape.BorderColor, opacity);
            ctx.LineWidth = bw;
            ctx.Stroke();
        }
        ctx.NewPath();
        ctx.Restore();
    }

    private static UixCornerRadii Grow(UixCornerRadii radii, float amount)
    {
        static float G(float v, float a) => v > 0f ? Math.Max(0f, v + a) : 0f;
        return new UixCornerRadii(G(radii.TopLeft, amount), G(radii.TopRight, amount), G(radii.BottomRight, amount), G(radii.BottomLeft, amount));
    }

    private static Color ToColor(UixColor color, double opacity) => new(color.R, color.G, color.B, color.A * opacity);

    private static void SetColor(Context ctx, UixColor color, double opacity) => ctx.SetSourceRGBA(color.R, color.G, color.B, color.A * opacity);
}
