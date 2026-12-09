using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The tutorial HUD restyle (TODO-0139, key RestyleTutorialHud): <see cref="UixTutorialHudLayout"/> geometry / vanilla sizes and
/// page-code parsing. Pure, no registry.
/// </summary>
public class UixTutorialHudLayoutTests
{
    [Fact]
    public void StringConstants_MatchVanilla()
    {
        Assert.Equal("tutorialhud", UixTutorialHudLayout.ComposerKey);
        Assert.Equal("richtext", UixTutorialHudLayout.RichTextKey);
        Assert.Equal("tutorial-", UixTutorialHudLayout.PageCodePrefix);
        Assert.Equal("icons/checkmark.svg", UixTutorialHudLayout.CheckIconPath);
    }

    [Fact]
    public void NumericConstants_MatchVanilla()
    {
        Assert.Equal(300f, UixTutorialHudLayout.TextWidth);
        Assert.Equal(200f, UixTutorialHudLayout.TextHeight);
        Assert.Equal(-225f, UixTutorialHudLayout.OffsetY);
        Assert.Equal(10f, UixTutorialHudLayout.RightInset);
        Assert.Equal(18f, UixTutorialHudLayout.FontSize);
        Assert.Equal(15f, UixTutorialHudLayout.DoneFontSize);
        Assert.Equal(1.5f, UixTutorialHudLayout.LineHeightMultiplier);
    }

    [Fact]
    public void OffsetX_IsNegativeRightInset()
    {
        Assert.Equal(-10f, UixTutorialHudLayout.OffsetX);
        Assert.Equal(-UixTutorialHudLayout.RightInset, UixTutorialHudLayout.OffsetX);
    }

    [Theory]
    [InlineData(true, 15f)]
    [InlineData(false, 18f)]
    public void StepFontSize_DoneSmaller(bool complete, float expected)
    {
        Assert.Equal(expected, UixTutorialHudLayout.StepFontSize(complete));
    }

    [Fact]
    public void StepFontSize_UsesTheConstants()
    {
        Assert.Equal(UixTutorialHudLayout.DoneFontSize, UixTutorialHudLayout.StepFontSize(true));
        Assert.Equal(UixTutorialHudLayout.FontSize, UixTutorialHudLayout.StepFontSize(false));
    }

    [Theory]
    [InlineData("tutorial-firststeps", "firststeps")]
    [InlineData("tutorial-", "")]
    [InlineData("tutorial-tutorial-x", "tutorial-x")]
    public void TutorialKey_StripsPrefix(string pageCode, string expected)
    {
        Assert.Equal(expected, UixTutorialHudLayout.TutorialKey(pageCode));
    }

    [Theory]
    [InlineData("firststeps")]
    [InlineData("Tutorial-x")]
    [InlineData("TUTORIAL-firststeps")]
    [InlineData("tutorial")]
    [InlineData(" tutorial-firststeps")]
    [InlineData("")]
    [InlineData(null)]
    public void TutorialKey_NoPrefix_Null(string? pageCode)
    {
        Assert.Null(UixTutorialHudLayout.TutorialKey(pageCode));
    }
}

