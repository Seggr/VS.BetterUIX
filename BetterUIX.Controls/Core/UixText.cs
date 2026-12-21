using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Core;

/// <summary>Creates Cairo fonts from typography tokens.</summary>
public static class UixFonts
{
    /// <summary>
    /// Builds a CairoFont for the given token values. The colour defaults to opaque white so the
    /// texture can be tinted per frame (see <see cref="UixTextTexture.Render"/>).
    /// <para>
    /// Do NOT dispose the returned font. <c>CairoFont.Dispose</c> unconditionally disposes a private
    /// <c>FontOptions</c> that is only created inside <c>SetupContext</c> (i.e. once the font has
    /// measured or rasterised text), so disposing a font that was never used - e.g. one passed to
    /// <see cref="UixTextTexture.Generate"/> with empty text - throws a NullReferenceException.
    /// Vanilla never disposes CairoFont instances either; they are plain config objects.
    /// </para>
    /// </summary>
    public static CairoFont Create(UixTypography typography, float unscaledSize, UixFontWeight weight, UixColor? color = null)
    {
        ArgumentNullException.ThrowIfNull(typography);
        UixFontFace face = typography.ResolveFace(weight);
        var font = new CairoFont(unscaledSize, face.Family, (color ?? UixColor.White).ToDoubles());
        if (face.Bold)
        {
            font = font.WithWeight(FontWeight.Bold);
        }
        // The token is CSS-style (a multiple of the font SIZE); CairoFont multiplies the font's EXTENTS
        // height, which for Alegreya Sans is ~1.47x the size. Convert, or lines end up ~2x the size apart.
        // Measured on the face/weight actually used (the ratio is independent of the GUI scale).
        font.LineHeightMultiplier = UixTextLayout.LineHeightMultiplier(
            typography.LineHeight, GuiElement.scaled(unscaledSize), font.GetFontExtents().Height);
        return font;
    }

    /// <summary>
    /// <paramref name="font"/> (changed in place) drawn in <paramref name="family"/>: size, weight, slant and colour stay, the line height
    /// of <paramref name="typography"/> is converted for the new face like in <see cref="Create"/>. Unchanged for a blank family.
    /// </summary>
    public static CairoFont WithFamily(CairoFont font, UixTypography typography, string? family)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(typography);
        if (string.IsNullOrWhiteSpace(family))
        {
            return font;
        }
        font.Fontname = family;
        font.LineHeightMultiplier = UixTextLayout.LineHeightMultiplier(
            typography.LineHeight, GuiElement.scaled(font.UnscaledFontsize), font.GetFontExtents().Height);
        return font;
    }

    /// <summary>
    /// <paramref name="font"/> as changed by <paramref name="custom"/> (a per-item face hook such as <see cref="Controls.UixSelectOption.LabelFont"/>):
    /// the hook gets a <see cref="CairoFont.Clone"/>, so it may change and return that copy without touching a font shared by other
    /// rows. <paramref name="font"/> itself when there is no hook, the hook returns null or it throws (text drawing never breaks).
    /// </summary>
    public static CairoFont WithOverride(CairoFont font, Func<CairoFont, CairoFont>? custom)
    {
        ArgumentNullException.ThrowIfNull(font);
        if (custom is null)
        {
            return font;
        }
        try
        {
            return custom(font.Clone()) ?? font;
        }
        catch (Exception)
        {
            return font;
        }
    }
}

/// <summary>
/// A paragraph with its own base family: <paramref name="FontFamily"/> null (the default) draws it in the UI font. For text in another
/// language than the UI's (<see cref="UixLanguageFonts.ForText"/>). <paramref name="LineBreak"/> is where it may wrap; Default is the
/// loaded language's rule, so Japanese under an English UI must name its own (after every character).
/// </summary>
public readonly record struct UixTextBlock(string Text, string? FontFamily = null, EnumLinebreakBehavior LineBreak = EnumLinebreakBehavior.Default)
{
    /// <summary>
    /// The non-empty blocks in order, neighbours of the same family and wrapping joined with a line break: text in one font is one block, which wraps
    /// and rounds like a single string.
    /// </summary>
    public static IReadOnlyList<UixTextBlock> Merge(IEnumerable<UixTextBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        var result = new List<UixTextBlock>();
        foreach (UixTextBlock block in blocks)
        {
            if (string.IsNullOrEmpty(block.Text))
            {
                continue;
            }
            if (result.Count > 0 && result[^1].LineBreak == block.LineBreak
                && string.Equals(result[^1].FontFamily, block.FontFamily, StringComparison.OrdinalIgnoreCase))
            {
                result[^1] = result[^1] with { Text = result[^1].Text + "\n" + block.Text };
            }
            else
            {
                result.Add(block);
            }
        }
        return result;
    }
}

