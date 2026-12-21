using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// Create New World (vanilla <see cref="GuiScreenSingleplayerNewWorld"/>, a cached screen) in the Worlds window: World Name + random name
/// (vanilla's dice), World Seed (new, decision 1: the same value as Customize's seed, vanilla's <c>wcu.Seed</c>), "Select A Playstyle"
/// with the playstyles as cards (decision 7; vanilla's cells with BetterMods' names / tags / descriptions; the selected one marks
/// "Customized"; hover shows vanilla's settings summary, <c>WorldConfig.ToRichText</c> with BetterMods' note); footer Customize,
/// Create World. Clicks are vanilla's <c>OnClickCellLeft</c> (BetterMods refuses unusable presets and applies preset heights);
/// Create asks first for unusual world heights (vanilla's texts, in-window) and runs vanilla's <c>CreateWorld</c>.
/// <para>
/// BetterMods' Save / Delete playstyle buttons stay where BetterMods puts them (decision 8): its InitGui postfix adds them on the row
/// of the "Select A Playstyle" label, right-aligned, 33 above the playstyle well. The view keeps vanilla's geometry contract for that:
/// the screen's <c>clippingBounds</c> is the well's scroll content, whose parent is the well, whose parent is the content box, and the
/// label row is 30 high, 3 above the well. Every rebuild goes through vanilla's InitGui so the buttons come back.
/// </para>
/// </summary>
internal sealed class WorldEditNewWorldView : WorldEditView
{
    private const string NameKey = "worldname";
    private const string SeedKey = "nw-seed";
    private const string TipComposerName = "betteruix-worldedit-tip";
    private const float TipZ = 300f;
    private const float TipPaddingX = UixWorldsTooltipLayout.PaddingX; // shared with the Worlds window (PG-02)
    private const float TipPaddingY = UixWorldsTooltipLayout.PaddingY;

    private readonly GuiScreenSingleplayerNewWorld newWorld;
    private string[] hoverTexts = Array.Empty<string>();
    private string worldName = "";
    private string? keepName;
    private List<PlaystyleListEntry> cells = new();
    private WorldEditCardsElement? cardsElement;
    private WorldEditTextElement? playstyleLabel;
    private GuiComposer? tipComposer;
    private readonly List<ElementBounds> tipChildBounds = new();
    private int tipCard = -1;
    private long tipSince;
    private bool tipShown;

    public WorldEditNewWorldView(GuiScreenSingleplayerNewWorld screen)
        : base(screen)
    {
        newWorld = screen;
    }

    protected override string ComposerName => "mainmenu-singleplayernewworld";

    private WorldConfig? Wcu => WorldEditVanilla.NewWorldWcu(newWorld);

    /// <summary>After vanilla's InitGui (every open, return, resize; BetterMods' postfix adds its buttons to this composer right after).</summary>
    public void Init()
    {
        bool fresh = keepName is null;
        Compose();
        if (fresh)
        {
            // Vanilla focuses the world name on every build.
            Focus(Screen.ElementComposer, NameKey);
        }
    }

    /// <summary>Rebuilds through vanilla's InitGui (BetterMods re-adds its playstyle buttons), keeping the typed world name.</summary>
    protected override void Rebuild()
    {
        keepName = worldName;
        float scroll = Screen.ElementComposer?.GetElement("nw-scroll") is UixScrollView view ? view.TargetOffset : 0f;
        try
        {
            // InitGui builds vanilla's composer first (it replaces ours under the same name); the postfix builds ours from it.
            WorldEditVanilla.Call(WorldEditVanilla.NewWorldInitGui, newWorld);
        }
        finally
        {
            keepName = null;
        }
        if (scroll > 0f && Screen.ElementComposer?.GetElement("nw-scroll") is UixScrollView rebuilt)
        {
            rebuilt.ScrollTo(scroll, animate: false);
        }
    }

