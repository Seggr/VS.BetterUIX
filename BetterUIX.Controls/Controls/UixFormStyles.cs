using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

public enum UixInputSize
{
    Sm,
    Md,
}

/// <summary>Size-dependent text field metrics in unscaled pixels.</summary>
public readonly record struct UixInputMetrics(float Height, float PaddingX, float FontSize, float Radius);

/// <summary>
/// Fixed geometry of the form controls in unscaled pixels (the playground's controls.css values) plus
/// the token-derived text field metrics. Pure: no GL or Cairo.
/// </summary>
public static class UixFormMetrics
{
    /// <summary>Checkbox / radio box edge (18px).</summary>
    public const float CheckSize = 18f;

    /// <summary>Check / minus glyph size inside a checked checkbox (14px).</summary>
    public const float CheckIconSize = 14f;

    /// <summary>Inset of the radio dot from the radio's edge (3px).</summary>
    public const float RadioDotInset = 3f;

    public const float SwitchWidth = 36f;
    public const float SwitchHeight = 20f;
    public const float SwitchThumbSize = 16f;

    /// <summary>
    /// Gap between the switch track's outer edge and the thumb (2px): the 1px track border plus the thumb's
    /// 1px left/top offset inside it (playground <c>.uix-switch::before { top: 1px; left: 1px }</c>), which also
    /// centres the 16px thumb vertically in the 20px track.
    /// </summary>
    public const float SwitchThumbInset = 2f;

    /// <summary>Horizontal thumb travel from off to on (16px).</summary>
    public const float SwitchTravel = SwitchWidth - SwitchThumbSize - 2f * SwitchThumbInset;

    public const float SliderHeight = 20f;
    public const float SliderTrackHeight = 6f;
    public const float SliderThumbSize = 18f;
    public const float SliderThumbBorder = 2f;

    /// <summary>Width of the translucent primary halo around a hovered / dragged thumb (5px).</summary>
    public const float SliderHaloWidth = 5f;

    /// <summary>Thumb scale while dragged (1.08).</summary>
    public const float SliderDragScale = 1.08f;

    /// <summary>Gap between the thumb's top edge and the value tooltip (8px).</summary>
    public const float SliderTooltipGap = 8f;

    /// <summary>Vertical slide of the tooltip while it fades in (4px).</summary>
    public const float SliderTooltipSlide = 4f;

    public const float SliderTooltipPaddingY = 2f;

    /// <summary>Icon size of the leading search icon and the field error icon.</summary>
    public const float FieldIconSize = 16f;

    public const float ActionIconSize = 14f;

    /// <summary>Gap between the toggle control (box / track) and its label (spacing step 2).</summary>
    public static float ToggleGap(UixTheme theme) => Spacing(theme).Get(2);

    /// <summary>Gap between a field and its helper / error line (spacing step 1.5).</summary>
    public static float HelperGap(UixTheme theme) => Spacing(theme).Get(1.5f);

    /// <summary>Gap between the error icon and the error text (spacing step 1).</summary>
    public static float HelperIconGap(UixTheme theme) => Spacing(theme).Get(1);

    /// <summary>Text field height / horizontal padding / font size / radius (h 9 or h 7 times the spacing base).</summary>
    public static UixInputMetrics Input(UixInputSize size, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixSpacing s = theme.Spacing;
        UixFontSizes f = theme.Typography.Sizes;
        return size switch
        {
            UixInputSize.Md => new UixInputMetrics(s.Get(9), s.Get(3), f.Base, theme.Radii.Md),
            UixInputSize.Sm => new UixInputMetrics(s.Get(7), s.Get(2), f.Sm, theme.Radii.Md),
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        };
    }

    /// <summary>Width of a number input's - / + stepper (spacing step 9).</summary>
    public static float StepperWidth(UixTheme theme) => Spacing(theme).Get(9);

    /// <summary>Edge of an input-group action button such as the search clear button (spacing step 7).</summary>
    public static float ActionSize(UixTheme theme) => Spacing(theme).Get(7);

    /// <summary>Right margin of an input-group action button (spacing step 1).</summary>
    public static float ActionMargin(UixTheme theme) => Spacing(theme).Get(1);

