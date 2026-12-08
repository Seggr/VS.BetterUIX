using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A progress bar (playground <c>.uix-progress</c>): an 8px (12px large) pill track in the raised surface
/// with a tone-coloured gradient bar. Determinate bars animate value changes (motion-slow, emphasized
/// easing); <see cref="Indeterminate"/> bars sweep a 40% bar across the track every 1.4 s. Height 0 = the
/// size token. Not interactive.
/// </summary>
public class UixProgress : UixElement
{
    private readonly AnimatedValue<float> fraction = AnimatedValue.Float(0f);
    private float value;
    private float min;
    private float max;
    private float time;
    private bool started;

    public UixProgress(ICoreClientAPI capi, ElementBounds bounds, float value = 0f, float min = 0f, float max = 100f,
        UixFeedbackTone tone = UixFeedbackTone.Info, bool large = false, bool indeterminate = false)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.min = min;
        this.max = max;
        this.value = value;
        Tone = tone;
        Large = large;
        Indeterminate = indeterminate;
    }

    public UixFeedbackTone Tone { get; set; }

    public bool Large { get; }

    /// <summary>Shows the sweeping indeterminate bar instead of the value.</summary>
    public bool Indeterminate { get; set; }

    /// <summary>The value (clamped to <see cref="Min"/>..<see cref="Max"/> when drawn); changes animate.</summary>
    public float Value
    {
        get => value;
        set => this.value = float.IsNaN(value) ? min : Math.Clamp(value, Math.Min(min, max), Math.Max(min, max));
    }

    public float Min => min;

    public float Max => max;

    /// <summary>Sets the range (the value is re-clamped).</summary>
    public void SetRange(float newMin, float newMax)
    {
        min = newMin;
        max = newMax;
        Value = value;
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = Large ? UixFeedbackStyles.ProgressHeightLg : UixFeedbackStyles.ProgressHeight;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        runtime.Shapes.Draw((UixFeedbackStyles.ResolvedProgressTrack(theme) with { Opacity = visual.Opacity }).ToShapeStyle(rect, theme, scale), ZDepth);

        UixVisual bar = UixFeedbackStyles.ResolvedProgressBar(theme, Tone) with { Opacity = visual.Opacity };
        if (Indeterminate)
        {
            // MO-01: continuous motion only while motion is on; otherwise the static partial bar.
            UixMotion continuous = theme.Motion;
            time = continuous.AdvanceContinuous(time, deltaTime);
            (float start, float end) = UixProgressLogic.IndeterminateSegment(time, continuous.ContinuousEnabled());
            if (end > start)
            {
                var segment = new UixRect(rect.X + rect.Width * start, rect.Y, rect.Width * (end - start), rect.Height);
                runtime.Shapes.Draw(bar.ToShapeStyle(segment, theme, scale), ZDepth);
            }
            return;
        }
        time = 0f;
        float target = UixProgressLogic.Fraction(value, min, max);
        if (!started)
        {
            fraction.SnapTo(target);
            started = true;
        }
        UixMotion motion = theme.Motion;
        fraction.AnimateTo(target, motion.Seconds(UixDuration.Slow), UixEasing.Resolve(motion.EasingEmphasized));
        fraction.Update(deltaTime);
        float width = rect.Width * Math.Clamp(fraction.Value, 0f, 1f);
        if (width > 0.5f)
        {
            runtime.Shapes.Draw(bar.ToShapeStyle(new UixRect(rect.X, rect.Y, width, rect.Height), theme, scale), ZDepth);
        }
    }
}

/// <summary>Spinner size (playground <c>.uix-spinner--sm</c> / default / <c>--lg</c>).</summary>
public enum UixSpinnerSize
{
    Sm,
    Md,
    Lg,
}

/// <summary>
/// A loading spinner (playground <c>.uix-spinner</c>): a faint ring (22%) with a quarter arc, stroke 3 in a
/// 24-unit view box, turning once every 0.8 s, primary coloured by default. Sizes 16 / 24 / 36. The baked
/// texture is rotated with the GUI model-view matrix. Width / height 0 = the size.
/// </summary>
public class UixSpinner : UixElement
{
    private const double ViewBox = 24.0;

    private readonly UixSpinnerSize size;
    private LoadedTexture? texture;
    private float time;