    /// <summary>Decision 2 ("New world with this seed" from Modify World): select the world's playstyle (vanilla's click) and fill the seed.</summary>
    public void Prefill(string seed, string? playstyleLangCode)
    {
        List<PlaystyleListEntry> list = WorldEditVanilla.NewWorldCells(newWorld) ?? new List<PlaystyleListEntry>();
        int index = list.FindIndex(c => c?.PlayStyle?.LangCode == playstyleLangCode);
        if (index >= 0)
        {
            WorldEditVanilla.Call(WorldEditVanilla.NewWorldOnClickCellLeft, newWorld, index);
        }
        if (Wcu is { } wcu)
        {
            wcu.Seed = seed;
        }
        worldName = (Screen.ElementComposer?.GetElement(NameKey) as GuiElementTextInput)?.GetText() ?? worldName;
        Rebuild();
    }

    protected override void BeforeCompose()
    {
        GuiComposer? current = Screen.ElementComposer;
        cells = WorldEditVanilla.NewWorldCells(newWorld) ?? new List<PlaystyleListEntry>();
        hoverTexts = new string[cells.Count];
        for (int i = 0; i < cells.Count; i++)
        {
            hoverTexts[i] = (current?.GetElement("hovertext-" + i) as GuiElementHoverText)?.Text ?? "";
        }
        worldName = keepName ?? (current?.GetElement(NameKey) as GuiElementTextInput)?.GetText() ?? worldName;
        HideTip();
    }

    protected override string Title() => L("singleplayer-newworld");

    protected override string BackLabel() => MainMenuHost.WorldsTitle;

    protected override void UpdateHeader(WorldEditHeaderElement header)
    {
        header.ContextText = string.IsNullOrWhiteSpace(worldName)
            ? T("worlds-edit-randomname", "(random name)")
            : UixWorldEditRules.SaveFileName(worldName, f => File.Exists(Path.Combine(GamePaths.Saves, f)));
    }

    private int SelectedIndex()
    {
        int i = cells.FindIndex(c => c?.Selected == true);
        if (i < 0 && Wcu?.CurrentPlayStyle?.Code is { } code)
        {
            i = cells.FindIndex(c => c?.PlayStyle?.Code == code);
        }
        return i;
    }

    private string PlaystyleAside()
    {
        int sel = SelectedIndex();
        string title = sel >= 0 ? cells[sel].Title ?? "" : "";
        return title.Length == 0 ? "" : string.Format(T("worlds-edit-aside", "{0} · world height {1}"), title, Wcu?.MapsizeY ?? UixWorldHeightRules.DefaultHeight);
    }

    private List<WorldEditCard> Cards()
    {
        WorldConfig? wcu = Wcu;
        int selected = SelectedIndex();
        var list = new List<WorldEditCard>(cells.Count);
        for (int i = 0; i < cells.Count; i++)
        {
            PlaystyleListEntry cell = cells[i];
            string? tag = string.IsNullOrWhiteSpace(cell.RightTopText) ? null : cell.RightTopText;
            // BetterMods tags all its presets, an unusable one "Unavailable" (translated), and refuses the click itself.
            bool unusable = UixWorldEditRules.IsUnusablePreset(tag is null ? null : BetterModsPlaystyles.Usable(cell.PlayStyle?.Code), tag);
            bool customized = i == selected && wcu is not null
                && (WorldEditCustomization.IsCustomized(wcu) || (tag is null && wcu.MapsizeY != UixWorldHeightRules.DefaultHeight));
            WorldsGlyph glyph = tag is null ? WorldsGlyphs.Playstyle(cell.PlayStyle?.Code) : WorldsGlyph.Of(UixIcon.Bookmark);
            list.Add(new WorldEditCard(cell.Title ?? cell.PlayStyle?.Code ?? "", (cell.DetailText ?? "").Replace("\r", ""), tag, unusable,
                i == selected, unusable, customized, glyph));
        }
        return list;
    }

