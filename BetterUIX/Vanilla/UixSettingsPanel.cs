using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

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
    public UixTextBlock? BannerTitle { get; init; }

    /// <summary>The banner's paragraphs, each in its own font (they can be in different languages).</summary>
    public IReadOnlyList<UixTextBlock> BannerBody { get; init; } = Array.Empty<UixTextBlock>();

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

    /// <summary>
    /// Runs a page action (a row's reset button, the Save / Revert bar): the host guards it, then rebuilds the page when the flag is set.
    /// Null: the action runs directly.
    /// </summary>
    public Action<Action, bool>? Run { get; init; }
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
    public const string NavUpKey = "betteruix-settings-nav-up";
    public const string NavDownKey = "betteruix-settings-nav-down";
    public const string BarKey = "betteruix-settings-bar";
    public const string BarStatusKey = "betteruix-settings-bar-status";
    public const string BarSaveKey = "betteruix-settings-bar-save";
    public const string BarRevertKey = "betteruix-settings-bar-revert";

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
        UixTabItem[] items = NavItems(state.Pages);
        int selected = Math.Clamp(state.PageIndex, 0, Math.Max(0, items.Length - 1));
        ComposeNav(composer, g, items, selected, state, callbacks, scroll, originX, originY, keySuffix, theme);
        composer.AddUixButton(state.BackText, () =>
        {
            callbacks.Back?.Invoke();
            return true;
        }, Bounds(g.Back, originX, originY), UixButtonVariant.Outline, key: BackKey + keySuffix);

        float bannerHeight = 0f;
        if (state.BannerTitle is { } bannerTitle)
        {
            bannerHeight = (float)Math.Ceiling(UixAlert.MeasureHeight(g.Content.Width, bannerTitle, state.BannerBody, false, 0f, theme));
            composer.AddUixAlert(Bounds(g.Content with { Height = bannerHeight }, originX, originY), UixFeedbackTone.Warning, bannerTitle,
                state.BannerBody, key: BannerKey + keySuffix);
        }
        // A page with pending edits (mod pages) gets its Save / Revert bar pinned under the rows; never while searching.
        UixSettingsActionBar? bar = !searching && state.Pages.Count > 0 ? state.Pages[selected].ActionBar : null;
        (UixRect viewport, UixRect barRect) = UixSettingsWindowLayout.ViewportWithBar(g.Content, bannerHeight,
            bar is null ? 0f : UixSettingsWindowLayout.ActionBarHeight);
        if (bar is not null)
        {
            ComposeBar(composer, barRect, bar, callbacks, originX, originY, keySuffix, theme);
        }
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
            if (row.Kind == UixSettingKind.MultiLine)
            {
                // Stacked: label + description over the full row width (less the reset button), the field across the row below.
                float reserve = row.OnReset is null ? 0f : UixSettingsWindowLayout.ResetSlot;
                float stackedText = (float)Math.Ceiling(TextHeight(row, Math.Max(0f, rowsWidth - reserve), theme));
                layoutItems.Add(UixSettingsLayoutItem.StackedRow(stackedText, MultiLineHeight(row, theme, rowsWidth), reserve));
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

    /// <summary>The page list's items (title, icon; headings without an icon).</summary>
    public static UixTabItem[] NavItems(IReadOnlyList<UixSettingPage> pages)
        => pages.Select(p => new UixTabItem(p.Title, p.IsHeading ? null : p.Icon, Heading: p.IsHeading)).ToArray();

    /// <summary>
    /// The width the page list needs to show every title in full (<see cref="UixTabs.PreferredVerticalWidth"/>, measured at the drawn
    /// font: the UI font weight included), what <see cref="UixSettingsWindowLayout.NavWidthFor"/> sizes the left column from. When the
    /// list overflows the column (<paramref name="navColumn"/> at that width: <see cref="UixNavColumnLayout"/>) it scrolls and loses the
    /// scroll gutter, so the gutter is added. Main thread (Cairo).
    /// </summary>
    public static float NavPreferredWidth(UixTabItem[] items, UixRect navColumn, UixTheme theme)
    {
        float preferred = UixTabs.PreferredVerticalWidth(items, theme);
        float itemHeight = UixNavigationStyles.TabHeight(UixTabsVariant.Vertical, theme);
        float gap = UixNavigationStyles.TabGap(UixTabsVariant.Vertical, theme);
        return UixNavColumnLayout.Fit(navColumn, items.Length, itemHeight, gap, UixScrollView.Gutter).Scrolls
            ? preferred + UixScrollView.Gutter
            : preferred;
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

        // Overflow: an up arrow above and a down arrow below the list (one entry per click, disabled at the ends); the wheel still scrolls.
        UixNavOverflowLayout overflow = UixNavOverflow.Layout(g.Nav, fit.ContentHeight);
        fit = UixNavColumnLayout.Fit(overflow.Viewport, items.Length, itemHeight, gap, UixScrollView.Gutter);
        var up = new UixNavScrollArrow(composer.Api, Bounds(overflow.Up, originX, originY), down: false);
        var down = new UixNavScrollArrow(composer.Api, Bounds(overflow.Down, originX, originY), down: true);
        composer.AddInteractiveElement(up, NavUpKey + keySuffix);

        composer.BeginUixScroll(Bounds(overflow.Viewport, originX, originY), Math.Max(fit.ContentHeight, 1f), NavScrollKey + keySuffix);
        var nav = new UixNavList(composer.Api, Bounds(new UixRect(0f, 0f, fit.ListWidth, fit.ContentHeight), 0, 0), items, selected,
            i => callbacks.SelectPage?.Invoke(i));
        composer.AddInteractiveElement(nav, NavKey + keySuffix);
        composer.EndUixScroll();
        composer.AddInteractiveElement(down, NavDownKey + keySuffix);

        if (composer.GetElement(NavScrollKey + keySuffix) is UixScrollView view)
        {
            // The list is taller than the view: follow its focused page (below), not the whole list's top.
            view.FollowsFocus = false;
            view.ScrollTo(UixNavColumnLayout.Reveal(fit, state.NavScroll, selected, itemHeight, gap), animate: false);
            nav.OnFocusMoved = i => view.ScrollTo(UixNavColumnLayout.Reveal(fit, view.TargetOffset, i, itemHeight, gap));
            float viewportHeight = fit.Viewport.Height;
            float content = fit.ContentHeight;
            up.CanStep = () => UixNavOverflow.CanStepUp(view.TargetOffset);
            down.CanStep = () => UixNavOverflow.CanStepDown(view.TargetOffset, viewportHeight, content);
            up.OnStep = () => view.ScrollTo(UixNavOverflow.Step(view.TargetOffset, -1, itemHeight, gap, viewportHeight, content));
            down.OnStep = () => view.ScrollTo(UixNavOverflow.Step(view.TargetOffset, 1, itemHeight, gap, viewportHeight, content));
        }
    }

    /// <summary>
    /// The Save / Revert bar (<c>settings.actionbar</c>) at <paramref name="rect"/>: the status line (<c>settings.status.*</c>, one line,
    /// ellipsized) on the left, Revert (outline) and Save (primary, rightmost) Md buttons on the right, 8 apart.
    /// </summary>
    private static void ComposeBar(GuiComposer composer, UixRect rect, UixSettingsActionBar bar, UixSettingsPanelCallbacks callbacks,
        double originX, double originY, string keySuffix, UixTheme theme)
    {
        composer.AddInteractiveElement(new UixStyledBox(composer.Api, Bounds(rect, originX, originY), UixSettingsStyles.ActionBarClass), BarKey + keySuffix);
        float pad = UixSettingsWindowLayout.ActionBarPaddingX;
        float buttonH = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float y = rect.Y + MathF.Floor((rect.Height - buttonH) / 2f);
        float saveW = (float)Math.Ceiling(UixButton.MeasureWidth(bar.SaveText, null, UixButtonSize.Md, theme));
        float revertW = (float)Math.Ceiling(UixButton.MeasureWidth(bar.RevertText, null, UixButtonSize.Md, theme));
        float saveX = rect.Right - pad - saveW;
        float revertX = saveX - UixGapRoles.ButtonRow - revertW;
        Action<Action, bool> run = callbacks.Run ?? ((a, _) => a());
        composer.AddUixButton(bar.RevertText, () =>
        {
            if (bar.OnRevert is { } revert)
            {
                run(revert, true);
            }
            return true;
        }, Bounds(new UixRect(revertX, y, revertW, buttonH), originX, originY), UixButtonVariant.Outline, enabled: bar.RevertEnabled,
            key: BarRevertKey + keySuffix);
        composer.AddUixButton(bar.SaveText, () =>
        {
            if (bar.OnSave is { } save)
            {
                run(save, true);
            }
            return true;
        }, Bounds(new UixRect(saveX, y, saveW, buttonH), originX, originY), UixButtonVariant.Primary, enabled: bar.SaveEnabled,
            key: BarSaveKey + keySuffix);
        float textX = rect.X + pad;
        float textW = Math.Max(0f, revertX - UixGapRoles.ButtonRow - textX);
        float lineH = (float)Math.Ceiling(UixLabel.LineHeight(UixTextSize.Sm, null, theme));
        var status = new UixLabel(composer.Api, bar.Line, Bounds(new UixRect(textX, rect.Y + MathF.Floor((rect.Height - lineH) / 2f), textW, lineH),
            originX, originY), UixTextSize.Sm, null, UixLabelTone.Muted, wrap: false)
        {
            StyleClass = UixSettingsStyles.StatusClass(bar.StatusKind),
        };
        composer.AddInteractiveElement(status, BarStatusKey + keySuffix);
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
        // A reset button takes the left of the control column: full-width controls give it room.
        float full = UixSettingsWindowLayout.ControlWidth - (row.OnReset is null ? 0f : UixSettingsWindowLayout.ResetSlot);
        return row.Kind switch
        {
            UixSettingKind.Switch => (UixFormMetrics.SwitchWidth, UixFormMetrics.SwitchHeight),
            UixSettingKind.Slider => (full, UixFormMetrics.SliderHeight),
            UixSettingKind.Number => (UixSettingsWindowLayout.FieldWidth, input),
            UixSettingKind.Text => (UixSettingsWindowLayout.FieldWidth, input),
            UixSettingKind.MultiLine => (full, MultiLineHeight(row, theme, full)),
            UixSettingKind.Select => (UixSettingsWindowLayout.FieldWidth, input),
            UixSettingKind.Hotkey => (UixSettingsWindowLayout.FieldWidth, input),
            UixSettingKind.Button => ((float)Math.Ceiling(UixButton.MeasureWidth(row.ButtonText, null, UixButtonSize.Md, theme)),
                UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height),
            _ => (0f, 0f),
        };
    }

    /// <summary>A slider's value column: wide enough for the texts of both ends in the drawn font (<see cref="UixSettingsWindowLayout.ValueColumn"/>).</summary>
    private static float ValueColumn(UixTheme theme, string min, string max)
    {
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);
        return UixSettingsWindowLayout.ValueColumn(Math.Max(UixTextTexture.Measure(min, font).Width, UixTextTexture.Measure(max, font).Width)
            / UixPixel.SafeScale(RuntimeEnv.GUIScale));
    }

    /// <summary>
    /// A multi-line field's height for a field <paramref name="width"/> wide: the row's fixed height, else the text's lines as the field
    /// wraps them (measured with the editor's font at the editor's width; at least its line breaks), through
    /// <see cref="UixSettingsWindowLayout.MultiLineVisibleLines"/>, at the editor font's line height plus the text area's insets.
    /// </summary>
    private static float MultiLineHeight(UixSettingRow row, UixTheme theme, float width)
    {
        if (row.MultiLineHeight > 0f)
        {
            return row.MultiLineHeight;
        }
        string text = row.Text?.Get() ?? "";
        (CairoFont font, float lineHeight, UixInsets insets) = MultiLineMetrics(theme);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        int wrapPx = Math.Max(1, (int)Math.Floor(Math.Max(1f, width - insets.Left - insets.Right) * scale));
        int lines = Math.Max(UixSettingsWindowLayout.TextLines(text), UixTextTexture.Measure(text, font, wrapPx).Lines.Length);
        return UixSettingsWindowLayout.MultiLineFieldHeight(UixSettingsWindowLayout.MultiLineVisibleLines(lines), lineHeight, insets.Top + insets.Bottom);
    }

    /// <summary>The text area editor's font (as <c>UixTextFieldBase.EditorFont</c>), its unscaled line height and the field insets.</summary>
    private static (CairoFont Font, float LineHeight, UixInsets Insets) MultiLineMetrics(UixTheme theme)
    {
        CairoFont font = UixFonts.Create(theme.Typography, UixFormMetrics.Input(UixInputSize.Md, theme).FontSize, theme.Typography.BodyWeight);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        return (font, (float)(font.GetFontExtents().Height / scale), UixTextArea.EditorInsets(theme));
    }

    /// <summary>
    /// Whether <paramref name="row"/>'s multi-line field now wraps to more lines than its height was built for (the window then rebuilds with
    /// the taller field, keeping focus and caret). Never throws (false).
    /// </summary>
    public static bool MultiLineOutgrown(GuiComposer composer, UixSettingRow row)
    {
        try
        {
            if (row.MultiLineHeight > 0f || composer.GetElement(row.ControlKey) is not UixTextArea area)
            {
                return false;
            }
            UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
            (_, float lineHeight, UixInsets insets) = MultiLineMetrics(theme);
            float needed = UixSettingsWindowLayout.MultiLineFieldHeight(UixSettingsWindowLayout.MultiLineVisibleLines(area.WrappedLineCount), lineHeight,
                insets.Top + insets.Bottom);
            return needed > area.Bounds.fixedHeight + 0.5;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void ComposeRow(GuiComposer composer, UixSettingRow row, UixSettingsRowGeometry geo, double x, double y,
        UixSettingsPanelState state, UixSettingsPanelCallbacks callbacks, UixTheme theme)
    {
        bool enabled = row.IsEnabled?.Invoke() ?? true;
        UixRect t = geo.Text;
        string labelKey = row.ControlKey + "-label";
        if (row.Kind == UixSettingKind.Info)
        {
            composer.AddUixLabel(row.Label, ElementBounds.Fixed(x + t.X, y + t.Y, t.Width, 0), UixTextSize.Sm,
                tone: row.DescriptionIsError ? UixLabelTone.Danger : UixLabelTone.Muted, key: labelKey);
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
                UixTextSize.Sm, tone: conflict || row.DescriptionIsError ? UixLabelTone.Danger : UixLabelTone.Muted, key: row.ControlKey + "-description");
        }

        UixRect c = geo.Control;
        ElementBounds bounds = ElementBounds.Fixed(x + c.X, y + c.Y, c.Width, c.Height);
        Action<UixSettingRow, Action> write = callbacks.Write ?? ((_, a) => a());
        if (row.OnReset is { } reset)
        {
            // Ghost icon button at the left of the control column, centred on the control (Run rebuilds: the field shows the new value).
            float size = UixSettingsWindowLayout.ResetSize;
            float rx = geo.Row.Width - UixSettingsWindowLayout.ControlWidth;
            double ry = y + c.Y + MathF.Floor((c.Height - size) / 2f);
            if (row.Kind == UixSettingKind.MultiLine)
            {
                // Stacked row: the reset button at the right end of the label line (the field spans the row below).
                rx = geo.Row.Width - size;
                ry = y + t.Y;
            }
            string resetKey = row.ControlKey + "-reset";
            composer.AddUixButton("", () =>
            {
                (callbacks.Run ?? ((a, _) => a()))(reset, true);
                return true;
            }, ElementBounds.Fixed(x + rx, ry, size, size), UixButtonVariant.Ghost, UixButtonSize.Sm,
                enabled: enabled, key: resetKey, icon: UixIcon.Refresh);
            if (!string.IsNullOrEmpty(row.ResetTooltip))
            {
                composer.AddUixTooltip(resetKey, row.ResetTooltip!, side: UixTooltipSide.Top);
            }
        }
        switch (row.Kind)
        {
            case UixSettingKind.Switch when row.Bool is { } value:
                composer.AddUixSwitch("", value.Get(), on => write(row, () => value.Set(on)), bounds, enabled: enabled, key: row.ControlKey);
                break;
            case UixSettingKind.Slider when row.Int is { } value && row.Slider is { } spec:
                var slider = new UixSlider(composer.Api, bounds, spec.Min, spec.Max, value.Get(), spec.Step, null, null, UixSliderTooltip.Auto,
                    ValueColumn(theme, spec.Format(spec.Min), spec.Format(spec.Max)), enabled)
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
            case UixSettingKind.Slider when row.Number is { } number && row.NumberSpec is { IsBounded: true } numberSpec:
                var fraction = new UixSlider(composer.Api, bounds, (float)numberSpec.Min, (float)numberSpec.Max, (float)numberSpec.Normalize(number.Get()),
                    (float)numberSpec.Step, null, null, UixSliderTooltip.Auto,
                    ValueColumn(theme, numberSpec.Text(numberSpec.Min), numberSpec.Text(numberSpec.Max)), enabled)
                {
                    ValueFormatter = v => numberSpec.Text(v),
                };
                if (numberSpec.CommitOnRelease)
                {
                    fraction.OnValueCommitted = v => write(row, () => number.Set(numberSpec.Normalize(v)));
                }
                else
                {
                    fraction.OnValueChanged = v => write(row, () => number.Set(numberSpec.Normalize(v)));
                }
                composer.AddInteractiveElement(fraction, row.ControlKey);
                break;
            case UixSettingKind.Number when row.Number is { } number:
                UixNumberSpec field = row.NumberSpec ?? new UixNumberSpec(double.NegativeInfinity, double.PositiveInfinity, 1d);
                composer.AddUixNumberInput(bounds, number.Get(), v => write(row, () => number.Set(field.Normalize(v))), field.Min, field.Max, field.Step,
                    enabled, row.ControlKey);
                MarkInvalid(composer, row);
                break;
            case UixSettingKind.Text when row.Text is { } text:
                composer.AddUixTextInput(bounds, text.Get(), null, s => write(row, () => text.Set(s ?? "")), UixInputSize.Md, enabled, row.ControlKey);
                MarkInvalid(composer, row);
                break;
            case UixSettingKind.MultiLine when row.Text is { } text:
                composer.AddUixTextArea(bounds, text.Get(), null, s => write(row, () => text.Set(s ?? "")), 0, false, enabled, row.ControlKey);
                if (composer.GetElement(row.ControlKey) is UixTextArea area)
                {
                    // Never cut typed or pasted text to the visible lines: the window grows the field instead (MultiLineOutgrown).
                    area.MaxLinesOverride = MultiLineMaxLines;
                }
                MarkInvalid(composer, row);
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

    /// <summary>The line limit of a settings multi-line field (generous: the field grows, the text is never cut).</summary>
    private const int MultiLineMaxLines = 10000;

    /// <summary>A field whose row shows an error (<see cref="UixSettingRow.DescriptionIsError"/>) gets the invalid look.</summary>
    private static void MarkInvalid(GuiComposer composer, UixSettingRow row)
    {
        if (row.DescriptionIsError && composer.GetElement(row.ControlKey) is UixTextFieldBase field)
        {
            field.Invalid = true;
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
                case UixSlider slider when row.Number is { } n:
                    slider.Value = (float)(row.NumberSpec?.Normalize(n.Get()) ?? n.Get());
                    slider.Enabled = enabled;
                    break;
                case UixNumberInput number when row.Number is { } n:
                    // Typed values stay as typed (the field has the focus); only a value changed elsewhere is written back.
                    if (!number.Editor.HasFocus && number.Value != n.Get())
                    {
                        number.Value = n.Get();
                    }
                    number.Enabled = enabled;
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
