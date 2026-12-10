using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>Batch 7c generic JSON dialog renderer geometry (<see cref="UixJsonDialogLayout"/>), exact numbers.</summary>
public class UixJsonDialogLayoutTests
{
    private static void AssertRect(UixRect expected, UixRect actual, int precision = 4)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
        Assert.Equal(expected.Width, actual.Width, precision);
        Assert.Equal(expected.Height, actual.Height, precision);
    }

    private static UixJsonElementSpec El(float w, float h, float label = 0f, UixJsonElementKind kind = UixJsonElementKind.Control, float paddingLeft = 0f,
        int toggles = 0) => new(w, h, paddingLeft, label, kind, toggles);

    private static UixJsonRowSpec Row(float top, float bottom, params UixJsonElementSpec[] elements) => new(top, bottom, elements);

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(20f, UixJsonDialogLayout.ElementGap);
        Assert.Equal(8f, UixJsonDialogLayout.LabelGap);
        Assert.Equal(1f, UixJsonDialogLayout.LabelExtra);
        Assert.Equal(8f, UixJsonDialogLayout.ButtonPaddingX);
        Assert.Equal(30f, UixJsonDialogLayout.SwitchSize);
        Assert.Equal(5f, UixJsonDialogLayout.SwitchPadding);
        Assert.Equal(4f, UixJsonDialogLayout.ToggleGap);
        Assert.Equal(10f, UixJsonDialogLayout.DialogMargin);
        Assert.Equal(10f, UixJsonDialogLayout.DefaultPadding);
        Assert.Equal(350f, UixJsonDialogLayout.TooltipMaxWidth);
    }

    // ---------- Compute: real dialogs ----------

    [Fact]
    public void Compute_TpManager_ExactNumbers()
    {
        var rows = new[]
        {
            Row(0, 10, El(300, 30, 50)),
            Row(0, 10, El(300, 30, 100)),
            Row(0, 10, El(200, 30, kind: UixJsonElementKind.TextButton), El(200, 30, kind: UixJsonElementKind.TextButton)),
        };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 8, 20);
        Assert.Equal(452f, g.CardWidth, 4);
        Assert.Equal(126f, g.CardHeight, 4);
        Assert.Equal(8f, g.Padding);
        Assert.Equal(4, g.Elements.Count);
        Assert.Equal(new[] { 1, 2, 3, 4 }, g.Elements.Select(e => e.Key));
        Assert.Equal(new[] { 0, 1, 2, 2 }, g.Elements.Select(e => e.Row));
        Assert.Equal(new[] { 0, 0, 0, 1 }, g.Elements.Select(e => e.Column));

        AssertRect(new UixRect(8, 13, 50, 20), g.Elements[0].Label);
        AssertRect(new UixRect(8, 8, 50, 30), g.Elements[0].LabelHover);
        AssertRect(new UixRect(66, 8, 242, 30), g.Elements[0].Control);

        AssertRect(new UixRect(8, 53, 100, 20), g.Elements[1].Label);
        AssertRect(new UixRect(8, 48, 100, 30), g.Elements[1].LabelHover);
        AssertRect(new UixRect(116, 48, 192, 30), g.Elements[1].Control);

        Assert.Equal(default, g.Elements[2].Label);
        Assert.Equal(default, g.Elements[2].LabelHover);
        AssertRect(new UixRect(8, 88, 216, 30), g.Elements[2].Control);
        Assert.Equal(default, g.Elements[3].Label);
        AssertRect(new UixRect(228, 88, 216, 30), g.Elements[3].Control);
        Assert.All(g.Elements, e => Assert.Empty(e.Toggles));
    }

    [Fact]
    public void Compute_WorldEditControls_ExactNumbers_NumberInput5IsFifth()
    {
        var rows = new[]
        {
            Row(0, 10, El(30, 30), El(30, 30), El(60, 30, 29, UixJsonElementKind.Switch), El(120, 30, 28)),
            Row(0, 10, El(120, 30, 38), El(150, 30, 70)),
        };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 8, 20);
        Assert.Equal(316f, g.CardWidth, 4);
        Assert.Equal(86f, g.CardHeight, 4);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, g.Elements.Select(e => e.Key));
        AssertRect(new UixRect(8, 8, 30, 30), g.Elements[0].Control);
        AssertRect(new UixRect(58, 8, 30, 30), g.Elements[1].Control);
        AssertRect(new UixRect(145, 8, 30, 30), g.Elements[2].Control);
        AssertRect(new UixRect(224, 8, 84, 30), g.Elements[3].Control);
        AssertRect(new UixRect(54, 48, 74, 30), g.Elements[4].Control);
        AssertRect(new UixRect(226, 48, 72, 30), g.Elements[5].Control);
        // WorldEdit reads GetNumberInput("numberinput-5"): the 5th element (first of row 2) carries key 5.
        UixJsonElementGeometry fifth = g.Elements[4];
        Assert.Equal(5, fifth.Key);
        Assert.Equal(1, fifth.Row);
        Assert.Equal(0, fifth.Column);
    }

    [Fact]
    public void Compute_SizeMultiplier_ScalesEverything()
    {
        var rows = new[]
        {
            Row(10, 3, El(350, 30)),
            Row(0, 10, El(350, 30, 80)),
        };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 0.75, 5, 15);
        Assert.Equal(272.5f, g.CardWidth, 4);
        Assert.Equal(64.75f, g.CardHeight, 4);
        AssertRect(new UixRect(5, 12.5f, 262.5f, 22.5f), g.Elements[0].Control);
        AssertRect(new UixRect(5, 41, 60, 15), g.Elements[1].Label);
        AssertRect(new UixRect(5, 37.25f, 60, 22.5f), g.Elements[1].LabelHover);
        AssertRect(new UixRect(71, 37.25f, 196.5f, 22.5f), g.Elements[1].Control);
    }

    [Fact]
    public void Compute_SwitchSize_ScalesWithMultiplier()
    {
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(60, 30, kind: UixJsonElementKind.Switch)) }, 0.5, 10, 0);
        AssertRect(new UixRect(10, 10, 15, 15), g.Elements[0].Control);
        Assert.Equal(35f, g.CardWidth, 4);
        Assert.Equal(35f, g.CardHeight, 4);
    }

    [Fact]
    public void Compute_ToggleGroup_VanillaDoubleScaling()
    {
        var rows = new[] { Row(0, 10, El(40, 100, kind: UixJsonElementKind.ToggleGroup, toggles: 2)) };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 0.5, 10, 0);
        UixJsonElementGeometry e = Assert.Single(g.Elements);
        Assert.Equal(2, e.Toggles.Count);
        AssertRect(new UixRect(10, 10, 10, 21), e.Toggles[0]);
        AssertRect(new UixRect(10, 60, 10, 21), e.Toggles[1]);
        Assert.Equal(30f, g.CardWidth, 4);
        Assert.Equal(91f, g.CardHeight, 4);
    }

    [Fact]
    public void Compute_WorldEditToolBar_15Toggles()
    {
        var rows = new[] { Row(0, 10, El(30, 518, kind: UixJsonElementKind.ToggleGroup, toggles: 15)) };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 5, 0);
        UixJsonElementGeometry e = Assert.Single(g.Elements);
        Assert.Equal(1, e.Key);
        Assert.Equal(15, e.Toggles.Count);
        AssertRect(new UixRect(5, 5, 30, 26), e.Toggles[0]);
        AssertRect(new UixRect(5, 481, 30, 26), e.Toggles[14]);
        for (int i = 1; i < 15; i++)
        {
            Assert.Equal(34f, e.Toggles[i].Y - e.Toggles[i - 1].Y, 4);
        }
        Assert.Equal(40f, g.CardWidth, 4);
        Assert.Equal(512f, g.CardHeight, 4);
    }

    [Fact]
    public void Compute_ToggleGroupWithoutCount_NoToggles_NoFootprint()
    {
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(40, 100, kind: UixJsonElementKind.ToggleGroup)) }, 1, 10, 0);
        Assert.Empty(g.Elements[0].Toggles);
        Assert.Equal(20f, g.CardWidth, 4);
        Assert.Equal(20f, g.CardHeight, 4);
    }

    [Fact]
    public void Compute_NoneKind_AndPaddingLeft()
    {
        var rows = new[] { Row(0, 10, El(100, 30, 20, UixJsonElementKind.None), El(50, 30, paddingLeft: 15)) };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 10, 20);
        AssertRect(new UixRect(10, 10, 20, 30), g.Elements[0].LabelHover);
        AssertRect(new UixRect(38, 10, 0, 0), g.Elements[0].Control);
        AssertRect(new UixRect(145, 10, 50, 30), g.Elements[1].Control);
        Assert.Equal(205f, g.CardWidth, 4);
        Assert.Equal(50f, g.CardHeight, 4);
    }

    // ---------- Keys ----------

    [Fact]
    public void Compute_Keys_CountEveryElementAcrossRowsAndKinds()
    {
        // Vanilla numbers every element (labels, text, buttons, controls) <type>-<n> with one counter across all rows.
        var rows = new[]
        {
            Row(0, 0, El(100, 30, 20, UixJsonElementKind.None), El(80, 30, kind: UixJsonElementKind.TextButton)),
            Row(0, 0, El(60, 30, kind: UixJsonElementKind.Switch)),
            Row(0, 0, El(30, 60, kind: UixJsonElementKind.ToggleGroup, toggles: 2), El(100, 30), El(80, 30, kind: UixJsonElementKind.TextButton)),
        };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 10, 20);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, g.Elements.Select(e => e.Key));
        Assert.Equal(new[] { 0, 0, 1, 2, 2, 2 }, g.Elements.Select(e => e.Row));
        Assert.Equal(new[] { 0, 1, 0, 0, 1, 2 }, g.Elements.Select(e => e.Column));
    }

    [Fact]
    public void Compute_NullRowEntries_Skipped_KeysKeepCounting()
    {
        var rows = new UixJsonRowSpec[] { Row(0, 10, El(50, 30), El(50, 30)), null!, Row(0, 10, El(50, 30)) };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 10, 20);
        Assert.Equal(3, g.Elements.Count);
        Assert.Equal(new[] { 1, 2, 3 }, g.Elements.Select(e => e.Key));
        // The null row adds no height: the third element sits on the second laid-out row.
        AssertRect(new UixRect(10, 50, 50, 30), g.Elements[2].Control);
        Assert.Equal(140f, g.CardWidth, 4);
        Assert.Equal(90f, g.CardHeight, 4);
    }

    [Fact]
    public void Compute_RowWithNullElements_NoElements()
    {
        var rows = new[] { new UixJsonRowSpec(5, 5, null!), Row(0, 0, El(50, 30)) };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 10, 20);
        UixJsonElementGeometry e = Assert.Single(g.Elements);
        Assert.Equal(1, e.Key);
        AssertRect(new UixRect(10, 20, 50, 30), e.Control);
    }

    // ---------- Footprint / sanitising ----------

    [Fact]
    public void Compute_LabelLessRows_FootprintEqualsVanilla()
    {
        // Without labels the converted card is exactly vanilla's background: elements advance by width + 20 (+ left padding),
        // rows stack at their tallest element + paddings, everything x m, plus the padding on each side.
        var rows = new[]
        {
            Row(4, 6, El(100, 30), El(60, 40, paddingLeft: 12), El(70, 20)),
            Row(2, 8, El(250, 36)),
        };
        const double m = 1.25;
        const double p = 7;
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, m, p, 18);
        float rowWidth0 = 100 + 20 + 12 + 60 + 20 + 70;
        float rowWidth1 = 250;
        float expectedW = (float)(p + Math.Max(rowWidth0, rowWidth1) * m + p);
        float expectedH = (float)(p + (4 + 40 + 6 + 2 + 36) * m + p);
        Assert.Equal(expectedW, g.CardWidth, 3);
        Assert.Equal(expectedH, g.CardHeight, 3);
    }

    [Fact]
    public void Compute_LabelCentredOnRow_FootprintNotLargerThanRow()
    {
        // Label line taller than the row is clipped to the row height (never pushes the card down).
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(200, 20, 40)) }, 1, 10, 30);
        AssertRect(new UixRect(10, 10, 40, 20), g.Elements[0].Label);
        Assert.Equal(40f, g.CardHeight, 4);
        // No line height: the label line is the row height.
        UixJsonDialogGeometry g2 = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(200, 20, 40)) }, 1, 10, 0);
        AssertRect(new UixRect(10, 10, 40, 20), g2.Elements[0].Label);
    }

    [Fact]
    public void Compute_EmptyOrNullRows_CardIsTwicePadding()
    {
        UixJsonDialogGeometry empty = UixJsonDialogLayout.Compute(Array.Empty<UixJsonRowSpec>(), 1, 10, 20);
        Assert.Empty(empty.Elements);
        Assert.Equal(20f, empty.CardWidth);
        Assert.Equal(20f, empty.CardHeight);
        UixJsonDialogGeometry none = UixJsonDialogLayout.Compute(null, 1, 10, 20);
        Assert.Empty(none.Elements);
        Assert.Equal(20f, none.CardWidth);
        Assert.Equal(20f, none.CardHeight);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(double.PositiveInfinity)]
    public void Compute_InvalidMultiplier_CountsAsOne(double m)
    {
        var rows = new[] { Row(0, 10, El(300, 30, 50)) };
        Assert.Equal(UixJsonDialogLayout.Compute(rows, 1, 8, 20).CardWidth, UixJsonDialogLayout.Compute(rows, m, 8, 20).CardWidth);
        Assert.Equal(UixJsonDialogLayout.Compute(rows, 1, 8, 20).CardHeight, UixJsonDialogLayout.Compute(rows, m, 8, 20).CardHeight);
        AssertRect(new UixRect(66, 8, 242, 30), UixJsonDialogLayout.Compute(rows, m, 8, 20).Elements[0].Control);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-1d)]
    [InlineData(double.NegativeInfinity)]
    public void Compute_InvalidPadding_IsDefault10(double padding)
    {
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(50, 30)) }, 1, padding, 20);
        Assert.Equal(10f, g.Padding);
        AssertRect(new UixRect(10, 10, 50, 30), g.Elements[0].Control);
        Assert.Equal(70f, g.CardWidth);
        Assert.Equal(50f, g.CardHeight);
    }

    [Fact]
    public void Compute_ZeroPadding_Allowed()
    {
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(50, 30)) }, 1, 0, 20);
        Assert.Equal(0f, g.Padding);
        AssertRect(new UixRect(0, 0, 50, 30), g.Elements[0].Control);
        Assert.Equal(50f, g.CardWidth);
        Assert.Equal(30f, g.CardHeight);
    }

    [Fact]
    public void Compute_NonFiniteElementValues_CountAsZero()
    {
        var rows = new[] { Row(float.NaN, float.PositiveInfinity, El(float.NaN, 30, float.NaN, paddingLeft: float.NaN), El(40, float.NaN)) };
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(rows, 1, 10, 20);
        AssertRect(new UixRect(10, 10, 0, 30), g.Elements[0].Control);
        Assert.Equal(default, g.Elements[0].Label);
        AssertRect(new UixRect(30, 10, 40, 0), g.Elements[1].Control);
        Assert.Equal(80f, g.CardWidth);
        Assert.Equal(50f, g.CardHeight);
    }

    [Fact]
    public void Compute_LabelWiderThanElement_ControlWidthClampedToZero()
    {
        UixJsonDialogGeometry g = UixJsonDialogLayout.Compute(new[] { Row(0, 0, El(40, 30, 50)) }, 1, 10, 20);
        AssertRect(new UixRect(68, 10, 0, 30), g.Elements[0].Control);
    }

    // ---------- LabelWidth ----------

    [Theory]
    [InlineData(150d, 2d, 0.75d, 101f)]
    [InlineData(double.NaN, 1d, 1d, 1f)]
    [InlineData(-5d, 1d, 1d, 1f)]
    [InlineData(100d, 0d, -1d, 101f)]
    [InlineData(100d, double.NaN, double.PositiveInfinity, 101f)]
    [InlineData(0d, 1d, 1d, 1f)]
    public void LabelWidth_ExactNumbers(double measured, double guiScale, double m, float expected)
    {
        Assert.Equal(expected, UixJsonDialogLayout.LabelWidth(measured, guiScale, m), 4);
    }

    // ---------- LabelTextRect ----------

    [Theory]
    [InlineData(0f, 20f)]
    [InlineData(50f, 0f)]
    [InlineData(-3f, 20f)]
    [InlineData(50f, -1f)]
    public void LabelTextRect_EmptyLabel_ReturnedUnchanged(float width, float height)
    {
        var label = new UixRect(10f, 20f, width, height);
        Assert.Equal(label, UixJsonDialogLayout.LabelTextRect(label, 30f, 1.5));
    }

    [Theory]
    [InlineData(1d, 108f)]
    [InlineData(1.5d, 112f)]
    public void LabelTextRect_Width_IsLabelPlusGapTimesMultiplier(double m, float expectedWidth)
    {
        UixRect r = UixJsonDialogLayout.LabelTextRect(new UixRect(10f, 20f, 100f, 30f), 20f, m);
        Assert.Equal(expectedWidth, r.Width, 4);
        Assert.Equal(10f, r.X, 4);
    }

    [Fact]
    public void LabelTextRect_LineTallerThanLabel_TakesLineHeight_Centred()
    {
        UixRect r = UixJsonDialogLayout.LabelTextRect(new UixRect(10f, 20f, 100f, 16f), 24f, 1);
        AssertRect(new UixRect(10f, 16f, 108f, 24f), r); // Y moves up by (24 - 16) / 2
    }

    [Fact]
    public void LabelTextRect_LabelTallerThanLine_KeepsYAndHeight()
    {
        UixRect r = UixJsonDialogLayout.LabelTextRect(new UixRect(10f, 20f, 100f, 40f), 24f, 1);
        AssertRect(new UixRect(10f, 20f, 108f, 40f), r);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0d)]
    [InlineData(-2d)]
    [InlineData(double.PositiveInfinity)]
    public void LabelTextRect_InvalidMultiplier_TreatedAsOne(double m)
    {
        UixRect r = UixJsonDialogLayout.LabelTextRect(new UixRect(10f, 20f, 100f, 30f), 20f, m);
        AssertRect(new UixRect(10f, 20f, 108f, 30f), r);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void LabelTextRect_NonFiniteLineHeight_Ignored(float lineHeight)
    {
        UixRect r = UixJsonDialogLayout.LabelTextRect(new UixRect(10f, 20f, 100f, 16f), lineHeight, 1);
        AssertRect(new UixRect(10f, 20f, 108f, 16f), r);
    }

    // ---------- SplitDynamicSelect ----------

    [Fact]
    public void SplitDynamicSelect_ValuesNamesCurrent()
    {
        (string[] values, string[] names, string current) = UixJsonDialogLayout.SplitDynamicSelect("0||1\nA||B\n1");
        Assert.Equal(new[] { "0", "1" }, values);
        Assert.Equal(new[] { "A", "B" }, names);
        Assert.Equal("1", current);
    }

    [Fact]
    public void SplitDynamicSelect_SingleEntry_EmptyCurrent()
    {
        (string[] values, string[] names, string current) = UixJsonDialogLayout.SplitDynamicSelect("a\nb\n");
        Assert.Equal(new[] { "a" }, values);
        Assert.Equal(new[] { "b" }, names);
        Assert.Equal("", current);
    }

    [Fact]
    public void SplitDynamicSelect_Malformed_ThrowsLikeVanilla()
    {
        Assert.Throws<IndexOutOfRangeException>(() => UixJsonDialogLayout.SplitDynamicSelect("a"));
        Assert.Throws<IndexOutOfRangeException>(() => UixJsonDialogLayout.SplitDynamicSelect("a\nb"));
        Assert.Throws<ArgumentNullException>(() => UixJsonDialogLayout.SplitDynamicSelect(null!));
    }

    // ---------- Allow-list ----------

    [Fact]
    public void AllowList_Contents()
    {
        Assert.Equal(new[] { "tpManager" }, UixJsonDialogLayout.AllowedCodes);
        Assert.Equal(new[] { "worldedit-" }, UixJsonDialogLayout.AllowedPrefixes);
    }

    [Theory]
    [InlineData("tpManager")]
    [InlineData("TPMANAGER")]
    [InlineData("tpmanager")]
    [InlineData("worldedit-toolbar")]
    [InlineData("WorldEdit-Settings")]
    [InlineData("worldedit-controls")]
    [InlineData("worldedit-tooloptions-move")]
    [InlineData("WORLDEDIT-X")]
    public void IsAllowed_KnownVanillaDialogs_Convert(string code)
    {
        Assert.True(UixJsonDialogLayout.IsAllowed(code));
    }

    [Theory]
    [InlineData("worldedit-")]
    [InlineData("worldedit")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("mymod-dialog")]
    [InlineData("xworldedit-toolbar")]
    [InlineData("tpManager2")]
    [InlineData(" tpManager")]
    [InlineData("tpManager ")]
    [InlineData("worldedit_toolbar")]
    public void IsAllowed_AnythingElse_StaysVanilla(string? code)
    {
        Assert.False(UixJsonDialogLayout.IsAllowed(code));
    }
}
