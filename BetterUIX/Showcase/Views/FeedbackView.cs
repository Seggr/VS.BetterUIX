using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The playground's Feedback view: badges and chips (count badges on buttons, filter and removable chips),
/// alerts and callouts in four tones (dismissible, with actions), toast buttons, progress bars (determinate
/// with steppers and a "Run", tones, large, indeterminate), spinners, a skeleton card with a loaded state,
/// and tooltips. The playground's HUD stat bars are not part of Batch C. Interactions are reported in the
/// status line.
/// </summary>
public sealed class FeedbackView : IShowcaseView
{
    private const double SectionGap = 20;
    private const double RowGap = 12;
    private const double ItemGap = 8;
    private const double ColumnGap = 16;
    private const double BarGap = 12;

    private static readonly (UixFeedbackTone Tone, string Title, string Body)[] Tones =
    {
        (UixFeedbackTone.Info, "New handbook entries", "You discovered 3 new recipes. Open the handbook (H) to read them."),
        (UixFeedbackTone.Success, "World saved", "All chunks were written to disk."),
        (UixFeedbackTone.Warning, "Temporal storm approaching", "Stability will drop sharply in about 2 in-game hours."),
        (UixFeedbackTone.Danger, "Connection lost", "The server stopped responding. Your progress since the last autosave may be lost."),
    };

    private static readonly (string Text, UixBadgeVariant Variant, UixIcon? Icon, bool Dot)[] Badges =
    {
        ("Primary", UixBadgeVariant.Primary, null, false),
        ("Secondary", UixBadgeVariant.Secondary, null, false),
        ("Outline", UixBadgeVariant.Outline, null, false),
        ("Info", UixBadgeVariant.Info, null, true),
        ("Online", UixBadgeVariant.Success, null, true),
        ("Unstable", UixBadgeVariant.Warning, UixIcon.AlertTriangle, false),
        ("Hostile", UixBadgeVariant.Danger, UixIcon.Close, false),
    };

    private static readonly (string Text, bool Selected)[] Filters =
    {
        ("Copper", false), ("Tin", false), ("Iron", true), ("Gold", false),
    };

    private static readonly string[] Removable = { "Granite", "Basalt", "Andesite" };

    public string Id => "feedback";

    public string Title => "Feedback";

    public UixIcon Icon => UixIcon.Bell;

    public void Compose(GuiComposer composer, ElementBounds contentBounds, ShowcaseViewContext context)
    {
        var t = new ShowcaseText(context.Theme);
        double width = context.Width;
        double y = ComposeBadges(composer, context, t, 0, width) + SectionGap;
        y = ComposeAlerts(composer, context, t, y, width) + SectionGap;
        y = ComposeToasts(composer, context, t, y, width) + SectionGap;
        y = ComposeProgress(composer, context, t, y, width) + SectionGap;
        ComposeTooltips(composer, context, t, y, width);
    }

