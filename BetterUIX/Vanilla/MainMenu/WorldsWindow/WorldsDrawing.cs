using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// A glyph of the Worlds window: a playground icon (<see cref="UixIcon"/>) or one of the window's own stroke glyphs that the shared
/// icon set lacks (<see cref="WorldsGlyphs"/>: the playground mock's local GLYPHS, same 24-unit stroke style).
/// </summary>
internal readonly record struct WorldsGlyph(UixIcon? Icon, string? Body, bool Fill = false)
{
    public static WorldsGlyph Of(UixIcon icon) => new(icon, null);
}

/// <summary>The Worlds window's own glyph bodies (copied from <c>playground/js/views/mainmenu-worlds.js</c> GLYPHS).</summary>
internal static class WorldsGlyphs
{
    public static readonly WorldsGlyph Lock = new(null, """<rect x="5" y="10.5" width="14" height="9.5" rx="2"/><path d="M8 10.5V8a4 4 0 0 1 8 0v2.5"/>""");
    public static readonly WorldsGlyph Globe = new(null, """<circle cx="12" cy="12" r="8.5"/><path d="M3.5 12h17M12 3.5c2.6 2.4 3.8 5.3 3.8 8.5s-1.2 6.1-3.8 8.5c-2.6-2.4-3.8-5.3-3.8-8.5S9.4 5.9 12 3.5z"/>""");
    public static readonly WorldsGlyph Server = new(null, """<rect x="4" y="4.5" width="16" height="6" rx="1.5"/><rect x="4" y="13.5" width="16" height="6" rx="1.5"/><path d="M7.5 7.5h.01M7.5 16.5h.01"/>""");
    public static readonly WorldsGlyph Users = new(null, """<circle cx="9" cy="8.5" r="3.2"/><path d="M3.5 19c.6-3.2 2.8-5 5.5-5s4.9 1.8 5.5 5"/><path d="M15.5 5.6a3 3 0 0 1 0 5.8M17.5 14.3c1.6.6 2.7 2.2 3 4.7"/>""");
    public static readonly WorldsGlyph Play = new(null, """<path d="M8 5.5v13l10.5-6.5z"/>""", Fill: true);
    public static readonly WorldsGlyph WifiOff = new(null, """<path d="M3.5 3.5l17 17M8.5 16.2a5 5 0 0 1 7 0M5.2 12.8a9.5 9.5 0 0 1 4.3-2.3M14.6 10.6a9.5 9.5 0 0 1 4.2 2.2M2 9.4a14 14 0 0 1 4.3-2.7M11 5.6a14 14 0 0 1 11 3.8M12 19.5h.01"/>""");
    public static readonly WorldsGlyph Plug = new(null, """<path d="M9 3.5v5M15 3.5v5M6.5 8.5h11v3a5.5 5.5 0 0 1-11 0zM12 17v3.5"/>""");
    public static readonly WorldsGlyph Puzzle = new(null, """<path d="M9 4.5h4v2a1.5 1.5 0 0 0 3 0v-2h3.5V9h-2a1.5 1.5 0 0 0 0 3h2v7.5H15v-2a1.5 1.5 0 0 0-3 0v2H4.5V15h2a1.5 1.5 0 0 0 0-3h-2V4.5z"/>""");

    /// <summary>The row icon of a playstyle code (in game: survival, exploration, homosapiens, creative; else the map).</summary>
    public static WorldsGlyph Playstyle(string? code) => (code ?? "").ToLowerInvariant() switch
    {
        "surviveandbuild" or "survival" => WorldsGlyph.Of(UixIcon.Pickaxe),
        "exploration" => WorldsGlyph.Of(UixIcon.Compass),
        "wildernesssurvival" or "homosapiens" => WorldsGlyph.Of(UixIcon.Leaf),
        "creativebuilding" or "creative" => WorldsGlyph.Of(UixIcon.Hammer),
        _ => WorldsGlyph.Of(UixIcon.Map),
    };
}

/// <summary>
/// Cache of Cairo-baked white glyph textures (tinted at render time, like <see cref="UixIconTexture"/>), keyed by glyph and
/// unscaled size. Owned by one element; dispose with it. Generate on the main thread.
/// </summary>
internal sealed class WorldsGlyphCache : IDisposable
{
    private readonly ICoreClientAPI capi;
    private readonly Dictionary<(WorldsGlyph, float), LoadedTexture> textures = new();
    private readonly Dictionary<(UixIcon, float), UixIconTexture> icons = new();

    public WorldsGlyphCache(ICoreClientAPI capi)
    {
        this.capi = capi;
    }

    /// <summary>Draws <paramref name="glyph"/> at <paramref name="size"/> (unscaled) centred on (cx, cy) render pixels, tinted.</summary>
    public void Draw(WorldsGlyph glyph, float size, float cx, float cy, UixColor color, float z)
    {
        if (color.A <= 0f)
        {
            return;
        }
        if (glyph.Icon is { } icon && glyph.Body is null)
        {
            if (!icons.TryGetValue((icon, size), out UixIconTexture? texture))
            {
                texture = new UixIconTexture(capi);
                texture.Generate(icon, size);
                icons[(icon, size)] = texture;
            }
            texture.RenderCentered(cx, cy, color, z);
            return;
        }
        if (!textures.TryGetValue((glyph, size), out LoadedTexture? loaded))
        {
            loaded = Bake(glyph, size);
            textures[(glyph, size)] = loaded;
        }
        if (loaded.TextureId == 0)
        {
            return;
        }
        UixColor p = color.Premultiplied();
        capi.Render.Render2DTexturePremultipliedAlpha(loaded.TextureId, cx - loaded.Width * 0.5f, cy - loaded.Height * 0.5f,
            loaded.Width, loaded.Height, z, new Vec4f(p.R, p.G, p.B, p.A));
    }

