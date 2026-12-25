using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// The mod manager layout of BetterMods' Mods screen (user-approved variant C of the playground mockup <c>mm-c</c>, 2026-12-06;
/// geometry <see cref="UixModManagerLayout"/> / <see cref="UixModRowLayout"/>), an evolution of the paint-only restyle under the same
/// key (<see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/>). Applied from <see cref="ModsScreenPatch"/>'s InitGui postfix after
/// BetterMods decorated the screen and BetterUIX marked it, before the one recompose:
/// <list type="bullet">
/// <item>BetterMods' and vanilla's elements are MOVED, never removed or re-keyed (every key, type and handler stays; their clicks run
/// BetterMods' / vanilla's own code): header (heading, update status, Update all, Find New Mods = BetterMods' browse button relabelled),
/// sidebar (Apply Profile, Export profile, Import profile), toolbar (filter, sort, count, bulk checkbox), notices, the list well and its
/// scrollbar, the status bar (Open Mods Folder / Reload Mods as ghost buttons).</item>
/// <item>New: a title bar with a close button, the sidebar profile list (<see cref="ModsProfileList"/>, BetterMods' tab handler; the
/// tab strip keeps its key but neither draws nor takes input), New profile (BetterMods' "+" tab), single-select filter chips with
/// counts, the static chrome (<see cref="ModsLayoutChrome"/>), the status text (<see cref="ModsStatusBar"/>) and the rows' overflow menu
/// (<see cref="ModsRowMenu"/>).</item>
/// <item>Rows: <see cref="ModsCardPatch"/> draws 52 px rows while <see cref="RowMode"/> is on.</item>
/// </list>
/// Falls back to the paint-only restyle (BetterMods' arrangement) when the window is too small (<see cref="UixModManagerLayout.Fits"/>),
/// the runtime is missing, BetterMods' card layout is off or <see cref="UixModManagerContract"/> does not hold; a failure switches the
/// part off for the activation (logged once). Also stays out of a screen BetterMods laid out itself (<see cref="BetterModsNativeLayout"/>,
/// BetterMods' own native mod manager layout). Wherever the layout does not apply, <see cref="AddTitleStrip"/> still gives the window
/// the same title bar and close X (the window grows by the strip; BetterMods' arrangement moves down as one block).
/// </summary>
internal static class ModManagerLayout
{
    public const string Part = "mod manager layout";

    /// <summary>The title bar + close X added over an arrangement the layout did not build (<see cref="AddTitleStrip"/>).</summary>
    public const string TitlePart = "window title bar";

    private const string CellListKey = "modstable";
    private const string TitleKey = "betteruix-mods-title";
    private const string CloseKey = "betteruix-mods-close";
    private const string ProfilesKey = "betteruix-mods-profiles";
    private const string NewProfileKey = "betteruix-mods-newprofile";
    private const string ChromeKey = "betteruix-mods-chrome";
    private const string StatusKey = "betteruix-mods-status";
    private const string MenuKey = "betteruix-mods-rowmenu";
    private const string ChipKeyPrefix = "betteruix-mods-chip-";

    private static AccessTools.FieldRef<GuiElementTextButton, GuiElementStaticText>? buttonText;
    private static ConditionalWeakTable<object, ModsProfileList> replacedTabs = new();
    private static ConditionalWeakTable<ModCellEntry, StrongBox<bool>> updates = new();
    private static WeakReference<ModsRowMenu>? rowMenu;
    private static readonly List<UixChip?> Chips = new();
    private static List<ModCellEntry> shownByBetterMods = new();
    private static int[] chipCounts = Array.Empty<int>();
    private static int countDigits = 1;

    /// <summary>The BetterMods members of the layout (null: not applied this activation).</summary>
    public static ModManagerBridge? Manager { get; set; }

    /// <summary>The current Mods screen uses the row layout (decided on every InitGui).</summary>
    public static bool RowMode { get; private set; }

    /// <summary>The selected filter chip (kept across rebuilds for the session).</summary>
    public static UixModChip Chip { get; private set; } = UixModChip.All;

    /// <summary>The layout could apply (rows are prepared for it while the screen is built; InitGui then decides).</summary>
    public static bool Wanted(ICoreClientAPI? api)
        => Manager is not null && ModsScreenState.Active(Part) && ModsScreenState.Bridge is { CardsEnabled: true } && MainMenuUi.TryGetRuntime(api, out _);

    // ---------- apply ----------

    /// <summary>
    /// Lays the screen out (see the class summary). Returns false (nothing moved) when the layout does not apply; then
    /// <see cref="RowMode"/> is off and the chip filter is cleared. <paramref name="failed"/>: the layout threw part-way (the part is
    /// switched off; elements may already have moved), so nothing else should be laid over this build (no <see cref="AddTitleStrip"/>).
    /// </summary>
    public static bool TryApply(GuiScreenMods screen, GuiComposer composer, BetterModsBridge bridge, ElementBounds background, ElementBounds content,
        ElementBounds inset, ElementBounds clip, ElementBounds list, GuiElementScrollbar scrollbar,
        Dictionary<string, GuiElement> interactive, Dictionary<string, GuiElement> statics, out bool failed)
    {
        failed = false;
        // BetterMods laid this screen out itself (its native mod manager layout): only the paint-only restyle stays.
        if (!Wanted(composer.Api) || Manager is not { } manager || BetterModsNativeLayout.IsActiveOn(composer))
        {
            Fallback(composer, list, clip, scrollbar);
            return false;
        }
        try
        {
            buttonText ??= AccessTools.FieldRefAccess<GuiElementTextButton, GuiElementStaticText>("normalText");
            Plan? plan = MakePlan(screen, composer, bridge, manager, background, content, scrollbar, interactive, statics);
            if (plan is null)
            {
                Fallback(composer, list, clip, scrollbar);
                return false;
            }
            Execute(plan, screen, composer, bridge, manager, content, inset, clip, list, scrollbar, interactive);
            RowMode = true;
            return true;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            failed = true;
            // As the no-plan path: card rows, no chip filter left hiding rows (Fallback contains its own reload failure).
            try
            {
                Fallback(composer, list, clip, scrollbar);
            }
            catch (Exception fallback)
            {
                ModsScreenState.Logger.Warning("[BetterUIX] Mods screen layout: falling back after the failure failed: {0}", fallback.Message);
            }
            RowMode = false;
            return false;
        }
    }

