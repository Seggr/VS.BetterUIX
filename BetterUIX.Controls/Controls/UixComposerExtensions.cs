using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Controls;

/// <summary>Fluent <see cref="GuiComposer"/> helpers, mirroring the vanilla Add*/Get* pattern.</summary>
public static partial class UixComposerExtensions
{
    /// <summary>
    /// Adds a <see cref="UixCard"/>. Add cards before the elements placed on top of them. Leave the
    /// bounds' fixed height at 0 for a content-driven height; <paramref name="contentHeight"/> reserves
    /// unscaled space below the body for child elements.
    /// </summary>
    public static GuiComposer AddUixCard(
        this GuiComposer composer,
        ElementBounds bounds,
        string? title = null,
        string? body = null,
        string? footer = null,
        float elevation = 1f,
        bool hoverLift = false,
        bool raised = false,
        string? key = null,
        double contentHeight = 0)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(
                new UixCard(composer.Api, bounds, title, body, footer, elevation, hoverLift, raised, contentHeight), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixButton"/>. Leave the bounds' fixed width/height at 0 to auto-size from the
    /// label, icon and the size token. <paramref name="enabled"/> must be decided here so the button gets a
    /// tab index only when it is focusable. An empty <paramref name="text"/> with an <paramref name="icon"/>
    /// gives a square icon button.
    /// </summary>
    public static GuiComposer AddUixButton(
        this GuiComposer composer,
        string text,
        ActionConsumable? onClick,
        ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Primary,
        UixButtonSize size = UixButtonSize.Md,
        bool enabled = true,
        string? key = null,
        UixIcon? icon = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixButton(composer.Api, text, onClick, bounds, variant, size, enabled) { Icon = icon }, key);
        }
        return composer;
    }

    public static UixButton GetUixButton(this GuiComposer composer, string key)
        => (UixButton)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixTextButton"/>: the <see cref="UixButton"/> look on a vanilla <see cref="GuiElementTextButton"/>, for keys
    /// that vanilla reads back with <c>GetButton(key)</c> (Enabled / Visible / Text). Leave the bounds' fixed width / height at 0 to
    /// auto-size from the label and the size token. <paramref name="enabled"/> is applied before the composer assigns tab indices.
    /// </summary>
    public static GuiComposer AddUixTextButton(
        this GuiComposer composer,
        string text,
        ActionConsumable onClick,
        ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Secondary,
        UixButtonSize size = UixButtonSize.Md,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixTextButton(composer.Api, text, onClick, bounds, variant, size) { Enabled = enabled }, key);
        }
        return composer;
    }

    public static UixTextButton GetUixTextButton(this GuiComposer composer, string key)
        => (UixTextButton)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixNumberEditor"/>: the themed number field that is a vanilla <see cref="GuiElementNumberInput"/>, for keys vanilla
    /// reads back with <c>GetNumberInput(key)</c>. Height 0 = the md control height.
    /// </summary>
    public static GuiComposer AddUixNumberEditor(this GuiComposer composer, ElementBounds bounds, Action<string>? onTextChanged, string? key = null,
        string? initialText = null)
    {
        if (!composer.Composed)
        {
            if (bounds.fixedHeight <= 0)
            {
                bounds.fixedHeight = UixFormMetrics.Input(UixInputSize.Md, UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark).Height;
            }
            composer.AddInteractiveElement(new UixNumberEditor(composer.Api, bounds, onTextChanged) { InitialText = initialText }, key);
        }
        return composer;
    }

    public static UixNumberEditor GetUixNumberEditor(this GuiComposer composer, string key)
        => (UixNumberEditor)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixAnswerButton"/> (ghost choice button with a key cap and a wrapping label). Height 0 = sized from the
    /// wrapped label (<see cref="Vanilla.UixNpcDialogueLayout.AnswerHeight"/>).
    /// </summary>
    public static GuiComposer AddUixAnswerButton(
        this GuiComposer composer,
        string keyCap,
        string text,
        ActionConsumable? onClick,
        ElementBounds bounds,
        bool muted = false,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixAnswerButton(composer.Api, keyCap, text, onClick, bounds, muted), key);
        }
        return composer;
    }

    public static UixAnswerButton GetUixAnswerButton(this GuiComposer composer, string key)
        => (UixAnswerButton)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixOrnateButton"/> (fantasy menu bar, fixed <paramref name="palette"/>; Adventure when null).
    /// Leave the bounds' fixed width/height at 0 to auto-size from the label and size. The gems stick out half a gem
    /// above and below the bounds.
    /// </summary>
    public static GuiComposer AddUixOrnateButton(
        this GuiComposer composer,
        string text,
        ActionConsumable? onClick,
        ElementBounds bounds,
        UixOrnatePalette? palette = null,
        UixButtonSize size = UixButtonSize.Md,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixOrnateButton(composer.Api, text, onClick, bounds, palette, size, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixOrnateButton"/> in a custom panel <paramref name="color"/>: the palette is
    /// <see cref="UixOrnatePalette.FromColor"/>(<paramref name="color"/>) (gold frame, ink by the panel's luminance).
    /// For a custom frame or ink pass <c>UixOrnatePalette.FromColor(panel, frame, ink)</c> to the palette overload.
    /// </summary>
    public static GuiComposer AddUixOrnateButton(
        this GuiComposer composer,
        string text,
        ActionConsumable? onClick,
        ElementBounds bounds,
        UixColor color,
        UixButtonSize size = UixButtonSize.Md,
        bool enabled = true,
        string? key = null)
        => composer.AddUixOrnateButton(text, onClick, bounds, UixOrnatePalette.FromColor(color), size, enabled, key);

    public static UixOrnateButton GetUixOrnateButton(this GuiComposer composer, string key)
        => (UixOrnateButton)composer.GetElement(key);

    public static UixCard GetUixCard(this GuiComposer composer, string key)
        => (UixCard)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixLabel"/> (text that draws on top of Uix cards). Leave the bounds' fixed width
    /// and/or height at 0 to size from the text; with a fixed width the text wraps.
    /// </summary>
    public static GuiComposer AddUixLabel(
        this GuiComposer composer,
        string text,
        ElementBounds bounds,
        UixTextSize size = UixTextSize.Base,
        UixFontWeight? weight = null,
        UixLabelTone tone = UixLabelTone.Default,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixLabel(composer.Api, text, bounds, size, weight, tone) { Enabled = enabled }, key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixStaticText"/>: a themed label that is a vanilla <see cref="GuiElementStaticText"/> (for converted windows whose
    /// mods look static texts up), added as an interactive element so it draws per frame on top of Uix cards; the composer also lists it
    /// among its static elements. Give the bounds a fixed width and height (the label box); <paramref name="wrap"/> wraps long text (default) instead of ellipsizing it.
    /// </summary>
    public static GuiComposer AddUixStaticText(
        this GuiComposer composer,
        string text,
        ElementBounds bounds,
        UixTextSize size = UixTextSize.Sm,
        UixFontWeight? weight = null,
        string? styleClass = null,
        string? key = null,
        bool wrap = true)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixStaticText(composer.Api, text, bounds, size, weight, styleClass, wrap), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixCheckbox"/>. Leave the bounds' fixed width/height at 0 to size from the label.
    /// <paramref name="onChanged"/> receives the new value after a user toggle.
    /// </summary>
    public static GuiComposer AddUixCheckbox(
        this GuiComposer composer,
        string label,
        bool isChecked,
        Action<bool>? onChanged,
        ElementBounds bounds,
        string? description = null,
        bool enabled = true,
        bool indeterminate = false,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(
                new UixCheckbox(composer.Api, label, isChecked, onChanged, bounds, description, enabled, indeterminate), key);
        }
        return composer;
    }

    /// <summary>Adds a <see cref="UixSwitch"/>. Leave the bounds' fixed width/height at 0 to size from the label.</summary>
    public static GuiComposer AddUixSwitch(
        this GuiComposer composer,
        string label,
        bool isOn,
        Action<bool>? onChanged,
        ElementBounds bounds,
        string? description = null,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSwitch(composer.Api, label, isOn, onChanged, bounds, description, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixRadioGroup"/> and one <see cref="UixRadio"/> per option, laid out from the
    /// bounds' fixed position: stacked (vertical, spacing step 2 apart) or in a row (spacing step 4
    /// apart). A fixed width of 0 / height of 0 is replaced by the measured size. The radios get the keys
    /// <c>{key}-0</c>, <c>{key}-1</c> ... when a key is given. <paramref name="onChanged"/> receives the
    /// selected index after a user change.
    /// </summary>
    public static GuiComposer AddUixRadioGroup(
        this GuiComposer composer,
        IReadOnlyList<UixRadioOption> options,
        int selectedIndex,
        Action<int>? onChanged,
        ElementBounds bounds,
        UixOrientation orientation = UixOrientation.Vertical,
        string? key = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (composer.Composed)
        {
            return composer;
        }
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        double gap = orientation == UixOrientation.Vertical ? theme.Spacing.Get(2) : theme.Spacing.Get(4);
        var group = new UixRadioGroup(composer.Api, bounds, onChanged);
        var radios = new List<UixRadio>(options.Count);
        double x = bounds.fixedX;
        double y = bounds.fixedY;
        double maxWidth = 0;
        double maxHeight = 0;
        for (int i = 0; i < options.Count; i++)
        {
            UixRadioOption o = options[i];
            (double w, double h) = UixToggle.Measure(UixFormMetrics.CheckSize, UixFormMetrics.CheckSize, o.Label, o.Description, theme);
            double width = orientation == UixOrientation.Vertical && bounds.fixedWidth > 0 ? bounds.fixedWidth : w;
            radios.Add(new UixRadio(composer.Api, o.Label, i == selectedIndex, ElementBounds.Fixed(x, y, width, h), o.Description, o.Enabled));
            maxWidth = Math.Max(maxWidth, orientation == UixOrientation.Vertical ? width : x + width - bounds.fixedX);
            maxHeight = Math.Max(maxHeight, orientation == UixOrientation.Vertical ? y + h - bounds.fixedY : h);
            if (orientation == UixOrientation.Vertical)
            {
                y += h + gap;
            }
            else
            {
                x += width + gap;
            }
        }
        if (bounds.fixedWidth <= 0)
        {
            bounds.fixedWidth = maxWidth;
        }
        if (bounds.fixedHeight <= 0)
        {
            bounds.fixedHeight = maxHeight;
        }

        composer.AddInteractiveElement(group, key);
        for (int i = 0; i < radios.Count; i++)
        {
            group.Add(radios[i]);
            composer.AddInteractiveElement(radios[i], key is null ? null : $"{key}-{i}");
        }
        return composer;
    }

    /// <summary>
    /// Adds a single-value <see cref="UixSlider"/>. Height 0 = the slider height token (20).
    /// <paramref name="format"/> uses <c>{v}</c> for the value; <paramref name="valueLabelWidth"/> (unscaled)
    /// reserves a right-aligned value label column inside the bounds.
    /// </summary>
    public static GuiComposer AddUixSlider(
        this GuiComposer composer,
        float min,
        float max,
        float value,
        Action<float>? onChanged,
        ElementBounds bounds,
        float step = 1f,
        string? format = null,
        UixSliderTooltip tooltip = UixSliderTooltip.Auto,
        float valueLabelWidth = 0f,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            var slider = new UixSlider(composer.Api, bounds, min, max, value, step, null, format, tooltip, valueLabelWidth, enabled)
            {
                OnValueChanged = onChanged,
            };
            composer.AddInteractiveElement(slider, key);
        }
        return composer;
    }

    /// <summary>Adds a two-thumb range <see cref="UixSlider"/>; <paramref name="onChanged"/> receives (lower, upper).</summary>
    public static GuiComposer AddUixRangeSlider(
        this GuiComposer composer,
        float min,
        float max,
        float lower,
        float upper,
        Action<float, float>? onChanged,
        ElementBounds bounds,
        float step = 1f,
        string? format = null,
        UixSliderTooltip tooltip = UixSliderTooltip.Auto,
        float valueLabelWidth = 0f,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            var slider = new UixSlider(composer.Api, bounds, min, max, lower, step, upper, format, tooltip, valueLabelWidth, enabled)
            {
                OnRangeChanged = onChanged,
            };
            composer.AddInteractiveElement(slider, key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixTextInput"/> (two elements: the vanilla editor, key <c>{key}-editor</c>, and the
    /// Uix chrome under <paramref name="key"/>). Height 0 = the size token. Reserve
    /// <see cref="UixTextFieldBase.HelperBlockHeight"/> below when using helper / error text.
    /// </summary>
    public static GuiComposer AddUixTextInput(
        this GuiComposer composer,
        ElementBounds bounds,
        string? text = null,
        string? placeholder = null,
        Action<string>? onChanged = null,
        UixInputSize size = UixInputSize.Md,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddField(composer, new UixTextInput(composer.Api, bounds, text, placeholder, onChanged, size, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixSearchInput"/> (search icon, clear button, Escape clears). With <paramref name="actionIcon"/> a trailing action
    /// icon sits at the field's right end (<see cref="UixSearchInput.OnAction"/>; a menu attaches with <c>AddUixFieldActionMenu</c>).
    /// </summary>
    public static GuiComposer AddUixSearchInput(
        this GuiComposer composer,
        ElementBounds bounds,
        string? text = null,
        string? placeholder = null,
        Action<string>? onChanged = null,
        bool enabled = true,
        string? key = null,
        UixIcon? actionIcon = null)
    {
        if (!composer.Composed)
        {
            AddField(composer, new UixSearchInput(composer.Api, bounds, text, placeholder, onChanged, enabled, actionIcon), key);
        }
        return composer;
    }

    /// <summary>Adds a <see cref="UixNumberInput"/> with - / + steppers; <paramref name="onChanged"/> receives the new value.</summary>
    public static GuiComposer AddUixNumberInput(
        this GuiComposer composer,
        ElementBounds bounds,
        double value,
        Action<double>? onChanged,
        double min = double.NegativeInfinity,
        double max = double.PositiveInfinity,
        double step = 1,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddField(composer, new UixNumberInput(composer.Api, bounds, value, min, max, step, onChanged, enabled), key);
        }
        return composer;
    }

    /// <summary>
    /// Adds a <see cref="UixTextArea"/>. Height 0 = the minimum text area height. With a positive
    /// <paramref name="maxLength"/> and <paramref name="showCounter"/> the helper line shows "n / max".
    /// </summary>
    public static GuiComposer AddUixTextArea(
        this GuiComposer composer,
        ElementBounds bounds,
        string? text = null,
        string? placeholder = null,
        Action<string>? onChanged = null,
        int maxLength = 0,
        bool showCounter = false,
        bool enabled = true,
        string? key = null)
    {
        if (!composer.Composed)
        {
            AddField(composer, new UixTextArea(composer.Api, bounds, text, placeholder, onChanged, maxLength, showCounter, enabled), key);
        }
        return composer;
    }

    /// <summary>Editor first (it gets presses before the chrome), chrome second (drawn first via DrawOrder).</summary>
    private static void AddField(GuiComposer composer, UixTextFieldBase field, string? key)
    {
        composer.AddInteractiveElement(field.Editor, key is null ? null : key + "-editor");
        composer.AddInteractiveElement(field, key);
    }

    public static UixLabel GetUixLabel(this GuiComposer composer, string key)
        => (UixLabel)composer.GetElement(key);

    public static UixCheckbox GetUixCheckbox(this GuiComposer composer, string key)
        => (UixCheckbox)composer.GetElement(key);

    public static UixSwitch GetUixSwitch(this GuiComposer composer, string key)
        => (UixSwitch)composer.GetElement(key);

    public static UixRadioGroup GetUixRadioGroup(this GuiComposer composer, string key)
        => (UixRadioGroup)composer.GetElement(key);

    public static UixSlider GetUixSlider(this GuiComposer composer, string key)
        => (UixSlider)composer.GetElement(key);

    public static UixTextInput GetUixTextInput(this GuiComposer composer, string key)
        => (UixTextInput)composer.GetElement(key);

    public static UixSearchInput GetUixSearchInput(this GuiComposer composer, string key)
        => (UixSearchInput)composer.GetElement(key);

    public static UixNumberInput GetUixNumberInput(this GuiComposer composer, string key)
        => (UixNumberInput)composer.GetElement(key);

    public static UixTextArea GetUixTextArea(this GuiComposer composer, string key)
        => (UixTextArea)composer.GetElement(key);
}
