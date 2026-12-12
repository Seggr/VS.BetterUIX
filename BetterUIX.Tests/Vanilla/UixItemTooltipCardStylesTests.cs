using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The item tooltip card style class (<see cref="UixItemTooltipStyles.CardClass"/> <c>itemtooltip.card</c>, resolved by
/// <c>LegacyHudRestylePatch</c> through <see cref="UixStyleRegistry"/>): the class default <see cref="UixItemTooltipStyles.Card"/> is the
/// card.raised look with its fill forced opaque at opacity 1 (the card writes depth over later composers), while a registered override
/// (a style document) is used as it is, translucent or not. Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixItemTooltipCardStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixItemTooltipCardStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    /// <summary><see cref="Theme"/> with a translucent raised surface (alpha 0.55).</summary>
    private static UixTheme TranslucentTheme()
        => Theme with { Colors = Theme.Colors with { SurfaceRaised = Theme.Colors.SurfaceRaised.WithAlpha(0.55f) } };

    [Fact]
    public void CardClass_Name()
    {
        Assert.Equal("itemtooltip.card", UixItemTooltipStyles.CardClass);
    }

    // ---------- Card(theme): opaque by default ----------

    [Fact]
    public void Card_OpaqueFillAndOpacityOne()
    {
        UixVisual card = UixItemTooltipStyles.Card(Theme);
        Assert.Equal(1f, card.FillFrom.A);
        Assert.Equal(1f, card.FillTo.A);
        Assert.Equal(1f, card.Opacity);
    }

    [Fact]
    public void Card_TranslucentSurfaceRaised_StillOpaque_RgbAndLookKept()
    {
        UixTheme theme = TranslucentTheme();
        UixVisual raised = UixCardStyles.Card(theme, raised: true).Normal;
        Assert.True(raised.FillFrom.A < 1f && raised.FillTo.A < 1f, "precondition: the theme's raised card is translucent");

        UixVisual card = UixItemTooltipStyles.Card(theme);

        Assert.Equal(1f, card.FillFrom.A);
        Assert.Equal(1f, card.FillTo.A);
        Assert.Equal(1f, card.Opacity);
        Assert.Equal(raised.FillFrom with { A = 1f }, card.FillFrom);
        Assert.Equal(raised.FillTo with { A = 1f }, card.FillTo);
        Assert.Equal(raised with { FillFrom = card.FillFrom, FillTo = card.FillTo, Opacity = 1f, Radius = theme.Radii.Md, Elevation = 3f }, card);
        Assert.Equal(raised.BorderColor, card.BorderColor); // only the fill is forced opaque
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Card_EveryPreset_Opaque(string id)
    {
        UixVisual card = UixItemTooltipStyles.Card(UixThemePresets.Get(id).Theme);
        Assert.Equal(1f, card.FillFrom.A);
        Assert.Equal(1f, card.FillTo.A);
        Assert.Equal(1f, card.Opacity);
    }

    [Fact]
    public void CardStyles_UniformCard_NullThemeThrows()
    {
        UixStateStyles s = UixItemTooltipStyles.CardStyles(Theme);
        UixVisual card = UixItemTooltipStyles.Card(Theme);
        Assert.Equal(card, s.Normal);
        Assert.Equal(card, s.Hover);
        Assert.Equal(card, s.Active);
        Assert.Equal(card, s.Disabled);
        Assert.Throws<ArgumentNullException>(() => UixItemTooltipStyles.CardStyles(null!));
    }

    // ---------- registry ----------

    [Fact]
    public void CardClass_IsRegistered_CaseInsensitive()
    {
        Assert.True(UixStyleRegistry.TryGet(UixItemTooltipStyles.CardClass, out _));
        Assert.True(UixStyleRegistry.TryGet("ITEMTOOLTIP.CARD", out _));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Resolve_EveryState_IsCard_EveryPreset(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixStateStyles s = UixStyleRegistry.Resolve(UixItemTooltipStyles.CardClass, theme);
        UixVisual card = UixItemTooltipStyles.Card(theme);
        Assert.Equal(card, s.Normal);
        Assert.Equal(card, s.Hover);
        Assert.Equal(card, s.Active);
        Assert.Equal(card, s.Disabled);
    }

    [Fact]
    public void Resolve_TranslucentTheme_ClassDefaultStaysOpaque()
    {
        UixVisual normal = UixStyleRegistry.Resolve(UixItemTooltipStyles.CardClass, TranslucentTheme()).Normal;
        Assert.Equal(1f, normal.FillFrom.A);
        Assert.Equal(1f, normal.FillTo.A);
        Assert.Equal(1f, normal.Opacity);
    }

    [Fact]
    public void CardClass_SurvivesResetToBuiltIns()
    {
        UixStyleRegistry.ResetToBuiltIns();
        Assert.True(UixStyleRegistry.TryGet(UixItemTooltipStyles.CardClass, out _));
        Assert.Equal(UixItemTooltipStyles.CardStyles(Theme), UixStyleRegistry.Resolve(UixItemTooltipStyles.CardClass, Theme));
    }

    [Fact]
    public void TranslucentOverride_IsReturnedUnchanged_UntilReset()
    {
        UixVisual translucent = UixItemTooltipStyles.Card(Theme) with
        {
            FillFrom = UixColor.FromHex("#112233").WithAlpha(0.4f),
            FillTo = UixColor.FromHex("#445566").WithAlpha(0.3f),
            Opacity = 0.7f,
        };
        var overrideStyles = new UixStateStyles(translucent, translucent with { Opacity = 0.8f }, translucent, translucent with { Opacity = 0.5f });
        UixStyleRegistry.Register(UixItemTooltipStyles.CardClass, _ => overrideStyles);

        UixStateStyles resolved = UixStyleRegistry.Resolve(UixItemTooltipStyles.CardClass, Theme);
        Assert.Equal(overrideStyles, resolved);
        Assert.Equal(0.4f, resolved.Normal.FillFrom.A);
        Assert.Equal(0.3f, resolved.Normal.FillTo.A);
        Assert.Equal(0.7f, resolved.Normal.Opacity);

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixItemTooltipStyles.CardStyles(Theme), UixStyleRegistry.Resolve(UixItemTooltipStyles.CardClass, Theme));
    }
}
