using System;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>Kind of a <see cref="UixMenuItem"/> (playground <c>menuItems</c>: item, checkbox, radio, '-', label).</summary>
public enum UixMenuItemKind
{
    /// <summary>A plain command (menuitem).</summary>
    Action,

    /// <summary>A toggle (menuitemcheckbox): shows a primary check when on; the menu stays open.</summary>
    Checkbox,

    /// <summary>One of a radio group (menuitemradio, same <see cref="UixMenuItem.Group"/>).</summary>
    Radio,

    /// <summary>A hairline divider.</summary>
    Separator,

    /// <summary>A small uppercase group label (not selectable).</summary>
    Header,

    /// <summary>
    /// A toggle drawn as a trailing switch (BetterUIX addition, not in the playground): flips like
    /// <see cref="Checkbox"/> and keeps the menu open.
    /// </summary>
    Switch,
}

/// <summary>One entry of a menu or popup list. Create with the static factories.</summary>
public sealed record UixMenuItem
{
    public UixMenuItemKind Kind { get; init; }

    public string Label { get; init; } = "";

    /// <summary>Leading icon (actions) or option icon (select lists).</summary>
    public UixIcon? Icon { get; init; }

    /// <summary>Right-aligned muted text: a key binding ("Ctrl+D") or an option hint ("×24").</summary>
    public string? Shortcut { get; init; }

    public bool Enabled { get; init; } = true;

    /// <summary>Destructive command: tinted red, red highlight.</summary>
    public bool Danger { get; init; }

    /// <summary>Initial checked state of a checkbox / radio / switch item.</summary>
    public bool Checked { get; init; }

    /// <summary>Radio group name.</summary>
    public string? Group { get; init; }

    /// <summary>
    /// Optional face of this row's label (not headers): receives a copy of the list's label font (size, colour, line height) and returns
    /// the font to draw the label with; null keeps the list's font. Applied through <see cref="UixFonts.WithOverride"/>, so a hook that
    /// throws or returns null falls back to the list's font. Used by select options (<see cref="UixSelectOption.LabelFont"/>).
    /// </summary>
    public Func<CairoFont, CairoFont>? LabelFont { get; init; }

    public static UixMenuItem Action(string label, UixIcon? icon = null, string? shortcut = null, bool enabled = true, bool danger = false)
        => new() { Kind = UixMenuItemKind.Action, Label = label ?? "", Icon = icon, Shortcut = shortcut, Enabled = enabled, Danger = danger };

    public static UixMenuItem Checkbox(string label, bool isChecked, bool enabled = true, string? shortcut = null)
        => new() { Kind = UixMenuItemKind.Checkbox, Label = label ?? "", Checked = isChecked, Enabled = enabled, Shortcut = shortcut };

    public static UixMenuItem Radio(string label, string group, bool isChecked = false, bool enabled = true)
        => new() { Kind = UixMenuItemKind.Radio, Label = label ?? "", Group = group, Checked = isChecked, Enabled = enabled };

    /// <summary>A row with a trailing switch (on = <paramref name="isOn"/>); toggles in place like a checkbox.</summary>
    public static UixMenuItem Switch(string label, bool isOn, bool enabled = true)
        => new() { Kind = UixMenuItemKind.Switch, Label = label ?? "", Checked = isOn, Enabled = enabled };

    public static UixMenuItem Separator() => new() { Kind = UixMenuItemKind.Separator };

    public static UixMenuItem Header(string text) => new() { Kind = UixMenuItemKind.Header, Label = text ?? "" };
}

/// <summary>What happened when a menu item was activated.</summary>
/// <param name="Index">Index in the menu's item list.</param>
/// <param name="Item">The item.</param>
/// <param name="Checked">The item's checked state after activation (checkbox / radio).</param>
public readonly record struct UixMenuActivation(int Index, UixMenuItem Item, bool Checked);

/// <summary>An option of a select / multi-select.</summary>
/// <param name="Label">Shown in the list and (single select) in the field.</param>
/// <param name="Icon">Optional leading icon in the list.</param>
/// <param name="Hint">Optional right-aligned muted hint in the list ("×24").</param>
/// <param name="Enabled">Disabled options are shown faded and cannot be picked.</param>
public sealed record UixSelectOption(string Label, UixIcon? Icon = null, string? Hint = null, bool Enabled = true)
{
    /// <summary>
    /// Optional face of this option's label: its list row and, in a single select (<see cref="UixSelect"/>), the field while it is the
    /// selected option. Receives a copy of the control's label font and returns the font to use; null (the default) keeps the control's
    /// font, so options without it draw exactly as before. A hook that throws or returns null also keeps it
    /// (<see cref="UixFonts.WithOverride"/>). Multi-select chips keep the control's font.
    /// </summary>
    public Func<CairoFont, CairoFont>? LabelFont { get; init; }

    /// <summary>The option as a list item.</summary>
    public UixMenuItem ToMenuItem() => UixMenuItem.Action(Label, Icon, Hint, Enabled) with { LabelFont = LabelFont };

    /// <summary>Plain text options.</summary>
    public static UixSelectOption[] From(params string[] labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        var result = new UixSelectOption[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            result[i] = new UixSelectOption(labels[i]);
        }
        return result;
    }
}

/// <summary>A tab / nav-list entry.</summary>
/// <param name="Label">Tab text.</param>
/// <param name="Icon">Optional leading icon.</param>
/// <param name="Count">Optional count badge after the label.</param>
/// <param name="Enabled">Disabled tabs are faded and skipped by the keyboard.</param>
/// <param name="GapBefore">
/// Extra space (unscaled) before this tab along the list axis: starts a new group (vanilla <c>GuiTab.PaddingTop</c>, e.g. the
/// handbook's 20 px after "Tutorials"). Negative, NaN or infinite values count as 0.
/// </param>
/// <param name="Heading">
/// A group heading (vertical lists only, e.g. "Mods" in the settings window's page list): drawn in the <c>nav.heading</c> class
/// (<see cref="UixNavigationStyles.HeadingClass"/>) with no hover, press or selection; never selected, skipped by the keyboard.
/// </param>
public sealed record UixTabItem(string Label, UixIcon? Icon = null, int? Count = null, bool Enabled = true, float GapBefore = 0f, bool Heading = false)
{
    /// <summary>Whether the item can be selected (enabled and not a heading).</summary>
    public bool Selectable => Enabled && !Heading;
}

/// <summary>An accordion section: a header and a muted text body.</summary>
public sealed record UixAccordionItem(string Title, string Body);

/// <summary>A stepper step: label plus optional muted sub-label.</summary>
public sealed record UixStepItem(string Label, string? Description = null);
