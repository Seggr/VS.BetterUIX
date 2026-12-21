using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

// Pure layout of the account screens restyle (vanilla GuiScreenLogin and GuiScreenGetUpdate), gated by
// UixVanillaUiConfig.ReplaceMainMenuLoginUpdate through the main-menu gate. The mod recomposes vanilla's own screens with BetterUIX
// controls under vanilla's composer codes and element keys (BetterUIX/Vanilla/MainMenu/LoginScreens); credential handling stays
// vanilla's. Everything here is plain math. Playground: js/mainmenu-login-consts.js (LOGIN_SCREEN).

/// <summary>
/// The login card (card-relative, unscaled GUI units). Rects of parts the mode does not show are empty (zero size): the e-mail,
/// password and "Forgot Password?" rows in TOTP mode, the TOTP row otherwise. The buttons are the main menu's ornate buttons
/// (home screen look): Login across the whole inner width, then "Forgot Password?" (left half) and Quit (right half) on one row
/// <see cref="UixLoginScreenLayout.ButtonGap"/> below it (TOTP mode: Quit across the whole row).
/// </summary>
/// <param name="Width">Card width.</param>
/// <param name="Height">Card height without a status line (padding included); see <see cref="UixLoginScreenLayout.HeightWithStatus"/>.</param>
/// <param name="Title">Vanilla's prompt line (wrapped).</param>
/// <param name="Status">The status line's box, BELOW the buttons (<see cref="UixLoginScreenLayout.StatusMaxHeight"/> high): the card
/// grows over it only while the line has text, so nothing above it ever moves.</param>
public sealed record UixLoginScreenRects(
    float Width,
    float Height,
    UixRect Title,
    UixRect EmailLabel,
    UixRect Email,
    UixRect PasswordLabel,
    UixRect Password,
    UixRect TotpLabel,
    UixRect Totp,
    UixRect Login,
    UixRect Forgot,
    UixRect Quit,
    UixRect Status);

/// <summary>The update download card (card-relative, unscaled GUI units): title, status text, Cancel (right half, ornate).</summary>
public sealed record UixUpdateScreenRects(float Width, float Height, UixRect Title, UixRect Status, UixRect Cancel);

/// <summary>
/// The account screens on the main menu (playground <c>LOGIN_SCREEN</c>): vanilla's login form (GuiScreenLogin) and the game update
/// download (GuiScreenGetUpdate) as a <c>card.raised</c> card over the login background art, drawn at the home screen's logo rect
/// (<see cref="ArtRect"/> = <see cref="UixMainMenuScreenLayout.LogoRect"/>: the whole canvas fit to the window, centred, never
/// cropped; user decision 2026-12-09) on the <c>mainmenu.login.background</c> fill. The login card sits at the art's lower left
/// (<see cref="ArtLeft"/> / <see cref="ArtTop"/> of the art rect, the user's placement mockup; <see cref="LoginCardPosition"/>); the
/// update card stays centred. Field
/// labels sit above their fields like vanilla's form; the buttons are the home screen's ornate buttons (Md height, the home column's
/// <see cref="ButtonGap"/>). Non-finite / negative inputs count as 0.
/// </summary>
public static class UixLoginScreenLayout
{
    /// <summary>Card width of both screens: the modal M preset (<see cref="UixModalLayout.DefaultWidth"/>, App. A D17).</summary>
    public const float CardWidth = 480f;

    /// <summary>Card padding (<see cref="UixWorldsModalLayout.Padding"/>).</summary>
    public const float Padding = 20f;

    /// <summary>Gap between rows (<see cref="UixWorldsModalLayout.RowGap"/>), also above the buttons and above the status line.</summary>
    public const float RowGap = 12f;

    /// <summary>Gap between a label and the field under it.</summary>
    public const float LabelGap = 4f;

    /// <summary>Field height (<see cref="UixWorldsModalLayout.FieldHeight"/>).</summary>
    public const float FieldHeight = 34f;

    /// <summary>Width of the TOTP code field (vanilla's is 100 wide for a 6-digit code).</summary>
    public const float TotpFieldWidth = 160f;

    /// <summary>Gap between the ornate buttons, across and down: the home screen column's (<see cref="UixMainMenuScreenLayout.ButtonGap"/>).</summary>
    public const float ButtonGap = UixMainMenuScreenLayout.ButtonGap;