    protected override void ComposeContent(GuiComposer c, UixTheme theme)
    {
        UixRect content = Shell.Content;
        float pad = UixWorldEditLayout.FormPaddingX;
        float labelW = UixWorldEditLayout.FormLabelWidth;
        float fieldX = content.X + pad + labelW + UixWorldEditLayout.HeaderGap;
        float icon = UixWorldEditLayout.IconButtonSize;
        float y = content.Y;

        // World Name + random name (vanilla's dice).
        float nameW = Math.Max(UixWorldEditLayout.FieldMinWidth,
            Math.Min(UixWorldEditLayout.FieldMaxWidth, content.Right - pad - fieldX - icon - UixWorldEditLayout.FieldButtonGap));
        AddLabel(c, theme, L("singleplayer-newworldname"), content.X + pad, y + UixWorldEditLayout.FormRowPaddingY, "nw-name-label");
        UixTextInput name = WorldEditModifyView.AddVanillaKeyedInput(c, ElementBounds.Fixed(fieldX, y + UixWorldEditLayout.FormRowPaddingY, nameW, UixWorldEditLayout.FieldHeight),
            NameKey, worldName, null, v =>
            {
                worldName = v;
                if (Header is { } h)
                {
                    UpdateHeader(h);
                }
            });
        c.AddUixButton("", () => { Defer(Dice); return true; }, ElementBounds.Fixed(fieldX + nameW + UixWorldEditLayout.FieldButtonGap, y + UixWorldEditLayout.FormRowPaddingY, icon, icon),
            UixButtonVariant.Outline, icon: UixIcon.Refresh, key: "nw-dice");
        c.AddUixTooltipForLast(T("worlds-edit-dice", "Random name"));
        y += UixWorldEditLayout.FieldHeight + 2f * UixWorldEditLayout.FormRowPaddingY;

        // World Seed (decision 1): vanilla's wcu.Seed, the same value Customize shows.
        float seedW = Math.Max(UixWorldEditLayout.FieldMinWidth, Math.Min(UixWorldEditLayout.FieldMaxWidth, content.Right - pad - fieldX));
        AddLabel(c, theme, T("worlds-edit-seed", "World Seed (optional)"), content.X + pad, y + UixWorldEditLayout.FormRowPaddingY, "nw-seed-label");
        c.AddUixTextInput(ElementBounds.Fixed(fieldX, y + UixWorldEditLayout.FormRowPaddingY, seedW, UixWorldEditLayout.FieldHeight), Wcu?.Seed ?? "",
            T("worlds-edit-seed-hint", "Leave empty for a random seed"), v =>
            {
                if (Wcu is { } wcu)
                {
                    wcu.Seed = v ?? "";
                }
            }, key: SeedKey);
        y += UixWorldEditLayout.FieldHeight + 2f * UixWorldEditLayout.FormRowPaddingY;

        // "Select A Playstyle" on vanilla's label row (BetterMods' Save / Delete playstyle buttons go on its right end), then the well.
        float wellTop = y + UixWorldEditLayout.PlaystyleLabelHeight + UixWorldEditLayout.PlaystyleLabelGap;
        var contentBounds = ElementBounds.Fixed(content.X, content.Y, content.Width, content.Height);
        c.BeginChildElements(contentBounds);
        playstyleLabel = new WorldEditTextElement(Api, ElementBounds.Fixed(pad, y - content.Y, Math.Max(0f, content.Width * 0.55f), UixWorldEditLayout.PlaystyleLabelHeight),
            UixWorldEditStyles.SectionClass, L("singleplayer-selectplaystyle"), WorldEditFonts.Section, PlaystyleAside());
        c.AddInteractiveElement(playstyleLabel, "nw-playstyle-label");
        var well = ElementBounds.Fixed(0, wellTop - content.Y, content.Width, Math.Max(40f, content.Bottom - wellTop));
        List<WorldEditCard> cards = Cards();
        float gridW = Math.Max(0f, content.Width - UixScrollView.Gutter);
        UixPlaystyleGrid grid = UixWorldEditLayout.PlaystyleGrid(cards.Count, gridW);
        c.BeginUixScroll(well, Math.Max(1f, grid.Height), "nw-scroll");
        cardsElement = new WorldEditCardsElement(Api, ElementBounds.Fixed(0, 0, gridW, Math.Max(1f, grid.Height)), cards,
            T("worlds-edit-customized", "Customized"))
        {
            OnCardClick = i => Defer(() => ClickCard(i)),
            OnCardDoubleClick = i => Defer(() => { ClickCard(i); Create(); }),
        };
        c.AddInteractiveElement(cardsElement, "nw-cards");
        c.EndUixScroll();
        c.EndChildElements();

        // Vanilla's hover texts (InitGui / OnClickCellLeft write them): invisible carriers, shown by the view's own hover box.
        for (int i = 0; i < cells.Count; i++)
        {
            var carrier = new GuiElementHoverText(Api, hoverTexts.Length > i ? hoverTexts[i] : "", MainMenuUi.Font(MainMenuUi.DetailFontSize, MainMenuUi.Theme.Typography.BodyWeight), 320, ElementBounds.Fixed(0, 0, 1, 1));
            carrier.SetAutoDisplay(false);
            carrier.SetVisible(false);
            c.AddInteractiveElement(carrier, "hovertext-" + i);
        }
        _ = name;
    }

