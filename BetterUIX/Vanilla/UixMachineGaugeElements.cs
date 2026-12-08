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

namespace BetterUIX.Vanilla;

/// <summary>What a <see cref="UixMachineSymbols"/> gauge draws.</summary>
internal enum UixMachineGaugeKind
{
    /// <summary>A pill progress track with a chevron head (quern grinding, firepit cooking).</summary>
    ProgressArrow,

    /// <summary>A flame icon above a fuel bar (firepit fuel).</summary>
    Flame,

    /// <summary>
    /// A static down arrow (the progress arrow's pill track + chevron head, turned down, in the muted text colour); the
    /// value is ignored (survival inventory: crafting grid → output slot).
    /// </summary>
    CraftingArrow,
}

/// <summary>
/// One gauge of a <see cref="UixMachineSymbols"/> element: where it is (unscaled, relative to the element's bounds) and
/// where its 0..1 value comes from. The source is sampled only when vanilla asks the element to redraw (compose and
/// <c>GuiElementCustomDraw.Redraw()</c>), so values change at vanilla's cadence; the drawn value then animates there.
/// </summary>
internal sealed class UixMachineGauge
{
    public UixMachineGauge(UixMachineGaugeKind kind, UixRect rect, Func<float> source)
    {
        Kind = kind;
        Rect = rect;
        Source = source ?? throw new ArgumentNullException(nameof(source));
    }

    public UixMachineGaugeKind Kind { get; }

    public UixRect Rect { get; }

    public Func<float> Source { get; }

    internal AnimatedValue<float> Value { get; } = AnimatedValue.Float(0f);

    internal bool Sampled { get; set; }
}

/// <summary>
/// The themed counterpart of vanilla's <c>"symbolDrawer"</c> custom draw (quern arrow; firepit flame + arrow). It IS a
/// <see cref="GuiElementCustomDraw"/>, so vanilla's <c>GetCustomDraw("symbolDrawer").Redraw()</c> keeps working: a redraw
/// (and every compose / <c>ReCompose</c>) samples the gauge sources instead of painting with Cairo, and
/// <see cref="RenderInteractiveElements"/> draws the gauges with the SDF renderer, animating towards the last sample
/// (<see cref="UixMachineGauges.SmoothSeconds"/>; big jumps snap). Draws nothing without a BetterUIX runtime.
/// </summary>
internal sealed class UixMachineSymbols : GuiElementCustomDraw
{
    private static readonly Func<float, float> Linear = static t => t;

    private readonly IReadOnlyList<UixMachineGauge> gauges;
    private readonly Action<Exception> logFailure;
    private readonly UixIconTexture chevron;
    private readonly UixIconTexture flame;
    private readonly UixIconTexture chevronDown;
    private bool loggedSampleFailure;

    private UixMachineSymbols(ICoreClientAPI capi, ElementBounds bounds, Sampler sampler, IReadOnlyList<UixMachineGauge> gauges,
        Action<Exception> logFailure)
        : base(capi, bounds, sampler.Draw, interactive: false)
    {
        this.gauges = gauges;
        this.logFailure = logFailure;
        chevron = new UixIconTexture(capi);
        flame = new UixIconTexture(capi);
        chevronDown = new UixIconTexture(capi);
        sampler.Owner = this;
    }

    public static UixMachineSymbols Create(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixMachineGauge> gauges,
        Action<Exception> logFailure)
    {
        ArgumentNullException.ThrowIfNull(gauges);
        ArgumentNullException.ThrowIfNull(logFailure);
        return new UixMachineSymbols(capi, bounds, new Sampler(), gauges, logFailure);
    }

