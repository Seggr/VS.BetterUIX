using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixListNavigationTests
{
    [Theory]
    [InlineData(0, 1, new[] { true, true, true }, 1)]
    [InlineData(2, 1, new[] { true, true, true }, 0)]          // wraps forwards
    [InlineData(0, -1, new[] { true, true, true }, 2)]         // wraps backwards
    [InlineData(0, 1, new[] { true, false, true }, 2)]         // skips disabled
    [InlineData(2, -1, new[] { true, false, true }, 0)]
    [InlineData(1, 1, new[] { true, false, true }, 2)]         // current itself not selectable
    [InlineData(-1, 1, new[] { false, true, true }, 1)]        // nothing active: Down -> first
    [InlineData(-1, -1, new[] { true, true, false }, 1)]       // nothing active: Up -> last
    [InlineData(1, 1, new[] { false, true, false }, 1)]        // only one selectable: stays
    [InlineData(7, 1, new[] { true, true }, 0)]                // out of range start
    public void Move(int current, int direction, bool[] selectable, int expected)
    {
        Assert.Equal(expected, UixListNavigation.Move(current, direction, selectable));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, -1)]
    public void Move_NothingSelectable_ReturnsMinusOne(int current, int direction)
    {
        Assert.Equal(-1, UixListNavigation.Move(current, direction, new[] { false, false }));
        Assert.Equal(-1, UixListNavigation.Move(current, direction, Array.Empty<bool>()));
    }

    [Theory]
    [InlineData(new[] { false, true, true }, 1, 2)]
    [InlineData(new[] { true, false, false }, 0, 0)]
    [InlineData(new[] { false, false }, -1, -1)]
    [InlineData(new bool[0], -1, -1)]
    public void FirstAndLast(bool[] selectable, int first, int last)
    {
        Assert.Equal(first, UixListNavigation.First(selectable));
        Assert.Equal(last, UixListNavigation.Last(selectable));
    }

    [Theory]
    [InlineData(2, new[] { true, true, true }, 2)]     // preferred selectable
    [InlineData(1, new[] { false, false, true }, 2)]   // preferred disabled -> first selectable
    [InlineData(-1, new[] { false, true, true }, 1)]   // none preferred
    [InlineData(9, new[] { true, true }, 0)]           // out of range
    [InlineData(0, new[] { false, false }, -1)]        // nothing selectable
    public void Initial(int preferred, bool[] selectable, int expected)
    {
        Assert.Equal(expected, UixListNavigation.Initial(preferred, selectable));
    }

    [Fact]
    public void NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixListNavigation.Move(0, 1, null!));
        Assert.Throws<ArgumentNullException>(() => UixListNavigation.First(null!));
        Assert.Throws<ArgumentNullException>(() => UixListNavigation.Last(null!));
        Assert.Throws<ArgumentNullException>(() => UixListNavigation.Initial(0, null!));
    }
}

public class UixTypeAheadTests
{
    [Fact]
    public void Push_ExtendsWithinTimeout_LowerCased()
    {
        var t = new UixTypeAhead();
        Assert.Equal("a", t.Push('A', 0));
        Assert.Equal("ab", t.Push('b', 100));
        Assert.Equal("abc", t.Push('C', 800)); // exactly 700ms later still extends
        Assert.Equal("abc", t.Buffer);
    }

    [Fact]
    public void Push_AfterTimeout_StartsNewPrefix()
    {
        var t = new UixTypeAhead();
        t.Push('a', 0);
        Assert.Equal("b", t.Push('b', 701));
    }

    [Fact]
    public void Push_TimeoutIs700Ms()
    {
        Assert.Equal(700d, UixTypeAhead.TimeoutMs);
    }

    [Theory]
    [InlineData(' ')]
    [InlineData('\t')]
    [InlineData('\n')]
    [InlineData('\b')]
    [InlineData('\u001b')]
    public void Push_WhitespaceAndControl_IgnoredAndDoNotRefreshTimer(char ignored)
    {
        var t = new UixTypeAhead();
        t.Push('a', 0);
        Assert.Equal("a", t.Push(ignored, 600));
        Assert.Equal("a", t.Buffer);
        // The ignored key at 600ms did not refresh the timer: 1000ms after 'a' starts a new prefix.
        Assert.Equal("b", t.Push('b', 1000));
    }

