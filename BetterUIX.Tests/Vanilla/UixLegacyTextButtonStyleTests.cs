using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The pure part of the global restyle of vanilla text buttons (<see cref="UixLegacyTextButtonStyle"/>, TODO-0127): which vanilla
/// button styles are repainted, the state vanilla's render shows (disabled, then active / mouse down, then hover) and the
/// <c>button.secondary</c> look at the Md radius.
/// </summary>
public class UixLegacyTextButtonStyleTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    // ---------- constants ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("button.secondary", UixLegacyTextButtonStyle.ClassName);
        Assert.Equal(UixButtonStyles.ClassName(UixButtonVariant.Secondary), UixLegacyTextButtonStyle.ClassName);
        Assert.Equal(UixButtonVariant.Secondary, UixLegacyTextButtonStyle.Variant);
        Assert.Equal(UixButtonSize.Md, UixLegacyTextButtonStyle.Size);
        Assert.Equal(50f, UixLegacyTextButtonStyle.Z);
    }

    // ---------- Restyles ----------

    [Theory]
    [InlineData(EnumButtonStyle.None, false)]
    [InlineData(EnumButtonStyle.Normal, true)]
    [InlineData(EnumButtonStyle.Small, true)]
    [InlineData(EnumButtonStyle.MainMenu, true)]
    public void Restyles_EveryStyleExceptTextOnlyNone(EnumButtonStyle style, bool expected)
        => Assert.Equal(expected, UixLegacyTextButtonStyle.Restyles(style));

    // ---------- State (vanilla's priority) ----------

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, true, false, false)]
    [InlineData(false, false, true, false)]
    [InlineData(false, false, false, true)]
    [InlineData(false, true, true, true)]
    public void State_Disabled_WinsOverEverything(bool enabled, bool active, bool mouseDown, bool over)
        => Assert.Equal(UixInteractionState.Disabled, UixLegacyTextButtonStyle.State(enabled, active, mouseDown, over));

    [Theory]
    [InlineData(true, true, false, false, UixInteractionState.Active)]
    [InlineData(true, false, true, false, UixInteractionState.Active)]
    [InlineData(true, true, false, true, UixInteractionState.Active)]
    [InlineData(true, false, true, true, UixInteractionState.Active)]
    [InlineData(true, true, true, true, UixInteractionState.Active)]
    [InlineData(true, false, false, true, UixInteractionState.Hover)]
    [InlineData(true, false, false, false, UixInteractionState.Normal)]
    public void State_Enabled_ActiveThenHoverThenNormal(bool enabled, bool active, bool mouseDown, bool over, UixInteractionState expected)
        => Assert.Equal(expected, UixLegacyTextButtonStyle.State(enabled, active, mouseDown, over));

    // ---------- Styles ----------

    [Fact]
    public void Styles_Dark_AllStatesMdRadius()
    {
        UixStateStyles s = UixLegacyTextButtonStyle.Styles(Theme);
        float r = Theme.Radii.Md;
        Assert.Equal(r, s.Normal.Radius);
        Assert.Equal(r, s.Hover.Radius);
        Assert.Equal(r, s.Active.Radius);
        Assert.Equal(r, s.Disabled.Radius);
    }

    [Fact]
    public void Styles_Dark_EqualsButtonSecondaryClassWithMdRadius()
    {
        UixStateStyles cls = UixStyleRegistry.Resolve("button.secondary", Theme);
        UixStateStyles s = UixLegacyTextButtonStyle.Styles(Theme);
        float r = Theme.Radii.Md;
        Assert.Equal(cls.Normal with { Radius = r }, s.Normal);
        Assert.Equal(cls.Hover with { Radius = r }, s.Hover);
        Assert.Equal(cls.Active with { Radius = r }, s.Active);
        Assert.Equal(cls.Disabled with { Radius = r }, s.Disabled);
    }

    /// <summary>A button BetterUIX knows (BetterMods' dialogs) gets another button class with the same radius.</summary>
    [Theory]
    [InlineData("button.primary")]
    [InlineData("button.outline")]
    [InlineData("button.secondary")]
    public void Styles_OfAClass_EqualsThatClassWithMdRadius(string name)
    {
        UixStateStyles cls = UixStyleRegistry.Resolve(name, Theme);
        UixStateStyles s = UixLegacyTextButtonStyle.Styles(Theme, name);
        float r = Theme.Radii.Md;
        Assert.Equal(cls.Normal with { Radius = r }, s.Normal);
        Assert.Equal(cls.Hover with { Radius = r }, s.Hover);
        Assert.Equal(cls.Active with { Radius = r }, s.Active);
        Assert.Equal(cls.Disabled with { Radius = r }, s.Disabled);
    }

    [Fact]
    public void Styles_StatesDiffer_SoVanillaStatesStayVisible()
    {
        UixStateStyles s = UixLegacyTextButtonStyle.Styles(Theme);
        Assert.NotEqual(s.Normal, s.Hover);
        Assert.NotEqual(s.Normal, s.Active);
        Assert.NotEqual(s.Normal, s.Disabled);
    }
}
