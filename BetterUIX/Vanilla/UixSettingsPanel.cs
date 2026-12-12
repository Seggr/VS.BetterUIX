using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla;

/// <summary>What the settings panel shows (see <see cref="UixSettingsPanel"/>).</summary>
internal sealed class UixSettingsPanelState
{
    public IReadOnlyList<UixSettingPage> Pages { get; init; } = Array.Empty<UixSettingPage>();

    public int PageIndex { get; init; }

    /// <summary>Non-blank: the rows of every page that match (grouped), instead of the current page.</summary>
    public string Query { get; init; } = "";

    /// <summary>Show the current page's advanced rows (the "Advanced Settings" toggle; vanilla "Show all available settings").</summary>
    public bool ShowAdvanced { get; init; }

    /// <summary>Restart banner (null = none).</summary>
    public string? BannerTitle { get; init; }

    public string? BannerBody { get; init; }

    public string SearchPlaceholder { get; init; } = "Search...";

    public string BackText { get; init; } = "Back";

    /// <summary>Shown when a search finds nothing ({0} = the query).</summary>
    public string NoResultsText { get; init; } = "No settings match \"{0}\".";

    /// <summary>Text for a capture field's prompt.</summary>
    public string CapturePrompt { get; init; } = "Press a key...";

    /// <summary>
    /// Page list scroll offset to start from (unscaled) when the pages do not fit the column (scrolling panel only); the selected
    /// page is brought into view from there.
    /// </summary>
    public float NavScroll { get; init; }
}

/// <summary>What the panel's controls call back into.</summary>
internal sealed class UixSettingsPanelCallbacks
{
    public Action<int>? SelectPage { get; init; }

    public Action<string>? SearchChanged { get; init; }

    public Action? Back { get; init; }

    /// <summary>Runs a row's write (the host guards it, then re-syncs the controls or rebuilds the page).</summary>
    public Action<UixSettingRow, Action>? Write { get; init; }

    /// <summary>Passed to every <see cref="UixHotkeyInput.SuppressHotkeys"/>.</summary>
    public Action<bool>? SuppressHotkeys { get; init; }
}

/// <summary>
/// Composes the BetterUIX settings window's content from the pure model (<see cref="UixSettingPage"/> rows) into a composer, at
/// the geometry of <see cref="UixSettingsWindowLayout"/>: the search box, the page list and Back on the left; the restart banner and
/// the rows (section headers; label + short description left, the control right-aligned) on the right, in a scroll view. Used by
/// the in-game window (<see cref="UixSettingsWindow"/>) and the showcase preview (without a scroll view, rows cut at the bottom).
/// Only BetterUIX elements.
/// </summary>
internal static class UixSettingsPanel
{
    public const string SearchKey = "betteruix-settings-search";
    public const string NavKey = "betteruix-settings-nav";
    public const string BackKey = "betteruix-settings-back";
    public const string BannerKey = "betteruix-settings-banner";
    public const string ScrollKey = "betteruix-settings-scroll";
    public const string NavScrollKey = "betteruix-settings-nav-scroll";

