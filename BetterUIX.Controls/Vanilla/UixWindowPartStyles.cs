using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Style classes of the small tier C window parts that used to be drawn from token x literal-alpha maths (audit CL-01 / CL-03,
/// wave 3): machine gauges (<c>UixMachineGaugeElements</c>), the slot-grid resize grip (<c>SlotGridWindow</c>) and the
/// disconnected dialog's signal bars (<c>UixSystemDialogs</c>); since audit ST-01 also the stats-drawer toggle tab. Defaults reproduce the previous looks exactly; draw code resolves
/// the class so a playground Style export restyles it by name. Playground: the <c>views/interfaces.js</c> window mocks carry the
/// classes (<c>.uix-iface-gauge__flame</c>, <c>__fill--fuel</c>, <c>.uix-iface-liquid</c>, <c>__line</c>, <c>.uix-iface-grip</c>,
/// <c>.uix-iface-signal__bar</c>).
/// </summary>
public static class UixWindowPartStyles
{
    /// <summary>
    /// Fuel flame icon colour (TextColor): Normal = barely burning, Active = burning at full strength (the gauge interpolates
    /// Normal to Active by the fuel value), Disabled = out.
    /// </summary>
    public const string FlameClass = "gauge.flame";

    /// <summary>Fuel bar fill: horizontal warning-to-danger gradient.</summary>
    public const string FuelClass = "gauge.fuel";

    /// <summary>Liquid meter well, drawn under the liquid: the <c>panel</c> look (fill and its own hairline border).</summary>
    public const string LiquidClass = "gauge.liquid";

    /// <summary>Liquid meter rim, drawn over the liquid: border only (fill ignored).</summary>
    public const string LiquidRimClass = "gauge.liquid.rim";

    /// <summary>Liquid level line (fill colour).</summary>
    public const string LiquidLevelClass = "gauge.liquid.level";

    /// <summary>Liquid level of contents without a liquid texture (fill colour).</summary>
    public const string LiquidEmptyClass = "gauge.liquid.empty";

    /// <summary>Slot-grid resize grip dots (fill): Normal at rest, Hover while a resize handle is hovered or dragged.</summary>
    public const string GripClass = "window.grip";

    /// <summary>Signal bar of the disconnected dialog (fill), unlit.</summary>
    public const string SignalClass = "system.signal";

    /// <summary>Signal bar of the disconnected dialog (fill), lit (danger: the connection is lost).</summary>
    public const string SignalLitClass = "system.signal.lit";

    /// <summary>
    /// The character window's stats-drawer toggle tab (<c>UixDrawerToggle</c>, audit ST-01): fill, hairline border, chevron colour
    /// (TextColor) per state; the pressed offset moves only the chevron (the tab stays on its host's edge).
    /// </summary>
    public const string DrawerToggleClass = "drawer.toggle";

    /// <summary>Every class of this file, in registration order.</summary>
    public static readonly string[] AllClasses =
    {
        FlameClass, FuelClass, LiquidClass, LiquidRimClass, LiquidLevelClass, LiquidEmptyClass, GripClass, SignalClass, SignalLitClass,
        DrawerToggleClass,
    };

    /// <summary>Danger mixed into warning for a barely burning flame.</summary>
    public const float FlameLowDangerMix = 0.35f;

    /// <summary>Text-muted alpha of an out flame.</summary>
    public const float FlameOutAlpha = 0.45f;

    /// <summary>Text alpha of the liquid level line.</summary>
    public const float LiquidLevelAlpha = 0.35f;

    /// <summary>Text-muted alpha of an untextured liquid level.</summary>
    public const float LiquidEmptyAlpha = 0.5f;

    /// <summary>Text-muted alpha of the resize grip at rest (hover: full text).</summary>
    public const float GripRestAlpha = 0.55f;

    /// <summary>Text-muted alpha of an unlit signal bar.</summary>
    public const float SignalOffAlpha = 0.35f;

    /// <summary>Registers the classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(FlameClass, Flame);
        UixStyleRegistry.Register(FuelClass, Fuel);
        UixStyleRegistry.Register(LiquidClass, Liquid);
        UixStyleRegistry.Register(LiquidRimClass, LiquidRim);
        UixStyleRegistry.Register(LiquidLevelClass, theme => Fill(theme.Colors.Text.MultiplyAlpha(LiquidLevelAlpha)));
        UixStyleRegistry.Register(LiquidEmptyClass, theme => Fill(theme.Colors.TextMuted.MultiplyAlpha(LiquidEmptyAlpha)));
        UixStyleRegistry.Register(GripClass, Grip);
        UixStyleRegistry.Register(SignalClass, theme => Fill(theme.Colors.TextMuted.MultiplyAlpha(SignalOffAlpha)));
        UixStyleRegistry.Register(SignalLitClass, theme => Fill(theme.Colors.Danger));
        UixStyleRegistry.Register(DrawerToggleClass, DrawerToggle);
    }

    /// <summary>Flame: Normal warning mixed <see cref="FlameLowDangerMix"/> toward danger, Active warning, Disabled muted at <see cref="FlameOutAlpha"/>.</summary>
    public static UixStateStyles Flame(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        var low = new UixVisual { TextColor = c.Warning.Mix(c.Danger, FlameLowDangerMix) };
        return new UixStateStyles(low, low, new UixVisual { TextColor = c.Warning }, new UixVisual { TextColor = c.TextMuted.MultiplyAlpha(FlameOutAlpha) });
    }

    /// <summary>Fuel bar: warning to danger, left to right (90 degrees), fully round.</summary>
    public static UixStateStyles Fuel(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { Radius = theme.Radii.Full }.WithGradient(theme.Colors.Warning, theme.Colors.Danger, 90f));
    }

    /// <summary>Liquid meter well: exactly the <c>panel</c> look (raised surface 55 %, 1 px border at 70 %, radius md).</summary>
    public static UixStateStyles Liquid(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixFeedbackStyles.Panel(theme).Normal);
    }

    /// <summary>Liquid meter rim: 1 px border-colour line over the liquid, transparent fill, radius md.</summary>
    public static UixStateStyles LiquidRim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { Radius = theme.Radii.Md, BorderWidth = 1f, BorderColor = theme.Colors.Border }
            .WithFill(UixColor.Transparent));
    }

    /// <summary>Grip: muted at <see cref="GripRestAlpha"/> at rest, text when hovered / dragged.</summary>
    public static UixStateStyles Grip(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual rest = new UixVisual { Radius = theme.Radii.Full }.WithFill(theme.Colors.TextMuted.MultiplyAlpha(GripRestAlpha));
        UixVisual hot = rest.WithFill(theme.Colors.Text);
        return new UixStateStyles(rest, hot, hot, rest);
    }

    /// <summary>
    /// Drawer toggle: the surface with a 1 px border and a muted chevron at rest, radius md (outer corners only, from the control);
    /// hover the raised surface and the text colour; pressed that fill darkened 20 % with the chevron 1 px down
    /// (<see cref="UixItemStates.Pressed"/>, elevation 0); disabled 50 %. The look <c>UixDrawerToggle</c> always drew, now a class.
    /// </summary>
    public static UixStateStyles DrawerToggle(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { Radius = theme.Radii.Md, TextColor = c.TextMuted, BorderColor = c.Border, BorderWidth = 1f }
            .WithFill(c.Surface);
        UixVisual hover = normal.WithFill(c.SurfaceRaised) with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>The flame icon colour at <paramref name="value"/> (0..1; 0 = out), resolved through <see cref="FlameClass"/>.</summary>
    public static UixColor FlameColor(UixTheme theme, float value)
    {
        UixStateStyles s = UixStyleRegistry.Resolve(FlameClass, theme);
        if (!(value > 0.001f))
        {
            return s.Disabled.TextColor;
        }
        return UixColor.Lerp(s.Normal.TextColor, s.Active.TextColor, Math.Clamp(value, 0f, 1f));
    }

    /// <summary>The grip colour at <paramref name="hover"/> 0..1, resolved through <see cref="GripClass"/>.</summary>
    public static UixColor GripColor(UixTheme theme, float hover)
    {
        UixStateStyles s = UixStyleRegistry.Resolve(GripClass, theme);
        float t = float.IsFinite(hover) ? Math.Clamp(hover, 0f, 1f) : 0f;
        return UixColor.Lerp(s.Normal.FillFrom, s.Hover.FillFrom, t);
    }

    /// <summary>A colour-only class's colour (fill with the class opacity folded in).</summary>
    public static UixColor ColorOf(string cls, UixTheme theme) => UixFeedbackStyles.FillOf(cls, theme);

    private static UixStateStyles Fill(UixColor color) => UixStateStyles.Uniform(new UixVisual().WithFill(color));
}
