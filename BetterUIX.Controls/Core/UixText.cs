using System;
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

    public string Text { get; private set; } = "";

    /// <summary>Texture width in render pixels (0 when empty).</summary>
    public int Width => texture?.Width ?? 0;

    /// <summary>Texture height in render pixels (0 when empty).</summary>
    public int Height => texture?.Height ?? 0;

    public bool IsEmpty => texture is null || texture.TextureId == 0;

    /// <summary>
    /// Breaks <paramref name="text"/> into lines at <paramref name="maxWidthPx"/> render pixels (no wrapping
    /// when 0 or less; explicit line breaks always breaks) and computes the texture size. Cairo only, no GL:
    /// callable from any main-thread layout code (e.g. to pre-measure a card before composing).
    /// </summary>
    public static UixTextMeasurement Measure(string? text, CairoFont font, int maxWidthPx = 0)
    {
        ArgumentNullException.ThrowIfNull(font);
        if (string.IsNullOrEmpty(text))
        {
            return UixTextMeasurement.Empty;
        }
        double boxWidth = maxWidthPx > 0 ? maxWidthPx : NoWrapWidthPx;
        TextLine[] lines = new TextDrawUtil().Lineize(font, text, boxWidth);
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
    public void Generate(string text, CairoFont font, int maxWidthPx = 0)
    {
        ArgumentNullException.ThrowIfNull(font);
        Release();
        Text = text ?? "";
        UixTextMeasurement m = Measure(Text, font, maxWidthPx);
        if (m.Lines.Length == 0 || m.Width <= 0 || m.Height <= 0)
        {
            return;
        }

        var surface = new ImageSurface(Format.Argb32, m.Width, m.Height);
        var ctx = new Context(surface);
        try
        {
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

    /// <summary>Draws the texture with its top-left at (x, y) render pixels, tinted by <paramref name="color"/>.</summary>
    public void Render(float x, float y, UixColor color, float z = 50f)
    {
        if (texture is null || texture.TextureId == 0 || color.A <= 0f)
        {
            return;
        }
        // Texture is premultiplied white, so a premultiplied tint gives the exact colour.
        UixColor p = color.Premultiplied();
        capi.Render.Render2DTexturePremultipliedAlpha(
            texture.TextureId,
            MathF.Round(x), MathF.Round(y), texture.Width, texture.Height, z,
            new Vec4f(p.R, p.G, p.B, p.A));
    }

    /// <summary>
    /// Draws the texture scaled by <paramref name="scale"/> (e.g. a popover's open animation) with its
    /// top-left at (x, y) render pixels. Not pixel-snapped while scaled.
    /// </summary>
    public void RenderScaled(float x, float y, UixColor color, float z, float scale)
    {
        if (MathF.Abs(scale - 1f) < 0.0005f)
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
    }

    public void Dispose() => Release();
}

/// <summary>Result of <see cref="UixTextTexture.Measure"/>: the broken lines and the texture size in render pixels.</summary>
public readonly record struct UixTextMeasurement(TextLine[] Lines, int Width, int Height, double LineTopOffset)
{
    public static UixTextMeasurement Empty { get; } = new(Array.Empty<TextLine>(), 0, 0, 0);
}
