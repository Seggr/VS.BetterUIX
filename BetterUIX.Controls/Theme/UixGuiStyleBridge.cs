using System;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// Writes the relevant theme tokens into the public static <see cref="GuiStyle"/> fields so vanilla
/// dialogs composed afterwards pick up the theme's font, colours and radii. Font sizes are left alone
/// on purpose: vanilla layouts are tuned to the vanilla sizes.
/// </summary>
public static class UixGuiStyleBridge
{
    /// <summary>Applies the theme and returns a snapshot that restores the previous values.</summary>
    public static GuiStyleSnapshot Apply(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        GuiStyleSnapshot snapshot = GuiStyleSnapshot.Capture();

        UixColorTokens c = theme.Colors;
        UixTypography t = theme.Typography;

        GuiStyle.StandardFontName = t.FontFamily;
        GuiStyle.DecorativeFontName = t.DecorativeFontFamily;

        GuiStyle.DialogBGRadius = theme.Radii.Lg;
        GuiStyle.ElementBGRadius = theme.Radii.Sm;

        GuiStyle.DialogStrongBgColor = c.Background.ToDoubles();
        GuiStyle.DialogDefaultBgColor = c.Surface.ToDoubles();
        GuiStyle.DialogLightBgColor = c.SurfaceRaised.WithAlpha(Math.Min(c.SurfaceRaised.A, 0.85f)).ToDoubles();
        GuiStyle.DialogBorderColor = c.Border.ToDoubles();
        GuiStyle.DialogHighlightColor = c.Primary.ToDoubles();
        GuiStyle.DialogDefaultTextColor = c.Text.ToDoubles();
        GuiStyle.TitleBarColor = c.SurfaceRaised.WithAlpha(0.6f).ToDoubles();
        // Vanilla slot grids: dark recessed wells like BetterUIX slots (vanilla: pale parchment squares).
        GuiStyle.DialogSlotBackColor = UixSlotStyles.VanillaSlotBack(theme).ToDoubles();
        GuiStyle.DialogSlotFrontColor = UixSlotStyles.VanillaSlotFront(theme).ToDoubles();
        // Hover / highlight glow around vanilla slots (vanilla: green).
        GuiStyle.ActiveSlotColor = UixSlotStyles.VanillaActiveSlot(theme).ToDoubles();

        GuiStyle.ButtonBackColor = c.Secondary.ToDoubles();
        GuiStyle.ButtonTextColor = c.Text.ToDoubles();
        GuiStyle.ActiveButtonTextColor = c.FocusRing.ToDoubles();
        GuiStyle.DisabledTextColor = c.TextMuted.WithAlpha(0.6f).ToDoubles();

        GuiStyle.SuccessTextColor = c.Success.ToDoubles();
        GuiStyle.SuccessTextColorHex = c.Success.WithAlpha(1f).ToHex();
        GuiStyle.ErrorTextColor = c.Danger.ToDoubles();
        GuiStyle.ErrorTextColorHex = c.Danger.WithAlpha(1f).ToHex();
        GuiStyle.WarningTextColor = c.Warning.ToDoubles();
        GuiStyle.LinkTextColor = c.FocusRing.ToDoubles();

        return snapshot;
    }
}

/// <summary>A copy of the GuiStyle fields that <see cref="UixGuiStyleBridge"/> overwrites.</summary>
public sealed class GuiStyleSnapshot
{
    private string standardFontName = "";
    private string decorativeFontName = "";
    private double dialogBgRadius;
    private double elementBgRadius;
    private double[] dialogStrongBgColor = Array.Empty<double>();
    private double[] dialogDefaultBgColor = Array.Empty<double>();
    private double[] dialogLightBgColor = Array.Empty<double>();
    private double[] dialogBorderColor = Array.Empty<double>();
    private double[] dialogHighlightColor = Array.Empty<double>();
    private double[] dialogDefaultTextColor = Array.Empty<double>();
    private double[] titleBarColor = Array.Empty<double>();
    private double[] dialogSlotBackColor = Array.Empty<double>();
    private double[] dialogSlotFrontColor = Array.Empty<double>();
    private double[] activeSlotColor = Array.Empty<double>();
    private double[] buttonBackColor = Array.Empty<double>();
    private double[] buttonTextColor = Array.Empty<double>();
    private double[] activeButtonTextColor = Array.Empty<double>();
    private double[] disabledTextColor = Array.Empty<double>();
    private double[] successTextColor = Array.Empty<double>();
    private string successTextColorHex = "";
    private double[] errorTextColor = Array.Empty<double>();
    private string errorTextColorHex = "";
    private double[] warningTextColor = Array.Empty<double>();
    private double[] linkTextColor = Array.Empty<double>();

