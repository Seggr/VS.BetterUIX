using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// Pure geometry and paint of the batch-2 HUD restyle (tier B global restyles of GuiElementGameOverlay, GuiElementStatbar,
// GuiElementItemstackInfo, HotkeyComponent / DrawWorldInteractionUtil, and the per-HUD error / discovery replacements).
// Harmony-free; the mod's patches draw with these and the playground mirrors the constants (playground/js/interfaces.js).

/// <summary>Which vanilla background colour a <c>GuiElementGameOverlay</c> was created with.</summary>
public enum UixHudPanelKind
{
    /// <summary><c>GuiStyle.DialogDefaultBgColor</c> (AddGameOverlay's default: block info, coordinates, tick profiler).</summary>
    Default,

    /// <summary><c>GuiStyle.DialogLightBgColor</c> (chat backdrop, tutorial).</summary>
    Light,

    /// <summary>Any other caller colour (mods): the themed panel keeps the caller's fill.</summary>
    Custom,
}

/// <summary>
/// The HUD overlay panel (<c>AddGameOverlay</c> replacement, design gap <c>overlay</c>): the theme surface at
/// <see cref="FillAlpha"/> (lighter <see cref="LightFillAlpha"/> for vanilla's light overlays), a hairline border at
/// <see cref="BorderAlpha"/>, radius md, elevation <see cref="Elevation"/>.
/// </summary>
public static class UixHudPanelStyles
{
    /// <summary>Alpha multiplier of the theme surface for default overlays (CSS: surface 82 %).</summary>
    public const float FillAlpha = 0.82f;

    /// <summary>Alpha multiplier of the theme surface for light overlays (chat, tutorial; vanilla 0.75 vs 0.8).</summary>
    public const float LightFillAlpha = 0.72f;

    /// <summary>Alpha multiplier of the theme border.</summary>
    public const float BorderAlpha = 0.75f;

    /// <summary>Elevation level of the panel (converted windows; the static vanilla restyle cannot draw a shadow).</summary>
    public const float Elevation = 2f;

    /// <summary>Vanilla <c>GuiStyle.DialogLightBgColor</c> (#403529 at 0.75) before the GuiStyle bridge replaced it.</summary>
    private static readonly UixColor VanillaLight = new(0x40 / 255f, 0x35 / 255f, 0x29 / 255f, 0.75f);

    /// <summary>Vanilla <c>GuiStyle.DialogDefaultBgColor</c> (#403529 at 0.8) before the GuiStyle bridge replaced it.</summary>
    private static readonly UixColor VanillaDefault = new(0x40 / 255f, 0x35 / 255f, 0x29 / 255f, 0.8f);

    /// <summary>
    /// Classifies an overlay colour: by reference against the current GuiStyle arrays (the bridge swaps the arrays, it never
    /// edits them), then by value against vanilla's own light / default colours (an overlay created before the bridge ran).
    /// Null counts as default (vanilla's AddGameOverlay fallback).
    /// </summary>
    public static UixHudPanelKind Classify(double[]? color, double[]? currentDefault, double[]? currentLight)
    {
        if (color is null || ReferenceEquals(color, currentDefault))
        {
            return UixHudPanelKind.Default;
        }
        if (ReferenceEquals(color, currentLight))
        {
            return UixHudPanelKind.Light;
        }
        UixColor c = FromDoubles(color);
        if (Near(c, VanillaLight))
        {
            return UixHudPanelKind.Light;
        }
        return Near(c, VanillaDefault) ? UixHudPanelKind.Default : UixHudPanelKind.Custom;
    }

    /// <summary>
    /// The panel visual: <paramref name="kind"/> picks the fill (custom overlays keep <paramref name="custom"/>), border /
    /// radius / elevation are the same for every kind.
    /// </summary>
    public static UixVisual Panel(UixTheme theme, UixHudPanelKind kind, UixColor custom = default)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor fill = kind switch
        {
            UixHudPanelKind.Light => c.Surface.MultiplyAlpha(LightFillAlpha),
            UixHudPanelKind.Custom => custom,
            _ => c.Surface.MultiplyAlpha(FillAlpha),
        };
        return new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border.MultiplyAlpha(BorderAlpha),
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
            Elevation = Elevation,
        }.WithFill(fill);
    }

    /// <summary>A vanilla RGBA double array as a colour (missing alpha = 1, NaN channels = 0, clamped); null = transparent.</summary>
    public static UixColor FromDoubles(double[]? rgba)
    {
        if (rgba is null || rgba.Length < 3)
        {
            return UixColor.Transparent;
        }
        static float Ch(double v) => double.IsNaN(v) ? 0f : (float)Math.Clamp(v, 0.0, 1.0);
        return new UixColor(Ch(rgba[0]), Ch(rgba[1]), Ch(rgba[2]), rgba.Length > 3 ? Ch(rgba[3]) : 1f);
    }

    private static bool Near(UixColor a, UixColor b)
        => Math.Abs(a.R - b.R) < 0.002f && Math.Abs(a.G - b.G) < 0.002f && Math.Abs(a.B - b.B) < 0.002f && Math.Abs(a.A - b.A) < 0.002f;
}

