using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

public enum UixButtonVariant
{
    Primary,
    Secondary,
    Outline,
    Ghost,
    Danger,
}

public enum UixButtonSize
{
    Sm,
    Md,
    Lg,
}

/// <summary>Size-dependent button metrics in unscaled pixels.</summary>
public readonly record struct UixButtonMetrics(float Height, float PaddingX, float FontSize, float Radius);

/// <summary>Pure style resolution for <see cref="UixButton"/> (shadcn-like variants and sizes).</summary>
public static class UixButtonStyles
{
    public static string ClassName(UixButtonVariant variant) => "button." + variant.ToString().ToLowerInvariant();

    // Spacing steps of the size ramp (playground BUTTON_METRICS; controls.css .uix-btn--{size} --_h / --_px = space-base x step; PG-03).

    /// <summary>Height of a small button, in spacing steps (7 = 28 at the default base).</summary>
    public const float SmHeightStep = 7f;

    /// <summary>Horizontal padding of a small button, in spacing steps.</summary>
    public const float SmPaddingStep = 3f;

    /// <summary>Height of a medium button, in spacing steps (9 = 36 at the default base).</summary>
    public const float MdHeightStep = 9f;

    /// <summary>Horizontal padding of a medium button, in spacing steps.</summary>
    public const float MdPaddingStep = 4f;

    /// <summary>Height of a large button, in spacing steps (11 = 44 at the default base).</summary>
    public const float LgHeightStep = 11f;

    /// <summary>Horizontal padding of a large button, in spacing steps.</summary>
    public const float LgPaddingStep = 6f;

    /// <summary>Icon edge = this x the size's font size, snapped to the §10.3 icon scale (<see cref="UixButton.IconSize"/>).</summary>
    public const float IconFontRatio = 0.95f;

    /// <summary>Height / horizontal padding / font size / radius per size (Tailwind h-8/h-9/h-11 scale).</summary>
    public static UixButtonMetrics Metrics(UixButtonSize size, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixSpacing s = theme.Spacing;
        UixFontSizes f = theme.Typography.Sizes;
        return size switch
        {
            UixButtonSize.Sm => new UixButtonMetrics(s.Get(SmHeightStep), s.Get(SmPaddingStep), f.Sm, theme.Radii.Md),
            UixButtonSize.Md => new UixButtonMetrics(s.Get(MdHeightStep), s.Get(MdPaddingStep), f.Base, theme.Radii.Md),
            UixButtonSize.Lg => new UixButtonMetrics(s.Get(LgHeightStep), s.Get(LgPaddingStep), f.Lg, theme.Radii.Lg),
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
        };
    }

    /// <summary>
    /// <paramref name="styles"/> with every state's corner radius set to the <paramref name="size"/>'s
    /// <see cref="UixButtonMetrics.Radius"/> (playground <c>.uix-btn--{size}</c> <c>--_r</c>). The registered
    /// <c>button.*</c> classes carry no radius; every control drawing a button-sized shape applies this.
    /// </summary>
    public static UixStateStyles WithSizeRadius(UixStateStyles styles, UixButtonSize size, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(styles);
        float radius = Metrics(size, theme).Radius;
        return new UixStateStyles(
            styles.Normal with { Radius = radius },
            styles.Hover with { Radius = radius },
            styles.Active with { Radius = radius },
            styles.Disabled with { Radius = radius });
    }

    /// <summary>Auto width: text width plus horizontal padding on both sides (unscaled pixels).</summary>
    public static float AutoWidth(float textWidth, UixButtonMetrics metrics, float minWidth = 0f)
        => Math.Max(minWidth, MathF.Ceiling(textWidth + 2f * metrics.PaddingX));