    /// <summary>The layout does not apply: card rows, BetterMods' spacing, and no chip filter left hiding rows.</summary>
    private static void Fallback(GuiComposer composer, ElementBounds list, ElementBounds clip, GuiElementScrollbar scrollbar)
    {
        RowMode = false;
        if (Chip == UixModChip.All)
        {
            return;
        }
        Chip = UixModChip.All;
        try
        {
            if (composer.GetCellList<ModCellEntry>(CellListKey) is { } cells && shownByBetterMods.Count > 0)
            {
                cells.ReloadCells(new List<ModCellEntry>(shownByBetterMods));
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Logger.Warning("[BetterUIX] Mods screen layout: could not show every row again: {0}", ex.Message);
        }
    }

    /// <summary>Everything measured and laid out before anything is moved (a throw here leaves the screen as it was).</summary>
    private sealed class Plan
    {
        public required UixModManagerFrame Frame { get; init; }
        public required UixModSidebarLayout Sidebar { get; init; }
        public required UixModToolbarLayout Toolbar { get; init; }
        public required string Hint { get; init; }
        public required List<(GuiElementTextButton Button, UixRect Rect, string? Text, string? Style)> Buttons { get; init; }
        public required List<(GuiElement Element, UixRect Rect)> Texts { get; init; }
        public required GuiElement Tabs { get; init; }
        public required string[] ProfileNames { get; init; }
        public required int Viewed { get; init; }
        public required int Active { get; init; }
        public required Action<int, EnumMouseButton> OnTab { get; init; }
        public required List<(UixModChip Chip, UixRect Rect, string Label)> Chips { get; init; }
        public required GuiElementStaticText? Heading { get; init; }
        public required UixRect HeadingRect { get; init; }
    }

    private static Plan? MakePlan(GuiScreenMods screen, GuiComposer composer, BetterModsBridge bridge, ModManagerBridge manager,
        ElementBounds background, ElementBounds content, GuiElementScrollbar scrollbar,
        Dictionary<string, GuiElement> interactive, Dictionary<string, GuiElement> statics)
    {
        if (composer.GetElement(bridge.TabsKey) is not { } tabs || manager.TabAction(tabs) is not { } onTab)
        {
            return null;
        }
        UixTheme theme = MainMenuUi.Theme;
        double s = ModsPaint.Scale;
        double w = content.fixedWidth;
        double h = content.fixedHeight;
        double padLeft = content.fixedX;
        double padTop = content.fixedY;
        double padRight = Math.Max(0, background.fixedWidth - content.fixedWidth - content.fixedX);

        // BetterMods' notices (a notice slot, its own restart notice) become banners between the chips and the list.
        double bannerPad = UixModsScreenLayout.BannerPadding;
        var notices = new List<GuiElement>();
        foreach (string key in new[] { bridge.NoticeKey, bridge.SelfNoticeKey })
        {
            if (composer.GetElement(key) is GuiElementTextBase t && !string.IsNullOrWhiteSpace(t.Text))
            {
                notices.Add(t);
            }
        }
        double noticesHeight = notices.Sum(n => n.Bounds.fixedHeight + 2 * bannerPad) + Math.Max(0, notices.Count - 1) * 4;
        if (!UixModManagerLayout.Fits(w, h, padTop, noticesHeight))
        {
            return null;
        }
        double sbWidth = scrollbar.Bounds.fixedWidth + 2 * scrollbar.Bounds.fixedPaddingX;
        UixModManagerFrame frame = UixModManagerLayout.Compute(w, h, padLeft, padTop, padRight, noticesHeight, sbWidth);

        // Profiles.
        IReadOnlyList<(string Id, string Name)> profiles = bridge.ProfileList();
        string? viewedId = bridge.ViewedProfileId();
        string? activeId = bridge.ActiveProfileId();
        int viewed = Index(profiles, viewedId);
        int active = Index(profiles, activeId);
        string viewedName = viewed >= 0 ? profiles[viewed].Name : "";
        string hint = viewed >= 0 && viewed == active
            ? T("modsscreen-viewing-applied", UixModManagerText.ViewingApplied)
            : viewedName.Length > 0 ? string.Format(T("modsscreen-viewing-other", UixModManagerText.ViewingOther), viewedName)
            : T("modsscreen-viewing-unnamed", UixModManagerText.ViewingUnnamed);
        double hintH = ModsLayoutChrome.HintHeight(hint, UixModManagerLayout.SidebarWidth);
        UixModSidebarLayout side = UixModManagerLayout.Sidebar(frame.Sidebar, profiles.Count, hintH);

        var buttons = new List<(GuiElementTextButton, UixRect, string?, string?)>();
        var texts = new List<(GuiElement, UixRect)>();

        // Header: buttons packed from the right (Find New Mods, Update all, queued installs, Other configs), status left of them.
        var headerButtons = new List<(GuiElementTextButton Button, string Text)>();
        AddButton(headerButtons, composer, manager.BrowseKey, T("modsscreen-findnewmods", UixModManagerText.FindNewMods));
        AddButton(headerButtons, composer, bridge.UpdateButtonKey, null);
        AddButton(headerButtons, composer, manager.QueuedKey, null);
        AddButton(headerButtons, composer, manager.OtherConfigsKey, null);
        double[] headerWidths = headerButtons.Select(b => ButtonWidth(theme, b.Text)).ToArray();
        IReadOnlyList<UixRect> headerRects = UixModManagerLayout.PackRight(frame.Header, headerWidths, UixModManagerLayout.ButtonGap,
            UixModManagerLayout.ControlHeight);
        for (int i = 0; i < headerButtons.Count; i++)
        {
            buttons.Add((headerButtons[i].Button, headerRects[i], headerButtons[i].Text, null));
        }
        double groupLeft = headerRects.Count > 0 ? headerRects[^1].X : frame.Header.Right;

        GuiElementStaticText? heading = statics.Values.OfType<GuiElementStaticText>()
            .FirstOrDefault(e => e.GetType() == typeof(GuiElementStaticText) && e.Text == Lang.Get("Installed mods"));
        CairoFont headingFont = HeadingFont(theme);
        double headingW = Math.Ceiling(ModsPaint.Width(headingFont, Lang.Get("Installed mods")) / s) + 4;
        double headingLine = HeadingLineHeight(headingFont);
        UixRect headingRect = new(frame.Header.X, (float)(frame.Header.Y + (frame.Header.Height - headingLine) / 2), (float)headingW, (float)headingLine);

        if (composer.GetElement(manager.UpdateStatusKey) is GuiElementTextBase status)
        {
            double statusRight = groupLeft - UixModManagerLayout.Gap;
            double statusLeft = headingRect.Right + UixModManagerLayout.Gap * 2;
            double statusH = status.Bounds.fixedHeight > 0 ? status.Bounds.fixedHeight : 18;
            texts.Add((status, new UixRect((float)statusLeft, (float)(frame.Header.Y + (frame.Header.Height - statusH) / 2),
                (float)Math.Max(0, statusRight - statusLeft), (float)statusH)));
        }

        // Sidebar buttons.
        if (composer.GetElement(bridge.ApplyButtonKey) is GuiElementTextButton apply)
        {
            buttons.Add((apply, side.Apply, null, null));
        }
        if (composer.GetElement(manager.ExportKey) is GuiElementTextButton export)
        {
            buttons.Add((export, side.Export, T("modsscreen-exportprofile", UixModManagerText.ExportProfile), null));
        }
        if (composer.GetElement(manager.ImportKey) is GuiElementTextButton import)
        {
            buttons.Add((import, side.Import, T("modsscreen-importprofile", UixModManagerText.ImportProfile), null));
        }

        // Toolbar.
        double sortW = composer.GetElement(manager.SortKey) is GuiElementTextButton sortButton ? ButtonWidth(theme, sortButton.Text) : 0;
        UixModToolbarLayout toolbar = UixModManagerLayout.Toolbar(frame.Toolbar, sortW);
        if (composer.GetElement(manager.SortKey) is GuiElementTextButton sort)
        {
            buttons.Add((sort, toolbar.Sort, null, null));
        }
        if (composer.GetElement(manager.FilterKey) is { } filter)
        {
            texts.Add((filter, toolbar.Filter));
        }
        if (composer.GetElement(manager.CountKey) is { } count)
        {
            double countH = count.Bounds.fixedHeight > 0 ? count.Bounds.fixedHeight : 18;
            texts.Add((count, new UixRect(toolbar.Count.X, (float)(toolbar.Count.Y + (toolbar.Count.Height - countH) / 2), toolbar.Count.Width, (float)countH)));
        }
        if (composer.GetElement(manager.ToggleKey) is { } toggle)
        {
            texts.Add((toggle, toolbar.Bulk));
        }

        // Notices, stacked in the notices band (their text inset by the banner padding the banners paint around it).
        double ny = frame.Notices.Y;
        foreach (GuiElement n in notices)
        {
            double nh = n.Bounds.fixedHeight;
            texts.Add((n, new UixRect((float)(frame.Notices.X + bannerPad), (float)(ny + bannerPad), (float)Math.Max(0, frame.Notices.Width - 2 * bannerPad), (float)nh)));
            ny += nh + 2 * bannerPad + 4;
        }

        // Status bar: vanilla's Open Mods Folder / Reload Mods as ghost buttons at the right.
        var footer = new List<(GuiElementTextButton Button, string Text)>();
        foreach (string label in new[] { Lang.Get("Reload Mods"), Lang.Get("Open Mods Folder") })
        {
            if (interactive.Values.OfType<GuiElementTextButton>().FirstOrDefault(b => b.GetType() == typeof(GuiElementTextButton) && b.Text == label) is { } b)
            {
                footer.Add((b, label));
            }
        }
        UixRect barRow = new(frame.StatusBar.X, frame.StatusBar.Y + UixStatusBarStyles.PaddingTop, frame.StatusBar.Width,
            frame.StatusBar.Height - UixStatusBarStyles.PaddingTop);
        IReadOnlyList<UixRect> footerRects = UixModManagerLayout.PackRight(barRow, footer.Select(f => ButtonWidth(theme, f.Text)).ToArray(),
            UixModManagerLayout.ButtonGap / 2, UixModManagerLayout.ControlHeight - 2);
        for (int i = 0; i < footer.Count; i++)
        {
            buttons.Add((footer[i].Button, footerRects[i], null, UixButtonStyles.ClassName(UixButtonVariant.Ghost)));
        }

        // Chips, sized for the widest count they can show.
        IReadOnlyList<ModCellEntry> all = manager.AllEntries();
        countDigits = Math.Max(1, all.Count.ToString().Length);
        var chipRects = new List<(UixModChip, UixRect, string)>();
        var widths = new List<double>();
        foreach (UixModChip chip in UixModListFilter.Chips)
        {
            string label = ChipLabel(chip);
            widths.Add(UixChip.Measure(UixModManagerText.ChipText(label, (int)Math.Pow(10, countDigits) - 1), false, false, UixChipSize.Md, theme).Width);
        }
        int fit = UixModManagerLayout.ChipsThatFit(widths, frame.Chips.Width);
        IReadOnlyList<UixRect> chipBoxes = UixModManagerLayout.PackLeft(frame.Chips, widths.Take(fit).ToArray(), UixModManagerLayout.ChipGap,
            Math.Min(frame.Chips.Height, UixChip.Measure("Ag", false, false, UixChipSize.Md, theme).Height));
        for (int i = 0; i < fit; i++)
        {
            UixModChip chip = UixModListFilter.Chips[i];
            chipRects.Add((chip, chipBoxes[i], ChipLabel(chip)));
        }

        return new Plan
        {
            Frame = frame,
            Sidebar = side,
            Toolbar = toolbar,
            Hint = hint,
            Buttons = buttons,
            Texts = texts,
            Tabs = tabs,
            ProfileNames = profiles.Select(p => p.Name).ToArray(),
            Viewed = viewed,
            Active = active,
            OnTab = onTab,
            Chips = chipRects,
            Heading = heading,
            HeadingRect = headingRect,
        };
    }

    private static void Execute(Plan plan, GuiScreenMods screen, GuiComposer composer, BetterModsBridge bridge, ModManagerBridge manager,
        ElementBounds content, ElementBounds inset, ElementBounds clip, ElementBounds list, GuiElementScrollbar scrollbar,
        Dictionary<string, GuiElement> interactive)
    {
        UixTheme theme = MainMenuUi.Theme;
        UixModManagerFrame frame = plan.Frame;

        // The rows' overflow menu goes FIRST, so a press on the open menu reaches it before anything under it.
        var menu = new ModsRowMenu(composer.Api, ElementBounds.Fixed(0, 0, 0, 0));
        composer.AddInteractiveElement(menu, MenuKey);
        composer.AddInteractiveElement(menu.Layer, MenuKey + "-popup");
        ReParent(composer, menu.Bounds, content);
        MoveFirst(interactive, MenuKey, MenuKey + "-popup");
        rowMenu = new WeakReference<ModsRowMenu>(menu);

        // Moved elements.
        foreach ((GuiElementTextButton button, UixRect rect, string? text, string? style) in plan.Buttons)
        {
            if (text is not null)
            {
                button.Text = text;
            }
            if (style is not null)
            {
                ModsScreenState.MarkStyled(button, style);
            }
            else
            {
                ModsScreenState.Mark(button);
            }
            PlaceButton(button, rect);
        }
        foreach ((GuiElement element, UixRect rect) in plan.Texts)
        {
            Place(element.Bounds, rect);
        }
        if (composer.GetElement(manager.FilterKey) is GuiElementTextInput filter)
        {
            ModsScreenState.Mark(filter);
            filter.Font = Recoloured(filter.Font, theme.Colors.Text);
        }
        if (composer.GetElement(manager.CountKey) is GuiElementDynamicText count)
        {
            UixVisual note = UixStyleRegistry.Resolve(UixModsScreenStyles.NoteClass, theme).Normal;
            count.Font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, note.TextColor).WithOrientation(EnumTextOrientation.Right);
        }
        if (composer.GetElement(manager.ToggleKey) is { } toggle)
        {
            ModsScreenState.Mark(toggle);
        }
        if (plan.Heading is { } heading)
        {
            heading.Font = HeadingFont(theme);
            Place(heading.Bounds, plan.HeadingRect);
        }

        // The tab strip stays (key, type, rename anchor) under the sidebar list; the list replaces its drawing and input.
        Place(plan.Tabs.Bounds, plan.Sidebar.Profiles);
        var profiles = new ModsProfileList(composer.Api, ElementBounds.Fixed(0, 0, 0, 0), plan.ProfileNames, plan.Viewed, plan.Active, plan.OnTab);
        Place(profiles.Bounds, plan.Sidebar.Profiles);
        composer.AddInteractiveElement(profiles, ProfilesKey);
        ReParent(composer, profiles.Bounds, content);
        replacedTabs.AddOrUpdate(plan.Tabs, profiles);

        // List well, clip, list, cells and scrollbar (deltas, like BetterMods' FitBesideSidebar, so the nested paddings hold).
        double dw = frame.List.Width - inset.fixedWidth;
        double dh = frame.List.Height - inset.fixedHeight;
        Place(inset, frame.List);
        clip.fixedWidth += dw;
        clip.fixedHeight += dh;
        list.fixedWidth += dw;
        if (composer.GetCellList<ModCellEntry>(CellListKey) is { } cells)
        {
            cells.unscaledCellSpacing = (int)UixModRowLayout.RowGap;
            foreach (IGuiElementCell cell in cells.elementCells)
            {
                if (cell?.Bounds != null)
                {
                    cell.Bounds.fixedWidth += dw;
                }
            }
        }
        ElementBounds sb = scrollbar.Bounds;
        UixBoundsPlacement.ClearAlignment(sb);
        sb.fixedX = 0;
        sb.fixedY = 0;
        sb.fixedOffsetX = frame.Scrollbar.X;
        sb.fixedOffsetY = frame.Scrollbar.Y;
        sb.fixedHeight = frame.Scrollbar.Height;
        sb.percentHeight = 0;

        // New elements. BetterMods 1.2.8+ brings its own close X (both arrangements): exactly one X, BetterMods' own (key, handler,
        // tooltip, focus stay BetterMods'; painted with the shared recipe by BetterModsCloseRestyle, marked in ModsScreenPatch), MOVED
        // like the layout's other BetterMods elements: its 24 click area centred on the title bar's close spot (clear of the title text).
        // The title bar goes to the front of the composer's elements (after the row menu), so it draws under the X and BetterMods'
        // popups; it takes no presses (not draggable), so the X keeps its input.
        if (bridge.OwnClose(composer) is { } ownClose)
        {
            AddTitleAndClose(screen, composer, content, frame.TitleBar, null);
            Place(ownClose.Bounds, UixModManagerLayout.OwnCloseHitRect(frame.Close));
            MoveFirst(interactive, MenuKey, MenuKey + "-popup", TitleKey);
        }
        else
        {
            // A BetterMods X that cannot be read as its own type still means: no second X.
            AddTitleAndClose(screen, composer, content, frame.TitleBar, HasBetterModsClose(composer) ? null : frame.Close);
        }

        int profileCount = plan.ProfileNames.Length;
        Action<int, EnumMouseButton> onTab = plan.OnTab;
        composer.AddUixButton(T("modsscreen-newprofile", UixModManagerText.NewProfile), () =>
        {
            onTab(profileCount, EnumMouseButton.Left);
            return true;
        }, B(plan.Sidebar.NewProfile), UixButtonVariant.Ghost, UixButtonSize.Sm, key: NewProfileKey, icon: UixIcon.Plus);
        ReParentLast(composer, content, NewProfileKey);
        composer.AddUixTooltipForLast(T("modsscreen-newprofile-tip", "A copy of the viewed profile"));

        Chips.Clear();
        foreach ((UixModChip chip, UixRect rect, string label) in plan.Chips)
        {
            UixModChip captured = chip;
            string key = ChipKeyPrefix + (int)chip;
            composer.AddUixChip(UixModManagerText.ChipText(label, 0), B(rect), null, UixChipSize.Md, selectable: true, selected: chip == Chip,
                onToggled: on => OnChip(screen, captured, on), key: key);
            ReParentLast(composer, content, key);
            if (composer.GetElement(key) is UixChip c)
            {
                c.Exclusive = true;
                while (Chips.Count <= (int)chip)
                {
                    Chips.Add(null);
                }
                Chips[(int)chip] = c;
            }
        }
        chipCounts = Array.Empty<int>();

        var chrome = new ModsLayoutChrome(composer.Api, ElementBounds.Fixed(0, 0, 1, 1), content, T("modsscreen-profiles", UixModManagerText.Profiles),
            plan.Hint, plan.Sidebar.GroupLabel, plan.Sidebar.Hint, frame.Divider, frame.StatusBar);
        composer.AddStaticElement(chrome, ChromeKey);
        ReParent(composer, chrome.Bounds, content);
        // The chrome is static (no per-frame pass): a layer shows its cut group label in full on hover (TY-06).
        var chromeTips = new ModsTextTipLayer(composer.Api, ElementBounds.Fixed(0, 0, 1, 1), chrome.Tips, () => chrome.TipOrigin);
        composer.AddInteractiveElement(chromeTips, ChromeKey + "-tips");
        ReParent(composer, chromeTips.Bounds, content);

        double footerLeft = plan.Buttons.Where(b => b.Style is not null).Select(b => (double)b.Rect.X).DefaultIfEmpty(frame.StatusBar.Right).Min();
        UixRect statusRect = new(frame.StatusBar.X + UixStatusBarStyles.TextInset, frame.StatusBar.Y + UixStatusBarStyles.PaddingTop,
            (float)Math.Max(0, footerLeft - UixModManagerLayout.Gap - frame.StatusBar.X - UixStatusBarStyles.TextInset),
            frame.StatusBar.Height - UixStatusBarStyles.PaddingTop);
        var statusBar = new ModsStatusBar(composer.Api, B(statusRect), () => ReadStatus(composer, bridge, manager), ApplyCounts);
        composer.AddInteractiveElement(statusBar, StatusKey);
        ReParent(composer, statusBar.Bounds, content);
    }

