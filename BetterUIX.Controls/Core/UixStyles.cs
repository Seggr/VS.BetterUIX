using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;

namespace BetterUIX.Controls.Core;

/// <summary>The computed visual for each interaction state of one style class.</summary>
public sealed record UixStateStyles(UixVisual Normal, UixVisual Hover, UixVisual Active, UixVisual Disabled)
{
    /// <summary>Same visual in every state.</summary>
    public static UixStateStyles Uniform(UixVisual visual) => new(visual, visual, visual, visual);

    /// <summary>Picks the visual for a state. Focused uses Normal; the focus ring is drawn separately.</summary>
    public UixVisual Resolve(UixInteractionState state) => state switch
    {
        UixInteractionState.Hover => Hover,
        UixInteractionState.Active => Active,
        UixInteractionState.Disabled => Disabled,
        _ => Normal,
    };
}

/// <summary>
/// A named style class, like a CSS class: a function of the theme that yields per-state visuals.
/// Results are cached per theme instance (themes are immutable records).
/// </summary>
public sealed class UixVariant
{
    private readonly Func<UixTheme, UixStateStyles> build;
    private UixTheme? cachedTheme;
    private UixStateStyles? cachedStyles;

    public UixVariant(string name, Func<UixTheme, UixStateStyles> build)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A variant needs a name.", nameof(name));
        }
        Name = name;
        this.build = build ?? throw new ArgumentNullException(nameof(build));
    }

    public string Name { get; }

    public UixStateStyles Resolve(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (!ReferenceEquals(theme, cachedTheme) || cachedStyles is null)
        {
            cachedStyles = build(theme);
            cachedTheme = theme;
        }
        return cachedStyles;
    }
}

