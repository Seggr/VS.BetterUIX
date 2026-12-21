using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Single select (playground <c>.uix-select</c>): an input-styled trigger showing the selected label (or a
/// muted placeholder) and a chevron that flips while the list is open. Click, Enter, Space or Up / Down
/// open the list on the selected option; picking an option closes it and raises <see cref="OnChanged"/>.
/// The list matches the trigger's width (at least 180). Height 0 = the md input height; width 0 = the
/// widest option. With faces per option (<see cref="UixSelectOption.LabelFont"/>, which may load a font) the
/// list is baked when it is first opened, not with the control, so only the selected option's face is asked
/// for before (width 0 measures every option).
/// </summary>
public class UixSelect : UixPopupElement
{
    private readonly UixTextTexture valueText;
    private readonly UixFlipIcon chevron;
    private readonly UixTextTips textTips;
    private string valueFull = "";
    private UixSelectOption[] options;
    private int selectedIndex;
    private string? placeholder;

    /// <summary>
    /// The placeholder shown: the caller's, else the lang key's text, re-read at every compose so it follows Lang loading and
    /// language switches (LO-01).
    /// </summary>
    private string PlaceholderText => placeholder ?? UixStrings.Text(UixStrings.SelectPlaceholderKey, UixStrings.SelectPlaceholderDefault);
    private bool composed;

    /// <summary>The list still has to be baked for the current theme and scale (<see cref="OnPopupOpening"/>).</summary>
    private bool listPending;

    public UixSelect(
        ICoreClientAPI capi,
        ElementBounds bounds,
        IReadOnlyList<UixSelectOption> options,
        int selectedIndex = -1,
        Action<int>? onChanged = null,
        string? placeholder = null,
        bool enabled = true)
        : base(capi, bounds, UixFormStyles.InputClass, listbox: true)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options.ToArray();
        this.selectedIndex = selectedIndex >= 0 && selectedIndex < this.options.Length ? selectedIndex : -1;
        this.placeholder = placeholder;
        OnChanged = onChanged;
        valueText = new UixTextTexture(capi);
        chevron = new UixFlipIcon(capi);
        textTips = new UixTextTips(capi);
        Panel.SetItems(this.options.Select(o => o.ToMenuItem()).ToArray());
        SyncChecks();
        Enabled = enabled;
    }

    /// <summary>Raised with the new index when the user picks an option.</summary>
    public Action<int>? OnChanged { get; set; }

    public IReadOnlyList<UixSelectOption> Options => options;

    /// <summary>The selected index (-1 for none / placeholder). Setting it does not raise <see cref="OnChanged"/>.</summary>
    public int SelectedIndex
    {
        get => selectedIndex;
        set => Select(value, notify: false);
    }

    public UixSelectOption? SelectedOption => selectedIndex >= 0 ? options[selectedIndex] : null;

    public string Placeholder
    {
        get => PlaceholderText;
        set
        {
            placeholder = value ?? "";
            RegenerateValue();
        }
    }

    protected override float PopupMinWidth => Math.Max(UixMenuMetrics.MinWidth, (float)(Bounds.OuterWidth / UixPixel.SafeScale(RuntimeEnv.GUIScale)));

    /// <summary>Selects <paramref name="index"/> (out of range clears to the placeholder).</summary>
    public void Select(int index, bool notify)
    {
        int next = index >= 0 && index < options.Length ? index : -1;
        if (next == selectedIndex)
        {
            return;
        }
        selectedIndex = next;
        SyncChecks();
        RegenerateValue();
        if (notify)
        {
            OnChanged?.Invoke(next);
        }
    }

    /// <summary>
    /// Replaces the options in place (no recompose of the composer) and selects <paramref name="selectedIndex"/> (out of range = the
    /// placeholder), without raising <see cref="OnChanged"/>; an open list closes first. The width stays as composed (fixed bounds keep
    /// theirs; an auto width is not re-measured).
    /// </summary>
    public void SetOptions(IReadOnlyList<UixSelectOption> newOptions, int selectedIndex)
    {
        ArgumentNullException.ThrowIfNull(newOptions);
        ClosePopup();
        options = newOptions.ToArray();
        this.selectedIndex = selectedIndex >= 0 && selectedIndex < options.Length ? selectedIndex : -1;
        Panel.SetItems(options.Select(o => o.ToMenuItem()).ToArray());
        SyncChecks();
        RegenerateValue();
    }

    private void SyncChecks()
    {
        for (int i = 0; i < options.Length; i++)
        {
            Panel.SetChecked(i, i == selectedIndex);
        }
    }

    private static CairoFont ValueFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, UixFormMetrics.Input(UixInputSize.Md, theme).FontSize, theme.Typography.BodyWeight);

    /// <summary><paramref name="font"/> with option <paramref name="index"/>'s own face (<see cref="UixSelectOption.LabelFont"/>); the placeholder (-1) keeps it.</summary>
    private CairoFont OptionFont(int index, CairoFont font)
        => index >= 0 && index < options.Length ? UixFonts.WithOverride(font, options[index].LabelFont) : font;

    /// <summary>Space taken by the chevron and its gap, unscaled.</summary>
    private static float ChevronSpace(UixTheme theme) => UixMenuMetrics.IconSize + theme.Spacing.Get(2);

    public override void BeforeCalcBounds()
    {
        UixTheme theme = CurrentTheme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = m.Height;
        }
        if (Bounds.fixedWidth <= 0)
        {
            CairoFont font = ValueFont(theme);
            double widest = options.Select((o, i) => UixTextTexture.Measure(o.Label, OptionFont(i, font)).Width)
                .Append(UixTextTexture.Measure(PlaceholderText, font).Width)
                .Max() / UixPixel.SafeScale(RuntimeEnv.GUIScale);
            Bounds.fixedWidth = Math.Ceiling(widest + 2 * m.PaddingX + ChevronSpace(theme));
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        listPending = !IsPopupVisible && options.Any(o => o.LabelFont is not null);
        if (!listPending)
        {
            ComposePanel(CurrentTheme);
        }
        chevron.Generate(UixIcon.ChevronDown, UixIcon.ChevronUp, UixMenuMetrics.IconSize);
        composed = true;
        RegenerateValue();
    }

    protected override void OnPopupOpening()
    {
        if (listPending && composed)
        {
            listPending = false;
            ComposePanel(CurrentTheme);
        }
    }

    private void RegenerateValue()
    {
        if (!composed)
        {
            return;
        }
        UixTheme theme = CurrentTheme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        CairoFont font = OptionFont(selectedIndex, ValueFont(theme));
        float available = (float)Bounds.OuterWidth - (2f * m.PaddingX + ChevronSpace(theme)) * GuiScale;
        string text = selectedIndex >= 0 ? options[selectedIndex].Label : PlaceholderText;
        valueFull = text ?? "";
        valueText.Generate(UixTextFit.Truncate(text, available, s => UixTextTexture.Measure(s, font).Width), font);
    }

    protected override void OnActivated()
    {
        if (Enabled)
        {
            TogglePopup(UixListNavigation.Initial(selectedIndex, Panel.Selectable));
        }
    }

    protected override bool OnClosedKeyDown(KeyEvent args)
    {
        if (args.KeyCode is (int)GlKeys.Down or (int)GlKeys.Up)
        {
            OpenPopup(UixListNavigation.Initial(selectedIndex, Panel.Selectable));
            return true;
        }
        return false;
    }

    protected override void OnRowActivated(int row)
    {
        Select(row, notify: true);
        ClosePopup();
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        UixTheme theme = runtime.Theme;
        UixInputMetrics m = UixFormMetrics.Input(UixInputSize.Md, theme);
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        UixColor color = selectedIndex >= 0 ? visual.TextColor : theme.Colors.TextMuted;
        float vx = rect.X + m.PaddingX * scale;
        float vy = rect.CenterY - valueText.Height * 0.5f;
        valueText.Render(vx, vy, color.MultiplyAlpha(visual.Opacity), ZDepth);
        // TY-06: an ellipsized value shows its full text on hover (hit rect = the drawn text; not while the list is open).
        textTips.Clear();
        textTips.AddCut(valueText, vx, vy, valueFull, SelectedOption?.LabelFont);
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, !IsPopupOpen && IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
        float cx = rect.Right - (m.PaddingX + UixMenuMetrics.IconSize * 0.5f) * scale;
        chevron.Render(cx, rect.CenterY, IsPopupOpen, theme.Colors.TextMuted.MultiplyAlpha(visual.Opacity), ZDepth, deltaTime, theme.Motion);
    }

    public override void Dispose()
    {
        base.Dispose();
        valueText.Dispose();
        chevron.Dispose();
        textTips.Dispose();
    }
}

