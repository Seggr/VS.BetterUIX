using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixVanillaFrameLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, actual {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    // Vanilla GuiElementDialogTitleBar (1.22.7): num4 = scaled(15), num5 = scaled(17);
    // menuIconRect = (W - num4 - num5 - scaled(20), scaled(6), num4, num4);
    // closeIconRect = (W - num4 - scaled(12), scaled(5), num5, num5).
    private static UixRect VanillaClose(double w, double s) =>
        new((float)(w - 15 * s - 12 * s), (float)(5 * s), (float)(17 * s), (float)(17 * s));

    private static UixRect VanillaMenu(double w, double s) =>
        new((float)(w - 15 * s - 17 * s - 20 * s), (float)(6 * s), (float)(15 * s), (float)(15 * s));

    // ---------- Waypoint dialog layout ----------

    [Fact]
    public void WaypointDialogLayout_Constants()
    {
        Assert.Equal(360, UixWaypointDialogLayout.ContentWidth);
        Assert.Equal(10, UixWaypointDialogLayout.Padding);
        Assert.Equal(26, UixWaypointDialogLayout.TitleBarHeight);
        Assert.Equal(32, UixWaypointDialogLayout.ContentTop);
        Assert.Equal(20, UixWaypointDialogLayout.CloseSize);
        Assert.Equal(4, UixWaypointDialogLayout.CloseRightInset);
        Assert.Equal(100, UixWaypointDialogLayout.LabelWidth);
        Assert.Equal(10, UixWaypointDialogLayout.RowGap);
        Assert.Equal(6, UixWaypointDialogLayout.LabelGap);
        Assert.Equal(22f, UixWaypointDialogLayout.ColorCell);
        Assert.Equal(6f, UixWaypointDialogLayout.ColorGap);
        Assert.Equal(30f, UixWaypointDialogLayout.IconCell);
        Assert.Equal(4f, UixWaypointDialogLayout.IconGap);
        Assert.Equal(100, UixWaypointDialogLayout.ButtonWidth);
        Assert.Equal(380, UixWaypointDialogLayout.DialogWidth);
    }

    [Fact]
    public void WaypointDialogLayout_ThreeFooterButtonsFitContent()
    {
        Assert.True(3 * UixWaypointDialogLayout.ButtonWidth <= UixWaypointDialogLayout.ContentWidth);
        Assert.True(UixWaypointDialogLayout.CloseSize <= UixWaypointDialogLayout.TitleBarHeight);
    }

    // ---------- World map frame: gate ----------

    [Fact]
    public void WorldMap_Constants()
    {
        Assert.Equal("worldmapDialog", UixWorldMapFrameLayout.DialogComposerKey);
        Assert.Equal("worldmapHUD", UixWorldMapFrameLayout.HudComposerKey);
        Assert.Equal(3f, UixWorldMapFrameLayout.InsetOutset);
        Assert.Equal(15f, UixWorldMapFrameLayout.VanillaCloseIconSize);
    }

    // ---------- World map frame: window menu ----------

    [Fact]
    public void WorldMap_MenuValues_MatchVanillaListMenu()
    {
        // Vanilla GuiElementDialogTitleBar list menu: index 0 "auto" (Fixed), index 1 "manual" (Movable).
        Assert.Equal("auto", UixWorldMapFrameLayout.FixedMenuValue);
        Assert.Equal("manual", UixWorldMapFrameLayout.MovableMenuValue);
        Assert.Equal("manual", UixWorldMapFrameLayout.MenuValueFor(true));
        Assert.Equal("auto", UixWorldMapFrameLayout.MenuValueFor(false));
        Assert.Equal(1, UixWorldMapFrameLayout.MenuIndexFor(true));
        Assert.Equal(0, UixWorldMapFrameLayout.MenuIndexFor(false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WorldMap_MenuValueAndIndex_RoundTrip(bool movable)
    {
        string[] vanillaValues = { "auto", "manual" };
        Assert.Equal(UixWorldMapFrameLayout.MenuValueFor(movable), vanillaValues[UixWorldMapFrameLayout.MenuIndexFor(movable)]);
        Assert.Equal(movable, UixWorldMapFrameLayout.MenuValueFor(movable) == UixWorldMapFrameLayout.MovableMenuValue);
        Assert.NotEqual(UixWorldMapFrameLayout.MenuValueFor(movable), UixWorldMapFrameLayout.MenuValueFor(!movable));
        Assert.NotEqual(UixWorldMapFrameLayout.MenuIndexFor(movable), UixWorldMapFrameLayout.MenuIndexFor(!movable));
    }

    [Theory]
    [InlineData("worldmapDialog", true)]
    [InlineData("WorldmapDialog", false)]
    [InlineData("worldmapdialog", false)]
    [InlineData("worldmapHUD", false)]
    [InlineData("worldmap-addwp", false)]
    [InlineData("worldmap-modwp", false)]
    [InlineData(" worldmapDialog", false)]
    [InlineData("worldmapDialog ", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsWorldMapDialog_OrdinalExact(string? name, bool expected)
    {
        Assert.Equal(expected, UixWorldMapFrameLayout.IsWorldMapDialog(name));
    }

    // ---------- World map frame: title-bar icon rects ----------

    [Fact]
    public void CloseIconRect_Scale1()
    {
        NearRect(new UixRect(1179, 5, 17, 17), UixWorldMapFrameLayout.CloseIconRect(1206, 1f));
    }

    [Fact]
    public void MenuIconRect_Scale1()
    {
        NearRect(new UixRect(1154, 6, 15, 15), UixWorldMapFrameLayout.MenuIconRect(1206, 1f));
    }

    [Fact]
    public void IconRects_Scale2_DoubledOffsetsAndSizes()
    {
        NearRect(new UixRect(1152, 10, 34, 34), UixWorldMapFrameLayout.CloseIconRect(1206, 2f));
        NearRect(new UixRect(1102, 12, 30, 30), UixWorldMapFrameLayout.MenuIconRect(1206, 2f));
    }

    [Theory]
    [InlineData(1206, 1.0)]
    [InlineData(1206, 1.5)]
    [InlineData(800, 0.75)]
    [InlineData(2560, 2.25)]
    [InlineData(100, 3.0)]
    public void IconRects_MatchVanillaFormula(double width, double scale)
    {
        NearRect(VanillaClose(width, scale), UixWorldMapFrameLayout.CloseIconRect(width, (float)scale));
        NearRect(VanillaMenu(width, scale), UixWorldMapFrameLayout.MenuIconRect(width, (float)scale));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void IconRects_InvalidScale_TreatedAsOne(float scale)
    {
        Assert.Equal(UixWorldMapFrameLayout.CloseIconRect(1206, 1f), UixWorldMapFrameLayout.CloseIconRect(1206, scale));
        Assert.Equal(UixWorldMapFrameLayout.MenuIconRect(1206, 1f), UixWorldMapFrameLayout.MenuIconRect(1206, scale));
    }

    [Fact]
    public void IconRects_MenuLeftOfClose_NoOverlap()
    {
        foreach (float s in new[] { 0.5f, 1f, 1.25f, 2f, 3f })
        {
            UixRect close = UixWorldMapFrameLayout.CloseIconRect(1000, s);
            UixRect menu = UixWorldMapFrameLayout.MenuIconRect(1000, s);
            Assert.True(menu.X + menu.Width < close.X, $"scale {s}: menu {menu} overlaps close {close}");
            Assert.True(close.X + close.Width <= 1000, $"scale {s}: close {close} beyond bar");
        }
    }
}
