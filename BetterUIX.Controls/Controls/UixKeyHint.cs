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
        double scale = RuntimeEnv.GUIScale;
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
        double s = scale > 0 ? scale : 1;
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
        UixVisual well = UixItemTooltipStyles.Well(theme) with { Radius = (float)(size * 0.5 / (scale > 0 ? scale : 1)) };
        UixCairo.FillVisual(ctx, well, x, y, size, size, scale > 0 ? scale : 1);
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
    /// lengths are unscaled and multiplied by <paramref name="scale"/>.
    /// </summary>
    public static void FillVisual(Context ctx, in UixVisual visual, double x, double y, double w, double h, double scale)
    {
        ArgumentNullException.ThrowIfNull(ctx);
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
        double bw = visual.BorderWidth * scale;
        if (bw > 0 && visual.BorderColor.A > 0f)
        {
            ctx.NewPath();
            RoundedRect(ctx, x + bw * 0.5, y + bw * 0.5, Math.Max(0, w - bw), Math.Max(0, h - bw), Math.Max(0, r - bw * 0.5));
            UixColor border = visual.BorderColor;
            ctx.SetSourceRGBA(border.R, border.G, border.B, border.A * opacity);
            ctx.LineWidth = bw;
            ctx.Stroke();
        }
        ctx.NewPath();
    }
}
