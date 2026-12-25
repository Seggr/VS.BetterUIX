using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Painting of the tall slider of BetterMods' config editor rows (<see cref="UixTallSliderLayout"/>; classes <c>slider.track</c>,
/// <c>slider.fill</c>, <c>slider</c>). Only a Cairo context, the theme and the scale (px per unscaled length) go in, nothing of the main
/// menu, so that the in-game config editor can be painted with it too.
/// </summary>
internal static class BetterModsRowPaint
{
    /// <summary>The bar at (<paramref name="x"/>, <paramref name="y"/>) + <paramref name="track"/>.</summary>
    public static void SliderTrack(Context ctx, UixRect track, double x, double y, bool enabled, UixTheme theme, double scale)
        => LegacyRestyle.FillVisual(ctx, Bar(UixVanillaControlStyles.SliderTrackClass, enabled, theme), x + track.X, y + track.Y, track.Width, track.Height, scale);

    /// <summary>The filled part, at the context's origin.</summary>
    public static void SliderFill(Context ctx, double width, double height, bool enabled, UixTheme theme, double scale)
        => LegacyRestyle.FillVisual(ctx, Bar(UixVanillaControlStyles.SliderFillClass, enabled, theme), 0, 0, width, height, scale);

    /// <summary>The thumb in the middle of a square of <paramref name="size"/> px.</summary>
    public static void SliderThumb(Context ctx, int size, double diameter, bool enabled, UixTheme theme, double scale)
        => LegacyRestyle.FillVisual(ctx, BetterModsControls.Look(UixFormStyles.SliderClass, theme, enabled), (size - diameter) / 2, (size - diameter) / 2,
            diameter, diameter, scale);

    /// <summary>Edge of the thumb's texture: its diameter and a px on each side.</summary>
    public static int ThumbTextureSize(double diameter) => (int)Math.Ceiling(diameter) + 2;

    /// <summary>The value's colour: on the fill, or beside it on the track.</summary>
    public static UixColor SliderValueColor(UixTheme theme, bool onBar, bool enabled)
        => (onBar ? theme.Colors.OnPrimary : theme.Colors.Text).MultiplyAlpha(enabled ? 1f : UixSelectionStyles.DisabledOpacity);

    /// <summary>A bar has the small corner radius (the slim slider of the class is a pill).</summary>
    private static UixVisual Bar(string cls, bool enabled, UixTheme theme) => BetterModsControls.Look(cls, theme, enabled) with { Radius = theme.Radii.Sm };
}