/// <summary>Result of <see cref="UixStatbarLayout.AdvanceFlash"/>: the new vanilla flash state and the flash strength.</summary>
/// <param name="ShouldFlash">Vanilla's <c>ShouldFlash</c> after this frame (false once the sine turned negative).</param>
/// <param name="FlashTime">Vanilla's <c>FlashTime</c> after this frame (reset to 0 with the flash).</param>
/// <param name="Alpha">Flash strength 0..1 this frame (ring opacity and jitter amplitude).</param>
public readonly record struct UixStatbarFlash(bool ShouldFlash, float FlashTime, float Alpha);

/// <summary>Rects of one restyled stat bar frame (render pixels); an empty rect (width 0) is not drawn.</summary>
/// <param name="Track">The bar background (vanilla bounds).</param>
/// <param name="Inner">The track inside its border (where fills and ticks go).</param>
/// <param name="Fill">The current value.</param>
/// <param name="Ghost">The previous value just lost (between the value and the shrinking previous value).</param>
/// <param name="Future">The regeneration target beyond the value.</param>
public readonly record struct UixStatbarGeometry(UixRect Track, UixRect Inner, UixRect Fill, UixRect Ghost, UixRect Future);

/// <summary>
/// Geometry and timing of a restyled vanilla <c>GuiElementStatbar</c> (gap element <c>statbar</c>): fill, previous-value
/// ghost, future-value segment, line-interval ticks and the low-value flash, with vanilla's quirks kept (the fill fraction
/// is <c>value / (max - min)</c>, at most <see cref="MaxTicks"/> segments, a segment under <see cref="MinFraction"/> is not
/// drawn, the flash advances at <see cref="FlashSpeed"/> rad/s and is boosted x <see cref="FlashRiseBoost"/> on the way up).
/// Bounds never move; render pixels in, render pixels out.
/// </summary>
public static class UixStatbarLayout
{
    /// <summary>Vanilla's cap on line-interval segments.</summary>
    public const int MaxTicks = 50;

    /// <summary>Vanilla skips a fill / ghost / future segment at or under this fraction.</summary>
    public const float MinFraction = 0.01f;

    /// <summary>Unscaled tick (line interval) width.</summary>
    public const float TickWidth = 1f;

    /// <summary>Unscaled track border width (fills and ticks sit inside it).</summary>
    public const float BorderWidth = 1f;

    /// <summary>Unscaled distance of the flash ring outside the track.</summary>
    public const float FlashRingOutset = 2f;

    /// <summary>Vanilla flash speed (FlashTime += 6 x dt; strength = sin(FlashTime)).</summary>
    public const float FlashSpeed = 6f;

    /// <summary>Vanilla boosts the rising quarter of the flash sine (min(1, sin x 3) while FlashTime &lt; pi / 2).</summary>
    public const float FlashRiseBoost = 3f;

    /// <summary>Vanilla's flash jitter: up to +-5 unscaled pixels times the flash strength.</summary>
    public const float JitterAmplitude = 5f;

    /// <summary>
    /// Vanilla's fill fraction <c>value / (max - min)</c> (min is NOT subtracted from the value), clamped to 0..1; a
    /// non-positive or non-finite range or value gives 0.
    /// </summary>
    public static float Fraction(float value, float min, float max)
    {
        float range = max - min;
        if (!float.IsFinite(value) || !float.IsFinite(range) || range <= 0f)
        {
            return 0f;
        }
        return Math.Clamp(value / range, 0f, 1f);
    }

    /// <summary>
    /// Vanilla's segment count <c>min(50, (int)((max - min) / lineInterval))</c>; lines are drawn between segments
    /// (count - 1 of them). A non-positive or non-finite interval or range gives 0 (vanilla's int overflow draws none either).
    /// </summary>
    public static int TickCount(float min, float max, float lineInterval)
    {
        float range = max - min;
        if (!float.IsFinite(range) || !float.IsFinite(lineInterval) || range <= 0f || lineInterval <= 0f)
        {
            return 0;
        }
        float segments = range / lineInterval;
        return !float.IsFinite(segments) || segments >= MaxTicks ? MaxTicks : Math.Max(0, (int)segments);
    }

    /// <summary>
    /// The tick (line) rects for <paramref name="count"/> segments across <paramref name="inner"/>: one line at
    /// <c>inner.Width * i / count</c> for i = 1 .. count - 1, <see cref="TickWidth"/> x <paramref name="scale"/> wide (at least
    /// 1 px), full inner height, pixel-snapped. Empty for fewer than 2 segments. Cache per value change.
    /// </summary>
    public static UixRect[] TickRects(UixRect inner, int count, float scale)
    {
        if (count < 2 || !(inner.Width > 0f) || !(inner.Height > 0f))
        {
            return Array.Empty<UixRect>();
        }
        float s = UixPixel.SafeScale(scale);
        float w = UixPixel.Line(TickWidth, s);
        var rects = new UixRect[count - 1];
        for (int i = 1; i < count; i++)
        {
            float x = UixPixel.RoundHalfUp(inner.X + inner.Width * i / count - w * 0.5f);
            rects[i - 1] = new UixRect(x, inner.Y, w, inner.Height);
        }
        return rects;
    }