    public static UixStateStyles For(UixButtonVariant variant, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return variant switch
        {
            UixButtonVariant.Primary => Filled(c.Primary, c.OnPrimary, c),
            UixButtonVariant.Danger => Filled(c.Danger, c.OnDanger, c),
            UixButtonVariant.Secondary => Secondary(c),
            UixButtonVariant.Outline => Outline(c),
            UixButtonVariant.Ghost => Ghost(c),
            _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, null),
        };
    }

    /// <summary>
    /// Hover direction for a filled control: true (darken the fill) when the text is lighter than the fill, since
    /// lightening the fill would then cut the text contrast (light text on a red danger button); false (lighten, the
    /// classic hover) when the text is darker. Compares WCAG relative luminance; mirrored by the playground's
    /// <c>hoverDarkens</c> in theme.js.
    /// </summary>
    public static bool HoverDarkens(UixColor fill, UixColor text) => text.RelativeLuminance() > fill.RelativeLuminance();

    /// <summary>
    /// Solid accent button with a subtle top-to-bottom sheen; darker and pressed-in when active. Hover shifts the fill
    /// away from the text colour (<see cref="HoverDarkens"/>): lighter (white 16% top to 2% bottom) under dark text,
    /// darker (black 2% top to 16% bottom, the mirror image, keeping the lighter top edge) under light text. Disabled is the
    /// neutral disabled recipe (<see cref="NeutralDisabled"/>).
    /// </summary>
    private static UixStateStyles Filled(UixColor fill, UixColor text, UixColorTokens c)
    {
        UixVisual normal = new UixVisual
        {
            TextColor = text,
            Elevation = 1f,
        }.WithGradient(fill.Lighten(0.08f), fill.Darken(0.06f));

        UixVisual hover = (HoverDarkens(fill, text)
            ? normal.WithGradient(fill.Darken(0.02f), fill.Darken(0.16f))
            : normal.WithGradient(fill.Lighten(0.16f), fill.Lighten(0.02f))) with { Elevation = 2f };
        UixVisual active = normal.WithGradient(fill.Darken(0.12f), fill.Darken(0.04f)) with { Elevation = 0f, OffsetY = 1f };
        return new UixStateStyles(normal, hover, active, NeutralDisabled(c));
    }

    /// <summary>
    /// The neutral disabled recipe of filled variants (STYLE-GUIDE 4.4, App. A D7, audit CO-04): fill <c>surface-raised</c>, label
    /// <c>text-muted</c>, elevation 0, no opacity fade (5.56:1 on Ash &amp; Blood, where the old opacity .5 fade measured 1.65:1).
    /// </summary>
    public static UixVisual NeutralDisabled(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return new UixVisual { TextColor = c.TextMuted, Elevation = 0f }.WithFill(c.SurfaceRaised);
    }

    private static UixStateStyles Secondary(UixColorTokens c)
    {
        UixVisual normal = new UixVisual
        {
            TextColor = c.OnSecondary,
            BorderColor = c.Border.WithAlpha(c.Border.A * 0.6f),
            BorderWidth = 1f,
            Elevation = 1f,
        }.WithFill(c.Secondary);

        UixVisual hover = normal.WithFill(c.Secondary.Lighten(0.08f)) with { Elevation = 1f };
        UixVisual active = normal.WithFill(c.Secondary.Darken(0.15f)) with { Elevation = 0f, OffsetY = 1f };
        UixVisual disabled = normal with { Elevation = 0f, Opacity = 0.5f };
        return new UixStateStyles(normal, hover, active, disabled);
    }

    private static UixStateStyles Outline(UixColorTokens c)
    {
        UixVisual normal = new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border,
            BorderWidth = 1f,
        }.WithFill(c.Background.WithAlpha(0f));

        UixVisual hover = normal.WithFill(c.SurfaceRaised) with { BorderColor = c.Border.Lighten(0.1f) };
        UixVisual active = normal.WithFill(c.SurfaceRaised.Darken(0.2f)) with { OffsetY = 1f };
        UixVisual disabled = normal with { Opacity = 0.5f };
        return new UixStateStyles(normal, hover, active, disabled);
    }

    private static UixStateStyles Ghost(UixColorTokens c)
    {
        UixVisual normal = new UixVisual
        {
            TextColor = c.Text,
        }.WithFill(c.SurfaceRaised.WithAlpha(0f));

        UixVisual hover = normal.WithFill(c.SurfaceRaised);
        UixVisual active = normal.WithFill(c.SurfaceRaised.Darken(0.2f)) with { OffsetY = 1f };
        // CO-04 (STYLE-GUIDE 4.4, D7): muted text needs opacity >= .6 to keep 3:1 (.5 measured 2.59:1).
        UixVisual disabled = normal with { TextColor = c.TextMuted, Opacity = UixFormStyles.DisabledMutedOpacity };
        return new UixStateStyles(normal, hover, active, disabled);
    }
}

/// <summary>Pure style resolution for <see cref="UixCard"/>.</summary>
public static class UixCardStyles
{
    public const string DefaultClass = "card";
    public const string RaisedClass = "card.raised";

    /// <summary>
    /// Surface (or raised surface) with a hairline border and large radius. Normal sits at elevation 1;
    /// Hover is a lifted variant used only when the card has hover-lift enabled.
    /// </summary>
    public static UixStateStyles Card(UixTheme theme, bool raised)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor fill = raised ? c.SurfaceRaised : c.Surface;
        UixVisual normal = new UixVisual
        {
            TextColor = c.Text,
            BorderColor = raised ? c.Border : c.Border.WithAlpha(c.Border.A * 0.7f),
            BorderWidth = 1f,
            Radius = theme.Radii.Lg,
            Elevation = 1f,
        }.WithGradient(fill.Lighten(0.02f), fill);

        UixVisual hover = normal with { Elevation = 2f, OffsetY = -2f, BorderColor = c.Border.Lighten(0.12f) };
        UixVisual disabled = normal with { Opacity = 0.6f };
        return new UixStateStyles(normal, hover, normal, disabled);
    }

    /// <summary>Applies a card's elevation and hover-lift options to the class styles.</summary>
    public static UixStateStyles WithElevation(UixStateStyles styles, float elevation, bool hoverLift)
    {
        ArgumentNullException.ThrowIfNull(styles);
        float level = Math.Clamp(elevation, 0f, UixElevation.MaxLevel);
        UixVisual normal = styles.Normal with { Elevation = level };
        UixVisual hover = hoverLift
            ? styles.Hover with { Elevation = Math.Min(UixElevation.MaxLevel, level + 1f) }
            : normal;
        return new UixStateStyles(normal, hover, normal, styles.Disabled with { Elevation = level });
    }
}