    [Fact]
    public void Push_NonAsciiLowerCased()
    {
        var t = new UixTypeAhead();
        Assert.Equal("ä", t.Push('Ä', 0));
    }

    [Fact]
    public void Reset_ClearsBufferAndTimer()
    {
        var t = new UixTypeAhead();
        t.Push('a', 0);
        t.Reset();
        Assert.Equal("", t.Buffer);
        Assert.Equal("b", t.Push('b', 10));
    }

    private static readonly string[] Labels = { "Apple", "Banana", "  avocado", "apricot", null!, "Cherry" };
    private static readonly bool[] Selectable = { false, true, true, true, true, true };

    [Theory]
    [InlineData("a", 2)]       // Apple disabled; label trimmed
    [InlineData("AP", 3)]      // case-insensitive
    [InlineData("b", 1)]
    [InlineData("cher", 5)]
    [InlineData("cherryx", -1)]
    [InlineData("z", -1)]
    [InlineData("", -1)]
    [InlineData(null, -1)]
    public void Find(string? prefix, int expected)
    {
        Assert.Equal(expected, UixTypeAhead.Find(prefix!, Labels, Selectable));
    }

    [Fact]
    public void Find_UsesShorterOfLabelsAndSelectable()
    {
        Assert.Equal(-1, UixTypeAhead.Find("c", Labels, new[] { true, true }));
    }

    [Fact]
    public void Find_NullListsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixTypeAhead.Find("a", null!, Selectable));
        Assert.Throws<ArgumentNullException>(() => UixTypeAhead.Find("a", Labels, null!));
    }
}

public class UixPopupLayoutTests
{
    private static readonly UixRect Screen = new(0, 0, 800, 600);
    private static readonly UixRect Anchor = new(100, 100, 120, 30);

    [Fact]
    public void Place_BottomStart_BelowWithLeftEdgesAligned()
    {
        Assert.Equal(new UixPopupPosition(100, 136, false), UixPopupLayout.Place(Anchor, 200, 150, Screen, UixPopupPlacement.BottomStart));
    }

    [Fact]
    public void Place_BottomEnd_RightEdgesAligned()
    {
        Assert.Equal(new UixPopupPosition(20, 136, false), UixPopupLayout.Place(Anchor, 200, 150, Screen, UixPopupPlacement.BottomEnd));
    }

    [Fact]
    public void Place_Bottom_Centred()
    {
        Assert.Equal(new UixPopupPosition(60, 136, false), UixPopupLayout.Place(Anchor, 200, 150, Screen, UixPopupPlacement.Bottom));
    }

    [Fact]
    public void Place_FlipsAboveWhenItDoesNotFitBelowButFitsAbove()
    {
        var anchor = new UixRect(100, 500, 120, 30);
        Assert.Equal(new UixPopupPosition(100, 344, true), UixPopupLayout.Place(anchor, 200, 150, Screen, UixPopupPlacement.BottomStart));
    }

    [Fact]
    public void Place_StaysBelowWhenItFitsExactly()
    {
        // 130 + 6 + 460 = 596 = 600 - margin.
        Assert.Equal(new UixPopupPosition(100, 136, false), UixPopupLayout.Place(Anchor, 200, 460, Screen, UixPopupPlacement.BottomStart));
    }

    [Fact]
    public void Place_FitsNeither_StaysBelowAndIsClamped()
    {
        var container = new UixRect(0, 0, 800, 200);
        var anchor = new UixRect(100, 80, 120, 30);
        // Below at 116 would overflow: clamped to 200 - 150 - 4 = 46; not flipped because it does not fit above either.
        Assert.Equal(new UixPopupPosition(100, 46, false), UixPopupLayout.Place(anchor, 200, 150, container, UixPopupPlacement.BottomStart));
    }

    [Fact]
    public void Place_ClampsHorizontallyWithMargin()
    {
        var right = new UixRect(700, 100, 120, 30);
        Assert.Equal(596f, UixPopupLayout.Place(right, 200, 150, Screen, UixPopupPlacement.BottomStart).X);
        var left = new UixRect(0, 100, 50, 30);
        Assert.Equal(4f, UixPopupLayout.Place(left, 200, 150, Screen, UixPopupPlacement.BottomEnd).X);
    }

