using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>BetterMods' icon card buttons as BetterUIX skins them (<see cref="UixModCardIconButtons"/>).</summary>
public class UixModCardIconButtonsTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal("None", UixModCardIconButtons.NoneName);
        Assert.Equal("Diagnostics", UixModCardIconButtons.DiagnosticsName);
        Assert.Equal("DiagnosticsOff", UixModCardIconButtons.DiagnosticsOffName);
        Assert.Equal(14f, UixModCardIconButtons.IconSize);
        Assert.Equal(UixIconScale.Sm, UixModCardIconButtons.IconSize);
        Assert.Equal(2f, UixModCardIconButtons.SlashInset);
        Assert.Equal(2f, UixModCardIconButtons.SlashStroke);
    }

    // ---------- Map ----------

    [Theory]
    [InlineData("Diagnostics")]
    [InlineData("  Diagnostics ")]
    [InlineData("\tDiagnostics\n")]
    public void Map_Diagnostics_ActivityOn(string name)
    {
        Assert.Equal(new UixModCardIconLook(UixIcon.Activity, Off: false), UixModCardIconButtons.Map(name));
    }

    [Theory]
    [InlineData("DiagnosticsOff")]
    [InlineData(" DiagnosticsOff  ")]
    public void Map_DiagnosticsOff_ActivityOff(string name)
    {
        Assert.Equal(new UixModCardIconLook(UixIcon.Activity, Off: true), UixModCardIconButtons.Map(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("None")]
    [InlineData("  None ")]
    [InlineData("diagnostics")] // ordinal: case matters
    [InlineData("DIAGNOSTICSOFF")]
    [InlineData("Diagnostics Off")]
    [InlineData("Settings")]
    [InlineData("Activity")]
    public void Map_BlankNoneOrUnknown_Null(string? name)
    {
        Assert.Null(UixModCardIconButtons.Map(name));
    }

    // ---------- Look ----------

    [Fact]
    public void ClassName_OnAndOff()
    {
        Assert.Equal(UixModsScreenStyles.CardButtonIconClass, new UixModCardIconLook(UixIcon.Activity, Off: false).ClassName);
        Assert.Equal(UixModsScreenStyles.CardButtonIconOffClass, new UixModCardIconLook(UixIcon.Activity, Off: true).ClassName);
        Assert.Equal("mods.cardbutton.icon", UixModCardIconButtons.Map("Diagnostics")!.Value.ClassName);
        Assert.Equal("mods.cardbutton.icon.off", UixModCardIconButtons.Map("DiagnosticsOff")!.Value.ClassName);
    }

    // ---------- TooltipText ----------

    [Theory]
    [InlineData("Diagnostics recording", "Diagnostics recording")]
    [InlineData("  Diagnostics recording  ", "Diagnostics recording")]
    [InlineData("<font color=\"#ff0000\">Diagnostics</font> on", "Diagnostics on")]
    [InlineData("<strong>Off</strong>", "Off")]
    [InlineData("Line one<br>Line two", "Line one\nLine two")]
    [InlineData("Fish &amp; chips", "Fish & chips")]
    public void TooltipText_StripsVtmlAndTrims(string vtml, string expected)
    {
        Assert.Equal(expected, UixModCardIconButtons.TooltipText(vtml));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("<b></b>")]
    [InlineData("<i> </i>  ")]
    public void TooltipText_BlankOrOnlyTags_Null(string? vtml)
    {
        Assert.Null(UixModCardIconButtons.TooltipText(vtml));
    }

    // ---------- IconRect ----------

    [Fact]
    public void IconRect_Scale1_14Square_Centred()
    {
        Assert.Equal(new UixRect(107f, 17f, 14f, 14f), UixModCardIconButtons.IconRect(new UixRect(100f, 10f, 28f, 28f), 1f));
    }

    [Fact]
    public void IconRect_FractionalCentre_SnapsTopLeftToWholePixels()
    {
        // 14 * 1.5 = 21: centre 114 - 10.5 = 103.5 rounds half up to 104; 24 - 10.5 = 13.5 to 14.
        UixRect r = UixModCardIconButtons.IconRect(new UixRect(100f, 10f, 28f, 28f), 1.5f);
        Assert.Equal(new UixRect(104f, 14f, 21f, 21f), r);
        Assert.Equal(MathF.Round(r.X), r.X);
        Assert.Equal(MathF.Round(r.Y), r.Y);
    }

    [Fact]
    public void IconRect_CappedToTheButton()
    {
        Assert.Equal(new UixRect(100f, 10f, 28f, 28f), UixModCardIconButtons.IconRect(new UixRect(100f, 10f, 28f, 28f), 3f));
        // Non-square button: capped to the shorter edge, centred on both axes.
        Assert.Equal(new UixRect(10f, 0f, 20f, 20f), UixModCardIconButtons.IconRect(new UixRect(0f, 0f, 40f, 20f), 2f));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void IconRect_BadScale_EmptyAtTheCentre(float scale)
    {
        Assert.Equal(new UixRect(114f, 24f, 0f, 0f), UixModCardIconButtons.IconRect(new UixRect(100f, 10f, 28f, 28f), scale));
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    [InlineData(2.75f)]
    public void IconRect_Square_InsideTheButton_WholePixelTopLeft(float scale)
    {
        UixRect button = new UixRect(100.5f, 10.25f, 28f, 28f);
        UixRect r = UixModCardIconButtons.IconRect(button, scale);
        Assert.Equal(r.Width, r.Height);
        Assert.Equal(MathF.Min(UixModCardIconButtons.IconSize * scale, 28f), r.Width, 4);
        Assert.Equal(MathF.Round(r.X), r.X);
        Assert.Equal(MathF.Round(r.Y), r.Y);
        // Whole-pixel snapping moves the square by at most half a pixel from the exact centre.
        Assert.True(Math.Abs(r.CenterX - button.CenterX) <= 0.5f + 1e-4f, $"x {r} in {button}");
        Assert.True(Math.Abs(r.CenterY - button.CenterY) <= 0.5f + 1e-4f, $"y {r} in {button}");
    }

    [Theory]
    [InlineData(0f, 28f)]
    [InlineData(28f, 0f)]
    [InlineData(-5f, 28f)]
    [InlineData(28f, -5f)]
    public void IconRect_EmptyButton_Empty(float w, float h)
    {
        UixRect r = UixModCardIconButtons.IconRect(new UixRect(100f, 10f, w, h), 1f);
        Assert.Equal(0f, r.Width);
        Assert.Equal(0f, r.Height);
    }

    // ---------- Slash ----------

    [Fact]
    public void Slash_24Square_Inset2()
    {
        Assert.Equal((2f, 2f, 22f, 22f), UixModCardIconButtons.Slash(new UixRect(0f, 0f, 24f, 24f)));
    }

    [Fact]
    public void Slash_ScalesWithTheGlyph_Inset2Of24()
    {
        // 21 * 2 / 24 = 1.75.
        (float x1, float y1, float x2, float y2) = UixModCardIconButtons.Slash(new UixRect(104f, 14f, 21f, 21f));
        Assert.Equal(105.75f, x1, 4);
        Assert.Equal(15.75f, y1, 4);
        Assert.Equal(123.25f, x2, 4);
        Assert.Equal(33.25f, y2, 4);
    }

    [Fact]
    public void Slash_EmptyGlyph_IsAPoint()
    {
        Assert.Equal((114f, 24f, 114f, 24f), UixModCardIconButtons.Slash(new UixRect(114f, 24f, 0f, 0f)));
    }

    // ---------- HoverOverlay ----------

    [Fact]
    public void HoverOverlay_IsHoverWithTransparentFill_BorderKept()
    {
        UixVisual hover = new UixVisual { Radius = 5f, BorderColor = UixColor.FromHex("#3366CC"), BorderWidth = 2f, TextColor = UixColor.FromHex("#EEEEEE") }
            .WithGradient(UixColor.FromHex("#202020"), UixColor.FromHex("#101010"));
        UixVisual other = new UixVisual { BorderWidth = 1f }.WithFill(UixColor.FromHex("#404040"));
        UixStateStyles styles = new UixStateStyles(other, hover, other, other);

        UixVisual overlay = UixModCardIconButtons.HoverOverlay(styles);

        Assert.Equal(hover.WithFill(UixColor.Transparent), overlay);
        Assert.Equal(0f, overlay.FillFrom.A);
        Assert.Equal(0f, overlay.FillTo.A);
        Assert.Equal(hover.BorderColor, overlay.BorderColor);
        Assert.Equal(hover.BorderWidth, overlay.BorderWidth);
        Assert.Equal(hover.Radius, overlay.Radius);
    }

    [Fact]
    public void HoverOverlay_BuiltInCardButtonIcon_PrimaryBorderNoFill()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles styles = UixModsScreenStyles.CardButtonIcon(theme, off: false);

        UixVisual overlay = UixModCardIconButtons.HoverOverlay(styles);

        Assert.Equal(theme.Colors.Primary, overlay.BorderColor);
        Assert.Equal(styles.Hover.BorderWidth, overlay.BorderWidth);
        Assert.True(overlay.BorderWidth > 0f);
        Assert.Equal(styles.Hover.Radius, overlay.Radius);
        Assert.Equal(0f, overlay.FillFrom.A);
        Assert.Equal(0f, overlay.FillTo.A);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void HoverOverlay_OnAndOff_SameBorderOnlyOverlay_EveryTheme(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixVisual on = UixModCardIconButtons.HoverOverlay(UixModsScreenStyles.CardButtonIcon(theme, off: false));
        UixVisual off = UixModCardIconButtons.HoverOverlay(UixModsScreenStyles.CardButtonIcon(theme, off: true));
        Assert.Equal(on, off);
        Assert.Equal(0f, on.FillFrom.A);
        Assert.Equal(0f, on.FillTo.A);
        Assert.True(on.BorderWidth > 0f);
        Assert.True(on.BorderColor.A > 0f);
    }

    public static System.Collections.Generic.IEnumerable<object[]> Presets()
        => System.Linq.Enumerable.Select(UixThemePresets.Ids, id => new object[] { id });

    [Fact]
    public void HoverOverlay_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModCardIconButtons.HoverOverlay(null!));
    }
}
