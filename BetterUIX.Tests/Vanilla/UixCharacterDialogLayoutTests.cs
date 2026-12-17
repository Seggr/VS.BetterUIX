using System;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixCharacterDialogLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
        Near(expected.Width, actual.Width);
        Near(expected.Height, actual.Height);
    }

    // ---------- Constants / slot ids ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(10f, UixCharacterDialogLayout.ColumnGap);
        Assert.Equal(190f, UixCharacterDialogLayout.InsetWidth);
        Assert.Equal(6, UixCharacterDialogLayout.SlotRows);
        Assert.Equal(102f, UixCharacterDialogLayout.ArmorRowStep);
        Assert.Equal(385f, UixCharacterDialogLayout.ModTabContentWidth);
        Assert.Equal(25f, UixCharacterDialogLayout.VanillaTabContentTop);
        Assert.Equal(3f, UixCharacterDialogLayout.VanillaTabBleed);
        Assert.Equal(28f, UixCharacterDialogLayout.TabHeight);
        Assert.Equal(29f, UixCharacterDialogLayout.TabStripHeight);
        Assert.Equal(4f, UixCharacterDialogLayout.TabsContentGap);
        Assert.Equal(440f, UixCharacterDialogLayout.ContentWidth);
        Assert.Equal(348f, UixCharacterDialogLayout.ContentHeight);
        Assert.Equal(2f * UixSlotGridDialogLayout.Pitch, UixCharacterDialogLayout.ArmorRowStep);
        Assert.Equal(385f, UixCharacterDialogLayout.MinCharacterTabAreaWidth);
        Assert.Equal(328f, UixCharacterDialogLayout.MinCharacterTabAreaHeight);
        Assert.Equal(8f, UixCharacterDialogLayout.ScrollbarOverhang);
        // Derivations: the traits text width; vanilla's content top + the gear columns; shell padding minus the scroll view's edge inset.
        Assert.Equal(UixCharacterDialogLayout.ModTabContentWidth, UixCharacterDialogLayout.MinCharacterTabAreaWidth);
        Assert.Equal(UixCharacterDialogLayout.MinCharacterTabAreaHeight,
            UixCharacterDialogLayout.VanillaTabContentTop + UixCharacterDialogLayout.ColumnsHeight());
        Assert.Equal(UixDialogShellLayout.Padding - BetterUIX.Controls.Controls.UixScrollView.EdgeInset, UixCharacterDialogLayout.ScrollbarOverhang);
    }

    [Fact]
    public void SlotIds_VanillaOrder()
    {
        Assert.Equal(new[] { 0, 1, 2, 11, 3, 4 }, UixCharacterDialogLayout.LeftSlotIds());
        Assert.Equal(new[] { 6, 7, 8, 10, 5, 9 }, UixCharacterDialogLayout.RightSlotIds());
        Assert.Equal(new[] { 12, 13, 14 }, UixCharacterDialogLayout.ArmorSlotIds());
    }

    [Fact]
    public void SlotIds_GearColumnsHoldSixRowsEach_AllIdsDistinctAndCoverZeroToFourteen()
    {
        Assert.Equal(UixCharacterDialogLayout.SlotRows, UixCharacterDialogLayout.LeftSlotIds().Length);
        Assert.Equal(UixCharacterDialogLayout.SlotRows, UixCharacterDialogLayout.RightSlotIds().Length);
        int[] all = UixCharacterDialogLayout.LeftSlotIds().Concat(UixCharacterDialogLayout.RightSlotIds())
            .Concat(UixCharacterDialogLayout.ArmorSlotIds()).OrderBy(i => i).ToArray();
        Assert.Equal(Enumerable.Range(0, 15), all);
    }

    [Fact]
    public void SlotIds_FreshArrayEachCall()
    {
        UixCharacterDialogLayout.LeftSlotIds()[0] = 99;
        UixCharacterDialogLayout.RightSlotIds()[0] = 99;
        UixCharacterDialogLayout.ArmorSlotIds()[0] = 99;
        Assert.Equal(0, UixCharacterDialogLayout.LeftSlotIds()[0]);
        Assert.Equal(6, UixCharacterDialogLayout.RightSlotIds()[0]);
        Assert.Equal(12, UixCharacterDialogLayout.ArmorSlotIds()[0]);
    }

    [Theory]
    [InlineData(true, 364f)]
    [InlineData(false, 306f)]
    public void ColumnsWidth(bool armor, float expected)
    {
        Near(expected, UixCharacterDialogLayout.ColumnsWidth(armor));
    }

    [Fact]
    public void ColumnsHeight_SixSlots_303()
    {
        Near(303f, UixCharacterDialogLayout.ColumnsHeight());
        Near(UixCharacterDialogLayout.SlotRows * UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding,
            UixCharacterDialogLayout.ColumnsHeight());
    }

    [Fact]
    public void ContentSize_RoomierThanColumnsAndTraitsText()
    {
        // The content constants win over the columns (364 / 306 wide, 303 high) and vanilla's 385 + 2 x bleed traits text.
        Assert.True(UixCharacterDialogLayout.ContentWidth > UixCharacterDialogLayout.ColumnsWidth(true));
        Assert.True(UixCharacterDialogLayout.ContentWidth
            > UixCharacterDialogLayout.ModTabContentWidth + 2f * UixCharacterDialogLayout.VanillaTabBleed);
        Assert.True(UixCharacterDialogLayout.ContentHeight > UixCharacterDialogLayout.ColumnsHeight());
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_WithArmor_ExactGeometry()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);

        // Content ContentWidth x ContentHeight = 440 x 348; block x = 10 + floor((440 - 364) / 2) = 48,
        // y = 65 + floor((348 - 303) / 2) = 87 (22 below the content top); the well keeps vanilla's 303 height.
        Near(460f, g.Width);
        Near(423f, g.Height);
        Assert.True(g.ShowArmorSlots);
        NearRect(new UixRect(10, 32, 440, 29), g.Tabs);
        NearRect(new UixRect(10, 65, 440, 348), g.Content);
        NearRect(new UixRect(13, 40, 434, 370), g.ModTabArea);
        NearRect(new UixRect(48, 87, 51, 51), g.ArmorHead);
        NearRect(new UixRect(48, 189, 51, 51), g.ArmorBody);
        NearRect(new UixRect(48, 291, 51, 51), g.ArmorLegs);
        NearRect(new UixRect(106, 87, 51, 306), g.LeftSlots);
        NearRect(new UixRect(164, 87, 190, 303), g.Inset);
        NearRect(new UixRect(364, 87, 51, 306), g.RightSlots);
    }

    [Fact]
    public void Compute_WithoutArmor_ArmorEmpty_BlockCentred()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, false);

        Assert.False(g.ShowArmorSlots);
        Assert.Equal(default, g.ArmorHead);
        Assert.Equal(default, g.ArmorBody);
        Assert.Equal(default, g.ArmorLegs);
        Near(460f, g.Width);
        Near(423f, g.Height);
        NearRect(new UixRect(10, 65, 440, 348), g.Content);
        NearRect(new UixRect(13, 40, 434, 370), g.ModTabArea);
        // x = 10 + floor((440 - 306) / 2) = 77, y = 65 + 22 = 87
        NearRect(new UixRect(77, 87, 51, 306), g.LeftSlots);
        NearRect(new UixRect(135, 87, 190, 303), g.Inset);
        NearRect(new UixRect(335, 87, 51, 306), g.RightSlots);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-1f)]
    [InlineData(-1000f)]
    [InlineData(0f)]
    public void Compute_TabsHeightNaNNegativeOrInfinite_Zero(float tabsHeight)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, true);
        Near(0f, g.Tabs.Height);
        Near(32f, g.Tabs.Y);
        Near(36f, g.Content.Y);
        Near(11f, g.ModTabArea.Y);
        Near(394f, g.Height);
        Near(58f, g.LeftSlots.Y); // 36 + 22: still centred vertically
        Near(303f, g.Inset.Height);
        Assert.True(float.IsFinite(g.Width) && float.IsFinite(g.Height));
    }

    [Theory]
    [InlineData(0f, true)]
    [InlineData(41f, true)]
    [InlineData(41f, false)]
    [InlineData(120.5f, true)]
    [InlineData(120.5f, false)]
    public void Compute_Invariants(float tabsHeight, bool armor)
    {
        const float pad = 10f;
        const float slotPadding = UixSlotGridDialogLayout.SlotPadding;
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, armor);
        var window = new UixRect(pad, pad, g.Width - 2f * pad, g.Height - 2f * pad);

        // Tabs above the content; mod area starts 25 above the content, inset by the bleed on the left, right and bottom.
        const float bleed = UixCharacterDialogLayout.VanillaTabBleed;
        Assert.True(g.Tabs.Bottom <= g.Content.Y);
        Assert.Equal(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
        Near(g.Content.Y - UixCharacterDialogLayout.VanillaTabContentTop, g.ModTabArea.Y);
        Near(g.Content.X + bleed, g.ModTabArea.X);
        Near(g.Content.Right - bleed, g.ModTabArea.Right);
        Near(g.Content.Bottom - bleed, g.ModTabArea.Bottom);
        Near(g.Content.Width - 2f * bleed, g.ModTabArea.Width);
        Assert.True(g.ModTabArea.Width >= UixCharacterDialogLayout.ModTabContentWidth);
        Assert.True(g.Content.Width >= UixCharacterDialogLayout.ModTabContentWidth + 2f * bleed);
        Assert.True(window.Contains(g.Content));
        Assert.True(window.Contains(g.Tabs));

        // Content at least ContentWidth x ContentHeight.
        Assert.True(g.Content.Width >= UixCharacterDialogLayout.ContentWidth);
        Assert.True(g.Content.Height >= UixCharacterDialogLayout.ContentHeight);

        // Columns (visible extents) inside the content, inset keeps the vanilla columns height, no overlaps.
        UixRect Visible(UixRect r) => new(r.X, r.Y, r.Width - slotPadding, r.Height - slotPadding);
        Assert.True(g.Content.Contains(Visible(g.LeftSlots)));
        Assert.True(g.Content.Contains(Visible(g.RightSlots)));
        Assert.True(g.Content.Contains(g.Inset));
        Near(UixCharacterDialogLayout.ColumnsHeight(), g.Inset.Height);
        Near(g.Inset.Height, Visible(g.LeftSlots).Height);
        Near(g.Inset.Height, Visible(g.RightSlots).Height);

        // Centred vertically: top margin = floor((content - columns height) / 2), all columns share the top.
        Near(g.Content.Y + MathF.Floor((g.Content.Height - UixCharacterDialogLayout.ColumnsHeight()) / 2f), g.Inset.Y);
        Near(g.Inset.Y, g.LeftSlots.Y);
        Near(g.Inset.Y, g.RightSlots.Y);
        float topMargin = g.Inset.Y - g.Content.Y;
        float bottomMargin = g.Content.Bottom - g.Inset.Bottom;
        Assert.True(bottomMargin - topMargin is >= 0f and <= 1f, $"top {topMargin}, bottom {bottomMargin}");
        Assert.False(Visible(g.LeftSlots).Intersects(g.Inset));
        Assert.False(Visible(g.RightSlots).Intersects(g.Inset));
        Near(UixCharacterDialogLayout.ColumnGap, g.Inset.X - Visible(g.LeftSlots).Right);
        Near(UixCharacterDialogLayout.ColumnGap, g.RightSlots.X - g.Inset.Right);

        // Centred block: left margin = floor((content - columns) / 2).
        float first = armor ? g.ArmorHead.X : g.LeftSlots.X;
        Near(g.Content.X + MathF.Floor((g.Content.Width - UixCharacterDialogLayout.ColumnsWidth(armor)) / 2f), first);
        Near(first + UixCharacterDialogLayout.ColumnsWidth(armor), Visible(g.RightSlots).Right);

        if (armor)
        {
            foreach (UixRect r in new[] { g.ArmorHead, g.ArmorBody, g.ArmorLegs })
            {
                Assert.True(g.Content.Contains(Visible(r)));
                Assert.False(Visible(r).Intersects(Visible(g.LeftSlots)));
            }
            Near(g.LeftSlots.Y, g.ArmorHead.Y);
            Near(UixCharacterDialogLayout.ArmorRowStep, g.ArmorBody.Y - g.ArmorHead.Y);
            Near(UixCharacterDialogLayout.ArmorRowStep, g.ArmorLegs.Y - g.ArmorBody.Y);
        }
    }

    // ---------- Mod tab area (vanilla bleed) ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Compute_ContentWidth440_ModTabAreaWidth434(bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, armor);
        Near(440f, g.Content.Width);
        Near(440f, g.Tabs.Width);
        Near(434f, g.ModTabArea.Width);
        Near(348f, g.Content.Height);
        Near(370f, g.ModTabArea.Height);
        Assert.True(g.ModTabArea.Width >= UixCharacterDialogLayout.ModTabContentWidth);
        Near(UixCharacterDialogLayout.ContentWidth, g.Content.Width);
        Near(UixCharacterDialogLayout.ContentHeight, g.Content.Height);
    }

    [Fact]
    public void Compute_WithArmor_ModTabArea_13_40_434_370()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);
        NearRect(new UixRect(13, 40, 434, 370), g.ModTabArea);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Compute_ColumnsCentredVertically_22BelowContentTop(bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, armor);
        // floor((348 - 303) / 2) = 22 above, 23 below.
        Near(g.Content.Y + 22f, g.LeftSlots.Y);
        Near(g.Content.Y + 22f, g.Inset.Y);
        Near(g.Content.Y + 22f, g.RightSlots.Y);
        Near(23f, g.Content.Bottom - g.Inset.Bottom);
        Near(303f, g.Inset.Height);
        Near(190f, g.Inset.Width);
        if (armor)
        {
            Near(g.Content.Y + 22f, g.ArmorHead.Y);
            Near(g.Content.Y + 22f + 2f * UixCharacterDialogLayout.ArmorRowStep, g.ArmorLegs.Y);
        }
    }

    /// <summary>
    /// Gourmand's clip in its mod tab: x from -3 to fixedWidth + 3, y from 28 (3 below vanilla's content top 25) to fixedHeight + 3,
    /// relative to the area it is handed (fixedWidth / fixedHeight = the area's size). That bleed must land inside the content.
    /// </summary>
    [Theory]
    [InlineData(29f, true)]
    [InlineData(29f, false)]
    [InlineData(0f, true)]
    [InlineData(41f, false)]
    [InlineData(120.5f, true)]
    public void Compute_GourmandStyleClip_StaysInsideContent(float tabsHeight, bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(tabsHeight, armor);
        UixRect area = g.ModTabArea;
        const float bleed = 3f;
        const float clipTop = 28f;
        float fixedWidth = area.Width, fixedHeight = area.Height;
        var clip = new UixRect(area.X - bleed, area.Y + clipTop, fixedWidth + 2f * bleed, fixedHeight + bleed - clipTop);

        Near(g.Content.Y - UixCharacterDialogLayout.VanillaTabContentTop, area.Y);
        Assert.True(g.Content.Contains(clip), $"clip {clip} not inside content {g.Content}");
        // The bleed reaches the content's left, right and bottom edge exactly (nothing outside).
        Near(g.Content.X, clip.X);
        Near(g.Content.Right, clip.Right);
        Near(g.Content.Bottom, clip.Bottom);
    }

    [Theory]
    [InlineData(10f, 65f, 391f, 303f)]
    [InlineData(0f, 0f, 100f, 50f)]
    [InlineData(-20f, 7.5f, 6.5f, 1f)]
    [InlineData(12.25f, 30f, 600f, 400f)]
    public void ModTabArea_InsetByBleed_Top25AboveContent(float x, float y, float w, float h)
    {
        var content = new UixRect(x, y, w, h);
        UixRect area = UixCharacterDialogLayout.ModTabArea(content);

        Near(x + UixCharacterDialogLayout.VanillaTabBleed, area.X);
        Near(y - UixCharacterDialogLayout.VanillaTabContentTop, area.Y);
        Near(Math.Max(0f, w - 2f * UixCharacterDialogLayout.VanillaTabBleed), area.Width);
        Near(content.Bottom - UixCharacterDialogLayout.VanillaTabBleed, area.Bottom);
        Near(content.Height + UixCharacterDialogLayout.VanillaTabContentTop - UixCharacterDialogLayout.VanillaTabBleed, area.Height);
    }

    [Fact]
    public void ModTabArea_CharacterContent_Exact()
    {
        NearRect(new UixRect(13, 40, 434, 370), UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 440, 348)));
        // The pre-resize content (391 x 303) still maps to vanilla's 385 x 325.
        NearRect(new UixRect(13, 40, 385, 325), UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 391, 303)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(3f)]
    [InlineData(5.99f)]
    [InlineData(6f)]
    public void ModTabArea_ContentNarrowerThanTwoBleeds_WidthClampsToZero(float width)
    {
        UixRect area = UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, width, 100));
        Near(0f, area.Width);
        Near(13f, area.X);
    }

    [Fact]
    public void ModTabArea_ZeroContent_WidthZero_AreaStillSpansTheTopBand()
    {
        // Zero-size content: no width; the height is the 25 above the content minus the bottom bleed (bottom = content.Bottom - 3).
        UixRect area = UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 0, 0));
        NearRect(new UixRect(13, 40, 0, 22), area);
    }

    [Theory]
    [InlineData(-22f)]
    [InlineData(-30f)]
    [InlineData(-1000f)]
    public void ModTabArea_ContentHeightAtOrBelowMinus22_HeightClampsToZero(float height)
    {
        UixRect area = UixCharacterDialogLayout.ModTabArea(new UixRect(10, 65, 2, height));
        Near(0f, area.Width);
        Near(0f, area.Height);
        Near(40f, area.Y);
    }

    // ---------- ComputeForTabArea (per-tab window sizing) ----------

    private const float Tabs = UixCharacterDialogLayout.TabStripHeight;
    private const float Pad = UixDialogShellLayout.Padding;
    private const float Bleed = UixCharacterDialogLayout.VanillaTabBleed;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ComputeForTabArea_ZeroArea_EqualsCompute(bool armor)
    {
        Assert.Equal(UixCharacterDialogLayout.Compute(Tabs, armor), UixCharacterDialogLayout.ComputeForTabArea(Tabs, armor, 0f, 0f));
    }

    [Theory]
    [InlineData(true, 434f, 370f)]   // exactly the minimum
    [InlineData(false, 434f, 370f)]
    [InlineData(true, 385f, 325f)]   // the pre-resize area: now below the minimum
    [InlineData(true, 433.2f, 369.9f)] // rounds up to the minimum
    [InlineData(true, 100f, 50f)]    // smaller than the minimum
    [InlineData(true, 384.2f, 324.9f)] // rounds up to the minimum
    [InlineData(true, float.NaN, float.NaN)]
    [InlineData(true, -10f, float.NegativeInfinity)]
    [InlineData(false, float.PositiveInfinity, float.PositiveInfinity)] // non-finite counts as 0
    public void ComputeForTabArea_AtOrBelowMinimumOrBroken_EqualsCompute(bool armor, float w, float h)
    {
        Assert.Equal(UixCharacterDialogLayout.Compute(Tabs, armor), UixCharacterDialogLayout.ComputeForTabArea(Tabs, armor, w, h));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ComputeForTabArea_480x400_ModTabAreaExactly_ContentPlus6_WindowFollows(bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, armor, 480f, 400f);

        NearRect(new UixRect(13, 40, 480, 400), g.ModTabArea);
        Near(480f + 6f, g.Content.Width);
        Near(g.Content.Width, g.Tabs.Width);
        Near(480f + 2f * Bleed + 2f * Pad, g.Width);
        Near(506f, g.Width);
        // Content: from y 65 (as in Compute), area height minus the 25 above the content plus the bottom bleed.
        NearRect(new UixRect(10, 65, 486, 378), g.Content);
        Near(453f, g.Height);
        Near(g.Content.Bottom + Pad, g.Height);
        Assert.Equal(armor, g.ShowArmorSlots);
        Assert.Equal(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
    }

    [Fact]
    public void ComputeForTabArea_OnlyWidthGrows_HeightStaysMinimum()
    {
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(Tabs, true);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 500f, 10f);
        Near(500f, g.ModTabArea.Width);
        Near(min.ModTabArea.Height, g.ModTabArea.Height);
        Near(min.Height, g.Height);
        Near(min.Content.Height, g.Content.Height);
        Near(500f + 2f * Bleed + 2f * Pad, g.Width);
    }

    [Fact]
    public void ComputeForTabArea_OnlyHeightGrows_WidthStaysMinimum()
    {
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(Tabs, true);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 0f, 445f);
        Near(min.ModTabArea.Width, g.ModTabArea.Width);
        Near(445f, g.ModTabArea.Height);
        Near(min.Width, g.Width);
        Near(min.Height + 75f, g.Height);
    }

    [Theory]
    [InlineData(440.2f, 370.01f, 441f, 371f)]
    [InlineData(434.0001f, 370f, 435f, 370f)]
    [InlineData(473.5f, 377.5f, 474f, 378f)]
    [InlineData(400.2f, 330.01f, 434f, 370f)] // below the minimum in both: stays at the minimum
    public void ComputeForTabArea_Fractions_RoundUpToWholeUnits(float w, float h, float expectedW, float expectedH)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, w, h);
        Near(expectedW, g.ModTabArea.Width);
        Near(expectedH, g.ModTabArea.Height);
        Assert.Equal(MathF.Floor(g.Width), g.Width);
        Assert.Equal(MathF.Floor(g.Height), g.Height);
    }

    [Fact]
    public void ComputeForTabArea_SmallScreen_ClampsWindowToLimit()
    {
        // Chrome around the area: 460 - 434 = 26 wide, 423 - 370 = 53 high (tab strip 29, armour slots).
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 1000f, 1000f, 480f, 450f);
        NearRect(new UixRect(13, 40, 454, 397), g.ModTabArea);
        Near(480f, g.Width);
        Near(450f, g.Height);
        Assert.Equal(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
    }

    [Theory]
    [InlineData(0f, true, 600f, 500f)]
    [InlineData(29f, true, 480.7f, 440.9f)]
    [InlineData(41f, false, 512.3f, 460f)]
    [InlineData(120.5f, true, 470f, 560f)]
    public void ComputeForTabArea_Limit_WindowNeverExceedsIt_WhenMinimumFits(float tabsHeight, bool armor, float maxW, float maxH)
    {
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(tabsHeight, armor);
        Assert.True(min.Width <= maxW && min.Height <= maxH, "test data: the minimum must fit");
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(tabsHeight, armor, 5000f, 5000f, maxW, maxH);
        Assert.True(g.Width <= maxW, $"width {g.Width} > {maxW}");
        Assert.True(g.Height <= maxH, $"height {g.Height} > {maxH}");
        // The largest whole-unit area that fits: one more unit would not.
        Assert.True(g.Width + 1f > maxW);
        Assert.True(g.Height + 1f > maxH);
        Assert.True(g.ModTabArea.Width >= min.ModTabArea.Width);
        Assert.True(g.ModTabArea.Height >= min.ModTabArea.Height);
    }

    [Theory]
    [InlineData(100f, 100f)]
    [InlineData(459f, 422f)] // one unit below the minimum window
    [InlineData(410f, 377f)] // the pre-resize window
    [InlineData(1f, 1f)]
    public void ComputeForTabArea_LimitBelowMinimum_KeepsMinimum(float maxW, float maxH)
    {
        Assert.Equal(UixCharacterDialogLayout.Compute(Tabs, true),
            UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 1000f, 1000f, maxW, maxH));
    }

    [Fact]
    public void ComputeForTabArea_LimitBelowMinimumInOneDimension_OtherStillGrows()
    {
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(Tabs, true);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 500f, 500f, 100f, float.PositiveInfinity);
        Near(min.ModTabArea.Width, g.ModTabArea.Width);
        Near(500f, g.ModTabArea.Height);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(-500f)]
    public void ComputeForTabArea_NonFiniteOrNonPositiveLimit_NoLimit(float limit)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 1000f, 900f, limit, limit);
        Near(1000f, g.ModTabArea.Width);
        Near(900f, g.ModTabArea.Height);
        Assert.True(float.IsFinite(g.Width) && float.IsFinite(g.Height));
    }

    [Theory]
    [InlineData(29f, true, 480f, 400f)]
    [InlineData(29f, false, 600f, 325f)]
    [InlineData(0f, true, 385f, 500f)]
    [InlineData(41f, false, 777.5f, 612.25f)]
    public void ComputeForTabArea_Invariants(float tabsHeight, bool armor, float w, float h)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForTabArea(tabsHeight, armor, w, h);
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(tabsHeight, armor);

        Assert.Equal(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
        Near(g.Content.Width - 2f * Bleed, g.ModTabArea.Width);
        Near(g.Content.Width + 2f * Pad, g.Width);
        Near(g.Content.Bottom + Pad, g.Height);
        // Chrome around the area is the same as in Compute; tabs and content start where Compute puts them.
        Near(min.Width - min.ModTabArea.Width, g.Width - g.ModTabArea.Width);
        Near(min.Height - min.ModTabArea.Height, g.Height - g.ModTabArea.Height);
        NearRect(new UixRect(min.Tabs.X, min.Tabs.Y, g.Content.Width, min.Tabs.Height), g.Tabs);
        Near(min.Content.Y, g.Content.Y);
        // The gear columns stay centred in the (larger) content both ways and keep the vanilla columns height.
        float first = armor ? g.ArmorHead.X : g.LeftSlots.X;
        Near(g.Content.X + MathF.Floor((g.Content.Width - UixCharacterDialogLayout.ColumnsWidth(armor)) / 2f), first);
        Near(g.Content.Y + MathF.Floor((g.Content.Height - UixCharacterDialogLayout.ColumnsHeight()) / 2f), g.Inset.Y);
        Near(UixCharacterDialogLayout.ColumnsHeight(), g.Inset.Height);
    }

    [Fact]
    public void Compute_Regression_UnchangedByTheTabAreaOverload()
    {
        // Compute's output (content 440 x 348, window 460 x 423 with the default strip) does not depend on the tab-area overload.
        foreach (bool armor in new[] { true, false })
        {
            UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, armor);
            Near(460f, g.Width);
            Near(423f, g.Height);
            NearRect(new UixRect(10, 32, 440, 29), g.Tabs);
            NearRect(new UixRect(10, 65, 440, 348), g.Content);
            NearRect(new UixRect(13, 40, 434, 370), g.ModTabArea);
            Near(armor ? 106f : 77f, g.LeftSlots.X);
            Near(87f, g.LeftSlots.Y);
        }
    }

    // ---------- ComputeForCharacterTab (a hosted Character tab sizes the fixed window) ----------

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(100f, 50f)]
    [InlineData(384.2f, 327.1f)] // rounds up to the minimum
    [InlineData(float.NaN, float.NegativeInfinity)]
    [InlineData(-5f, float.PositiveInfinity)]
    public void ComputeForCharacterTab_BelowMinimum_ClampsTo385x328(float w, float h)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, w, h);

        // Area 385 x 328: content 385 + 2 x 3 = 391 wide, 328 - 25 + 3 = 306 high; window 411 x (65 + 306 + 10).
        NearRect(new UixRect(13, 40, 385, 328), g.ModTabArea);
        NearRect(new UixRect(10, 65, 391, 306), g.Content);
        NearRect(new UixRect(10, 32, 391, 29), g.Tabs);
        Near(411f, g.Width);
        Near(381f, g.Height);
        Assert.Equal(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
        Assert.Equal(default, g.Column);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ComputeForCharacterTab_ExactlyTheNativeArea_ReturnsCompute(bool armor)
    {
        Assert.Equal(UixCharacterDialogLayout.Compute(Tabs, armor), UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, armor, 434f, 370f));
    }

    [Fact]
    public void ComputeForCharacterTab_BetweenMinimumAndNative_WindowFollowsTheHostedTab()
    {
        // A 413 x 375 area (a 416 x 378 extent minus the bleed): narrower than the native Character tab, taller.
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 413f, 375f);
        NearRect(new UixRect(13, 40, 413, 375), g.ModTabArea);
        NearRect(new UixRect(10, 65, 419, 353), g.Content);
        Near(439f, g.Width);
        Near(428f, g.Height);
        Assert.Equal(default, g.Column);
        // ComputeForTabArea would keep the native minimum width (434).
        Near(434f, UixCharacterDialogLayout.ComputeForTabArea(Tabs, true, 413f, 375f).ModTabArea.Width);
    }

    [Fact]
    public void ComputeForCharacterTab_ScreenLimit_ClampsTheWindow()
    {
        // Chrome around the area: 26 wide, 53 high (as in ComputeForTabArea).
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 1000f, 1000f, 430f, 420f);
        NearRect(new UixRect(13, 40, 404, 367), g.ModTabArea);
        Near(430f, g.Width);
        Near(420f, g.Height);
    }

    [Theory]
    [InlineData(100f, 100f)]
    [InlineData(410f, 380f)] // one unit below the minimum window
    public void ComputeForCharacterTab_LimitBelowTheMinimum_KeepsTheMinimum(float maxW, float maxH)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 1000f, 1000f, maxW, maxH);
        NearRect(new UixRect(13, 40, 385, 328), g.ModTabArea);
        Near(411f, g.Width);
        Near(381f, g.Height);
    }

    [Fact]
    public void ComputeForCharacterTab_Frame_SetsTheColumn()
    {
        // The hosted tab's 414 x 356 inset at area (0, 22): column = (13 .. 427) inside the content (10 .. 429), content's y / height.
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 413f, 375f, frame: new UixRect(0, 22, 414, 356));
        NearRect(new UixRect(13, 65, 414, 353), g.Column);
        // Everything else as without the frame.
        Assert.Equal(UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 413f, 375f), g with { Column = default });
    }

    [Fact]
    public void ComputeForCharacterTab_NullFrame_NoColumn()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 413f, 375f, frame: null);
        Assert.Equal(default, g.Column);
    }

    // ---------- WithColumn ----------

    public static TheoryData<UixRect?> UnusableFrames => new()
    {
        null,
        new UixRect(float.NaN, 0, 100, 100),
        new UixRect(0, 0, float.NaN, 100),
        new UixRect(float.PositiveInfinity, 0, 100, 100),
        new UixRect(0, 0, float.PositiveInfinity, 100),
        new UixRect(0, 0, 0, 100),
        new UixRect(0, 0, -50, 100),
        new UixRect(500, 0, 100, 100),   // entirely right of the content
        new UixRect(-200, 0, 100, 100),  // entirely left of it
        new UixRect(437, 0, 50, 100),    // starts exactly at the content's right edge (13 + 437 = 450)
    };

    [Theory]
    [MemberData(nameof(UnusableFrames))]
    public void WithColumn_NullNonFiniteEmptyOrOutside_Unchanged(UixRect? frame)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, true);
        Assert.Same(g, UixCharacterDialogLayout.WithColumn(g, frame));
    }

    [Fact]
    public void WithColumn_FrameWiderThanTheContent_ClippedToIt()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, true);
        NearRect(new UixRect(10, 65, 440, 348), UixCharacterDialogLayout.WithColumn(g, new UixRect(-10, 0, 1000, 10)).Column);
        // Clipped on one side only.
        NearRect(new UixRect(10, 65, 103, 348), UixCharacterDialogLayout.WithColumn(g, new UixRect(-50, 0, 150, 10)).Column);
        NearRect(new UixRect(413, 65, 37, 348), UixCharacterDialogLayout.WithColumn(g, new UixRect(400, 0, 100, 10)).Column);
    }

    [Fact]
    public void WithColumn_FrameInside_MovedIntoTheWindow_YAndHeightAreTheContents()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, true);
        UixCharacterDialogGeometry r = UixCharacterDialogLayout.WithColumn(g, new UixRect(10, 100, 300, 5));
        NearRect(new UixRect(23, 65, 300, 348), r.Column);
        Assert.Equal(g, r with { Column = default });
    }

    [Fact]
    public void WithColumn_NullGeometry_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCharacterDialogLayout.WithColumn(null!, new UixRect(0, 0, 10, 10)));
    }

    // ---------- Viewport / AreaInViewport / ScrollContentHeight ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Viewport_Compute_BleedAboveAndScrollbarOverhangRight(bool armor)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, armor);
        NearRect(new UixRect(10, 62, 448, 351), UixCharacterDialogLayout.Viewport(g));
        // The overhang stays inside the window's shell padding (2 from the window edge = UixScrollView.EdgeInset).
        Near(g.Width - BetterUIX.Controls.Controls.UixScrollView.EdgeInset, UixCharacterDialogLayout.Viewport(g).Right);
    }

    [Fact]
    public void AreaInViewport_Compute_3_Minus22_434_370()
    {
        NearRect(new UixRect(3, -22, 434, 370), UixCharacterDialogLayout.AreaInViewport(UixCharacterDialogLayout.Compute(Tabs, true)));
    }

    [Fact]
    public void Viewport_AreaInViewport_FollowTheHostedWindow()
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 413f, 375f);
        NearRect(new UixRect(10, 62, 427, 356), UixCharacterDialogLayout.Viewport(g));
        NearRect(new UixRect(3, -22, 413, 375), UixCharacterDialogLayout.AreaInViewport(g));
    }

    [Fact]
    public void Viewport_NullGeometry_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCharacterDialogLayout.Viewport(null!));
        Assert.Throws<ArgumentNullException>(() => UixCharacterDialogLayout.AreaInViewport(null!));
        Assert.Throws<ArgumentNullException>(() => UixCharacterDialogLayout.ScrollContentHeight(null!, 100f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(300f)]
    [InlineData(370f)] // the native area
    [InlineData(373f)] // reaches exactly the viewport's bottom (-22 + 373 = 351)
    public void ScrollContentHeight_Fits_ViewportHeight(float extent)
    {
        Near(351f, UixCharacterDialogLayout.ScrollContentHeight(UixCharacterDialogLayout.Compute(Tabs, true), extent));
    }

    [Theory]
    [InlineData(374f, 352f)]
    [InlineData(500f, 478f)]
    [InlineData(641f, 619f)] // 25 + 28 rows x 22 (the playground's long tab)
    public void ScrollContentHeight_Taller_Minus22PlusExtent(float extent, float expected)
    {
        Near(expected, UixCharacterDialogLayout.ScrollContentHeight(UixCharacterDialogLayout.Compute(Tabs, true), extent));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-1f)]
    [InlineData(-1000f)]
    public void ScrollContentHeight_NonFiniteOrNegative_ViewportHeight(float extent)
    {
        Near(351f, UixCharacterDialogLayout.ScrollContentHeight(UixCharacterDialogLayout.Compute(Tabs, true), extent));
    }

    // ---------- ScrollContentWidth (TODO-0436): viewport 448 wide, area at x 3, overhang 8 ----------

    [Fact]
    public void ScrollContentWidth_NullGeometry_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCharacterDialogLayout.ScrollContentWidth(null!, 100f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(300f)]
    [InlineData(434f)] // the native area
    [InlineData(437f)] // reaches exactly the content's right edge (3 + 437 = 440; + 8 overhang = 448)
    public void ScrollContentWidth_Fits_ViewportWidth(float extent)
    {
        Near(448f, UixCharacterDialogLayout.ScrollContentWidth(UixCharacterDialogLayout.Compute(Tabs, true), extent));
    }

    [Theory]
    [InlineData(438f, 449f)]
    [InlineData(500f, 511f)]
    [InlineData(648f, 659f)] // 9 columns x 72 (the playground's wide tab)
    public void ScrollContentWidth_Wider_AreaXPlusExtentPlusOverhang(float extent, float expected)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, true);
        Near(expected, UixCharacterDialogLayout.ScrollContentWidth(g, extent));
        Near(UixCharacterDialogLayout.AreaInViewport(g).X + extent + UixCharacterDialogLayout.ScrollbarOverhang,
            UixCharacterDialogLayout.ScrollContentWidth(g, extent));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-1f)]
    [InlineData(-1000f)]
    public void ScrollContentWidth_NonFiniteOrNegative_ViewportWidth(float extent)
    {
        Near(448f, UixCharacterDialogLayout.ScrollContentWidth(UixCharacterDialogLayout.Compute(Tabs, true), extent));
    }

    [Theory]
    [InlineData(413f, 427f)] // the hosted window's own area: fits its 427 wide viewport
    [InlineData(416f, 427f)] // reaches its content's right edge exactly
    [InlineData(500f, 511f)]
    public void ScrollContentWidth_FollowsTheHostedWindow(float extent, float expected)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForCharacterTab(Tabs, true, 413f, 375f);
        Near(expected, UixCharacterDialogLayout.ScrollContentWidth(g, extent));
    }

    /// <summary>
    /// The window scrolls horizontally (UixScrollAxes.Bars with no vertical bar space: the overhang holds that bar) only when the content
    /// reaches past the content's right edge by more than half a pixel; a taller tab's vertical bar never tips it.
    /// </summary>
    [Theory]
    [InlineData(437f, 370f, false)]
    [InlineData(437f, 600f, false)] // vertical bar shown: still no horizontal scroll
    [InlineData(437.4f, 370f, false)]
    [InlineData(438f, 370f, true)]
    [InlineData(648f, 600f, true)]
    public void ScrollContentWidth_ScrollsHorizontally_OnlyPastTheContentsRightEdge(float extentW, float extentH, bool scrolls)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.Compute(Tabs, true);
        UixRect v = UixCharacterDialogLayout.Viewport(g);
        var bars = BetterUIX.Controls.Controls.UixScrollAxes.Bars(UixCharacterDialogLayout.ScrollContentWidth(g, extentW),
            UixCharacterDialogLayout.ScrollContentHeight(g, extentH), v.Width, v.Height, true, verticalBarSpace: 0f);
        Assert.Equal(scrolls, bars.Horizontal);
    }

    // ---------- TabIndexForData ----------

    [Theory]
    [InlineData(new[] { 0, 1 }, 1, 1)]
    [InlineData(new[] { 0, 1 }, 0, 0)]
    [InlineData(new[] { 0, 1 }, 2, -1)]
    [InlineData(new[] { 0, 1 }, -1, -1)]
    [InlineData(new[] { 0, 1 }, int.MaxValue, -1)]
    [InlineData(new[] { 0, 1 }, int.MinValue, -1)]
    [InlineData(new[] { 5, 3, 3 }, 3, 1)]
    [InlineData(new[] { 7, 7 }, 7, 0)]
    [InlineData(new[] { 10, 20, 30 }, 30, 2)]
    [InlineData(new[] { -1 }, -1, 0)]
    [InlineData(new int[0], 0, -1)]
    public void TabIndexForData(int[] dataInts, int currentTab, int expected)
    {
        Assert.Equal(expected, UixCharacterDialogLayout.TabIndexForData(dataInts, currentTab));
    }

    [Fact]
    public void TabIndexForData_Null_MinusOne()
    {
        Assert.Equal(-1, UixCharacterDialogLayout.TabIndexForData(null, 0));
    }

    // ---------- HandlerIndex ----------

    [Theory]
    [InlineData(1, 2, 1)]
    [InlineData(0, 2, 0)]
    [InlineData(2, 2, 0)]
    [InlineData(5, 2, 0)]
    [InlineData(-1, 2, 0)]
    [InlineData(int.MaxValue, 2, 0)]
    [InlineData(int.MinValue, 2, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(0, 0, -1)]
    [InlineData(3, 0, -1)]
    [InlineData(0, -5, -1)]
    [InlineData(0, int.MinValue, -1)]
    public void HandlerIndex(int currentTab, int handlerCount, int expected)
    {
        Assert.Equal(expected, UixCharacterDialogLayout.HandlerIndex(currentTab, handlerCount));
    }

    // ---------- ComputeForContent (native Character tab of its own size) ----------

    [Theory]
    [InlineData(442f, 381f, 442f, 381f)]
    [InlineData(441.2f, 380.01f, 442f, 381f)]   // whole units up
    [InlineData(391.999f, 323.5f, 392f, 324f)]
    [InlineData(float.NaN, 381f, 0f, 381f)]     // non-finite / negative -> 0
    [InlineData(442f, float.PositiveInfinity, 442f, 0f)]
    [InlineData(-10f, -0.5f, 0f, 0f)]
    public void ComputeForContent_ContentIsExactly_WholeUnitsUp(float w, float h, float expectedW, float expectedH)
    {
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForContent(UixCharacterDialogLayout.TabStripHeight, true, w, h);
        NearRect(new UixRect(10, 65, expectedW, expectedH), g.Content);
        Near(expectedW + 2f * UixDialogShellLayout.Padding, g.Width);
        Near(65f + expectedH + UixDialogShellLayout.Padding, g.Height);
        NearRect(new UixRect(10, 32, expectedW, UixCharacterDialogLayout.TabStripHeight), g.Tabs);
        NearRect(UixCharacterDialogLayout.ModTabArea(g.Content), g.ModTabArea);
        Assert.Equal(default, g.Column);
    }

    [Fact]
    public void ComputeForContent_SmallerThanCompute_NotClampedToTheMinimum()
    {
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, true);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForContent(UixCharacterDialogLayout.TabStripHeight, true, 391f, 323f);
        Assert.True(g.Content.Width < min.Content.Width);
        Assert.True(g.Content.Height < min.Content.Height);
        Near(391f, g.Content.Width);
        Near(323f, g.Content.Height);
    }

    [Fact]
    public void ComputeForContent_AtComputesContent_EqualsCompute()
    {
        UixCharacterDialogGeometry min = UixCharacterDialogLayout.Compute(UixCharacterDialogLayout.TabStripHeight, false);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForContent(UixCharacterDialogLayout.TabStripHeight, false,
            min.Content.Width, min.Content.Height);
        Assert.Equal(min, g);
    }
}