    [Fact]
    public void Place_RespectsContainerOrigin()
    {
        var container = new UixRect(50, 50, 400, 400);
        var anchor = new UixRect(40, 60, 10, 10);
        Assert.Equal(new UixPopupPosition(54, 76, false), UixPopupLayout.Place(anchor, 100, 50, container, UixPopupPlacement.BottomStart));
    }

    [Fact]
    public void Place_CustomOffsetAndMargin()
    {
        Assert.Equal(new UixPopupPosition(100, 130, false), UixPopupLayout.Place(Anchor, 200, 150, Screen, UixPopupPlacement.BottomStart, offset: 0, margin: 0));
    }

    [Theory]
    [InlineData(300, 200, 300, 200, false)]  // room: right and down
    [InlineData(700, 200, 500, 200, false)]  // right edge: flips left
    [InlineData(300, 500, 300, 350, true)]   // bottom edge: flips up
    [InlineData(700, 500, 500, 350, true)]   // corner: both
    public void Place_Point(float px, float py, float x, float y, bool above)
    {
        var point = new UixRect(px, py, 0, 0);
        Assert.Equal(new UixPopupPosition(x, y, above), UixPopupLayout.Place(point, 200, 150, Screen, UixPopupPlacement.Point));
    }

    [Fact]
    public void Place_PointFlipStillClamped()
    {
        var point = new UixRect(100, 500, 0, 0);
        UixPopupPosition p = UixPopupLayout.Place(point, 200, 550, Screen, UixPopupPlacement.Point);
        Assert.Equal(4f, p.Y);
        Assert.True(p.Above);
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(6f, UixPopupLayout.Offset);
        Assert.Equal(4f, UixPopupLayout.Margin);
    }

    private static readonly UixRect Popup = new(10, 20, 100, 50);

    [Theory]
    [InlineData(UixPopupPlacement.BottomStart, false, 10, 20)]
    [InlineData(UixPopupPlacement.BottomStart, true, 10, 70)]
    [InlineData(UixPopupPlacement.BottomEnd, false, 110, 20)]
    [InlineData(UixPopupPlacement.BottomEnd, true, 110, 70)]
    [InlineData(UixPopupPlacement.Bottom, false, 60, 20)]
    [InlineData(UixPopupPlacement.Point, true, 10, 70)]
    public void Origin(UixPopupPlacement placement, bool above, float x, float y)
    {
        Assert.Equal((x, y), UixPopupLayout.Origin(Popup, placement, above));
    }

    [Fact]
    public void ScaleAbout()
    {
        Assert.Equal(new UixRect(10, 20, 50, 25), UixPopupLayout.ScaleAbout(Popup, 10, 20, 0.5f));
        Assert.Equal(new UixRect(60, 45, 50, 25), UixPopupLayout.ScaleAbout(Popup, 110, 70, 0.5f));
        Assert.Equal(Popup, UixPopupLayout.ScaleAbout(Popup, 33, 44, 1f));
    }
}

public class UixMenuLogicTests
{
    // 0 Cut, 1 Wrap (checkbox), 2 A (g1, checked), 3 B (g1), 4 X (g2, checked), 5 separator, 6 header, 7 disabled action, 8 disabled checkbox
    private static UixMenuItem[] Items() => new[]
    {
        UixMenuItem.Action("Cut"),
        UixMenuItem.Checkbox("Wrap", false),
        UixMenuItem.Radio("A", "g1", isChecked: true),
        UixMenuItem.Radio("B", "g1"),
        UixMenuItem.Radio("X", "g2", isChecked: true),
        UixMenuItem.Separator(),
        UixMenuItem.Header("Group"),
        UixMenuItem.Action("Gone", enabled: false),
        UixMenuItem.Checkbox("Locked", true, enabled: false),
    };

    [Fact]
    public void Selectable()
    {
        Assert.Equal(new[] { true, true, true, true, true, false, false, false, false }, UixMenuLogic.Selectable(Items()));
    }

    [Fact]
    public void InitialChecked()
    {
        Assert.Equal(new[] { false, false, true, false, true, false, false, false, true }, UixMenuLogic.InitialChecked(Items()));
    }

