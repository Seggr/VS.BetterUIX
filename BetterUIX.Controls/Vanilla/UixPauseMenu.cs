using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

// Pure logic of the in-game pause (escape) menu restyle (vanilla GuiDialogEscapeMenu, composers "escapemenu" from EscapeMenuHome and
// "escapemenu-confirm" from RequireConfirm), gated by UixVanillaUiConfig.RestylePauseMenu. The mod repaints vanilla's dialog in place
// (BetterUIX/Vanilla/PauseMenuPatch.cs, UixPauseMenuBuilder.cs, PauseMenuElements.cs); everything here is plain math and colours.
// Playground: js/ingame-pause-consts.js (PAUSE_MENU, PAUSE_CONFIRM, PAUSE_STYLE; ports pauseButtonGroups, pauseMenuLayout,
// pauseConfirmLayout, pauseColors) and js/views/ingame-pause.js (PAUSE_STYLE_CLASSES).

/// <summary>How the pause menu column is framed.</summary>
public enum UixPauseMenuMode
{
    /// <summary>A translucent greeting-box panel (<c>pause.panel</c>) around heading, hosting lines and buttons (approved).</summary>
    Panel,

    /// <summary>The same column without a panel (playground alternative, not used in game).</summary>
    Floating,
}

/// <summary>Tone of a hosting status line (vanilla tints the internet line yellow / green; BetterUIX shows an icon + faint fill).</summary>
public enum UixPauseStatusTone
{
    /// <summary>Plain line (<c>pause.status</c>): LAN hosting, "Searching for UPnP devices...".</summary>
    Neutral,

    /// <summary>Success (<c>pause.status.ok</c>): the master server registration worked.</summary>
    Ok,

    /// <summary>Warning (<c>pause.status.warn</c>): private IP from the router, no UPnP device, registration failed.</summary>
    Warn,
}

/// <summary>
/// The rects of the pause menu home screen (render pixels from the window's top-left corner). Empty rects (zero width) for parts
/// that are not shown.
/// </summary>
/// <param name="Scrim">The whole window (<c>pause.scrim</c>).</param>
/// <param name="Panel">The panel (<c>pause.panel</c>); returned in floating mode too (not drawn then).</param>
/// <param name="Heading">"Game is now Paused" / "Game is still running".</param>
/// <param name="Status">One rect per hosting status row.</param>
/// <param name="Buttons">One rect per button, in the order of the groups passed in.</param>
/// <param name="Floating">True in <see cref="UixPauseMenuMode.Floating"/>.</param>
public readonly record struct UixPauseMenuRects(
    UixRect Scrim, UixRect Panel, UixRect Heading, UixRect[] Status, UixRect[] Buttons, bool Floating);

/// <summary>The rects of the open-to-LAN / internet confirm (render pixels). <see cref="SwitchRow"/> is empty without the checkbox.</summary>
public readonly record struct UixPauseConfirmRects(
    UixRect Scrim, UixRect Panel, UixRect Title, UixRect Body, UixRect SwitchRow, UixRect Cancel, UixRect Confirm);

/// <summary>
/// The pause menu home screen (playground <c>PAUSE_MENU</c>, port of <c>pauseMenuLayout</c> and <c>pauseButtonGroups</c>): a panel
/// holding the heading, the hosting status rows and the button column in vanilla's groups. No logo (user decision 2026-12-06). Height
/// policy: group gaps shrink to the row gap, then row gaps to <see cref="MinButtonGap"/>. Placement: the panel is centred vertically in
/// the window (like <see cref="UixPauseConfirmLayout"/>); when it does not fit it starts at <see cref="Margin"/>. All constants are
/// unscaled (GUI units).
/// </summary>
public static class UixPauseMenuLayout
{
    /// <summary>Minimum distance of the panel from the window edges.</summary>
    public const float Margin = 24f;

    /// <summary>Width of the content column (heading, status rows, buttons).</summary>
    public const float ContentWidth = 340f;

    /// <summary>Horizontal padding of the panel around the content column.</summary>
    public const float PanelPaddingX = 24f;

    /// <summary>Vertical padding of the panel.</summary>
    public const float PanelPaddingY = 20f;

