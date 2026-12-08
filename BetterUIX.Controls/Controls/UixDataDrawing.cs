using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A Cairo-baked checkerboard (white / #c8c8c8, 5px cells) clipped to a rounded rectangle: the backdrop
/// that makes translucent colours visible (colour picker alpha bar and preview, token swatches). The SDF
/// shader only draws flat fills and two-stop gradients, so the pattern is a texture. Owns its texture;
/// generate from a main-thread GUI callback (ComposeElements).
/// </summary>
public sealed class UixCheckerTexture : IDisposable
{
    private readonly ICoreClientAPI capi;
    private LoadedTexture? texture;

    public UixCheckerTexture(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
    }

    public bool IsEmpty => texture is null || texture.TextureId == 0;

    /// <summary>Bakes a checker of unscaled <paramref name="width"/> x <paramref name="height"/> with corner <paramref name="radius"/>.</summary>
    public void Generate(float width, float height, float radius, float cell = UixDataMetrics.CheckerCell)
    {
        Release();
        int w = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(width)));
        int h = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(height)));
        double r = Math.Min(GuiElement.scaled(radius), Math.Min(w, h) * 0.5);
        double c = Math.Max(1.0, GuiElement.scaled(cell));
        var surface = new ImageSurface(Format.Argb32, w, h);
        var ctx = new Context(surface);
        try
        {
            ctx.Antialias = Antialias.Best;
            RoundedRect(ctx, 0, 0, w, h, r);
            ctx.Clip();
            UixColor light = UixDataStyles.CheckerLight;
            UixColor dark = UixDataStyles.CheckerDark;
            ctx.SetSourceRGBA(light.R, light.G, light.B, 1);
            ctx.Paint();
            ctx.SetSourceRGBA(dark.R, dark.G, dark.B, 1);
            for (int row = 0; row * c < h; row++)
            {
                for (int col = (row % 2); col * c < w; col += 2)
                {
                    ctx.Rectangle(col * c, row * c, c, c);
                }
            }
            ctx.Fill();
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

    /// <summary>Draws the checker with its top-left at (x, y) render pixels.</summary>
    public void Render(float x, float y, float opacity, float z)
    {
        if (texture is null || texture.TextureId == 0 || opacity <= 0.001f)
        {
            return;
        }
        float a = Math.Clamp(opacity, 0f, 1f);
        capi.Render.Render2DTexturePremultipliedAlpha(
            texture.TextureId, UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), texture.Width, texture.Height, z, new Vec4f(a, a, a, a));
    }

    /// <summary>Appends a rounded rectangle path.</summary>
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

    private void Release()
    {
        texture?.Dispose();
        texture = null;
    }

    public void Dispose() => Release();
}

/// <summary>
/// A badge drawn inside another control (list rows, table cells): the <see cref="UixBadge"/> look without
/// being an element. Owns its text texture.
/// </summary>
public sealed class UixInlineBadge : IDisposable
{
    private readonly UixTextTexture label;

    public UixInlineBadge(ICoreClientAPI capi)
    {
        label = new UixTextTexture(capi);
    }

    private string styleClass = UixFeedbackStyles.BadgeClass(UixBadgeVariant.Outline);

    public UixBadgeVariant Variant { get; private set; } = UixBadgeVariant.Outline;

    public string Text => label.Text;

    public bool IsEmpty => label.IsEmpty;

    /// <summary>Generates the label. Main thread.</summary>
    public void Generate(string text, UixBadgeVariant variant, UixTheme theme)
    {
        Variant = variant;
        styleClass = UixFeedbackStyles.BadgeClass(variant);
        label.Generate(text ?? "", UixBadge.Font(theme));
    }

    /// <summary>Width in render pixels (padding included).</summary>
    public float Width(UixTheme theme, float scale) => label.Width + 2f * theme.Spacing.Get(2) * scale;

    /// <summary>Height in render pixels.</summary>
    public static float Height(float scale) => UixFeedbackStyles.BadgeHeight * scale;

    /// <summary>Draws the badge with its left edge at <paramref name="x"/>, vertically centred on <paramref name="centerY"/>.</summary>
    public void Render(UixRuntime runtime, float x, float centerY, float opacity, float z)
    {
        if (label.IsEmpty)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = RuntimeEnvScale;
        float h = Height(scale);
        var rect = new UixRect(UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(centerY - h * 0.5f), Width(theme, scale), h);
        // The registered badge class (cached per theme; honours restyled badge classes).
        UixVisual v = UixStyleRegistry.Resolve(styleClass, theme).Normal;
        runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale) with { Opacity = v.Opacity * opacity }, z);
        label.Render(rect.X + theme.Spacing.Get(2) * scale, rect.CenterY - label.Height * 0.5f, v.TextColor.MultiplyAlpha(opacity), z);
    }

    private static float RuntimeEnvScale => UixPixel.SafeScale(Vintagestory.API.Config.RuntimeEnv.GUIScale);

    public void Dispose() => label.Dispose();
}

/// <summary>
/// A display-only box (playground token samples): a colour swatch, a radius or an elevation sample. Draws a
/// checkerboard under translucent colours. <see cref="Color"/> and <see cref="Elevation"/> can change at
/// runtime (the fractional-elevation demo). Not interactive.
/// </summary>
public class UixSwatch : UixElement
{
    private readonly UixCheckerTexture checker;
    private UixColor color;
    private bool composed;

    public UixSwatch(ICoreClientAPI capi, ElementBounds bounds, UixColor color, float radius, UixColor? borderColor = null,
        float borderWidth = 0f, float elevation = 0f)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.color = color;
        Radius = radius;
        BorderColor = borderColor ?? UixColor.Transparent;
        BorderWidth = borderWidth;
        Elevation = elevation;
        checker = new UixCheckerTexture(capi);
    }

    /// <summary>The fill colour (straight alpha). A translucent colour shows the checkerboard beneath.</summary>
    public UixColor Color
    {
        get => color;
        set => color = value;
    }

    /// <summary>Unscaled corner radius.</summary>
    public float Radius { get; }

    public UixColor BorderColor { get; set; }

    public float BorderWidth { get; set; }

    /// <summary>Elevation level (fractional levels interpolate the theme's shadows).</summary>
    public float Elevation { get; set; }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        composed = true;
        checker.Generate((float)Bounds.fixedWidth, (float)Bounds.fixedHeight, Radius);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixRect rect = LayoutRect;
        if (composed && color.A < 0.999f)
        {
            checker.Render(rect.X, rect.Y, visual.Opacity, ZDepth);
        }
        var v = new UixVisual
        {
            BorderColor = BorderColor,
            BorderWidth = BorderWidth,
            Radius = Radius,
            Elevation = Elevation,
            Opacity = visual.Opacity,
        }.WithFill(color);
        DrawShape(runtime, v);
    }

    public override void Dispose()
    {
        base.Dispose();
        checker.Dispose();
    }
}