    /// <summary>
    /// Adds the panel at window coordinates (the composer's current parent = the window). Returns the rows shown (for value
    /// syncing by <see cref="UixSettingRow.ControlKey"/>). With <paramref name="scroll"/> false the rows are not scrolled and rows
    /// that do not fit are left out (the showcase lives in a scroll view itself).
    /// </summary>
    public static IReadOnlyList<UixSettingRow> Compose(GuiComposer composer, UixSettingsWindowGeometry g, UixSettingsPanelState state,
        UixSettingsPanelCallbacks callbacks, bool scroll, double originX = 0, double originY = 0, string keySuffix = "")
    {
        ICoreClientAPI capi = composer.Api;
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        bool searching = UixSettingsSearch.Tokens(state.Query).Length > 0;

        composer.AddUixSearchInput(Bounds(g.Search, originX, originY), state.Query, state.SearchPlaceholder,
            text => callbacks.SearchChanged?.Invoke(text), key: SearchKey + keySuffix);
        UixTabItem[] items = state.Pages.Select(p => new UixTabItem(p.Title, p.Icon)).ToArray();
        int selected = Math.Clamp(state.PageIndex, 0, Math.Max(0, items.Length - 1));
        ComposeNav(composer, g, items, selected, state, callbacks, scroll, originX, originY, keySuffix, theme);
        composer.AddUixButton(state.BackText, () =>
        {
            callbacks.Back?.Invoke();
            return true;
        }, Bounds(g.Back, originX, originY), UixButtonVariant.Outline, key: BackKey + keySuffix);

        float bannerHeight = 0f;
        if (state.BannerTitle is not null)
        {
            bannerHeight = (float)Math.Ceiling(UixAlert.MeasureHeight(g.Content.Width, state.BannerTitle, state.BannerBody, false, 0f, theme));
            composer.AddUixAlert(Bounds(g.Content with { Height = bannerHeight }, originX, originY), UixFeedbackTone.Warning, state.BannerTitle,
                state.BannerBody, key: BannerKey + keySuffix);
        }
        UixRect viewport = UixSettingsWindowLayout.Viewport(g.Content, bannerHeight);
        float rowsWidth = scroll ? Math.Max(0f, viewport.Width - UixScrollView.Gutter) : viewport.Width;

        // Headers and rows to show.
        var entries = new List<(string? Header, UixSettingRow? Row)>();
        if (searching)
        {
            foreach (UixSettingsSearchGroup group in UixSettingsSearch.Filter(state.Pages, state.Query))
            {
                entries.Add((group.Title, null));
                entries.AddRange(group.Rows.Select(r => ((string?)null, (UixSettingRow?)r)));
            }
        }
        else if (state.Pages.Count > 0)
        {
            foreach (UixSettingSection section in state.Pages[selected].VisibleSections(state.ShowAdvanced))
            {
                if (!string.IsNullOrEmpty(section.Title))
                {
                    entries.Add((section.Title, null));
                }
                entries.AddRange(section.Rows.Select(r => ((string?)null, (UixSettingRow?)r)));
            }
        }

        float textWidth = UixSettingsWindowLayout.TextWidth(rowsWidth);
        var layoutItems = new List<UixSettingsLayoutItem>(entries.Count);
        foreach ((string? header, UixSettingRow? row) in entries)
        {
            if (header is not null)
            {
                layoutItems.Add(UixSettingsLayoutItem.Header());
                continue;
            }
            bool note = row!.Kind == UixSettingKind.Info;
            float width = note ? rowsWidth : textWidth;
            float text = (float)Math.Ceiling(TextHeight(row, width, theme));
            if (note)
            {
                layoutItems.Add(UixSettingsLayoutItem.Note(text));
                continue;
            }
            (float cw, float ch) = ControlSize(row, theme);
            layoutItems.Add(UixSettingsLayoutItem.Row(text, ch, cw));
        }
        UixSettingsRowsLayout layout = UixSettingsWindowLayout.LayoutRows(layoutItems, rowsWidth);

        double baseX = originX + viewport.X;
        double baseY = originY + viewport.Y;
        if (scroll)
        {
            composer.BeginUixScroll(Bounds(viewport, originX, originY), Math.Max(layout.Height, 1f), ScrollKey + keySuffix);
            baseX = 0;
            baseY = 0;
        }

        var shown = new List<UixSettingRow>();
        if (entries.Count == 0 && searching)
        {
            composer.AddUixLabel(string.Format(state.NoResultsText, state.Query.Trim()), ElementBounds.Fixed(baseX, baseY + UixSettingsWindowLayout.NoResultsTop, rowsWidth, 0),
                UixTextSize.Sm, tone: UixLabelTone.Muted);
        }
        for (int i = 0; i < entries.Count; i++)
        {
            UixSettingsRowGeometry geo = layout.Items[i];
            if (!scroll && geo.Row.Bottom > viewport.Height)
            {
                break;
            }
            (string? header, UixSettingRow? row) = entries[i];
            if (header is not null)
            {
                composer.AddUixLabel(header, ElementBounds.Fixed(baseX + geo.Text.X, baseY + geo.Text.Y + UixSettingsWindowLayout.HeaderTextOffsetY, geo.Text.Width, 0), UixTextSize.Sm,
                    theme.Typography.HeadingWeight, UixLabelTone.Muted);
                continue;
            }
            ComposeRow(composer, row!, geo, baseX, baseY, state, callbacks, theme);
            shown.Add(row!);
        }

        if (scroll)
        {
            composer.EndUixScroll();
        }
        return shown;
    }

