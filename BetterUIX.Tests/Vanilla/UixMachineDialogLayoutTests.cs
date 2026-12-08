using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixMachineDialogLayoutTests
{
    private const float P = UixMachineDialogLayout.Padding;

    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static void AssertAllFinite(UixRect r)
    {
        Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height), r.ToString());
        Assert.True(r.Width >= 0f && r.Height >= 0f, r.ToString());
    }

    /// <summary>The dialog's content area (dialog minus the padding on every side).</summary>
    private static UixRect ContentArea(float width, float height) => new(P, P, width - 2 * P, height - 2 * P);

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchCompactFrameAndVanilla()
    {
        // Compact BetterUIX frame (UixDialogShellLayout): padding 10, content row at 32 (= 10 + 22), inset padding 4.
        Assert.Equal(10f, UixMachineDialogLayout.Padding);
        Assert.Equal(22f, UixMachineDialogLayout.ContentTop);
        Assert.Equal(UixDialogShellLayout.ContentTop, UixMachineDialogLayout.Padding + UixMachineDialogLayout.ContentTop);
        Assert.Equal(51f, UixMachineDialogLayout.Pitch);
        Assert.Equal(4f, UixMachineDialogLayout.InsetPadding);
        Assert.Equal(4, UixMachineDialogLayout.CreatureColumns);
        Assert.Equal(10f, UixMachineDialogLayout.CreatureMargin);
        Assert.Equal(32f, UixMachineDialogLayout.CreatureTop);
        Assert.Equal(153f, UixMachineDialogLayout.OutputSlotX);
        Assert.Equal(60f, UixMachineDialogLayout.ProgressLeft);
        Assert.Equal(141f, UixMachineDialogLayout.ProgressRight);
        Assert.Equal(20f, UixMachineDialogLayout.ProgressHeight);
        Assert.Equal(210f, UixMachineDialogLayout.FirepitContentWidth);
        Assert.Equal(45f, UixMachineDialogLayout.FirepitOutputTextHeight);
        Assert.Equal(67f, UixMachineDialogLayout.FirepitCookingTop); // ContentTop 22 + output text 45 (vanilla 30 + 45)
        Assert.Equal(10f, UixMachineDialogLayout.FirepitCookingGap);
        Assert.Equal(110f, UixMachineDialogLayout.FirepitFuelOffset);
        Assert.Equal(4, UixMachineDialogLayout.FirepitCookingColumns);
        Assert.Equal(8f, UixMachineDialogLayout.ArrowTrackHeight);
        Assert.Equal(16f, UixMachineDialogLayout.ArrowHeadSize);
        Assert.Equal(2f, UixMachineDialogLayout.ArrowHeadGap);
        Assert.Equal(28f, UixMachineDialogLayout.FlameIconSize);
        Assert.Equal(6f, UixMachineDialogLayout.FlameBarHeight);
        Assert.Equal(6f, UixMachineDialogLayout.FlameGap);
        Assert.Equal(4f, UixMachineDialogLayout.FlameBarInset);
    }

    [Fact]
    public void Pitch_IsVanillaSlotSizePlusPadding()
    {
        // Vanilla ElementStdBounds.SlotGrid: cols * (unscaledSlotSize 48 + unscaledSlotPadding 3).
        Assert.Equal(48f + 3f, UixMachineDialogLayout.Pitch);
    }

    // ---------- Creature contents ----------

    [Fact]
    public void CreatureContents_EightSlots_ExactNumbers()
    {
        UixCreatureContentsLayout l = UixMachineDialogLayout.CreatureContents(8);
        Assert.Equal(4, l.Columns);
        Assert.Equal(2, l.Rows);
        AssertRect(new UixRect(14, 36, 204, 102), l.Grid);
        AssertRect(new UixRect(10, 32, 212, 110), l.Inset);
        Assert.Equal(232f, l.Width);
        Assert.Equal(152f, l.Height);
    }

    [Theory]
    //          slots rows
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(8, 2)]
    [InlineData(9, 3)]
    [InlineData(12, 3)]
    [InlineData(16, 4)]
    [InlineData(17, 5)]
    public void CreatureContents_RowsAreCeilOfSlotsOverFour(int slots, int rows)
    {
        UixCreatureContentsLayout l = UixMachineDialogLayout.CreatureContents(slots);
        // Vanilla GuiDialogCreatureContents: rows = (int)Math.Ceiling(inv.Count / 4f).
        Assert.Equal((int)Math.Ceiling(slots / 4f), l.Rows);
        Assert.Equal(rows, l.Rows);
        Assert.Equal(rows * 51f, l.Grid.Height);
        Assert.Equal(4 * 51f, l.Grid.Width);
        Assert.Equal(rows * 51f + 2 * 4f, l.Inset.Height);
        Assert.Equal(32f + l.Inset.Height + 10f, l.Height);
        Assert.Equal(232f, l.Width);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(int.MinValue)]
    public void CreatureContents_ZeroOrNegative_EmptyInset(int slots)
    {
        UixCreatureContentsLayout l = UixMachineDialogLayout.CreatureContents(slots);
        Assert.Equal(0, l.Rows);
        Assert.Equal(4, l.Columns);
        Assert.Equal(8f, l.Inset.Height);
        Assert.Equal(0f, l.Grid.Height);
        Assert.Equal(50f, l.Height);
        Assert.Equal(232f, l.Width);
    }

    [Fact]
    public void CreatureContents_LargeCount_DoesNotOverflow()
    {
        UixCreatureContentsLayout l = UixMachineDialogLayout.CreatureContents(int.MaxValue - 3);
        Assert.True(l.Rows > 0);
        Assert.True(float.IsFinite(l.Height) && l.Height > 0f);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(32)]
    public void CreatureContents_GridInsideInsetByInsetPadding_InsetInsideDialogByMargin(int slots)
    {
        UixCreatureContentsLayout l = UixMachineDialogLayout.CreatureContents(slots);
        AssertRect(l.Inset.Inflate(-UixMachineDialogLayout.InsetPadding), l.Grid);
        Assert.Equal(10f, l.Inset.X);
        Assert.Equal(32f, l.Inset.Y);
        Assert.Equal(l.Width - 10f, l.Inset.Right);
        Assert.Equal(l.Height - 10f, l.Inset.Bottom);
    }

    // ---------- Quern ----------

    [Fact]
    public void Quern_ExactNumbers()
    {
        UixQuernLayout l = UixMachineDialogLayout.Quern();
        Assert.Equal(224f, l.Width);
        Assert.Equal(93f, l.Height);
        AssertRect(new UixRect(10, 32, 51, 51), l.InputSlot);
        AssertRect(new UixRect(163, 32, 51, 51), l.OutputSlot);
        AssertRect(new UixRect(70, 46, 81, 20), l.Progress);
    }

    [Fact]
    public void Quern_SlotsAtVanillaPositions()
    {
        // Vanilla: SlotGrid(None, 0, 30, 1, 1) and SlotGrid(None, 153, 30, 1, 1); here the same relative positions
        // in the compact frame (the row ContentTop below the padded top).
        UixQuernLayout l = UixMachineDialogLayout.Quern();
        Assert.Equal(P + 0f, l.InputSlot.X);
        Assert.Equal(P + UixMachineDialogLayout.ContentTop, l.InputSlot.Y);
        Assert.Equal(P + 153f, l.OutputSlot.X);
        Assert.Equal(P + UixMachineDialogLayout.ContentTop, l.OutputSlot.Y);
    }

    [Fact]
    public void Quern_ProgressBetweenSlots_CentredOnSlot()
    {
        UixQuernLayout l = UixMachineDialogLayout.Quern();
        Assert.True(l.Progress.X > l.InputSlot.Right);
        Assert.True(l.Progress.Right < l.OutputSlot.X);
        // Centre of the 48-px slot (the pitch includes 3 px padding): 32 + 24 = 56.
        Assert.Equal(56f, l.Progress.CenterY);
        Assert.Equal(l.InputSlot.Y + 24f, l.Progress.CenterY);
    }

    [Fact]
    public void Quern_ContentFitsTheSlotRow()
    {
        // No vanilla 200 x 90 symbol area reserve: fit-to-children around the slot row.
        UixQuernLayout l = UixMachineDialogLayout.Quern();
        UixRect content = ContentArea(l.Width, l.Height);
        Assert.True(content.Contains(l.InputSlot));
        Assert.True(content.Contains(l.OutputSlot));
        Assert.True(content.Contains(l.Progress));
        Assert.Equal(l.OutputSlot.Right, content.Right);
        Assert.Equal(l.OutputSlot.Bottom, content.Bottom);
        Assert.Equal(l.InputSlot.Bottom, content.Bottom);
    }

    [Fact]
    public void Quern_IsDeterministic()
    {
        Assert.Equal(UixMachineDialogLayout.Quern(), UixMachineDialogLayout.Quern());
    }

    // ---------- Barrel ----------

    [Fact]
    public void Barrel_ExactNumbers()
    {
        UixBarrelLayout l = UixMachineDialogLayout.Barrel();
        Assert.Equal(340f, l.Width);
        Assert.Equal(242f, l.Height);
        AssertRect(new UixRect(10, 32, 51, 51), l.InputSlot);
        AssertRect(new UixRect(10, 91, 84, 28), l.SealButton);
        AssertRect(new UixRect(110, 32, 40, 200), l.Meter);
        AssertRect(new UixRect(170, 32, 160, 200), l.ContentPanel);
        AssertRect(new UixRect(178, 40, 144, 184), l.ContentText);
    }

    [Fact]
    public void Barrel_MeterAtVanillaPosition()
    {
        // Vanilla fullness meter: ElementBounds.Fixed(100, 30, 40, 200); here x 100 in the compact frame's content row.
        UixBarrelLayout l = UixMachineDialogLayout.Barrel();
        AssertRect(new UixRect(P + 100f, P + UixMachineDialogLayout.ContentTop, 40f, 200f), l.Meter);
        // Seal button 8 below the input slot (vanilla had it at content y 100).
        Assert.Equal(P, l.SealButton.X);
        Assert.Equal(l.InputSlot.Bottom + 8f, l.SealButton.Y);
    }

    [Fact]
    public void Barrel_TextInsidePanelByEight()
    {
        UixBarrelLayout l = UixMachineDialogLayout.Barrel();
        AssertRect(l.ContentPanel.Inflate(-8f), l.ContentText);
        Assert.True(l.ContentPanel.Contains(l.ContentText));
    }

    [Fact]
    public void Barrel_NothingOverlaps()
    {
        UixBarrelLayout l = UixMachineDialogLayout.Barrel();
        UixRect[] rects = { l.InputSlot, l.SealButton, l.Meter, l.ContentPanel };
        for (int i = 0; i < rects.Length; i++)
        {
            for (int j = i + 1; j < rects.Length; j++)
            {
                Assert.False(rects[i].Intersects(rects[j]), $"{rects[i]} overlaps {rects[j]}");
            }
        }
    }

    [Fact]
    public void Barrel_EverythingInsideDialogMinusPadding()
    {
        UixBarrelLayout l = UixMachineDialogLayout.Barrel();
        UixRect content = ContentArea(l.Width, l.Height);
        Assert.True(content.Contains(l.InputSlot));
        Assert.True(content.Contains(l.SealButton));
        Assert.True(content.Contains(l.Meter));
        Assert.True(content.Contains(l.ContentPanel));
        Assert.True(content.Contains(l.ContentText));
        // Fit-to-children: the right-most / bottom-most children touch the content edge.
        Assert.Equal(content.Right, l.ContentPanel.Right);
        Assert.Equal(content.Bottom, Math.Max(l.Meter.Bottom, l.ContentPanel.Bottom));
    }

    // ---------- Firepit ----------

    [Fact]
    public void Firepit_FourSlotsWithContainer_ExactNumbers()
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(4, true);
        Assert.True(l.HasCookingSlots);
        Assert.Equal(4, l.CookingColumns);
        Assert.Equal(1, l.CookingRows);
        AssertRect(new UixRect(10, 77, 204, 51), l.CookingSlots);
        AssertRect(new UixRect(10, 138, 51, 51), l.OreSlot);
        AssertRect(new UixRect(163, 138, 51, 51), l.OutputSlot);
        AssertRect(new UixRect(10, 248, 51, 51), l.FuelSlot);
        AssertRect(new UixRect(70, 152, 81, 20), l.Progress);
        AssertRect(new UixRect(70, 174, 81, 20), l.OreTemperature);
        AssertRect(new UixRect(70, 262, 90, 20), l.FuelTemperature);
        AssertRect(new UixRect(10, 190, 48, 52), l.Flame);
        AssertRect(new UixRect(10, 152, 141, 90), l.Symbols);
        AssertRect(new UixRect(10, 32, 210, 45), l.OutputText);
        Assert.Equal(230f, l.Width);
        Assert.Equal(309f, l.Height);
    }

    [Fact]
    public void Firepit_FourSlotsWithoutContainer_SamePositions_NoCookingSlots()
    {
        UixFirepitLayout withPot = UixMachineDialogLayout.Firepit(4, true);
        UixFirepitLayout withoutPot = UixMachineDialogLayout.Firepit(4, false);
        Assert.False(withoutPot.HasCookingSlots);
        Assert.Equal(withPot with { HasCookingSlots = false }, withoutPot);
    }

    [Fact]
    public void Firepit_ZeroSlots_OreRowAtContentY77()
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(0, true);
        Assert.False(l.HasCookingSlots);
        Assert.Equal(0, l.CookingRows);
        Assert.Equal(0f, l.CookingSlots.Height);
        Assert.Equal(P + 77f, l.OreSlot.Y);
        Assert.Equal(P + 77f, l.OutputSlot.Y);
        Assert.Equal(P + 77f + 110f, l.FuelSlot.Y);
        // No vanilla minimum content height: the window fits the fuel slot (content 77 + 110 + 51 = 238).
        Assert.Equal(258f, l.Height);
        Assert.Equal(230f, l.Width);
    }

    [Fact]
    public void Firepit_EightSlots_TwoRows_EverythingShiftsByOnePitch()
    {
        UixFirepitLayout four = UixMachineDialogLayout.Firepit(4, true);
        UixFirepitLayout eight = UixMachineDialogLayout.Firepit(8, true);
        Assert.Equal(2, eight.CookingRows);
        Assert.Equal(102f, eight.CookingSlots.Height);
        Assert.Equal(360f, eight.Height);
        Assert.Equal(four.Width, eight.Width);
        AssertRect(four.OreSlot.Offset(0, 51), eight.OreSlot);
        AssertRect(four.OutputSlot.Offset(0, 51), eight.OutputSlot);
        AssertRect(four.FuelSlot.Offset(0, 51), eight.FuelSlot);
        AssertRect(four.Progress.Offset(0, 51), eight.Progress);
        AssertRect(four.OreTemperature.Offset(0, 51), eight.OreTemperature);
        AssertRect(four.FuelTemperature.Offset(0, 51), eight.FuelTemperature);
        AssertRect(four.Flame.Offset(0, 51), eight.Flame);
        AssertRect(four.Symbols.Offset(0, 51), eight.Symbols);
        // Above the grid nothing moves.
        AssertRect(four.OutputText, eight.OutputText);
        Assert.Equal(four.CookingSlots.Y, eight.CookingSlots.Y);
    }

    [Fact]
    public void Firepit_SixSlots_SpacingUsesIntegerDivision_VanillaQuirk()
    {
        // Vanilla: SlotGrid(None, 0, 75, 4, num / 4) -> 6 / 4 = 1 row of spacing, although the grid shows 2 rows.
        UixFirepitLayout six = UixMachineDialogLayout.Firepit(6, true);
        UixFirepitLayout four = UixMachineDialogLayout.Firepit(4, true);
        Assert.Equal(2, six.CookingRows);
        Assert.Equal(102f, six.CookingSlots.Height);
        Assert.Equal(four.OreSlot, six.OreSlot);
        Assert.Equal(four.FuelSlot, six.FuelSlot);
        Assert.Equal(four.Height, six.Height);
    }

    [Theory]
    //          slots spacingRows
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(4, 1)]
    [InlineData(7, 1)]
    [InlineData(8, 2)]
    [InlineData(12, 3)]
    public void Firepit_OreRowMatchesVanillaFormula(int slots, int spacingRows)
    {
        // Vanilla: num2 = (75 + (num / 4) * 51 + 10); ore at (0, num2), fuel at (0, 110 + num2), output at (153, num2).
        // The compact frame moves the cooking top from 75 to FirepitCookingTop (67); the rest of the formula is vanilla's.
        double num2 = UixMachineDialogLayout.FirepitCookingTop + (slots / 4) * 51.0 + 10.0;
        Assert.Equal(spacingRows, slots / 4);
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(slots, true);
        Assert.Equal((float)(P + num2), l.OreSlot.Y);
        Assert.Equal((float)(P + num2), l.OutputSlot.Y);
        Assert.Equal((float)(P + 110.0 + num2), l.FuelSlot.Y);
        Assert.Equal(P, l.OreSlot.X);
        Assert.Equal(P, l.FuelSlot.X);
        Assert.Equal(P + 153f, l.OutputSlot.X);
        // Fit-to-children around the fuel slot (no vanilla 250 symbol area reserve).
        Assert.Equal((float)(110.0 + num2 + 51.0) + 2 * P, l.Height);
    }

    [Theory]
    [InlineData(1, true, true)]
    [InlineData(1, false, false)]
    [InlineData(0, true, false)]
    [InlineData(-3, true, false)]
    [InlineData(4, true, true)]
    [InlineData(4, false, false)]
    public void Firepit_HasCookingSlots_NeedsContainerAndSlots(int slots, bool container, bool expected)
    {
        Assert.Equal(expected, UixMachineDialogLayout.Firepit(slots, container).HasCookingSlots);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-4)]
    [InlineData(int.MinValue)]
    public void Firepit_NegativeSlots_AsZero(int slots)
    {
        Assert.Equal(UixMachineDialogLayout.Firepit(0, true), UixMachineDialogLayout.Firepit(slots, true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(12)]
    public void Firepit_FlameBetweenOreAndFuel_SymbolsContainFlameAndProgress(int slots)
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(slots, true);
        Assert.True(l.Flame.Y >= l.OreSlot.Y + 48f, "flame below the 48-px ore slot");
        Assert.True(l.Flame.Bottom <= l.FuelSlot.Y, "flame above the fuel slot");
        Assert.True(l.Symbols.Contains(l.Flame));
        Assert.True(l.Symbols.Contains(l.Progress));
        // Symbols is exactly the union.
        Assert.Equal(Math.Min(l.Flame.X, l.Progress.X), l.Symbols.X);
        Assert.Equal(Math.Min(l.Flame.Y, l.Progress.Y), l.Symbols.Y);
        Assert.Equal(Math.Max(l.Flame.Right, l.Progress.Right), l.Symbols.Right);
        Assert.Equal(Math.Max(l.Flame.Bottom, l.Progress.Bottom), l.Symbols.Bottom);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(8)]
    public void Firepit_ProgressBetweenOreAndOutput_CentredOnSlot(int slots)
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(slots, true);
        Assert.True(l.Progress.X > l.OreSlot.Right);
        Assert.True(l.Progress.Right < l.OutputSlot.X);
        Assert.Equal(l.OreSlot.Y + 24f, l.Progress.CenterY);
        // Ore temperature centred under the arrow; fuel temperature centred on the fuel slot, right of it.
        Assert.Equal(l.Progress.CenterX, l.OreTemperature.CenterX);
        Assert.True(l.OreTemperature.Y >= l.Progress.Bottom);
        Assert.True(l.FuelTemperature.X > l.FuelSlot.Right);
        Assert.Equal(l.FuelSlot.Y + 24f, l.FuelTemperature.CenterY);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(8)]
    public void Firepit_NoOverlaps_AndEverythingInsideContent(int slots)
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(slots, true);
        UixRect content = ContentArea(l.Width, l.Height);
        UixRect[] rects =
        {
            l.OutputText, l.OreSlot, l.OutputSlot, l.FuelSlot, l.Progress, l.OreTemperature, l.FuelTemperature, l.Flame,
        };
        foreach (UixRect r in rects)
        {
            Assert.True(content.Contains(r), $"{r} outside content {content}");
        }
        for (int i = 0; i < rects.Length; i++)
        {
            for (int j = i + 1; j < rects.Length; j++)
            {
                Assert.False(rects[i].Intersects(rects[j]), $"{rects[i]} overlaps {rects[j]}");
            }
        }
        if (l.CookingRows > 0)
        {
            Assert.True(content.Contains(l.CookingSlots));
            Assert.False(l.CookingSlots.Intersects(l.OreSlot));
            Assert.False(l.CookingSlots.Intersects(l.OutputText));
        }
    }

    [Fact]
    public void Firepit_OutputTextAtVanillaPosition()
    {
        // Vanilla: AddDynamicText(..., ElementBounds.Fixed(0, 30, 210, 45), "outputText"); here in the compact frame's content row.
        foreach (int slots in new[] { 0, 4, 8 })
        {
            AssertRect(new UixRect(P, P + UixMachineDialogLayout.ContentTop, 210f, 45f), UixMachineDialogLayout.Firepit(slots, true).OutputText);
        }
    }

    // ---------- ProgressArrow ----------

    [Fact]
    public void ProgressArrow_Standard_ExactNumbers()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(0, 0, 81, 20));
        AssertRect(new UixRect(65, 2, 16, 16), g.Head);
        AssertRect(new UixRect(0, 6, 63, 8), g.Track);
    }

    [Fact]
    public void ProgressArrow_Offset_TranslatesWithRect()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(80, 64, 81, 20));
        AssertRect(new UixRect(145, 66, 16, 16), g.Head);
        AssertRect(new UixRect(80, 70, 63, 8), g.Track);
    }

    [Fact]
    public void ProgressArrow_Height10_HeadShrinks_TrackStays8()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(0, 0, 81, 10));
        AssertRect(new UixRect(71, 0, 10, 10), g.Head);
        AssertRect(new UixRect(0, 1, 69, 8), g.Track);
    }

    [Fact]
    public void ProgressArrow_Height4_TrackShrinksToHeight()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(0, 0, 81, 4));
        AssertRect(new UixRect(77, 0, 4, 4), g.Head);
        AssertRect(new UixRect(0, 0, 75, 4), g.Track);
    }

    [Fact]
    public void ProgressArrow_Height15_OddHead_TrackOneThinner_SharedCentre()
    {
        // Head 15 floor-centred at 0; head - track = 15 - 8 is odd, so the track becomes 7, centred on the head: y = (15 - 7) / 2 = 4.
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(0, 0, 81, 15));
        AssertRect(new UixRect(66, 0, 15, 15), g.Head);
        AssertRect(new UixRect(0, 4, 64, 7), g.Track);
    }

    [Theory]
    [InlineData(10f)]
    [InlineData(11f)]
    [InlineData(12f)]
    [InlineData(13f)]
    [InlineData(14f)]
    [InlineData(15f)]
    [InlineData(16f)]
    [InlineData(17f)]
    [InlineData(18f)]
    [InlineData(19f)]
    [InlineData(20f)]
    public void ProgressArrow_HeadAndTrackShareOneCentreLine_OnWholeUnits(float height)
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(80, 64, 81, height));
        Assert.Equal(g.Head.CenterY, g.Track.CenterY);
        foreach (float v in new[] { g.Head.Y, g.Head.Height, g.Track.Y, g.Track.Height })
        {
            Assert.Equal(MathF.Floor(v), v);
        }
        float head = Math.Min(height, UixMachineDialogLayout.ArrowHeadSize);
        Assert.Equal(head, g.Head.Height);
        Assert.Equal(64f + MathF.Floor((height - head) / 2f), g.Head.Y); // R9 floor centring
        // The track is the 8-unit track, one thinner when head - 8 is odd.
        float expectedTrack = (head - UixMachineDialogLayout.ArrowTrackHeight) % 2f == 0f ? 8f : 7f;
        Assert.Equal(expectedTrack, g.Track.Height);
        Assert.True(g.Track.Y >= g.Head.Y && g.Track.Bottom <= g.Head.Bottom);
    }

    [Fact]
    public void ProgressArrow_NarrowerThanHead_HeadIsWidth_NoTrack()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(0, 0, 5, 20));
        Assert.Equal(5f, g.Head.Width);
        Assert.Equal(5f, g.Head.Height);
        Assert.Equal(0f, g.Head.X);
        // R9 floor centring in whole units: y = floor((20 - 5) / 2) = 7, so the odd head's centre is 9.5 (extra unit below).
        Assert.Equal(7f, g.Head.Y);
        Assert.Equal(9.5f, g.Head.CenterY);
        Assert.Equal(0f, g.Track.Width);
    }

    [Theory]
    [InlineData(0, 0, 81, 20)]
    [InlineData(0, 0, 40, 20)]
    [InlineData(10, 10, 200, 30)]
    [InlineData(0, 0, 17, 16)]
    public void ProgressArrow_TrackAndHeadInsideRect_NoOverlap(float x, float y, float w, float h)
    {
        var rect = new UixRect(x, y, w, h);
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(rect);
        Assert.True(rect.Contains(g.Head));
        Assert.True(rect.Contains(g.Track));
        Assert.False(g.Track.Intersects(g.Head));
        Assert.Equal(rect.Right, g.Head.Right);
        Assert.Equal(rect.CenterY, g.Head.CenterY, 4);
        Assert.Equal(rect.CenterY, g.Track.CenterY, 4);
    }

    [Theory]
    [InlineData(0, 0, -10, 20)]
    [InlineData(0, 0, 81, -5)]
    [InlineData(0, 0, -1, -1)]
    [InlineData(0, 0, 0, 0)]
    [InlineData(float.NaN, 0, 81, 20)]
    [InlineData(0, float.NaN, 81, 20)]
    [InlineData(0, 0, float.NaN, 20)]
    [InlineData(0, 0, 81, float.NaN)]
    [InlineData(float.NaN, float.NaN, float.NaN, float.NaN)]
    [InlineData(float.PositiveInfinity, 0, 81, 20)]
    [InlineData(0, 0, float.PositiveInfinity, float.NegativeInfinity)]
    public void ProgressArrow_DegenerateOrNonFinite_FiniteNoThrow(float x, float y, float w, float h)
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(x, y, w, h));
        AssertAllFinite(g.Head);
        AssertAllFinite(g.Track);
    }

    [Fact]
    public void ProgressArrow_NaN_AllZero()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(float.NaN, float.NaN, float.NaN, float.NaN));
        Assert.Equal(default, g.Head);
        Assert.Equal(default, g.Track);
    }

    [Fact]
    public void ProgressArrow_NegativeSize_ZeroSizes()
    {
        UixProgressArrowGeometry g = UixMachineDialogLayout.ProgressArrow(new UixRect(5, 7, -10, -20));
        Assert.Equal(0f, g.Head.Width);
        Assert.Equal(0f, g.Head.Height);
        Assert.Equal(0f, g.Track.Width);
        Assert.Equal(0f, g.Track.Height);
    }

    // ---------- FlameGauge ----------

    [Fact]
    public void FlameGauge_Standard_ExactNumbers()
    {
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(new UixRect(0, 0, 48, 52));
        Assert.Equal(28f, g.IconSize);
        Assert.Equal(24f, g.IconCenterX);
        Assert.Equal(20f, g.IconCenterY);
        AssertRect(new UixRect(4, 40, 40, 6), g.Bar);
    }

    [Fact]
    public void FlameGauge_FirepitFlameRect_TranslatesWithRect()
    {
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(4, true);
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(l.Flame);
        Assert.Equal(28f, g.IconSize);
        Assert.Equal(l.Flame.X + 24f, g.IconCenterX);
        Assert.Equal(l.Flame.Y + 20f, g.IconCenterY);
        AssertRect(new UixRect(l.Flame.X + 4, l.Flame.Y + 40, 40, 6), g.Bar);
        Assert.True(l.Flame.Contains(g.Bar));
    }

    [Fact]
    public void FlameGauge_Large_IconCappedAtMax_GroupCentred()
    {
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(new UixRect(0, 0, 100, 100));
        Assert.Equal(28f, g.IconSize);
        Assert.Equal(50f, g.IconCenterX);
        // Group 28 + 6 + 6 = 40, top = 30.
        Assert.Equal(44f, g.IconCenterY);
        AssertRect(new UixRect(4, 64, 92, 6), g.Bar);
    }

    [Fact]
    public void FlameGauge_Narrow_IconLimitedByWidth()
    {
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(new UixRect(0, 0, 20, 52));
        Assert.Equal(20f, g.IconSize);
        Assert.Equal(10f, g.IconCenterX);
        Assert.Equal(12f, g.Bar.Width);
    }

    [Fact]
    public void FlameGauge_TinyHeight_NoIcon()
    {
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(new UixRect(0, 0, 48, 10));
        Assert.Equal(0f, g.IconSize);
        AssertAllFinite(g.Bar);
    }

    [Fact]
    public void FlameGauge_TinyHeight_BarStaysInsideRect()
    {
        foreach (float h in new[] { 10f, 3f })
        {
            var rect = new UixRect(0, 0, 48, h);
            Assert.True(rect.Contains(UixMachineDialogLayout.FlameGauge(rect).Bar), $"height {h}");
        }
    }

    [Theory]
    [InlineData(float.NaN, 0, 48, 52)]
    [InlineData(0, float.NaN, 48, 52)]
    [InlineData(0, 0, float.NaN, 52)]
    [InlineData(0, 0, 48, float.NaN)]
    [InlineData(float.NaN, float.NaN, float.NaN, float.NaN)]
    [InlineData(0, 0, float.PositiveInfinity, float.PositiveInfinity)]
    [InlineData(0, 0, -48, -52)]
    [InlineData(0, 0, 0, 0)]
    public void FlameGauge_DegenerateOrNonFinite_FiniteNoThrow(float x, float y, float w, float h)
    {
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(new UixRect(x, y, w, h));
        Assert.True(float.IsFinite(g.IconCenterX));
        Assert.True(float.IsFinite(g.IconCenterY));
        Assert.True(float.IsFinite(g.IconSize) && g.IconSize >= 0f);
        AssertAllFinite(g.Bar);
    }

    [Fact]
    public void FlameGauge_Height13_OneUnitIcon_AllInsideRect()
    {
        // 13 - bar 6 - gap 6 = 1: the smallest height that still gets an icon.
        var rect = new UixRect(0, 0, 48, 13);
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(rect);
        Assert.Equal(1f, g.IconSize);
        Assert.True(rect.Contains(g.Bar), g.Bar.ToString());
        Assert.InRange(g.IconCenterY - g.IconSize / 2f, rect.Y, rect.Bottom);
        Assert.InRange(g.IconCenterY + g.IconSize / 2f, rect.Y, g.Bar.Y);
    }

    [Theory]
    [InlineData(12f, 6f, 3f)]  // no icon, full bar centred
    [InlineData(6f, 6f, 0f)]
    [InlineData(1f, 1f, 0f)]
    [InlineData(0f, 0f, 0f)]
    public void FlameGauge_NoIcon_BarClampedAndCentred(float height, float barHeight, float barY)
    {
        var rect = new UixRect(0, 0, 48, height);
        UixFlameGaugeGeometry g = UixMachineDialogLayout.FlameGauge(rect);
        Assert.Equal(0f, g.IconSize);
        Assert.Equal(barHeight, g.Bar.Height, 4);
        Assert.Equal(barY, g.Bar.Y, 4);
        Assert.True(rect.Contains(g.Bar), g.Bar.ToString());
    }

    // ---------- MaxSlotCount clamping ----------

    [Fact]
    public void MaxSlotCount_Is4096()
    {
        Assert.Equal(4096, UixMachineDialogLayout.MaxSlotCount);
    }

    [Theory]
    [InlineData(int.MaxValue)]
    [InlineData(int.MaxValue - 3)]
    [InlineData(4097)]
    [InlineData(1_000_000)]
    public void CreatureContents_AboveMax_SameAsMax(int slots)
    {
        UixCreatureContentsLayout max = UixMachineDialogLayout.CreatureContents(UixMachineDialogLayout.MaxSlotCount);
        Assert.Equal(max, UixMachineDialogLayout.CreatureContents(slots));
        Assert.Equal(1024, max.Rows);
        Assert.Equal(4, max.Columns);
        Assert.Equal(1024 * 51f, max.Grid.Height);
        Assert.True(float.IsFinite(max.Width) && float.IsFinite(max.Height));
    }

    [Fact]
    public void CreatureContents_JustBelowMax_NotClamped()
    {
        Assert.Equal(1024, UixMachineDialogLayout.CreatureContents(4093).Rows);
        Assert.Equal(1023, UixMachineDialogLayout.CreatureContents(4092).Rows);
    }

    [Theory]
    [InlineData(int.MaxValue, true)]
    [InlineData(int.MaxValue, false)]
    [InlineData(4097, true)]
    [InlineData(int.MaxValue - 3, true)]
    public void Firepit_AboveMax_SameAsMax_FiniteNoOverflow(int slots, bool container)
    {
        UixFirepitLayout max = UixMachineDialogLayout.Firepit(UixMachineDialogLayout.MaxSlotCount, container);
        UixFirepitLayout l = UixMachineDialogLayout.Firepit(slots, container);
        Assert.Equal(max, l);
        Assert.Equal(1024, l.CookingRows);
        Assert.Equal(container, l.HasCookingSlots);
        Assert.True(float.IsFinite(l.Width) && float.IsFinite(l.Height) && l.Height > 0f);
        foreach (UixRect r in new[] { l.CookingSlots, l.OreSlot, l.FuelSlot, l.OutputSlot, l.OutputText, l.OreTemperature, l.FuelTemperature, l.Symbols, l.Flame })
        {
            AssertAllFinite(r);
        }
    }

    // ---------- ToRender ----------

    [Fact]
    public void ToRender_OriginPlusRectTimesScale()
    {
        UixRect r = UixMachineDialogLayout.ToRender(new UixRect(10, 20, 30, 40), 100, 200, 2f);
        AssertRect(new UixRect(120, 240, 60, 80), r);
    }

    [Fact]
    public void ToRender_ScaleOne_IsTranslation()
    {
        var rect = new UixRect(10, 20, 30, 40);
        AssertRect(rect.Offset(5, 6), UixMachineDialogLayout.ToRender(rect, 5, 6, 1f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-0.5f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ToRender_BadScale_CountsAsOne(float scale)
    {
        var rect = new UixRect(10, 20, 30, 40);
        AssertRect(UixMachineDialogLayout.ToRender(rect, 7, 9, 1f), UixMachineDialogLayout.ToRender(rect, 7, 9, scale));
    }

    [Fact]
    public void ToRender_FractionalScale()
    {
        UixRect r = UixMachineDialogLayout.ToRender(new UixRect(80, 64, 81, 20), 0, 0, 1.5f);
        AssertRect(new UixRect(120, 96, 121.5f, 30), r);
    }
}

public class UixMachineGaugesTests
{
    private static readonly Func<float, float> Linear = static t => t;

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(0.25f, UixMachineGauges.JumpThreshold);
        Assert.Equal(0.5f, UixMachineGauges.SmoothSeconds);
        Assert.Equal(2, UixMachineGauges.FirepitOutputTextMaxLines);
        Assert.Equal(0.65, UixMachineGauges.FirepitOutputTextLift);
    }

    // ---------- Fraction ----------

    [Theory]
    [InlineData(5f, 10f, 0.5f)]
    [InlineData(0f, 10f, 0f)]
    [InlineData(10f, 10f, 1f)]
    [InlineData(2.5f, 10f, 0.25f)]
    [InlineData(15f, 10f, 1f)]
    [InlineData(-1f, 10f, 0f)]
    [InlineData(5f, 0f, 0f)]
    [InlineData(5f, -10f, 0f)]
    [InlineData(5f, float.NaN, 0f)]
    [InlineData(5f, float.PositiveInfinity, 0f)]
    [InlineData(5f, float.NegativeInfinity, 0f)]
    [InlineData(float.NaN, 10f, 0f)]
    [InlineData(float.PositiveInfinity, 10f, 0f)]
    [InlineData(float.NegativeInfinity, 10f, 0f)]
    [InlineData(5f, float.Epsilon, 1f)]
    [InlineData(float.MaxValue, 1e-30f, 1f)]
    public void Fraction_ClampedAndSafe(float value, float max, float expected)
    {
        float f = UixMachineGauges.Fraction(value, max);
        Assert.Equal(expected, f, 5);
        Assert.InRange(f, 0f, 1f);
    }

    [Fact]
    public void Fraction_MatchesVanillaQuernFormula_InRange()
    {
        // Vanilla quern: num2 = inputGrindTime / maxGrindTime (unclamped); ours clamps it.
        for (float t = 0f; t <= 4f; t += 0.25f)
        {
            Assert.Equal(t / 4f, UixMachineGauges.Fraction(t, 4f), 6);
        }
    }

    // ---------- LiquidCapacity ----------

    [Theory]
    [InlineData(50, null, 50)]
    [InlineData(50, 100, 100)]
    [InlineData(50, 10, 50)]
    [InlineData(50, 0, 50)]
    [InlineData(50, -5, 50)]
    [InlineData(-5, null, 0)]
    [InlineData(-5, 10, 10)]
    [InlineData(-5, -10, 0)]
    [InlineData(0, null, 0)]
    [InlineData(int.MinValue, null, 0)]
    public void LiquidCapacity_VanillaMaxWithMaxStack(int barrel, int? maxStack, int expected)
    {
        Assert.Equal(expected, UixMachineGauges.LiquidCapacity(barrel, maxStack));
    }

    // ---------- LiquidFraction ----------

    [Theory]
    [InlineData(2500, 100f, 50, 0.5f)]
    [InlineData(5000, 100f, 50, 1f)]
    [InlineData(10000, 100f, 50, 1f)]
    [InlineData(25, 1f, 50, 0.5f)]
    [InlineData(1, 100f, 50, 0.0002f)]
    [InlineData(0, 100f, 50, 0f)]
    [InlineData(-100, 100f, 50, 0f)]
    [InlineData(2500, 100f, 0, 0f)]
    [InlineData(2500, 100f, -50, 0f)]
    [InlineData(2500, 0f, 50, 0f)]
    [InlineData(2500, -100f, 50, 0f)]
    [InlineData(2500, float.NaN, 50, 0f)]
    [InlineData(2500, float.PositiveInfinity, 50, 0f)]
    public void LiquidFraction_VanillaFormula_ClampedAndSafe(int stack, float ipl, int capacity, float expected)
    {
        float f = UixMachineGauges.LiquidFraction(stack, ipl, capacity);
        Assert.Equal(expected, f, 5);
        Assert.InRange(f, 0f, 1f);
    }

    [Fact]
    public void LiquidFraction_MatchesVanillaFullnessMeter()
    {
        // Vanilla fullnessMeterDraw: num3 = stackSize / itemsPerLitre / max(capacityLitres, maxStackSize).
        int capacity = UixMachineGauges.LiquidCapacity(50, 0);
        for (int stack = 0; stack <= 5000; stack += 250)
        {
            float vanilla = (float)stack / 100f / capacity;
            Assert.Equal(vanilla, UixMachineGauges.LiquidFraction(stack, 100f, capacity), 6);
        }
    }

    [Fact]
    public void LiquidFraction_PositiveOverflow_IsFull()
    {
        Assert.Equal(1f, UixMachineGauges.LiquidFraction(1000, 1e-40f, 1));
    }

    [Fact]
    public void LiquidFraction_SmallestPositiveItemsPerLitre_IsFull()
    {
        Assert.Equal(1f, UixMachineGauges.LiquidFraction(1, 1e-45f, 1));
        Assert.Equal(1f, UixMachineGauges.LiquidFraction(int.MaxValue, float.Epsilon, int.MaxValue));
    }

    // ---------- FillTop ----------

    [Theory]
    [InlineData(0.25f, 200f, 150f)]
    [InlineData(0f, 200f, 200f)]
    [InlineData(1f, 200f, 0f)]
    [InlineData(0.5f, 200f, 100f)]
    [InlineData(-1f, 200f, 200f)]
    [InlineData(2f, 200f, 0f)]
    [InlineData(float.NaN, 200f, 200f)]
    [InlineData(float.PositiveInfinity, 200f, 200f)]
    [InlineData(0.5f, -200f, 0f)]
    [InlineData(0.5f, float.NaN, 0f)]
    [InlineData(0.5f, float.PositiveInfinity, 0f)]
    [InlineData(0.5f, 0f, 0f)]
    public void FillTop_VanillaFormula_ClampedAndSafe(float fraction, float height, float expected)
    {
        Assert.Equal(expected, UixMachineGauges.FillTop(fraction, height), 4);
    }

    // ---------- IsJump ----------

    [Theory]
    [InlineData(0.1f, 0.3f, false)]
    [InlineData(0.1f, 0.5f, true)]
    [InlineData(0.5f, 0.1f, true)]
    [InlineData(0.3f, 0.1f, false)]
    [InlineData(0f, 0.25f, false)]
    [InlineData(0f, 0.26f, true)]
    [InlineData(1f, 0f, true)]
    [InlineData(0.4f, 0.4f, false)]
    [InlineData(float.NaN, 0.5f, true)]
    [InlineData(0.5f, float.NaN, true)]
    [InlineData(float.PositiveInfinity, 0.5f, true)]
    [InlineData(0.5f, float.NegativeInfinity, true)]
    public void IsJump_DefaultThreshold(float from, float to, bool expected)
    {
        Assert.Equal(expected, UixMachineGauges.IsJump(from, to));
    }

    [Fact]
    public void IsJump_CustomThreshold()
    {
        Assert.True(UixMachineGauges.IsJump(0.1f, 0.3f, 0.1f));
        Assert.False(UixMachineGauges.IsJump(0.1f, 0.5f, 0.5f));
        Assert.True(UixMachineGauges.IsJump(0f, 0.01f, 0f));
        Assert.False(UixMachineGauges.IsJump(0.2f, 0.2f, 0f));
    }

    // ---------- Animation (the gauge sample policy: snap on jump, else linear over SmoothSeconds) ----------

    /// <summary>Same policy as the mod's gauge sampler: first sample or a jump snaps, otherwise animate linearly.</summary>
    private static void Sample(AnimatedValue<float> value, ref bool sampled, float target)
    {
        if (!sampled || UixMachineGauges.IsJump(value.Value, target))
        {
            value.SnapTo(target);
            sampled = true;
        }
        else
        {
            value.AnimateTo(target, UixMachineGauges.SmoothSeconds, Linear);
        }
    }

    [Fact]
    public void Animation_SmallStep_LinearOverHalfSecond()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        bool sampled = false;
        Sample(v, ref sampled, 0.1f);
        Assert.Equal(0.1f, v.Value, 5); // first sample snaps
        Sample(v, ref sampled, 0.3f);
        Assert.True(v.IsAnimating);
        Assert.Equal(0.1f, v.Value, 5);
        v.Update(0.125f);
        Assert.Equal(0.15f, v.Value, 5);
        v.Update(0.125f);
        Assert.Equal(0.2f, v.Value, 5);
        v.Update(0.125f);
        Assert.Equal(0.25f, v.Value, 5);
        v.Update(0.125f);
        Assert.Equal(0.3f, v.Value, 5);
        Assert.False(v.IsAnimating);
        v.Update(1f);
        Assert.Equal(0.3f, v.Value, 5);
    }

    [Fact]
    public void Animation_ReachesTargetExactlyAfterSmoothSeconds()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        bool sampled = true;
        Sample(v, ref sampled, 0.2f);
        v.Update(UixMachineGauges.SmoothSeconds - 0.01f);
        Assert.True(v.IsAnimating);
        Assert.True(v.Value < 0.2f);
        v.Update(0.01f);
        Assert.Equal(0.2f, v.Value);
        Assert.False(v.IsAnimating);
    }

    [Fact]
    public void Animation_Jump_Snaps()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        bool sampled = true;
        Sample(v, ref sampled, 0.9f);
        Assert.Equal(0.9f, v.Value);
        Assert.False(v.IsAnimating);
        // Reset to 0 on a new item: snaps back.
        Sample(v, ref sampled, 0f);
        Assert.Equal(0f, v.Value);
    }

    [Fact]
    public void Animation_RetargetMidFlight_StartsFromCurrentValue()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        bool sampled = true;
        Sample(v, ref sampled, 0.2f);
        v.Update(0.25f); // 0.1
        Sample(v, ref sampled, 0.3f); // |0.3 - 0.1| = 0.2 -> animate from 0.1
        Assert.Equal(0.1f, v.Value, 5);
        v.Update(0.25f);
        Assert.Equal(0.2f, v.Value, 5);
        v.Update(0.25f);
        Assert.Equal(0.3f, v.Value, 5);
    }

    [Fact]
    public void Animation_VanillaCadence_SteadyProgressFollowsWithOneSampleLag()
    {
        // A quern grinding 4 s, vanilla redraw every 0.5 s -> +0.125 per sample, each animated over 0.5 s.
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        bool sampled = false;
        Sample(v, ref sampled, 0f);
        for (int i = 1; i <= 8; i++)
        {
            float target = UixMachineGauges.Fraction(i * 0.5f, 4f);
            Sample(v, ref sampled, target);
            Assert.True(v.IsAnimating, $"sample {i}");
            for (int f = 0; f < 30; f++)
            {
                v.Update(0.5f / 30f);
            }
            Assert.Equal(target, v.Value, 4);
        }
        Assert.Equal(1f, v.Value, 4);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-1f)]
    [InlineData(0f)]
    public void Animation_BadDelta_DoesNotAdvance(float delta)
    {
        AnimatedValue<float> v = AnimatedValue.Float(0f);
        bool sampled = true;
        Sample(v, ref sampled, 0.2f);
        v.Update(delta);
        Assert.Equal(0f, v.Value, 5);
        Assert.True(v.IsAnimating);
    }

    [Fact]
    public void Animation_NonFiniteSample_Snaps()
    {
        AnimatedValue<float> v = AnimatedValue.Float(0.5f);
        bool sampled = true;
        Sample(v, ref sampled, float.NaN);
        Assert.False(v.IsAnimating);
    }

    // ---------- Firepit output text ----------

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(10, true)]
    [InlineData(-1, false)]
    public void FirepitOutputTextShrinks_MoreThanTwoLines(int lines, bool expected)
    {
        // Vanilla: if (dynamicText.QuantityTextLines > 2) shrink + lift.
        Assert.Equal(expected, UixMachineGauges.FirepitOutputTextShrinks(lines));
    }

    [Theory]
    [InlineData(3, 20.0, -13.0)]
    [InlineData(5, 10.0, -6.5)]
    [InlineData(2, 20.0, 0.0)]
    [InlineData(0, 20.0, 0.0)]
    [InlineData(3, 0.0, 0.0)]
    [InlineData(3, double.NaN, 0.0)]
    [InlineData(3, double.PositiveInfinity, 0.0)]
    [InlineData(3, double.NegativeInfinity, 0.0)]
    public void FirepitOutputTextOffsetY_VanillaLift(int lines, double fontHeight, double expected)
    {
        Assert.Equal(expected, UixMachineGauges.FirepitOutputTextOffsetY(lines, fontHeight), 9);
    }

    [Fact]
    public void FirepitOutputTextOffsetY_MatchesVanillaFormula()
    {
        // Vanilla: fixedOffsetY = -fontExtentsHeight / GUIScale * 0.65.
        const double extents = 27.0;
        const double guiScale = 1.5;
        Assert.Equal(-extents / guiScale * 0.65, UixMachineGauges.FirepitOutputTextOffsetY(3, extents / guiScale), 9);
    }
}
