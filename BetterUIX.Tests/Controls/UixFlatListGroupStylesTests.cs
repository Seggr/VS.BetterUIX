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
/// The flat-list group header class (<see cref="UixFlatListGroupStyles"/>, <c>flatlist.group</c>; EvenBetterHandbook result tiers):
/// defaults per preset, never interactive (uniform), registered. Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixFlatListGroupStylesTests : IDisposable
{
    public UixFlatListGroupStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void Constants()
    {
        Assert.Equal("flatlist.group", UixFlatListGroupStyles.GroupClass);
        Assert.Equal(UixTextSize.Sm, UixFlatListGroupStyles.Size);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Group_Defaults_EveryPreset(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixVisual v = UixFlatListGroupStyles.Group(theme).Normal;
        Assert.Equal(theme.Colors.TextMuted, v.TextColor);
        Assert.Equal(theme.Colors.Border, v.BorderColor);
        Assert.Equal(1f, v.BorderWidth);
        Assert.Equal(UixColor.Transparent, v.FillFrom);
        Assert.Equal(UixColor.Transparent, v.FillTo);
        Assert.Equal(1f, v.Opacity);
        Assert.Equal(0f, v.Elevation);
        Assert.Equal(0f, v.OffsetY);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Group_Uniform_NeverInteractive(string id)
    {
        UixStateStyles s = UixFlatListGroupStyles.Group(UixThemePresets.Get(id).Theme);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Weight_IsTheThemeHeadingWeight(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        Assert.Equal(theme.Typography.HeadingWeight, UixFlatListGroupStyles.Weight(theme));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixFlatListGroupStyles.Group(null!));
        Assert.Throws<ArgumentNullException>(() => UixFlatListGroupStyles.Weight(null!));
    }

    [Fact]
    public void GroupClass_IsRegistered()
    {
        Assert.True(UixStyleRegistry.TryGet("flatlist.group", out _));
        Assert.True(UixStyleRegistry.TryGet(UixFlatListGroupStyles.GroupClass, out _));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Resolve_EqualsGroup_EveryPreset(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        Assert.Equal(UixFlatListGroupStyles.Group(theme), UixStyleRegistry.Resolve(UixFlatListGroupStyles.GroupClass, theme));
    }

    [Fact]
    public void StyleDocument_OverridesTheClass_ResetRestores()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "flatlist.group", "base": "flatlist.group", "states": { "normal": { "text-color": "#123456", "border-width": 2 } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixFlatListGroupStyles.GroupClass, theme);
        Assert.Equal(UixColor.FromHex("#123456"), s.Normal.TextColor);
        Assert.Equal(2f, s.Normal.BorderWidth);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixFlatListGroupStyles.Group(theme), UixStyleRegistry.Resolve(UixFlatListGroupStyles.GroupClass, theme));
    }
}