    [Fact]
    public void Activate_CheckboxTogglesAndStaysOpen()
    {
        var items = Items();
        bool[] state = UixMenuLogic.InitialChecked(items);
        Assert.Equal(UixMenuActivationResult.StayOpen, UixMenuLogic.Activate(items, state, 1));
        Assert.True(state[1]);
        Assert.Equal(UixMenuActivationResult.StayOpen, UixMenuLogic.Activate(items, state, 1));
        Assert.False(state[1]);
    }

    [Fact]
    public void Activate_RadioIsExclusiveWithinGroupAndCloses()
    {
        var items = Items();
        bool[] state = UixMenuLogic.InitialChecked(items);
        Assert.Equal(UixMenuActivationResult.Close, UixMenuLogic.Activate(items, state, 3));
        Assert.False(state[2]);
        Assert.True(state[3]);
        Assert.True(state[4]); // other group untouched
        Assert.True(state[8]); // non-radio untouched
    }

    [Fact]
    public void Activate_CheckedRadioStaysChecked()
    {
        var items = Items();
        bool[] state = UixMenuLogic.InitialChecked(items);
        Assert.Equal(UixMenuActivationResult.Close, UixMenuLogic.Activate(items, state, 2));
        Assert.True(state[2]);
        Assert.False(state[3]);
    }

    [Fact]
    public void Activate_ActionClosesWithoutChangingState()
    {
        var items = Items();
        bool[] state = UixMenuLogic.InitialChecked(items);
        bool[] before = (bool[])state.Clone();
        Assert.Equal(UixMenuActivationResult.Close, UixMenuLogic.Activate(items, state, 0));
        Assert.Equal(before, state);
    }

    [Theory]
    [InlineData(5)]   // separator
    [InlineData(6)]   // header
    [InlineData(7)]   // disabled action
    [InlineData(8)]   // disabled checkbox
    [InlineData(-1)]
    [InlineData(99)]
    public void Activate_NonSelectableIsNoOp(int index)
    {
        var items = Items();
        bool[] state = UixMenuLogic.InitialChecked(items);
        bool[] before = (bool[])state.Clone();
        Assert.Equal(UixMenuActivationResult.None, UixMenuLogic.Activate(items, state, index));
        Assert.Equal(before, state);
    }

    [Fact]
    public void Activate_StateArrayTooShortIsNoOp()
    {
        Assert.Equal(UixMenuActivationResult.None, UixMenuLogic.Activate(Items(), new bool[2], 3));
    }

    // ---------- Switch items ----------

    // 0 Movable (switch, off), 1 Pinned (switch, on), 2 Locked (disabled switch, on), 3 Wrap (checkbox), 4 A (radio)
    private static UixMenuItem[] SwitchItems() => new[]
    {
        UixMenuItem.Switch("Movable", false),
        UixMenuItem.Switch("Pinned", true),
        UixMenuItem.Switch("Locked", true, enabled: false),
        UixMenuItem.Checkbox("Wrap", true),
        UixMenuItem.Radio("A", "g1", isChecked: true),
    };

    [Fact]
    public void Switch_Factory()
    {
        UixMenuItem item = UixMenuItem.Switch("Movable", true);
        Assert.Equal(UixMenuItemKind.Switch, item.Kind);
        Assert.Equal("Movable", item.Label);
        Assert.True(item.Checked);
        Assert.True(item.Enabled);
        Assert.Null(item.Icon);
        Assert.Null(item.Shortcut);
        Assert.Null(item.Group);
        Assert.False(item.Danger);
        Assert.False(UixMenuItem.Switch("x", false, enabled: false).Enabled);
        Assert.Equal("", UixMenuItem.Switch(null!, false).Label);
    }

    [Fact]
    public void Switch_KindAppended_ExistingValuesUnchanged()
    {
        Assert.Equal(0, (int)UixMenuItemKind.Action);
        Assert.Equal(1, (int)UixMenuItemKind.Checkbox);
        Assert.Equal(2, (int)UixMenuItemKind.Radio);
        Assert.Equal(3, (int)UixMenuItemKind.Separator);
        Assert.Equal(4, (int)UixMenuItemKind.Header);
        Assert.Equal(5, (int)UixMenuItemKind.Switch);
    }

