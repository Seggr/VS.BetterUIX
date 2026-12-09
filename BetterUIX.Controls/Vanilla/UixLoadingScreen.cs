using System;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// Pure logic of the world loading screens restyle (vanilla GuiScreenConnectingToServer for the singleplayer world load and the
// multiplayer connect, GuiScreenExitingServer, GuiScreenDisconnected), gated by UixVanillaUiConfig.RestyleLoadingScreens through the
// main-menu gate. The mod paints vanilla's own screens in place with vanilla GuiElements and Cairo (BetterUIX/Vanilla/MainMenu/
// LoadingScreens); everything here is plain math, text parsing and colours. Playground: js/mainmenu-loading-consts.js (LOADING_SCREEN,
// LOADING_DISCONNECTED, LOADING_STYLE; ports loadingScreenLayout, splitLogLine, dotsLine, loadingColors) and js/views/mainmenu-loading.js.

/// <summary>Which loading screen a layout is for.</summary>
public enum UixLoadingScreenKind
{
    /// <summary>Singleplayer world load / leaving a world: status line + log panel with a scrollbar.</summary>
    Log,

    /// <summary>Multiplayer connect: one centred message in the panel, no status line.</summary>
    Message,

    /// <summary>GuiScreenDisconnected: title + reason in a <see cref="UixDisconnectedLayout.Width"/> wide panel.</summary>
    Disconnected,
}

/// <summary>
/// The rects of a loading screen (render pixels). Empty rects (zero width) for parts that are not shown.
/// </summary>
/// <param name="Bar">The full-width bottom bar (<c>mainmenu.bar</c>).</param>
/// <param name="Status">The status line above the panel ("Loading..." / "Saving the world...").</param>
/// <param name="Panel">The panel (<c>loading.panel</c>).</param>
/// <param name="Content">The panel's content box (inset by the padding, the scrollbar gutter on the right).</param>
/// <param name="Scrollbar">The scrollbar gutter (right edge of the panel, content height).</param>
/// <param name="Button">The ornate button (Cancel / Back to main menu).</param>
/// <param name="Link">The small "Open Logs folder" button.</param>
public readonly record struct UixLoadingScreenRects(
    UixRect Bar, UixRect Status, UixRect Panel, UixRect Content, UixRect Scrollbar, UixRect Button, UixRect Link);

/// <summary>
/// The loading screen stack (playground <c>LOADING_SCREEN</c>, port of <c>loadingScreenLayout</c>): the status line, the panel, the
/// ornate button and the logs link above the full-width bar (<see cref="UixMainMenuScreenLayout.BarHeight"/>). No logo on these
/// screens (user decision 2026-12-06; vanilla's green wordmark stays blanked too). Height policy: the panel takes its preferred height
/// and shrinks (to <see cref="PanelMinHeight"/>) when the window is short. Placement: the whole stack is centred vertically in the free
/// area between <see cref="Top"/> and the bar (less <see cref="ButtonsBarGap"/>); when it does not fit it starts at <see cref="Top"/>.
/// All values unscaled (GUI units).
/// </summary>
public static class UixLoadingScreenLayout
{
    /// <summary>Top of the stack area.</summary>
    public const float Top = 24f;

    /// <summary>Least space between the panel and the window's left and right edges.</summary>
    public const float Margin = 24f;

    /// <summary>Height of the status line.</summary>
    public const float StatusHeight = 28f;

    /// <summary>Space between the status line and the panel.</summary>
    public const float StatusPanelGap = 4f;

    /// <summary>Font size of the status line.</summary>
    public const float StatusFontSize = 20f;

    /// <summary>Panel width (vanilla's 900 px box plus its 10 px padding each side), clamped to the window.</summary>
    public const float PanelWidth = 920f;

    /// <summary>Preferred height of the log panel (vanilla's 300 px box plus its padding).</summary>
    public const float LogPanelHeight = 317f;

    /// <summary>Preferred height of the multiplayer message panel (vanilla's 200 px box plus its padding).</summary>
    public const float MessagePanelHeight = 220f;

