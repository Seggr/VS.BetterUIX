using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixOrnateButtonStylesTests
{
    public static IEnumerable<object[]> AllPalettes() =>
        UixOrnatePalette.All.Select(p => new object[] { p.Name });

    public static IEnumerable<object[]> AllSizes() =>
        Enum.GetValues<UixButtonSize>().Select(s => new object[] { s });

    private static UixOrnatePalette Palette(string name) => UixOrnatePalette.Find(name)!;

    // ---------- For(palette) ----------

    [Theory]
    [MemberData(nameof(AllPalettes))]
    public void For_NormalHoverActivePairwiseDiffer(string name) => AssertNormalHoverActivePairwiseDiffer(Palette(name));

    [Theory]
    [MemberData(nameof(AllPalettes))]
    public void For_OffsetsAndOpacity(string name) => AssertOffsetsAndOpacity(Palette(name));

    [Theory]
    [MemberData(nameof(AllPalettes))]
    public void For_HoverBrighterActiveDarkerThanNormal(string name) => AssertHoverBrighterActiveDarker(Palette(name));

    [Theory]
    [MemberData(nameof(AllPalettes))]
    public void For_InkTextZeroRadiusAndPanelGradient(string name) => AssertInkTextZeroRadiusAndPanelGradient(Palette(name));

    /// <summary>Custom palettes from <see cref="UixOrnatePalette.FromColor"/>: (panel, frame, ink) hex, null = default.</summary>
    public static IEnumerable<object?[]> FromColorInputs() => new[]
    {
        new object?[] { "#4a3520", null, null },
        new object?[] { "#efe3c4", null, null },
        new object?[] { "#6e1a22", null, null },
        new object?[] { "#1d4f4f", null, null },
        new object?[] { "#3a4350", "#a9b0ba", null },
        new object?[] { "#888888", null, null },
        new object?[] { "#6e6e6e", "#a9b0ba", "#ffffff" },
        new object?[] { "#888888", "#334455", "#000000" },
        new object?[] { "#6e1a2280", null, null },
    };

    [Theory]
    [MemberData(nameof(FromColorInputs))]
    public void For_FromColorPalette_SatisfiesBuiltInStateInvariants(string panel, string? frame, string? ink)
    {
        UixOrnatePalette p = UixOrnatePalette.FromColor(
            UixColor.FromHex(panel),
            frame is null ? null : UixColor.FromHex(frame),
            ink is null ? null : UixColor.FromHex(ink));
        AssertNormalHoverActivePairwiseDiffer(p);
        AssertOffsetsAndOpacity(p);
        AssertHoverBrighterActiveDarker(p);
        AssertInkTextZeroRadiusAndPanelGradient(p);
    }

    private static void AssertNormalHoverActivePairwiseDiffer(UixOrnatePalette p)
    {
        UixStateStyles s = UixOrnateButtonStyles.For(p);
        Assert.NotEqual(s.Normal, s.Hover);
        Assert.NotEqual(s.Normal, s.Active);
        Assert.NotEqual(s.Hover, s.Active);
    }

    private static void AssertOffsetsAndOpacity(UixOrnatePalette p)
    {
        UixStateStyles s = UixOrnateButtonStyles.For(p);
        Assert.Equal(0f, s.Normal.OffsetY);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(1f, s.Hover.Opacity);
        Assert.Equal(1f, s.Active.Opacity);
    }

    private static void AssertHoverBrighterActiveDarker(UixOrnatePalette p)
    {
        UixStateStyles s = UixOrnateButtonStyles.For(p);
        float normalFrom = s.Normal.FillFrom.RelativeLuminance();
        float normalTo = s.Normal.FillTo.RelativeLuminance();

        Assert.True(s.Hover.FillFrom.RelativeLuminance() > normalFrom, $"{p.Name}: Hover FillFrom not brighter than Normal");
        Assert.True(s.Hover.FillTo.RelativeLuminance() > normalTo, $"{p.Name}: Hover FillTo not brighter than Normal");
        Assert.True(s.Active.FillFrom.RelativeLuminance() < normalFrom, $"{p.Name}: Active FillFrom not darker than Normal");
        Assert.True(s.Active.FillTo.RelativeLuminance() < normalTo, $"{p.Name}: Active FillTo not darker than Normal");
    }

    private static void AssertInkTextZeroRadiusAndPanelGradient(UixOrnatePalette p)
    {
        UixStateStyles s = UixOrnateButtonStyles.For(p);
        foreach (UixVisual v in new[] { s.Normal, s.Hover, s.Active, s.Disabled })
        {
            Assert.Equal(p.Ink, v.TextColor);
            Assert.Equal(0f, v.Radius);
        }
        Assert.Equal(p.Panel, s.Normal.FillFrom);
        Assert.Equal(p.PanelDark, s.Normal.FillTo);
        Assert.Equal(UixOrnateButtonStyles.Brightness(p.Panel, UixOrnateButtonStyles.HoverBrightness), s.Hover.FillFrom);
        Assert.Equal(UixOrnateButtonStyles.Brightness(p.PanelDark, UixOrnateButtonStyles.ActiveBrightness), s.Active.FillTo);
    }

    [Fact]
    public void For_NullPaletteThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixOrnateButtonStyles.For(null!));
        Assert.Throws<ArgumentNullException>(() => UixOrnateButtonStyles.ClassName(null!));
    }

    [Fact]
    public void Brightness_MultipliesClampsAndKeepsAlpha()
    {
        var c = new UixColor(0.5f, 0.9f, 0.1f, 0.4f);
        UixColor b = UixOrnateButtonStyles.Brightness(c, 1.5f);
        Assert.Equal(0.75f, b.R, 5);
        Assert.Equal(1f, b.G);
        Assert.Equal(0.15f, b.B, 5);
        Assert.Equal(0.4f, b.A);
    }

    // ---------- ClassName ----------

    [Theory]
    [MemberData(nameof(AllPalettes))]
    public void ClassName_IsPrefixPlusLowercaseName(string name)
    {
        UixOrnatePalette p = Palette(name);
        Assert.Equal("button.ornate." + name, UixOrnateButtonStyles.ClassName(p));
        Assert.StartsWith(UixOrnateButtonStyles.ClassPrefix, UixOrnateButtonStyles.ClassName(p));
    }

    [Fact]
    public void ClassName_LowercasesMixedCaseName()
    {
        UixOrnatePalette p = UixOrnatePalette.Adventure with { Name = "MyPalette" };
        Assert.Equal("button.ornate.mypalette", UixOrnateButtonStyles.ClassName(p));
    }

    // ---------- Metrics ----------

    [Fact]
    public void Metrics_HeightAndFontGrowWithSize()
    {
        UixOrnateButtonMetrics sm = UixOrnateButtonStyles.Metrics(UixButtonSize.Sm);
        UixOrnateButtonMetrics md = UixOrnateButtonStyles.Metrics(UixButtonSize.Md);
        UixOrnateButtonMetrics lg = UixOrnateButtonStyles.Metrics(UixButtonSize.Lg);
        Assert.True(sm.Height < md.Height && md.Height < lg.Height);
        Assert.True(sm.FontSize < md.FontSize && md.FontSize < lg.FontSize);
    }

    [Theory]
    [MemberData(nameof(AllSizes))]
    public void Metrics_MinWidthAboutFiveTimesHeight(UixButtonSize size)
    {
        UixOrnateButtonMetrics m = UixOrnateButtonStyles.Metrics(size);
        Assert.InRange(m.MinWidth / m.Height, 4.5f, 5.5f);
    }

    [Theory]
    [InlineData(UixButtonSize.Sm, 33f, 180f)]
    [InlineData(UixButtonSize.Md, 44f, 240f)]
    [InlineData(UixButtonSize.Lg, 55f, 300f)]
    public void Metrics_HeightAndMinWidthPinned(UixButtonSize size, float height, float minWidth)
    {
        UixOrnateButtonMetrics m = UixOrnateButtonStyles.Metrics(size);
        Assert.Equal(height, m.Height);
        Assert.Equal(minWidth, m.MinWidth);
    }

    [Fact]
    public void Metrics_HeightsUseNamedConsts()
    {
        Assert.Equal(33f, UixOrnateButtonStyles.SmHeight);
        Assert.Equal(44f, UixOrnateButtonStyles.MdHeight);
        Assert.Equal(55f, UixOrnateButtonStyles.LgHeight);
        Assert.Equal(UixOrnateButtonStyles.SmHeight, UixOrnateButtonStyles.Metrics(UixButtonSize.Sm).Height);
        Assert.Equal(UixOrnateButtonStyles.MdHeight, UixOrnateButtonStyles.Metrics(UixButtonSize.Md).Height);
        Assert.Equal(UixOrnateButtonStyles.LgHeight, UixOrnateButtonStyles.Metrics(UixButtonSize.Lg).Height);
    }

    [Theory]
    [MemberData(nameof(AllSizes))]
    public void Metrics_CutsAndLineInsetFitInsideHeight(UixButtonSize size)
    {
        UixOrnateButtonMetrics m = UixOrnateButtonStyles.Metrics(size);
        Assert.True(2f * m.Cut < m.Height, $"{size}: 2 * Cut ({2f * m.Cut}) must be < Height ({m.Height}).");
        Assert.True(2f * m.LineInset < m.Height, $"{size}: 2 * LineInset ({2f * m.LineInset}) must be < Height ({m.Height}).");
    }

    [Fact]
    public void Metrics_InvalidSizeThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixOrnateButtonStyles.Metrics((UixButtonSize)99));
    }

    [Theory]
    [MemberData(nameof(AllSizes))]
    public void AutoWidth_RespectsMinWidth(UixButtonSize size)
    {
        UixOrnateButtonMetrics m = UixOrnateButtonStyles.Metrics(size);
        Assert.Equal(m.MinWidth, UixOrnateButtonStyles.AutoWidth(0f, m));
        Assert.Equal(m.MinWidth, UixOrnateButtonStyles.AutoWidth(10f, m));
    }

    [Fact]
    public void AutoWidth_WideTextIsTextPlusPaddingCeiled()
    {
        UixOrnateButtonMetrics md = UixOrnateButtonStyles.Metrics(UixButtonSize.Md);
        Assert.Equal(MathF.Ceiling(300.2f + 2f * md.PaddingX), UixOrnateButtonStyles.AutoWidth(300.2f, md));
    }

    // ---------- LabelTop ----------

    public static IEnumerable<object[]> LabelTopInputs() => new[]
    {
        new object[] { 10f, 44f, 20f, 12f },
        new object[] { 0f, 33f, 13f, 9.4f },
        new object[] { 7.3f, 55f, 21.6f, 15.2f },
        new object[] { -12.5f, 44f, 17.25f, 11.9f },
        new object[] { 100f, 88f, 40.1f, 24.7f },
        new object[] { 3.75f, 66f, 30f, 0f },
        new object[] { 1000.4f, 110f, 52.5f, 37.3f },
    };

    [Fact]
    public void LabelTop_KnownValue()
    {
        // 10 + 0.5 * (44 + 12) - 20 = 18
        Assert.Equal(18f, UixOrnateButtonStyles.LabelTop(10f, 44f, 20f, 12f));
    }

    [Theory]
    [MemberData(nameof(LabelTopInputs))]
    public void LabelTop_IsWholeNumber(float bodyY, float bodyHeight, float baseline, float capHeight)
    {
        float top = UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight);
        Assert.Equal(MathF.Round(top), top);
    }

    [Theory]
    [MemberData(nameof(LabelTopInputs))]
    public void LabelTop_CentresCapitalsOnBody(float bodyY, float bodyHeight, float baseline, float capHeight)
    {
        float top = UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight);
        float bodyCentre = bodyY + bodyHeight / 2f;
        float capCentre = top + baseline - capHeight / 2f;
        Assert.True(MathF.Abs(bodyCentre - capCentre) <= 0.5f + 1e-3f,
            $"Cap centre {capCentre} is more than 0.5px from body centre {bodyCentre} (top {top}).");
    }

    [Theory]
    [MemberData(nameof(LabelTopInputs))]
    public void LabelTop_LargerCapHeightMovesDownByAboutHalf(float bodyY, float bodyHeight, float baseline, float capHeight)
    {
        foreach (float delta in new[] { 1f, 2f, 4f, 7f, 10f })
        {
            float shift = UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight + delta)
                - UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight);
            // Rounding of both endpoints allows up to 1px deviation from the exact delta / 2.
            Assert.InRange(shift, delta / 2f - 1f - 1e-3f, delta / 2f + 1f + 1e-3f);
            Assert.True(shift >= 0f, $"Increasing capHeight by {delta} moved the label up ({shift}).");
        }
    }

    [Theory]
    [MemberData(nameof(LabelTopInputs))]
    public void LabelTop_LargerBaselineMovesUpByDelta(float bodyY, float bodyHeight, float baseline, float capHeight)
    {
        foreach (float delta in new[] { 1f, 2f, 5f, 13f })
        {
            float shift = UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline + delta, capHeight)
                - UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight);
            Assert.Equal(-delta, shift);
        }
    }

    [Theory]
    [MemberData(nameof(LabelTopInputs))]
    public void LabelTop_IntegerTranslationOfBodyShiftsByTheSameAmount(float bodyY, float bodyHeight, float baseline, float capHeight)
    {
        float top = UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight);
        foreach (int n in new[] { -50, -3, -1, 1, 2, 17, 400 })
        {
            Assert.Equal(top + n, UixOrnateButtonStyles.LabelTop(bodyY + n, bodyHeight, baseline, capHeight));
        }
    }

    /// <summary>
    /// Exact half-pixel pre-rounding values (odd body height, integer texture metrics, e.g. Sm = 33px): translating
    /// the body by 1px must still move the label by exactly 1px (no 0/2px jitter from round-half-to-even).
    /// </summary>
    [Theory]
    [InlineData(0f, 33f, 20f, 12f)]   // 0 + 22.5 - 20 = 2.5
    [InlineData(0f, 55f, 26f, 16f)]   // 0 + 35.5 - 26 = 9.5
    [InlineData(10f, 33f, 13f, 10f)]  // 10 + 21.5 - 13 = 18.5
    public void LabelTop_IntegerTranslationAtHalfPixelShiftsByTheSameAmount(float bodyY, float bodyHeight, float baseline, float capHeight)
    {
        float top = UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight);
        foreach (int n in new[] { 1, 2, 3 })
        {
            Assert.Equal(top + n, UixOrnateButtonStyles.LabelTop(bodyY + n, bodyHeight, baseline, capHeight));
        }
    }

    [Theory]
    [InlineData(0f, 33f, 20f, 12f, 3f)]   // 2.5 -> 3 (banker's would give 2)
    [InlineData(0f, 55f, 26f, 16f, 10f)]  // 9.5 -> 10 (banker's would give 10)
    [InlineData(10f, 33f, 13f, 10f, 19f)] // 18.5 -> 19 (banker's would give 18)
    public void LabelTop_HalfPixelRoundsUp(float bodyY, float bodyHeight, float baseline, float capHeight, float expected)
    {
        Assert.Equal(expected, UixOrnateButtonStyles.LabelTop(bodyY, bodyHeight, baseline, capHeight));
    }

    /// <summary>
    /// For every ornate size (Sm 33 / Md 44 / Lg 55) with integer texture metrics, moving the body down by one whole
    /// pixel moves the label down by exactly one pixel, for every integer body position in a range.
    /// </summary>
    [Theory]
    [MemberData(nameof(AllSizes))]
    public void LabelTop_OnePixelBodyStepMovesLabelOnePixelForEachSize(UixButtonSize size)
    {
        float height = UixOrnateButtonStyles.Metrics(size).Height;
        // Mix of even and odd cap heights so both whole and exact-half pre-rounding values occur.
        (float Baseline, float CapHeight)[] fonts = { (20f, 12f), (13f, 9f), (26f, 16f), (17f, 11f), (21f, 15f) };
        foreach ((float baseline, float capHeight) in fonts)
        {
            for (int y = -5; y <= 20; y++)
            {
                float step = UixOrnateButtonStyles.LabelTop(y + 1, height, baseline, capHeight)
                    - UixOrnateButtonStyles.LabelTop(y, height, baseline, capHeight);
                Assert.True(step == 1f,
                    $"{size} (h {height}, baseline {baseline}, cap {capHeight}): y {y} -> {y + 1} moved label by {step}.");
            }
        }
    }

    // ---------- RoundHalfUp ----------

    [Theory]
    [InlineData(0.5f, 1f)]
    [InlineData(1.5f, 2f)]
    [InlineData(2.5f, 3f)]
    [InlineData(-0.5f, 0f)]
    [InlineData(-1.5f, -1f)]
    [InlineData(2.4f, 2f)]
    [InlineData(2.6f, 3f)]
    public void RoundHalfUp_KnownValues(float value, float expected)
    {
        Assert.Equal(expected, UixOrnateButtonStyles.RoundHalfUp(value));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(2.5f)]
    [InlineData(-0.5f)]
    [InlineData(-1.5f)]
    [InlineData(7.25f)]
    [InlineData(3.75f)]
    [InlineData(2.4f)]
    [InlineData(-2.6f)]
    public void RoundHalfUp_CommutesWithIntegerTranslation(float value)
    {
        float rounded = UixOrnateButtonStyles.RoundHalfUp(value);
        foreach (int n in new[] { -100, -7, -2, -1, 1, 2, 3, 17, 250 })
        {
            Assert.True(UixOrnateButtonStyles.RoundHalfUp(value + n) == rounded + n,
                $"RoundHalfUp({value} + {n}) = {UixOrnateButtonStyles.RoundHalfUp(value + n)}, expected {rounded + n}.");
        }
    }

    [Theory]
    [MemberData(nameof(AllSizes))]
    public void LabelTop_CentresWithinEachSizeBody(UixButtonSize size)
    {
        UixOrnateButtonMetrics m = UixOrnateButtonStyles.Metrics(size);
        // Typical bold sans proportions: baseline ~0.95em below the line box top, cap height ~0.72em.
        float baseline = 0.95f * m.FontSize, capHeight = 0.72f * m.FontSize;
        float top = UixOrnateButtonStyles.LabelTop(0f, m.Height, baseline, capHeight);
        float capTop = top + baseline - capHeight;
        float capBottom = top + baseline;
        Assert.True(capTop > 0f && capBottom < m.Height, $"{size}: caps [{capTop}, {capBottom}] outside body [0, {m.Height}].");
        Assert.True(MathF.Abs((capTop - 0f) - (m.Height - capBottom)) <= 1f + 1e-3f,
            $"{size}: space above caps {capTop} vs below {m.Height - capBottom} differ by more than 1px.");
    }

    [Theory]
    [InlineData("Adventure", "ADVENTURE")]
    [InlineData("quests", "QUESTS")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void LabelText_UppercasesAndIsNullSafe(string? text, string expected)
    {
        Assert.Equal(expected, UixOrnateButtonStyles.LabelText(text));
    }

    // ---------- Small caps ----------

    [Fact]
    public void SmallCapsScale_IsStrictlyBetweenZeroAndOne()
    {
        Assert.Equal(0.70f, UixOrnateButtonStyles.SmallCapsScale);
        Assert.True(UixOrnateButtonStyles.SmallCapsScale > 0f, "SmallCapsScale must be > 0.");
        Assert.True(UixOrnateButtonStyles.SmallCapsScale < 1f, "SmallCapsScale must be < 1.");
    }

    /// <summary>Expected runs: a leading '~' marks a small run (no test input contains '~').</summary>
    public static IEnumerable<object?[]> SmallCapsCases() => new[]
    {
        new object?[] { null, Array.Empty<string>() },
        new object?[] { "", Array.Empty<string>() },
        new object?[] { "Adventure", new[] { "A", "~DVENTURE" } },
        new object?[] { "quests", new[] { "Q", "~UESTS" } },
        new object?[] { "A", new[] { "A" } },
        new object?[] { "Map of the world", new[] { "M", "~AP", " O", "~F", " T", "~HE", " W", "~ORLD" } },
        new object?[] { "3rd o'clock", new[] { "3R", "~D", " O'", "~CLOCK" } },
        new object?[] { "ab  cd", new[] { "A", "~B", "  C", "~D" } },
        new object?[] { "ab\tcd", new[] { "A", "~B", "\tC", "~D" } },
        new object?[] { "ab \t\n cd", new[] { "A", "~B", " \t\n C", "~D" } },
        new object?[] { "  lead", new[] { "  L", "~EAD" } },
        new object?[] { "trail  ", new[] { "T", "~RAIL", "  " } },
        new object?[] { "   ", new[] { "   " } },
        new object?[] { "123", new[] { "123" } },
        new object?[] { "x-ray", new[] { "X-", "~RAY" } },
    };

    [Theory]
    [MemberData(nameof(SmallCapsCases))]
    public void SmallCapsRuns_SplitsWordsIntoFullAndSmallRuns(string? text, string[] expected)
    {
        var expectedRuns = expected
            .Select(e => e.StartsWith('~') ? (e[1..], true) : (e, false))
            .ToList();
        var actual = UixOrnateButtonStyles.SmallCapsRuns(text).Select(r => (r.Text, r.Small)).ToList();
        Assert.Equal(expectedRuns, actual);
    }

    public static IEnumerable<object[]> SmallCapsPropertyInputs() => new[]
    {
        "Adventure", "quests", "A", "a", "Map of the world", "3rd o'clock", "ab  cd", "ab\tcd", "  lead", "trail  ",
        "   ", "123", "x-ray", "MiXeD CaSe", "Inventory & Spells", "!!!", "été à Paris", "straße",
        "ıstanbul", "one\ntwo\rthree", "a b c d e", "L33t sp34k", "(quoted) [bracket]", "tab\t\tdouble",
        " nbsp word", "ALL CAPS", "x",
    }.Select(t => new object[] { t });

    [Theory]
    [MemberData(nameof(SmallCapsPropertyInputs))]
    public void SmallCapsRuns_ConcatenationEqualsLabelText(string text)
    {
        Assert.Equal(
            UixOrnateButtonStyles.LabelText(text),
            string.Concat(UixOrnateButtonStyles.SmallCapsRuns(text).Select(r => r.Text)));
    }

    [Theory]
    [MemberData(nameof(SmallCapsPropertyInputs))]
    public void SmallCapsRuns_AdjacentRunsAlternateAndAreNonEmpty(string text)
    {
        IReadOnlyList<(string Text, bool Small)> runs = UixOrnateButtonStyles.SmallCapsRuns(text);
        Assert.NotEmpty(runs);
        Assert.All(runs, r => Assert.NotEmpty(r.Text));
        for (int i = 1; i < runs.Count; i++)
        {
            Assert.True(runs[i - 1].Small != runs[i].Small, $"Runs {i - 1} and {i} of '{text}' share Small={runs[i].Small}.");
        }
    }

    [Theory]
    [MemberData(nameof(SmallCapsPropertyInputs))]
    public void SmallCapsRuns_FirstRunFullSizeAndSmallRunsAreLettersOnly(string text)
    {
        IReadOnlyList<(string Text, bool Small)> runs = UixOrnateButtonStyles.SmallCapsRuns(text);
        Assert.False(runs[0].Small, $"First run of '{text}' is small.");
        foreach ((string runText, bool small) in runs)
        {
            if (small)
            {
                Assert.All(runText, c => Assert.True(char.IsLetter(c), $"Non-letter '{c}' in a small run of '{text}'."));
            }
        }
    }
}

