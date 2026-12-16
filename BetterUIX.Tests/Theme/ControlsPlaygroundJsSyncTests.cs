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
        => M.AssertConstBlock(ControlsJs, "NAVIGATION_METRICS", typeof(UixNavigationStyles), 15);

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

    /// <summary>TAB_OVERFLOW = the 4 public consts of <see cref="UixTabOverflow"/> (arrowWidth 24, arrowGap 4, iconSize 16, endTolerance 0.5).</summary>
    [Fact]
    public void TabOverflow_MatchesUixTabOverflow()
    {
        M.AssertConstBlock(ControlsJs, "TAB_OVERFLOW", typeof(UixTabOverflow), 4);
        Assert.Equal(24f, UixTabOverflow.ArrowWidth);
        Assert.Equal(4f, UixTabOverflow.ArrowGap);
        Assert.Equal(16f, UixTabOverflow.IconSize);
        Assert.Equal(0.5f, UixTabOverflow.EndTolerance);
    }

    /// <summary>rowGrow / rowTotal / rowFit mirror <see cref="UixRowFit.Grow(IReadOnlyList{float}, IReadOnlyList{float})"/> / <see cref="UixRowFit.Total"/> / <see cref="UixRowFit.Fit"/>.</summary>
    [Fact]
    public void RowFit_JsPorts_MirrorUixRowFit()
    {
        M.AssertModuleContains(ControlsJs, "rowGrow", M.ModuleFunctionBody(ControlsJs, "rowGrow"),
            "if (!Array.isArray(preferred)) return Math.max(rowFin(preferred), Math.ceil(rowFin(required)));",
            "return preferred.map((p, i) => Math.max(rowFin(p), Math.ceil(rowFin(required?.[i] ?? 0))));");
        M.AssertModuleContains(ControlsJs, "rowTotal", M.ModuleFunctionBody(ControlsJs, "rowTotal"),
            "return widths.reduce((n, w) => n + rowFin(w), 0) + Math.max(0, widths.length - 1) * rowFin(gap);");
        M.AssertModuleContains(ControlsJs, "rowFit", M.ModuleFunctionBody(ControlsJs, "rowFit"),
            "const room = rowFin(available) - Math.max(0, n - 1) * rowFin(gap);",
            "if (n === 0 || sum <= room) return out;",
            "if (!(room > 0)) return out.map(() => 0);",
            "const spare = out.map((w, i) => Math.max(0, w - Math.ceil(rowFin(required?.[i] ?? 0))));",
            "if (slack >= excess) return out.map((w, i) => Math.floor(w - (excess * spare[i]) / slack));",
            "const factor = total > 0 ? room / total : 0;",
            "return atContent.map((w) => Math.max(0, Math.floor(w * factor)));");
    }

    /// <summary>rowPlace mirrors <see cref="UixRowFit.Row"/> (TODO-0421): grow + fit, clamped counts, left / right packing, centred middle.</summary>
    [Fact]
    public void RowPlace_JsPort_MirrorsUixRowFitRow()
    {
        Assert.Matches(
            @"(?m)^export\s+function\s+rowPlace\s*\(\s*preferred\s*,\s*required\s*,\s*leftCount\s*,\s*rightCount\s*,\s*x\s*,\s*y\s*,\s*width\s*,\s*height\s*,\s*gap\s*\)",
            M.ReadModule(ControlsJs));
        M.AssertModuleContains(ControlsJs, "rowPlace", M.ModuleFunctionBody(ControlsJs, "rowPlace"),
            "const need = required ?? [];",
            "const w = rowFit(rowGrow(preferred, need), need, width, gap);",
            "const left = Math.min(Math.max(leftCount, 0), n);",
            "const right = Math.min(Math.max(rightCount, 0), n - left);",
            "const g = rowFin(gap);",
            "const x0 = Number.isFinite(x) ? x : 0;",
            "const end = x0 + rowFin(width);",
            "for (let i = 0; i < left; i++) { xs[i] = cursor; cursor += w[i] + g; }",
            "const leftEnd = left > 0 ? cursor : x0;",
            "for (let i = n - 1; i >= n - right; i--) { cursor -= w[i]; xs[i] = cursor; cursor -= g; }",
            "const rightStart = right > 0 ? cursor + g : end;",
            "const group = w.slice(left, n - right).reduce((a, v) => a + v, 0) + (n - right - left - 1) * g;",
            "let mx = x0 + Math.floor((rowFin(width) - group) * 0.5);",
            "mx = Math.max(Math.min(mx, rightStart - (right > 0 ? g : 0) - group), leftEnd);",
            "const h = rowFin(height);",
            "return w.map((wi, i) => ({ x: xs[i], y, w: wi, h }));");
    }

    /// <summary>
    /// navListPreferredWidth mirrors <see cref="UixTabs.PreferredVerticalWidth"/> -> <see cref="UixNavItemLayout.ListWidthFor"/> with the
    /// theme's spacing (padding space-3, gap space-2, rail space-2 + 1 px hairline, icon NAVIGATION_METRICS.iconSize). Base 4, one 100 wide
    /// label: 2 x 12 + 100 + 16 + 8 + 8 + 1 = 157; with a 20 wide badge slot + 8 gap: 185.
    /// </summary>
    [Fact]
    public void NavListPreferredWidth_JsPort_MirrorsListWidthFor()
    {
        Assert.Matches(
            @"(?m)^export\s+function\s+navListPreferredWidth\s*\(\s*labelWidths\s*,\s*spacingBase\s*,\s*\{\s*withIcons\s*=\s*true\s*,\s*badgeSlot\s*=\s*0\s*,\s*rail\s*=\s*true\s*\}\s*=\s*\{\s*\}\s*\)",
            M.ReadModule(ControlsJs));
        M.AssertModuleContains(ControlsJs, "navListPreferredWidth", M.ModuleFunctionBody(ControlsJs, "navListPreferredWidth"),
            "const base = rowFin(spacingBase);",
            "const pad = 3 * base;",
            "const gap = 2 * base;",
            "const widest = Math.max(0, ...labelWidths.map(rowFin));",
            "const badge = rowFin(badgeSlot);",
            "const item = 2 * pad + widest + (withIcons ? NAVIGATION_METRICS.iconSize + gap : 0) + (badge > 0 ? badge + gap : 0);",
            "return Math.ceil(item + (rail ? 2 * base + 1 : 0));");

        // The same numbers through the C# chain (base 4: padding 12, gap 8, rail 8 + 1).
        const float pad = 12f, gap = 8f, rail = 9f;
        Assert.Equal(16f, UixNavigationStyles.IconSize);
        Assert.Equal(157f, UixNavItemLayout.ListWidthFor(new[] { 100f }, null, pad, gap, UixNavigationStyles.IconSize, 0f, rail));
        Assert.Equal(185f, UixNavItemLayout.ListWidthFor(new[] { 100f }, new[] { true }, pad, gap, UixNavigationStyles.IconSize, 20f, rail));
        // withIcons: false (the handbook's category list): no icon column.
        Assert.Equal(133f, UixNavItemLayout.ListWidthFor(new[] { 100f }, null, pad, gap, 0f, 0f, rail));
        // A fractional label rounds up.
        Assert.Equal(158f, UixNavItemLayout.ListWidthFor(new[] { 100.2f }, null, pad, gap, UixNavigationStyles.IconSize, 0f, rail));
    }

    [Fact]
    public void ControlsJs_HasNoUnsyncedConstBlocks()
        => M.AssertNoUnsyncedBlocks(ControlsJs,
            new[]
            {
                "BUTTON_METRICS", "MENU_METRICS", "NAVIGATION_METRICS", "FEEDBACK_METRICS", "DATA_METRICS", "FORM_METRICS", "ALERT_LAYOUT",
                "TOAST_METRICS", "MODAL_LAYOUT", "TOOLTIP_PRESENTER", "TAB_OVERFLOW",
            },
            Array.Empty<string>());
}
