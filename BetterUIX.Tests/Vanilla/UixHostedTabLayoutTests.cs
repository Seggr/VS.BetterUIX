using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixHostedTabLayout"/>: measuring hosted tab content (<see cref="UixHostedTabLayout.Extent"/>,
/// <see cref="UixHostedTabLayout.AreaFor"/>, <see cref="UixHostedTabLayout.ToAreaUnits"/>), the growth limiter
/// (<see cref="UixHostedTabLayout.Settle"/>) and the "host the foreign-patched Character tab" decision and Notification
/// (<see cref="UixHostedTabLayout.ShouldHostCharacterTab"/>, <see cref="UixHostedTabLayout.ForeignOwners"/>,
/// <see cref="UixHostedTabLayout.HostedMessage"/>).
/// </summary>
public class UixHostedTabLayoutTests
{
    private const float Eps = 1e-4f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearExtent(float width, float height, UixTabExtent actual)
    {
        Near(width, actual.Width);
        Near(height, actual.Height);
    }

    // ---------- Extent ----------

    [Fact]
    public void Extent_Null_IsZero()
    {
        Assert.Equal(new UixTabExtent(0f, 0f), UixHostedTabLayout.Extent(null));
    }

    [Fact]
    public void Extent_Empty_IsZero()
    {
        Assert.Equal(new UixTabExtent(0f, 0f), UixHostedTabLayout.Extent(Array.Empty<UixRect>()));
    }

    [Fact]
    public void Extent_SingleRect_RightAndBottomEdges()
    {
        NearExtent(110f, 70f, UixHostedTabLayout.Extent(new[] { new UixRect(10f, 20f, 100f, 50f) }));
    }

    [Fact]
    public void Extent_MaxRightAndMaxBottom_WinIndependently()
    {
        // The widest rect is not the tallest: each edge takes its own maximum.
        UixRect[] rects =
        {
            new(0f, 0f, 400f, 20f),   // right 400, bottom 20
            new(5f, 100f, 50f, 250f), // right 55, bottom 350
            new(300f, 30f, 80f, 40f), // right 380, bottom 70
        };
        NearExtent(400f, 350f, UixHostedTabLayout.Extent(rects));
    }

    public static IEnumerable<object[]> UnusableRects() => new[]
    {
        new object[] { new UixRect(float.NaN, 0f, 500f, 500f) },
        new object[] { new UixRect(0f, float.NaN, 500f, 500f) },
        new object[] { new UixRect(0f, 0f, float.NaN, 500f) },
        new object[] { new UixRect(0f, 0f, 500f, float.NaN) },
        new object[] { new UixRect(float.PositiveInfinity, 0f, 500f, 500f) },
        new object[] { new UixRect(0f, float.NegativeInfinity, 500f, 500f) },
        new object[] { new UixRect(0f, 0f, float.PositiveInfinity, 500f) },
        new object[] { new UixRect(0f, 0f, 500f, float.PositiveInfinity) },
        new object[] { new UixRect(0f, 0f, 0f, 500f) },   // zero width (EndClip marker)
        new object[] { new UixRect(0f, 0f, 500f, 0f) },   // zero height
        new object[] { new UixRect(0f, 0f, 0f, 0f) },     // zero-size watcher
        new object[] { new UixRect(600f, 600f, -10f, 50f) }, // negative width
        new object[] { new UixRect(600f, 600f, 50f, -10f) }, // negative height
    };

    [Theory]
    [MemberData(nameof(UnusableRects))]
    public void Extent_UnusableRect_Ignored(UixRect bad)
    {
        var good = new UixRect(10f, 10f, 100f, 40f);
        NearExtent(110f, 50f, UixHostedTabLayout.Extent(new[] { good, bad }));
        NearExtent(110f, 50f, UixHostedTabLayout.Extent(new[] { bad, good }));
        Assert.Equal(new UixTabExtent(0f, 0f), UixHostedTabLayout.Extent(new[] { bad }));
    }