    /// <summary>Height of the heading row.</summary>
    public const float HeadingHeight = 36f;

    /// <summary>Font size of the heading (bold).</summary>
    public const float HeadingFontSize = 24f;

    /// <summary>Gap below the heading.</summary>
    public const float HeadingGap = 12f;

    /// <summary>Height of one hosting status row.</summary>
    public const float StatusHeight = 28f;

    /// <summary>Font size of the hosting status text.</summary>
    public const float StatusFontSize = 15f;

    /// <summary>Gap between two status rows.</summary>
    public const float StatusGap = 6f;

    /// <summary>Gap between the last status row and the first button.</summary>
    public const float StatusButtonsGap = 14f;

    /// <summary>Height of a button (ornate Md).</summary>
    public const float ButtonHeight = BetterUIX.Controls.Controls.UixOrnateButtonStyles.MdHeight;

    /// <summary>Gap between two buttons of one group.</summary>
    public const float ButtonGap = 10f;

    /// <summary>Extra gap between two groups.</summary>
    public const float GroupGap = 14f;

    /// <summary>Smallest row gap when the window is too short.</summary>
    public const float MinButtonGap = 4f;

    /// <summary>A step between two vanilla row tops larger than this starts a new group (vanilla's tight step is 40, its group steps 68..80).</summary>
    public const float GroupBreakStep = 56f;

    private static readonly Regex VtmlTag = new("<[^>]*>", RegexOptions.Compiled);

    /// <summary>
    /// Group index per button from vanilla's row tops in the order given (the caller sorts by y): a step larger than
    /// <see cref="GroupBreakStep"/> starts a new group, so other mods' buttons keep the place their own bounds give them.
    /// </summary>
    public static int[] GroupBreaks(IReadOnlyList<float> ys)
    {
        ArgumentNullException.ThrowIfNull(ys);
        var groups = new int[ys.Count];
        int g = 0;
        for (int i = 0; i < ys.Count; i++)
        {
            if (i > 0 && ys[i] - ys[i - 1] > GroupBreakStep)
            {
                g++;
            }
            groups[i] = g;
        }
        return groups;
    }

    /// <summary>
    /// The home screen for a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> (render pixels) at
    /// <paramref name="guiScale"/>, with <paramref name="statusRows"/> hosting status rows and one button per entry of <paramref name="groups"/> (group index per
    /// button, see <see cref="GroupBreaks"/>).
    /// </summary>
    public static UixPauseMenuRects Compute(float windowWidth, float windowHeight, float guiScale, UixPauseMenuMode mode, int statusRows,
        IReadOnlyList<int> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);
        float s = UixPixel.SafeScale(guiScale);
        float w = Fin(windowWidth);
        float h = Fin(windowHeight);
        int rows = Math.Max(0, statusRows);
        int n = groups.Count;
        int breaks = 0;
        for (int i = 1; i < n; i++)
        {
            if (groups[i] != groups[i - 1])
            {
                breaks++;
            }
        }

        float sideRoom = Math.Max(0f, w - 2f * Margin * s);
        float cw = Math.Min(ContentWidth * s, Math.Max(0f, sideRoom - 2f * PanelPaddingX * s));
        float padX = PanelPaddingX * s;

        // The column is laid out in whole device px (R13): every vertical size and gap is rounded first, then accumulated, so
        // the buttons (and the status rows) have equal gaps, the fit check sees the heights actually drawn, and the column ends
        // exactly one padding above the panel's bottom edge at every scale.
        static float R(float v) => UixPixel.RoundHalfUp(v);
        float padY = R(PanelPaddingY * s);
        float headingH = R(HeadingHeight * s);
        float headingGap = R(HeadingGap * s);
        float statusRowH = R(StatusHeight * s);
        float statusGap = R(StatusGap * s);
        float statusButtonsGap = R(StatusButtonsGap * s);
        float bh = R(ButtonHeight * s);
        float avail = MathF.Floor(Math.Max(0f, h - 2f * Margin * s));