    /// <summary>
    /// The page list in <see cref="UixSettingsWindowGeometry.Nav"/>. Pages that fit: the list fills the column (as always). More pages
    /// than the column holds (any number: developer mode, Komet, later pages): with <paramref name="scroll"/> the list goes in its own
    /// scroll view over the column (<see cref="UixNavColumnLayout"/>), clipped there (never over Back), the selected page scrolled into
    /// view from <see cref="UixSettingsPanelState.NavScroll"/> and the keyboard-focused page followed. Without <paramref name="scroll"/>
    /// (showcase preview, itself inside a scroll view: no nesting) the list is unchanged.
    /// </summary>
    private static void ComposeNav(GuiComposer composer, UixSettingsWindowGeometry g, UixTabItem[] items, int selected,
        UixSettingsPanelState state, UixSettingsPanelCallbacks callbacks, bool scroll, double originX, double originY, string keySuffix,
        UixTheme theme)
    {
        float itemHeight = UixNavigationStyles.TabHeight(UixTabsVariant.Vertical, theme);
        float gap = UixNavigationStyles.TabGap(UixTabsVariant.Vertical, theme);
        UixNavColumnFit fit = UixNavColumnLayout.Fit(g.Nav, items.Length, itemHeight, gap, UixScrollView.Gutter);
        if (!scroll || !fit.Scrolls)
        {
            composer.AddUixNavList(items, selected, i => callbacks.SelectPage?.Invoke(i), Bounds(g.Nav, originX, originY), key: NavKey + keySuffix);
            return;
        }

        composer.BeginUixScroll(Bounds(g.Nav, originX, originY), Math.Max(fit.ContentHeight, 1f), NavScrollKey + keySuffix);
        var nav = new UixNavList(composer.Api, Bounds(new UixRect(0f, 0f, fit.ListWidth, fit.ContentHeight), 0, 0), items, selected,
            i => callbacks.SelectPage?.Invoke(i));
        composer.AddInteractiveElement(nav, NavKey + keySuffix);
        composer.EndUixScroll();

        if (composer.GetElement(NavScrollKey + keySuffix) is UixScrollView view)
        {
            // The list is taller than the view: follow its focused page (below), not the whole list's top.
            view.FollowsFocus = false;
            view.ScrollTo(UixNavColumnLayout.Reveal(fit, state.NavScroll, selected, itemHeight, gap), animate: false);
            nav.OnFocusMoved = i => view.ScrollTo(UixNavColumnLayout.Reveal(fit, view.TargetOffset, i, itemHeight, gap));
        }
    }

    /// <summary>Height of a row's label + description at <paramref name="width"/> (unscaled).</summary>
    private static double TextHeight(UixSettingRow row, float width, UixTheme theme)
    {
        if (row.Kind == UixSettingKind.Info)
        {
            return UixLabel.Measure(row.Label, UixTextSize.Sm, null, width, theme).Height;
        }
        double h = UixLabel.Measure(row.Label, UixTextSize.Base, theme.Typography.ButtonWeight, width, theme).Height;
        if (!string.IsNullOrEmpty(row.Description))
        {
            h += UixSettingsWindowLayout.DescriptionGap + UixLabel.Measure(row.Description, UixTextSize.Sm, null, width, theme).Height;
        }
        return h;
    }

    /// <summary>Unscaled control size of a row (0 width = the whole control column).</summary>
    private static (float Width, float Height) ControlSize(UixSettingRow row, UixTheme theme)
    {
        float input = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        return row.Kind switch
        {
            UixSettingKind.Switch => (UixFormMetrics.SwitchWidth, UixFormMetrics.SwitchHeight),
            UixSettingKind.Slider => (UixSettingsWindowLayout.ControlWidth, UixFormMetrics.SliderHeight),
            UixSettingKind.Select => (UixSettingsWindowLayout.FieldWidth, input),
            UixSettingKind.Hotkey => (UixSettingsWindowLayout.FieldWidth, input),
            UixSettingKind.Button => ((float)Math.Ceiling(UixButton.MeasureWidth(row.ButtonText, null, UixButtonSize.Md, theme)),
                UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height),
            _ => (0f, 0f),
        };
    }