    [Fact]
    public void Extent_NegativeOrigin_NeverShrinks_OnlyRightAndBottomCount()
    {
        // Content left of / above the area's origin: its right / bottom edge counts, its negative start does not shrink anything.
        UixRect[] rects =
        {
            new(0f, 0f, 30f, 30f),
            new(-10f, -20f, 50f, 25f), // right 40, bottom 5
        };
        NearExtent(40f, 30f, UixHostedTabLayout.Extent(rects));
    }

    [Fact]
    public void Extent_EntirelyLeftAndAboveOrigin_StaysZero()
    {
        // Right / bottom edges below 0 never make the extent negative.
        Assert.Equal(new UixTabExtent(0f, 0f), UixHostedTabLayout.Extent(new[] { new UixRect(-100f, -100f, 10f, 10f) }));
    }

    [Fact]
    public void Extent_FractionalEdges_KeptExactly()
    {
        NearExtent(100.25f, 50.75f, UixHostedTabLayout.Extent(new[] { new UixRect(0.25f, 0.5f, 100f, 50.25f) }));
    }

    // ---------- AreaFor ----------

    [Fact]
    public void AreaFor_SubtractsBleedFromBothDimensions()
    {
        NearExtent(385f, 325f, UixHostedTabLayout.AreaFor(new UixTabExtent(388f, 328f), 3f));
    }

    [Fact]
    public void AreaFor_ZeroBleed_Unchanged()
    {
        NearExtent(388f, 328f, UixHostedTabLayout.AreaFor(new UixTabExtent(388f, 328f), 0f));
    }

