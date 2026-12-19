using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>How BetterUIX draws one of BetterMods' icon card buttons: the glyph, and whether it shows the "off" slash.</summary>
public readonly record struct UixModCardIconLook(UixIcon Icon, bool Off)
{
    /// <summary>The button's style class (<see cref="UixModsScreenStyles.CardButtonIconClass"/> or its <c>.off</c> variant).</summary>
    public string ClassName => Off ? UixModsScreenStyles.CardButtonIconOffClass : UixModsScreenStyles.CardButtonIconClass;
}

/// <summary>
/// BetterMods' icon card buttons (<c>BetterMods.Gui.ModCardButton.Icon</c>, an enum <c>ModCardIcon</c> read by NAME, and its
/// <c>Tooltip</c>; BetterMods 1.2.15+, its diagnostics on/off toggle on its own card) as BetterUIX skins them on the Mods screen
/// (<see cref="UixVanillaUiConfig.RestyleBetterModsIconButtons"/>): the mapping of BetterMods' icon names to <see cref="UixIcon"/> plus
/// state, the tooltip text, and the glyph geometry inside a button rect. Pure; playground mirror: the <c>mods.cardbutton.icon</c> demo
/// in <c>js/views/mainmenu-mods.js</c> and the mod manager mockup.
/// </summary>
public static class UixModCardIconButtons
{
    /// <summary>BetterMods' <c>ModCardIcon.None</c>: a text button (its label is drawn).</summary>
    public const string NoneName = "None";

    /// <summary>BetterMods' <c>ModCardIcon.Diagnostics</c>: diagnostics recording is switched on (plain pulse).</summary>
    public const string DiagnosticsName = "Diagnostics";

    /// <summary>BetterMods' <c>ModCardIcon.DiagnosticsOff</c>: switched off (pulse with a slash).</summary>
    public const string DiagnosticsOffName = "DiagnosticsOff";

    /// <summary>Glyph edge, unscaled: the Sm button icon (STYLE-GUIDE §10.3, <see cref="UixIconScale.Sm"/>).</summary>
    public const float IconSize = UixIconScale.Sm;

    /// <summary>Where the "off" slash starts and ends inside the 24-unit view box (Lucide's <c>M2 2l20 20</c>).</summary>
    public const float SlashInset = 2f;

    /// <summary>The slash's stroke in view-box units (the icon stroke).</summary>
    public const float SlashStroke = 2f;

    /// <summary>
    /// The look of BetterMods' icon <paramref name="iconName"/> (the enum member's name), or null when BetterUIX does not know it - then
    /// the button falls back to its label (blank, <see cref="NoneName"/> and every unknown name). Names compare ordinally, blanks trimmed.
    /// </summary>
    public static UixModCardIconLook? Map(string? iconName) => iconName?.Trim() switch
    {
        DiagnosticsName => new UixModCardIconLook(UixIcon.Activity, Off: false),
        DiagnosticsOffName => new UixModCardIconLook(UixIcon.Activity, Off: true),
        _ => null,
    };

    /// <summary>
    /// The plain text of BetterMods' button tooltip (VTML, <see cref="UixMainMenuConfirm.PlainText"/>, trimmed); null for a blank one
    /// (no tooltip of its own).
    /// </summary>
    public static string? TooltipText(string? vtml)
    {
        if (string.IsNullOrWhiteSpace(vtml))
        {
            return null;
        }
        string text = UixMainMenuConfirm.PlainText(vtml).Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>
    /// The glyph square inside <paramref name="button"/> (render px): <see cref="IconSize"/> x <paramref name="scale"/>, never larger than
    /// the button, centred, its top left on whole pixels (STYLE-GUIDE R6). Empty for an empty button or a non-positive scale.
    /// </summary>
    public static UixRect IconRect(UixRect button, float scale)
    {
        if (button.Width <= 0f || button.Height <= 0f || !(scale > 0f) || float.IsInfinity(scale))
        {
            return new UixRect(button.CenterX, button.CenterY, 0f, 0f);
        }
        float size = MathF.Min(IconSize * scale, MathF.Min(button.Width, button.Height));
        return new UixRect(UixPixel.Center(button.CenterX, size), UixPixel.Center(button.CenterY, size), size, size);
    }

    /// <summary>The "off" slash's end points over the glyph square <paramref name="icon"/> (top left to bottom right, <see cref="SlashInset"/> in).</summary>
    public static (float X1, float Y1, float X2, float Y2) Slash(UixRect icon)
    {
        float inset = icon.Width * SlashInset / 24f;
        return (icon.X + inset, icon.Y + inset, icon.Right - inset, icon.Bottom - inset);
    }

    /// <summary>
    /// What may be painted OVER a finished icon button (glyph included) for its hover - BetterMods' native layout blits its hover texture
    /// over the cell: the Hover visual of <paramref name="styles"/> with a transparent fill (its border only), so the glyph stays visible.
    /// Over the resting frame (Normal) this reads as the Hover look whenever Hover changes only the border (the built-in
    /// <c>mods.cardbutton</c> recipe: primary border); a Hover fill cannot show there.
    /// </summary>
    public static UixVisual HoverOverlay(UixStateStyles styles)
    {
        ArgumentNullException.ThrowIfNull(styles);
        return styles.Hover.WithFill(UixColor.Transparent);
    }
}