    /// <summary>The panel never shrinks below this (or its preferred height when that is smaller).</summary>
    public const float PanelMinHeight = 120f;

    /// <summary>Horizontal padding inside the panel.</summary>
    public const float PanelPaddingX = 16f;

    /// <summary>Vertical padding inside the panel.</summary>
    public const float PanelPaddingY = 12f;

    /// <summary>Width of the scrollbar gutter on the panel's right edge: the full-set gutter 12 (STYLE-GUIDE 10.4, audit CL-10; was 16).</summary>
    public const float ScrollbarGutter = 12f;

    /// <summary>Font size of the log lines.</summary>
    public const float LogFontSize = 16f;

    /// <summary>Line height of the log lines.</summary>
    public const float LogLineHeight = 24f;

    /// <summary>Font size of the multiplayer message.</summary>
    public const float MessageFontSize = 20f;

    /// <summary>Line height of the multiplayer message.</summary>
    public const float MessageLineHeight = 28f;

    /// <summary>Space between the panel and the ornate button.</summary>
    public const float PanelButtonGap = 20f;

    /// <summary>Width of the ornate button.</summary>
    public const float ButtonWidth = 240f;

    /// <summary>Height of the ornate button.</summary>
    public const float ButtonHeight = BetterUIX.Controls.Controls.UixOrnateButtonStyles.MdHeight;

    /// <summary>Space between the ornate button and the logs link.</summary>
    public const float LinkGap = 4f;

    /// <summary>Width of the logs link button.</summary>
    public const float LinkWidth = 180f;

    /// <summary>Height of the logs link button.</summary>
    public const float LinkHeight = 26f;

    /// <summary>Least space between the stack's last part and the bar.</summary>
    public const float ButtonsBarGap = 16f;

    /// <summary>
    /// An error log line's tint is inset this many device pixels from the top and bottom of its line box, so stacked error lines keep a
    /// hairline apart (playground <c>.uix-ld-line.is-error { margin: 1px ... }</c>).
    /// </summary>
    public const float ErrorLineInset = 1f;

    /// <summary>Gap between the error icon and an error message, in ems of the message font (playground <c>.uix-ld-message { gap: 0.6em }</c>).</summary>
    public const float MessageIconGapEm = 0.6f;

    /// <summary>
    /// Horizontal inset of the log lines inside the content box, each side (the error fill spans the whole box; PG-02, was private in
    /// the mod's <c>LoadingText</c>).
    /// </summary>
    public const float LogPaddingX = 6f;

    /// <summary>Size of the x-circle icon above a multiplayer error message (icon scale xxl, TY-09; PG-02).</summary>
    public const float MessageIconSize = UixIconScale.Xxl;

    /// <summary>Label font size of the logs link (the playground's sm ghost button; PG-02).</summary>
    public const float LinkFontSize = 14f;

    /// <summary>The stack with the parts each kind shows by default (Log: status + logs link; all kinds: the ornate button).</summary>
    public static UixLoadingScreenRects Compute(float windowWidth, float windowHeight, float guiScale, UixLoadingScreenKind kind)
        => Compute(windowWidth, windowHeight, guiScale, kind, kind == UixLoadingScreenKind.Log, true, kind == UixLoadingScreenKind.Log);