/// <summary>
/// A Cairo-baked text texture (white glyphs) that is tinted and positioned at render time, so text
/// colour can animate without re-rasterising. Owns its <see cref="LoadedTexture"/>.
/// </summary>
public sealed class UixTextTexture : IDisposable
{
    /// <summary>Box width used for "no wrapping" (Lineize always needs a box).</summary>
    private const double NoWrapWidthPx = 1_000_000;

    private readonly ICoreClientAPI capi;
    private LoadedTexture? texture;

    public UixTextTexture(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
    }

    /// <summary>The text last baked (for <see cref="GenerateRuns"/>, the concatenated runs).</summary>
    public string Text { get; private set; } = "";

    /// <summary>
    /// True when the texture was baked by <see cref="GenerateRuns"/> (mixed-size runs, e.g. small caps), false for
    /// <see cref="Generate"/>. Together with <see cref="Text"/> it identifies what is baked: the same characters
    /// render differently in the two modes.
    /// </summary>
    public bool IsMixedSize { get; private set; }

    /// <summary>
    /// <see cref="GenerateRuns"/> only: distance in render pixels from the texture's top to the shared baseline
    /// (pixel-snapped). 0 after <see cref="Generate"/> or when empty.
    /// </summary>
    public float Baseline { get; private set; }

    /// <summary>
    /// <see cref="GenerateRuns"/> only: cap height in render pixels of the full-size font (the ink height of "H"
    /// above the baseline, from Cairo's text extents), for optical centring of all-capital labels. The top of a
    /// full-size capital is at <see cref="Baseline"/> - CapHeight. 0 after <see cref="Generate"/> or when empty.
    /// </summary>
    public float CapHeight { get; private set; }

    /// <summary>Texture width in render pixels (0 when empty).</summary>
    public int Width => texture?.Width ?? 0;

    /// <summary>Texture height in render pixels (0 when empty).</summary>
    public int Height => texture?.Height ?? 0;

    public bool IsEmpty => texture is null || texture.TextureId == 0;

    /// <summary>
    /// Breaks <paramref name="text"/> into lines at <paramref name="maxWidthPx"/> render pixels (no wrapping
    /// when 0 or less; explicit line breaks always breaks) and computes the texture size. Cairo only, no GL:
    /// callable from any main-thread layout code (e.g. to pre-measure a card before composing).
    /// <paramref name="lineBreak"/>: where a line may wrap; Default is the loaded language's rule (text in another language names its own).
    /// </summary>
    public static UixTextMeasurement Measure(string? text, CairoFont font, int maxWidthPx = 0,
        EnumLinebreakBehavior lineBreak = EnumLinebreakBehavior.Default)
    {
        ArgumentNullException.ThrowIfNull(font);
        if (string.IsNullOrEmpty(text))
        {
            return UixTextMeasurement.Empty;
        }
        double boxWidth = maxWidthPx > 0 ? maxWidthPx : NoWrapWidthPx;
        // Without a width nothing wraps: vanilla then takes the text in one piece instead of measuring it again word by word (character by
        // character in Japanese and Korean). The lines are the same.
        EnumLinebreakBehavior wrap = maxWidthPx > 0 ? lineBreak : EnumLinebreakBehavior.None;
        TextLine[] lines = new TextDrawUtil().Lineize(font, text, boxWidth, wrap);
        if (maxWidthPx > 0 && lines.Any(l => l.Bounds.Width > boxWidth))
        {
            string broken = UixTextLayout.BreakBeforeWideWords(text, boxWidth, word => font.GetTextExtents(word).Width);
            lines = ReferenceEquals(broken, text) ? lines : new TextDrawUtil().Lineize(font, broken, boxWidth, lineBreak);
        }
        double extents = font.GetFontExtents().Height;
        double advance = UixTextLayout.LineAdvance(extents, font.LineHeightMultiplier);
        var widths = new double[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            widths[i] = lines[i].Bounds.Width;
        }
        return new UixTextMeasurement(
            lines,
            UixTextLayout.TextureWidth(widths),
            UixTextLayout.TextureHeight(lines.Length, advance, extents),
            UixTextLayout.LineTopOffset(advance, extents));
    }

