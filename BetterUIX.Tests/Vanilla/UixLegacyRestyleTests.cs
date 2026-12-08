using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Pure helpers of the global restyle of vanilla elements (tier B): <see cref="UixLegacyScrollbarLayout"/>,
/// <see cref="UixLegacySwitchLayout"/>, <see cref="UixLegacyStyles"/> and the testable statics of <see cref="UixScrollbar"/>.
/// </summary>
public class UixLegacyRestyleTests
{
    private const float Eps = 1e-4f;
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    private static void AssertNear(float expected, float actual, string what = "")
        => Assert.True(Math.Abs(expected - actual) <= Eps, $"{what}: expected {expected}, got {actual}");

    private static void AssertColorNear(UixColor expected, UixColor actual, string what = "")
    {
        AssertNear(expected.R, actual.R, what + ".R");
        AssertNear(expected.G, actual.G, what + ".G");
        AssertNear(expected.B, actual.B, what + ".B");
        AssertNear(expected.A, actual.A, what + ".A");
    }

    private static void AssertRectNear(UixRect expected, UixRect actual, string what = "")
    {
        AssertNear(expected.X, actual.X, what + ".X");
        AssertNear(expected.Y, actual.Y, what + ".Y");
        AssertNear(expected.Width, actual.Width, what + ".Width");
        AssertNear(expected.Height, actual.Height, what + ".Height");
    }