    /// <summary>Text area minimum height (spacing step 24).</summary>
    public static float TextAreaMinHeight(UixTheme theme) => Spacing(theme).Get(24);

    /// <summary>Text area vertical padding (spacing step 2).</summary>
    public static float TextAreaPaddingY(UixTheme theme) => Spacing(theme).Get(2);

    private static UixSpacing Spacing(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Spacing;
    }
}

/// <summary>
/// Pure style resolution for the form controls (input, checkbox, radio, switch, slider). The visuals
/// follow the playground spec (controls.css). For toggles the visual describes the control part (box,
/// circle or track); its <see cref="UixVisual.TextColor"/> is the label colour.
/// </summary>
public static class UixFormStyles
{
    public const string InputClass = "input";
    public const string InputInvalidClass = "input.invalid";

    /// <summary>
    /// A square action inside a text field (the search field's clear button and its trailing action icon, <see cref="UixSearchInput"/>;
    /// playground <c>.uix-input-group__action</c>): fill + icon colour per state (<see cref="InputAction"/>).
    /// </summary>
    public const string InputActionClass = "input.action";
    public const string CheckboxClass = "checkbox";
    public const string CheckboxCheckedClass = "checkbox.checked";
    public const string RadioClass = "radio";
    public const string RadioCheckedClass = "radio.checked";
    public const string SwitchClass = "switch";
    public const string SwitchCheckedClass = "switch.checked";
    public const string SliderClass = "slider";
    public const string LabelClass = "label";

    /// <summary>Secondary text (muted labels, alert / panel bodies, toggle descriptions), audit CL-04.</summary>
    public const string LabelMutedClass = "label.muted";

    /// <summary>Error text label (<see cref="UixLabelTone.Danger"/>), audit CL-04.</summary>
    public const string LabelDangerClass = "label.danger";

    /// <summary>The label class of a tone: <c>label</c>, <c>label.muted</c> or <c>label.danger</c>.</summary>
    public static string LabelClassFor(UixLabelTone tone) => tone switch
    {
        UixLabelTone.Muted => LabelMutedClass,
        UixLabelTone.Danger => LabelDangerClass,
        _ => LabelClass,
    };

    /// <summary>The secondary text colour as drawn: <see cref="LabelMutedClass"/> TextColor (style documents apply).</summary>
    public static UixColor MutedTextColor(UixTheme theme) => UixStyleRegistry.Resolve(LabelMutedClass, theme).Normal.TextColor;

    /// <summary>Opacity of disabled form controls (whole control, label included).</summary>
    public const float DisabledOpacity = 0.5f;

    /// <summary>
    /// Opacity of disabled <c>text-muted</c> text (STYLE-GUIDE 4.4, App. A D7, audit CO-04): muted text at <see cref="DisabledOpacity"/>
    /// .5 measures 2.59:1 on Ash &amp; Blood; at .6 it reaches 3.15:1 (the 3:1 disabled floor).
    /// </summary>
    public const float DisabledMutedOpacity = 0.6f;

    /// <summary>
    /// The fade of <c>text-muted</c> text inside a control that fades as a whole while disabled (STYLE-GUIDE 4.4, audit CO-04): the
    /// control's current fade <paramref name="fade"/> (animating 1 -> <paramref name="controlDisabledOpacity"/>) rescaled so a fully
    /// disabled control shows its muted text at <paramref name="mutedDisabledOpacity"/> (<c>label.muted</c> Disabled, .6) instead of the
    /// control's .5: <c>min(1, fade * muted / control)</c>. A non-positive or non-finite control opacity leaves <paramref name="fade"/>
    /// as it is. Pure.
    /// </summary>
    public static float DisabledMutedFade(float fade, float controlDisabledOpacity, float mutedDisabledOpacity)
    {
        if (!(controlDisabledOpacity > 0f) || !float.IsFinite(controlDisabledOpacity) || !float.IsFinite(mutedDisabledOpacity))
        {
            return fade;
        }
        return Math.Min(1f, fade * mutedDisabledOpacity / controlDisabledOpacity);
    }

    /// <summary>Opacity of a disabled stepper / action inside an enabled field.</summary>
    public const float DisabledPartOpacity = 0.4f;

