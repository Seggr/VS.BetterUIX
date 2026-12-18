using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixEvenBetterHandbook"/>: the constants of EvenBetterHandbook's reflection contract, the presenter-slot rule
/// (<see cref="UixEvenBetterHandbook.PresenterStep"/>: register into an empty slot, never displace another owner), the tab lookup
/// (<see cref="UixEvenBetterHandbook.TabIndex"/>: exact code, else "Everything", else 0) and the tab-list comparison
/// (<see cref="UixEvenBetterHandbook.SameTabs"/>: code, label and gap in order, ordinal), the build-state rules
/// (<see cref="UixEvenBetterHandbook.BuildState"/>, <see cref="UixEvenBetterHandbook.EmptyCountText"/>,
/// <see cref="UixEvenBetterHandbook.ShouldRefilter"/>), the status-only poll rule (<see cref="UixEvenBetterHandbook.StatusOnlyChanged"/>)
/// and the raw hotkey check (<see cref="UixEvenBetterHandbook.MappingHeld"/>,
/// <see cref="UixEvenBetterHandbook.IsDown"/>).
/// </summary>
public class UixEvenBetterHandbookTests
{
    private static readonly string?[] Codes = { null, "blocks", "items", "bookmarks" };

    // ---------- Contract constants ----------

    [Fact]
    public void Constants_MatchTheContract()
    {
        Assert.Equal("evenbetterhandbook", UixEvenBetterHandbook.ModId);
        Assert.Equal("EvenBetterHandbook.Api.HandbookApi", UixEvenBetterHandbook.ApiTypeName);
        Assert.Equal("EvenBetterHandbook", UixEvenBetterHandbook.ApiAssemblyName);
        Assert.Equal(1, UixEvenBetterHandbook.ApiVersion);
        Assert.Equal("betteruix", UixEvenBetterHandbook.PresenterOwnerId);
        Assert.Equal("bookmarks", UixEvenBetterHandbook.BookmarksTabCode);
    }

    [Fact]
    public void Constants_ApiTypeLivesInTheApiAssembly()
        => Assert.StartsWith(UixEvenBetterHandbook.ApiAssemblyName + ".", UixEvenBetterHandbook.ApiTypeName, StringComparison.Ordinal);

    // ---------- PresenterStep ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void PresenterStep_EmptySlot_Register(string? owner)
        => Assert.Equal(UixEbhPresenterStep.Register, UixEvenBetterHandbook.PresenterStep(enabled: true, failed: false, owner));

    [Fact]
    public void PresenterStep_AlreadyOurs_None()
        => Assert.Equal(UixEbhPresenterStep.None,
            UixEvenBetterHandbook.PresenterStep(enabled: true, failed: false, UixEvenBetterHandbook.PresenterOwnerId));

    [Theory]
    [InlineData("othermod")]
    [InlineData("evenbetterhandbook")]
    [InlineData("BetterUIX")] // ordinal: a differently cased id is another owner
    [InlineData("BETTERUIX")]
    [InlineData("betteruix ")] // no trimming
    [InlineData(" betteruix")]
    [InlineData("betteruix2")]
    [InlineData(" ")] // whitespace is not empty: someone holds the slot
    public void PresenterStep_AnotherOwner_Yield(string owner)
        => Assert.Equal(UixEbhPresenterStep.Yield, UixEvenBetterHandbook.PresenterStep(enabled: true, failed: false, owner));

    [Theory]
    [InlineData(false, false, null)]
    [InlineData(false, false, "")]
    [InlineData(false, false, "betteruix")]
    [InlineData(false, false, "othermod")]
    [InlineData(true, true, null)]
    [InlineData(true, true, "")]
    [InlineData(true, true, "betteruix")]
    [InlineData(true, true, "othermod")]
    [InlineData(false, true, null)]
    [InlineData(false, true, "othermod")]
    public void PresenterStep_DisabledOrFailed_AlwaysNone(bool enabled, bool failed, string? owner)
        => Assert.Equal(UixEbhPresenterStep.None, UixEvenBetterHandbook.PresenterStep(enabled, failed, owner));

