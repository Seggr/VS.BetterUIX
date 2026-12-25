using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The batch 7c section of the Interfaces view: the castable vanilla control subclasses (G11 <see cref="UixToggleButton"/>, G12
/// <see cref="UixDropDown"/>, G13 <see cref="UixSliderControl"/>, REAL elements: click, open, drag), the generic JSON dialog renderer
/// (<see cref="UixJsonDialogs"/>) on the game's own dialog assets (teleporter manager, WorldEdit controls / move tool options / settings / tool
/// bar) with sample values, and the two-column spawner config (<see cref="UixSpawnerDialog"/>). Changes only report. Mirrors the playground's
/// section.
/// </summary>
public sealed partial class InterfacesView
{
    private static readonly string[] SampleCreatureCodes =
        { "game:wolf-eurasian-adult-male", "game:wolf-eurasian-adult-female", "game:fox-red-adult-male", "game:sheep-mouflon-adult-male", "game:chicken-rooster" };

    private static readonly string[] SampleCreatureNames = { "Wolf (male)", "Wolf (female)", "Fox (male)", "Mouflon ram", "Rooster" };

    private static double ComposeJsonDialogsSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "JSON dialogs, castable controls and spawner (UixJsonDialogLayout / UixSpawnerLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 7c: G11 toggle / icon buttons (toggle, toggle.on; vanilla icon codes), G12 dropdowns (dropdown, dropdown.menu, dropdown.option, dropdown.option.selected; single and multi select) and G13 sliders (slider.track, slider.fill, slider.value) are the vanilla element classes, so GetToggleButton / GetDropDown / GetSlider keep working. The generic JSON dialog (teleporter manager, WorldEdit) keeps vanilla's layout, size and element keys; the spawner config splits into two columns.", 0, y, width);
        y = t.Hint(composer, "JSON panels are built from the game's dialog assets with sample values; changes only report.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeCastableControls(composer, context, row);
        ComposeJsonPreview(composer, context, row, "dialog/tpmanager.json", "Teleporter manager (tpmanager.json)", TpSample);
        ComposeJsonPreview(composer, context, row, "dialog/worldedit-controls.json", "WorldEdit controls", WorldEditSample);
        ComposeJsonPreview(composer, context, row, "dialog/worldedit-tooloptions-move.json", "WorldEdit move tool options", WorldEditSample);
        ComposeJsonPreview(composer, context, row, "dialog/worldedit-settings.json", "WorldEdit settings (size x 0.75)", WorldEditSample);
        ComposeJsonPreview(composer, context, row, "dialog/worldedit-toolbar.json", "WorldEdit tool bar", WorldEditSample);
        ComposeSpawnerPreview(composer, context, row);
        return row.End();
    }

    // ---------- G11 / G12 / G13 ----------

    private static void ComposeCastableControls(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        const float w = 440;
        const float h = 232;
        (double x, double y) = row.Place($"Castable vanilla controls (G11 / G12 / G13, {w} x {h})", w, h);
        FrameWithoutTitle(composer, context, x, y, w, h);
        double cx = x + 10;
        double cy = y + 10;

        string[] icons = { "none", "move", "select", "paintbrush", "eraser", "floodfill" };
        ElementBounds[] toolBounds = icons.Select((_, i) => ElementBounds.Fixed(cx + i * 34, cy, 30, 30)).ToArray();
        composer.AddUixIconToggleButtons(icons, null, i => context.ReportClick($"Toggle group: {icons[i]} (GetToggleButton(\"showcase-g11-tools-{i}\"))"),
            toolBounds, "showcase-g11-tools");
        composer.ToggleButtonsSetValue("showcase-g11-tools", 3);
        composer.AddUixIconButton("undo", on => { if (on) context.ReportClick("Icon button: undo (momentary)"); }, ElementBounds.Fixed(cx + 230, cy, 30, 30),
            "showcase-g11-undo");
        composer.AddUixIconButton("redo", on => { if (on) context.ReportClick("Icon button: redo (momentary)"); }, ElementBounds.Fixed(cx + 264, cy, 30, 30),
            "showcase-g11-redo");
        composer.AddUixToggleButton("Snap", on => context.ReportClick($"Toggle button: Snap {(on ? "on" : "off")}"), ElementBounds.Fixed(cx + 306, cy, 104, 30),
            "showcase-g11-snap");

        cy += 44;
        composer.AddUixDropDown(new[] { "0", "1", "2", "3" }, new[] { "Fill", "Replace non-air", "Replace air", "Replace selected block" }, 1,
            (value, _) => context.ReportClick($"Dropdown: {value} (GetDropDown(\"showcase-g12-single\").SelectedValue)"), ElementBounds.Fixed(cx, cy, 200, 30),
            "showcase-g12-single");
        composer.AddUixMultiSelectDropDown(SampleCreatureCodes, SampleCreatureNames, 0,
            (value, on) => context.ReportClick($"Multi select: {value} {(on ? "on" : "off")} (SelectedValues)"), ElementBounds.Fixed(cx + 220, cy, 200, 30),
            "showcase-g12-multi");

        cy += 50;
        composer.AddUixSliderControl(v =>
        {
            context.ReportClick($"Slider: {v} (GetSlider(\"showcase-g13-time\").GetValue())");
            return true;
        }, ElementBounds.Fixed(cx, cy, 420, 30), "showcase-g13-time");
        composer.GetSlider("showcase-g13-time").SetValues(14, 0, 24, 1, " h");

        cy += 50;
        composer.AddUixSliderControl(v =>
        {
            context.ReportClick($"Slider: {v} (alarm above 80)");
            return true;
        }, ElementBounds.Fixed(cx, cy, 200, 22), "showcase-g13-alarm");
        composer.GetSlider("showcase-g13-alarm").SetValues(60, 0, 100, 5, "%");
        composer.GetSlider("showcase-g13-alarm").SetAlarmValue(80);
        composer.AddUixSliderControl(null, ElementBounds.Fixed(cx + 220, cy, 200, 22), "showcase-g13-disabled");
        composer.GetSlider("showcase-g13-disabled").SetValues(30, 0, 100, 1);
        composer.GetSlider("showcase-g13-disabled").Enabled = false;
    }

    // ---------- JSON dialogs ----------

    private static string TpSample(string code) => code switch
    {
        "name" => "Riverside outpost",
        "targetlocation" => "0||1||2||3\nCopper mine||Home base||Spawn||Village market\n1",
        _ => "",
    };

    private static string WorldEditSample(string code) => code switch
    {
        "tooltype" => "paintbrush",
        "flymode" => "1",
        "fphands" => "1",
        "pickingrange" => "100",
        "movespeed" => "2",
        "axislock" or "std.settingsAxisLock" => "0",
        "liquidselectable" or "ambientparticles" => "1",
        "serveroverloadprotection" => "1",
        "timeofday" => "14",
        "foglevel" => "40",
        "fogred" or "foggreen" or "fogblue" => "160",
        "cloudypos" => "128",
        "weatherpattern" => "cumulus",
        "windpattern" => "lightbreeze",
        "std.stepSize" => "1",
        "std.constrain" => "None",
        "std.moveToolOrigin" => "0",
        _ => "",
    };

    private static void ComposeJsonPreview(GuiComposer composer, ShowcaseViewContext context, Flow row, string asset, string caption,
        System.Func<string, string> sample)
    {
        var location = new AssetLocation(asset);
        JsonDialogSettings? settings;
        try
        {
            settings = context.Capi.Assets.Exists(location) ? context.Capi.Assets.Get<JsonDialogSettings>(location) : null;
        }
        catch (Exception ex)
        {
            row.Place($"{caption}: asset {asset} could not be read ({ex.Message})", 240, 0);
            return;
        }
        if (settings?.Rows is null)
        {
            row.Place($"{caption}: asset {asset} not found", 240, 0);
            return;
        }
        // OnSet fires once per field while composing (vanilla echoes the initial values too): report only real changes.
        var last = new Dictionary<string, string?>(StringComparer.Ordinal);
        settings.OnGet = code =>
        {
            string value = sample(code ?? "");
            last[code ?? ""] = value;
            return value;
        };
        settings.OnSet = (code, value) =>
        {
            string key = code ?? "";
            if (value is not null && last.TryGetValue(key, out string? before) && string.Equals(before, value, StringComparison.Ordinal))
            {
                return;
            }
            last[key] = value;
            context.ReportClick($"{settings.Code}: OnSet(\"{key}\", {(value is null ? "null" : "\"" + value + "\"")}) (preview only)");
        };
        UixTheme theme = context.Theme;
        UixJsonDialogs.JsonDialogPlan plan = UixJsonDialogs.Plan(settings, theme);
        (double x, double y) = row.Place($"{caption} ({plan.Geometry.CardWidth:0} x {plan.Geometry.CardHeight:0})", plan.Geometry.CardWidth,
            plan.Geometry.CardHeight);
        UixJsonDialogs.AddContent(composer, context.Capi, settings, plan, new ToolDialogOrigin(x, y, "-preview-" + settings.Code, Clip: false), theme);
    }

    // ---------- spawner ----------

    private static void ComposeSpawnerPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixSpawnerGeometry g = UixSpawnerDialog.Geometry(theme);
        (double x, double y) = row.Place($"Spawner config ({g.Width} x {g.Height}, two columns)", g.Width, g.Height);
        Frame(composer, context, x, y, "Spawner config", g.Width, g.Height);
        var o = new ToolDialogOrigin(x, y, "-preview-spawner", Clip: false);
        // No area handler here: the sample values below are applied while composing (in game vanilla highlights the area).
        var content = new SpawnerContent(SampleCreatureCodes, SampleCreatureNames, null,
            Report(context, "Spawner: Close"), Report(context, "Spawner: Save"));
        UixSpawnerDialog.AddContent(composer, g, o, content);
        string[] values = { "-8", "0", "-8", "8", "3", "8", "0.2", "1", "-10", "20", "24", "96", "24", "3", "0", "6", "0.25" };
        for (int i = 0; i < UixSpawnerDialog.NumberKeys.Length && i < values.Length; i++)
        {
            if (composer.GetElement(o.Key(UixSpawnerDialog.NumberKeys[i])) is UixNumberEditor editor)
            {
                editor.InitialText = values[i];
            }
        }
        composer.GetSwitch(o.Key(UixSpawnerDialog.RechargeModeKey)).On = true;
    }
}