    public IReadOnlyList<UixMachineGauge> Gauges => gauges;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Base: CalcWorldBounds + the draw delegate (= Sample) on the static surface, which it leaves untouched.
        base.ComposeElements(ctxStatic, surfaceStatic);
        chevron.Generate(UixIcon.ChevronRight, UixMachineDialogLayout.ArrowHeadSize, 3.0);
        flame.Generate(UixIcon.Flame, UixMachineDialogLayout.FlameIconSize);
        foreach (UixMachineGauge gauge in gauges)
        {
            if (gauge.Kind == UixMachineGaugeKind.CraftingArrow)
            {
                chevronDown.Generate(UixIcon.ChevronDown, UixMachineDialogLayout.ArrowHeadSize, 3.0);
                break;
            }
        }
    }

    /// <summary>Reads every gauge source (vanilla redraw cadence); a failing source keeps its previous value (logged once).</summary>
    private void Sample()
    {
        foreach (UixMachineGauge gauge in gauges)
        {
            float target;
            try
            {
                target = Math.Clamp(gauge.Source(), 0f, 1f);
                if (float.IsNaN(target))
                {
                    target = 0f;
                }
            }
            catch (Exception ex)
            {
                if (!loggedSampleFailure)
                {
                    loggedSampleFailure = true;
                    logFailure(ex);
                }
                continue;
            }
            if (!gauge.Sampled || UixMachineGauges.IsJump(gauge.Value.Value, target))
            {
                gauge.Value.SnapTo(target);
                gauge.Sampled = true;
            }
            else
            {
                // MO-01 (STYLE-GUIDE 12): the literal smoothing time obeys motion.enabled (snaps when off).
                float smooth = UixRuntime.Current?.Theme.Motion.Gate(UixMachineGauges.SmoothSeconds) ?? UixMachineGauges.SmoothSeconds;
                gauge.Value.AnimateTo(target, smooth, Linear);
            }
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float ox = (float)Bounds.renderX;
        float oy = (float)Bounds.renderY;
        foreach (UixMachineGauge gauge in gauges)
        {
            gauge.Value.Update(deltaTime);
            float value = Math.Clamp(gauge.Value.Value, 0f, 1f);
            switch (gauge.Kind)
            {
                case UixMachineGaugeKind.ProgressArrow:
                    RenderArrow(runtime, theme, chevron, gauge.Rect, value, ox, oy, scale, UixZ.Base);
                    break;
                case UixMachineGaugeKind.Flame:
                    RenderFlame(runtime, theme, flame, gauge.Rect, value, ox, oy, scale, UixZ.Base);
                    break;
                case UixMachineGaugeKind.CraftingArrow:
                    RenderCraftingArrow(runtime, theme, chevronDown, gauge.Rect, ox, oy, scale, UixZ.Base);
                    break;
            }
        }
    }

    /// <summary>
    /// Draws a progress arrow gauge (<paramref name="rect"/> unscaled, relative to the render origin
    /// <paramref name="ox"/>, <paramref name="oy"/>); <paramref name="chevron"/> = the generated head icon. Also used by the
    /// showcase's window previews.
    /// </summary>
    internal static void RenderArrow(UixRuntime runtime, UixTheme theme, UixIconTexture chevron, UixRect rect, float value, float ox, float oy,
        float scale, float z)
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(rect);
        UixRect track = UixMachineDialogLayout.ToRender(g.Track, ox, oy, scale);
        runtime.Shapes.Draw(UixFeedbackStyles.ResolvedProgressTrack(theme).ToShapeStyle(track, theme, scale), z);
        float fill = track.Width * value;
        if (fill > 0.5f)
        {
            runtime.Shapes.Draw(UixFeedbackStyles.ResolvedProgressBar(theme, UixFeedbackTone.Success)
                .ToShapeStyle(track with { Width = fill }, theme, scale), z);
        }
        UixRect head = UixMachineDialogLayout.ToRender(g.Head, ox, oy, scale);
        UixColor headColor = UixColor.Lerp(theme.Colors.TextMuted, theme.Colors.Success, value);
        chevron.RenderCentered(head.CenterX, head.CenterY, headColor, z);
    }

    /// <summary>
    /// Draws the static crafting arrow (see <see cref="RenderArrow"/>; geometry <see cref="UixInventoryDialogLayout.DownArrow"/>):
    /// a solid pill track and the chevron head (<paramref name="chevronDown"/>), both in the muted text colour. Also used by
    /// the showcase's window previews.
    /// </summary>
    internal static void RenderCraftingArrow(UixRuntime runtime, UixTheme theme, UixIconTexture chevronDown, UixRect rect, float ox, float oy,
        float scale, float z)
    {
        UixProgressArrowGeometry g = UixInventoryDialogLayout.DownArrow(rect);
        UixColor color = theme.Colors.TextMuted;
        UixRect track = UixMachineDialogLayout.ToRender(g.Track, ox, oy, scale);
        if (track.Height > 0.5f)
        {
            UixVisual pill = new UixVisual { Radius = theme.Radii.Full }.WithFill(color);
            runtime.Shapes.Draw(pill.ToShapeStyle(track, theme, scale), z);
        }
        UixRect head = UixMachineDialogLayout.ToRender(g.Head, ox, oy, scale);
        chevronDown.RenderCentered(head.CenterX, head.CenterY, color, z);
    }

    /// <summary>Draws a flame + fuel bar gauge (see <see cref="RenderArrow"/>); <paramref name="flame"/> = the generated flame icon.</summary>
    internal static void RenderFlame(UixRuntime runtime, UixTheme theme, UixIconTexture flame, UixRect rect, float value, float ox, float oy,
        float scale, float z)
    {
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(rect);
        UixColorTokens c = theme.Colors;
        if (g.IconSize > 0f)
        {
            UixColor color = UixWindowPartStyles.FlameColor(theme, value); // gauge.flame (CL-03)
            float iconScale = g.IconSize / UixMachineDialogLayout.FlameIconSize;
            flame.RenderCentered(ox + g.IconCenterX * scale, oy + g.IconCenterY * scale, color, z, iconScale);
        }
        UixRect bar = UixMachineDialogLayout.ToRender(g.Bar, ox, oy, scale);
        runtime.Shapes.Draw(UixFeedbackStyles.ResolvedProgressTrack(theme).ToShapeStyle(bar, theme, scale), z);
        float fill = bar.Width * value;
        if (fill > 0.5f)
        {
            UixVisual fuel = UixStyleRegistry.Resolve(UixWindowPartStyles.FuelClass, theme).Normal; // gauge.fuel (CL-03)
            runtime.Shapes.Draw(fuel.ToShapeStyle(bar with { Width = fill }, theme, scale), z);
        }
    }

    public override void Dispose()
    {
        chevron.Dispose();
        flame.Dispose();
        chevronDown.Dispose();
        base.Dispose();
    }

    /// <summary>The draw delegate handed to the base class before <c>this</c> exists.</summary>
    private sealed class Sampler
    {
        public UixMachineSymbols? Owner { get; set; }

        public void Draw(Context ctx, ImageSurface surface, ElementBounds bounds) => Owner?.Sample();
    }
}