    /// <summary>
    /// Where the previous-value ghost ends this frame: from the value fraction toward <paramref name="previousFraction"/>
    /// by vanilla's shrinking <paramref name="previousSize"/> (1 = full, 0 = gone; clamped). Never below the value.
    /// </summary>
    public static float GhostFraction(float valueFraction, float previousFraction, float previousSize)
    {
        float v = UixLegacyMath.Unit(valueFraction);
        float p = UixLegacyMath.Unit(previousFraction);
        if (p <= v)
        {
            return v;
        }
        return v + (p - v) * UixLegacyMath.Unit(previousSize);
    }

    /// <summary>
    /// The frame rects for a bar at <paramref name="bar"/> (render pixels). <paramref name="ghostFraction"/> is the end of the
    /// previous-value ghost (see <see cref="GhostFraction"/>; null = none), <paramref name="futureDelta"/> vanilla's
    /// <c>(future - value) / (max - min)</c> (null = none). Right-to-left bars (satiety) fill from the right edge.
    /// </summary>
    public static UixStatbarGeometry Compute(UixRect bar, float scale, float valueFraction, float? ghostFraction, float? futureDelta,
        bool rightToLeft)
        => ComputeIn(bar, Inner(bar, scale), valueFraction, ghostFraction, futureDelta, rightToLeft);

    /// <summary>
    /// The fill area of a bar at <paramref name="bar"/>: inset by the track border (<see cref="BorderWidth"/> x
    /// <paramref name="scale"/>, not rounded) on every side, width and height at least 0. An invalid scale counts as 1.
    /// </summary>
    public static UixRect Inner(UixRect bar, float scale)
    {
        float border = BorderWidth * UixPixel.SafeScale(scale);
        return new UixRect(bar.X + border, bar.Y + border, Math.Max(0f, bar.Width - 2f * border), Math.Max(0f, bar.Height - 2f * border));
    }

    /// <summary>
    /// <see cref="Compute"/> with the fill area given: the fill, ghost and future segments span <paramref name="inner"/> (its full
    /// height; along its width like <see cref="Compute"/>), the track is <paramref name="track"/>. Used for one part of a split bar
    /// (<see cref="UixSatietySplitLayout"/>: one track, each part filling its own slice of the track's fill area).
    /// </summary>
    public static UixStatbarGeometry ComputeIn(UixRect track, UixRect inner, float valueFraction, float? ghostFraction, float? futureDelta,
        bool rightToLeft)
    {
        float iw = Math.Max(0f, inner.Width);
        float ih = Math.Max(0f, inner.Height);
        inner = new UixRect(inner.X, inner.Y, iw, ih);
        float v = UixLegacyMath.Unit(valueFraction);

        UixRect Segment(float from, float to)
        {
            float a = UixLegacyMath.Unit(from);
            float b = UixLegacyMath.Unit(to);
            if (b <= a)
            {
                return default;
            }
            float x = rightToLeft ? inner.Right - b * iw : inner.X + a * iw;
            return new UixRect(x, inner.Y, (b - a) * iw, ih);
        }

        UixRect fill = v > MinFraction ? Segment(0f, v) : default;
        UixRect ghost = ghostFraction is { } g && g > MinFraction ? Segment(v, g) : default;
        UixRect future = futureDelta is { } d && float.IsFinite(d) && d > MinFraction ? Segment(v, v + d) : default;
        return new UixStatbarGeometry(track, inner, fill, ghost, future);
    }

    /// <summary>
    /// Advances vanilla's flash by <paramref name="deltaTime"/> seconds: FlashTime += <see cref="FlashSpeed"/> x dt, strength
    /// = sin(FlashTime); a negative sine ends the flash (ShouldFlash false, FlashTime 0); while FlashTime &lt; pi / 2 the
    /// strength is boosted x <see cref="FlashRiseBoost"/> (max 1). Not flashing: unchanged state, strength 0.
    /// </summary>
    public static UixStatbarFlash AdvanceFlash(bool shouldFlash, float flashTime, float deltaTime)
    {
        if (!shouldFlash)
        {
            return new UixStatbarFlash(false, flashTime, 0f);
        }
        float dt = float.IsFinite(deltaTime) ? Math.Max(0f, deltaTime) : 0f;
        float time = (float.IsFinite(flashTime) ? flashTime : 0f) + FlashSpeed * dt;
        float strength = MathF.Sin(time);
        bool flash = true;
        if (strength < 0f)
        {
            flash = false;
            time = 0f;
        }
        if (time < MathF.PI / 2f)
        {
            strength = Math.Min(1f, strength * FlashRiseBoost);
        }
        return new UixStatbarFlash(flash, time, Math.Clamp(strength, 0f, 1f));
    }

