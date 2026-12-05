using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The name field of a waypoint dialog as the form logic sees it. <see cref="SetText"/> must raise the field's change
/// callback synchronously (vanilla <c>GuiElementTextInput.SetValue</c> does), because the ported vanilla logic relies
/// on that re-entrancy.
/// </summary>
public interface IUixWaypointNameField
{
    string Text { get; }

    /// <summary>Replaces the text and synchronously raises the change callback (which calls <c>OnNameChanged</c>).</summary>
    void SetText(string text);

    /// <summary>The Save button's enabled state.</summary>
    bool SaveEnabled { get; set; }
}

/// <summary>
/// State and logic of the "Add waypoint" dialog, ported 1:1 from VSEssentials 1.22.7 <c>GuiDialogAddWayPoint</c>
/// (selection, name auto-suggestion from saved names and <c>wpSuggestion-*</c> translations, the save-button rule
/// and the quirk that typing over a suggestion clears it). Game-independent: saved names and translations come in
/// through <see cref="SavedNameLookup"/> and <see cref="Translate"/>.
/// </summary>
public sealed class UixWaypointAddForm
{
    private readonly string[] icons;
    private readonly int[] colors;
    private bool ignoreNextAutosuggestDisable;
    private bool ignoreNextOnNameChanged;

    /// <exception cref="ArgumentException">No icons or no colours (vanilla cannot compose either).</exception>
    public UixWaypointAddForm(IReadOnlyList<string> icons, IReadOnlyList<int> colors)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(colors);
        if (icons.Count == 0)
        {
            throw new ArgumentException("At least one waypoint icon is required.", nameof(icons));
        }
        if (colors.Count == 0)
        {
            throw new ArgumentException("At least one waypoint colour is required.", nameof(colors));
        }
        this.icons = icons.ToArray();
        this.colors = colors.ToArray();
        SelectedIcon = this.icons[0];
        SelectedColor = UixWaypointCommands.ColorHex(this.colors[0]);
    }

    public IReadOnlyList<string> Icons => icons;

    public IReadOnlyList<int> Colors => colors;

    /// <summary>The chosen icon code (vanilla <c>selectedIcon</c>); starts at the first icon.</summary>
    public string SelectedIcon { get; private set; }

    /// <summary>The chosen colour as <c>#RRGGBB</c> (vanilla <c>selectedColor</c>); starts at the first colour.</summary>
    public string SelectedColor { get; private set; }

    /// <summary>Index shown as selected in the icon picker (0 after an out-of-range selection, like vanilla's fallback).</summary>
    public int SelectedIconIndex { get; private set; }

    /// <summary>Index shown as selected in the colour picker.</summary>
    public int SelectedColorIndex { get; private set; }

    /// <summary>Whether a selection change replaces the name (vanilla <c>autoSuggest</c>): true until the user types a non-empty name.</summary>
    public bool AutoSuggest { get; private set; } = true;

    /// <summary>The "Suggest saved" switch (vanilla <c>autoSuggestSavedNames</c>, default on).</summary>
    public bool AutoSuggestSavedNames { get; set; } = true;

    /// <summary>Whether the current name came from a suggestion (vanilla <c>currentNameWasSuggested</c>).</summary>
    public bool CurrentNameWasSuggested { get; private set; }

    /// <summary>Length of the last suggestion (0 = none); typing that changes the length clears a suggestion.</summary>
    public int LastSuggestedNameLength { get; private set; }

    /// <summary>The name saved for (icon, <c>#RRGGBB</c>), or null (vanilla <c>GuiDialogAddWayPoint.SavedNames</c>).</summary>
    public Func<string, string, string?>? SavedNameLookup { get; set; }

    /// <summary>The translation of a language key, or null when it has none (vanilla <c>Lang.HasTranslation</c> + <c>Lang.Get</c>).</summary>
    public Func<string, string?>? Translate { get; set; }

    /// <summary>The <c>waypoints-names.json</c> key of the current selection.</summary>
    public string SavedNameKey => UixWaypointCommands.SavedNameKey(SelectedIcon, SelectedColor);

    /// <summary>Vanilla <c>OnIconSelected</c>: out-of-range indices select the first icon; then auto-suggests.</summary>
    public void OnIconSelected(IUixWaypointNameField field, int index)
    {
        ArgumentNullException.ThrowIfNull(field);
        bool valid = index >= 0 && index < icons.Length;
        SelectedIconIndex = valid ? index : 0;
        SelectedIcon = icons[SelectedIconIndex];
        AutoSuggestName(field);
    }

    /// <summary>Vanilla <c>OnColorSelected</c>: out-of-range indices select the first colour; then auto-suggests.</summary>
    public void OnColorSelected(IUixWaypointNameField field, int index)
    {
        ArgumentNullException.ThrowIfNull(field);
        bool valid = index >= 0 && index < colors.Length;
        SelectedColorIndex = valid ? index : 0;
        SelectedColor = UixWaypointCommands.ColorHex(colors[SelectedColorIndex]);
        AutoSuggestName(field);
    }

    /// <summary>Vanilla <c>OnAutoSuggestToggled</c> (only stores the flag; it does not re-suggest).</summary>
    public void OnAutoSuggestToggled(bool on) => AutoSuggestSavedNames = on;

    /// <summary>
    /// Vanilla <c>AutoSuggestName</c>: when <see cref="AutoSuggest"/>, sets the name to the saved name for the selection
    /// (if "Suggest saved" is on and there is one), else to the <c>wpSuggestion-{icon}-{color}</c> or
    /// <c>wpSuggestion-{icon}</c> translation, else clears it.
    /// </summary>
    public void AutoSuggestName(IUixWaypointNameField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (!AutoSuggest)
        {
            return;
        }
        ignoreNextAutosuggestDisable = true;
        CurrentNameWasSuggested = true;
        if (AutoSuggestSavedNames)
        {
            string? saved = TryGetSavedName(SelectedIcon, SelectedColor);
            if (saved is not null)
            {
                LastSuggestedNameLength = saved.Length;
                field.SetText(saved);
                return;
            }
        }
        string? suggestion = Translate?.Invoke(UixWaypointCommands.SuggestionKey(SelectedIcon, SelectedColor))
            ?? Translate?.Invoke(UixWaypointCommands.SuggestionKey(SelectedIcon));
        if (suggestion is not null)
        {
            LastSuggestedNameLength = suggestion.Length;
            field.SetText(suggestion);
        }
        else
        {
            LastSuggestedNameLength = 0;
            field.SetText("");
        }
        LastSuggestedNameLength = field.Text.Length;
    }

    /// <summary>
    /// Vanilla <c>OnNameChanged</c>: enables Save when the trimmed name is non-empty; a user edit ends auto-suggestion
    /// unless the name became empty; changing the length of a suggested name clears it (the clear itself is ignored, so
    /// Save keeps the state computed from the edited text — a vanilla quirk kept on purpose).
    /// </summary>
    public void OnNameChanged(IUixWaypointNameField field, string? newName)
    {
        ArgumentNullException.ThrowIfNull(field);
        newName ??= "";
        if (ignoreNextOnNameChanged)
        {
            ignoreNextOnNameChanged = false;
            return;
        }
        field.SaveEnabled = UixWaypointCommands.CanSave(newName);
        if (!ignoreNextAutosuggestDisable)
        {
            AutoSuggest = newName.Length == 0;
            CurrentNameWasSuggested = false;
        }
        if (LastSuggestedNameLength != 0 && newName.Length != LastSuggestedNameLength)
        {
            LastSuggestedNameLength = 0;
            ignoreNextOnNameChanged = true;
            field.SetText("");
        }
        ignoreNextAutosuggestDisable = false;
    }

    /// <summary>The saved name for (icon, colour), or null.</summary>
    public string? TryGetSavedName(string icon, string colorHex) => SavedNameLookup?.Invoke(icon, colorHex);

    /// <summary>
    /// Vanilla <c>SetToolTipText</c> for one colour swatch: the name saved for the current icon and that colour when
    /// "Suggest saved" is on, otherwise null (no tooltip).
    /// </summary>
    public string? ColorTooltip(int colorIndex)
    {
        if (colorIndex < 0 || colorIndex >= colors.Length || !AutoSuggestSavedNames)
        {
            return null;
        }
        return TryGetSavedName(SelectedIcon, UixWaypointCommands.ColorHex(colors[colorIndex]));
    }

    /// <summary>The command vanilla <c>OnSave</c> sends for <paramref name="name"/> at the given block position.</summary>
    public string SaveCommand(string? name, bool pinned, double x, double y, double z)
        => UixWaypointCommands.Add(SelectedIcon, x, y, z, pinned, SelectedColor, name);
}