/// <summary>
/// Multi-select (playground <c>.uix-multiselect</c>): the field shows the selected options as small
/// removable chips (in option order) on one line, with a "+N" chip when they do not fit; the list
/// toggles options without closing. A chip's x removes it; Backspace on the closed field removes the
/// most recently added option. <see cref="OnChanged"/> receives the selected indices in option order.
/// Height 0 = the md input height.
/// </summary>
public class UixMultiSelect : UixPopupElement
{
    private readonly List<int> order = new();
    private readonly UixTextTexture[] chipTexts;
    private readonly AnimatedValue<float>[] removeHover;
    private readonly UixTextTexture placeholderText;
    private readonly UixTextTexture overflowText;
    private readonly UixIconTexture removeIcon;
    private readonly UixFlipIcon chevron;
    private readonly Dictionary<int, float> overflowWidths = new();
    private readonly List<(int Option, UixRect Remove)> removeRects = new();
    private UixSelectOption[] options;
    private string? placeholder;

    /// <summary>
    /// The placeholder shown: the caller's, else the lang key's text, re-read at every compose so it follows Lang loading and
    /// language switches (LO-01).
    /// </summary>
    private string PlaceholderText => placeholder ?? UixStrings.Text(UixStrings.SelectPlaceholderKey, UixStrings.SelectPlaceholderDefault);
    private int overflowShown = -1;
    private bool composed;