    private static double ComposeBadges(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Badge & chip", 0, y, width);

        double x = 0;
        foreach ((string text, UixBadgeVariant variant, UixIcon? icon, bool dot) in Badges)
        {
            (double w, _) = UixBadge.Measure(text, variant, icon.HasValue, dot, theme);
            composer.AddUixBadge(text, ElementBounds.Fixed(x, y, 0, 0), variant, icon, dot);
            x += w + ItemGap;
        }
        // Room above the next row for the count badges sticking out of the buttons.
        y += UixFeedbackStyles.BadgeHeight + RowGap + UixFeedbackStyles.CountBadgeOffset;

        double buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        composer.AddUixButton("", () => { report("Notifications (3 unread)"); return true; },
            ElementBounds.Fixed(0, y, 0, 0), UixButtonVariant.Secondary, key: "fb-bell", icon: UixIcon.Bell);
        composer.AddUixTooltip("fb-bell", "Notifications");
        composer.AddUixCountBadge("3", 0, y, buttonHeight);
        x = buttonHeight + ColumnGap;
        double mailWidth = UixButton.MeasureWidth("Mail", UixIcon.File, UixButtonSize.Md, theme);
        composer.AddUixButton("Mail", () => { report("Mail (12)"); return true; },
            ElementBounds.Fixed(x, y, mailWidth, 0), UixButtonVariant.Outline, icon: UixIcon.File);
        composer.AddUixCountBadge("12", x, y, mailWidth);
        x += mailWidth + ColumnGap;
        double chipY = y + (buttonHeight - UixFeedbackStyles.ChipHeight(UixChipSize.Md)) / 2;
        foreach ((string text, UixIcon icon) in new[] { ("Spring, day 4", UixIcon.Leaf), ("24 °C", UixIcon.Sun) })
        {
            composer.AddUixChip(text, ElementBounds.Fixed(x, chipY, 0, 0), icon);
            x += UixChip.Measure(text, hasIcon: true, theme: theme).Width + ItemGap;
        }
        y += buttonHeight + RowGap;

        // Filter chips (toggle) and removable chips.
        x = 0;
        double chipHeight = UixFeedbackStyles.ChipHeight(UixChipSize.Md);
        foreach ((string text, bool selected) in Filters)
        {
            string name = text;
            composer.AddUixChip(text, ElementBounds.Fixed(x, y, 0, 0), selectable: true, selected: selected,
                onToggled: on => report($"Filter {name}: {(on ? "on" : "off")}"));
            x += UixChip.Measure(text, theme: theme).Width + ItemGap;
        }
        x += ColumnGap;
        double smY = y + (chipHeight - UixFeedbackStyles.ChipHeight(UixChipSize.Sm)) / 2;
        var removableKeys = new List<string>();
        for (int i = 0; i < Removable.Length; i++)
        {
            string name = Removable[i];
            string key = $"fb-remove-{i}";
            removableKeys.Add(key);
            composer.AddUixChip(name, ElementBounds.Fixed(x, smY, 0, 0), size: UixChipSize.Sm, removable: true,
                onRemoved: () => report($"Removed chip: {name}"), key: key);
            x += UixChip.Measure(name, removable: true, size: UixChipSize.Sm, theme: theme).Width + ItemGap;
        }
        double smButton = UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;
        composer.AddUixButton("Reset", () =>
        {
            foreach (string key in removableKeys)
            {
                composer.GetUixChip(key).Visible = true;
            }
            report("Reset chips");
            return true;
        }, ElementBounds.Fixed(x + ItemGap, y + (chipHeight - smButton) / 2, 0, 0), UixButtonVariant.Ghost, UixButtonSize.Sm, icon: UixIcon.Refresh);
        y += chipHeight + ItemGap;
        return t.Hint(composer, "Filter chips toggle (click, Enter, Space); removable chips hide on the x or Delete.", 0, y, width);
    }

    private static double ComposeAlerts(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Alert / callout (4 tones)", 0, y, width);
        float actionsHeight = UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;
        for (int i = 0; i < Tones.Length; i++)
        {
            (UixFeedbackTone tone, string title, string body) = Tones[i];
            UixAlertAction[]? actions = i == 3
                ? new[]
                {
                    new UixAlertAction("Reconnect", () => { report("Alert: Reconnect"); return true; }, UixButtonVariant.Danger, UixIcon.Refresh),
                    new UixAlertAction("Main menu", () => { report("Alert: Main menu"); return true; }),
                }
                : null;
            double h = UixAlert.MeasureHeight(width, title, body, dismissible: true, actions is null ? 0f : actionsHeight, theme);
            composer.AddUixAlert(ElementBounds.Fixed(0, y, width, h), tone, title, body, dismissible: true,
                onDismissed: () => report($"Dismissed: {title}"), actions: actions, key: $"fb-alert-{i}");
            y += h + ItemGap;
        }

        y += ItemGap;
        double cw = (width - RowGap) / 2;
        const string calloutBody = "Callout variant: left accent only.";
        for (int row = 0; row < 2; row++)
        {
            double h = 0;
            for (int col = 0; col < 2; col++)
            {
                (_, string title, _) = Tones[row * 2 + col];
                h = Math.Max(h, UixAlert.MeasureHeight(cw, title, calloutBody, theme: theme));
            }
            for (int col = 0; col < 2; col++)
            {
                (UixFeedbackTone tone, string title, _) = Tones[row * 2 + col];
                composer.AddUixAlert(ElementBounds.Fixed(col * (cw + RowGap), y, cw, h), tone, title, calloutBody, callout: true);
            }
            y += h + RowGap;
        }

        composer.AddUixButton("Show dismissed alerts", () =>
        {
            for (int i = 0; i < Tones.Length; i++)
            {
                composer.GetUixAlert($"fb-alert-{i}").Show();
            }
            report("Show dismissed alerts");
            return true;
        }, ElementBounds.Fixed(0, y, 0, 0), UixButtonVariant.Outline, UixButtonSize.Sm, icon: UixIcon.Refresh);
        return y + UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;
    }

