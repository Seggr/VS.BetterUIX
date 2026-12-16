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
        Assert.Equal(0.12f, UixSlotStyles.BackgroundTintAmount);
        Assert.Equal(0.55f, UixSlotStyles.TintBorderAmount);
        Assert.Equal(0.7f, UixSlotStyles.TintHoverBorderAmount);
        Assert.Equal(1f, UixSlotStyles.TintBorderWidth);
        Assert.Equal(0.5f, UixSlotStyles.TintDisabledFactor);
        Assert.Equal("slot.tinted", UixSlotStyles.TintedClass);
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
        // Default normal layer: both fill stops composited at 12 %, the border at 55 % (accent), width >= 1.
        UixVisual v = UixSlotStyles.Resolve(Theme, state);
        UixColor bg = UixColor.FromHex("#3366cc");

        UixVisual tinted = UixSlotStyles.Tint(v, bg);

        Assert.Equal(UixSlotStyles.TintColor(v.FillFrom, bg, 0.12f), tinted.FillFrom);
        Assert.Equal(UixSlotStyles.TintColor(v.FillTo, bg, 0.12f), tinted.FillTo);
        Assert.Equal(UixSlotStyles.TintColor(v.BorderColor, bg, 0.55f), tinted.BorderColor);
        Assert.Equal(0.12f + v.FillFrom.A * 0.88f, tinted.FillFrom.A, 5);
        Assert.Equal(0.12f + v.FillTo.A * 0.88f, tinted.FillTo.A, 5);
        Assert.Equal(Math.Max(v.BorderWidth, 1f), tinted.BorderWidth);
        Assert.Equal(v with
        {
            FillFrom = tinted.FillFrom,
            FillTo = tinted.FillTo,
            BorderColor = tinted.BorderColor,
            BorderWidth = tinted.BorderWidth,
        }, tinted);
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
        AssertColor(new UixColor(0.2142857f, 0.2142857f, 0.2142857f, 0.56f), tinted.FillFrom);
        AssertColor(new UixColor(0.2142857f, 0.2142857f, 0.2142857f, 0.56f), tinted.FillTo);
        // Transparent default border: the accent is the colour at 55 %; width grows 0 -> 1.
        AssertColor(new UixColor(1f, 1f, 1f, 0.55f), tinted.BorderColor);
        Assert.Equal(1f, tinted.BorderWidth);
    }

    private static void AssertColor(UixColor expected, UixColor actual, int precision = 5)
    {
        Assert.Equal(expected.R, actual.R, precision);
        Assert.Equal(expected.G, actual.G, precision);
        Assert.Equal(expected.B, actual.B, precision);
        Assert.Equal(expected.A, actual.A, precision);
    }

    private static readonly UixVisual BlackFrame =
        new UixVisual { BorderColor = new UixColor(0f, 0f, 0f, 1f), BorderWidth = 1f }.WithFill(new UixColor(0f, 0f, 0f, 1f));

    // ---------- TintColor ----------

    [Fact]
    public void TintColor_OpaqueBlack_White12()
        => AssertColor(new UixColor(0.12f, 0.12f, 0.12f, 1f), UixSlotStyles.TintColor(new UixColor(0f, 0f, 0f, 1f), UixColor.White, 0.12f));

    [Fact]
    public void TintColor_HalfAlphaBase_SourceOver()
        => AssertColor(new UixColor(0.2142857f, 0.2142857f, 0.2142857f, 0.56f),
            UixSlotStyles.TintColor(new UixColor(0f, 0f, 0f, 0.5f), UixColor.White, 0.12f));

    [Fact]
    public void TintColor_WellAlphaBase_SourceOver()
        => AssertColor(new UixColor(0.13824885f, 0.13824885f, 0.13824885f, 0.86800003f),
            UixSlotStyles.TintColor(new UixColor(0f, 0f, 0f, 0.85f), UixColor.White, 0.12f));

    [Fact]
    public void TintColor_TransparentBase_IsTintAtAmount()
        => AssertColor(new UixColor(1f, 0f, 0f, 0.12f), UixSlotStyles.TintColor(UixColor.Transparent, new UixColor(1f, 0f, 0f, 1f), 0.12f));

    [Fact]
    public void TintColor_OutOfRangeTintChannels_Clamped()
        => AssertColor(new UixColor(0.5f, 0f, 0.25f, 1f),
            UixSlotStyles.TintColor(new UixColor(0f, 0f, 0f, 1f), new UixColor(2f, -1f, 0.5f, 7f), 0.5f));

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void TintColor_NonPositiveOrNaNAmount_BaseExact(float amount)
    {
        var baseColor = new UixColor(0.1f, 0.2f, 0.3f, 0.4f);
        Assert.Equal(baseColor, UixSlotStyles.TintColor(baseColor, UixColor.FromHex("#74ffca"), amount));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void TintColor_FullOrMoreAmount_OpaqueTint(float amount)
    {
        UixColor tint = UixColor.FromHex("#b3975b");
        AssertColor(tint.WithAlpha(1f), UixSlotStyles.TintColor(new UixColor(0.1f, 0.2f, 0.3f, 0.4f), tint, amount));
    }

    [Fact]
    public void TintColor_TintAlphaIgnored()
    {
        var baseColor = new UixColor(0.1f, 0.2f, 0.3f, 0.85f);
        UixColor tint = UixColor.FromHex("#5fbed4");
        Assert.Equal(UixSlotStyles.TintColor(baseColor, tint, 0.12f), UixSlotStyles.TintColor(baseColor, tint.WithAlpha(0f), 0.12f));
    }

    [Theory]
    [InlineData("#000000", "#ffffff", 0.12f)]
    [InlineData("#1a2b3c", "#74ffca", 0.12f)]
    [InlineData("#808080", "#c2ffe8", 0.55f)]
    [InlineData("#ffffff", "#b3975b", 0.7f)]
    [InlineData("#203040", "#5fbed4", 0.3f)]
    public void TintColor_OpaqueBase_EqualsMix(string baseHex, string tintHex, float amount)
    {
        UixColor baseColor = UixColor.FromHex(baseHex);
        UixColor tint = UixColor.FromHex(tintHex);
        UixColor expected = baseColor.Mix(tint, amount);
        UixColor actual = UixSlotStyles.TintColor(baseColor, tint, amount);
        Assert.Equal(expected.R, actual.R, 1e-6f);
        Assert.Equal(expected.G, actual.G, 1e-6f);
        Assert.Equal(expected.B, actual.B, 1e-6f);
        Assert.Equal(expected.A, actual.A, 1e-6f);
    }

    // ---------- Tinted (slot.tinted defaults) / TintStateFor ----------

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Tinted_DefaultLayers_EveryPreset(string presetId)
    {
        UixStateStyles s = UixSlotStyles.Tinted(UixThemePresets.Get(presetId).Theme);

        Assert.Equal(0.12f, s.Normal.FillFrom.A, 5);
        Assert.Equal(0.12f, s.Normal.FillTo.A, 5);
        Assert.Equal(0.55f, s.Normal.BorderColor.A, 5);
        Assert.Equal(1f, s.Normal.BorderWidth);

        Assert.Equal(0.12f, s.Hover.FillFrom.A, 5);
        Assert.Equal(0.7f, s.Hover.BorderColor.A, 5);

        Assert.Equal(0f, s.Active.BorderColor.A);
        Assert.Equal(0.12f, s.Active.FillFrom.A, 5);
        Assert.Equal(0.12f, s.Active.FillTo.A, 5);

        Assert.Equal(0.06f, s.Disabled.FillFrom.A, 5);
        Assert.Equal(0.06f, s.Disabled.FillTo.A, 5);
        Assert.Equal(0.275f, s.Disabled.BorderColor.A, 5);
    }

    [Fact]
    public void Tinted_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.Tinted(null!));
    }

    [Theory]
    [InlineData(UixSlotState.Normal, UixInteractionState.Normal)]
    [InlineData(UixSlotState.Hover, UixInteractionState.Hover)]
    [InlineData(UixSlotState.Highlighted, UixInteractionState.Active)]
    [InlineData(UixSlotState.Selected, UixInteractionState.Active)]
    public void TintStateFor_MapsSlotStates(UixSlotState slot, UixInteractionState expected)
    {
        Assert.Equal(expected, UixSlotStyles.TintStateFor(slot));
    }

    // ---------- Tint with a style layer ----------

    [Fact]
    public void TintLayer_Normal_FillAndAccent()
    {
        UixVisual t = UixSlotStyles.Tint(BlackFrame, UixColor.White, UixSlotStyles.Tinted(Theme).Normal);
        AssertColor(new UixColor(0.12f, 0.12f, 0.12f, 1f), t.FillFrom);
        AssertColor(new UixColor(0.12f, 0.12f, 0.12f, 1f), t.FillTo);
        AssertColor(new UixColor(0.55f, 0.55f, 0.55f, 1f), t.BorderColor);
        Assert.Equal(1f, t.BorderWidth);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void TintLayer_Active_BorderAndWidthUnchanged(float width)
    {
        UixVisual frame = BlackFrame with { BorderWidth = width };
        UixVisual t = UixSlotStyles.Tint(frame, UixColor.White, UixSlotStyles.Tinted(Theme).Active);
        Assert.Equal(frame.BorderColor, t.BorderColor);
        Assert.Equal(width, t.BorderWidth);
        AssertColor(new UixColor(0.12f, 0.12f, 0.12f, 1f), t.FillFrom);
    }

    [Fact]
    public void TintLayer_WiderLayerBorder_Grows()
    {
        UixVisual layer = UixSlotStyles.Tinted(Theme).Normal with { BorderWidth = 3f };
        Assert.Equal(3f, UixSlotStyles.Tint(BlackFrame, UixColor.White, layer).BorderWidth);
    }

    [Fact]
    public void TintLayer_NarrowerLayerBorder_KeepsFrameWidth()
    {
        UixVisual frame = BlackFrame with { BorderWidth = 2f };
        Assert.Equal(2f, UixSlotStyles.Tint(frame, UixColor.White, UixSlotStyles.Tinted(Theme).Normal).BorderWidth);
    }

    [Fact]
    public void TintLayer_HalfOpacity_HalvesStrengths()
    {
        UixVisual layer = UixSlotStyles.Tinted(Theme).Normal with { Opacity = 0.5f };
        UixVisual t = UixSlotStyles.Tint(BlackFrame, UixColor.White, layer);
        AssertColor(new UixColor(0.06f, 0.06f, 0.06f, 1f), t.FillFrom);
        AssertColor(new UixColor(0.06f, 0.06f, 0.06f, 1f), t.FillTo);
        AssertColor(new UixColor(0.275f, 0.275f, 0.275f, 1f), t.BorderColor);
    }

    [Fact]
    public void TintLayer_NaNOpacity_VisualUnchanged()
    {
        UixVisual layer = UixSlotStyles.Tinted(Theme).Normal with { Opacity = float.NaN, BorderWidth = 3f };
        Assert.Equal(BlackFrame, UixSlotStyles.Tint(BlackFrame, UixColor.White, layer));
    }

    [Fact]
    public void TintLayer_KeepsNonColourProperties()
    {
        UixVisual frame = BlackFrame with
        {
            Radius = 5f,
            TextColor = UixColor.FromHex("#123456"),
            GradientAngle = 90f,
            Opacity = 0.4f,
            Elevation = 2f,
            OffsetY = -1f,
        };
        UixVisual t = UixSlotStyles.Tint(frame, UixColor.FromHex("#74ffca"), UixSlotStyles.Tinted(Theme).Hover);
        Assert.Equal(5f, t.Radius);
        Assert.Equal(frame.TextColor, t.TextColor);
        Assert.Equal(90f, t.GradientAngle);
        Assert.Equal(0.4f, t.Opacity);
        Assert.Equal(2f, t.Elevation);
        Assert.Equal(-1f, t.OffsetY);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Tint_TwoArg_EqualsDefaultNormalLayer(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor bag = UixColor.FromHex("#74ffca");
        foreach (UixSlotState state in Enum.GetValues<UixSlotState>())
        {
            UixVisual v = UixSlotStyles.Resolve(theme, state);
            Assert.Equal(UixSlotStyles.Tint(v, bag, UixSlotStyles.Tinted(theme).Normal), UixSlotStyles.Tint(v, bag));
        }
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

    public static IEnumerable<object[]> StatesAtScales() =>
        from state in Enum.GetValues<UixSlotState>()
        from scale in new[] { 1f, 1.125f, 1.25f, 1.375f, 1.5f, 2f }
        select new object[] { state, scale };

    [Theory]
    [MemberData(nameof(StatesAtScales))]
    public void ToShape_FractionalRect_WholePixelRectAndBorder(UixSlotState state, float scale)
    {
        // Pixel snapping (STYLE-GUIDE R2 / R3): a slot laid out on fractional scaled coordinates draws on whole pixels.
        UixVisual v = UixSlotStyles.Resolve(Theme, state);
        var rect = new UixRect(10.4f * scale, 20.6f * scale, 47.3f * scale, 47.3f * scale);

        UixShapeStyle s = UixSlotStyles.ToShape(v, rect, scale);

        Assert.Equal(UixPixel.Snap(rect), s.Rect);
        foreach (float c in new[] { s.Rect.X, s.Rect.Y, s.Rect.Width, s.Rect.Height })
        {
            Assert.Equal(MathF.Floor(c), c);
        }
        Assert.Equal(UixPixel.Line(v.BorderWidth, scale), s.BorderWidth);
        Assert.Equal(MathF.Floor(s.BorderWidth), s.BorderWidth);
        if (v.BorderWidth > 0f)
        {
            Assert.True(s.BorderWidth >= 1f);
        }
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
        // Colour composited over the slot back at the normal layer's fill strength (12 %): alpha 0.12 + 0.85 x 0.88.
        Assert.Equal(UixSlotStyles.TintColor(UixSlotStyles.VanillaSlotBack(theme), bag, UixSlotStyles.BackgroundTintAmount), tint);
        Assert.Equal(0.868f, tint.A, 5);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void VanillaSlotTint_EqualsTintColorAt12(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        foreach (string hex in new[] { "#74ffca", "#c2ffe8", "#b3975b", "#5fbed4", "#000000", "#ffffff" })
        {
            UixColor c = UixColor.FromHex(hex);
            Assert.Equal(UixSlotStyles.TintColor(UixSlotStyles.VanillaSlotBack(theme), c, 0.12f), UixSlotStyles.VanillaSlotTint(theme, c));
        }
    }

    [Fact]
    public void VanillaSlotTint_BlackTheme_White_ExactNumbers()
    {
        var black = new UixColor(0f, 0f, 0f, 1f);
        UixTheme theme = Theme with { Colors = Theme.Colors with { Background = black, SurfaceRaised = black } };
        AssertColor(new UixColor(0.13824885f, 0.13824885f, 0.13824885f, 0.86800003f), UixSlotStyles.VanillaSlotTint(theme, UixColor.White));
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
        // The slot colour's own alpha never leaks into the fill: 0.12 + 0.85 x 0.88.
        Assert.Equal(0.868f, tint.A, 5);
        // Source-over of the colour at 12 % on the slot back, per channel.
        UixColor back = UixSlotStyles.VanillaSlotBack(Theme);
        float baseWeight = back.A * 0.88f;
        float outA = 0.12f + baseWeight;
        Assert.Equal((color.R * 0.12f + back.R * baseWeight) / outA, tint.R, 5);
        Assert.Equal((color.G * 0.12f + back.G * baseWeight) / outA, tint.G, 5);
        Assert.Equal((color.B * 0.12f + back.B * baseWeight) / outA, tint.B, 5);
    }

    [Fact]
    public void VanillaSlotTint_OutOfRangeChannels_AlphaStillWellAlpha()
    {
        UixColor tint = UixSlotStyles.VanillaSlotTint(Theme, new UixColor(2f, -1f, 0.5f, 7f));
        Assert.Equal(0.868f, tint.A, 5);
        foreach (float ch in new[] { tint.R, tint.G, tint.B })
        {
            Assert.InRange(ch, 0f, 1f);
        }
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
        Assert.Equal(0.868, d[3], 5);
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

[Collection(GlobalStateCollection.Name)]
public sealed class UixSlotTintedRegistryTests : IDisposable
{
    public UixSlotTintedRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static UixStateStyles Custom() => new(
        new UixVisual { BorderColor = UixColor.White.WithAlpha(0.3f), BorderWidth = 2f }.WithFill(UixColor.White.WithAlpha(0.4f)),
        new UixVisual { BorderColor = UixColor.White.WithAlpha(0.9f), BorderWidth = 2f }.WithFill(UixColor.White.WithAlpha(0.5f)),
        new UixVisual { BorderColor = UixColor.Transparent, BorderWidth = 1f }.WithFill(UixColor.White.WithAlpha(0.2f)),
        new UixVisual().WithFill(UixColor.White.WithAlpha(0.1f)));

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Registered_ResolvesToTinted_ForEveryPreset(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet("slot.tinted", out _));
        Assert.Equal(UixSlotStyles.Tinted(theme), UixStyleRegistry.Resolve(UixSlotStyles.TintedClass, theme));
    }

    [Theory]
    [InlineData("SLOT.TINTED")]
    [InlineData("Slot.Tinted")]
    [InlineData("slot.TINTED")]
    public void CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void TintLayer_IsTintedResolvedForTintState(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        foreach (UixSlotState s in Enum.GetValues<UixSlotState>())
        {
            Assert.Equal(UixSlotStyles.Tinted(theme).Resolve(UixSlotStyles.TintStateFor(s)), UixSlotStyles.TintLayer(theme, s));
        }
    }

    [Fact]
    public void TintLayer_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.TintLayer(null!, UixSlotState.Normal));
    }

    [Fact]
    public void CustomRegistration_TintLayerAndVanillaSlotTintFollow()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColor bag = UixColor.FromHex("#74ffca");
        try
        {
            UixStyleRegistry.Register("slot.tinted", _ => Custom());
            UixStateStyles custom = Custom();
            Assert.Equal(custom.Normal, UixSlotStyles.TintLayer(theme, UixSlotState.Normal));
            Assert.Equal(custom.Hover, UixSlotStyles.TintLayer(theme, UixSlotState.Hover));
            Assert.Equal(custom.Active, UixSlotStyles.TintLayer(theme, UixSlotState.Highlighted));
            Assert.Equal(custom.Active, UixSlotStyles.TintLayer(theme, UixSlotState.Selected));
            Assert.Equal(UixSlotStyles.TintColor(UixSlotStyles.VanillaSlotBack(theme), bag, 0.4f), UixSlotStyles.VanillaSlotTint(theme, bag));
        }
        finally
        {
            UixStyleRegistry.ResetToBuiltIns();
        }
        Assert.Equal(UixSlotStyles.TintColor(UixSlotStyles.VanillaSlotBack(theme), bag, 0.12f), UixSlotStyles.VanillaSlotTint(theme, bag));
    }

    [Fact]
    public void SurvivesResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register("slot.tinted", _ => Custom());
        UixStyleRegistry.ResetToBuiltIns();
        Assert.True(UixStyleRegistry.TryGet("slot.tinted", out _));
        Assert.Equal(UixSlotStyles.Tinted(theme), UixStyleRegistry.Resolve("slot.tinted", theme));
    }
}