    private static void AddLabel(GuiComposer c, UixTheme theme, string text, float x, float fieldY, string key)
    {
        float h = (float)UixLabel.Measure(text, UixTextSize.Base, theme.Typography.ButtonWeight, UixWorldEditLayout.FormLabelWidth, theme).Height;
        c.AddUixLabel(text, ElementBounds.Fixed(x, fieldY + (UixWorldEditLayout.FieldHeight - h) / 2f, UixWorldEditLayout.FormLabelWidth, 0), UixTextSize.Base,
            theme.Typography.ButtonWeight, key: key);
    }

    protected override void AfterCompose(GuiComposer composer)
    {
        if (composer.GetElement(NameKey) is GuiElementTextInput input)
        {
            // Vanilla: typing makes the name custom (no re-roll on playstyle clicks); programmatic SetValue does not.
            input.OnKeyPressed = () => WorldEditVanilla.NewWorldCustomName(newWorld) = true;
        }
        // BetterMods' geometry contract: clippingBounds -> well -> content box (see the class summary).
        if (composer.GetElement("nw-scroll") is UixScrollView view)
        {
            WorldEditVanilla.NewWorldClippingBounds(newWorld) = view.ContentBounds;
            WorldEditVanilla.NewWorldListBounds(newWorld) = view.ContentBounds;
        }
    }

    protected override IReadOnlyList<WorldEditFooterButton> FooterLeft() => Array.Empty<WorldEditFooterButton>();

    protected override IReadOnlyList<WorldEditFooterButton> FooterRight() => new[]
    {
        new WorldEditFooterButton(UixWorldEditButtonWidths.CustomizeWidth, L("general-customize"), UixIcon.Sliders, UixButtonVariant.Secondary, Customize,
            Key: "nw-customize"),
        new WorldEditFooterButton(UixWorldEditButtonWidths.CreateWidth, L("general-createworld"), UixIcon.Check, UixButtonVariant.Primary, Create, Key: "nw-create"),
    };

    // ------------------------------------------------------------------ actions (vanilla's own methods)