    [Theory]
    [InlineData(2f, 2f)]
    [InlineData(3f, 3f)]
    [InlineData(0f, 0f)]
    [InlineData(1f, 100f)]
    public void AreaFor_ExtentAtOrBelowBleed_ClampsAtZero(float width, float height)
    {
        UixTabExtent area = UixHostedTabLayout.AreaFor(new UixTabExtent(width, height), 3f);
        Assert.Equal(0f, area.Width);
        Assert.True(area.Height >= 0f);
        if (height <= 3f)
        {
            Assert.Equal(0f, area.Height);
        }
        else
        {
            Near(height - 3f, area.Height);
        }
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-3f)]
    [InlineData(-1000f)]
    public void AreaFor_NonFiniteOrNegativeBleed_TreatedAsZero(float bleed)
    {
        // Never grows the area (a negative bleed would) and never yields NaN.
        NearExtent(388f, 328f, UixHostedTabLayout.AreaFor(new UixTabExtent(388f, 328f), bleed));
    }

    [Theory]
    [InlineData(float.NaN, 10f)]
    [InlineData(float.PositiveInfinity, 10f)]
    [InlineData(10f, float.NaN)]
    [InlineData(-50f, 10f)]
    public void AreaFor_NonFiniteOrNegativeExtent_GivesZeroForThatDimension(float width, float height)
    {
        UixTabExtent area = UixHostedTabLayout.AreaFor(new UixTabExtent(width, height), 3f);
        Assert.True(float.IsFinite(area.Width) && area.Width >= 0f);
        Assert.True(float.IsFinite(area.Height) && area.Height >= 0f);
        if (!float.IsFinite(width) || width < 0f)
        {
            Assert.Equal(0f, area.Width);
        }
        if (!float.IsFinite(height))
        {
            Assert.Equal(0f, area.Height);
        }
    }

    // ---------- Settle ----------

    [Fact]
    public void MaxGrowths_IsTwo()
    {
        Assert.Equal(2, UixHostedTabLayout.MaxGrowths);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    public void Settle_SameSize_ResetsCount_KeepsFitted(int growths)
    {
        var used = new UixTabExtent(400f, 330f);
        UixTabExtent result = UixHostedTabLayout.Settle(used, used, growths, out int next);
        Assert.Equal(used, result);
        Assert.Equal(0, next);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Settle_Shrink_AlwaysAllowed_ResetsCount(int growths)
    {
        var used = new UixTabExtent(500f, 400f);
        var fitted = new UixTabExtent(385f, 325f);
        UixTabExtent result = UixHostedTabLayout.Settle(used, fitted, growths, out int next);
        Assert.Equal(fitted, result);
        Assert.Equal(0, next);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    public void Settle_Growth_BelowLimit_TakesFitted_IncrementsCount(int growths, int expectedNext)
    {
        var used = new UixTabExtent(385f, 325f);
        var fitted = new UixTabExtent(420f, 360f);
        UixTabExtent result = UixHostedTabLayout.Settle(used, fitted, growths, out int next);
        Assert.Equal(fitted, result);
        Assert.Equal(expectedNext, next);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(10)]
    public void Settle_Growth_AtLimit_Refused_KeepsUsedAndCount(int growths)
    {
        var used = new UixTabExtent(385f, 325f);
        var fitted = new UixTabExtent(420f, 360f);
        UixTabExtent result = UixHostedTabLayout.Settle(used, fitted, growths, out int next);
        Assert.Equal(used, result);
        Assert.Equal(growths, next);
    }

    [Fact]
    public void Settle_ThirdGrowthInARow_Refused_UntilAComposeDoesNotGrow()
    {
        // Content that asks for a little more on every compose: two growths pass, the third is refused (and stays refused) ...
        var area = new UixTabExtent(385f, 325f);
        int count = 0;

        area = UixHostedTabLayout.Settle(area, new UixTabExtent(390f, 325f), count, out count);
        Assert.Equal(new UixTabExtent(390f, 325f), area);
        Assert.Equal(1, count);

        area = UixHostedTabLayout.Settle(area, new UixTabExtent(395f, 325f), count, out count);
        Assert.Equal(new UixTabExtent(395f, 325f), area);
        Assert.Equal(2, count);

        area = UixHostedTabLayout.Settle(area, new UixTabExtent(400f, 325f), count, out count);
        Assert.Equal(new UixTabExtent(395f, 325f), area);
        Assert.Equal(2, count);

        area = UixHostedTabLayout.Settle(area, new UixTabExtent(400f, 325f), count, out count);
        Assert.Equal(new UixTabExtent(395f, 325f), area);
        Assert.Equal(2, count);

        // ... until a compose that does not grow resets the count; then the large view gets its size again.
        area = UixHostedTabLayout.Settle(area, new UixTabExtent(385f, 325f), count, out count);
        Assert.Equal(new UixTabExtent(385f, 325f), area);
        Assert.Equal(0, count);

        area = UixHostedTabLayout.Settle(area, new UixTabExtent(500f, 420f), count, out count);
        Assert.Equal(new UixTabExtent(500f, 420f), area);
        Assert.Equal(1, count);
    }

    [Theory]
    [InlineData(420f, 300f)] // wider, shorter
    [InlineData(300f, 420f)] // narrower, taller
    public void Settle_Mixed_OneSideGrowsOtherShrinks_CountsAsGrowth(float width, float height)
    {
        var used = new UixTabExtent(385f, 325f);
        var fitted = new UixTabExtent(width, height);

        UixTabExtent allowed = UixHostedTabLayout.Settle(used, fitted, 0, out int next);
        Assert.Equal(fitted, allowed);
        Assert.Equal(1, next);

        UixTabExtent refused = UixHostedTabLayout.Settle(used, fitted, UixHostedTabLayout.MaxGrowths, out int kept);
        Assert.Equal(used, refused);
        Assert.Equal(UixHostedTabLayout.MaxGrowths, kept);
    }

    [Fact]
    public void Settle_GrowthInOneDimensionOnly_CountsAsGrowth()
    {
        var used = new UixTabExtent(385f, 325f);
        UixHostedTabLayout.Settle(used, new UixTabExtent(385f, 326f), 0, out int tall);
        UixHostedTabLayout.Settle(used, new UixTabExtent(386f, 325f), 0, out int wide);
        Assert.Equal(1, tall);
        Assert.Equal(1, wide);
    }

    // ---------- ToAreaUnits ----------

    [Fact]
    public void ToAreaUnits_Scale1_OffsetsByAreaOrigin()
    {
        UixRect r = UixHostedTabLayout.ToAreaUnits(150, 260, 80, 40, 100, 200, 1f);
        Assert.Equal(new UixRect(50f, 60f, 80f, 40f), r);
    }

    [Fact]
    public void ToAreaUnits_Scale1_5_DividesOffsetsAndSizes()
    {
        UixRect r = UixHostedTabLayout.ToAreaUnits(175, 245, 120, 60, 100, 200, 1.5f);
        Near(50f, r.X);
        Near(30f, r.Y);
        Near(80f, r.Width);
        Near(40f, r.Height);
    }

    [Fact]
    public void ToAreaUnits_ContentLeftOfArea_NegativeOffset()
    {
        UixRect r = UixHostedTabLayout.ToAreaUnits(97, 197, 10, 10, 100, 200, 1f);
        Assert.Equal(new UixRect(-3f, -3f, 10f, 10f), r);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void ToAreaUnits_BrokenScale_SafeScaleFallsBackToOne(float scale)
    {
        UixRect r = UixHostedTabLayout.ToAreaUnits(150, 260, 80, 40, 100, 200, scale);
        Assert.Equal(new UixRect(50f, 60f, 80f, 40f), r);
        Assert.Equal(1f, UixPixel.SafeScale(scale));
    }

    [Fact]
    public void ToAreaUnits_FeedsExtent_RoundTrip()
    {
        // Render-pixel bounds at scale 2 back to unscaled area units, then measured.
        UixRect[] rects =
        {
            UixHostedTabLayout.ToAreaUnits(1000 + 0, 500 + 50, 770, 100, 1000, 500, 2f),   // 0, 25, 385, 50
            UixHostedTabLayout.ToAreaUnits(1000 - 6, 500 + 56, 782, 600, 1000, 500, 2f),   // -3, 28, 391, 300
        };
        NearExtent(388f, 328f, UixHostedTabLayout.Extent(rects));
        NearExtent(385f, 325f, UixHostedTabLayout.AreaFor(UixHostedTabLayout.Extent(rects), UixCharacterDialogLayout.VanillaTabBleed));
    }

    // ---------- ShouldHostCharacterTab / ForeignOwners ----------

    [Fact]
    public void ShouldHost_ForeignOwner_EnabledNotFailed_True()
    {
        Assert.True(UixHostedTabLayout.ShouldHostCharacterTab(true, false, new[] { "gourmand" }));
        Assert.True(UixHostedTabLayout.ShouldHostCharacterTab(true, false, new[] { "betteruix.vanilla", "gourmand" }));
    }

    [Theory]
    [InlineData("betteruix.vanilla")]
    [InlineData("BETTERUIX.VANILLA")]
    [InlineData("betteruix.other")]
    [InlineData("  betteruix.vanilla  ")]
    public void ShouldHost_OnlyOwnOwners_False(string own)
    {
        Assert.False(UixHostedTabLayout.ShouldHostCharacterTab(true, false, new[] { own }));
        Assert.False(UixHostedTabLayout.ShouldHostCharacterTab(true, false, new[] { own, "betteruix.vanilla" }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ShouldHost_BlankOwner_CountsAsForeign(string? blank)
    {
        Assert.True(UixHostedTabLayout.ShouldHostCharacterTab(true, false, new[] { blank }));
        Assert.True(UixHostedTabLayout.ShouldHostCharacterTab(true, false, new[] { "betteruix.vanilla", blank }));
    }

    [Fact]
    public void ShouldHost_NoOwners_False()
    {
        Assert.False(UixHostedTabLayout.ShouldHostCharacterTab(true, false, null));
        Assert.False(UixHostedTabLayout.ShouldHostCharacterTab(true, false, Array.Empty<string?>()));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void ShouldHost_SwitchOffOrFailed_False(bool enabled, bool failed)
    {
        Assert.False(UixHostedTabLayout.ShouldHostCharacterTab(enabled, failed, new[] { "gourmand" }));
        Assert.False(UixHostedTabLayout.ShouldHostCharacterTab(enabled, failed, new string?[] { null }));
    }

    [Fact]
    public void ForeignOwners_Null_Empty()
    {
        Assert.Empty(UixHostedTabLayout.ForeignOwners(null));
        Assert.Empty(UixHostedTabLayout.ForeignOwners(Array.Empty<string?>()));
    }

    [Fact]
    public void ForeignOwners_OnlyOwn_Empty()
    {
        Assert.Empty(UixHostedTabLayout.ForeignOwners(new[] { "betteruix.vanilla", "BetterUIX.Other", " betteruix.x " }));
    }

    [Fact]
    public void ForeignOwners_OwnLeftOut_TrimmedDistinct_FirstSeenOrder()
    {
        IReadOnlyList<string> owners = UixHostedTabLayout.ForeignOwners(
            new[] { "gourmand", "betteruix.vanilla", " xskills ", "gourmand", "xskills", "  gourmand" });
        Assert.Equal(new[] { "gourmand", "xskills" }, owners);
    }

    [Fact]
    public void ForeignOwners_BlankOwners_BecomeOneUnknownOwnerEntry()
    {
        IReadOnlyList<string> owners = UixHostedTabLayout.ForeignOwners(new[] { null, "a", "", "   ", "betteruix.vanilla" });
        Assert.Equal(new[] { "(unknown owner)", "a" }, owners);
        Assert.Equal("(unknown owner)", UixBypassedHooks.UnknownOwner);
    }

    [Fact]
    public void ForeignOwners_DistinctIsOrdinal_CaseVariantsKept()
    {
        // Harmony compares ids ordinally: differently cased ids are different owners.
        Assert.Equal(new[] { "Gourmand", "gourmand" }, UixHostedTabLayout.ForeignOwners(new[] { "Gourmand", "gourmand" }));
    }

    [Fact]
    public void ForeignOwners_AgreesWithShouldHost()
    {
        string?[][] cases =
        {
            new string?[] { "betteruix.vanilla" },
            new string?[] { "gourmand" },
            new string?[] { null },
            new string?[] { "betteruix.vanilla", "  " },
            Array.Empty<string?>(),
        };
        foreach (string?[] owners in cases)
        {
            Assert.Equal(UixHostedTabLayout.ForeignOwners(owners).Count > 0, UixHostedTabLayout.ShouldHostCharacterTab(true, false, owners));
        }
    }

    // ---------- HostedMessage ----------

    private const string ConfigKey = "HostForeignCharacterTab";
    private const string ConfigFile = "ModConfig/betteruix-vanilla.json";

    [Fact]
    public void HostedMessage_OneOwner_SingularVerb_Quoted()
    {
        string text = UixHostedTabLayout.HostedMessage(new[] { "gourmand" }, ConfigKey, ConfigFile);
        Assert.Equal(
            "[BetterUIX] Character window: 'gourmand' patches GuiDialogCharacter.ComposeCharacterTab; the BetterUIX window stays and hosts "
            + "that Character tab (their layout, sized to its content) instead of its own. Set \"HostForeignCharacterTab\": false in "
            + "ModConfig/betteruix-vanilla.json to give the whole window back to vanilla instead.",
            text);
    }

    [Fact]
    public void HostedMessage_SeveralOwners_PluralVerb_CommaSeparatedQuoted()
    {
        string text = UixHostedTabLayout.HostedMessage(new[] { "gourmand", "xskills", "(unknown owner)" }, ConfigKey, ConfigFile);
        Assert.StartsWith(
            "[BetterUIX] Character window: 'gourmand', 'xskills', '(unknown owner)' patch GuiDialogCharacter.ComposeCharacterTab; ", text);
        Assert.DoesNotContain(" patches ", text);
        Assert.Contains("Set \"HostForeignCharacterTab\": false in ModConfig/betteruix-vanilla.json", text);
    }

    [Fact]
    public void HostedMessage_NoOwners_NamesUnknownOwner()
    {
        string text = UixHostedTabLayout.HostedMessage(Array.Empty<string>(), ConfigKey, ConfigFile);
        Assert.StartsWith("[BetterUIX] Character window: (unknown owner) ", text);
        Assert.Contains("GuiDialogCharacter.ComposeCharacterTab", text);
    }

    [Fact]
    public void HostedMessage_UsesGivenKeyAndFile()
    {
        string text = UixHostedTabLayout.HostedMessage(new[] { "a" }, "SomeKey", "some/file.json");
        Assert.EndsWith("Set \"SomeKey\": false in some/file.json to give the whole window back to vanilla instead.", text);
    }

    [Fact]
    public void HostedMessage_NullOwners_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixHostedTabLayout.HostedMessage(null!, ConfigKey, ConfigFile));
    }
}