    private static double ComposeToasts(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        ICoreClientAPI capi = context.Capi;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Toast stack", 0, y, width);

        void Show(int i)
        {
            (UixFeedbackTone tone, string title, string body) = Tones[i];
            UixToasts.Show(capi, tone, title, body);
        }

        double x = 0;
        var buttons = new (string Text, UixButtonVariant Variant, UixIcon? Icon, int Tone)[]
        {
            ("New…", UixButtonVariant.Primary, UixIcon.Info, 0),
            ("World…", UixButtonVariant.Secondary, UixIcon.CheckCircle, 1),
            ("Temporal…", UixButtonVariant.Secondary, UixIcon.AlertTriangle, 2),
            ("Connection…", UixButtonVariant.Danger, UixIcon.XCircle, 3),
            ("Burst ×4", UixButtonVariant.Outline, null, -1),
        };
        foreach ((string text, UixButtonVariant variant, UixIcon? icon, int tone) in buttons)
        {
            int captured = tone;
            string label = text;
            composer.AddUixButton(text, () =>
            {
                if (captured >= 0)
                {
                    Show(captured);
                }
                else
                {
                    for (int i = 0; i < Tones.Length; i++)
                    {
                        int n = i;
                        capi.Event.RegisterCallback(_ => Show(n), 140 * i, true);
                    }
                }
                report($"Toast: {label}");
                return true;
            }, ElementBounds.Fixed(x, y, 0, 0), variant, UixButtonSize.Sm, icon: icon);
            x += UixButton.MeasureWidth(text, icon, UixButtonSize.Sm, theme) + ItemGap;
        }
        y += UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height + ItemGap;
        return t.Hint(composer, "Toasts stack bottom-right of the screen (max 4) and auto-dismiss after 5 s; hover pauses the timer.", 0, y, width);
    }

