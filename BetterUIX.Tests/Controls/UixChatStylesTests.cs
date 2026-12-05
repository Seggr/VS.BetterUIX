using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.MathTools;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>The batch 6e chat style factories and alpha helpers (<see cref="UixChatStyles"/>).</summary>
public class UixChatStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("chat.tab", UixChatStyles.TabClass);
        Assert.Equal("chat.tab.active", UixChatStyles.TabActiveClass);
        Assert.Equal("chat.unread", UixChatStyles.UnreadClass);
        Assert.Equal("chat.input", UixChatStyles.InputClass);
        Assert.Equal("chat.input.group", UixChatStyles.InputGroupClass);
    }

    [Fact]
    public void Tab_States()
    {
        UixStateStyles s = UixChatStyles.Tab(Theme);
        Assert.Equal(C.Surface.MultiplyAlpha(0.55f), s.Normal.FillFrom);
        Assert.Equal(C.Surface.MultiplyAlpha(0.55f), s.Normal.FillTo);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.7f), s.Hover.FillFrom);
        Assert.Equal(C.Text, s.Hover.TextColor);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.85f), s.Active.FillFrom);
        Assert.Equal(C.Text, s.Active.TextColor);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    [Fact]
    public void TabActive_States()
    {
        UixStateStyles s = UixChatStyles.TabActive(Theme);
        Assert.Equal(C.Surface.MultiplyAlpha(0.85f), s.Normal.FillFrom);
        Assert.Equal(C.Primary.MultiplyAlpha(0.6f), s.Normal.BorderColor);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.85f), s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(0.85f), s.Active.FillFrom);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.NotEqual(UixChatStyles.Tab(Theme), s);
    }

    [Fact]
    public void Unread_DangerFill_BackgroundHairline_FullRadius_Uniform()
    {
        UixStateStyles s = UixChatStyles.Unread(Theme);
        Assert.Equal(C.Danger, s.Normal.FillFrom);
        Assert.Equal(C.Background.MultiplyAlpha(0.6f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void Input_States()
    {
        UixStateStyles s = UixChatStyles.Input(Theme);
        Assert.Equal(C.Background.MultiplyAlpha(0.55f), s.Normal.FillFrom);
        Assert.Equal(C.Border.MultiplyAlpha(0.6f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(C.Background.MultiplyAlpha(0.72f), s.Active.FillFrom);
        Assert.Equal(C.FocusRing, s.Active.BorderColor);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(s.Normal.FillFrom, s.Disabled.FillFrom);
    }

    [Fact]
    public void InputGroup_PrimaryAt24_SmallRadius_Uniform()
    {
        UixStateStyles s = UixChatStyles.InputGroup(Theme);
        Assert.Equal(C.Primary.MultiplyAlpha(0.24f), s.Normal.FillFrom);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixChatStyles.Tab(null!));
        Assert.Throws<ArgumentNullException>(() => UixChatStyles.TabActive(null!));
        Assert.Throws<ArgumentNullException>(() => UixChatStyles.Unread(null!));
        Assert.Throws<ArgumentNullException>(() => UixChatStyles.Input(null!));
        Assert.Throws<ArgumentNullException>(() => UixChatStyles.InputGroup(null!));
    }

    // ---------- ComposerAlpha / Fade ----------

    [Fact]
    public void ComposerAlpha_Null_IsOne()
    {
        Assert.Equal(1f, UixChatStyles.ComposerAlpha(null));
    }

    [Theory]
    [InlineData(0.5f, 0.5f)]
    [InlineData(2f, 1f)]
    [InlineData(-1f, 0f)]
    [InlineData(float.NaN, 1f)]
    public void ComposerAlpha_ClampsW(float w, float expected)
    {
        Assert.Equal(expected, UixChatStyles.ComposerAlpha(new Vec4f(1f, 1f, 1f, w)));
    }

    [Fact]
    public void Fade_Half_HalvesOpacity()
    {
        UixVisual v = new UixVisual { Opacity = 1f };
        Assert.Equal(0.5f, UixChatStyles.Fade(v, 0.5f).Opacity);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(float.NaN)]
    public void Fade_OneOrMoreOrNaN_Unchanged(float alpha)
    {
        UixVisual v = new UixVisual { Opacity = 0.8f }.WithFill(C.Primary);
        Assert.Equal(v, UixChatStyles.Fade(v, alpha));
    }

    [Fact]
    public void Fade_Negative_Zero()
    {
        Assert.Equal(0f, UixChatStyles.Fade(new UixVisual { Opacity = 1f }, -1f).Opacity);
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixChatStyleRegistryTests : IDisposable
{
    public UixChatStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "chat.tab" => UixChatStyles.Tab(theme),
        "chat.tab.active" => UixChatStyles.TabActive(theme),
        "chat.unread" => UixChatStyles.Unread(theme),
        "chat.input" => UixChatStyles.Input(theme),
        "chat.input.group" => UixChatStyles.InputGroup(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] Names = { "chat.tab", "chat.tab.active", "chat.unread", "chat.input", "chat.input.group" };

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
    [InlineData("CHAT.TAB")]
    [InlineData("Chat.Tab.Active")]
    [InlineData("chat.UNREAD")]
    [InlineData("Chat.Input.Group")]
    public void CaseInsensitive(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register("chat.tab", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.Register("chat.input", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in Names)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        }
    }
}