    private GuiStyleSnapshot() { }

    public static GuiStyleSnapshot Capture() => new()
    {
        standardFontName = GuiStyle.StandardFontName,
        decorativeFontName = GuiStyle.DecorativeFontName,
        dialogBgRadius = GuiStyle.DialogBGRadius,
        elementBgRadius = GuiStyle.ElementBGRadius,
        dialogStrongBgColor = GuiStyle.DialogStrongBgColor,
        dialogDefaultBgColor = GuiStyle.DialogDefaultBgColor,
        dialogLightBgColor = GuiStyle.DialogLightBgColor,
        dialogBorderColor = GuiStyle.DialogBorderColor,
        dialogHighlightColor = GuiStyle.DialogHighlightColor,
        dialogDefaultTextColor = GuiStyle.DialogDefaultTextColor,
        titleBarColor = GuiStyle.TitleBarColor,
        dialogSlotBackColor = GuiStyle.DialogSlotBackColor,
        dialogSlotFrontColor = GuiStyle.DialogSlotFrontColor,
        activeSlotColor = GuiStyle.ActiveSlotColor,
        buttonBackColor = GuiStyle.ButtonBackColor,
        buttonTextColor = GuiStyle.ButtonTextColor,
        activeButtonTextColor = GuiStyle.ActiveButtonTextColor,
        disabledTextColor = GuiStyle.DisabledTextColor,
        successTextColor = GuiStyle.SuccessTextColor,
        successTextColorHex = GuiStyle.SuccessTextColorHex,
        errorTextColor = GuiStyle.ErrorTextColor,
        errorTextColorHex = GuiStyle.ErrorTextColorHex,
        warningTextColor = GuiStyle.WarningTextColor,
        linkTextColor = GuiStyle.LinkTextColor,
    };

    public void Restore()
    {
        GuiStyle.StandardFontName = standardFontName;
        GuiStyle.DecorativeFontName = decorativeFontName;
        GuiStyle.DialogBGRadius = dialogBgRadius;
        GuiStyle.ElementBGRadius = elementBgRadius;
        GuiStyle.DialogStrongBgColor = dialogStrongBgColor;
        GuiStyle.DialogDefaultBgColor = dialogDefaultBgColor;
        GuiStyle.DialogLightBgColor = dialogLightBgColor;
        GuiStyle.DialogBorderColor = dialogBorderColor;
        GuiStyle.DialogHighlightColor = dialogHighlightColor;
        GuiStyle.DialogDefaultTextColor = dialogDefaultTextColor;
        GuiStyle.TitleBarColor = titleBarColor;
        GuiStyle.DialogSlotBackColor = dialogSlotBackColor;
        GuiStyle.DialogSlotFrontColor = dialogSlotFrontColor;
        GuiStyle.ActiveSlotColor = activeSlotColor;
        GuiStyle.ButtonBackColor = buttonBackColor;
        GuiStyle.ButtonTextColor = buttonTextColor;
        GuiStyle.ActiveButtonTextColor = activeButtonTextColor;
        GuiStyle.DisabledTextColor = disabledTextColor;
        GuiStyle.SuccessTextColor = successTextColor;
        GuiStyle.SuccessTextColorHex = successTextColorHex;
        GuiStyle.ErrorTextColor = errorTextColor;
        GuiStyle.ErrorTextColorHex = errorTextColorHex;
        GuiStyle.WarningTextColor = warningTextColor;
        GuiStyle.LinkTextColor = linkTextColor;
    }
}
