using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixSlotStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public static IEnumerable<object[]> AllStates() =>
        Enum.GetValues<UixSlotState>().Select(s => new object[] { s });

    [Fact]
    public void Constants()
    {
        Assert.Equal(2f, UixSlotStyles.EmphasisBorderWidth);
        Assert.Equal(0.45f, UixSlotStyles.BackgroundTintAmount);
        Assert.Equal(0.85f, UixSlotStyles.WellAlpha);
    }

    // ---------- StateFor priority ----------

    [Theory]
    //          hovered highlighted selected
    [InlineData(false, false, false, UixSlotState.Normal)]
    [InlineData(true, false, false, UixSlotState.Hover)]
    [InlineData(false, true, false, UixSlotState.Highlighted)]
    [InlineData(true, true, false, UixSlotState.Highlighted)]
    [InlineData(false, false, true, UixSlotState.Selected)]
    [InlineData(true, false, true, UixSlotState.Selected)]
    [InlineData(false, true, true, UixSlotState.Selected)]
    [InlineData(true, true, true, UixSlotState.Selected)]
    public void StateFor_SelectedOverHighlightedOverHover(bool hovered, bool highlighted, bool selected, UixSlotState expected)
    {
        Assert.Equal(expected, UixSlotStyles.StateFor(hovered, highlighted, selected));
    }

    // ---------- Resolve ----------

    [Theory]
    [MemberData(nameof(AllStates))]
    public void Resolve_EveryState_CommonTokens(UixSlotState state)
    {
        UixVisual v = UixSlotStyles.Resolve(Theme, state);
        Assert.Equal(Theme.Radii.Sm, v.Radius);
        Assert.Equal(Theme.Colors.Text, v.TextColor);
        Assert.Equal(UixSlotStyles.WellAlpha, v.FillFrom.A);
        Assert.Equal(UixSlotStyles.WellAlpha, v.FillTo.A);
        Assert.Equal(180f, v.GradientAngle);
        Assert.Equal(1f, v.Opacity);
        Assert.Equal(0f, v.Elevation);
        Assert.Equal(0f, v.OffsetY);
    }

    [Theory]
    [InlineData(UixSlotState.Normal, 1f)]
    [InlineData(UixSlotState.Hover, 1f)]
    [InlineData(UixSlotState.Highlighted, 2f)]
    [InlineData(UixSlotState.Selected, 2f)]
    public void Resolve_BorderWidth(UixSlotState state, float width)
    {
        Assert.Equal(width, UixSlotStyles.Resolve(Theme, state).BorderWidth);
    }

    [Fact]
    public void Resolve_BorderColourTokens()
    {
        UixColorTokens c = Theme.Colors;
        Assert.Equal(c.Border, UixSlotStyles.Resolve(Theme, UixSlotState.Normal).BorderColor);
        Assert.Equal(c.TextMuted, UixSlotStyles.Resolve(Theme, UixSlotState.Hover).BorderColor);
        Assert.Equal(c.Primary, UixSlotStyles.Resolve(Theme, UixSlotState.Highlighted).BorderColor);
        Assert.Equal(c.FocusRing, UixSlotStyles.Resolve(Theme, UixSlotState.Selected).BorderColor);
    }

    [Fact]
    public void Resolve_Normal_SunkenWellGradient()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual v = UixSlotStyles.Resolve(Theme, UixSlotState.Normal);
        Assert.Equal(c.Background.Mix(c.SurfaceRaised, 0.35f).WithAlpha(0.85f), v.FillFrom);
        Assert.Equal(c.Background.WithAlpha(0.85f), v.FillTo);
    }

    [Fact]
    public void Resolve_HoverAndSelected_RaisedFill_DifferOnlyInBorder()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual hover = UixSlotStyles.Resolve(Theme, UixSlotState.Hover);
        UixVisual selected = UixSlotStyles.Resolve(Theme, UixSlotState.Selected);

        Assert.Equal(c.SurfaceRaised.WithAlpha(0.85f), hover.FillFrom);
        Assert.Equal(c.SurfaceRaised.Darken(0.15f).WithAlpha(0.85f), hover.FillTo);
        Assert.Equal(hover with { BorderColor = c.FocusRing, BorderWidth = 2f }, selected);
    }

    [Fact]
    public void Resolve_Highlighted_FillLeansToPrimary()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual normal = UixSlotStyles.Resolve(Theme, UixSlotState.Normal);
        UixVisual hl = UixSlotStyles.Resolve(Theme, UixSlotState.Highlighted);
        Assert.Equal(normal.FillFrom.Mix(c.Primary, 0.25f).WithAlpha(0.85f), hl.FillFrom);
        Assert.Equal(normal.FillTo.Mix(c.Primary, 0.25f).WithAlpha(0.85f), hl.FillTo);
    }

    [Fact]
    public void Resolve_StatesAreDistinct()
    {
        UixVisual[] all = Enum.GetValues<UixSlotState>().Select(s => UixSlotStyles.Resolve(Theme, s)).ToArray();
        Assert.Equal(all.Length, all.Distinct().Count());
    }

    [Fact]
    public void Resolve_FollowsThemeTokens()
    {
        UixColor red = UixColor.FromHex("#ff0000");
        UixColor green = UixColor.FromHex("#00ff00");
        UixTheme t = Theme with
        {
            Radii = Theme.Radii with { Sm = 7f },
            Colors = Theme.Colors with { Border = red, FocusRing = green },
        };

        UixVisual normal = UixSlotStyles.Resolve(t, UixSlotState.Normal);
        Assert.Equal(7f, normal.Radius);
        Assert.Equal(red, normal.BorderColor);
        Assert.Equal(green, UixSlotStyles.Resolve(t, UixSlotState.Selected).BorderColor);
    }

    [Fact]
    public void Resolve_NullThemeAndInvalidStateThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.Resolve(null!, UixSlotState.Normal));
        Assert.Throws<ArgumentOutOfRangeException>(() => UixSlotStyles.Resolve(Theme, (UixSlotState)99));
    }

    // ---------- Tint ----------

    [Theory]
    [MemberData(nameof(AllStates))]
    public void Tint_MixesFillsTowardColourKeepingAlpha(UixSlotState state)
    {
        UixVisual v = UixSlotStyles.Resolve(Theme, state);
        UixColor bg = UixColor.FromHex("#3366cc");

        UixVisual tinted = UixSlotStyles.Tint(v, bg);

        Assert.Equal(v.FillFrom.Mix(bg, 0.45f), tinted.FillFrom);
        Assert.Equal(v.FillTo.Mix(bg, 0.45f), tinted.FillTo);
        Assert.Equal(v.FillFrom.A, tinted.FillFrom.A);
        Assert.Equal(v.FillTo.A, tinted.FillTo.A);
        Assert.Equal(v with { FillFrom = tinted.FillFrom, FillTo = tinted.FillTo }, tinted);
    }

    [Fact]
    public void Tint_BackgroundAlphaIsIgnored()
    {
        UixVisual v = UixSlotStyles.Resolve(Theme, UixSlotState.Normal);
        UixColor bg = UixColor.FromHex("#3366cc");
        Assert.Equal(UixSlotStyles.Tint(v, bg), UixSlotStyles.Tint(v, bg.WithAlpha(0f)));
    }

    [Fact]
    public void Tint_ExactChannels()
    {
        var v = new UixVisual().WithFill(new UixColor(0f, 0f, 0f, 0.5f));
        UixVisual tinted = UixSlotStyles.Tint(v, new UixColor(1f, 1f, 1f, 1f));
        Assert.Equal(new UixColor(0.45f, 0.45f, 0.45f, 0.5f), tinted.FillFrom);
        Assert.Equal(new UixColor(0.45f, 0.45f, 0.45f, 0.5f), tinted.FillTo);
    }

    // ---------- ToShape ----------

    [Theory]
    [MemberData(nameof(AllStates))]
    public void ToShape_ScalesRadiusAndBorder_NoShadow(UixSlotState state)
    {
        UixVisual v = UixSlotStyles.Resolve(Theme, state);
        var rect = new UixRect(10f, 20f, 96f, 96f);

        UixShapeStyle s = UixSlotStyles.ToShape(v, rect, 2f);

        Assert.Equal(rect, s.Rect);
        Assert.Equal(UixCornerRadii.All(v.Radius * 2f), s.Radii);
        Assert.Equal(v.BorderWidth * 2f, s.BorderWidth);
        Assert.Equal(v.BorderColor, s.BorderColor);
        Assert.Equal(v.FillFrom, s.FillFrom);
        Assert.Equal(v.FillTo, s.FillTo);
        Assert.Equal(v.GradientAngle, s.GradientAngleDegrees);
        Assert.Equal(UixColor.Transparent, s.ShadowColor);
        Assert.Equal(0f, s.ShadowBlur);
        Assert.Equal(0f, s.ShadowOffsetX);
        Assert.Equal(0f, s.ShadowOffsetY);
        Assert.Equal(1f, s.Opacity);
        Assert.False(s.Cuts.Any);
    }

    [Fact]
    public void ToShape_IgnoresElevationAndOffset_KeepsOpacity()
    {
        UixVisual v = UixSlotStyles.Resolve(Theme, UixSlotState.Normal) with
        {
            Elevation = 4f,
            OffsetY = 3f,
            Opacity = 0.5f,
            GradientAngle = 90f,
        };
        var rect = new UixRect(0f, 0f, 48f, 48f);

        UixShapeStyle s = UixSlotStyles.ToShape(v, rect, 1f);

        Assert.Equal(rect, s.Rect);
        Assert.Equal(UixColor.Transparent, s.ShadowColor);
        Assert.Equal(0.5f, s.Opacity);
        Assert.Equal(90f, s.GradientAngleDegrees);
    }

    // ---------- Vanilla slot colours (GuiStyle.DialogSlotBackColor / DialogSlotFrontColor) ----------

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void VanillaSlotBack_IsMiddleOfWellGradient(string presetId)
    {
        UixColorTokens c = UixThemePresets.Get(presetId).Theme.Colors;
        UixColor back = UixSlotStyles.VanillaSlotBack(UixThemePresets.Get(presetId).Theme);

        Assert.Equal(c.Background.Mix(c.SurfaceRaised, 0.175f).WithAlpha(0.85f), back);
        Assert.Equal(c.Background.Mix(c.SurfaceRaised, UixSlotStyles.WellTopMix * 0.5f).WithAlpha(UixSlotStyles.WellAlpha), back);
        Assert.Equal(UixSlotStyles.WellAlpha, back.A);
    }

    [Fact]
    public void VanillaSlotBack_LiesBetweenNormalWellTopAndBottom()
    {
        UixVisual well = UixSlotStyles.Resolve(Theme, UixSlotState.Normal);
        UixColor back = UixSlotStyles.VanillaSlotBack(Theme);
        UixColor middle = well.FillFrom.Mix(well.FillTo, 0.5f);
        Assert.Equal(middle.R, back.R, 3);
        Assert.Equal(middle.G, back.G, 3);
        Assert.Equal(middle.B, back.B, 3);
        Assert.Equal(well.FillFrom.A, back.A);
    }

    [Fact]
    public void VanillaSlotBack_IsDarkNotParchment()
    {
        // Vanilla's parchment slot back is pale; the themed one sits next to the theme background.
        UixColorTokens c = Theme.Colors;
        UixColor back = UixSlotStyles.VanillaSlotBack(Theme);
        Assert.NotEqual(c.Background.WithAlpha(back.A), back);
        float Luma(UixColor x) => 0.2126f * x.R + 0.7152f * x.G + 0.0722f * x.B;
        Assert.InRange(Luma(back), Math.Min(Luma(c.Background), Luma(c.SurfaceRaised)) - 1e-4f,
            Math.Max(Luma(c.Background), Luma(c.SurfaceRaised)) + 1e-4f);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void VanillaSlotFront_IsBorder(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal(theme.Colors.Border, UixSlotStyles.VanillaSlotFront(theme));
        Assert.Equal(UixSlotStyles.Resolve(theme, UixSlotState.Normal).BorderColor, UixSlotStyles.VanillaSlotFront(theme));
    }

    [Fact]
    public void VanillaSlotColours_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.VanillaSlotBack(null!));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.VanillaSlotFront(null!));
    }

    // ---------- Global slot tint restyle (VanillaSlotTint / VanillaActiveSlot) ----------

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void VanillaSlotTint_IsSlotBackMixedTowardColourAtWellAlpha(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor bag = UixColor.FromHex("#74ffca");
        UixColor tint = UixSlotStyles.VanillaSlotTint(theme, bag);
        Assert.Equal(UixSlotStyles.VanillaSlotBack(theme).Mix(bag, UixSlotStyles.BackgroundTintAmount).WithAlpha(UixSlotStyles.WellAlpha), tint);
        Assert.Equal(UixSlotStyles.WellAlpha, tint.A);
    }

    [Fact]
    public void VanillaSlotTint_MatchesUixSlotTintOfTheMidWell()
    {
        // Same tint amount as BetterUIX slots (Tint) applied to the bridged slot back.
        UixColor gear = UixColor.FromHex("#5fbed4");
        UixVisual tinted = UixSlotStyles.Tint(new UixVisual().WithFill(UixSlotStyles.VanillaSlotBack(Theme)), gear);
        Assert.Equal(tinted.FillFrom, UixSlotStyles.VanillaSlotTint(Theme, gear));
    }

    [Theory]
    [InlineData("#000000")]
    [InlineData("#ffffff")]
    [InlineData("#fff")]
    [InlineData("#0000")]
    [InlineData("#ffffff00")]
    [InlineData("#FF00FFFF")]
    [InlineData("c2ffe8")]
    public void VanillaSlotTint_ExtremeColours_InRangeAndWellAlpha(string hex)
    {
        UixColor color = UixColor.FromHex(hex);
        UixColor tint = UixSlotStyles.VanillaSlotTint(Theme, color);
        foreach (float ch in new[] { tint.R, tint.G, tint.B })
        {
            Assert.InRange(ch, 0f, 1f);
        }
        // The slot colour's own alpha never leaks into the fill.
        Assert.Equal(UixSlotStyles.WellAlpha, tint.A);
        // Exactly 45 % of the way from the slot back toward the colour, per channel.
        UixColor back = UixSlotStyles.VanillaSlotBack(Theme);
        Assert.Equal(back.R + (color.R - back.R) * 0.45f, tint.R, 5);
        Assert.Equal(back.G + (color.G - back.G) * 0.45f, tint.G, 5);
        Assert.Equal(back.B + (color.B - back.B) * 0.45f, tint.B, 5);
    }

    [Fact]
    public void VanillaSlotTint_OutOfRangeChannels_AlphaStillWellAlpha()
    {
        UixColor tint = UixSlotStyles.VanillaSlotTint(Theme, new UixColor(2f, -1f, 0.5f, 7f));
        Assert.Equal(UixSlotStyles.WellAlpha, tint.A);
    }

    [Theory]
    [InlineData("#c2ffe8")]
    [InlineData("#74ffca")]
    [InlineData("#b3975b")]
    [InlineData("#5fbed4")]
    [InlineData(" #5fbed4 ")]
    [InlineData("5fbed4")]
    public void VanillaSlotTintDoubles_ValidHex_RgbaOfTint(string hex)
    {
        double[]? d = UixSlotStyles.VanillaSlotTintDoubles(Theme, hex);
        Assert.NotNull(d);
        Assert.Equal(4, d!.Length);
        Assert.Equal(UixSlotStyles.VanillaSlotTint(Theme, UixColor.FromHex(hex)).ToDoubles(), d);
        Assert.Equal(UixSlotStyles.WellAlpha, d[3], 5);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#1234567")]
    [InlineData("#123456789")]
    [InlineData("#gggggg")]
    [InlineData("red")]
    public void VanillaSlotTintDoubles_InvalidHex_Null(string? hex)
    {
        Assert.Null(UixSlotStyles.VanillaSlotTintDoubles(Theme, hex));
    }

    [Fact]
    public void VanillaSlotTintDoubles_FreshArrayEachCall()
    {
        double[]? a = UixSlotStyles.VanillaSlotTintDoubles(Theme, "#b3975b");
        double[]? b = UixSlotStyles.VanillaSlotTintDoubles(Theme, "#b3975b");
        Assert.NotSame(a, b);
        Assert.Equal(a, b);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void VanillaActiveSlot_IsOpaquePrimary(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor active = UixSlotStyles.VanillaActiveSlot(theme);
        Assert.Equal(theme.Colors.Primary.WithAlpha(1f), active);
        Assert.Equal(1f, active.A);
    }

    [Fact]
    public void VanillaActiveSlot_TranslucentPrimary_ForcedOpaque()
    {
        UixTheme theme = Theme with { Colors = Theme.Colors with { Primary = new UixColor(0.2f, 0.4f, 0.6f, 0.3f) } };
        Assert.Equal(new UixColor(0.2f, 0.4f, 0.6f, 1f), UixSlotStyles.VanillaActiveSlot(theme));
    }

    [Fact]
    public void VanillaSlotTintAndActive_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.VanillaSlotTint(null!, UixColor.White));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.VanillaSlotTintDoubles(null!, "#ffffff"));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.VanillaSlotTintDoubles(null!, "bad"));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.VanillaActiveSlot(null!));
    }
}
