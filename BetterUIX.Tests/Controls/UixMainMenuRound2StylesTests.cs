using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>Main menu Worlds window style classes (<see cref="UixWorldsStyles"/>, FEAT-0061): factories and alphas.</summary>
public class UixWorldsStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void ClassConstants()
    {
        Assert.Equal("worlds.list", UixWorldsStyles.ListClass);
        Assert.Equal("worlds.row", UixWorldsStyles.RowClass);
        Assert.Equal("worlds.row.selected", UixWorldsStyles.RowSelectedClass);
        Assert.Equal("worlds.row.error", UixWorldsStyles.RowErrorClass);
        Assert.Equal("worlds.row.icon", UixWorldsStyles.RowIconClass);
        Assert.Equal("worlds.tooltip", UixWorldsStyles.TooltipClass);
        Assert.Equal("worlds.empty", UixWorldsStyles.EmptyClass);
        Assert.Equal("worlds.scrim", UixWorldsStyles.ScrimClass);
    }

    [Fact]
    public void AlphaConstants()
    {
        Assert.Equal(0.55f, UixWorldsStyles.ListFillAlpha);
        Assert.Equal(0.7f, UixWorldsStyles.ListBorderAlpha);
        Assert.Equal(0.3f, UixWorldsStyles.RowFillAlpha);
        Assert.Equal(0.6f, UixWorldsStyles.RowHoverFillAlpha);
        Assert.Equal(0.85f, UixWorldsStyles.RowPressedFillAlpha);
        Assert.Equal(0.18f, UixWorldsStyles.SelectedFillAlpha);
        Assert.Equal(0.5f, UixWorldsStyles.SelectedBorderAlpha);
        Assert.Equal(0.1f, UixWorldsStyles.ErrorFillAlpha);
        Assert.Equal(0.4f, UixWorldsStyles.ErrorBorderAlpha);
        Assert.Equal(0.6f, UixWorldsStyles.IconFillAlpha);
        Assert.Equal(0.25f, UixWorldsStyles.IconPrimaryMix);
        Assert.Equal(0.97f, UixWorldsStyles.TooltipFillAlpha);
        Assert.Equal(0.6f, UixWorldsStyles.DimTextAlpha);
        Assert.Equal(0.55f, UixWorldsStyles.ScrimAlpha);
        Assert.Equal(0.8f, UixWorldsStyles.TabCountFillAlpha);
        Assert.Equal(0.15f, UixWorldsStyles.ModalErrorLighten);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void TabCount_RaisedAt08_Round_MutedText_FormerPill(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal("worlds.tab.count", UixWorldsStyles.TabCountClass);
        UixStateStyles s = UixWorldsStyles.TabCount(theme);
        // Former WorldsPanels pill: surface-raised x 0.8, radius h / 2 (= full), text-muted.
        Assert.Equal(theme.Colors.SurfaceRaised.MultiplyAlpha(0.8f), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(theme.Radii.Full, s.Normal.Radius);
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
        Assert.Equal(1f, s.Normal.Opacity);
        AssertUniform(s);
    }

    [Theory]
    [MemberData(nameof(PresetIds))]
    public void ModalError_DangerMixedWhite015_FormerColour(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal("worlds.modal.error", UixWorldsStyles.ModalErrorClass);
        UixStateStyles s = UixWorldsStyles.ModalError(theme);
        Assert.Equal(theme.Colors.Danger.Mix(UixColor.White, 0.15f), s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.BorderWidth);
        AssertUniform(s);
    }

    [Fact]
    public void TabCount_ModalError_NullTheme_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixWorldsStyles.TabCount(null!));
        Assert.Throws<ArgumentNullException>(() => UixWorldsStyles.ModalError(null!));
    }

    public static IEnumerable<object[]> PresetIds() => UixThemePresets.Ids.Select(id => new object[] { id });

    [Fact]
    public void List_RaisedSurfaceAtAlpha_HairlineBorder_Uniform()
    {
        UixStateStyles s = UixWorldsStyles.List(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldsStyles.ListFillAlpha), s.Normal.FillFrom);
        Assert.Equal(s.Normal.FillFrom, s.Normal.FillTo);
        Assert.Equal(C.Border.MultiplyAlpha(UixWorldsStyles.ListBorderAlpha), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(Theme.Radii.Md, s.Normal.Radius);
        AssertUniform(s);
    }

    [Fact]
    public void Row_FillPerState_DisabledHalfOpacity()
    {
        UixStateStyles s = UixWorldsStyles.Row(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldsStyles.RowFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldsStyles.RowHoverFillAlpha), s.Hover.FillFrom);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldsStyles.RowPressedFillAlpha), s.Active.FillFrom);
        Assert.Equal(0.5f, s.Disabled.Opacity);
        Assert.Equal(UixColor.Transparent, s.Normal.BorderColor);
        Assert.Equal(C.TextMuted, s.Normal.TextColor);
        Assert.Equal(Theme.Radii.Sm, s.Normal.Radius);
    }

    [Fact]
    public void RowSelected_PrimaryFillAndBorder()
    {
        UixStateStyles s = UixWorldsStyles.RowSelected(Theme);
        Assert.Equal(C.Primary.MultiplyAlpha(UixWorldsStyles.SelectedFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.Primary.MultiplyAlpha(UixWorldsStyles.SelectedBorderAlpha), s.Normal.BorderColor);
        Assert.Equal(C.Primary, s.Normal.TextColor);
        Assert.True(s.Hover.FillFrom.A > s.Normal.FillFrom.A);
        Assert.Equal(0.5f, s.Disabled.Opacity);
    }

    [Fact]
    public void RowError_DangerFillAndBorder()
    {
        UixStateStyles s = UixWorldsStyles.RowError(Theme);
        Assert.Equal(C.Danger.MultiplyAlpha(UixWorldsStyles.ErrorFillAlpha), s.Normal.FillFrom);
        Assert.Equal(C.Danger.MultiplyAlpha(UixWorldsStyles.ErrorBorderAlpha), s.Normal.BorderColor);
        Assert.Equal(C.Danger, s.Normal.TextColor);
        Assert.True(s.Hover.FillFrom.A > s.Normal.FillFrom.A);
    }

    [Fact]
    public void RowIcon_SurfaceMixedTowardPrimary()
    {
        UixStateStyles s = UixWorldsStyles.RowIcon(Theme);
        Assert.Equal(C.SurfaceRaised.Mix(C.Primary, UixWorldsStyles.IconPrimaryMix).MultiplyAlpha(UixWorldsStyles.IconFillAlpha), s.Normal.FillFrom);
        AssertUniform(s);
    }

    [Fact]
    public void Tooltip_Empty_Scrim()
    {
        UixStateStyles tip = UixWorldsStyles.Tooltip(Theme);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldsStyles.TooltipFillAlpha), tip.Normal.FillFrom);
        Assert.Equal(3f, tip.Normal.Elevation);
        AssertUniform(tip);

        UixStateStyles empty = UixWorldsStyles.Empty(Theme);
        Assert.Equal(UixWorldsListLayout.EmptyIconSize * 0.5f, empty.Normal.Radius);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixWorldsStyles.IconFillAlpha), empty.Normal.FillFrom);
        AssertUniform(empty);

        UixStateStyles scrim = UixWorldsStyles.Scrim(Theme);
        Assert.Equal(C.Background.MultiplyAlpha(UixWorldsStyles.ScrimAlpha), scrim.Normal.FillFrom);
        AssertUniform(scrim);
    }

    [Fact]
    public void Factories_NullTheme_Throw()
    {
        foreach (Func<UixTheme, UixStateStyles> f in new Func<UixTheme, UixStateStyles>[]
        {
            UixWorldsStyles.List, UixWorldsStyles.Row, UixWorldsStyles.RowSelected, UixWorldsStyles.RowError, UixWorldsStyles.RowIcon,
            UixWorldsStyles.Tooltip, UixWorldsStyles.Empty, UixWorldsStyles.Scrim,
        })
        {
            Assert.Throws<ArgumentNullException>(() => f(null!));
        }
    }

    internal static void AssertUniform(UixStateStyles s)
    {
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal, s.Disabled);
    }
}

