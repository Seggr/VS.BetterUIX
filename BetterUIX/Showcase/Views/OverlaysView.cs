using System;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The playground's Overlays view: buttons opening three modals (a settings form with selects and a
/// switch, a danger confirmation, long scrolling content), a static modal snapshot, and panel / section
/// containers. The playground's content popover ("Add waypoint") is not part of Batch C. Interactions are
/// reported in the status line.
/// </summary>
public sealed class OverlaysView : IShowcaseView
{
    private const double SectionGap = 20;
    private const double RowGap = 12;
    private const double ItemGap = 8;
    private const double ColumnGap = 16;

    private static readonly UixSelectOption[] Seasons = { new("Spring"), new("Summer"), new("Autumn"), new("Winter") };

    private static readonly UixSelectOption[] Biomes = new[]
    {
        "Temperate forest", "Boreal forest", "Tundra", "Taiga", "Grassland", "Savanna", "Desert", "Badlands",
        "Swamp", "Mangrove", "Jungle", "Steppe", "Alpine meadow", "Glacier",
    }.Select(b => new UixSelectOption(b)).ToArray();

    public string Id => "overlays";

    public string Title => "Overlays";

    public UixIcon Icon => UixIcon.PanelTop;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        double y = ComposeModals(composer, context, t, 0, width) + SectionGap;
        y = ComposeSnapshot(composer, context, t, y, width) + SectionGap;
        y = ComposePanels(composer, context, t, y, width) + SectionGap;
        ComposeScrollNote(composer, t, y, width);
    }

    private static double ComposeModals(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Modal", 0, y, width);
        double x = 0;
        foreach ((string text, UixButtonVariant variant, UixIcon? icon, Action open) in new (string, UixButtonVariant, UixIcon?, Action)[]
        {
            ("Open modal", UixButtonVariant.Primary, UixIcon.Layers, () => OpenSettings(context)),
            ("Confirm delete…", UixButtonVariant.Danger, UixIcon.Trash, () => OpenDelete(context)),
            ("Long content", UixButtonVariant.Secondary, null, () => OpenChangelog(context)),
        })
        {
            string label = text;
            composer.AddUixButton(text, () =>
            {
                report($"Modal: {label}");
                open();
                return true;
            }, ElementBounds.Fixed(x, y, 0, 0), variant, icon: icon);
            x += UixButton.MeasureWidth(text, icon, UixButtonSize.Md, theme) + ItemGap;
        }
        y += UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height + ItemGap;
        y = t.Hint(composer, "Drag the title bar to move. Esc, the x button or a click on the backdrop closes it.", 0, y, width);
        return t.Hint(composer, "Tab cycles inside the modal; the dialog underneath ignores the pointer and Escape.", 0, y, width);
    }

    private static void OpenSettings(ShowcaseViewContext context)
    {
        UixTheme theme = context.Theme;
        var t = new ShowcaseText(theme);
        double inputHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        const double bodyWidth = UixModalLayout.DefaultWidth - 2 * UixModalLayout.BodyPadding;
        double half = (bodyWidth - ColumnGap) / 2;
        double bodyHeight = 2 * (t.LabelLine + ShowcaseText.LabelGap + inputHeight + RowGap) + t.HintLine + RowGap + t.LabelLine + 4;
        UixModalDialog.Open(context.Capi, new UixModalOptions
        {
            Title = "World settings",
            Icon = UixIcon.Settings,
            BodyHeight = bodyHeight,
            ComposeBody = (composer, w) =>
            {
                double y = t.Label(composer, "World name", 0, 0, w);
                composer.AddUixTextInput(ElementBounds.Fixed(0, y, w, 0), "New World", key: "ov-ws-name");
                y += inputHeight + RowGap;
                t.Label(composer, "Season", 0, y, half);
                y = t.Label(composer, "Spawn biome", half + ColumnGap, y, half);
                composer.AddUixSelect(ElementBounds.Fixed(0, y, half, 0), Seasons, 1, i => context.ReportClick($"Season: {Seasons[i].Label}"));
                composer.AddUixSelect(ElementBounds.Fixed(half + ColumnGap, y, half, 0), Biomes, 0, i => context.ReportClick($"Biome: {Biomes[i].Label}"));
                y += inputHeight + ItemGap;
                y = t.Hint(composer, "Select lists layer above the modal; the biome list scrolls (280px).", 0, y, w) + RowGap;
                composer.AddUixSwitch("Temporal storms", true, v => context.ReportClick($"Temporal storms = {(v ? "on" : "off")}"),
                    ElementBounds.Fixed(0, y, 0, 0));
            },
            FocusKey = "ov-ws-name-editor",
            Actions = new[]
            {
                new UixModalAction("Cancel", UixButtonVariant.Ghost),
                new UixModalAction("Save", OnClick: () => { context.ReportClick("World settings: Save"); return true; }),
            },
            OnClosed = reason =>
            {
                context.ReportClick($"World settings closed ({reason})");
                if (reason is UixModalCloseReason.Action or UixModalCloseReason.CloseButton)
                {
                    UixToasts.Show(context.Capi, UixFeedbackTone.Info, "Settings dialog closed", lifeSeconds: 2.5f);
                }
            },
        });
    }

    private static void OpenDelete(ShowcaseViewContext context)
    {
        UixModalDialog.Open(context.Capi, new UixModalOptions
        {
            Title = "Delete world?",
            Icon = UixIcon.AlertTriangle,
            Width = 420,
            Body = "\"New World\" and all of its chunks will be permanently deleted. This cannot be undone.",
            Actions = new[]
            {
                new UixModalAction("Cancel", UixButtonVariant.Ghost),
                new UixModalAction("Delete", UixButtonVariant.Danger, UixIcon.Trash, () =>
                {
                    context.ReportClick("Delete world: Delete");
                    return true;
                }),
            },
            OnClosed = reason => context.ReportClick($"Delete world closed ({reason})"),
        });
    }

    private static void OpenChangelog(ShowcaseViewContext context)
    {
        string body = string.Join("\n\n", Enumerable.Range(1, 14).Select(i =>
            $"Entry {i}: long modal content scrolls inside the body while the title bar and footer stay put."));
        UixModalDialog.Open(context.Capi, new UixModalOptions
        {
            Title = "Changelog",
            Icon = UixIcon.File,
            Body = body,
            MaxBodyHeight = 260,
            Actions = new[] { new UixModalAction("Close", UixButtonVariant.Secondary) },
            OnClosed = reason => context.ReportClick($"Changelog closed ({reason})"),
        });
    }

    private static double ComposeSnapshot(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Modal (static snapshot)", 0, y, width);
        var options = new UixModalOptions
        {
            Title = "Static snapshot",
            Icon = UixIcon.Layers,
            Body = "The modal surface is the card style at elevation 4 with a title bar (drag handle, title in text-lg heading "
                + "weight, ghost sm close button) and a right-aligned footer.",
            Actions = new[] { new UixModalAction("Cancel", UixButtonVariant.Ghost), new UixModalAction("Confirm") },
        };
        double modalWidth = UixModalLayout.Width((float)options.Width, (float)width);
        UixModalParts parts = UixModalContent.Compose(composer, (width - modalWidth) / 2, y, width, options, null, interactive: false, keyPrefix: "ov-static");
        return y + parts.Height;
    }

    private static double ComposePanels(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        y = t.Header(composer, "Panel / section", 0, y, width);
        double colW = (width - ColumnGap) / 2;
        const double pad = UixPanel.DefaultPadding;
        (string Label, string Value)[] rows = { ("Seed", "1283764"), ("Calendar", "Spring, day 4"), ("Players", "3 online") };
        double rowHeight = t.LabelLine + 4;
        double contentA = rows.Length * rowHeight;

        const string title = "World info";
        const string description = "A flat grouped region inside a card: no shadow, radius md.";
        double heightA = UixPanel.MeasureHeight(colW, title, description, contentA, theme);
        double topA = UixPanel.MeasureContentTop(colW, title, description, theme);

        const string note = "Panels without a header are plain grouped wells for related controls.";
        double noteHeight = Math.Ceiling(UixLabel.Measure(note, UixTextSize.Sm, null, colW - 2 * pad, theme).Height);
        double contentB = noteHeight + RowGap + t.LabelLine + 4;
        double heightB = UixPanel.MeasureHeight(colW, null, null, contentB, theme);
        double height = Math.Max(heightA, heightB);

        composer.AddUixPanel(ElementBounds.Fixed(0, y, colW, height), title, description);
        double ry = y + topA;
        foreach ((string label, string value) in rows)
        {
            composer.AddUixLabel(label, ElementBounds.Fixed(pad, ry, colW / 2 - pad, t.LabelLine), UixTextSize.Sm, tone: UixLabelTone.Muted);
            composer.AddUixLabel(value, ElementBounds.Fixed(colW / 2, ry, colW / 2 - pad, t.LabelLine), UixTextSize.Sm, UixFontWeight.Medium);
            ry += rowHeight;
        }

        double bx = colW + ColumnGap;
        composer.AddUixPanel(ElementBounds.Fixed(bx, y, colW, height));
        composer.AddUixLabel(note, ElementBounds.Fixed(bx + pad, y + pad, colW - 2 * pad, 0), UixTextSize.Sm, tone: UixLabelTone.Muted);
        composer.AddUixSwitch("Show coordinates", true, v => context.ReportClick($"Show coordinates = {(v ? "on" : "off")}"),
            ElementBounds.Fixed(bx + pad, y + pad + noteHeight + RowGap, 0, 0));
        return y + height;
    }

    private static void ComposeScrollNote(GuiComposer composer, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Scroll container", 0, y, width);
        y = t.Hint(composer, "This content area is a scroll view: wheel, drag the thumb or click the track.", 0, y, width);
        y = t.Hint(composer, "Tab scrolls a focused field into view; text fields clip to the viewport.", 0, y, width);
        t.Hint(composer, "\"Long content\" scrolls inside a modal body; long select lists scroll too.", 0, y, width);
    }
}
