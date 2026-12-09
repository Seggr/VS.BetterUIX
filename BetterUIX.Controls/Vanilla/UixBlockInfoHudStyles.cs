using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Text of the block / entity info HUD (vanilla <c>HudElementBlockAndEntityInfo</c>, Ctrl+B; run 2 item h1, key
/// <see cref="UixVanillaUiConfig.RestyleBlockInfoHud"/>). Vanilla builds the title with <c>CairoFont.WhiteSmallishText()</c> and the
/// rich-text detail with <c>CairoFont.WhiteDetailText()</c>; the restyle swaps only those two fonts: the theme's faces
/// (<see cref="UixTheme.Typography"/>, line height converted like every BetterUIX text) at vanilla's own sizes
/// (<c>GuiStyle.SmallishFontSize</c> / <c>GuiStyle.DetailFontSize</c>), coloured by the existing label classes (title
/// <see cref="TitleClass"/>, detail <see cref="DetailClass"/>). Content, VTML, links, icons and vanilla's auto layout are untouched;
/// VTML trait / flavour colours map through <see cref="UixVtmlColors"/>. The panel behind the text is the game overlay restyle
/// (<see cref="UixHudPanelStyles"/>). Pure; the mod's patch builds the Cairo fonts from these values.
/// </summary>
public static class UixBlockInfoHudStyles
{
    /// <summary>Style class of the title (the block / entity name): <c>label</c> (theme text).</summary>
    public const string TitleClass = UixFormStyles.LabelClass;

    /// <summary>Style class of the detail (placed block info / entity info rich text): <c>label.muted</c> (theme text-muted).</summary>
    public const string DetailClass = UixFormStyles.LabelMutedClass;

    /// <summary>Weight of the title (the theme's medium face, like control labels).</summary>
    public const UixFontWeight TitleWeight = UixFontWeight.Medium;

    /// <summary>Vanilla <c>GuiStyle.SmallishFontSize</c> (the title size), used when the live value is unusable.</summary>
    public const float VanillaTitleSize = 20f;

    /// <summary>Vanilla <c>GuiStyle.DetailFontSize</c> (the detail size), used when the live value is unusable.</summary>
    public const float VanillaDetailSize = 14f;

    /// <summary>Weight of the detail: the theme's body weight.</summary>
    public static UixFontWeight DetailWeight(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Typography.BodyWeight;
    }

    /// <summary>The title colour as drawn: <see cref="TitleClass"/> Normal TextColor (style documents apply).</summary>
    public static UixColor TitleColor(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStyleRegistry.Resolve(TitleClass, theme).Normal.TextColor;
    }

    /// <summary>The detail base colour as drawn: <see cref="DetailClass"/> Normal TextColor (style documents apply).</summary>
    public static UixColor DetailColor(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStyleRegistry.Resolve(DetailClass, theme).Normal.TextColor;
    }

    /// <summary>
    /// The unscaled font size to use: vanilla's live GuiStyle value <paramref name="live"/> when it is finite and positive (the
    /// GuiStyle bridge leaves sizes alone, mods may change them), else <paramref name="fallback"/>.
    /// </summary>
    public static float FontSize(double live, float fallback)
        => double.IsFinite(live) && live > 0.0 && live <= float.MaxValue ? (float)live : fallback;
}
