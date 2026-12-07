using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The status bar strip at the bottom of a window (generic; first used by the mod manager layout of the Mods screen): a hairline
/// rule along its top edge, no fill, muted status text; ghost buttons sit on it. Playground mirror: <c>STATUS_BAR</c> in
/// <c>js/mainmenu-mods-consts.js</c>; playground class <c>statusbar</c>.
/// <para>
/// The visual's <see cref="UixVisual.BorderColor"/> / <see cref="UixVisual.BorderWidth"/> are the TOP RULE (not a frame), the fill
/// is the strip's background and <see cref="UixVisual.TextColor"/> the status text.
/// </para>
/// </summary>
public static class UixStatusBarStyles
{
    public const string StatusBarClass = "statusbar";

    /// <summary>Alpha multiplier of the border colour for the top rule.</summary>
    public const float RuleAlpha = 0.7f;

    /// <summary>Rule thickness, unscaled.</summary>
    public const float RuleWidth = 1f;

    /// <summary>Gap between the rule and the strip's content.</summary>
    public const float PaddingTop = 2f;

    /// <summary>Left inset of the status text.</summary>
    public const float TextInset = 2f;

    /// <summary>The strip: no fill, the border colour at <see cref="RuleAlpha"/> as a <see cref="RuleWidth"/> top rule, muted text.</summary>
    public static UixStateStyles StatusBar(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        UixVisual v = new UixVisual { TextColor = c.TextMuted, BorderColor = c.Border.MultiplyAlpha(RuleAlpha), BorderWidth = RuleWidth }
            .WithFill(UixColor.Transparent);
        return UixStateStyles.Uniform(v);
    }
}
