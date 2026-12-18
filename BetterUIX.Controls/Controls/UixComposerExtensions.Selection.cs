using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>Composer helpers for the selection and navigation controls (Batch B).</summary>
public static partial class UixComposerExtensions
{
    /// <summary>
    /// Adds a <see cref="UixSelect"/> plus its popup layer (key <c>{key}-popup</c>). Height 0 = the md input
    /// height, width 0 = the widest option. <paramref name="onChanged"/> receives the picked index.
    /// Dialogs should forward Escape to <see cref="UixPopups.HandleEscape"/> (see there).
    /// </summary>
    public static GuiComposer AddUixSelect(
        this GuiComposer composer,
        ElementBounds bounds,
        IReadOnlyList<UixSelectOption> options,
        int selectedIndex = -1,
        Action<int>? onChanged = null,
        string? placeholder = null,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddPopup(composer, new UixSelect(composer.Api, bounds, options, selectedIndex, onChanged, placeholder, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixMultiSelect"/> plus its popup layer. <paramref name="onChanged"/> receives the
    /// selected indices in option order.
    /// </summary>
    public static GuiComposer AddUixMultiSelect(
        this GuiComposer composer,
        ElementBounds bounds,
        IReadOnlyList<UixSelectOption> options,
        IEnumerable<int>? selected = null,
        Action<IReadOnlyList<int>>? onChanged = null,
        string? placeholder = null,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddPopup(composer, new UixMultiSelect(composer.Api, bounds, options, selected, onChanged, placeholder, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixMenuButton"/> (a button opening a dropdown menu) plus its popup layer. An empty
    /// <paramref name="text"/> with an icon gives a square icon button.
    /// </summary>
    public static GuiComposer AddUixMenuButton(
        this GuiComposer composer,
        string text,
        UixIcon? icon,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Outline,
        UixButtonSize size = UixButtonSize.Md,
        UixPopupPlacement placement = UixPopupPlacement.BottomStart,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddPopup(composer, new UixMenuButton(composer.Api, text, icon, items, onItemActivated, bounds, variant, size, placement, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds the dropdown menu of <paramref name="field"/>'s trailing action icon (<see cref="UixFieldActionMenu"/>; the field needs an
    /// <see cref="UixSearchInput.ActionIcon"/>) plus its popup layer. Call after adding the field (the field takes presses on the icon
    /// first). <paramref name="bounds"/> = the icon's bounds; null = <see cref="UixSearchInput.ActionBounds"/>.
    /// </summary>
    public static GuiComposer AddUixFieldActionMenu(
        this GuiComposer composer,
        UixSearchInput field,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds? bounds = null,
        UixPopupPlacement placement = UixPopupPlacement.BottomEnd,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddPopup(composer, new UixFieldActionMenu(composer.Api, field, items, onItemActivated, bounds, placement), key);
        }
        return composer;
    }

    /// <summary>Adds a <see cref="UixContextMenuArea"/> (right-click / Shift+F10 opens the menu) plus its popup layer.</summary>
    public static GuiComposer AddUixContextMenuArea(
        this GuiComposer composer,
        string hint,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds bounds,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddPopup(composer, new UixContextMenuArea(composer.Api, hint, items, onItemActivated, bounds, enabled), key);
        }
        return composer;
    }

    /// <summary>Adds a static <see cref="UixMenuList"/>. Width / height 0 = 260 / the rows' height.</summary>
    public static GuiComposer AddUixMenuList(
        this GuiComposer composer,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds bounds,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixMenuList(composer.Api, bounds, items, onItemActivated), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixTabs"/> list. Width / height 0 = content size (vertical: width 180). <paramref name="tabHeight"/> &gt; 0
    /// overrides the theme's tab height (<see cref="UixTabs.TabHeightOverride"/>, compact strips).
    /// </summary>
    public static GuiComposer AddUixTabs(
        this GuiComposer composer,
        IReadOnlyList<UixTabItem> items,
        int selectedIndex,
        Action<int>? onChanged,
        ElementBounds bounds,
        UixTabsVariant variant = UixTabsVariant.Underline,
        UixTabActivation activation = UixTabActivation.Automatic,
        string? key = null,
        float tabHeight = 0f)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixTabs(composer.Api, bounds, items, selectedIndex, onChanged, variant, activation)
            {
                TabHeightOverride = tabHeight,
            }, key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a vertical <see cref="UixNavList"/> (sidebar navigation: arrows move the focus, Enter / click
    /// select). <paramref name="showRail"/> draws the right hairline and sliding indicator.
    /// </summary>
    public static GuiComposer AddUixNavList(
        this GuiComposer composer,
        IReadOnlyList<UixTabItem> items,
        int selectedIndex,
        Action<int>? onChanged,
        ElementBounds bounds,
        bool showRail = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixNavList(composer.Api, bounds, items, selectedIndex, onChanged) { ShowRail = showRail }, key);
        }
        return composer;
    }

    /// <summary>Adds a <see cref="UixSegmented"/> control. Width / height 0 = content size / 36.</summary>
    public static GuiComposer AddUixSegmented(
        this GuiComposer composer,
        IReadOnlyList<string> items,
        int selectedIndex,
        Action<int>? onChanged,
        ElementBounds bounds,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSegmented(composer.Api, bounds, items, selectedIndex, onChanged, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixAccordion"/>. Give a fixed width; height 0 reserves the largest possible height.
    /// <paramref name="onToggled"/> receives (index, now expanded).
    /// </summary>
    public static GuiComposer AddUixAccordion(
        this GuiComposer composer,
        IReadOnlyList<UixAccordionItem> items,
        ElementBounds bounds,
        bool multiple = false,
        IEnumerable<int>? expanded = null,
        Action<int, bool>? onToggled = null,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixAccordion(composer.Api, bounds, items, multiple, expanded, onToggled), key);
        }
        return composer;
    }

    /// <summary>Adds a <see cref="UixPagination"/>. <paramref name="onChanged"/> receives the new 1-based page.</summary>
    public static GuiComposer AddUixPagination(
        this GuiComposer composer,
        int pages,
        int page,
        Action<int>? onChanged,
        ElementBounds bounds,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixPagination(composer.Api, bounds, pages, page, onChanged), key);
        }
        return composer;
    }

    /// <summary>Adds a display-only <see cref="UixStepper"/> (drive it with Next / Back). Height 0 = content height.</summary>
    public static GuiComposer AddUixStepper(
        this GuiComposer composer,
        IReadOnlyList<UixStepItem> steps,
        int current,
        ElementBounds bounds,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixStepper(composer.Api, bounds, steps, current), key);
        }
        return composer;
    }

    /// <summary>The control first (it sees presses first), then its popup layer (drawn last via its draw order).</summary>
    private static void AddPopup(GuiComposer composer, UixPopupElement element, string? key)
    {
        composer.AddInteractiveElement(element, key);
        composer.AddInteractiveElement(element.Layer, key is null ? null : key + "-popup");
    }

    public static UixSelect GetUixSelect(this GuiComposer composer, string key) => (UixSelect)composer.GetElement(key);

    public static UixMultiSelect GetUixMultiSelect(this GuiComposer composer, string key) => (UixMultiSelect)composer.GetElement(key);

    public static UixMenuButton GetUixMenuButton(this GuiComposer composer, string key) => (UixMenuButton)composer.GetElement(key);

    public static UixFieldActionMenu GetUixFieldActionMenu(this GuiComposer composer, string key) => (UixFieldActionMenu)composer.GetElement(key);

    public static UixContextMenuArea GetUixContextMenuArea(this GuiComposer composer, string key) => (UixContextMenuArea)composer.GetElement(key);

    public static UixMenuList GetUixMenuList(this GuiComposer composer, string key) => (UixMenuList)composer.GetElement(key);

    public static UixTabs GetUixTabs(this GuiComposer composer, string key) => (UixTabs)composer.GetElement(key);

    public static UixNavList GetUixNavList(this GuiComposer composer, string key) => (UixNavList)composer.GetElement(key);

    public static UixSegmented GetUixSegmented(this GuiComposer composer, string key) => (UixSegmented)composer.GetElement(key);

    public static UixAccordion GetUixAccordion(this GuiComposer composer, string key) => (UixAccordion)composer.GetElement(key);

    public static UixPagination GetUixPagination(this GuiComposer composer, string key) => (UixPagination)composer.GetElement(key);

    public static UixStepper GetUixStepper(this GuiComposer composer, string key) => (UixStepper)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixHotkeyInput"/> (height 0 = <see cref="UixHotkeyInput.DefaultHeight"/>). <paramref name="value"/> is the
    /// combination text (<c>KeyCombination.ToString()</c>); <paramref name="onCaptured"/> receives a finished capture. Add a
    /// <see cref="UixHotkeyCaptureGuard"/> first (<see cref="AddUixHotkeyCaptureGuard"/>) when the composer has other clickables.
    /// </summary>
    public static GuiComposer AddUixHotkeyInput(
        this GuiComposer composer,
        ElementBounds bounds,
        string? value,
        Action<KeyCombination>? onCaptured,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixHotkeyInput(composer.Api, bounds, value, onCaptured, enabled), key);
        }
        return composer;
    }

    /// <summary>Adds the <see cref="UixHotkeyCaptureGuard"/> (call before any other interactive element of the composer).</summary>
    public static GuiComposer AddUixHotkeyCaptureGuard(this GuiComposer composer, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixHotkeyCaptureGuard(composer.Api), key);
        }
        return composer;
    }

    public static UixHotkeyInput GetUixHotkeyInput(this GuiComposer composer, string key) => (UixHotkeyInput)composer.GetElement(key);
}