/// <summary>
/// The slot frame style classes <see cref="UixSlotStyles.ClassName"/> (<c>slot</c>) and <see cref="UixSlotStyles.SelectedClass"/>
/// (<c>slot.selected</c>): defaults equal <see cref="UixSlotStyles.Resolve"/>, <see cref="UixSlotStyles.ClassStateFor"/> mapping, and
/// <see cref="UixSlotStyles.ResolveRegistered"/> following an override and returning to the default after a reset. Mutates the global
/// style registry, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixSlotFrameRegistryTests : IDisposable
{
    public UixSlotFrameRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    public static IEnumerable<object[]> AllStates() => Enum.GetValues<UixSlotState>().Select(s => new object[] { s });

    private static UixVisual Marker(float alpha) =>
        new UixVisual { BorderColor = UixColor.White.WithAlpha(alpha), BorderWidth = 3f }.WithFill(UixColor.White.WithAlpha(alpha));

    private static UixStateStyles Custom() => new(Marker(0.11f), Marker(0.22f), Marker(0.33f), Marker(0.44f));

    [Fact]
    public void ClassNames()
    {
        Assert.Equal("slot", UixSlotStyles.ClassName);
        Assert.Equal("slot.selected", UixSlotStyles.SelectedClass);
    }

    [Theory]
    [InlineData("slot")]
    [InlineData("slot.selected")]
    [InlineData("SLOT")]
    [InlineData("Slot.Selected")]
    public void BothClasses_RegisteredAsBuiltIns_CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void SlotDefault_EqualsResolve_ForEveryPreset(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles slot = UixSlotStyles.Slot(theme);
        Assert.Equal(UixSlotStyles.Resolve(theme, UixSlotState.Normal), slot.Normal);
        Assert.Equal(UixSlotStyles.Resolve(theme, UixSlotState.Hover), slot.Hover);
        Assert.Equal(UixSlotStyles.Resolve(theme, UixSlotState.Highlighted), slot.Active);
        Assert.Equal(UixSlotStyles.Resolve(theme, UixSlotState.Normal), slot.Disabled); // slot grids have no disabled state
        Assert.Equal(slot, UixStyleRegistry.Resolve(UixSlotStyles.ClassName, theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void SlotSelectedDefault_IsSelectedInEveryState(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixVisual selected = UixSlotStyles.Resolve(theme, UixSlotState.Selected);
        Assert.Equal(UixStateStyles.Uniform(selected), UixSlotStyles.SlotSelected(theme));
        Assert.Equal(UixSlotStyles.SlotSelected(theme), UixStyleRegistry.Resolve(UixSlotStyles.SelectedClass, theme));
    }

    [Theory]
    [MemberData(nameof(AllStates))]
    public void ResolveRegistered_Defaults_EqualResolve(UixSlotState state)
    {
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            Assert.Equal(UixSlotStyles.Resolve(theme, state), UixSlotStyles.ResolveRegistered(theme, state));
        }
    }

    [Theory]
    [InlineData(UixSlotState.Normal, UixInteractionState.Normal)]
    [InlineData(UixSlotState.Hover, UixInteractionState.Hover)]
    [InlineData(UixSlotState.Highlighted, UixInteractionState.Active)]
    [InlineData(UixSlotState.Selected, UixInteractionState.Normal)]
    public void ClassStateFor_Mapping(UixSlotState state, UixInteractionState expected)
    {
        Assert.Equal(expected, UixSlotStyles.ClassStateFor(state));
    }

    [Fact]
    public void ClassStateFor_UnknownState_Normal()
    {
        Assert.Equal(UixInteractionState.Normal, UixSlotStyles.ClassStateFor((UixSlotState)99));
    }

    [Fact]
    public void ResolveRegistered_SlotOverride_IsPickedUp_SelectedUnaffected()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles custom = Custom();
        int before = UixStyleRegistry.Generation;
        UixStyleRegistry.Register(UixSlotStyles.ClassName, _ => custom);
        Assert.NotEqual(before, UixStyleRegistry.Generation); // what UixSlotGridRenderer watches to refresh

        Assert.Equal(custom.Normal, UixSlotStyles.ResolveRegistered(theme, UixSlotState.Normal));
        Assert.Equal(custom.Hover, UixSlotStyles.ResolveRegistered(theme, UixSlotState.Hover));
        Assert.Equal(custom.Active, UixSlotStyles.ResolveRegistered(theme, UixSlotState.Highlighted));
        // Selected reads slot.selected, which still has its default.
        Assert.Equal(UixSlotStyles.Resolve(theme, UixSlotState.Selected), UixSlotStyles.ResolveRegistered(theme, UixSlotState.Selected));
    }

    [Fact]
    public void ResolveRegistered_SelectedOverride_UsesItsNormalState_SlotUnaffected()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles custom = Custom();
        UixStyleRegistry.Register(UixSlotStyles.SelectedClass, _ => custom);

        Assert.Equal(custom.Normal, UixSlotStyles.ResolveRegistered(theme, UixSlotState.Selected));
        foreach (UixSlotState s in new[] { UixSlotState.Normal, UixSlotState.Hover, UixSlotState.Highlighted })
        {
            Assert.Equal(UixSlotStyles.Resolve(theme, s), UixSlotStyles.ResolveRegistered(theme, s));
        }
    }

    [Fact]
    public void ResolveRegistered_AfterResetToBuiltIns_ReturnsToDefault()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixSlotStyles.ClassName, _ => Custom());
        UixStyleRegistry.Register(UixSlotStyles.SelectedClass, _ => Custom());
        Assert.Equal(Custom().Normal, UixSlotStyles.ResolveRegistered(theme, UixSlotState.Normal));

        int before = UixStyleRegistry.Generation;
        UixStyleRegistry.ResetToBuiltIns();
        Assert.NotEqual(before, UixStyleRegistry.Generation);

        foreach (UixSlotState s in Enum.GetValues<UixSlotState>())
        {
            Assert.Equal(UixSlotStyles.Resolve(theme, s), UixSlotStyles.ResolveRegistered(theme, s));
        }
        Assert.True(UixStyleRegistry.TryGet(UixSlotStyles.ClassName, out _));
        Assert.True(UixStyleRegistry.TryGet(UixSlotStyles.SelectedClass, out _));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.Slot(null!));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.SlotSelected(null!));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.ResolveRegistered(null!, UixSlotState.Normal));
        Assert.Throws<ArgumentNullException>(() => UixSlotStyles.ResolveRegistered(null!, UixSlotState.Selected));
    }
}