    /// <summary>Translucent well fill of inputs and unchecked boxes: background at 60% alpha.</summary>
    public static UixColor WellFill(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Background.WithAlpha(c.Background.A * 0.6f);
    }

    /// <summary>Field border on hover: border mixed 25% towards white.</summary>
    public static UixColor HoverBorder(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Border.Mix(UixColor.White, 0.25f);
    }

    /// <summary>Checkbox / radio / hovered switch border: border mixed 30% towards white.</summary>
    public static UixColor ControlBorder(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Border.Mix(UixColor.White, 0.3f);
    }

    /// <summary>Error text and error focus ring: danger mixed 20% towards white.</summary>
    public static UixColor ErrorText(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Danger.Mix(UixColor.White, 0.2f);
    }

    /// <summary>Placeholder colour: muted text at 80% alpha.</summary>
    public static UixColor Placeholder(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.TextMuted.MultiplyAlpha(0.8f);
    }

    /// <summary>Text label: the text colour; disabled (e.g. the label of a disabled field) fades to 50%.</summary>
    public static UixStateStyles Label(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var normal = new UixVisual { TextColor = theme.Colors.Text };
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = DisabledOpacity } };
    }

    /// <summary><c>label.muted</c>: text-muted, disabled fades to <see cref="DisabledMutedOpacity"/> (60 %, CO-04).</summary>
    public static UixStateStyles LabelMuted(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var normal = new UixVisual { TextColor = theme.Colors.TextMuted };
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = DisabledMutedOpacity } };
    }

    /// <summary><c>label.danger</c>: <see cref="ErrorText"/>, disabled fades to 50 %.</summary>
    public static UixStateStyles LabelDanger(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var normal = new UixVisual { TextColor = ErrorText(theme.Colors) };
        return UixStateStyles.Uniform(normal) with { Disabled = normal with { Opacity = DisabledOpacity } };
    }

    /// <summary>
    /// Text field chrome (also input groups: search, number, text area): translucent well, hairline
    /// border inside the shape, radius md, no shadow. Hover lightens the border; pressed (ST-01) keeps the hover border and darkens
    /// the well 20 % without moving (the editor draws text and caret at the rest position); invalid uses the danger border in
    /// every state; disabled fades to 50%.
    /// </summary>
    public static UixStateStyles Input(UixTheme theme, bool invalid)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = c.Text,
            BorderColor = invalid ? c.Danger : c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
        }.WithFill(WellFill(c));
        UixVisual hover = invalid ? normal : normal with { BorderColor = HoverBorder(c) };
        UixVisual pressed = hover.WithFill(UixItemStates.PressedWash(WellFill(c)));
        UixVisual disabled = normal with { Opacity = DisabledOpacity };
        return new UixStateStyles(normal, hover, pressed, disabled);
    }

    /// <summary>
    /// <see cref="InputActionClass"/>: an action inside a field (clear button, trailing action icon). Transparent at rest with the muted
    /// icon (<see cref="UixVisual.TextColor"/>), the raised surface and text-coloured icon on hover, 20 % darker while pressed (or while
    /// the action's menu is open), radius sm; a disabled action fades to <see cref="DisabledPartOpacity"/>. Same colours as
    /// <see cref="PartFill"/> with <c>transparentAtRest</c>.
    /// </summary>
    public static UixStateStyles InputAction(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = c.TextMuted,
            BorderColor = UixColor.Transparent,
            Radius = theme.Radii.Sm,
        }.WithFill(PartFill(c, hovered: false, pressed: false, transparentAtRest: true));
        UixVisual hover = normal.WithFill(PartFill(c, hovered: true, pressed: false, transparentAtRest: true)) with { TextColor = c.Text };
        UixVisual pressed = normal.WithFill(PartFill(c, hovered: true, pressed: true, transparentAtRest: true)) with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, pressed, normal with { Opacity = DisabledPartOpacity });
    }

    /// <summary>
    /// Checkbox box: well + light border; hover (unchecked) shows the focus-ring colour; checked fills primary; pressed (ST-01)
    /// darkens the fill 20 %, moves 1 px down, elevation 0 (<see cref="UixItemStates.Pressed"/>).
    /// </summary>
    public static UixStateStyles Checkbox(UixTheme theme, bool isChecked)
        => Box(theme, isChecked, theme?.Radii.Sm ?? 0f, fillWhenChecked: true);

    /// <summary>Radio circle: like the checkbox, but checked keeps the well fill (the dot is drawn on top).</summary>
    public static UixStateStyles Radio(UixTheme theme, bool isChecked)
        => Box(theme, isChecked, theme?.Radii.Full ?? 0f, fillWhenChecked: false);

    private static UixStateStyles Box(UixTheme theme, bool isChecked, float radius, bool fillWhenChecked)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = c.Text,
            BorderColor = isChecked ? c.Primary : ControlBorder(c),
            BorderWidth = 1f,
            Radius = radius,
            Elevation = isChecked && fillWhenChecked ? 1f : 0f,
        }.WithFill(isChecked && fillWhenChecked ? c.Primary : WellFill(c));
        UixVisual hover = isChecked ? normal : normal with { BorderColor = c.FocusRing };
        UixVisual disabled = normal with { Opacity = DisabledOpacity };
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), disabled);
    }

    /// <summary>
    /// Switch track: raised surface with a border, primary when on; hover lightens the border; pressed (ST-01) darkens the track
    /// 20 % and moves it (and the thumb) 1 px down.
    /// </summary>
    public static UixStateStyles Switch(UixTheme theme, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = c.Text,
            BorderColor = isChecked ? c.Primary : c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Full,
        }.WithFill(isChecked ? c.Primary : c.SurfaceRaised);
        UixVisual hover = normal with { BorderColor = ControlBorder(c) };
        UixVisual disabled = normal with { Opacity = DisabledOpacity };
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), disabled);
    }

    /// <summary>Switch thumb colour: text colour when off, on-primary when on.</summary>
    public static UixColor SwitchThumb(UixColorTokens c, bool isChecked)
    {
        ArgumentNullException.ThrowIfNull(c);
        return isChecked ? c.OnPrimary : c.Text;
    }

    /// <summary>
    /// Slider thumb: light disc with a 2px primary border at elevation 1. Per-thumb hover / drag emphasis
    /// (elevation 2, halo, scale) is animated by the slider itself; the element states only fade the
    /// whole slider when disabled.
    /// </summary>
    public static UixStateStyles SliderThumb(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual
        {
            TextColor = c.TextMuted,
            BorderColor = c.Primary,
            BorderWidth = UixFormMetrics.SliderThumbBorder,
            Radius = theme.Radii.Full,
            Elevation = 1f,
        }.WithFill(c.Text);
        UixVisual disabled = normal with { Opacity = DisabledOpacity };
        return new UixStateStyles(normal, normal, normal, disabled);
    }

    /// <summary>Slider track: raised surface, darker at the top to suggest the CSS inset shadow.</summary>
    public static (UixColor From, UixColor To) SliderTrack(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return (c.SurfaceRaised.Darken(0.3f), c.SurfaceRaised);
    }

    /// <summary>Slider filled range: primary with a subtle sheen (92% / 94% mixes).</summary>
    public static (UixColor From, UixColor To) SliderRange(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return (c.Primary.Lighten(0.08f), c.Primary.Darken(0.06f));
    }

    /// <summary>Halo around an emphasised slider thumb: primary at 22% alpha.</summary>
    public static UixColor SliderHalo(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Primary.WithAlpha(c.Primary.A * 0.22f);
    }

    /// <summary>
    /// Fill of a number-input stepper / input-group action: raised surface at 55% alpha (transparent for
    /// actions) at rest, full raised surface on hover, 20% darker while pressed.
    /// </summary>
    public static UixColor PartFill(UixColorTokens c, bool hovered, bool pressed, bool transparentAtRest)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (pressed)
        {
            return c.SurfaceRaised.Darken(0.2f);
        }
        if (hovered)
        {
            return c.SurfaceRaised;
        }
        return transparentAtRest ? c.SurfaceRaised.WithAlpha(0f) : c.SurfaceRaised.WithAlpha(c.SurfaceRaised.A * 0.55f);
    }
}
