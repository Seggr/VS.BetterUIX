using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixRecipePreviewLayout"/> (text box and lock badge inside the recipe preview well, render px) and the recipe preview content
/// record.
/// </summary>
public class UixRecipePreviewLayoutTests
{
    private static readonly UixRect Well = new(100f, 50f, 303f, 56f);

    [Fact]
    public void Constants()
    {
        Assert.Equal(8f, UixRecipePreviewLayout.PaddingX);
        Assert.Equal(6f, UixRecipePreviewLayout.PaddingY);
        Assert.Equal(6f, UixRecipePreviewLayout.BadgeGap);
    }

    [Fact]
    public void Content_Empty_IsEmptyUnlocked()
    {
        Assert.Equal(new UixRecipePreviewContent(UixRecipePreviewKind.Empty, false, ""), UixRecipePreviewContent.Empty);
    }

    [Fact]
    public void Unlocked_FullInnerBox_NoBadge()
    {
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(Well, 50f, 18f, locked: false, 1f);
        Assert.Equal(new UixRect(108f, 56f, 287f, 44f), g.Text);
        Assert.False(g.HasBadge);
        Assert.Equal(default, g.Badge);
    }

    [Theory]
    [InlineData(0f, 18f)]
    [InlineData(50f, 0f)]
    [InlineData(-5f, 18f)]
    [InlineData(float.NaN, 18f)]
    [InlineData(50f, float.PositiveInfinity)]
    public void Locked_WithoutABadgeSize_NoBadge_FullInnerBox(float badgeWidth, float badgeHeight)
    {
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(Well, badgeWidth, badgeHeight, locked: true, 1f);
        Assert.False(g.HasBadge);
        Assert.Equal(new UixRect(108f, 56f, 287f, 44f), g.Text);
    }

    [Fact]
    public void Locked_BadgeRightAligned_VerticallyCentred_TextEndsGapBeforeIt()
    {
        // Badge 50.3 x 18.2 -> 51 x 19 (ceil); right edge = 100 + 303 - 8 = 395; top 56 + floor((44 - 19) / 2) = 68.
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(Well, 50.3f, 18.2f, locked: true, 1f);
        Assert.True(g.HasBadge);
        Assert.Equal(new UixRect(344f, 68f, 51f, 19f), g.Badge);
        Assert.Equal(395f, g.Badge.Right);
        Assert.Equal(new UixRect(108f, 56f, 230f, 44f), g.Text);
        Assert.Equal(6f, g.Badge.X - g.Text.Right);
    }

    [Fact]
    public void Locked_Scale2_PaddingAndGapScaled()
    {
        var well = new UixRect(0f, 0f, 606f, 112f);
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(well, 100f, 40f, locked: true, 2f);
        // padX 16, padY 12: inner 16..590 x 12..100 (88 high); badge 490 .. 590 at 12 + floor(48 / 2) = 36; text ends 12 before it.
        Assert.Equal(new UixRect(490f, 36f, 100f, 40f), g.Badge);
        Assert.Equal(new UixRect(16f, 12f, 462f, 88f), g.Text);
        Assert.Equal(12f, g.Badge.X - g.Text.Right);
    }