public class UixOrnamentTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixOrnatePalette P = UixOrnatePalette.Adventure;
    private static readonly UixOrnateButtonMetrics Md = UixOrnateButtonStyles.Metrics(UixButtonSize.Md);
    private static readonly float ChamferOffsetFactor = 2f - MathF.Sqrt(2f);

    private static UixShapeStyle Body(float opacity = 0.6f)
    {
        UixVisual visual = UixOrnateButtonStyles.For(P).Normal with { Opacity = opacity };
        UixShapeStyle body = visual.ToShapeStyle(new UixRect(20f, 30f, 240f, 48f), Theme, 1f);
        Assert.True(body.ShadowColor.A > 0f, "Precondition: the body carries a drop shadow.");
        return body;
    }

    private static UixShapeStyle[] Build(UixOrnament o, in UixShapeStyle body)
    {
        var layers = new UixShapeStyle[UixOrnament.LayerCount];
        o.BuildLayers(body, layers);
        return layers;
    }

    [Fact]
    public void BuildLayers_WritesEightLayers()
    {
        Assert.Equal(8, UixOrnament.LayerCount);
        UixOrnament o = UixOrnament.Create(P, Md, 1f);
        var layers = new UixShapeStyle[10];
        o.BuildLayers(Body(), layers);
        for (int i = 0; i < UixOrnament.LayerCount; i++)
        {
            Assert.NotEqual(default(UixShapeStyle), layers[i]);
            Assert.True(layers[i].Rect.Width > 0f && layers[i].Rect.Height > 0f, $"Layer {i} has an empty rect.");
        }
        Assert.Equal(default(UixShapeStyle), layers[8]);
        Assert.Equal(default(UixShapeStyle), layers[9]);
    }

    [Fact]
    public void BuildLayers_SpanShorterThanEightThrows()
    {
        UixOrnament o = UixOrnament.Create(P, Md, 1f);
        UixShapeStyle body = Body();
        Assert.Throws<ArgumentException>(() => o.BuildLayers(body, new UixShapeStyle[7]));
        Assert.Throws<ArgumentException>(() => o.BuildLayers(body, Span<UixShapeStyle>.Empty));
    }

    [Fact]
    public void BuildLayers_OnlyRimCarriesBodyShadow()
    {
        UixShapeStyle body = Body();
        UixShapeStyle[] layers = Build(UixOrnament.Create(P, Md, 1f), body);

        UixShapeStyle rim = layers[UixOrnament.RimLayer];
        Assert.Equal(body.ShadowColor, rim.ShadowColor);
        Assert.Equal(body.ShadowBlur, rim.ShadowBlur);
        Assert.Equal(body.ShadowOffsetX, rim.ShadowOffsetX);
        Assert.Equal(body.ShadowOffsetY, rim.ShadowOffsetY);
        Assert.Equal(body.Rect, rim.Rect);

        for (int i = 1; i < UixOrnament.LayerCount; i++)
        {
            Assert.True(layers[i].ShadowColor.A == 0f, $"Layer {i} should not carry a shadow.");
        }
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0.5f)]
    [InlineData(0.25f)]
    public void BuildLayers_EveryLayerOpacityEqualsBodyOpacity(float opacity)
    {
        UixShapeStyle body = Body(opacity);
        UixShapeStyle[] layers = Build(UixOrnament.Create(P, Md, 1f), body);
        for (int i = 0; i < UixOrnament.LayerCount; i++)
        {
            Assert.Equal(opacity, layers[i].Opacity);
        }
    }

    [Fact]
    public void BuildLayers_RimIsChamferedFrameGradient()
    {
        UixOrnament o = UixOrnament.Create(P, Md, 1f);
        UixShapeStyle rim = Build(o, Body())[UixOrnament.RimLayer];
        Assert.Equal(default(UixCornerRadii), rim.Radii);
        Assert.Equal(UixCornerCuts.All(o.Cut), rim.Cuts);
        Assert.Equal(P.FrameLight, rim.FillFrom);
        Assert.Equal(P.FrameDark, rim.FillTo);
        Assert.Equal(135f, rim.GradientAngleDegrees);
        Assert.Equal(0f, rim.VignetteColor.A);
        Assert.Equal(0f, rim.BorderWidth);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void BuildLayers_InsetLayersFollowChamferOffset(float scale)
    {
        UixOrnament o = UixOrnament.Create(P, Md, scale);
        UixShapeStyle body = Body();
        UixShapeStyle[] layers = Build(o, body);
        UixCornerCuts cuts = UixCornerCuts.All(o.Cut);

        (int Layer, float Inset)[] insets =
        {
            (UixOrnament.BevelLayer, o.BevelInset),
            (UixOrnament.PanelLayer, o.Rim),
            (UixOrnament.LineLayer, o.LineInset),
        };
        foreach ((int layer, float inset) in insets)
        {
            Assert.Equal(body.Rect.Inflate(-inset), layers[layer].Rect);
            Assert.Equal(cuts.Offset(-inset), layers[layer].Cuts);
            float expectedCut = o.Cut - inset * ChamferOffsetFactor;
            Assert.Equal(expectedCut, layers[layer].Cuts.TopLeft, 4);
        }
    }

    [Fact]
    public void BuildLayers_PanelUsesBodyGradientAndPaletteVignette()
    {
        UixOrnament o = UixOrnament.Create(P, Md, 1f);
        UixShapeStyle body = Body();
        UixShapeStyle panel = Build(o, body)[UixOrnament.PanelLayer];
        Assert.Equal(body.FillFrom, panel.FillFrom);
        Assert.Equal(body.FillTo, panel.FillTo);
        Assert.Equal(body.GradientAngleDegrees, panel.GradientAngleDegrees);
        Assert.Equal(P.Vignette, panel.VignetteColor);
        Assert.Equal(UixOrnament.PanelEdgeColor, panel.BorderColor);
        Assert.Equal(o.PanelEdgeWidth, panel.BorderWidth);
    }

    [Fact]
    public void BuildLayers_LineIsBorderOnly()
    {
        UixOrnament o = UixOrnament.Create(P, Md, 1f);
        UixShapeStyle line = Build(o, Body())[UixOrnament.LineLayer];
        Assert.Equal(0f, line.FillFrom.A);
        Assert.Equal(0f, line.FillTo.A);
        Assert.Equal(P.Line.MultiplyAlpha(UixOrnament.LineOpacity), line.BorderColor);
        Assert.Equal(o.LineWidth, line.BorderWidth);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void BuildLayers_GemsAreDiamondsCentredOnTopAndBottomEdges(float scale)
    {
        UixOrnament o = UixOrnament.Create(P, Md, scale);
        UixShapeStyle body = Body();
        UixShapeStyle[] layers = Build(o, body);
        UixRect r = body.Rect;

        (int Layer, float Size, float Cy)[] gems =
        {
            (UixOrnament.TopGemLayer, o.GemSize, r.Y),
            (UixOrnament.TopGemCoreLayer, o.GemCoreSize, r.Y),
            (UixOrnament.BottomGemLayer, o.GemSize, r.Bottom),
            (UixOrnament.BottomGemCoreLayer, o.GemCoreSize, r.Bottom),
        };
        foreach ((int layer, float size, float cy) in gems)
        {
            UixShapeStyle g = layers[layer];
            Assert.Equal(size, g.Rect.Width, 4);
            Assert.Equal(size, g.Rect.Height, 4);
            Assert.Equal(UixCornerCuts.All(size * 0.5f), g.Cuts);
            Assert.Equal(g.Cuts, g.Cuts.ClampTo(g.Rect.Width, g.Rect.Height));
            Assert.Equal(r.CenterX, g.Rect.CenterX, 4);
            Assert.Equal(cy, g.Rect.CenterY, 4);
        }

        Assert.Equal(P.FrameLight, layers[UixOrnament.TopGemLayer].FillFrom);
        Assert.Equal(P.FrameDark, layers[UixOrnament.TopGemLayer].FillTo);
        Assert.Equal(P.GemCore, layers[UixOrnament.TopGemCoreLayer].FillFrom);
        Assert.Equal(P.GemCoreDark, layers[UixOrnament.TopGemCoreLayer].FillTo);
    }

    [Fact]
    public void Create_LengthsScaleWithGuiScale()
    {
        UixOrnament one = UixOrnament.Create(P, Md, 1f);
        UixOrnament two = UixOrnament.Create(P, Md, 2f);

        // Every frame length is whole device px, rounded per scale (STYLE-GUIDE R3 / R11, App. A D2), not scaled linearly from
        // the fractional design metrics (Md: rim 2.25, cut 10, line inset 4.25, line width 1.25, gem 10).
        Assert.Equal(1f, one.GuiScale);
        Assert.Equal(2f, one.Rim);          // Line(2.25, 1) = R(2.25)
        Assert.Equal(10f, one.Cut);
        Assert.Equal(4f, one.LineInset);    // R(4.25)
        Assert.Equal(10f, one.GemSize);
        Assert.Equal(1f, one.BevelInset);   // Line(2 * 0.45 = 0.9, 1)
        Assert.Equal(4f, one.GemCoreSize);  // 10 - 2 * R(10 * 0.56 / 2 = 2.8)

        Assert.Equal(2f, two.GuiScale);
        Assert.Equal(5f, two.Rim);          // R(4.5)
        Assert.Equal(20f, two.Cut);
        Assert.Equal(2f, two.BevelInset);   // Line(5 * 0.45 = 2.25, 1)
        Assert.Equal(9f, two.LineInset);    // R(8.5)
        // Line widths: max(1, R(lw * s)): Md's 1.25 design width is 1 px at scale 1 and R(2.5) = 3 px at scale 2.
        Assert.Equal(1f, one.LineWidth);
        Assert.Equal(3f, two.LineWidth);
        Assert.Equal(UixPixel.Line(Md.LineWidth, 1f), one.LineWidth);
        Assert.Equal(UixPixel.Line(Md.LineWidth, 2f), two.LineWidth);
        Assert.Equal(20f, two.GemSize);
        Assert.Equal(8f, two.GemCoreSize);  // 20 - 2 * R(5.6)
    }

    /// <summary>
    /// Per-scale whole-pixel frame lengths (STYLE-GUIDE R3 / R11) at the common fractional GUI scales, computed by hand from the
    /// metrics (Sm 2 / 7 / 3.25 / 1 / 8, Md 2.25 / 10 / 4.25 / 1.25 / 10, Lg 2.75 / 12 / 5.25 / 1.5 / 12):
    /// rim = Line(rim * s), bevel = Line(rim_px * 0.45, 1), cut = R(cut * s), lineInset = R(inset * s), lineWidth = Line(lw * s),
    /// gem = R(gem * s), core = gem - 2 * R(gem * 0.56 / 2) (same parity as the gem, so it centres on whole pixels).
    /// </summary>
    [Theory]
    [InlineData(UixButtonSize.Sm, 1f, 2, 1, 7, 3, 1, 8, 4)]
    [InlineData(UixButtonSize.Sm, 1.125f, 2, 1, 8, 4, 1, 9, 3)] // gem 9 (odd) keeps an odd core: 9 - 2 * R(2.52) = 3
    [InlineData(UixButtonSize.Sm, 1.25f, 3, 1, 9, 4, 1, 10, 4)]
    [InlineData(UixButtonSize.Sm, 1.375f, 3, 1, 10, 4, 1, 11, 5)]
    [InlineData(UixButtonSize.Md, 1f, 2, 1, 10, 4, 1, 10, 4)]
    [InlineData(UixButtonSize.Md, 1.125f, 3, 1, 11, 5, 1, 11, 5)]
    [InlineData(UixButtonSize.Md, 1.25f, 3, 1, 13, 5, 2, 13, 5)]
    [InlineData(UixButtonSize.Md, 1.375f, 3, 1, 14, 6, 2, 14, 6)]
    [InlineData(UixButtonSize.Lg, 1f, 3, 1, 12, 5, 2, 12, 6)]
    [InlineData(UixButtonSize.Lg, 1.125f, 3, 1, 14, 6, 2, 14, 6)]
    [InlineData(UixButtonSize.Lg, 1.25f, 3, 1, 15, 7, 2, 15, 7)]
    [InlineData(UixButtonSize.Lg, 1.375f, 4, 2, 17, 7, 2, 17, 7)]
    public void Create_FractionalScales_WholePixelLengths(UixButtonSize size, float scale, int rim, int bevel, int cut, int lineInset,
        int lineWidth, int gem, int core)
    {
        UixOrnament o = UixOrnament.Create(P, UixOrnateButtonStyles.Metrics(size), scale);
        Assert.Equal(rim, o.Rim);
        Assert.Equal(bevel, o.BevelInset);
        Assert.Equal(cut, o.Cut);
        Assert.Equal(lineInset, o.LineInset);
        Assert.Equal(lineWidth, o.LineWidth);
        Assert.Equal(gem, o.GemSize);
        Assert.Equal(core, o.GemCoreSize);
        // Core keeps the gem's parity, so the (gem - core) / 2 margin is a whole pixel.
        Assert.Equal(0f, (o.GemSize - o.GemCoreSize) % 2f);
        Assert.True(o.GemCoreSize > 0f && o.GemCoreSize < o.GemSize);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(1.25f)]
    [InlineData(1.375f)]
    public void BuildLayers_FractionalScale_GemsOnWholePixels(float scale)
    {
        UixOrnament o = UixOrnament.Create(P, Md, scale);
        UixShapeStyle body = Body();
        UixShapeStyle[] layers = Build(o, body);
        foreach (int layer in new[] { UixOrnament.TopGemLayer, UixOrnament.TopGemCoreLayer, UixOrnament.BottomGemLayer, UixOrnament.BottomGemCoreLayer })
        {
            UixRect r = layers[layer].Rect;
            Assert.Equal(MathF.Round(r.X), r.X);
            Assert.Equal(MathF.Round(r.Y), r.Y);
            Assert.Equal(MathF.Round(r.Width), r.Width);
            Assert.Equal(MathF.Round(r.Height), r.Height);
        }
        // The core sits centred inside its gem (whole-pixel margin on both sides).
        UixRect gemRect = layers[UixOrnament.TopGemLayer].Rect;
        UixRect coreRect = layers[UixOrnament.TopGemCoreLayer].Rect;
        Assert.Equal(coreRect.X - gemRect.X, gemRect.Right - coreRect.Right);
        Assert.Equal(coreRect.Y - gemRect.Y, gemRect.Bottom - coreRect.Bottom);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    public void Create_NonPositiveScaleFallsBackToOne(float scale)
    {
        Assert.Equal(UixOrnament.Create(P, Md, 1f), UixOrnament.Create(P, Md, scale));
    }

    [Fact]
    public void Create_ThinLinesNeverBelowOnePixel()
    {
        UixOrnament o = UixOrnament.Create(P, UixOrnateButtonStyles.Metrics(UixButtonSize.Sm), 0.5f);
        Assert.Equal(1f, o.LineWidth);
        Assert.Equal(1f, o.PanelEdgeWidth);
        Assert.Equal(1f, o.GemBorderWidth);
        Assert.True(o.EmbossShadowOffset >= 1f);
        Assert.True(o.EmbossHighlightOffset >= 1f);
    }

    [Fact]
    public void Create_NullPaletteThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixOrnament.Create(null!, Md, 1f));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixOrnateButtonRegistryTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixOrnateButtonRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    [Theory]
    [MemberData(nameof(UixOrnateButtonStylesTests.AllPalettes), MemberType = typeof(UixOrnateButtonStylesTests))]
    public void OrnateClass_ResolvesToForPalette(string name)
    {
        UixOrnatePalette p = UixOrnatePalette.Find(name)!;
        string className = "button.ornate." + name;
        Assert.True(UixStyleRegistry.TryGet(className, out _), $"'{className}' is not registered.");
        Assert.Equal(UixOrnateButtonStyles.For(p), UixStyleRegistry.Resolve(className, Theme));
    }

    [Fact]
    public void OrnateClasses_RegisteredForAllFivePalettes()
    {
        Assert.Equal(5, UixOrnatePalette.All.Count);
        foreach (UixOrnatePalette p in UixOrnatePalette.All)
        {
            Assert.True(UixStyleRegistry.TryGet(UixOrnateButtonStyles.ClassName(p), out _));
        }
    }

    [Fact]
    public void OrnateClass_IgnoresTheme()
    {
        UixTheme light = UixDefaultTheme.Dark with
        {
            Colors = UixDefaultTheme.Dark.Colors with { Primary = UixColor.FromHex("#ff0000") },
        };
        Assert.Equal(
            UixStyleRegistry.Resolve("button.ornate.map", Theme),
            UixStyleRegistry.Resolve("button.ornate.map", light));
    }

    [Fact]
    public void OrnateClass_SurvivesResetToBuiltIns()
    {
        UixStyleRegistry.Register("button.ornate.spells", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.25f }));
        UixStyleRegistry.ResetToBuiltIns();

        foreach (UixOrnatePalette p in UixOrnatePalette.All)
        {
            Assert.Equal(UixOrnateButtonStyles.For(p), UixStyleRegistry.Resolve(UixOrnateButtonStyles.ClassName(p), Theme));
        }
    }

    [Fact]
    public void OrnateClass_LookupIsCaseInsensitive()
    {
        Assert.True(UixStyleRegistry.TryGet("BUTTON.Ornate.Adventure", out _));
    }
}
