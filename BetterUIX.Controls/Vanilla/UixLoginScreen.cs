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
/// password and "Forgot Password?" rows in TOTP mode, the TOTP row otherwise.
/// </summary>
/// <param name="Width">Card width.</param>
/// <param name="Height">Card height (padding included).</param>
/// <param name="Title">Vanilla's prompt line (wrapped).</param>
/// <param name="FooterTop">Card-relative top of the footer row(s); the footer rects are relative to it.</param>
/// <param name="Footer">Quit (left) and Login (right, primary).</param>
public sealed record UixLoginScreenRects(
    float Width,
    float Height,
    UixRect Title,
    UixRect EmailLabel,
    UixRect Email,
    UixRect PasswordLabel,
    UixRect Password,
    UixRect Forgot,
    UixRect TotpLabel,
    UixRect Totp,
    UixRect Status,
    float FooterTop,
    UixWorldsModalFooter Footer);

/// <summary>The update download card (card-relative, unscaled GUI units): title, status text, Cancel (right).</summary>
public sealed record UixUpdateScreenRects(float Width, float Height, UixRect Title, UixRect Status, float FooterTop, UixWorldsModalFooter Footer);

/// <summary>
/// The account screens on the main menu (playground <c>LOGIN_SCREEN</c>): vanilla's login form (GuiScreenLogin) and the game update
/// download (GuiScreenGetUpdate) as a modal card (<c>card.raised</c>) over the menu background under the <c>mainmenu.home.scrim</c>
/// overlay. Field labels sit above their fields like vanilla's form; the footer is the Worlds modal footer
/// (<see cref="UixWorldsModalLayout.Footer"/>: Quit left, Login right; Cancel right). Non-finite / negative inputs count as 0.
/// </summary>
public static class UixLoginScreenLayout
{
    /// <summary>Top of the login card: vanilla's form top (GuiScreenLogin composes its form at y 160, under vanilla's title logo).</summary>
    public const float Top = 160f;

    /// <summary>Card width of both screens: the modal M preset (<see cref="UixModalLayout.DefaultWidth"/>, App. A D17).</summary>
    public const float CardWidth = 480f;

    /// <summary>Card padding (<see cref="UixWorldsModalLayout.Padding"/>).</summary>
    public const float Padding = 20f;

    /// <summary>Gap between rows (<see cref="UixWorldsModalLayout.RowGap"/>).</summary>
    public const float RowGap = 12f;

    /// <summary>Gap between a label and the field under it, and between the password field and "Forgot Password?".</summary>
    public const float LabelGap = 4f;

    /// <summary>Field height (<see cref="UixWorldsModalLayout.FieldHeight"/>).</summary>
    public const float FieldHeight = 34f;

    /// <summary>Width of the TOTP code field (vanilla's is 100 wide for a 6-digit code).</summary>
    public const float TotpFieldWidth = 160f;

    /// <summary>Height kept for the login status line ("Connecting...", a failure reason): two lines, reserved while empty.</summary>
    public const float StatusHeight = 44f;

    /// <summary>Height kept for the update status text (progress, a failure with the exception message): three lines.</summary>
    public const float UpdateStatusHeight = 66f;

    /// <summary>
    /// The login card. <paramref name="titleHeight"/> is the wrapped prompt's height at the inner width, <paramref name="labelHeight"/>
    /// one label line, <paramref name="forgotWidth"/> / <paramref name="forgotHeight"/> the small ghost button,
    /// <paramref name="buttonHeight"/> the footer buttons' height and <paramref name="quitWidth"/> / <paramref name="loginWidth"/> their
    /// widths. <paramref name="cardWidth"/> is the (already screen-clamped) card width.
    /// </summary>
    public static UixLoginScreenRects Login(bool totp, float titleHeight, float labelHeight, float forgotWidth, float forgotHeight,
        float buttonHeight, float quitWidth, float loginWidth, float cardWidth = CardWidth)
    {
        float w = Fin(cardWidth);
        float inner = Math.Max(0f, w - 2f * Padding);
        float label = Fin(labelHeight);
        float y = Padding;
        var title = new UixRect(Padding, y, inner, Fin(titleHeight));
        y += title.Height + RowGap;

        UixRect emailLabel = default, email = default, passwordLabel = default, password = default, forgot = default;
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
            y += FieldHeight + LabelGap;
            float fw = Math.Min(Fin(forgotWidth), inner);
            float fh = Fin(forgotHeight);
            forgot = new UixRect(Padding + inner - fw, y, fw, fh);
            y += fh + RowGap;
        }
        else
        {
            totpLabel = new UixRect(Padding, y, inner, label);
            y += label + LabelGap;
            totpField = new UixRect(Padding, y, Math.Min(TotpFieldWidth, inner), FieldHeight);
            y += FieldHeight + RowGap;
        }
        var status = new UixRect(Padding, y, inner, StatusHeight);
        y += StatusHeight + RowGap;
        UixWorldsModalFooter footer = UixWorldsModalLayout.Footer(w, Fin(quitWidth), new[] { Fin(loginWidth) }, Fin(buttonHeight));
        return new UixLoginScreenRects(w, y + footer.Height + Padding, title, emailLabel, email, passwordLabel, password, forgot,
            totpLabel, totpField, status, y, footer);
    }

    /// <summary>
    /// The update download card: <paramref name="titleHeight"/> (the "Download in progress" line), the status text area
    /// (<see cref="UpdateStatusHeight"/>) and Cancel right-aligned (<paramref name="cancelWidth"/> x <paramref name="buttonHeight"/>).
    /// </summary>
    public static UixUpdateScreenRects Update(float titleHeight, float buttonHeight, float cancelWidth, float cardWidth = CardWidth)
    {
        float w = Fin(cardWidth);
        float inner = Math.Max(0f, w - 2f * Padding);
        float y = Padding;
        var title = new UixRect(Padding, y, inner, Fin(titleHeight));
        y += title.Height + RowGap;
        var status = new UixRect(Padding, y, inner, UpdateStatusHeight);
        y += UpdateStatusHeight + RowGap;
        UixWorldsModalFooter footer = UixWorldsModalLayout.Footer(w, 0f, new[] { Fin(cancelWidth) }, Fin(buttonHeight));
        return new UixUpdateScreenRects(w, y + footer.Height + Padding, title, status, y, footer);
    }

    private static float Fin(float v) => float.IsFinite(v) && v > 0f ? v : 0f;
}
