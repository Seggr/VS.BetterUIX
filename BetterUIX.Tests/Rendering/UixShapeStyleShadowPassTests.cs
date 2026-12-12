using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Rendering;

/// <summary>
/// The pure halves of <c>SdfShapeRenderer</c>'s two-pass shadow draw (<see cref="UixShapeStyle.ShadowOnly"/> drawn without depth
/// writes, then <see cref="UixShapeStyle.BodyOnly"/>) and the <see cref="UixShapeStyle.HasShadow"/> /
/// <see cref="UixShapeStyle.HasBody"/> pass selection. The GL side (depth mask toggling, the guard's <c>DepthWriteEnabled</c>) needs
/// a GL context and is not covered here.
/// </summary>
public class UixShapeStyleShadowPassTests
{
    private static readonly UixRect R = new(10f, 20f, 100f, 50f);

    /// <summary>Every paint channel set: gradient fill, vignette, border, shadow, partial opacity, radii and cuts.</summary>
    private static readonly UixShapeStyle Full = new()
    {
        Rect = R,
        Radii = new UixCornerRadii(4f, 5f, 6f, 7f),
        Cuts = new UixCornerCuts(0f, 2f, 0f, 3f),
        FillFrom = new UixColor(0.1f, 0.2f, 0.3f, 0.8f),
        FillTo = new UixColor(0.4f, 0.5f, 0.6f, 0.6f),
        GradientAngleDegrees = 135f,
        VignetteColor = new UixColor(0.05f, 0.06f, 0.07f, 0.5f),
        VignetteRange = 0.4f,
        BorderColor = new UixColor(0.9f, 0.8f, 0.7f, 0.75f),
        BorderWidth = 1.5f,
        ShadowColor = new UixColor(0f, 0f, 0.1f, 0.45f),
        ShadowBlur = 6f,
        ShadowOffsetX = -2f,
        ShadowOffsetY = 4f,
        Opacity = 0.9f,
    };

    // ---------- ShadowOnly ----------

    [Fact]
    public void ShadowOnly_FillVignetteBorderTransparent_RgbKept()
    {
        UixShapeStyle s = Full.ShadowOnly();
        Assert.Equal(Full.FillFrom with { A = 0f }, s.FillFrom);
        Assert.Equal(Full.FillTo with { A = 0f }, s.FillTo);
        Assert.Equal(Full.VignetteColor with { A = 0f }, s.VignetteColor);
        Assert.Equal(Full.BorderColor with { A = 0f }, s.BorderColor);
        Assert.False(s.HasBody);
    }

    [Fact]
    public void ShadowOnly_KeepsShadowGeometryAndEverythingElse()
    {
        UixShapeStyle s = Full.ShadowOnly();
        Assert.Equal(Full.ShadowColor, s.ShadowColor);
        Assert.Equal(Full.ShadowBlur, s.ShadowBlur);
        Assert.Equal(Full.ShadowOffsetX, s.ShadowOffsetX);
        Assert.Equal(Full.ShadowOffsetY, s.ShadowOffsetY);
        Assert.True(s.HasShadow);
        Assert.Equal(Full.Rect, s.Rect);
        Assert.Equal(Full.Radii, s.Radii);
        Assert.Equal(Full.Cuts, s.Cuts);
        Assert.Equal(Full.BorderWidth, s.BorderWidth);
        Assert.Equal(Full.VignetteRange, s.VignetteRange);
        Assert.Equal(Full.GradientAngleDegrees, s.GradientAngleDegrees);
        Assert.Equal(Full.Opacity, s.Opacity);
    }

    [Fact]
    public void ShadowOnly_ComputeQuad_EqualsFullStyle()
    {
        Assert.Equal(Full.ComputeQuad(), Full.ShadowOnly().ComputeQuad());
        Assert.Equal(Full.ComputeQuad(0f), Full.ShadowOnly().ComputeQuad(0f));
        // grow = 2 + 6 + max(|-2|, |4|) = 12
        Assert.Equal(R.Inflate(12f), Full.ShadowOnly().ComputeQuad());
    }

    [Fact]
    public void ShadowOnly_IsNotInvisible_WhileTheShadowHasAlpha()
    {
        Assert.False(Full.ShadowOnly().IsInvisible);
    }