    /// <summary>Vanilla's <c>HideWhenFull</c>: the bar is not drawn while the value equals the maximum.</summary>
    public static bool IsHidden(float value, float max, bool hideWhenFull) => hideWhenFull && value == max;
}

/// <summary>Which GuiStyle bar colour a vanilla stat bar was created with (matched by reference; the bridge never swaps these).</summary>
public enum UixStatbarTone
{
    /// <summary>A caller colour (mods, unknown): kept as is.</summary>
    Custom,

    /// <summary><c>GuiStyle.HealthBarColor</c> (health, boss bars): theme danger.</summary>
    Health,

    /// <summary><c>GuiStyle.FoodBarColor</c> (satiety, nutrition): warning mixed toward success.</summary>
    Food,

    /// <summary><c>GuiStyle.OxygenBarColor</c>: the focus ring lightened.</summary>
    Oxygen,

    /// <summary><c>GuiStyle.XPBarColor</c>: theme warning.</summary>
    Experience,
}

/// <summary>Paint of a restyled stat bar (track, fill, previous-value ghost, future segment, ticks, flash ring).</summary>
public static class UixStatbarStyles
{
    /// <summary>Alpha multiplier of the theme background for the track (CSS: background 78 %).</summary>
    public const float TrackAlpha = 0.78f;

    /// <summary>Alpha multiplier of the theme shadow colour for the track border.</summary>
    public const float TrackBorderAlpha = 0.75f;

    /// <summary>How far the top of the fill gradient is lightened.</summary>
    public const float FillHighlight = 0.3f;

    /// <summary>How far the bottom of the fill gradient is darkened.</summary>
    public const float FillShade = 0.2f;

    /// <summary>How far the food colour (theme warning) is mixed toward theme success.</summary>
    public const float FoodSuccessMix = 0.3f;

    /// <summary>How far the oxygen colour (theme focus ring) is mixed toward white.</summary>
    public const float OxygenWhiteMix = 0.45f;

    /// <summary>How far the previous-value ghost is mixed toward white.</summary>
    public const float GhostWhiteMix = 0.55f;

    /// <summary>Opacity of the previous-value ghost.</summary>
    public const float GhostOpacity = 0.45f;

    /// <summary>Alpha multiplier of theme success for the future-value segment.</summary>
    public const float FutureAlpha = 0.45f;

    /// <summary>Alpha multiplier of the theme shadow colour for the ticks (vanilla: black at 0.5).</summary>
    public const float TickAlpha = 0.5f;

    /// <summary>How far the flash ring colour is mixed toward white.</summary>
    public const float FlashRingWhiteMix = 0.2f;

    /// <summary>Unscaled flash ring width.</summary>
    public const float FlashRingWidth = 2f;

    /// <summary>Alpha of the flash glow (the bar colour).</summary>
    public const float FlashGlowAlpha = 0.7f;

    /// <summary>Unscaled blur of the flash glow.</summary>
    public const float FlashGlowBlur = 12f;

