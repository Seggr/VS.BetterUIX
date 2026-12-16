using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The playground's Navigation view. Everything at once would not fit the content area, so the view is
/// itself organised by underline tabs (icon, count badge, a disabled tab): "Tabs" (pill tabs and
/// vertical tabs with live settings panels), "Accordion" (single and multiple mode) and "Pagination &amp;
/// stepper". Panels are shown and hidden with <see cref="UixElement.Visible"/>. Interactions are reported
/// in the status line.
/// </summary>
public sealed class NavigationView : IShowcaseView
{
    private const double ColumnGap = 16;
    private const double SectionGap = 14;
    private const double PanelGap = 14;
    private const double RowGap = 8;
    private const double SliderValueWidth = 44;
    private const double CardPadding = 20;

    private static readonly UixTabItem[] TopTabs =
    {
        new("Tabs", UixIcon.Bookmark, Count: 3),
        new("Accordion", UixIcon.Layers),
        new("Pagination & stepper", UixIcon.Map),
        new("Locked", Enabled: false),
    };

    private static readonly UixTabItem[] PillTabs = { new("Overview"), new("Statistics"), new("Achievements") };

    private static readonly string[] PillNotes =
    {
        "Pill tabs reuse the segmented-control look with a sliding thumb.",
        "Statistics panel.",
        "Achievements panel.",
    };

    /// <summary>Tabs of the overflow demo: wider together than <see cref="OverflowStripWidth"/>.</summary>
    private static readonly UixTabItem[] OverflowTabs =
    {
        new("Character"), new("Traits"), new("Armor"), new("Collections"), new("Gourmand"), new("Journal"), new("Skills"),
    };

    /// <summary>Width of the overflow demo strip (unscaled).</summary>
    private const double OverflowStripWidth = 380;

    private static readonly UixTabItem[] SettingsTabs =
    {
        new("Graphics", UixIcon.Eye),
        new("Sound", UixIcon.Bell),
        new("Controls", UixIcon.MousePointer),
        new("Interface", UixIcon.PanelTop),
    };

    private static readonly UixAccordionItem[] SingleItems =
    {
        new("How do I craft a firepit?", "Place sticks and firewood on the ground, then ignite them with a firestarter. The region grows over motion-slow."),
        new("What is temporal stability?", "A measure of how firmly you are anchored in reality. Single mode: opening one closes the others."),
        new("Where do I find copper?", "Look for surface copper nuggets in loose stones."),
    };

    private static readonly UixAccordionItem[] MultipleItems =
    {
        new("Multiple open", "Any number of sections can be open."),
        new("Second section", "Up / Down move between headers; Enter or Space toggles."),
        new("Third section", "Content is clipped while collapsed and skipped by the keyboard."),
    };

    private static readonly UixStepItem[] Steps =
    {
        new("Gather", "Collect resources"),
        new("Craft", "Use the grid"),
        new("Smelt", "Fire the bloomery"),
        new("Smith", "Anvil work"),
    };

    public string Id => "navigation";

    public string Title => "Navigation";

    public UixIcon Icon => UixIcon.Compass;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        var panels = new Panels(composer, TopTabs.Length);
        var settings = new Panels(composer, SettingsTabs.Length);
        double width = context.Width;
        Action<string> report = context.ReportClick;

        composer.AddUixTabs(TopTabs, 0, i =>
        {
            panels.Show(i);
            settings.ShowIf(i == 0);
            report($"Tab: {TopTabs[i].Label}");
        }, ElementBounds.Fixed(0, 0, 0, 0), UixTabsVariant.Underline, key: "nav-top");
        double top = UixNavigationStyles.TabHeight(UixTabsVariant.Underline, context.Theme) + 1 + PanelGap;

        ComposeTabsPanel(composer, context, t, panels, settings, top, width);
        ComposeAccordionPanel(composer, context, t, panels, top, width);
        ComposeProgressPanel(composer, context, t, panels, top, width);

