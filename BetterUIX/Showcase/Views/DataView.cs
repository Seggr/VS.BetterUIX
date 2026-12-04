using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The playground's Data view: a single-select player list (with a disabled row) and a multi-select mod
/// list, a settings-style config list with live controls, a sortable inventory table (zebra rows, badge and
/// durability-bar cells) and the colour picker and icon list picker. Interactions go to the status line.
/// </summary>
public sealed class DataView : IShowcaseView
{
    private const double SectionGap = 20;
    private const double ColumnGap = 16;

    private static readonly (string Title, string Sub, string Meta)[] Players =
    {
        ("Tyron", "Online · Copper Crossing", "42 ms"),
        ("Saraty", "Online · Resonance archive", "58 ms"),
        ("Elvas", "Away · 12 min", "—"),
        ("Radfast", "Offline · 3 days", ""),
    };

    private static readonly (string Name, UixIcon Icon)[] Mods =
    {
        ("BetterUIX", UixIcon.Palette),
        ("Primitive survival", UixIcon.Pickaxe),
        ("Carry capacity", UixIcon.Bookmark),
        ("Expanded foods", UixIcon.Apple),
    };

    private static readonly (string Item, string Type, int Qty, int Value, int Durability)[] Inventory =
    {
        ("Copper pickaxe", "Tool", 1, 18, 64),
        ("Flint knife", "Tool", 1, 2, 31),
        ("Bread", "Food", 12, 3, 100),
        ("Tin bronze ingot", "Material", 7, 21, 100),
        ("Fire clay", "Material", 48, 1, 100),
        ("Iron sword", "Weapon", 1, 75, 88),
        ("Cattail roots", "Food", 23, 1, 100),
        ("Recurve bow", "Weapon", 1, 40, 12),
        ("Gold nugget", "Material", 5, 30, 100),
    };

    public string Id => "data";

    public string Title => "Data";