    /// <summary>
    /// The stack for a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> (render pixels) at
    /// <paramref name="guiScale"/>. <paramref name="panelHeight"/> (unscaled, 0 = the kind's default) is the preferred panel height (the disconnected screen fits
    /// its reason, see <see cref="UixDisconnectedLayout.FitPanelHeight"/>).
    /// </summary>
    public static UixLoadingScreenRects Compute(float windowWidth, float windowHeight, float guiScale, UixLoadingScreenKind kind,
        bool status, bool button, bool logsLink, float panelHeight = 0f)
    {
        float s = UixPixel.SafeScale(guiScale);
        float w = Fin(windowWidth);
        float h = Fin(windowHeight);

        float barH = Math.Min(h, UixMainMenuScreenLayout.BarHeight * s);
        float barTop = h - barH;
        var bar = new UixRect(0f, barTop, w, barH);

        float top = Top * s;
        float bottom = Math.Max(top, barTop - ButtonsBarGap * s);
        float sideRoom = Math.Max(0f, w - 2f * Margin * s);
        float baseWidth = kind == UixLoadingScreenKind.Disconnected ? UixDisconnectedLayout.Width : PanelWidth;
        float pw = Math.Min(baseWidth * s, sideRoom);
        float given = Fin(panelHeight);
        float basePanel = given > 0f
            ? given
            : kind switch
            {
                UixLoadingScreenKind.Log => LogPanelHeight,
                UixLoadingScreenKind.Disconnected => UixDisconnectedLayout.PanelHeight,
                _ => MessagePanelHeight,
            };
        float prefPanel = basePanel * s;
        float minPanel = Math.Min(prefPanel, PanelMinHeight * s);

        float statusH = status ? (StatusHeight + StatusPanelGap) * s : 0f;
        float buttonH = button ? (PanelButtonGap + ButtonHeight) * s : 0f;
        // Without a button the link keeps the panel-button gap.
        float linkGap = (button ? LinkGap : PanelButtonGap) * s;
        float linkH = logsLink ? linkGap + LinkHeight * s : 0f;
        float fixedH = statusH + buttonH + linkH;
        float avail = Math.Max(0f, bottom - top - fixedH);
        float panelH = Clamp(avail, minPanel, prefPanel);

        // The whole stack (status, panel, button, link) is centred between the top and the bar; it starts at the top when it does not fit.
        float total = fixedH + panelH;
        float y = top + Math.Max(0f, (bottom - top - total) / 2f);
        UixRect statusRect = default;
        if (status)
        {
            statusRect = new UixRect((w - pw) / 2f, y, pw, StatusHeight * s);
            y += statusH;
        }
        var panel = new UixRect((w - pw) / 2f, y, pw, panelH);
        y += panelH;
        float padX = PanelPaddingX * s;
        float padY = PanelPaddingY * s;
        float gutter = ScrollbarGutter * s;
        var content = new UixRect(panel.X + padX, panel.Y + padY, Math.Max(0f, panel.Width - padX - gutter), Math.Max(0f, panel.Height - 2f * padY));
        var scrollbar = new UixRect(panel.X + panel.Width - gutter, panel.Y + padY, gutter, Math.Max(0f, panel.Height - 2f * padY));
        UixRect buttonRect = default;
        if (button)
        {
            float bw = Math.Min(ButtonWidth * s, pw);
            buttonRect = new UixRect((w - bw) / 2f, y + PanelButtonGap * s, bw, ButtonHeight * s);
            y += buttonH;
        }
        UixRect link = default;
        if (logsLink)
        {
            float lw = Math.Min(LinkWidth * s, pw);
            link = new UixRect((w - lw) / 2f, y + linkGap, lw, LinkHeight * s);
        }
        return new UixLoadingScreenRects(bar, statusRect, panel, content, scrollbar, buttonRect, link);
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;

    private static float Clamp(float v, float lo, float hi) => Math.Min(hi, Math.Max(lo, v));
}

/// <summary>
/// GuiScreenDisconnected in the loading screen family (playground <c>LOADING_DISCONNECTED</c>): vanilla's 710 wide box, the title
/// (rich text, key <c>centertext</c>) and the reason (rich text, key <c>centertextreason</c>) inside the panel's content box. The panel
/// fits the reason (<see cref="FitPanelHeight"/>: <see cref="PanelHeight"/>..<see cref="PanelMaxHeight"/>, then the reason scrolls)
/// instead of vanilla's fixed 330. Unscaled values.
/// </summary>
public static class UixDisconnectedLayout
{
    /// <summary>Panel width (vanilla's box).</summary>
    public const float Width = 710f;

