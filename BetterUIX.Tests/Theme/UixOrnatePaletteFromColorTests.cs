using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary><see cref="UixOrnatePalette.FromColor"/>: custom ornate palettes derived from one panel colour.</summary>
public class UixOrnatePaletteFromColorTests
{
    private static readonly UixOrnatePalette Adventure = UixOrnatePalette.Adventure;
    private static readonly UixOrnatePalette Quests = UixOrnatePalette.Quests;

    private static UixColor Hex(string hex) => UixColor.FromHex(hex);

    private static UixOrnatePalette From(string panel, string? frame = null, string? ink = null, string? name = null)
        => UixOrnatePalette.FromColor(
            Hex(panel),
            frame is null ? null : Hex(frame),
            ink is null ? null : Hex(ink),
            name);

    private static void AssertNormalEmboss(UixOrnatePalette p)
    {
        Assert.Equal("#000000bf", p.InkShadow.ToHex());
        Assert.Equal("#fff0c82e", p.InkHighlight.ToHex());
    }

    private static void AssertReversedEmboss(UixOrnatePalette p)
    {
        Assert.Equal("#fffae8b3", p.InkShadow.ToHex());
        Assert.Equal("#00000026", p.InkHighlight.ToHex());
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_HaveDocumentedValues()
    {
        Assert.Equal(0.18f, UixOrnatePalette.LightPanelLuminance);
        Assert.Equal(0.37f, UixOrnatePalette.DarkPanelShade);
        Assert.Equal(0.2f, UixOrnatePalette.LightPanelShade);
        Assert.Equal(0.45f, UixOrnatePalette.FrameLightAmount);
        Assert.Equal(0.44f, UixOrnatePalette.FrameDarkAmount);
        Assert.Equal(0.15f, UixOrnatePalette.GemCoreShade);
        Assert.Equal(0.78f, UixOrnatePalette.GemCoreDarkShade);
        Assert.Equal(0.5f, UixOrnatePalette.LightLineMix);
        Assert.Equal(0.1f, UixOrnatePalette.LightVignetteShade);
    }

    // ---------- Built-in panels ----------

    [Fact]
    public void FromAdventurePanel_EqualsAdventureExceptPanelDarkAndNames()
    {
        UixOrnatePalette p = UixOrnatePalette.FromColor(Adventure.Panel);

        Assert.Equal("#2f2114", p.PanelDark.ToHex());
        Assert.Equal(Adventure with { Name = p.Name, Label = p.Label, PanelDark = p.PanelDark }, p);

        // Spelled out so a failure names the field.
        Assert.Equal(Adventure.Panel, p.Panel);
        Assert.Equal(Adventure.Ink, p.Ink);
        Assert.Equal(Adventure.InkShadow, p.InkShadow);
        Assert.Equal(Adventure.InkHighlight, p.InkHighlight);
        Assert.Equal(Adventure.FrameLight, p.FrameLight);
        Assert.Equal(Adventure.FrameMid, p.FrameMid);
        Assert.Equal(Adventure.FrameDark, p.FrameDark);
        Assert.Equal(Adventure.Line, p.Line);
        Assert.Equal(Adventure.Vignette, p.Vignette);
        Assert.Equal(Adventure.GemCore, p.GemCore);
        Assert.Equal(Adventure.GemCoreDark, p.GemCoreDark);
    }

    [Fact]
    public void FromQuestsPanel_DarkInkAndReversedEmboss()
    {
        UixOrnatePalette p = UixOrnatePalette.FromColor(Quests.Panel);
        Assert.Equal("#3a2a18", p.Ink.ToHex());
        Assert.Equal(Quests.Ink, p.Ink);
        AssertReversedEmboss(p);
        Assert.Equal(Quests.InkShadow, p.InkShadow);
        Assert.Equal(Quests.InkHighlight, p.InkHighlight);
    }

    // ---------- Luminance threshold ----------

    [Fact]
    public void LightPanel_Grey888_GetsDarkInkReversedEmbossAndLightVignette()
    {
        Assert.True(Hex("#888888").RelativeLuminance() >= UixOrnatePalette.LightPanelLuminance, "Precondition: #888888 is light.");
        UixOrnatePalette p = From("#888888");
        Assert.Equal("#3a2a18", p.Ink.ToHex());
        Assert.Equal("#fffae8b3", p.InkShadow.ToHex());
        AssertReversedEmboss(p);
        Assert.Equal(0x6b, (int)Math.Round(p.Vignette.A * 255f));
        Assert.Equal(Adventure.FrameDark.Darken(UixOrnatePalette.LightVignetteShade).WithAlpha(0x6b / 255f), p.Vignette);
        Assert.Equal(Hex("#888888").Mix(Adventure.FrameDark, UixOrnatePalette.LightPanelShade), p.PanelDark);
        Assert.Equal(Adventure.FrameMid.Mix(Adventure.FrameDark, UixOrnatePalette.LightLineMix), p.Line);
    }

    [Fact]
    public void DarkPanel_Grey6e_GetsGoldInkNormalEmbossAndBlackVignette()
    {
        Assert.True(Hex("#6e6e6e").RelativeLuminance() < UixOrnatePalette.LightPanelLuminance, "Precondition: #6e6e6e is dark.");
        UixOrnatePalette p = From("#6e6e6e");
        Assert.Equal("#e8cf8a", p.Ink.ToHex());
        AssertNormalEmboss(p);
        Assert.Equal("#00000080", p.Vignette.ToHex());
        Assert.Equal(Hex("#6e6e6e").Darken(UixOrnatePalette.DarkPanelShade), p.PanelDark);
        Assert.Equal(Adventure.FrameMid, p.Line);
    }

    [Fact]
    public void Threshold_GreysJustEitherSideSwitchInk()
    {
        // #757575 (117) sits just below 0.18, #767676 (118) just at/above it.
        UixColor below = Hex("#757575");
        UixColor above = Hex("#767676");
        Assert.True(below.RelativeLuminance() < UixOrnatePalette.LightPanelLuminance,
            $"Precondition: #757575 luminance {below.RelativeLuminance()} should be < 0.18.");
        Assert.True(above.RelativeLuminance() >= UixOrnatePalette.LightPanelLuminance,
            $"Precondition: #767676 luminance {above.RelativeLuminance()} should be >= 0.18.");

        UixOrnatePalette dark = UixOrnatePalette.FromColor(below);
        UixOrnatePalette light = UixOrnatePalette.FromColor(above);

        Assert.Equal(Adventure.Ink, dark.Ink);
        AssertNormalEmboss(dark);
        Assert.Equal("#00000080", dark.Vignette.ToHex());

        Assert.Equal(Quests.Ink, light.Ink);
        AssertReversedEmboss(light);
        Assert.Equal(0x6b, (int)Math.Round(light.Vignette.A * 255f));
    }

    // ---------- Custom ink emboss ----------

    [Fact]
    public void WhiteInkOnDarkPanel_NormalEmboss()
    {
        UixOrnatePalette p = From("#6e1a22", ink: "#ffffff");
        Assert.Equal(UixColor.White, p.Ink);
        AssertNormalEmboss(p);
    }

    [Fact]
    public void BlackInkOnLightPanel_ReversedEmboss()
    {
        UixOrnatePalette p = From("#efe3c4", ink: "#000000");
        Assert.Equal(UixColor.Black, p.Ink);
        AssertReversedEmboss(p);
    }

    [Fact]
    public void LightInkOnLightPanel_NormalEmboss()
    {
        UixOrnatePalette p = From("#888888", ink: "#ffffff");
        Assert.Equal(UixColor.White, p.Ink);
        AssertNormalEmboss(p);
    }

    [Fact]
    public void DarkInkOnDarkPanel_DarkerThanPanel_ReversedEmboss()
    {
        // Emboss follows ink-vs-panel luminance, not the panel's light/dark class.
        UixOrnatePalette p = From("#6e6e6e", ink: "#000000");
        AssertReversedEmboss(p);
        // ... while the panel-class-driven fields stay dark-panel.
        Assert.Equal("#00000080", p.Vignette.ToHex());
    }

    // ---------- Frame ----------

    [Fact]
    public void Frame_DerivesBevelAndGemColours()
    {
        UixColor frame = Hex("#a9b0ba");
        UixOrnatePalette p = UixOrnatePalette.FromColor(Hex("#3a4350"), frame);

        Assert.Equal(frame, p.FrameMid);
        Assert.Equal(frame.Lighten(0.45f), p.FrameLight);
        Assert.Equal(frame.Darken(0.44f), p.FrameDark);

        Assert.Equal("#d0d4d9", p.FrameLight.ToHex());
        Assert.Equal("#5f6368", p.FrameDark.ToHex());
        Assert.Equal("#505459", p.GemCore.ToHex());
        Assert.Equal("#151617", p.GemCoreDark.ToHex());
    }

    [Theory]
    [InlineData("#6e1a22")]
    [InlineData("#efe3c4")]
    [InlineData("#888888")]
    public void NoFrame_UsesAdventureGoldFrameAndGems(string panel)
    {
        UixOrnatePalette p = From(panel);
        Assert.Equal(Adventure.FrameLight, p.FrameLight);
        Assert.Equal(Adventure.FrameMid, p.FrameMid);
        Assert.Equal(Adventure.FrameDark, p.FrameDark);
        Assert.Equal(Adventure.GemCore, p.GemCore);
        Assert.Equal(Adventure.GemCoreDark, p.GemCoreDark);
    }

    // ---------- Names ----------

    [Fact]
    public void Name_PanelOnly_IsCustomLowercaseHex()
    {
        UixOrnatePalette p = From("#6E1A22");
        Assert.Equal("custom-6e1a22", p.Name);
        Assert.Equal("Custom #6e1a22", p.Label);
        Assert.Equal("button.ornate.custom-6e1a22", UixOrnateButtonStyles.ClassName(p));
    }

    [Fact]
    public void Name_WithFrame_AppendsFrameHex()
    {
        Assert.Equal("custom-3a4350-frame-a9b0ba", From("#3a4350", frame: "#a9b0ba").Name);
    }

    [Fact]
    public void Name_WithInk_EndsWithInkHex()
    {
        Assert.Equal("custom-6e1a22-ink-ffffff", From("#6e1a22", ink: "#FFFFFF").Name);
        Assert.Equal("custom-3a4350-frame-a9b0ba-ink-e0e0e0", From("#3a4350", "#a9b0ba", "#e0e0e0").Name);
    }

    [Fact]
    public void Name_AlphaPanel_UsesEightHexDigits()
    {
        UixOrnatePalette p = From("#6e1a2280");
        Assert.Equal("custom-6e1a2280", p.Name);
        Assert.Equal("Custom #6e1a2280", p.Label);
    }

    [Theory]
    [InlineData("#6E1A22", null, null)]
    [InlineData("#3A4350", "#A9B0BA", null)]
    [InlineData("#EFE3C4", null, "#000000")]
    [InlineData("#6e1a2280", "#a9b0ba80", "#ffffff40")]
    [InlineData("#abc", "#DEF", "#123")]
    public void Name_IsAValidLowercaseClassSuffix(string panel, string? frame, string? ink)
    {
        UixOrnatePalette p = From(panel, frame, ink);
        Assert.Matches(new Regex("^[a-z0-9-]+$"), p.Name);
        Assert.StartsWith("custom-", p.Name);
        Assert.Equal(UixOrnateButtonStyles.ClassPrefix + p.Name, UixOrnateButtonStyles.ClassName(p));
    }

    [Fact]
    public void Name_GivenNameUsedForNameAndLabel()
    {
        UixOrnatePalette p = From("#6e1a22", name: "crimson");
        Assert.Equal("crimson", p.Name);
        Assert.Equal("crimson", p.Label);
        Assert.Equal("button.ornate.crimson", UixOrnateButtonStyles.ClassName(p));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t \n")]
    public void Name_WhitespaceFallsBackToDefault(string name)
    {
        UixOrnatePalette p = From("#6e1a22", name: name);
        Assert.Equal("custom-6e1a22", p.Name);
        Assert.Equal("Custom #6e1a22", p.Label);
    }

    // ---------- Determinism and examples ----------

    public static IEnumerable<object?[]> DeterminismInputs() => new[]
    {
        new object?[] { "#6e1a22", null, null, null },
        new object?[] { "#3a4350", "#a9b0ba", null, null },
        new object?[] { "#efe3c4", null, "#000000", "parchment" },
        new object?[] { "#888888", "#334455", "#ffffff", null },
    };

    [Theory]
    [MemberData(nameof(DeterminismInputs))]
    public void SameInputs_GiveEqualRecords(string panel, string? frame, string? ink, string? name)
    {
        UixOrnatePalette a = From(panel, frame, ink, name);
        UixOrnatePalette b = From(panel, frame, ink, name);
        Assert.NotSame(a, b);
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void CrimsonExample_PanelDark()
    {
        Assert.Equal("#451015", From("#6e1a22").PanelDark.ToHex());
    }

    [Fact]
    public void SlateExample_LineIsFrameColour()
    {
        UixOrnatePalette p = From("#3a4350", frame: "#a9b0ba");
        Assert.Equal("#a9b0ba", p.Line.ToHex());
        Assert.Equal(p.FrameMid, p.Line);
    }

    [Fact]
    public void FromColor_DoesNotReturnOrMutateBuiltIns()
    {
        UixOrnatePalette before = Adventure with { };
        UixOrnatePalette p = UixOrnatePalette.FromColor(Adventure.Panel, Hex("#a9b0ba"), Hex("#ffffff"), "x");
        Assert.NotSame(Adventure, p);
        Assert.Equal(before, Adventure);
        Assert.Null(UixOrnatePalette.Find(p.Name));
    }
}