    /// <summary>
    /// The window's title bar ("Mods", hairline; none for a null <paramref name="titleBar"/>) and its close X, parented to
    /// <paramref name="parent"/> (rects in its coordinates): the shared close recipe (<c>button.close</c>, CO-01; compact 20, hit padded to
    /// 24 by <see cref="UixModManagerLayout.CloseHitSlop"/>, ST-03 / D27), a <see cref="UixButton"/> (Tab reaches it, Enter / Space press
    /// it) that goes home like Escape does (<see cref="MainMenuUi.GoHome"/>), with the "Close (Escape)" tooltip. A null
    /// <paramref name="closeRect"/> adds no close (BetterMods brings its own).
    /// </summary>
    private static void AddTitleAndClose(GuiScreenMods screen, GuiComposer composer, ElementBounds parent, UixRect? titleBar, UixRect? closeRect)
    {
        if (titleBar is { } bar)
        {
            composer.AddUixTitleBar(B(bar), null, MainMenuHost.ModsTitle, divider: true, key: TitleKey);
            ReParentLast(composer, parent, TitleKey);
            if (composer.GetElement(TitleKey) is UixTitleBar titleElement)
            {
                // The menu window does not move: a draggable bar would take every press on its strip (the close X's included) and
                // show the move cursor.
                titleElement.Draggable = false;
            }
        }
        if (closeRect is not { } close)
        {
            return;
        }
        ScreenManager? manager = screen.ScreenManager;
        composer.AddUixButton("", () => MainMenuUi.GoHome(manager), B(close), UixButtonVariant.Ghost, UixButtonSize.Sm, key: CloseKey,
            icon: UixIcon.Close);
        ReParentLast(composer, parent, CloseKey);
        if (composer.GetElement(CloseKey) is UixButton closeButton)
        {
            closeButton.StyleClass = UixCloseButtonStyles.ClassName;
            closeButton.HitSlop = UixModManagerLayout.CloseHitSlop;
        }
        composer.AddUixTooltipForLast(T("modsscreen-close", "Close (Escape)"));
    }

