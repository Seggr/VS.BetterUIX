using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Style classes of the BetterUIX scrollbar look (<see cref="UixScrollbar"/>, the global vanilla scrollbar restyle, the BetterMods Mods
/// list scrollbar and the main-menu Worlds list): <see cref="TrackClass"/> (the faint pill track) and <see cref="ThumbClass"/> (the pill
/// thumb). The fill colour (<c>FillFrom</c>) is what is drawn; <c>Normal</c> = at rest, <c>Hover</c> = hovered, <c>Active</c> = dragged
/// (the hover animation interpolates Normal to Hover). Defaults = <see cref="UixLegacyStyles.ScrollbarTrack"/> /
/// <see cref="UixLegacyStyles.ScrollbarThumb"/> at hover 0 / 1, so a playground Style export can restyle every themed scrollbar by name.
/// Playground: the <c>.uix-iface-legacy-sb__track</c> / <c>__thumb</c> demo elements carry these classes.
/// </summary>
public static class UixScrollbarStyles
{
    public const string TrackClass = "scrollbar.track";
    public const string ThumbClass = "scrollbar.thumb";

    /// <summary>
    /// Full vanilla scrollbar lane (STYLE-GUIDE 10.4, App. A D24): the bounds width tier C layouts hand to a vanilla
    /// <c>GuiElementScrollbar</c>, which the tier B restyle draws as the full thumb centred in the lane; a hit lane, not a drawn width.
    /// </summary>
    public const float FullLane = 14f;

    /// <summary>Compact vanilla scrollbar lane (D24): chat and vanilla lists (<c>GuiElementCompactScrollbar</c> bounds).</summary>
    public const float CompactLane = 10f;

    /// <summary>Both classes, in registration order.</summary>
    public static readonly string[] AllClasses = { TrackClass, ThumbClass };

    /// <summary>The track: border at 25 % (rest) / 40 % (hover, drag), fully round.</summary>
    public static UixStateStyles Track(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual rest = new UixVisual { Radius = theme.Radii.Full }.WithFill(UixLegacyStyles.ScrollbarTrack(theme, 0f));
        UixVisual hot = rest.WithFill(UixLegacyStyles.ScrollbarTrack(theme, 1f));
        return new UixStateStyles(rest, hot, hot, rest);
    }

    /// <summary>The thumb: the border colour (rest), lightened 18 % (hover, drag), fully round.</summary>
    public static UixStateStyles Thumb(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual rest = new UixVisual { Radius = theme.Radii.Full }.WithFill(UixLegacyStyles.ScrollbarThumb(theme, 0f));
        UixVisual hot = rest.WithFill(UixLegacyStyles.ScrollbarThumb(theme, 1f));
        return new UixStateStyles(rest, hot, hot, rest);
    }

    /// <summary>The track colour at <paramref name="hover"/> 0..1, resolved through <see cref="TrackClass"/> (style documents apply).</summary>
    public static UixColor TrackColor(UixTheme theme, float hover) => Blend(TrackClass, theme, hover);

    /// <summary>The thumb colour at <paramref name="hover"/> 0..1, resolved through <see cref="ThumbClass"/> (style documents apply).</summary>
    public static UixColor ThumbColor(UixTheme theme, float hover) => Blend(ThumbClass, theme, hover);

    private static UixColor Blend(string cls, UixTheme theme, float hover)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixStateStyles s = UixStyleRegistry.Resolve(cls, theme);
        float t = float.IsFinite(hover) ? Math.Clamp(hover, 0f, 1f) : 0f;
        UixColor color = UixColor.Lerp(s.Normal.FillFrom, s.Hover.FillFrom, t);
        float opacity = s.Normal.Opacity + (s.Hover.Opacity - s.Normal.Opacity) * t;
        return color.MultiplyAlpha(Math.Clamp(opacity, 0f, 1f));
    }
}
