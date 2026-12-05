using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Theme;

[Collection(GlobalStateCollection.Name)]
public class UixGuiStyleBridgeTests
{
    private sealed record Values(
        string StandardFontName, string DecorativeFontName, double DialogBGRadius, double ElementBGRadius,
        double[] DialogStrongBgColor, double[] DialogDefaultBgColor, double[] DialogLightBgColor,
        double[] DialogBorderColor, double[] DialogHighlightColor, double[] DialogDefaultTextColor,
        double[] TitleBarColor, double[] ButtonBackColor, double[] ButtonTextColor, double[] ActiveButtonTextColor,
        double[] DisabledTextColor, double[] SuccessTextColor, string SuccessTextColorHex, double[] ErrorTextColor,
        string ErrorTextColorHex, double[] WarningTextColor, double[] LinkTextColor,
        double[] DialogSlotBackColor, double[] DialogSlotFrontColor, double[] ActiveSlotColor)
    {
        public static Values Read() => new(
            GuiStyle.StandardFontName, GuiStyle.DecorativeFontName, GuiStyle.DialogBGRadius, GuiStyle.ElementBGRadius,
            GuiStyle.DialogStrongBgColor, GuiStyle.DialogDefaultBgColor, GuiStyle.DialogLightBgColor,
            GuiStyle.DialogBorderColor, GuiStyle.DialogHighlightColor, GuiStyle.DialogDefaultTextColor,
            GuiStyle.TitleBarColor, GuiStyle.ButtonBackColor, GuiStyle.ButtonTextColor, GuiStyle.ActiveButtonTextColor,
            GuiStyle.DisabledTextColor, GuiStyle.SuccessTextColor, GuiStyle.SuccessTextColorHex, GuiStyle.ErrorTextColor,
            GuiStyle.ErrorTextColorHex, GuiStyle.WarningTextColor, GuiStyle.LinkTextColor,
            GuiStyle.DialogSlotBackColor, GuiStyle.DialogSlotFrontColor, GuiStyle.ActiveSlotColor);
    }

    [Fact]
    public void Apply_ThenRestore_ReturnsGuiStyleToOriginalValues()
    {
        Values before = Values.Read();

        GuiStyleSnapshot snapshot = UixGuiStyleBridge.Apply(UixDefaultTheme.Dark);
        try
        {
            Assert.NotEqual(before, Values.Read());
        }
        finally
        {
            snapshot.Restore();
        }

        // Record equality compares the array fields by reference: Restore must put back the same arrays.
        Assert.Equal(before, Values.Read());
    }

    [Fact]
    public void Apply_WritesThemeTokens()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColorTokens c = theme.Colors;
        GuiStyleSnapshot snapshot = UixGuiStyleBridge.Apply(theme);
        try
        {
            Assert.Equal("Alegreya Sans", GuiStyle.StandardFontName);
            Assert.Equal("Lora", GuiStyle.DecorativeFontName);
            Assert.Equal(theme.Radii.Lg, GuiStyle.DialogBGRadius, 5);
            Assert.Equal(theme.Radii.Sm, GuiStyle.ElementBGRadius, 5);
            Assert.Equal(c.Background.ToDoubles(), GuiStyle.DialogStrongBgColor);
            Assert.Equal(c.Surface.ToDoubles(), GuiStyle.DialogDefaultBgColor);
            Assert.Equal(c.Primary.ToDoubles(), GuiStyle.DialogHighlightColor);
            Assert.Equal(0.85, GuiStyle.DialogLightBgColor[3], 5); // SurfaceRaised is opaque: capped at 0.85
            Assert.Equal(0.6, GuiStyle.TitleBarColor[3], 5);
            Assert.Equal(0.6, GuiStyle.DisabledTextColor[3], 5);
            Assert.Equal("#22c55e", GuiStyle.SuccessTextColorHex);
            Assert.Equal("#ef4444", GuiStyle.ErrorTextColorHex);
            Assert.Equal(c.FocusRing.ToDoubles(), GuiStyle.LinkTextColor);
        }
        finally
        {
            snapshot.Restore();
        }
    }

    [Fact]
    public void Apply_WritesThemedSlotColours()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        double[] back = GuiStyle.DialogSlotBackColor;
        double[] front = GuiStyle.DialogSlotFrontColor;
        GuiStyleSnapshot snapshot = UixGuiStyleBridge.Apply(theme);
        try
        {
            Assert.Equal(UixSlotStyles.VanillaSlotBack(theme).ToDoubles(), GuiStyle.DialogSlotBackColor);
            Assert.Equal(UixSlotStyles.VanillaSlotFront(theme).ToDoubles(), GuiStyle.DialogSlotFrontColor);
            Assert.NotSame(back, GuiStyle.DialogSlotBackColor);
            Assert.NotSame(front, GuiStyle.DialogSlotFrontColor);
        }
        finally
        {
            snapshot.Restore();
        }

        // Restore puts back the original array instances (not copies).
        Assert.Same(back, GuiStyle.DialogSlotBackColor);
        Assert.Same(front, GuiStyle.DialogSlotFrontColor);
    }

    [Fact]
    public void Apply_WritesThemedActiveSlotColour_RestoreReturnsSameArray()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        double[] active = GuiStyle.ActiveSlotColor;
        GuiStyleSnapshot snapshot = UixGuiStyleBridge.Apply(theme);
        try
        {
            Assert.Equal(UixSlotStyles.VanillaActiveSlot(theme).ToDoubles(), GuiStyle.ActiveSlotColor);
            Assert.Equal(theme.Colors.Primary.WithAlpha(1f).ToDoubles(), GuiStyle.ActiveSlotColor);
            Assert.Equal(1.0, GuiStyle.ActiveSlotColor[3], 5);
            Assert.NotSame(active, GuiStyle.ActiveSlotColor);
        }
        finally
        {
            snapshot.Restore();
        }

        Assert.Same(active, GuiStyle.ActiveSlotColor);
    }

    [Fact]
    public void Apply_Twice_RestoreInReverseOrder_ReturnsOriginalActiveSlotColour()
    {
        double[] active = GuiStyle.ActiveSlotColor;
        UixTheme first = UixDefaultTheme.Dark;
        UixTheme second = first with { Colors = first.Colors with { Primary = new UixColor(1f, 0f, 0f, 0.5f) } };

        GuiStyleSnapshot outer = UixGuiStyleBridge.Apply(first);
        double[] firstWritten = GuiStyle.ActiveSlotColor;
        GuiStyleSnapshot inner = UixGuiStyleBridge.Apply(second);
        try
        {
            Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.ActiveSlotColor);
        }
        finally
        {
            inner.Restore();
            Assert.Same(firstWritten, GuiStyle.ActiveSlotColor);
            outer.Restore();
        }

        Assert.Same(active, GuiStyle.ActiveSlotColor);
    }

    [Fact]
    public void Apply_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixGuiStyleBridge.Apply(null!));
    }
}