    /// <summary>
    /// The Mods window's title bar and close X where <see cref="TryApply"/> did not lay the screen out (BetterMods' native mod manager
    /// layout, BetterMods' classic arrangement in a window too small for the layout, the layout or the restyle off): user report
    /// 2026-12-08, the Mods window had no close X unlike Worlds and Settings.
    /// <list type="bullet">
    /// <item>Title strip (<see cref="UixModManagerLayout.TitleStrip"/>): the window grows by the strip at the top and the content box -
    /// with everything BetterMods and vanilla placed in it - moves down as one block; nothing is re-laid out, re-keyed or removed, so
    /// BetterMods' arrangement (and its native-layout contract) stays as it is. Only for a fixed-size background (vanilla
    /// <c>dialogBase</c>'s; a fit-to-children one would ignore the growth) that still keeps the main menu's bottom bar clear
    /// (<see cref="UixModManagerLayout.TitleStripFits"/>).</item>
    /// <item>Otherwise the close X alone, laid over the window's top right corner without growing it
    /// (<see cref="UixModManagerLayout.OverlayCloseRect"/>).</item>
    /// </list>
    /// All or nothing: on any failure every element it added is removed again, nothing is shifted and <see cref="TitlePart"/> is switched
    /// off for the activation (logged once) - never a title bar without its close. Call with the composer open (not composed), before
    /// the recompose. Returns true when it added the close. Never throws.
    /// </summary>
    public static bool AddTitleStrip(GuiScreenMods screen, GuiComposer composer, ElementBounds background, ElementBounds content,
        Dictionary<string, GuiElement> interactive, Dictionary<string, GuiElement> statics)
    {
        // BetterMods 1.2.8+ put its own close X on this screen (either arrangement): exactly one X, BetterMods' (restyled by
        // BetterModsCloseRestyle) - no strip, no growth.
        if (!ModsScreenState.Active(TitlePart) || composer.Composed || HasBetterModsClose(composer)
            || !MainMenuUi.TryGetRuntime(composer.Api, out _) || composer.GetElement(TitleKey) is not null || composer.GetElement(CloseKey) is not null)
        {
            return false;
        }
        var interactiveBefore = new HashSet<string>(interactive.Keys);
        var staticBefore = new HashSet<string>(statics.Keys);
        try
        {
            UixModsTitleStrip strip = UixModManagerLayout.TitleStrip(background.fixedWidth, content.fixedY);
            double screenHeight = screen.ScreenManager.GamePlatform.WindowSize.Height / (double)MainMenuUi.GuiScale;
            bool grow = background.verticalSizing == ElementSizing.Fixed
                && UixModManagerLayout.TitleStripFits(background.fixedHeight, strip.Shift, screenHeight, UixMainMenuScreenLayout.BarHeight);
            if (grow)
            {
                AddTitleAndClose(screen, composer, background, strip.TitleBar, strip.Close);
            }
            else
            {
                double padRight = Math.Max(0, background.fixedWidth - content.fixedWidth - content.fixedX);
                AddTitleAndClose(screen, composer, background, null, UixModManagerLayout.OverlayCloseRect(background.fixedWidth, padRight));
            }
            if (composer.GetElement(CloseKey) is null || (grow && composer.GetElement(TitleKey) is null))
            {
                throw new InvalidOperationException("the title bar or the close button was not added");
            }
            if (grow)
            {
                content.fixedY += strip.Shift;
                background.fixedHeight += strip.Shift;
            }
            return true;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(TitlePart, ex);
            RemoveAddedSince(composer, interactive, statics, interactiveBefore, staticBefore);
            return false;
        }
    }

