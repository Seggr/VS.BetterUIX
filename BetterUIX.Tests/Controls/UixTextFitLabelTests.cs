using System;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The one text-fit policy (<see cref="UixTextFit"/>): ellipsized labels with tooltips, display labels that shrink then cut.</summary>
public class UixTextFitLabelTests
{
    /// <summary>10 per char; the ellipsis is one char.</summary>
    private static float Per10(string s) => s.Length * 10f;

    /// <summary>Half the font size per char.</summary>
    private static float HalfSize(string s, float size) => s.Length * size * 0.5f;

    private static void AssertFitted(UixFittedText actual, string text, float size, bool truncated, string? tooltip)
    {
        Assert.Equal(text, actual.Text);
        Assert.Equal(size, actual.FontSize, 3);
        Assert.Equal(truncated, actual.Truncated);
        Assert.Equal(tooltip, actual.Tooltip);
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(0.15f, UixTextFit.MaxShrink);
        Assert.Equal("…", UixTextFit.Ellipsis);
    }

    // ---------- Label ----------

    [Fact]
    public void Label_Fits_Unchanged()
        => AssertFitted(UixTextFit.Label("Hello world", 200f, 15f, Per10), "Hello world", 15f, false, null);

    [Fact]
    public void Label_TooWide_EllipsizedWithTooltip()
        => AssertFitted(UixTextFit.Label("Hello world", 80f, 15f, Per10), "Hello w…", 15f, true, "Hello world");

    [Fact]
    public void Label_Null_Empty()
        => AssertFitted(UixTextFit.Label(null, 10f, 15f, Per10), "", 15f, false, null);

    [Fact]
    public void Label_NaNWidth_EmptyTruncatedWithTooltip()
        => AssertFitted(UixTextFit.Label("Hello", float.NaN, 15f, Per10), "", 15f, true, "Hello");

    [Fact]
    public void Label_EllipsisDoesNotFit_EmptyTruncatedWithTooltip()
        => AssertFitted(UixTextFit.Label("Hello", 5f, 15f, Per10), "", 15f, true, "Hello");

    [Fact]
    public void Label_BlankText_EllipsisDoesNotFit_EmptyWithoutTooltip()
        => AssertFitted(UixTextFit.Label("   ", 5f, 15f, Per10), "", 15f, true, null);

    [Fact]
    public void Label_BlankText_EllipsisWithoutTooltip()
        => AssertFitted(UixTextFit.Label("   ", 10f, 15f, Per10), "…", 15f, true, null);

    [Fact]
    public void Label_NullMeasure_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixTextFit.Label("x", 10f, 15f, null!));

    // ---------- TooltipFor ----------

    [Theory]
    [InlineData("A", "A", null)]
    [InlineData("A", "…", "A")]
    [InlineData(null, "x", null)]
    [InlineData("  ", "…", null)]
    public void TooltipFor(string? full, string? shown, string? expected)
        => Assert.Equal(expected, UixTextFit.TooltipFor(full, shown));

    // ---------- MinDisplaySize ----------

    [Theory]
    [InlineData(24f, 15f, 20.4f)]
    [InlineData(17f, 15f, 15f)]
    [InlineData(15f, 15f, 15f)]
    [InlineData(13f, 15f, 13f)]
    [InlineData(20f, 0f, 17f)]
    [InlineData(float.NaN, 15f, 0f)]
    public void MinDisplaySize(float fontSize, float floor, float expected)
        => Assert.Equal(expected, UixTextFit.MinDisplaySize(fontSize, floor), 3);

    // ---------- DisplayLabel ----------

    [Fact]
    public void DisplayLabel_Fits_Unchanged()
        => AssertFitted(UixTextFit.DisplayLabel("Abcdefghij", 200f, 20f, 15f, HalfSize), "Abcdefghij", 20f, false, null);

    [Fact]
    public void DisplayLabel_ShrinksProportionally()
        => AssertFitted(UixTextFit.DisplayLabel("Abcdefghij", 90f, 20f, 15f, HalfSize), "Abcdefghij", 18f, false, null);

    [Fact]
    public void DisplayLabel_BeyondMaxShrink_CutAtFloorSize()
        => AssertFitted(UixTextFit.DisplayLabel("Abcdefghij", 80f, 20f, 15f, HalfSize), "Abcdefgh…", 17f, true, "Abcdefghij");

    [Fact]
    public void DisplayLabel_AtFloorAlready_CutWithoutShrinking()
        => AssertFitted(UixTextFit.DisplayLabel("Abcdefghij", 70f, 15f, 15f, HalfSize), "Abcdefgh…", 15f, true, "Abcdefghij");

    [Fact]
    public void DisplayLabel_Empty_Unchanged()
        => AssertFitted(UixTextFit.DisplayLabel("", 10f, 20f, 15f, HalfSize), "", 20f, false, null);

    [Fact]
    public void DisplayLabel_ProportionalSizeOverflows_RetriesAtFloor()
    {
        static float Step(string s, float size) => size > 17.5f ? 100f : size > 17f ? 95f : 80f;
        AssertFitted(UixTextFit.DisplayLabel("x", 90f, 20f, 15f, Step), "x", 17f, false, null);
    }

    [Fact]
    public void DisplayLabel_NullMeasure_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixTextFit.DisplayLabel("x", 10f, 15f, 15f, null!));

    /// <summary>
    /// Property sweep: the size stays within [MinDisplaySize, fontSize]; a label that is not cut fits; a cut label fits whenever the
    /// ellipsis alone fits; the full text is kept in the tooltip of every cut non-blank label.
    /// </summary>
    [Fact]
    public void DisplayLabel_Property_SizeBoundsAndFit()
    {
        var rng = new Random(20261207);
        const string alphabet = "abcdefghij klmnopqrstuvwxyzABCDEFGHIJ";
        for (int i = 0; i < 2000; i++)
        {
            int len = rng.Next(0, 30);
            char[] chars = new char[len];
            for (int c = 0; c < len; c++)
            {
                chars[c] = alphabet[rng.Next(alphabet.Length)];
            }
            string text = new(chars);
            float fontSize = 8f + (float)rng.NextDouble() * 24f;
            float floor = (float)rng.NextDouble() * 24f;
            float available = (float)rng.NextDouble() * 300f;

            UixFittedText r = UixTextFit.DisplayLabel(text, available, fontSize, floor, HalfSize);
            float min = UixTextFit.MinDisplaySize(fontSize, floor);
            string ctx = $"text='{text}' avail={available} size={fontSize} floor={floor} -> '{r.Text}' @ {r.FontSize}";

            Assert.True(r.FontSize >= min - 1e-4f, $"below the floor: {ctx}");
            Assert.True(r.FontSize <= fontSize + 1e-4f, $"above the start size: {ctx}");
            float width = HalfSize(r.Text, r.FontSize);
            if (!r.Truncated)
            {
                Assert.Equal(text, r.Text);
                Assert.True(width <= available + 1e-3f, $"untruncated label overflows: {ctx}");
            }
            else
            {
                if (HalfSize(UixTextFit.Ellipsis, r.FontSize) <= available)
                {
                    Assert.EndsWith(UixTextFit.Ellipsis, r.Text);
                    Assert.True(width <= available + 1e-3f, $"truncated label overflows: {ctx}");
                }
                else
                {
                    Assert.True(r.Text.Length == 0, $"the ellipsis alone does not fit, expected empty: {ctx}");
                }
                Assert.Equal(string.IsNullOrWhiteSpace(text) ? null : text, r.Tooltip);
            }
        }
    }
}
