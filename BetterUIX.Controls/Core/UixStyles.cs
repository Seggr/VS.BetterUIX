using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;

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
/// <c>badge.{variant}</c>, <c>alert.{tone}</c>, <c>callout.{tone}</c>, <c>chip</c>, <c>chip.selected</c>, <c>panel</c>.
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
    }
}
