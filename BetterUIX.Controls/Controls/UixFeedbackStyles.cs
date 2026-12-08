using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>Badge look (playground <c>.uix-badge</c> modifiers).</summary>
public enum UixBadgeVariant
{
    Primary,
    Secondary,
    Outline,

    /// <summary>Tinted with the primary colour.</summary>
    Info,
    Success,
    Warning,
    Danger,

    /// <summary>Count anchored on another control: the neutral count pill (surface-raised, muted text; CO-06), 18px, ringed with the surface.</summary>
    Count,
}

/// <summary>Size of a chip.</summary>
public enum UixChipSize
{
    /// <summary>26px, sm text.</summary>
    Md,

    /// <summary>22px, xs text.</summary>
    Sm,
}

/// <summary>
/// Pure visuals and metrics of the feedback and container controls (playground controls.css "Feedback",
/// "Overlays" and <c>.uix-panel</c>), unscaled pixels. CSS <c>color-mix(in srgb, X p%, Y)</c> maps to
/// <c>UixColor.Lerp(Y, X, p)</c> and a mix with <c>transparent</c> to X at p alpha.
/// </summary>
public static class UixFeedbackStyles
{
    public const string ChipClass = "chip";
    public const string ChipSelectedClass = "chip.selected";
    public const string PanelClass = "panel";

    // Helper looks registered as classes (audit CL-01, wave 3): the builders below are the defaults, draw code resolves the
    // class (Resolved* / *Color accessors) so a style document can restyle the look by name.
    public const string TooltipClass = "tooltip";
    public const string ToastClass = "toast";
    public const string ProgressTrackClass = "progress.track";
    public const string SkeletonClass = "skeleton";

    /// <summary>Skeleton shimmer highlight: the class's fill colour is the moving highlight.</summary>
    public const string ShimmerClass = "skeleton.shimmer";

    /// <summary>Divider hairline of panels, alerts, modal and window title bars: the class's fill colour.</summary>
    public const string DividerClass = "divider";

    // Badge.
    public const float BadgeHeight = 22f;
    /// <summary>Count badge: the neutral count pill (STYLE-GUIDE 10.1, audit CO-06): 18 tall (<see cref="UixNavigationStyles.CountHeight"/>).</summary>
    public const float CountBadgeHeight = UixNavigationStyles.CountHeight;

    /// <summary>Count badge horizontal padding: 6 (<see cref="UixNavigationStyles.CountPaddingX"/>; was 5 before CO-06).</summary>
    public const float CountBadgePaddingX = UixNavigationStyles.CountPaddingX;

    /// <summary>Count badge minimum width: 20 (<see cref="UixNavigationStyles.CountMinWidth"/>; was the height 18 before CO-06).</summary>
    public const float CountBadgeMinWidth = UixNavigationStyles.CountMinWidth;
    public const float BadgeIconSize = 12f;
    public const float BadgeDotSize = 6f;
    public const float BadgeGap = 4f;

    /// <summary>Offset of a count badge's top-right corner outside its anchor (-7px, -7px).</summary>
    public const float CountBadgeOffset = 7f;

    /// <summary>Ring around a count badge, cutting it out of its anchor (box-shadow 0 0 0 2px surface; surface-raised before CO-06, when it
    /// matched the neutral pill's own fill).</summary>
    public const float CountBadgeRing = 2f;

    // Chip.
    public const float ChipIconSize = 14f;
    public const float ChipRemoveSize = 18f;
    public const float ChipRemoveSizeSm = 16f;
    public const float ChipGap = 4f;
    public const float ChipSmPaddingLeft = 8f;
    public const float ChipSmPaddingRight = 4f;

    // Alert.
    public const float AlertIconSize = 18f;
    public const float CalloutAccentWidth = 3f;

    // Progress, spinner, skeleton.
    public const float ProgressHeight = 8f;
    public const float ProgressHeightLg = 12f;
    public const float SkeletonHeight = 14f;

    // Tooltip.
    public const float TooltipMaxWidth = 260f;
    public const float TooltipOffset = 8f;

    // Toast.
    public const float ToastWidth = 340f;
    public const float ToastIconSize = 18f;
    public const float ToastTimerHeight = 2f;

