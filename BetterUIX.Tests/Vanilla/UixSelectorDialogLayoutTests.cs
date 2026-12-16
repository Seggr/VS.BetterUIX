using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixSelectorDialogLayoutTests
{
    private const float TP = UixSelectorDialogLayout.ToolModePadding;
    private const float RP = UixSelectorDialogLayout.RecipePadding;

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

    /// <summary>The dialog's content area (dialog minus <paramref name="padding"/> on every side).</summary>
    private static UixRect ContentArea(float width, float height, float padding) =>
        new(padding, padding, width - 2 * padding, height - 2 * padding);

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchHandover()
    {
        Assert.Equal(51f, UixSelectorDialogLayout.Pitch);
        Assert.Equal(4096, UixSelectorDialogLayout.MaxCount);
        Assert.Equal(10f, UixSelectorDialogLayout.ToolModePadding);
        Assert.Equal(5f, UixSelectorDialogLayout.ToolModeLineGap);
        Assert.Equal(56f, UixSelectorDialogLayout.ToolModeLinePitch);
        Assert.Equal(6f, UixSelectorDialogLayout.ToolModeNameGap);
        Assert.Equal(25f, UixSelectorDialogLayout.ToolModeNameHeight);
        Assert.Equal(10f, UixSelectorDialogLayout.RecipePadding);
        Assert.Equal(22f, UixSelectorDialogLayout.RecipeContentTop);
        Assert.Equal(UixDialogShellLayout.ContentTop, UixSelectorDialogLayout.RecipePadding + UixSelectorDialogLayout.RecipeContentTop);
        Assert.Equal(7, UixSelectorDialogLayout.RecipeMaxColumns);
        Assert.Equal(300f, UixSelectorDialogLayout.RecipeMinContentWidth);
        Assert.Equal(4f, UixSelectorDialogLayout.RecipeInsetPadding);
        Assert.Equal(6f, UixSelectorDialogLayout.RecipeNameGap);
        Assert.Equal(4f, UixSelectorDialogLayout.RecipeTextGap);
        Assert.Equal(24f, UixSelectorDialogLayout.RecipeNameHeight);
        Assert.Equal(48f, UixSelectorDialogLayout.RecipeDescriptionHeight);
        Assert.Equal(20f, UixSelectorDialogLayout.RecipeIngredientHeight);
    }

    [Fact]
    public void Pitch_MatchesSkillItemGridPitch()
    {
        Assert.Equal(UixSkillItemGridLayout.Pitch, (double)UixSelectorDialogLayout.Pitch);
        Assert.Equal(UixSkillItemGridLayout.MaxCount, UixSelectorDialogLayout.MaxCount);
    }

    // ---------- Tool mode ----------

    [Fact]
    public void ToolMode_OneLineOfFour_ExactNumbers()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 4 }, 0f);
        Assert.Equal(4, l.Columns);
        Assert.Equal(1, l.Lines);
        AssertRect(new UixRect(10, 67, 204, 25), l.Name);
        Assert.Equal(224f, l.Width);
        Assert.Equal(102f, l.Height);
    }

    [Fact]
    public void ToolMode_ThreeLines_ExactNumbers()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 3, 5, 2 }, 0f);
        Assert.Equal(5, l.Columns);
        Assert.Equal(3, l.Lines);
        Assert.Equal(10f + 3 * 51f + 2 * 5f + 6f, l.Name.Y);
        Assert.Equal(179f, l.Name.Y);
        Assert.Equal(255f, l.Name.Width);
        Assert.Equal(275f, l.Width);
        Assert.Equal(214f, l.Height);
    }

    [Fact]
    public void ToolMode_WideName_WidensContentByOne()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 2 }, 300f);
        Assert.Equal(301f, l.Name.Width);
        Assert.Equal(321f, l.Width);
        Assert.Equal(2, l.Columns);
    }

    [Theory]
    [InlineData(1, 0f, 51f)]
    [InlineData(4, 0f, 204f)]
    [InlineData(4, 203f, 204f)]
    [InlineData(4, 203.5f, 204.5f)]
    [InlineData(4, 250f, 251f)]
    [InlineData(12, 100f, 612f)]
    public void ToolMode_ContentWidth_MatchesVanilla(int count, float nameWidth, float expected)
    {
        // Vanilla ComposeDialog: num3 = max(cols * (48 + 3), textWidth / GUIScale + 1).
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { count }, nameWidth);
        Assert.Equal(Math.Max(count * 51f, nameWidth + 1f), expected);
        Assert.Equal(expected, l.Name.Width, 4);
        Assert.Equal(expected + 2 * TP, l.Width, 4);
    }

    [Fact]
    public void ToolMode_Null_OneEmptyLine()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(null, 0f);
        Assert.Equal(1, l.Lines);
        Assert.Equal(1, l.Columns);
        Assert.Equal(51f, l.Name.Width);
        Assert.Equal(71f, l.Width);
        Assert.Equal(102f, l.Height);
    }

    [Fact]
    public void ToolMode_Empty_SameAsNull()
    {
        Assert.Equal(UixSelectorDialogLayout.ToolMode(null, 0f), UixSelectorDialogLayout.ToolMode(Array.Empty<int>(), 0f));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(int.MinValue)]
    [InlineData(0)]
    public void ToolMode_NonPositiveCounts_ColumnsAtLeastOne(int count)
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { count, count }, 0f);
        Assert.Equal(1, l.Columns);
        Assert.Equal(2, l.Lines);
        Assert.Equal(51f, l.Name.Width);
    }

    [Fact]
    public void ToolMode_EmptyFirstLine_LikeVanillaLinebreakOnFirstMode()
    {
        // Vanilla starts with an empty line and adds one at every Linebreak, so a break on mode 0 yields [0, n].
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 0, 3 }, 0f);
        Assert.Equal(2, l.Lines);
        Assert.Equal(3, l.Columns);
        Assert.Equal(10f + 2 * 51f + 5f + 6f, l.Name.Y);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-50f)]
    [InlineData(-0f)]
    public void ToolMode_InvalidNameWidth_TreatedAsZero(float nameWidth)
    {
        Assert.Equal(UixSelectorDialogLayout.ToolMode(new[] { 4 }, 0f), UixSelectorDialogLayout.ToolMode(new[] { 4 }, nameWidth));
    }

    [Fact]
    public void ToolMode_HugeCounts_ClampedAndFinite()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { int.MaxValue, 3 }, float.MaxValue);
        Assert.Equal(4096, l.Columns);
        Assert.True(float.IsFinite(l.Width) && float.IsFinite(l.Height));
        AssertAllFinite(l.Name);
        // float.MaxValue + 1 is still float.MaxValue: finite name width wins over the grid.
        Assert.True(l.Width > 0f);
    }

    [Fact]
    public void ToolMode_ManyLines_ClampedAndFinite()
    {
        var counts = new int[5000];
        Array.Fill(counts, 2);
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(counts, 0f);
        Assert.Equal(4096, l.Lines);
        Assert.Equal(2, l.Columns);
        Assert.True(float.IsFinite(l.Height));
        Assert.Equal(10f + 4096 * 51f + 4095 * 5f + 6f, l.Name.Y);
    }

    [Theory]
    [InlineData(0, 3, 10, 10, 153, 51)]
    [InlineData(1, 4, 10, 66, 204, 51)]
    [InlineData(2, 3, 10, 122, 153, 51)]
    [InlineData(0, 0, 10, 10, 0, 51)]
    [InlineData(-1, 2, 10, 10, 102, 51)]
    [InlineData(1, -5, 10, 66, 0, 51)]
    public void ToolMode_Line_ExactNumbers(int line, int count, float x, float y, float w, float h)
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 3, 4, 3 }, 0f);
        AssertRect(new UixRect(x, y, w, h), l.Line(line, count));
    }

    [Fact]
    public void ToolMode_Line_HugeArguments_ClampedAndFinite()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 1 }, 0f);
        UixRect r = l.Line(int.MaxValue, int.MaxValue);
        AssertAllFinite(r);
        Assert.Equal(10f + 4096 * 56f, r.Y);
        Assert.Equal(4096 * 51f, r.Width);
    }

    [Fact]
    public void ToolMode_Line_MatchesSkillItemGridSize()
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 5 }, 0f);
        var grid = new UixSkillItemGridLayout(5, 1);
        UixRect r = l.Line(0, 5);
        Assert.Equal(grid.Width, (double)r.Width);
        Assert.Equal(grid.Height, (double)r.Height);
    }

    [Fact]
    public void ToolMode_Line_PitchMatchesVanillaBelowCopy()
    {
        // Vanilla: each grid's bounds = previous.BelowCopy(0, 5) with the grid's fixed height 51.
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 2, 2, 2, 2 }, 0f);
        for (int k = 1; k < 4; k++)
        {
            Assert.Equal(l.Line(k - 1, 2).Bottom + 5f, l.Line(k, 2).Y);
        }
    }

    public static TheoryData<int[], float> ToolModeShapes() => new()
    {
        { new[] { 1 }, 0f },
        { new[] { 4 }, 0f },
        { new[] { 3, 5, 2 }, 0f },
        { new[] { 2 }, 300f },
        { new[] { 0, 3 }, 50f },
        { new[] { 10, 10, 10, 10, 10, 10 }, 120f },
        { new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }, 0f },
    };

    [Theory]
    [MemberData(nameof(ToolModeShapes))]
    public void ToolMode_LinesAndNameInsideContentArea_NoOverlap(int[] counts, float nameWidth)
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(counts, nameWidth);
        UixRect content = ContentArea(l.Width, l.Height, TP);
        Assert.True(content.Contains(l.Name), $"name {l.Name} in {content}");
        UixRect? previous = null;
        for (int k = 0; k < counts.Length; k++)
        {
            UixRect line = l.Line(k, counts[k]);
            Assert.True(content.Contains(line), $"line {k} {line} in {content}");
            Assert.True(line.Bottom <= l.Name.Y, $"line {k} {line} overlaps name {l.Name}");
            if (previous is { } p)
            {
                Assert.True(p.Bottom <= line.Y, $"line {k - 1} {p} overlaps line {k} {line}");
            }
            previous = line;
        }
        Assert.Equal(l.Height - TP, l.Name.Bottom, 4);
    }

    // ---------- Row / caption centring (STYLE-GUIDE §7.6) ----------

    [Fact]
    public void ToolMode_NameWiderThanLine_LineCentred()
    {
        // Prospecting pick: two modes under a long caption. Content 301, row 102 (visible slots 99): floor((301 - 99) / 2) = 101.
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 2 }, 300f);
        Assert.Equal(101f, l.GridOffsetX);
        AssertRect(new UixRect(TP + 101f, TP, 102, 51), l.Line(0, 2));
        float visibleRight = l.Line(0, 2).X + 2 * 51f - 3f;
        Assert.Equal(l.Line(0, 2).X - TP, TP + 301f - visibleRight, 4);
        // The caption keeps spanning the content (it is centred when drawn).
        AssertRect(new UixRect(TP, TP + 51f + 6f, 301, 25), l.Name);
    }

    [Theory]
    [InlineData(4, 0f)]
    [InlineData(4, 100f)]
    [InlineData(4, 203f)]
    [InlineData(12, 100f)]
    public void ToolMode_LineAtLeastAsWideAsName_OffsetZero(int count, float nameWidth)
    {
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { count }, nameWidth);
        Assert.Equal(0f, l.GridOffsetX);
        Assert.Equal(TP, l.Line(0, count).X);
    }

    [Fact]
    public void ToolMode_NameOneUnitWider_CentresVisibleSlots()
    {
        // Content 205, row 204 (visible 201): floor(4 / 2) = 2.
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 4 }, 204f);
        Assert.Equal(2f, l.GridOffsetX);
    }

    [Fact]
    public void ToolMode_MultipleLines_CentredAsOneBlock()
    {
        // Content 401, block 5 x 51 = 255 (visible 252): floor(149 / 2) = 74 for every line, short ones included.
        UixToolModeLayout l = UixSelectorDialogLayout.ToolMode(new[] { 3, 5, 2 }, 400f);
        Assert.Equal(74f, l.GridOffsetX);
        Assert.Equal(TP + 74f, l.Line(0, 3).X);
        Assert.Equal(TP + 74f, l.Line(1, 5).X);
        Assert.Equal(TP + 74f, l.Line(2, 2).X);
    }

    [Theory]
    [InlineData(301f, 102f, 3f, 101f)]
    [InlineData(205f, 204f, 3f, 2f)]
    [InlineData(204f, 204f, 3f, 0f)]
    [InlineData(100f, 204f, 3f, 0f)]
    [InlineData(300f, 102f, 0f, 99f)]
    [InlineData(300f, 102f, -3f, 99f)]
    [InlineData(300f, 2f, 3f, 150f)]
    [InlineData(300f, 0f, 3f, 0f)]
    [InlineData(300f, -51f, 3f, 0f)]
    [InlineData(float.NaN, 102f, 3f, 0f)]
    [InlineData(float.PositiveInfinity, 102f, 3f, 0f)]
    [InlineData(300f, float.NaN, 3f, 0f)]
    public void RowOffset_CentresNarrowRows_ZeroOtherwise(float content, float row, float padding, float expected)
    {
        float offset = UixSelectorDialogLayout.RowOffset(content, row, padding);
        Assert.Equal(expected, offset);
        Assert.Equal(MathF.Floor(offset), offset);
    }

    [Theory]
    [InlineData(300f, 100f, 100f)]
    [InlineData(301f, 100f, 101f)]
    [InlineData(101f, 100f, 1f)]
    [InlineData(300.75f, 99.5f, 101f)]
    [InlineData(100f, 100f, 0f)]
    [InlineData(100f, 150f, 0f)]
    [InlineData(100f, 0f, 0f)]
    [InlineData(100f, -5f, 0f)]
    [InlineData(100f, float.NaN, 0f)]
    [InlineData(float.NaN, 10f, 0f)]
    [InlineData(float.PositiveInfinity, 10f, 0f)]
    public void CaptionOffset_CentresNarrowCaptions_ZeroOtherwise(float box, float text, float expected)
    {
        Assert.Equal(expected, UixSelectorDialogLayout.CaptionOffset(box, text));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(1.25f)]
    [InlineData(1.375f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void CaptionOffset_WholeDevicePixel_AtEveryGuiScale(float scale)
    {
        // The box is the tool mode name (content 301 unscaled); captions of every width land on a whole pixel and stay inside.
        float box = 301f * scale;
        for (float text = 1f; text < box; text += 7.3f)
        {
            float offset = UixSelectorDialogLayout.CaptionOffset(box, text);
            Assert.Equal(MathF.Floor(offset), offset);
            Assert.True(offset >= 0f && offset + text <= box + 1f, $"text {text} at {offset} in {box}");
            Assert.True(MathF.Abs(offset + text / 2f - box / 2f) <= 0.5f, $"text {text} at {offset} is off centre in {box}");
        }
    }

    // ---------- Recipe selector ----------

    [Fact]
    public void RecipeSelector_One_ExactNumbers()
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(1);
        Assert.Equal(1, l.Columns);
        Assert.Equal(1, l.Rows);
        AssertRect(new UixRect(10, 32, 300, 59), l.Inset);
        AssertRect(new UixRect(136, 36, 51, 51), l.Grid);
        AssertRect(new UixRect(10, 97, 300, 24), l.Name);
        AssertRect(new UixRect(10, 125, 300, 48), l.Description);
        AssertRect(new UixRect(10, 177, 300, 20), l.Ingredient);
        Assert.Equal(320f, l.Width);
        Assert.Equal(207f, l.Height);
    }

    [Fact]
    public void RecipeSelector_Seven_ExactNumbers()
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(7);
        Assert.Equal(7, l.Columns);
        Assert.Equal(1, l.Rows);
        Assert.Equal(365f, l.Inset.Width);
        Assert.Equal(357f, l.Grid.Width);
        Assert.Equal(15f, l.Grid.X); // R9: 10 + floor((365 - 354) / 2)
        Assert.Equal(385f, l.Width);
        Assert.Equal(207f, l.Height);
    }

    [Fact]
    public void RecipeSelector_Eight_SecondRowShiftsEverythingBy51()
    {
        UixRecipeSelectorLayout seven = UixSelectorDialogLayout.RecipeSelector(7);
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(8);
        Assert.Equal(7, l.Columns);
        Assert.Equal(2, l.Rows);
        Assert.Equal(110f, l.Inset.Height);
        Assert.Equal(102f, l.Grid.Height);
        Assert.Equal(seven.Name.Y + 51f, l.Name.Y);
        Assert.Equal(seven.Description.Y + 51f, l.Description.Y);
        Assert.Equal(seven.Ingredient.Y + 51f, l.Ingredient.Y);
        Assert.Equal(seven.Height + 51f, l.Height);
        Assert.Equal(seven.Width, l.Width);
    }

    [Theory]
    [InlineData(1, 1, 1, 320f)]
    [InlineData(2, 2, 1, 320f)]
    [InlineData(5, 5, 1, 320f)]   // 255 + 8 < 300
    [InlineData(6, 6, 1, 334f)]   // 306 + 8
    [InlineData(7, 7, 1, 385f)]
    [InlineData(8, 7, 2, 385f)]
    [InlineData(14, 7, 2, 385f)]
    [InlineData(15, 7, 3, 385f)]
    [InlineData(42, 7, 6, 385f)]  // 6 rows: the last count that does not scroll
    [InlineData(43, 7, 7, 403f)]  // scrolls: + scrollbar gap 4 + scrollbar 14
    [InlineData(49, 7, 7, 403f)]
    [InlineData(50, 7, 8, 403f)]
    public void RecipeSelector_ColumnsRowsWidth(int count, int cols, int rows, float width)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
        Assert.Equal(cols, l.Columns);
        Assert.Equal(rows, l.Rows);
        Assert.Equal(width, l.Width, 4);
        // The inset holds at most RecipeMaxVisibleRows (6) rows; more scroll.
        Assert.Equal(Math.Min(rows, 6) * 51f + 2 * UixSelectorDialogLayout.RecipeInsetPadding, l.Inset.Height, 4);
    }

    [Fact]
    public void RecipeSelector_ColumnsAndRows_MatchVanillaFormula()
    {
        // Vanilla SetupDialog: num = max(1, n); cols = min(num, 7); rows = (int)Math.Ceiling((float)num / cols).
        for (int n = -3; n <= 500; n++)
        {
            int num = Math.Max(1, n);
            int cols = Math.Min(num, 7);
            int rows = (int)Math.Ceiling((float)num / (float)cols);
            UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(n);
            Assert.True(cols == l.Columns && rows == l.Rows, $"n {n}: vanilla {cols}x{rows}, ours {l.Columns}x{l.Rows}");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void RecipeSelector_NonPositive_AsOne(int count)
    {
        Assert.Equal(UixSelectorDialogLayout.RecipeSelector(1), UixSelectorDialogLayout.RecipeSelector(count));
    }

    [Fact]
    public void RecipeSelector_IntMaxValue_ClampedToMaxCount()
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(int.MaxValue);
        Assert.Equal(UixSelectorDialogLayout.RecipeSelector(4096), l);
        Assert.Equal(7, l.Columns);
        Assert.Equal(586, l.Rows); // ceil(4096 / 7)
        Assert.True(float.IsFinite(l.Width) && float.IsFinite(l.Height));
        foreach (UixRect r in new[] { l.Inset, l.Grid, l.Name, l.Description, l.Ingredient })
        {
            AssertAllFinite(r);
        }
    }

    [Fact]
    public void RecipeSelector_AboveMaxCount_SameAsMaxCount()
    {
        Assert.Equal(UixSelectorDialogLayout.RecipeSelector(4096), UixSelectorDialogLayout.RecipeSelector(4097));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(20)]
    [InlineData(4096)]
    public void RecipeSelector_GridMatchesSkillItemGridSize(int count)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
        var grid = new UixSkillItemGridLayout(l.Columns, l.Rows);
        Assert.Equal(grid.Width, (double)l.Grid.Width, 3);
        Assert.Equal(grid.Height, (double)l.Grid.Height, 3);
        Assert.True(grid.CellCount >= Math.Max(1, count));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(14)]
    [InlineData(15)]
    [InlineData(100)]
    public void RecipeSelector_VisibleSlotsCentredInInset(int count)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
        float visibleRight = l.Grid.Right - 3f; // the last pitch carries a trailing 3-unit padding
        // R9 floor centring in whole units: the left margin is floor((inset - visible) / 2), an odd leftover unit goes right.
        float left = l.Grid.X - l.Inset.X;
        float right = l.Inset.Right - visibleRight;
        Assert.Equal(UixPixel.CenterUnscaled(l.Inset.Width, visibleRight - l.Grid.X), left, 4);
        Assert.Equal(MathF.Floor(left), left);
        Assert.InRange(right - left, 0f, 1f);
        Assert.Equal(l.Inset.Width - (visibleRight - l.Grid.X), left + right, 4);
        Assert.Equal(l.Inset.Y + UixSelectorDialogLayout.RecipeInsetPadding, l.Grid.Y, 4);
        // The visible slots end at the inset padding plus the trailing 3-unit padding: the grid's last pitch when everything is
        // shown, the clip's bottom (the last visible row's slots) when the grid scrolls.
        float visibleBottom = l.IsScrollable ? l.Clip.Bottom : l.Grid.Bottom - 3f;
        Assert.Equal(l.Inset.Bottom - UixSelectorDialogLayout.RecipeInsetPadding - 3f, visibleBottom, 4);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(15)]
    [InlineData(60)]
    [InlineData(4096)]
    public void RecipeSelector_Structure_InsideContentArea_InOrder_NoOverlap(int count)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
        UixRect content = ContentArea(l.Width, l.Height, RP);
        // The viewport (the grid itself unless it scrolls) sits in the inset; a scrolling grid is taller than it by design.
        Assert.True(l.Inset.Contains(l.Clip), $"clip {l.Clip} in inset {l.Inset}");
        if (!l.IsScrollable)
        {
            Assert.True(l.Inset.Contains(l.Grid), $"grid {l.Grid} in inset {l.Inset}");
        }
        foreach (UixRect r in new[] { l.Inset, l.Clip, l.Scrollbar, l.Name, l.Description, l.Ingredient })
        {
            Assert.True(content.Contains(r), $"{r} in {content}");
        }
        Assert.True(l.Inset.Bottom <= l.Name.Y);
        Assert.True(l.Name.Bottom <= l.Description.Y);
        Assert.True(l.Description.Bottom <= l.Ingredient.Y);
        Assert.Equal(l.Inset.Bottom + UixSelectorDialogLayout.RecipeNameGap, l.Name.Y, 3);
        Assert.Equal(l.Name.Bottom + 4f, l.Description.Y, 3);
        Assert.Equal(l.Description.Bottom + 4f, l.Ingredient.Y, 3);
        Assert.Equal(l.Height - RP, l.Ingredient.Bottom, 3);
        Assert.Equal(RP + UixSelectorDialogLayout.RecipeContentTop, l.Inset.Y);
        // Texts span the full content width: the inset plus (when it scrolls) the scrollbar part.
        float contentWidth = l.IsScrollable ? l.Scrollbar.Right - l.Inset.X : l.Inset.Width;
        Assert.Equal(content.Width, contentWidth, 3);
        Assert.Equal(contentWidth, l.Name.Width);
        Assert.Equal(contentWidth, l.Description.Width);
        Assert.Equal(contentWidth, l.Ingredient.Width);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(30)]
    public void RecipeSelector_ContentAtLeastVanillaWidth(int count)
    {
        // Vanilla fixedWidth = max(300, cols * 51); ours adds the inset padding, never narrower.
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
        Assert.True(l.Inset.Width >= Math.Max(300f, l.Columns * 51f));
    }

    // ---------- Recipe selector: scrolling above RecipeMaxVisibleRows rows ----------

    [Fact]
    public void RecipeSelector_ScrollConstants()
    {
        Assert.Equal(6, UixSelectorDialogLayout.RecipeMaxVisibleRows);
        Assert.Equal(4f, UixSelectorDialogLayout.RecipeScrollbarGap);
        Assert.Equal(14f, UixSelectorDialogLayout.RecipeScrollbarWidth);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixSelectorDialogLayout.RecipeScrollbarGap);
        Assert.Equal(UixScrollbarStyles.FullLane, UixSelectorDialogLayout.RecipeScrollbarWidth);
    }

    /// <summary>The recipe selector before the scrolling change (every row shown), recomputed from the constants.</summary>
    private static (float Width, float Height, UixRect Inset, UixRect Grid, UixRect Name, UixRect Description, UixRect Ingredient)
        OldRecipeSelector(int count)
    {
        int n = Math.Max(1, count);
        int columns = Math.Min(n, 7);
        int rows = (n + columns - 1) / columns;
        float gridWidth = columns * 51f;
        float contentWidth = Math.Max(300f, gridWidth + 8f);
        var inset = new UixRect(10f, 32f, contentWidth, rows * 51f + 8f);
        var grid = new UixRect(inset.X + UixPixel.CenterUnscaled(contentWidth, gridWidth - 3f), inset.Y + 4f, gridWidth, rows * 51f);
        var name = new UixRect(10f, inset.Bottom + 6f, contentWidth, 24f);
        var description = new UixRect(10f, name.Bottom + 4f, contentWidth, 48f);
        var ingredient = new UixRect(10f, description.Bottom + 4f, contentWidth, 20f);
        return (contentWidth + 20f, ingredient.Bottom + 10f, inset, grid, name, description, ingredient);
    }

    [Fact]
    public void RecipeSelector_UpToSixRows_IdenticalToOldLayout_NotScrollable()
    {
        for (int count = 1; count <= 42; count++)
        {
            UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
            var old = OldRecipeSelector(count);
            Assert.True(l.Rows <= 6, $"count {count}: {l.Rows} rows");
            Assert.Equal(old.Width, l.Width);
            Assert.Equal(old.Height, l.Height);
            AssertRect(old.Inset, l.Inset);
            AssertRect(old.Grid, l.Grid);
            AssertRect(old.Name, l.Name);
            AssertRect(old.Description, l.Description);
            AssertRect(old.Ingredient, l.Ingredient);
            Assert.False(l.IsScrollable, $"count {count}");
            Assert.Equal(l.Rows, l.VisibleRows);
            Assert.Equal(l.Grid, l.Clip);
            Assert.Equal(0f, l.Scrollbar.Width);
            Assert.Equal(0f, l.MaxScroll);
            Assert.Equal(l.Rows * 51f, l.ContentHeight);
            Assert.Equal(0f, l.ClampScroll(100f));
            Assert.Equal((0, l.Rows), l.VisibleRowRange(0f));
            Assert.Equal((0, l.Rows), l.VisibleRowRange(1000f));
            Assert.Equal((0, l.Rows), l.VisibleRowRange(float.NaN));
        }
    }

    [Fact]
    public void RecipeSelector_FortyThree_ScrollingExactNumbers()
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(43);
        Assert.Equal(7, l.Columns);
        Assert.Equal(7, l.Rows);
        Assert.Equal(6, l.VisibleRows);
        Assert.True(l.IsScrollable);
        // Content width max(300, 357 + 8 + 4 + 14) = 383; the inset spans it minus the scrollbar part (365).
        AssertRect(new UixRect(10, 32, 365, 314), l.Inset);     // 6 * 51 + 8
        AssertRect(new UixRect(15, 36, 357, 357), l.Grid);      // all 7 rows; R9: 10 + floor((365 - 354) / 2)
        AssertRect(new UixRect(15, 36, 357, 303), l.Clip);      // 6 * 51 - 3
        AssertRect(new UixRect(379, 32, 14, 314), l.Scrollbar); // inset.Right + 4
        AssertRect(new UixRect(10, 352, 383, 24), l.Name);
        AssertRect(new UixRect(10, 380, 383, 48), l.Description);
        AssertRect(new UixRect(10, 432, 383, 20), l.Ingredient);
        Assert.Equal(403f, l.Width);
        Assert.Equal(462f, l.Height);
        Assert.Equal(357f, l.ContentHeight);
        Assert.Equal(51f, l.MaxScroll);
        Assert.Equal(l.Width - RP, l.Scrollbar.Right);
    }

    [Theory]
    [InlineData(43)]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(4096)]
    public void RecipeSelector_Scrolling_HeightCappedAtSixRows_GeometryConsistent(int count)
    {
        UixRecipeSelectorLayout six = UixSelectorDialogLayout.RecipeSelector(42);
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(count);
        Assert.True(l.IsScrollable);
        Assert.Equal(6, l.VisibleRows);
        Assert.Equal(six.Height, l.Height);
        AssertRect(six.Inset, l.Inset);
        Assert.Equal(six.Width + 18f, l.Width);
        Assert.Equal(6 * 51f + 8f, l.Inset.Height);
        Assert.Equal(6 * 51f - 3f, l.Clip.Height);
        Assert.Equal(l.Grid.X, l.Clip.X);
        Assert.Equal(l.Grid.Y, l.Clip.Y);
        Assert.Equal(l.Grid.Width, l.Clip.Width);
        Assert.Equal(l.Rows * 51f, l.Grid.Height);
        Assert.Equal(l.Inset.Right + 4f, l.Scrollbar.X);
        Assert.Equal(14f, l.Scrollbar.Width);
        Assert.Equal(l.Inset.Y, l.Scrollbar.Y);
        Assert.Equal(l.Inset.Height, l.Scrollbar.Height);
        Assert.Equal((l.Rows - 6) * 51f, l.MaxScroll);
        Assert.Equal(l.Rows * 51f, l.ContentHeight);
        // At the end the last row's slots end exactly at the clip's bottom.
        Assert.Equal(l.Clip.Height, l.ContentHeight - 3f - l.MaxScroll, 3);
    }

    [Theory]
    [InlineData(float.NaN, 0f)]
    [InlineData(-1f, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(25.5f, 25.5f)]
    [InlineData(204f, 204f)]
    [InlineData(205f, 204f)]
    [InlineData(float.PositiveInfinity, 204f)]
    [InlineData(float.MaxValue, 204f)]
    public void RecipeSelector_ClampScroll_TenRows(float offset, float expected)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(70); // 7 x 10, max scroll 4 * 51 = 204
        Assert.Equal(10, l.Rows);
        Assert.Equal(204f, l.MaxScroll);
        Assert.Equal(expected, l.ClampScroll(offset));
    }

    [Theory]
    [InlineData(0f, 0, 6)]       // ceil(303 / 51) = 6
    [InlineData(25f, 0, 7)]      // ceil(328 / 51) = 7: row 6 peeks in
    [InlineData(51f, 1, 7)]
    [InlineData(102f, 2, 8)]
    [InlineData(204f, 4, 10)]    // max: ceil(507 / 51) = 10
    [InlineData(1e9f, 4, 10)]    // clamped to max
    [InlineData(float.PositiveInfinity, 4, 10)]
    [InlineData(-50f, 0, 6)]     // clamped to 0
    [InlineData(float.NaN, 0, 6)]
    public void RecipeSelector_VisibleRowRange_TenRows(float offset, int first, int end)
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(70);
        Assert.Equal((first, end), l.VisibleRowRange(offset));
    }

    [Fact]
    public void RecipeSelector_VisibleRowRange_EverySubPixelOffset_CoversViewport()
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(70);
        for (float offset = 0f; offset <= l.MaxScroll; offset += 0.25f)
        {
            (int first, int end) = l.VisibleRowRange(offset);
            Assert.InRange(first, 0, l.Rows - 1);
            Assert.InRange(end, first + 1, l.Rows);
            Assert.InRange(end - first, 6, 7);
            // The first row's pitch square reaches into the viewport; the last ends at or below its bottom.
            Assert.True((first + 1) * 51f > offset, $"offset {offset}: first {first}");
            Assert.True(end * 51f >= offset + l.Clip.Height, $"offset {offset}: end {end}");
        }
    }

    [Fact]
    public void RecipeSelector_MaxCount_ScrollValuesFinite()
    {
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(4096);
        Assert.Equal(586, l.Rows);
        Assert.Equal(580 * 51f, l.MaxScroll);
        Assert.True(float.IsFinite(l.MaxScroll) && float.IsFinite(l.ContentHeight));
        Assert.Equal(l.MaxScroll, l.ClampScroll(float.PositiveInfinity));
        Assert.Equal((580, 586), l.VisibleRowRange(float.PositiveInfinity));
        Assert.Equal((0, 6), l.VisibleRowRange(0f));
        foreach (UixRect r in new[] { l.Inset, l.Grid, l.Clip, l.Scrollbar, l.Name, l.Description, l.Ingredient })
        {
            AssertAllFinite(r);
        }
        Assert.Equal(UixSelectorDialogLayout.RecipeSelector(int.MaxValue), l);
    }

    [Fact]
    public void RecipeSelector_VisibleRowRange_MatchesSkillItemGridRowsInView()
    {
        // The pure grid's RowsInView over the clip at the scroll offset agrees with the layout's VisibleRowRange.
        UixRecipeSelectorLayout l = UixSelectorDialogLayout.RecipeSelector(100);
        var grid = new UixSkillItemGridLayout(l.Columns, l.Rows);
        for (float offset = 0f; offset <= l.MaxScroll; offset += 7f)
        {
            Assert.Equal(l.VisibleRowRange(offset), grid.RowsInView(offset, l.Clip.Height));
        }
    }
}