    [Fact]
    public void Scale1_5_PaddingFloored()
    {
        // padX floor(12) = 12, padY floor(9) = 9, gap floor(9) = 9.
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(new UixRect(0f, 0f, 400f, 80f), 40f, 20f, locked: true, 1.5f);
        Assert.Equal(12f, g.Text.X);
        Assert.Equal(9f, g.Text.Y);
        Assert.Equal(62f, g.Text.Height);
        Assert.Equal(388f, g.Badge.Right);
        Assert.Equal(9f, g.Badge.X - g.Text.Right);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.01f)]
    [InlineData(-2f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    public void InvalidScale_CountsAsOne(float scale)
    {
        Assert.Equal(UixRecipePreviewLayout.Compute(Well, 50.3f, 18.2f, true, 1f), UixRecipePreviewLayout.Compute(Well, 50.3f, 18.2f, true, scale));
        Assert.Equal(UixRecipePreviewLayout.Compute(Well, 0f, 0f, false, 1f), UixRecipePreviewLayout.Compute(Well, 0f, 0f, false, scale));
    }

    [Fact]
    public void BadgeWiderThanInner_ClampedToInnerWidth_TextZeroWide()
    {
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(Well, 1000f, 18f, locked: true, 1f);
        Assert.True(g.HasBadge);
        Assert.Equal(108f, g.Badge.X);
        Assert.Equal(287f, g.Badge.Width);
        Assert.Equal(0f, g.Text.Width);
        Assert.Equal(108f, g.Text.X);
    }

    [Fact]
    public void BadgeTallerThanInner_ClampedToInnerHeight_AtTheTop()
    {
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(Well, 50f, 100f, locked: true, 1f);
        Assert.Equal(44f, g.Badge.Height);
        Assert.Equal(56f, g.Badge.Y);
    }

    [Fact]
    public void NonFiniteWell_CountsAsZero()
    {
        var well = new UixRect(float.NaN, float.PositiveInfinity, float.NaN, float.NegativeInfinity);
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(well, 50f, 18f, locked: true, 1f);
        Assert.True(float.IsFinite(g.Text.X) && float.IsFinite(g.Text.Y));
        Assert.Equal(new UixRect(0f, 0f, 0f, 0f), g.Text);
        Assert.Equal(0f, g.Badge.Width);
        Assert.Equal(0f, g.Badge.Height);
    }

    [Fact]
    public void NegativeWellSize_CountsAsZero()
    {
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(new UixRect(10f, 20f, -50f, -10f), 0f, 0f, locked: false, 1f);
        Assert.Equal(new UixRect(10f, 20f, 0f, 0f), g.Text);
    }

    [Fact]
    public void TinyWell_PaddingClampedToHalfTheWell()
    {
        // 10 x 6 well: padX min(8, 5) = 5, padY min(6, 3) = 3 -> an empty text box in the middle.
        UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(new UixRect(0f, 0f, 10f, 6f), 4f, 4f, locked: true, 1f);
        Assert.Equal(5f, g.Text.X);
        Assert.Equal(3f, g.Text.Y);
        Assert.Equal(0f, g.Text.Width);
        Assert.Equal(0f, g.Text.Height);
        Assert.Equal(0f, g.Badge.Width);
        Assert.Equal(0f, g.Badge.Height);
    }

    [Fact]
    public void Sweep_GeometryInsideTheWell_NeverNegative()
    {
        foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f, 3f })
        {
            for (float w = 0f; w <= 420f; w += 7.5f)
            {
                var well = new UixRect(13f, 7f, w, 56f * scale);
                UixRecipePreviewGeometry g = UixRecipePreviewLayout.Compute(well, 51f * scale, 19f * scale, locked: true, scale);
                Assert.True(g.Text.Width >= 0f && g.Text.Height >= 0f, $"scale {scale}, w {w}: {g.Text}");
                Assert.True(well.Contains(g.Text), $"scale {scale}, w {w}: text {g.Text} in {well}");
                if (g.HasBadge)
                {
                    Assert.True(well.Contains(g.Badge), $"scale {scale}, w {w}: badge {g.Badge} in {well}");
                    Assert.True(g.Text.Right <= g.Badge.X, $"scale {scale}, w {w}: text {g.Text} overlaps badge {g.Badge}");
                }
            }
        }
    }

    // ---------- TextTop / NeedsSmallText ----------

    private static readonly UixRect TextBox = new(0f, 10f, 100f, 44f);

    [Theory]
    [InlineData(20f, 22f)]      // 10 + 12
    [InlineData(21f, 21f)]      // 10 + floor(11.5)
    [InlineData(43f, 10f)]      // 10 + floor(0.5)
    [InlineData(44f, 10f)]      // exactly fills: top
    [InlineData(60f, 10f)]      // overflows: top-aligned
    [InlineData(float.NaN, 32f)] // no height: centred as empty
    public void TextTop_CentresFittingText_TopAlignsOverflow(float height, float expected)
    {
        Assert.Equal(expected, UixRecipePreviewLayout.TextTop(TextBox, height));
    }

    [Fact]
    public void TextTop_NonFiniteBox_CountsAsZero()
    {
        Assert.Equal(0f, UixRecipePreviewLayout.TextTop(new UixRect(0f, float.NaN, 100f, float.NaN), 20f));
    }

    [Theory]
    [InlineData(45f, 44f, true)]
    [InlineData(44f, 44f, false)]
    [InlineData(10f, 44f, false)]
    [InlineData(float.NaN, 44f, false)]
    [InlineData(10f, float.NaN, true)]
    [InlineData(0f, 0f, false)]
    public void NeedsSmallText_OnlyWhenOverflowing(float textHeight, float room, bool expected)
    {
        Assert.Equal(expected, UixRecipePreviewLayout.NeedsSmallText(textHeight, room));
    }
}

