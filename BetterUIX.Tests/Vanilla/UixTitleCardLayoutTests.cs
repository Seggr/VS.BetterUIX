using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Cinematic title cards (FEAT-0078), the geometry: <see cref="UixTitleCardLayout.Compute"/> (block centre at 0.22 of the height, rule width
/// clamped, rise moves the text but not the scrim, subtitle gap) and <see cref="UixTitleCardLayout.MaxTextWidthPx"/> (0.7 of the width,
/// 960 unscaled cap).
/// </summary>
public class UixTitleCardLayoutTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(0.22f, UixTitleCardLayout.CenterYFraction);
        Assert.Equal(0.7f, UixTitleCardLayout.MaxWidthFraction);
        Assert.Equal(960f, UixTitleCardLayout.MaxWidthUnits);
        Assert.Equal(3, UixTitleCardLayout.MaxTitleLines);
        Assert.Equal(10f, UixTitleCardLayout.RuleGap);
        Assert.Equal(8f, UixTitleCardLayout.SubtitleGap);
        Assert.Equal(0.6f, UixTitleCardLayout.RuleWidthFactor);
        Assert.Equal(80f, UixTitleCardLayout.RuleMinWidth);
        Assert.Equal(360f, UixTitleCardLayout.RuleMaxWidth);
        Assert.Equal(1f, UixTitleCardLayout.RuleThickness);
        Assert.Equal(48f, UixTitleCardLayout.ScrimPadding);
    }

    // ---------- MaxTextWidthPx ----------

    [Theory]
    [InlineData(1000f, 1f, 700)]
    [InlineData(1001f, 1f, 700)] // floored
    [InlineData(1371f, 1f, 959)]
    [InlineData(1372f, 1f, 960)]
    [InlineData(3000f, 1f, 960)] // the unscaled cap
    [InlineData(3840f, 2f, 1920)] // the cap scales
    [InlineData(2000f, 2f, 1400)]
    [InlineData(1000f, float.NaN, 700)] // unusable scale = 1
    [InlineData(0f, 1f, 1)]
    [InlineData(-50f, 1f, 1)]
    [InlineData(float.NaN, 1f, 1)]
    [InlineData(float.PositiveInfinity, 1f, 1)]
    public void MaxTextWidthPx_SeventyPercent_CappedAt960Units(float frameWidth, float scale, int expected)
    {
        Assert.Equal(expected, UixTitleCardLayout.MaxTextWidthPx(frameWidth, scale));
    }

    // ---------- Compute ----------

    private static float ScrimCentre(UixTitleCardGeometry g) => (g.ScrimTop.Y + g.ScrimBottom.Bottom) / 2f;

    [Theory]
    [InlineData(1920f, 1080f, 500f, 60f, 0f, 1f)]
    [InlineData(1920f, 1080f, 500f, 60f, 24f, 1f)]
    [InlineData(2560f, 1440f, 900f, 180f, 30f, 1.5f)]
    [InlineData(3840f, 2160f, 1200f, 120f, 40f, 2f)]
    [InlineData(800f, 600f, 300f, 41f, 17f, 1f)]
    public void Compute_BlockCentreAt22PercentOfTheHeight(float fw, float fh, float tw, float th, float sh, float scale)
    {
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(fw, fh, tw, th, sh, scale, 0f);
        float expected = fh * UixTitleCardLayout.CenterYFraction;
        Assert.True(Math.Abs(ScrimCentre(g) - expected) <= 1f, $"block centre {ScrimCentre(g)} vs {expected}");
        Assert.Equal(MathF.Round(fw / 2f), g.CenterX);
        Assert.Equal(MathF.Floor(g.TitleTop), g.TitleTop); // whole px
        Assert.Equal(MathF.Floor(g.SubtitleTop), g.SubtitleTop);
    }

    [Fact]
    public void Compute_StacksTitleRuleSubtitle()
    {
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(1920f, 1080f, 500f, 60f, 24f, 1f, 0f);
        Assert.Equal(g.TitleTop + 60f + 10f, g.RuleLeft.Y);
        Assert.Equal(g.RuleLeft.Y, g.RuleRight.Y);
        Assert.True(g.RuleLeft.Height >= 1f);
        Assert.Equal(g.RuleLeft.Height, g.RuleRight.Height);
        Assert.Equal(g.RuleLeft.Bottom + 8f, g.SubtitleTop);

        // Block = title + gap + rule + gap + subtitle; the scrim reaches 48 above and below it.
        float block = 60f + 10f + g.RuleLeft.Height + 8f + 24f;
        Assert.Equal(g.TitleTop - 48f, g.ScrimTop.Y);
        Assert.Equal(block + 2f * 48f, g.ScrimBottom.Bottom - g.ScrimTop.Y);
    }

    [Fact]
    public void Compute_NoSubtitle_NoSubtitleGap()
    {
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(1920f, 1080f, 500f, 60f, 0f, 1f, 0f);
        Assert.Equal(g.RuleLeft.Bottom, g.SubtitleTop);
        float block = 60f + 10f + g.RuleLeft.Height;
        Assert.Equal(block + 96f, g.ScrimBottom.Bottom - g.ScrimTop.Y);
    }

    [Fact]
    public void Compute_ScrimSpansTheFrameWidth_TwoHalvesMeet()
    {
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(1920f, 1080f, 500f, 60f, 24f, 1f, 0f);
        foreach (UixRect r in new[] { g.ScrimTop, g.ScrimBottom })
        {
            Assert.Equal(0f, r.X);
            Assert.Equal(1920f, r.Width);
            Assert.True(r.Height > 0f);
        }
        Assert.Equal(g.ScrimTop.Bottom, g.ScrimBottom.Y);
        Assert.True(Math.Abs(g.ScrimTop.Height - g.ScrimBottom.Height) <= 1f);
    }

    [Theory]
    [InlineData(500f, 1f, 300f)] // 0.6 x 500, inside the range
    [InlineData(50f, 1f, 80f)] // clamped up to the minimum
    [InlineData(0f, 1f, 80f)]
    [InlineData(134f, 1f, 80f)] // 80.4 -> 80
    [InlineData(2000f, 1f, 360f)] // clamped down to the maximum
    [InlineData(600f, 1f, 360f)]
    [InlineData(500f, 2f, 300f)]
    [InlineData(50f, 2f, 160f)] // the bounds scale
    [InlineData(5000f, 2f, 720f)]
    public void Compute_RuleWidth_ClampedTo80To360(float titleWidth, float scale, float expected)
    {
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(1920f * scale, 1080f * scale, titleWidth, 60f, 0f, scale, 0f);
        Assert.True(Math.Abs(g.RuleLeft.Width + g.RuleRight.Width - expected) <= 1f,
            $"rule width {g.RuleLeft.Width + g.RuleRight.Width}, expected {expected}");
        Assert.Equal(g.RuleLeft.Width, g.RuleRight.Width);
        Assert.Equal(g.CenterX, g.RuleLeft.Right);
        Assert.Equal(g.CenterX, g.RuleRight.X);
    }

    [Theory]
    [InlineData(10f, 1f, 10f)]
    [InlineData(10f, 2f, 20f)]
    [InlineData(1.25f, 2f, 3f)] // 2.5 rounds half up
    [InlineData(0f, 1f, 0f)]
    [InlineData(-5f, 1f, 0f)]
    [InlineData(float.NaN, 1f, 0f)]
    public void Compute_RiseMovesTheTextAndRule_NotTheScrim(float rise, float scale, float shift)
    {
        UixTitleCardGeometry rest = UixTitleCardLayout.Compute(1920f, 1080f, 500f, 60f, 24f, scale, 0f);
        UixTitleCardGeometry risen = UixTitleCardLayout.Compute(1920f, 1080f, 500f, 60f, 24f, scale, rise);
        Assert.Equal(rest.TitleTop + shift, risen.TitleTop);
        Assert.Equal(rest.RuleLeft.Y + shift, risen.RuleLeft.Y);
        Assert.Equal(rest.RuleRight.Y + shift, risen.RuleRight.Y);
        Assert.Equal(rest.SubtitleTop + shift, risen.SubtitleTop);
        Assert.Equal(rest.ScrimTop, risen.ScrimTop);
        Assert.Equal(rest.ScrimBottom, risen.ScrimBottom);
        Assert.Equal(rest.CenterX, risen.CenterX);
    }

    [Fact]
    public void Compute_UnusableInputs_FiniteGeometry()
    {
        UixTitleCardGeometry g = UixTitleCardLayout.Compute(float.NaN, float.PositiveInfinity, -1f, float.NaN, -3f, float.NaN, float.NaN);
        foreach (float v in new[]
                 {
                     g.CenterX, g.TitleTop, g.SubtitleTop, g.RuleLeft.X, g.RuleLeft.Width, g.RuleRight.X, g.ScrimTop.Y, g.ScrimTop.Height,
                     g.ScrimBottom.Y, g.ScrimBottom.Height,
                 })
        {
            Assert.True(float.IsFinite(v), $"{v}");
        }
    }
}
