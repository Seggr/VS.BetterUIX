using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The form controls, laid out like the playground's Forms view but condensed into two columns so it fits
/// the content area without scrolling: checkboxes (incl. the tri-state "All loot" parent), radio groups,
/// switches and more inputs on the left; sliders, text / search (also with a trailing options menu) / number inputs and a text area on the
/// right. Every value change is reported in the shell's status line.
/// </summary>
public sealed class FormsView : IShowcaseView
{
    private const double ColumnGap = 16;
    private const double SubGap = 12;
    private const double SectionGap = 14;
    private const double HeaderGap = 6;
    private const double LabelGap = 6;
    private const double RowGap = 8;
    private const double CheckRowGap = 4;
    private const double LootIndent = 26;
    private const double SliderValueWidth = 44;

    /// <summary>Room above an always-visible slider tooltip (tooltip height + gap to the thumb).</summary>
    private const double TooltipRoom = 26;

    private static readonly string[] LootNames = { "Ores", "Seeds", "Tools" };
    private static readonly bool[] LootInitial = { true, false, true };
    private static readonly string[] WorldSizes = { "Small", "Medium", "Large", "Infinite" };
    private static readonly string[] Difficulties = { "Peaceful", "Normal", "Hard" };
    private static readonly string[] SearchScopes = { "Everything", "Title", "Components", "Body" };

    public string Id => "forms";

    public string Title => "Forms";