/// <summary><see cref="UixSlotHint"/>: shown only in empty slots without a vanilla background icon; the tooltip only with a text.</summary>
public class UixSlotHintTests
{
    [Fact]
    public void IconSize_Is26()
    {
        Assert.Equal(26f, UixSlotHint.IconSize);
    }

    [Theory]
    [InlineData(true, null, true)]
    [InlineData(true, "", true)]
    [InlineData(true, "cooking-pot", false)]   // the slot's own background icon wins
    [InlineData(false, null, false)]
    [InlineData(false, "", false)]
    [InlineData(false, "x", false)]
    public void ShowsIn(bool empty, string? backgroundIcon, bool expected)
    {
        Assert.Equal(expected, UixSlotHint.ShowsIn(empty, backgroundIcon));
    }

    [Theory]
    [InlineData("Cooking pot", true, null, true)]
    [InlineData("Cooking pot", false, null, false)]
    [InlineData("Cooking pot", true, "bg", false)]
    [InlineData(null, true, null, false)]
    [InlineData("", true, null, false)]
    public void ShowsTooltip(string? tooltip, bool empty, string? backgroundIcon, bool expected)
    {
        Assert.Equal(expected, new UixSlotHint(UixIcon.CookingPot, tooltip).ShowsTooltip(empty, backgroundIcon));
    }

    [Fact]
    public void Record_DefaultTooltipNull_ValueEquality()
    {
        var a = new UixSlotHint(UixIcon.CookingPot);
        Assert.Null(a.Tooltip);
        Assert.Equal(a, new UixSlotHint(UixIcon.CookingPot, null));
        Assert.NotEqual(a, new UixSlotHint(UixIcon.CookingPot, "x"));
    }
}

