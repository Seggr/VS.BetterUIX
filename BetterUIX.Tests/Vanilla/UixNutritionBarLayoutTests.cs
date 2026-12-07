using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The HUD nutrition bar's pure helpers: <see cref="UixNutritionBarLayout"/>, <see cref="UixNutritionLevels"/> and
/// <see cref="UixNutritionBarRenderer.TooltipText"/>. (Draw / DrawTooltip need cairo and a game client and are not covered.)
/// </summary>
public class UixNutritionBarLayoutTests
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

    /// <summary>Fruit 60 %, vegetable 28 %, grain 83 %, protein 17 %, dairy 0 % of 1500.</summary>
    private static readonly UixNutritionLevels Sample = new(900f, 420f, 1250f, 260f, 0f, 1500f);

    private static readonly UixRect StripRect = new(0f, 10f, 300f, 3f);

    private static UixRect[] Compute(UixRect strip, UixNutritionLevels levels, bool rightToLeft, out float filled)
    {
        var segments = new UixRect[UixNutritionBarLayout.CategoryCount];
        filled = UixNutritionBarLayout.Compute(strip, levels, rightToLeft, segments);
        return segments;
    }

    // ---------- Constants / order ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal(5, UixNutritionBarLayout.CategoryCount);
        Assert.Equal(3f, UixNutritionBarLayout.Thickness);
        Assert.Equal(2f, UixNutritionBarLayout.MinThickness);
        Assert.Equal(0f, UixNutritionBarLayout.Gap);
        Assert.Equal(4f, UixNutritionBarLayout.HoverExtra);
        Assert.Equal(16f, UixNutritionBarLayout.TooltipMouseOffset);
        Assert.Equal(8f, UixNutritionBarLayout.TooltipGap);
        Assert.Equal(6f, UixNutritionBarLayout.TooltipPadding);
    }

    [Fact]
    public void CategoryOrder_FruitVegetableGrainProteinDairy()
    {
        Assert.Equal(new[] { "Fruit", "Vegetable", "Grain", "Protein", "Dairy" }, Enum.GetNames<UixNutritionCategory>());
        Assert.Equal(0, (int)UixNutritionCategory.Fruit);
        Assert.Equal(4, (int)UixNutritionCategory.Dairy);
    }

    // ---------- Fraction ----------

    [Theory]
    [InlineData(750f, 1500f, 0.5f)]
    [InlineData(2000f, 1500f, 1f)]
    [InlineData(-5f, 1500f, 0f)]
    [InlineData(5f, 0f, 0f)]
    [InlineData(5f, -1f, 0f)]
    [InlineData(float.NaN, 1500f, 0f)]
    [InlineData(5f, float.NaN, 0f)]
    [InlineData(5f, float.PositiveInfinity, 0f)]
    [InlineData(float.PositiveInfinity, 1500f, 0f)]
    [InlineData(1500f, 1500f, 1f)]
    [InlineData(0f, 1500f, 0f)]
    public void Fraction(float level, float max, float expected)
    {
        Near(expected, UixNutritionBarLayout.Fraction(level, max));
    }

    // ---------- Percent ----------

    [Theory]
    [InlineData(900f, 1500f, 60)]
    [InlineData(420f, 1500f, 28)]
    [InlineData(1250f, 1500f, 83)]
    [InlineData(260f, 1500f, 17)]
    [InlineData(0f, 1500f, 0)]
    [InlineData(45f, 60f, 75)]
    [InlineData(3000f, 1500f, 100)]
    [InlineData(-10f, 1500f, 0)]
    [InlineData(float.NaN, 1500f, 0)]
    [InlineData(5f, 0f, 0)]
    public void Percent(float level, float max, int expected)
    {
        Assert.Equal(expected, UixNutritionBarLayout.Percent(level, max));
    }

    // ---------- Strip ----------

    [Theory]
    [InlineData(1f, 3f)]
    [InlineData(2f, 6f)]
    [InlineData(1.5f, 5f)] // R(4.5) rounds half up -> 5 (STYLE-GUIDE R1, UixPixel.RoundHalfUp)
    [InlineData(0.5f, 2f)] // round(1.5) -> 2
    [InlineData(0.4f, 2f)] // round(1.2) = 1 -> MinThickness 2
    [InlineData(0f, 3f)] // invalid scale counts as 1
    [InlineData(-1f, 3f)]
    [InlineData(float.NaN, 3f)]
    public void Strip_FlushUnderBar_SameXAndWidth(float scale, float height)
    {
        var bar = new UixRect(100f, 200f, 348.5f, 10f);
        NearRect(new UixRect(100f, 210f, 348.5f, height), UixNutritionBarLayout.Strip(bar, scale));
    }

    [Theory]
    [InlineData(-5f)]
    [InlineData(float.NaN)]
    public void Strip_InvalidWidth_Zero(float width)
    {
        UixRect strip = UixNutritionBarLayout.Strip(new UixRect(100f, 200f, width, 10f), 1f);
        Assert.Equal(0f, strip.Width);
        Near(100f, strip.X);
        Near(3f, strip.Height);
    }

    // ---------- HoverRect ----------

    [Theory]
    [InlineData(1f, 7f)]
    [InlineData(2f, 11f)]
    [InlineData(0f, 7f)]
    [InlineData(-2f, 7f)]
    [InlineData(float.NaN, 7f)]
    public void HoverRect_ExtendsDownward(float scale, float height)
    {
        NearRect(new UixRect(0f, 10f, 300f, height), UixNutritionBarLayout.HoverRect(StripRect, scale));
    }

    // ---------- Compute ----------

    [Fact]
    public void Compute_LeftToRight_SampleLevels()
    {
        UixRect[] s = Compute(StripRect, Sample, rightToLeft: false, out float filled);
        float[,] expected = { { 0f, 36f }, { 36f, 17f }, { 53f, 50f }, { 103f, 10f }, { 113f, 0f } };
        for (int i = 0; i < 5; i++)
        {
            NearRect(new UixRect(expected[i, 0], 10f, expected[i, 1], 3f), s[i]);
        }
        Near(113f, filled);
    }

    [Fact]
    public void Compute_RightToLeft_SampleLevels_FruitAtRightEdge()
    {
        UixRect[] s = Compute(StripRect, Sample, rightToLeft: true, out float filled);
        float[,] expected = { { 264f, 36f }, { 247f, 17f }, { 197f, 50f }, { 187f, 10f }, { 187f, 0f } };
        for (int i = 0; i < 5; i++)
        {
            NearRect(new UixRect(expected[i, 0], 10f, expected[i, 1], 3f), s[i]);
        }
        Near(113f, filled);
        Near(300f, s[(int)UixNutritionCategory.Fruit].Right);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Compute_AllFull_FiveContiguous60(bool rightToLeft)
    {
        var full = new UixNutritionLevels(1500f, 1500f, 1500f, 1500f, 1500f, 1500f);
        UixRect[] s = Compute(StripRect, full, rightToLeft, out float filled);
        Near(300f, filled);
        for (int i = 0; i < 5; i++)
        {
            Near(60f, s[i].Width);
            Near(rightToLeft ? 240f - 60f * i : 60f * i, s[i].X);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Compute_MaxZero_AllWidthsZero(bool rightToLeft)
    {
        var levels = new UixNutritionLevels(900f, 420f, 1250f, 260f, 10f, 0f);
        UixRect[] s = Compute(StripRect, levels, rightToLeft, out float filled);
        Assert.Equal(0f, filled);
        foreach (UixRect r in s)
        {
            Assert.Equal(0f, r.Width);
        }
    }

    [Fact]
    public void Compute_LevelsAboveMax_Clamp()
    {
        var over = new UixNutritionLevels(2000f, 2000f, 2000f, 2000f, 2000f, 1500f);
        UixRect[] s = Compute(StripRect, over, rightToLeft: false, out float filled);
        Near(300f, filled);
        foreach (UixRect r in s)
        {
            Near(60f, r.Width);
        }
    }

    [Fact]
    public void Compute_NegativeAndNaNLevels_ZeroWidth()
    {
        var levels = new UixNutritionLevels(-100f, float.NaN, 750f, float.PositiveInfinity, -1f, 1500f);
        UixRect[] s = Compute(StripRect, levels, rightToLeft: false, out float filled);
        Near(0f, s[0].Width);
        Near(0f, s[1].Width);
        NearRect(new UixRect(0f, 10f, 30f, 3f), s[2]); // 0.5 / 5 x 300
        Near(0f, s[3].Width);
        Near(0f, s[4].Width);
        Near(30f, filled);
    }

    [Fact]
    public void Compute_StripOffset_FirstXAtStripX()
    {
        UixRect[] s = Compute(new UixRect(100f, 10f, 300f, 3f), Sample, rightToLeft: false, out float filled);
        Near(100f, s[0].X);
        Near(213f, s[4].X);
        Near(113f, filled);
    }

    [Fact]
    public void Compute_SpanTooShort_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
        {
            Span<UixRect> four = stackalloc UixRect[4];
            UixNutritionBarLayout.Compute(StripRect, Sample, false, four);
        });
    }

    [Fact]
    public void Compute_LongerSpan_OnlyFirstFiveWritten()
    {
        var segments = new UixRect[7];
        var sentinel = new UixRect(-1f, -1f, -1f, -1f);
        segments[5] = sentinel;
        segments[6] = sentinel;
        UixNutritionBarLayout.Compute(StripRect, Sample, false, segments);
        Assert.Equal(sentinel, segments[5]);
        Assert.Equal(sentinel, segments[6]);
    }

    public static TheoryData<float, float, float, float, float, bool> SumCases() => new()
    {
        { 900f, 420f, 1250f, 260f, 0f, false },
        { 900f, 420f, 1250f, 260f, 0f, true },
        { 1f, 2f, 3f, 4f, 5f, false },
        { 1499f, 1f, 777f, 333f, 1200f, true },
        { 100f, 1500f, 0f, 1500f, 50f, false },
    };

    [Theory]
    [MemberData(nameof(SumCases))]
    public void Compute_WidthsSumToReturn_NoOverlap(float a, float b, float c, float d, float e, bool rightToLeft)
    {
        var levels = new UixNutritionLevels(a, b, c, d, e, 1500f);
        UixRect strip = new(7f, 10f, 333f, 3f);
        UixRect[] s = Compute(strip, levels, rightToLeft, out float filled);
        float sum = 0f;
        for (int i = 0; i < 5; i++)
        {
            Assert.True(s[i].Width >= 0f, $"segment {i} width {s[i].Width}");
            sum += s[i].Width;
            Assert.True(s[i].X >= strip.X - Eps && s[i].Right <= strip.Right + Eps, $"segment {i} outside strip");
            if (i > 0)
            {
                // Neighbours share an edge: no gap, no overlap.
                if (rightToLeft)
                {
                    Near(s[i - 1].X, s[i].Right);
                }
                else
                {
                    Near(s[i - 1].Right, s[i].X);
                }
            }
        }
        Near(filled, sum);
        Assert.True(filled <= strip.Width + Eps);
    }

    // ---------- TooltipRect ----------

    [Fact]
    public void TooltipRect_Scale1()
    {
        NearRect(new UixRect(516f, 300f, 112f, 92f), UixNutritionBarLayout.TooltipRect(500f, 400f, 100f, 80f, 1f, 1920f, 1080f));
    }

    [Fact]
    public void TooltipRect_Scale2()
    {
        NearRect(new UixRect(532f, 280f, 124f, 104f), UixNutritionBarLayout.TooltipRect(500f, 400f, 100f, 80f, 2f, 1920f, 1080f));
    }

    [Fact]
    public void TooltipRect_RightEdge_ClampedInside()
    {
        Near(1808f, UixNutritionBarLayout.TooltipRect(1900f, 400f, 100f, 80f, 1f, 1920f, 1080f).X);
    }

    [Fact]
    public void TooltipRect_TopEdge_ClampedToZero()
    {
        Near(0f, UixNutritionBarLayout.TooltipRect(500f, 50f, 100f, 80f, 1f, 1920f, 1080f).Y);
    }

    [Fact]
    public void TooltipRect_NaNMouse_TreatedAsZero()
    {
        NearRect(new UixRect(16f, 0f, 112f, 92f), UixNutritionBarLayout.TooltipRect(float.NaN, float.NaN, 100f, 80f, 1f, 1920f, 1080f));
    }

    // ---------- UixNutritionLevels.Get ----------

    [Fact]
    public void Levels_Get_MapsEachCategory()
    {
        var levels = new UixNutritionLevels(1f, 2f, 3f, 4f, 5f, 6f);
        Assert.Equal(1f, levels.Get(UixNutritionCategory.Fruit));
        Assert.Equal(2f, levels.Get(UixNutritionCategory.Vegetable));
        Assert.Equal(3f, levels.Get(UixNutritionCategory.Grain));
        Assert.Equal(4f, levels.Get(UixNutritionCategory.Protein));
        Assert.Equal(5f, levels.Get(UixNutritionCategory.Dairy));
        Assert.Equal(0f, levels.Get((UixNutritionCategory)99));
        Assert.Equal(6f, levels.Max);
    }

    // ---------- TooltipText ----------

    private static readonly string[] Labels = { "Fruit", "Vegetables", "Grain", "Protein", "Dairy" };

    [Fact]
    public void TooltipText_FivePercentLines()
    {
        Assert.Equal("Fruit: 60%\nVegetables: 28%\nGrain: 83%\nProtein: 17%\nDairy: 0%", UixNutritionBarRenderer.TooltipText(Sample, Labels));
    }

    [Fact]
    public void TooltipText_ThreeLabels_ThreeLines()
    {
        Assert.Equal("A: 60%\nB: 28%\nC: 83%", UixNutritionBarRenderer.TooltipText(Sample, new[] { "A", "B", "C" }));
    }

    [Fact]
    public void TooltipText_ExtraLabels_Ignored()
    {
        string text = UixNutritionBarRenderer.TooltipText(Sample, new[] { "1", "2", "3", "4", "5", "6", "7" });
        Assert.Equal(5, text.Split('\n').Length);
        Assert.DoesNotContain("6:", text);
    }

    [Fact]
    public void TooltipText_NoLabels_Empty()
    {
        Assert.Equal("", UixNutritionBarRenderer.TooltipText(Sample, Array.Empty<string>()));
    }

    [Fact]
    public void TooltipText_NullLabels_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixNutritionBarRenderer.TooltipText(Sample, null!));
    }

    // ---------- Config keys ----------

    [Fact]
    public void Config_DefaultsOn_KeysAppendedLast()
    {
        Assert.True(UixVanillaUiConfig.Default.ShowNutritionBar);
        Assert.True(UixVanillaUiConfig.Default.MergeEnvironmentPanel);
        Assert.Equal("ShowNutritionBar", UixVanillaUiConfigJson.ShowNutritionBarKey);
        Assert.Equal("MergeEnvironmentPanel", UixVanillaUiConfigJson.MergeEnvironmentPanelKey);
        // Appended after ReplaceJsonDialogs, in this order; later keys (e.g. ReplaceMainMenu) may follow.
        var keys = UixVanillaUiConfigJson.Keys.ToList();
        int json = keys.IndexOf("ReplaceJsonDialogs");
        Assert.True(json >= 0);
        Assert.Equal(new[] { "ReplaceJsonDialogs", "ShowNutritionBar", "MergeEnvironmentPanel" }, keys.Skip(json).Take(3));
        Assert.DoesNotContain(UixVanillaUiConfigJson.RestyleKeys, k => k is "ShowNutritionBar" or "MergeEnvironmentPanel");
        Assert.True(UixVanillaUiConfigJson.IsKnownKey("shownutritionbar"));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey("MERGEENVIRONMENTPANEL"));
    }
}
