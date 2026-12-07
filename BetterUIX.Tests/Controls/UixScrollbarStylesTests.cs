using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// Shared scrollbar style classes (<see cref="UixScrollbarStyles"/>: <c>scrollbar.track</c>, <c>scrollbar.thumb</c>): the defaults equal
/// the old <see cref="UixLegacyStyles.ScrollbarTrack"/> / <see cref="UixLegacyStyles.ScrollbarThumb"/> colours at rest and hover,
/// <see cref="UixScrollbarStyles.TrackColor"/> / <see cref="UixScrollbarStyles.ThumbColor"/> blend and clamp, and a registered override
/// wins. Resolves through the global registry, so it runs in the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixScrollbarStylesTests : IDisposable
{
    private const float Eps = 1e-5f;

    public UixScrollbarStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> Presets() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static UixTheme Theme(string presetId) => UixThemePresets.Get(presetId).Theme;

    private static void Near(UixColor expected, UixColor actual, string what = "")
    {
        Assert.True(
            Math.Abs(expected.R - actual.R) <= Eps && Math.Abs(expected.G - actual.G) <= Eps
            && Math.Abs(expected.B - actual.B) <= Eps && Math.Abs(expected.A - actual.A) <= Eps,
            $"{what}: expected {expected}, got {actual}");
    }

    // ---------- classes ----------

    [Fact]
    public void ClassNames_AndAllClasses()
    {
        Assert.Equal("scrollbar.track", UixScrollbarStyles.TrackClass);
        Assert.Equal("scrollbar.thumb", UixScrollbarStyles.ThumbClass);
        Assert.Equal(new[] { "scrollbar.track", "scrollbar.thumb" }, UixScrollbarStyles.AllClasses);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void BothClasses_Registered_ResolveToTheFactories(string presetId)
    {
        UixTheme theme = Theme(presetId);
        Assert.True(UixStyleRegistry.TryGet(UixScrollbarStyles.TrackClass, out _));
        Assert.True(UixStyleRegistry.TryGet(UixScrollbarStyles.ThumbClass, out _));
        Assert.Equal(UixScrollbarStyles.Track(theme), UixStyleRegistry.Resolve(UixScrollbarStyles.TrackClass, theme));
        Assert.Equal(UixScrollbarStyles.Thumb(theme), UixStyleRegistry.Resolve(UixScrollbarStyles.ThumbClass, theme));
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void Track_DefaultsEqualTheLegacyColours_AtRestAndHover(string presetId)
    {
        UixTheme theme = Theme(presetId);
        UixStateStyles s = UixScrollbarStyles.Track(theme);
        Near(UixLegacyStyles.ScrollbarTrack(theme, 0f), s.Normal.FillFrom, "normal.from");
        Near(UixLegacyStyles.ScrollbarTrack(theme, 0f), s.Normal.FillTo, "normal.to");
        Near(UixLegacyStyles.ScrollbarTrack(theme, 1f), s.Hover.FillFrom, "hover.from");
        Near(UixLegacyStyles.ScrollbarTrack(theme, 1f), s.Hover.FillTo, "hover.to");
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
        Assert.Equal(theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(1f, s.Hover.Opacity);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void Thumb_DefaultsEqualTheLegacyColours_AtRestAndHover(string presetId)
    {
        UixTheme theme = Theme(presetId);
        UixStateStyles s = UixScrollbarStyles.Thumb(theme);
        Near(UixLegacyStyles.ScrollbarThumb(theme, 0f), s.Normal.FillFrom, "normal.from");
        Near(UixLegacyStyles.ScrollbarThumb(theme, 0f), s.Normal.FillTo, "normal.to");
        Near(UixLegacyStyles.ScrollbarThumb(theme, 1f), s.Hover.FillFrom, "hover.from");
        Near(UixLegacyStyles.ScrollbarThumb(theme, 1f), s.Hover.FillTo, "hover.to");
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
        Assert.Equal(theme.Radii.Full, s.Normal.Radius);
    }

    [Fact]
    public void Factories_NullTheme_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixScrollbarStyles.Track(null!));
        Assert.Throws<ArgumentNullException>(() => UixScrollbarStyles.Thumb(null!));
        Assert.Throws<ArgumentNullException>(() => UixScrollbarStyles.TrackColor(null!, 0f));
        Assert.Throws<ArgumentNullException>(() => UixScrollbarStyles.ThumbColor(null!, 0f));
    }

    // ---------- TrackColor / ThumbColor ----------

    [Theory]
    [MemberData(nameof(Presets))]
    public void Colors_MatchTheLegacyColours_AcrossTheHoverRange(string presetId)
    {
        UixTheme theme = Theme(presetId);
        foreach (float h in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
        {
            Near(UixLegacyStyles.ScrollbarTrack(theme, h), UixScrollbarStyles.TrackColor(theme, h), $"track@{h}");
            Near(UixLegacyStyles.ScrollbarThumb(theme, h), UixScrollbarStyles.ThumbColor(theme, h), $"thumb@{h}");
        }
    }

    [Fact]
    public void Colors_BlendLinearly_BetweenNormalAndHover()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles track = UixScrollbarStyles.Track(theme);
        UixStateStyles thumb = UixScrollbarStyles.Thumb(theme);
        Near(UixColor.Lerp(track.Normal.FillFrom, track.Hover.FillFrom, 0.3f), UixScrollbarStyles.TrackColor(theme, 0.3f), "track");
        Near(UixColor.Lerp(thumb.Normal.FillFrom, thumb.Hover.FillFrom, 0.3f), UixScrollbarStyles.ThumbColor(theme, 0.3f), "thumb");
        Assert.NotEqual(UixScrollbarStyles.TrackColor(theme, 0f), UixScrollbarStyles.TrackColor(theme, 1f));
        Assert.NotEqual(UixScrollbarStyles.ThumbColor(theme, 0f), UixScrollbarStyles.ThumbColor(theme, 1f));
    }

    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(-0.0001f, 0f)]
    [InlineData(5f, 1f)]
    [InlineData(1.0001f, 1f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    [InlineData(float.NegativeInfinity, 0f)]
    public void Colors_ClampHover(float hover, float effective)
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.Equal(UixScrollbarStyles.TrackColor(theme, effective), UixScrollbarStyles.TrackColor(theme, hover));
        Assert.Equal(UixScrollbarStyles.ThumbColor(theme, effective), UixScrollbarStyles.ThumbColor(theme, hover));
    }

    // ---------- overrides ----------

    [Fact]
    public void StyleDocument_OverridingThumb_Wins_TrackUnchanged()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColor trackBefore = UixScrollbarStyles.TrackColor(theme, 0.5f);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "scrollbar.thumb", "states": { "normal": { "fill": "#102030" }, "hover": { "fill": "#405060" } } }
            """));
        Near(UixColor.FromHex("#102030"), UixScrollbarStyles.ThumbColor(theme, 0f), "thumb@0");
        Near(UixColor.FromHex("#405060"), UixScrollbarStyles.ThumbColor(theme, 1f), "thumb@1");
        Near(UixColor.Lerp(UixColor.FromHex("#102030"), UixColor.FromHex("#405060"), 0.5f), UixScrollbarStyles.ThumbColor(theme, 0.5f), "thumb@0.5");
        Assert.Equal(trackBefore, UixScrollbarStyles.TrackColor(theme, 0.5f));
    }

    [Fact]
    public void StyleDocument_TokenFill_FollowsTheTheme()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "scrollbar.track", "states": { "normal": { "fill": "primary" }, "hover": { "fill": "primary" } } }
            """));
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = Theme(id);
            Near(theme.Colors.Primary, UixScrollbarStyles.TrackColor(theme, 0f), id);
        }
    }

    [Fact]
    public void FactoryOverride_OpacityMultipliesAlpha()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixVisual v = new UixVisual { Opacity = 0.5f }.WithFill(new UixColor(1f, 0f, 0f, 0.8f));
        UixStyleRegistry.Register(UixScrollbarStyles.ThumbClass, _ => UixStateStyles.Uniform(v));
        Near(new UixColor(1f, 0f, 0f, 0.4f), UixScrollbarStyles.ThumbColor(theme, 0f), "rest");
        Near(new UixColor(1f, 0f, 0f, 0.4f), UixScrollbarStyles.ThumbColor(theme, 1f), "hover");
    }

    [Fact]
    public void ResetToBuiltIns_RestoresBothClasses()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColor track = UixScrollbarStyles.TrackColor(theme, 0f);
        UixColor thumb = UixScrollbarStyles.ThumbColor(theme, 1f);
        UixStyleRegistry.Register(UixScrollbarStyles.TrackClass, _ => UixStateStyles.Uniform(new UixVisual().WithFill(UixColor.Transparent)));
        UixStyleRegistry.Register(UixScrollbarStyles.ThumbClass, _ => UixStateStyles.Uniform(new UixVisual().WithFill(UixColor.Transparent)));
        Assert.NotEqual(track, UixScrollbarStyles.TrackColor(theme, 0f));
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(track, UixScrollbarStyles.TrackColor(theme, 0f));
        Assert.Equal(thumb, UixScrollbarStyles.ThumbColor(theme, 1f));
        Assert.Equal(UixScrollbarStyles.Track(theme), UixStyleRegistry.Resolve(UixScrollbarStyles.TrackClass, theme));
    }
}