/// <summary>
/// Registry of style classes. Built-in classes: <c>button.primary</c>, <c>button.secondary</c>,
/// <c>button.outline</c>, <c>button.ghost</c>, <c>button.danger</c>, <c>card</c>, <c>card.raised</c>,
/// <c>input</c>, <c>input.invalid</c>, <c>checkbox</c>, <c>checkbox.checked</c>, <c>radio</c>,
/// <c>radio.checked</c>, <c>switch</c>, <c>switch.checked</c>, <c>slider</c>, <c>label</c>, <c>nav</c>, <c>nav.item</c>,
/// <c>nav.item.selected</c> (vertical tab / nav list items, <see cref="UixNavigationStyles"/>), <c>tabs.item</c>, <c>tabs.segment</c>,
/// <c>accordion.header</c>, <c>list.row</c>, <c>table.row</c>, <c>menu.item</c>, <c>menu.item.danger</c>, <c>picker.cell</c> (item hover /
/// pressed states, audit ST-01), <c>statusbar</c> (window status bar
/// strip, <see cref="UixStatusBarStyles"/>),
/// <c>badge.{variant}</c>, <c>alert.{tone}</c>, <c>callout.{tone}</c>, <c>chip</c>, <c>chip.selected</c>, <c>panel</c>,
/// <c>button.ornate.{palette}</c> (one per <see cref="UixOrnatePalette.All"/>; fixed colours, the theme is ignored),
/// <c>input.stepper</c> (number editor step halves), <c>slot</c>, <c>slot.selected</c> (slot frames, <see cref="UixSlotStyles.ClassName"/>), <c>slot.tinted</c> (bag-colour tint layer of slots, <see cref="UixSlotStyles.TintedClass"/>), <c>slot.tag</c>, <c>currency</c>, <c>auction.cell</c>, <c>auction.cell.selected</c>,
/// <c>auction.cell.icon</c> (trade looks, <see cref="UixTradeStyles"/>), <c>chat.tab</c>, <c>chat.tab.active</c>, <c>chat.unread</c>,
/// <c>chat.input</c>, <c>chat.input.group</c> (chat looks, <see cref="UixChatStyles"/>), <c>hint.info</c>, <c>hotkey.well</c>, <c>status.ok</c>,
/// <c>status.error</c> (tool dialog looks, <see cref="UixToolDialogStyles"/>), <c>toggle</c>, <c>toggle.on</c>, <c>dropdown</c>, <c>dropdown.menu</c>,
/// <c>dropdown.option</c>, <c>dropdown.option.selected</c>, <c>slider.track</c>, <c>slider.fill</c>, <c>slider.value</c>, <c>slider.alarm</c> (castable vanilla controls, <see cref="UixVanillaControlStyles"/>),
/// <c>nutrition.fruit</c>, <c>nutrition.vegetable</c>, <c>nutrition.grain</c>, <c>nutrition.protein</c>, <c>nutrition.dairy</c>, <c>nutrition.track</c>,
/// <c>nutrition.tooltip</c> (HUD nutrition bar, <see cref="UixNutritionBarStyles"/>), <c>mainmenu.credits.name</c>,
/// <c>mainmenu.credits.heading</c>, <c>mainmenu.credits.title</c>, <c>mainmenu.credits.subtitle</c>, <c>mainmenu.credits.subheading</c>, <c>mainmenu.credits.role</c>, <c>mainmenu.footer</c>, <c>mainmenu.greeting</c>, <c>mainmenu.greeting.close</c>, <c>mainmenu.bar</c>, <c>mainmenu.worldtabs</c>, <c>mainmenu.worldtab</c>, <c>mainmenu.worldtab.active</c>, <c>mainmenu.home.scrim</c>, <c>mainmenu.login.background</c> (main menu welcome screen and account screens, <see cref="UixMainMenuStyles"/>),
/// <c>scrollbar.track</c>, <c>scrollbar.thumb</c> (every themed scrollbar, <see cref="UixScrollbarStyles"/>).
/// Main menu round 2 (registered from their own files): the Worlds window's classes (<see cref="UixWorldsStyles"/>: <c>worlds.list</c>,
/// <c>worlds.row</c>, <c>worlds.row.selected</c>, <c>worlds.row.error</c>, <c>worlds.row.icon</c>, <c>worlds.tooltip</c>, <c>worlds.empty</c>,
/// <c>worlds.scrim</c>; its sub-screens' <see cref="UixWorldEditStyles"/>: <c>worldedit.header</c>, <c>worldedit.section</c>, <c>worldedit.row</c>,
/// <c>worldedit.row.disabled</c>, <c>worldedit.row.mod</c>, <c>worldedit.facts</c>, <c>worldedit.playstyle</c>, <c>worldedit.playstyle.selected</c>,
/// <c>worldedit.playstyle.disabled</c>), the main-menu Settings
/// screen's (<see cref="UixMainMenuSettingsStyles"/>) and the BetterMods Mods screen restyle's (<see cref="UixModsScreenStyles"/>: <c>mods.card</c>, <c>mods.card.selected</c>,
/// <c>mods.card.off</c>, <c>mods.card.error</c>, <c>mods.card.icon</c>, <c>mods.card.version</c>, <c>mods.cardbutton</c>, <c>mods.cardbutton.warning</c>,
/// <c>mods.cardbutton.disabled</c>, <c>mods.profiletab</c>, <c>mods.profiletab.viewed</c>, <c>mods.profiletab.applied</c>, <c>mods.detail</c>, <c>mods.empty</c>,
/// <c>mods.version.remote</c>, <c>mods.updatestatus</c>, <c>mods.profile.accent</c>, <c>mods.bulk.mixed</c>); BetterMods' popups and screens (<see cref="UixBetterModsStyles"/>: <c>bettermods.scrim</c>,
/// <c>bettermods.body</c>, <c>bettermods.link</c>, <c>bettermods.header</c>, <c>bettermods.status</c>, <c>bettermods.popup</c>, <c>bettermods.browse.row</c>,
/// <c>bettermods.browse.logo</c>, <c>bettermods.menu.entry</c>); the world loading screens (<see cref="UixLoadingScreenStyles"/>: <c>loading.panel</c>,
/// <c>loading.panel.error</c>, <c>loading.status</c>, <c>loading.logline</c>, <c>loading.logline.meta</c>, <c>loading.logline.error</c>,
/// <c>loading.message</c>, <c>loading.title</c>, <c>loading.reason</c>, <c>loading.backdrop</c>); the in-game pause menu (<see cref="UixPauseMenuStyles"/>:
/// <c>pause.scrim</c>, <c>pause.panel</c>, <c>pause.heading</c>, <c>pause.status</c>, <c>pause.status.ok</c>, <c>pause.status.warn</c>,
/// <c>pause.body</c>); the cinematic title cards (<see cref="UixTitleCardStyles"/>: <c>titlecard.title</c>, <c>titlecard.title.storm</c>,
/// <c>titlecard.subtitle</c>, <c>titlecard.rule</c>, <c>titlecard.scrim</c>); the cinematic transitions (<see cref="UixCinematicStyles"/>:
/// <c>cinematic.fade</c>, <c>cinematic.letterbox</c>); HydrateOrDiedrate's nutrition-deficit strip on the satiety bar
/// (<see cref="UixHydrateOrDiedrateDeficitStyles"/>: <c>hud.statbar.hydrateordiedrate.nutritiondeficitstatbar</c>); the world map's layer
/// sidebar rows (<see cref="UixMapSidebarStyles"/>: <c>map.sidebar.row</c>).
/// Registering an existing name replaces it (restyles every element using that class).
/// </summary>
public static class UixStyleRegistry
{
    private static readonly Dictionary<string, UixVariant> Variants = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Classes registered through the modder API (<c>BetterUIX.Api.BetterUixApi.RegisterStyle</c>): name to (owner mod id, build).</summary>
    private static readonly Dictionary<string, (string Owner, Func<UixTheme, UixStateStyles> Build)> Retained = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Gate = new();
    private static int generation;

