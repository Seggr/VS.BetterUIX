using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Sample = BetterUIX.Showcase.Views.InventoryView.SampleItem;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The creative / admin tool dialogs section of the Interfaces view (batch 7b, <see cref="UixCreativeToolDialogLayout"/>): command,
/// conditional and ticker block editors, the loot and stack randomizers, the dungeon tile constraint, the macro editor and the WorldEdit
/// scroll tool mode / file confirmation, composed by the REAL content builders of <see cref="UixCreativeToolDialogs"/>. Preview only: sample
/// values, no clip (the text areas do not scroll here), buttons report. Mirrors the playground's section.
/// </summary>
public sealed partial class InterfacesView
{
    private const string SampleCommands = "/time set day\n/weather set clear\n/announce The arena opens in 5 minutes!\n/tp p[name=Lisbeth] 512040 121 511960";

    private static readonly string[] SampleLootCodes = { "game:ingot-copper", "game:nugget-nativecopper", "game:gear-rusty", "game:bread-spelt-perfect",
        "game:torch-basic-lit-up", "game:flint", "game:bone" };

    private static readonly string[] SampleLootChances = { "30", "25", "5", "15", "10", "7", "0", "", "", "" };

    private static double ComposeCreativeToolsSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Creative tool dialogs (UixCreativeToolDialogLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 7b: command / conditional / ticker block editors (vanilla widths 700 / 600 / 400; the switches stay the vanilla element, restyled; the conditional block's syntax status sits in a status.ok / status.error well and its latching help is a hint.info icon), the loot / block randomizer (a chance field under each slot), the stack randomizer, the dungeon tile constraint (a field vanilla disables stays disabled), the macro editor (vanilla's hotkey capture text in a hotkey.well) and, with VSCreativeMod, the WorldEdit scroll tool mode and file confirmation.", 0, y, width);
        y = t.Hint(composer, "Preview only: sample values, the text areas do not scroll here, buttons report.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeCommandEditorPreview(composer, context, row, conditional: false);
        ComposeCommandEditorPreview(composer, context, row, conditional: true);
        ComposeTickerPreview(composer, context, row);
        ComposeLootPreview(composer, context, row);
        ComposeStackPreview(composer, context, row);
        ComposeTilePreview(composer, context, row);
        ComposeMacroPreview(composer, context, row);
        ComposeScrollToolPreview(composer, context, row);
        ComposeAcceptFilePreview(composer, context, row);
        return row.End();
    }

    private static void ComposeCommandEditorPreview(GuiComposer composer, ShowcaseViewContext context, Flow row, bool conditional)
    {
        UixTheme theme = context.Theme;
        UixCommandEditorGeometry g = UixCreativeToolDialogs.CommandEditorGeometry(conditional, theme);
        string what = conditional ? "Conditional block" : "Command block";
        (double x, double y) = row.Place($"{what} ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, what, g.Width, g.Height);
        var content = new CommandEditorContent(conditional, conditional ? "e[type=wolf-eurasian*,range=16,alive=true]" : SampleCommands, !conditional,
            conditional ? "Ok" : "", null, Report(context, $"{what}: Copy to clipboard"), Report(context, $"{what}: Cancel"), Report(context, $"{what}: Save"));
        UixCreativeToolDialogs.AddCommandEditorContent(composer, context.Capi, g,
            new ToolDialogOrigin(x, y, conditional ? "-preview-conditional" : "-preview-command", Clip: false), content, theme);
    }

    private static void ComposeTickerPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTickerGeometry g = UixCreativeToolDialogs.TickerGeometry(context.Theme);
        (double x, double y) = row.Place($"Ticker block ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, "Ticker Block", g.Width, g.Height);
        UixCreativeToolDialogs.AddTickerContent(composer, g, new ToolDialogOrigin(x, y, "-preview-ticker", Clip: false), "2000", true,
            Report(context, "Ticker: Cancel"), Report(context, "Ticker: Save"));
    }

    private static void ComposeLootPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixLootRandomizerGeometry g = UixCreativeToolDialogs.LootGeometry(theme);
        (double x, double y) = row.Place($"Loot / block randomizer ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, "Item Loot Randomizer", g.Width, g.Height);
        DummyInventory inventory = Inventory(context.Capi, UixCreativeToolDialogLayout.LootSlotCount,
            SampleLootCodes.Select((code, i) => new Sample(i, code, code.Contains("torch"), i % 3 + 1)).ToArray());
        int total = SampleLootChances.Sum(c => int.TryParse(c, out int v) ? v : 0);
        UixCreativeToolDialogs.AddLootContent(composer, g, new ToolDialogOrigin(x, y, "-preview-loot", Clip: false), inventory, _ => { }, SampleLootChances,
            _ => null, $"Total chance: {total}%", Report(context, "Loot randomizer: Close"), Report(context, "Loot randomizer: Save"), theme);
    }

    private static void ComposeStackPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixStackRandomizerGeometry g = UixCreativeToolDialogs.StackGeometry(context.Theme);
        (double x, double y) = row.Place($"Stack randomizer ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, "Item Stack Randomizer", g.Width, g.Height);
        UixCreativeToolDialogs.AddStackContent(composer, g, new ToolDialogOrigin(x, y, "-preview-stack", Clip: false), "35",
            Report(context, "Stack randomizer: Close"), Report(context, "Stack randomizer: Save"));
    }

    private static void ComposeTilePreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTiledDungeonGeometry g = UixCreativeToolDialogs.TiledDungeonGeometry(context.Theme);
        (double x, double y) = row.Place($"Dungeon tile constraint ({g.Width} x {g.Height}, Target disabled)", g.Width, g.Height);
        Frame(composer, context, x, y, "Dungeon Tile Constraint", g.Width, g.Height);
        UixCreativeToolDialogs.AddTiledDungeonContent(composer, context.Capi, g, new ToolDialogOrigin(x, y, "-preview-tile", Clip: false), "corridor-north",
            true, "", false, Report(context, "Tile constraint: Close"), Report(context, "Tile constraint: Save"));
    }

    private static void ComposeMacroPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixMacroEditorGeometry g = UixCreativeToolDialogs.MacroGeometry(theme);
        (double x, double y) = row.Place($"Macro editor ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Macro Editor", "Macro Editor"), g.Width, g.Height);
        var items = Enumerable.Range(0, UixCreativeToolDialogLayout.MacroColumns * UixCreativeToolDialogLayout.MacroRows)
            .Select(i => i < 3 ? new SkillItem { Name = new[] { "Morning setup", "Clear weather", "Build mode" }[i] } : new SkillItem())
            .ToList();
        var content = new MacroEditorContent(items, 0, "Morning setup", "CTRL + M", "/time set morning\n/weather setprecip 0\n/gamemode survival",
            i => context.ReportClick($"Macro editor: slot {i + 1} (preview only)"), Report(context, "Macro editor: Delete"), Report(context, "Macro editor: Save"));
        UixCreativeToolDialogs.AddMacroEditorContent(composer, context.Capi, g, new ToolDialogOrigin(x, y, "-preview-macro", Clip: false), content, theme);
    }

    private static void ComposeScrollToolPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        List<SkillItem> modes = new[] { "Move", "MoveNear", "MoveFar", "Rotate", "Flip" }.Select(n => new SkillItem { Name = n }).ToList();
        UixScrollToolModeGeometry g = UixCreativeToolDialogs.ScrollToolGeometry(modes, theme);
        (double x, double y) = row.Place($"WorldEdit scroll tool mode ({g.Width} x {g.Height}, no title bar)", g.Width, g.Height);
        FrameWithoutTitle(composer, context, x, y, g.Width, g.Height);
        UixCreativeToolDialogs.AddScrollToolContent(composer, context.Capi, g, new ToolDialogOrigin(x, y, "-preview-scrolltool", Clip: false), modes,
            i => context.ReportClick($"WorldEdit scroll tool mode: {modes[i].Name} (preview only)"), null, "MoveNear", theme);
    }

    private static void ComposeAcceptFilePreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        const string text = "The server wants to send you the schematic file 'castle-gate.json' (12 KB). Accept it into your WorldEdit folder?";
        UixConfirmAcceptFileGeometry g = UixCreativeToolDialogs.ConfirmAcceptFileGeometry(text, context.Theme);
        (double x, double y) = row.Place($"WorldEdit file confirmation ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Please Confirm", "Please Confirm"), g.Width, g.Height);
        UixCreativeToolDialogs.AddConfirmAcceptFileContent(composer, g, new ToolDialogOrigin(x, y, "-preview-acceptfile", Clip: false), text,
            Report(context, "File confirmation: Ignore all files"), Report(context, "File confirmation: Accept next 10 files"),
            Report(context, "File confirmation: Accept file"));
    }
}
