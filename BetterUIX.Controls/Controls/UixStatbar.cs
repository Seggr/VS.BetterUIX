using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Controls;

/// <summary>One frame of a themed stat bar (render pixels and vanilla values).</summary>
/// <param name="Bar">The bar's bounds (vanilla bounds, possibly shifted by the flash jitter).</param>
/// <param name="Value">Current value.</param>
/// <param name="Min">Minimum value.</param>
/// <param name="Max">Maximum value.</param>
/// <param name="Previous">Vanilla's previous value (the ghost; drawn only while above the value).</param>
/// <param name="PreviousSize">Vanilla's shrinking ghost size (1 = full, 0 = gone).</param>
/// <param name="Future">Vanilla's future value (regeneration target).</param>
/// <param name="LineInterval">Vanilla's line interval (ticks every N).</param>
/// <param name="RightToLeft">Fills from the right edge (satiety).</param>
/// <param name="Color">The bar colour (already mapped to the theme).</param>
/// <param name="FlashStrength">Low-value flash strength 0..1 this frame.</param>
public readonly record struct UixStatbarFrame(
    UixRect Bar, float Value, float Min, float Max, float? Previous, float PreviousSize, float? Future, float LineInterval,
    bool RightToLeft, UixColor Color, float FlashStrength);

/// <summary>
/// Cached tick (line interval) rects of one stat bar, relative to its inner origin: rebuilt only when the segment count, the
/// inner size or the GUI scale changes (vanilla re-bakes them on every value change; here they cost nothing per frame).
/// </summary>
public sealed class UixStatbarTicks
{
    private int count = -1;
    private float width = -1f;
    private float height = -1f;
    private float scale = -1f;
    private UixRect[] rects = Array.Empty<UixRect>();

    /// <summary>Tick rects for <paramref name="segments"/> across an inner rect of the given size, relative to (0, 0).</summary>
    public UixRect[] Get(int segments, float innerWidth, float innerHeight, float guiScale)
    {
        if (segments != count || innerWidth != width || innerHeight != height || guiScale != scale)
        {
            count = segments;
            width = innerWidth;
            height = innerHeight;
            scale = guiScale;
            rects = UixStatbarLayout.TickRects(new UixRect(0f, 0f, innerWidth, innerHeight), segments, guiScale);
        }
        return rects;
    }
}

/// <summary>
/// Draws a themed stat bar (<see cref="UixStatbarLayout"/> geometry, <see cref="UixStatbarStyles"/> paint) at render time:
/// SDF track / ghost / fill / future / flash ring, ticks as flat rectangles from a <see cref="UixStatbarTicks"/> cache.
/// Shared by <see cref="UixStatbar"/> and the mod's global restyle of vanilla <c>GuiElementStatbar</c>s.
/// </summary>
public static class UixStatbarRenderer
{
    public static void Draw(UixRuntime runtime, in UixStatbarFrame frame, UixStatbarTicks ticks, float z = 50f)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(ticks);
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float range = frame.Max - frame.Min;
        float valueFraction = UixStatbarLayout.Fraction(frame.Value, frame.Min, frame.Max);
        float? ghost = null;
        if (frame.Previous is { } previous && previous > frame.Value && frame.PreviousSize > UixStatbarLayout.MinFraction)
        {
            ghost = UixStatbarLayout.GhostFraction(valueFraction, UixStatbarLayout.Fraction(previous, frame.Min, frame.Max), frame.PreviousSize);
        }
        float? future = frame.Future is { } f && range > 0f ? (f - frame.Value) / range : null;
        UixStatbarGeometry g = UixStatbarLayout.Compute(frame.Bar, scale, valueFraction, ghost, future, frame.RightToLeft);

        SdfShapeRenderer shapes = runtime.Shapes;
        if (frame.FlashStrength > 0f)
        {
            shapes.Draw(UixStatbarStyles.FlashRing(theme, g.Track, frame.Color, frame.FlashStrength, scale), z);
        }
        shapes.Draw(UixSlotStyles.ToShape(UixStatbarStyles.Track(theme), g.Track, scale), z);
        if (g.Ghost.Width > 0f)
        {
            shapes.Draw(UixSlotStyles.ToShape(UixStatbarStyles.Ghost(theme, frame.Color), g.Ghost, scale), z);
        }
        if (g.Fill.Width > 0f)
        {
            shapes.Draw(UixSlotStyles.ToShape(UixStatbarStyles.Fill(theme, frame.Color), g.Fill, scale), z);
        }
        if (g.Future.Width > 0f)
        {
            shapes.Draw(UixSlotStyles.ToShape(UixStatbarStyles.Future(theme), g.Future, scale), z);
        }