/// <summary>BetterMods Mods screen restyle style classes (<see cref="UixModsScreenStyles"/>, FEAT-0063).</summary>
public class UixModsScreenStylesTests
{
    private static readonly UixTheme Theme = UixDefaultTheme.Dark;
    private static readonly UixColorTokens C = Theme.Colors;

    [Fact]
    public void AllClasses_23_Distinct_ModsPrefix()
    {
        Assert.Equal(23, UixModsScreenStyles.AllClasses.Length);
        Assert.Equal(23, UixModsScreenStyles.AllClasses.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(UixModsScreenStyles.AllClasses, n => Assert.StartsWith("mods.", n));
        Assert.Equal(
            new[]
            {
                "mods.card", "mods.card.selected", "mods.card.off", "mods.card.error", "mods.card.icon", "mods.card.version", "mods.cardbutton",
                "mods.cardbutton.warning", "mods.cardbutton.disabled", "mods.profiletab", "mods.profiletab.viewed", "mods.profiletab.applied",
                "mods.detail", "mods.empty", "mods.version.remote", "mods.updatestatus", "mods.note", "mods.card.dim",
                "mods.cardbutton.icon", "mods.cardbutton.icon.off", "mods.cardbutton.icon.slash", "mods.profile.accent", "mods.bulk.mixed",
            },
            UixModsScreenStyles.AllClasses);
    }

    [Fact]
    public void CardButtonIcon_ClassConstants()
    {
        Assert.Equal("mods.cardbutton.icon", UixModsScreenStyles.CardButtonIconClass);
        Assert.Equal("mods.cardbutton.icon.off", UixModsScreenStyles.CardButtonIconOffClass);
        Assert.Equal("mods.cardbutton.icon.slash", UixModsScreenStyles.CardButtonIconSlashClass);
    }

    [Fact]
    public void CardButtonIcon_On_IsFramedCardButton()
    {
        Assert.Equal(UixModsScreenStyles.CardButton(Theme, warning: false), UixModsScreenStyles.CardButtonIcon(Theme, off: false));
    }

    [Fact]
    public void CardButtonIcon_Normal_HasBorderAndOpaqueFill()
    {
        foreach (bool off in new[] { false, true })
        {
            UixVisual normal = UixModsScreenStyles.CardButtonIcon(Theme, off).Normal;
            Assert.True(normal.BorderWidth > 0f, $"off={off}: BorderWidth {normal.BorderWidth}");
            Assert.True(normal.BorderColor.A > 0f, $"off={off}: border transparent");
            Assert.True(normal.FillFrom.A > 0f && normal.FillTo.A > 0f, $"off={off}: fill transparent");
        }
    }

    [Fact]
    public void CardButtonIcon_Off_MutedGlyphAtRest_TextColourOnHoverAndPress()
    {
        UixStateStyles on = UixModsScreenStyles.CardButtonIcon(Theme, off: false);
        UixStateStyles off = UixModsScreenStyles.CardButtonIcon(Theme, off: true);
        Assert.Equal(C.TextMuted, off.Normal.TextColor);
        Assert.Equal(on.Normal with { TextColor = C.TextMuted }, off.Normal);
        Assert.Equal(on.Hover, off.Hover);
        Assert.Equal(on.Active, off.Active);
        Assert.Equal(on.Disabled, off.Disabled);
        Assert.NotEqual(C.TextMuted, off.Hover.TextColor);
    }

    [Fact]
    public void CardButtonIconSlash_DangerToneText_BackgroundHalo()
    {
        UixStateStyles s = UixModsScreenStyles.CardButtonIconSlash(Theme);
        Assert.Equal(UixModsScreenStyles.ToneText(Theme, UixModsTone.Danger), s.Normal.TextColor);
        Assert.Equal(C.Danger.Lighten(UixModsScreenStyles.ToneTextLighten), s.Normal.TextColor);
        Assert.Equal(C.Background, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.Equal(s.Normal with { Opacity = BetterUIX.Controls.Controls.UixFormStyles.DisabledMutedOpacity }, s.Disabled);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void CardButtonIcon_EveryTheme_OnIsFramed_OffMutedOnlyAtRest(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles framed = UixModsScreenStyles.CardButton(theme, warning: false);
        UixStateStyles on = UixModsScreenStyles.CardButtonIcon(theme, off: false);
        UixStateStyles off = UixModsScreenStyles.CardButtonIcon(theme, off: true);
        Assert.Equal(framed, on);
        Assert.Equal(framed.Normal with { TextColor = theme.Colors.TextMuted }, off.Normal);
        Assert.Equal(framed.Hover, off.Hover);
        Assert.Equal(framed.Active, off.Active);
        Assert.Equal(framed.Disabled, off.Disabled);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void CardButtonIconSlash_EveryTheme_DangerToneOverBackgroundHalo_NoFill(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixModsScreenStyles.CardButtonIconSlash(theme);
        Assert.Equal(UixModsScreenStyles.ToneText(theme, UixModsTone.Danger), s.Normal.TextColor);
        Assert.Equal(theme.Colors.Background, s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.FillTo.A);
        Assert.Equal(s.Normal, s.Hover);
        Assert.Equal(s.Normal, s.Active);
        Assert.True(s.Disabled.Opacity < s.Normal.Opacity, $"disabled opacity {s.Disabled.Opacity}");
    }

    [Fact]
    public void CardButtonIcon_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModsScreenStyles.CardButtonIcon(null!, off: false));
        Assert.Throws<ArgumentNullException>(() => UixModsScreenStyles.CardButtonIconSlash(null!));
    }

    [Fact]
    public void AlphaConstants()
    {
        Assert.Equal(0.55f, UixModsScreenStyles.OffContentAlpha);
        Assert.Equal(0.12f, UixModsScreenStyles.ErrorFillMix);
        Assert.Equal(0.9f, UixModsScreenStyles.SelectedRingAlpha);
        Assert.Equal(0.5f, UixModsScreenStyles.HoverFillAlpha);
        Assert.Equal(0.55f, UixModsScreenStyles.IconWellAlpha);
        Assert.Equal(0.55f, UixModsScreenStyles.RemoteVersionAlpha);
        Assert.Equal(0.25f, UixModsScreenStyles.ToneTextLighten);
        Assert.Equal(2f, UixModsScreenStyles.SelectedRingWidth);
    }

    [Fact]
    public void CardSelected_IsCardWithPrimaryRing()
    {
        UixStateStyles card = UixModsScreenStyles.Card(Theme);
        UixStateStyles sel = UixModsScreenStyles.CardSelected(Theme);
        Assert.Equal(C.Primary.MultiplyAlpha(UixModsScreenStyles.SelectedRingAlpha), sel.Normal.BorderColor);
        Assert.Equal(UixModsScreenStyles.SelectedRingWidth, sel.Normal.BorderWidth);
        Assert.Equal(card.Normal.FillFrom, sel.Normal.FillFrom);
        Assert.Equal(C.Primary, sel.Hover.BorderColor);
    }

    [Fact]
    public void CardOff_CardWithDimmedText_EveryState()
    {
        UixStateStyles card = UixModsScreenStyles.Card(Theme);
        UixStateStyles off = UixModsScreenStyles.CardOff(Theme);
        UixColor text = C.Text.MultiplyAlpha(UixModsScreenStyles.OffContentAlpha);
        Assert.Equal(card.Normal with { TextColor = text }, off.Normal);
        Assert.Equal(card.Hover with { TextColor = text }, off.Hover);
        Assert.Equal(card.Active with { TextColor = text }, off.Active);
        Assert.Equal(card.Disabled with { TextColor = text }, off.Disabled);
    }

    [Fact]
    public void CardError_SurfaceMixedTowardDanger()
    {
        UixStateStyles s = UixModsScreenStyles.CardError(Theme);
        Assert.Equal(C.Surface.Mix(C.Danger, UixModsScreenStyles.ErrorFillMix), s.Normal.FillFrom);
    }

    [Fact]
    public void CardButton_WarningVariant_UsesWarningTone_DisabledIsTheDisabledClass()
    {
        UixStateStyles plain = UixModsScreenStyles.CardButton(Theme, warning: false);
        UixStateStyles warn = UixModsScreenStyles.CardButton(Theme, warning: true);
        Assert.Equal(C.Text, plain.Normal.TextColor);
        Assert.Equal(C.Warning.Lighten(0.2f), warn.Normal.TextColor);
        Assert.Equal(C.Primary, plain.Hover.BorderColor);
        Assert.Equal(C.Warning, warn.Hover.BorderColor);
        Assert.Equal(UixModsScreenStyles.CardButtonDisabled(Theme).Normal, plain.Disabled);
        UixUniform(UixModsScreenStyles.CardButtonDisabled(Theme));
    }

    [Theory]
    [InlineData(UixModsTone.Success)]
    [InlineData(UixModsTone.Warning)]
    [InlineData(UixModsTone.Danger)]
    [InlineData(UixModsTone.Neutral)]
    public void ToneText_PerTone(UixModsTone tone)
    {
        UixColor expected = tone switch
        {
            UixModsTone.Success => C.Success.Lighten(UixModsScreenStyles.ToneTextLighten),
            UixModsTone.Warning => C.Warning.Lighten(UixModsScreenStyles.ToneTextLighten),
            UixModsTone.Danger => C.Danger.Lighten(UixModsScreenStyles.ToneTextLighten),
            _ => C.TextMuted,
        };
        Assert.Equal(expected, UixModsScreenStyles.ToneText(Theme, tone));
    }

    [Fact]
    public void ToneText_UnknownTone_Muted_NullTheme_Throws()
    {
        Assert.Equal(C.TextMuted, UixModsScreenStyles.ToneText(Theme, (UixModsTone)42));
        Assert.Throws<ArgumentNullException>(() => UixModsScreenStyles.ToneText(null!, UixModsTone.Danger));
    }

    [Fact]
    public void VersionRemote_DimmedText()
    {
        UixStateStyles s = UixModsScreenStyles.VersionRemote(Theme);
        Assert.Equal(C.Text.MultiplyAlpha(UixModsScreenStyles.RemoteVersionAlpha), s.Normal.TextColor);
        Assert.Equal(C.SurfaceRaised.MultiplyAlpha(UixModsScreenStyles.HoverFillAlpha), s.Hover.FillFrom);
    }

    [Fact]
    public void VanillaBrowns_ParseOpaque_IconBackgroundIsTheDialogBrownUnderTheInset()
    {
        Assert.Equal("#483A2C", UixModsScreenStyles.VanillaDialogBrown);
        Assert.Equal("#3D3125", UixModsScreenStyles.VanillaIconBackground);
        UixColor dialog = UixColor.FromHex(UixModsScreenStyles.VanillaDialogBrown);
        UixColor icon = UixColor.FromHex(UixModsScreenStyles.VanillaIconBackground);
        Assert.Equal(1f, dialog.A);
        Assert.Equal(1f, icon.A);
        // Vanilla's list inset (brightness 0.85 = black at 15 %) over the dialog brown, within one 8-bit step.
        Assert.True(Math.Abs(dialog.R * 0.85f - icon.R) <= 1f / 255f, "R");
        Assert.True(Math.Abs(dialog.G * 0.85f - icon.G) <= 1f / 255f, "G");
        Assert.True(Math.Abs(dialog.B * 0.85f - icon.B) <= 1f / 255f, "B");
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void CardIcon_OpaqueVanillaBrown_SameInEveryTheme_RadiusSm(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixModsScreenStyles.CardIcon(theme);
        UixUniform(s);
        UixColor brown = UixColor.FromHex("#3D3125");
        Assert.Equal(brown, s.Normal.FillFrom);
        Assert.Equal(brown, s.Normal.FillTo);
        Assert.Equal(1f, s.Normal.FillFrom.A);
        Assert.Equal(1f, s.Normal.Opacity);
        Assert.Equal(theme.Radii.Sm, s.Normal.Radius);
        Assert.Equal(theme.Colors.Border.MultiplyAlpha(0.6f), s.Normal.BorderColor);
        Assert.Equal(1f, s.Normal.BorderWidth);
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void Note_MutedText_NothingDrawn_EveryState(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        UixStateStyles s = UixModsScreenStyles.Note(theme);
        UixUniform(s);
        Assert.Equal(theme.Colors.TextMuted, s.Normal.TextColor);
        Assert.Equal(0f, s.Normal.FillFrom.A);
        Assert.Equal(0f, s.Normal.FillTo.A);
        Assert.Equal(0f, s.Normal.BorderWidth);
    }

    [Fact]
    public void Note_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModsScreenStyles.Note(null!));
    }

    [Fact]
    public void CardIcon_NullTheme_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModsScreenStyles.CardIcon(null!));
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void CardDim_OffCardLowerStopAt045_CardRadius_FormerVeil(string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.Equal("mods.card.dim", UixModsScreenStyles.CardDimClass);
        // Former ModsCardPatch veil: CardOff.Normal.FillTo at alpha 1 - OffContentAlpha, the card radius.
        UixVisual card = UixModsScreenStyles.CardOff(theme).Normal;
        UixVisual expected = new UixVisual { Radius = card.Radius }.WithFill(card.FillTo.WithAlpha(1f - UixModsScreenStyles.OffContentAlpha));
        UixStateStyles s = UixModsScreenStyles.CardDim(theme);
        Assert.Equal(expected, s.Normal);
        Assert.Equal(0.45f, s.Normal.FillFrom.A, 5);
        UixUniform(s);
    }

    [Fact]
    public void CardDim_NullTheme_Throws() => Assert.Throws<ArgumentNullException>(() => UixModsScreenStyles.CardDim(null!));

    public static IEnumerable<object[]> Presets() => UixThemePresets.Ids.Select(id => new object[] { id });

    private static void UixUniform(UixStateStyles s) => UixWorldsStylesTests.AssertUniform(s);
}

/// <summary>Registry side of the main menu round 2 style classes (global registry state).</summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixMainMenuRound2StyleRegistryTests : IDisposable
{
    public UixMainMenuRound2StyleRegistryTests() => UixStyleRegistry.ResetToBuiltIns();

    public void Dispose() => UixStyleRegistry.ResetToBuiltIns();

    private static UixStateStyles WorldsFactory(string name, UixTheme theme) => name switch
    {
        UixWorldsStyles.ListClass => UixWorldsStyles.List(theme),
        UixWorldsStyles.RowClass => UixWorldsStyles.Row(theme),
        UixWorldsStyles.RowSelectedClass => UixWorldsStyles.RowSelected(theme),
        UixWorldsStyles.RowErrorClass => UixWorldsStyles.RowError(theme),
        UixWorldsStyles.RowIconClass => UixWorldsStyles.RowIcon(theme),
        UixWorldsStyles.TooltipClass => UixWorldsStyles.Tooltip(theme),
        UixWorldsStyles.EmptyClass => UixWorldsStyles.Empty(theme),
        UixWorldsStyles.ScrimClass => UixWorldsStyles.Scrim(theme),
        UixWorldsStyles.TabCountClass => UixWorldsStyles.TabCount(theme),
        UixWorldsStyles.ModalErrorClass => UixWorldsStyles.ModalError(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static UixStateStyles ModsFactory(string name, UixTheme theme) => name switch
    {
        UixModsScreenStyles.CardClass => UixModsScreenStyles.Card(theme),
        UixModsScreenStyles.CardSelectedClass => UixModsScreenStyles.CardSelected(theme),
        UixModsScreenStyles.CardOffClass => UixModsScreenStyles.CardOff(theme),
        UixModsScreenStyles.CardErrorClass => UixModsScreenStyles.CardError(theme),
        UixModsScreenStyles.CardIconClass => UixModsScreenStyles.CardIcon(theme),
        UixModsScreenStyles.CardVersionClass => UixModsScreenStyles.CardVersion(theme),
        UixModsScreenStyles.CardButtonClass => UixModsScreenStyles.CardButton(theme, warning: false),
        UixModsScreenStyles.CardButtonWarningClass => UixModsScreenStyles.CardButton(theme, warning: true),
        UixModsScreenStyles.CardButtonDisabledClass => UixModsScreenStyles.CardButtonDisabled(theme),
        UixModsScreenStyles.ProfileTabClass => UixModsScreenStyles.ProfileTab(theme),
        UixModsScreenStyles.ProfileTabViewedClass => UixModsScreenStyles.ProfileTabViewed(theme),
        UixModsScreenStyles.ProfileTabAppliedClass => UixModsScreenStyles.ProfileTabApplied(theme),
        UixModsScreenStyles.DetailClass => UixModsScreenStyles.Detail(theme),
        UixModsScreenStyles.EmptyClass => UixModsScreenStyles.Empty(theme),
        UixModsScreenStyles.VersionRemoteClass => UixModsScreenStyles.VersionRemote(theme),
        UixModsScreenStyles.UpdateStatusClass => UixModsScreenStyles.UpdateStatus(theme),
        UixModsScreenStyles.NoteClass => UixModsScreenStyles.Note(theme),
        UixModsScreenStyles.CardDimClass => UixModsScreenStyles.CardDim(theme),
        UixModsScreenStyles.CardButtonIconClass => UixModsScreenStyles.CardButtonIcon(theme, off: false),
        UixModsScreenStyles.CardButtonIconOffClass => UixModsScreenStyles.CardButtonIcon(theme, off: true),
        UixModsScreenStyles.CardButtonIconSlashClass => UixModsScreenStyles.CardButtonIconSlash(theme),
        UixModsScreenStyles.ProfileAccentClass => UixModsScreenStyles.ProfileAccent(theme),
        UixModsScreenStyles.BulkMixedClass => UixModsScreenStyles.BulkMixed(theme),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static readonly string[] WorldsNames =
    {
        "worlds.list", "worlds.row", "worlds.row.selected", "worlds.row.error", "worlds.row.icon", "worlds.tooltip", "worlds.empty", "worlds.scrim",
        "worlds.tab.count", "worlds.modal.error",
    };

    public static IEnumerable<object[]> WorldsByPreset()
        => UixThemePresets.Ids.SelectMany(id => WorldsNames.Select(n => new object[] { n, id }));

    public static IEnumerable<object[]> ModsByPreset()
        => UixThemePresets.Ids.SelectMany(id => UixModsScreenStyles.AllClasses.Select(n => new object[] { n, id }));

    [Theory]
    [MemberData(nameof(WorldsByPreset))]
    public void Worlds_Registered_ResolvesToFactory(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(WorldsFactory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Theory]
    [MemberData(nameof(ModsByPreset))]
    public void Mods_Registered_ResolvesToFactory(string name, string presetId)
    {
        UixTheme theme = UixThemePresets.Get(presetId).Theme;
        Assert.True(UixStyleRegistry.TryGet(name, out _), name);
        Assert.Equal(ModsFactory(name, theme), UixStyleRegistry.Resolve(name, theme));
    }

    [Fact]
    public void Hooks_Callable_Idempotent()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixWorldsStyles.RegisterBuiltIns();
        UixMainMenuSettingsStyles.RegisterBuiltIns();
        UixModsScreenStyles.RegisterBuiltIns();
        Assert.Equal(UixWorldsStyles.Row(theme), UixStyleRegistry.Resolve("worlds.row", theme));
        Assert.Equal(UixModsScreenStyles.Card(theme), UixStyleRegistry.Resolve("mods.card", theme));
        Assert.False(UixStyleRegistry.TryGet("mmsettings", out _));
    }

    [Fact]
    public void ResetToBuiltIns_RestoresOverriddenClasses_AndKeepsPreExistingOnes()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStyleRegistry.Register("worlds.row", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.Register("mods.card", _ => UixStateStyles.Uniform(new UixVisual { Opacity = 0.1f }));
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixWorldsStyles.Row(theme), UixStyleRegistry.Resolve("worlds.row", theme));
        Assert.Equal(UixModsScreenStyles.Card(theme), UixStyleRegistry.Resolve("mods.card", theme));
        // A sample of the pre-existing classes still resolves after the round 2 hooks were added.
        foreach (string name in new[]
        {
            "button.primary", "card", "card.raised", "panel", "chip", "chip.selected", "input", "dropdown", "badge.warning", "alert.warning",
            "mainmenu.credits.name", "mainmenu.worldtab", "mainmenu.worldtab.active", "mainmenu.worldtabs", "nutrition.track", "chat.tab",
        })
        {
            Assert.True(UixStyleRegistry.TryGet(name, out _), name);
            Assert.NotNull(UixStyleRegistry.Resolve(name, theme));
        }
    }

    [Fact]
    public void StyleDocument_OverridesWorldsRow_OnTopOfItself()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        UixStateStyles builtIn = UixStyleRegistry.Resolve("worlds.row", theme);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "worlds.row", "base": "worlds.row", "states": { "normal": { "fill": "#102030", "border-width": 3 } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve("worlds.row", theme);
        Assert.Equal(UixColor.FromHex("#102030"), s.Normal.FillFrom);
        Assert.Equal(3f, s.Normal.BorderWidth);
        Assert.Equal(builtIn.Normal.Radius, s.Normal.Radius);
        Assert.NotEqual(builtIn, s);
    }

    [Fact]
    public void ModsCardIcon_ResolvesThroughTheRegistry_AndAStyleDocumentWins()
    {
        UixTheme theme = UixDefaultTheme.Dark;
        Assert.Equal(UixColor.FromHex(UixModsScreenStyles.VanillaIconBackground),
            UixStyleRegistry.Resolve(UixModsScreenStyles.CardIconClass, theme).Normal.FillFrom);
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mods.card.icon", "base": "mods.card.icon", "states": { "normal": { "fill": "#483A2C" } } }
            """));
        UixStateStyles s = UixStyleRegistry.Resolve(UixModsScreenStyles.CardIconClass, theme);
        Assert.Equal(UixColor.FromHex(UixModsScreenStyles.VanillaDialogBrown), s.Normal.FillFrom);
        Assert.Equal(theme.Radii.Sm, s.Normal.Radius);
        UixStyleRegistry.ResetToBuiltIns();
        Assert.Equal(UixModsScreenStyles.CardIcon(theme), UixStyleRegistry.Resolve(UixModsScreenStyles.CardIconClass, theme));
    }

    [Fact]
    public void StyleDocument_OverridesModsCard_TokenColoursFollowTheTheme()
    {
        UixStyleRegistry.Register(UixVisualJson.Parse("""
            { "name": "mods.card", "states": { "normal": { "fill": "primary", "border-width": 0 } } }
            """));
        foreach (string id in UixThemePresets.Ids)
        {
            UixTheme theme = UixThemePresets.Get(id).Theme;
            UixStateStyles s = UixStyleRegistry.Resolve("mods.card", theme);
            Assert.Equal(theme.Colors.Primary, s.Normal.FillFrom);
            Assert.Equal(0f, s.Normal.BorderWidth);
        }
    }
}