    private static void AssertFinite(UixRect r, string what)
        => Assert.True(float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height),
            $"{what} is not finite: {r}");

    private static void AssertFinite(UixColor c, string what)
        => Assert.True(float.IsFinite(c.R) && float.IsFinite(c.G) && float.IsFinite(c.B) && float.IsFinite(c.A),
            $"{what} is not finite: ({c.R}, {c.G}, {c.B}, {c.A})");

    private static void AssertVisualNear(UixVisual expected, UixVisual actual, string what = "")
    {
        AssertColorNear(expected.FillFrom, actual.FillFrom, what + ".FillFrom");
        AssertColorNear(expected.FillTo, actual.FillTo, what + ".FillTo");
        AssertColorNear(expected.BorderColor, actual.BorderColor, what + ".BorderColor");
        AssertNear(expected.BorderWidth, actual.BorderWidth, what + ".BorderWidth");
        AssertNear(expected.Radius, actual.Radius, what + ".Radius");
        AssertNear(expected.Opacity, actual.Opacity, what + ".Opacity");
        AssertNear(expected.Elevation, actual.Elevation, what + ".Elevation");
    }

    // ================= UixLegacyScrollbarLayout =================

    [Fact]
    public void Scrollbar_Constants()
    {
        Assert.Equal(4f, UixLegacyScrollbarLayout.CompactThumbWidth);
        Assert.Equal(6f, UixLegacyScrollbarLayout.CompactThumbHoverWidth);
    }

    [Theory]
    [InlineData(false, 0f, 6f)]
    [InlineData(false, 1f, 8f)]
    [InlineData(false, 0.5f, 7f)]
    [InlineData(false, -3f, 6f)]
    [InlineData(false, 9f, 8f)]
    [InlineData(false, float.NegativeInfinity, 6f)]
    [InlineData(false, float.PositiveInfinity, 8f)]
    [InlineData(true, 0f, 4f)]
    [InlineData(true, 1f, 6f)]
    [InlineData(true, 0.5f, 5f)]
    [InlineData(true, -1f, 4f)]
    [InlineData(true, 2f, 6f)]
    public void ThumbWidth_RestToHover_Clamped(bool compact, float hover, float expected)
    {
        Assert.Equal(expected, UixLegacyScrollbarLayout.ThumbWidth(compact, hover));
    }

    [Fact]
    public void ThumbWidth_FullUsesScrollViewWidths()
    {
        Assert.Equal(UixScrollView.ThumbWidth, UixLegacyScrollbarLayout.ThumbWidth(false, 0f));
        Assert.Equal(UixScrollView.ThumbHoverWidth, UixLegacyScrollbarLayout.ThumbWidth(false, 1f));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThumbWidth_NaNHover_IsFiniteRestWidth(bool compact)
    {
        float w = UixLegacyScrollbarLayout.ThumbWidth(compact, float.NaN);
        Assert.Equal(compact ? UixLegacyScrollbarLayout.CompactThumbWidth : UixScrollView.ThumbWidth, w);
    }

    [Fact]
    public void Compute_CentredTrackFullHeight_ThumbAtHandle()
    {
        var inner = new UixRect(100f, 50f, 20f, 200f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 30f, 40f, 0f, false, 1f);

        Assert.Equal(6f, g.Width);
        AssertRectNear(new UixRect(107f, 50f, 6f, 200f), g.Track, "Track");
        AssertRectNear(new UixRect(107f, 80f, 6f, 40f), g.Thumb, "Thumb");
        Assert.True(g.CanScroll);
        AssertNear(inner.CenterX, g.Track.CenterX, "centred");
    }

    [Fact]
    public void Compute_ScaleAndHoverWidenThumb()
    {
        var inner = new UixRect(0f, 0f, 40f, 100f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 0f, 10f, 1f, true, 2f);
        Assert.Equal(12f, g.Width); // compact hover 6 x scale 2
        AssertNear(14f, g.Track.X, "Track.X");
        Assert.Equal(g.Width, g.Thumb.Width);
        Assert.Equal(g.Track.X, g.Thumb.X);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void Compute_InvalidScale_CountsAsOne(float scale)
    {
        var inner = new UixRect(0f, 0f, 20f, 100f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 0f, 10f, 0f, false, scale);
        Assert.Equal(6f, g.Width);
    }

    /// <summary>
    /// Whole device px (R2, PX-11): width = R(thumb * s), x = R(inner.X + (inner.W - width) / 2). Rest thumb 6 / hover 8
    /// (compact 4 / 6). E.g. 1.125: R(6.75) = 7, x = R(100 + 6.5) = 107; 1.25: R(7.5) = 8, x = 106; 1.375: R(8.25) = 8, x = 106.
    /// </summary>
    [Theory]
    [InlineData(1f, false, 0f, 100f, 20f, 6f, 107f)]
    [InlineData(1.125f, false, 0f, 100f, 20f, 7f, 107f)]
    [InlineData(1.25f, false, 0f, 100f, 20f, 8f, 106f)]
    [InlineData(1.375f, false, 0f, 100f, 20f, 8f, 106f)]
    [InlineData(1.375f, false, 0.5f, 100f, 20f, 10f, 105f)] // thumb 7 x 1.375 = 9.625
    [InlineData(1.125f, true, 0f, 100f, 20f, 5f, 108f)]     // compact 4 x 1.125 = 4.5 -> 5, x = R(107.5) = 108
    [InlineData(1.375f, true, 1f, 100f, 20f, 8f, 106f)]     // compact hover 6 x 1.375 = 8.25
    [InlineData(1.125f, false, 0f, 100.3f, 20.4f, 7f, 107f)] // fractional inner: x = R(100.3 + 6.7)
    [InlineData(1.25f, false, 0f, 100.2f, 20.4f, 8f, 106f)]  // x = R(100.2 + 6.2) = R(106.4)
    public void Compute_FractionalScale_WholePixelTrack(float scale, bool compact, float hover, float innerX, float innerW, float width,
        float x)
    {
        var inner = new UixRect(innerX, 50f, innerW, 200f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 30f, 40f, hover, compact, scale);
        Assert.Equal(width, g.Width);
        Assert.Equal(width, g.Track.Width);
        Assert.Equal(x, g.Track.X);
        Assert.Equal(g.Track.X, g.Thumb.X);
        Assert.Equal(g.Track.Width, g.Thumb.Width);
        Assert.Equal(MathF.Floor(g.Track.X), g.Track.X);
        Assert.Equal(MathF.Floor(g.Track.Right), g.Track.Right);
    }

    /// <summary>
    /// Capped by a fractional inner width, the width is floor(inner) (stays whole and inside): inner 3.4 at scale 4 (thumb 32)
    /// gives 3 at x = R(5 + 0.2) = 5; inner 5.3 + 3.6 gives 3 at x = R(5.3 + 0.3) = 6.
    /// </summary>
    [Theory]
    [InlineData(5f, 3.4f, 3f, 5f)]
    [InlineData(5.3f, 3.6f, 3f, 6f)]
    [InlineData(0f, 0.6f, 0f, 0f)]   // floor(0.6) = 0: no track instead of a sub-pixel one; x = R(0.3) = 0
    [InlineData(2f, 9.9f, 9f, 2f)]   // floor(9.9) = 9 < R(8 * 4); x = R(2 + 0.45) = 2
    public void Compute_FractionalInnerWidthCap_FlooredWidth(float innerX, float innerW, float width, float x)
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(innerX, 0f, innerW, 100f), 0f, 10f, 1f, false, 4f);
        Assert.Equal(width, g.Width);
        Assert.Equal(width, g.Track.Width);
        Assert.Equal(x, g.Track.X);
        Assert.Equal(g.Track.X, g.Thumb.X);
        Assert.Equal(g.Width, g.Thumb.Width);
    }

    [Fact]
    public void Compute_WidthCappedAtInnerWidth()
    {
        var inner = new UixRect(5f, 0f, 3f, 100f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 0f, 10f, 1f, false, 4f);
        Assert.Equal(3f, g.Width);
        Assert.Equal(5f, g.Track.X);
    }

    [Fact]
    public void Compute_HandleAtTop()
    {
        var inner = new UixRect(0f, 10f, 10f, 100f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 0f, 25f, 0f, false, 1f);
        Assert.Equal(10f, g.Thumb.Y);
        Assert.Equal(25f, g.Thumb.Height);
    }

    [Fact]
    public void Compute_HandleAtBottom_EndsAtTrackBottom()
    {
        var inner = new UixRect(0f, 10f, 10f, 100f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 75f, 25f, 0f, false, 1f);
        Assert.Equal(g.Track.Bottom, g.Thumb.Bottom);
    }

    [Theory]
    [InlineData(-50f, 0f)]
    [InlineData(500f, 75f)]
    [InlineData(float.PositiveInfinity, 0f)] // not finite counts as 0
    [InlineData(float.NaN, 0f)]
    public void Compute_HandlePositionClampedIntoTrack(float position, float expectedTop)
    {
        var inner = new UixRect(0f, 10f, 10f, 100f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, position, 25f, 0f, false, 1f);
        Assert.Equal(10f + expectedTop, g.Thumb.Y);
        Assert.True(g.Thumb.Y >= g.Track.Y && g.Thumb.Bottom <= g.Track.Bottom + Eps);
    }

    [Fact]
    public void Compute_HandleTallerThanTrack_ClampedAndCannotScroll()
    {
        var inner = new UixRect(0f, 0f, 10f, 50f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 10f, 80f, 0f, false, 1f);
        Assert.Equal(50f, g.Thumb.Height);
        Assert.Equal(0f, g.Thumb.Y);
        Assert.False(g.CanScroll);
    }

    [Theory]
    [InlineData(100f, 100f, false)]
    [InlineData(100f, 99.9995f, false)] // within vanilla's 0.001 tolerance
    [InlineData(100f, 99.99f, true)]
    [InlineData(100f, 0f, true)]
    public void Compute_CanScroll_FollowsVanillaTolerance(float innerH, float handleH, bool expected)
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(0f, 0f, 10f, innerH), 0f, handleH, 0f, false, 1f);
        Assert.Equal(expected, g.CanScroll);
    }

    [Fact]
    public void Compute_TinyTrack()
    {
        var inner = new UixRect(0f, 0f, 10f, 0.5f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 3f, 10f, 0f, false, 1f);
        Assert.Equal(0.5f, g.Track.Height);
        Assert.Equal(0.5f, g.Thumb.Height);
        Assert.Equal(0f, g.Thumb.Y);
        Assert.False(g.CanScroll);
    }

    [Fact]
    public void Compute_TinyTrackTinyHandle_CanScroll()
    {
        var inner = new UixRect(0f, 0f, 10f, 0.5f);
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(inner, 1f, 0.1f, 0f, false, 1f);
        Assert.True(g.CanScroll);
        AssertNear(0.4f, g.Thumb.Y, "Thumb.Y");
        Assert.True(g.Thumb.Bottom <= g.Track.Bottom + Eps);
    }

    [Fact]
    public void Compute_ZeroSizedInner_ZeroWidthNoScroll()
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(4f, 6f, 0f, 0f), 0f, 0f, 0f, false, 1f);
        Assert.Equal(0f, g.Width);
        Assert.Equal(new UixRect(4f, 6f, 0f, 0f), g.Track);
        Assert.Equal(0f, g.Thumb.Height);
        Assert.False(g.CanScroll);
    }

    [Fact]
    public void Compute_NegativeInner_ClampedToZero()
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(4f, 6f, -10f, -20f), 5f, 3f, 0f, false, 1f);
        Assert.Equal(0f, g.Width);
        Assert.Equal(0f, g.Track.Height);
        Assert.Equal(0f, g.Thumb.Height);
        Assert.Equal(6f, g.Thumb.Y);
        Assert.False(g.CanScroll);
    }

    [Fact]
    public void Compute_NegativeHandleHeight_ZeroThumb()
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(0f, 0f, 10f, 100f), 20f, -5f, 0f, false, 1f);
        Assert.Equal(0f, g.Thumb.Height);
        Assert.Equal(20f, g.Thumb.Y);
    }

    [Fact]
    public void Compute_NaNHandleHeight_ZeroThumbStillScrollable()
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(0f, 0f, 10f, 100f), 20f, float.NaN, 0f, false, 1f);
        AssertFinite(g.Thumb, "Thumb");
        Assert.Equal(0f, g.Thumb.Height);
        Assert.True(g.CanScroll);
    }

    [Fact]
    public void Compute_NaNHover_FiniteGeometry()
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(0f, 0f, 20f, 100f), 10f, 20f, float.NaN, false, 1f);
        Assert.True(float.IsFinite(g.Width), $"Width = {g.Width}");
        AssertFinite(g.Track, "Track");
        AssertFinite(g.Thumb, "Thumb");
    }

    [Fact]
    public void Compute_NaNInnerSize_FiniteGeometry()
    {
        UixLegacyScrollbarGeometry g = UixLegacyScrollbarLayout.Compute(new UixRect(0f, 0f, float.NaN, float.NaN), 10f, 20f, 0f, false, 1f);
        Assert.True(float.IsFinite(g.Width), $"Width = {g.Width}");
        AssertFinite(g.Track, "Track");
        AssertFinite(g.Thumb, "Thumb");
        Assert.False(g.CanScroll);
    }

    // ================= UixScrollbar statics =================

    [Fact]
    public void Scrollbar_InnerRect_RenderPositionPlusPadding()
    {
        // renderX / renderY / InnerWidth / InnerHeight are computed properties of the game API; set the backing fields.
        var bounds = new ElementBounds
        {
            ParentBounds = ElementBounds.Empty,
            absFixedX = 100,
            absFixedY = 40,
            absPaddingX = 3,
            absPaddingY = 5,
            absInnerWidth = 20,
            absInnerHeight = 300,
        };
        UixRect r = UixScrollbar.InnerRect(bounds);
        Assert.Equal((float)(bounds.renderX + 3), r.X);
        Assert.Equal((float)(bounds.renderY + 5), r.Y);
        Assert.Equal((float)bounds.InnerWidth, r.Width);
        Assert.Equal((float)bounds.InnerHeight, r.Height);
    }

    [Fact]
    public void Scrollbar_InnerRect_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixScrollbar.InnerRect(null!));
    }

    [Fact]
    public void Scrollbar_UpdateHover_AnimatesTowardHotAndBack()
    {
        AnimatedValue<float> hover = AnimatedValue.Float(0f);
        Assert.Equal(0f, UixScrollbar.UpdateHover(hover, false, Theme, 0.016f));

        float partial = UixScrollbar.UpdateHover(hover, true, Theme, 0.001f);
        Assert.InRange(partial, 0f, 1f);
        Assert.Equal(1f, UixScrollbar.UpdateHover(hover, true, Theme, 10f));
        Assert.Equal(0f, UixScrollbar.UpdateHover(hover, false, Theme, 10f));
    }

    [Fact]
    public void Scrollbar_UpdateHover_NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixScrollbar.UpdateHover(null!, true, Theme, 0f));
        Assert.Throws<ArgumentNullException>(() => UixScrollbar.UpdateHover(AnimatedValue.Float(0f), true, null!, 0f));
    }

    [Fact]
    public void Scrollbar_DrawThemed_NullRuntimeThrows()
    {
        Assert.Throws<ArgumentNullException>(() =>
            UixScrollbar.DrawThemed(null!, new UixRect(0f, 0f, 10f, 10f), 0f, 5f, 0f, 0f, compact: false));
    }

    // ================= UixLegacySwitchLayout =================

    [Fact]
    public void Switch_VanillaDefaultSquare()
    {
        // Vanilla AddSwitch: size 30, padding 4 -> inner 22, unit 22/36, track 22 x 12.22 centred at y 8.89.
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 30f, 4f);
        float unit = 22f / 36f;
        AssertNear(unit, g.Unit, "Unit");
        AssertRectNear(new UixRect(4f, (30f - 20f * unit) / 2f, 22f, 20f * unit), g.Track, "Track");
        AssertNear(12.2222f, g.Track.Height, "Track.Height");
        AssertNear(8.8889f, g.Track.Y, "Track.Y");
        AssertNear(15f, g.Track.CenterY, "centred");
    }

    [Fact]
    public void Switch_OffsetByPosition()
    {
        UixLegacySwitchGeometry a = UixLegacySwitchLayout.Compute(0f, 0f, 30f, 4f);
        UixLegacySwitchGeometry b = UixLegacySwitchLayout.Compute(50f, 70f, 30f, 4f);
        AssertRectNear(a.Track.Offset(50f, 70f), b.Track, "Track");
        Assert.Equal(a.Unit, b.Unit);
    }

    [Fact]
    public void Switch_KeepsFormMetricsAspect()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 90f, 9f);
        AssertNear(UixFormMetrics.SwitchWidth / UixFormMetrics.SwitchHeight, g.Track.Width / g.Track.Height, "aspect");
    }

    [Theory]
    [InlineData(0f, 4f)]
    [InlineData(-30f, 4f)]
    [InlineData(30f, 15f)]  // padding = half the edge: no inner width
    [InlineData(30f, 100f)] // padding clamped to half the edge
    public void Switch_DegenerateSizes_ZeroTrack(float size, float padding)
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(10f, 20f, size, padding);
        Assert.Equal(0f, g.Unit);
        Assert.Equal(0f, g.Track.Width);
        Assert.Equal(0f, g.Track.Height);
        AssertFinite(g.Track, "Track");
    }

    [Fact]
    public void Switch_NegativePadding_ClampedToZero()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 36f, -5f);
        Assert.Equal(1f, g.Unit);
        Assert.Equal(new UixRect(0f, 8f, 36f, 20f), g.Track);
    }

    [Theory]
    [InlineData(float.NaN, 4f)]
    [InlineData(30f, float.NaN)]
    [InlineData(float.PositiveInfinity, 4f)]
    public void Switch_NonFiniteInput_FiniteGeometry(float size, float padding)
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, size, padding);
        Assert.True(float.IsFinite(g.Unit), $"Unit = {g.Unit}");
        AssertFinite(g.Track, "Track");
    }

    [Fact]
    public void SwitchThumb_Off_AtLeftInset()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 30f, 4f);
        UixRect t = UixLegacySwitchLayout.Thumb(g, 0f);
        float u = g.Unit;
        AssertRectNear(new UixRect(g.Track.X + 2f * u, g.Track.Y + 2f * u, 16f * u, 16f * u), t, "Thumb");
    }

    [Fact]
    public void SwitchThumb_On_AtRightInset()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 30f, 4f);
        UixRect t = UixLegacySwitchLayout.Thumb(g, 1f);
        AssertNear(g.Track.Right - UixFormMetrics.SwitchThumbInset * g.Unit, t.Right, "Right");
        AssertNear(g.Track.CenterY, t.CenterY, "CenterY");
    }

    [Fact]
    public void SwitchThumb_StaysInsideTrack()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(12f, 34f, 30f, 4f);
        foreach (float p in new[] { 0f, 0.25f, 0.5f, 1f })
        {
            UixRect t = UixLegacySwitchLayout.Thumb(g, p);
            Assert.True(t.X >= g.Track.X - Eps && t.Right <= g.Track.Right + Eps, $"progress {p}: {t} outside {g.Track}");
            Assert.True(t.Y >= g.Track.Y - Eps && t.Bottom <= g.Track.Bottom + Eps, $"progress {p}: {t} outside {g.Track}");
        }
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(2f, 1f)]
    [InlineData(float.NegativeInfinity, 0f)]
    [InlineData(float.PositiveInfinity, 1f)]
    public void SwitchThumb_ProgressClamped(float progress, float equivalent)
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 30f, 4f);
        Assert.Equal(UixLegacySwitchLayout.Thumb(g, equivalent), UixLegacySwitchLayout.Thumb(g, progress));
    }

    [Fact]
    public void SwitchThumb_NaNProgress_Finite()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(0f, 0f, 30f, 4f);
        AssertFinite(UixLegacySwitchLayout.Thumb(g, float.NaN), "Thumb");
    }

    [Fact]
    public void SwitchThumb_ZeroUnit_ZeroSizeAtTrackOrigin()
    {
        UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(10f, 20f, 0f, 0f);
        UixRect t = UixLegacySwitchLayout.Thumb(g, 1f);
        Assert.Equal(0f, t.Width);
        Assert.Equal(g.Track.X, t.X);
    }

    // ================= UixLegacyStyles =================

    [Fact]
    public void Styles_Constants()
    {
        Assert.Equal(1f, UixLegacyStyles.InsetMaxDarkness);
        Assert.Equal(0.45f, UixLegacyStyles.DialogShadeAlpha);
    }

    [Theory]
    [InlineData(0.85f, 0.15f)]
    [InlineData(1f, 0f)]
    [InlineData(0f, 1f)]
    [InlineData(0.5f, 0.5f)]
    [InlineData(-1f, 1f)]
    [InlineData(2f, 0f)]
    [InlineData(float.NaN, 0.15f)]
    public void InsetDarkness_OneMinusBrightnessClamped(float brightness, float expected)
    {
        AssertNear(expected, UixLegacyStyles.InsetDarkness(brightness), $"brightness {brightness}");
    }

    [Fact]
    public void Inset_FullBrightness_IsThePanelLook()
    {
        UixVisual panel = UixFeedbackStyles.Panel(Theme).Normal;
        UixVisual v = UixLegacyStyles.Inset(Theme, 1f);
        Assert.Equal(panel, v);
        Assert.Equal(Theme.Radii.Md, v.Radius);
    }

    [Fact]
    public void Inset_ZeroBrightness_BackgroundAtWellAlpha()
    {
        UixVisual panel = UixFeedbackStyles.Panel(Theme).Normal;
        UixVisual v = UixLegacyStyles.Inset(Theme, 0f);
        UixColor bg = Theme.Colors.Background;
        AssertColorNear(bg.WithAlpha(Math.Max(panel.FillFrom.A, UixSlotStyles.WellAlpha)), v.FillFrom, "FillFrom");
        Assert.Equal(v.FillFrom, v.FillTo);
        Assert.Equal(panel.BorderColor, v.BorderColor);
        Assert.Equal(panel.BorderWidth, v.BorderWidth);
        Assert.Equal(panel.Radius, v.Radius);
    }

    [Fact]
    public void Inset_DarkerAndMoreOpaqueAsBrightnessDrops()
    {
        UixVisual light = UixLegacyStyles.Inset(Theme, 0.85f);
        UixVisual dark = UixLegacyStyles.Inset(Theme, 0.2f);
        Assert.True(dark.FillFrom.A >= light.FillFrom.A);
        Assert.True(dark.FillFrom.RelativeLuminance() <= light.FillFrom.RelativeLuminance());
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-5f)]
    public void Inset_InvalidBrightness_FiniteFill(float brightness)
    {
        UixVisual v = UixLegacyStyles.Inset(Theme, brightness);
        AssertFinite(v.FillFrom, "FillFrom");
        Assert.InRange(v.FillFrom.A, 0f, 1f);
    }

    [Fact]
    public void DialogBackground_NoShade_CardWithScaledBorderNoShadow()
    {
        UixVisual card = UixCardStyles.Card(Theme, raised: false).Normal;
        UixLegacyDialogBackground bg = UixLegacyStyles.DialogBackground(Theme, false, 0.5f, 3f);

        AssertNear(card.BorderColor.A * 0.5f, bg.Surface.BorderColor.A, "border alpha");
        Assert.Equal(0f, bg.Surface.Elevation);
        Assert.Equal(card.FillFrom, bg.Surface.FillFrom);
        Assert.Equal(card.FillTo, bg.Surface.FillTo);
        Assert.Equal(Theme.Radii.Lg, bg.Surface.Radius);
        Assert.Equal(UixColor.Transparent, bg.ShadowColor);
        Assert.Equal(0f, bg.ShadowWidth);
    }

    [Fact]
    public void DialogBackground_Shade_BorderAlphaSquaredAndShadow()
    {
        UixVisual card = UixCardStyles.Card(Theme, raised: false).Normal;
        UixLegacyDialogBackground bg = UixLegacyStyles.DialogBackground(Theme, true, 0.5f, 3f);

        AssertNear(card.BorderColor.A * 0.25f, bg.Surface.BorderColor.A, "border alpha");
        Assert.Equal(0f, bg.Surface.Elevation);
        Assert.Equal(6f, bg.ShadowWidth);
        Assert.Equal(Theme.Colors.Shadow.MultiplyAlpha(UixLegacyStyles.DialogShadeAlpha), bg.ShadowColor);
    }

    [Theory]
    [InlineData(float.NaN, 1f)]
    [InlineData(2f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(float.PositiveInfinity, 1f)]
    public void DialogBackground_AlphaClampedNaNIsOpaque(float alpha, float effective)
    {
        UixVisual card = UixCardStyles.Card(Theme, raised: false).Normal;
        AssertNear(card.BorderColor.A * effective, UixLegacyStyles.DialogBackground(Theme, false, alpha, 1f).Surface.BorderColor.A, "plain");
        AssertNear(card.BorderColor.A * effective * effective,
            UixLegacyStyles.DialogBackground(Theme, true, alpha, 1f).Surface.BorderColor.A, "shaded");
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.NegativeInfinity)]
    public void DialogBackground_ShadeWithoutStroke_NoShadow(float strokeWidth)
    {
        UixLegacyDialogBackground bg = UixLegacyStyles.DialogBackground(Theme, true, 1f, strokeWidth);
        Assert.Equal(0f, bg.ShadowWidth);
        Assert.Equal(UixColor.Transparent, bg.ShadowColor);
    }

    [Fact]
    public void DialogBackground_OpaqueUnshaded_KeepsCardBorder()
    {
        UixVisual card = UixCardStyles.Card(Theme, raised: false).Normal;
        UixLegacyDialogBackground bg = UixLegacyStyles.DialogBackground(Theme, false, 1f, 1f);
        Assert.Equal(card with { Elevation = 0f }, bg.Surface);
    }

    [Fact]
    public void ScrollbarTrack_BorderAt25To40Percent()
    {
        UixColor border = Theme.Colors.Border;
        AssertColorNear(border.MultiplyAlpha(0.25f), UixLegacyStyles.ScrollbarTrack(Theme, 0f), "hover 0");
        AssertColorNear(border.MultiplyAlpha(0.4f), UixLegacyStyles.ScrollbarTrack(Theme, 1f), "hover 1");
        AssertColorNear(border.MultiplyAlpha(0.25f), UixLegacyStyles.ScrollbarTrack(Theme, -3f), "hover -3");
        AssertColorNear(border.MultiplyAlpha(0.4f), UixLegacyStyles.ScrollbarTrack(Theme, 7f), "hover 7");
    }

    [Fact]
    public void ScrollbarThumb_BorderLightenedByHover()
    {
        UixColor border = Theme.Colors.Border;
        Assert.Equal(border, UixLegacyStyles.ScrollbarThumb(Theme, 0f));
        AssertColorNear(border.Lighten(0.18f), UixLegacyStyles.ScrollbarThumb(Theme, 1f), "hover 1");
        AssertColorNear(border.Lighten(0.18f), UixLegacyStyles.ScrollbarThumb(Theme, 5f), "hover 5");
        Assert.Equal(border, UixLegacyStyles.ScrollbarThumb(Theme, -1f));
    }

    [Fact]
    public void Scrollbar_NaNHover_FiniteColours()
    {
        AssertFinite(UixLegacyStyles.ScrollbarTrack(Theme, float.NaN), "Track");
        AssertFinite(UixLegacyStyles.ScrollbarThumb(Theme, float.NaN), "Thumb");
    }

    [Fact]
    public void SwitchTrack_EndpointsMatchFormSwitchStyles()
    {
        UixStateStyles off = UixFormStyles.Switch(Theme, false);
        UixStateStyles on = UixFormStyles.Switch(Theme, true);
        AssertVisualNear(off.Normal, UixLegacyStyles.SwitchTrack(Theme, 0f, 0f, true), "off");
        AssertVisualNear(off.Hover, UixLegacyStyles.SwitchTrack(Theme, 0f, 1f, true), "off hover");
        AssertVisualNear(on.Normal, UixLegacyStyles.SwitchTrack(Theme, 1f, 0f, true), "on");
        AssertVisualNear(on.Hover, UixLegacyStyles.SwitchTrack(Theme, 1f, 1f, true), "on hover");
        AssertVisualNear(on.Normal, UixLegacyStyles.SwitchTrack(Theme, 3f, -2f, true), "clamped");
    }

    [Fact]
    public void SwitchTrack_Disabled_HalfOpacityHoverIgnored()
    {
        UixStateStyles on = UixFormStyles.Switch(Theme, true);
        UixVisual v = UixLegacyStyles.SwitchTrack(Theme, 1f, 1f, false);
        Assert.Equal(UixSelectionStyles.DisabledOpacity, v.Opacity);
        Assert.Equal(0.5f, v.Opacity);
        AssertVisualNear(on.Normal with { Opacity = 0.5f }, v, "disabled on");
        Assert.Equal(1f, UixLegacyStyles.SwitchTrack(Theme, 1f, 1f, true).Opacity);
    }

    [Fact]
    public void SwitchTrack_NaNInputs_Finite()
    {
        UixVisual v = UixLegacyStyles.SwitchTrack(Theme, float.NaN, float.NaN, true);
        AssertFinite(v.FillFrom, "FillFrom");
        AssertFinite(v.BorderColor, "BorderColor");
    }

    [Fact]
    public void SwitchThumb_TextToOnPrimary()
    {
        UixColorTokens c = Theme.Colors;
        UixVisual off = UixLegacyStyles.SwitchThumb(Theme, 0f, true);
        UixVisual on = UixLegacyStyles.SwitchThumb(Theme, 1f, true);
        AssertColorNear(c.Text, off.FillFrom, "off");
        AssertColorNear(c.OnPrimary, on.FillFrom, "on");
        Assert.Equal(on.FillFrom, on.FillTo);
        Assert.Equal(UixFormMetrics.SwitchThumbSize * 0.5f, on.Radius);
        Assert.Equal(1f, on.Elevation);
        Assert.Equal(1f, on.Opacity);
        AssertColorNear(c.OnPrimary, UixLegacyStyles.SwitchThumb(Theme, 9f, true).FillFrom, "clamped");
    }

    [Fact]
    public void SwitchThumb_Disabled_HalfOpacity()
    {
        Assert.Equal(UixSelectionStyles.DisabledOpacity, UixLegacyStyles.SwitchThumb(Theme, 0.5f, false).Opacity);
    }

    [Fact]
    public void Styles_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixLegacyStyles.ScrollbarTrack(null!, 0f));
        Assert.Throws<ArgumentNullException>(() => UixLegacyStyles.ScrollbarThumb(null!, 0f));
        Assert.Throws<ArgumentNullException>(() => UixLegacyStyles.Inset(null!, 0.85f));
        Assert.Throws<ArgumentNullException>(() => UixLegacyStyles.DialogBackground(null!, true, 1f, 1f));
        Assert.Throws<ArgumentNullException>(() => UixLegacyStyles.SwitchTrack(null!, 0f, 0f, true));
        Assert.Throws<ArgumentNullException>(() => UixLegacyStyles.SwitchThumb(null!, 0f, true));
    }
}