    /// <summary>The <c>dropdown.option.selected</c> variant made by <see cref="Store"/>; any other one in the registry is an override.</summary>
    private static UixVariant? derivedOptionSelected;

    /// <summary>
    /// Bumped on every change of the registry (register, reset, style-document reload); caches of resolved class styles
    /// (<see cref="UixElement.ResolveStyles"/>, <see cref="UixVariant"/> results captured elsewhere) compare it to stay current.
    /// </summary>
    public static int Generation => System.Threading.Volatile.Read(ref generation);

    static UixStyleRegistry()
    {
        RegisterBuiltIns();
    }

    public static void Register(string name, Func<UixTheme, UixStateStyles> build)
    {
        var variant = new UixVariant(name, build);
        lock (Gate)
        {
            Store(variant);
        }
    }

    /// <summary>
    /// Puts a variant into the registry; the caller holds <see cref="Gate"/>. A new <c>dropdown.option</c> also gets a new
    /// <c>dropdown.option.selected</c> derived from it (<see cref="UixVanillaControlStyles.DropDownOptionSelected"/>), unless that class
    /// was registered on its own. This is also how the built-in <c>dropdown.option.selected</c> is made.
    /// </summary>
    private static void Store(UixVariant variant)
    {
        Variants[variant.Name] = variant;
        if (string.Equals(variant.Name, UixVanillaControlStyles.DropDownOptionClass, StringComparison.OrdinalIgnoreCase)
            && (!Variants.TryGetValue(UixVanillaControlStyles.DropDownOptionSelectedClass, out UixVariant? selected)
                || ReferenceEquals(selected, derivedOptionSelected)))
        {
            derivedOptionSelected = new UixVariant(UixVanillaControlStyles.DropDownOptionSelectedClass,
                theme => UixVanillaControlStyles.DropDownOptionSelected(theme, variant.Resolve(theme)));
            Variants[derivedOptionSelected.Name] = derivedOptionSelected;
        }
        generation++;
    }

    /// <summary>
    /// Registers a data-defined class (a parsed <c>UixVisualJson</c> document) under <see cref="UixStyleDocument.Name"/>,
    /// usable by name like the built-in classes and re-resolved per theme (token colours follow the preset).
    /// The base class, when the document names one, is captured now: it must already be registered
    /// (<see cref="KeyNotFoundException"/> otherwise), and a document may name itself as base to restyle a class on top
    /// of its current definition. Later re-registrations of the base do not affect this class. That includes a document for
    /// <c>dropdown.option.selected</c> based on itself: it keeps the <c>dropdown.option</c> look of the time it was loaded, so the
    /// document for <c>dropdown.option</c> has to load first (files load in name order: <c>dropdown.option.json</c> comes before
    /// <c>dropdown.option.selected.json</c>), and it still keeps the look it was first based on when an edited <c>dropdown.option</c>
    /// document is reloaded in the same game session.
    /// </summary>
    public static void Register(UixStyleDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        UixVariant? baseVariant = null;
        if (document.Base is { } baseName && !TryGet(baseName, out baseVariant))
        {
            throw new KeyNotFoundException($"Style '{document.Name}': unknown base style class '{baseName}'.");
        }
        Register(document.Name, theme => document.Resolve(theme, baseVariant?.Resolve(theme)));
    }

