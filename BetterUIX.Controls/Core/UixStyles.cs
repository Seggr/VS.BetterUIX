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
/// <c>radio.checked</c>, <c>switch</c>, <c>switch.checked</c>, <c>slider</c>, <c>label</c>, <c>nav</c>,
/// <c>badge.{variant}</c>, <c>alert.{tone}</c>, <c>callout.{tone}</c>, <c>chip</c>, <c>chip.selected</c>, <c>panel</c>,
/// <c>button.ornate.{palette}</c> (one per <see cref="UixOrnatePalette.All"/>; fixed colours, the theme is ignored),
/// <c>input.stepper</c> (number editor step halves), <c>slot.tinted</c> (bag-colour tint layer of slots, <see cref="UixSlotStyles.TintedClass"/>), <c>slot.tag</c>, <c>currency</c>, <c>auction.cell</c>, <c>auction.cell.selected</c>,
/// <c>auction.cell.icon</c> (trade looks, <see cref="UixTradeStyles"/>), <c>chat.tab</c>, <c>chat.tab.active</c>, <c>chat.unread</c>,
/// <c>chat.input</c>, <c>chat.input.group</c> (chat looks, <see cref="UixChatStyles"/>), <c>hint.info</c>, <c>hotkey.well</c>, <c>status.ok</c>,
/// <c>status.error</c> (tool dialog looks, <see cref="UixToolDialogStyles"/>), <c>toggle</c>, <c>toggle.on</c>, <c>dropdown</c>, <c>dropdown.menu</c>,
/// <c>dropdown.option</c>, <c>slider.track</c>, <c>slider.fill</c>, <c>slider.value</c>, <c>slider.alarm</c> (castable vanilla controls, <see cref="UixVanillaControlStyles"/>),
/// <c>nutrition.fruit</c>, <c>nutrition.vegetable</c>, <c>nutrition.grain</c>, <c>nutrition.protein</c>, <c>nutrition.dairy</c>, <c>nutrition.track</c>,
/// <c>nutrition.tooltip</c> (HUD nutrition bar, <see cref="UixNutritionBarStyles"/>).
/// Registering an existing name replaces it (restyles every element using that class).
/// </summary>
public static class UixStyleRegistry
{
    private static readonly Dictionary<string, UixVariant> Variants = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Gate = new();

    static UixStyleRegistry()
    {
        RegisterBuiltIns();
    }

    public static void Register(string name, Func<UixTheme, UixStateStyles> build)
    {
        var variant = new UixVariant(name, build);
        lock (Gate)
        {
            Variants[name] = variant;
        }
    }

    /// <summary>
    /// Registers a data-defined class (a parsed <c>UixVisualJson</c> document) under <see cref="UixStyleDocument.Name"/>,
    /// usable by name like the built-in classes and re-resolved per theme (token colours follow the preset).
    /// The base class, when the document names one, is captured now: it must already be registered
    /// (<see cref="KeyNotFoundException"/> otherwise), and a document may name itself as base to restyle a class on top
    /// of its current definition. Later re-registrations of the base do not affect this class.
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

    /// <summary>Restores the built-in classes (drops custom registrations).</summary>
    public static void ResetToBuiltIns()
    {
        lock (Gate)
        {
            Variants.Clear();
        }
        RegisterBuiltIns();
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
        Register(UixSelectionStyles.NavClass, UixSelectionStyles.Nav);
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
        Register(UixNumberEditor.StepperClass, UixNumberEditor.StepperStyles);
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
        Register(UixVanillaControlStyles.DropDownOptionClass, UixVanillaControlStyles.DropDownOption);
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
    }
}