/// <summary>
/// The style classes of the mixing bowl conversion: <c>recipe.preview</c>, <c>recipe.preview.error</c> (<see cref="UixRecipePreviewStyles"/>)
/// and <c>slot.hint</c> (<see cref="UixSlotHintStyles"/>), registered with their defaults for every preset.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixRecipePreviewAndSlotHintStylesTests : IDisposable
{
    public UixRecipePreviewAndSlotHintStylesTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    [Fact]
    public void ClassNames()
    {
        Assert.Equal("recipe.preview", UixRecipePreviewStyles.PreviewClass);
        Assert.Equal("recipe.preview.error", UixRecipePreviewStyles.ErrorClass);
        Assert.Equal(new[] { "recipe.preview", "recipe.preview.error" }, UixRecipePreviewStyles.AllClasses);
        Assert.Equal("badge.info", UixRecipePreviewStyles.BadgeClass);
        Assert.Equal("label.muted", UixRecipePreviewStyles.HintClass);
        Assert.Equal("slot.hint", UixSlotHintStyles.HintClass);
        Assert.Equal(new[] { "slot.hint" }, UixSlotHintStyles.AllClasses);
    }

    [Theory]
    [InlineData(UixRecipePreviewKind.Empty, "recipe.preview")]
    [InlineData(UixRecipePreviewKind.Recipe, "recipe.preview")]
    [InlineData(UixRecipePreviewKind.Error, "recipe.preview.error")]
    public void WellClass_PerKind(UixRecipePreviewKind kind, string expected)
    {
        Assert.Equal(expected, UixRecipePreviewStyles.WellClass(kind));
    }

    [Fact]
    public void Preview_WellLook_TextColour_DisabledFaded()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColorTokens c = theme.Colors;
        UixStateStyles s = UixRecipePreviewStyles.Preview(theme, error: false);
        UixVisual expected = new UixVisual
        {
            TextColor = c.Text,
            BorderColor = c.Border,
            BorderWidth = 1f,
            Radius = theme.Radii.Md,
        }.WithFill(UixFormStyles.WellFill(c));
        Assert.Equal(expected, s.Normal);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = UixFormStyles.DisabledOpacity }, s.Disabled);
    }

    [Fact]
    public void Error_WarningText_OtherwiseThePreviewWell()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles preview = UixRecipePreviewStyles.Preview(theme, error: false);
        UixStateStyles error = UixRecipePreviewStyles.Preview(theme, error: true);
        Assert.Equal(theme.Colors.Warning, error.Normal.TextColor);
        Assert.Equal(preview.Normal with { TextColor = theme.Colors.Warning }, error.Normal);
        Assert.Equal(error.Normal, error.Hover);
        Assert.Equal(error.Normal with { Opacity = UixFormStyles.DisabledOpacity }, error.Disabled);
    }

    [Fact]
    public void SlotHint_Alphas()
    {
        Assert.Equal(0.35f, UixSlotHintStyles.RestAlpha);
        Assert.Equal(UixItemSlotGrid.BackgroundIconAlpha, UixSlotHintStyles.RestAlpha);
        Assert.Equal(0.6f, UixSlotHintStyles.HoverAlpha);
    }

    [Fact]
    public void SlotHint_MutedAtRest_StrongerHovered_DisabledHalfRest()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixColor muted = theme.Colors.TextMuted;
        UixStateStyles s = UixSlotHintStyles.Hint(theme);
        Assert.Equal(new UixVisual { TextColor = muted.MultiplyAlpha(0.35f) }, s.Normal);
        Assert.Equal(new UixVisual { TextColor = muted.MultiplyAlpha(0.6f) }, s.Hover);
        Assert.Equal(s.Hover, s.Active);
        Assert.Equal(new UixVisual { TextColor = muted.MultiplyAlpha(0.175f) }, s.Disabled);
    }

    [Fact]
    public void SlotHint_IconColor_ThroughTheRegistry()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.Equal(theme.Colors.TextMuted.MultiplyAlpha(0.35f), UixSlotHintStyles.IconColor(theme, hovered: false));
        Assert.Equal(theme.Colors.TextMuted.MultiplyAlpha(0.6f), UixSlotHintStyles.IconColor(theme, hovered: true));
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "slot.hint", "base": "slot.hint", "states": { "normal": { "text-color": "#ff0000", "opacity": 0.5 } } }
            """));
        Assert.Equal(UixColor.FromHex("#ff0000").MultiplyAlpha(0.5f), UixSlotHintStyles.IconColor(theme, hovered: false));
    }

    [Fact]
    public void NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixRecipePreviewStyles.Preview(null!, false));
        Assert.Throws<ArgumentNullException>(() => UixSlotHintStyles.Hint(null!));
    }

    private static UixStateStyles Factory(string name, UixTheme theme) => name switch
    {
        "recipe.preview" => UixRecipePreviewStyles.Preview(theme, error: false),
        "recipe.preview.error" => UixRecipePreviewStyles.Preview(theme, error: true),
        "slot.hint" => UixSlotHintStyles.Hint(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    public static IEnumerable<object[]> NamesByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixRecipePreviewStyles.AllClasses.Concat(UixSlotHintStyles.AllClasses)
            .Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(NamesByPreset))]
    public void Registered_ResolvesToDefaults_ForEveryPreset(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(Factory(name, theme), UixStyleRegistry.Resolve(name, theme));
        Assert.True(UixStyleRegistry.Resolve(name, theme).Normal.TextColor.A > 0f, $"{name} ({presetId}): invisible text");
    }

    [Fact]
    public void StyleDocument_OverridesErrorWell_SurvivesReset()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "recipe.preview.error", "base": "recipe.preview.error", "states": { "normal": { "text-color": "#ff8800" } } }
            """));
        Assert.Equal(UixColor.FromHex("#ff8800"), UixStyleRegistry.Resolve("recipe.preview.error", theme).Normal.TextColor);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixRecipePreviewStyles.Preview(theme, error: true), UixStyleRegistry.Resolve("recipe.preview.error", theme));
    }
}