    [Fact]
    public void PresenterStep_EnumOrder_NoneIsTheDefault()
    {
        Assert.Equal(UixEbhPresenterStep.None, default(UixEbhPresenterStep));
        Assert.Equal(new[] { UixEbhPresenterStep.None, UixEbhPresenterStep.Register, UixEbhPresenterStep.Yield },
            Enum.GetValues<UixEbhPresenterStep>());
    }

    // ---------- TabIndex ----------

    [Theory]
    [InlineData(null, 0)]
    [InlineData("blocks", 1)]
    [InlineData("items", 2)]
    [InlineData("bookmarks", 3)]
    public void TabIndex_ExactCode_ItsIndex(string? code, int expected) => Assert.Equal(expected, UixEvenBetterHandbook.TabIndex(Codes, code));

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    [InlineData("Blocks")] // ordinal
    [InlineData("BOOKMARKS")]
    [InlineData(" blocks")]
    public void TabIndex_UnknownCode_FallsBackToEverything(string code)
    {
        string?[] codes = { "blocks", "items", null, "bookmarks" };
        Assert.Equal(2, UixEvenBetterHandbook.TabIndex(codes, code));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData(null)] // asking for "Everything" when there is none
    [InlineData("")]
    public void TabIndex_UnknownCode_NoEverythingTab_First(string? code)
        => Assert.Equal(0, UixEvenBetterHandbook.TabIndex(new string?[] { "blocks", "items" }, code));

    [Theory]
    [InlineData(null)]
    [InlineData("blocks")]
    [InlineData("anything")]
    public void TabIndex_NoTabs_MinusOne(string? code)
    {
        Assert.Equal(-1, UixEvenBetterHandbook.TabIndex(Array.Empty<string?>(), code));
        Assert.Equal(-1, UixEvenBetterHandbook.TabIndex(new List<string?>(), code));
    }

    [Fact]
    public void TabIndex_DuplicateCodes_FirstWins()
    {
        string?[] codes = { "items", "blocks", "items", null, null };
        Assert.Equal(0, UixEvenBetterHandbook.TabIndex(codes, "items"));
        Assert.Equal(1, UixEvenBetterHandbook.TabIndex(codes, "blocks"));
        Assert.Equal(3, UixEvenBetterHandbook.TabIndex(codes, null));
        Assert.Equal(3, UixEvenBetterHandbook.TabIndex(codes, "missing")); // the first "Everything"
    }

    [Fact]
    public void TabIndex_EverythingAfterTheMatch_StillTheMatch()
    {
        string?[] codes = { "blocks", "items", null };
        Assert.Equal(1, UixEvenBetterHandbook.TabIndex(codes, "items"));
    }

    [Fact]
    public void TabIndex_SingleTab()
    {
        Assert.Equal(0, UixEvenBetterHandbook.TabIndex(new string?[] { "blocks" }, "blocks"));
        Assert.Equal(0, UixEvenBetterHandbook.TabIndex(new string?[] { "blocks" }, "items"));
        Assert.Equal(0, UixEvenBetterHandbook.TabIndex(new string?[] { null }, "items"));
    }

    [Fact]
    public void TabIndex_BookmarksTabCode_Found()
        => Assert.Equal(3, UixEvenBetterHandbook.TabIndex(Codes, UixEvenBetterHandbook.BookmarksTabCode));