    /// <summary>
    /// BetterMods put a close X on this composer: its <c>HasOwnClose</c> says so, or an element sits under its <c>CloseKey</c> whatever
    /// <c>HasOwnClose</c> says (never a second X). Never throws.
    /// </summary>
    private static bool HasBetterModsClose(GuiComposer composer)
    {
        if (ModsScreenState.Bridge is not { } bridge)
        {
            return false;
        }
        if (bridge.HasOwnClose(composer))
        {
            return true;
        }
        try
        {
            return bridge.CloseKey is { } key && composer.GetElement(key) is not null;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Removes (and disposes) every element added to the composer after the given key snapshots, with its bounds. Never throws.</summary>
    private static void RemoveAddedSince(GuiComposer composer, Dictionary<string, GuiElement> interactive, Dictionary<string, GuiElement> statics,
        HashSet<string> interactiveBefore, HashSet<string> staticBefore)
    {
        try
        {
            var added = new List<GuiElement>();
            foreach (string key in interactive.Keys.Where(k => !interactiveBefore.Contains(k)).ToList())
            {
                added.Add(interactive[key]);
                interactive.Remove(key);
            }
            foreach (string key in statics.Keys.Where(k => !staticBefore.Contains(k)).ToList())
            {
                added.Add(statics[key]);
                statics.Remove(key);
            }
            foreach (GuiElement element in added.Distinct())
            {
                element.Bounds?.ParentBounds?.ChildBounds.Remove(element.Bounds);
                composer.Bounds.ChildBounds.Remove(element.Bounds);
                try
                {
                    element.Dispose();
                }
                catch (Exception)
                {
                    // Never composed: nothing of note to release.
                }
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Logger.Warning("[BetterUIX] Mods screen title bar: could not remove its elements after the failure: {0}", ex.Message);
        }
    }

    // ---------- chips ----------

    private static void OnChip(GuiScreenMods screen, UixModChip chip, bool on)
    {
        if (!on)
        {
            return;
        }
        Chip = UixModListFilter.Select(Chip, chip);
        foreach (UixChip? c in Chips)
        {
            if (c is not null && !ReferenceEquals(c, Chips.ElementAtOrDefault((int)Chip)))
            {
                c.Selected = false;
            }
        }
        // A click handler inside the composer's walk: reload the cells on the next frame (as BetterMods' filter does).
        ICoreClientAPI? api = screen.ElementComposer?.Api;
        if (api is null)
        {
            return;
        }
        api.Event.EnqueueMainThreadTask(() =>
        {
            try
            {
                if (screen.IsOpened)
                {
                    ReloadForChip(screen, scrollToTop: true);
                }
            }
            catch (Exception ex)
            {
                ModsScreenState.Fail(Part, ex);
            }
        }, "betteruix-mods-chip");
    }

    /// <summary>Re-shows BetterMods' shown rows through the selected chip (cells, scrollbar heights, BetterMods' count / bulk state).</summary>
    private static void ReloadForChip(GuiScreenMods screen, bool scrollToTop)
    {
        GuiComposer? composer = screen.ElementComposer;
        if (composer?.GetCellList<ModCellEntry>(CellListKey) is not { } cells || Manager is not { } manager)
        {
            return;
        }
        cells.ReloadCells(UixModListFilter.Apply(shownByBetterMods, FactsOf, Chip));
        cells.Bounds.CalcWorldBounds();
        if (composer.GetScrollbar("scrollbar") is { } scrollbar && cells.Bounds.ParentBounds is { } clip)
        {
            clip.CalcWorldBounds();
            scrollbar.SetHeights((float)clip.fixedHeight, (float)cells.Bounds.fixedHeight);
            if (scrollToTop)
            {
                scrollbar.CurrentYPosition = 0f;
                scrollbar.TriggerChanged();
            }
        }
        manager.RefreshToolbar(screen);
    }

    /// <summary>The facts the chips read for a row (enabled = the row's state in the viewed profile).</summary>
    private static UixModFacts FactsOf(ModCellEntry entry) => FactsOf(entry, entry.Enabled);

    private static UixModFacts FactsOf(ModCellEntry entry, bool enabled)
    {
        ModInfo? info = entry.Mod?.Info;
        return new UixModFacts(enabled, HasUpdate(entry), info?.Type == EnumModType.Code, info?.Type == EnumModType.Content);
    }

    /// <summary>Whether BetterMods offers an update for the row (its card buttons; cached per row object).</summary>
    public static bool HasUpdate(ModCellEntry entry)
    {
        return updates.GetValue(entry, e =>
        {
            bool any = false;
            try
            {
                if (ModsScreenState.Bridge is { } bridge)
                {
                    any = bridge.Buttons(e).Any(b => UixModCardActions.Classify(b.ActionKind, b.Label) == UixModCardActionKind.Update);
                }
            }
            catch (Exception)
            {
                // No buttons readable: no update shown.
            }
            return new StrongBox<bool>(any);
        }).Value;
    }

    /// <summary>The status line and the chip counts, from BetterMods' rows and the shown cells' switches.</summary>
    private static (string, int[]) ReadStatus(GuiComposer composer, BetterModsBridge bridge, ModManagerBridge manager)
    {
        IReadOnlyList<ModCellEntry> all = manager.AllEntries();
        var on = new Dictionary<ModCellEntry, bool>(ReferenceEqualityComparer.Instance);
        if (composer.GetCellList<ModCellEntry>(CellListKey) is { } cells)
        {
            foreach (IGuiElementCell c in cells.elementCells)
            {
                if (c is GuiElementModCell mc && mc.cell is { } e)
                {
                    on[e] = mc.On;
                }
            }
        }
        List<UixModFacts> facts = all.Select(e => FactsOf(e, on.TryGetValue(e, out bool v) ? v : e.Enabled)).ToList();
        int enabled = facts.Count(f => f.Enabled);
        int updatesCount = facts.Count(f => f.HasUpdate);
        string? activeId = bridge.ActiveProfileId();
        string? applied = bridge.ProfileList().FirstOrDefault(p => p.Id == activeId).Name;
        return (UixModManagerText.Status(enabled, facts.Count, updatesCount, applied, StatusTexts()), UixModListFilter.Counts(facts));
    }

    private static UixModStatusTexts StatusTexts()
    {
        UixModStatusTexts english = UixModStatusTexts.English;
        return new UixModStatusTexts(T("modsscreen-status-enabled", english.Enabled), T("modsscreen-status-update", english.Update),
            T("modsscreen-status-updates", english.Updates), T("modsscreen-status-applied", english.Applied));
    }

    private static void ApplyCounts(int[] counts)
    {
        if (counts.SequenceEqual(chipCounts))
        {
            return;
        }
        chipCounts = counts;
        for (int i = 0; i < Chips.Count && i < counts.Length; i++)
        {
            Chips[i]?.SetText(UixModManagerText.ChipText(ChipLabel((UixModChip)i), counts[i]));
        }
    }

    private static string ChipLabel(UixModChip chip)
        => T("modsscreen-chip-" + chip.ToString().ToLowerInvariant(), UixModManagerText.ChipLabel(chip));

    // ---------- patches ----------

    /// <summary>
    /// <c>GuiScreenMods.LoadModCells</c> POSTFIX after <c>bettermods</c>: remembers BetterMods' shown rows and narrows them to the
    /// selected chip (cells are only created for what this returns, so vanilla's cell-index routing stays right).
    /// </summary>
    public static void LoadModCellsPostfix(List<ModCellEntry> __result)
    {
        if (__result is null || ModsScreenState.Bridge is null || Manager is null)
        {
            return;
        }
        try
        {
            shownByBetterMods = new List<ModCellEntry>(__result);
            // A chip other than All can only be selected while the layout showed its chips; if this build of the screen ends up
            // without the layout, TryApply's fallback shows every row again.
            if (Chip == UixModChip.All || !ModsScreenState.Active(Part) || BetterModsNativeLayout.Active)
            {
                return;
            }
            List<ModCellEntry> kept = UixModListFilter.Apply(__result, FactsOf, Chip);
            __result.Clear();
            __result.AddRange(kept);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>
    /// <c>ModsScreenProfileUi.ReloadShownCells</c> POSTFIX (BetterMods' filter-as-you-type reload): remembers its rows and re-applies
    /// the chip.
    /// </summary>
    public static void ReloadShownCellsPostfix(GuiScreenMods __0)
    {
        if (!RowMode || __0?.ElementComposer?.GetCellList<ModCellEntry>(CellListKey) is not { } cells)
        {
            return;
        }
        try
        {
            shownByBetterMods = cells.elementCells.OfType<GuiElementModCell>().Select(c => c.cell).Where(c => c is not null).ToList();
            if (Chip != UixModChip.All)
            {
                ReloadForChip(__0, scrollToTop: false);
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>BetterMods' tab strip render PREFIX: skipped while the sidebar list replaces it.</summary>
    public static bool TabsRenderPrefix(object __instance) => !IsReplaced(__instance);

    /// <summary>BetterMods' tab strip mouse-down / wheel PREFIXES: no input while the sidebar list replaces it.</summary>
    public static bool TabsInputPrefix(object __instance) => !IsReplaced(__instance);

    /// <summary>
    /// <c>GuiElementProfileTabs.TryGetTabRect</c> POSTFIX: while replaced, the sidebar item's rect, so BetterMods' rename / delete panel
    /// drops out of the item that was right-clicked.
    /// </summary>
    public static void TabRectPostfix(object __instance, int index, ref bool __result, ref double x, ref double y, ref double width, ref double height)
    {
        try
        {
            if (replacedTabs.TryGetValue(__instance, out ModsProfileList? list) && ModsScreenState.Active(Part)
                && list.TryGetItemRect(index, out double lx, out double ly, out double lw, out double lh))
            {
                x = lx;
                y = ly;
                width = lw;
                height = lh;
                __result = true;
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>True when the tab strip is replaced by the sidebar list (and the part is on).</summary>
    public static bool IsReplaced(object? tabs) => tabs is not null && replacedTabs.TryGetValue(tabs, out _) && ModsScreenState.Active(Part);

    /// <summary>
    /// BetterMods' bulk checkbox render PREFIX: the BetterUIX checkbox (<c>checkbox</c> / <c>checkbox.checked</c>, a check for all, a
    /// dash for some), centred on BetterMods' 25 px box. BetterMods' state, input and handler stay.
    /// </summary>
    public static bool BulkRenderPrefix(GuiElement __instance)
    {
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(Part) || Manager is not { } manager)
        {
            return true;
        }
        try
        {
            ICoreClientAPI? api = ModsCardPatch.Api(__instance);
            if (api is null || !MainMenuUi.TryGetRuntime(api, out UixRuntime? rt))
            {
                return true;
            }
            UixTheme theme = rt.Theme;
            UixTriState state = manager.BulkState(__instance);
            bool enabled = __instance is GuiElementControl control ? control.Enabled : true;
            UixStateStyles styles = UixStyleRegistry.Resolve(state == UixTriState.None ? UixFormStyles.CheckboxClass : UixFormStyles.CheckboxCheckedClass, theme);
            bool hot = enabled && __instance.Bounds.PointInside(api.Input.MouseX, api.Input.MouseY);
            UixVisual v = enabled ? (hot ? styles.Hover : styles.Normal) : styles.Disabled;
            float s = (float)ModsPaint.Scale;
            float side = UixFormMetrics.CheckSize * s;
            ElementBounds b = __instance.Bounds;
            var box = new UixRect((float)(b.absX + (b.OuterWidth - side) / 2), (float)(b.absY + (b.OuterHeight - side) / 2), side, side);
            rt.Shapes.Draw(v.ToShapeStyle(box, theme, s), UixZ.Base);
            if (state != UixTriState.None)
            {
                UixIconTexture icon = BulkIcon(api, state == UixTriState.All ? UixIcon.Check : UixIcon.Dash);
                icon.RenderCentered(box.CenterX, box.CenterY, v.TextColor.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f)), UixZ.Base);
            }
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            return true;
        }
    }

    /// <summary>
    /// BetterMods' bulk checkbox compose PREFIX: skips its embossed well in the static texture (the BetterUIX checkbox is drawn per
    /// frame by <see cref="BulkRenderPrefix"/>).
    /// </summary>
    public static bool BulkComposePrefix(GuiElement __instance)
    {
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(Part) || Manager is null)
        {
            return true;
        }
        try
        {
            __instance.Bounds.CalcWorldBounds();
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            return true;
        }
    }

    /// <summary>
    /// <c>GuiScreenMods.InitGui</c> PREFIX: rows are off while vanilla builds the screen (card heights); the InitGui postfix turns them
    /// on again when the layout applies, before the recompose that sizes the rows.
    /// </summary>
    public static void InitGuiPrefix() => RowMode = false;

    private static readonly Dictionary<UixIcon, (UixIconTexture Texture, double Scale)> BulkIcons = new();

    private static UixIconTexture BulkIcon(ICoreClientAPI api, UixIcon icon)
    {
        double s = ModsPaint.Scale;
        if (BulkIcons.TryGetValue(icon, out (UixIconTexture Texture, double Scale) entry) && Math.Abs(entry.Scale - s) < 1e-6)
        {
            return entry.Texture;
        }
        entry.Texture?.Dispose();
        var texture = new UixIconTexture(api);
        texture.Generate(icon, UixFormMetrics.CheckIconSize);
        BulkIcons[icon] = (texture, s);
        return texture;
    }

    // ---------- rows: menu and version ----------

    /// <summary>True while the rows' overflow menu is open or fading: row clicks under it are swallowed.</summary>
    public static bool MenuCoversRows => rowMenu is not null && rowMenu.TryGetTarget(out ModsRowMenu? m) && m.IsPopupVisible;

    /// <summary>Opens the rows' overflow menu under <paramref name="anchorPx"/> with the card's menu actions.</summary>
    public static bool OpenRowMenu(UixRect anchorPx, IReadOnlyList<ModsCardButton> buttons)
    {
        if (rowMenu is null || !rowMenu.TryGetTarget(out ModsRowMenu? menu) || buttons.Count == 0)
        {
            return false;
        }
        var items = new List<UixMenuItem>();
        var run = new List<Action?>();
        foreach (ModsCardButton b in buttons)
        {
            items.Add(new UixMenuItem
            {
                Label = b.Label,
                Icon = MenuIcon(UixModCardActions.Classify(b.ActionKind, b.Label)),
                Enabled = b.Clickable && b.Kind != ModsCardButtonKind.DisabledButton,
                Danger = false,
            });
            run.Add(b.OnClick);
        }
        menu.OpenFor(anchorPx, items, run);
        return true;
    }

    private static UixIcon? MenuIcon(UixModCardActionKind kind) => kind switch
    {
        UixModCardActionKind.Settings => UixIcon.Settings,
        UixModCardActionKind.OpenPage => UixIcon.ExternalLink,
        UixModCardActionKind.AddShortcut => UixIcon.Bookmark,
        UixModCardActionKind.Update => UixIcon.Download,
        UixModCardActionKind.FixDependencies => UixIcon.AlertTriangle,
        UixModCardActionKind.CopySteamOptions => UixIcon.Copy,
        UixModCardActionKind.PurgeVersions => UixIcon.Trash,
        _ => null,
    };

    // ---------- helpers ----------

    /// <summary>Drops the session state (patches removed / re-applied).</summary>
    public static void Reset()
    {
        Manager = null;
        RowMode = false;
        Chip = UixModChip.All;
        replacedTabs = new ConditionalWeakTable<object, ModsProfileList>();
        updates = new ConditionalWeakTable<ModCellEntry, StrongBox<bool>>();
        rowMenu = null;
        Chips.Clear();
        shownByBetterMods = new List<ModCellEntry>();
        chipCounts = Array.Empty<int>();
        foreach ((UixIconTexture texture, _) in BulkIcons.Values)
        {
            try
            {
                texture.Dispose();
            }
            catch (Exception)
            {
                // The GL context may be gone.
            }
        }
        BulkIcons.Clear();
    }

    private static string T(string key, string fallback) => MainMenuUi.Text("betteruix:" + key, fallback);

    private static int Index(IReadOnlyList<(string Id, string Name)> profiles, string? id)
    {
        for (int i = 0; i < profiles.Count; i++)
        {
            if (id is not null && string.Equals(profiles[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private static void AddButton(List<(GuiElementTextButton, string)> list, GuiComposer composer, string key, string? text)
    {
        if (composer.GetElement(key) is GuiElementTextButton b && b.Visible)
        {
            list.Add((b, text ?? b.Text ?? ""));
        }
    }

    /// <summary>A text button's width for <paramref name="text"/>: the wider of the theme label and vanilla's own measure.</summary>
    private static double ButtonWidth(UixTheme theme, string text)
    {
        double s = ModsPaint.Scale;
        CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight, theme.Colors.Text);
        double themed = ModsPaint.Width(font, text) / s;
        double vanilla = CairoFont.SmallButtonText().GetTextExtents(text ?? "").Width / s + 1;
        return UixModManagerLayout.ButtonWidth(Math.Max(themed, vanilla));
    }

    private static CairoFont HeadingFont(UixTheme theme)
        => ModsPaint.Font(theme, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight, theme.Colors.Text);

    private static double HeadingLineHeight(CairoFont font)
    {
        FontExtents e = font.GetFontExtents();
        return Math.Ceiling(e.Height / ModsPaint.Scale);
    }

    private static CairoFont Recoloured(CairoFont font, UixColor color)
    {
        double alpha = font.Color is { Length: >= 4 } c ? c[3] : 1.0;
        return font.Clone().WithColor(color.WithAlpha((float)(color.A * alpha)).ToDoubles());
    }

    private static ElementBounds B(UixRect r) => ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);

    /// <summary>
    /// Puts bounds at a content-box rect (fixed size, no alignment, no offsets, no padding). Clears the margin BetterMods' alignment
    /// left behind (<see cref="UixBoundsPlacement"/>): without that, the CenterFixed Apply Profile stayed centred over the list and the
    /// RightFixed header and footer buttons were pushed out of the window.
    /// </summary>
    private static void Place(ElementBounds b, UixRect r) => UixBoundsPlacement.PlaceFixed(b, r.X, r.Y, r.Width, r.Height);

    /// <summary>A text button at a rect: its own bounds and the label bounds vanilla copies them from in BeforeCalcBounds.</summary>
    private static void PlaceButton(GuiElementTextButton button, UixRect r)
    {
        Place(button.Bounds, r);
        if (buttonText is not null && buttonText(button) is { } label)
        {
            label.Bounds.fixedWidth = r.Width;
            label.Bounds.fixedHeight = r.Height;
            label.Bounds.fixedPaddingX = 0;
            label.Bounds.fixedPaddingY = 0;
        }
    }

    private static void ReParent(GuiComposer composer, ElementBounds bounds, ElementBounds parent)
    {
        composer.Bounds.ChildBounds.Remove(bounds);
        bounds.ParentBounds = null;
        parent.WithChild(bounds);
    }

    private static void ReParentLast(GuiComposer composer, ElementBounds content, string key)
    {
        if (composer.GetElement(key) is { } element)
        {
            ReParent(composer, element.Bounds, content);
        }
    }

    /// <summary>Moves the given keys to the front of the composer's interactive elements (press order).</summary>
    private static void MoveFirst(Dictionary<string, GuiElement> interactive, params string[] keys)
    {
        var first = keys.Where(interactive.ContainsKey).Select(k => new KeyValuePair<string, GuiElement>(k, interactive[k])).ToList();
        var rest = interactive.Where(kv => !keys.Contains(kv.Key)).ToList();
        interactive.Clear();
        foreach (KeyValuePair<string, GuiElement> kv in first.Concat(rest))
        {
            interactive.Add(kv.Key, kv.Value);
        }
    }
}