    /// <summary>
    /// Most the login status line ("Connecting...", a failure reason of up to about five lines) may add below the buttons: vanilla's
    /// status box height (400 x 100). The card only grows by the text's real height (<see cref="StatusExtraHeight"/>).
    /// </summary>
    public const float StatusMaxHeight = 100f;

    /// <summary>Height kept for the update status text (progress, a failure with the exception message): three lines.</summary>
    public const float UpdateStatusHeight = 66f;

    /// <summary>Width of the shipped login background canvas (px; <c>login-background.png</c>, the home logo's 2322 x 1187 canvas).</summary>
    public const float ArtWidth = 2322f;

    /// <summary>Height of the shipped login background canvas (px).</summary>
    public const float ArtHeight = 1187f;

    /// <summary>
    /// The login card's left edge as a fraction of the art rect's width, from the art's left edge (user mockup 2026-12-09: 42.5 px in
    /// a 1191 px wide art).
    /// </summary>
    public const float ArtLeft = 0.035f;

    /// <summary>
    /// The login card's top edge as a fraction of the art rect's height, from the art's top edge (user mockup 2026-12-09: 300.5 px in
    /// a 609 px high art): below the title band, over the lower left of the tree.
    /// </summary>
    public const float ArtTop = 0.493f;

    /// <summary>Least space kept between the login card and the window's edges (<see cref="UixModalLayout.ScreenMargin"/>).</summary>
    public const float EdgeMargin = UixModalLayout.ScreenMargin;

    /// <summary>
    /// The login card. <paramref name="titleHeight"/> is the wrapped prompt's height at the inner width, <paramref name="labelHeight"/>
    /// one label line, <paramref name="buttonHeight"/> the ornate buttons' height. <paramref name="cardWidth"/> is the (already
    /// screen-clamped) card width. "Forgot Password?" and Quit share their row in halves; a label that needs more than its half
    /// (<paramref name="forgotRequired"/>, <paramref name="quitRequired"/>: the buttons' measured widths, 0 = not measured) takes it from the
    /// other button's spare room.
    /// </summary>
    public static UixLoginScreenRects Login(bool totp, float titleHeight, float labelHeight, float buttonHeight, float cardWidth = CardWidth,
        float forgotRequired = 0f, float quitRequired = 0f)
    {
        float w = Fin(cardWidth);
        float inner = Math.Max(0f, w - 2f * Padding);
        float label = Fin(labelHeight);
        float bh = Fin(buttonHeight);
        float y = Padding;
        var title = new UixRect(Padding, y, inner, Fin(titleHeight));
        y += title.Height + RowGap;

        UixRect emailLabel = default, email = default, passwordLabel = default, password = default;
        UixRect totpLabel = default, totpField = default;
        if (!totp)
        {
            emailLabel = new UixRect(Padding, y, inner, label);
            y += label + LabelGap;
            email = new UixRect(Padding, y, inner, FieldHeight);
            y += FieldHeight + RowGap;
            passwordLabel = new UixRect(Padding, y, inner, label);
            y += label + LabelGap;
            password = new UixRect(Padding, y, inner, FieldHeight);
            y += FieldHeight + RowGap;
        }
        else
        {
            totpLabel = new UixRect(Padding, y, inner, label);
            y += label + LabelGap;
            totpField = new UixRect(Padding, y, Math.Min(TotpFieldWidth, inner), FieldHeight);
            y += FieldHeight + RowGap;
        }

        var login = new UixRect(Padding, y, inner, bh);
        y += bh + ButtonGap;
        UixRect forgot = default;
        UixRect quit;
        if (!totp)
        {
            float half = Math.Max(0f, (inner - ButtonGap) / 2f);
            float extra = Math.Clamp(MathF.Ceiling(Fin(forgotRequired)) - half, 0f, Math.Max(0f, half - MathF.Ceiling(Fin(quitRequired))));
            forgot = new UixRect(Padding, y, half + extra, bh);
            quit = new UixRect(Padding + inner - half + extra, y, half - extra, bh);
        }
        else
        {
            quit = new UixRect(Padding, y, inner, bh);
        }
        y += bh;
        var status = new UixRect(Padding, y + RowGap, inner, StatusMaxHeight);
        return new UixLoginScreenRects(w, y + Padding, title, emailLabel, email, passwordLabel, password, totpLabel, totpField, login,
            forgot, quit, status);
    }

