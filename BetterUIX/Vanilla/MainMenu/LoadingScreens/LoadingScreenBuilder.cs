using System;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.LoadingScreens;

/// <summary>
/// Composes the restyled loading screens (<see cref="UixLoadingScreenLayout"/> / <see cref="UixDisconnectedLayout"/>, the
/// <c>loading.*</c> classes of <see cref="UixLoadingScreenStyles"/>) under vanilla's composer code, full window. Draw order = insertion
/// order (all at the default depth): the bar (static), the status line (static), the window watcher (draws nothing; no logo on these
/// screens), the panel, the clipped text, the scrollbar, the buttons. Elements between <c>BeginClip</c> and <c>EndClip</c> are children
/// of the clip bounds (vanilla's BeginClip calls BeginChildElements), so their rects are relative to the clip box, not the window.
/// Keys kept: <c>centertext</c> (<see cref="LoadingText"/> : GuiElementDynamicText, or vanilla's rich text on the
/// disconnected screen), <c>scrollbar</c> (<see cref="LoadingScrollbar"/>), <c>cancelButton</c> (<see cref="MainMenuOrnateButton"/>),
/// <c>logsButton</c> (<see cref="LoadingButton"/>), <c>centertextreason</c> (rich text). Vanilla's keyless "Loading..." line and
/// its keyless Back button are replaced (nobody reads them). Developer mode's log dialog (<see cref="LoadingScreenState.DevLog"/>,
/// <see cref="DevLogScreenFeature"/>) is the log viewer window of <see cref="BuildDevLog"/> with the same keys.
/// </summary>
internal static class LoadingScreenBuilder
{
    private const string MeasureCode = "betteruix-loading-measure";

    /// <summary>Key of the (non-drawing) window watcher element.</summary>
    private const string WatcherKey = "betteruix-loading-watcher";

    /// <summary>The disconnected title's error icon size and its gap (unscaled; playground <c>LOADING_DISCONNECTED</c>, PG-02).</summary>
    private const float TitleIconSize = UixDisconnectedLayout.TitleIconSize;

    private const float TitleIconGap = UixDisconnectedLayout.TitleIconGap;

