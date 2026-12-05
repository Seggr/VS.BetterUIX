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
}
