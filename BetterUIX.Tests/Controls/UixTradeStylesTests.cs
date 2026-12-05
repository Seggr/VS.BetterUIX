using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The batch 6d style factories: <see cref="UixTradeStyles"/> and <see cref="UixNumberEditor.StepperStyles"/>.</summary>
public class UixTradeStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("slot.tag", UixTradeStyles.SlotTagClass);
        Assert.Equal("currency", UixTradeStyles.CurrencyClass);
        Assert.Equal("auction.cell", UixTradeStyles.AuctionCellClass);
        Assert.Equal("auction.cell.selected", UixTradeStyles.AuctionCellSelectedClass);
        Assert.Equal("auction.cell.icon", UixTradeStyles.AuctionIconClass);
        Assert.Equal("input.stepper", UixNumberEditor.StepperClass);
    }

    [Fact]
    public void SlotTag_BackgroundAt70_SmallRadius_TextColour_Uniform()
    {
        UixStateStyles s = UixTradeStyles.SlotTag(Theme);
        Assert.Equal(C.Background.MultiplyAlpha(0.7f), s.Normal.FillFrom);
        Assert.Equal(C.Background.MultiplyAlpha(0.7f), s.Normal.FillTo);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void Currency_WarningText_NothingDrawn()
    {
        UixStateStyles s = UixTradeStyles.Currency(Theme);
        Assert.Equal(C.Warning, s.Normal.TextColor);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void AuctionCell_Unselected_States()
    {
        UixStateStyles s = UixTradeStyles.AuctionCell(Theme, selected: false);
        Assert.Equal(UixColor.Transparent, s.Normal.FillFrom);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.6f), s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.85f), s.Active.FillFrom);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(s.Normal.FillFrom, s.Disabled.FillFrom);
    }

    [Fact]
    public void AuctionCell_Selected_PrimaryTint()
    {
        UixStateStyles s = UixTradeStyles.AuctionCell(Theme, selected: true);
        Assert.Equal(C.Primary.MultiplyAlpha(0.18f), s.Normal.FillFrom);
        Assert.Equal(C.Primary.MultiplyAlpha(0.24f), s.Hover.FillFrom);
        Assert.Equal(C.Primary.MultiplyAlpha(0.3f), s.Active.FillFrom);
        Assert.Equal(C.Primary.MultiplyAlpha(0.5f), s.Normal.BorderColor);
        Assert.Equal(C.Primary.MultiplyAlpha(0.5f), s.Hover.BorderColor);
        Assert.Equal(C.Primary.MultiplyAlpha(0.5f), s.Active.BorderColor);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.NotEqual(UixTradeStyles.AuctionCell(Theme, selected: false), s);
    }

    [Fact]
    public void AuctionIcon_RaisedSurfaceAt60()
    {
        UixStateStyles s = UixTradeStyles.AuctionIcon(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.6f), s.Normal.FillFrom);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
    }

    [Fact]
    public void Stepper_States()
    {
        UixStateStyles s = UixNumberEditor.StepperStyles(Theme);
        Assert.Equal(C.SurfaceRaised.WithAlpha(C.SurfaceRaised.A * 0.55f), s.Normal.FillFrom);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(C.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(C.SurfaceRaised.Darken(0.2f), s.Active.FillFrom);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(UixFormStyles.DisabledPartOpacity, s.Disabled.Opacity);
        Assert.Equal(s.Normal.FillFrom, s.Disabled.FillFrom);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTradeStyles.SlotTag(null!));
        Assert.Throws<ArgumentNullException>(() => UixTradeStyles.Currency(null!));
        Assert.Throws<ArgumentNullException>(() => UixTradeStyles.AuctionCell(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixTradeStyles.AuctionCell(null!, true));
        Assert.Throws<ArgumentNullException>(() => UixTradeStyles.AuctionIcon(null!));
        Assert.Throws<ArgumentNullException>(() => UixNumberEditor.StepperStyles(null!));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixTradeStyleRegistryTests : IDisposable
{
    public UixTradeStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "slot.tag" => UixTradeStyles.SlotTag(theme),
        "currency" => UixTradeStyles.Currency(theme),
        "auction.cell" => UixTradeStyles.AuctionCell(theme, selected: false),
        "auction.cell.selected" => UixTradeStyles.AuctionCell(theme, selected: true),
        "auction.cell.icon" => UixTradeStyles.AuctionIcon(theme),
        "input.stepper" => UixNumberEditor.StepperStyles(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names =
        { "slot.tag", "currency", "auction.cell", "auction.cell.selected", "auction.cell.icon", "input.stepper" };

    public static IEnumerable<object[]> NamesByPreset()
        => UixThemePresets.Ids.SelectMany(id => Names.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(NamesByPreset))]
    public void Registered_ResolvesToFactory_ForEveryPreset(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        UixStateStyles s = UixStyleRegistry.Resolve(name, theme);
        Assert.Equal(Factory(name, theme), s);
    }

    [Theory]
    [InlineData("SLOT.TAG")]
    [InlineData("Currency")]
    [InlineData("Auction.Cell.Selected")]
    [InlineData("INPUT.stepper")]
    public void CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register("auction.cell", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.Register("input.stepper", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