    public UixIcon Icon => UixIcon.Edit;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var m = new Metrics(context.Theme, (context.Width - ColumnGap) / 2);
        ComposeChoices(composer, context, m, 0);
        ComposeInputs(composer, context, m, m.ColumnWidth + ColumnGap);
    }

    /// <summary>Left column: checkboxes, radio groups, switches, number / small / disabled inputs.</summary>
    private static void ComposeChoices(GuiComposer composer, ShowcaseViewContext context, Metrics m, double x)
    {
        double w = m.ColumnWidth;
        double half = (w - SubGap) / 2;
        double y = 0;

        // Checkbox: tri-state parent + children (left), states (right).
        y = Header(composer, "Checkbox", x, y, w, m);
        composer.AddUixCheckbox("All loot", false, v => OnAllLoot(composer, context, v),
            ElementBounds.Fixed(x, y, half, 0), indeterminate: true, key: "loot-all");
        for (int i = 0; i < LootNames.Length; i++)
        {
            int index = i;
            composer.AddUixCheckbox(LootNames[i], LootInitial[i], v => OnLootChild(composer, context, index, v),
                ElementBounds.Fixed(x + LootIndent, y + (i + 1) * (m.ToggleRow + CheckRowGap), half - LootIndent, 0),
                key: $"loot-{i}");
        }
        double right = x + half + SubGap;
        composer.AddUixCheckbox("Show coordinates", true, v => context.ReportClick($"Show coordinates = {OnOff(v)}"),
            ElementBounds.Fixed(right, y, half, 0));
        composer.AddUixCheckbox("Indeterminate", false, v => context.ReportClick($"Indeterminate = {OnOff(v)}"),
            ElementBounds.Fixed(right, y + m.ToggleRow + CheckRowGap, half, 0), indeterminate: true);
        composer.AddUixCheckbox("Disabled", false, null,
            ElementBounds.Fixed(right, y + 2 * (m.ToggleRow + CheckRowGap), half, 0), enabled: false);
        composer.AddUixCheckbox("Disabled checked", true, null,
            ElementBounds.Fixed(right, y + 3 * (m.ToggleRow + CheckRowGap), half, 0), enabled: false);
        y += 4 * m.ToggleRow + 3 * CheckRowGap + SectionGap;

        // Radio group (left) and switches (right).
        y = Header(composer, "Radio group & switch", x, y, w, m);
        y = FieldLabel(composer, "World size", x, y, half, m);
        FieldLabel(composer, "Switches", right, y - m.LabelLine - LabelGap, half, m);
        var sizes = new List<UixRadioOption>
        {
            new("Small"),
            new("Medium"),
            new("Large"),
            new("Infinite", Enabled: false),
        };
        composer.AddUixRadioGroup(sizes, 1, i => context.ReportClick($"World size = {WorldSizes[i]}"),
            ElementBounds.Fixed(x, y, half, 0), UixOrientation.Vertical, key: "world-size");
        double radioGap = context.Theme.Spacing.Get(2);
        AddSwitch(composer, context, "Auto-jump", true, true, right, y, half);
        AddSwitch(composer, context, "Hold to sprint", false, true, right, y + m.ToggleRow + radioGap, half);
        AddSwitch(composer, context, "Disabled", false, false, right, y + 2 * (m.ToggleRow + radioGap), half);
        AddSwitch(composer, context, "Disabled on", true, false, right, y + 3 * (m.ToggleRow + radioGap), half);
        y += 4 * m.ToggleRow + 3 * radioGap + RowGap;

        y = FieldLabel(composer, "Difficulty", x, y, w, m);
        var difficulty = new List<UixRadioOption> { new("Peaceful"), new("Normal"), new("Hard") };
        composer.AddUixRadioGroup(difficulty, 1, i => context.ReportClick($"Difficulty = {Difficulties[i]}"),
            ElementBounds.Fixed(x, y, 0, 0), UixOrientation.Horizontal, key: "difficulty");
        y += m.ToggleRow + SectionGap;

        // Number input, small input, disabled input.
        y = Header(composer, "Number, small & disabled", x, y, w, m);
        double third = (w - 2 * SubGap) / 3;
        FieldLabel(composer, "Stack size", x, y, third, m);
        FieldLabel(composer, "Small", x + third + SubGap, y, third, m);
        y = FieldLabel(composer, "Disabled", x + 2 * (third + SubGap), y, third, m, enabled: false);
        composer.AddUixNumberInput(ElementBounds.Fixed(x, y, third, 0), 32,
            v => context.ReportClick($"Stack size = {UixNumberMath.Format(v, 1)}"), min: 1, max: 64, step: 1);
        composer.AddUixTextInput(ElementBounds.Fixed(x + third + SubGap, y, third, 0),
            placeholder: "sm size", onChanged: t => context.ReportClick($"Small = \"{t}\""), size: UixInputSize.Sm);
        composer.AddUixTextInput(ElementBounds.Fixed(x + 2 * (third + SubGap), y, third, 0),
            text: "Read only", enabled: false);
    }

    /// <summary>Right column: sliders, text inputs (default + error), search, decimal number, text area.</summary>
    private static void ComposeInputs(GuiComposer composer, ShowcaseViewContext context, Metrics m, double x)
    {
        double w = m.ColumnWidth;
        double half = (w - SubGap) / 2;
        double y = 0;

        y = Header(composer, "Slider & range slider", x, y, w, m);
        y = FieldLabel(composer, "Field of view", x, y, w, m);
        composer.AddUixSlider(30, 120, 90,
            v => context.ReportClick($"Field of view = {UixSliderMath.Format(v, 1, "{v}°")}"),
            ElementBounds.Fixed(x, y, w, 0), step: 1, format: "{v}°", valueLabelWidth: (float)SliderValueWidth);
        y += UixFormMetrics.SliderHeight + RowGap + 2;

        y = FieldLabel(composer, "Comfortable temperature (range)", x, y, w, m) + TooltipRoom;
        composer.AddUixRangeSlider(-20, 40, 8, 26,
            (lo, hi) => context.ReportClick($"Temperature = {UixSliderMath.FormatRange(lo, hi, 1, "{v} °C")}"),
            ElementBounds.Fixed(x, y, w, 0), step: 1, format: "{v} °C", tooltip: UixSliderTooltip.Always);
        y += UixFormMetrics.SliderHeight + SectionGap;

        y = Header(composer, "Text input", x, y, w, m);
        double right = x + half + SubGap;
        FieldLabel(composer, "Player name", x, y, half, m);
        y = FieldLabel(composer, "Server address", right, y, half, m);
        composer.AddUixTextInput(ElementBounds.Fixed(x, y, half, 0), placeholder: "e.g. Tyron",
            onChanged: t => context.ReportClick($"Player name = \"{t}\""), key: "player-name");
        composer.GetUixTextInput("player-name").HelperText = "Focus shows the ring.";
        composer.AddUixTextInput(ElementBounds.Fixed(right, y, half, 0), text: "play.example:42420x",
            onChanged: t => OnServerAddress(composer, context, t), key: "server");
        composer.GetUixTextInput("server").ErrorText = ServerAddressError("play.example:42420x");
        y += m.InputHeight + m.HelperBlock + RowGap;

        FieldLabel(composer, "Search", x, y, half, m);
        y = FieldLabel(composer, "Gamma (step 0.1)", right, y, half, m);
        composer.AddUixSearchInput(ElementBounds.Fixed(x, y, half, 0), text: "copper", placeholder: "Search items…",
            onChanged: t => context.ReportClick($"Search = \"{t}\""));
        composer.AddUixNumberInput(ElementBounds.Fixed(right, y, half, 0), 1.2,
            v => context.ReportClick($"Gamma = {UixNumberMath.Format(v, 0.1)}"), min: 0.5, max: 3, step: 0.1);
        y += m.InputHeight + RowGap;

        // Trailing action icon inside the field (input.action) opening a menu (UixFieldActionMenu), left of it the clear button.
        y = FieldLabel(composer, "Search with options (trailing action menu)", x, y, w, m);
        composer.AddUixSearchInput(ElementBounds.Fixed(x, y, half, 0), text: "copper", placeholder: "Search pages…",
            onChanged: t => context.ReportClick($"Search with options = \"{t}\""), key: "search-options", actionIcon: UixIcon.Sliders);
        composer.AddUixFieldActionMenu(composer.GetUixSearchInput("search-options"),
            SearchScopes.Select((s, i) => UixMenuItem.Radio(s, "forms-scope", i == 0)).ToArray(),
            a => context.ReportClick($"Search scope = {a.Item.Label}"), key: "search-options-menu");
        composer.AddUixTooltip("search-options-menu", "Search options", key: "search-options-tip");
        y += m.InputHeight + RowGap;

        y = FieldLabel(composer, "Sign text", x, y, w, m);
        composer.AddUixTextArea(ElementBounds.Fixed(x, y, w, 0),
            text: "Welcome to the\nCopper Crossing trading post.",
            placeholder: "Write something on the sign…",
            onChanged: t => context.ReportClick($"Sign text = {t.Length} characters"),
            maxLength: 120, showCounter: true);
    }

    private static void AddSwitch(
        GuiComposer composer, ShowcaseViewContext context, string label, bool on, bool enabled, double x, double y, double w)
        => composer.AddUixSwitch(label, on, v => context.ReportClick($"{label} = {OnOff(v)}"),
            ElementBounds.Fixed(x, y, w, 0), enabled: enabled);

    /// <summary>Tri-state parent: checking / unchecking it sets every child.</summary>
    private static void OnAllLoot(GuiComposer composer, ShowcaseViewContext context, bool value)
    {
        for (int i = 0; i < LootNames.Length; i++)
        {
            composer.GetUixCheckbox($"loot-{i}").Checked = value;
        }
        context.ReportClick($"All loot = {OnOff(value)}");
    }

    /// <summary>A child changed: the parent becomes checked, unchecked or indeterminate.</summary>
    private static void OnLootChild(GuiComposer composer, ShowcaseViewContext context, int index, bool value)
    {
        var states = new bool[LootNames.Length];
        for (int i = 0; i < states.Length; i++)
        {
            states[i] = composer.GetUixCheckbox($"loot-{i}").Checked;
        }
        composer.GetUixCheckbox("loot-all").CheckState = UixCheckLogic.Aggregate(states);
        context.ReportClick($"{LootNames[index]} = {OnOff(value)}");
    }

    private static void OnServerAddress(GuiComposer composer, ShowcaseViewContext context, string text)
    {
        string? error = ServerAddressError(text);
        composer.GetUixTextInput("server").ErrorText = error;
        context.ReportClick(error is null ? $"Server address = {text}" : "Server address (invalid port)");
    }

    /// <summary>"host:port" with a port of 1..65535, else an error message.</summary>
    private static string? ServerAddressError(string text)
    {
        int colon = text.LastIndexOf(':');
        if (colon < 0)
        {
            return null;
        }
        string port = text[(colon + 1)..];
        return int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out int p) && p is >= 1 and <= 65535
            ? null
            : "Port must be 1 - 65535.";
    }

    private static string OnOff(bool value) => value ? "on" : "off";

    /// <summary>Section header (small, bold); returns the y below it.</summary>
    private static double Header(GuiComposer composer, string text, double x, double y, double w, Metrics m)
    {
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, m.HeaderLine), UixTextSize.Sm, UixFontWeight.Bold);
        return y + m.HeaderLine + HeaderGap;
    }

    /// <summary>Field label (small, medium weight - the playground's .uix-field__label); returns the y below it.</summary>
    private static double FieldLabel(GuiComposer composer, string text, double x, double y, double w, Metrics m, bool enabled = true)
    {
        composer.AddUixLabel(text, ElementBounds.Fixed(x, y, w, m.LabelLine), UixTextSize.Sm, UixFontWeight.Medium, enabled: enabled);
        return y + m.LabelLine + LabelGap;
    }

    /// <summary>Measured line heights and control sizes (unscaled) for the current theme.</summary>
    private sealed class Metrics
    {
        public Metrics(UixTheme theme, double columnWidth)
        {
            ColumnWidth = columnWidth;
            HeaderLine = Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, UixFontWeight.Bold, theme));
            LabelLine = Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, UixFontWeight.Medium, theme));
            ToggleRow = UixToggle.Measure(UixFormMetrics.CheckSize, UixFormMetrics.CheckSize, "Ag", null, theme).Height;
            InputHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
            HelperBlock = Math.Ceiling(UixTextFieldBase.HelperBlockHeight(theme));
        }

        public double ColumnWidth { get; }

        public double HeaderLine { get; }

        public double LabelLine { get; }

        public double ToggleRow { get; }

        public double InputHeight { get; }

        public double HelperBlock { get; }
    }
}
