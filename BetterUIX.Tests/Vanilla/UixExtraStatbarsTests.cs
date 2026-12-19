using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Extra HUD status bars (TODO-0469): the per-bar style class (<see cref="UixExtraStatbarStyles"/>: class name, default colour,
/// defaults / bar colour round trip) and the cinematic-fade wake rule (<see cref="UixExtraStatbars"/>: fraction, wake).
/// </summary>
public class UixExtraStatbarsTests
{
    private const float Eps = 1e-5f;
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static void AssertColorNear(UixColor expected, UixColor actual)
    {
        Assert.Equal(expected.R, actual.R, Eps);
        Assert.Equal(expected.G, actual.G, Eps);
        Assert.Equal(expected.B, actual.B, Eps);
        Assert.Equal(expected.A, actual.A, Eps);
    }

    // ---------- class name ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("hud.statbar.", UixExtraStatbarStyles.ClassPrefix);
        Assert.Equal("mod", UixExtraStatbarStyles.UnknownOwner);
        Assert.Equal("bar", UixExtraStatbarStyles.UnknownKey);
    }

    [Theory]
    [InlineData("hydrateordiedrate", "thirststatsbar")]
    [InlineData("HydrateOrDiedrate", "thirstStatsBar")]
    [InlineData("  HydrateOrDiedrate ", "ThirstStatsBar")]
    public void ClassName_HydrateOrDiedrateThirstBar(string owner, string key)
    {
        Assert.Equal("hud.statbar.hydrateordiedrate.thirststatsbar", UixExtraStatbarStyles.ClassName(owner, key));
    }

    [Theory]
    [InlineData("My Mod", "Bar #2", "hud.statbar.my-mod.bar-2")]
    [InlineData("a--b", "c  d", "hud.statbar.a-b.c-d")]           // runs collapse
    [InlineData("a.b", "x/y\\z", "hud.statbar.a-b.x-y-z")]          // '.' never leaks into a segment
    [InlineData("--lead", "trail!!", "hud.statbar.lead.trail")]     // no leading / trailing '-'
    [InlineData("snake_case", "KEY_9", "hud.statbar.snake_case.key_9")] // '_' and digits kept
    [InlineData("Café", "ÉTÉ bar", "hud.statbar.caf.t-bar")]        // non-ASCII letters are not a-z
    [InlineData("ABC123", "XYZ", "hud.statbar.abc123.xyz")]
    public void ClassName_LowerCasesAndReplacesNonAlnum(string owner, string key, string expected)
    {
        Assert.Equal(expected, UixExtraStatbarStyles.ClassName(owner, key));
    }

    [Theory]
    [InlineData(null, null, "hud.statbar.mod.bar")]
    [InlineData("", "", "hud.statbar.mod.bar")]
    [InlineData("   ", "\t", "hud.statbar.mod.bar")]
    [InlineData("!!!", "###", "hud.statbar.mod.bar")]
    [InlineData(null, "thirst", "hud.statbar.mod.thirst")]
    [InlineData("hod", null, "hud.statbar.hod.bar")]
    public void ClassName_EmptySegments_UseFallbacks(string? owner, string? key, string expected)
    {
        Assert.Equal(expected, UixExtraStatbarStyles.ClassName(owner, key));
    }

    [Fact]
    public void ClassName_AlwaysStartsWithPrefixAndHasThreeDotSeparatedParts()
    {
        string name = UixExtraStatbarStyles.ClassName("Some.Mod.Id", "key.with.dots");
        Assert.StartsWith(UixExtraStatbarStyles.ClassPrefix, name);
        string[] parts = name.Substring(UixExtraStatbarStyles.ClassPrefix.Length).Split('.');
        Assert.Equal(new[] { "some-mod-id", "key-with-dots" }, parts);
    }

    // ---------- default colour ----------

    [Fact]
    public void DefaultColor_OwnColour_MadeOpaque()
    {
        var own = new UixColor(0.2f, 0.4f, 0.6f, 0.5f);
        AssertColorNear(new UixColor(0.2f, 0.4f, 0.6f, 1f), UixExtraStatbarStyles.DefaultColor(Theme, own));
    }

    [Fact]
    public void DefaultColor_OpaqueOwnColour_Unchanged()
    {
        var own = new UixColor(0.1f, 0.5f, 0.9f, 1f);
        AssertColorNear(own, UixExtraStatbarStyles.DefaultColor(Theme, own));
    }

    [Fact]
    public void DefaultColor_NoColour_ThemePrimaryOpaque()
    {
        AssertColorNear(Theme.Colors.Primary.WithAlpha(1f), UixExtraStatbarStyles.DefaultColor(Theme, null));
    }

    [Fact]
    public void DefaultColor_TransparentColour_ThemePrimaryOpaque()
    {
        AssertColorNear(Theme.Colors.Primary.WithAlpha(1f), UixExtraStatbarStyles.DefaultColor(Theme, new UixColor(1f, 0f, 0f, 0f)));
    }

    [Theory]
    [InlineData(float.NaN, 0f, 0f)]
    [InlineData(0f, float.PositiveInfinity, 0f)]
    [InlineData(0f, 0f, float.NegativeInfinity)]
    public void DefaultColor_NonFiniteChannel_ThemePrimaryOpaque(float r, float g, float b)
    {
        AssertColorNear(Theme.Colors.Primary.WithAlpha(1f), UixExtraStatbarStyles.DefaultColor(Theme, new UixColor(r, g, b, 1f)));
    }

    [Fact]
    public void DefaultColor_FollowsTheTheme()
    {
        var primary = new UixColor(0.9f, 0.3f, 0.1f, 0.5f);
        UixTheme other = Theme with { Colors = Theme.Colors with { Primary = primary } };
        AssertColorNear(primary.WithAlpha(1f), UixExtraStatbarStyles.DefaultColor(other, null));
    }

    [Fact]
    public void DefaultColor_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixExtraStatbarStyles.DefaultColor(null!, null));
    }

    // ---------- defaults / bar colour ----------

    [Fact]
    public void Defaults_EveryStateIsTheFlatDefaultFill()
    {
        var own = new UixColor(0.3f, 0.6f, 0.9f, 0.4f);
        UixColor expected = UixExtraStatbarStyles.DefaultColor(Theme, own);
        UixStateStyles styles = UixExtraStatbarStyles.Defaults(Theme, own);
        foreach (UixVisual v in new[] { styles.Normal, styles.Hover, styles.Active, styles.Disabled })
        {
            AssertColorNear(expected, v.FillFrom);
            AssertColorNear(expected, v.FillTo);
        }
    }

    [Theory]
    [InlineData(0.3f, 0.6f, 0.9f, 0.4f)]
    [InlineData(1f, 0f, 0f, 1f)]
    [InlineData(0f, 0f, 0f, 0f)] // transparent -> theme primary
    public void BarColor_OfDefaults_IsDefaultColor(float r, float g, float b, float a)
    {
        var own = new UixColor(r, g, b, a);
        AssertColorNear(UixExtraStatbarStyles.DefaultColor(Theme, own),
            UixExtraStatbarStyles.BarColor(UixExtraStatbarStyles.Defaults(Theme, own)));
    }

    [Fact]
    public void BarColor_OfDefaultsWithoutColour_IsThemePrimary()
    {
        AssertColorNear(Theme.Colors.Primary.WithAlpha(1f), UixExtraStatbarStyles.BarColor(UixExtraStatbarStyles.Defaults(Theme, null)));
    }

    [Fact]
    public void BarColor_IsNormalFillFrom()
    {
        var from = new UixColor(0.1f, 0.2f, 0.3f, 1f);
        var to = new UixColor(0.7f, 0.8f, 0.9f, 1f);
        var styles = new UixStateStyles(new UixVisual().WithGradient(from, to, 90f), new UixVisual().WithFill(to),
            new UixVisual().WithFill(to), new UixVisual().WithFill(to));
        AssertColorNear(from, UixExtraStatbarStyles.BarColor(styles));
    }

    [Fact]
    public void Defaults_NullTheme_Throws_BarColor_NullStyles_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixExtraStatbarStyles.Defaults(null!, null));
        Assert.Throws<ArgumentNullException>(() => UixExtraStatbarStyles.BarColor(null!));
    }

    // ---------- fraction ----------

    [Theory]
    [InlineData(5f, 0f, 10f, 0.5f)]
    [InlineData(0f, 0f, 10f, 0f)]
    [InlineData(10f, 0f, 10f, 1f)]
    [InlineData(-5f, 0f, 10f, 0f)]   // clamped low
    [InlineData(15f, 0f, 10f, 1f)]   // clamped high
    [InlineData(0f, -10f, 10f, 0.5f)]
    [InlineData(7.5f, 5f, 15f, 0.25f)]
    public void Fraction_ClampedToUnit(float value, float min, float max, float expected)
    {
        float? f = UixExtraStatbars.Fraction(value, min, max);
        Assert.NotNull(f);
        Assert.Equal(expected, f!.Value, Eps);
    }

    [Theory]
    [InlineData(5f, 10f, 10f)]  // empty range
    [InlineData(5f, 10f, 0f)]   // inverted range
    [InlineData(float.NaN, 0f, 10f)]
    [InlineData(5f, float.NaN, 10f)]
    [InlineData(5f, 0f, float.NaN)]
    [InlineData(float.PositiveInfinity, 0f, 10f)]
    [InlineData(5f, float.NegativeInfinity, 10f)]
    [InlineData(5f, 0f, float.PositiveInfinity)]
    public void Fraction_NoUsableRangeOrValue_IsNull(float value, float min, float max)
    {
        Assert.Null(UixExtraStatbars.Fraction(value, min, max));
    }

    // ---------- wake ----------

    [Fact]
    public void ShouldWake_LineCrossing_Wakes()
    {
        // 25 -> 19 crosses the line at 20; the fraction moved only 0.06 (below epsilon 0.1).
        Assert.True(UixExtraStatbars.ShouldWake(25f, 19f, 0.25f, 0.19f, 10f, 0.1f));
        // Upward too.
        Assert.True(UixExtraStatbars.ShouldWake(19f, 21f, 0.19f, 0.21f, 10f, 0.1f));
    }

    [Fact]
    public void ShouldWake_ReachingALineExactly_Wakes()
    {
        // A fill ending on a line counts as below it: 20.5 -> 20 crosses.
        Assert.True(UixExtraStatbars.ShouldWake(20.5f, 20f, 0.205f, 0.2f, 10f, 0.1f));
    }

    [Fact]
    public void ShouldWake_JumpBeyondEpsilon_Wakes()
    {
        Assert.True(UixExtraStatbars.ShouldWake(50f, 52f, 0.5f, 0.7f, 0f, 0.1f));
        Assert.True(UixExtraStatbars.ShouldWake(50f, 52f, 0.7f, 0.5f, 100f, 0.1f)); // same segment, but a big fraction drop
    }

    [Fact]
    public void ShouldWake_SmallDriftWithoutCrossing_Sleeps()
    {
        Assert.False(UixExtraStatbars.ShouldWake(25f, 24f, 0.25f, 0.24f, 10f, 0.1f));
        Assert.False(UixExtraStatbars.ShouldWake(25f, 25f, 0.25f, 0.25f, 10f, 0.1f));
        Assert.False(UixExtraStatbars.ShouldWake(25f, 21f, 0.25f, 0.375f, 10f, 0.125f)); // exactly epsilon is not beyond
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-10f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ShouldWake_NonPositiveOrInvalidInterval_IgnoresLines(float interval)
    {
        // 25 -> 19 would cross the line at 20 with interval 10; without a usable interval only the epsilon counts.
        Assert.False(UixExtraStatbars.ShouldWake(25f, 19f, 0.25f, 0.19f, interval, 0.1f));
        Assert.True(UixExtraStatbars.ShouldWake(25f, 19f, 0.25f, 0.5f, interval, 0.1f));
    }

    [Fact]
    public void ShouldWake_BarAppearsOrDisappears_Wakes()
    {
        Assert.True(UixExtraStatbars.ShouldWake(null, 5f, null, 0.5f, 10f, 0.1f));
        Assert.True(UixExtraStatbars.ShouldWake(5f, null, 0.5f, null, 10f, 0.1f));
        Assert.True(UixExtraStatbars.ShouldWake(null, 5f, null, 0.5f, 0f, 0.1f)); // fraction appears
        Assert.False(UixExtraStatbars.ShouldWake(null, null, null, null, 10f, 0.1f));
    }
}