    private static void ComposeRow(GuiComposer composer, UixSettingRow row, UixSettingsRowGeometry geo, double x, double y,
        UixSettingsPanelState state, UixSettingsPanelCallbacks callbacks, UixTheme theme)
    {
        bool enabled = row.IsEnabled?.Invoke() ?? true;
        UixRect t = geo.Text;
        string labelKey = row.ControlKey + "-label";
        if (row.Kind == UixSettingKind.Info)
        {
            composer.AddUixLabel(row.Label, ElementBounds.Fixed(x + t.X, y + t.Y, t.Width, 0), UixTextSize.Sm, tone: UixLabelTone.Muted, key: labelKey);
            return;
        }
        composer.AddUixLabel(row.Label, ElementBounds.Fixed(x + t.X, y + t.Y, t.Width, 0), UixTextSize.Base, theme.Typography.ButtonWeight,
            enabled: enabled, key: labelKey);
        if (UixSettingsText.HasMoreThan(row.Help, row.Description))
        {
            composer.AddUixTooltip(labelKey, row.Help!, side: UixTooltipSide.Top);
        }
        if (!string.IsNullOrEmpty(row.Description))
        {
            double labelHeight = Math.Ceiling(UixLabel.Measure(row.Label, UixTextSize.Base, theme.Typography.ButtonWeight, t.Width, theme).Height);
            bool conflict = row.Kind == UixSettingKind.Hotkey && row.Conflict is not null && ReferenceEquals(row.Description, row.Conflict);
            composer.AddUixLabel(row.Description, ElementBounds.Fixed(x + t.X, y + t.Y + labelHeight + UixSettingsWindowLayout.DescriptionGap, t.Width, 0),
                UixTextSize.Sm, tone: conflict ? UixLabelTone.Danger : UixLabelTone.Muted, key: row.ControlKey + "-description");
        }

        UixRect c = geo.Control;
        ElementBounds bounds = ElementBounds.Fixed(x + c.X, y + c.Y, c.Width, c.Height);
        Action<UixSettingRow, Action> write = callbacks.Write ?? ((_, a) => a());
        switch (row.Kind)
        {
            case UixSettingKind.Switch when row.Bool is { } value:
                composer.AddUixSwitch("", value.Get(), on => write(row, () => value.Set(on)), bounds, enabled: enabled, key: row.ControlKey);
                break;
            case UixSettingKind.Slider when row.Int is { } value && row.Slider is { } spec:
                var slider = new UixSlider(composer.Api, bounds, spec.Min, spec.Max, value.Get(), spec.Step, null, null, UixSliderTooltip.Auto,
                    UixSettingsWindowLayout.ValueLabelWidth, enabled)
                {
                    ValueFormatter = v => spec.Format((int)Math.Round(v)),
                    AlarmValue = spec.AlarmValue,
                };
                if (spec.CommitOnRelease)
                {
                    slider.OnValueCommitted = v => write(row, () => value.Set((int)Math.Round(v)));
                }
                else
                {
                    slider.OnValueChanged = v => write(row, () => value.Set((int)Math.Round(v)));
                }
                composer.AddInteractiveElement(slider, row.ControlKey);
                break;
            case UixSettingKind.Select when row.Int is { } value && row.Options is { } options:
                composer.AddUixSelect(bounds, options.Select((o, i) => new UixSelectOption(o) { LabelFont = OptionLabelFont(row, i) }).ToArray(),
                    Math.Clamp(value.Get(), -1, options.Count - 1),
                    i => write(row, () => value.Set(i)), enabled: enabled, key: row.ControlKey);
                break;
            case UixSettingKind.Hotkey:
                var input = new UixHotkeyInput(composer.Api, bounds, row.HotkeyText?.Invoke(), null, enabled)
                {
                    ConflictText = row.Conflict,
                    CapturePrompt = state.CapturePrompt,
                    SuppressHotkeys = callbacks.SuppressHotkeys,
                };
                input.OnCaptured = comb =>
                {
                    write(row, () => row.OnHotkeyCaptured?.Invoke(comb));
                    input.Value = row.HotkeyText?.Invoke();
                };
                composer.AddInteractiveElement(input, row.ControlKey);
                break;
            case UixSettingKind.Button:
                composer.AddUixButton(row.ButtonText ?? "", () =>
                {
                    write(row, () => row.OnClick?.Invoke());
                    return true;
                }, bounds, row.Danger ? UixButtonVariant.Danger : UixButtonVariant.Outline, enabled: enabled, key: row.ControlKey);
                break;
        }
    }

    /// <summary>
    /// Re-reads every shown row's value and enabled state into its control (after a write changed other settings, e.g. a
    /// quality preset or dynamic colour grading). Sets values without raising the controls' callbacks.
    /// </summary>
    public static void Sync(GuiComposer composer, IReadOnlyList<UixSettingRow> rows)
    {
        foreach (UixSettingRow row in rows)
        {
            GuiElement? element = composer.GetElement(row.ControlKey);
            bool enabled = row.IsEnabled?.Invoke() ?? true;
            switch (element)
            {
                case UixSwitch sw when row.Bool is { } b:
                    sw.SetChecked(b.Get(), notify: false);
                    sw.Enabled = enabled;
                    break;
                case UixSlider slider when row.Int is { } v:
                    slider.Value = v.Get();
                    slider.Enabled = enabled;
                    break;
                case UixSelect select when row.Int is { } v:
                    if (select.SelectedIndex != v.Get())
                    {
                        select.Select(v.Get(), notify: false);
                    }
                    select.Enabled = enabled;
                    break;
                case UixElement other:
                    other.Enabled = enabled;
                    break;
            }
            if (composer.GetElement(row.ControlKey + "-label") is UixLabel label && row.Kind != UixSettingKind.Info)
            {
                label.Enabled = enabled;
            }
        }
    }

    /// <summary>Option <paramref name="index"/>'s face hook from <see cref="UixSettingRow.OptionFont"/>, or null (the control's font).</summary>
    private static Func<CairoFont, CairoFont>? OptionLabelFont(UixSettingRow row, int index)
        => row.OptionFont is { } face ? font => face(index, font) : null;

    private static ElementBounds Bounds(UixRect r, double ox, double oy) => UixFixedBounds.Of(ox, oy, r); // whole units (R9)
}
