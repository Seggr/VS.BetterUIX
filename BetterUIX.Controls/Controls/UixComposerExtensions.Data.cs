using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>Composer helpers for the data controls (Batch D).</summary>
public static partial class UixComposerExtensions
{
    /// <summary>
    /// Adds a <see cref="UixList"/>. Height 0 = the content height. <paramref name="onChanged"/> receives
    /// (row, now selected) after a user change.
    /// </summary>
    public static GuiComposer AddUixList(this GuiComposer composer, ElementBounds bounds, IReadOnlyList<UixListItem> items,
        bool multiple = false, IEnumerable<int>? selected = null, Action<int, bool>? onChanged = null, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixList(composer.Api, bounds, items, multiple, selected, onChanged), key);
        }
        return composer;
    }

    public static UixList GetUixList(this GuiComposer composer, string key) => (UixList)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixConfigList"/> (add it before the row controls, which draw on top). Give a fixed
    /// width; height 0 = the measured height. Place the controls with <see cref="UixConfigList.Measure"/>.
    /// </summary>
    public static GuiComposer AddUixConfigList(this GuiComposer composer, ElementBounds bounds, IReadOnlyList<UixConfigEntry> entries,
        string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixConfigList(composer.Api, bounds, entries), key);
        }
        return composer;
    }

    public static UixConfigList GetUixConfigList(this GuiComposer composer, string key) => (UixConfigList)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixTable"/>. Give a fixed width; height 0 = the content height. <paramref name="onSorted"/>
    /// receives (column, direction) after a header click; <paramref name="onRowSelected"/> the data row index.
    /// </summary>
    public static GuiComposer AddUixTable(this GuiComposer composer, ElementBounds bounds, IReadOnlyList<UixTableColumn> columns,
        IReadOnlyList<IReadOnlyList<UixTableCell>> rows, Action<int, UixSortDirection>? onSorted = null, Action<int>? onRowSelected = null,
        string? key = null)
    {
        if (!composer.Composed)
        {
            var table = new UixTable(composer.Api, bounds, columns, rows)
            {
                OnSortChanged = onSorted,
                OnRowSelected = onRowSelected,
            };
            composer.AddInteractiveElement(table, key);
        }
        return composer;
    }

    public static UixTable GetUixTable(this GuiComposer composer, string key) => (UixTable)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixColorPicker"/> and its hex <see cref="UixTextInput"/> (sm; keys <c>{key}-hex</c> and
    /// <c>{key}-hex-editor</c>) at the picker's hex slot. Width 0 = 260; the height is always the measured
    /// layout. <paramref name="swatches"/> null = the theme's colour roles. <paramref name="onChanged"/>
    /// receives the colour after a user change (format it with <see cref="UixColor.ToHex"/>).
    /// </summary>
    public static GuiComposer AddUixColorPicker(this GuiComposer composer, ElementBounds bounds, UixColor value,
        Action<UixColor>? onChanged = null, IReadOnlyList<UixColorSwatch>? swatches = null, string? key = null)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        if (composer.Composed)
        {
            return composer;
        }
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        swatches ??= UixColorSwatches.FromTheme(theme);
        if (bounds.fixedWidth <= 0)
        {
            bounds.fixedWidth = UixDataMetrics.PickerWidth;
        }
        UixColorPickerLayout layout = UixColorPicker.MeasureLayout((float)bounds.fixedWidth, swatches.Count, theme);
        bounds.fixedHeight = layout.Height;
        var picker = new UixColorPicker(composer.Api, bounds, value, swatches, onChanged);
        var hex = new UixTextInput(composer.Api,
            ElementBounds.Fixed(bounds.fixedX + layout.Hex.X, bounds.fixedY + layout.Hex.Y, layout.Hex.Width, layout.Hex.Height),
            value.ToHex(), null, null, UixInputSize.Sm);
        hex.OnTextChanged = picker.SetHexFromInput;
        picker.HexField = hex;
        composer.AddInteractiveElement(picker, key);
        AddField(composer, hex, key is null ? null : key + "-hex");
        return composer;
    }

    public static UixColorPicker GetUixColorPicker(this GuiComposer composer, string key) => (UixColorPicker)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixSearchInput"/> (placeholder: lang key <c>controls-iconpicker-filter</c>, "Filter icons…", when null;
    /// key <c>{key}-search</c>) and under it a
    /// <see cref="UixIconPicker"/> filtered by it. Give a fixed width (0 = 420); the bounds' height is set to
    /// the whole block (search, gap, picker). <paramref name="onSelected"/> receives the chosen icon.
    /// </summary>
    public static GuiComposer AddUixIconPicker(this GuiComposer composer, ElementBounds bounds, UixIcon? selected = null,
        Action<UixIcon>? onSelected = null, IReadOnlyList<UixIcon>? icons = null, string? placeholder = null,
        string? key = null)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        if (composer.Composed)
        {
            return composer;
        }
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        if (bounds.fixedWidth <= 0)
        {
            bounds.fixedWidth = UixDataMetrics.IconPickerMaxWidth;
        }
        icons ??= UixIconNames.All;
        float searchHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        float gap = UixDataMetrics.IconPickerGap(theme);
        float pickerHeight = UixIconPicker.MeasureHeight((float)bounds.fixedWidth, icons.Count, theme);
        var picker = new UixIconPicker(composer.Api,
            ElementBounds.Fixed(bounds.fixedX, bounds.fixedY + searchHeight + gap, bounds.fixedWidth, pickerHeight), icons, selected, onSelected);
        var search = new UixSearchInput(composer.Api, ElementBounds.Fixed(bounds.fixedX, bounds.fixedY, bounds.fixedWidth, searchHeight),
            null, placeholder ?? UixStrings.Text(UixStrings.IconFilterKey, UixStrings.IconFilterDefault), text => picker.Filter = text);
        bounds.fixedHeight = searchHeight + gap + pickerHeight;
        AddField(composer, search, key is null ? null : key + "-search");
        composer.AddInteractiveElement(picker, key);
        return composer;
    }

    public static UixIconPicker GetUixIconPicker(this GuiComposer composer, string key) => (UixIconPicker)composer.GetElement(key);

    /// <summary>Adds a display-only <see cref="UixSwatch"/> (colour, radius and elevation samples). Give a fixed size.</summary>
    public static GuiComposer AddUixSwatch(this GuiComposer composer, ElementBounds bounds, UixColor color, float radius = 0f,
        UixColor? borderColor = null, float borderWidth = 0f, float elevation = 0f, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSwatch(composer.Api, bounds, color, radius, borderColor, borderWidth, elevation), key);
        }
        return composer;
    }

    public static UixSwatch GetUixSwatch(this GuiComposer composer, string key) => (UixSwatch)composer.GetElement(key);
}
