using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixHotkeyGroupingTests
{
    private static UixHotkeyEntry E(string code, HotkeyType type, string combination, string? name = null)
        => new(code, name ?? code, type, combination);

    // ---------- OrderOf / constants ----------

    [Theory]
    [InlineData(HotkeyType.MovementControls, 0)]
    [InlineData(HotkeyType.MouseModifiers, 1)]
    [InlineData(HotkeyType.CharacterControls, 2)]
    [InlineData(HotkeyType.HelpAndOverlays, 3)]
    [InlineData(HotkeyType.GUIOrOtherControls, 4)]
    [InlineData(HotkeyType.InventoryHotkeys, 5)]
    [InlineData(HotkeyType.CreativeOrSpectatorTool, 6)]
    [InlineData(HotkeyType.CreativeTool, 7)]
    [InlineData(HotkeyType.DevTool, 8)]
    [InlineData(HotkeyType.MouseControls, 9)]
    public void OrderOf_AllTypes(HotkeyType type, int expected)
    {
        Assert.Equal(expected, UixHotkeyGrouping.OrderOf(type));
    }

    [Fact]
    public void OrderOf_UnknownType_UserInterfaceGroup()
    {
        Assert.Equal(4, UixHotkeyGrouping.OrderOf((HotkeyType)999));
    }

    [Fact]
    public void Constants_MatchSortOrder()
    {
        Assert.Equal(10, UixHotkeyGrouping.SortOrder.Count);
        Assert.Equal(9, UixHotkeyGrouping.TitleLangKeys.Count);
        Assert.Equal(HotkeyType.MouseModifiers, UixHotkeyGrouping.SortOrder[UixHotkeyGrouping.MouseModifiersOrder]);
        Assert.Equal(HotkeyType.CreativeTool, UixHotkeyGrouping.SortOrder[UixHotkeyGrouping.CreativeToolOrder]);
        Assert.Equal(HotkeyType.CreativeOrSpectatorTool, UixHotkeyGrouping.SortOrder[UixHotkeyGrouping.CreativeOrSpectatorOrder]);
        Assert.Equal(HotkeyType.MouseControls, UixHotkeyGrouping.SortOrder[UixHotkeyGrouping.MouseControlsOrder]);
        Assert.Equal(UixHotkeyGrouping.TitleLangKeys[6], UixHotkeyGrouping.TitleLangKeys[7]);
        Assert.Equal(UixHotkeyGrouping.SortOrder.Count, UixHotkeyGrouping.SortOrder.Distinct().Count());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("?", true)]
    [InlineData(" ? ", true)]
    [InlineData("Q", false)]
    [InlineData("CTRL + ?", false)]
    public void IsUnbound(string? combination, bool expected)
    {
        Assert.Equal(expected, UixHotkeyGrouping.IsUnbound(combination));
    }

    // ---------- KeyGroups ----------

    private static readonly UixHotkeyEntry Forward = E("walkforward", HotkeyType.MovementControls, "W", "Walk forward");
    private static readonly UixHotkeyEntry Sneak = E("sneak", HotkeyType.MovementControls, "SHIFT", "Sneak");
    private static readonly UixHotkeyEntry Sprint = E("sprint", HotkeyType.MovementControls, "CTRL", "Sprint");
    private static readonly UixHotkeyEntry ShiftClick = E("shiftclick", HotkeyType.MouseModifiers, "SHIFT", "Shift-click");
    private static readonly UixHotkeyEntry CtrlClick = E("ctrlclick", HotkeyType.MouseModifiers, "CTRL", "Ctrl-click");
    private static readonly UixHotkeyEntry Inventory = E("inventorydialog", HotkeyType.GUIOrOtherControls, "E", "Inventory");
    private static readonly UixHotkeyEntry Fly = E("fly", HotkeyType.CreativeOrSpectatorTool, "F", "Fly");
    private static readonly UixHotkeyEntry PickBlock = E("pickblock", HotkeyType.CreativeTool, "G", "Pick block");
    private static readonly UixHotkeyEntry Primary = E("primarymouse", HotkeyType.MouseControls, "MOUSE LEFT", "Primary");
    private static readonly UixHotkeyEntry Secondary = E("secondarymouse", HotkeyType.MouseControls, "MOUSE RIGHT", "Secondary");

    private static readonly UixHotkeyEntry[] Entries =
        { Inventory, Forward, Sneak, Sprint, ShiftClick, CtrlClick, PickBlock, Fly, Primary, Secondary };

    [Fact]
    public void KeyGroups_Locked_MouseModifiersAndMouseControlsExcluded()
    {
        IReadOnlyList<UixHotkeyGroup> groups = UixHotkeyGrouping.KeyGroups(Entries, separateCtrl: false);
        Assert.Equal(new[] { 0, 4, 6 }, groups.Select(g => g.Order).ToArray());
        Assert.DoesNotContain(groups.SelectMany(g => g.Items), i => i.Entry.Type is HotkeyType.MouseModifiers or HotkeyType.MouseControls);
    }

    [Fact]
    public void KeyGroups_SeparateCtrl_MouseModifiersShown()
    {
        IReadOnlyList<UixHotkeyGroup> groups = UixHotkeyGrouping.KeyGroups(Entries, separateCtrl: true);
        Assert.Equal(new[] { 0, 1, 4, 6 }, groups.Select(g => g.Order).ToArray());
        Assert.Equal(new[] { ShiftClick, CtrlClick }, groups[1].Items.Select(i => i.Entry).ToArray());
        Assert.Equal("Mouse click modifiers", groups[1].Title);
    }

    [Fact]
    public void KeyGroups_CreativeToolMergedIntoCreativeGroup_RegistrationOrderKept()
    {
        IReadOnlyList<UixHotkeyGroup> groups = UixHotkeyGrouping.KeyGroups(Entries, separateCtrl: false);
        UixHotkeyGroup creative = groups.Single(g => g.Order == UixHotkeyGrouping.CreativeOrSpectatorOrder);
        Assert.Equal(new[] { PickBlock, Fly }, creative.Items.Select(i => i.Entry).ToArray());
        Assert.Equal("Creative mode", creative.Title);
        Assert.DoesNotContain(groups, g => g.Order == UixHotkeyGrouping.CreativeToolOrder);
    }

    [Fact]
    public void KeyGroups_TitlesViaMapper()
    {
        IReadOnlyList<UixHotkeyGroup> groups = UixHotkeyGrouping.KeyGroups(Entries, false, k => "T:" + k);
        Assert.Equal(new[] { "T:Movement controls", "T:User interface & More", "T:Creative mode" }, groups.Select(g => g.Title).ToArray());
    }

    [Fact]
    public void KeyGroups_MovementOrder()
    {
        UixHotkeyGroup movement = UixHotkeyGrouping.KeyGroups(Entries, false)[0];
        Assert.Equal(new[] { Forward, Sneak, Sprint }, movement.Items.Select(i => i.Entry).ToArray());
    }

    [Fact]
    public void KeyGroups_Empty()
    {
        Assert.Empty(UixHotkeyGrouping.KeyGroups(Array.Empty<UixHotkeyEntry>(), true));
        Assert.Empty(UixHotkeyGrouping.KeyGroups(new[] { Primary, Secondary }, true));
        Assert.Empty(UixHotkeyGrouping.KeyGroups(new[] { ShiftClick }, false));
    }

    [Fact]
    public void KeyGroups_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixHotkeyGrouping.KeyGroups(null!, true));
    }

    [Fact]
    public void KeyGroups_NoDuplicates_NoConflicts()
    {
        Assert.All(UixHotkeyGrouping.KeyGroups(Entries, true).SelectMany(g => g.Items), i => Assert.False(i.HasConflict));
    }

    // ---------- Conflicts ----------

    [Fact]
    public void Conflict_DuplicateHotkey_MarkedBothWays()
    {
        UixHotkeyEntry jump = E("jump", HotkeyType.MovementControls, "SPACE", "Jump");
        UixHotkeyEntry chat = E("chat", HotkeyType.GUIOrOtherControls, "SPACE", "Chat");
        UixHotkeyListItem[] items = UixHotkeyGrouping.KeyGroups(new[] { jump, chat }, false).SelectMany(g => g.Items).ToArray();

        Assert.Equal(new[] { "Chat" }, items.Single(i => i.Entry == jump).ConflictsWith);
        Assert.Equal(new[] { "Jump" }, items.Single(i => i.Entry == chat).ConflictsWith);
        Assert.All(items, i => Assert.True(i.HasConflict));
    }

    [Fact]
    public void Conflict_ThreeWay_ListsTwoNames()
    {
        UixHotkeyEntry a = E("a", HotkeyType.MovementControls, "CTRL + Q", "A");
        UixHotkeyEntry b = E("b", HotkeyType.CharacterControls, "CTRL + Q", "B");
        UixHotkeyEntry c = E("c", HotkeyType.DevTool, "CTRL + Q", "C");
        IReadOnlyList<string> conflicts = UixHotkeyGrouping.ConflictsOf(a, new[] { a, b, c });
        Assert.Equal(new[] { "B", "C" }, conflicts);
    }

    [Theory]
    [InlineData("?")]
    [InlineData("")]
    [InlineData("  ")]
    public void Conflict_UnboundDuplicates_Never(string unbound)
    {
        UixHotkeyEntry a = E("a", HotkeyType.MovementControls, unbound);
        UixHotkeyEntry b = E("b", HotkeyType.MovementControls, unbound);
        Assert.All(UixHotkeyGrouping.KeyGroups(new[] { a, b }, false).SelectMany(g => g.Items), i => Assert.False(i.HasConflict));
    }

    [Fact]
    public void Conflict_ModifierMirror_ShiftClickVsSneak_Exempt()
    {
        UixHotkeyListItem[] items = UixHotkeyGrouping.KeyGroups(new[] { Sneak, Sprint, ShiftClick, CtrlClick }, true)
            .SelectMany(g => g.Items).ToArray();
        Assert.All(items, i => Assert.False(i.HasConflict));
    }

    [Fact]
    public void Conflict_ModifierMirror_OtherHotkeyStillConflicts()
    {
        UixHotkeyEntry other = E("crouchtoggle", HotkeyType.CharacterControls, "SHIFT", "Crouch toggle");
        UixHotkeyListItem[] items = UixHotkeyGrouping.KeyGroups(new[] { Sneak, ShiftClick, other }, true)
            .SelectMany(g => g.Items).ToArray();

        Assert.Equal(new[] { "Crouch toggle" }, items.Single(i => i.Entry == Sneak).ConflictsWith);
        Assert.Equal(new[] { "Crouch toggle" }, items.Single(i => i.Entry == ShiftClick).ConflictsWith);
        Assert.Equal(new[] { "Sneak", "Shift-click" }, items.Single(i => i.Entry == other).ConflictsWith);
    }

    [Fact]
    public void Conflict_TwoMouseModifiersSameBinding_Conflict()
    {
        UixHotkeyEntry altClick = E("altclick", HotkeyType.MouseModifiers, "SHIFT", "Alt-click");
        IReadOnlyList<string> conflicts = UixHotkeyGrouping.ConflictsOf(ShiftClick, new[] { ShiftClick, altClick });
        Assert.Equal(new[] { "Alt-click" }, conflicts);
    }

    [Fact]
    public void Conflict_HiddenGroupsNotInPool()
    {
        // Locked modifiers: Shift-click is not shown, so a same-binding hotkey does not conflict with it.
        UixHotkeyEntry other = E("crouchtoggle", HotkeyType.CharacterControls, "SHIFT", "Crouch toggle");
        UixHotkeyListItem item = UixHotkeyGrouping.KeyGroups(new[] { ShiftClick, other }, false).Single().Items.Single();
        Assert.False(item.HasConflict);

        // Mouse controls never take part on the key page.
        UixHotkeyEntry leftKey = E("leftkey", HotkeyType.CharacterControls, "MOUSE LEFT", "Left key");
        Assert.False(UixHotkeyGrouping.KeyGroups(new[] { Primary, leftKey }, true).Single().Items.Single().HasConflict);
    }

    [Fact]
    public void Conflict_SameCodeIgnored_CaseSensitiveBinding()
    {
        UixHotkeyEntry a = E("a", HotkeyType.MovementControls, "Q");
        UixHotkeyEntry aAgain = E("a", HotkeyType.MovementControls, "Q");
        UixHotkeyEntry lower = E("b", HotkeyType.MovementControls, "q");
        Assert.Empty(UixHotkeyGrouping.ConflictsOf(a, new[] { a, aAgain, lower }));
    }

    [Fact]
    public void ConflictsOf_UnboundEntry_Empty_NullThrows()
    {
        UixHotkeyEntry a = E("a", HotkeyType.MovementControls, "?");
        Assert.Empty(UixHotkeyGrouping.ConflictsOf(a, new[] { E("b", HotkeyType.MovementControls, "?") }));
        Assert.Throws<ArgumentNullException>(() => UixHotkeyGrouping.ConflictsOf(null!, Array.Empty<UixHotkeyEntry>()));
        Assert.Throws<ArgumentNullException>(() => UixHotkeyGrouping.ConflictsOf(a, null!));
    }

    // ---------- MouseControls ----------

    [Fact]
    public void MouseControls_OnlyMouseTypes()
    {
        IReadOnlyList<UixHotkeyListItem> items = UixHotkeyGrouping.MouseControls(Entries);
        Assert.Equal(new[] { Primary, Secondary }, items.Select(i => i.Entry).ToArray());
        Assert.All(items, i => Assert.False(i.HasConflict));
    }

    [Fact]
    public void MouseControls_ConflictsAmongThemselvesOnly()
    {
        UixHotkeyEntry middle = E("middlemouse", HotkeyType.MouseControls, "MOUSE LEFT", "Middle");
        UixHotkeyEntry key = E("k", HotkeyType.CharacterControls, "MOUSE LEFT", "Key");
        IReadOnlyList<UixHotkeyListItem> items = UixHotkeyGrouping.MouseControls(new[] { Primary, key, middle });
        Assert.Equal(new[] { "Middle" }, items[0].ConflictsWith);
        Assert.Equal(new[] { "Primary" }, items[1].ConflictsWith);
    }

    [Fact]
    public void MouseControls_EmptyAndNull()
    {
        Assert.Empty(UixHotkeyGrouping.MouseControls(Array.Empty<UixHotkeyEntry>()));
        Assert.Throws<ArgumentNullException>(() => UixHotkeyGrouping.MouseControls(null!));
    }
}