    public static string BadgeClass(UixBadgeVariant variant) => "badge." + variant.ToString().ToLowerInvariant();

    public static string AlertClass(UixFeedbackTone tone, bool callout)
        => (callout ? "callout." : "alert.") + tone.ToString().ToLowerInvariant();

    /// <summary>Progress bar class names, indexed by <see cref="UixFeedbackTone"/> (no allocation on draw paths).</summary>
    private static readonly string[] ProgressBarClasses = BuildProgressBarClasses();

    /// <summary>Progress bar class of a tone: <c>progress.bar.{info,success,warning,danger}</c> (cached string per tone).</summary>
    public static string ProgressBarClass(UixFeedbackTone tone)
    {
        int i = (int)tone;
        return (uint)i < (uint)ProgressBarClasses.Length ? ProgressBarClasses[i] : "progress.bar." + tone.ToString().ToLowerInvariant();
    }

    private static string[] BuildProgressBarClasses()
    {
        UixFeedbackTone[] tones = Enum.GetValues<UixFeedbackTone>();
        int max = 0;
        foreach (UixFeedbackTone t in tones)
        {
            max = Math.Max(max, (int)t);
        }
        var names = new string[max + 1];
        foreach (UixFeedbackTone t in tones)
        {
            names[(int)t] = "progress.bar." + t.ToString().ToLowerInvariant();
        }
        return names;
    }

    /// <summary>The CL-01 helper-look classes, in registration order (progress bars once per tone).</summary>
    public static readonly string[] HelperClasses =
    {
        TooltipClass, ToastClass, ProgressTrackClass,
        "progress.bar.info", "progress.bar.success", "progress.bar.warning", "progress.bar.danger",
        SkeletonClass, ShimmerClass, DividerClass,
    };

    public static float ChipHeight(UixChipSize size) => size == UixChipSize.Sm ? 22f : 26f;

    /// <summary>Chip horizontal padding (md: space 2.5 both sides; sm: 8 left, 4 right).</summary>
    public static (float Left, float Right) ChipPadding(UixChipSize size, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return size == UixChipSize.Sm ? (ChipSmPaddingLeft, ChipSmPaddingRight) : (theme.Spacing.Get(2.5f), theme.Spacing.Get(2.5f));
    }

    /// <summary>The tone's colour: info uses primary.</summary>
    public static UixColor ToneColor(UixColorTokens c, UixFeedbackTone tone)
    {
        ArgumentNullException.ThrowIfNull(c);
        return tone switch
        {
            UixFeedbackTone.Success => c.Success,
            UixFeedbackTone.Warning => c.Warning,
            UixFeedbackTone.Danger => c.Danger,
            _ => c.Primary,
        };
    }

    /// <summary>The default icon of a tone (info, check-circle, alert-triangle, x-circle).</summary>
    public static UixIcon ToneIcon(UixFeedbackTone tone) => tone switch
    {
        UixFeedbackTone.Success => UixIcon.CheckCircle,
        UixFeedbackTone.Warning => UixIcon.AlertTriangle,
        UixFeedbackTone.Danger => UixIcon.XCircle,
        _ => UixIcon.Info,
    };

    /// <summary>Icon colour of alerts and toasts: tone 75%, white 25%.</summary>
    public static UixColor ToneIconColor(UixColorTokens c, UixFeedbackTone tone) => ToneColor(c, tone).Lighten(0.25f);

    /// <summary>Text of tinted badges: tone 65%, white 35%.</summary>
    public static UixColor ToneTextColor(UixColorTokens c, UixFeedbackTone tone) => ToneColor(c, tone).Lighten(0.35f);

    /// <summary>A colour mixed with <c>transparent</c>: the same colour at <paramref name="amount"/> of its alpha.</summary>
    public static UixColor Fade(UixColor color, float amount) => color.MultiplyAlpha(Math.Clamp(amount, 0f, 1f));

    private static UixFeedbackTone? BadgeTone(UixBadgeVariant v) => v switch
    {
        UixBadgeVariant.Info => UixFeedbackTone.Info,
        UixBadgeVariant.Success => UixFeedbackTone.Success,
        UixBadgeVariant.Warning => UixFeedbackTone.Warning,
        UixBadgeVariant.Danger => UixFeedbackTone.Danger,
        _ => null,
    };