    // ---------- BodyOnly ----------

    [Fact]
    public void BodyOnly_ShadowAlphaZero_RestKept()
    {
        UixShapeStyle s = Full.BodyOnly();
        Assert.Equal(0f, s.ShadowColor.A);
        Assert.Equal(Full.ShadowColor with { A = 0f }, s.ShadowColor);
        Assert.False(s.HasShadow);
        Assert.True(s.HasBody);
        Assert.Equal(Full with { ShadowColor = Full.ShadowColor with { A = 0f } }, s);
    }

    [Fact]
    public void BodyOnly_ComputeQuad_IsRectPlusAaMargin()
    {
        UixShapeStyle s = Full.BodyOnly();
        Assert.Equal(R.Inflate(2f), s.ComputeQuad());
        Assert.Equal(R.Inflate(3.5f), s.ComputeQuad(3.5f));
        Assert.Equal(R, s.ComputeQuad(0f));
    }

    [Fact]
    public void ShadowOnlyAndBodyOnly_ArePassThroughWithoutShadow()
    {
        UixShapeStyle noShadow = UixShapeStyle.Solid(R, UixColor.White, 4f);
        Assert.Equal(noShadow, noShadow.BodyOnly());
        Assert.True(noShadow.ShadowOnly().IsInvisible);
    }

    // ---------- HasShadow / HasBody ----------

    [Theory]
    // fillFromA, fillToA, borderWidth, borderA, shadowA, hasBody, hasShadow
    [InlineData(1f, 1f, 0f, 0f, 0f, true, false)]
    [InlineData(0.3f, 0f, 0f, 0f, 0f, true, false)]
    [InlineData(0f, 0.3f, 0f, 0f, 0f, true, false)]
    [InlineData(0f, 0f, 0f, 0f, 0f, false, false)]
    [InlineData(0f, 0f, 1f, 1f, 0f, true, false)]
    [InlineData(0f, 0f, 1f, 0f, 0f, false, false)] // border without alpha
    [InlineData(0f, 0f, 0f, 1f, 0f, false, false)] // border without width
    [InlineData(0f, 0f, -1f, 1f, 0f, false, false)] // negative width
    [InlineData(0f, 0f, 0f, 0f, 0.5f, false, true)] // shadow only
    [InlineData(1f, 1f, 0f, 0f, 0.5f, true, true)]
    [InlineData(0f, 0f, 2f, 0.5f, 0.01f, true, true)]
    public void HasBodyAndHasShadow_TruthTable(float fillFromA, float fillToA, float borderWidth, float borderA, float shadowA,
        bool hasBody, bool hasShadow)
    {
        var s = new UixShapeStyle
        {
            Rect = R,
            FillFrom = new UixColor(1f, 0f, 0f, fillFromA),
            FillTo = new UixColor(0f, 1f, 0f, fillToA),
            BorderWidth = borderWidth,
            BorderColor = new UixColor(0f, 0f, 1f, borderA),
            ShadowColor = new UixColor(0f, 0f, 0f, shadowA),
            ShadowBlur = 4f,
        };
        Assert.Equal(hasBody, s.HasBody);
        Assert.Equal(hasShadow, s.HasShadow);
    }

    [Fact]
    public void HasBody_IgnoresOpacityAndVignette()
    {
        Assert.True((Full with { Opacity = 0f }).HasBody);
        var vignetteOnly = new UixShapeStyle { Rect = R, VignetteColor = UixColor.Black };
        Assert.False(vignetteOnly.HasBody); // the vignette only tints the fill's RGB: with a transparent fill nothing shows
    }

    [Fact]
    public void HasShadow_IgnoresBlurAndOffset_OnlyAlphaCounts()
    {
        Assert.False((Full with { ShadowColor = Full.ShadowColor with { A = 0f } }).HasShadow);
        Assert.True((Full with { ShadowBlur = 0f, ShadowOffsetX = 0f, ShadowOffsetY = 0f }).HasShadow);
    }

    [Fact]
    public void DefaultStyle_HasNeitherBodyNorShadow()
    {
        var s = new UixShapeStyle();
        Assert.False(s.HasBody);
        Assert.False(s.HasShadow);
    }
}
