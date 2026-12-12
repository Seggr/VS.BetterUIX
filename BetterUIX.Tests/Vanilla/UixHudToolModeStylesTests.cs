using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The tool-mode icon box at the crosshair (key MoveToolModeIcon): <see cref="UixHudToolModeStyles"/>, class <c>hud.toolmode</c> = the
/// HUD overlay panel (<see cref="UixHudPanelStyles.Panel"/>, default kind) at radius sm. Registry state is global, hence the collection
/// and the reset around every test.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHudToolModeStylesTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixHudToolModeStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void IconClass_Name()
    {
        Assert.Equal("hud.toolmode", UixHudToolModeStyles.IconClass);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Icon_IsHudOverlayPanel_AtRadiusSm_Uniform(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixHudToolModeStyles.Icon(theme);
        UixVisual expected = UixHudPanelStyles.Panel(theme, UixHudPanelKind.Default) with { Radius = theme.Radii.Sm };
        Assert.Equal(expected, s.Normal);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
        Assert.Equal(theme.Radii.Sm, s.Normal.Radius);
    }

    [Fact]
    public void Icon_KeepsPanelFillBorderAndElevation()
    {
        UixVisual panel = UixHudPanelStyles.Panel(Theme, UixHudPanelKind.Default);
        UixVisual icon = UixHudToolModeStyles.Icon(Theme).Normal;
        Assert.Equal(panel with { Radius = 0f }, icon with { Radius = 0f });
    }

    [Fact]
    public void Icon_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixHudToolModeStyles.Icon(null!));
        Assert.Throws<ArgumentNullException>(() => UixHudToolModeStyles.Resolve(null!));
    }

    [Fact]
    public void Registered_AsBuiltIn()
    {
        Assert.True(UixStyleRegistry.TryGet(UixHudToolModeStyles.IconClass, out _));
        Assert.Equal(UixHudToolModeStyles.Icon(Theme), UixStyleRegistry.Resolve(UixHudToolModeStyles.IconClass, Theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Resolve_Default_IsIconNormal(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal(UixHudToolModeStyles.Icon(theme).Normal, UixHudToolModeStyles.Resolve(theme));
    }

    [Fact]
    public void Resolve_StyleDocumentOverride_Applies_AndResetRestores()
    {
        UixVisual before = UixHudToolModeStyles.Resolve(Theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "hud.toolmode", "base": "hud.toolmode", "states": { "normal": { "border-width": 3 } } }
            """));
        UixVisual after = UixHudToolModeStyles.Resolve(Theme);
        Assert.Equal(3f, after.BorderWidth);
        Assert.Equal(before.Radius, after.Radius); // the base keeps everything else

        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(before, UixHudToolModeStyles.Resolve(Theme));
    }

    [Fact]
    public void Resolve_RegisteredBuilder_Replaces()
    {
        UixStyleRegistry.Register(UixHudToolModeStyles.IconClass, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.25f }));
        Assert.Equal(0.25f, UixHudToolModeStyles.Resolve(Theme).Opacity);
    }
}
