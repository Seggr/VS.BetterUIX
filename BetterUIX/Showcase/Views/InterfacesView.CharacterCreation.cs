using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The character creation section of the Interfaces view (batch 6b, <see cref="UixCharacterCreationLayout"/>): the skin tab (part
/// columns with colour swatches and arrow pickers, the model well, Show dressed, Randomize / Last selection / Confirm Skin), the
/// class tab (arrows around the class name, counter, VTML description with the trait colours mapped to the theme) and the compact
/// barber (cost badges on changed parts, cost line), composed by the REAL builders of <see cref="UixCharacterCreationDialog"/>.
/// Sample parts (in game they come from the player's skinnable parts); the model wells stay empty (vanilla renders the player
/// there). Buttons and pickers only report. Mirrors the playground's character creation section.
/// </summary>
public sealed partial class InterfacesView
{
    private static readonly (string Name, string Hex)[] SkinTones =
    {
        ("Glacial blue", "#a9c6d8"), ("Turquoise", "#6fb3b0"), ("Sky blue", "#8fb6db"), ("Coral teal", "#5f9e98"), ("Pale violet", "#b9a7cf"),
        ("Taro", "#a493b5"), ("Wisteria", "#9d8cc2"), ("Twilight", "#6e6a92"), ("Lily white", "#e8e3dc"), ("Alabaster", "#e6dccb"),
        ("Amber", "#c79a62"), ("Bronze", "#9a6c43"), ("Snow", "#f1f1f1"), ("Cloud", "#c9ccd1"), ("Gravel", "#8b8c8f"), ("Charcoal", "#4a4a4f"),
        ("Pale sage", "#b7c4a7"), ("Celadon", "#9dbf9f"), ("Olivine", "#8a9a5b"), ("Pine needle", "#4e6b4a"),
    };

    private static readonly (string Name, string Hex)[] EyeColors =
    {
        ("Acid green", "#a8d32a"), ("Aquamarine", "#6fe0c8"), ("Azure", "#2f7fe0"), ("Bitter lemon", "#d8e030"), ("Cadmium orange", "#e8862a"),
        ("Citron", "#c8c23a"), ("Dark green", "#2a5a2a"), ("Forest green", "#2f7a3a"), ("Goldenrod", "#d8a530"), ("Jade", "#3aa877"),
        ("Lavender", "#b6a0e0"), ("Malachite", "#1f9e6a"), ("Mantis", "#6fbf5a"), ("Midnight", "#2a2f5a"), ("Phthalo blue", "#1a2f8a"),
        ("Purple", "#7a3aa8"), ("Sand", "#c8b088"), ("Sapphire", "#2a4fa8"),
    };

    private static readonly (string Name, string Hex)[] HairColors =
    {
        ("Light gray", "#c8c8c8"), ("Silver chalice", "#aaa9ad"), ("Slate gray", "#708090"), ("Eerie black", "#1b1b1b"), ("Moss green", "#8a9a5b"),
        ("Sea green", "#2e8b57"), ("Steel blue", "#4682b4"), ("Indigo dye", "#00416a"), ("Palatinate purple", "#682860"), ("Wheat", "#f5deb3"),
        ("Ecru", "#c2b280"), ("Harvest gold", "#da9100"), ("Cordovan", "#893f45"), ("Russet", "#80461b"), ("Liver", "#674c47"),
        ("Dark lava", "#483c32"), ("Gunmetal", "#2a3439"), ("Pine green", "#01796f"),
    };

    /// <summary>Picker parts: code, label, options, selected option, column break after it, barber price.</summary>
    private static readonly (string Code, string Label, string[] Options, int Selected, bool Break, int Price)[] PickerParts =
    {
        ("underwear", "Underwear", new[] { "Two-piece", "Leotard", "Breeches" }, 2, false, 0),
        ("voicetype", "Voice Type", new[] { "Alto flute", "Harmonica", "Oboe", "Clarinet", "Accordion", "Trumpet", "Sax", "Tuba" }, 2, false, 0),
        ("voicepitch", "Voice pitch", new[] { "Very low", "Low", "Medium", "High", "Very high" }, 2, true, 0),
        ("hairbase", "Hair type", new[] { "Bald", "Combed", "Layered", "Long flowing", "Short", "Short, parted", "Tonsure" }, 3, false, 4),
        ("hairextra", "Hair extra", new[] { "None", "Back bun", "Braided up", "Neat braid", "Ponytail", "Side braids", "Top knot" }, 3, false, 2),
        ("facialexpression", "Facial expression", new[] { "Neutral", "Kind", "Grin", "Serious", "Tired", "Smirk" }, 0, false, 0),
        ("mustache", "Mustache", new[] { "None", "Pencil", "Sheriff", "Horseshoe", "Neat walrus", "Whisk broom" }, 0, false, 2),
        ("beard", "Beard", new[] { "None", "Stubble", "Goatee", "Chin curtain", "Short box", "Trimmed full" }, 0, false, 3),
    };

    private const string HunterDescriptionVtml = "<font color=\"#99c9f9\"><i>Loose the arrow, kill the beast. Take it home to your dying child.</i></font>"
        + "<br><br>Hunters are ranged specialists that excel in the wild forests, plains, and mountains. They struggle in the confined tunnels "
        + "of the underground.<br><br><strong>Traits</strong><br>"
        + "<font color=\"#84ff84\">• Focused </font> <font opacity=\"0.6\">(+20% ranged damage, +30% ranged accuracy)</font><br>"
        + "<font color=\"#84ff84\">• Resourceful </font> <font opacity=\"0.6\">(+10% animal loot)</font><br>"
        + "<font color=\"#84ff84\">• Fleetfooted </font> <font opacity=\"0.6\">(+10% walk speed)</font><br>"
        + "<font color=\"#ff8484\">• Farsighted </font> <font opacity=\"0.6\">(-15% melee damage)</font><br>"
        + "<font color=\"#ff8484\">• Claustrophobic </font> <font opacity=\"0.6\">(-15% ore drop rate, -10% mining speed)</font>";

    private static double ComposeCharacterCreationSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Character creation and barber (UixCharacterCreationLayout)", 0, y, width);
        y = t.Hint(composer, "Batch 6b: the Skin & Voice / Class tabs move inside the window (the title follows the tab). Colour parts are swatch grids (hover for the colour name), dropdown parts are arrow pickers (the select opens the full list), the class tab has arrows around the class name and the vanilla VTML description with the trait colours mapped to success / danger and the quote to the focus ring. The barber is compact: one part column, a cost badge on each changed part, the vanilla cost line.", 0, y, width);
        y = t.Hint(composer, "Preview only: sample parts, the model wells stay empty (vanilla renders the player there in game), clicks report.", 0, y, width)
            + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeCreateSkin(composer, context, row);
        ComposeCreateClass(composer, context, row);
        ComposeBarber(composer, context, row);
        return row.End();
    }

    private static List<SkinPartModel> SampleParts(bool barber)
    {
        static SkinPartModel Swatch(string code, string label, (string Name, string Hex)[] colors, int selected, bool brk) => new()
        {
            Code = code, Label = label, Swatches = true, Codes = colors.Select(c => c.Name).ToArray(), Names = colors.Select(c => c.Name).ToArray(),
            Colors = colors.Select(c => UixColor.FromHex(c.Hex)).ToArray(), Selected = selected, ColumnBreak = brk,
        };
        SkinPartModel Picker((string Code, string Label, string[] Options, int Selected, bool Break, int Price) p) => new()
        {
            Code = p.Code, Label = p.Label, Swatches = false, Codes = p.Options, Names = p.Options, Selected = p.Selected, ColumnBreak = p.Break,
            Description = p.Code == "voicetype" ? "The instrument your character's voice sounds like" : null,
            Price = barber ? p.Price : 0,
            // Barber sample: hair type and beard were changed (badge shown), the rest is as the player came in.
            Original = barber ? p.Options[p.Code is "hairbase" or "beard" ? (p.Selected + 1) % p.Options.Length : p.Selected] : null,
        };

        if (barber)
        {
            return PickerParts.Where(p => p.Code is "hairbase" or "hairextra" or "mustache" or "beard")
                .Select(p => p.Code == "beard" ? p with { Selected = 2 } : p).Select(Picker).ToList();
        }
        var parts = new List<SkinPartModel> { Swatch("baseskin", "Skin tone", SkinTones, 2, false), Swatch("eyecolor", "Eye color", EyeColors, 9, false) };
        parts.AddRange(PickerParts.Select(Picker));
        parts.Add(Swatch("haircolor", "Hair Color", HairColors, 13, false));
        return parts;
    }

    private static SkinContent SampleSkinContent(ShowcaseViewContext context, string window, List<SkinPartModel> parts, bool barber)
        => new(parts,
            (part, index) => context.ReportClick($"{window}: {part.Label} = {part.Names.ElementAtOrDefault(index)} (preview only)"),
            false,
            on => context.ReportClick($"{window}: Show dressed {(on ? "on" : "off")} (preview only)"),
            Report(context, $"{window}: Confirm Skin"),
            barber ? null : Report(context, $"{window}: Randomize"),
            barber ? null : Report(context, $"{window}: Last selection"),
            barber ? Report(context, $"{window}: Cancel") : null);

    private static void AddPreviewCaption(GuiComposer composer, double x, double y, UixRect well, string text, string key)
    {
        float line = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Xs));
        composer.AddUixLabel(text, ElementBounds.Fixed(x + well.X + 8, y + well.Y + (well.Height - line) * 0.5, well.Width - 16, line), UixTextSize.Xs, null,
            UixLabelTone.Muted, key: key);
    }

    private static UixCharacterCreationGeometry CreateGeometry(UixTheme theme, List<SkinPartModel> parts)
        => UixCharacterCreationLayout.Create(parts.Select(p => p.Row).ToArray(), UixCharacterCreationDialog.ControlHeight(theme),
            UixCharacterCreationDialog.LabelHeight(theme), UixCharacterCreationDialog.TabStripHeight(theme), UixCharacterCreationDialog.LabelWidths(theme));

    private static void AddCreateTabs(GuiComposer composer, ShowcaseViewContext context, double x, double y, UixCharacterCreationGeometry g, int selected,
        string suffix)
    {
        var items = new[] { new UixTabItem(L("tab-skinandvoice", "Skin & Voice")), new UixTabItem(L("tab-charclass", "Class")) };
        composer.AddUixTabs(items, selected, i => context.ReportClick($"Create character: tab {items[i].Label} (preview only)"),
            ElementBounds.Fixed(x + g.Tabs.X, y + g.Tabs.Y, g.Tabs.Width, g.Tabs.Height), UixTabsVariant.Underline, key: "iface-charcreate-tabs" + suffix);
    }

    private static void ComposeCreateSkin(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        List<SkinPartModel> parts = SampleParts(barber: false);
        UixCharacterCreationGeometry g = CreateGeometry(theme, parts);
        (double x, double y) = row.Place($"Create character: Skin & Voice ({g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Customize Skin", "Customize Skin"), g.Width, g.Height);
        const string suffix = "-preview-charskin";
        AddCreateTabs(composer, context, x, y, g, 0, suffix);
        UixCharacterCreationDialog.AddSkinTab(composer, context.Capi, g, new CharacterOrigin(x, y, suffix, Clip: false),
            SampleSkinContent(context, "Create character", parts, barber: false), theme);
        AddPreviewCaption(composer, x, y, g.Preview, "Player model (rendered by vanilla)", "iface-charskin-caption");
    }

    private static void ComposeCreateClass(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixCharacterCreationGeometry g = CreateGeometry(theme, SampleParts(barber: false));
        (double x, double y) = row.Place("Create character: Class (same frame)", g.Width, g.Height);
        Frame(composer, context, x, y, L("Select character class", "Select character class"), g.Width, g.Height);
        const string suffix = "-preview-charclass";
        var origin = new CharacterOrigin(x, y, suffix, Clip: false);
        AddCreateTabs(composer, context, x, y, g, 1, suffix);
        var content = new ClassContent(Report(context, "Create character: previous class"), Report(context, "Create character: next class"),
            Report(context, "Create character: Confirm Class"), UixCharacterCreationLayout.ClassCounter(1, 6));
        // In game vanilla's changeClass writes name and description; here the sample, recoloured like the dialog does it.
        UixCharacterCreationDialog.AddClassTab(composer, context.Capi, g, origin, content, theme, L("characterclass-hunter", "Hunter"),
            HunterDescriptionVtml);
        AddPreviewCaption(composer, x, y, g.ClassPreview, "Dressed model (class outfit)", "iface-charclass-caption");
        if (composer.GetElement(origin.Key(UixCharacterCreationDialog.CharacterDescKey)) is GuiElementRichtext rich)
        {
            UixCharacterCreationDialog.RecolourComponents(rich, theme);
        }
    }

    private static void ComposeBarber(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        List<SkinPartModel> parts = SampleParts(barber: true);
        string note = UixCharacterCreationDialog.BarberNote();
        UixBarberGeometry g = UixCharacterCreationLayout.Barber(parts.Select(p => p.Row).ToArray(), UixCharacterCreationDialog.ControlHeight(theme),
            UixCharacterCreationDialog.LabelHeight(theme), UixCharacterCreationDialog.NoteHeight(note, theme),
            UixCharacterCreationDialog.LabelWidths(theme));
        (double x, double y) = row.Place($"Barber (compact, {g.Width} x {g.Height})", g.Width, g.Height);
        Frame(composer, context, x, y, L("Customize Skin", "Customize Skin"), g.Width, g.Height);
        int cost = parts.Sum(p => UixCharacterCreationLayout.PartCost(p.Original, p.Codes[p.Selected], p.Price));
        string costText = Lang.HasTranslation("cost-gear-amount") ? Lang.Get("cost-gear-amount", cost) : $"Cost: {cost} gears";
        UixCharacterCreationDialog.AddBarber(composer, context.Capi, g, new CharacterOrigin(x, y, "-preview-barber", Clip: false),
            SampleSkinContent(context, "Barber", parts, barber: true), costText, note, theme);
        AddPreviewCaption(composer, x, y, g.Preview, "Player model (rendered by vanilla)", "iface-barber-caption");
    }
}
