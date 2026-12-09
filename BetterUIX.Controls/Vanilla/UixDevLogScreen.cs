using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

// Pure layout of the developer-mode log screen restyle (vanilla GuiScreenConnectingToServer.ComposeDeveloperLogDialog: the
// singleplayer world load "startingspserver" and GuiScreenExitingServer "exitingspserver" while ClientSettings.DeveloperMode is on),
// gated by UixVanillaUiConfig.RestyleMainMenuDevLog through the main-menu gate. The mod repaints vanilla's screen in place with the
// loading screen elements (BetterUIX/Vanilla/MainMenu/LoadingScreens/DevLogScreenFeature.cs). Playground: js/mainmenu-loading-consts.js
// (LOADING_DEVLOG, port devLogLayout) and the "Developer mode log" state of js/views/mainmenu-loading.js.

/// <summary>
/// The rects of the developer log screen (render pixels). Empty rects (zero width) for parts that are not shown.
/// </summary>
/// <param name="Bar">The full-width bottom bar (<c>mainmenu.bar</c>, as on the other loading screens).</param>
/// <param name="Card">The log viewer window (<c>card</c>).</param>
/// <param name="TitleBar">The window's title bar (divider at its bottom, <c>divider</c>).</param>
/// <param name="Title">The title text box inside the title bar (vanilla's title line, e.g. "Launching singleplayer server...").</param>
/// <param name="Well">The log well (<c>panel</c>).</param>
/// <param name="Text">The log text clip inside the well (vanilla key <c>centertext</c> scrolls inside).</param>
/// <param name="Scrollbar">The scrollbar beside the well (vanilla key <c>scrollbar</c>).</param>
/// <param name="Logs">"Open Logs folder" (<c>button.ghost</c>; footer left, or footer right when Cancel is not shown).</param>
/// <param name="Cancel">Cancel (<c>button.primary</c>, footer right; empty while leaving a world).</param>
public readonly record struct UixDevLogRects(
    UixRect Bar, UixRect Card, UixRect TitleBar, UixRect Title, UixRect Well, UixRect Text, UixRect Scrollbar, UixRect Logs, UixRect Cancel);

/// <summary>
/// The developer log screen (playground <c>LOADING_DEVLOG</c>, port of <c>devLogLayout</c>): vanilla's developer dialog (title line, a
/// 900 x 300 log box, Open Logs folder, Cancel) as a log viewer window consistent with the BetterUIX log viewer
/// (<see cref="UixSystemDialogLayout.LogViewer(float, float, float)"/>: compact shell, the well with the scrollbar beside it, the footer
/// buttons under it), centred above the loading screens' bottom bar on a full-window backdrop (<c>loading.backdrop</c>; vanilla draws
/// no menu background in developer mode). Height policy: the well takes its preferred height and shrinks (to <see cref="MinWellHeight"/>)
/// when the window is short; width policy: the text box shrinks (to <see cref="MinTextWidth"/>) when the window is narrow. Placement:
/// the window is centred vertically between <see cref="UixLoadingScreenLayout.Top"/> and the bar (less
/// <see cref="UixLoadingScreenLayout.ButtonsBarGap"/>), at the top when it does not fit. All constants unscaled (GUI units).
/// </summary>
public static class UixDevLogLayout
{
    /// <summary>Window padding (the compact shell's).</summary>
    public const float Padding = UixDialogShellLayout.Padding;

    /// <summary>Title bar height (the compact shell's).</summary>
    public const float TitleBarHeight = UixDialogShellLayout.TitleBarHeight;

    /// <summary>Top of the content under the title bar (the compact shell's).</summary>
    public const float ContentTop = UixDialogShellLayout.ContentTop;

    /// <summary>Padding between the well's edge and the log text (the compact shell's inset padding).</summary>
    public const float InsetPadding = UixDialogShellLayout.InsetPadding;

    /// <summary>Left (and right) padding of the title text in the title bar (the tier C title bar's).</summary>
    public const float TitlePaddingLeft = UixModalLayout.TitlePaddingLeft;

    /// <summary>The title bar's bottom divider is inset this much from the window's sides (the tier C title bar's).</summary>
    public const float TitleDividerInset = 1f;

    /// <summary>Preferred log text width (vanilla's 900 box, the log viewer's).</summary>
    public const float TextWidth = UixSystemDialogLayout.LogTextWidth;

    /// <summary>The text box never shrinks below this (a third of <see cref="TextWidth"/>, like the fitted log viewer).</summary>
    public const float MinTextWidth = 300f;

    /// <summary>Preferred well height (vanilla's 300 box, the log viewer's).</summary>
    public const float WellHeight = UixSystemDialogLayout.LogTextHeight;

    /// <summary>The well never shrinks below this (a third of <see cref="WellHeight"/>).</summary>
    public const float MinWellHeight = 100f;

