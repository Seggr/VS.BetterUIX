using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// The boss health bar name label restyle (TODO-0140, key <c>RestyleBossBarLabel</c>): <see cref="UixBossBarLabelStyles"/> (class
/// <c>bossbar.label</c>) and its resolved <see cref="UixBossBarLabelPaint"/>. Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixBossBarLabelStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    public UixBossBarLabelStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    // ---------- constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("bossbar.label", UixBossBarLabelStyles.LabelClass);
        Assert.Equal(0.7f, UixBossBarLabelStyles.StrokeAlpha);
        Assert.Equal(1.5f, UixBossBarLabelStyles.StrokeWidth);
        Assert.Equal(UixFontWeight.Medium, UixBossBarLabelStyles.Weight);
        Assert.Equal(UixTextSize.Sm, UixBossBarLabelStyles.Size);
    }

    // ---------- registration ----------

    [Fact]
    public void LabelClass_IsRegistered()
    {
        Assert.True(UixStyleRegistry.TryGet(UixBossBarLabelStyles.LabelClass, out _));
        Assert.True(UixStyleRegistry.TryGet("BOSSBAR.LABEL", out _));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Resolve_EqualsLabel_EveryPreset(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        Assert.Equal(UixBossBarLabelStyles.Label(theme), UixStyleRegistry.Resolve(UixBossBarLabelStyles.LabelClass, theme));
    }

    // ---------- Label(theme) ----------

    [Fact]
    public void Label_Uniform_TextAndShadowOutline()
    {
        UixStateStyles s = UixBossBarLabelStyles.Label(Theme);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(C.Shadow.MultiplyAlpha(0.7f), s.Normal.BorderColor);
        Assert.Equal(C.Shadow.A * 0.7f, s.Normal.BorderColor.A, 5);
        Assert.Equal(C.Shadow.R, s.Normal.BorderColor.R);
        Assert.Equal(C.Shadow.G, s.Normal.BorderColor.G);
        Assert.Equal(C.Shadow.B, s.Normal.BorderColor.B);
        Assert.Equal(1.5f, s.Normal.BorderWidth);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void Label_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixBossBarLabelStyles.Label(null!));
    }

    // ---------- Paint(theme, scale) ----------

    [Fact]
    public void Paint_DarkScale1_ClassDefault()
    {
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, 1f);
        Assert.Equal(C.Text, p.TextColor);
        Assert.Equal(C.Shadow.MultiplyAlpha(0.7f), p.StrokeColor);
        Assert.Equal(0.7f, p.StrokeColor.A, 5); // Dark shadow token is opaque black
        Assert.Equal(2f, p.StrokeWidth);
        Assert.Equal(Theme.Typography.Sizes.Sm, p.FontSize);
        Assert.Equal(15f, p.FontSize);
        Assert.Equal(UixFontWeight.Medium, p.Weight);
    }

    [Theory]
    [InlineData(1f, 2f)]
    [InlineData(1.125f, 2f)]
    [InlineData(2f, 3f)]
    [InlineData(0.5f, 1f)]
    [InlineData(float.NaN, 2f)]
    [InlineData(0f, 2f)]
    [InlineData(float.PositiveInfinity, 2f)]
    [InlineData(-1f, 2f)]
    public void Paint_StrokeWidth_RoundedPerScale(float scale, float expected)
    {
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(expected, p.StrokeWidth);
        Assert.True(p.StrokeWidth >= 1f);
        Assert.Equal(15f, p.FontSize); // unscaled
    }

    [Fact]
    public void Paint_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixBossBarLabelStyles.Paint(null!, 1f));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Paint_EveryPreset_TextAndShadowTokens(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(theme, 1f);
        Assert.Equal(theme.Colors.Text, p.TextColor);
        Assert.Equal(theme.Colors.Shadow.MultiplyAlpha(0.7f), p.StrokeColor);
        Assert.Equal(theme.Typography.Sizes.Sm, p.FontSize);
        Assert.Equal(p.StrokeColor.A > 0f ? 2f : 0f, p.StrokeWidth);
    }

    // ---------- style documents ----------

    [Fact]
    public void StyleDocument_BorderWidthZero_NoStroke()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bossbar.label", "base": "bossbar.label", "states": { "normal": { "border-width": 0 } } }
            """));
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, 1f);
        Assert.Equal(0f, p.StrokeWidth);
        Assert.Equal(C.Text, p.TextColor);
    }

    [Fact]
    public void StyleDocument_TransparentBorder_NoStroke()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bossbar.label", "base": "bossbar.label", "states": { "normal": { "border-color": "transparent" } } }
            """));
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, 2f);
        Assert.Equal(0f, p.StrokeColor.A);
        Assert.Equal(0f, p.StrokeWidth);
    }

    [Fact]
    public void StyleDocument_OpacityHalf_HalvesTextAndStrokeAlpha()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bossbar.label", "base": "bossbar.label", "states": { "normal": { "opacity": 0.5 } } }
            """));
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, 1f);
        Assert.Equal(C.Text.MultiplyAlpha(0.5f), p.TextColor);
        Assert.Equal(C.Shadow.MultiplyAlpha(0.7f).MultiplyAlpha(0.5f), p.StrokeColor);
        Assert.Equal(C.Text.A * 0.5f, p.TextColor.A, 5);
        Assert.Equal(0.35f, p.StrokeColor.A, 5);
        Assert.Equal(2f, p.StrokeWidth);
    }

    [Fact]
    public void StyleDocument_TextAndBorderOverride_ReachPaint()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bossbar.label", "base": "bossbar.label",
              "states": { "normal": { "text-color": "#123456", "border-color": "#ff000080", "border-width": 3 } } }
            """));
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, 1f);
        Assert.Equal(UixColor.FromHex("#123456"), p.TextColor);
        Assert.Equal(UixColor.FromHex("#ff000080"), p.StrokeColor);
        Assert.Equal(3f, p.StrokeWidth);
    }

    [Fact]
    public void ResetToBuiltIns_RestoresDefaultPaint()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "bossbar.label", "base": "bossbar.label", "states": { "normal": { "border-width": 0 } } }
            """));
        Assert.Equal(0f, UixBossBarLabelStyles.Paint(Theme, 1f).StrokeWidth);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(2f, UixBossBarLabelStyles.Paint(Theme, 1f).StrokeWidth);
    }
    // ---------- TODO-0420: Paint through UixTextOutline.Of, paint.Outline ----------

    /// <summary>The pre-TODO-0420 formula: opacity fade on both colours, width = UixPixel.Line of the border width when the faded alpha &gt; 0.</summary>
    private static UixBossBarLabelPaint OldPaint(UixTheme theme, UixVisual v, float scale)
    {
        float opacity = float.IsFinite(v.Opacity) ? Math.Clamp(v.Opacity, 0f, 1f) : 1f;
        UixColor text = v.TextColor.MultiplyAlpha(opacity);
        UixColor stroke = v.BorderColor.MultiplyAlpha(opacity);
        float width = stroke.A > 0f ? UixPixel.Line(v.BorderWidth, UixPixel.SafeScale(scale)) : 0f;
        return new UixBossBarLabelPaint(text, stroke, width, theme.Typography.Sizes.Get(UixBossBarLabelStyles.Size), UixBossBarLabelStyles.Weight);
    }

    private static UixVisual RegisterLabel(float opacity, float borderWidth)
    {
        UixVisual v = UixBossBarLabelStyles.Label(Theme).Normal with { Opacity = opacity, BorderWidth = borderWidth };
        UixStyleRegistry.Register(UixBossBarLabelStyles.LabelClass, _ => UixStateStyles.Uniform(v));
        return v;
    }

    public static IEnumerable<object[]> ScaleOpacityWidth()
    {
        float[] scales = { 1f, 1.125f, 2f, 0.5f, float.NaN, 0f };
        float[] opacities = { 0f, 0.5f, float.NaN, 1f };
        float[] widths = { 1.5f, 3f, 0.4f, 0f, -2f, float.NaN };
        foreach (float s in scales)
        {
            foreach (float o in opacities)
            {
                foreach (float w in widths)
                {
                    yield return new object[] { s, o, w };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(ScaleOpacityWidth))]
    public void Paint_EqualsOldFormula(float scale, float opacity, float borderWidth)
    {
        UixVisual v = RegisterLabel(opacity, borderWidth);
        UixBossBarLabelPaint expected = OldPaint(Theme, v, scale);
        UixBossBarLabelPaint actual = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(float.NaN)]
    public void Paint_FullyFaded_NoOutline(float scale)
    {
        RegisterLabel(0f, 1.5f);
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(0f, p.StrokeWidth);
        Assert.Equal(0f, p.StrokeColor.A);
        Assert.Equal(0f, p.TextColor.A);
        Assert.False(p.Outline.IsVisible);
        Assert.Equal(0, p.Outline.Padding);
    }

    [Theory]
    [InlineData(1f, 2f)]
    [InlineData(1.125f, 2f)]
    [InlineData(2f, 3f)]
    [InlineData(0.5f, 1f)]
    [InlineData(float.NaN, 2f)]
    [InlineData(0f, 2f)]
    public void Paint_OpacityHalfOrNaN_KeepsWidth(float scale, float expected)
    {
        RegisterLabel(0.5f, 1.5f);
        Assert.Equal(expected, UixBossBarLabelStyles.Paint(Theme, scale).StrokeWidth);
        RegisterLabel(float.NaN, 1.5f);
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(expected, p.StrokeWidth);
        Assert.Equal(C.Shadow.MultiplyAlpha(0.7f), p.StrokeColor); // NaN opacity = 1
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(2f)]
    [InlineData(0.5f)]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    public void Paint_EqualsTextOutlineOf_WithFadedColour(float scale)
    {
        UixVisual v = RegisterLabel(0.5f, 1.5f);
        UixTextOutline of = UixTextOutline.Of(v, scale);
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(of.Width, p.StrokeWidth);
        Assert.Equal(v.BorderColor.MultiplyAlpha(0.5f), p.StrokeColor);
    }

    [Theory]
    [InlineData(0f, 1.5f, 1f)]
    [InlineData(0.5f, 1.5f, 2f)]
    [InlineData(1f, 3f, 1f)]
    [InlineData(1f, 0f, 1f)]
    [InlineData(1f, 1.5f, float.NaN)]
    public void Outline_MatchesStrokeColorAndWidth(float opacity, float borderWidth, float scale)
    {
        RegisterLabel(opacity, borderWidth);
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(new UixTextOutline(p.StrokeColor, p.StrokeWidth), p.Outline);
        Assert.Equal(p.StrokeColor, p.Outline.Color);
        Assert.Equal(p.StrokeWidth, p.Outline.Width);
        Assert.Equal(p.StrokeWidth > 0f, p.Outline.IsVisible);
    }

    [Fact]
    public void Outline_DefaultPaint_IsVisible2px()
    {
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, 1f);
        Assert.True(p.Outline.IsVisible);
        Assert.Equal(2f, p.Outline.Width);
        Assert.Equal(2, p.Outline.Padding);
        Assert.Equal(C.Shadow.MultiplyAlpha(0.7f), p.Outline.Color);
    }

    [Fact]
    public void Outline_OfDirectlyBuiltPaint_UsesItsFields()
    {
        var paint = new UixBossBarLabelPaint(UixColor.FromHex("#ffffff"), UixColor.FromHex("#ff000080"), 3f, 15f, UixFontWeight.Medium);
        Assert.Equal(new UixTextOutline(UixColor.FromHex("#ff000080"), 3f), paint.Outline);
        Assert.False((paint with { StrokeWidth = 0f }).Outline.IsVisible);
    }

    /// <summary>Known intended change (TODO-0420): an infinite border width now gives no outline (UixTextOutline.Of); it was 1 px.</summary>
    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Paint_InfiniteBorderWidth_NoOutline_WasOnePx(float scale)
    {
        UixVisual v = RegisterLabel(1f, float.PositiveInfinity);
        Assert.Equal(1f, OldPaint(Theme, v, scale).StrokeWidth);
        UixBossBarLabelPaint p = UixBossBarLabelStyles.Paint(Theme, scale);
        Assert.Equal(0f, p.StrokeWidth);
        Assert.False(p.Outline.IsVisible);
    }

    /// <summary>Source guard: the boss bar font applies the paint's outline (BossBarLabelPatch.CreateFont, TODO-0420).</summary>
    [Fact]
    public void BossBarLabelPatch_CreateFont_AppliesPaintOutline()
    {
        string path = System.IO.Path.Combine(BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "Vanilla",
            "BossBarLabelPatch.cs");
        string src = System.Text.RegularExpressions.Regex.Replace(System.IO.File.ReadAllText(path), @"\s+", " ");
        Assert.Contains("return paint.Outline.ApplyTo(font);", src);
        Assert.DoesNotContain("font.WithStroke(paint.StrokeColor", src);
    }
}