/// <summary>
/// State of the "Modify waypoint" dialog, ported from VSEssentials 1.22.7 <c>GuiDialogEditWayPoint</c>: the picker
/// indices of the waypoint's icon (unknown icon → first) and colour (unknown colour → appended to the list and
/// selected), and the icon / colour that Save sends (picker selections change them, as vanilla changes the waypoint).
/// </summary>
public sealed class UixWaypointEditForm
{
    private readonly string[] icons;
    private readonly int[] colors;

    public UixWaypointEditForm(IReadOnlyList<string> icons, IReadOnlyList<int> colors, string? icon, int color)
    {
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(colors);
        this.icons = icons.ToArray();
        int iconIndex = Array.IndexOf(this.icons, icon);
        IconIndex = iconIndex < 0 ? 0 : iconIndex;
        int colorIndex = Array.IndexOf(colors.ToArray(), color);
        if (colorIndex < 0)
        {
            this.colors = colors.Append(color).ToArray();
            colorIndex = this.colors.Length - 1;
        }
        else
        {
            this.colors = colors.ToArray();
        }
        ColorIndex = colorIndex;
        Icon = icon;
        Color = color;
    }

    public IReadOnlyList<string> Icons => icons;

    /// <summary>The colours offered (the waypoint's colour appended when it was not in the list).</summary>
    public IReadOnlyList<int> Colors => colors;

    public int IconIndex { get; private set; }

    public int ColorIndex { get; private set; }

    /// <summary>The icon Save sends: the waypoint's until the user picks one (an unknown icon is kept, like vanilla).</summary>
    public string? Icon { get; private set; }

    /// <summary>The colour Save sends.</summary>
    public int Color { get; private set; }

    /// <summary>Vanilla <c>onIconSelected</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Index outside the icon list.</exception>
    public void SelectIcon(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, icons.Length);
        IconIndex = index;
        Icon = icons[index];
    }

    /// <summary>Vanilla <c>onColorSelected</c>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Index outside the colour list.</exception>
    public void SelectColor(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, colors.Length);
        ColorIndex = index;
        Color = colors[index];
    }

    /// <summary>The command vanilla <c>onSave</c> sends.</summary>
    public string SaveCommand(int waypointIndex, bool pinned, string? title)
        => UixWaypointCommands.Modify(waypointIndex, Color, Icon, pinned, title);

    /// <summary>The command vanilla <c>onDelete</c> sends (vanilla asks no confirmation).</summary>
    public static string DeleteCommand(int waypointIndex) => UixWaypointCommands.Remove(waypointIndex);
}