    /// <summary>
    /// Vanilla's OnClickCellLeft (BetterMods: refuses unusable presets, applies / clears preset values and height, updates its Delete
    /// button; vanilla re-rolls a non-custom name into our editor and rewrites the hover texts), then the cards and the label row are
    /// updated in place (no rebuild: BetterMods' buttons stay as its postfix left them).
    /// </summary>
    private void ClickCard(int index)
    {
        if (index < 0 || index >= cells.Count)
        {
            return;
        }
        WorldEditVanilla.Call(WorldEditVanilla.NewWorldOnClickCellLeft, newWorld, index);
        worldName = (Screen.ElementComposer?.GetElement(NameKey) as GuiElementTextInput)?.GetText() ?? worldName;
        cardsElement?.SetCards(Cards());
        if (playstyleLabel is not null)
        {
            playstyleLabel.Aside = PlaystyleAside();
        }
        if (Header is { } h)
        {
            UpdateHeader(h);
        }
    }

    private void Dice()
    {
        WorldEditVanilla.Call(WorldEditVanilla.NewWorldOnPressDice, newWorld, true);
        worldName = (Screen.ElementComposer?.GetElement(NameKey) as GuiElementTextInput)?.GetText() ?? worldName;
        if (Header is { } h)
        {
            UpdateHeader(h);
        }
    }

    private void Customize() => RunVanilla("opening Customize", () => WorldEditVanilla.Call(WorldEditVanilla.NewWorldOnCustomize, newWorld));

    /// <summary>Vanilla OnCreate's world height checks as an in-window modal, then vanilla's CreateWorld (file name, StartServerArgs, connect).</summary>
    private void Create()
    {
        WorldConfig? wcu = Wcu;
        if (wcu?.CurrentPlayStyle is null)
        {
            return;
        }
        string code = wcu.CurrentPlayStyle.Code;
        UixWorldHeightWarning warning = UixWorldHeightRules.CreateWarning(code, wcu.MapsizeY);
        if (warning == UixWorldHeightWarning.None)
        {
            CreateWorld();
            return;
        }
        string key = warning switch
        {
            UixWorldHeightWarning.CreativeLarge => "createworld-creativebuilding-warning-largeworldheight",
            UixWorldHeightWarning.SurvivalLarge => "createworld-surviveandbuild-warning-largeworldheight",
            _ => "createworld-surviveandbuild-warning-smallworldheight",
        };
        OpenModal(new WorldEditModal(
            T("worlds-edit-height-title", "World height"),
            WorldsGlyph.Of(UixIcon.AlertTriangle),
            L(key, wcu.MapsizeY),
            null,
            new WorldEditModalButton(L("general-cancel"), UixButtonVariant.Outline, () => CloseModal()),
            new[] { new WorldEditModalButton(L("general-createworld"), UixButtonVariant.Primary, () => { CloseModal(); CreateWorld(); }) },
            Wide: true));
    }

    private void CreateWorld()
    {
        HideTip();
        RunVanilla("creating the world", () => WorldEditVanilla.Call(WorldEditVanilla.NewWorldCreateWorld, newWorld));
    }

    /// <summary>Vanilla's Back (<c>OnBack</c>: the Singleplayer list, i.e. the Worlds window). Nothing to lose: the screen is cached.</summary>
    protected override void Back() => MainMenuWorldEditFeature.RunBypassed(() => WorldEditVanilla.Call(WorldEditVanilla.NewWorldOnBack, newWorld));

    // ------------------------------------------------------------------ hover text (vanilla's settings summary per playstyle)

    protected override void Tick()
    {
        int hover = cardsElement?.HoverIndex ?? -1;
        if (hover != tipCard)
        {
            HideTip();
            tipCard = hover;
            tipSince = Environment.TickCount64;
            return;
        }
        if (tipCard >= 0 && !tipShown && Environment.TickCount64 - tipSince >= UixWorldsTooltipLayout.ShowDelayMs)
        {
            try
            {
                ShowTip();
            }
            catch (Exception ex)
            {
                tipShown = true;
                MainMenuHost.Logger.Warning("[BetterUIX] {0}: the playstyle hover text failed: {1}", MainMenuWorldEditFeature.Name, ex.Message);
            }
        }
    }