        float statusH = rows > 0 ? rows * statusRowH + (rows - 1) * statusGap + statusButtonsGap : 0f;
        float fixedH = 2f * padY + headingH + headingGap + statusH + n * bh;
        float rowGap = R(ButtonGap * s);
        float groupGap = R(GroupGap * s);
        float Gaps() => Math.Max(0, n - 1) * rowGap + breaks * groupGap;
        // Height policy: group gaps shrink first, then row gaps (down to MinButtonGap); floored so the rounded column fits.
        if (fixedH + Gaps() > avail)
        {
            groupGap = MathF.Floor(Math.Max(0f, avail - fixedH - Math.Max(0, n - 1) * rowGap) / Math.Max(1, breaks));
        }
        if (fixedH + Gaps() > avail)
        {
            groupGap = 0f;
            rowGap = Math.Max(R(MinButtonGap * s), MathF.Floor((avail - fixedH) / Math.Max(1, n - 1)));
        }
        float panelH = fixedH + Gaps();

        // The panel is centred vertically in the window (top on a whole pixel); it starts at the margin when it does not fit.
        float y = R(Math.Max(Margin * s, (h - panelH) / 2f));
        float pw = cw + 2f * padX;
        var panel = new UixRect((w - pw) / 2f, y, pw, panelH);
        float x = panel.X + padX;
        float cy = panel.Y + padY;
        var heading = new UixRect(x, cy, cw, headingH);
        cy += headingH + headingGap;
        var status = new UixRect[rows];
        for (int i = 0; i < rows; i++)
        {
            status[i] = new UixRect(x, cy, cw, statusRowH);
            cy += statusRowH + (i < rows - 1 ? statusGap : statusButtonsGap);
        }
        var buttons = new UixRect[n];
        int groupBreaks = 0;
        for (int i = 0; i < n; i++)
        {
            if (i > 0 && groups[i] != groups[i - 1])
            {
                groupBreaks++;
            }
            buttons[i] = new UixRect(x, cy + i * (bh + rowGap) + groupBreaks * groupGap, cw, bh);
        }
        return new UixPauseMenuRects(new UixRect(0f, 0f, w, h), panel, heading, status, buttons, mode != UixPauseMenuMode.Panel);
    }

    /// <summary>
    /// Rect of a status line spanning <paramref name="rowCount"/> consecutive rows from <paramref name="firstRow"/> (a long line in
    /// another language gets two rows instead of an ellipsis); empty when out of range.
    /// </summary>
    public static UixRect SpanRows(IReadOnlyList<UixRect> rows, int firstRow, int rowCount)
    {
        ArgumentNullException.ThrowIfNull(rows);
        if (firstRow < 0 || rowCount < 1 || firstRow + rowCount > rows.Count)
        {
            return default;
        }
        UixRect a = rows[firstRow];
        UixRect b = rows[firstRow + rowCount - 1];
        return new UixRect(a.X, a.Y, a.Width, b.Y + b.Height - a.Y);
    }

    /// <summary>Rows a status line needs for <paramref name="measuredLines"/> wrapped text lines: 1 or 2.</summary>
    public static int StatusRowsFor(int measuredLines) => measuredLines >= 2 ? 2 : 1;

    /// <summary>The visible text of a VTML string (tags removed, common entities decoded), for measuring.</summary>
    public static string PlainText(string? vtml)
    {
        if (string.IsNullOrEmpty(vtml))
        {
            return "";
        }
        string text = VtmlTag.Replace(vtml, "");
        return text.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&nbsp;", " ").Replace("&amp;", "&");
    }

    /// <summary>
    /// Whether <paramref name="key"/> is a key the composer generated for an element added without one (<c>element-N</c>); such
    /// elements cannot be looked up by anyone, so their type may change.
    /// </summary>
    public static bool IsGeneratedKey(string? key)
    {
        const string Prefix = "element-";
        if (key is null || key.Length <= Prefix.Length || !key.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return false;
        }
        for (int i = Prefix.Length; i < key.Length; i++)
        {
            if (key[i] < '0' || key[i] > '9')
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// The tone of vanilla's internet hosting line from its private state: the master server's "ok" wins (vanilla paints it green
    /// last), else a warning (<c>internethostingWarn</c>: private IP / no UPnP device) or a failed registration, else neutral.
    /// </summary>
    public static UixPauseStatusTone InternetTone(bool warn, string? advertiseStatus)
        => advertiseStatus == "ok" ? UixPauseStatusTone.Ok
            : warn || advertiseStatus == "fail" ? UixPauseStatusTone.Warn
            : UixPauseStatusTone.Neutral;

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}

/// <summary>
/// The open-to-LAN / internet confirm in the pause menu's panel family (playground <c>PAUSE_CONFIRM</c>, port of
/// <c>pauseConfirmLayout</c>): title, vanilla's text, the advertise switch row (internet only), Cancel left and Confirm right. The
/// panel padding and the button height are <see cref="UixPauseMenuLayout"/>'s. Unscaled constants.
/// </summary>
public static class UixPauseConfirmLayout
{
    /// <summary>Width of the content (vanilla's text is 500 wide).</summary>
    public const float ContentWidth = 500f;

    /// <summary>Height of the "Please Confirm" title row.</summary>
    public const float TitleHeight = 32f;

    /// <summary>Font size of the title (bold).</summary>
    public const float TitleFontSize = 20f;

    /// <summary>Gap below the title.</summary>
    public const float TitleGap = 10f;

    /// <summary>Font size of vanilla's confirm text.</summary>
    public const float BodyFontSize = 16f;

    /// <summary>Line height of the confirm text.</summary>
    public const float BodyLineHeight = 22f;

    /// <summary>Height of the confirm text box.</summary>
    public const float BodyHeight = 154f;

    /// <summary>Height of the advertise switch row.</summary>
    public const float SwitchRowHeight = 32f;

    /// <summary>Gap above the switch row.</summary>
    public const float SwitchGap = 12f;

    /// <summary>Gap above the buttons (also the minimum gap between them).</summary>
    public const float ButtonsGap = 20f;

    /// <summary>Preferred width of Cancel / Confirm.</summary>
    public const float ButtonWidth = 240f;

    /// <summary>The confirm for a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> (render pixels).</summary>
    public static UixPauseConfirmRects Compute(float windowWidth, float windowHeight, float guiScale, bool checkbox)
    {
        float s = UixPixel.SafeScale(guiScale);
        float w = Fin(windowWidth);
        float h = Fin(windowHeight);
        float padX = UixPauseMenuLayout.PanelPaddingX * s;
        float padY = UixPauseMenuLayout.PanelPaddingY * s;
        float margin = UixPauseMenuLayout.Margin * s;
        float buttonH = UixPauseMenuLayout.ButtonHeight * s;
        float cw = Math.Min(ContentWidth * s, Math.Max(0f, w - 2f * margin - 2f * padX));
        float switchH = checkbox ? SwitchRowHeight * s + SwitchGap * s : 0f;
        float ph = 2f * padY + TitleHeight * s + TitleGap * s + BodyHeight * s + switchH + ButtonsGap * s + buttonH;
        float pw = cw + 2f * padX;
        var panel = new UixRect((w - pw) / 2f, Math.Max(margin, (h - ph) / 2f), pw, ph);
        float x = panel.X + padX;
        float y = panel.Y + padY;
        var title = new UixRect(x, y, cw, TitleHeight * s);
        y += TitleHeight * s + TitleGap * s;
        var body = new UixRect(x, y, cw, BodyHeight * s);
        y += BodyHeight * s;
        UixRect switchRow = default;
        if (checkbox)
        {
            y += SwitchGap * s;
            switchRow = new UixRect(x, y, cw, SwitchRowHeight * s);
            y += SwitchRowHeight * s;
        }
        y += ButtonsGap * s;
        float bw = Math.Min(ButtonWidth * s, (cw - ButtonsGap * s) / 2f);
        return new UixPauseConfirmRects(new UixRect(0f, 0f, w, h), panel, title, body, switchRow,
            new UixRect(x, y, bw, buttonH), new UixRect(x + cw - bw, y, bw, buttonH));
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}

/// <summary>The default colours of the <c>pause.*</c> classes (port of the playground's <c>pauseColors</c>).</summary>
public readonly record struct UixPauseMenuColors(
    UixColor Scrim, UixColor PanelFill, UixColor PanelBorder, UixColor Heading, UixColor HeadingShadow, UixColor Text, UixColor Muted,
    UixColor OkIcon, UixColor OkFill, UixColor WarnIcon, UixColor WarnFill);

/// <summary>
/// Style classes of the in-game pause menu (<see cref="UixVanillaUiConfig.RestylePauseMenu"/>; playground
/// <c>PAUSE_STYLE_CLASSES</c> in <c>js/views/ingame-pause.js</c>, constants <c>PAUSE_STYLE</c>). Every look derives from the theme
/// tokens; a playground Style export (<c>ModConfig/betteruix-styles/*.json</c>) can override any class by name.
/// <list type="bullet">
/// <item><see cref="ScrimClass"/> <c>pause.scrim</c>: the whole window over the world and the HUD (theme overlay x
/// <see cref="ScrimAlpha"/>); also behind the settings window opened from the menu.</item>
/// <item><see cref="PanelClass"/> <c>pause.panel</c>: the panel (the greeting-box recipe: surface x <see cref="PanelFillAlpha"/>,
/// border x <see cref="PanelBorderAlpha"/>, radius md).</item>
/// <item><see cref="HeadingClass"/> <c>pause.heading</c>: "Game is now Paused" / "Game is still running" and the confirm's title
/// (text colour, bold in the drawing).</item>
/// <item><see cref="StatusClass"/> <c>pause.status</c>: a hosting line (text colour, no fill); its border colour (width 0) draws the
/// info icon of the tooltip (muted).</item>
/// <item><see cref="StatusOkClass"/> <c>pause.status.ok</c> / <see cref="StatusWarnClass"/> <c>pause.status.warn</c>: the same line
/// with a faint success / warning fill (x <see cref="StatusFillAlpha"/>, radius sm); the border colour (width 0) draws the leading
/// success / warning icon, the text keeps the text colour (contrast).</item>
/// <item><see cref="BodyClass"/> <c>pause.body</c>: the confirm's text and the advertise switch label.</item>
/// </list>
/// Reused: <c>button.ornate.adventure</c> (every button), <c>switch.checked</c> (the advertise switch, through the RestyleSwitches
/// look). <see cref="HeadingShadowAlpha"/> is the floating layout's heading shadow (playground only; the panel layout draws none).
/// </summary>
public static class UixPauseMenuStyles
{
    public const string ScrimClass = "pause.scrim";
    public const string PanelClass = "pause.panel";
    public const string HeadingClass = "pause.heading";
    public const string StatusClass = "pause.status";
    public const string StatusOkClass = "pause.status.ok";
    public const string StatusWarnClass = "pause.status.warn";
    public const string BodyClass = "pause.body";

    /// <summary>Every class of this feature, in registration order (playground <c>PAUSE_STYLE_CLASSES</c>).</summary>
    public static readonly string[] AllClasses =
    {
        ScrimClass, PanelClass, HeadingClass, StatusClass, StatusOkClass, StatusWarnClass, BodyClass,
    };

    // ---------- PAUSE_STYLE (playground mirror) ----------

    /// <summary>Alpha multiplier of the theme overlay for the scrim.</summary>
    public const float ScrimAlpha = 0.75f;

    /// <summary>Alpha multiplier of the theme surface for the panel fill (the greeting box recipe).</summary>
    public const float PanelFillAlpha = 0.6f;

    /// <summary>Alpha multiplier of the theme border for the panel border.</summary>
    public const float PanelBorderAlpha = 0.7f;

    /// <summary>Alpha multiplier of the success / warning colour for the fill behind an ok / warn status line.</summary>
    public const float StatusFillAlpha = 0.16f;

    /// <summary>Alpha multiplier of the theme shadow for the floating layout's heading shadow.</summary>
    public const float HeadingShadowAlpha = 0.9f;

    /// <summary>The class of a status line of <paramref name="tone"/>.</summary>
    public static string StatusClassFor(UixPauseStatusTone tone) => tone switch
    {
        UixPauseStatusTone.Ok => StatusOkClass,
        UixPauseStatusTone.Warn => StatusWarnClass,
        _ => StatusClass,
    };

    /// <summary>Registers this feature's built-in classes (called by <see cref="UixStyleRegistry"/>).</summary>
    internal static void RegisterBuiltIns()
    {
        UixStyleRegistry.Register(ScrimClass, Scrim);
        UixStyleRegistry.Register(PanelClass, Panel);
        UixStyleRegistry.Register(HeadingClass, Heading);
        UixStyleRegistry.Register(StatusClass, Status);
        UixStyleRegistry.Register(StatusOkClass, StatusOk);
        UixStyleRegistry.Register(StatusWarnClass, StatusWarn);
        UixStyleRegistry.Register(BodyClass, Body);
    }

    /// <summary>The default colours (theme tokens only, not through the registry): the port of the playground's <c>pauseColors</c>.</summary>
    public static UixPauseMenuColors Colors(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixColorTokens c = theme.Colors;
        return new UixPauseMenuColors(
            c.Overlay.MultiplyAlpha(ScrimAlpha),
            c.Surface.MultiplyAlpha(PanelFillAlpha),
            c.Border.MultiplyAlpha(PanelBorderAlpha),
            c.Text,
            c.Shadow.MultiplyAlpha(HeadingShadowAlpha),
            c.Text,
            c.TextMuted,
            c.Success,
            c.Success.MultiplyAlpha(StatusFillAlpha),
            c.Warning,
            c.Warning.MultiplyAlpha(StatusFillAlpha));
    }

    /// <summary>The scrim: theme overlay x <see cref="ScrimAlpha"/>, no radius.</summary>
    public static UixStateStyles Scrim(UixTheme theme)
    {
        UixPauseMenuColors k = Colors(theme);
        return UixStateStyles.Uniform(new UixVisual { TextColor = k.Text }.WithFill(k.Scrim));
    }

    /// <summary>The panel: surface x <see cref="PanelFillAlpha"/>, border hairline x <see cref="PanelBorderAlpha"/>, radius md, text colour.</summary>
    public static UixStateStyles Panel(UixTheme theme)
    {
        UixPauseMenuColors k = Colors(theme);
        UixVisual v = new UixVisual { Radius = theme.Radii.Md, TextColor = k.Text, BorderColor = k.PanelBorder, BorderWidth = 1f }
            .WithFill(k.PanelFill);
        return UixStateStyles.Uniform(v);
    }

    /// <summary>The heading: the text colour, no fill.</summary>
    public static UixStateStyles Heading(UixTheme theme) => TextOnly(Colors(theme).Heading);

    /// <summary>A plain status line: the text colour, no fill; border colour (width 0) = the info icon (muted).</summary>
    public static UixStateStyles Status(UixTheme theme)
    {
        UixPauseMenuColors k = Colors(theme);
        return UixStateStyles.Uniform(new UixVisual { Radius = theme.Radii.Sm, TextColor = k.Text, BorderColor = k.Muted }
            .WithFill(UixColor.Transparent));
    }

    /// <summary>An ok status line: success x <see cref="StatusFillAlpha"/> fill, radius sm, the text colour; border colour = success icon.</summary>
    public static UixStateStyles StatusOk(UixTheme theme)
    {
        UixPauseMenuColors k = Colors(theme);
        return UixStateStyles.Uniform(new UixVisual { Radius = theme.Radii.Sm, TextColor = k.Text, BorderColor = k.OkIcon }
            .WithFill(k.OkFill));
    }

    /// <summary>A warn status line: warning x <see cref="StatusFillAlpha"/> fill, radius sm, the text colour; border colour = warning icon.</summary>
    public static UixStateStyles StatusWarn(UixTheme theme)
    {
        UixPauseMenuColors k = Colors(theme);
        return UixStateStyles.Uniform(new UixVisual { Radius = theme.Radii.Sm, TextColor = k.Text, BorderColor = k.WarnIcon }
            .WithFill(k.WarnFill));
    }

    /// <summary>The confirm's text and the switch label: the text colour, no fill.</summary>
    public static UixStateStyles Body(UixTheme theme) => TextOnly(Colors(theme).Text);

    private static UixStateStyles TextOnly(UixColor text)
        => UixStateStyles.Uniform(new UixVisual { TextColor = text }.WithFill(UixColor.Transparent));
}