        int count = UixStatbarLayout.TickCount(frame.Min, frame.Max, frame.LineInterval);
        UixRect[] rects = ticks.Get(count, g.Inner.Width, g.Inner.Height, scale);
        // The ticks are flat rectangles, not shapes: they follow the shape renderer's ambient opacity (cinematic HUD fade) by hand.
        float ambient = float.IsNaN(shapes.AmbientOpacity) ? 1f : Math.Clamp(shapes.AmbientOpacity, 0f, 1f);
        if (rects.Length > 0 && ambient > 0f)
        {
            UixColor c = UixStatbarStyles.Tick(theme);
            int argb = ColorUtil.ToRgba((int)(c.A * ambient * 255f), (int)(c.R * 255f), (int)(c.G * 255f), (int)(c.B * 255f));
            IRenderAPI render = runtime.Api.Render;
            float ox = UixPixel.RoundHalfUp(g.Inner.X);
            float oy = g.Inner.Y;
            foreach (UixRect r in rects)
            {
                render.RenderRectangle(ox + r.X, oy + r.Y, z, r.Width, r.Height, argb);
            }
        }
    }
}

/// <summary>
/// A themed stat bar for converted (tier C) windows: a <see cref="GuiElementStatbar"/> subclass, so vanilla code that reads
/// it with <c>GetStatbar(key)</c> and calls <c>SetValues</c> / <c>SetLineInterval</c> / <c>SetPrevValue</c> /
/// <c>SetFutureValues</c> / <c>ShouldFlash</c> keeps working. Draws with <see cref="UixStatbarRenderer"/> at render time
/// (no baked base texture); vanilla's value-on-hover text is kept. Without a BetterUIX runtime (or if vanilla's private
/// fields cannot be read) it draws exactly like vanilla. The global restyle skips it (it overrides the draw methods).
/// </summary>
public class UixStatbar : GuiElementStatbar
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly FieldInfo? ValueField = typeof(GuiElementStatbar).GetField("value", Private);
    private static readonly FieldInfo? MinField = typeof(GuiElementStatbar).GetField("minValue", Private);
    private static readonly FieldInfo? MaxField = typeof(GuiElementStatbar).GetField("maxValue", Private);
    private static readonly FieldInfo? PreviousField = typeof(GuiElementStatbar).GetField("previousValue", Private);
    private static readonly FieldInfo? PreviousSizeField = typeof(GuiElementStatbar).GetField("prevValueSize", Private);
    private static readonly FieldInfo? FutureField = typeof(GuiElementStatbar).GetField("futureValue", Private);
    private static readonly FieldInfo? IntervalField = typeof(GuiElementStatbar).GetField("lineInterval", Private);
    private static readonly FieldInfo? VisibleSinceField = typeof(GuiElementStatbar).GetField("visibleSinceMs", Private);
    private static readonly FieldInfo? GetMsField = typeof(GuiElementStatbar).GetField("getMs", Private);
    private static readonly FieldInfo? ValueTextureField = typeof(GuiElementStatbar).GetField("valueTexture", Private);

    private static readonly bool CanRead = ValueField is not null && MinField is not null && MaxField is not null && PreviousField is not null
        && PreviousSizeField is not null && FutureField is not null && IntervalField is not null && VisibleSinceField is not null
        && GetMsField is not null && ValueTextureField is not null;

    private readonly double[] vanillaColor;
    private readonly bool rightToLeft;
    private readonly UixStatbarTicks ticks = new();
    private bool composedVanilla;

    /// <param name="capi">The client API.</param>
    /// <param name="bounds">The bar bounds (vanilla default height 8 / 10 on the HUD).</param>
    /// <param name="color">
    /// Vanilla colour: <c>GuiStyle.HealthBarColor</c> / <c>FoodBarColor</c> / <c>OxygenBarColor</c> / <c>XPBarColor</c> map to
    /// theme tokens (by reference), anything else is drawn as given.
    /// </param>
    /// <param name="rightToLeft">Fill from the right edge.</param>
    /// <param name="hideable">Vanilla's hideable flag (kept; use <see cref="GuiElementStatbar.HideWhenFull"/> to hide).</param>
    public UixStatbar(ICoreClientAPI capi, ElementBounds bounds, double[] color, bool rightToLeft = false, bool hideable = false)
        : base(capi, bounds, color, rightToLeft, hideable)
    {
        vanillaColor = color;
        this.rightToLeft = rightToLeft;
    }

    /// <summary>Overrides the bar colour (null = the vanilla colour mapping).</summary>
    public UixColor? ColorOverride { get; set; }

    /// <summary>
    /// Leaves the press unhandled, so the elements and composers after this one still receive it. Vanilla's
    /// <see cref="GuiElement.OnMouseDownOnElement"/> marks every press inside the element handled, and a stat bar never acts on one
    /// (its value-on-hover text reads the mouse position at render time). See <see cref="Core.UixPassiveElement"/>.
    /// </summary>
    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }

    private static bool Themed => UixRuntime.Current is not null && CanRead;

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        if (!Themed)
        {
            composedVanilla = true;
            base.ComposeElements(ctx, surface);
            return;
        }
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (UixRuntime.Current is not { } runtime || !CanRead)
        {
            if (composedVanilla)
            {
                base.RenderInteractiveElements(deltaTime);
            }
            return;
        }
        float value = (float)ValueField!.GetValue(this)!;
        float max = (float)MaxField!.GetValue(this)!;
        if (UixStatbarLayout.IsHidden(value, max, HideWhenFull))
        {
            return;
        }
        float min = (float)MinField!.GetValue(this)!;
        float? previous = (float?)PreviousField!.GetValue(this);
        float previousSize = (float)PreviousSizeField!.GetValue(this)!;
        if (previous.HasValue && previousSize > UixStatbarLayout.MinFraction && GetMsField!.GetValue(this) is Func<long> getMs
            && getMs() - (long)VisibleSinceField!.GetValue(this)! > PreviousValueDisplayTime * 1000f)
        {
            previousSize = Math.Max(0f, previousSize - deltaTime);
            PreviousSizeField.SetValue(this, previousSize);
        }

        UixStatbarFlash flash = UixStatbarLayout.AdvanceFlash(ShouldFlash, FlashTime, deltaTime);
        ShouldFlash = flash.ShouldFlash;
        FlashTime = flash.FlashTime;
        UixRect bar = new((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        if (flash.Alpha > 0f)
        {
            float jx = (int)scaled((Random.Shared.NextDouble() * 2.0 - 1.0) * UixStatbarLayout.JitterAmplitude * flash.Alpha);
            float jy = (int)scaled((Random.Shared.NextDouble() * 2.0 - 1.0) * UixStatbarLayout.JitterAmplitude * flash.Alpha);
            bar = bar.Offset(jx, jy);
        }

        UixTheme theme = runtime.Theme;
        UixColor color = ColorOverride ?? UixStatbarStyles.BarColor(theme,
            UixStatbarStyles.Tone(vanillaColor, GuiStyle.HealthBarColor, GuiStyle.FoodBarColor, GuiStyle.OxygenBarColor, GuiStyle.XPBarColor),
            UixHudPanelStyles.FromDoubles(vanillaColor));
        var frame = new UixStatbarFrame(bar, value, min, max, previous, previousSize, (float?)FutureField!.GetValue(this),
            (float)IntervalField!.GetValue(this)!, rightToLeft, color, flash.Alpha);
        UixStatbarRenderer.Draw(runtime, frame, ticks);

        if (ShowValueOnHover && Bounds.PointInside(api.Input.MouseX, api.Input.MouseY) && ValueTextureField!.GetValue(this) is LoadedTexture valueTexture
            && valueTexture.TextureId != 0)
        {
            api.Render.RenderTexture(valueTexture.TextureId, api.Input.MouseX + 16, api.Input.MouseY + valueTexture.Height - 4, valueTexture.Width,
                valueTexture.Height, 2000f);
        }
    }
}
