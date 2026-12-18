using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The survival handbook section of the Interfaces view (batch 6a, <see cref="UixHandbookLayout"/>): the overview (category nav with
/// the group gap, search, item category dropdown (<see cref="UixHandbookCategoryFilter"/>), result count, the themed <see cref="UixFlatList"/>, scrollbar, Back / Close Handbook) and a detail page
/// (vanilla rich text page in the well, Back / Overview / Close), composed by the REAL builders of <see cref="UixHandbookDialog"/>.
/// The list shows sample rows (in game each row is drawn by its handbook page); hover a row for the themed highlight. Buttons only
/// report the click. Mirrors the playground's handbook section.
/// </summary>
public sealed partial class InterfacesView
{
    /// <summary>The preview's list height (vanilla 500; shorter here so the section stays compact).</summary>
    private const float HandbookPreviewListHeight = 360f;

    private static readonly (string Name, UixIcon Icon)[] HandbookRows =
    {
        ("Copper ingot", UixIcon.Coin), ("Native copper nugget", UixIcon.Gem), ("Native copper ore (Granite)", UixIcon.Pickaxe),
        ("Copper pickaxe", UixIcon.Pickaxe), ("Copper hammer", UixIcon.Hammer), ("Copper chain helmet", UixIcon.Shield),
        ("Crafting Mechanic: Smelting", UixIcon.Star),
    };

    /// <summary>Sample item categories (in game: the creative inventory tabs of the handbook's item pages, sorted by name).</summary>
    private static readonly string[] HandbookCategoryCodes = { "general", "flora", "construction", "decorative", "items", "tools", "clothing" };

    private const string HandbookPageVtml = "<font size=\"20\">Flint knife</font>\nDurability: 70 / 70\nAttack power: 1.5 damage\nAttack tier: 1\n\n"
        + "<i>Useful for cutting tall grass</i>\n\n<strong>Created by</strong>\nKnapping: with flint in your active hand, look at the ground and "
        + "hold Shift + right mouse to place a knapping surface.\n\n<strong>Storable in</strong>\nGround, display containers, tool rack";

    private static double ComposeHandbookSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Survival handbook (UixHandbookLayout / UixFlatListLayout)", 0, y, width);
        y = t.Hint(composer, "Overview and detail page share one frame (no jump when switching). The category tabs move inside the window as a nav column (group gap after Tutorials), the Pause game switch sits under them; the list is the themed flat list (vanilla row geometry, rows drawn by the pages), the detail page stays vanilla rich text in the well.", 0, y, width);
        y = t.Hint(composer, "Item category dropdown next to the search: All categories + the creative inventory tabs of the item pages (sorted by name), narrows the tab + search filter on Everything and Blocks and Items (disabled on other tabs), remembered across sessions.", 0, y, width);
        y = t.Hint(composer, "Preview only: list height 360 (vanilla 500), sample rows, buttons report the click.", 0, y, width) + ShowcaseText.HeaderGap;
        y = t.Hint(composer, "EvenBetterHandbook skin (API v2): results in tiers (Tutorials, Title, Components, Text) with a non-clickable group header row (flatlist.group) between the groups; the search options icon sits inside the search field (trailing action, input.action; scope menu: Everything / Title / Components / Body, check on the current one); the index / build status is a muted line in the title bar (label.muted, right-aligned, ellipsized, updated in place) and the count slot reads n results (Loading… while the list is empty and the build runs).", 0, y, width) + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeHandbookOverview(composer, context, row);
        ComposeHandbookDetail(composer, context, row);
        ComposeEbhOverview(composer, context, row);
        return row.End();
    }

    /// <summary>Sample EvenBetterHandbook result groups (in game: <c>SearchGroups</c>, labels localized by EvenBetterHandbook).</summary>
    private static readonly (string Label, (string Name, UixIcon Icon)[] Rows)[] EbhGroups =
    {
        ("Tutorials", new[] { ("Smelting copper", UixIcon.Star) }),
        ("Title", new[] { ("Copper ingot", UixIcon.Coin), ("Copper pickaxe", UixIcon.Pickaxe) }),
        ("Components", new[] { ("Tin bronze ingot", UixIcon.Coin) }),
    };

    /// <summary>Sample EvenBetterHandbook search scopes (in game: <c>GetSearchScopes</c>).</summary>
    private static readonly string[] EbhScopes = { "Everything", "Title", "Components", "Body" };

    /// <summary>A sample EvenBetterHandbook build status line (in game: <c>GetStatus().Line</c> while it indexes).</summary>
    private const string EbhStatusLine = "Indexing pages… 3830 / 16689";

    /// <summary>
    /// The EvenBetterHandbook skin's overview with API v2 (<c>EbhHandbookDialog</c>), composed by the same builders: grouped rows with
    /// <see cref="UixFlatListGroupHeader"/> rows (not counted, not clickable), the item category dropdown, the search options icon inside the
    /// search field (<see cref="UixFieldActionMenu"/>) and the build status in the title bar (<see cref="UixThemedDialogTitleBar.StatusText"/>).
    /// </summary>
    private static void ComposeEbhOverview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixHandbookGeometry g = HandbookPreviewGeometry(theme);
        (double x, double y) = row.Place("EvenBetterHandbook overview (grouped results, search options, status in the title bar)", g.Width, g.Height);
        composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, g.Width, g.Height),
            L("Survival Handbook", "Survival Handbook"), g.Width, g.Height, System.Array.Empty<PreviewPart>(), context.ReportClick)
        {
            StatusText = EbhStatusLine,
        });
        var origin = new HandbookOrigin(x, y, "-preview-ebh", Clip: false);
        HandbookFrameContent frame = HandbookFrame(context, "EvenBetterHandbook overview");
        UixHandbookDialog.AddFrame(composer, g, origin, frame, theme);

        var pages = new List<IFlatListItem>();
        var names = new List<string?>();
        foreach ((string label, (string Name, UixIcon Icon)[] rows) in EbhGroups)
        {
            pages.Add(new UixFlatListGroupHeader(context.Capi, label));
            names.Add(null);
            foreach ((string name, UixIcon icon) in rows)
            {
                pages.Add(new ShowcaseHandbookRow(context.Capi, name, icon));
                names.Add(name);
            }
        }
        var options = new List<UixSelectOption> { new(UixHandbookDialog.AllCategoriesText()) };
        options.AddRange(UixHandbookCategoryFilter.Options(HandbookCategoryCodes,
            code => Lang.HasTranslation("tabname-" + code) ? Lang.Get("tabname-" + code) : code).Select(c => new UixSelectOption(c.Name)));
        var category = new HandbookCategoryContent(options, 0, i => context.ReportClick($"EvenBetterHandbook: item category {i} (preview only)"), true);
        UixMenuItem[] scopes = EbhScopes.Select((s, i) => UixMenuItem.Radio(s, UixEvenBetterHandbook.ScopeMenuGroup, i == 0)).ToArray();
        var searchOptions = new HandbookSearchOptionsContent(scopes,
            a => context.ReportClick($"EvenBetterHandbook: search scope {a.Item.Label} (preview only)"), L("ebh-searchoptions", "Search options"));
        UixHandbookDialog.AddOverviewContent(composer, context.Capi, g, origin, "copper", _ => { }, pages,
            i => context.ReportClick(i >= 0 && i < names.Count && names[i] is { } name ? $"EvenBetterHandbook: open {name} (preview only)" : "EvenBetterHandbook: header (not clickable)"),
            _ => { }, Report(context, "EvenBetterHandbook: Close Handbook"), theme, frame.OnBack, category, searchOptions: searchOptions);
    }

    private static GuiTab[] HandbookTabs() => new GuiTab[]
    {
        new HandbookTab { Name = L("handbook-category-tutorials", "Tutorials"), CategoryCode = "tutorial" },
        new HandbookTab { Name = L("handbook-category-everything", "Everything"), PaddingTop = 20 },
        new HandbookTab { Name = L("handbook-category-guide", "Guides"), CategoryCode = "guide" },
        new HandbookTab { Name = L("handbook-category-stack", "Blocks and Items"), CategoryCode = "stack" },
    };

    /// <summary>
    /// The preview geometry, measured like the real handbook (buttons and nav column grown to their labels at the drawn font, the
    /// Pause game switch shown).
    /// </summary>
    private static UixHandbookGeometry HandbookPreviewGeometry(UixTheme theme)
        => UixHandbookDialog.Geometry(theme, HandbookPreviewListHeight, HandbookTabs(), showPause: true);

    private static HandbookFrameContent HandbookFrame(ShowcaseViewContext context, string page)
    {
        GuiTab[] tabs = HandbookTabs();
        return new HandbookFrameContent(UixHandbookDialog.TabItems(tabs), 1, i => context.ReportClick($"Handbook ({page}): tab {tabs[i].Name} (preview only)"),
            true, true, on => context.ReportClick($"Handbook: Pause game {(on ? "on" : "off")} (preview only)"),
            Report(context, $"Handbook ({page}): Back"));
    }

    private static void ComposeHandbookOverview(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixHandbookGeometry g = HandbookPreviewGeometry(theme);
        (double x, double y) = row.Place("Overview (themed flat list; hover a row)", g.Width, g.Height);
        string title = L("Survival Handbook", "Survival Handbook");
        Frame(composer, context, x, y, title, g.Width, g.Height);
        var origin = new HandbookOrigin(x, y, "-preview-handbook", Clip: false);
        HandbookFrameContent frame = HandbookFrame(context, "overview");
        UixHandbookDialog.AddFrame(composer, g, origin, frame, theme);
        var pages = HandbookRows.Select(r => (IFlatListItem)new ShowcaseHandbookRow(context.Capi, r.Name, r.Icon)).ToList();
        IReadOnlyList<UixHandbookCategory> categories = UixHandbookCategoryFilter.Options(HandbookCategoryCodes,
            code => Lang.HasTranslation("tabname-" + code) ? Lang.Get("tabname-" + code) : code);
        var options = new List<UixSelectOption> { new(UixHandbookDialog.AllCategoriesText()) };
        options.AddRange(categories.Select(c => new UixSelectOption(c.Name)));
        var category = new HandbookCategoryContent(options, 0,
            i => context.ReportClick($"Handbook: item category {(i == 0 ? "all" : UixHandbookCategoryFilter.CodeAt(categories, i))} (preview only)"), true);
        UixHandbookDialog.AddOverviewContent(composer, context.Capi, g, origin, "copper", _ => { },
            pages, i => context.ReportClick($"Handbook: open {HandbookRows[i].Name} (preview only)"), _ => { },
            Report(context, "Handbook: Close Handbook"), theme, frame.OnBack, category);
    }

    private static void ComposeHandbookDetail(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixHandbookGeometry g = HandbookPreviewGeometry(theme);
        (double x, double y) = row.Place("Detail page (vanilla rich text page)", g.Width, g.Height);
        Frame(composer, context, x, y, L("Survival Handbook", "Survival Handbook"), g.Width, g.Height);
        var origin = new HandbookOrigin(x, y, "-preview-handbookpage", Clip: false);
        HandbookFrameContent frame = HandbookFrame(context, "detail");
        UixHandbookDialog.AddFrame(composer, g, origin, frame, theme);
        composer.AddUixPanel(origin.Bounds(g.PageWell), key: origin.Key(UixHandbookDialog.PageWellKey));
        // As a handbook text page composes: vanilla rich text (VTML) at the page bounds, 3 px down like vanilla's scroll origin.
        composer.AddRichtext(HandbookPageVtml, CairoFont.WhiteSmallText(), origin.Bounds(g.Page with { Y = g.Page.Y + 3f, Height = g.Page.Height - 3f }),
            origin.Key(UixHandbookDialog.RichtextKey));
        UixHandbookDialog.AddDetailContent(composer, g, origin, _ => { }, Report(context, "Handbook: Overview"), Report(context, "Handbook: Close"),
            frame.OnBack);
    }

    /// <summary>A sample handbook list row drawn like an item page row: icon at vanilla's item position, the name beside it.</summary>
    private sealed class ShowcaseHandbookRow : IFlatListItem
    {
        private readonly ICoreClientAPI capi;
        private readonly string name;
        private readonly UixIcon icon;
        private UixTextTexture? label;
        private UixIconTexture? glyph;

        public ShowcaseHandbookRow(ICoreClientAPI capi, string name, UixIcon icon)
        {
            this.capi = capi;
            this.name = name;
            this.icon = icon;
        }

        public bool Visible => true;

        public void RenderListEntryTo(ICoreClientAPI api, float dt, double x, double y, double cellWidth, double cellHeight)
        {
            UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
            float s = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            if (label is null)
            {
                label = new UixTextTexture(capi);
                label.Generate(name, UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight));
                glyph = new UixIconTexture(capi);
                glyph.Generate(icon, 22f);
            }
            // Vanilla item rows: 25 px item centred 10 px in, text 25 px right of it, both relative to the row y.
            float size = 25f * s;
            glyph!.RenderCentered((float)(x + 10f * s + size * 0.5f), (float)(y + size * 0.5f), theme.Colors.TextMuted, 60f);
            label.Render((float)(x + size + 25f * s), (float)(y + size * 0.5f - label.Height * 0.5f), theme.Colors.Text, 60f);
        }

        public void Dispose()
        {
            label?.Dispose();
            glyph?.Dispose();
            label = null;
            glyph = null;
        }
    }
}