    public UixIcon Icon => UixIcon.Table;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        double y = ComposeLists(composer, context, t, 0, width) + SectionGap;
        y = ComposeConfig(composer, context, t, y, width) + SectionGap;
        y = ComposeTable(composer, context, t, y, width) + SectionGap;
        ComposePickers(composer, context, t, y, width);
    }

    private static double ComposeLists(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "List / cell list", 0, y, width);
        y = t.Hint(composer, "Single select (left, one disabled row) and multi-select (right). Arrows, Enter, Space.", 0, y, width)
            + ShowcaseText.HintGap;
        double colW = (width - ColumnGap) / 2;

        UixListItem[] players = Players
            .Select((p, i) => new UixListItem(p.Title, p.Sub, UixIcon.User, p.Meta, Enabled: i != 3))
            .ToArray();
        composer.AddUixList(ElementBounds.Fixed(0, y, colW, 0), players, selected: new[] { 1 },
            onChanged: (i, _) => report($"Player: {Players[i].Title}"), key: "data-players");

        UixListItem[] mods = Mods
            .Select((m, i) => new UixListItem(m.Name, $"v{1 + i}.{i * 3}.0", m.Icon)
            {
                Badge = i < 2 ? "Enabled" : "Disabled",
                BadgeVariant = i < 2 ? UixBadgeVariant.Success : UixBadgeVariant.Outline,
            })
            .ToArray();
        composer.AddUixList(ElementBounds.Fixed(colW + ColumnGap, y, colW, 0), mods, multiple: true, selected: new[] { 0, 1 },
            onChanged: (i, on) =>
            {
                composer.GetUixList("data-mods").SetBadge(i, on ? "Enabled" : "Disabled", on ? UixBadgeVariant.Success : UixBadgeVariant.Outline);
                report($"Mod {Mods[i].Name}: {(on ? "enabled" : "disabled")}");
            }, key: "data-mods");

        return y + Math.Max(UixList.MeasureHeight(players, context.Theme), UixList.MeasureHeight(mods, context.Theme));
    }

    private static double ComposeConfig(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Config list", 0, y, width);
        y = t.Hint(composer, "Label and description left, control right, like the game's settings screens.", 0, y, width)
            + ShowcaseText.HintGap;

        float inputHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        float segmentHeight = UixNavigationStyles.SegmentHeight(theme) + 2f * UixNavigationStyles.TrackInset;
        var entries = new[]
        {
            UixConfigEntry.Section("Graphics"),
            UixConfigEntry.Row("View distance", "Chunks rendered around the player.", UixFormMetrics.SliderHeight),
            UixConfigEntry.Row("VSync", "Synchronise frames with the display.", UixFormMetrics.SwitchHeight),
            UixConfigEntry.Row("Max FPS", "0 = unlimited.", inputHeight),
            UixConfigEntry.Row("Shadow quality", "Higher is slower.", inputHeight),
            UixConfigEntry.Section("Interface"),
            UixConfigEntry.Row("GUI scale", "Matches the playground scale selector.", segmentHeight),
            UixConfigEntry.Row("Show block info", "HUD box for the block you look at.", UixFormMetrics.SwitchHeight),
        };
        double listWidth = Math.Min(width, 720);
        UixConfigListLayout layout = UixConfigList.Measure(entries, (float)listWidth, theme);
        composer.AddUixConfigList(ElementBounds.Fixed(0, y, listWidth, layout.Height), entries, key: "data-config");

        ElementBounds Place(int row, float w, float h)
        {
            (float x, float cy, float cw) = layout.Place(row, w, h);
            return ElementBounds.Fixed(x, y + cy, cw, h);
        }

        composer.AddUixSlider(64, 1024, 256, v => report($"View distance: {v:0}"),
            Place(1, layout.ControlWidth, UixFormMetrics.SliderHeight), step: 32, format: "{v}", valueLabelWidth: 40);
        composer.AddUixSwitch("", true, on => report($"VSync: {(on ? "on" : "off")}"),
            Place(2, UixFormMetrics.SwitchWidth, UixFormMetrics.SwitchHeight));
        composer.AddUixNumberInput(Place(3, 140, inputHeight), 144, v => report($"Max FPS: {v:0}"), 0, 360, 1);
        string[] shadows = { "Off", "Low", "Medium", "High", "Ultra" };
        composer.AddUixSelect(Place(4, 160, inputHeight), UixSelectOption.From(shadows), 2,
            i => report($"Shadow quality: {shadows[i]}"));
        string[] scales = { "1", "1.25", "1.5", "2" };
        composer.AddUixSegmented(scales, 2, i => report($"GUI scale: {scales[i]}"), Place(6, 200, segmentHeight));
        composer.AddUixSwitch("", true, on => report($"Show block info: {(on ? "on" : "off")}"),
            Place(7, UixFormMetrics.SwitchWidth, UixFormMetrics.SwitchHeight));
        return y + layout.Height;
    }

    private static double ComposeTable(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Sortable data table", 0, y, width);
        y = t.Hint(composer, "Header click or Enter: ascending, descending, unsorted. Click a row to select it.", 0, y, width)
            + ShowcaseText.HintGap;

        var columns = new[]
        {
            new UixTableColumn("Item", Flex: 2f, MinWidth: 140f),
            new UixTableColumn("Type", Width: 110f),
            new UixTableColumn("Qty", Width: 70f, Align: UixTableAlign.End),
            new UixTableColumn("Value", Width: 80f, Align: UixTableAlign.End),
            new UixTableColumn("Durability", Flex: 1.4f, MinWidth: 120f),
        };
        var rows = new List<IReadOnlyList<UixTableCell>>();
        foreach ((string item, string type, int qty, int value, int durability) in Inventory)
        {
            UixFeedbackTone tone = durability < 25 ? UixFeedbackTone.Danger : durability < 70 ? UixFeedbackTone.Warning : UixFeedbackTone.Success;
            rows.Add(new[]
            {
                UixTableCell.Of(item),
                UixTableCell.BadgeOf(type),
                UixTableCell.Number(qty),
                UixTableCell.Number(value),
                UixTableCell.ProgressOf(durability, tone),
            });
        }
        composer.AddUixTable(ElementBounds.Fixed(0, y, width, 0), columns, rows,
            onSorted: (col, dir) => report(col < 0 ? "Table: unsorted" : $"Sorted by {columns[col].Header} ({dir.ToString().ToLowerInvariant()})"),
            onRowSelected: r => report($"Row: {Inventory[r].Item}"),
            key: "data-table");
        return y + UixTable.MeasureHeight(rows.Count, context.Theme);
    }

    private static void ComposePickers(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Colour picker & icon list picker", 0, y, width);
        double colW = (width - ColumnGap) / 2;
        double right = colW + ColumnGap;

        double ly = t.Label(composer, "Colour picker", 0, y, colW);
        var start = UixColor.FromHex("#6366f1");
        var pickerBounds = ElementBounds.Fixed(0, ly, UixDataMetrics.PickerWidth, 0);
        composer.AddUixColorPicker(pickerBounds, start, color =>
        {
            string hex = color.ToHex();
            composer.GetUixLabel("data-color-out").Text = $"Value: {hex} (UixColor.ToHex format)";
            report($"Colour: {hex}");
        }, key: "data-color");
        ly += pickerBounds.fixedHeight + ShowcaseText.HintGap;
        composer.AddUixLabel($"Value: {start.ToHex()} (UixColor.ToHex format)", ElementBounds.Fixed(0, ly, colW, t.HintLine),
            UixTextSize.Sm, tone: UixLabelTone.Muted, key: "data-color-out");

        double ry = t.Label(composer, "Icon list picker", right, y, colW);
        composer.AddUixIconPicker(ElementBounds.Fixed(right, ry, Math.Min(colW, UixDataMetrics.IconPickerMaxWidth), 0), UixIcon.Pickaxe,
            icon => report($"Icon: {UixIconNames.Name(icon)}"), key: "data-icons");
    }
}
