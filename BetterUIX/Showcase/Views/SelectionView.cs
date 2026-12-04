using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The playground's Selection view, condensed to fit the content area: three selects (placeholder,
/// icons + hints + a disabled option, disabled) across the top; below, the multi-select, dropdown menu
/// buttons, a context-menu area and a segmented control on the left, and the static list menu plus a
/// second segmented control on the right. Every interaction is reported in the status line.
/// </summary>
public sealed class SelectionView : IShowcaseView
{
    private const double ColumnGap = 16;
    private const double SectionGap = 14;
    private const double ButtonGap = 8;

    private static readonly string[] Languages = { "English", "Deutsch", "Français", "Español", "Polski", "Русский", "Português" };

    private static readonly UixSelectOption[] Metals =
    {
        new("Copper ingot", UixIcon.Coin, "×24"),
        new("Tin bismuth", UixIcon.Gem, "×8"),
        new("Tin bronze", UixIcon.Shield, "×3"),
        new("Iron bloom", UixIcon.Hammer, "×0", Enabled: false),
        new("Gold nugget", UixIcon.Star, "×12"),
        new("Silver nugget", UixIcon.Star, "×5"),
    };

    private static readonly UixMenuItem[] ItemMenu =
    {
        UixMenuItem.Header("Item"),
        UixMenuItem.Action("Open", UixIcon.Folder, "Enter"),
        UixMenuItem.Action("Rename", UixIcon.Edit, "F2"),
        UixMenuItem.Action("Duplicate", UixIcon.Copy, "Ctrl+D"),
        UixMenuItem.Action("Share (offline)", UixIcon.ExternalLink, enabled: false),
        UixMenuItem.Separator(),
        UixMenuItem.Checkbox("Pin to hotbar", true),
        UixMenuItem.Checkbox("Show tooltip", false),
        UixMenuItem.Separator(),
        UixMenuItem.Action("Delete", UixIcon.Trash, "Del", danger: true),
    };

    private static readonly UixMenuItem[] SortMenu =
    {
        UixMenuItem.Header("Sort by"),
        UixMenuItem.Radio("Name", "sort", isChecked: true),
        UixMenuItem.Radio("Quantity", "sort"),
        UixMenuItem.Radio("Value", "sort"),
        UixMenuItem.Separator(),
        UixMenuItem.Checkbox("Group stacks", false),
    };

    private static readonly UixMenuItem[] BlockMenu =
    {
        UixMenuItem.Header("Block"),
        UixMenuItem.Action("Inspect", UixIcon.Eye),
        UixMenuItem.Action("Copy coordinates", UixIcon.Copy, "Ctrl+C"),
        UixMenuItem.Action("Waypoint here", UixIcon.Map),
        UixMenuItem.Separator(),
        UixMenuItem.Action("Break block", UixIcon.Pickaxe, danger: true),
    };

    private static readonly string[] Ranges = { "Day", "Week", "Month" };
    private static readonly string[] Scales = { "1×", "1.25×", "1.5×", "2×" };

    public string Id => "selection";

    public string Title => "Selection";

    public UixIcon Icon => UixIcon.List;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        double inputHeight = UixFormMetrics.Input(UixInputSize.Md, context.Theme).Height;
        double segmentHeight = UixNavigationStyles.SegmentHeight(context.Theme) + 2 * UixNavigationStyles.TrackInset;
        Action<string> report = context.ReportClick;

        // Row 1: three selects.
        double y = t.Header(composer, "Select / dropdown", 0, 0, width);
        double third = (width - 2 * ColumnGap) / 3;
        double x2 = third + ColumnGap;
        double x3 = 2 * (third + ColumnGap);
        t.Label(composer, "Language", 0, y, third);
        t.Label(composer, "Material", x2, y, third);
        y = t.Label(composer, "Disabled", x3, y, third, enabled: false);
        composer.AddUixSelect(ElementBounds.Fixed(0, y, third, 0), UixSelectOption.From(Languages), -1,
            i => report($"Language: {Languages[i]}"), "Choose a language");
        composer.AddUixSelect(ElementBounds.Fixed(x2, y, third, 0), Metals, 2,
            i => report($"Material: {Metals[i].Label}"));
        composer.AddUixSelect(ElementBounds.Fixed(x3, y, third, 0), UixSelectOption.From("Survival"), 0, enabled: false);
        y += inputHeight + ShowcaseText.HintGap;
        t.Hint(composer, "Type to jump; arrows, Enter.", 0, y, third);
        y = t.Hint(composer, "Icons, hints, disabled option.", x2, y, third) + SectionGap;

