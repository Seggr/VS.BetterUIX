using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.ModDb;

namespace BetterUIX.Vanilla.MainMenu.ModDownloads;

/// <summary>
/// Composes the restyled mod download cards (<see cref="UixModDownloadsLayout"/>) under vanilla's composer codes, the card's rect as the
/// composer bounds. Looks, all existing classes: the card (<c>card</c>, elevation 4) with the modal title bar (<c>nav</c> text,
/// <c>divider</c>) and <c>button.close</c>; body text <c>label.muted</c> (vanilla's yellow "Please note!" in the
/// <c>alert.warning</c> text colour); ModDB errors <c>label.danger</c>; the retraction note an <c>alert.warning</c> (<c>alert.danger</c> when
/// a release was force-retracted); one <c>card.raised</c> row per mod (id <c>label</c>, version <c>label.muted</c>, error
/// <c>label.danger</c>, status <c>label.muted</c> / <c>label</c> when installed / <c>label.danger</c> when failed, a <c>progress.track</c>
/// with the <c>progress.bar.*</c> of its tone); footer buttons <c>button.*</c> (Cancel outline left, the rest right, primary last).
/// Draw order = insertion order at the default depth (the card first: cards draw at -0.1; the rows use <see cref="ModDownloadsRowCard"/>
/// at the default order so the list's clip applies to them).
/// </summary>
internal static class ModDownloadsBuilder
{
    private const string MeasureCode = "betteruix-moddownloads-measure";
    private const string ErrorKey = "errortext";
    private const string ConfirmKey = "confirmButton";
    private const string TitleKey = "titleText";
    private const string WarningKey = "retractionWarning";
    private const string JoinKey = "joinBtn";
    private const string IgnoreKey = "ignoreRetractionsBtn";

    /// <summary>ModDB error codes of a retracted release (vanilla: 4101 retracted, 4032 / 4102 cannot be ignored).</summary>
    private const int Retracted = 4101;
    private const int CannotIgnore = 4032;
    private const int RetractedForced = 4102;