    /// <summary>The bar colour for <paramref name="tone"/>; <see cref="UixStatbarTone.Custom"/> keeps <paramref name="custom"/>.</summary>
    public static UixColor BarColor(UixTheme theme, UixStatbarTone tone, UixColor custom)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return tone switch
        {
            UixStatbarTone.Health => c.Danger.WithAlpha(1f),
            UixStatbarTone.Food => c.Warning.Mix(c.Success, FoodSuccessMix).WithAlpha(1f),
            UixStatbarTone.Oxygen => c.FocusRing.Mix(UixColor.White, OxygenWhiteMix).WithAlpha(1f),
            UixStatbarTone.Experience => c.Warning.WithAlpha(1f),
            _ => custom,
        };
    }

    /// <summary>Tone of a vanilla colour array, by reference against the GuiStyle bar colours.</summary>
    public static UixStatbarTone Tone(double[]? color, double[]? health, double[]? food, double[]? oxygen, double[]? experience)
    {
        if (color is null)
        {
            return UixStatbarTone.Custom;
        }
        if (ReferenceEquals(color, health))
        {
            return UixStatbarTone.Health;
        }
        if (ReferenceEquals(color, food))
        {
            return UixStatbarTone.Food;
        }
        if (ReferenceEquals(color, oxygen))
        {
            return UixStatbarTone.Oxygen;
        }
        return ReferenceEquals(color, experience) ? UixStatbarTone.Experience : UixStatbarTone.Custom;
    }

    /// <summary>The track: background at <see cref="TrackAlpha"/>, shadow-coloured hairline border, radius sm.</summary>
    public static UixVisual Track(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            BorderColor = c.Shadow.MultiplyAlpha(TrackBorderAlpha),
            BorderWidth = UixStatbarLayout.BorderWidth,
            Radius = theme.Radii.Sm,
        }.WithFill(c.Background.MultiplyAlpha(TrackAlpha));
    }

    /// <summary>The fill: the bar colour, lightened at the top and darkened at the bottom, radius sm - 1.</summary>
    public static UixVisual Fill(UixTheme theme, UixColor bar)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual { Radius = InnerRadius(theme) }.WithGradient(bar.Lighten(FillHighlight), bar.Darken(FillShade));
    }

    /// <summary>The previous-value ghost: the bar colour mixed toward white at <see cref="GhostOpacity"/>.</summary>
    public static UixVisual Ghost(UixTheme theme, UixColor bar)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual { Radius = InnerRadius(theme), Opacity = GhostOpacity }.WithFill(bar.Mix(UixColor.White, GhostWhiteMix));
    }

    /// <summary>The future-value segment: theme success at <see cref="FutureAlpha"/>.</summary>
    public static UixVisual Future(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual { Radius = InnerRadius(theme) }.WithFill(theme.Colors.Success.MultiplyAlpha(FutureAlpha));
    }

    /// <summary>Tick colour: the theme shadow at <see cref="TickAlpha"/>.</summary>
    public static UixColor Tick(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.Shadow.MultiplyAlpha(TickAlpha);
    }

    /// <summary>
    /// The low-value flash: a ring <see cref="UixStatbarLayout.FlashRingOutset"/> outside the track in the bar colour mixed
    /// toward white, with a glow in the bar colour, at opacity <paramref name="strength"/> (0..1).
    /// </summary>
    public static UixShapeStyle FlashRing(UixTheme theme, UixRect track, UixColor bar, float strength, float scale)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float s = UixPixel.SafeScale(scale);
        float outset = UixPixel.RoundHalfUp(UixStatbarLayout.FlashRingOutset * s);
        return new UixShapeStyle
        {
            Rect = UixPixel.Snap(track).Inflate(outset), // whole-pixel outset around the snapped track (R2)
            Radii = UixCornerRadii.All(theme.Radii.Sm * s + outset),
            FillFrom = UixColor.Transparent,
            FillTo = UixColor.Transparent,
            BorderColor = bar.Mix(UixColor.White, FlashRingWhiteMix).WithAlpha(1f),
            BorderWidth = UixPixel.Line(FlashRingWidth, s), // R3
            ShadowColor = bar.WithAlpha(FlashGlowAlpha),
            ShadowBlur = FlashGlowBlur * s,
            Opacity = UixLegacyMath.Unit(strength),
        };
    }

    private static float InnerRadius(UixTheme theme) => Math.Max(0f, theme.Radii.Sm - UixStatbarLayout.BorderWidth);
}

/// <summary>
/// Geometry of a restyled vanilla item tooltip (<c>GuiElementItemstackInfo</c>, gap element <c>itemtooltip</c>): the card
/// covers vanilla's bounds; the preview well sits at the content origin, <c>MarginTop</c> below it, sized
/// <c>ItemStackSize + </c><see cref="WellExtra"/> (vanilla's passive slot box, 104 px at the default 64 px stack).
/// </summary>
public static class UixItemTooltipLayout
{
    /// <summary>Unscaled extra size of the well around the item (vanilla: ItemStackSize + 40).</summary>
    public const float WellExtra = 40f;

    /// <summary>Elevation of the tooltip card.</summary>
    public const float CardElevation = 3f;

    /// <summary>
    /// The preview well (render pixels) for content starting at (<paramref name="contentX"/>, <paramref name="contentY"/>)
    /// (bounds render position + padding), vanilla's <paramref name="marginTop"/> and <paramref name="itemStackSize"/>
    /// (unscaled statics of GuiElementItemstackInfo), at GUI <paramref name="scale"/>. Size is truncated like vanilla's.
    /// </summary>
    public static UixRect Well(float contentX, float contentY, float marginTop, float itemStackSize, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float size = MathF.Floor((Math.Max(0f, itemStackSize) + WellExtra) * s);
        return new UixRect(contentX, contentY + marginTop * s, size, size);
    }
}

/// <summary>Paint of a restyled item tooltip: the raised card (style class <see cref="CardClass"/>) and the preview well.</summary>
public static class UixItemTooltipStyles
{
    /// <summary>Style class of the tooltip card (Normal is drawn); a style document (<c>ModConfig/betteruix-styles</c>) can override it.</summary>
    public const string CardClass = "itemtooltip.card";

    /// <summary>
    /// The card's default: the raised card look (surface-raised gradient, border) with radius md at
    /// <see cref="UixItemTooltipLayout.CardElevation"/>, its fill forced OPAQUE (both stops alpha 1) at opacity 1.
    /// <para>
    /// Why opaque: the card writes depth at <c>UixZ.TopHudTooltip</c> like vanilla's tooltip texture and is drawn mid composer loop
    /// (inside the hovered dialog's render), so a composer rendered after it at a lower z fails the depth test under the card.
    /// Vanilla's texture is opaque there; a translucent card would show the world through that hole (found with Gourmand 1.9.7's
    /// character tab). Trade-off: a style document that overrides <see cref="CardClass"/> with a translucent fill or opacity below 1
    /// brings that see-through hole back wherever another composer lies under the tooltip.
    /// </para>
    /// </summary>
    public static UixVisual Card(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual card = UixCardStyles.Card(theme, raised: true).Normal with { Radius = theme.Radii.Md, Elevation = UixItemTooltipLayout.CardElevation };
        return card with { FillFrom = card.FillFrom.WithAlpha(1f), FillTo = card.FillTo.WithAlpha(1f), Opacity = 1f };
    }