    /// <summary>Badge visual (uniform in every state): pill, xs button-weight text.</summary>
    public static UixStateStyles Badge(UixBadgeVariant variant, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        var v = new UixVisual { Radius = theme.Radii.Full, BorderWidth = 1f, BorderColor = UixColor.Transparent };
        UixFeedbackTone? tone = BadgeTone(variant);
        if (tone.HasValue)
        {
            UixColor t = ToneColor(c, tone.Value);
            v = v.WithFill(Fade(t, 0.18f)) with { BorderColor = Fade(t, 0.45f), TextColor = ToneTextColor(c, tone.Value) };
        }
        else
        {
            v = variant switch
            {
                UixBadgeVariant.Secondary => v.WithFill(c.Secondary) with { TextColor = c.OnSecondary, BorderColor = Fade(c.Border, 0.6f) },
                UixBadgeVariant.Outline => v.WithFill(UixColor.Transparent) with { TextColor = c.Text, BorderColor = c.Border },
                // CO-06 (STYLE-GUIDE 4.1 / 10.1): the neutral count look, not danger (danger is reserved for damage / destructive / errors).
                UixBadgeVariant.Count => v.WithFill(c.SurfaceRaised) with { TextColor = c.TextMuted, BorderWidth = 0f },
                _ => v.WithFill(c.Primary) with { TextColor = c.OnPrimary },
            };
        }
        return UixStateStyles.Uniform(v) with { Disabled = v with { Opacity = UixSelectionStyles.DisabledOpacity } };
    }