    private static double ComposeProgress(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        ICoreClientAPI capi = context.Capi;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Progress, spinner, skeleton", 0, y, width);
        double colW = (width - ColumnGap) / 2;
        double right = colW + ColumnGap;
        double smButton = UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height;

        // Left column: progress bars.
        double ly = y;
        composer.AddUixLabel("Smelting copper", ElementBounds.Fixed(0, ly, colW - 60, t.LabelLine), UixTextSize.Sm);
        composer.AddUixLabel("40%", ElementBounds.Fixed(colW - 44, ly, 44, t.LabelLine), UixTextSize.Sm, tone: UixLabelTone.Muted, key: "fb-progress-text");
        ly += t.LabelLine + 6;
        composer.AddUixProgress(ElementBounds.Fixed(0, ly, colW, 0), 40, key: "fb-progress");
        ly += UixFeedbackStyles.ProgressHeight + BarGap;

        void Set(float value)
        {
            UixProgress bar = composer.GetUixProgress("fb-progress");
            bar.Value = value;
            composer.GetUixLabel("fb-progress-text").Text = $"{bar.Value:0}%";
        }

        void Step()
        {
            if (!context.IsShowing(composer))
            {
                return;
            }
            UixProgress bar = composer.GetUixProgress("fb-progress");
            Set(bar.Value + 7);
            if (bar.Value < 100)
            {
                capi.Event.RegisterCallback(_ => Step(), 260, true);
            }
        }

        double bx = 0;
        foreach ((string text, int delta, UixIcon? icon) in new (string, int, UixIcon?)[] { ("−10", -10, null), ("+10", 10, null), ("Run", 0, UixIcon.Refresh) })
        {
            int d = delta;
            string label = text;
            composer.AddUixButton(text, () =>
            {
                if (d == 0)
                {
                    Set(0);
                    capi.Event.RegisterCallback(_ => Step(), 260, true);
                }
                else
                {
                    Set(composer.GetUixProgress("fb-progress").Value + d);
                }
                report($"Progress: {label}");
                return true;
            }, ElementBounds.Fixed(bx, ly, 0, 0), d == 0 ? UixButtonVariant.Secondary : UixButtonVariant.Outline, UixButtonSize.Sm, icon: icon);
            bx += UixButton.MeasureWidth(text, icon, UixButtonSize.Sm, theme) + ItemGap;
        }
        ly += smButton + BarGap;
        composer.AddUixProgress(ElementBounds.Fixed(0, ly, colW, 0), 100, tone: UixFeedbackTone.Success);
        ly += UixFeedbackStyles.ProgressHeight + BarGap;
        composer.AddUixProgress(ElementBounds.Fixed(0, ly, colW, 0), 65, tone: UixFeedbackTone.Warning);
        ly += UixFeedbackStyles.ProgressHeight + BarGap;
        composer.AddUixProgress(ElementBounds.Fixed(0, ly, colW, 0), 18, tone: UixFeedbackTone.Danger, large: true);
        ly += UixFeedbackStyles.ProgressHeightLg + BarGap;
        composer.AddUixLabel("Generating world…", ElementBounds.Fixed(0, ly, colW - 100, t.LabelLine), UixTextSize.Sm);
        composer.AddUixLabel("indeterminate", ElementBounds.Fixed(colW - 96, ly, 96, t.LabelLine), UixTextSize.Sm, tone: UixLabelTone.Muted);
        ly += t.LabelLine + 6;
        composer.AddUixProgress(ElementBounds.Fixed(0, ly, colW, 0), indeterminate: true);
        ly += UixFeedbackStyles.ProgressHeight;

        // Right column: spinners and the skeleton card.
        double ry = y;
        double sx = right;
        const double spinnerRow = 36;
        foreach (UixSpinnerSize size in new[] { UixSpinnerSize.Sm, UixSpinnerSize.Md, UixSpinnerSize.Lg })
        {
            float s = UixSpinner.SizeOf(size);
            composer.AddUixSpinner(ElementBounds.Fixed(sx, ry + (spinnerRow - s) / 2, 0, 0), size);
            sx += s + ColumnGap;
        }
        t.Hint(composer, "Spinner sm / md / lg", sx, ry + (spinnerRow - t.HintLine) / 2, right + colW - sx);
        ry += spinnerRow + BarGap;

        const double pad = 20;
        const double avatar = 40;
        const double block = 72;
        double cardHeight = pad + avatar + RowGap + block + pad;
        composer.AddUixCard(ElementBounds.Fixed(right, ry, colW, cardHeight), elevation: 1);
        double inner = colW - 2 * pad;
        double lineX = right + pad + avatar + RowGap;
        double lineW = colW - pad - avatar - RowGap - pad;
        var skeleton = new List<string> { "fb-sk-0", "fb-sk-1", "fb-sk-2", "fb-sk-3" };
        composer.AddUixSkeleton(ElementBounds.Fixed(right + pad, ry + pad, avatar, avatar), circle: true, key: skeleton[0]);
        composer.AddUixSkeleton(ElementBounds.Fixed(lineX, ry + pad + 4, lineW * 0.6, 14), key: skeleton[1]);
        composer.AddUixSkeleton(ElementBounds.Fixed(lineX, ry + pad + 4 + 14 + 8, lineW * 0.35, 12), key: skeleton[2]);
        composer.AddUixSkeleton(ElementBounds.Fixed(right + pad, ry + pad + avatar + RowGap, inner, block), key: skeleton[3]);

        // Loaded state, same size (hidden until toggled).
        var loaded = new List<string> { "fb-ld-0", "fb-ld-1", "fb-ld-2", "fb-ld-3" };
        composer.AddUixIcon(UixIcon.User, ElementBounds.Fixed(right + pad + 8, ry + pad + 8, 24, 24), 24, UixIconTone.Primary, key: loaded[0]);
        composer.AddUixLabel("Saraty", ElementBounds.Fixed(lineX, ry + pad, lineW, 0), UixTextSize.Base, UixFontWeight.Bold, key: loaded[1]);
        composer.AddUixLabel("Online · Copper Crossing", ElementBounds.Fixed(lineX, ry + pad + 22, lineW, 0), UixTextSize.Sm, tone: UixLabelTone.Muted, key: loaded[2]);
        composer.AddUixLabel("Loaded content replaces the skeleton at the same size, so nothing jumps.",
            ElementBounds.Fixed(right + pad, ry + pad + avatar + RowGap, inner, 0), UixTextSize.Sm, tone: UixLabelTone.Muted, key: loaded[3]);
        foreach (string key in loaded)
        {
            ((UixElement)composer.GetElement(key)).Visible = false;
        }
        ry += cardHeight + BarGap;
        bool isLoaded = false;
        composer.AddUixButton("Toggle loaded", () =>
        {
            isLoaded = !isLoaded;
            foreach (string key in skeleton)
            {
                ((UixElement)composer.GetElement(key)).Visible = !isLoaded;
            }
            foreach (string key in loaded)
            {
                ((UixElement)composer.GetElement(key)).Visible = isLoaded;
            }
            report(isLoaded ? "Skeleton: loaded" : "Skeleton: loading");
            return true;
        }, ElementBounds.Fixed(right, ry, 0, 0), UixButtonVariant.Outline, UixButtonSize.Sm);
        ry += smButton;
        return Math.Max(ly, ry);
    }