    public static bool TryGet(string name, out UixVariant variant)
    {
        lock (Gate)
        {
            return Variants.TryGetValue(name, out variant!);
        }
    }

    /// <summary>Resolves a class for a theme. Throws for unknown classes.</summary>
    public static UixStateStyles Resolve(string name, UixTheme theme)
    {
        if (!TryGet(name, out UixVariant variant))
        {
            throw new KeyNotFoundException($"Unknown BetterUIX style class '{name}'.");
        }
        return variant.Resolve(theme);
    }

    /// <summary>
    /// Restores the built-in classes and drops custom registrations (style files, plain <see cref="Register(string, Func{UixTheme, UixStateStyles})"/>
    /// calls). Classes other mods registered through the modder API (<c>BetterUixApi.RegisterStyle</c>) are re-applied on top, so one
    /// caller's reset never wipes another mod's classes.
    /// </summary>
    public static void ResetToBuiltIns()
    {
        lock (Gate)
        {
            Variants.Clear();
            generation++;
        }
        RegisterBuiltIns();
        lock (Gate)
        {
            foreach (KeyValuePair<string, (string Owner, Func<UixTheme, UixStateStyles> Build)> pair in Retained)
            {
                Store(new UixVariant(pair.Key, pair.Value.Build));
            }
            generation++;
        }
    }

