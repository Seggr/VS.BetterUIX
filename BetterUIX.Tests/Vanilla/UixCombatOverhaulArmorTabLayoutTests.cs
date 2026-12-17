using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixCombatOverhaulArmorTabLayout"/>: BetterUIX's native version of Overhaul lib legacy compat 1.2.18's Armor tab. The panel is
/// exactly the given width (the character window's content), so the tab NEVER scrolls sideways (user requirement: no horizontal scrollbar on
/// the Armor tab); every element stays inside the panel's inner right edge, narrow widths take room from the mode button (header) and the
/// zone label column (body) first; the 487 high content scrolls vertically in the tab viewport.
/// </summary>
public class UixCombatOverhaulArmorTabLayoutTests
{
    private const float Pitch = UixSlotGridDialogLayout.Pitch; // 51

    /// <summary>Typical measures: "Attack tier" 70, widest mode button 130, widest zone label / "Body parts" 72 (MinWidth 394).</summary>
    private static readonly UixCombatOverhaulArmorMeasures M = new(70f, 130f, 72f);

    /// <summary>Wide header measures (a long translation): tier label 120, mode button 220, labels 50 (MinWidth 474, header-limited).</summary>
    private static readonly UixCombatOverhaulArmorMeasures Wide = new(120f, 220f, 50f);

    private static UixCharacterDialogGeometry CoWindow()
        => UixCombatOverhaulTabLayout.Window(UixCharacterDialogLayout.TabStripHeight, true, UixCombatOverhaulSlotFlags.All).Window;