    public UixMultiSelect(
        ICoreClientAPI capi,
        ElementBounds bounds,
        IReadOnlyList<UixSelectOption> options,
        IEnumerable<int>? selected = null,
        Action<IReadOnlyList<int>>? onChanged = null,
        string? placeholder = null,
        bool enabled = true)
        : base(capi, bounds, UixFormStyles.InputClass, listbox: true)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options.ToArray();
        this.placeholder = placeholder;
        OnChanged = onChanged;
        chipTexts = this.options.Select(_ => new UixTextTexture(capi)).ToArray();
        removeHover = this.options.Select(_ => AnimatedValue.Float(0f)).ToArray();
        placeholderText = new UixTextTexture(capi);
        overflowText = new UixTextTexture(capi);
        removeIcon = new UixIconTexture(capi);
        chevron = new UixFlipIcon(capi);
        Panel.SetItems(this.options.Select(o => o.ToMenuItem()).ToArray());
        foreach (int i in selected ?? Array.Empty<int>())
        {
            if (i >= 0 && i < this.options.Length && !order.Contains(i))
            {
                order.Add(i);
            }
        }
        SyncChecks();
        Enabled = enabled;
    }

    /// <summary>Raised with the selected indices (option order) after a user change.</summary>
    public Action<IReadOnlyList<int>>? OnChanged { get; set; }

    public IReadOnlyList<UixSelectOption> Options => options;

    /// <summary>Selected indices in option order.</summary>
    public IReadOnlyList<int> SelectedIndices => order.OrderBy(i => i).ToArray();

    protected override float PopupMinWidth => Math.Max(UixMenuMetrics.MinWidth, (float)(Bounds.OuterWidth / UixPixel.SafeScale(RuntimeEnv.GUIScale)));

    /// <summary>Replaces the selection without raising <see cref="OnChanged"/>.</summary>
    public void SetSelected(IEnumerable<int> indices)
    {
        ArgumentNullException.ThrowIfNull(indices);
        order.Clear();
        foreach (int i in indices)
        {
            if (i >= 0 && i < options.Length && !order.Contains(i))
            {
                order.Add(i);
            }
        }
        SyncChecks();
    }

    /// <summary>Toggles option <paramref name="index"/> (disabled options cannot be added).</summary>
    public void Toggle(int index, bool notify)
    {
        if (index < 0 || index >= options.Length)
        {
            return;
        }
        if (!order.Remove(index))
        {
            if (!options[index].Enabled)
            {
                return;
            }
            order.Add(index);
        }
        SyncChecks();
        if (notify)
        {
            OnChanged?.Invoke(SelectedIndices);
        }
    }

    private void SyncChecks()
    {
        for (int i = 0; i < options.Length; i++)
        {
            Panel.SetChecked(i, order.Contains(i));
        }
    }

    // Selected values are essential text: sm (TY-03, D5; was xs).
    private static CairoFont ChipFont(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixFormMetrics.Input(UixInputSize.Md, CurrentTheme).Height;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        ComposePanel(theme);
        CairoFont chipFont = ChipFont(theme);
        for (int i = 0; i < options.Length; i++)
        {
            chipTexts[i].Generate(options[i].Label, chipFont);
        }
        placeholderText.Generate(PlaceholderText,
            UixFonts.Create(theme.Typography, UixFormMetrics.Input(UixInputSize.Md, theme).FontSize, theme.Typography.BodyWeight));
        removeIcon.Generate(UixIcon.Close, UixMenuMetrics.ChipRemoveIconSize, UixMenuMetrics.ChipRemoveStroke);
        chevron.Generate(UixIcon.ChevronDown, UixIcon.ChevronUp, UixMenuMetrics.IconSize);
        overflowWidths.Clear();
        overflowShown = -1;
        composed = true;
    }

    /// <summary>Unscaled width of a chip: padding, label, gap, remove button, padding.</summary>
    private float ChipWidth(int option)
        => UixMenuMetrics.ChipPaddingLeft + chipTexts[option].Width / GuiScale + UixMenuMetrics.ChipGap
            + UixMenuMetrics.ChipRemoveSize + UixMenuMetrics.ChipPaddingRight;

    /// <summary>Unscaled width of the "+N" overflow chip (measured once per N).</summary>
    private float OverflowWidth(int hidden)
    {
        if (!overflowWidths.TryGetValue(hidden, out float w))
        {
            UixTextMeasurement m = UixTextTexture.Measure("+" + hidden, ChipFont(CurrentTheme));
            w = 2f * UixMenuMetrics.ChipPaddingLeft + m.Width / GuiScale;
            overflowWidths[hidden] = w;
        }
        return w;
    }

    protected override void OnActivated()
    {
        if (Enabled)
        {
            TogglePopup(UixListNavigation.First(Panel.Selectable));
        }
    }

    protected override bool OnClosedKeyDown(KeyEvent args)
    {
        switch (args.KeyCode)
        {
            case (int)GlKeys.Down:
            case (int)GlKeys.Up:
                OpenPopup(UixListNavigation.First(Panel.Selectable));
                return true;
            case (int)GlKeys.BackSpace:
            case (int)GlKeys.Delete:
                if (order.Count > 0)
                {
                    Toggle(order[^1], notify: true);
                }
                return true;
            default:
                return false;
        }
    }

    protected override void OnRowActivated(int row) => Toggle(row, notify: true);

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (Enabled && args.Button == EnumMouseButton.Left && TryRemoveChipAt(args.X, args.Y))
        {
            args.Handled = true;
            return;
        }
        base.OnMouseDownOnElement(capi, args);
    }

    protected override bool OnTriggerPressWhileOpen(MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left && TryRemoveChipAt(args.X, args.Y))
        {
            return true;
        }
        return base.OnTriggerPressWhileOpen(args);
    }

    private bool TryRemoveChipAt(int x, int y)
    {
        foreach ((int option, UixRect r) in removeRects)
        {
            if (x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom)
            {
                Toggle(option, notify: true);
                return true;
            }
        }
        return false;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        if (!composed)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float opacity = visual.Opacity;
        float cy = rect.CenterY;

        float chevronX = rect.Right - (UixMenuMetrics.MultiPaddingRight + UixMenuMetrics.IconSize * 0.5f) * scale;
        chevron.Render(chevronX, cy, IsPopupOpen, c.TextMuted.MultiplyAlpha(opacity), ZDepth, deltaTime, motion);

        removeRects.Clear();
        int[] shown = order.OrderBy(i => i).ToArray();
        float left = rect.X + UixMenuMetrics.MultiPaddingLeft * scale;
        if (shown.Length == 0)
        {
            float px = left + theme.Spacing.Get(2) * scale;
            placeholderText.Render(px, cy - placeholderText.Height * 0.5f, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
            return;
        }

        float available = (rect.Right - left) / scale - UixMenuMetrics.MultiPaddingRight - UixMenuMetrics.IconSize - theme.Spacing.Get(2);
        float[] widths = shown.Select(ChipWidth).ToArray();
        int fit = UixChipLayout.FitCount(widths, available, UixMenuMetrics.ChipGap, OverflowWidth);
        float[] lefts = UixChipLayout.Lefts(widths, UixMenuMetrics.ChipGap);
        UixVisual chip = UixSelectionStyles.ResolvedChip(theme) with { Opacity = opacity };
        float chipH = UixMenuMetrics.ChipHeight * scale;
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool pointerOver = IsPointerOver(mx, my);
        for (int n = 0; n < fit; n++)
        {
            int option = shown[n];
            var box = new UixRect(left + lefts[n] * scale, cy - chipH * 0.5f, widths[n] * scale, chipH);
            runtime.Shapes.Draw(chip.ToShapeStyle(box, theme, scale), ZDepth);
            UixTextTexture text = chipTexts[option];
            text.Render(box.X + UixMenuMetrics.ChipPaddingLeft * scale, cy - text.Height * 0.5f, c.Text.MultiplyAlpha(opacity), ZDepth);

            float size = UixMenuMetrics.ChipRemoveSize * scale;
            var remove = new UixRect(box.Right - (UixMenuMetrics.ChipPaddingRight + UixMenuMetrics.ChipRemoveSize) * scale, cy - size * 0.5f, size, size);
            removeRects.Add((option, remove));
            bool hover = pointerOver && Enabled && mx >= remove.X && mx < remove.Right && my >= remove.Y && my < remove.Bottom;
            removeHover[option].AnimateTo(hover ? 1f : 0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
            removeHover[option].Update(deltaTime);
            float h = removeHover[option].Value;
            if (h > 0.001f)
            {
                runtime.Shapes.Draw(UixShapeStyle.Solid(remove, UixSelectionStyles.ChipRemoveHover(c).MultiplyAlpha(h), size * 0.5f)
                    with { Opacity = opacity }, ZDepth);
            }
            removeIcon.RenderCentered(remove.CenterX, remove.CenterY, UixColor.Lerp(c.TextMuted, c.Text, h).MultiplyAlpha(opacity), ZDepth);
        }

        int hidden = shown.Length - fit;
        if (hidden > 0)
        {
            if (overflowShown != hidden)
            {
                overflowText.Generate("+" + hidden, ChipFont(theme));
                overflowShown = hidden;
            }
            float x = left + (fit > 0 ? lefts[fit - 1] + widths[fit - 1] + UixMenuMetrics.ChipGap : 0f) * scale;
            var box = new UixRect(x, cy - chipH * 0.5f, OverflowWidth(hidden) * scale, chipH);
            runtime.Shapes.Draw(chip.ToShapeStyle(box, theme, scale), ZDepth);
            overflowText.Render(box.X + UixMenuMetrics.ChipPaddingLeft * scale, cy - overflowText.Height * 0.5f, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in chipTexts)
        {
            t.Dispose();
        }
        placeholderText.Dispose();
        overflowText.Dispose();
        removeIcon.Dispose();
        chevron.Dispose();
    }
}