    /// <summary>Gap between the well and the scrollbar (the log viewer's).</summary>
    public const float ScrollbarGap = UixSystemDialogLayout.ScrollbarGap;

    /// <summary>Scrollbar lane width (the log viewer's full lane).</summary>
    public const float ScrollbarWidth = UixSystemDialogLayout.ScrollbarWidth;

    /// <summary>Gap above the footer buttons (the compact footer role, D18).</summary>
    public const float FooterGap = UixSystemDialogLayout.FooterGap;

    /// <summary>Least gap between the two footer buttons.</summary>
    public const float ButtonGap = UixSystemDialogLayout.ButtonGap;

    /// <summary>Unscaled window width without the text box: padding, well insets, scrollbar gap and lane.</summary>
    public static float ChromeWidth => 2f * Padding + 2f * InsetPadding + ScrollbarGap + ScrollbarWidth;

    /// <summary>
    /// The screen for a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> (render pixels) at
    /// <paramref name="guiScale"/>. <paramref name="controlHeight"/>, <paramref name="logsWidth"/> and <paramref name="cancelWidth"/> are the
    /// footer buttons' unscaled sizes (md buttons, <see cref="UixSystemDialogLayout.ButtonWidth"/>); <paramref name="cancel"/> false (leaving a
    /// world: vanilla's Cancel only reloads the same screen) leaves the Cancel rect empty and moves Open Logs folder to the right.
    /// Not finite / negative inputs count as 0.
    /// </summary>
    public static UixDevLogRects Compute(float windowWidth, float windowHeight, float guiScale, float controlHeight, float logsWidth,
        float cancelWidth, bool cancel)
    {
        float s = UixPixel.SafeScale(guiScale);
        float w = Fin(windowWidth);
        float h = Fin(windowHeight);

        float barH = Math.Min(h, UixMainMenuScreenLayout.BarHeight * s);
        float barTop = h - barH;
        var bar = new UixRect(0f, barTop, w, barH);

        float top = UixLoadingScreenLayout.Top * s;
        float bottom = Math.Max(top, barTop - UixLoadingScreenLayout.ButtonsBarGap * s);
        float ch = Fin(controlHeight);
        float cw = cancel ? Fin(cancelWidth) : 0f;
        float lw = Fin(logsWidth);

        // Width: the text box takes what the window leaves beside the margins (unscaled), within MinTextWidth..TextWidth.
        float sideRoom = Math.Max(0f, w - 2f * UixLoadingScreenLayout.Margin * s) / s;
        float textW = Clamp(sideRoom - ChromeWidth, MinTextWidth, TextWidth);
        float cardW = textW + ChromeWidth;

        // Height: the well takes what is left between the top and the bar, within MinWellHeight..WellHeight.
        float chromeH = ContentTop + FooterGap + ch + Padding;
        float wellH = Clamp((bottom - top) / s - chromeH, MinWellHeight, WellHeight);
        float cardH = chromeH + wellH;

        float cardWpx = cardW * s;
        float cardHpx = cardH * s;
        float x = (w - cardWpx) / 2f;
        float y = top + Math.Max(0f, (bottom - top - cardHpx) / 2f);
        var card = new UixRect(x, y, cardWpx, cardHpx);
        var titleBar = new UixRect(x, y, cardWpx, TitleBarHeight * s);
        float titlePad = TitlePaddingLeft * s;
        var title = new UixRect(x + titlePad, y, Math.Max(0f, cardWpx - 2f * titlePad), TitleBarHeight * s);

        var well = new UixRect(x + Padding * s, y + ContentTop * s, (textW + 2f * InsetPadding) * s, wellH * s);
        float inset = InsetPadding * s;
        var text = new UixRect(well.X + inset, well.Y + inset, textW * s, Math.Max(0f, well.Height - 2f * inset));
        var scrollbar = new UixRect(well.Right + ScrollbarGap * s, well.Y, ScrollbarWidth * s, well.Height);

        float footerY = well.Bottom + FooterGap * s;
        float right = scrollbar.Right;
        float left = x + Padding * s;
        UixRect cancelRect = default;
        UixRect logs;
        if (cancel)
        {
            float cancelW = Math.Min(cw * s, Math.Max(0f, right - left));
            cancelRect = new UixRect(right - cancelW, footerY, cancelW, ch * s);
            float logsW = Math.Min(lw * s, Math.Max(0f, cancelRect.X - ButtonGap * s - left));
            logs = new UixRect(left, footerY, logsW, ch * s);
        }
        else
        {
            float logsW = Math.Min(lw * s, Math.Max(0f, right - left));
            logs = new UixRect(right - logsW, footerY, logsW, ch * s);
        }
        return new UixDevLogRects(bar, card, titleBar, title, well, text, scrollbar, logs, cancelRect);
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;

    private static float Clamp(float v, float lo, float hi) => Math.Min(hi, Math.Max(lo, v));
}
