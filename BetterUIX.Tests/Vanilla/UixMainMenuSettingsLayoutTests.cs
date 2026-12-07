using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Main-menu Settings (FEAT-0062): placement of the in-game settings window on the menu (<see cref="UixMainMenuSettingsLayout"/>) and
/// <see cref="UixSettingsWindowLayout.ComputeForSize"/>.
/// </summary>
public class UixMainMenuSettingsLayoutTests
{
    private const float Eps = 1e-3f;

    private static void Near(float expected, float actual) =>
        Assert.True(Math.Abs(expected - actual) <= Eps, $"expected {expected}, got {actual}");

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= Eps && Math.Abs(expected.Y - actual.Y) <= Eps
            && Math.Abs(expected.Width - actual.Width) <= Eps && Math.Abs(expected.Height - actual.Height) <= Eps,
            $"expected {expected}, got {actual}");
    }

    [Fact]
    public void Constants()
    {
        Assert.Equal(24f, UixMainMenuSettingsLayout.ColumnGap);
        Assert.Equal(24f, UixMainMenuSettingsLayout.Top);
        Assert.Equal(24f, UixMainMenuSettingsLayout.Right);
        Assert.Equal(24f, UixMainMenuSettingsLayout.BarGap);
        Assert.Equal(950f, UixMainMenuSettingsLayout.MaxWidth);
        Assert.Equal(740f, UixMainMenuSettingsLayout.MaxHeight);
        Assert.Equal(560f, UixMainMenuSettingsLayout.MinWidth);
        Assert.Equal(400f, UixMainMenuSettingsLayout.MinHeight);
        Assert.Equal(32f, UixMainMenuScreenLayout.BarHeight);
    }

    // ---------- Compute (sidebar = 303 * scale) ----------

    [Fact]
    public void Compute_1280x720_Scale1()
    {
        UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(1280f, 720f, 1f, 303f);
        NearRect(new UixRect(327f, 24f, 929f, 640f), p.Area);
        Near(929f, p.Width);
        Near(640f, p.Height);
        NearRect(new UixRect(327f, 24f, 929f, 640f), p.Window);
        Assert.True(p.Fits);
    }

    [Fact]
    public void Compute_1920x1080_Scale1_MaxSizeCentred()
    {
        UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(1920f, 1080f, 1f, 303f);
        NearRect(new UixRect(327f, 24f, 1569f, 1000f), p.Area);
        Near(950f, p.Width);
        Near(740f, p.Height);
        NearRect(new UixRect(636f, 154f, 950f, 740f), p.Window);
        Assert.True(p.Fits);
    }

    [Fact]
    public void Compute_1920x1080_Scale2_ShrinksIntoTheArea_NeverInTheGap()
    {
        UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(1920f, 1080f, 2f, 606f);
        NearRect(new UixRect(654f, 48f, 1218f, 920f), p.Area);
        Near(609f, p.Width);
        Near(460f, p.Height);
        NearRect(new UixRect(654f, 48f, 1218f, 920f), p.Window);
        Assert.True(p.Fits);
        Assert.True(p.Window.X >= 606f + UixMainMenuSettingsLayout.ColumnGap * 2f);
    }

    [Fact]
    public void Compute_2560x1440_Scale2()
    {
        UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(2560f, 1440f, 2f, 606f);
        Near(929f, p.Width);
        Near(640f, p.Height);
        Near(654f, p.Window.X);
        Near(48f, p.Window.Y);
        Near(1858f, p.Window.Width);
        Near(1280f, p.Window.Height);
        Assert.True(p.Fits);
    }

    [Fact]
    public void Compute_1280x720_Scale2_MinimumPulledLeftToStayOnScreen_DoesNotFit()
    {
        UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(1280f, 720f, 2f, 606f);
        Near(560f, p.Width);
        Near(400f, p.Height);
        NearRect(new UixRect(160f, 0f, 1120f, 800f), p.Window);
        Assert.False(p.Fits);
        Assert.True(p.Window.Right <= 1280f + Eps);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.PositiveInfinity)]
    public void Compute_InvalidScale_TreatedAsOne(float scale)
    {
        Assert.Equal(UixMainMenuSettingsLayout.Compute(1280f, 720f, 1f, 303f), UixMainMenuSettingsLayout.Compute(1280f, 720f, scale, 303f));
    }

    [Fact]
    public void Compute_NaNOrNegativeSizesAndSidebar_CountAsZero()
    {
        Assert.Equal(UixMainMenuSettingsLayout.Compute(1280f, 720f, 1f, 0f), UixMainMenuSettingsLayout.Compute(1280f, 720f, 1f, float.NaN));
        Assert.Equal(UixMainMenuSettingsLayout.Compute(1280f, 720f, 1f, 0f), UixMainMenuSettingsLayout.Compute(1280f, 720f, 1f, -303f));
        UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(float.NaN, -5f, 1f, 303f);
        Assert.True(p.Area.Width >= 0f && p.Area.Height >= 0f);
        Assert.True(float.IsFinite(p.Window.X) && float.IsFinite(p.Window.Y));
        Assert.True(p.Window.X >= 0f && p.Window.Y >= 0f);
        Near(560f, p.Width);
        Near(400f, p.Height);
        Assert.False(p.Fits);
    }

    [Fact]
    public void Compute_WindowOnScreen_AboveTheBar()
    {
        foreach ((float w, float h, float s) in new[] { (1024f, 640f, 1f), (1366f, 768f, 1f), (1600f, 900f, 1.25f), (3840f, 2160f, 2f), (1920f, 1080f, 3f) })
        {
            UixMainMenuSettingsPlacement p = UixMainMenuSettingsLayout.Compute(w, h, s, 303f * s);
            Assert.True(p.Window.X >= 0f && p.Window.Right <= w + Eps, $"{w}x{h}@{s}: {p.Window}");
            Assert.True(p.Window.Y >= 0f, $"{w}x{h}@{s}: {p.Window}");
            if (p.Fits)
            {
                Assert.True(p.Window.Bottom <= h - UixMainMenuScreenLayout.BarHeight * s + Eps, $"{w}x{h}@{s}: {p.Window}");
            }
            if (s == MathF.Floor(s))
            {
                // Whole GUI scales give whole-pixel positions (fractional scales can leave the area's own fractional X).
                Assert.Equal(MathF.Floor(p.Window.X), p.Window.X);
                Assert.Equal(MathF.Floor(p.Window.Y), p.Window.Y);
            }
        }
    }

    // ---------- Size ----------

    [Fact]
    public void Size_NaN_Max()
    {
        Assert.Equal((950f, 740f), UixMainMenuSettingsLayout.Size(float.NaN, float.NaN));
        Assert.Equal((950f, 740f), UixMainMenuSettingsLayout.Size(float.PositiveInfinity, float.NegativeInfinity));
    }

    [Theory]
    [InlineData(100f, 100f, 560f, 400f)]
    [InlineData(-5f, -5f, 560f, 400f)]
    [InlineData(5000f, 5000f, 950f, 740f)]
    [InlineData(700.7f, 500.9f, 700f, 500f)]
    [InlineData(950f, 740f, 950f, 740f)]
    [InlineData(560f, 400f, 560f, 400f)]
    public void Size_ClampsBothEndsAndFloors(float aw, float ah, float w, float h)
    {
        Assert.Equal((w, h), UixMainMenuSettingsLayout.Size(aw, ah));
    }

    // ---------- UixSettingsWindowLayout.ComputeForSize ----------

    [Fact]
    public void ComputeForSize_880x600_EqualsCompute1280x720()
    {
        Assert.Equal(UixSettingsWindowLayout.Compute(1280f, 720f), UixSettingsWindowLayout.ComputeForSize(880f, 600f));
    }

    [Fact]
    public void ComputeForSize_MenuMax_ContentWidth()
    {
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.ComputeForSize(950f, 740f);
        Near(950f, g.Width);
        Near(740f, g.Height);
        float pad = UixDialogShellLayout.Padding;
        Near(950f - pad - UixSettingsWindowLayout.NavWidth - UixSettingsWindowLayout.ColumnGap - pad, g.Content.Width);
        Near(740f - pad - UixDialogShellLayout.ContentTop, g.Content.Height);
        Near(740f - pad - UixSettingsWindowLayout.BackHeight, g.Back.Y);
    }

    [Fact]
    public void ComputeForSize_BelowTheInGameMinimum_StillLaidOut()
    {
        // The menu minimum (560) is below the in-game minimum (640): ComputeForSize does not clamp.
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.ComputeForSize(560f, 400f);
        Near(560f, g.Width);
        Near(560f - 2f * UixDialogShellLayout.Padding - UixSettingsWindowLayout.NavWidth - UixSettingsWindowLayout.ColumnGap, g.Content.Width);
        Assert.True(g.Content.Right <= 560f + Eps);
    }
}
