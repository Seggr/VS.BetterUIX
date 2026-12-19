using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// HydrateOrDiedrate's nutrition-deficit bar as a strip of the satiety bar (TODO-0471, config <c>RestyleHydrateOrDiedrateDeficitBar</c>):
/// the split geometry (<see cref="UixSatietySplitLayout"/>), the flash pulse per rise of the owner's flag (<see cref="UixDeficitFlash"/>),
/// the value semantics (<see cref="UixHydrateOrDiedrateDeficit.Fraction"/>) and the strip's style class
/// (<see cref="UixHydrateOrDiedrateDeficitStyles"/>). The style registry is global state, hence the collection and the reset around every test.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHydrateOrDiedrateDeficitTests : IDisposable
{
    private const float Eps = 1e-5f;
    private const float Frame = 1f / 60f;
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixHydrateOrDiedrateDeficitTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static void AssertColorNear(UixColor expected, UixColor actual)
    {
        Assert.Equal(expected.R, actual.R, Eps);
        Assert.Equal(expected.G, actual.G, Eps);
        Assert.Equal(expected.B, actual.B, Eps);
        Assert.Equal(expected.A, actual.A, Eps);
    }

    // ---------- split layout: constants / minimum part height ----------

    private static void AssertRectNear(UixRect expected, UixRect actual, string what = "")
    {
        Assert.True(Math.Abs(expected.X - actual.X) <= Eps, $"{what}.X: expected {expected.X}, got {actual.X}");
        Assert.True(Math.Abs(expected.Y - actual.Y) <= Eps, $"{what}.Y: expected {expected.Y}, got {actual.Y}");
        Assert.True(Math.Abs(expected.Width - actual.Width) <= Eps, $"{what}.Width: expected {expected.Width}, got {actual.Width}");
        Assert.True(Math.Abs(expected.Height - actual.Height) <= Eps, $"{what}.Height: expected {expected.Height}, got {actual.Height}");
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(3, UixSatietySplitLayout.StripParts);
        Assert.Equal(2f, UixSatietySplitLayout.MinPartUnits);
        Assert.Equal(2f, UixSatietySplitLayout.MinPartPixels);
    }

    [Theory]
    [InlineData(1f, 2f)]      // round half up(2 * 1) = 2
    [InlineData(1.25f, 3f)]   // round half up(2.5) = 3
    [InlineData(1.5f, 3f)]    // 3
    [InlineData(2f, 4f)]
    [InlineData(3f, 6f)]
    [InlineData(0.5f, 2f)]    // round half up(1) = 1, floored at MinPartPixels = 2
    public void MinPartHeight_MinPartUnitsTimesScale_RoundedHalfUp_AtLeastMinPartPixels(float scale, float expected)
    {
        Assert.Equal(expected, UixSatietySplitLayout.MinPartHeight(scale));
        Assert.Equal(Math.Max(UixSatietySplitLayout.MinPartPixels, UixPixel.RoundHalfUp(UixSatietySplitLayout.MinPartUnits * scale)),
            UixSatietySplitLayout.MinPartHeight(scale));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(0.005f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void MinPartHeight_InvalidScale_CountsAsOne(float scale)
    {
        Assert.Equal(2f, UixSatietySplitLayout.MinPartHeight(scale));
    }

    // ---------- split layout: Compute ----------

    private static void AssertSplitInvariants(UixRect bar, float scale, UixSatietySplit s)
    {
        Assert.True(s.IsSplit);
        Assert.Equal(bar, s.Track); // one track: the whole bar
        Assert.Equal(s.Inner.Y, s.Strip.Y);
        Assert.Equal(s.Inner.X, s.Strip.X);
        Assert.Equal(s.Inner.X, s.Bar.X);
        Assert.Equal(s.Inner.Width, s.Strip.Width);
        Assert.Equal(s.Inner.Width, s.Bar.Width);
        // Flush (no gap, no overlap), filling the inner area exactly.
        Assert.Equal(s.Strip.Bottom, s.Bar.Y, Eps);
        Assert.Equal(s.Inner.Bottom, s.Bar.Bottom, Eps);
        Assert.Equal(s.Inner.Height, s.Strip.Height + s.Bar.Height, Eps);
        Assert.True(s.Strip.Height >= UixSatietySplitLayout.MinPartHeight(scale), $"strip {s.Strip.Height} under min part");
        Assert.True(s.Bar.Height >= UixSatietySplitLayout.MinPartHeight(scale) - Eps, $"bar {s.Bar.Height} under min part");
        Assert.Equal(MathF.Floor(s.Strip.Height), s.Strip.Height); // whole pixels
        AssertRectNear(UixStatbarLayout.Inner(bar, scale), s.Inner, "inner = statbar inner");
    }

    [Fact]
    public void Compute_HudBarScale1_Inner8_Strip3_Bar5()
    {
        var bar = new UixRect(40f, 100f, 348.5f, 10f);
        UixSatietySplit s = UixSatietySplitLayout.Compute(bar, 1f);
        AssertSplitInvariants(bar, 1f, s);
        Assert.Equal(new UixRect(41f, 101f, 346.5f, 8f), s.Inner);
        Assert.Equal(new UixRect(41f, 101f, 346.5f, 3f), s.Strip);
        Assert.Equal(new UixRect(41f, 104f, 346.5f, 5f), s.Bar);
    }

    [Fact]
    public void Compute_Scale1_25_Inner10_Strip3_Bar7()
    {
        var bar = new UixRect(40f, 100f, 348.5f, 12.5f);
        UixSatietySplit s = UixSatietySplitLayout.Compute(bar, 1.25f);
        AssertSplitInvariants(bar, 1.25f, s);
        AssertRectNear(new UixRect(41.25f, 101.25f, 346f, 10f), s.Inner, "inner");
        AssertRectNear(new UixRect(41.25f, 101.25f, 346f, 3f), s.Strip, "strip");
        AssertRectNear(new UixRect(41.25f, 104.25f, 346f, 7f), s.Bar, "bar");
    }

    [Theory]
    // height, scale, inner x/y/w/h, strip, rest
    [InlineData(15f, 1.5f, 41.5f, 101.5f, 345.5f, 12f, 4f, 8f)]   // min part 3, round half up(4) = 4
    [InlineData(20f, 2f, 42f, 102f, 344.5f, 16f, 5f, 11f)]        // round half up(5.33) = 5 >= min part 4
    [InlineData(30f, 3f, 43f, 103f, 342.5f, 24f, 8f, 16f)]        // min part 6
    [InlineData(6f, 1f, 41f, 101f, 346.5f, 4f, 2f, 2f)]           // smallest that splits at scale 1: strip raised to min 2, rest 2
    [InlineData(12f, 2f, 42f, 102f, 344.5f, 8f, 4f, 4f)]          // strip raised to min 4, rest 4
    [InlineData(11f, 1.1f, 41.1f, 101.1f, 346.3f, 8.8f, 3f, 5.8f)] // fractional inner height stays in the satiety part
    public void Compute_Splits_TopThirdOfInnerIsStrip_RestIsBar(float height, float scale, float ix, float iy, float iw, float ih,
        float strip, float rest)
    {
        var bar = new UixRect(40f, 100f, 348.5f, height);
        UixSatietySplit s = UixSatietySplitLayout.Compute(bar, scale);
        AssertSplitInvariants(bar, scale, s);
        AssertRectNear(new UixRect(ix, iy, iw, ih), s.Inner, "inner");
        AssertRectNear(new UixRect(ix, iy, iw, strip), s.Strip, "strip");
        AssertRectNear(new UixRect(ix, iy + strip, iw, rest), s.Bar, "bar");
    }

    [Theory]
    [InlineData(5f, 1f)]    // inner 3: strip 2, rest 1 < 2
    [InlineData(5.9f, 1f)]  // inner 3.9: strip 2, rest 1.9 < 2
    [InlineData(2.9f, 1f)]
    [InlineData(1f, 1f)]    // inner height clamped to 0
    [InlineData(7f, 2f)]    // inner 3: strip 4, rest -1
    [InlineData(11f, 2f)]   // inner 7: strip 4, rest 3 < 4
    public void Compute_TooShortForBothParts_NotSplit_BarIsInner(float height, float scale)
    {
        var bar = new UixRect(10f, 20f, 100f, height);
        UixSatietySplit s = UixSatietySplitLayout.Compute(bar, scale);
        Assert.False(s.IsSplit);
        Assert.Equal(default(UixRect), s.Strip);
        Assert.Equal(bar, s.Track);
        Assert.Equal(UixStatbarLayout.Inner(bar, scale), s.Inner);
        Assert.Equal(s.Inner, s.Bar);
    }

    [Fact]
    public void Compute_Height5Scale1_NotSplit_InnerInsetByBorder()
    {
        UixSatietySplit s = UixSatietySplitLayout.Compute(new UixRect(10f, 20f, 100f, 5f), 1f);
        Assert.False(s.IsSplit);
        Assert.Equal(new UixRect(11f, 21f, 98f, 3f), s.Inner);
        Assert.Equal(s.Inner, s.Bar);
    }

    [Fact]
    public void Compute_NoInnerWidth_NotSplit_BarIsInner()
    {
        var bar = new UixRect(10f, 20f, 2f, 10f);
        UixSatietySplit s = UixSatietySplitLayout.Compute(bar, 1f);
        Assert.False(s.IsSplit);
        Assert.Equal(bar, s.Track);
        Assert.Equal(default(UixRect), s.Strip);
        Assert.Equal(new UixRect(11f, 21f, 0f, 8f), s.Inner);
        Assert.Equal(s.Inner, s.Bar);
    }

    public static IEnumerable<object[]> InvalidBars() => new[]
    {
        new object[] { new UixRect(10f, 20f, 100f, 0f) },
        new object[] { new UixRect(10f, 20f, 0f, 10f) },
        new object[] { new UixRect(10f, 20f, 100f, -10f) },
        new object[] { new UixRect(10f, 20f, -100f, 10f) },
        new object[] { new UixRect(10f, 20f, 100f, float.NaN) },
        new object[] { new UixRect(10f, 20f, float.NaN, 10f) },
        new object[] { new UixRect(10f, 20f, 100f, float.PositiveInfinity) },
        new object[] { new UixRect(10f, 20f, float.PositiveInfinity, 10f) },
        new object[] { new UixRect(float.NaN, 20f, 100f, 10f) },
        new object[] { new UixRect(10f, float.NegativeInfinity, 100f, 10f) },
    };

    [Theory]
    [MemberData(nameof(InvalidBars))]
    public void Compute_EmptyOrNonFiniteBar_NotSplit_TrackIsBar_RestEmpty(UixRect bar)
    {
        UixSatietySplit s = UixSatietySplitLayout.Compute(bar, 1f);
        Assert.False(s.IsSplit);
        Assert.Equal(bar, s.Track);
        Assert.Equal(default(UixRect), s.Inner);
        Assert.Equal(default(UixRect), s.Strip);
        Assert.Equal(default(UixRect), s.Bar);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidScale_SameAsScaleOne(float scale)
    {
        var bar = new UixRect(0f, 0f, 200f, 10f);
        Assert.Equal(UixSatietySplitLayout.Compute(bar, 1f), UixSatietySplitLayout.Compute(bar, scale));
        // and the 5 px bar stays unsplit like at scale 1
        Assert.False(UixSatietySplitLayout.Compute(new UixRect(0f, 0f, 200f, 5f), scale).IsSplit);
    }

    // ---------- split layout: IsOnStrip ----------

    [Theory]
    [InlineData(10f, 20f, true)]       // track top-left corner (on the border): in
    [InlineData(10.5f, 20.5f, true)]   // inside the top border
    [InlineData(109.99f, 23.99f, true)]
    [InlineData(60f, 22f, true)]
    [InlineData(110f, 21f, false)]     // track right edge: out
    [InlineData(50f, 24f, false)]      // strip bottom (= the satiety part's top): out
    [InlineData(9.99f, 21f, false)]
    [InlineData(50f, 19.99f, false)]
    [InlineData(50f, 25f, false)]      // on the satiety part below
    public void IsOnStrip_TrackTopBorderIncluded_LeftTopInclusive_RightBottomExclusive(float x, float y, bool expected)
    {
        UixSatietySplit s = UixSatietySplitLayout.Compute(new UixRect(10f, 20f, 100f, 10f), 1f);
        Assert.True(s.IsSplit);
        Assert.Equal(new UixRect(11f, 21f, 98f, 3f), s.Strip);
        Assert.Equal(expected, UixSatietySplitLayout.IsOnStrip(s, x, y));
    }

    [Fact]
    public void IsOnStrip_NotSplit_AlwaysFalse()
    {
        UixSatietySplit s = UixSatietySplitLayout.Compute(new UixRect(10f, 20f, 100f, 5f), 1f);
        Assert.False(s.IsSplit);
        Assert.False(UixSatietySplitLayout.IsOnStrip(s, 10f, 20f));
        Assert.False(UixSatietySplitLayout.IsOnStrip(s, 50f, 21f));
        Assert.False(UixSatietySplitLayout.IsOnStrip(default, 0f, 0f));
    }

    // ---------- split layout: corner radii ----------

    [Fact]
    public void StripRadii_RoundTop_SquareBottom()
    {
        Assert.Equal(new UixCornerRadii(3f, 3f, 0f, 0f), UixSatietySplitLayout.StripRadii(3f));
    }

    [Fact]
    public void BarRadii_SquareTop_RoundBottom()
    {
        Assert.Equal(new UixCornerRadii(0f, 0f, 3f, 3f), UixSatietySplitLayout.BarRadii(3f));
    }

    // ---------- flash ----------

    private static UixDeficitFlash Run(UixDeficitFlash state, bool flag, float seconds, List<UixDeficitFlash>? log = null)
    {
        int frames = (int)MathF.Round(seconds / Frame);
        for (int i = 0; i < frames; i++)
        {
            state = UixDeficitFlash.Advance(state, flag, Frame);
            log?.Add(state);
        }
        return state;
    }

    private static int PulseStarts(IEnumerable<UixDeficitFlash> frames)
    {
        int starts = 0;
        bool was = false;
        foreach (UixDeficitFlash f in frames)
        {
            if (f.Flashing && !was)
            {
                starts++;
            }
            was = f.Flashing;
        }
        return starts;
    }

    [Fact]
    public void Flash_Rise_StartsOnePulse_WithAlpha()
    {
        UixDeficitFlash s = UixDeficitFlash.Advance(default, true, Frame);
        Assert.True(s.OwnerFlag);
        Assert.True(s.Flashing);
        Assert.True(s.Alpha > 0f);
        Assert.Equal(UixStatbarLayout.FlashSpeed * Frame, s.FlashTime, Eps);
    }

    [Fact]
    public void Flash_PulseEndsAfterAboutHalfASecond_EvenWhileFlagStaysTrue()
    {
        var log = new List<UixDeficitFlash>();
        UixDeficitFlash s = Run(default, true, 2.5f, log);
        int end = log.FindIndex(f => !f.Flashing);
        Assert.True(end > 0, "the pulse never ended");
        float seconds = (end + 1) * Frame;
        Assert.InRange(seconds, 0.50f, 0.55f); // pi / FlashSpeed = 0.524 s
        Assert.All(log.Take(end), f => Assert.True(f.Flashing));
        Assert.All(log.Skip(end), f =>
        {
            Assert.False(f.Flashing);
            Assert.Equal(0f, f.Alpha);
            Assert.True(f.OwnerFlag);
        });
        Assert.Equal(1, PulseStarts(log));
        Assert.Equal(0f, s.Alpha);
    }

    [Fact]
    public void Flash_FalseTrueFalseTrue_OnePulsePerRise()
    {
        // HydrateOrDiedrate's cadence while the deficit is severe: the flag toggles every 2.5 s.
        var log = new List<UixDeficitFlash>();
        UixDeficitFlash s = Run(default, false, 1f, log);
        int rise1 = log.Count;
        s = Run(s, true, 2.5f, log);
        s = Run(s, false, 2.5f, log);
        int rise2 = log.Count;
        Run(s, true, 2.5f, log);
        Assert.Equal(2, PulseStarts(log));
        Assert.All(log.Take(rise1), f => Assert.Equal(0f, f.Alpha));
        Assert.True(log[rise1].Flashing && log[rise1].Alpha > 0f);
        Assert.True(log[rise2].Flashing && log[rise2].Alpha > 0f);
        Assert.Equal(UixStatbarLayout.FlashSpeed * Frame, log[rise2].FlashTime, Eps);
        Assert.False(log[rise2 - 1].Flashing); // the first pulse had ended long before
    }

    [Fact]
    public void Flash_RiseDuringRunningPulse_RestartsIt()
    {
        UixDeficitFlash s = Run(default, true, 5 * Frame);
        Assert.True(s.Flashing);
        float before = s.FlashTime;
        Assert.True(before > UixStatbarLayout.FlashSpeed * Frame * 4f);
        s = UixDeficitFlash.Advance(s, false, Frame); // falling flag does not stop the running pulse
        Assert.True(s.Flashing);
        Assert.False(s.OwnerFlag);
        Assert.True(s.FlashTime > before);
        s = UixDeficitFlash.Advance(s, true, Frame); // new rise: FlashTime from 0
        Assert.True(s.Flashing);
        Assert.True(s.OwnerFlag);
        Assert.Equal(UixStatbarLayout.FlashSpeed * Frame, s.FlashTime, Eps);
        Assert.True(s.Alpha > 0f);
    }

    [Fact]
    public void Flash_FlagFalse_StaysAlphaZero()
    {
        var log = new List<UixDeficitFlash>();
        Run(default, false, 10f, log);
        Assert.All(log, f =>
        {
            Assert.False(f.OwnerFlag);
            Assert.False(f.Flashing);
            Assert.Equal(0f, f.Alpha);
        });
    }

    [Fact]
    public void Flash_AlphaStaysInUnitRange()
    {
        var log = new List<UixDeficitFlash>();
        UixDeficitFlash s = default;
        for (int cycle = 0; cycle < 4; cycle++)
        {
            s = Run(s, true, 2.5f, log);
            s = Run(s, false, 2.5f, log);
        }
        Assert.All(log, f => Assert.InRange(f.Alpha, 0f, 1f));
        Assert.Equal(4, PulseStarts(log));
    }

    // ---------- fraction ----------

    [Theory]
    [InlineData(0f, 0f, 100f, 0f)]
    [InlineData(1f, 0f, 100f, 0.01f)]     // 1 %: exactly MinFraction, so not drawn
    [InlineData(50f, 0f, 100f, 0.5f)]
    [InlineData(150f, 0f, 100f, 1f)]      // clamped
    [InlineData(-5f, 0f, 100f, 0f)]       // clamped
    [InlineData(50f, 20f, 120f, 0.5f)]    // min != 0: value / (max - min), min NOT subtracted from the value
    [InlineData(20f, 20f, 120f, 0.2f)]
    public void Fraction_ValueOverRange(float value, float min, float max, float expected)
    {
        Assert.Equal(expected, UixHydrateOrDiedrateDeficit.Fraction(value, min, max), Eps);
        Assert.Equal(UixStatbarLayout.Fraction(value, min, max), UixHydrateOrDiedrateDeficit.Fraction(value, min, max));
    }

    [Fact]
    public void Fraction_OnePercent_IsNotAboveMinFraction()
    {
        float f = UixHydrateOrDiedrateDeficit.Fraction(1f, 0f, 100f);
        Assert.False(f > UixStatbarLayout.MinFraction);
        Assert.True(UixHydrateOrDiedrateDeficit.Fraction(1.5f, 0f, 100f) > UixStatbarLayout.MinFraction);
    }

    [Theory]
    [InlineData(5f, 10f, 10f)]                 // empty range
    [InlineData(5f, 10f, 0f)]                  // inverted range
    [InlineData(float.NaN, 0f, 100f)]
    [InlineData(5f, float.NaN, 100f)]
    [InlineData(5f, 0f, float.PositiveInfinity)]
    [InlineData(float.PositiveInfinity, 0f, 100f)]
    public void Fraction_InvalidRangeOrValue_Zero(float value, float min, float max)
    {
        Assert.Equal(0f, UixHydrateOrDiedrateDeficit.Fraction(value, min, max));
    }

    // ---------- member names ----------

    [Fact]
    public void ModId_And_CheckedVersion()
    {
        Assert.Equal("hydrateordiedrate", UixHydrateOrDiedrateDeficit.ModId);
        Assert.Equal(UixHydrateOrDiedrateStats.ModId, UixHydrateOrDiedrateDeficit.ModId);
        Assert.Equal("2.5.12", UixHydrateOrDiedrateDeficit.CheckedVersion);
    }

    // ---------- styles ----------

    [Fact]
    public void ClassName_IsTheExtraStatbarNamingOfHoDsElementKey()
    {
        Assert.Equal("hud.statbar.hydrateordiedrate.nutritiondeficitstatbar", UixHydrateOrDiedrateDeficitStyles.ClassName);
        Assert.Equal(UixHydrateOrDiedrateDeficitStyles.ClassName, UixExtraStatbarStyles.ClassName("hydrateordiedrate", "nutritionDeficitStatbar"));
        Assert.Equal(UixHydrateOrDiedrateDeficitStyles.ClassName,
            UixExtraStatbarStyles.ClassName(UixHydrateOrDiedrateDeficit.ModId, UixHydrateOrDiedrateDeficitStyles.ElementKey));
    }

    [Fact]
    public void OwnColor_IsHoDsOrangeAtPointSeven()
    {
        AssertColorNear(new UixColor(1f, 0.5f, 0f, 0.7f), UixHydrateOrDiedrateDeficitStyles.OwnColor);
    }

    [Fact]
    public void DefaultColor_IsOwnColorOpaque()
    {
        AssertColorNear(new UixColor(1f, 0.5f, 0f, 1f), UixHydrateOrDiedrateDeficitStyles.DefaultColor(Theme));
        AssertColorNear(UixExtraStatbarStyles.DefaultColor(Theme, UixHydrateOrDiedrateDeficitStyles.OwnColor),
            UixHydrateOrDiedrateDeficitStyles.DefaultColor(Theme));
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Defaults_EveryStateFlatDefault_BarColorRoundTrips(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor expected = UixHydrateOrDiedrateDeficitStyles.DefaultColor(theme);
        AssertColorNear(new UixColor(1f, 0.5f, 0f, 1f), expected); // theme-independent: HoD's own colour
        UixStateStyles styles = UixHydrateOrDiedrateDeficitStyles.Defaults(theme);
        foreach (UixVisual v in new[] { styles.Normal, styles.Hover, styles.Active, styles.Disabled })
        {
            AssertColorNear(expected, v.FillFrom);
            AssertColorNear(expected, v.FillTo);
        }
        AssertColorNear(expected, UixHydrateOrDiedrateDeficitStyles.BarColor(styles));
    }

    [Fact]
    public void Registry_ContainsTheClassAfterReset_ResolvesToDefaults()
    {
        UixStyleRegistry.ResetToBuiltIns();
        Assert.True(UixStyleRegistry.TryGet(UixHydrateOrDiedrateDeficitStyles.ClassName, out _));
        UixStateStyles resolved = UixStyleRegistry.Resolve(UixHydrateOrDiedrateDeficitStyles.ClassName, Theme);
        Assert.Equal(UixHydrateOrDiedrateDeficitStyles.Defaults(Theme), resolved);
        AssertColorNear(UixHydrateOrDiedrateDeficitStyles.DefaultColor(Theme), UixHydrateOrDiedrateDeficitStyles.BarColor(resolved));
    }

    [Fact]
    public void Registry_OverrideApplies_AndResetRestores()
    {
        var green = new UixColor(0f, 1f, 0f, 1f);
        UixStyleRegistry.Register(UixHydrateOrDiedrateDeficitStyles.ClassName, _ => UixStateStyles.Uniform(new UixVisual().WithFill(green)));
        AssertColorNear(green,
            UixHydrateOrDiedrateDeficitStyles.BarColor(UixStyleRegistry.Resolve(UixHydrateOrDiedrateDeficitStyles.ClassName, Theme)));
        UixStyleRegistry.ResetToBuiltIns();
        AssertColorNear(UixHydrateOrDiedrateDeficitStyles.DefaultColor(Theme),
            UixHydrateOrDiedrateDeficitStyles.BarColor(UixStyleRegistry.Resolve(UixHydrateOrDiedrateDeficitStyles.ClassName, Theme)));
    }
}