    private static void ComposeTooltips(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        UixTheme theme = context.Theme;
        Action<string> report = context.ReportClick;
        y = t.Header(composer, "Tooltip", 0, y, width);
        double x = 0;
        double buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;

        composer.AddUixButton("Top (default)", () => { report("Tooltip: Top"); return true; },
            ElementBounds.Fixed(x, y, 0, 0), UixButtonVariant.Outline, key: "fb-tip-top");
        composer.AddUixTooltip("fb-tip-top", "Tooltips appear after 450 ms on hover, instantly on keyboard focus.");
        x += UixButton.MeasureWidth("Top (default)", null, UixButtonSize.Md, theme) + ItemGap;

        composer.AddUixButton("Bottom", () => { report("Tooltip: Bottom"); return true; },
            ElementBounds.Fixed(x, y, 0, 0), UixButtonVariant.Outline, key: "fb-tip-bottom");
        composer.AddUixTooltip("fb-tip-bottom", "Placed below", side: UixTooltipSide.Bottom);
        x += UixButton.MeasureWidth("Bottom", null, UixButtonSize.Md, theme) + ItemGap;

        composer.AddUixButton("", () => { report("Settings"); return true; },
            ElementBounds.Fixed(x, y, 0, 0), UixButtonVariant.Secondary, key: "fb-tip-settings", icon: UixIcon.Settings);
        composer.AddUixTooltip("fb-tip-settings", "Settings", "Esc");
        x += buttonHeight + ItemGap;

        (double bw, double bh) = UixBadge.Measure("Hover me", UixBadgeVariant.Outline, theme: theme);
        composer.AddUixBadge("Hover me", ElementBounds.Fixed(x, y + (buttonHeight - bh) / 2, bw, bh), UixBadgeVariant.Outline, key: "fb-tip-badge");
        composer.AddUixTooltip("fb-tip-badge", "Badges and any other element can carry a tooltip.");
    }
}