        panels.Show(0);
        settings.Show(0);
    }

    private static void ComposeTabsPanel(
        GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, Panels panels, Panels settings, double top, double width)
    {
        Action<string> report = context.ReportClick;
        double y = panels.Add(0, "tabs-h1", k => t.Header(composer, "Pill tabs", 0, top, width, k));
        panels.Add(0, "tabs-pill", k => composer.AddUixTabs(PillTabs, 0, i =>
        {
            composer.GetUixLabel("tabs-pill-note").Text = PillNotes[i];
            report($"Pill tab: {PillTabs[i].Label}");
        }, ElementBounds.Fixed(0, y, 0, 0), UixTabsVariant.Pill, key: k));
        y += UixNavigationStyles.TabHeight(UixTabsVariant.Pill, context.Theme) + 2 * UixNavigationStyles.TrackInset + RowGap;
        panels.Add(0, "tabs-pill-note", k => t.Hint(composer, PillNotes[0], 0, y, width, k));
        y += t.HintLine + SectionGap;

        // Overflow arrows (tabs.scroll, UixTabOverflow): a fixed-width strip narrower than its tabs.
        y = panels.Add(0, "tabs-h3", k => t.Header(composer, "Tab overflow arrows", 0, y, width, k));
        double overflowWidth = Math.Min(OverflowStripWidth, width);
        panels.Add(0, "tabs-overflow", k => composer.AddUixTabs(OverflowTabs, 0, i => report($"Overflow tab: {OverflowTabs[i].Label}"),
            ElementBounds.Fixed(0, y, overflowWidth, 0), UixTabsVariant.Underline, key: k));
        UixTabs overflowTabs = composer.GetUixTabs("tabs-overflow");
        composer.GetUixScrollView(UixShowcaseDialog.ScrollKey).HandOffWheel(overflowTabs.Bounds, overflowTabs);
        y += UixNavigationStyles.TabHeight(UixTabsVariant.Underline, context.Theme) + 1 + RowGap;
        panels.Add(0, "tabs-overflow-note", k => t.Hint(composer,
            "Arrows scroll by one tab and disable at the ends; the wheel scrolls; the selected tab scrolls into view.", 0, y, width, k));
        y += t.HintLine + SectionGap;

        y = panels.Add(0, "tabs-h2", k => t.Header(composer, "Vertical tabs", 0, y, width, k));
        panels.Add(0, "tabs-vertical", k => composer.AddUixTabs(SettingsTabs, 0, i =>
        {
            settings.Show(i);
            report($"Settings tab: {SettingsTabs[i].Label}");
        }, ElementBounds.Fixed(0, y, UixTabs.DefaultVerticalWidth, 0), UixTabsVariant.Vertical, key: k));

        // Settings panels right of the list (grid gap space-5).
        double px = UixTabs.DefaultVerticalWidth + context.Theme.Spacing.Get(5);
        double pw = Math.Min(360, width - px);
        double toggleRow = UixToggle.Measure(UixFormMetrics.SwitchWidth, UixFormMetrics.SwitchHeight, "Ag", null, context.Theme).Height + RowGap;

        double gy = settings.Add(0, "set-g-l", k => t.Label(composer, "Brightness", px, y, pw, key: k));
        settings.Add(0, "set-g-s", k => composer.AddUixSlider(0, 100, 60, v => report($"Brightness = {UixSliderMath.Format(v, 1, "{v}%")}"),
            ElementBounds.Fixed(px, gy, pw, 0), format: "{v}%", valueLabelWidth: (float)SliderValueWidth, key: k));
        gy += UixFormMetrics.SliderHeight + RowGap + 4;
        settings.Add(0, "set-g-b", k => AddSwitch(composer, report, "Bloom", true, px, gy, pw, k));
        settings.Add(0, "set-g-w", k => AddSwitch(composer, report, "Wave water", false, px, gy + toggleRow, pw, k));

        double sy = settings.Add(1, "set-s-l", k => t.Label(composer, "Master volume", px, y, pw, key: k));
        settings.Add(1, "set-s-s", k => composer.AddUixSlider(0, 100, 80, v => report($"Master volume = {UixSliderMath.Format(v, 1, "{v}%")}"),
            ElementBounds.Fixed(px, sy, pw, 0), format: "{v}%", valueLabelWidth: (float)SliderValueWidth, key: k));
        sy += UixFormMetrics.SliderHeight + RowGap + 4;
        settings.Add(1, "set-s-m", k => AddSwitch(composer, report, "Mute when unfocused", true, px, sy, pw, k));

        settings.Add(2, "set-c-n", k => t.Hint(composer, "Key bindings list.", px, y, pw, k));

        settings.Add(3, "set-i-h", k => AddSwitch(composer, report, "Show block info HUD", true, px, y, pw, k));
        settings.Add(3, "set-i-c", k => AddSwitch(composer, report, "Compact chat", false, px, y + toggleRow, pw, k));

        double listHeight = SettingsTabs.Length * UixNavigationStyles.TabHeight(UixTabsVariant.Vertical, context.Theme)
            + (SettingsTabs.Length - 1) * UixNavigationStyles.TabGap(UixTabsVariant.Vertical, context.Theme);
        y += listHeight + SectionGap;
        y = panels.Add(0, "tabs-h3", k => t.Header(composer, "Horizontal tabs (above)", 0, y, width, k));
        panels.Add(0, "tabs-note", k => t.Hint(composer, "The indicator slides with motion-normal and emphasized easing; Left / Right, Home / End move and select.", 0, y, width, k));
    }

    private static void ComposeAccordionPanel(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, Panels panels, double top, double width)
    {
        Action<string> report = context.ReportClick;
        double half = (width - ColumnGap) / 2;
        double right = half + ColumnGap;
        panels.Add(1, "acc-h1", k => t.Header(composer, "Single (one open at a time)", 0, top, half, k));
        double y = panels.Add(1, "acc-h2", k => t.Header(composer, "Multiple", right, top, half, k));
        panels.Add(1, "acc-single", k => composer.AddUixAccordion(SingleItems, ElementBounds.Fixed(0, y, half, 0), false, new[] { 0 },
            (i, open) => report($"Accordion: {SingleItems[i].Title} ({(open ? "open" : "closed")})"), k));
        panels.Add(1, "acc-multi", k => composer.AddUixAccordion(MultipleItems, ElementBounds.Fixed(right, y, half, 0), true, new[] { 0 },
            (i, open) => report($"Accordion: {MultipleItems[i].Title} ({(open ? "open" : "closed")})"), k));
    }

    private static void ComposeProgressPanel(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, Panels panels, double top, double width)
    {
        Action<string> report = context.ReportClick;
        double y = panels.Add(2, "pg-h1", k => t.Header(composer, "Pagination", 0, top, width, k));
        double row = UixNavigationStyles.PageButtonSize(context.Theme);
        panels.Add(2, "pg-5", k => composer.AddUixPagination(5, 2, p => report($"Page {p} of 5"), ElementBounds.Fixed(0, y, 0, 0), k));
        y += row + 10;
        panels.Add(2, "pg-24", k => composer.AddUixPagination(24, 7, p => report($"Page {p} of 24"), ElementBounds.Fixed(0, y, 0, 0), k));
        y += row + SectionGap;

        y = panels.Add(2, "st-h", k => t.Header(composer, "Stepper", 0, y, width, k));
        double stepperHeight = UixStepper.MeasureHeight(true, context.Theme);
        double buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Sm, context.Theme).Height;
        double cardHeight = CardPadding * 2 + stepperHeight + 12 + buttonHeight;
        panels.Add(2, "st-card", k => composer.AddUixCard(ElementBounds.Fixed(0, y, width, cardHeight), elevation: 1, key: k));
        double inner = width - 2 * CardPadding;
        panels.Add(2, "st-stepper", k => composer.AddUixStepper(Steps, 1, ElementBounds.Fixed(CardPadding, y + CardPadding, inner, stepperHeight), k));

        double by = y + CardPadding + stepperHeight + 12;
        const double nextWidth = 84;
        const double backWidth = 72;
        double nextX = width - CardPadding - nextWidth;
        panels.Add(2, "st-back", k => composer.AddUixButton("Back", () => StepBack(composer),
            ElementBounds.Fixed(nextX - 8 - backWidth, by, backWidth, 0), UixButtonVariant.Ghost, UixButtonSize.Sm, key: k));
        panels.Add(2, "st-next", k => composer.AddUixButton("Next", () => StepNext(composer, report),
            ElementBounds.Fixed(nextX, by, nextWidth, 0), UixButtonVariant.Primary, UixButtonSize.Sm, key: k));
    }

    private static bool StepNext(GuiComposer composer, Action<string> report)
    {
        UixStepper stepper = composer.GetUixStepper("st-stepper");
        int current = stepper.Next();
        SyncStepButtons(composer, stepper);
        report(current >= stepper.Count ? "Stepper: all steps complete" : $"Stepper: step {current + 1} ({Steps[current].Label})");
        return true;
    }

    private static bool StepBack(GuiComposer composer)
    {
        UixStepper stepper = composer.GetUixStepper("st-stepper");
        stepper.Back();
        SyncStepButtons(composer, stepper);
        return true;
    }

    /// <summary>Back is a no-op on the first step (kept enabled: toggling Enabled after composing breaks tab order).</summary>
    private static void SyncStepButtons(GuiComposer composer, UixStepper stepper)
        => composer.GetUixButton("st-next").Text = stepper.NextLabel;

    private static void AddSwitch(GuiComposer composer, Action<string> report, string label, bool on, double x, double y, double w, string key)
        => composer.AddUixSwitch(label, on, v => report($"{label} = {(v ? "on" : "off")}"), ElementBounds.Fixed(x, y, w, 0), key: key);

    /// <summary>Groups element keys into panels and shows one panel at a time.</summary>
    private sealed class Panels
    {
        private readonly GuiComposer composer;
        private readonly List<string>[] keys;
        private int shown;
        private bool enabled = true;

        public Panels(GuiComposer composer, int count)
        {
            this.composer = composer;
            keys = new List<string>[count];
            for (int i = 0; i < count; i++)
            {
                keys[i] = new List<string>();
            }
        }

        /// <summary>Adds an element under <paramref name="key"/> to panel <paramref name="panel"/>.</summary>
        public void Add(int panel, string key, Action<string> add)
        {
            add(key);
            keys[panel].Add(key);
        }

        /// <summary>Same, for helpers that return the y below the added element.</summary>
        public double Add(int panel, string key, Func<string, double> add)
        {
            double y = add(key);
            keys[panel].Add(key);
            return y;
        }

        public void Add(int panel, string key, Func<string, GuiComposer> add)
        {
            add(key);
            keys[panel].Add(key);
        }

        public void Show(int panel)
        {
            shown = panel;
            Apply();
        }

        /// <summary>Hides every panel while <paramref name="visible"/> is false (nested panels).</summary>
        public void ShowIf(bool visible)
        {
            enabled = visible;
            Apply();
        }

        private void Apply()
        {
            for (int p = 0; p < keys.Length; p++)
            {
                foreach (string key in keys[p])
                {
                    if (composer.GetElement(key) is UixElement element)
                    {
                        element.Visible = enabled && p == shown;
                    }
                }
            }
        }
    }
}