    private static readonly Regex TraceColor = new("color\\s*=\\s*\"#bbb\"", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static GuiComposer Build(GuiScreen screen, ScreenManager manager, LoadingScreenState state, string? text, bool cancelEnabled)
        => state.Kind switch
        {
            UixLoadingScreenKind.Log when state.DevLog => BuildDevLog(screen, manager, state, text ?? "", cancelEnabled),
            UixLoadingScreenKind.Log => BuildLog(screen, manager, state, text ?? "", cancelEnabled),
            UixLoadingScreenKind.Message => BuildMessage(screen, manager, state, text ?? "", cancelEnabled),
            _ => BuildDisconnected(screen, manager, state),
        };

    private static (float Width, float Height) Window(ScreenManager manager)
        => (manager.GamePlatform.WindowSize.Width, manager.GamePlatform.WindowSize.Height);

    private static GuiComposer BuildLog(GuiScreen screen, ScreenManager manager, LoadingScreenState state, string text, bool cancelEnabled)
    {
        ICoreClientAPI api = manager.api;
        float s = LoadingDraw.Scale;
        (float w, float h) = Window(manager);
        bool exit = state.Exit;
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(w, h, s, UixLoadingScreenKind.Log, status: true, button: !exit,
            logsLink: true);

        string status = exit ? MainMenuUi.Text("betteruix:loading-saving-world", "Saving the world...") : Lang.Get("Loading...");
        CairoFont statusFont = LoadingDraw.Font(UixLoadingScreenLayout.StatusFontSize,
            LoadingDraw.Visual(UixLoadingScreenStyles.StatusClass).TextColor).WithOrientation(EnumTextOrientation.Center);
        CairoFont logFont = LoadingDraw.WithLineHeight(LoadingDraw.Font(UixLoadingScreenLayout.LogFontSize,
            LoadingDraw.Visual(UixLoadingScreenStyles.LogLineClass).TextColor), UixLoadingScreenLayout.LogLineHeight);

        // The log sits inside the clip: its bounds are relative to the clip box (origin 0, 0), scrolled by a negative fixedY like vanilla.
        LoadingText log = null!;
        var scrollbar = new LoadingScrollbar(api, value =>
        {
            ElementBounds b = log.Bounds;
            b.fixedY = -value;
            b.CalcWorldBounds();
        }, LoadingDraw.Fixed(r.Scrollbar, s));
        log = new LoadingText(api, text, logFont, LoadingDraw.Fixed(InClip(r.Content), s), LoadingTextMode.Log) { Scrollbar = scrollbar };

        var cancel = new MainMenuOrnateButton(api, Lang.Get("general-cancel"), state.Cancel!, LoadingDraw.Fixed(exit ? r.Link : r.Button, s));
        GuiComposer composer = ScreenManager.GuiComposers.Create(state.Code, ElementBounds.Fill)
            .AddStaticElement(new LoadingBarElement(api, LoadingDraw.Fixed(r.Bar, s)))
            .AddStaticText(status, statusFont, LoadingDraw.Fixed(CenterLine(r.Status, statusFont, UixLoadingScreenLayout.StatusHeight, s), s))
            .AddInteractiveElement(new LoadingWindowWatcher(api, screen), WatcherKey)
            .AddInteractiveElement(new LoadingPanelElement(api, LoadingDraw.Fixed(r.Panel, s), null), "betteruix-loading-panel")
            .BeginClip(LoadingDraw.Fixed(r.Content, s))
            .AddInteractiveElement(log, "centertext")
            .EndClip()
            .AddInteractiveElement(scrollbar, "scrollbar")
            .AddInteractiveElement(cancel, "cancelButton")
            .AddInteractiveElement(new LoadingButton(api, Lang.Get("Open Logs folder"), state.OpenLogs!, LoadingDraw.Fixed(r.Link, s)),
                "logsButton");
        composer.Compose();

        // Leaving a world: vanilla's Cancel only reloads the same screen, so it is kept (vanilla may read it) but hidden.
        cancel.Visible = !exit;
        cancel.Enabled = !exit && cancelEnabled;

        // Vanilla's ComposePlayerLogDialog ends with SetHeights(visible, total); its 400 ms poll then follows the text.
        log.SetNewText(text, autoHeight: true, forceRedraw: true);
        scrollbar.SetHeights(r.Content.Height / s, (float)(log.Bounds.OuterHeight / s));
        scrollbar.ScrollToBottom();
        return composer;
    }

    /// <summary>
    /// Developer mode's log dialog as a log viewer window (<see cref="UixDevLogLayout"/>): the backdrop, the bar, the window (card, title
    /// bar with vanilla's title line, the well) baked once (<see cref="LoadingDevLogFrame"/>), the log (vanilla's <c>centertext</c>, every
    /// Event / Error / Fatal line) in the well's clip, the scrollbar beside the well, Open Logs folder (ghost) and Cancel (primary) in
    /// the footer. Leaving a world hides Cancel (kept for vanilla, like <see cref="BuildLog"/>).
    /// </summary>
    private static GuiComposer BuildDevLog(GuiScreen screen, ScreenManager manager, LoadingScreenState state, string text, bool cancelEnabled)
    {
        ICoreClientAPI api = manager.api;
        float s = LoadingDraw.Scale;
        (float w, float h) = Window(manager);
        UixTheme theme = MainMenuUi.Theme;
        bool exit = state.Exit;
        string cancelLabel = Lang.Get("general-cancel");
        string logsLabel = Lang.Get("Open Logs folder");
        float controlHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float cancelWidth = UixSystemDialogLayout.ButtonWidth(UixButton.MeasureWidth(cancelLabel, null, UixButtonSize.Md, theme));
        float logsWidth = UixSystemDialogLayout.ButtonWidth(UixButton.MeasureWidth(logsLabel, null, UixButtonSize.Md, theme));
        UixDevLogRects r = UixDevLogLayout.Compute(w, h, s, controlHeight, logsWidth, cancelWidth, cancel: !exit);

        // The log viewer's text: the theme's sm size (its natural line height), coloured by the loading.logline* classes in LoadingText.
        CairoFont logFont = LoadingDraw.Font(theme.Typography.Sizes.Sm, LoadingDraw.Visual(UixLoadingScreenStyles.LogLineClass).TextColor);

        // The log sits inside the clip: its bounds are relative to the clip box (origin 0, 0), scrolled by a negative fixedY like vanilla.
        LoadingText log = null!;
        var scrollbar = new LoadingScrollbar(api, value =>
        {
            ElementBounds b = log.Bounds;
            b.fixedY = -value;
            b.CalcWorldBounds();
        }, LoadingDraw.Fixed(r.Scrollbar, s));
        log = new LoadingText(api, text, logFont, LoadingDraw.Fixed(InClip(r.Text), s), LoadingTextMode.Log) { Scrollbar = scrollbar };

        // Footer: Open Logs folder (ghost, left; right while Cancel is hidden) and Cancel (primary, right); Cancel's rect is empty when hidden.
        var cancel = new LoadingButton(api, cancelLabel, state.Cancel!, LoadingDraw.Fixed(exit ? r.Logs : r.Cancel, s), UixButtonVariant.Primary,
            UixButtonSize.Md);
        var logs = new LoadingButton(api, logsLabel, state.OpenLogs!, LoadingDraw.Fixed(r.Logs, s), UixButtonVariant.Ghost, UixButtonSize.Md);
        var window = new UixRect(0f, 0f, w, h);
        GuiComposer composer = ScreenManager.GuiComposers.Create(state.Code, ElementBounds.Fill)
            .AddStaticElement(new LoadingDevLogFrame(api, LoadingDraw.Fixed(window, s), window, r, state.Title))
            .AddStaticElement(new LoadingBarElement(api, LoadingDraw.Fixed(r.Bar, s)))
            .AddInteractiveElement(new LoadingWindowWatcher(api, screen), WatcherKey)
            .BeginClip(LoadingDraw.Fixed(r.Text, s))
            .AddInteractiveElement(log, "centertext")
            .EndClip()
            .AddInteractiveElement(scrollbar, "scrollbar")
            .AddInteractiveElement(logs, "logsButton")
            .AddInteractiveElement(cancel, "cancelButton");
        composer.Compose();

        // Leaving a world: vanilla's Cancel only reloads the same screen, so it is kept (vanilla may read it) but hidden.
        cancel.Visible = !exit;
        cancel.Enabled = !exit && cancelEnabled;

        // Vanilla's ComposeDeveloperLogDialog ends with SetHeights(visible, total); its 400 ms poll then follows the text.
        log.SetNewText(text, autoHeight: true, forceRedraw: true);
        scrollbar.SetHeights(r.Text.Height / s, (float)(log.Bounds.OuterHeight / s));
        scrollbar.ScrollToBottom();
        return composer;
    }

    private static GuiComposer BuildMessage(GuiScreen screen, ScreenManager manager, LoadingScreenState state, string text, bool cancelEnabled)
    {
        ICoreClientAPI api = manager.api;
        float s = LoadingDraw.Scale;
        (float w, float h) = Window(manager);
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(w, h, s, UixLoadingScreenKind.Message);

        CairoFont font = LoadingDraw.WithLineHeight(LoadingDraw.Font(UixLoadingScreenLayout.MessageFontSize,
            LoadingDraw.Visual(UixLoadingScreenStyles.MessageClass).TextColor), UixLoadingScreenLayout.MessageLineHeight);
        // Vanilla's error text is Lang.Get("error-connecting", message); the template with its placeholder tells it from the progress texts.
        string errorTemplate = Lang.Get("error-connecting", "{0}");
        // The message is centred: symmetric padding (no scrollbar gutter on this screen).
        float padX = UixLoadingScreenLayout.PanelPaddingX * s;
        var messageRect = new UixRect(r.Panel.X + padX, r.Content.Y, Math.Max(0f, r.Panel.Width - 2f * padX), r.Content.Height);
        var message = new LoadingText(api, text, font, LoadingDraw.Fixed(messageRect, s), LoadingTextMode.Message,
            t => UixLoadingLog.StartsWithTemplate(t, errorTemplate));

        var cancel = new MainMenuOrnateButton(api, Lang.Get("general-cancel"), state.Cancel!, LoadingDraw.Fixed(r.Button, s));
        GuiComposer composer = ScreenManager.GuiComposers.Create(state.Code, ElementBounds.Fill)
            .AddStaticElement(new LoadingBarElement(api, LoadingDraw.Fixed(r.Bar, s)))
            .AddInteractiveElement(new LoadingWindowWatcher(api, screen), WatcherKey)
            .AddInteractiveElement(new LoadingPanelElement(api, LoadingDraw.Fixed(r.Panel, s), () => message.IsError), "betteruix-loading-panel")
            .AddInteractiveElement(message, "centertext")
            .AddInteractiveElement(cancel, "cancelButton");
        composer.Compose();
        cancel.Enabled = cancelEnabled;
        return composer;
    }

    private static GuiComposer BuildDisconnected(GuiScreen screen, ScreenManager manager, LoadingScreenState state)
    {
        ICoreClientAPI api = manager.api;
        float s = LoadingDraw.Scale;
        (float w, float h) = Window(manager);
        bool error = UixLoadingLog.IsErrorTitle(state.TitleKey);
        string title = Lang.Get(state.TitleKey);
        // Vanilla greys the "Full Trace" part with <font color="#bbb">: the meta colour instead.
        string reason = TraceColor.Replace(state.Reason, "color=\"" + Hex6(LoadingDraw.Visual(UixLoadingScreenStyles.LogLineMetaClass).TextColor) + "\"");

        CairoFont titleFont = LoadingDraw.Font(UixDisconnectedLayout.TitleFontSize,
                LoadingDraw.Visual(UixLoadingScreenStyles.TitleClass).TextColor, MainMenuUi.Theme.Typography.HeadingWeight)
            .WithOrientation(EnumTextOrientation.Center);
        CairoFont reasonFont = LoadingDraw.WithLineHeight(LoadingDraw.Font(UixDisconnectedLayout.ReasonFontSize,
                LoadingDraw.Visual(UixLoadingScreenStyles.ReasonClass).TextColor), UixDisconnectedLayout.ReasonLineHeight)
            .WithOrientation(EnumTextOrientation.Center);

        // The content width does not depend on the panel height: measure the reason first, then fit the panel to it.
        UixLoadingScreenRects probe = UixLoadingScreenLayout.Compute(w, h, s, UixLoadingScreenKind.Disconnected, status: false,
            button: true, logsLink: false, UixDisconnectedLayout.PanelMaxHeight);
        float reasonHeight = MeasureRichtext(reason, reasonFont, probe.Content.Width / s, state.Link) / s;
        float panelHeight = UixDisconnectedLayout.FitPanelHeight(reasonHeight);
        UixLoadingScreenRects r = UixLoadingScreenLayout.Compute(w, h, s, UixLoadingScreenKind.Disconnected, status: false,
            button: true, logsLink: false, panelHeight);

        UixRect titleRow = UixDisconnectedLayout.TitleRect(r.Content, s);
        UixRect reasonArea = UixDisconnectedLayout.ReasonRect(r.Content, s);
        UixRect titleRect = CenterLine(titleRow, titleFont, UixDisconnectedLayout.TitleHeight, s);
        UixRect? icon = null;
        if (error)
        {
            // Icon + gap + title centred as one group: the title box moves right by half the icon and gap.
            float size = TitleIconSize * s;
            float gap = TitleIconGap * s;
            float textWidth = (float)titleFont.GetTextExtents(title).Width;
            float shift = (size + gap) / 2f;
            float groupLeft = titleRow.CenterX - (size + gap + textWidth) / 2f;
            icon = new UixRect(groupLeft - r.Panel.X, titleRow.CenterY - size / 2f - r.Panel.Y, size, size);
            titleRect = new UixRect(titleRect.X + 2f * shift, titleRect.Y, Math.Max(0f, titleRect.Width - 2f * shift), titleRect.Height);
        }
        // The reason sits inside the clip: relative to the clip box (origin 0, 0), scrolled by a negative fixedY.
        var reasonBounds = new UixRect(0f, 0f, reasonArea.Width, Math.Max(reasonArea.Height, reasonHeight * s + UixDisconnectedLayout.ReasonSlackPx));
        GuiElementRichtext? reasonText = null;
        var scrollbarRect = new UixRect(r.Scrollbar.X, reasonArea.Y, r.Scrollbar.Width, reasonArea.Height);
        var scrollbar = new LoadingScrollbar(api, value =>
        {
            if (reasonText is not null)
            {
                reasonText.Bounds.fixedY = -value;
                reasonText.Bounds.CalcWorldBounds();
            }
        }, LoadingDraw.Fixed(scrollbarRect, s));

        var back = new MainMenuOrnateButton(api, Lang.Get("Back to main menu"), state.Cancel!, LoadingDraw.Fixed(r.Button, s));
        GuiComposer composer = ScreenManager.GuiComposers.Create(state.Code, ElementBounds.Fill)
            .AddStaticElement(new LoadingBarElement(api, LoadingDraw.Fixed(r.Bar, s)))
            .AddInteractiveElement(new LoadingWindowWatcher(api, screen), WatcherKey)
            .AddInteractiveElement(new LoadingPanelElement(api, LoadingDraw.Fixed(r.Panel, s), error ? () => true : null, icon),
                "betteruix-loading-panel")
            .AddRichtext(title, titleFont, LoadingDraw.Fixed(titleRect, s), state.Link, "centertext")
            .BeginClip(LoadingDraw.Fixed(reasonArea, s))
            .AddRichtext(reason, reasonFont, LoadingDraw.Fixed(reasonBounds, s), state.Link, "centertextreason")
            .EndClip()
            .AddInteractiveElement(scrollbar, "betteruix-loading-reasonbar")
            .AddInteractiveElement(back);
        reasonText = composer.GetRichtext("centertextreason");
        composer.Compose();
        scrollbar.SetHeights(reasonArea.Height / s, Math.Max(reasonArea.Height / s, reasonHeight));
        return composer;
    }

    /// <summary>The rich text's height (render pixels) at <paramref name="width"/> (unscaled), from a throwaway composer.</summary>
    private static float MeasureRichtext(string vtml, CairoFont font, float width, Action<LinkTextComponent>? link)
    {
        GuiComposer measure = ScreenManager.GuiComposers.Create(MeasureCode, ElementBounds.Fixed(0, 0, Math.Max(1f, width), 1))
            .AddRichtext(vtml, font, ElementBounds.Fixed(0, 0, Math.Max(1f, width), UixDisconnectedLayout.ReasonMaxHeight), link, "reason");
        try
        {
            measure.Compose();
            return (float)(measure.GetRichtext("reason")?.TotalHeight ?? 0.0);
        }
        finally
        {
            measure.Dispose();
        }
    }

    /// <summary>A rect of <paramref name="clip"/>'s size at the clip's origin: bounds of an element added between BeginClip and EndClip.</summary>
    private static UixRect InClip(UixRect clip) => new(0f, 0f, clip.Width, clip.Height);

    /// <summary>A text line's box: <paramref name="row"/> with the font's line centred vertically in its <paramref name="rowHeight"/>.</summary>
    private static UixRect CenterLine(UixRect row, CairoFont font, float rowHeight, float scale)
    {
        float line = (float)(font.GetFontExtents().Height * font.LineHeightMultiplier);
        float offset = Math.Max(0f, (Math.Min(row.Height, rowHeight * scale) - line) / 2f);
        return new UixRect(row.X, row.Y + offset, row.Width, Math.Max(0f, row.Height - offset));
    }

    private static string Hex6(UixColor color)
    {
        static int Byte(float v) => (int)Math.Round(Math.Clamp(v, 0f, 1f) * 255f);
        return $"#{Byte(color.R):x2}{Byte(color.G):x2}{Byte(color.B):x2}";
    }
}