    /// <summary>Least panel height.</summary>
    public const float PanelHeight = 150f;

    /// <summary>Largest panel height; a longer reason scrolls.</summary>
    public const float PanelMaxHeight = 330f;

    /// <summary>Height of the title row.</summary>
    public const float TitleHeight = 34f;

    /// <summary>Font size of the title.</summary>
    public const float TitleFontSize = 20f;

    /// <summary>Space between the title row and the reason.</summary>
    public const float TitleGap = 8f;

    /// <summary>Font size of the reason.</summary>
    public const float ReasonFontSize = 16f;

    /// <summary>Line height of the reason.</summary>
    public const float ReasonLineHeight = 22f;

    /// <summary>Vanilla's reason box height (<c>MaxHeight = 450</c>); used to measure the reason.</summary>
    public const float ReasonMaxHeight = 450f;

    /// <summary>The reason's text box is this many device pixels taller than its measured height (rounding headroom inside the clip).</summary>
    public const float ReasonSlackPx = 1f;

    /// <summary>Size of the error icon before the title (icon scale xl, TY-09; PG-02, was private in the mod's builder).</summary>
    public const float TitleIconSize = UixIconScale.Xl;

    /// <summary>Space between the error icon and the title (PG-02).</summary>
    public const float TitleIconGap = 8f;

    /// <summary>
    /// The preferred panel height (unscaled) for a reason <paramref name="reasonHeight"/> high (unscaled): padding, title row, gap and
    /// the reason, clamped to <see cref="PanelHeight"/>..<see cref="PanelMaxHeight"/>. Not finite / negative counts as 0.
    /// </summary>
    public static float FitPanelHeight(float reasonHeight)
    {
        float reason = float.IsFinite(reasonHeight) && reasonHeight > 0f ? reasonHeight : 0f;
        float needed = 2f * UixLoadingScreenLayout.PanelPaddingY + TitleHeight + TitleGap + reason;
        return Math.Clamp(needed, PanelHeight, PanelMaxHeight);
    }

    /// <summary>The title row in a content box <paramref name="content"/> (render pixels) at <paramref name="guiScale"/>.</summary>
    public static UixRect TitleRect(UixRect content, float guiScale)
    {
        float s = UixPixel.SafeScale(guiScale);
        return new UixRect(content.X, content.Y, content.Width, Math.Min(content.Height, TitleHeight * s));
    }

    /// <summary>The reason area below the title in a content box <paramref name="content"/> (render pixels).</summary>
    public static UixRect ReasonRect(UixRect content, float guiScale)
    {
        float s = UixPixel.SafeScale(guiScale);
        float top = content.Y + (TitleHeight + TitleGap) * s;
        return new UixRect(content.X, top, content.Width, Math.Max(0f, content.Bottom - top));
    }
}

/// <summary>The tone of a log line.</summary>
public enum UixLoadingLogTone
{
    Normal,

    /// <summary>An <c>[Error]</c> / <c>[Fatal]</c> line (faint danger fill, <c>loading.logline.error</c>).</summary>
    Error,
}

/// <summary>One log line split into its dimmed meta part (timestamp + type) and the message.</summary>
/// <param name="Time">Vanilla's timestamp (<c>d.M.yyyy HH:mm:ss</c>), empty for a line without one.</param>
/// <param name="Type">The log type in brackets (e.g. <c>StoryEvent</c>), empty for a line without one.</param>
/// <param name="Text">The message (the whole line when it has no meta part).</param>
/// <param name="Tone">Error for <c>[Error]</c> / <c>[Fatal]</c>.</param>
public readonly record struct UixLoadingLogLine(string Time, string Type, string Text, UixLoadingLogTone Tone)
{
    /// <summary>Whether the line has the timestamp + type prefix.</summary>
    public bool HasMeta => Time.Length > 0;

    /// <summary>The prefix as vanilla writes it (<c>"{time} [{type}]"</c>), empty without one.</summary>
    public string Meta => HasMeta ? Time + " [" + Type + "]" : "";
}

/// <summary>
/// Vanilla's loading log text (GuiScreenConnectingToServer.LogAdded: <c>"{d.M.yyyy HH:mm:ss} [{type}] {message}"</c> for StoryEvent,
/// Error and Fatal) split for styling (port of <c>splitLogLine</c> / <c>dotsLine</c>).
/// </summary>
public static class UixLoadingLog
{
    /// <summary>
    /// The log line pattern. The time separator may also be '.' (vanilla formats with the current culture's time separator, e.g.
    /// fi-FI); the playground port accepts the same.
    /// </summary>
    private static readonly Regex LogLine = new(@"^(\d{1,2}\.\d{1,2}\.\d{4} \d{1,2}[:.]\d{2}[:.]\d{2}) \[(\w+)\] ([\s\S]*)$",
        RegexOptions.CultureInvariant);