    private static readonly Regex NoteColor = new("color\\s*=\\s*\"#ffff80\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>What a composer was built for: window size, GUI scale, sidebar width and bar height (a change rebuilds the card).</summary>
    public static (int Width, int Height, float Scale, float Sidebar, float Bar) WindowKey(ScreenManager manager)
    {
        int w = manager.GamePlatform.WindowSize.Width;
        int h = manager.GamePlatform.WindowSize.Height;
        float scale = MainMenuUi.GuiScale;
        float sidebar = MainMenuLeftPatch.SidebarWidth > 0f ? MainMenuLeftPatch.SidebarWidth : (float)UixModsScreenLayout.MenuColumn * scale;
        float bar = MainMenuLeftPatch.IsLive ? Math.Min(h, UixMainMenuScreenLayout.BarHeight * scale) : 0f;
        return (w, h, scale, sidebar, bar);
    }

    /// <summary>
    /// Builds the composer of the state's stage over <paramref name="previous"/> (vanilla's or ours: its element states carry over and
    /// its elements are retired for forwarding) and stores it in <see cref="ModDownloadsState.Composer"/>. Throws when the menu runtime
    /// is unavailable (the caller keeps the previous composer).
    /// </summary>
    public static void Build(GuiScreen screen, ModDownloadsState state, GuiComposer? previous, IReadOnlyList<ModDownloadsEntry> entries)
    {
        ScreenManager manager = screen.ScreenManager;
        ICoreClientAPI api = manager.api;
        if (!MainMenuUi.TryGetRuntime(api, out UixRuntime? runtime))
        {
            throw new InvalidOperationException("the main-menu runtime is not available");
        }
        UixTheme theme = runtime.Theme;
        var window = WindowKey(manager);
        UixRect area = UixModDownloadsLayout.Area(window.Width, window.Height, window.Scale, window.Sidebar, window.Bar);
        bool rebuild = previous is not null && ReferenceEquals(previous, state.Composer);
        if (state.Stage == ModDownloadsStage.Install)
        {
            BuildInstall(api, theme, state, previous, entries, area, rebuild);
        }
        else
        {
            BuildDisclaimer(api, theme, state, previous, area);
        }
        state.Window = window;
        state.SeenVersion = MainMenuUi.Version;
    }

    private static void BuildDisclaimer(ICoreClientAPI api, UixTheme theme, ModDownloadsState state, GuiComposer? previous, UixRect area)
    {
        // Carried over from the replaced composer (vanilla's worker thread may already have written into it).
        var previousError = previous?.GetElement(ErrorKey) as GuiElementDynamicText;
        var previousConfirm = previous?.GetElement(ConfirmKey) as GuiElementTextButton;
        string error = previousError?.GetText() ?? "";
        bool confirmEnabled = previousConfirm?.Enabled ?? false;

        float pad = UixModDownloadsLayout.Padding;
        float cardW = UixModalLayout.Width(UixModDownloadsLayout.DisclaimerWidth, area.Width);
        float inner = Math.Max(0f, cardW - 2f * pad);
        float titleBarH = TitleBarHeight(theme);
        string vtml = NoteColor.Replace(state.Text + "\r\n\r\n" + Lang.Get("downloadmods-disclaimer"),
            "color=\"" + Hex6(TextColor(UixFeedbackStyles.AlertClass(UixFeedbackTone.Warning, false), theme)) + "\"");
        CairoFont bodyFont = MainMenuUi.Font(theme.Typography.Sizes.Base, theme.Typography.BodyWeight, TextColor(UixFormStyles.LabelMutedClass, theme));
        float bodyH = Math.Max(UixModDownloadsLayout.BodyMinHeight, (float)Math.Ceiling(MeasureRichtext(vtml, bodyFont, inner, state.Link)));
        float bodyTop = titleBarH + pad;
        float y = bodyTop + bodyH + UixModDownloadsLayout.BlockGap + UixWorldsModalLayout.FooterGap;

        string cancelText = Lang.Get("general-cancel");
        string confirmText = Lang.Get("Download mods");
        float bh = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float leftW = (float)UixButton.MeasureWidth(cancelText, null, UixButtonSize.Md, theme);
        float confirmW = (float)UixButton.MeasureWidth(confirmText, null, UixButtonSize.Md, theme);
        UixWorldsModalFooter footer = UixWorldsModalLayout.Footer(cardW, leftW, new[] { confirmW }, bh);
        UixRect card = UixWorldsModalLayout.Card(cardW, y + footer.Height + pad, area);
        float buttonsY = card.Height - pad - footer.Height;
        // A card clamped to a small window keeps its footer and clips the body above it.
        float bodyView = Math.Max(0f, Math.Min(bodyH, buttonsY - UixModDownloadsLayout.BlockGap - UixWorldsModalLayout.FooterGap - bodyTop));

        GuiComposer c = ScreenManager.GuiComposers.Create(MainMenuModDownloadsFeature.DisclaimerCode,
            ElementBounds.Fixed(card.X, card.Y, card.Width, card.Height));
        state.Building = c;
        AddShell(c, api, card, titleBarH, state.Title, state.Cancel);
        var errorSink = new UixDynamicTextSink(api, error);
        c.AddInteractiveElement(errorSink, ErrorKey);
        c.BeginClip(ElementBounds.Fixed(pad, bodyTop, inner, bodyView));
        // Vanilla blanks the request text when it shows a ModDB error in its place.
        c.AddRichtext(error.Length > 0 ? "" : vtml, bodyFont, ElementBounds.Fixed(0, 0, inner, bodyH), state.Link, "centertext");
        var errorLabel = new UixLabel(api, error, ElementBounds.Fixed(0, 0, inner, bodyH), UixTextSize.Base, null, UixLabelTone.Danger)
        {
            Visible = error.Length > 0,
        };
        c.AddInteractiveElement(errorLabel, "betteruix-md-error");
        c.EndClip();
        AddButton(c, api, cancelText, state.Cancel, footer.Left, buttonsY, UixButtonVariant.Outline, "betteruix-md-cancel", true);
        AddButton(c, api, confirmText, state.Confirm, footer.Right[0], buttonsY, UixButtonVariant.Primary, ConfirmKey, confirmEnabled);
        c.Compose();

        state.Building = null;
        state.Composer = c;
        state.Body = c.GetRichtext("centertext");
        state.BodyFont = bodyFont;
        state.BodyBlanked = error.Length > 0;
        state.ErrorSink = errorSink;
        state.ErrorLabel = errorLabel;
        state.RetireText(ErrorKey, previousError);
        state.RetireButton(ConfirmKey, previousConfirm);
    }

    private static void BuildInstall(ICoreClientAPI api, UixTheme theme, ModDownloadsState state, GuiComposer? previous,
        IReadOnlyList<ModDownloadsEntry> entries, UixRect area, bool rebuild)
    {
        var previousTitle = previous?.GetElement(TitleKey) as GuiElementDynamicText;
        var previousWarning = previous?.GetElement(WarningKey) as GuiElementDynamicText;
        var previousJoin = previous?.GetElement(JoinKey) as GuiElementTextButton;
        var previousIgnore = previous?.GetElement(IgnoreKey) as GuiElementTextButton;
        string title = previousTitle?.GetText() ?? Lang.Get("Downloading mods...");
        bool retracted = entries.Any(e => e.Info.ErrorCode is Retracted or CannotIgnore or RetractedForced);
        bool forced = entries.Any(e => e.Info.ErrorCode is CannotIgnore or RetractedForced);
        string warning = previousWarning?.GetText()
            ?? Lang.Get(forced ? "modinstall-retracted-releases-forced" : "modinstall-retracted-releases");
        string joinText = previousJoin?.Text ?? Lang.Get("Join Server");
        bool joinEnabled = previousJoin?.Enabled ?? false;
        bool ignoreEnabled = previousIgnore?.Enabled ?? !forced;

        float pad = UixModDownloadsLayout.Padding;
        float gap = UixModDownloadsLayout.BlockGap;
        float cardW = UixModalLayout.Width(UixModDownloadsLayout.ListWidth, area.Width);
        float inner = Math.Max(0f, cardW - 2f * pad);
        float titleBarH = TitleBarHeight(theme);
        float y = titleBarH + pad;
        float alertTop = y;
        float alertH = retracted ? (float)Math.Ceiling(UixAlert.MeasureHeight(inner, warning, null, theme: theme)) : 0f;
        if (retracted)
        {
            y += alertH + gap;
        }
        float listTop = y;
        float contentH = UixModDownloadsLayout.ListHeight(entries.Count);
        y += Math.Max(UixModDownloadsLayout.ListMinHeight, contentH) + gap + UixWorldsModalLayout.FooterGap;

        string cancelText = Lang.Get("general-cancel");
        string ignoreText = Lang.Get("Install Anyways");
        float bh = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float leftW = (float)UixButton.MeasureWidth(cancelText, null, UixButtonSize.Md, theme);
        var rightWidths = new List<float>();
        if (retracted)
        {
            rightWidths.Add((float)UixButton.MeasureWidth(ignoreText, null, UixButtonSize.Md, theme));
        }
        rightWidths.Add((float)UixButton.MeasureWidth(joinText, null, UixButtonSize.Md, theme));
        UixWorldsModalFooter footer = UixWorldsModalLayout.Footer(cardW, leftW, rightWidths, bh);
        UixRect card = UixWorldsModalLayout.Card(cardW, y + footer.Height + pad, area);
        float buttonsY = card.Height - pad - footer.Height;
        float listView = Math.Max(0f, buttonsY - gap - UixWorldsModalLayout.FooterGap - listTop);

        GuiComposer c = ScreenManager.GuiComposers.Create(MainMenuModDownloadsFeature.InstallCode,
            ElementBounds.Fixed(card.X, card.Y, card.Width, card.Height));
        state.Building = c;
        AddShell(c, api, card, titleBarH, null, state.Cancel);
        float titleLine = TitleLine(theme);
        float titleX = UixModalLayout.TitlePaddingLeft + UixModalLayout.IconSize + UixModalLayout.TitleGap;
        float titleW = Math.Max(0f, card.Width - titleX - UixModalLayout.TitlePaddingRight - UixModalLayout.CloseSize - UixModalLayout.TitleGap);
        var titleLabel = new UixLabel(api, title, ElementBounds.Fixed(titleX, Math.Max(0f, (titleBarH - 1f - titleLine) / 2f), titleW, titleLine),
            UixTextSize.Lg, theme.Typography.HeadingWeight, UixLabelTone.Default, wrap: false);
        c.AddInteractiveElement(titleLabel, "betteruix-md-title");
        var titleSink = new UixDynamicTextSink(api, title);
        c.AddInteractiveElement(titleSink, TitleKey);
        UixDynamicTextSink? warningSink = null;
        if (retracted)
        {
            warningSink = new UixDynamicTextSink(api, warning);
            c.AddInteractiveElement(warningSink, WarningKey);
            c.AddUixAlert(ElementBounds.Fixed(pad, alertTop, inner, alertH), forced ? UixFeedbackTone.Danger : UixFeedbackTone.Warning, warning,
                icon: UixIcon.AlertTriangle, key: "betteruix-md-alert");
        }

        // The rows: a scroll view (its content is the list; rows a gutter narrower so the scrollbar never covers them).
        var rows = new List<ModDownloadsRow>(entries.Count);
        float rowW = Math.Max(0f, inner - UixScrollView.Gutter);
        c.BeginUixScroll(ElementBounds.Fixed(pad, listTop, inner, listView), contentH, "betteruix-md-list");
        for (int i = 0; i < entries.Count; i++)
        {
            ModDownloadsEntry entry = entries[i];
            float top = UixModDownloadsLayout.RowTop(i);
            string errorText = entry.Info.FormatErrorCode();
            UixModDownloadRow r = UixModDownloadsLayout.Row(rowW, errorText.Length > 0);
            var rowCard = new ModDownloadsRowCard(api, Fixed(r.Row, top));
            c.AddInteractiveElement(rowCard, "betteruix-md-row-" + i);
            c.AddInteractiveElement(new UixLabel(api, entry.Id, Fixed(r.Name, top), UixTextSize.Base, UixFontWeight.Bold, UixLabelTone.Default, wrap: false),
                "betteruix-md-row-" + i + "-id");
            c.AddInteractiveElement(new UixLabel(api, entry.Version ?? "*", Fixed(r.Version, top), UixTextSize.Sm, null, UixLabelTone.Muted, wrap: false),
                "betteruix-md-row-" + i + "-version");
            if (errorText.Length > 0)
            {
                c.AddInteractiveElement(new UixLabel(api, errorText, Fixed(r.Error, top), UixTextSize.Sm, null, UixLabelTone.Danger, wrap: false),
                    "betteruix-md-row-" + i + "-error");
            }
            string status = entry.Status?.GetText() ?? "";
            var sink = new UixDynamicTextSink(api, status);
            c.AddInteractiveElement(sink, SinkKey(i));
            var statusLabel = new UixLabel(api, UixModDownloadStatus.StripVtml(status), Fixed(r.Status, top), UixTextSize.Sm, null, UixLabelTone.Muted,
                wrap: false);
            c.AddInteractiveElement(statusLabel, "betteruix-md-row-" + i + "-status");
            var progress = new UixProgress(api, Fixed(r.Progress, top), 0f, 0f, 1f) { Visible = false };
            c.AddInteractiveElement(progress, "betteruix-md-row-" + i + "-progress");
            if (!string.IsNullOrEmpty(entry.Info.RetractionReason))
            {
                c.AddInteractiveElement(new UixTooltip(api, rowCard,
                    Lang.Get("mod-retracted-reason", UixModDownloadStatus.CleanRetractionReason(entry.Info.RetractionReason))),
                    "betteruix-md-row-" + i + "-reason");
            }
            // A rebuild of our own list keeps what the row saw (a failure text after progress stays a failure).
            bool wasDownloading = rebuild && i < state.Rows.Count && ReferenceEquals(state.Rows[i].Entry.Handle, entry.Handle)
                && state.Rows[i].WasDownloading;
            rows.Add(new ModDownloadsRow(entry, sink, statusLabel, progress) { WasDownloading = wasDownloading });
        }
        c.EndUixScroll();

        AddButton(c, api, cancelText, state.Cancel, footer.Left, buttonsY, UixButtonVariant.Outline, "betteruix-md-cancel", true);
        int next = 0;
        if (retracted)
        {
            AddButton(c, api, ignoreText, state.IgnoreRetractions, footer.Right[next++], buttonsY, UixButtonVariant.Outline, IgnoreKey,
                ignoreEnabled);
        }
        AddButton(c, api, joinText, state.Continue, footer.Right[next], buttonsY, UixButtonVariant.Primary, JoinKey, joinEnabled);
        c.Compose();

        state.Building = null;
        state.Composer = c;
        state.TitleSink = titleSink;
        state.TitleLabel = titleLabel;
        state.WarningSink = warningSink;
        state.WarningShown = warningSink is null ? "" : warning;
        state.Rows = rows;
        state.RetireText(TitleKey, previousTitle);
        state.RetireText(WarningKey, previousWarning);
        state.RetireButton(JoinKey, previousJoin);
        state.RetireButton(IgnoreKey, previousIgnore);
        // Each row's previous status element (vanilla's StatusEl, or our previous sink): a write that still lands there (a reference
        // taken before the swap) is forwarded to the row's new sink.
        for (int i = 0; i < entries.Count; i++)
        {
            state.RetireText(SinkKey(i), entries[i].Status);
        }
    }

    /// <summary>The composer key of mod row <paramref name="index"/>'s status sink.</summary>
    private static string SinkKey(int index) => "betteruix-md-row-" + index + "-sink";

    /// <summary>
    /// Carries what vanilla reads back from our composer (texts vanilla's tasks wrote, the buttons' Enabled) into vanilla's own composer
    /// <paramref name="to"/> before it is shown again, and blanks vanilla's request text when a ModDB error replaced it (as vanilla does).
    /// </summary>
    public static void CarryOver(GuiComposer from, GuiComposer to)
    {
        foreach (string key in new[] { ErrorKey, TitleKey, WarningKey })
        {
            if (from.GetElement(key) is GuiElementDynamicText source && to.GetElement(key) is GuiElementDynamicText target
                && (source.GetText() ?? "") != (target.GetText() ?? ""))
            {
                target.SetNewText(source.GetText() ?? "");
            }
        }
        foreach (string key in new[] { ConfirmKey, JoinKey, IgnoreKey })
        {
            if (from.GetElement(key) is GuiElementTextButton source && to.GetElement(key) is GuiElementTextButton target)
            {
                target.Enabled = source.Enabled;
            }
        }
        if (to.GetElement(ErrorKey) is GuiElementDynamicText error && !string.IsNullOrEmpty(error.GetText())
            && to.GetElement("centertext") is GuiElementRichtext body)
        {
            body.SetNewText("", CairoFont.WhiteSmallText());
        }
    }

    /// <summary>The card surface, the title bar (download icon, divider; <paramref name="title"/> or none) and the close button.</summary>
    private static void AddShell(GuiComposer c, ICoreClientAPI api, UixRect card, float titleBarH, string? title, ActionConsumable cancel)
    {
        c.AddInteractiveElement(new UixCard(api, ElementBounds.Fixed(0, 0, card.Width, card.Height), elevation: 4f), "betteruix-md-card");
        c.AddInteractiveElement(new UixTitleBar(api, ElementBounds.Fixed(0, 0, card.Width, titleBarH), title, UixIcon.Download, divider: true,
            draggable: false), "betteruix-md-titlebar");
        float closeSize = UixModalLayout.CloseSize;
        var close = new UixButton(api, "", () => cancel(),
            ElementBounds.Fixed(card.Width - UixModalLayout.TitlePaddingRight - closeSize, (titleBarH - 1f - closeSize) / 2f, closeSize, closeSize),
            UixButtonVariant.Ghost, UixButtonSize.Sm)
        {
            Icon = UixIcon.Close,
            StyleClass = UixCloseButtonStyles.ClassName,
        };
        c.AddInteractiveElement(close, "betteruix-md-close");
        c.AddInteractiveElement(new UixTooltip(api, close, UixStrings.Text(UixStrings.ModalCloseKey, UixStrings.ModalCloseDefault),
            UixStrings.Text(UixStrings.ModalCloseHintKey, UixStrings.ModalCloseHintDefault)), "betteruix-md-close-tip");
    }

    /// <summary>A footer button (a <see cref="UixTextButton"/>: vanilla's <c>GetButton</c> casts keep working) at its footer slot.</summary>
    private static void AddButton(GuiComposer c, ICoreClientAPI api, string text, ActionConsumable onClick, UixRect slot, float buttonsY,
        UixButtonVariant variant, string key, bool enabled)
    {
        c.AddInteractiveElement(new UixTextButton(api, text, onClick, ElementBounds.Fixed(slot.X, buttonsY + slot.Y, slot.Width, slot.Height), variant,
            UixButtonSize.Md) { Enabled = enabled }, key);
    }

    private static ElementBounds Fixed(UixRect r, float top) => ElementBounds.Fixed(r.X, top + r.Y, r.Width, r.Height);

    /// <summary>One title line (unscaled) in the modal title font.</summary>
    private static float TitleLine(UixTheme theme)
        => (float)(UixTextTexture.Measure("Ag", UixTitleBar.TitleFont(theme)).Height / (double)MainMenuUi.GuiScale);

    /// <summary>The modal title bar height (divider included), whole units.</summary>
    private static float TitleBarHeight(UixTheme theme) => MathF.Ceiling(UixModalLayout.TitleBarHeight(TitleLine(theme)));

    private static UixColor TextColor(string className, UixTheme theme) => UixStyleRegistry.Resolve(className, theme).Normal.TextColor;

    /// <summary>The rich text's height (unscaled) at <paramref name="width"/> (unscaled), from a throwaway composer.</summary>
    private static double MeasureRichtext(string vtml, CairoFont font, float width, Action<LinkTextComponent>? link)
    {
        double w = Math.Max(1f, width);
        GuiComposer measure = ScreenManager.GuiComposers.Create(MeasureCode, ElementBounds.Fixed(0, 0, w, 1))
            .AddRichtext(vtml, font, ElementBounds.Fixed(0, 0, w, 1), link, "text");
        try
        {
            measure.Compose();
            return (measure.GetRichtext("text")?.TotalHeight ?? 0.0) / MainMenuUi.GuiScale;
        }
        finally
        {
            measure.Dispose();
        }
    }

    private static string Hex6(UixColor color)
    {
        static int Byte(float v) => (int)Math.Round(Math.Clamp(v, 0f, 1f) * 255f);
        return $"#{Byte(color.R):x2}{Byte(color.G):x2}{Byte(color.B):x2}";
    }
}