    [Fact]
    public void Switch_SelectableAndInitialChecked()
    {
        Assert.Equal(new[] { true, true, false, true, true }, UixMenuLogic.Selectable(SwitchItems()));
        Assert.Equal(new[] { false, true, true, true, true }, UixMenuLogic.InitialChecked(SwitchItems()));
    }

    [Fact]
    public void Activate_SwitchFlipsTwiceBackAndStaysOpen()
    {
        var items = SwitchItems();
        bool[] state = UixMenuLogic.InitialChecked(items);
        Assert.Equal(UixMenuActivationResult.StayOpen, UixMenuLogic.Activate(items, state, 0));
        Assert.Equal(new[] { true, true, true, true, true }, state);
        Assert.Equal(UixMenuActivationResult.StayOpen, UixMenuLogic.Activate(items, state, 0));
        Assert.Equal(new[] { false, true, true, true, true }, state);
        Assert.Equal(UixMenuActivationResult.StayOpen, UixMenuLogic.Activate(items, state, 1));
        Assert.False(state[1]);
    }

    [Fact]
    public void Activate_DisabledSwitchIsNoOp()
    {
        var items = SwitchItems();
        bool[] state = UixMenuLogic.InitialChecked(items);
        Assert.Equal(UixMenuActivationResult.None, UixMenuLogic.Activate(items, state, 2));
        Assert.True(state[2]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void Activate_SwitchListOutOfRangeIsNoOp(int index)
    {
        var items = SwitchItems();
        bool[] state = UixMenuLogic.InitialChecked(items);
        bool[] before = (bool[])state.Clone();
        Assert.Equal(UixMenuActivationResult.None, UixMenuLogic.Activate(items, state, index));
        Assert.Equal(before, state);
    }

    [Fact]
    public void Activate_RadioDoesNotTouchSwitches()
    {
        var items = SwitchItems();
        bool[] state = UixMenuLogic.InitialChecked(items);
        Assert.Equal(UixMenuActivationResult.Close, UixMenuLogic.Activate(items, state, 4));
        Assert.Equal(new[] { false, true, true, true, true }, state);
    }

    [Fact]
    public void NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixMenuLogic.IsSelectable(null!));
        Assert.Throws<ArgumentNullException>(() => UixMenuLogic.Selectable(null!));
        Assert.Throws<ArgumentNullException>(() => UixMenuLogic.InitialChecked(null!));
        Assert.Throws<ArgumentNullException>(() => UixMenuLogic.Activate(null!, new bool[1], 0));
        Assert.Throws<ArgumentNullException>(() => UixMenuLogic.Activate(Items(), null!, 0));
    }
}

public class UixMenuLayoutTests
{
    [Theory]
    [InlineData(UixMenuItemKind.Action, 32f)]
    [InlineData(UixMenuItemKind.Checkbox, 32f)]
    [InlineData(UixMenuItemKind.Radio, 32f)]
    [InlineData(UixMenuItemKind.Separator, 9f)]
    [InlineData(UixMenuItemKind.Header, 26f)]
    [InlineData(UixMenuItemKind.Switch, 32f)]
    public void ItemHeight(UixMenuItemKind kind, float expected)
    {
        Assert.Equal(expected, UixMenuLayout.ItemHeight(kind, 32f, 9f, 26f));
    }

    private static readonly float[] Heights = { 32f, 9f, 32f };

    [Fact]
    public void Tops()
    {
        Assert.Equal(new[] { 5f, 38f, 48f }, UixMenuLayout.Tops(Heights, 5f, 1f));
        Assert.Empty(UixMenuLayout.Tops(Array.Empty<float>(), 5f, 1f));
    }

    [Fact]
    public void TotalHeight()
    {
        Assert.Equal(85f, UixMenuLayout.TotalHeight(Heights, 5f, 1f));
        Assert.Equal(42f, UixMenuLayout.TotalHeight(new[] { 32f }, 5f, 1f));
        Assert.Equal(10f, UixMenuLayout.TotalHeight(Array.Empty<float>(), 5f, 1f));
    }

