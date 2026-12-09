using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Shared spacing roles (<see cref="UixGapRoles"/>, STYLE-GUIDE 7.2 / 7.3, D18): the role values themselves and every per-layout
/// constant that is a named alias of a role.
/// </summary>
public class UixGapRolesTests
{
    [Fact]
    public void Roles_ExactValues()
    {
        Assert.Equal(4f, UixGapRoles.ScrollbarGutter);
        Assert.Equal(8f, UixGapRoles.ButtonRow);
        Assert.Equal(8f, UixGapRoles.SwitchLabel);
        Assert.Equal(10f, UixGapRoles.CompactSection);
        Assert.Equal(10f, UixGapRoles.CompactColumn);
        Assert.Equal(10f, UixGapRoles.CompactFooter);
        Assert.Equal(6f, UixGapRoles.CompactTitleContent);
        Assert.Equal(16f, UixGapRoles.StandardSection);
        Assert.Equal(16f, UixGapRoles.StandardColumn);
        Assert.Equal(24f, UixGapRoles.MenuColumn);
        Assert.Equal(16f, UixGapRoles.StandardFooter);
        Assert.Equal(12f, UixGapRoles.StandardTitleContent);
        Assert.Equal(10f, UixGapRoles.CompactPadding);
        Assert.Equal(20f, UixGapRoles.CardPadding);
        Assert.Equal(24f, UixGapRoles.MenuGutter);
    }

    [Fact]
    public void CompactRoles_FollowTheDialogShell()
    {
        Assert.Equal(UixDialogShellLayout.ContentGap, UixGapRoles.CompactTitleContent);
        Assert.Equal(UixDialogShellLayout.Padding, UixGapRoles.CompactPadding);
    }

    [Fact]
    public void ScrollbarGaps_AliasScrollbarGutter()
    {
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixCreativeInventoryLayout.ScrollbarGap);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixCreativeToolDialogLayout.ScrollbarGap);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixHandbookLayout.ScrollbarGap);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixNpcDialogueLayout.ScrollbarGap);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixSlotGridDialogLayout.ScrollbarGap);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixSystemDialogLayout.ScrollbarGap);
        Assert.Equal(UixGapRoles.ScrollbarGutter, UixTraderLayout.ScrollbarGap);
    }

    [Fact]
    public void ButtonGaps_AliasButtonRow()
    {
        Assert.Equal(UixGapRoles.ButtonRow, UixCharacterCreationLayout.ButtonGap);
        Assert.Equal(UixGapRoles.ButtonRow, UixDeathScreenLayout.ButtonGap);
        Assert.Equal(UixGapRoles.ButtonRow, UixCreativeToolDialogLayout.ButtonGap);
        Assert.Equal(UixGapRoles.ButtonRow, UixSystemDialogLayout.ButtonGap);
        Assert.Equal(UixGapRoles.ButtonRow, UixTraderLayout.ButtonGap);
    }

    [Fact]
    public void SwitchLabelGaps_AliasSwitchLabel()
    {
        Assert.Equal(UixGapRoles.SwitchLabel, UixCreativeToolDialogLayout.SwitchLabelGap);
        Assert.Equal(UixGapRoles.SwitchLabel, UixSpawnerLayout.SwitchLabelGap);
        Assert.Equal(UixGapRoles.SwitchLabel, UixSystemDialogLayout.SwitchLabelGap);
        Assert.Equal(UixGapRoles.SwitchLabel, UixTraderLayout.SwitchLabelGap);
    }

    [Fact]
    public void SectionGaps_AliasCompactSection()
    {
        Assert.Equal(UixGapRoles.CompactSection, UixCharacterStatsDrawerLayout.SectionGap);
        Assert.Equal(UixGapRoles.CompactSection, UixCreativeToolDialogLayout.SectionGap);
        Assert.Equal(UixGapRoles.CompactSection, UixSystemDialogLayout.SectionGap);
        Assert.Equal(UixGapRoles.CompactSection, UixTraderLayout.SectionGap);
    }

    [Fact]
    public void FooterGaps_AliasTheirFooterRole()
    {
        Assert.Equal(UixGapRoles.CompactFooter, UixTraderLayout.FooterGap);
        // Compact dialogs use the compact footer (D18; user decision 2026-12-08); the death screen keeps the standard one.
        Assert.Equal(UixGapRoles.CompactFooter, UixCreativeToolDialogLayout.FooterGap);
        Assert.Equal(UixGapRoles.CompactFooter, UixSpawnerLayout.FooterGap);
        Assert.Equal(UixGapRoles.CompactFooter, UixSystemDialogLayout.FooterGap);
        Assert.Equal(UixGapRoles.StandardFooter, UixDeathScreenLayout.ButtonsGap);
    }

    [Fact]
    public void DeathScreenPadding_AliasesCardPadding()
    {
        Assert.Equal(UixGapRoles.CardPadding, UixDeathScreenLayout.Padding);
    }
}