/// <summary>
/// The themed barrel liquid meter (vanilla key <c>"liquidBar"</c>). It IS a <see cref="GuiElementCustomDraw"/> (interactive),
/// so vanilla's <c>GetCustomDraw("liquidBar").Redraw()</c> keeps working. Every redraw runs vanilla's own meter drawing
/// (<c>vanillaDraw</c> = <c>GuiDialogBarrel.fullnessMeterDraw</c>: vanilla data, liquid texture pattern) clipped to the
/// rounded well (contents without a texture get a muted fill) and samples the level; rendering puts that texture between a
/// themed well and a themed rim (SDF), with a faint surface line at the level.
/// </summary>
internal sealed class UixLiquidMeter : GuiElementCustomDraw
{
    private readonly Func<float> level;
    private readonly DrawDelegateWithBounds vanillaDraw;
    private readonly Action<Exception> logFailure;
    private float sampledLevel;
    private bool loggedFailure;

    private UixLiquidMeter(ICoreClientAPI capi, ElementBounds bounds, Painter painter, Func<float> level, DrawDelegateWithBounds vanillaDraw,
        Action<Exception> logFailure)
        : base(capi, bounds, painter.Draw, interactive: true)
    {
        this.level = level;
        this.vanillaDraw = vanillaDraw;
        this.logFailure = logFailure;
        painter.Owner = this;
    }