    private LoadedTexture Bake(WorldsGlyph glyph, float size)
    {
        int px = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(size)));
        var surface = new ImageSurface(Format.Argb32, px, px);
        var ctx = new Context(surface);
        var loaded = new LoadedTexture(capi);
        try
        {
            ctx.Antialias = Antialias.Best;
            ctx.Scale(px / 24.0, px / 24.0);
            ctx.LineCap = LineCap.Round;
            ctx.LineJoin = LineJoin.Round;
            ctx.SetSourceRGBA(1, 1, 1, 1);
            ctx.LineWidth = UixIconScale.ViewBoxStroke(2.0, px); // R3 stroke (TY-09)
            foreach (UixPathCommand c in UixSvgPath.ParseIcon(glyph.Body ?? ""))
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
            if (glyph.Fill)
            {
                ctx.FillPreserve();
            }
            ctx.Stroke();
            capi.Gui.LoadOrUpdateCairoTexture(surface, linearMag: true, ref loaded);
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
        return loaded;
    }

    public void Dispose()
    {
        foreach (LoadedTexture t in textures.Values)
        {
            t.Dispose();
        }
        textures.Clear();
        foreach (UixIconTexture t in icons.Values)
        {
            t.Dispose();
        }
        icons.Clear();
    }
}

/// <summary>A compact row badge (<see cref="UixWorldsBadgeLayout"/>, playground <c>WORLDS_BADGE</c>): an optional glyph and / or text on a <c>badge.*</c> class.</summary>
internal sealed class WorldsBadge : IDisposable
{
    public const float Height = UixWorldsBadgeLayout.Height;
    public const float PaddingX = UixWorldsBadgeLayout.PaddingX;
    public const float GlyphSize = UixWorldsBadgeLayout.GlyphSize; // icon scale (TY-09; was 11)
    public const float GlyphGap = UixWorldsBadgeLayout.GlyphGap;

    private readonly UixTextTexture text;

    public WorldsBadge(ICoreClientAPI capi, string? label, UixBadgeVariant variant, WorldsGlyph? glyph, string? tooltip = null)
    {
        text = new UixTextTexture(capi);
        Label = label ?? "";
        Variant = variant;
        Glyph = glyph;
        Tooltip = tooltip;
    }

    public string Label { get; }

    public UixBadgeVariant Variant { get; }

    public WorldsGlyph? Glyph { get; }

    public string? Tooltip { get; }

    public void Generate(UixTheme theme)
    {
        if (Label.Length > 0)
        {
            // xs token (13; was a literal 11 below the floor, TY-02 / D5).
            text.Generate(Label, UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight));
        }
    }

    /// <summary>Width in render pixels.</summary>
    public float Width(float scale)
    {
        float w = 2f * PaddingX * scale;
        if (Glyph is not null)
        {
            w += GlyphSize * scale;
        }
        if (!text.IsEmpty)
        {
            w += text.Width + (Glyph is not null ? GlyphGap * scale : 0f);
        }
        return w;
    }

    public void Draw(UixRuntime runtime, WorldsGlyphCache glyphs, float x, float centerY, float opacity, float z)
    {
        UixTheme theme = runtime.Theme;
        float scale = MainMenuUi.GuiScale;
        float h = Height * scale;
        var rect = new UixRect(UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(centerY - h * 0.5f), Width(scale), h);
        UixVisual v = UixStyleRegistry.Resolve(UixFeedbackStyles.BadgeClass(Variant), theme).Normal;
        runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale) with { Opacity = v.Opacity * opacity }, z);
        UixColor color = v.TextColor.MultiplyAlpha(opacity * Math.Clamp(v.Opacity, 0f, 1f));
        float cx = rect.X + PaddingX * scale;
        if (Glyph is { } g)
        {
            glyphs.Draw(g, GlyphSize, cx + GlyphSize * scale * 0.5f, rect.CenterY, color, z);
            cx += (GlyphSize + GlyphGap) * scale;
        }
        if (!text.IsEmpty)
        {
            text.Render(cx, UixPixel.RoundHalfUp(rect.CenterY - text.Height * 0.5f), color, z);
        }
    }

    public void Dispose() => text.Dispose();
}

/// <summary>Fonts of the Worlds window (theme typography; heading weight for names, like the playground).</summary>
internal static class WorldsFonts
{
    public static CairoFont Name(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.HeadingWeight);

    public static CairoFont Body(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    public static CairoFont Small(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight);

    public static CairoFont Title(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight);

    public static CairoFont Tab(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    public static string Fit(string text, CairoFont font, float maxWidthPx)
        => UixTextFit.Truncate(text, Math.Max(0f, maxWidthPx), s => (float)UixTextTexture.Measure(s, font).Width);
}