    /// <summary>
    /// Rasterises text: a single line per explicit line, or wrapped at <paramref name="maxWidthPx"/>
    /// render pixels when given. The texture is sized to the measured lines (see <see cref="Measure"/>)
    /// and the lines are drawn exactly as measured. Vanilla's <c>GenTextTexture(text, font, maxWidth)</c>
    /// is deliberately NOT used: it sizes the texture to <c>(int)</c> of the ink width and then re-breaks
    /// the text at that width with a <c>&gt;=</c> test, so the last glyph or word of every short text
    /// wraps ("Button" / "s").
    /// Call from ComposeElements or another main-thread GUI callback.
    /// </summary>
    public void Generate(string text, CairoFont font, int maxWidthPx = 0, EnumLinebreakBehavior lineBreak = EnumLinebreakBehavior.Default)
    {
        ArgumentNullException.ThrowIfNull(font);
        Release();
        Text = text ?? "";
        IsMixedSize = false;
        UixTextMeasurement m = Measure(Text, font, maxWidthPx, lineBreak);
        if (m.Lines.Length == 0 || m.Width <= 0 || m.Height <= 0)
        {
            return;
        }

        var surface = new ImageSurface(Format.Argb32, m.Width, m.Height);
        var ctx = new Context(surface);
        try
        {
            UixArabicDrawing.OrderLines(font, Text, m.Lines, align: true);
            font.SetupContext(ctx);
            var util = new TextDrawUtil();
            foreach (TextLine line in m.Lines)
            {
                util.DrawTextLine(ctx, font, line.Text, line.Bounds.X, line.Bounds.Y + m.LineTopOffset);
            }
            var loaded = new LoadedTexture(capi);
            capi.Gui.LoadOrUpdateCairoTexture(surface, linearMag: false, ref loaded);
            texture = loaded;
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
    }

    /// <summary>
    /// Width in render pixels of one line of mixed-size runs: the sum of each run's advance, measured with
    /// <paramref name="smallFont"/> for runs flagged <c>Small</c> and <paramref name="font"/> otherwise. This is the
    /// pen distance <see cref="GenerateRuns"/> advances, so auto-sizing and the baked texture agree.
    /// Cairo only, no GL.
    /// </summary>
    public static double MeasureRuns(IReadOnlyList<(string Text, bool Small)> runs, CairoFont font, CairoFont smallFont)
    {
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(smallFont);
        double width = 0;
        foreach ((string runText, bool small) in runs)
        {
            if (!string.IsNullOrEmpty(runText))
            {
                width += (small ? smallFont : font).GetTextExtents(runText).XAdvance;
            }
        }
        return width;
    }

    /// <summary>
    /// Rasterises ONE line of mixed-size runs into a single texture (e.g. small caps: full-size capitals with
    /// smaller capitals between them). Each run is drawn with <paramref name="smallFont"/> when flagged
    /// <c>Small</c>, otherwise with <paramref name="font"/>, left to right on a shared baseline (the full-size
    /// font's ascent), advancing by the width <see cref="MeasureRuns"/> reports. The texture is as tall as a
    /// single <see cref="Generate"/> line of <paramref name="font"/>, so centring code is unchanged. No wrapping;
    /// line breaks are not interpreted. Sets <see cref="Text"/> to the concatenated runs,
    /// <see cref="IsMixedSize"/> to true, and <see cref="Baseline"/> / <see cref="CapHeight"/> (for cap-height
    /// centring). Call from ComposeElements or another main-thread GUI callback.
    /// </summary>
    public void GenerateRuns(IReadOnlyList<(string Text, bool Small)> runs, CairoFont font, CairoFont smallFont)
    {
        ArgumentNullException.ThrowIfNull(runs);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(smallFont);
        Release();
        Text = string.Concat(runs.Select(r => r.Text));
        IsMixedSize = true;
        if (Text.Length == 0)
        {
            return;
        }

        double extents = font.GetFontExtents().Height;
        double advance = UixTextLayout.LineAdvance(extents, font.LineHeightMultiplier);
        int width = UixTextLayout.TextureWidth(new[] { MeasureRuns(runs, font, smallFont) });
        int height = UixTextLayout.TextureHeight(1, advance, extents);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var surface = new ImageSurface(Format.Argb32, width, height);
        var ctx = new Context(surface);
        try
        {
            font.SetupContext(ctx);
            // Same baseline as TextDrawUtil.DrawTextLine for a single Generate line (pixel-snapped).
            double baseline = Math.Floor(UixTextLayout.LineTopOffset(advance, extents) + ctx.FontExtents.Ascent);
            // Cap height of the full-size font, while it is still the context's font (YBearing is negative upwards).
            Baseline = (float)baseline;
            CapHeight = (float)Math.Max(0, -ctx.TextExtents("H").YBearing);
            double x = 0;
            foreach ((string runText, bool small) in runs)
            {
                if (string.IsNullOrEmpty(runText))
                {
                    continue;
                }
                CairoFont runFont = small ? smallFont : font;
                runFont.SetupContext(ctx);
                ctx.MoveTo(x, baseline);
                ctx.ShowText(runText);
                x += runFont.GetTextExtents(runText).XAdvance;
            }
            var loaded = new LoadedTexture(capi);
            capi.Gui.LoadOrUpdateCairoTexture(surface, linearMag: false, ref loaded);
            texture = loaded;
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
    }

    /// <summary>
    /// Draws the texture with its top-left at (x, y) render pixels, tinted by <paramref name="color"/>. The position is
    /// rounded half up (<see cref="UixPixel.RoundHalfUp(float)"/>, STYLE-GUIDE R1 / R6, App. A D1), so a label moving with its
    /// frame by n whole pixels moves exactly n.
    /// </summary>
    public void Render(float x, float y, UixColor color, float z = UixZ.Base)
    {
        if (texture is null || texture.TextureId == 0 || color.A <= 0f)
        {
            return;
        }
        // Texture is premultiplied white, so a premultiplied tint gives the exact colour.
        UixColor p = color.Premultiplied();
        capi.Render.Render2DTexturePremultipliedAlpha(
            texture.TextureId,
            UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), texture.Width, texture.Height, z,
            new Vec4f(p.R, p.G, p.B, p.A));
    }

    /// <summary>
    /// Draws the texture scaled by <paramref name="scale"/> (e.g. a popover's open animation) with its
    /// top-left at (x, y) render pixels. Not pixel-snapped while scaled.
    /// </summary>
    public void RenderScaled(float x, float y, UixColor color, float z, float scale)
    {
        if (UixPixel.IsAtRest(scale))
        {
            Render(x, y, color, z);
            return;
        }
        if (texture is null || texture.TextureId == 0 || color.A <= 0f || scale <= 0.001f)
        {
            return;
        }
        UixColor p = color.Premultiplied();
        capi.Render.Render2DTexturePremultipliedAlpha(
            texture.TextureId, x, y, texture.Width * scale, texture.Height * scale, z,
            new Vec4f(p.R, p.G, p.B, p.A));
    }

    private void Release()
    {
        texture?.Dispose();
        texture = null;
        Baseline = 0f;
        CapHeight = 0f;
    }

    public void Dispose() => Release();
}

/// <summary>Result of <see cref="UixTextTexture.Measure"/>: the broken lines and the texture size in render pixels.</summary>
public readonly record struct UixTextMeasurement(TextLine[] Lines, int Width, int Height, double LineTopOffset)
{
    public static UixTextMeasurement Empty { get; } = new(Array.Empty<TextLine>(), 0, 0, 0);
}