    private void ShowTip()
    {
        tipShown = true;
        if (tipCard < 0 || tipCard >= cells.Count || cardsElement is null || !MainMenuUi.TryGetRuntime(Api, out UixRuntime? runtime))
        {
            return;
        }
        string text = (Screen.ElementComposer?.GetElement("hovertext-" + tipCard) as GuiElementHoverText)?.Text ?? "";
        string title = cells[tipCard].Title ?? "";
        string vtml = "<strong>" + title.Replace("<", "&lt;").Replace(">", "&gt;") + "</strong>" + (text.Length > 0 ? "\r\n" + text.TrimEnd('\r', '\n') : "");
        CairoFont font = MainMenuUi.Font(MainMenuUi.DetailFontSize, runtime.Theme.Typography.BodyWeight); // theme face, size kept (TY-04)
        font.Color = runtime.Theme.Colors.Text.ToDoubles();
        RichTextComponentBase[] components = Vintagestory.API.Common.VtmlUtil.Richtextify(Api, vtml, font);
        float width = UixWorldsTooltipLayout.Width;
        var probeBounds = ElementBounds.Fixed(0, 0, width, 100);
        probeBounds.ParentBounds = ElementBounds.Empty;
        var probe = new GuiElementRichtext(Api, components, probeBounds);
        probe.BeforeCalcBounds();
        float textH = (float)Math.Ceiling(probeBounds.fixedY + probeBounds.fixedHeight);
        probe.Dispose();
        if (components.Length == 0 || textH < 1f)
        {
            return;
        }
        float boxW = width + 2f * TipPaddingX;
        float boxH = textH + 2f * TipPaddingY;
        float scale = MainMenuUi.GuiScale;
        UixRect card = cardsElement.CardScreenRect(tipCard);
        float screenW = Manager.GamePlatform.WindowSize.Width / scale;
        float screenH = Manager.GamePlatform.WindowSize.Height / scale;
        // Right of the card, else left of it; clamped onto the screen (the playground's showTip).
        float gap = UixWorldEditLayout.TipGap;
        float edge = UixWorldEditLayout.TipEdgeMargin;
        float x = card.Right / scale + gap;
        if (x + boxW > screenW - edge)
        {
            x = card.X / scale - boxW - gap;
        }
        x = Math.Max(edge, Math.Min(screenW - boxW - edge, x));
        float y = Math.Max(edge, Math.Min(screenH - boxH - edge, card.Y / scale));

        var outer = ElementBounds.Fixed(x, y, boxW, boxH);
        GuiComposer c = ScreenManager.GuiComposers.Create(TipComposerName, outer);
        var bg = ElementBounds.Fixed(0, 0, boxW, boxH);
        var rich = ElementBounds.Fixed(TipPaddingX, TipPaddingY, width, textH);
        c.AddInteractiveElement(new WorldsPanelElement(Api, bg, UixWorldsStyles.TooltipClass) { ZDepth = TipZ }, "bg");
        c.AddRichtext(Vintagestory.API.Common.VtmlUtil.Richtextify(Api, vtml, font), rich, "text");
        c.Compose(focusFirstElement: false);
        c.zDepth = TipZ;
        if (c.GetElement("text") is GuiElementRichtext richtext)
        {
            richtext.zPos = TipZ + 1f;
        }
        tipChildBounds.Clear();
        tipChildBounds.Add(bg);
        tipChildBounds.Add(rich);
        tipComposer = c;
    }

    protected override void HideTip()
    {
        tipShown = false;
        tipCard = -1;
        tipComposer?.Dispose();
        tipComposer = null;
        tipChildBounds.Clear();
    }

    protected override void RenderExtras(float dt)
    {
        if (tipComposer is { } tip)
        {
            tip.Render(dt);
            tip.PostRender(dt);
        }
    }

    public override void Detach()
    {
        base.Detach();
        cardsElement = null;
        playstyleLabel = null;
    }
}