    public UixSpinner(ICoreClientAPI capi, ElementBounds bounds, UixSpinnerSize size = UixSpinnerSize.Md)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.size = size;
    }

    /// <summary>Colour override; null uses the primary colour.</summary>
    public UixColor? Color { get; set; }

    /// <summary>Edge length of a spinner size, unscaled.</summary>
    public static float SizeOf(UixSpinnerSize size) => size switch
    {
        UixSpinnerSize.Sm => 16f,
        UixSpinnerSize.Lg => 36f,
        _ => 24f,
    };

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = SizeOf(size);
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = SizeOf(size);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        texture?.Dispose();
        texture = null;
        int px = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(SizeOf(size))));
        var surface = new ImageSurface(Format.Argb32, px, px);
        var ctx = new Context(surface);
        try
        {
            ctx.Antialias = Antialias.Best;
            ctx.Scale(px / ViewBox, px / ViewBox);
            ctx.LineWidth = 3;
            ctx.LineCap = LineCap.Round;
            ctx.SetSourceRGBA(1, 1, 1, 0.22);
            ctx.NewSubPath();
            ctx.Arc(12, 12, 9, 0, 2 * Math.PI);
            ctx.Stroke();
            ctx.SetSourceRGBA(1, 1, 1, 1);
            // "M21 12a9 9 0 0 0-9-9": from the right, a quarter counter-clockwise to the top.
            ctx.NewSubPath();
            ctx.ArcNegative(12, 12, 9, 0, -Math.PI / 2);
            ctx.Stroke();
            var loaded = new LoadedTexture(api);
            api.Gui.LoadOrUpdateCairoTexture(surface, linearMag: true, ref loaded);
            texture = loaded;
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (texture is null || texture.TextureId == 0)
        {
            return;
        }
        // MO-01: turns only while continuous motion is on; otherwise the static ring segment (0 degrees).
        UixMotion motion = runtime.Theme.Motion;
        time = motion.AdvanceContinuous(time, deltaTime);
        float degrees = UixProgressLogic.SpinnerDegrees(time, motion.ContinuousEnabled());
        UixColor color = (Color ?? runtime.Theme.Colors.Primary).MultiplyAlpha(visual.Opacity);
        if (color.A <= 0f)
        {
            return;
        }
        UixRect rect = LayoutRect;
        float w = texture.Width;
        float h = texture.Height;
        UixColor p = color.Premultiplied();
        IRenderAPI render = api.Render;
        render.GlPushMatrix();
        try
        {
            render.GlTranslate(rect.CenterX, rect.CenterY, 0f);
            var tint = new Vec4f(p.R, p.G, p.B, p.A);
            if (UixSafeApi.GlRotate(render, degrees, 0f, 0f, 1f))
            {
                render.Render2DTexturePremultipliedAlpha(texture.TextureId, -w * 0.5f, -h * 0.5f, w, h, ZDepth, tint);
            }
            else
            {
                // No rotation (e.g. the main menu's render API): undo the translate and draw unrotated in place, which also holds where
                // GlTranslate itself is ignored (the menu resets its model-view matrix on every draw).
                render.GlTranslate(-rect.CenterX, -rect.CenterY, 0f);
                render.Render2DTexturePremultipliedAlpha(texture.TextureId, rect.CenterX - w * 0.5f, rect.CenterY - h * 0.5f, w, h, ZDepth, tint);
            }
        }
        finally
        {
            render.GlPopMatrix();
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        texture?.Dispose();
        texture = null;
    }
}

/// <summary>
/// A skeleton loading placeholder (playground <c>.uix-skeleton</c>): a raised-surface block (radius sm, or a
/// circle) with a soft highlight band sweeping across every 1.6 s (ease-in-out). Height 0 = 14px. A circle
/// pulses where the band passes its centre instead of drawing the band (the scissor clip is rectangular).
/// </summary>
public class UixSkeleton : UixElement
{
    private float time;

    public UixSkeleton(ICoreClientAPI capi, ElementBounds bounds, bool circle = false)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        Circle = circle;
    }

    public bool Circle { get; }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixFeedbackStyles.SkeletonHeight;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        UixVisual block = UixFeedbackStyles.ResolvedSkeleton(theme) with { Opacity = visual.Opacity };
        if (Circle)
        {
            block = block with { Radius = theme.Radii.Full };
        }
        runtime.Shapes.Draw(block.ToShapeStyle(rect, theme, scale), ZDepth);

        // MO-01: the band sweeps only while continuous motion is on; otherwise the flat skeleton.
        time = theme.Motion.AdvanceContinuous(time, deltaTime);
        if (UixProgressLogic.ShimmerBand(time, theme.Motion.ContinuousEnabled()) is not (float start, float end))
        {
            return;
        }
        UixColor shimmer = UixFeedbackStyles.ShimmerColor(theme);
        if (Circle)
        {
            // Peak where the band's centre crosses the circle's centre.
            float mid = (start + end) * 0.5f;
            float strength = Math.Clamp(1f - MathF.Abs(0.5f - mid) / (UixProgressLogic.ShimmerWidth * 0.5f), 0f, 1f);
            if (strength > 0.001f)
            {
                // Built unsnapped on purpose (not UixShapeStyle.Solid, which edge-snaps): the shimmer is a continuous animation.
                UixColor band = shimmer.MultiplyAlpha(strength);
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = rect,
                    Radii = UixCornerRadii.All(rect.Width * 0.5f),
                    FillFrom = band,
                    FillTo = band,
                    Opacity = visual.Opacity,
                }, ZDepth);
            }
            return;
        }
        float x0 = rect.X + rect.Width * start;
        float x1 = rect.X + rect.Width * end;
        float xm = (x0 + x1) * 0.5f;
        if (x1 <= rect.X || x0 >= rect.Right)
        {
            return;
        }
        UixScissor.Push(api, rect);
        try
        {
            UixColor clear = shimmer.WithAlpha(0f);
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = new UixRect(x0, rect.Y, xm - x0, rect.Height),
                FillFrom = clear,
                FillTo = shimmer,
                GradientAngleDegrees = 90f,
                Opacity = visual.Opacity,
            }, ZDepth);
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = new UixRect(xm, rect.Y, x1 - xm, rect.Height),
                FillFrom = shimmer,
                FillTo = clear,
                GradientAngleDegrees = 90f,
                Opacity = visual.Opacity,
            }, ZDepth);
        }
        finally
        {
            UixScissor.Pop(api);
        }
    }
}