    /// <summary>Vanilla's GuiScreenDisconnected title keys shown with the error look (<c>loading.panel.error</c> + icon).</summary>
    private static readonly string[] ErrorTitles = { "server-unableconnect", "singleplayer-disconnected" };

    /// <summary>
    /// Splits one line. A line that does not match (vanilla's "Couldn't write to log file" line, the "..." dots) is plain text with
    /// the normal tone. Null counts as empty.
    /// </summary>
    public static UixLoadingLogLine Split(string? line)
    {
        string s = line ?? "";
        Match m = LogLine.Match(s);
        if (!m.Success)
        {
            return new UixLoadingLogLine("", "", s, UixLoadingLogTone.Normal);
        }
        string type = m.Groups[2].Value;
        UixLoadingLogTone tone = type is "Error" or "Fatal" ? UixLoadingLogTone.Error : UixLoadingLogTone.Normal;
        return new UixLoadingLogLine(m.Groups[1].Value, type, m.Groups[3].Value, tone);
    }

    /// <summary>
    /// Vanilla's "launching" tail after the log: <paramref name="dots"/> then " " + <paramref name="dots"/> per extra step;
    /// <paramref name="count"/> is clamped to 1..3 (0 counts as 1).
    /// </summary>
    public static string Dots(int count, string dots = "...")
    {
        int n = Math.Clamp(count == 0 ? 1 : count, 1, 3);
        string d = dots ?? "";
        return n switch
        {
            1 => d,
            2 => d + " " + d,
            _ => d + " " + d + " " + d,
        };
    }

    /// <summary>
    /// Whether <paramref name="text"/> was formatted from <paramref name="template"/> (a lang string with its <c>{0}</c> placeholder
    /// left in): the part before the first placeholder must be a non-empty prefix of the text; a template without a placeholder must
    /// equal the text. Used to tell vanilla's multiplayer error message (<c>error-connecting</c>) from the progress messages.
    /// </summary>
    public static bool StartsWithTemplate(string? text, string? template)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(template))
        {
            return false;
        }
        int index = template.IndexOf("{0}", StringComparison.Ordinal);
        if (index < 0)
        {
            return string.Equals(text, template, StringComparison.Ordinal);
        }
        return index > 0 && text.StartsWith(template[..index], StringComparison.Ordinal);
    }

    /// <summary>Whether a GuiScreenDisconnected title key gets the error look (the two "Unable to ..." titles).</summary>
    public static bool IsErrorTitle(string? titleKey)
        => titleKey is not null && Array.IndexOf(ErrorTitles, titleKey) >= 0;
}

/// <summary>The default colours of the <c>loading.*</c> classes (port of the playground's <c>loadingColors</c>).</summary>
public readonly record struct UixLoadingColors(
    UixColor PanelFill, UixColor PanelBorder, UixColor ErrorBorder, UixColor ErrorLineFill, UixColor Text, UixColor Meta, UixColor Status);

