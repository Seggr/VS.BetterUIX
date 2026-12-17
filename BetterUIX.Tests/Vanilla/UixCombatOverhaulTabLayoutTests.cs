using System;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixCombatOverhaulTabLayout"/>: BetterUIX's native version of Overhaul lib legacy compat 1.2.18's Character tab (one uniform
/// grid in a panel, edge gap 10 on all four sides, columns 10 apart; no Vanity view). The bottom row is pinned as approved: belt group at
/// the inner left edge, backpack group ending flush at the inner right edge under the gear column, the two groups 20 apart with every column.
/// </summary>
public class UixCombatOverhaulTabLayoutTests
{
    private const float Pitch = UixSlotGridDialogLayout.Pitch; // 51
    private const float Slot = 48f;

    private static UixCombatOverhaulSlotFlags All => UixCombatOverhaulSlotFlags.All;

    private static readonly UixCombatOverhaulSlotFlags None = new(false, false, false, false, false, false, false, false, false, false);

    private static UixRect CellAt(float x, float y) => new(x, y, Pitch, Pitch);

    /// <summary>The full-flags tab inside the window (content at 10 / 65).</summary>
    private static UixCombatOverhaulTabGeometry FullInWindow()
        => UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true, All).Tab;

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixCombatOverhaulTabLayout.EdgeGap);
        Assert.Equal(10f, UixCombatOverhaulTabLayout.ColumnGap);
        Assert.Equal(10f, UixCombatOverhaulTabLayout.RowGap);
        Assert.Equal(6, UixCombatOverhaulTabLayout.ColumnRows);
        Assert.Equal(4, UixCombatOverhaulTabLayout.AttachmentSlots);
        Assert.Equal(190f, UixCombatOverhaulTabLayout.WellWidth);
        Assert.Equal(UixGapRoles.CompactSection, UixCombatOverhaulTabLayout.EdgeGap);
        Assert.Equal(UixGapRoles.CompactColumn, UixCombatOverhaulTabLayout.ColumnGap);
        Assert.Equal(UixCharacterDialogLayout.InsetWidth, UixCombatOverhaulTabLayout.WellWidth);
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(-3, 0f)]
    [InlineData(1, 48f)]
    [InlineData(4, 201f)]
    [InlineData(6, 303f)]
    public void SlotsWidth_LastPaddingExcluded(int count, float expected)
    {
        Assert.Equal(expected, UixCombatOverhaulTabLayout.SlotsWidth(count));
    }

    // ---------- Sizes ----------

    [Fact]
    public void FullFlags_Panel442x381()
    {
        Assert.Equal(422f, UixCombatOverhaulTabLayout.ColumnsWidth(All));
        Assert.Equal(303f, UixCombatOverhaulTabLayout.ColumnsHeight());
        Assert.Equal(412f, UixCombatOverhaulTabLayout.AttachmentRowWidth(All));
        Assert.Equal(422f, UixCombatOverhaulTabLayout.InnerWidth(All));
        Assert.Equal(361f, UixCombatOverhaulTabLayout.InnerHeight(All));
        Assert.Equal((442f, 381f), UixCombatOverhaulTabLayout.ContainerSize(All));
    }

    [Fact]
    public void NullFlags_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulTabLayout.ColumnsWidth(null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulTabLayout.AttachmentRowWidth(null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulTabLayout.InnerHeight(null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulTabLayout.InnerWidth(null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulTabLayout.ContainerSize(null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulTabLayout.Compute(null!, 0, 0));
    }

    // ---------- Full flags: the uniform grid ----------

    [Fact]
    public void FullFlags_EdgeGap10_OnAllFourSides()
    {
        UixCombatOverhaulTabGeometry t = FullInWindow();
        UixRect c = t.Container;
        Assert.Equal(new UixRect(10, 65, 442, 381), c);
        // Left: the first column and the belt group; top: every column; right: the gear column and the backpack group; bottom: the attachment row.
        Assert.Equal(c.X + 10f, t.ArmorHead.X);
        Assert.Equal(c.X + 10f, t.Belt[0].X);
        Assert.Equal(c.Y + 10f, t.ArmorHead.Y);
        Assert.Equal(c.Y + 10f, t.LeftSlots.Y);
        Assert.Equal(c.Y + 10f, t.Well.Y);
        Assert.Equal(c.Y + 10f, t.RightSlots.Y);
        Assert.Equal(c.Y + 10f, t.Gear[0].Y);
        Assert.Equal(c.Right - 10f, t.Gear[0].X + Slot);
        Assert.Equal(c.Right - 10f, t.Backpack[3].X + Slot);
        Assert.Equal(c.Bottom - 10f, t.Belt[0].Y + Slot);
        Assert.Equal(c.Bottom - 10f, t.Backpack[0].Y + Slot);
    }

    [Fact]
    public void FullFlags_ColumnGaps10_WellAt136_75()
    {
        UixCombatOverhaulTabGeometry t = FullInWindow();
        Assert.Equal(new UixRect(136, 75, 190, 303), t.Well);
        Assert.Equal(20f, t.ArmorHead.X);
        Assert.Equal(78f, t.LeftSlots.X);
        Assert.Equal(336f, t.RightSlots.X);
        Assert.Equal(394f, t.Gear[0].X);
        // Visible gap (48 px slot frame) between neighbouring columns and around the well.
        Assert.Equal(10f, t.LeftSlots.X - (t.ArmorHead.X + Slot));
        Assert.Equal(10f, t.Well.X - (t.LeftSlots.X + Slot));
        Assert.Equal(10f, t.RightSlots.X - t.Well.Right);
        Assert.Equal(10f, t.Gear[0].X - (t.RightSlots.X + Slot));
        Assert.Equal(new UixRect(78, 75, Pitch, 6 * Pitch), t.LeftSlots);
        Assert.Equal(new UixRect(336, 75, Pitch, 6 * Pitch), t.RightSlots);
    }

    [Fact]
    public void FullFlags_FirstColumn_ArmourRows0To2_MiscRows3To5()
    {
        UixCombatOverhaulTabGeometry t = FullInWindow();
        Assert.Equal(CellAt(20, 75), t.ArmorHead);
        Assert.Equal(CellAt(20, 75 + Pitch), t.ArmorBody);
        Assert.Equal(CellAt(20, 75 + 2 * Pitch), t.ArmorLegs);
        Assert.Equal(3, t.Misc.Length);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(CellAt(20, 75 + (3 + i) * Pitch), t.Misc[i]);
        }
    }

    [Fact]
    public void FullFlags_GearSlot_i_InRow_i()
    {
        UixCombatOverhaulTabGeometry t = FullInWindow();
        Assert.Equal(6, t.Gear.Length);
        for (int i = 0; i < 6; i++)
        {
            Assert.Equal(CellAt(394, 75 + i * Pitch), t.Gear[i]);
        }
    }

    /// <summary>The approved bottom row: belt at the inner left edge, backpack flush with the inner right edge under the gear column, 20 apart.</summary>
    [Fact]
    public void FullFlags_BottomRow_BeltLeft_BackpackUnderGear_Groups20Apart()
    {
        UixCombatOverhaulTabGeometry t = FullInWindow();
        float rowY = 75f + 303f + 10f; // the columns, then the row gap
        Assert.Equal(4, t.Belt.Length);
        Assert.Equal(4, t.Backpack.Length);
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(CellAt(20 + i * Pitch, rowY), t.Belt[i]);
            Assert.Equal(CellAt(241 + i * Pitch, rowY), t.Backpack[i]);
        }
        Assert.Equal(t.Container.X + UixCombatOverhaulTabLayout.EdgeGap, t.Belt[0].X); // belt[0] x == left inner edge
        Assert.Equal(t.Gear[0].X, t.Backpack[3].X);                                    // backpack[3] x == gear x
        Assert.Equal(20f, t.Backpack[0].X - (t.Belt[3].X + Slot));                     // groups 20 apart (visible)
        Assert.Equal(10f, t.Belt[0].Y - (t.LeftSlots.Y + 303f));                       // row gap under the columns
    }

    [Fact]
    public void Compute_IsTranslationInvariant()
    {
        UixCombatOverhaulTabGeometry a = UixCombatOverhaulTabLayout.Compute(All, 0, 0);
        UixCombatOverhaulTabGeometry b = UixCombatOverhaulTabLayout.Compute(All, 10, 65);
        Assert.Equal(a.Well.Offset(10, 65), b.Well);
        Assert.Equal(a.Backpack[3].Offset(10, 65), b.Backpack[3]);
        Assert.Equal(a.Gear[5].Offset(10, 65), b.Gear[5]);
        Assert.Equal(a.ArmorHead.Offset(10, 65), b.ArmorHead);
        Assert.Equal(new UixRect(0, 0, 442, 381), a.Container);
    }

    // ---------- Missing groups ----------

    [Fact]
    public void NoFirstColumn_LeftColumnOnInnerLeftEdge_PanelNarrower()
    {
        var flags = All with { VanillaArmor = false, Misc = false };
        Assert.False(flags.FirstColumn);
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.Equal(default, t.ArmorHead);
        Assert.Equal(default, t.ArmorBody);
        Assert.Equal(default, t.ArmorLegs);
        Assert.All(t.Misc, r => Assert.Equal(default, r));
        Assert.Equal(10f, t.LeftSlots.X);
        Assert.Equal(68f, t.Well.X);
        Assert.Equal(268f, t.RightSlots.X);
        Assert.Equal(326f, t.Gear[0].X);
        // Columns 364 < attachment row 412: the row sets the width.
        Assert.Equal(364f, UixCombatOverhaulTabLayout.ColumnsWidth(flags));
        Assert.Equal((432f, 381f), UixCombatOverhaulTabLayout.ContainerSize(flags));
        Assert.Equal(t.Container.Right - 10f, t.Backpack[3].Right - (Pitch - Slot));
        Assert.Equal(10f, t.Backpack[0].X - (t.Belt[3].X + Slot)); // at least the column gap
    }

    [Fact]
    public void OnlyVanillaArmor_FirstColumnShown_MiscEmpty()
    {
        var flags = All with { Misc = false };
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.Equal(CellAt(10, 10), t.ArmorHead);
        Assert.All(t.Misc, r => Assert.Equal(default, r));
        Assert.Equal(68f, t.LeftSlots.X);
    }

    [Fact]
    public void OnlyMisc_FirstColumnShown_ArmourEmpty()
    {
        var flags = All with { VanillaArmor = false };
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.Equal(default, t.ArmorHead);
        Assert.Equal(CellAt(10, 10 + 3 * Pitch), t.Misc[0]);
        Assert.Equal(68f, t.LeftSlots.X);
    }

    [Fact]
    public void NoGear_GearEmpty_BackpackStillFlushRight()
    {
        var flags = All with
        {
            Headgear = false, FrontGear = false, BackGear = false, RightShoulderGear = false, LeftShoulderGear = false, WaistGear = false,
        };
        Assert.False(flags.AnyGear);
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.Equal(6, t.Gear.Length);
        Assert.All(t.Gear, r => Assert.Equal(default, r));
        Assert.Equal(364f, UixCombatOverhaulTabLayout.ColumnsWidth(flags));
        Assert.Equal(432f, t.Container.Width);
        Assert.Equal(t.Container.Right - 10f, t.Backpack[3].X + Slot);
        Assert.Equal(10f, t.Belt[0].X);
    }

    [Fact]
    public void NoAttachmentRow_RowsEmpty_PanelShorter()
    {
        var flags = All with { Belt = false, Backpack = false };
        Assert.False(flags.AttachmentRow);
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.All(t.Belt, r => Assert.Equal(default, r));
        Assert.All(t.Backpack, r => Assert.Equal(default, r));
        Assert.Equal(0f, UixCombatOverhaulTabLayout.AttachmentRowWidth(flags));
        Assert.Equal(303f, UixCombatOverhaulTabLayout.InnerHeight(flags));
        Assert.Equal((442f, 323f), UixCombatOverhaulTabLayout.ContainerSize(flags));
        Assert.Equal((442f, 323f), (t.Container.Width, t.Container.Height));
        // Without the row the columns end on the inner bottom edge.
        Assert.Equal(t.Container.Bottom - 10f, t.LeftSlots.Y + 303f);
    }

    [Fact]
    public void OnlyBackpack_StartsAtInnerLeftEdge()
    {
        var flags = All with { Belt = false };
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.All(t.Belt, r => Assert.Equal(default, r));
        Assert.Equal(10f, t.Backpack[0].X);
        Assert.Equal(201f, UixCombatOverhaulTabLayout.AttachmentRowWidth(flags));
    }

    [Fact]
    public void OnlyBelt_BackpackEmpty()
    {
        var flags = All with { Backpack = false };
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.All(t.Backpack, r => Assert.Equal(default, r));
        Assert.Equal(10f, t.Belt[0].X);
        Assert.Equal(201f, UixCombatOverhaulTabLayout.AttachmentRowWidth(flags));
    }

    [Fact]
    public void GearRows_StayPut_WhenEarlierGearSlotsAbsent()
    {
        var flags = All with { Headgear = false, FrontGear = false, RightShoulderGear = false };
        UixCombatOverhaulTabGeometry full = UixCombatOverhaulTabLayout.Compute(All, 0, 0);
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.Equal(default, t.Gear[0]);
        Assert.Equal(default, t.Gear[1]);
        Assert.Equal(default, t.Gear[3]);
        Assert.Equal(full.Gear[2], t.Gear[2]);
        Assert.Equal(full.Gear[4], t.Gear[4]);
        Assert.Equal(full.Gear[5], t.Gear[5]);
        Assert.Equal(10f + 2 * Pitch, t.Gear[2].Y);
    }

    [Fact]
    public void OnlyWaistGear_ColumnShown_InRow5()
    {
        var flags = None with { WaistGear = true };
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(flags, 0, 0);
        Assert.True(flags.AnyGear);
        Assert.Equal(CellAt(326, 10 + 5 * Pitch), t.Gear[5]);
        Assert.Equal(5, t.Gear.Count(r => r == default));
    }

    // ---------- No optional groups ----------

    /// <summary>Without any optional group the panel is just the bare columns (306 inner; it used to widen to 403 for the removed Vanity view).</summary>
    [Fact]
    public void NoGroups_InnerWidthIsTheBareColumns()
    {
        Assert.Equal(306f, UixCombatOverhaulTabLayout.ColumnsWidth(None));
        Assert.Equal(306f, UixCombatOverhaulTabLayout.InnerWidth(None));
        Assert.Equal((326f, 323f), UixCombatOverhaulTabLayout.ContainerSize(None));
        UixCombatOverhaulTabGeometry t = UixCombatOverhaulTabLayout.Compute(None, 0, 0);
        Assert.Equal(new UixRect(0, 0, 326, 323), t.Container);
        Assert.Equal(10f, t.LeftSlots.X);
        Assert.Equal(t.Container.Right - 10f, t.RightSlots.X + Slot);
    }

    // ---------- Window ----------

    [Fact]
    public void Window_FullFlags_ContentIsThePanel_ColumnIsThePanel()
    {
        (UixCharacterDialogGeometry g, UixCombatOverhaulTabGeometry t) =
            UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true, All);
        Assert.Equal(new UixRect(10, 65, 442, 381), g.Content);
        Assert.Equal(t.Container, g.Column);
        Assert.Equal(g.Content, t.Container);
        Assert.Equal(462f, g.Width);
        Assert.Equal(g.Content.Bottom + UixDialogShellLayout.Padding, g.Height);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Window_ContentAtLeast391_ColumnIsThePanel(bool showArmor)
    {
        foreach (UixCombatOverhaulSlotFlags flags in new[] { All, None, All with { VanillaArmor = false, Misc = false, Belt = false } })
        {
            (UixCharacterDialogGeometry g, UixCombatOverhaulTabGeometry t) =
                UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, showArmor, flags);
            Assert.True(g.Content.Width >= 391f, $"content {g.Content.Width}");
            Assert.Equal(t.Container, g.Column);
            Assert.Equal(g.Content.X, t.Container.X);
            Assert.Equal(g.Content.Y, t.Container.Y);
            Assert.Equal(t.Container.Height, g.Content.Height);
            Assert.Equal(Math.Max(391f, t.Container.Width), g.Content.Width);
        }
    }

    [Fact]
    public void Window_NarrowPanel_ContentKeeps391_PanelAtContentLeft()
    {
        (UixCharacterDialogGeometry g, UixCombatOverhaulTabGeometry t) =
            UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true, None);
        Assert.Equal(391f, g.Content.Width);
        Assert.Equal(new UixRect(10, 65, 326, 323), t.Container);
        Assert.Equal(t.Container, g.Column);
    }

    // ---------- Slot flags ----------

    [Fact]
    public void SlotFlags_All_EveryGroup()
    {
        UixCombatOverhaulSlotFlags f = UixCombatOverhaulSlotFlags.All;
        Assert.True(f.FirstColumn);
        Assert.True(f.AnyGear);
        Assert.True(f.AttachmentRow);
        Assert.All(Enumerable.Range(0, 6), i => Assert.True(f.Gear(i)));
        Assert.False(f.Gear(-1));
        Assert.False(f.Gear(6));
    }

    [Fact]
    public void SlotFlags_GearIndex_FollowsTheirOrder()
    {
        Assert.True((None with { Headgear = true }).Gear(0));
        Assert.True((None with { FrontGear = true }).Gear(1));
        Assert.True((None with { BackGear = true }).Gear(2));
        Assert.True((None with { RightShoulderGear = true }).Gear(3));
        Assert.True((None with { LeftShoulderGear = true }).Gear(4));
        Assert.True((None with { WaistGear = true }).Gear(5));
        Assert.False(None.AnyGear);
        Assert.False(None.FirstColumn);
        Assert.False(None.AttachmentRow);
    }
}