    /// <summary>
    /// Chip: raised surface, hairline border, pill. Hover (interactive chips) lightens the border; pressed darkens the fill 20 % and
    /// moves 1 px down (<see cref="UixItemStates.Pressed"/>); a selected filter chip is primary-tinted (primary 22% over the surface,
    /// border primary 60%).
    /// </summary>
    public static UixStateStyles Chip(UixTheme theme, bool selected)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = UixSelectionStyles.Chip(theme);
        if (selected)
        {
            normal = normal.WithFill(UixColor.Lerp(c.SurfaceRaised, c.Primary, 0.22f)) with
            {
                BorderColor = UixColor.Lerp(c.Border, c.Primary, 0.6f),
            };
        }
        UixVisual hover = normal with { BorderColor = UixColor.Lerp(normal.BorderColor, UixColor.White, 0.3f) };
        // ST-01: pressed = the hover border with the fill darkened 20 % and 1 px down (STYLE-GUIDE 10.1).
        return new UixStateStyles(normal, hover, UixItemStates.Pressed(hover), normal with { Opacity = UixSelectionStyles.DisabledOpacity });
    }

    /// <summary>
    /// Alert box: tone 11% over the surface with a tone 45% hairline, radius md. Callout: no border (a 3px
    /// tone accent bar is drawn separately), tone 7% wash.
    /// </summary>
    public static UixStateStyles Alert(UixFeedbackTone tone, bool callout, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixColor t = ToneColor(c, tone);
        UixVisual v = callout
            ? new UixVisual { TextColor = c.Text, Radius = theme.Radii.Md }.WithFill(Fade(t, 0.07f))
            : new UixVisual { TextColor = c.Text, Radius = theme.Radii.Md, BorderWidth = 1f, BorderColor = Fade(t, 0.45f) }
                .WithFill(UixColor.Lerp(c.Surface, t, 0.11f));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>Panel: flat grouped region inside a card (raised surface 55%, border 70%, radius md, no shadow).</summary>
    public static UixStateStyles Panel(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual
        {
            TextColor = c.Text,
            Radius = theme.Radii.Md,
            BorderWidth = 1f,
            BorderColor = Fade(c.Border, 0.7f),
        }.WithFill(Fade(c.SurfaceRaised, 0.55f));
        return UixStateStyles.Uniform(v) with { Disabled = v with { Opacity = UixSelectionStyles.DisabledOpacity } };
    }

    /// <summary>Progress track: raised surface, pill (the playground's inset shadow is not drawn).</summary>
    public static UixVisual ProgressTrack(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual { Radius = theme.Radii.Full }.WithFill(theme.Colors.SurfaceRaised);
    }

    /// <summary>Progress bar: vertical gradient from the tone 10% lighter to 6% darker, pill.</summary>
    public static UixVisual ProgressBar(UixTheme theme, UixFeedbackTone tone)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColor t = ToneColor(theme.Colors, tone);
        return new UixVisual { Radius = theme.Radii.Full }.WithGradient(t.Lighten(0.10f), t.Darken(0.06f));
    }

    /// <summary>Skeleton placeholder: raised surface, radius sm.</summary>
    public static UixVisual Skeleton(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new UixVisual { Radius = theme.Radii.Sm }.WithFill(theme.Colors.SurfaceRaised);
    }

    /// <summary>Shimmer highlight colour: text at 7%.</summary>
    public static UixColor Shimmer(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return Fade(c.Text, 0.07f);
    }

    /// <summary>Tooltip box: raised surface, hairline border, radius sm, elevation 2.</summary>
    public static UixVisual Tooltip(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Sm,
            Elevation = 2f,
        }.WithFill(c.SurfaceRaised);
    }

    /// <summary>Toast box: the raised card surface at elevation 3, radius lg.</summary>
    public static UixVisual Toast(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixSelectionStyles.RaisedSurface(theme, theme.Radii.Lg, 3f);
    }

    /// <summary>Divider line colour of panels and modal title bars: border at 70%.</summary>
    public static UixColor Divider(UixColorTokens c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return Fade(c.Border, 0.7f);
    }

    // --- Registered helper looks (CL-01). Default builders above; these resolve the class (style documents apply). ---

    /// <summary>Default <c>skeleton.shimmer</c>: fill = <see cref="Shimmer"/>.</summary>
    public static UixStateStyles ShimmerStyles(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(Shimmer(theme.Colors)));
    }

    /// <summary>Default <c>divider</c>: fill = <see cref="Divider"/>.</summary>
    public static UixStateStyles DividerStyles(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(Divider(theme.Colors)));
    }

    /// <summary>The tooltip box as drawn: <see cref="TooltipClass"/> (Normal).</summary>
    public static UixVisual ResolvedTooltip(UixTheme theme) => UixStyleRegistry.Resolve(TooltipClass, theme).Normal;

    /// <summary>The toast box as drawn: <see cref="ToastClass"/> (Normal).</summary>
    public static UixVisual ResolvedToast(UixTheme theme) => UixStyleRegistry.Resolve(ToastClass, theme).Normal;

    /// <summary>The progress track as drawn: <see cref="ProgressTrackClass"/> (Normal).</summary>
    public static UixVisual ResolvedProgressTrack(UixTheme theme) => UixStyleRegistry.Resolve(ProgressTrackClass, theme).Normal;

    /// <summary>The progress bar of a tone as drawn: <see cref="ProgressBarClass"/> (Normal).</summary>
    public static UixVisual ResolvedProgressBar(UixTheme theme, UixFeedbackTone tone) => UixStyleRegistry.Resolve(ProgressBarClass(tone), theme).Normal;

    /// <summary>The skeleton block as drawn: <see cref="SkeletonClass"/> (Normal).</summary>
    public static UixVisual ResolvedSkeleton(UixTheme theme) => UixStyleRegistry.Resolve(SkeletonClass, theme).Normal;

    /// <summary>The shimmer highlight colour as drawn: <see cref="ShimmerClass"/> fill (alpha times the class opacity).</summary>
    public static UixColor ShimmerColor(UixTheme theme) => FillOf(ShimmerClass, theme);

    /// <summary>The divider colour as drawn: <see cref="DividerClass"/> fill (alpha times the class opacity).</summary>
    public static UixColor DividerColor(UixTheme theme) => FillOf(DividerClass, theme);

    /// <summary>A colour-only class's colour: Normal <c>FillFrom</c> with the class opacity folded into its alpha.</summary>
    public static UixColor FillOf(string cls, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixVisual v = UixStyleRegistry.Resolve(cls, theme).Normal;
        return v.FillFrom.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f));
    }
}