    /// <summary>
    /// What the status line adds to the login card's height for a text <paramref name="textHeight"/> high (GUI units; 0 = no text):
    /// nothing while the line is empty, else <see cref="RowGap"/> plus the text (at most <see cref="StatusMaxHeight"/>).
    /// </summary>
    public static float StatusExtraHeight(float textHeight)
    {
        float t = Math.Min(Fin(textHeight), StatusMaxHeight);
        return t > 0f ? RowGap + t : 0f;
    }

    /// <summary>The login card's height with a status text <paramref name="textHeight"/> high (<see cref="StatusExtraHeight"/>).</summary>
    public static float HeightWithStatus(UixLoginScreenRects rects, float textHeight)
    {
        ArgumentNullException.ThrowIfNull(rects);
        return rects.Height + StatusExtraHeight(textHeight);
    }

    /// <summary>
    /// The update download card: <paramref name="titleHeight"/> (the "Download in progress" line), the status text area
    /// (<see cref="UpdateStatusHeight"/>) and Cancel, an ornate button <paramref name="buttonHeight"/> high on the right half.
    /// </summary>
    public static UixUpdateScreenRects Update(float titleHeight, float buttonHeight, float cardWidth = CardWidth)
    {
        float w = Fin(cardWidth);
        float inner = Math.Max(0f, w - 2f * Padding);
        float bh = Fin(buttonHeight);
        float y = Padding;
        var title = new UixRect(Padding, y, inner, Fin(titleHeight));
        y += title.Height + RowGap;
        var status = new UixRect(Padding, y, inner, UpdateStatusHeight);
        y += UpdateStatusHeight + RowGap;
        float half = Math.Max(0f, (inner - ButtonGap) / 2f);
        var cancel = new UixRect(Padding + inner - half, y, half, bh);
        return new UixUpdateScreenRects(w, y + bh + Padding, title, status, cancel);
    }

    /// <summary>
    /// Top-left of the login card in a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> (all GUI units), for
    /// background art of aspect <paramref name="artAspect"/> (width / height; default the shipped canvas, <see cref="ArtWidth"/> /
    /// <see cref="ArtHeight"/>). Relative to the art rect (<see cref="ArtRect"/>, the home logo's rect): X = art left +
    /// <see cref="ArtLeft"/> x art width, kept <see cref="EdgeMargin"/> inside the window's left and right edges; a window narrower
    /// than the card plus both margins centres it (never negative). Y = art top + <see cref="ArtTop"/> x art height, then kept
    /// <see cref="EdgeMargin"/> above the bottom edge and below the top edge where the window allows; a window shorter than the card
    /// shows its top (y 0).
    /// </summary>
    public static (float X, float Y) LoginCardPosition(float windowWidth, float windowHeight, float cardWidth, float cardHeight,
        float artAspect = ArtWidth / ArtHeight)
    {
        float w = Fin(windowWidth);
        float h = Fin(windowHeight);
        float cw = Fin(cardWidth);
        float ch = Fin(cardHeight);
        UixRect art = UixMainMenuScreenLayout.LogoRect(w, h, artAspect);
        float x = w >= cw + 2f * EdgeMargin
            ? Math.Clamp(art.X + ArtLeft * art.Width, EdgeMargin, w - cw - EdgeMargin)
            : Math.Max(0f, (w - cw) / 2f);
        float y = art.Y + ArtTop * art.Height;
        y = Math.Min(y, h - ch - EdgeMargin);
        y = Math.Max(y, Math.Min(EdgeMargin, Math.Max(0f, h - ch)));
        return (x, y);
    }

    /// <summary>
    /// The background art's rect in a window <paramref name="windowWidth"/> x <paramref name="windowHeight"/> for an image
    /// <paramref name="imageWidth"/> x <paramref name="imageHeight"/>: exactly the home screen's logo rect
    /// (<see cref="UixMainMenuScreenLayout.LogoRect"/>: uniform scale, the whole image fit to the window, centred, never cropped). The
    /// window outside it shows the <c>mainmenu.login.background</c> fill. Empty when any size is 0 / not finite.
    /// </summary>
    public static UixRect ArtRect(float windowWidth, float windowHeight, float imageWidth, float imageHeight)
    {
        float iw = Fin(imageWidth);
        float ih = Fin(imageHeight);
        return iw > 0f && ih > 0f ? UixMainMenuScreenLayout.LogoRect(windowWidth, windowHeight, iw / ih) : default;
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