    [Theory]
    [InlineData(5f, 0)]
    [InlineData(36.99f, 0)]
    [InlineData(37f, -1)]   // gap
    [InlineData(38f, 1)]
    [InlineData(47f, -1)]   // gap
    [InlineData(48f, 2)]
    [InlineData(79.9f, 2)]
    [InlineData(80f, -1)]   // bottom inset
    [InlineData(4.9f, -1)]  // top inset
    [InlineData(-10f, -1)]
    public void IndexAt(float y, int expected)
    {
        float[] tops = UixMenuLayout.Tops(Heights, 5f, 1f);
        Assert.Equal(expected, UixMenuLayout.IndexAt(tops, Heights, y));
    }

    [Theory]
    [InlineData(0f, 50f, 0f, 0f, 66f)]       // label only
    [InlineData(16f, 50f, 0f, 0f, 90f)]      // icon + label (one gap)
    [InlineData(16f, 50f, 30f, 0f, 144f)]    // + shortcut and its padding
    [InlineData(16f, 50f, 30f, 16f, 168f)]   // + trailing check
    [InlineData(0f, 0f, 0f, 0f, 16f)]        // nothing: just padding
    [InlineData(0f, 50f, 0f, 16f, 90f)]
    public void RowWidth(float lead, float label, float shortcut, float trail, float expected)
    {
        Assert.Equal(expected, UixMenuLayout.RowWidth(8f, 8f, lead, label, shortcut, 16f, trail));
    }

    [Theory]
    [InlineData(100f, 5f, 180f, 340f, 180f)]
    [InlineData(300f, 5f, 180f, 340f, 310f)]
    [InlineData(400f, 5f, 180f, 340f, 340f)]
    [InlineData(10f, 0f, 200f, 100f, 200f)]  // min wins over max
    public void PanelWidth(float widest, float inset, float min, float max, float expected)
    {
        Assert.Equal(expected, UixMenuLayout.PanelWidth(widest, inset, min, max));
    }

    [Fact]
    public void NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixMenuLayout.Tops(null!, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixMenuLayout.TotalHeight(null!, 0f, 0f));
        Assert.Throws<ArgumentNullException>(() => UixMenuLayout.IndexAt(null!, Heights, 0f));
        Assert.Throws<ArgumentNullException>(() => UixMenuLayout.IndexAt(Heights, null!, 0f));
    }
}

public class UixChipLayoutTests
{
    private static readonly float[] Widths = { 50f, 50f, 50f };

    private static float Overflow(int hidden) => 30f;

    [Fact]
    public void FitCount_AllFitWithoutOverflowChip()
    {
        Assert.Equal(3, UixChipLayout.FitCount(Widths, 158f, 4f, Overflow));
    }

    [Fact]
    public void FitCount_OneShortOfAll_ReservesOverflowChip()
    {
        Assert.Equal(2, UixChipLayout.FitCount(Widths, 157f, 4f, Overflow));
    }

    [Fact]
    public void FitCount_ReservesRoomForPlusN()
    {
        // Two chips alone (104) would fit 110, but not with the +N chip after them (54 + 54 + 30 = 138).
        Assert.Equal(1, UixChipLayout.FitCount(Widths, 110f, 4f, Overflow));
    }

    [Fact]
    public void FitCount_OverflowWidthReceivesHiddenCount()
    {
        var seen = new List<int>();
        UixChipLayout.FitCount(Widths, 120f, 4f, hidden =>
        {
            seen.Add(hidden);
            return 30f;
        });
        Assert.Equal(new[] { 1, 2 }, seen);
    }

    [Fact]
    public void FitCount_NothingFits_ReturnsZero()
    {
        Assert.Equal(0, UixChipLayout.FitCount(Widths, 20f, 4f, Overflow));
    }

    [Fact]
    public void FitCount_EmptyIsZero()
    {
        Assert.Equal(0, UixChipLayout.FitCount(Array.Empty<float>(), 0f, 4f, Overflow));
    }

    // ---------- ShareWidths (text fit: no chip dropped) ----------

    [Fact]
    public void ShareWidths_AllFit_Unchanged()
        => Assert.Equal(new[] { 50f, 60f, 70f }, UixChipLayout.ShareWidths(new[] { 50f, 60f, 70f }, 300f, 8f, 20f));