    /// <param name="level">The liquid level 0..1 (sampled on every redraw).</param>
    /// <param name="vanillaDraw">Vanilla's meter drawing (bound to the dialog).</param>
    public static UixLiquidMeter Create(ICoreClientAPI capi, ElementBounds bounds, Func<float> level, DrawDelegateWithBounds vanillaDraw,
        Action<Exception> logFailure)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(vanillaDraw);
        ArgumentNullException.ThrowIfNull(logFailure);
        return new UixLiquidMeter(capi, bounds, new Painter(), level, vanillaDraw, logFailure);
    }

    /// <summary>Corner radius of the well (theme radius md), unscaled.</summary>
    public static float Radius(UixTheme? theme) => theme?.Radii.Md ?? 6f;

    private void Paint(Context ctx, ImageSurface surface, ElementBounds bounds)
    {
        try
        {
            sampledLevel = Math.Clamp(level(), 0f, 1f);
            if (float.IsNaN(sampledLevel))
            {
                sampledLevel = 0f;
            }
            UixTheme? theme = UixRuntime.Current?.Theme;
            ctx.Save();
            ctx.NewPath();
            RoundRectangle(ctx, 0, 0, bounds.InnerWidth, bounds.InnerHeight, scaled(Radius(theme)));
            ctx.Clip();
            ctx.NewPath();
            vanillaDraw(ctx, surface, bounds);
            if (ctx.HasCurrentPoint)
            {
                // Vanilla left its level rectangle unfilled (contents without a liquid texture): fill it muted.
                UixColor fill = theme is null ? UixColor.White.MultiplyAlpha(UixWindowPartStyles.LiquidEmptyAlpha)
                    : UixWindowPartStyles.ColorOf(UixWindowPartStyles.LiquidEmptyClass, theme); // gauge.liquid.empty (CL-03)
                ctx.SetSourceRGBA(fill.R, fill.G, fill.B, fill.A);
                ctx.Fill();
            }
            ctx.Restore();
        }
        catch (Exception ex)
        {
            if (!loggedFailure)
            {
                loggedFailure = true;
                logFailure(ex);
            }
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        var rect = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        // gauge.liquid (CL-03): the panel-look well under the liquid (fill + its 70 % hairline, as before); gauge.liquid.rim over it.
        UixVisual well = UixStyleRegistry.Resolve(UixWindowPartStyles.LiquidClass, theme).Normal with { Radius = Radius(theme) };
        runtime.Shapes.Draw(well.ToShapeStyle(rect, theme, scale), UixZ.Base);
        // The liquid (vanilla texture pattern, baked by Redraw).
        base.RenderInteractiveElements(deltaTime);
        if (sampledLevel > 0.005f && sampledLevel < 0.995f)
        {
            float lineHeight = UixPixel.Line(1.5f, scale);
            float inset = UixPixel.RoundHalfUp(2f * scale);
            float y = rect.Y + UixMachineGauges.FillTop(sampledLevel, rect.Height);
            UixRect box = UixPixel.Snap(rect);
            var line = new UixRect(box.X + inset, UixPixel.Center(y, lineHeight), Math.Max(0f, box.Width - 2 * inset), lineHeight);
            UixColor level = UixWindowPartStyles.ColorOf(UixWindowPartStyles.LiquidLevelClass, theme); // gauge.liquid.level (CL-03)
            runtime.Shapes.Draw(UixShapeStyle.Solid(line, level, lineHeight / 2f), UixZ.Base);
        }
        UixVisual rim = UixStyleRegistry.Resolve(UixWindowPartStyles.LiquidRimClass, theme).Normal.WithFill(UixColor.Transparent) with { Radius = Radius(theme) };
        runtime.Shapes.Draw(rim.ToShapeStyle(rect, theme, scale), UixZ.Base);
    }

    /// <summary>The draw delegate handed to the base class before <c>this</c> exists.</summary>
    private sealed class Painter
    {
        public UixLiquidMeter? Owner { get; set; }

        public void Draw(Context ctx, ImageSurface surface, ElementBounds bounds) => Owner?.Paint(ctx, surface, bounds);
    }
}