    /// <summary>
    /// Registers <paramref name="name"/> for <paramref name="owner"/> (a mod id) so it survives <see cref="ResetToBuiltIns"/>.
    /// Name validation (the <c>modid:</c> prefix) is the caller's job (<c>BetterUIX.Api.UixApiValidation</c>).
    /// </summary>
    internal static void RegisterRetained(string owner, string name, Func<UixTheme, UixStateStyles> build)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(build);
        lock (Gate)
        {
            Retained[name] = (owner, build);
            Store(new UixVariant(name, build));
        }
    }

    /// <summary>Removes every retained class of <paramref name="owner"/> (and its registration); returns how many.</summary>
    internal static int RemoveRetained(string owner)
    {
        var names = new List<string>();
        lock (Gate)
        {
            foreach (KeyValuePair<string, (string Owner, Func<UixTheme, UixStateStyles> Build)> pair in Retained)
            {
                if (string.Equals(pair.Value.Owner, owner, StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(pair.Key);
                }
            }
            foreach (string name in names)
            {
                Retained.Remove(name);
                Variants.Remove(name);
                generation++;
            }
        }
        return names.Count;
    }

    /// <summary>The retained class names of <paramref name="owner"/>.</summary>
    internal static IReadOnlyList<string> RetainedNames(string owner)
    {
        var names = new List<string>();
        lock (Gate)
        {
            foreach (KeyValuePair<string, (string Owner, Func<UixTheme, UixStateStyles> Build)> pair in Retained)
            {
                if (string.Equals(pair.Value.Owner, owner, StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(pair.Key);
                }
            }
        }
        return names;
    }

    private static void RegisterBuiltIns()
    {
        foreach (UixButtonVariant v in Enum.GetValues<UixButtonVariant>())
        {
            UixButtonVariant captured = v;
            Register(UixButtonStyles.ClassName(captured), theme => UixButtonStyles.For(captured, theme));
        }
        foreach (UixOrnatePalette palette in UixOrnatePalette.All)
        {
            UixOrnatePalette captured = palette;
            Register(UixOrnateButtonStyles.ClassName(captured), _ => UixOrnateButtonStyles.For(captured));
        }
        Register(UixCloseButtonStyles.ClassName, UixCloseButtonStyles.Close);
        Register(UixCardStyles.DefaultClass, theme => UixCardStyles.Card(theme, raised: false));
        Register(UixCardStyles.RaisedClass, theme => UixCardStyles.Card(theme, raised: true));
        Register(UixFormStyles.InputClass, theme => UixFormStyles.Input(theme, invalid: false));
        Register(UixFormStyles.InputInvalidClass, theme => UixFormStyles.Input(theme, invalid: true));
        Register(UixFormStyles.CheckboxClass, theme => UixFormStyles.Checkbox(theme, isChecked: false));
        Register(UixFormStyles.CheckboxCheckedClass, theme => UixFormStyles.Checkbox(theme, isChecked: true));
        Register(UixFormStyles.RadioClass, theme => UixFormStyles.Radio(theme, isChecked: false));
        Register(UixFormStyles.RadioCheckedClass, theme => UixFormStyles.Radio(theme, isChecked: true));
        Register(UixFormStyles.SwitchClass, theme => UixFormStyles.Switch(theme, isChecked: false));
        Register(UixFormStyles.SwitchCheckedClass, theme => UixFormStyles.Switch(theme, isChecked: true));
        Register(UixFormStyles.SliderClass, UixFormStyles.SliderThumb);
        Register(UixFormStyles.LabelClass, UixFormStyles.Label);
        Register(UixFormStyles.LabelMutedClass, UixFormStyles.LabelMuted);
        Register(UixFormStyles.LabelDangerClass, UixFormStyles.LabelDanger);
        Register(UixFormStyles.InputActionClass, UixFormStyles.InputAction);
        Register(UixSelectionStyles.NavClass, UixSelectionStyles.Nav);
        Register(UixNavigationStyles.ItemClass, UixNavigationStyles.Item);
        Register(UixNavigationStyles.ItemSelectedClass, UixNavigationStyles.ItemSelected);
        Register(UixNavigationStyles.HeadingClass, UixNavigationStyles.Heading);
        Register(UixNavigationStyles.ScrollArrowClass, UixNavigationStyles.ScrollArrow);
        Register(UixStatusBarStyles.StatusBarClass, UixStatusBarStyles.StatusBar);
        foreach (UixBadgeVariant v in Enum.GetValues<UixBadgeVariant>())
        {
            UixBadgeVariant captured = v;
            Register(UixFeedbackStyles.BadgeClass(captured), theme => UixFeedbackStyles.Badge(captured, theme));
        }
        foreach (UixFeedbackTone tone in Enum.GetValues<UixFeedbackTone>())
        {
            UixFeedbackTone captured = tone;
            Register(UixFeedbackStyles.AlertClass(captured, callout: false), theme => UixFeedbackStyles.Alert(captured, false, theme));
            Register(UixFeedbackStyles.AlertClass(captured, callout: true), theme => UixFeedbackStyles.Alert(captured, true, theme));
        }
        Register(UixFeedbackStyles.ChipClass, theme => UixFeedbackStyles.Chip(theme, selected: false));
        Register(UixFeedbackStyles.ChipSelectedClass, theme => UixFeedbackStyles.Chip(theme, selected: true));
        Register(UixFeedbackStyles.PanelClass, UixFeedbackStyles.Panel);
        // Library helper looks (audit CL-01, wave 3): one-state classes whose defaults are the former helper visuals.
        Register(UixFeedbackStyles.TooltipClass, theme => UixStateStyles.Uniform(UixFeedbackStyles.Tooltip(theme)));
        Register(UixFeedbackStyles.ToastClass, theme => UixStateStyles.Uniform(UixFeedbackStyles.Toast(theme)));
        Register(UixFeedbackStyles.ProgressTrackClass, theme => UixStateStyles.Uniform(UixFeedbackStyles.ProgressTrack(theme)));
        foreach (UixFeedbackTone tone in Enum.GetValues<UixFeedbackTone>())
        {
            UixFeedbackTone captured = tone;
            Register(UixFeedbackStyles.ProgressBarClass(captured), theme => UixStateStyles.Uniform(UixFeedbackStyles.ProgressBar(theme, captured)));
        }
        Register(UixFeedbackStyles.SkeletonClass, theme => UixStateStyles.Uniform(UixFeedbackStyles.Skeleton(theme)));
        Register(UixFeedbackStyles.ShimmerClass, UixFeedbackStyles.ShimmerStyles);
        Register(UixFeedbackStyles.DividerClass, UixFeedbackStyles.DividerStyles);
        Register(UixSelectionStyles.PopoverClass, theme => UixStateStyles.Uniform(UixSelectionStyles.Popover(theme)));
        Register(UixSelectionStyles.MenuClass, theme => UixStateStyles.Uniform(UixSelectionStyles.StaticMenu(theme)));
        Register(UixSelectionStyles.ContextAreaClass, theme => UixStateStyles.Uniform(UixSelectionStyles.ContextArea(theme)));
        Register(UixNavigationStyles.TabsTrackClass, theme => UixStateStyles.Uniform(UixNavigationStyles.Track(theme)));
        Register(UixNavigationStyles.TabsThumbClass, theme => UixStateStyles.Uniform(UixNavigationStyles.Thumb(theme)));
        Register(UixNavigationStyles.TabsIndicatorClass, UixNavigationStyles.IndicatorStyles);
        // Item interaction states of composite controls (audit ST-01, wave 5): defaults are the former hover washes plus a pressed state.
        Register(UixNavigationStyles.TabItemClass, UixNavigationStyles.TabItem);
        Register(UixNavigationStyles.SegmentClass, UixNavigationStyles.Segment);
        Register(UixNavigationStyles.TabScrollArrowClass, UixNavigationStyles.TabScrollArrow);
        Register(UixNavigationStyles.AccordionHeaderClass, UixNavigationStyles.AccordionHeader);
        Register(UixDataStyles.ListRowClass, UixDataStyles.ListRow);
        Register(UixDataStyles.TableRowClass, UixDataStyles.TableRow);
        Register(UixSelectionStyles.MenuItemClass, theme => UixSelectionStyles.MenuItem(theme, danger: false));
        Register(UixSelectionStyles.MenuItemDangerClass, theme => UixSelectionStyles.MenuItem(theme, danger: true));
        Register(UixDataStyles.PickerCellClass, UixDataStyles.PickerCell);
        Register(UixModalStyles.ScrimClass, UixModalStyles.Scrim);
        Register(UixNumberEditor.StepperClass, UixNumberEditor.StepperStyles);
        Register(UixSlotStyles.ClassName, UixSlotStyles.Slot);
        Register(UixSlotStyles.SelectedClass, UixSlotStyles.SlotSelected);
        Register(UixSlotStyles.TintedClass, UixSlotStyles.Tinted);
        Register(UixTradeStyles.SlotTagClass, UixTradeStyles.SlotTag);
        Register(UixTradeStyles.CurrencyClass, UixTradeStyles.Currency);
        Register(UixTradeStyles.AuctionCellClass, theme => UixTradeStyles.AuctionCell(theme, selected: false));
        Register(UixTradeStyles.AuctionCellSelectedClass, theme => UixTradeStyles.AuctionCell(theme, selected: true));
        Register(UixTradeStyles.AuctionIconClass, UixTradeStyles.AuctionIcon);
        Register(UixChatStyles.TabClass, UixChatStyles.Tab);
        Register(UixChatStyles.TabActiveClass, UixChatStyles.TabActive);
        Register(UixChatStyles.UnreadClass, UixChatStyles.Unread);
        Register(UixChatStyles.InputClass, UixChatStyles.Input);
        Register(UixChatStyles.InputGroupClass, UixChatStyles.InputGroup);
        Register(UixToolDialogStyles.InfoClass, UixToolDialogStyles.Info);
        Register(UixToolDialogStyles.HotkeyWellClass, UixToolDialogStyles.HotkeyWell);
        Register(UixToolDialogStyles.StatusOkClass, theme => UixToolDialogStyles.Status(theme, error: false));
        Register(UixToolDialogStyles.StatusErrorClass, theme => UixToolDialogStyles.Status(theme, error: true));
        Register(UixVanillaControlStyles.ToggleClass, theme => UixVanillaControlStyles.Toggle(theme, on: false));
        Register(UixVanillaControlStyles.ToggleOnClass, theme => UixVanillaControlStyles.Toggle(theme, on: true));
        Register(UixVanillaControlStyles.DropDownClass, UixVanillaControlStyles.DropDown);
        Register(UixVanillaControlStyles.DropDownMenuClass, UixVanillaControlStyles.DropDownMenu);
        Register(UixVanillaControlStyles.DropDownOptionClass, UixVanillaControlStyles.DropDownOption); // also makes dropdown.option.selected (Store)
        Register(UixVanillaControlStyles.SliderTrackClass, UixVanillaControlStyles.SliderTrack);
        Register(UixVanillaControlStyles.SliderFillClass, UixVanillaControlStyles.SliderFill);
        Register(UixVanillaControlStyles.SliderValueClass, UixVanillaControlStyles.SliderValue);
        Register(UixVanillaControlStyles.SliderAlarmClass, UixVanillaControlStyles.SliderAlarm);
        foreach (UixNutritionCategory category in Enum.GetValues<UixNutritionCategory>())
        {
            UixNutritionCategory captured = category;
            Register(UixNutritionBarStyles.ClassName(captured), theme => UixNutritionBarStyles.Segment(theme, captured));
        }
        Register(UixNutritionBarStyles.TrackClass, UixNutritionBarStyles.Track);
        Register(UixNutritionBarStyles.TooltipClass, UixNutritionBarStyles.Tooltip);
        Register(UixItemTooltipStyles.CardClass, UixItemTooltipStyles.CardStyles);
        Register(UixMainMenuStyles.CreditsNameClass, UixMainMenuStyles.CreditsName);
        Register(UixMainMenuStyles.CreditsHeadingClass, UixMainMenuStyles.CreditsHeading);
        Register(UixMainMenuStyles.CreditsTitleClass, UixMainMenuStyles.CreditsTitle);
        Register(UixMainMenuStyles.CreditsSubtitleClass, UixMainMenuStyles.CreditsSubtitle);
        Register(UixMainMenuStyles.CreditsSubheadingClass, UixMainMenuStyles.CreditsSubheading);
        Register(UixMainMenuStyles.CreditsRoleClass, UixMainMenuStyles.CreditsRole);
        Register(UixMainMenuStyles.FooterClass, UixMainMenuStyles.Footer);
        Register(UixMainMenuStyles.GreetingClass, UixMainMenuStyles.Greeting);
        Register(UixMainMenuStyles.GreetingCloseClass, UixMainMenuStyles.GreetingClose);
        Register(UixMainMenuStyles.BarClass, UixMainMenuStyles.Bar);
        Register(UixMainMenuStyles.WorldTabsClass, UixMainMenuStyles.WorldTabs);
        Register(UixMainMenuStyles.WorldTabClass, UixMainMenuStyles.WorldTab);
        Register(UixMainMenuStyles.WorldTabActiveClass, UixMainMenuStyles.WorldTabActive);
        Register(UixMainMenuStyles.HomeScrimClass, UixMainMenuStyles.HomeScrim);
        Register(UixMainMenuStyles.LoginBackgroundClass, UixMainMenuStyles.LoginBackground);
        Register(UixScrollbarStyles.TrackClass, UixScrollbarStyles.Track);
        Register(UixScrollbarStyles.ThumbClass, UixScrollbarStyles.Thumb);

        // Main menu round 2: each feature registers its own classes in its own file (no shared edits here).
        UixWorldsStyles.RegisterBuiltIns();
        UixMainMenuSettingsStyles.RegisterBuiltIns();
        UixSettingsStyles.RegisterBuiltIns();
        UixModsScreenStyles.RegisterBuiltIns();
        UixBetterModsStyles.RegisterBuiltIns();
        UixLoadingScreenStyles.RegisterBuiltIns();
        UixPauseMenuStyles.RegisterBuiltIns();
        UixWindowPartStyles.RegisterBuiltIns();
        UixTutorialHudStyles.RegisterBuiltIns();
        UixBossBarLabelStyles.RegisterBuiltIns();
        UixHudToolModeStyles.RegisterBuiltIns();
        UixTitleCardStyles.RegisterBuiltIns();
        UixCinematicStyles.RegisterBuiltIns();
        UixSlotHintStyles.RegisterBuiltIns();
        UixRecipePreviewStyles.RegisterBuiltIns();
        UixFlatListGroupStyles.RegisterBuiltIns();
        UixHydrateOrDiedrateDeficitStyles.RegisterBuiltIns();
        UixMapSidebarStyles.RegisterBuiltIns();
    }
}