/// <summary>
/// Style classes of the world loading screens (<see cref="UixVanillaUiConfig.RestyleLoadingScreens"/>; playground
/// <c>LOADING_STYLE_CLASSES</c> in <c>js/views/mainmenu-loading.js</c>, constants <c>LOADING_STYLE</c>). Every look derives from the theme
/// tokens; a playground Style export (<c>ModConfig/betteruix-styles/*.json</c>) can override any class by name.
/// <list type="bullet">
/// <item><see cref="PanelClass"/> <c>loading.panel</c>: the panel (the <c>mainmenu.greeting</c> recipe: surface x
/// <see cref="PanelFillAlpha"/>, border x <see cref="PanelBorderAlpha"/>, radius md).</item>
/// <item><see cref="PanelErrorClass"/> <c>loading.panel.error</c>: the same with a danger border (multiplayer connection error, the
/// "Unable to ..." disconnects); its border colour also draws the error icon.</item>
/// <item><see cref="StatusClass"/> <c>loading.status</c>: the status line (muted text).</item>
/// <item><see cref="LogLineClass"/> <c>loading.logline</c>: log message text.</item>
/// <item><see cref="LogLineMetaClass"/> <c>loading.logline.meta</c>: timestamp + [type] (muted x <see cref="MetaTextAlpha"/>); also the
/// colour of the disconnect reason's trace.</item>
/// <item><see cref="LogLineErrorClass"/> <c>loading.logline.error</c>: an [Error] / [Fatal] line: faint danger fill
/// (x <see cref="ErrorLineFillAlpha"/>, radius sm), the text keeps the text colour (contrast).</item>
/// <item><see cref="MessageClass"/> <c>loading.message</c>: multiplayer's single centred message.</item>
/// <item><see cref="TitleClass"/> <c>loading.title</c>: the disconnected title.</item>
/// <item><see cref="ReasonClass"/> <c>loading.reason</c>: the disconnected reason.</item>
/// <item><see cref="BackdropClass"/> <c>loading.backdrop</c>: the full-window backdrop of the developer log screen
/// (<see cref="UixVanillaUiConfig.RestyleMainMenuDevLog"/>; vanilla draws no menu background in developer mode): the theme background,
/// opaque.</item>
/// </list>
/// Reused: <c>scrollbar.track</c> / <c>scrollbar.thumb</c>, <c>button.ornate.adventure</c> (Cancel / Back to main menu),
/// <c>button.ghost</c> (Open Logs folder), <c>mainmenu.bar</c> (the bar); the developer log window: <c>card</c>, <c>divider</c> (title
/// bar), <c>panel</c> (the log well), <c>button.primary</c> (Cancel), <c>button.ghost</c> (Open Logs folder).
/// </summary>
public static class UixLoadingScreenStyles
{
    public const string PanelClass = "loading.panel";
    public const string PanelErrorClass = "loading.panel.error";
    public const string StatusClass = "loading.status";
    public const string LogLineClass = "loading.logline";
    public const string LogLineMetaClass = "loading.logline.meta";
    public const string LogLineErrorClass = "loading.logline.error";
    public const string MessageClass = "loading.message";
    public const string TitleClass = "loading.title";
    public const string ReasonClass = "loading.reason";
    public const string BackdropClass = "loading.backdrop";

    /// <summary>Every class of this feature, in registration order (playground <c>LOADING_STYLE_CLASSES</c>).</summary>
    public static readonly string[] AllClasses =
    {
        PanelClass, PanelErrorClass, StatusClass, LogLineClass, LogLineMetaClass, LogLineErrorClass, MessageClass, TitleClass, ReasonClass,
        BackdropClass,
    };

    // ---------- LOADING_STYLE (playground mirror) ----------

    /// <summary>Alpha multiplier of the theme surface for the panel fill (the greeting box recipe).</summary>
    public const float PanelFillAlpha = 0.6f;

    /// <summary>Alpha multiplier of the theme border for the panel border.</summary>
    public const float PanelBorderAlpha = 0.7f;

    /// <summary>Alpha multiplier of the danger colour for the fill behind an [Error] / [Fatal] log line.</summary>
    public const float ErrorLineFillAlpha = 0.18f;