    [Fact]
    public void TabIndex_NullList_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.TabIndex(null!, "blocks"));

    // ---------- SameTabs ----------

    private static List<(string? Code, string Label, float GapBefore)> Tabs() => new()
    {
        (null, "Everything", 0f),
        ("blocks", "Blocks", 0f),
        ("items", "Items", 0f),
        ("bookmarks", "Bookmarks", 8f),
    };

    [Fact]
    public void SameTabs_SameReference_True()
    {
        var a = Tabs();
        Assert.True(UixEvenBetterHandbook.SameTabs(a, a));
    }

    [Fact]
    public void SameTabs_EqualContent_True()
    {
        Assert.True(UixEvenBetterHandbook.SameTabs(Tabs(), Tabs()));
        Assert.True(UixEvenBetterHandbook.SameTabs(Tabs(), Tabs().ToArray())); // list kind does not matter
    }

    [Fact]
    public void SameTabs_BothNull_True() => Assert.True(UixEvenBetterHandbook.SameTabs(null, null));

    [Fact]
    public void SameTabs_BothEmpty_True()
        => Assert.True(UixEvenBetterHandbook.SameTabs(new List<(string?, string, float)>(), Array.Empty<(string?, string, float)>()));

    [Fact]
    public void SameTabs_OneNull_False()
    {
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), null));
        Assert.False(UixEvenBetterHandbook.SameTabs(null, Tabs()));
        Assert.False(UixEvenBetterHandbook.SameTabs(null, new List<(string?, string, float)>())); // null is not empty
    }

    [Fact]
    public void SameTabs_DifferentCount_False()
    {
        var shorter = Tabs();
        shorter.RemoveAt(shorter.Count - 1); // the bookmarks tab went away
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), shorter));
        Assert.False(UixEvenBetterHandbook.SameTabs(shorter, Tabs()));
    }

    [Fact]
    public void SameTabs_DifferentOrder_False()
    {
        var swapped = Tabs();
        (swapped[1], swapped[2]) = (swapped[2], swapped[1]);
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), swapped));
    }

    [Theory]
    [InlineData(null)] // "Everything" vs a coded tab
    [InlineData("")]
    [InlineData("Blocks")] // ordinal
    [InlineData("block")]
    public void SameTabs_DifferentCode_False(string? code)
    {
        var changed = Tabs();
        changed[1] = (code, changed[1].Label, changed[1].GapBefore);
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), changed));
    }

    [Fact]
    public void SameTabs_NullCodeVsEmptyCode_False()
    {
        var empty = Tabs();
        empty[0] = ("", empty[0].Label, empty[0].GapBefore);
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), empty));
    }

    [Theory]
    [InlineData("blocks")] // ordinal: a language change that only changes case still recomposes
    [InlineData("Bloecke")]
    [InlineData("Blocks ")]
    [InlineData("")]
    public void SameTabs_DifferentLabel_False(string label)
    {
        var changed = Tabs();
        changed[1] = (changed[1].Code, label, changed[1].GapBefore);
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), changed));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(8.001f)]
    [InlineData(16f)]
    [InlineData(-8f)]
    [InlineData(float.NaN)]
    public void SameTabs_DifferentGap_False(float gap)
    {
        var changed = Tabs();
        changed[3] = (changed[3].Code, changed[3].Label, gap);
        Assert.False(UixEvenBetterHandbook.SameTabs(Tabs(), changed));
    }

    [Fact]
    public void SameTabs_NaNGapOnBothSides_True()
    {
        // float.Equals treats NaN as equal to NaN: an unchanged NaN gap does not recompose the nav every refresh.
        var a = Tabs();
        var b = Tabs();
        a[2] = (a[2].Code, a[2].Label, float.NaN);
        b[2] = (b[2].Code, b[2].Label, float.NaN);
        Assert.True(UixEvenBetterHandbook.SameTabs(a, b));
    }

    [Fact]
    public void SameTabs_NegativeZeroGap_SameAsZero()
    {
        var a = Tabs();
        a[1] = (a[1].Code, a[1].Label, -0f);
        Assert.True(UixEvenBetterHandbook.SameTabs(Tabs(), a));
    }

    [Fact]
    public void SameTabs_Symmetric()
    {
        var a = Tabs();
        var b = Tabs();
        b[2] = (b[2].Code, "Things", b[2].GapBefore);
        Assert.Equal(UixEvenBetterHandbook.SameTabs(a, b), UixEvenBetterHandbook.SameTabs(b, a));
        Assert.Equal(UixEvenBetterHandbook.SameTabs(a, Tabs()), UixEvenBetterHandbook.SameTabs(Tabs(), a));
    }

    // ---------- BuildState ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("loading")]
    [InlineData("names")]
    [InlineData("recipes")]
    [InlineData("pages")]
    [InlineData("modpages")]
    [InlineData("components")]
    [InlineData("cached")]
    [InlineData("ready")]
    [InlineData("incomplete")]
    [InlineData("failed")]
    [InlineData("inactive")]
    [InlineData("unknown")]
    public void BuildState_NotReady_LoadingForAnyPhase(string? phase)
        => Assert.Equal(UixEbhBuildState.Loading, UixEvenBetterHandbook.BuildState(isReady: false, phase));

    [Fact]
    public void BuildState_ReadyLoadingPhase_Loading()
        => Assert.Equal(UixEbhBuildState.Loading, UixEvenBetterHandbook.BuildState(isReady: true, "loading"));

    [Theory]
    [InlineData("names")]
    [InlineData("recipes")]
    [InlineData("pages")]
    [InlineData("modpages")]
    [InlineData("components")] // contract v2: the recipe components pass after the pages
    [InlineData("cached")]
    public void BuildState_RunningPhases_Building(string phase)
        => Assert.Equal(UixEbhBuildState.Building, UixEvenBetterHandbook.BuildState(isReady: true, phase));

    [Theory]
    [InlineData("ready")]
    [InlineData("incomplete")]
    [InlineData("failed")]
    [InlineData("inactive")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    [InlineData("somefuturephase")]
    public void BuildState_SettledOrUnknownPhases_Settled(string? phase)
        => Assert.Equal(UixEbhBuildState.Settled, UixEvenBetterHandbook.BuildState(isReady: true, phase));

    [Theory]
    [InlineData("Names")] // ordinal: a differently cased phase is unknown, so settled
    [InlineData("NAMES")]
    [InlineData("Pages")]
    [InlineData("Cached")]
    [InlineData("Components")]
    [InlineData("Loading")]
    [InlineData("LOADING")]
    [InlineData(" names")] // no trimming
    [InlineData("names ")]
    [InlineData(" loading")]
    public void BuildState_PhaseIsOrdinalCaseSensitive_Settled(string phase)
        => Assert.Equal(UixEbhBuildState.Settled, UixEvenBetterHandbook.BuildState(isReady: true, phase));

    [Fact]
    public void BuildState_EnumOrder_LoadingIsTheDefault()
    {
        Assert.Equal(UixEbhBuildState.Loading, default(UixEbhBuildState));
        Assert.Equal(new[] { UixEbhBuildState.Loading, UixEbhBuildState.Building, UixEbhBuildState.Settled },
            Enum.GetValues<UixEbhBuildState>());
    }

    // ---------- EmptyCountText ----------

    private const string LoadingText = "Loading handbook...";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Building pages (12/40)")]
    public void EmptyCountText_Settled_Null(string? statusLine)
        => Assert.Null(UixEvenBetterHandbook.EmptyCountText(UixEbhBuildState.Settled, statusLine, LoadingText));

    [Theory]
    [InlineData(UixEbhBuildState.Loading)]
    [InlineData(UixEbhBuildState.Building)]
    public void EmptyCountText_Running_WithStatusLine_TheLine(UixEbhBuildState state)
    {
        Assert.Equal("Building pages (12/40)", UixEvenBetterHandbook.EmptyCountText(state, "Building pages (12/40)", LoadingText));
        Assert.Equal(" ", UixEvenBetterHandbook.EmptyCountText(state, " ", LoadingText)); // whitespace is not empty: shown as is
    }

    [Theory]
    [InlineData(UixEbhBuildState.Loading, null)]
    [InlineData(UixEbhBuildState.Loading, "")]
    [InlineData(UixEbhBuildState.Building, null)]
    [InlineData(UixEbhBuildState.Building, "")]
    public void EmptyCountText_Running_NoStatusLine_LoadingText(UixEbhBuildState state, string? statusLine)
        => Assert.Equal(LoadingText, UixEvenBetterHandbook.EmptyCountText(state, statusLine, LoadingText));

    // ---------- ShouldRefilter ----------

    [Fact]
    public void ShouldRefilter_Interval_Is2000()
        => Assert.Equal(2000L, UixEvenBetterHandbook.BuildingRefilterIntervalMs);

    [Theory]
    [InlineData(UixEbhBuildState.Loading, false, 0L)]
    [InlineData(UixEbhBuildState.Loading, true, 0L)]
    [InlineData(UixEbhBuildState.Loading, false, 5000L)]
    [InlineData(UixEbhBuildState.Loading, false, -1L)]
    [InlineData(UixEbhBuildState.Building, false, 0L)]
    [InlineData(UixEbhBuildState.Building, true, 0L)]
    [InlineData(UixEbhBuildState.Building, false, 2000L)]
    [InlineData(UixEbhBuildState.Building, true, long.MaxValue)]
    [InlineData(UixEbhBuildState.Building, false, long.MinValue)]
    [InlineData(UixEbhBuildState.Settled, false, 0L)]
    [InlineData(UixEbhBuildState.Settled, true, 0L)]
    [InlineData(UixEbhBuildState.Settled, false, 99999L)]
    public void ShouldRefilter_NotDirty_NeverRefilters(UixEbhBuildState state, bool phaseChanged, long ms)
        => Assert.False(UixEvenBetterHandbook.ShouldRefilter(dirty: false, state, phaseChanged, ms));

    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(1999L)]
    [InlineData(-5L)]
    public void ShouldRefilter_SettledDirty_Immediately(long ms)
        => Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, UixEbhBuildState.Settled, phaseChanged: false, ms));

    [Theory]
    [InlineData(UixEbhBuildState.Loading)]
    [InlineData(UixEbhBuildState.Building)]
    [InlineData(UixEbhBuildState.Settled)]
    public void ShouldRefilter_PhaseChanged_Immediately(UixEbhBuildState state)
    {
        Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: true, 0));
        Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: true, 1999));
    }

    [Theory]
    [InlineData(UixEbhBuildState.Loading)]
    [InlineData(UixEbhBuildState.Building)]
    public void ShouldRefilter_Running_ThrottledToTheInterval(UixEbhBuildState state)
    {
        Assert.False(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, 0));
        Assert.False(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, 1));
        Assert.False(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, 1999));
        Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, 2000));
        Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, 2001));
        Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, long.MaxValue));
    }

    [Theory]
    [InlineData(UixEbhBuildState.Loading, -1L)]
    [InlineData(UixEbhBuildState.Loading, long.MinValue)]
    [InlineData(UixEbhBuildState.Building, -1L)]
    [InlineData(UixEbhBuildState.Building, -2000L)]
    [InlineData(UixEbhBuildState.Building, long.MinValue)]
    public void ShouldRefilter_Running_NegativeElapsed_Refilters(UixEbhBuildState state, long ms)
        => Assert.True(UixEvenBetterHandbook.ShouldRefilter(dirty: true, state, phaseChanged: false, ms));

    // ---------- StatusOnlyChanged ----------

    [Theory]
    [InlineData(null, -1L)]
    [InlineData(null, 0L)]
    [InlineData(0L, -1L)]
    [InlineData(5L, 5L)]
    [InlineData(6L, 5L)]
    [InlineData(4L, 5L)]
    [InlineData(long.MaxValue, long.MinValue)]
    public void StatusOnlyChanged_RevisionMoved_NeverStatusOnly(long? statusRevision, long seen)
        => Assert.False(UixEvenBetterHandbook.StatusOnlyChanged(revisionMoved: true, statusRevision, seen));

    [Theory]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(5L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void StatusOnlyChanged_NoStatusRevision_False(long seen)
        => Assert.False(UixEvenBetterHandbook.StatusOnlyChanged(revisionMoved: false, statusRevision: null, seen));

    [Theory]
    [InlineData(-1L)]
    [InlineData(0L)]
    [InlineData(5L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void StatusOnlyChanged_Unchanged_False(long revision)
        => Assert.False(UixEvenBetterHandbook.StatusOnlyChanged(revisionMoved: false, revision, revision));

    [Theory]
    [InlineData(6L, 5L)] // higher
    [InlineData(4L, 5L)] // lower (e.g. EvenBetterHandbook restarted its counter)
    [InlineData(0L, -1L)] // first read: nothing seen yet
    [InlineData(5L, -1L)]
    [InlineData(-1L, 0L)]
    [InlineData(long.MaxValue, long.MinValue)]
    [InlineData(long.MinValue, long.MaxValue)]
    public void StatusOnlyChanged_Differs_True(long statusRevision, long seen)
        => Assert.True(UixEvenBetterHandbook.StatusOnlyChanged(revisionMoved: false, statusRevision, seen));

    // ---------- MappingHeld / IsDown ----------

    private const int KeyCount = 512;
    private static readonly int K = (int)GlKeys.H;
    private static readonly int Second = (int)GlKeys.J;

    private static bool[] Held(params GlKeys[] down)
    {
        var keys = new bool[KeyCount];
        foreach (GlKeys k in down)
        {
            keys[(int)k] = true;
        }
        return keys;
    }

    private static bool[] AllHeld()
    {
        var keys = new bool[KeyCount];
        Array.Fill(keys, true);
        return keys;
    }

    [Fact]
    public void IsDown_KeyDownAndUp()
    {
        bool[] keys = Held(GlKeys.H);
        Assert.True(UixEvenBetterHandbook.IsDown(keys, K));
        Assert.False(UixEvenBetterHandbook.IsDown(keys, Second));
        Assert.True(UixEvenBetterHandbook.IsDown(new List<bool>(keys), K)); // list kind does not matter
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(KeyCount)]
    [InlineData(KeyCount + 1)]
    [InlineData(int.MaxValue)]
    public void IsDown_OutOfRange_NotHeld(int code) => Assert.False(UixEvenBetterHandbook.IsDown(AllHeld(), code));

    [Fact]
    public void IsDown_Bounds()
    {
        Assert.True(UixEvenBetterHandbook.IsDown(new[] { true }, 0));
        Assert.False(UixEvenBetterHandbook.IsDown(new[] { false }, 0));
        Assert.False(UixEvenBetterHandbook.IsDown(new[] { true }, 1));
        Assert.True(UixEvenBetterHandbook.IsDown(AllHeld(), KeyCount - 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(5)]
    public void IsDown_EmptyArray_NotHeld(int code) => Assert.False(UixEvenBetterHandbook.IsDown(Array.Empty<bool>(), code));

    [Fact]
    public void IsDown_NullKeys_Throws() => Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.IsDown(null!, K));

    [Fact]
    public void MappingHeld_KeyDown_NoModifiers_True()
        => Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H), K, null, ctrl: false, alt: false, shift: false));

    [Fact]
    public void MappingHeld_KeyUp_False()
    {
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(), K, null, false, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.J, GlKeys.ControlLeft), K, null, ctrl: true, false, false));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void MappingHeld_NoSecondKey_Ignored(int? second)
        => Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H), K, second, false, false, false));

    [Fact]
    public void MappingHeld_SecondKeyPositive_Required()
    {
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H), K, Second, false, false, false));
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.J), K, Second, false, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.J), K, Second, false, false, false)); // second alone is not enough
    }

    [Theory]
    [InlineData(KeyCount)]
    [InlineData(int.MaxValue)]
    public void MappingHeld_SecondKeyOutOfRange_NotHeld(int second)
        => Assert.False(UixEvenBetterHandbook.MappingHeld(AllHeld(), K, second, false, false, false));

    [Theory]
    [InlineData(GlKeys.ControlLeft)]
    [InlineData(GlKeys.ControlRight)]
    public void MappingHeld_Ctrl_EitherSide(GlKeys modifier)
    {
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, modifier), K, null, ctrl: true, alt: false, shift: false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H), K, null, ctrl: true, alt: false, shift: false));
    }

    [Theory]
    [InlineData(GlKeys.AltLeft)]
    [InlineData(GlKeys.AltRight)]
    public void MappingHeld_Alt_EitherSide(GlKeys modifier)
    {
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, modifier), K, null, ctrl: false, alt: true, shift: false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H), K, null, ctrl: false, alt: true, shift: false));
    }

    [Theory]
    [InlineData(GlKeys.ShiftLeft)]
    [InlineData(GlKeys.ShiftRight)]
    public void MappingHeld_Shift_EitherSide(GlKeys modifier)
    {
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, modifier), K, null, ctrl: false, alt: false, shift: true));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H), K, null, ctrl: false, alt: false, shift: true));
    }

    [Fact]
    public void MappingHeld_WrongModifier_DoesNotSatisfy()
    {
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ShiftLeft, GlKeys.AltRight), K, null, ctrl: true, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlLeft, GlKeys.ShiftRight), K, null, false, alt: true, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlRight, GlKeys.AltLeft), K, null, false, false, shift: true));
    }

    [Fact]
    public void MappingHeld_AllModifiers_EachRequired()
    {
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlLeft, GlKeys.AltRight, GlKeys.ShiftLeft), K, null, true, true, true));
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlRight, GlKeys.AltLeft, GlKeys.ShiftRight), K, null, true, true, true));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.AltRight, GlKeys.ShiftLeft), K, null, true, true, true));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlLeft, GlKeys.ShiftLeft), K, null, true, true, true));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlLeft, GlKeys.AltRight), K, null, true, true, true));
    }

    [Fact]
    public void MappingHeld_ExtraModifiersHeld_Irrelevant()
    {
        bool[] keys = Held(GlKeys.H, GlKeys.ControlLeft, GlKeys.ControlRight, GlKeys.AltLeft, GlKeys.ShiftRight);
        Assert.True(UixEvenBetterHandbook.MappingHeld(keys, K, null, false, false, false));
        Assert.True(UixEvenBetterHandbook.MappingHeld(keys, K, null, ctrl: true, false, false));
        Assert.True(UixEvenBetterHandbook.MappingHeld(keys, K, null, false, false, shift: true));
        Assert.True(UixEvenBetterHandbook.MappingHeld(AllHeld(), K, Second, false, false, false));
    }

    [Fact]
    public void MappingHeld_ModifiersAndSecondKey_Combined()
    {
        Assert.True(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.J, GlKeys.ControlRight), K, Second, ctrl: true, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.ControlRight), K, Second, ctrl: true, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(Held(GlKeys.H, GlKeys.J), K, Second, ctrl: true, false, false));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(KeyCount)]
    [InlineData(int.MaxValue)]
    public void MappingHeld_KeyCodeOutOfRange_NotHeld(int keyCode)
        => Assert.False(UixEvenBetterHandbook.MappingHeld(AllHeld(), keyCode, null, false, false, false));

    [Fact]
    public void MappingHeld_RequiredModifierOutsideTheArray_NotHeld()
    {
        // An array that ends just after the key: modifier codes above it count as not held.
        int lowestModifier = new[] { GlKeys.ControlLeft, GlKeys.ControlRight, GlKeys.AltLeft, GlKeys.AltRight, GlKeys.ShiftLeft, GlKeys.ShiftRight }
            .Min(k => (int)k);
        var keys = new bool[lowestModifier];
        Array.Fill(keys, true);
        int key = lowestModifier - 1;
        Assert.True(key >= 0, "test assumes a key code below the modifiers");
        Assert.True(UixEvenBetterHandbook.MappingHeld(keys, key, null, false, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(keys, key, null, ctrl: true, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(keys, key, null, false, alt: true, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(keys, key, null, false, false, shift: true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(5)]
    public void MappingHeld_EmptyArray_False(int keyCode)
    {
        Assert.False(UixEvenBetterHandbook.MappingHeld(Array.Empty<bool>(), keyCode, null, false, false, false));
        Assert.False(UixEvenBetterHandbook.MappingHeld(new List<bool>(), keyCode, null, false, false, false));
    }

    [Fact]
    public void MappingHeld_NullKeys_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.MappingHeld(null!, K, null, false, false, false));
        Assert.Throws<ArgumentNullException>(() => UixEvenBetterHandbook.MappingHeld(null!, K, Second, true, true, true));
    }
}