    [Fact]
    public void ShareWidths_WidestCappedAtCommonWidth()
        => Assert.Equal(new[] { 30f, 52f, 52f }, UixChipLayout.ShareWidths(new[] { 30f, 60f, 90f }, 150f, 8f, 20f));

    [Fact]
    public void ShareWidths_MinDoesNotFit_RoomSplitEvenly()
        => Assert.Equal(new[] { 20f, 20f }, UixChipLayout.ShareWidths(new[] { 100f, 100f }, 50f, 10f, 30f));

    [Fact]
    public void ShareWidths_InvalidWidthCountsAsZero()
        => Assert.Equal(new[] { 0f, 50f }, UixChipLayout.ShareWidths(new[] { float.NaN, 50f }, 100f, 0f, 0f));

    [Fact]
    public void ShareWidths_Empty()
        => Assert.Empty(UixChipLayout.ShareWidths(Array.Empty<float>(), 100f, 4f, 20f));

    [Fact]
    public void ShareWidths_Null_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixChipLayout.ShareWidths(null!, 100f, 4f, 20f));

    /// <summary>
    /// Property sweep: every chip keeps a slot (same count, never negative, never wider than asked, a positive chip stays positive
    /// while there is room), and whenever n * minWidth fits the room the row (widths + gaps) fits the available width.
    /// </summary>
    [Fact]
    public void ShareWidths_Property_FitsAndDropsNothing()
    {
        var rng = new Random(20261207);
        for (int iter = 0; iter < 2000; iter++)
        {
            int n = rng.Next(1, 9);
            float[] widths = new float[n];
            for (int i = 0; i < n; i++)
            {
                widths[i] = 1f + (float)rng.NextDouble() * 150f;
            }
            float gap = (float)rng.NextDouble() * 10f;
            float min = (float)rng.NextDouble() * 40f;
            float available = gap * (n - 1) + (float)rng.NextDouble() * 500f;
            float room = available - gap * (n - 1);

            float[] r = UixChipLayout.ShareWidths(widths, available, gap, min);
            string ctx = $"widths=[{string.Join(", ", widths)}] avail={available} gap={gap} min={min} -> [{string.Join(", ", r)}]";

            Assert.Equal(n, r.Length);
            for (int i = 0; i < n; i++)
            {
                Assert.True(r[i] >= 0f && r[i] <= widths[i] + 1e-4f, $"chip {i} out of range: {ctx}");
                if (room > 0f)
                {
                    Assert.True(r[i] > 0f, $"chip {i} dropped: {ctx}");
                }
            }
            if (n * min <= room)
            {
                float used = r.Sum() + gap * (n - 1);
                Assert.True(used <= available + 1e-3f, $"row overflows ({used} > {available}): {ctx}");
            }
        }
    }

    [Fact]
    public void Lefts()
    {
        Assert.Equal(new[] { 0f, 54f, 88f }, UixChipLayout.Lefts(new[] { 50f, 30f, 20f }, 4f));
        Assert.Empty(UixChipLayout.Lefts(Array.Empty<float>(), 4f));
    }

    [Fact]
    public void NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixChipLayout.FitCount(null!, 1f, 1f, Overflow));
        Assert.Throws<ArgumentNullException>(() => UixChipLayout.FitCount(Widths, 1f, 1f, null!));
        Assert.Throws<ArgumentNullException>(() => UixChipLayout.Lefts(null!, 1f));
    }
}

public class UixTextFitTests
{
    // Fake monospace measure: 10 units per character.
    private static float Measure(string s) => s.Length * 10f;

    [Theory]
    [InlineData("Hello", 50f, "Hello")]            // fits exactly
    [InlineData("Hello", 100f, "Hello")]
    [InlineData("Hello world", 60f, "Hello…")]
    [InlineData("Hello world", 70f, "Hello…")]     // "Hello " trimmed before the ellipsis
    [InlineData("Hello world", 80f, "Hello w…")]
    [InlineData("Hello world", 109f, "Hello wor…")]   // 10 chars + ellipsis would be 110
    [InlineData("Hello world", 15f, "…")]          // nothing but the ellipsis fits
    [InlineData("Hello world", 5f, "")]            // not even the ellipsis fits: nothing
    [InlineData("Hello", 5f, "")]
    [InlineData("Hello", float.NaN, "")]
    [InlineData("Hello", 10f, "…")]
    [InlineData("", 0f, "")]
    public void Truncate(string text, float max, string expected)
    {
        Assert.Equal(expected, UixTextFit.Truncate(text, max, Measure));
    }