    /// <summary>Alpha multiplier of the muted text colour for the log lines' timestamp + [type].</summary>
    public const float MetaTextAlpha = 1f;

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(PanelClass, Panel);
        UixStyleRegistry.Register(PanelErrorClass, PanelError);
        UixStyleRegistry.Register(StatusClass, Status);
        UixStyleRegistry.Register(LogLineClass, LogLine);
        UixStyleRegistry.Register(LogLineMetaClass, LogLineMeta);
        UixStyleRegistry.Register(LogLineErrorClass, LogLineError);
        UixStyleRegistry.Register(MessageClass, Message);
        UixStyleRegistry.Register(TitleClass, Title);
        UixStyleRegistry.Register(ReasonClass, Reason);
        UixStyleRegistry.Register(BackdropClass, Backdrop);
    }

    /// <summary>The default colours (theme tokens only, not through the registry): the port of the playground's <c>loadingColors</c>.</summary>
    public static UixLoadingColors Colors(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixLoadingColors(
            c.Surface.MultiplyAlpha(PanelFillAlpha),
            c.Border.MultiplyAlpha(PanelBorderAlpha),
            c.Danger,
            c.Danger.MultiplyAlpha(ErrorLineFillAlpha),
            c.Text,
            c.TextMuted.MultiplyAlpha(MetaTextAlpha),
            c.TextMuted);
    }

    /// <summary>The panel: surface x <see cref="PanelFillAlpha"/>, border hairline x <see cref="PanelBorderAlpha"/>, radius md, text colour.</summary>
    public static UixStateStyles Panel(UixTheme theme)
    {
        UixLoadingColors k = Colors(theme);
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = k.Text, BorderColor = k.PanelBorder, BorderWidth = 1f }
            .WithFill(k.PanelFill);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The error panel: the panel with a danger border (the border colour also draws the error icon).</summary>
    public static UixStateStyles PanelError(UixTheme theme)
    {
        UixLoadingColors k = Colors(theme);
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = k.Text, BorderColor = k.ErrorBorder, BorderWidth = 1f }
            .WithFill(k.PanelFill);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The status line: muted text, no fill.</summary>
    public static UixStateStyles Status(UixTheme theme) => TextOnly(Colors(theme).Status);

    /// <summary>A log line's message: the text colour, no fill.</summary>
    public static UixStateStyles LogLine(UixTheme theme) => TextOnly(Colors(theme).Text);

    /// <summary>A log line's timestamp + [type]: muted x <see cref="MetaTextAlpha"/>, no fill.</summary>
    public static UixStateStyles LogLineMeta(UixTheme theme) => TextOnly(Colors(theme).Meta);

    /// <summary>An [Error] / [Fatal] line: danger x <see cref="ErrorLineFillAlpha"/> fill, radius sm, the text colour.</summary>
    public static UixStateStyles LogLineError(UixTheme theme)
    {
        UixLoadingColors k = Colors(theme);
        UixVisual v = new UixVisual { Radius = theme.Radii.Sm, TextColor = k.Text }.WithFill(k.ErrorLineFill);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The multiplayer message: the text colour, no fill.</summary>
    public static UixStateStyles Message(UixTheme theme) => TextOnly(Colors(theme).Text);

    /// <summary>The disconnected title: the text colour, no fill (bold in the drawing).</summary>
    public static UixStateStyles Title(UixTheme theme) => TextOnly(Colors(theme).Text);

    /// <summary>The disconnected reason: the text colour, no fill.</summary>
    public static UixStateStyles Reason(UixTheme theme) => TextOnly(Colors(theme).Text);

    /// <summary>The developer log screen's full-window backdrop: the theme background (opaque), the text colour.</summary>
    public static UixStateStyles Backdrop(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = theme.Colors.Text }.WithFill(theme.Colors.Background));
    }

    private static UixStateStyles TextOnly(UixColor text)
        => UixStateStyles.Uniform(new UixVisual { TextColor = text }.WithFill(UixColor.Transparent));
}