    private static UixCharacterDialogGeometry PlainWindow(bool showArmor = true)
        => UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, showArmor);

    /// <summary>Every element rect of the tab (slot cells pitch-sized), with a name for messages.</summary>
    private static IEnumerable<(string Name, UixRect Rect)> AllRects(UixCombatOverhaulArmorTabGeometry t)
    {
        yield return ("TierLabel", t.TierLabel);
        yield return ("TierSlider", t.TierSlider);
        yield return ("ModeButton", t.ModeButton);
        yield return ("BodyPartsLegend", t.BodyPartsLegend);
        yield return ("LayersLegend", t.LayersLegend);
        for (int i = 0; i < t.DamageLegends.Length; i++)
        {
            yield return ($"DamageLegends[{i}]", t.DamageLegends[i]);
        }
        yield return ("DamageLegendSpan", t.DamageLegendSpan);
        for (int i = 0; i < t.ZoneLabels.Length; i++)
        {
            yield return ($"ZoneLabels[{i}]", t.ZoneLabels[i]);
        }
        for (int i = 0; i < t.Slots.Length; i++)
        {
            yield return ($"Slots[{i}]", t.Slots[i]);
        }
        for (int i = 0; i < t.Stats.Length; i++)
        {
            yield return ($"Stats[{i}]", t.Stats[i]);
        }
    }

    private static void AssertInsidePanelHorizontally(UixCombatOverhaulArmorTabGeometry t)
    {
        float innerLeft = t.Panel.X + UixCombatOverhaulArmorTabLayout.EdgeGap;
        float innerRight = t.Panel.Right - UixCombatOverhaulArmorTabLayout.EdgeGap;
        foreach ((string name, UixRect r) in AllRects(t))
        {
            Assert.True(r.Width >= 0f, $"{name} has a negative width: {r}");
            Assert.True(r.X >= innerLeft, $"{name} starts left of the inner left edge {innerLeft}: {r} (panel {t.Panel})");
            Assert.True(r.Right <= innerRight, $"{name} reaches past the inner right edge {innerRight}: {r} (panel {t.Panel})");
        }
    }

    // ---------- Constants and sizes ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixCombatOverhaulArmorTabLayout.EdgeGap);
        Assert.Equal(10f, UixCombatOverhaulArmorTabLayout.ColumnGap);
        Assert.Equal(10f, UixCombatOverhaulArmorTabLayout.RowGap);
        Assert.Equal(4f, UixCombatOverhaulArmorTabLayout.LegendGap);
        Assert.Equal(28f, UixCombatOverhaulArmorTabLayout.HeaderHeight);
        Assert.Equal(20f, UixCombatOverhaulArmorTabLayout.TextHeight);
        Assert.Equal(8f, UixCombatOverhaulArmorTabLayout.TierLabelGap);
        Assert.Equal(24f, UixCombatOverhaulArmorTabLayout.TierValueWidth);
        Assert.Equal(96f, UixCombatOverhaulArmorTabLayout.MinSliderWidth);
        Assert.Equal(48f, UixCombatOverhaulArmorTabLayout.MinLabelColumnWidth);
        Assert.Equal(44f, UixCombatOverhaulArmorTabLayout.MinStatWidth);
        Assert.Equal(UixGapRoles.CompactSection, UixCombatOverhaulArmorTabLayout.EdgeGap);
        Assert.Equal(UixGapRoles.CompactColumn, UixCombatOverhaulArmorTabLayout.ColumnGap);
        Assert.Equal(UixGapRoles.CompactSection, UixCombatOverhaulArmorTabLayout.RowGap);
        Assert.Equal(UixGapRoles.SwitchLabel, UixCombatOverhaulArmorTabLayout.TierLabelGap);
    }

    [Fact]
    public void Sizes_Slots150_Rows405_Content487()
    {
        Assert.Equal(150f, UixCombatOverhaulArmorTabLayout.SlotsWidth());
        Assert.Equal(3 * Pitch - UixSlotGridDialogLayout.SlotPadding, UixCombatOverhaulArmorTabLayout.SlotsWidth());
        Assert.Equal(405f, UixCombatOverhaulArmorTabLayout.RowsHeight());
        Assert.Equal(8 * Pitch - UixSlotGridDialogLayout.SlotPadding, UixCombatOverhaulArmorTabLayout.RowsHeight());
        Assert.Equal(487f, UixCombatOverhaulArmorTabLayout.ContentHeight());
        Assert.Equal(10f + 28f + 10f + 20f + 4f + 405f + 10f, UixCombatOverhaulArmorTabLayout.ContentHeight());
    }

    [Fact]
    public void MinWidth_BodyLimited_394()
    {
        // Body: label 72 + 10 + slots 150 + 10 + 3 x 44 = 374; header: 70 + 8 + 96 + 10 + 130 = 314; plus 2 x 10.
        Assert.Equal(394f, UixCombatOverhaulArmorTabLayout.MinWidth(M));
    }

    [Fact]
    public void MinWidth_HeaderLimited_474()
    {
        // Header: 120 + 8 + 96 + 10 + 220 = 454 > body: label 50 + 10 + 150 + 10 + 3 x 44 = 352; plus 2 x 10.
        Assert.Equal(474f, UixCombatOverhaulArmorTabLayout.MinWidth(Wide));
    }

    [Fact]
    public void MinWidth_RoundsMeasuresUp_LabelAtLeast48()
    {
        Assert.Equal(UixCombatOverhaulArmorTabLayout.MinWidth(new UixCombatOverhaulArmorMeasures(70f, 130f, 72f)),
            UixCombatOverhaulArmorTabLayout.MinWidth(new UixCombatOverhaulArmorMeasures(69.2f, 129.01f, 71.5f)));
        // Labels narrower than 48 (and garbage measures) count as the 48 minimum: 48 + 10 + 150 + 10 + 132 + 20 = 370.
        Assert.Equal(370f, UixCombatOverhaulArmorTabLayout.MinWidth(new UixCombatOverhaulArmorMeasures(10f, 10f, 20f)));
        Assert.Equal(370f, UixCombatOverhaulArmorTabLayout.MinWidth(new UixCombatOverhaulArmorMeasures(float.NaN, float.PositiveInfinity, -5f)));
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorTabLayout.MinWidth(null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, null!));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorTabLayout.InViewport(null!, M));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorTabLayout.InViewport(CoWindow(), null!));
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, M);
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorTabLayout.ScrollContentHeight(null!, t));
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorTabLayout.ScrollContentHeight(CoWindow(), null!));
    }

    // ---------- Compute at the Combat Overhaul window width (442) ----------

    [Fact]
    public void At442_Header_LabelSliderButton()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, M);
        Assert.Equal(new UixRect(10, 14, 70, 20), t.TierLabel);
        Assert.Equal(new UixRect(88, 14, 204, UixFormMetrics.SliderHeight), t.TierSlider);
        Assert.Equal(new UixRect(302, 10, 130, 28), t.ModeButton);
        Assert.Equal(8f, t.TierSlider.X - t.TierLabel.Right);  // tier label gap
        Assert.Equal(10f, t.ModeButton.X - t.TierSlider.Right); // column gap
        Assert.Equal(t.Panel.Right - 10f, t.ModeButton.Right);  // on the inner right edge
        Assert.True(t.Fits);
    }

    [Fact]
    public void At442_Legends_OverTheirColumns()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, M);
        Assert.Equal(new UixRect(10, 48, 72, 20), t.BodyPartsLegend);
        Assert.Equal(new UixRect(92, 48, 150, 20), t.LayersLegend);
        Assert.Equal(3, t.DamageLegends.Length);
        Assert.Equal(new UixRect(252, 48, 60, 20), t.DamageLegends[0]);
        Assert.Equal(new UixRect(312, 48, 60, 20), t.DamageLegends[1]);
        Assert.Equal(new UixRect(372, 48, 60, 20), t.DamageLegends[2]);
        Assert.Equal(new UixRect(252, 48, 180, 20), t.DamageLegendSpan);
        Assert.Equal(60f, t.StatColumnWidth);
        Assert.Equal(10f, t.BodyPartsLegend.Y - (t.ModeButton.Bottom)); // row gap under the header
    }

    [Fact]
    public void At442_ZoneRows_LabelSlotsStats()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, M);
        Assert.Equal(8, t.ZoneLabels.Length);
        Assert.Equal(24, t.Slots.Length);
        Assert.Equal(24, t.Stats.Length);
        for (int zone = 0; zone < 8; zone++)
        {
            float rowY = 72 + zone * Pitch; // legend 48 + 20 + legend gap 4
            Assert.Equal(new UixRect(10, rowY + 14, 72, 20), t.ZoneLabels[zone]);
            for (int c = 0; c < 3; c++)
            {
                Assert.Equal(new UixRect(92 + c * Pitch, rowY, Pitch, Pitch), t.Slot(zone, c));
                Assert.Equal(t.Slots[zone * 3 + c], t.Slot(zone, c));
                Assert.Equal(new UixRect(252 + c * 60, rowY + 14, 60, 20), t.Stat(zone, c));
                Assert.Equal(t.Stats[zone * 3 + c], t.Stat(zone, c));
            }
        }
        // Text boxes centred on the 48 px slot frame; the last slot frame ends on the inner bottom edge of the 487 panel.
        Assert.Equal(t.Slot(0, 0).Y + (48 - 20) / 2f, t.ZoneLabels[0].Y);
        Assert.Equal(t.Panel.Bottom - 10f, t.Slot(7, 0).Y + 48f);
        Assert.Equal(4f, t.Slot(0, 0).Y - t.LayersLegend.Bottom);
    }

    [Fact]
    public void At442_ColumnGaps10_StatsShareTheRestEqually()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, M);
        Assert.Equal(10f, t.Slot(0, 0).X - t.ZoneLabels[0].Right);
        Assert.Equal(10f, t.Stat(0, 0).X - (t.Slot(0, 0).X + UixCombatOverhaulArmorTabLayout.SlotsWidth()));
        Assert.Equal(t.Panel.Right - 10f, t.Stat(0, 2).Right);
        Assert.All(Enumerable.Range(0, 3), c => Assert.Equal(t.StatColumnWidth, t.Stat(3, c).Width));
    }

    [Fact]
    public void Panel_ExactlyTheWidth_AtLeastTheContentHeight()
    {
        Assert.Equal(new UixRect(0, 0, 442, 487), UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, M).Panel);
        Assert.Equal(new UixRect(0, 0, 442, 487), UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 381, M).Panel);
        Assert.Equal(new UixRect(0, 0, 442, 600), UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 600, M).Panel);
        Assert.Equal(new UixRect(0, 0, 442, 501), UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 500.2f, M).Panel); // whole units up
        Assert.Equal(new UixRect(0, 0, 442, 487), UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442.9f, -5f, M).Panel); // width down
        Assert.Equal(487f, UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, float.NaN, M).Panel.Height);
        Assert.Equal(487f, UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, float.PositiveInfinity, M).Panel.Height);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-10f)]
    [InlineData(0f)]
    public void Width_NonFiniteOrNonPositive_ZeroWidePanel_NoThrow(float width)
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, width, 0, M);
        Assert.Equal(0f, t.Panel.Width);
        Assert.False(t.Fits);
        Assert.True(t.StatColumnWidth >= 0f);
        Assert.All(AllRects(t), e => Assert.True(e.Rect.Width >= 0f, e.Name));
    }

    [Fact]
    public void Compute_IsTranslationInvariant()
    {
        UixCombatOverhaulArmorTabGeometry a = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 381, M);
        UixCombatOverhaulArmorTabGeometry b = UixCombatOverhaulArmorTabLayout.Compute(10, 65, 442, 381, M);
        Assert.Equal(a.Panel.Offset(10, 65), b.Panel);
        Assert.Equal(a.StatColumnWidth, b.StatColumnWidth);
        Assert.Equal(a.Fits, b.Fits);
        Assert.Equal(AllRects(a).Select(e => e.Rect.Offset(10, 65)), AllRects(b).Select(e => e.Rect));
    }

    // ---------- Narrow widths ----------

    [Fact]
    public void Fits_FromMinWidthOn()
    {
        float min = UixCombatOverhaulArmorTabLayout.MinWidth(M);
        Assert.True(UixCombatOverhaulArmorTabLayout.Compute(0, 0, min, 0, M).Fits);
        Assert.True(UixCombatOverhaulArmorTabLayout.Compute(0, 0, min + 50, 0, M).Fits);
        Assert.False(UixCombatOverhaulArmorTabLayout.Compute(0, 0, min - 1, 0, M).Fits);
        UixCombatOverhaulArmorTabGeometry atMin = UixCombatOverhaulArmorTabLayout.Compute(0, 0, min, 0, M);
        Assert.Equal(UixCombatOverhaulArmorTabLayout.MinStatWidth, atMin.StatColumnWidth);
        Assert.Equal(72f, atMin.ZoneLabels[0].Width);

        float wideMin = UixCombatOverhaulArmorTabLayout.MinWidth(Wide);
        Assert.True(UixCombatOverhaulArmorTabLayout.Compute(0, 0, wideMin, 0, Wide).Fits);
        Assert.False(UixCombatOverhaulArmorTabLayout.Compute(0, 0, wideMin - 1, 0, Wide).Fits);
    }

    [Fact]
    public void Narrow_StatsTakeRoomFromTheLabelColumnFirst()
    {
        // 380: stats would be 39 wide with the 72 label column; the label gives up 15 (57) so the stats get their 44.
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 380, 0, M);
        Assert.Equal(57f, t.ZoneLabels[0].Width);
        Assert.Equal(57f, t.BodyPartsLegend.Width);
        Assert.Equal(44f, t.StatColumnWidth);
        Assert.False(t.Fits);
        Assert.Equal(10f + 57f + 10f, t.Slot(0, 0).X);
        // The header still fits whole (only the body is short).
        Assert.Equal(130f, t.ModeButton.Width);
        Assert.True(t.TierSlider.Width >= UixCombatOverhaulArmorTabLayout.MinSliderWidth);
    }

    [Fact]
    public void Narrow_LabelColumnStopsAt48_StatsShrinkBelowTheMinimum()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 300, 0, M);
        Assert.Equal(48f, t.ZoneLabels[0].Width);
        Assert.Equal(20f, t.StatColumnWidth); // floor((280 - 218) / 3)
        Assert.False(t.Fits);
    }

    [Fact]
    public void Narrow_ButtonGivesUpRoomBeforeTheSlider()
    {
        // 300: slider would be 62 < 96, so the button shrinks by 34 (96) and the slider keeps its minimum.
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 300, 0, M);
        Assert.Equal(96f, t.ModeButton.Width);
        Assert.Equal(96f, t.TierSlider.Width);
        Assert.Equal(t.Panel.Right - 10f, t.ModeButton.Right);
        Assert.Equal(10f, t.ModeButton.X - t.TierSlider.Right);
        Assert.Equal(70f, t.TierLabel.Width);
    }

    [Fact]
    public void HeaderLimited_At442_ButtonShrinks_SliderKeepsItsMinimum()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 442, 0, Wide);
        Assert.Equal(188f, t.ModeButton.Width);   // 220 - (96 - 64)
        Assert.Equal(96f, t.TierSlider.Width);
        Assert.Equal(120f, t.TierLabel.Width);
        Assert.False(t.Fits);                     // the button lost room
        Assert.Equal(50f, t.ZoneLabels[0].Width); // the body is not affected (its measured label column)
        AssertInsidePanelHorizontally(t);
    }

    [Fact]
    public void VeryNarrow_ButtonDownToZero_NeverNegative()
    {
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(0, 0, 238, 0, Wide);
        Assert.Equal(0f, t.ModeButton.Width);
        Assert.True(t.TierSlider.Width >= 0f);
        Assert.False(t.Fits);
        AssertInsidePanelHorizontally(t);
    }

    /// <summary>
    /// The no-horizontal-scrollbar guarantee: from the narrowest width the 3 slot columns fit with the 48 label column (238) up, nothing
    /// reaches past the panel's inner right edge (the panel itself is exactly the given width).
    /// </summary>
    [Theory]
    [InlineData(238f)]
    [InlineData(260f)]
    [InlineData(300f)]
    [InlineData(350f)]
    [InlineData(380f)]
    [InlineData(391f)]
    [InlineData(393f)]
    [InlineData(394f)]
    [InlineData(395f)]
    [InlineData(420f)]
    [InlineData(440f)]
    [InlineData(442f)]
    [InlineData(443f)]
    [InlineData(474f)]
    [InlineData(600f)]
    [InlineData(1000f)]
    public void AnyWidth_EveryElementInsideThePanel_PanelExactlyTheWidth(float width)
    {
        foreach (UixCombatOverhaulArmorMeasures m in new[] { M, Wide, new UixCombatOverhaulArmorMeasures(0f, 0f, 0f), new UixCombatOverhaulArmorMeasures(55.5f, 141.3f, 66.6f) })
        {
            UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.Compute(3, 7, width, 0, m);
            Assert.Equal(width, t.Panel.Width);
            Assert.Equal(3f, t.Panel.X);
            AssertInsidePanelHorizontally(t);
            Assert.True(t.StatColumnWidth >= 0f);
        }
    }

    // ---------- In the character window (no horizontal scrollbar) ----------

    [Fact]
    public void InViewport_CombatOverhaulWindow_PanelIsTheContent_Width442()
    {
        UixCharacterDialogGeometry g = CoWindow();
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, M);
        UixRect v = UixCharacterDialogLayout.Viewport(g);
        Assert.Equal(new UixRect(10, 65, 442, 381), g.Content);
        // Viewport-relative: the panel on the content (the viewport's 3 high bleed strip above it stays empty).
        Assert.Equal(new UixRect(g.Content.X - v.X, g.Content.Y - v.Y, 442, 487), t.Panel);
        Assert.Equal(new UixRect(0, 3, 442, 487), t.Panel);
        Assert.Equal(UixCombatOverhaulArmorTabLayout.Compute(0, 3, 442, 381, M), t, new GeometryComparer());
        Assert.True(t.Fits);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InViewport_PlainWindow_PanelIsTheContent_Width440(bool showArmor)
    {
        UixCharacterDialogGeometry g = PlainWindow(showArmor);
        UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, M);
        Assert.Equal(UixCharacterDialogLayout.ContentWidth, g.Content.Width);
        Assert.Equal(new UixRect(0, 3, 440, 487), t.Panel);
        Assert.True(t.Fits);
    }

    /// <summary>
    /// User requirement: no horizontal scrollbar on the Armor tab. The tab's content (panel and every element) never reaches past the
    /// window content's right edge, i.e. it stays inside the viewport minus the scrollbar overhang (where the vertical thumb sits), in both the
    /// Combat Overhaul window and the plain 440 wide window, for typical and long-translation measures.
    /// </summary>
    [Fact]
    public void InViewport_ContentNeverWiderThanTheTabArea_NoHorizontalScroll()
    {
        foreach (UixCharacterDialogGeometry g in new[] { CoWindow(), PlainWindow(true), PlainWindow(false) })
        {
            UixRect v = UixCharacterDialogLayout.Viewport(g);
            float available = v.Width - UixCharacterDialogLayout.ScrollbarOverhang; // = the content's width
            Assert.Equal(g.Content.Width, available);
            foreach (UixCombatOverhaulArmorMeasures m in new[] { M, Wide, new UixCombatOverhaulArmorMeasures(300f, 300f, 300f) })
            {
                UixCombatOverhaulArmorTabGeometry t = UixCombatOverhaulArmorTabLayout.InViewport(g, m);
                Assert.True(t.Panel.Right <= available, $"panel {t.Panel} wider than the tab area {available}");
                Assert.Equal(g.Content.Width, t.Panel.Width);
                AssertInsidePanelHorizontally(t);
                Assert.All(AllRects(t), e => Assert.True(e.Rect.Right <= available, $"{e.Name} {e.Rect} past the tab area {available}"));
            }
        }
    }

    [Fact]
    public void ScrollContentHeight_490_InBothWindows()
    {
        UixCharacterDialogGeometry co = CoWindow();
        UixCombatOverhaulArmorTabGeometry tco = UixCombatOverhaulArmorTabLayout.InViewport(co, M);
        Assert.Equal(384f, UixCharacterDialogLayout.Viewport(co).Height);
        Assert.Equal(490f, UixCombatOverhaulArmorTabLayout.ScrollContentHeight(co, tco)); // 3 + 487

        UixCharacterDialogGeometry plain = PlainWindow();
        UixCombatOverhaulArmorTabGeometry tp = UixCombatOverhaulArmorTabLayout.InViewport(plain, M);
        Assert.Equal(490f, UixCombatOverhaulArmorTabLayout.ScrollContentHeight(plain, tp));
        Assert.True(UixCombatOverhaulArmorTabLayout.ScrollContentHeight(plain, tp) > UixCharacterDialogLayout.Viewport(plain).Height);
    }

    [Fact]
    public void ScrollContentHeight_AtLeastTheViewport()
    {
        UixCharacterDialogGeometry g = CoWindow();
        // A panel shorter than the viewport (hand-built: Compute never makes one) scrolls nothing.
        UixCombatOverhaulArmorTabGeometry tall = UixCombatOverhaulArmorTabLayout.InViewport(g, M);
        UixCombatOverhaulArmorTabGeometry shortTab = tall with { Panel = tall.Panel with { Height = 100 } };
        Assert.Equal(UixCharacterDialogLayout.Viewport(g).Height, UixCombatOverhaulArmorTabLayout.ScrollContentHeight(g, shortTab));
    }

    /// <summary>Value comparison of two geometries (the record's arrays compare by reference).</summary>
    private sealed class GeometryComparer : IEqualityComparer<UixCombatOverhaulArmorTabGeometry>
    {
        public bool Equals(UixCombatOverhaulArmorTabGeometry? a, UixCombatOverhaulArmorTabGeometry? b)
            => a is not null && b is not null && a.Panel == b.Panel && a.StatColumnWidth == b.StatColumnWidth && a.Fits == b.Fits
                && AllRects(a).Select(e => e.Rect).SequenceEqual(AllRects(b).Select(e => e.Rect));

        public int GetHashCode(UixCombatOverhaulArmorTabGeometry obj) => obj.Panel.GetHashCode();
    }
}