    // Text-element boundaries (measure = 10 per UTF-16 unit): a surrogate pair or a base + combining mark is never split.

    [Theory]
    [InlineData("ab\U0001F600cd", 40f, "ab…")]            // "ab" + half the emoji + "…" would be 40: not allowed
    [InlineData("ab\U0001F600cd", 50f, "ab\U0001F600…")]
    [InlineData("ééé", 40f, "é…")] // decomposed é: base + combining acute
    [InlineData("ééé", 30f, "é…")]
    public void Truncate_TextElementBoundaries(string text, float max, string expected)
    {
        Assert.Equal(expected, UixTextFit.Truncate(text, max, Measure));
    }

    [Theory]
    [InlineData("ééé", 40f, "ééé")] // precomposed é (one UTF-16 unit each): 30 fits unchanged
    [InlineData("ééé", 30f, "ééé")]
    [InlineData("ééé", 25f, "é…")]
    public void Truncate_PrecomposedAccents(string text, float max, string expected)
    {
        Assert.Equal(expected, UixTextFit.Truncate(text, max, Measure));
    }

    /// <summary>Property sweep over mixed surrogate pairs, combining marks and spaces: no lone surrogate, no leading combining mark.</summary>
    [Fact]
    public void Truncate_Property_NeverSplitsATextElement()
    {
        string[] pieces = { "a", "b", " ", "\U0001F600", "\U0001F44D", "é", "ọ̈", "é", "中" };
        var rng = new Random(20261207);
        for (int iter = 0; iter < 3000; iter++)
        {
            var sb = new System.Text.StringBuilder();
            int n = rng.Next(1, 12);
            for (int i = 0; i < n; i++)
            {
                sb.Append(pieces[rng.Next(pieces.Length)]);
            }
            string text = sb.ToString();
            float max = rng.Next(0, 130);
            string shown = UixTextFit.Truncate(text, max, Measure);
            string ctx = $"'{text}' max={max} -> '{shown}'";

            if (shown == text)
            {
                continue;
            }
            if (shown.Length == 0)
            {
                Assert.True(Measure(UixTextFit.Ellipsis) > max, $"empty although the ellipsis fits: {ctx}");
                continue;
            }
            Assert.EndsWith(UixTextFit.Ellipsis, shown);
            Assert.True(Measure(shown) <= max, $"overflows: {ctx}");
            string prefix = shown[..^UixTextFit.Ellipsis.Length];
            Assert.StartsWith(prefix, text, StringComparison.Ordinal);
            for (int i = 0; i < prefix.Length; i++)
            {
                if (char.IsHighSurrogate(prefix[i]))
                {
                    Assert.True(i + 1 < prefix.Length && char.IsLowSurrogate(prefix[i + 1]), $"lone high surrogate at {i}: {ctx}");
                }
                else if (char.IsLowSurrogate(prefix[i]))
                {
                    Assert.True(i > 0 && char.IsHighSurrogate(prefix[i - 1]), $"lone low surrogate at {i}: {ctx}");
                }
            }
            // The cut lands on a text-element boundary: what follows the prefix in the source never starts with a combining mark.
            if (prefix.Length < text.Length)
            {
                var category = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(text, prefix.Length);
                Assert.True(category != System.Globalization.UnicodeCategory.NonSpacingMark
                    && !char.IsLowSurrogate(text[prefix.Length]), $"cut inside a text element: {ctx}");
            }
        }
    }

    [Fact]
    public void Truncate_NullTextIsEmpty()
    {
        Assert.Equal("", UixTextFit.Truncate(null, 10f, Measure));
    }

    [Fact]
    public void Truncate_CustomEllipsis()
    {
        Assert.Equal("Hello...", UixTextFit.Truncate("Hello world", 80f, Measure, "..."));
    }

    [Fact]
    public void Truncate_EllipsisIsSingleCharacter()
    {
        Assert.Equal("…", UixTextFit.Ellipsis);
    }

    [Fact]
    public void Truncate_NullMeasureThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixTextFit.Truncate("x", 1f, null!));
    }
}
