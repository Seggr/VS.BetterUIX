using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>BetterMods' three big windows in a world: geometry, telling texts and buttons apart, and the names read from BetterMods.</summary>
public class UixBetterModsIngameTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static double[] Rgba(double r, double g, double b, double a = 1) => new[] { r, g, b, a };

    // ---------- accent bar ----------

    [Theory]
    [InlineData(0.5f)]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(2f)]
    public void ProfileAccent_ScalesWithTheItem(float scale)
    {
        UixRect bar = UixProfileAccent.Rect(new UixRect(10, 20, 184 * scale, 30 * scale), scale);
        Assert.Equal(10 + UixProfileAccent.X * scale, bar.X, 3);
        Assert.Equal(20 + UixProfileAccent.InsetY * scale, bar.Y, 3);
        Assert.Equal(UixProfileAccent.Width * scale, bar.Width, 3);
        Assert.Equal((30 - 2 * UixProfileAccent.InsetY) * scale, bar.Height, 3);
    }

    [Theory]
    [InlineData(184, 12)]
    [InlineData(5, 30)]
    [InlineData(0, 0)]
    public void ProfileAccent_NoRoom_Empty(float width, float height)
        => Assert.Equal(0f, UixProfileAccent.Rect(new UixRect(0, 0, width, height), 1f).Width);

    // ---------- profile list ----------

    [Fact]
    public void ProfileTextRight_MakesRoomForTheDot()
    {
        Assert.Equal(174, UixBetterModsIngameLayout.ProfileTextRight(184, applied: false, 1));
        Assert.Equal(161, UixBetterModsIngameLayout.ProfileTextRight(184, applied: true, 1));
        Assert.Equal(322, UixBetterModsIngameLayout.ProfileTextRight(368, applied: true, 2));
    }

    [Theory]
    [InlineData(0, 32, 0)]
    [InlineData(31.9, 32, 0)]
    [InlineData(32, 32, 1)]
    [InlineData(100, 32, 3)]
    [InlineData(-5, 32, 0)]
    [InlineData(100, 0, 0)]
    [InlineData(double.NaN, 32, 0)]
    public void FirstVisible_FromTheScrollPosition(double scroll, double pitch, int expected)
        => Assert.Equal(expected, UixBetterModsIngameLayout.FirstVisible(scroll, pitch));

    // ---------- chips ----------

    [Fact]
    public void ChipX_AddsWidthsAndGaps()
    {
        double[] widths = { 40, 60, 50 };
        Assert.Equal(0, UixBetterModsIngameLayout.ChipX(widths, 0));
        Assert.Equal(48, UixBetterModsIngameLayout.ChipX(widths, 1));
        Assert.Equal(116, UixBetterModsIngameLayout.ChipX(widths, 2));
        Assert.Equal(174, UixBetterModsIngameLayout.ChipX(widths, 9)); // past the end: after the last one
    }

    [Theory]
    [InlineData("Updates  3", "Updates", "Updates", "3")]
    [InlineData("Alle  120", "Alle", "Alle", "120")]
    [InlineData("3 Updates", "Updates", "3 Updates", "")] // another order: one text
    [InlineData("Updates", "Updates", "Updates", "")]
    [InlineData("Updates  3", null, "Updates  3", "")]
    [InlineData("", "Updates", "", "")]
    [InlineData(null, "Updates", "", "")]
    public void ChipText_SplitsTheCountOff(string? text, string? label, string expectedLabel, string expectedCount)
        => Assert.Equal((expectedLabel, expectedCount), UixBetterModsIngameLayout.ChipText(text, label));

    // ---------- rows ----------

    [Theory]
    [InlineData(0, UixBadgeVariant.Secondary)]
    [InlineData(1, UixBadgeVariant.Info)]
    [InlineData(2, UixBadgeVariant.Success)]
    [InlineData(3, UixBadgeVariant.Warning)]
    [InlineData(9, UixBadgeVariant.Secondary)]
    public void BadgeOf_BetterModsTones(int tone, UixBadgeVariant expected) => Assert.Equal(expected, UixBetterModsIngameLayout.BadgeOf(tone));

    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(2)]
    public void RowSwitch_InTheMiddleOfItsColumn(double scale)
    {
        UixModRowParts parts = UixModRowLayout.Compute(700, 52, 6);
        UixRect square = UixBetterModsIngameLayout.RowSwitch(parts, scale);
        Assert.Equal(UixModCardLayout.SwitchSquare * UixModCardLayout.SwitchScale * scale, square.Width, 3);
        Assert.Equal(square.Width, square.Height);
        Assert.Equal(parts.Switch.CenterX * scale, square.CenterX, 2);
        Assert.Equal(parts.Switch.CenterY * scale, square.CenterY, 2);
    }

    [Theory]
    [InlineData(25, 18, 4)]
    [InlineData(50, 36, 7)]
    public void Centred_OnWholePixels(double box, double size, float at)
        => Assert.Equal(new UixRect(at, at, (float)size, (float)size), UixBetterModsIngameLayout.Centred(0, 0, box, box, size));

    [Fact]
    public void Argb_AlphaThenRedGreenBlue()
    {
        Assert.Equal(unchecked((int)0xFFFF0000), UixBetterModsIngameLayout.Argb(new UixColor(1, 0, 0, 1)));
        Assert.Equal(unchecked((int)0x800000FF), UixBetterModsIngameLayout.Argb(new UixColor(0, 0, 1, 0.5f)));
    }

    // ---------- straight alpha ----------

    [Fact]
    public void StraightAlpha_DividesByTheAlpha_LeavesTheRest()
    {
        byte[] pixels = { 64, 32, 0, 128, 10, 20, 30, 255, 0, 0, 0, 0, 200, 0, 0, 100, 7 };
        UixStraightAlpha.FromPremultiplied(pixels);
        Assert.Equal(new byte[] { 128, 64, 0, 128, 10, 20, 30, 255, 0, 0, 0, 0, 255, 0, 0, 100, 7 }, pixels);
    }

    // ---------- texts ----------

    [Fact]
    public void RoleOf_FromSizeAndColor()
    {
        double[] text = Rgba(0.9, 0.86, 0.8);
        double[] success = Rgba(0.5, 1, 0.5);
        double[] warning = Rgba(0.9, 0.7, 0.3);
        double[] error = Rgba(1, 0.4, 0.4);
        UixBetterModsTextRole Role(double size, double[]? color) => UixBetterModsTexts.RoleOf(size, color, 20, text, success, warning, error);

        Assert.Equal(UixBetterModsTextRole.Body, Role(14, text));
        Assert.Equal(UixBetterModsTextRole.Heading, Role(20, text));
        Assert.Equal(UixBetterModsTextRole.Muted, Role(14, Rgba(0.9, 0.86, 0.8, 0.6)));
        Assert.Equal(UixBetterModsTextRole.Success, Role(14, success));
        Assert.Equal(UixBetterModsTextRole.Warning, Role(20, warning));
        Assert.Equal(UixBetterModsTextRole.Error, Role(14, Rgba(1, 0.4, 0.4, 0.5)));
        Assert.Equal(UixBetterModsTextRole.Plain, Role(14, Rgba(0.1, 0.2, 0.9)));
        Assert.Equal(UixBetterModsTextRole.Plain, Role(14, null));
    }

    [Fact]
    public void Color_EveryRoleButPlain()
    {
        foreach (UixBetterModsTextRole role in Enum.GetValues<UixBetterModsTextRole>())
        {
            Assert.Equal(role != UixBetterModsTextRole.Plain, UixBetterModsTexts.Color(Theme, role) is not null);
        }
        Assert.Equal(UixBetterModsStyles.ErrorText(Theme), UixBetterModsTexts.Color(Theme, UixBetterModsTextRole.Error));
    }

    // ---------- arrangement ----------

    [Theory]
    [InlineData(true, false, true, UixBetterModsProfilesLayout.Native)]
    [InlineData(false, true, true, UixBetterModsProfilesLayout.Classic)]
    [InlineData(false, false, true, UixBetterModsProfilesLayout.Unknown)]
    [InlineData(true, false, false, UixBetterModsProfilesLayout.Unknown)]
    [InlineData(false, true, false, UixBetterModsProfilesLayout.Unknown)]
    public void LayoutOf_NeedsOneProfileElementAndTheMods(bool list, bool tabs, bool cells, UixBetterModsProfilesLayout expected)
        => Assert.Equal(expected, UixBetterModsProfiles.LayoutOf(list, tabs, cells));

    [Fact]
    public void ClassicApply_TheOneButtonAtTheLeftEdge()
    {
        var apply = new UixBetterModsPlacedButton("button-1", UixBetterModsButtonSide.Left, 0);
        var export = new UixBetterModsPlacedButton("button-2", UixBetterModsButtonSide.Left, 130);
        var browse = new UixBetterModsPlacedButton("button-3", UixBetterModsButtonSide.Middle, 0);
        var close = new UixBetterModsPlacedButton("button-4", UixBetterModsButtonSide.Right, 0);
        Assert.Equal("button-1", UixBetterModsProfiles.ClassicApply(new[] { export, apply, browse, close }));
        Assert.Null(UixBetterModsProfiles.ClassicApply(new[] { export, browse, close }));
        Assert.Null(UixBetterModsProfiles.ClassicApply(new[] { apply, apply with { Key = "other" } }));
        Assert.Null(UixBetterModsProfiles.ClassicApply(Array.Empty<UixBetterModsPlacedButton>()));
    }

    [Theory]
    [InlineData(0, "abc", false, true)]
    [InlineData(0, "", true, true)]
    [InlineData(0, "  ", false, false)]
    [InlineData(0, null, false, false)]
    [InlineData(2, "abc", true, false)]
    public void ShowsEmpty_OnlyWhenSomethingNarrowsTheList(int rows, string? filter, bool chip, bool expected)
        => Assert.Equal(expected, UixBetterModsProfiles.ShowsEmpty(rows, filter, chip));

    // ---------- toggle-all box ----------

    [Fact]
    public void BulkClass_PerState()
    {
        Assert.Equal(UixFormStyles.CheckboxClass, UixModsScreenStyles.BulkClass(UixTriState.None));
        Assert.Equal(UixModsScreenStyles.BulkMixedClass, UixModsScreenStyles.BulkClass(UixTriState.Some));
        Assert.Equal(UixFormStyles.CheckboxCheckedClass, UixModsScreenStyles.BulkClass(UixTriState.All));
    }

    // ---------- tall slider texts ----------

    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(2)]
    public void TallSliderText_OnTheBarOnceItFits_ElseRightOfTheHandle(double scale)
    {
        double text = 20 * scale;
        double fits = text + UixTallSliderLayout.ValueClearance * scale + UixTallSliderLayout.ValueRoomPx;
        Assert.True(UixTallSliderLayout.TextOnBar(fits, text, scale));
        Assert.False(UixTallSliderLayout.TextOnBar(fits - 0.1, text, scale));
        Assert.Equal(UixTallSliderLayout.ValueStart * scale, UixTallSliderLayout.TextX(fits, onBar: true, scale));
        Assert.True(UixTallSliderLayout.TextX(0, onBar: false, scale) >= (UixTallSliderLayout.Padding + UixTallSliderLayout.HandleWidth / 2) * scale);
    }

    // ---------- names read from BetterMods ----------

    [Fact]
    public void Contract_NamesAreUnique_AndBetterMods()
    {
        foreach (var members in new[]
        {
            UixBetterModsIngameContract.ProfilesMembers, UixBetterModsIngameContract.PopupMembers, UixBetterModsIngameContract.BrowserMembers,
            UixBetterModsIngameContract.ConfigMembers,
        })
        {
            Assert.NotEmpty(members);
            Assert.Equal(members.Count, members.Distinct().Count());
            Assert.All(members, m => Assert.StartsWith("BetterMods.", m.Type, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Contract_AMissingMember_IsNamed()
    {
        Assert.Empty(UixBetterModsPopupContract.Missing(UixBetterModsIngameContract.ConfigMembers, (_, _) => true));
        Assert.Contains("SaveButtonKey",
            Assert.Single(UixBetterModsPopupContract.Missing(UixBetterModsIngameContract.ConfigMembers, (_, member) => member != "SaveButtonKey")));
    }
}
