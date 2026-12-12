using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixCharacterStatsDrawerLayoutTests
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

    private const UixStatsDrawerRowKind H = UixStatsDrawerRowKind.Header;
    private const UixStatsDrawerRowKind B = UixStatsDrawerRowKind.Bar;
    private const UixStatsDrawerRowKind V = UixStatsDrawerRowKind.Value;
    private const UixStatsDrawerRowKind N = UixStatsDrawerRowKind.Note;

    /// <summary>Vanilla's default stats: Nutrition heading + 5 bars, Physical heading + 8 values.</summary>
    private static readonly UixStatsDrawerRowKind[] DefaultRows =
        new[] { H }.Concat(Enumerable.Repeat(B, 5)).Concat(new[] { H }).Concat(Enumerable.Repeat(V, 8)).ToArray();

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(260f, UixCharacterStatsDrawerLayout.Width);
        Assert.Equal(10f, UixCharacterStatsDrawerLayout.Padding);
        Assert.Equal(UixDialogShellLayout.Padding, UixCharacterStatsDrawerLayout.Padding);
        Assert.Equal(20f, UixCharacterStatsDrawerLayout.RowHeight);
        Assert.Equal(22f, UixCharacterStatsDrawerLayout.HeaderHeight);
        Assert.Equal(10f, UixCharacterStatsDrawerLayout.SectionGap);
        Assert.Equal(90f, UixCharacterStatsDrawerLayout.BarLabelWidth);
        Assert.Equal(8f, UixCharacterStatsDrawerLayout.BarHeight);
        Assert.Equal(150f, UixCharacterStatsDrawerLayout.ValueLabelWidth);
        Assert.Equal(8f, UixCharacterStatsDrawerLayout.ColumnGap);
        Assert.Equal(14f, UixCharacterStatsDrawerLayout.ToggleWidth);
        Assert.Equal(48f, UixCharacterStatsDrawerLayout.ToggleHeight);
        Assert.True(UixCharacterStatsDrawerLayout.DefaultExpanded);
        Assert.Equal("betteruix-character-stats-drawer", UixCharacterStatsDrawerLayout.StoreKey);
        Assert.Equal(10000f, UixCharacterStatsDrawerLayout.HiddenOffset);
    }

    // ---------- ToggleRect ----------

    [Fact]
    public void ToggleRect_CharacterWindow_CentredOnRightEdge()
    {
        NearRect(new UixRect(405f, 165f, 14f, 48f), UixCharacterStatsDrawerLayout.ToggleRect(405f, 378f));
    }

    [Fact]
    public void ToggleRect_OddHeight_Floored()
    {
        // (379 - 48) / 2 = 165.5 -> 165
        Near(165f, UixCharacterStatsDrawerLayout.ToggleRect(405f, 379f).Y);
    }

    [Theory]
    [InlineData(float.NaN, float.NaN)]
    [InlineData(-5f, -100f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity)]
    [InlineData(0f, 0f)]
    public void ToggleRect_InvalidSizes_TreatedAsZero(float w, float h)
    {
        // Height 0 -> floor((0 - 48) / 2) = -24.
        NearRect(new UixRect(0f, -24f, 14f, 48f), UixCharacterStatsDrawerLayout.ToggleRect(w, h));
    }

    // ---------- Origin ----------

    [Fact]
    public void Origin_FlushWithWindowRightEdge()
    {
        (float x, float y) = UixCharacterStatsDrawerLayout.Origin(10f, 20f, 405f);
        Near(415f, x);
        Near(20f, y);
    }

    [Fact]
    public void Origin_NegativeWidth_TreatedAsZero()
    {
        (float x, float y) = UixCharacterStatsDrawerLayout.Origin(10f, 20f, -50f);
        Near(10f, x);
        Near(20f, y);
    }

    // ---------- Encode / IsExpanded ----------

    [Fact]
    public void Encode_ExpandedAndCollapsed()
    {
        Assert.Equal(new UixGridSize(2, 1), UixCharacterStatsDrawerLayout.Encode(true));
        Assert.Equal(new UixGridSize(1, 1), UixCharacterStatsDrawerLayout.Encode(false));
    }

    [Fact]
    public void IsExpanded_NothingStored_Default()
    {
        Assert.Equal(UixCharacterStatsDrawerLayout.DefaultExpanded, UixCharacterStatsDrawerLayout.IsExpanded(null));
        Assert.True(UixCharacterStatsDrawerLayout.IsExpanded(null));
    }

    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(2, 1, true)]
    [InlineData(5, 3, true)]
    [InlineData(0, 0, false)]
    [InlineData(-1, 1, false)]
    public void IsExpanded_Stored(int columns, int rows, bool expected)
    {
        Assert.Equal(expected, UixCharacterStatsDrawerLayout.IsExpanded(new UixGridSize(columns, rows)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Encode_IsExpanded_RoundTrip(bool expanded)
    {
        Assert.Equal(expanded, UixCharacterStatsDrawerLayout.IsExpanded(UixCharacterStatsDrawerLayout.Encode(expanded)));
    }

    // ---------- ContentHeight ----------

    [Fact]
    public void ContentHeight_NullOrEmpty_Zero()
    {
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.ContentHeight(null));
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.ContentHeight(Array.Empty<UixStatsDrawerRowKind>()));
    }

    [Fact]
    public void ContentHeight_DefaultRows_314()
    {
        // 22 + 5 x 20 + 10 + 22 + 8 x 20
        Near(314f, UixCharacterStatsDrawerLayout.ContentHeight(DefaultRows));
    }

    [Fact]
    public void ContentHeight_WithWetnessNote_334()
    {
        UixStatsDrawerRowKind[] rows = DefaultRows.Concat(new[] { N }).ToArray();
        Near(334f, UixCharacterStatsDrawerLayout.ContentHeight(rows));
    }

    [Fact]
    public void ContentHeight_LeadingHeading_NoGap()
    {
        Near(22f, UixCharacterStatsDrawerLayout.ContentHeight(new[] { H }));
        Near(42f, UixCharacterStatsDrawerLayout.ContentHeight(new[] { H, V }));
    }

    [Fact]
    public void ContentHeight_ConsecutiveHeadings_EachGetsGap()
    {
        // 22 + (10 + 22) + (10 + 22)
        Near(86f, UixCharacterStatsDrawerLayout.ContentHeight(new[] { H, H, H }));
    }

    [Fact]
    public void ContentHeight_RowsOnly_NoGaps()
    {
        Near(60f, UixCharacterStatsDrawerLayout.ContentHeight(new[] { B, V, N }));
    }

    // ---------- Compute: default rows ----------

    [Fact]
    public void Compute_DefaultRows_FitsWithoutScrolling()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);

        Near(260f, g.Width);
        Near(378f, g.Height);
        NearRect(new UixRect(10f, 10f, 240f, 358f), g.Viewport);
        Near(314f, g.ContentHeight);
        Assert.False(g.IsScrollable);
        Assert.Equal(default(UixRect), g.Scrollbar);
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.MaxScroll(g));
        NearRect(new UixRect(260f, 165f, 14f, 48f), g.Toggle);
        Assert.Equal(DefaultRows.Length, g.Rows.Count);
        Assert.Equal(DefaultRows, g.Rows.Select(r => r.Kind).ToArray());
    }

    [Fact]
    public void Compute_DefaultRows_HeadingRows()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);

        UixStatsDrawerRow first = g.Rows[0];
        NearRect(new UixRect(0f, 0f, 240f, 22f), first.Row);
        NearRect(first.Row, first.Label);
        Assert.Equal(default(UixRect), first.Value);

        // Second heading: 22 + 5 x 20 + gap 10 = 132.
        UixStatsDrawerRow second = g.Rows[6];
        NearRect(new UixRect(0f, 132f, 240f, 22f), second.Row);
    }

    [Fact]
    public void Compute_DefaultRows_FirstBarRow()
    {
        UixStatsDrawerRow bar = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows).Rows[1];
        Assert.Equal(B, bar.Kind);
        NearRect(new UixRect(0f, 22f, 240f, 20f), bar.Row);
        NearRect(new UixRect(0f, 22f, 90f, 20f), bar.Label);
        NearRect(new UixRect(98f, 28f, 142f, 8f), bar.Value);
    }

    [Fact]
    public void Compute_DefaultRows_FirstValueRow()
    {
        UixStatsDrawerRow value = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows).Rows[7];
        Assert.Equal(V, value.Kind);
        NearRect(new UixRect(0f, 154f, 150f, 20f), value.Label);
        NearRect(new UixRect(158f, 154f, 82f, 20f), value.Value);
    }

    [Fact]
    public void Compute_RowsAreContiguous_LastRowEndsAtContentHeight()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        Near(g.ContentHeight, g.Rows[^1].Row.Bottom);
    }

    // ---------- Compute: scrolling ----------

    [Fact]
    public void Compute_ShortWindow_Scrolls()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(200f, DefaultRows);

        Assert.True(g.IsScrollable);
        NearRect(new UixRect(10f, 10f, 222f, 180f), g.Viewport); // 240 - 14 - 4
        NearRect(new UixRect(236f, 10f, 14f, 180f), g.Scrollbar);
        Near(134f, UixCharacterStatsDrawerLayout.MaxScroll(g)); // 314 - 180
        NearRect(new UixRect(98f, 28f, 124f, 8f), g.Rows[1].Value);
        NearRect(new UixRect(158f, 154f, 64f, 20f), g.Rows[7].Value);
        Near(222f, g.Rows[0].Row.Width);
        NearRect(new UixRect(260f, 76f, 14f, 48f), g.Toggle); // floor((200 - 48) / 2)
    }

    [Fact]
    public void Compute_ExactFit_NotScrollable()
    {
        // Viewport 314 = content 314.
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(334f, DefaultRows);
        Assert.False(g.IsScrollable);
        Near(240f, g.Viewport.Width);
    }

    [Fact]
    public void Compute_OnePixelShort_Scrolls()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(333f, DefaultRows);
        Assert.True(g.IsScrollable);
        Near(1f, UixCharacterStatsDrawerLayout.MaxScroll(g));
    }

    [Fact]
    public void Compute_NarrowContent_ValueWidthsNeverNegative()
    {
        // Even when scrolling the value column keeps a non-negative width.
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(30f, DefaultRows);
        Assert.All(g.Rows, r => Assert.True(r.Value.Width >= 0f));
    }

    // ---------- Compute: degenerate input ----------

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-10f)]
    [InlineData(0f)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidHeight_MinimumTwoPaddings(float height)
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(height, DefaultRows);
        Near(20f, g.Height);
        Near(0f, g.Viewport.Height);
        Assert.True(g.IsScrollable);
        Near(314f, UixCharacterStatsDrawerLayout.MaxScroll(g));
    }

    [Fact]
    public void Compute_ZeroViewportNoRows_NotScrollable()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(float.NaN, Array.Empty<UixStatsDrawerRowKind>());
        Near(20f, g.Height);
        Assert.False(g.IsScrollable);
        Assert.Empty(g.Rows);
    }

    [Fact]
    public void Compute_NullRows_Empty()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, null);
        Assert.Empty(g.Rows);
        Assert.Equal(0f, g.ContentHeight);
        Assert.False(g.IsScrollable);
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.MaxScroll(g));
    }

    [Fact]
    public void Compute_NoteRow_FullWidthNoValue()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, new[] { V, N });
        UixStatsDrawerRow note = g.Rows[1];
        Assert.Equal(N, note.Kind);
        NearRect(new UixRect(0f, 20f, 240f, 20f), note.Row);
        NearRect(note.Row, note.Label);
        Assert.Equal(default(UixRect), note.Value);
    }

    [Fact]
    public void Compute_KeepsInputOrderAndCount()
    {
        var rows = new[] { V, B, N, H, B, H, H, V };
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, rows);
        Assert.Equal(rows, g.Rows.Select(r => r.Kind).ToArray());
        Assert.Equal(UixCharacterStatsDrawerLayout.ContentHeight(rows), g.ContentHeight);
    }

    [Fact]
    public void MaxScroll_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixCharacterStatsDrawerLayout.MaxScroll(null!));
    }

    // ---------- Compute: extraContentHeight (room for rows other mods add) ----------

    [Fact]
    public void Compute_ExtraContentHeight_DefaultIsZero_SameAsExplicitZero()
    {
        UixCharacterStatsDrawerGeometry implicitZero = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        UixCharacterStatsDrawerGeometry explicitZero = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows, 0f);

        Near(314f, implicitZero.ContentHeight);
        Near(implicitZero.ContentHeight, explicitZero.ContentHeight);
        Assert.Equal(implicitZero.IsScrollable, explicitZero.IsScrollable);
        NearRect(implicitZero.Viewport, explicitZero.Viewport);
        Assert.Equal(implicitZero.Rows, explicitZero.Rows);
    }

    [Fact]
    public void Compute_ExtraContentHeight_AddsToContentHeight_RowsDoNotMove()
    {
        UixCharacterStatsDrawerGeometry plain = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        UixCharacterStatsDrawerGeometry extra = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows, 20f);

        Near(334f, extra.ContentHeight);
        Assert.False(extra.IsScrollable); // 334 <= viewport 358
        Assert.Equal(plain.Rows, extra.Rows);
        // The last own row still ends at the rows' height; the extra room is below it.
        Near(314f, extra.Rows[^1].Row.Bottom);
        Near(0f, UixCharacterStatsDrawerLayout.MaxScroll(extra));
    }

    [Fact]
    public void Compute_ExtraContentHeight_FillingTheViewportExactly_DoesNotScroll()
    {
        // Viewport 358 = rows 314 + extra 44.
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows, 44f);
        Near(358f, g.ContentHeight);
        Assert.False(g.IsScrollable);
        Assert.Equal(default(UixRect), g.Scrollbar);
    }

    [Fact]
    public void Compute_ExtraContentHeight_FlipsIsScrollable_RowsGetNarrowerButKeepTheirY()
    {
        UixCharacterStatsDrawerGeometry plain = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows, 45f);

        Assert.False(plain.IsScrollable);
        Assert.True(g.IsScrollable);
        Near(359f, g.ContentHeight);
        Near(1f, UixCharacterStatsDrawerLayout.MaxScroll(g));
        NearRect(new UixRect(10f, 10f, 222f, 358f), g.Viewport);
        NearRect(new UixRect(236f, 10f, 14f, 358f), g.Scrollbar);
        for (int i = 0; i < DefaultRows.Length; i++)
        {
            Near(plain.Rows[i].Row.Y, g.Rows[i].Row.Y);
            Near(plain.Rows[i].Row.Height, g.Rows[i].Row.Height);
            Near(222f, g.Rows[i].Row.Width);
        }
    }

    [Theory]
    [InlineData(-20f)]
    [InlineData(-0.5f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_ExtraContentHeight_NegativeOrNonFinite_CountsAsZero(float extraHeight)
    {
        UixCharacterStatsDrawerGeometry plain = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows, extraHeight);

        Near(314f, g.ContentHeight);
        Assert.False(g.IsScrollable);
        Assert.Equal(plain.Rows, g.Rows);
    }

    [Fact]
    public void Compute_ExtraContentHeight_WithoutRows_StillCounts()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(100f, null, 120f);
        Assert.Empty(g.Rows);
        Near(120f, g.ContentHeight);
        Assert.True(g.IsScrollable); // viewport 80
        Near(40f, UixCharacterStatsDrawerLayout.MaxScroll(g));
    }

    // ---------- MaxScroll(viewport, content) / Scrolls ----------

    [Theory]
    [InlineData(358f, 314f, 0f)]
    [InlineData(358f, 358f, 0f)]
    [InlineData(358f, 359f, 1f)]
    [InlineData(180f, 314f, 134f)]
    [InlineData(0f, 314f, 314f)]
    [InlineData(-50f, 314f, 314f)]          // negative viewport -> 0
    [InlineData(float.NaN, 314f, 314f)]     // non-finite viewport -> 0
    [InlineData(180f, float.NaN, 0f)]       // non-finite content -> 0
    [InlineData(180f, float.PositiveInfinity, 0f)]
    [InlineData(180f, -10f, 0f)]
    public void MaxScroll_ViewportAndContent(float viewport, float content, float expected)
    {
        Near(expected, UixCharacterStatsDrawerLayout.MaxScroll(viewport, content));
    }

    [Fact]
    public void MaxScroll_Geometry_EqualsViewportContentOverload()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(200f, DefaultRows, 30f);
        Near(UixCharacterStatsDrawerLayout.MaxScroll(g.Viewport.Height, g.ContentHeight), UixCharacterStatsDrawerLayout.MaxScroll(g));
        Near(164f, UixCharacterStatsDrawerLayout.MaxScroll(g)); // 344 - 180
    }

    [Theory]
    [InlineData(358f, 314f, false)]
    [InlineData(358f, 358f, false)]         // exact fit: strictly taller only
    [InlineData(358f, 358.01f, true)]
    [InlineData(0f, 0f, false)]
    [InlineData(0f, 1f, true)]
    [InlineData(-10f, 1f, true)]            // negative viewport -> 0
    [InlineData(float.NaN, 1f, true)]
    [InlineData(358f, float.NaN, false)]    // non-finite content -> 0
    [InlineData(358f, float.PositiveInfinity, false)]
    [InlineData(358f, -400f, false)]
    public void Scrolls_StrictlyTallerContent(float viewport, float content, bool expected)
    {
        Assert.Equal(expected, UixCharacterStatsDrawerLayout.Scrolls(viewport, content));
    }

    [Fact]
    public void Scrolls_AgreesWithCompute()
    {
        foreach (float height in new[] { 30f, 200f, 333f, 334f, 378f, 500f })
        {
            UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(height, DefaultRows);
            Assert.Equal(g.IsScrollable, UixCharacterStatsDrawerLayout.Scrolls(g.Viewport.Height, g.ContentHeight));
        }
    }

    // ---------- LabelBox ----------

    [Fact]
    public void LabelBox_Header_BottomRowOfItsTallerRow()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        // First heading: row 0..22 -> box y 2, height 20, full width.
        NearRect(new UixRect(0f, 2f, 240f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[0]));
        // Second heading (Physical): row 132..154 -> box y 134.
        NearRect(new UixRect(0f, 134f, 240f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[6]));
    }

    [Fact]
    public void LabelBox_Bar_RowTop_BarLabelWidth()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        for (int i = 1; i <= 5; i++)
        {
            UixStatsDrawerRow row = g.Rows[i];
            NearRect(new UixRect(0f, row.Row.Y, 90f, 20f), UixCharacterStatsDrawerLayout.LabelBox(row));
        }
        // The Dairy label (last bar): y 102.
        Near(102f, UixCharacterStatsDrawerLayout.LabelBox(g.Rows[5]).Y);
    }

    [Fact]
    public void LabelBox_Value_RowTop_ValueLabelWidth()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows);
        NearRect(new UixRect(0f, 154f, 150f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[7]));
        NearRect(new UixRect(0f, 294f, 150f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[^1]));
    }

    [Fact]
    public void LabelBox_Note_WholeRow()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, new[] { V, N });
        NearRect(new UixRect(0f, 20f, 240f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[1]));
    }

    [Fact]
    public void LabelBox_ScrollingDrawer_KeepsLabelColumnWidths()
    {
        // Scrolling narrows the rows (222) but not the label columns; headings take the narrower row width.
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(200f, DefaultRows);
        Assert.True(g.IsScrollable);
        NearRect(new UixRect(0f, 2f, 222f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[0]));
        NearRect(new UixRect(0f, 22f, 90f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[1]));
        NearRect(new UixRect(0f, 154f, 150f, 20f), UixCharacterStatsDrawerLayout.LabelBox(g.Rows[7]));
    }

    [Fact]
    public void LabelBox_EveryBoxIsOneRowPitchHigh_AndEndsAtItsRowBottom()
    {
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows.Concat(new[] { N }).ToArray());
        Assert.All(g.Rows, row =>
        {
            UixRect box = UixCharacterStatsDrawerLayout.LabelBox(row);
            Near(UixCharacterStatsDrawerLayout.RowHeight, box.Height);
            Near(row.Row.Bottom, box.Bottom);
        });
    }

    [Fact]
    public void LabelBox_HandMadeHeaderShorterThanARow_StartsAtItsTop()
    {
        // A heading label lower than RowHeight never moves up (Math.Max(0, ...)).
        var row = new UixStatsDrawerRow(H, new UixRect(0f, 40f, 100f, 12f), new UixRect(5f, 40f, 100f, 12f), default);
        NearRect(new UixRect(5f, 40f, 100f, 20f), UixCharacterStatsDrawerLayout.LabelBox(row));
    }

    // ---------- LabelTextOffset ----------

    [Theory]
    [InlineData(20f, 14f, 3f)]      // centred: (20 - 14) / 2
    [InlineData(20f, 15f, 2f)]      // floored: 2.5 -> 2
    [InlineData(20f, 20f, 0f)]      // the line fills the box
    [InlineData(20f, 25f, 0f)]      // taller line: never negative
    [InlineData(20f, 10f, 0f)]      // the box holds two lines: top-aligned
    [InlineData(40f, 17f, 0f)]      // two lines and more: top-aligned
    [InlineData(33f, 17f, 8f)]      // just under two lines: still centred, floor(16 / 2)
    public void LabelTextOffset_CentredInOneLine_TopInTwoLines(float box, float line, float expected)
    {
        Near(expected, UixCharacterStatsDrawerLayout.LabelTextOffset(box, line));
    }

    [Theory]
    [InlineData(20f, 0f)]
    [InlineData(20f, -5f)]
    [InlineData(20f, float.NaN)]
    [InlineData(20f, float.PositiveInfinity)]
    [InlineData(20f, float.NegativeInfinity)]
    [InlineData(float.NaN, 14f)]
    [InlineData(float.PositiveInfinity, 14f)]
    [InlineData(-20f, 14f)]
    [InlineData(0f, 14f)]
    public void LabelTextOffset_ZeroOrNonFinite_IsZero(float box, float line)
    {
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.LabelTextOffset(box, line));
    }

    // ---------- ExtraContentHeight ----------

    [Fact]
    public void ExtraContentHeight_NullOrEmpty_Zero()
    {
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, null));
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, Array.Empty<(float, float)>()));
    }

    [Fact]
    public void ExtraContentHeight_BoxesWithinTheRows_Zero()
    {
        var boxes = new (float, float)[] { (0f, 22f), (122f, 20f), (294f, 20f) };
        Assert.Equal(0f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, boxes));
    }

    [Fact]
    public void ExtraContentHeight_LowestBottomBelowTheRows_IsTheOverhang()
    {
        // A foreign row shifted ours down 20: our last row now ends at 334, the foreign label ends at 142.
        var boxes = new (float, float)[] { (122f, 20f), (128f, 8f), (334f, 0f) };
        Near(20f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, boxes));
    }

    [Fact]
    public void ExtraContentHeight_FractionalOverhang_RoundsUpToWholeUnits()
    {
        Near(1f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (300f, 14.5f) }));
        Near(6f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (310f, 9.02f) }));
    }

    [Fact]
    public void ExtraContentHeight_FloatNoiseWithinTolerance_DoesNotRoundUpAWholeUnit()
    {
        // 20.005 over: within the 0.01 tolerance -> 20, not 21.
        Near(20f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (314f, 20.005f) }));
        // Just past the tolerance -> rounds up.
        Near(21f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (314f, 20.02f) }));
        // A bottom barely past the rows (noise) adds nothing.
        Near(0f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (314.005f, 0f) }));
    }

    [Fact]
    public void ExtraContentHeight_NonFiniteBoxes_AreSkipped()
    {
        var boxes = new (float, float)[]
        {
            (float.NaN, 20f), (400f, float.NaN), (float.PositiveInfinity, 1f), (320f, float.PositiveInfinity), (float.NegativeInfinity, 5f),
            (314f, 10f),
        };
        Near(10f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, boxes));
    }

    [Fact]
    public void ExtraContentHeight_NegativeHeights_CountAsZero()
    {
        // A negative height never lifts the bottom above the box top.
        Near(6f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (320f, -50f) }));
        Near(0f, UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (300f, -50f) }));
    }

    [Fact]
    public void ExtraContentHeight_NegativeOrNonFiniteRowsHeight_CountsAsZero()
    {
        Near(20f, UixCharacterStatsDrawerLayout.ExtraContentHeight(-10f, new (float, float)[] { (0f, 20f) }));
        Near(20f, UixCharacterStatsDrawerLayout.ExtraContentHeight(float.NaN, new (float, float)[] { (0f, 20f) }));
    }

    [Fact]
    public void ExtraContentHeight_FeedsCompute_RoundTrip()
    {
        float extra = UixCharacterStatsDrawerLayout.ExtraContentHeight(314f, new (float, float)[] { (334f, 0f) });
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute(378f, DefaultRows, extra);
        Near(334f, g.ContentHeight);
    }
}
