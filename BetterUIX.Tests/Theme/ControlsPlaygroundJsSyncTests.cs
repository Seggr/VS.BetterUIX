using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using Xunit;
using M = BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// PG-03: the core control metrics in <c>playground/js/controls-consts.js</c> mirror the public numeric consts of the
/// BetterUIX.Controls metric classes (buttons, menus, navigation, feedback, data, forms, alert, toast, modal, tooltip). Same
/// text-level parity as <see cref="MainMenuPlaygroundJsSyncTests"/> (whose helpers it reuses): flat <c>export const NAME = { ... };</c>
/// blocks, every key / value equal, the C# const count pinned, and no exported constant without a row.
/// </summary>
public class ControlsPlaygroundJsSyncTests
{
    private const string ControlsJs = "controls-consts.js";

    [Fact]
    public void ButtonMetrics_MatchesUixButtonStyles() => M.AssertConstBlock(ControlsJs, "BUTTON_METRICS", typeof(UixButtonStyles), 7);

    [Fact]
    public void MenuMetrics_MatchesUixMenuMetrics() => M.AssertConstBlock(ControlsJs, "MENU_METRICS", typeof(UixMenuMetrics), 18);

    /// <summary>ChipRemoveStroke is the one double of the menu metrics (2.5, the chip's remove glyph stroke).</summary>
    [Fact]
    public void MenuMetrics_ChipRemoveStroke_IsDouble2_5()
    {
        FieldInfo field = M.NumericConsts(typeof(UixMenuMetrics))[nameof(UixMenuMetrics.ChipRemoveStroke)];
        Assert.Equal(typeof(double), field.FieldType);
        Assert.Equal(2.5, UixMenuMetrics.ChipRemoveStroke);
        Assert.Equal("2.5", M.Entries(ControlsJs, "MENU_METRICS", M.NumberPattern).Single(e => e.Key == "chipRemoveStroke").Value);
    }

    [Fact]
    public void NavigationMetrics_MatchesUixNavigationStyles()
        => M.AssertConstBlock(ControlsJs, "NAVIGATION_METRICS", typeof(UixNavigationStyles), 14);

    [Fact]
    public void FeedbackMetrics_MatchesUixFeedbackStyles() => M.AssertConstBlock(ControlsJs, "FEEDBACK_METRICS", typeof(UixFeedbackStyles), 25);

    [Fact]
    public void DataMetrics_MatchesUixDataMetrics() => M.AssertConstBlock(ControlsJs, "DATA_METRICS", typeof(UixDataMetrics), 30);

    /// <summary>The 5 switch consts of <see cref="UixFormMetrics"/>; their JS mirror is interfaces.js FORM_SWITCH.</summary>
    private static readonly string[] SwitchConsts = { "SwitchWidth", "SwitchHeight", "SwitchThumbSize", "SwitchThumbInset", "SwitchTravel" };

    /// <summary>FORM_METRICS = the 14 non-switch consts of <see cref="UixFormMetrics"/>.</summary>
    [Fact]
    public void FormMetrics_MatchesUixFormMetricsWithoutTheSwitch()
    {
        string[] names = M.NumericConsts(typeof(UixFormMetrics)).Keys.Except(SwitchConsts).OrderBy(k => k, StringComparer.Ordinal).ToArray();
        Assert.Equal(14, names.Length);
        M.AssertConstSubset(ControlsJs, "FORM_METRICS", typeof(UixFormMetrics), names);
    }

    /// <summary>FORM_SWITCH (interfaces.js) and FORM_METRICS (controls-consts.js) are disjoint and together cover all 19 UixFormMetrics consts.</summary>
    [Fact]
    public void FormSwitch_Union_FormMetrics_IsEveryUixFormMetricsConst()
    {
        string[] form = M.Entries(ControlsJs, "FORM_METRICS", M.NumberPattern).Select(e => M.Pascal(e.Key)).ToArray();
        string[] sw = M.Entries("interfaces.js", "FORM_SWITCH", M.NumberPattern).Select(e => M.Pascal(e.Key)).ToArray();
        Assert.Empty(form.Intersect(sw));
        Assert.Equal(SwitchConsts.OrderBy(k => k, StringComparer.Ordinal), sw.OrderBy(k => k, StringComparer.Ordinal));
        Dictionary<string, FieldInfo> cs = M.NumericConsts(typeof(UixFormMetrics));
        Assert.Equal(19, cs.Count);
        Assert.Equal(cs.Keys.OrderBy(k => k, StringComparer.Ordinal), form.Concat(sw).OrderBy(k => k, StringComparer.Ordinal));
    }

    [Fact]
    public void AlertLayout_MatchesUixAlertLayout() => M.AssertConstBlock(ControlsJs, "ALERT_LAYOUT", typeof(UixAlertLayout), 9);

    [Fact]
    public void ToastMetrics_MatchesUixToastMetrics() => M.AssertConstBlock(ControlsJs, "TOAST_METRICS", typeof(UixToastMetrics), 10);

    [Fact]
    public void ModalLayout_MatchesUixModalLayout() => M.AssertConstBlock(ControlsJs, "MODAL_LAYOUT", typeof(UixModalLayout), 12);

    /// <summary>TOOLTIP_PRESENTER = the 4 public consts of <see cref="UixTooltipPresenter"/> (zDepth 350, paddingX 8, paddingY 4, keyGap 8; PG-02).</summary>
    [Fact]
    public void TooltipPresenter_MatchesUixTooltipPresenter()
    {
        M.AssertConstBlock(ControlsJs, "TOOLTIP_PRESENTER", typeof(UixTooltipPresenter), 4);
        Assert.Equal(350f, UixTooltipPresenter.ZDepth);
        Assert.Equal(8f, UixTooltipPresenter.PaddingX);
        Assert.Equal(4f, UixTooltipPresenter.PaddingY);
        Assert.Equal(8f, UixTooltipPresenter.KeyGap);
    }

    [Fact]
    public void ControlsJs_HasNoUnsyncedConstBlocks()
        => M.AssertNoUnsyncedBlocks(ControlsJs,
            new[]
            {
                "BUTTON_METRICS", "MENU_METRICS", "NAVIGATION_METRICS", "FEEDBACK_METRICS", "DATA_METRICS", "FORM_METRICS", "ALERT_LAYOUT",
                "TOAST_METRICS", "MODAL_LAYOUT", "TOOLTIP_PRESENTER",
            },
            Array.Empty<string>());
}
