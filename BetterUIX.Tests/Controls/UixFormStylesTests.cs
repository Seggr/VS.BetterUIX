using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixFormMetricsTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    [Theory]
    [InlineData(UixInputSize.Sm, 28f, 8f, 15f, 6f)]
    [InlineData(UixInputSize.Md, 36f, 12f, 17f, 6f)]
    public void Input_DefaultTheme(UixInputSize size, float height, float padX, float font, float radius)
    {
        Assert.Equal(new UixInputMetrics(height, padX, font, radius), UixFormMetrics.Input(size, Theme));
    }

    [Fact]
    public void Input_FollowsThemeTokens()
    {
        UixTheme t = Theme with
        {
            Spacing = new UixSpacing { Base = 5f },
            Radii = Theme.Radii with { Md = 3f },
            Typography = Theme.Typography with { Sizes = Theme.Typography.Sizes with { Base = 19f } },
        };
        Assert.Equal(new UixInputMetrics(45f, 15f, 19f, 3f), UixFormMetrics.Input(UixInputSize.Md, t));
    }

    [Fact]
    public void Input_InvalidSizeAndNullThemeThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => UixFormMetrics.Input((UixInputSize)99, Theme));
        Assert.Throws<ArgumentNullException>(() => UixFormMetrics.Input(UixInputSize.Md, null!));
    }

    [Fact]
    public void SwitchTravel_Is16()
    {
        Assert.Equal(16f, UixFormMetrics.SwitchTravel);
    }

    [Fact]
    public void SwitchThumbInset_CentresThumbVertically()
    {
        Assert.Equal((UixFormMetrics.SwitchHeight - UixFormMetrics.SwitchThumbSize) / 2f, UixFormMetrics.SwitchThumbInset);
    }

    [Fact]
    public void SpacingDerivedMetrics_DefaultTheme()
    {
        Assert.Equal(8f, UixFormMetrics.ToggleGap(Theme));
        Assert.Equal(6f, UixFormMetrics.HelperGap(Theme));
        Assert.Equal(4f, UixFormMetrics.HelperIconGap(Theme));
        Assert.Equal(36f, UixFormMetrics.StepperWidth(Theme));
        Assert.Equal(28f, UixFormMetrics.ActionSize(Theme));
        Assert.Equal(4f, UixFormMetrics.ActionMargin(Theme));
        Assert.Equal(96f, UixFormMetrics.TextAreaMinHeight(Theme));
        Assert.Equal(8f, UixFormMetrics.TextAreaPaddingY(Theme));
    }

    [Fact]
    public void SpacingDerivedMetrics_NullThemeThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixFormMetrics.ToggleGap(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormMetrics.StepperWidth(null!));
    }
}