    /// <summary>The built-in <see cref="CardClass"/> styles (every state the <see cref="Card"/> visual).</summary>
    public static UixStateStyles CardStyles(UixTheme theme) => UixStateStyles.Uniform(Card(theme));

    /// <summary>The preview well: a normal BetterUIX slot well with radius md.</summary>
    public static UixVisual Well(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixSlotStyles.Resolve(theme, UixSlotState.Normal) with { Radius = theme.Radii.Md };
    }
}

/// <summary>
/// One key chip of <c>HotkeyComponent.DrawHotkey</c> (render pixels): the optional "+" before it, the chip rect, the label
/// position and the advance vanilla returns (the caller's pre-sized textures rely on it).
/// </summary>
/// <param name="HasPlus">Whether a "+" is drawn before the chip (the chip is not the first).</param>
/// <param name="PlusX">Left of the "+" text.</param>
/// <param name="PlusY">Top of the "+" text.</param>
/// <param name="Chip">The chip rect.</param>
/// <param name="TextX">Left of the key label.</param>
/// <param name="TextY">Top of the key label.</param>
/// <param name="Advance">The x after the chip (vanilla's return value).</param>
public readonly record struct UixKeyChipGeometry(bool HasPlus, double PlusX, double PlusY, UixRect Chip, double TextX, double TextY, double Advance);

/// <summary>
/// Geometry of the key-hint restyle (gap element <c>hotkey</c>): key chips at EXACTLY vanilla's
/// <c>HotkeyComponent.DrawHotkey</c> positions and advances (callers pre-size textures with vanilla's formula), and the
/// translucent pill behind each world-interaction help line (<c>DrawWorldInteractionUtil.drawHelp</c>).
/// </summary>
public static class UixKeyHintLayout
{
    /// <summary>Unscaled bottom border of a key chip (the key-cap look; sides and top are 1).</summary>
    public const float ChipBottomBorder = 2f;

    /// <summary>Alpha multiplier of the raised surface for the chip fill.</summary>
    public const float ChipFillAlpha = 0.9f;

    /// <summary>Unscaled pill padding before the first key chip (a line starting with an item well has none).</summary>
    public const float PillPaddingLeft = 6f;

    /// <summary>Unscaled pill padding after the action text.</summary>
    public const float PillPaddingRight = 10f;

    /// <summary>Alpha multiplier of the theme surface for the pill.</summary>
    public const float PillFillAlpha = 0.62f;

    /// <summary>Unscaled extra pill height over vanilla's line height (the content is drawn 1 px down).</summary>
    public const float PillExtraHeight = 2f;

    /// <summary>
    /// Vanilla <c>HotkeyComponent.DrawHotkey</c> geometry for a key label <paramref name="textWidth"/> wide at pen
    /// (<paramref name="x"/>, <paramref name="y"/>): a "+" first when x &gt; 0 (at x + spacing, then x += plus + 2 spacing),
    /// chip at (x + 1, y + 1) of width (int)(text + 2 x padding x scale) and the line height, label at
    /// ((int)(x + 1 + padding x scale), (int)(y + (line - text height) / 2 + scale)), advance
    /// (int)(x + spacing + text + 2 x padding x scale). <paramref name="symbolSpacing"/> is used unscaled, like vanilla.
    /// <paramref name="lineStart"/> is where the line's first symbol is drawn (see <see cref="HasSeparator"/>); vanilla's 0 by
    /// default.
    /// </summary>
    public static UixKeyChipGeometry Chip(double x, double y, double textWidth, double lineHeight, double textHeight, double plusWidth,
        double symbolSpacing, double leftRightPadding, double scale, double lineStart = 0.0)
    {
        bool plus = HasSeparator(x, lineStart);
        double plusX = x + symbolSpacing;
        double plusY = y + (lineHeight - textHeight) / 2.0 + 2.0 * scale;
        if (plus)
        {
            x += plusWidth + 2.0 * symbolSpacing;
        }
        double chipWidth = (int)(textWidth + leftRightPadding * 2.0 * scale);
        var chip = new UixRect((float)(x + 1.0), (float)(y + 1.0), (float)chipWidth, (float)lineHeight);
        double textX = (int)(x + 1.0 + leftRightPadding * scale);
        double textY = (int)(y + (lineHeight - textHeight) / 2.0 + 1.0 * scale);
        double advance = (int)(x + symbolSpacing + textWidth + leftRightPadding * 2.0 * scale);
        return new UixKeyChipGeometry(plus, plusX, plusY, chip, textX, textY, advance);
    }

    /// <summary>Where a help line's content starts: 0 after an item well (the pill's round end holds it), else the left padding.</summary>
    public static double HelpContentStart(bool hasItemWell, double scale) => hasItemWell ? 0.0 : PillPaddingLeft * scale;

