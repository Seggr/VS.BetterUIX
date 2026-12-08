using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// Motion demo of the token view: a pill track with a dot that travels to the other end with one duration
/// token and one easing token when <see cref="Toggle"/> is called (the playground's "Play all").
/// </summary>
internal sealed class ShowcaseMotionTrack : UixElement
{
    private const float Inset = 4f;
    private const float DotSize = 20f;

    private readonly AnimatedValue<float> position = AnimatedValue.Float(0f);
    private readonly UixDuration duration;
    private readonly bool emphasized;
    private bool far;

    public ShowcaseMotionTrack(ICoreClientAPI capi, ElementBounds bounds, UixDuration duration, bool emphasized)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.duration = duration;
        this.emphasized = emphasized;
    }

    /// <summary>Sends the dot to the other end.</summary>
    public void Toggle() => far = !far;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        position.AnimateTo(far ? 1f : 0f, motion.Seconds(duration),
            UixEasing.Resolve(emphasized ? motion.EasingEmphasized : motion.EasingStandard));
        position.Update(deltaTime);

        runtime.Shapes.Draw(UixShapeStyle.Solid(rect, theme.Colors.SurfaceRaised, rect.Height * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
        float dot = DotSize * scale;
        float travel = rect.Width - 2f * Inset * scale - dot;
        var dotRect = new UixRect(rect.X + Inset * scale + position.Value * travel, rect.CenterY - dot * 0.5f, dot, dot);
        UixVisual v = new UixVisual { Radius = DotSize * 0.5f, Elevation = 1f, Opacity = visual.Opacity }.WithFill(theme.Colors.Primary);
        runtime.Shapes.Draw(v.ToShapeStyle(dotRect, theme, scale), ZDepth);
    }
}

/// <summary>
/// An easing curve plot of the token view (the playground's 120 x 80 SVG): a dashed unit box and the curve
/// y = f(t), stroked with Cairo into a white texture once and tinted when drawn.
/// </summary>
internal sealed class ShowcaseEasingCurve : UixElement
{
    private const double Pad = 10;

    private readonly Func<float, float> easing;
    private readonly Func<UixColorTokens, UixColor> color;
    private LoadedTexture? frame;
    private LoadedTexture? curve;

    public ShowcaseEasingCurve(ICoreClientAPI capi, ElementBounds bounds, Func<float, float> easing, Func<UixColorTokens, UixColor> color)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.easing = easing ?? throw new ArgumentNullException(nameof(easing));
        this.color = color ?? throw new ArgumentNullException(nameof(color));
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        Release();
        double s = GuiScale;
        double w = Bounds.fixedWidth;
        double h = Bounds.fixedHeight;
        frame = Bake(w, h, ctx =>
        {
            // Snapped outline (R2, R3, R5): whole-pixel edges, stroke path inset by half the rounded width.
            double lw = UixPixel.Line(1f, (float)s);
            double inset = UixPixel.StrokeInset(lw);
            double left = UixPixel.RoundHalfUp(Pad * s);
            double right = UixPixel.RoundHalfUp((w - Pad) * s);
            double top = UixPixel.RoundHalfUp(Pad * s);
            double bottom = UixPixel.RoundHalfUp((h - Pad) * s);
            ctx.LineWidth = lw;
            ctx.SetDash(new[] { 2 * s, 3 * s }, 0);
            ctx.Rectangle(left + inset, top + inset, right - left - lw, bottom - top - lw);
            ctx.Stroke();
        });
        curve = Bake(w, h, ctx =>
        {
            ctx.LineWidth = UixPixel.Line(2f, (float)s);
            ctx.LineJoin = LineJoin.Round;
            ctx.LineCap = LineCap.Round;
            for (int i = 0; i <= 60; i++)
            {
                double t = i / 60.0;
                double x = (Pad + t * (w - 2 * Pad)) * s;
                double y = (h - Pad - easing((float)t) * (h - 2 * Pad)) * s;
                if (i == 0)
                {
                    ctx.MoveTo(x, y);
                }
                else
                {
                    ctx.LineTo(x, y);
                }
            }
            ctx.Stroke();
        });
    }

    private LoadedTexture Bake(double width, double height, Action<Context> draw)
    {
        int pw = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(width)));
        int ph = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(height)));
        var surface = new ImageSurface(Format.Argb32, pw, ph);
        var ctx = new Context(surface);
        try
        {
            ctx.Antialias = Antialias.Best;
            ctx.SetSourceRGBA(1, 1, 1, 1);
            draw(ctx);
            var loaded = new LoadedTexture(api);
            api.Gui.LoadOrUpdateCairoTexture(surface, linearMag: true, ref loaded);
            return loaded;
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixRect rect = LayoutRect;
        UixColorTokens c = runtime.Theme.Colors;
        Draw(frame, rect, c.Border.MultiplyAlpha(visual.Opacity));
        Draw(curve, rect, color(c).MultiplyAlpha(visual.Opacity));
    }

    private void Draw(LoadedTexture? texture, UixRect rect, UixColor tint)
    {
        if (texture is null || texture.TextureId == 0)
        {
            return;
        }
        UixColor p = tint.Premultiplied();
        api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, UixPixel.RoundHalfUp(rect.X), UixPixel.RoundHalfUp(rect.Y),
            texture.Width, texture.Height, ZDepth, new Vec4f(p.R, p.G, p.B, p.A));
    }

    private void Release()
    {
        frame?.Dispose();
        curve?.Dispose();
        frame = null;
        curve = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        Release();
    }
}
