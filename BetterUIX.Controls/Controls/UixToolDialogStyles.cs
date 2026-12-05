using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The style classes of the creative / admin tool dialog looks (batch 7b), registered in <see cref="UixStyleRegistry"/> so a style document
/// (<c>ModConfig/betteruix-styles/*.json</c>, exported by the playground) can restyle them:
/// <list type="bullet">
/// <item><c>hint.info</c> (<see cref="InfoClass"/>): the info icon carrying a help tooltip (the conditional block's latching help); its text
/// colour is the icon colour, normal / hover.</item>
/// <item><c>hotkey.well</c> (<see cref="HotkeyWellClass"/>): the macro editor's hotkey field, a well around vanilla's hotkey text (fill,
/// border, radius); its text colour is the hotkey text colour.</item>
/// <item><c>status.ok</c> / <c>status.error</c> (<see cref="StatusOkClass"/> / <see cref="StatusErrorClass"/>): the conditional block's
/// syntax status well when the condition parsed / failed; the text colour tints the status text and icon. An empty condition uses the
/// plain <c>panel</c> class.</item>
/// </list>
/// </summary>
public static class UixToolDialogStyles
{
    public const string InfoClass = "hint.info";
    public const string HotkeyWellClass = "hotkey.well";
    public const string StatusOkClass = "status.ok";
    public const string StatusErrorClass = "status.error";

    /// <summary>Info icon: muted at rest, the text colour on hover, nothing else drawn.</summary>
    public static UixStateStyles Info(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { TextColor = c.TextMuted, BorderColor = UixColor.Transparent }.WithFill(UixColor.Transparent);
        UixVisual hover = normal with { TextColor = c.Text };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = UixFormStyles.DisabledOpacity });
    }

    /// <summary>Hotkey well: the input well (fill, border, md radius) with the text colour; hover shows the input hover border.</summary>
    public static UixStateStyles HotkeyWell(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual normal = new UixVisual { TextColor = c.Text, BorderColor = c.Border, BorderWidth = 1f, Radius = theme.Radii.Md }
            .WithFill(UixFormStyles.WellFill(c));
        UixVisual hover = normal with { BorderColor = UixFormStyles.HoverBorder(c) };
        return new UixStateStyles(normal, hover, hover, normal with { Opacity = UixFormStyles.DisabledOpacity });
    }

    /// <summary>
    /// Status well (<paramref name="error"/> false: success, true: danger): the surface mixed 11 % toward the tone, a 45 % tone border, md
    /// radius; the text colour is the tone's icon colour (status text and icon).
    /// </summary>
    public static UixStateStyles Status(UixTheme theme, bool error)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixFeedbackTone tone = error ? UixFeedbackTone.Danger : UixFeedbackTone.Success;
        UixColor t = UixFeedbackStyles.ToneColor(c, tone);
        UixVisual v = new UixVisual
        {
            TextColor = UixFeedbackStyles.ToneIconColor(c, tone),
            BorderColor = UixFeedbackStyles.Fade(t, 0.45f),
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
        }.WithFill(UixColor.Lerp(c.Surface, t, 0.11f));
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The well class of a status (<see cref="UixConditionStatus.None"/> = the plain <c>panel</c> class).</summary>
    public static string StatusClass(UixConditionStatus status) => status switch
    {
        UixConditionStatus.Ok => StatusOkClass,
        UixConditionStatus.Error => StatusErrorClass,
        _ => UixFeedbackStyles.PanelClass,
    };
}
