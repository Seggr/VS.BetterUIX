using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixSelect.SetOptions"/> replaces the options in place: the new selection is clamped (out of range = the placeholder, -1),
/// <see cref="UixSelect.OnChanged"/> is never raised, the list is copied and a same-count swap keeps a valid index. Construction only, no
/// compose or rendering (the open-list close path needs a composed panel and is not covered here).
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixSelectSetOptionsTests
{
    private readonly ICoreClientAPI capi = FakeClientApi.Create();

    private UixSelect Make(int selected, List<int> changes, params string[] labels)
        => new(capi, ElementBounds.Fixed(0, 0, 200, 32), UixSelectOption.From(labels), selected, i => changes.Add(i));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    [InlineData(-1, -1)]
    [InlineData(3, -1)]
    [InlineData(99, -1)]
    [InlineData(-5, -1)]
    [InlineData(int.MinValue, -1)]
    [InlineData(int.MaxValue, -1)]
    public void SetOptions_IndexClamped_OutOfRangeIsThePlaceholder(int index, int expected)
    {
        var changes = new List<int>();
        UixSelect select = Make(1, changes, "Iron", "Copper");
        select.SetOptions(UixSelectOption.From("A", "B", "C"), index);
        Assert.Equal(expected, select.SelectedIndex);
        Assert.Equal(expected >= 0 ? new[] { "A", "B", "C" }[expected] : null, select.SelectedOption?.Label);
        Assert.Empty(changes);
    }

    [Fact]
    public void SetOptions_SameCountSwap_KeepsTheIndex_NewLabels()
    {
        var changes = new List<int>();
        UixSelect select = Make(1, changes, "Iron", "Copper", "Tin");
        select.SetOptions(UixSelectOption.From("All", "mod:alpha", "mod:beta"), 1);
        Assert.Equal(3, select.Options.Count);
        Assert.Equal(1, select.SelectedIndex);
        Assert.Equal("mod:alpha", select.SelectedOption?.Label);
        Assert.Equal(new[] { "All", "mod:alpha", "mod:beta" }, LabelsOf(select));
        Assert.Empty(changes);
    }

    [Fact]
    public void SetOptions_SameIndexDifferentOption_NoChangeEvent()
    {
        var changes = new List<int>();
        UixSelect select = Make(0, changes, "Iron", "Copper");
        select.SetOptions(UixSelectOption.From("Gold", "Silver"), 0);
        Assert.Equal("Gold", select.SelectedOption?.Label);
        Assert.Empty(changes);
    }

    [Fact]
    public void SetOptions_Shrink_IndexBeyondNewCount_Placeholder()
    {
        var changes = new List<int>();
        UixSelect select = Make(2, changes, "A", "B", "C");
        select.SetOptions(UixSelectOption.From("A"), 2);
        Assert.Equal(-1, select.SelectedIndex);
        Assert.Null(select.SelectedOption);
        Assert.Single(select.Options);
        Assert.Empty(changes);
    }

    [Fact]
    public void SetOptions_Grow_SelectsANewOption()
    {
        var changes = new List<int>();
        UixSelect select = Make(-1, changes, "A");
        select.SetOptions(UixSelectOption.From("A", "B", "C", "D"), 3);
        Assert.Equal(3, select.SelectedIndex);
        Assert.Equal("D", select.SelectedOption?.Label);
        Assert.Empty(changes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SetOptions_Empty_Placeholder(int index)
    {
        var changes = new List<int>();
        UixSelect select = Make(0, changes, "A", "B");
        select.SetOptions(Array.Empty<UixSelectOption>(), index);
        Assert.Empty(select.Options);
        Assert.Equal(-1, select.SelectedIndex);
        Assert.Null(select.SelectedOption);
        Assert.Empty(changes);
    }

    [Fact]
    public void SetOptions_CopiesTheList()
    {
        var changes = new List<int>();
        UixSelect select = Make(0, changes, "A");
        var next = new List<UixSelectOption>(UixSelectOption.From("X", "Y"));
        select.SetOptions(next, 1);
        next.Add(new UixSelectOption("Z"));
        next[0] = new UixSelectOption("Changed");
        Assert.Equal(new[] { "X", "Y" }, LabelsOf(select));
        Assert.NotSame(next, select.Options);
    }

    [Fact]
    public void SetOptions_ThenSelect_NotifiesWithTheNewIndex()
    {
        var changes = new List<int>();
        UixSelect select = Make(0, changes, "A", "B");
        select.SetOptions(UixSelectOption.From("X", "Y", "Z"), 0);
        select.Select(2, notify: true);
        Assert.Equal(new[] { 2 }, changes);
        Assert.Equal("Z", select.SelectedOption?.Label);
    }

    [Fact]
    public void SetOptions_NotComposed_PopupStaysClosed()
    {
        UixSelect select = Make(0, new List<int>(), "A", "B");
        select.SetOptions(UixSelectOption.From("X"), 0);
        Assert.False(select.IsPopupOpen);
    }

    [Fact]
    public void SetOptions_Null_Throws()
    {
        var changes = new List<int>();
        UixSelect select = Make(1, changes, "A", "B");
        Assert.Throws<ArgumentNullException>(() => select.SetOptions(null!, 0));
        Assert.Equal(1, select.SelectedIndex);
        Assert.Equal(new[] { "A", "B" }, LabelsOf(select));
        Assert.Empty(changes);
    }

    private static string[] LabelsOf(UixSelect select)
    {
        var labels = new string[select.Options.Count];
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i] = select.Options[i].Label;
        }
        return labels;
    }
}
