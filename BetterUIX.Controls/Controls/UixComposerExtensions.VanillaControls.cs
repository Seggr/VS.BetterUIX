using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// The castable vanilla control subclasses (batch 7c: <see cref="UixToggleButton"/> G11, <see cref="UixDropDown"/> G12, <see cref="UixSliderControl"/>
/// G13), added like their vanilla <c>Add*</c> helpers so vanilla's <c>Get*</c> hard casts, <c>ToggleButtonsSetValue</c> and the group keys
/// (<c>key-0</c>, <c>key-1</c>, ...) keep working.
/// </summary>
public static partial class UixComposerExtensions
{
    /// <summary>The default font of the castable controls: the theme body face at the sm size in the text colour.</summary>
    public static CairoFont VanillaControlFont(float sizeFactor = 1f)
    {
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        float factor = float.IsFinite(sizeFactor) && sizeFactor > 0f ? sizeFactor : 1f;
        return UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm * factor, theme.Typography.BodyWeight, theme.Colors.Text);
    }

    /// <summary>A toggleable text button (vanilla <c>AddToggleButton</c>), read back with <c>GetToggleButton(key)</c>.</summary>
    public static GuiComposer AddUixToggleButton(this GuiComposer composer, string text, Action<bool>? onToggle, ElementBounds bounds, string? key = null,
        CairoFont? font = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixToggleButton(composer.Api, "", text, font ?? VanillaControlFont(), onToggle, bounds, toggleable: true), key);
        }
        return composer;
    }

    /// <summary>A momentary icon button (vanilla <c>AddIconButton</c>; <paramref name="icon"/> is a vanilla icon code).</summary>
    public static GuiComposer AddUixIconButton(this GuiComposer composer, string icon, Action<bool>? onToggle, ElementBounds bounds, string? key = null,
        CairoFont? font = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixToggleButton(composer.Api, icon, "", font ?? VanillaControlFont(), onToggle, bounds), key);
        }
        return composer;
    }

    /// <summary>
    /// A group of toggleable icon buttons (vanilla <c>AddIconToggleButtons</c>, same behaviour): keys <paramref name="key"/>-0 .. -n, pressing one
    /// turns the others off and calls <paramref name="onToggle"/> with its index; pressing the active one keeps it on.
    /// </summary>
    public static GuiComposer AddUixIconToggleButtons(this GuiComposer composer, string[] icons, CairoFont? font, Action<int>? onToggle, ElementBounds[] bounds,
        string key)
        => AddToggleGroup(composer, icons, null, font, onToggle, bounds, key);

    /// <summary>A group of toggleable text buttons (vanilla <c>AddTextToggleButtons</c>, same behaviour as <see cref="AddUixIconToggleButtons"/>).</summary>
    public static GuiComposer AddUixTextToggleButtons(this GuiComposer composer, string[] texts, CairoFont? font, Action<int>? onToggle, ElementBounds[] bounds,
        string key)
        => AddToggleGroup(composer, null, texts, font, onToggle, bounds, key);

    private static GuiComposer AddToggleGroup(GuiComposer composer, string[]? icons, string[]? texts, CairoFont? font, Action<int>? onToggle,
        ElementBounds[] bounds, string key)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        if (composer.Composed)
        {
            return composer;
        }
        int count = icons?.Length ?? texts?.Length ?? 0;
        CairoFont used = font ?? VanillaControlFont();
        for (int i = 0; i < count; i++)
        {
            int index = i;
            composer.AddInteractiveElement(new UixToggleButton(composer.Api, icons?[i] ?? "", texts?[i] ?? "", used, on =>
            {
                // Vanilla's group handler (GuiComposerHelpers.AddIconToggleButtons).
                if (on)
                {
                    onToggle?.Invoke(index);
                    for (int j = 0; j < count; j++)
                    {
                        if (j != index)
                        {
                            composer.GetToggleButton(key + "-" + j).SetValue(on: false);
                        }
                    }
                }
                else
                {
                    composer.GetToggleButton(key + "-" + index).SetValue(on: true);
                }
            }, bounds[i], toggleable: true), key + "-" + i);
        }
        return composer;
    }

    /// <summary>A single-select dropdown (vanilla <c>AddDropDown</c>), read back with <c>GetDropDown(key)</c>.</summary>
    public static GuiComposer AddUixDropDown(this GuiComposer composer, string[] values, string[] names, int selectedIndex,
        SelectionChangedDelegate? onSelectionChanged, ElementBounds bounds, string? key = null, CairoFont? font = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixDropDown(composer.Api, values, names, selectedIndex, onSelectionChanged, bounds,
                font ?? VanillaControlFont(), multiSelect: false), key);
        }
        return composer;
    }

    /// <summary>A multi-select dropdown (vanilla <c>AddMultiSelectDropDown</c>), read back with <c>GetDropDown(key)</c>.</summary>
    public static GuiComposer AddUixMultiSelectDropDown(this GuiComposer composer, string[] values, string[] names, int selectedIndex,
        SelectionChangedDelegate? onSelectionChanged, ElementBounds bounds, string? key = null, CairoFont? font = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixDropDown(composer.Api, values, names, selectedIndex, onSelectionChanged, bounds,
                font ?? VanillaControlFont(), multiSelect: true), key);
        }
        return composer;
    }

    /// <summary>A slider (vanilla <c>AddSlider</c>), read back with <c>GetSlider(key)</c>; set the range with <c>SetValues</c>.</summary>
    public static GuiComposer AddUixSliderControl(this GuiComposer composer, ActionConsumable<int>? onNewSliderValue, ElementBounds bounds, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSliderControl(composer.Api, onNewSliderValue, bounds), key);
        }
        return composer;
    }
}