    /// <summary>
    /// The "+" separator rule of vanilla's <c>HotkeyComponent.DrawHotkey</c> / <c>DrawWorldInteractionUtil.DrawMouseButton</c>
    /// ("x &gt; 0": something was drawn before), relative to the line's own start: a "+" only when the pen
    /// <paramref name="penX"/> has moved past <paramref name="lineStart"/> (where the first symbol is drawn; the pill's left
    /// padding when the help line has no item well). Never before the first drawn component. A non-finite start counts as 0.
    /// </summary>
    public static bool HasSeparator(double penX, double lineStart) => penX > (double.IsFinite(lineStart) ? lineStart : 0.0);

    /// <summary>
    /// The pill behind one help line whose action text ends at <paramref name="contentEnd"/> (render pixels from the line's
    /// left): from x 0 to the end plus <see cref="PillPaddingRight"/>, vanilla's line height plus <see cref="PillExtraHeight"/>.
    /// Its width is the line's new ActualWidth (vanilla centres the help box on it).
    /// </summary>
    public static UixRect HelpPill(double contentEnd, double drawY, double lineHeight, double scale)
    {
        double width = Math.Max(0.0, contentEnd) + PillPaddingRight * scale;
        return new UixRect(0f, (float)drawY, (float)width, (float)(lineHeight + PillExtraHeight * scale));
    }
}

/// <summary>Paint of key chips and interaction-help pills.</summary>
public static class UixKeyHintStyles
{
    /// <summary>A key chip: raised surface at <see cref="UixKeyHintLayout.ChipFillAlpha"/>, border, radius sm.</summary>
    public static UixVisual Chip(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Sm,
        }.WithFill(c.SurfaceRaised.MultiplyAlpha(UixKeyHintLayout.ChipFillAlpha));
    }

    /// <summary>The "+" between chips: muted text.</summary>
    public static UixColor Plus(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.TextMuted;
    }

    /// <summary>The help line pill: theme surface at <see cref="UixKeyHintLayout.PillFillAlpha"/>, fully rounded, no border.</summary>
    public static UixVisual Pill(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual { TextColor = c.Text, Radius = theme.Radii.Full }.WithFill(c.Surface.MultiplyAlpha(UixKeyHintLayout.PillFillAlpha));
    }
}

/// <summary>Geometry of the restyled in-game error toast (<see cref="UixIngameErrorLayout.Compute"/>, render pixels).</summary>
/// <param name="Toast">The toast rect.</param>
/// <param name="IconCenterX">Centre x of the warning icon.</param>
/// <param name="IconCenterY">Centre y of the warning icon.</param>
/// <param name="TextX">Left of the text.</param>
/// <param name="TextY">Top of the text.</param>
public readonly record struct UixIngameErrorGeometry(UixRect Toast, float IconCenterX, float IconCenterY, float TextX, float TextY);

/// <summary>
/// The in-game error HUD replacement (<c>HudIngameError</c>, key ReplaceIngameError): a danger-tinted toast centred in
/// vanilla's 600 x 30 lane (icon + text), shown for vanilla's <see cref="VisibleMs"/> and faded over the last
/// <see cref="FadeMs"/>. The shake stays vanilla's (it moves the lane).
/// </summary>
public static class UixIngameErrorLayout
{
    /// <summary>Vanilla hides the error this long after it was raised (HudIngameError.OnGameTick).</summary>
    public const int VisibleMs = 5000;

    /// <summary>The toast fades out over the last this many milliseconds of <see cref="VisibleMs"/>.</summary>
    public const int FadeMs = 250;

    /// <summary>Unscaled horizontal padding.</summary>
    public const float PaddingX = 12f;

    /// <summary>Unscaled vertical padding (for wrapped multi-line errors).</summary>
    public const float PaddingY = 6f;

    /// <summary>Unscaled icon size.</summary>
    public const float IconSize = 16f;

    /// <summary>Unscaled gap between the icon and the text.</summary>
    public const float IconGap = 6f;

    /// <summary>Unscaled minimum toast height (vanilla's lane height).</summary>
    public const float MinHeight = 30f;

    /// <summary>How far the toast fill is mixed toward theme danger.</summary>
    public const float DangerMix = 0.22f;

    /// <summary>Alpha multiplier of the theme surface under the danger tint.</summary>
    public const float SurfaceAlpha = 0.88f;

    /// <summary>Alpha multiplier of theme danger for the border.</summary>
    public const float BorderAlpha = 0.7f;

    /// <summary>Opacity at <paramref name="elapsedMs"/> since the error was raised: 1, fading over the last <see cref="FadeMs"/>, 0 from <see cref="VisibleMs"/> (and before 0).</summary>
    public static float Alpha(long elapsedMs)
    {
        if (elapsedMs < 0 || elapsedMs >= VisibleMs)
        {
            return 0f;
        }
        long left = VisibleMs - elapsedMs;
        return left >= FadeMs ? 1f : left / (float)FadeMs;
    }

