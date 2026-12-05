using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Sample = BetterUIX.Showcase.Views.InventoryView.SampleItem;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The creative inventory section of the Interfaces view (batch 7a, <see cref="UixCreativeInventoryLayout"/>): the category tabs inside
/// the window as a nav column (vanilla creativetabs.json order, group gaps before Flora / Items, tabs shrunk to fit the column), the
/// search field with the result count, the slot grid in its well with the scrollbar and the resize grip, composed by the REAL content
/// builder of <see cref="UixCreativeInventory"/>. Preview only: a 12 x 8 window over a client-only inventory, no clip (the showcase is a
/// scroll view itself), tabs / search only report. Mirrors the playground's creative inventory section.
/// </summary>
public sealed partial class InterfacesView
{
    /// <summary>The preview's grid size (vanilla 15 x 9; smaller so the section fits the view).</summary>
    private static readonly UixGridSize CreativePreviewSize = new(12, 8);

    /// <summary>Vanilla's creative tabs (config/creativetabs.json order; paddingTop 15 before Flora and Items).</summary>
    private static readonly (string Code, string Name, float Gap)[] CreativeTabs =
    {
        ("general", "Everything", 0f), ("flora", "Flora", 15f), ("terrain", "Terrain", 0f), ("decorative", "Decorative", 0f),
        ("clutter", "Clutter", 0f), ("construction", "Construction", 0f), ("mechanics", "Mechanics", 0f), ("aquatic", "Aquatic", 0f),
        ("items", "Items", 15f), ("liquids", "Liquids", 0f), ("tools", "Tools", 0f), ("clothing", "Clothing", 0f),
        ("creatures", "Creatures", 0f), ("meta", "Meta", 0f),
    };

    private static readonly string[] CreativeSampleCodes =
    {
        "game:pickaxe-copper", "game:axe-felling-copper", "game:shovel-copper", "game:hoe-copper", "game:saw-copper", "game:chisel-copper",
        "game:hammer-copper", "game:knife-generic-copper", "game:ingot-copper", "game:nugget-nativecopper", "game:metalbit-copper",
        "game:metalplate-copper", "game:stick", "game:flint", "game:firewood", "game:charcoal",
    };

    private static double ComposeCreativeInventorySection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Creative inventory (UixCreativeInventoryLayout)", 0, y, width);
        y = t.Hint(composer, "Category tabs inside the window (vanilla hangs them outside and spills tab 17+ into a second column): the nav shrinks its tabs to fit (min 24) and scrolls in game when mods add more. Search + result count above the grid; resizable in whole slots (drag the right / bottom edge or the corner in game).", 0, y, width);
        y = t.Hint(composer, "Preview only: 12 x 8 (vanilla 15 x 9), client-only items, tabs and search report.", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeCreativeInventoryPreview(composer, context, row);
        return row.End();
    }

    private static void ComposeCreativeInventoryPreview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        var tabs = CreativeTabs.Select(c => new UixTabItem(L("tabname-" + c.Code, c.Name), GapBefore: c.Gap)).ToArray();
        float navWidth = UixCreativeInventory.NavWidth(tabs, theme);
        UixCreativeInventoryGeometry g = UixCreativeInventoryLayout.Compute(CreativePreviewSize, navWidth, UixHandbookDialog.ControlHeight(theme));
        (double x, double y) = row.Place("Creative inventory (tabs inside, shrunk to fit)", g.Width, g.Height);
        Frame(composer, context, x, y, L("Creative Inventory", "Creative Inventory"), g.Width, g.Height);

        int slots = g.Columns * g.VisibleRows;
        DummyInventory inventory = Inventory(context.Capi, slots,
            Enumerable.Range(0, slots).Select(i => new Sample(i, CreativeSampleCodes[i % CreativeSampleCodes.Length], false, 1)).ToArray());
        var origin = new CreativeOrigin(x, y, "-preview-creative", Clip: false);
        var content = new CreativeContent(tabs, 0,
            i => context.ReportClick($"Creative inventory: tab {tabs[i].Label} (preview only)"),
            "",
            text => context.ReportClick($"Creative inventory: search \"{text}\" (preview only)"),
            inventory, _ => { }, _ => { }, $"{slots} results");
        UixCreativeInventory.AddContent(composer, context.Capi, g, origin, content, theme);
    }
}