/// <summary>
/// <see cref="UixTutorialHudStyles"/>: the three text classes, their defaults on the default theme and every preset, registration,
/// and that the resolved colour accessors follow style documents (opacity folded in). Registry state is global, hence the collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixTutorialHudStylesTests : IDisposable
{
    public UixTutorialHudStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "tutorial.step" => UixTutorialHudStyles.Step(theme),
        "tutorial.step.done" => UixTutorialHudStyles.StepDone(theme),
        "tutorial.check" => UixTutorialHudStyles.Check(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static void AssertUniform(UixStateStyles s)
    {
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }

    // ---------- names ----------

    [Fact]
    public void ClassNameConstants()
    {
        Assert.Equal("tutorial.step", UixTutorialHudStyles.StepClass);
        Assert.Equal("tutorial.step.done", UixTutorialHudStyles.StepDoneClass);
        Assert.Equal("tutorial.check", UixTutorialHudStyles.CheckClass);
    }

    [Fact]
    public void AllClasses_InRegistrationOrder()
    {
        Assert.Equal(new[] { "tutorial.step", "tutorial.step.done", "tutorial.check" }, UixTutorialHudStyles.AllClasses);
    }

    [Fact]
    public void DoneAlpha_IsVanillas07()
    {
        Assert.Equal(0.7f, UixTutorialHudStyles.DoneAlpha);
    }

    // ---------- registration ----------

    [Fact]
    public void EveryClass_Registered_CaseInsensitive()
    {
        foreach (string name in UixTutorialHudStyles.AllClasses)
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.True(UixStyleRegistry.TryGet(name.ToUpperInvariant(), out _), name.ToUpperInvariant());
        }
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Registered_ResolvesToFactory_Uniform_EveryPreset(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        foreach (string name in UixTutorialHudStyles.AllClasses)
        {
            UixStateStyles s = UixStyleRegistry.Resolve(name, theme);
            Assert.Equal(Factory(name, theme), s);
            AssertUniform(s);
        }
    }

    [Fact]
    public void SurviveResetToBuiltIns()
    {
        foreach (string name in UixTutorialHudStyles.AllClasses)
        {
            UixStyleRegistry.Register(name, _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        }
        UixStyleRegistry.ResetToBuiltIns();
        foreach (string name in UixTutorialHudStyles.AllClasses)
        {
            Assert.Equal(Factory(name, Theme), UixStyleRegistry.Resolve(name, Theme));
        }
    }

    // ---------- defaults ----------

    [Fact]
    public void Factories_TextColourOnly_Uniform()
    {
        AssertUniform(UixTutorialHudStyles.Step(Theme));
        AssertUniform(UixTutorialHudStyles.StepDone(Theme));
        AssertUniform(UixTutorialHudStyles.Check(Theme));
        Assert.Equal(new UixVisual { TextColor = Theme.Colors.Text }, UixTutorialHudStyles.Step(Theme).Normal);
        Assert.Equal(new UixVisual { TextColor = Theme.Colors.Text.MultiplyAlpha(0.7f) }, UixTutorialHudStyles.StepDone(Theme).Normal);
        Assert.Equal(new UixVisual { TextColor = Theme.Colors.Success.MultiplyAlpha(0.7f) }, UixTutorialHudStyles.Check(Theme).Normal);
    }

    [Fact]
    public void StepColor_DefaultTheme()
    {
        Assert.Equal(Theme.Colors.Text, UixTutorialHudStyles.StepColor(Theme, false));
        Assert.Equal(Theme.Colors.Text.MultiplyAlpha(0.7f), UixTutorialHudStyles.StepColor(Theme, true));
        Assert.Equal(Theme.Colors.Text.MultiplyAlpha(UixTutorialHudStyles.DoneAlpha), UixTutorialHudStyles.StepColor(Theme, true));
    }

    [Fact]
    public void CheckColor_DefaultTheme_SuccessAtDoneAlpha()
    {
        Assert.Equal(Theme.Colors.Success.MultiplyAlpha(0.7f), UixTutorialHudStyles.CheckColor(Theme));
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void Colors_EveryPreset_MatchTokens(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal(theme.Colors.Text, UixTutorialHudStyles.StepColor(theme, false));
        Assert.Equal(theme.Colors.Text.MultiplyAlpha(0.7f), UixTutorialHudStyles.StepColor(theme, true));
        Assert.Equal(theme.Colors.Success.MultiplyAlpha(0.7f), UixTutorialHudStyles.CheckColor(theme));
    }

    [Fact]
    public void TextOf_MatchesAccessors()
    {
        Assert.Equal(UixTutorialHudStyles.StepColor(Theme, false), UixTutorialHudStyles.TextOf("tutorial.step", Theme));
        Assert.Equal(UixTutorialHudStyles.StepColor(Theme, true), UixTutorialHudStyles.TextOf("tutorial.step.done", Theme));
        Assert.Equal(UixTutorialHudStyles.CheckColor(Theme), UixTutorialHudStyles.TextOf("tutorial.check", Theme));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixTutorialHudStyles.Step(null!));
        Assert.Throws<ArgumentNullException>(() => UixTutorialHudStyles.StepDone(null!));
        Assert.Throws<ArgumentNullException>(() => UixTutorialHudStyles.Check(null!));
    }

    // ---------- style documents ----------

    [Fact]
    public void StyleDocument_TextColourAndOpacity_FoldedIntoStepColor()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "tutorial.step", "base": "tutorial.step", "states": { "normal": { "text-color": "#ff0000", "opacity": 0.5 } } }
            """));
        Assert.Equal(UixColor.FromHex("#ff0000").MultiplyAlpha(0.5f), UixTutorialHudStyles.StepColor(Theme, false));
        Assert.Equal(Theme.Colors.Text.MultiplyAlpha(0.7f), UixTutorialHudStyles.StepColor(Theme, true)); // other class untouched
    }

    [Fact]
    public void StyleDocument_OpacityOnly_MultipliesTheBaseDoneColour()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "tutorial.step.done", "base": "tutorial.step.done", "states": { "normal": { "opacity": 0.5 } } }
            """));
        Assert.Equal(Theme.Colors.Text.MultiplyAlpha(0.7f).MultiplyAlpha(0.5f), UixTutorialHudStyles.StepColor(Theme, true));
    }

    [Fact]
    public void StyleDocument_OverridesCheckColor()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "tutorial.check", "base": "tutorial.check", "states": { "normal": { "text-color": "#00ff00" } } }
            """));
        Assert.Equal(UixColor.FromHex("#00ff00"), UixTutorialHudStyles.CheckColor(Theme));
    }
}