    /// <summary>The widest the text may be (render pixels) to keep the toast inside a lane <paramref name="laneWidth"/> wide.</summary>
    public static float MaxTextWidth(float laneWidth, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        return Math.Max(1f, laneWidth - (2f * PaddingX + IconSize + IconGap) * s);
    }

    /// <summary>
    /// The toast for text <paramref name="textWidth"/> x <paramref name="textHeight"/> in vanilla's <paramref name="lane"/>:
    /// icon + gap + text centred as a group, padded, at least <see cref="MinHeight"/> high, centred on the lane (never wider).
    /// </summary>
    public static UixIngameErrorGeometry Compute(UixRect lane, float textWidth, float textHeight, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float tw = Math.Max(0f, UixLegacyMath.Finite(textWidth));
        float th = Math.Max(0f, UixLegacyMath.Finite(textHeight));
        float icon = IconSize * s;
        float width = Math.Min(Math.Max(0f, lane.Width), tw + (2f * PaddingX + IconSize + IconGap) * s);
        float height = Math.Max(MinHeight * s, th + 2f * PaddingY * s);
        float x = lane.X + (lane.Width - width) * 0.5f;
        float y = lane.Y + (lane.Height - height) * 0.5f;
        var toast = new UixRect(UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), UixPixel.RoundHalfUp(width), UixPixel.RoundHalfUp(height));
        float iconCx = toast.X + PaddingX * s + icon * 0.5f;
        float cy = toast.Y + toast.Height * 0.5f;
        float textX = toast.X + (PaddingX + IconSize + IconGap) * s;
        float textY = cy - th * 0.5f;
        return new UixIngameErrorGeometry(toast, iconCx, cy, UixPixel.RoundHalfUp(textX), UixPixel.RoundHalfUp(textY));
    }

    /// <summary>The toast: theme surface at <see cref="SurfaceAlpha"/> tinted toward danger, danger border, radius md, elevation 2.</summary>
    public static UixVisual Toast(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor surface = c.Surface.MultiplyAlpha(SurfaceAlpha);
        return new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Danger.MultiplyAlpha(BorderAlpha),
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
            Elevation = 2f,
        }.WithFill(surface.Mix(c.Danger, DangerMix));
    }
}

/// <summary>
/// The discovery banner replacement (<c>HudIngameDiscovery</c>, key ReplaceIngameDiscovery): vanilla's rich text (VTML) and
/// 6 s fade stay; the text box is re-centred on the screen (vanilla puts a 700 wide box at the left of a 600 wide parent),
/// the font becomes the theme's decorative family tinted toward warning, and two short rules flank the first line.
/// </summary>
public static class UixIngameDiscoveryLayout
{
    /// <summary>Width of vanilla's CenterMiddle parent box.</summary>
    public const float VanillaBoxWidth = 600f;

    /// <summary>Width of vanilla's hover text box inside it.</summary>
    public const float TextBoxWidth = 700f;

    /// <summary>Unscaled length of each flanking rule.</summary>
    public const float RuleWidth = 40f;

    /// <summary>Unscaled gap between a rule and the text.</summary>
    public const float RuleGap = 12f;

    /// <summary>Unscaled rule thickness.</summary>
    public const float RuleThickness = 1f;

    /// <summary>How much theme warning is in the text colour (the rest is theme text).</summary>
    public const float WarningMix = 0.7f;

    /// <summary>Alpha multiplier of theme warning for the rules.</summary>
    public const float RuleAlpha = 0.6f;

    /// <summary>Alpha of the text stroke (theme shadow colour).</summary>
    public const float StrokeAlpha = 0.8f;

    /// <summary>The text box's fixed x that centres it on its parent: (600 - 700) / 2 = -50.</summary>
    public static float CenteredTextX() => (VanillaBoxWidth - TextBoxWidth) * 0.5f;

    /// <summary>The two rules (render pixels) flanking a line <paramref name="textWidth"/> wide centred on (<paramref name="centerX"/>, <paramref name="centerY"/>).</summary>
    public static (UixRect Left, UixRect Right) Rules(float centerX, float centerY, float textWidth, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float half = Math.Max(0f, UixLegacyMath.Finite(textWidth)) * 0.5f;
        float w = RuleWidth * s;
        float h = UixPixel.Line(RuleThickness, s);
        float y = UixPixel.RoundHalfUp(centerY - h * 0.5f);
        float gap = RuleGap * s;
        return (new UixRect(UixPixel.RoundHalfUp(centerX - half - gap - w), y, w, h), new UixRect(UixPixel.RoundHalfUp(centerX + half + gap), y, w, h));
    }

    /// <summary>The text colour: theme warning mixed <see cref="WarningMix"/> into theme text (opaque).</summary>
    public static UixColor TextColor(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return c.Text.Mix(c.Warning, WarningMix).WithAlpha(1f);
    }

    /// <summary>The rule colour: theme warning at <see cref="RuleAlpha"/>.</summary>
    public static UixColor RuleColor(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Colors.Warning.MultiplyAlpha(RuleAlpha);
    }
}
