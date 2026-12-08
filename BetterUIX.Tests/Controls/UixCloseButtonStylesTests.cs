using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// The shared close-button recipe (<see cref="UixCloseButtonStyles"/>, <c>button.close</c>, audit CO-01 / ST-03, wave 3): the
/// default states, never a danger colour, the compact drawn square, the padded hit rects and <see cref="UixCloseButtonStyles.CompactHitRect"/>
/// (the tier C title bar's close hit, <c>UixThemedDialogTitleBar.CloseHit</c>) against vanilla's close icon rect and the Movable switch.
/// </summary>
public class UixCloseButtonStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;
    private const float Eps = 1e-4f;

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static void NearRect(UixRect expected, UixRect actual)
    {
        Assert.True(Math.Abs(expected.X - actual.X) <= Eps && Math.Abs(expected.Y - actual.Y) <= Eps
                && Math.Abs(expected.Width - actual.Width) <= Eps && Math.Abs(expected.Height - actual.Height) <= Eps,
            $"expected {expected}, got {actual}");
    }

    private static void NearColor(UixColor expected, UixColor actual)
    {
        Assert.True(Math.Abs(expected.R - actual.R) <= 1e-5f && Math.Abs(expected.G - actual.G) <= 1e-5f
                && Math.Abs(expected.B - actual.B) <= 1e-5f && Math.Abs(expected.A - actual.A) <= 1e-5f,
            $"expected {expected}, got {actual}");
    }

    // ---------- constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("button.close", UixCloseButtonStyles.ClassName);
        Assert.Equal(28f, UixCloseButtonStyles.Size);
        Assert.Equal(20f, UixCloseButtonStyles.CompactSize);
        Assert.Equal(14f, UixCloseButtonStyles.IconSize);
        Assert.Equal(24f, UixCloseButtonStyles.MinHit);
        Assert.True(UixCloseButtonStyles.CompactSize < UixCloseButtonStyles.MinHit && UixCloseButtonStyles.MinHit <= UixCloseButtonStyles.Size);
    }

    // ---------- recipe ----------

    [Fact]
    public void Close_NormalTransparentRaised_MutedIcon_RadiusMd()
    {
        UixStateStyles s = UixCloseButtonStyles.Close(Theme);
        Assert.Equal(C.SurfaceRaised.WithAlpha(0f), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.BorderWidth);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(0f, s.Normal.OffsetY);
    }

    [Fact]
    public void Close_Hover_SurfaceRaisedFull_TextIcon()
    {
        UixStateStyles s = UixCloseButtonStyles.Close(Theme);
        Assert.Equal(C.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised, s.Hover.FillTo);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(Theme.Radii.Md, s.Hover.Radius);
        Assert.Equal(0f, s.Hover.OffsetY);
    }

    [Fact]
    public void Close_Active_RaisedDarkened20_OffsetY1()
    {
        UixStateStyles s = UixCloseButtonStyles.Close(Theme);
        Assert.Equal(C.SurfaceRaised.Darken(0.2f), s.Active.FillFrom);
        Assert.Equal(C.SurfaceRaised.Darken(0.2f), s.Active.FillTo);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(1f, s.Active.OffsetY);
        Assert.Equal(Theme.Radii.Md, s.Active.Radius);
    }

    [Fact]
    public void Close_Disabled_NormalAtMutedDisabledOpacity()
    {
        // CO-04 (STYLE-GUIDE 4.4): the muted icon needs .6 to keep 3:1.
        UixStateStyles s = UixCloseButtonStyles.Close(Theme);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledMutedOpacity }, s.Disabled);
        Assert.Equal(0.6f, s.Disabled.Opacity);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Close_EveryPreset_NeverADangerColour(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixColor danger = theme.Colors.Danger;
        UixStateStyles s = UixCloseButtonStyles.Close(theme);
        foreach (UixVisual v in new[] { s.Normal, s.Hover, s.Active, s.Disabled })
        {
            foreach (UixColor col in new[] { v.TextColor, v.FillFrom, v.FillTo, v.BorderColor })
            {
                bool sameRgb = Math.Abs(col.R - danger.R) < 1e-4f && Math.Abs(col.G - danger.G) < 1e-4f && Math.Abs(col.B - danger.B) < 1e-4f;
                Assert.False(sameRgb && col.A > 0f, $"{presetId}: close button uses the danger colour {col}.");
            }
        }
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
        Assert.Equal(theme.Colors.Text, s.Hover.TextColor);
    }

    [Fact]
    public void Close_NullTheme_Throws() => Assert.Throws<ArgumentNullException>(() => UixCloseButtonStyles.Close(null!));

    // ---------- icon / fill blending ----------

    [Fact]
    public void IconColor_LerpsNormalToHover_Clamped()
    {
        UixStateStyles s = UixCloseButtonStyles.Close(Theme);
        Assert.Equal(C.TextMuted, UixCloseButtonStyles.IconColor(s, 0f));
        NearColor(C.Text, UixCloseButtonStyles.IconColor(s, 1f));
        Assert.Equal(UixColor.Lerp(C.TextMuted, C.Text, 0.5f), UixCloseButtonStyles.IconColor(s, 0.5f));
        NearColor(C.Text, UixCloseButtonStyles.IconColor(s, 3f));
        Assert.Equal(C.TextMuted, UixCloseButtonStyles.IconColor(s, float.NaN));
    }

    [Fact]
    public void FillColor_HoverFadesIn_PressBlendsToActive()
    {
        UixStateStyles s = UixCloseButtonStyles.Close(Theme);
        Assert.Equal(0f, UixCloseButtonStyles.FillColor(s, 0f).A);
        Assert.Equal(C.SurfaceRaised, UixCloseButtonStyles.FillColor(s, 1f));
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.5f), UixCloseButtonStyles.FillColor(s, 0.5f));
        NearColor(C.SurfaceRaised.Darken(0.2f), UixCloseButtonStyles.FillColor(s, 0f, 1f));
        Assert.Throws<ArgumentNullException>(() => UixCloseButtonStyles.FillColor(null!, 1f));
        Assert.Throws<ArgumentNullException>(() => UixCloseButtonStyles.IconColor(null!, 1f));
    }

    // ---------- geometry ----------

    [Fact]
    public void CompactRect_CentredWholePixels_Scale1()
    {
        // Centre (8.5, 13.5): 8.5 - 10 = -1.5 -> -1; 13.5 - 10 = 3.5 -> 4 (round half up).
        NearRect(new UixRect(-1f, 4f, 20f, 20f), UixCloseButtonStyles.CompactRect(8.5f, 13.5f, 1f));
    }

    [Fact]
    public void CompactRect_Scale2_Doubled_BadScaleCountsAsOne()
    {
        NearRect(new UixRect(-11f, -6f, 40f, 40f), UixCloseButtonStyles.CompactRect(8.5f, 13.5f, 2f));
        Assert.Equal(UixCloseButtonStyles.CompactRect(8.5f, 13.5f, 1f), UixCloseButtonStyles.CompactRect(8.5f, 13.5f, float.NaN));
        Assert.Equal(UixCloseButtonStyles.CompactRect(8.5f, 13.5f, 1f), UixCloseButtonStyles.CompactRect(8.5f, 13.5f, 0f));
    }

    [Fact]
    public void HitRect_Compact20_GrowsTo24_Centred()
        => NearRect(new UixRect(-2f, -2f, 24f, 24f), UixCloseButtonStyles.HitRect(new UixRect(0f, 0f, 20f, 20f), 1f));

    [Fact]
    public void HitRect_Scale2_MinHit48()
        => NearRect(new UixRect(-14f, -14f, 48f, 48f), UixCloseButtonStyles.HitRect(new UixRect(0f, 0f, 20f, 20f), 2f));

    [Fact]
    public void HitRect_Standard28_StaysDrawn()
    {
        var drawn = new UixRect(5f, 7f, 28f, 28f);
        NearRect(drawn, UixCloseButtonStyles.HitRect(drawn, 1f));
    }

    [Fact]
    public void HitRect_NeverSmallerThanDrawn_PerAxis_NegativeMinIgnored()
    {
        NearRect(new UixRect(0f, -2f, 30f, 24f), UixCloseButtonStyles.HitRect(new UixRect(0f, 0f, 30f, 20f), 1f));
        var drawn = new UixRect(1f, 2f, 10f, 10f);
        NearRect(drawn, UixCloseButtonStyles.HitRect(drawn, 1f, -5f));
    }

    // ---------- tier C title bar close (mod: UixThemedDialogTitleBar.CloseHit) ----------

    private static UixRect CloseHit(UixRect iconRect, float scale) => UixCloseButtonStyles.CompactHitRect(iconRect, scale);

    [Fact]
    public void CompactHitRect_VanillaIconRect_Scale1()
        => NearRect(new UixRect(270f, 2f, 24f, 24f), UixCloseButtonStyles.CompactHitRect(new UixRect(273f, 5f, 17f, 17f), 1f));

    [Fact]
    public void CompactHitRect_Scale2()
    {
        // Icon (546, 10, 34, 34), centre (563, 27): square 40 at (543, 7), padded to 48 -> (539, 3, 48, 48), contains the icon.
        NearRect(new UixRect(539f, 3f, 48f, 48f), UixCloseButtonStyles.CompactHitRect(new UixRect(546f, 10f, 34f, 34f), 2f));
    }

    [Fact]
    public void CompactHitRect_LargeIconRect_NeverSmallerThanIt()
    {
        var icon = new UixRect(10f, 10f, 30f, 26f);
        UixRect hit = UixCloseButtonStyles.CompactHitRect(icon, 1f);
        Assert.True(hit.Contains(icon));
        NearRect(icon, hit);
    }

    [Fact]
    public void CompactHitRect_OffCentreRounding_StillContainsIcon()
    {
        var icon = new UixRect(8.25f, 3.75f, 17f, 17f);
        UixRect hit = UixCloseButtonStyles.CompactHitRect(icon, 1.25f);
        Assert.True(hit.Contains(icon));
        Assert.True(hit.Width >= 30f - Eps && hit.Height >= 30f - Eps);
    }

    [Theory]
    [InlineData(400f, 1f)]
    [InlineData(401f, 1f)]
    [InlineData(400f, 1.25f)]
    [InlineData(400f, 1.5f)]
    [InlineData(400f, 2f)]
    public void TitleBarCloseHit_ContainsVanillaIconRect_AtLeastMinHit(float barW, float scale)
    {
        UixRect icon = UixWorldMapFrameLayout.CloseIconRect(barW * scale, scale);
        UixRect hit = CloseHit(icon, scale);
        Assert.True(hit.Contains(icon), $"hit {hit} does not contain vanilla's close rect {icon}");
        Assert.True(hit.Width >= UixCloseButtonStyles.MinHit * scale - Eps && hit.Height >= UixCloseButtonStyles.MinHit * scale - Eps,
            $"hit {hit} smaller than {UixCloseButtonStyles.MinHit * scale}");
        UixRect drawn = UixCloseButtonStyles.CompactRect(icon.CenterX, icon.CenterY, scale);
        Assert.True(hit.Contains(drawn), $"hit {hit} does not contain the drawn square {drawn}");
    }

    [Fact]
    public void TitleBarCloseHit_Scale1_Exact()
    {
        // Vanilla close icon rect at W = 400: (373, 5, 17, 17), centre (381.5, 13.5) -> square (372, 4, 20, 20) -> hit (370, 2, 24, 24).
        UixRect icon = UixWorldMapFrameLayout.CloseIconRect(400, 1f);
        NearRect(new UixRect(373f, 5f, 17f, 17f), icon);
        NearRect(new UixRect(372f, 4f, 20f, 20f), UixCloseButtonStyles.CompactRect(icon.CenterX, icon.CenterY, 1f));
        NearRect(new UixRect(370f, 2f, 24f, 24f), CloseHit(icon, 1f));
    }

    [Theory]
    [InlineData(400f, 26f, 1f)]
    [InlineData(400f, 31f, 1f)]
    [InlineData(400f, 26f, 1.5f)]
    [InlineData(400f, 31f, 2f)]
    [InlineData(260f, 26f, 1f)]
    public void TitleBarCloseHit_DoesNotOverlapTheMovableSwitchHit(float barW, float barH, float scale)
    {
        UixRect icon = UixWorldMapFrameLayout.CloseIconRect(barW * scale, scale);
        UixTitleBarSwitchLayout sw = UixTitleBarMovableLayout.Compute(barW * scale, barH * scale, icon, 50f * scale, 15f * scale, 20f * scale, scale);
        UixRect hit = CloseHit(icon, scale);
        Assert.False(hit.Intersects(sw.Hit), $"close hit {hit} overlaps the Movable switch hit {sw.Hit}");
        Assert.True(sw.Hit.Right <= hit.X, $"switch hit right {sw.Hit.Right} reaches into the close slop (left {hit.X})");
    }
}
