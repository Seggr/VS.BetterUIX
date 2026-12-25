using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The style classes of the castable vanilla control subclasses (batch 7c: <see cref="UixToggleButton"/> G11, <see cref="UixDropDown"/> G12,
/// <see cref="UixSliderControl"/> G13), registered in <see cref="UixStyleRegistry"/> so a style document (<c>ModConfig/betteruix-styles/*.json</c>,
/// exported by the playground) can restyle them:
/// <list type="bullet">
/// <item><c>toggle</c> / <c>toggle.on</c> (<see cref="ToggleClass"/> / <see cref="ToggleOnClass"/>): a toggle / icon button off and on
/// (normal / hover / active = pressed / disabled); the text colour tints the label and the vanilla icon.</item>
/// <item><c>dropdown</c> (<see cref="DropDownClass"/>): the closed dropdown field (active = list open); the text colour tints the chevron.</item>
/// <item><c>dropdown.menu</c> (<see cref="DropDownMenuClass"/>): the open list box.</item>
/// <item><c>dropdown.option</c> (<see cref="DropDownOptionClass"/>): one list row: normal, hover (pointer / keyboard row), active (a selected
/// row; its border colour is the check mark colour), disabled.</item>
/// <item><c>dropdown.option.selected</c> (<see cref="DropDownOptionSelectedClass"/>): the selected row of a single-select list: normal and
/// hover. Made from <c>dropdown.option</c>, again whenever that class is registered, until it has a registration of its own
/// (<see cref="DropDownOptionSelected"/>).</item>
/// <item><c>slider.track</c> / <c>slider.fill</c> (<see cref="SliderTrackClass"/> / <see cref="SliderFillClass"/>): the slider track and its
/// filled part up to the thumb (the thumb keeps the existing <c>slider</c> class); <c>slider.value</c> (<see cref="SliderValueClass"/>): the
/// value bubble shown above the thumb while hovering or dragging (also the resting text colour); <c>slider.alarm</c>
/// (<see cref="SliderAlarmClass"/>): the wash over the track from vanilla's alarm value to the end.</item>
/// </list>
/// </summary>
public static class UixVanillaControlStyles
{
    public const string ToggleClass = "toggle";
    public const string ToggleOnClass = "toggle.on";
    public const string DropDownClass = "dropdown";
    public const string DropDownMenuClass = "dropdown.menu";
    public const string DropDownOptionClass = "dropdown.option";
    public const string DropDownOptionSelectedClass = "dropdown.option.selected";
    public const string SliderTrackClass = "slider.track";
    public const string SliderFillClass = "slider.fill";
    public const string SliderValueClass = "slider.value";
    public const string SliderAlarmClass = "slider.alarm";

    /// <summary>Elevation of the open dropdown list.</summary>
    public const float MenuElevation = 3f;

    /// <summary>Alpha of the primary tint of a selected list row (playground <c>LIST_ROW.optionSelectedTint</c>).</summary>
    public const float OptionSelectedTint = 0.16f;

    /// <summary>
    /// How far the hover fill is mixed toward primary on the selected list row under the pointer (playground
    /// <c>LIST_ROW.optionSelectedHoverTint</c>).
    /// </summary>
    public const float OptionSelectedHoverTint = 0.3f;

    /// <summary>Elevation of the slider value bubble.</summary>
    public const float ValueElevation = 2f;

    /// <summary>
    /// Toggle button (<paramref name="on"/> false: raised surface at 60 %, border, md radius, text colour; hover: full surface and the hover
    /// border; pressed: 15 % darker. On: the surface mixed 22 % toward primary with a primary border; hover 30 %, pressed 36 %). Disabled
    /// fades to <see cref="UixFormStyles.DisabledOpacity"/>.
    /// </summary>
    public static UixStateStyles Toggle(UixTheme theme, bool on)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual baseVisual = new UixVisual { TextColor = c.Text, BorderColor = c.Border, BorderWidth = 1f, Radius = theme.Radii.Md };
        if (!on)
        {
            UixVisual normal = baseVisual.WithFill(c.SurfaceRaised.WithAlpha(c.SurfaceRaised.A * 0.6f));
            UixVisual hover = baseVisual.WithFill(c.SurfaceRaised) with { BorderColor = UixFormStyles.HoverBorder(c) };
            UixVisual active = baseVisual.WithFill(c.SurfaceRaised.Darken(0.15f)) with { BorderColor = UixFormStyles.HoverBorder(c) };
            return new UixStateStyles(normal, hover, active, normal with { Opacity = UixFormStyles.DisabledOpacity });
        }
        UixVisual onNormal = baseVisual.WithFill(UixColor.Lerp(c.Surface, c.Primary, 0.22f)) with { BorderColor = c.Primary };
        UixVisual onHover = onNormal.WithFill(UixColor.Lerp(c.Surface, c.Primary, 0.30f));
        UixVisual onActive = onNormal.WithFill(UixColor.Lerp(c.Surface, c.Primary, 0.36f));
        return new UixStateStyles(onNormal, onHover, onActive, onNormal with { Opacity = UixFormStyles.DisabledOpacity });
    }

    /// <summary>
    /// The closed dropdown: the input well (fill, border, md radius, text colour); hover shows the hover border, active (list open) the primary
    /// border; disabled fades to <see cref="UixFormStyles.DisabledOpacity"/>.
    /// </summary>
    public static UixStateStyles DropDown(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { TextColor = c.Text, BorderColor = c.Border, BorderWidth = 1f, Radius = theme.Radii.Md }
            .WithFill(UixFormStyles.WellFill(c));
        UixVisual hover = normal with { BorderColor = UixFormStyles.HoverBorder(c) };
        UixVisual active = normal with { BorderColor = c.Primary };
        return new UixStateStyles(normal, hover, active, normal with { Opacity = UixFormStyles.DisabledOpacity });
    }

    /// <summary>The open list box: the popover surface (raised gradient, border, md radius) at <see cref="MenuElevation"/>.</summary>
    public static UixStateStyles DropDownMenu(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(UixSelectionStyles.RaisedSurface(theme, theme.Radii.Md, MenuElevation));
    }

    /// <summary>
    /// A list row: transparent with the text colour; hover = the menu row highlight (<see cref="UixSelectionStyles.ItemHighlight"/>, sm radius);
    /// active (selected) = primary at <see cref="OptionSelectedTint"/> with the text colour and the primary as border colour (the check mark; no border is drawn); disabled fades.
    /// </summary>
    public static UixStateStyles DropDownOption(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { TextColor = c.Text, BorderColor = UixColor.Transparent, Radius = theme.Radii.Sm }.WithFill(UixColor.Transparent);
        UixVisual hover = normal.WithFill(UixSelectionStyles.ItemHighlight(c, false));
        UixVisual active = normal.WithFill(c.Primary.WithAlpha(c.Primary.A * OptionSelectedTint)) with { BorderColor = c.Primary };
        return new UixStateStyles(normal, hover, active, normal with { Opacity = UixFormStyles.DisabledOpacity });
    }

    /// <summary>
    /// The selected row of a single-select list, derived from <paramref name="option"/> (<c>dropdown.option</c>) so that a style document
    /// written for that class alone keeps restyling the selected row: normal = its active look; hover = its hover look with the fill mixed
    /// <see cref="OptionSelectedHoverTint"/> toward primary, weighted by alpha like CSS <c>color-mix</c> (a transparent hover fill
    /// becomes primary at that share); active = that hover pressed (the list does not draw it: a press picks the row); disabled = the
    /// normal look at the option's disabled opacity.
    /// </summary>
    public static UixStateStyles DropDownOptionSelected(UixTheme theme, UixStateStyles option)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(option);
        UixColor primary = theme.Colors.Primary;
        UixVisual normal = option.Active;
        UixVisual hover = option.Hover.WithGradient(MixByAlpha(option.Hover.FillFrom, primary, OptionSelectedHoverTint),
            MixByAlpha(option.Hover.FillTo, primary, OptionSelectedHoverTint), option.Hover.GradientAngle);
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), normal with { Opacity = option.Disabled.Opacity });
    }

    /// <summary>
    /// CSS <c>color-mix(in srgb, b amount, a)</c>: alpha is interpolated and each colour counts by its share of that alpha. Two opaque
    /// colours give the same as <see cref="UixColor.Lerp"/>.
    /// </summary>
    private static UixColor MixByAlpha(UixColor a, UixColor b, float amount)
    {
        float alpha = a.A + (b.A - a.A) * amount;
        return alpha <= 0f ? UixColor.Transparent : UixColor.Lerp(a, b, b.A * amount / alpha) with { A = alpha };
    }

    /// <summary>
    /// The look of one row of the open list, from the resolved <c>dropdown.option</c> and <c>dropdown.option.selected</c> classes. Only a
    /// single-select list has a selected look: multi-select rows stay neutral, their check box shows the selection.
    /// </summary>
    public static UixVisual ListRow(UixStateStyles option, UixStateStyles selectedOption, bool selected, bool multiSelect, bool hovered)
    {
        ArgumentNullException.ThrowIfNull(option);
        ArgumentNullException.ThrowIfNull(selectedOption);
        UixStateStyles styles = selected && !multiSelect ? selectedOption : option;
        return hovered ? styles.Hover : styles.Normal;
    }

    /// <summary>Slider track: the <see cref="UixFormStyles.SliderTrack"/> gradient, full radius; disabled fades.</summary>
    public static UixStateStyles SliderTrack(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        (UixColor from, UixColor to) = UixFormStyles.SliderTrack(theme.Colors);
        UixVisual normal = new UixVisual { TextColor = theme.Colors.TextMuted, Radius = theme.Radii.Full }.WithGradient(from, to);
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = UixFormStyles.DisabledOpacity } };
    }

    /// <summary>Slider fill: the <see cref="UixFormStyles.SliderRange"/> primary gradient, full radius; disabled fades.</summary>
    public static UixStateStyles SliderFill(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        (UixColor from, UixColor to) = UixFormStyles.SliderRange(theme.Colors);
        UixVisual normal = new UixVisual { TextColor = theme.Colors.OnPrimary, Radius = theme.Radii.Full }.WithGradient(from, to);
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = UixFormStyles.DisabledOpacity } };
    }

    /// <summary>Alarm wash: danger at 45 % (disabled: the wash at half strength), full radius.</summary>
    public static UixStateStyles SliderAlarm(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor danger = theme.Colors.Danger;
        UixVisual normal = new UixVisual { TextColor = danger, Radius = theme.Radii.Full }.WithFill(danger.WithAlpha(danger.A * 0.45f));
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = 0.55f } };
    }

    /// <summary>Value bubble: the popover surface at <see cref="ValueElevation"/> with sm radius and the text colour.</summary>
    public static UixStateStyles SliderValue(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual normal = UixSelectionStyles.RaisedSurface(theme, theme.Radii.Sm, ValueElevation);
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = UixFormStyles.DisabledOpacity } };
    }
}