        double half = (width - ColumnGap) / 2;
        double right = half + ColumnGap;
        double top = y;

        // Left column: multi-select, dropdown menus, context menu, segmented.
        y = t.Header(composer, "Multi-select", 0, top, half);
        y = t.Label(composer, "Allowed metals", 0, y, half);
        composer.AddUixMultiSelect(ElementBounds.Fixed(0, y, half, 0), Metals, new[] { 0, 4 },
            sel => report($"Allowed metals: {(sel.Count == 0 ? "none" : string.Join(", ", sel.Select(i => Metals[i].Label)))}"),
            "Pick metals…");
        y += inputHeight + ShowcaseText.HintGap;
        y = t.Hint(composer, "Toggles without closing; × or Backspace removes.", 0, y, half) + SectionGap;

        y = t.Header(composer, "Dropdown & context menu", 0, y, half);
        composer.AddUixMenuButton("Actions", UixIcon.ChevronDown, ItemMenu, a => ReportMenu(report, a),
            ElementBounds.Fixed(0, y, 0, 0), UixButtonVariant.Outline, key: "actions");
        double actionsWidth = MenuButtonWidth("Actions", context);
        composer.AddUixMenuButton("", UixIcon.More, SortMenu, a => ReportMenu(report, a),
            ElementBounds.Fixed(actionsWidth + ButtonGap, y, 0, 0), UixButtonVariant.Ghost, placement: UixPopupPlacement.BottomEnd);
        y += inputHeight + 10;

        double segmentTop = context.Height - segmentHeight - t.HeaderLine - ShowcaseText.HeaderGap;
        double areaHeight = Math.Max(60, segmentTop - SectionGap - y);
        composer.AddUixContextMenuArea("Right-click here (or focus + Shift+F10)", BlockMenu, a => ReportMenu(report, a),
            ElementBounds.Fixed(0, y, half, areaHeight));

        y = t.Header(composer, "Segmented control", 0, segmentTop, half);
        composer.AddUixSegmented(Ranges, 1, i => report($"Range: {Ranges[i]}"), ElementBounds.Fixed(0, y, 0, 0));

        // Right column: static menu and a second segmented control.
        y = t.Header(composer, "List menu (static)", right, top, half);
        composer.AddUixMenuList(ItemMenu, a => ReportMenu(report, a), ElementBounds.Fixed(right, y, 0, 0));

        y = t.Header(composer, "Segmented (GUI scale)", right, segmentTop, half);
        composer.AddUixSegmented(Scales, 2, i => report($"GUI scale: {Scales[i]}"), ElementBounds.Fixed(right, y, 0, 0));
    }

    /// <summary>Measured width of a labelled menu button (to place the icon button after it).</summary>
    private static double MenuButtonWidth(string text, ShowcaseViewContext context)
    {
        UixButtonMetrics m = UixButtonStyles.Metrics(UixButtonSize.Md, context.Theme);
        double textWidth = UixLabel.Measure(text, UixTextSize.Base, context.Theme.Typography.ButtonWeight, theme: context.Theme).Width;
        return Math.Ceiling(2 * m.PaddingX + textWidth + context.Theme.Spacing.Get(2) + UixMenuMetrics.IconSize);
    }

    private static void ReportMenu(Action<string> report, UixMenuActivation a)
    {
        string label = a.Item.Label;
        report(a.Item.Kind == UixMenuItemKind.Checkbox ? $"{label}: {(a.Checked ? "on" : "off")}" : $"Menu: {label}");
    }
}