public class UixFormStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static UixColorTokens C => Theme.Colors;

    public static IEnumerable<object[]> AllStyles() => new[]
    {
        "input", "input.invalid", "checkbox", "checkbox.checked", "radio", "radio.checked",
        "switch", "switch.checked", "slider", "label",
    }.Select(n => new object[] { n });

    internal static UixStateStyles Build(string name, UixTheme theme) => name switch
    {
        "input" => UixFormStyles.Input(theme, invalid: false),
        "input.invalid" => UixFormStyles.Input(theme, invalid: true),
        "checkbox" => UixFormStyles.Checkbox(theme, isChecked: false),
        "checkbox.checked" => UixFormStyles.Checkbox(theme, isChecked: true),
        "radio" => UixFormStyles.Radio(theme, isChecked: false),
        "radio.checked" => UixFormStyles.Radio(theme, isChecked: true),
        "switch" => UixFormStyles.Switch(theme, isChecked: false),
        "switch.checked" => UixFormStyles.Switch(theme, isChecked: true),
        "slider" => UixFormStyles.SliderThumb(theme),
        "label" => UixFormStyles.Label(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
    };

    [Theory]
    [MemberData(nameof(AllStyles))]
    public void EveryStyle_DisabledIsNormalAtHalfOpacity(string name)
    {
        UixStateStyles s = Build(name, Theme);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(UixFormStyles.DisabledOpacity, s.Disabled.Opacity);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(s.Normal with { Opacity = 0.5f }, s.Disabled);
    }

    /// <summary>
    /// ST-01: pressed differs from hover for the interactive form controls: input darkens its well 20 % in place, checkbox / radio /
    /// switch use the item pressed recipe (<see cref="UixItemStates.Pressed"/>). Slider thumb and label have no pressed look.
    /// </summary>
    [Theory]
    [MemberData(nameof(AllStyles))]
    public void EveryStyle_ActiveIsPressedRecipe(string name)
    {
        UixStateStyles s = Build(name, Theme);
        switch (name)
        {
            case "slider":
            case "label":
                Assert.Equal(s.Hover, s.Active);
                break;
            case "input":
            case "input.invalid":
                Assert.NotEqual(s.Hover, s.Active);
                Assert.Equal(s.Hover.WithFill(UixFormStyles.WellFill(C).Darken(0.2f)), s.Active);
                Assert.Equal(0f, s.Active.OffsetY);
                break;
            default:
                Assert.NotEqual(s.Hover, s.Active);
                Assert.Equal(UixItemStates.Pressed(s.Hover), s.Active);
                Assert.Equal(1f, s.Active.OffsetY);
                Assert.Equal(0f, s.Active.Elevation);
                break;
        }
    }

    [Fact]
    public void Input_Active_HoverBorder_WellDarkened20_AlphaKept_NoMove()
    {
        UixStateStyles s = UixFormStyles.Input(Theme, invalid: false);
        UixColor well = UixFormStyles.WellFill(C);
        Assert.Equal(UixFormStyles.HoverBorder(C), s.Active.BorderColor);
        Assert.Equal(well.Darken(0.2f), s.Active.FillFrom);
        Assert.Equal(well.Darken(0.2f), s.Active.FillTo);
        Assert.Equal(well.A, s.Active.FillFrom.A, 5);
        Assert.Equal(0f, s.Active.OffsetY);
        Assert.Equal(s.Hover.Elevation, s.Active.Elevation);
        Assert.Equal(s.Hover with { FillFrom = s.Active.FillFrom, FillTo = s.Active.FillTo }, s.Active);
    }

    [Fact]
    public void DisabledMutedOpacity_IsPointSix_AboveElementOpacity()
    {
        Assert.Equal(0.6f, UixFormStyles.DisabledMutedOpacity);
        Assert.True(UixFormStyles.DisabledMutedOpacity > UixFormStyles.DisabledOpacity);
    }

    [Theory]
    [InlineData(0.5f, 0.5f, 0.6f, 0.6f)]   // fully disabled control: muted text at .6
    [InlineData(1f, 0.5f, 0.6f, 1f)]       // enabled: capped at 1
    [InlineData(0.75f, 0.5f, 0.6f, 0.9f)]  // mid-fade animates with the control
    [InlineData(0.25f, 0.5f, 0.6f, 0.3f)]
    [InlineData(0.5f, 0f, 0.6f, 0.5f)]     // non-positive control opacity: fade unchanged
    [InlineData(0.5f, -0.5f, 0.6f, 0.5f)]
    [InlineData(0.5f, float.NaN, 0.6f, 0.5f)]
    [InlineData(0.5f, float.PositiveInfinity, 0.6f, 0.5f)]
    [InlineData(0.5f, 0.5f, float.NaN, 0.5f)]
    [InlineData(0.5f, 0.5f, float.PositiveInfinity, 0.5f)]
    [InlineData(0f, 0.5f, 0.6f, 0f)]
    public void DisabledMutedFade(float fade, float control, float muted, float expected)
    {
        Assert.Equal(expected, UixFormStyles.DisabledMutedFade(fade, control, muted), 5);
    }

    [Fact]
    public void DisabledMutedFade_WithTheBuiltInOpacities_ReachesMutedOpacity()
    {
        Assert.Equal(UixFormStyles.DisabledMutedOpacity,
            UixFormStyles.DisabledMutedFade(UixFormStyles.DisabledOpacity, UixFormStyles.DisabledOpacity, UixFormStyles.DisabledMutedOpacity), 5);
        Assert.Equal(1f, UixFormStyles.DisabledMutedFade(1f, UixFormStyles.DisabledOpacity, UixFormStyles.DisabledMutedOpacity), 5);
    }

    [Fact]
    public void Input_Normal()
    {
        UixStateStyles s = UixFormStyles.Input(Theme, invalid: false);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(C.Border, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.Elevation);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillFrom);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillTo);
        Assert.Equal(UixFormStyles.HoverBorder(C), s.Hover.BorderColor);
        Assert.Equal(s.Normal with { BorderColor = UixFormStyles.HoverBorder(C) }, s.Hover);
    }

    [Fact]
    public void Input_Invalid_DangerBorderInEveryState()
    {
        UixStateStyles s = UixFormStyles.Input(Theme, invalid: true);
        Assert.Equal(C.Danger, s.Normal.BorderColor);
        Assert.Equal(C.Danger, s.Hover.BorderColor);
        Assert.Equal(C.Danger, s.Active.BorderColor);
        Assert.Equal(C.Danger, s.Disabled.BorderColor);
        Assert.Equal(s.Normal, s.Hover);
        // ST-01: pressed darkens the well but keeps the danger border.
        Assert.Equal(s.Hover.WithFill(UixFormStyles.WellFill(C).Darken(0.2f)), s.Active);
    }

    [Fact]
    public void Checkbox_Unchecked()
    {
        UixStateStyles s = UixFormStyles.Checkbox(Theme, isChecked: false);
        Assert.Equal(UixFormStyles.ControlBorder(C), s.Normal.BorderColor);
        Assert.Equal(UixFormStyles.WellFill(C), s.Normal.FillFrom);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(0f, s.Normal.Elevation);
        Assert.Equal(C.FocusRing, s.Hover.BorderColor);
        Assert.Equal(C.Text, s.Normal.TextColor);
    }

    [Fact]
    public void Checkbox_Checked_FillsPrimary()
    {
        UixStateStyles s = UixFormStyles.Checkbox(Theme, isChecked: true);
        Assert.Equal(C.Primary, s.Normal.FillFrom);
        Assert.Equal(C.Primary, s.Normal.FillTo);
        Assert.Equal(C.Primary, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.Elevation);
        Assert.Equal(s.Normal, s.Hover);
    }

    [Fact]
    public void Radio_UsesFullRadiusAndKeepsWellWhenChecked()
    {
        UixStateStyles off = UixFormStyles.Radio(Theme, isChecked: false);
        UixStateStyles on = UixFormStyles.Radio(Theme, isChecked: true);
        Assert.Equal(Theme.Radii.Full, off.Normal.Radius);
        Assert.Equal(C.FocusRing, off.Hover.BorderColor);
        Assert.Equal(UixFormStyles.WellFill(C), on.Normal.FillFrom);
        Assert.Equal(C.Primary, on.Normal.BorderColor);
        Assert.Equal(0f, on.Normal.Elevation);
        Assert.Equal(on.Normal, on.Hover);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Switch_TrackAndHoverBorder(bool isChecked)
    {
        UixStateStyles s = UixFormStyles.Switch(Theme, isChecked);
        Assert.Equal(isChecked ? C.Primary : C.SurfaceRaised, s.Normal.FillFrom);
        Assert.Equal(isChecked ? C.Primary : C.Border, s.Normal.BorderColor);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(UixFormStyles.ControlBorder(C), s.Hover.BorderColor);
        Assert.Equal(s.Normal with { BorderColor = UixFormStyles.ControlBorder(C) }, s.Hover);
    }

    [Fact]
    public void SwitchThumb_Colour()
    {
        Assert.Equal(C.Text, UixFormStyles.SwitchThumb(C, isChecked: false));
        Assert.Equal(C.OnPrimary, UixFormStyles.SwitchThumb(C, isChecked: true));
    }

    [Fact]
    public void SliderThumb()
    {
        UixStateStyles s = UixFormStyles.SliderThumb(Theme);
        Assert.Equal(C.Primary, s.Normal.BorderColor);
        Assert.Equal(UixFormMetrics.SliderThumbBorder, s.Normal.BorderWidth);
        Assert.Equal(C.Text, s.Normal.FillFrom);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(1f, s.Normal.Elevation);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
    }

    [Fact]
    public void Label()
    {
        UixStateStyles s = UixFormStyles.Label(Theme);
        Assert.Equal(C.Text, s.Normal.TextColor);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    [Fact]
    public void ColourHelpers()
    {
        UixColor well = UixFormStyles.WellFill(C);
        Assert.Equal(C.Background.A * 0.6f, well.A, 5);
        Assert.Equal((C.Background.R, C.Background.G, C.Background.B), (well.R, well.G, well.B));

        Assert.Equal(C.Border.Mix(UixColor.White, 0.25f), UixFormStyles.HoverBorder(C));
        Assert.Equal(C.Border.Mix(UixColor.White, 0.3f), UixFormStyles.ControlBorder(C));
        Assert.Equal(C.Danger.Mix(UixColor.White, 0.2f), UixFormStyles.ErrorText(C));
        Assert.True(UixFormStyles.HoverBorder(C).RelativeLuminance() > C.Border.RelativeLuminance());
        Assert.True(UixFormStyles.ControlBorder(C).RelativeLuminance() > UixFormStyles.HoverBorder(C).RelativeLuminance());
        Assert.True(UixFormStyles.ErrorText(C).RelativeLuminance() > C.Danger.RelativeLuminance());

        UixColor placeholder = UixFormStyles.Placeholder(C);
        Assert.Equal(C.TextMuted.A * 0.8f, placeholder.A, 5);
        Assert.Equal(C.TextMuted.R, placeholder.R);

        Assert.Equal((C.SurfaceRaised.Darken(0.3f), C.SurfaceRaised), UixFormStyles.SliderTrack(C));
        Assert.Equal((C.Primary.Lighten(0.08f), C.Primary.Darken(0.06f)), UixFormStyles.SliderRange(C));
        Assert.Equal(C.Primary.A * 0.22f, UixFormStyles.SliderHalo(C).A, 5);
        Assert.Equal(C.Primary.R, UixFormStyles.SliderHalo(C).R);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    public void PartFill_AtRest(bool hovered, bool pressed, bool transparentAtRest)
    {
        UixColor fill = UixFormStyles.PartFill(C, hovered, pressed, transparentAtRest);
        Assert.Equal(transparentAtRest ? 0f : C.SurfaceRaised.A * 0.55f, fill.A, 5);
        Assert.Equal(C.SurfaceRaised.R, fill.R);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartFill_HoverAndPressed(bool transparentAtRest)
    {
        Assert.Equal(C.SurfaceRaised, UixFormStyles.PartFill(C, true, false, transparentAtRest));
        Assert.Equal(C.SurfaceRaised.Darken(0.2f), UixFormStyles.PartFill(C, false, true, transparentAtRest));
        // Pressed wins over hovered.
        Assert.Equal(C.SurfaceRaised.Darken(0.2f), UixFormStyles.PartFill(C, true, true, transparentAtRest));
    }

    // ---------- input.action (InputAction) ----------

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void InputAction_FillsMatchPartFill_TransparentAtRest(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixColorTokens c = theme.Colors;
        UixStateStyles s = UixFormStyles.InputAction(theme);
        Assert.Equal(UixFormStyles.PartFill(c, hovered: false, pressed: false, transparentAtRest: true), s.Normal.FillFrom);
        Assert.Equal(UixFormStyles.PartFill(c, hovered: false, pressed: false, transparentAtRest: true), s.Normal.FillTo);
        Assert.Equal(0f, s.Normal.FillFrom.A, 5);
        Assert.Equal(UixFormStyles.PartFill(c, hovered: true, pressed: false, transparentAtRest: true), s.Hover.FillFrom);
        Assert.Equal(UixFormStyles.PartFill(c, hovered: true, pressed: false, transparentAtRest: true), s.Hover.FillTo);
        Assert.Equal(UixFormStyles.PartFill(c, hovered: true, pressed: true, transparentAtRest: true), s.Active.FillFrom);
        Assert.Equal(UixFormStyles.PartFill(c, hovered: true, pressed: true, transparentAtRest: true), s.Active.FillTo);
        Assert.Equal(c.SurfaceRaised, s.Hover.FillFrom);
        Assert.Equal(c.SurfaceRaised.Darken(0.2f), s.Active.FillFrom);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void InputAction_IconMutedAtRest_TextOnHoverAndActive(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixStateStyles s = UixFormStyles.InputAction(theme);
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
        Assert.Equal(theme.Colors.Text, s.Hover.TextColor);
        Assert.Equal(theme.Colors.Text, s.Active.TextColor);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void InputAction_RadiusSm_NoBorder_DisabledFades(string id)
    {
        UixTheme theme = UixThemePresets.Get(id).Theme;
        UixStateStyles s = UixFormStyles.InputAction(theme);
        foreach (UixVisual v in new[] { s.Normal, s.Hover, s.Active, s.Disabled })
        {
            Assert.Equal(theme.Radii.Sm, v.Radius);
            Assert.Equal(UixColor.Transparent, v.BorderColor);
        }
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(1f, s.Hover.Opacity);
        Assert.Equal(1f, s.Active.Opacity);
        Assert.Equal(UixFormStyles.DisabledPartOpacity, s.Disabled.Opacity);
        Assert.Equal(0.4f, s.Disabled.Opacity);
        Assert.Equal(s.Normal with { Opacity = 0.4f }, s.Disabled);
    }

    [Fact]
    public void InputAction_ActiveDiffersFromHover()
    {
        UixStateStyles s = UixFormStyles.InputAction(Theme);
        Assert.NotEqual(s.Hover, s.Active);
        Assert.NotEqual(s.Normal, s.Hover);
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void NullArgumentsThrow()
    {
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.InputAction(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.Input(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.Checkbox(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.Radio(null!, true));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.Switch(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.SliderThumb(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.Label(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.WellFill(null!));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.PartFill(null!, false, false, false));
        Assert.Throws<ArgumentNullException>(() => UixFormStyles.SwitchThumb(null!, false));
    }
}

[Collection(GlobalStateCollection.Name)]
public sealed class UixFormStyleRegistryTests : IDisposable
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;

    public UixFormStyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    [Theory]
    [MemberData(nameof(UixFormStylesTests.AllStyles), MemberType = typeof(UixFormStylesTests))]
    public void BuiltIn_ResolvesIdenticallyToStyleFactory(string name)
    {
        Assert.True(UixStyleRegistry.TryGet(name, out _));
        Assert.Equal(UixFormStylesTests.Build(name, Theme), UixStyleRegistry.Resolve(name, Theme));
    }

    [Fact]
    public void ClassNameConstants()
    {
        Assert.Equal("input", UixFormStyles.InputClass);
        Assert.Equal("input.invalid", UixFormStyles.InputInvalidClass);
        Assert.Equal("checkbox", UixFormStyles.CheckboxClass);
        Assert.Equal("checkbox.checked", UixFormStyles.CheckboxCheckedClass);
        Assert.Equal("radio", UixFormStyles.RadioClass);
        Assert.Equal("radio.checked", UixFormStyles.RadioCheckedClass);
        Assert.Equal("switch", UixFormStyles.SwitchClass);
        Assert.Equal("switch.checked", UixFormStyles.SwitchCheckedClass);
        Assert.Equal("slider", UixFormStyles.SliderClass);
        Assert.Equal("label", UixFormStyles.LabelClass);
        Assert.Equal("input.action", UixFormStyles.InputActionClass);
    }

    [Fact]
    public void InputAction_RegisteredAndResolvesToTheRecipe()
    {
        Assert.True(UixStyleRegistry.TryGet(UixFormStyles.InputActionClass, out _));
        Assert.True(UixStyleRegistry.TryGet("input.action", out _));
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            Assert.Equal(UixFormStyles.InputAction(theme), UixStyleRegistry.Resolve("input.action", theme));
        }
    }
}
