using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixEvenBetterHandbook"/>: the constants of EvenBetterHandbook's reflection contract, the presenter-slot rule
/// (<see cref="UixEvenBetterHandbook.PresenterStep"/>: register into an empty slot, never displace another owner), the tab lookup
/// (<see cref="UixEvenBetterHandbook.TabIndex"/>: exact code, else "Everything", else 0) and the tab-list comparison
/// (<see cref="UixEvenBetterHandbook.SameTabs"/>: code, label and gap in order, ordinal).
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
}
