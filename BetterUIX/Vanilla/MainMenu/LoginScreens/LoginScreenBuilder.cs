using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.LoginScreens;

/// <summary>
/// Composes the account screens (<see cref="UixLoginScreenLayout"/>) under vanilla's composer codes, full window: the backdrop and card
/// (<see cref="MenuCardBackdrop"/>), then the card's content in a horizontally centred card box (aligned bounds, so vanilla's recompose
/// after a window resize or a GUI-scale change re-centres it; nothing is rebuilt, so typed text survives). Every element vanilla reads
/// back keeps its key and a castable type:
/// <list type="bullet">
/// <item>Login (<c>mainmenu-login</c>): <c>email</c>, <c>password</c>, <c>totpcode</c> are the editors of <see cref="UixTextInput"/>
/// fields (<see cref="UixTextEditor"/> : GuiElementTextInput; vanilla's GetTextInput / GetText / HideCharacters / SetValue work on them
/// unchanged), <c>login</c> is a <see cref="UixTextButton"/> (GuiElementTextButton: vanilla toggles its Enabled), <c>status</c> a
/// <see cref="LoginStatusText"/> (GuiElementRichtext: vanilla calls SetNewText). Forgot Password? and Quit were keyless in vanilla.</item>
/// <item>Update (<c>mainmenu-confirmaction</c>, vanilla's dialogBase code): <c>status</c> stays a GuiElementDynamicText (vanilla calls
/// SetNewText from its download callbacks), in the theme face; Cancel was keyless.</item>
/// </list>
/// Click handlers are vanilla's own methods bound to the screen; nothing here reads or stores a credential.
/// </summary>
internal static class LoginScreenBuilder
{
    public const string LoginCode = "mainmenu-login";
    public const string UpdateCode = "mainmenu-confirmaction";

    /// <summary>Vanilla's element keys read back by GuiScreenLogin / GuiScreenGetUpdate.</summary>
    public const string EmailKey = "email";
    public const string PasswordKey = "password";
    public const string TotpKey = "totpcode";
    public const string LoginKey = "login";
    public const string StatusKey = "status";

    private const string KeyPrefix = "betteruix-account-";

    /// <summary>Vanilla's login handlers bound to the screen.</summary>
    public sealed record LoginHandlers(ActionConsumable Login, ActionConsumable ForgotPassword, ActionConsumable Quit);

    private static float WindowWidth(ScreenManager manager) => manager.GamePlatform.WindowSize.Width / MainMenuUi.GuiScale;

    /// <summary>
    /// The login composer (vanilla's compose(): the e-mail / password form, or the TOTP code form when <paramref name="totp"/>). The
    /// caller applies vanilla's own post-compose steps (password masking, e-mail prefill) exactly as vanilla does.
    /// </summary>
    public static GuiComposer BuildLogin(ScreenManager manager, UixTheme theme, LoginHandlers handlers, bool totp)
    {
        ICoreClientAPI api = manager.api;
        float cardWidth = UixModalLayout.Width(UixLoginScreenLayout.CardWidth, WindowWidth(manager));
        float inner = Math.Max(0f, cardWidth - 2f * UixLoginScreenLayout.Padding);

        string title = Lang.Get("Please enter your game account credentials");
        string forgotText = Lang.Get("Forgot Password?");
        string loginText = Lang.Get("Login");
        string quitText = Lang.Get("Quit");
        UixFontWeight heading = theme.Typography.HeadingWeight;
        float titleHeight = (float)UixLabel.Measure(title, UixTextSize.Lg, heading, inner, theme).Height;
        float labelHeight = (float)UixLabel.LineHeight(UixTextSize.Base, null, theme);
        float buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        UixLoginScreenRects r = UixLoginScreenLayout.Login(totp, titleHeight, labelHeight,
            (float)UixButton.MeasureWidth(forgotText, null, UixButtonSize.Sm, theme), UixButtonStyles.Metrics(UixButtonSize.Sm, theme).Height,
            buttonHeight, (float)UixButton.MeasureWidth(quitText, null, UixButtonSize.Md, theme),
            (float)UixButton.MeasureWidth(loginText, null, UixButtonSize.Md, theme), cardWidth);

        // Vanilla's form box is centred horizontally at y 160 (under vanilla's title logo); ours is the card at the same place.
        ElementBounds card = ElementBounds.Fixed(EnumDialogArea.CenterFixed, 0, UixLoginScreenLayout.Top, r.Width, r.Height);
        GuiComposer composer = ScreenManager.GuiComposers.Create(LoginCode, ElementBounds.Fill)
            .BeginChildElements(card);
        var watcher = new MenuScreenWatcher(api);
        composer.AddInteractiveElement(watcher, KeyPrefix + "watcher");
        composer.AddInteractiveElement(new MenuCardBackdrop(api, ElementBounds.Fixed(0, 0, r.Width, r.Height)), KeyPrefix + "card");
        composer.AddInteractiveElement(new UixLabel(api, title, Fixed(r.Title), UixTextSize.Lg, heading), KeyPrefix + "title");
        if (!totp)
        {
            AddLabel(composer, api, Lang.Get("E-Mail"), r.EmailLabel, "email-label");
            AddField(composer, api, r.Email, EmailKey);
            AddLabel(composer, api, Lang.Get("Password"), r.PasswordLabel, "password-label");
            AddField(composer, api, r.Password, PasswordKey);
            composer.AddInteractiveElement(new UixTextButton(api, forgotText, handlers.ForgotPassword, Fixed(r.Forgot), UixButtonVariant.Ghost,
                UixButtonSize.Sm), KeyPrefix + "forgot");
        }
        else
        {
            AddLabel(composer, api, Lang.Get("TOTP Code"), r.TotpLabel, "totp-label");
            AddField(composer, api, r.Totp, TotpKey);
        }

        // Vanilla adds Login before Quit (tab order); the footer places Quit left, Login right.
        UixRect login = r.Footer.Right[0];
        UixRect quit = r.Footer.Left;
        composer.AddInteractiveElement(new UixTextButton(api, loginText, handlers.Login,
            ElementBounds.Fixed(login.X, r.FooterTop + login.Y, login.Width, login.Height), UixButtonVariant.Primary, UixButtonSize.Md), LoginKey);
        composer.AddInteractiveElement(new UixTextButton(api, quitText, handlers.Quit,
            ElementBounds.Fixed(quit.X, r.FooterTop + quit.Y, quit.Width, quit.Height), UixButtonVariant.Outline, UixButtonSize.Md), KeyPrefix + "quit");

        // Vanilla: AddRichtext(string.Empty, CairoFont.WhiteSmallishText(), ..., "status"); its later SetNewText calls are restyled.
        CairoFont statusFont = LoginStatusText.Font(theme, UixFormStyles.LabelMutedClass);
        composer.AddInteractiveElement(new LoginStatusText(api, VtmlUtil.Richtextify(api, string.Empty, statusFont, null), Fixed(r.Status),
            IsConnectingText), StatusKey);
        composer.EndChildElements();
        composer.Compose();
        watcher.Composer = composer;
        return composer;
    }

    /// <summary>
    /// The update download composer (vanilla's Compose(): "Download in progress", the status text, Cancel). Vanilla composes with
    /// <c>dialogBase</c> right of the hidden sidebar; ours is the card centred in the window.
    /// </summary>
    public static GuiComposer BuildUpdate(ScreenManager manager, UixTheme theme, ActionConsumable cancel)
    {
        ICoreClientAPI api = manager.api;
        float cardWidth = UixModalLayout.Width(UixLoginScreenLayout.CardWidth, WindowWidth(manager));
        float inner = Math.Max(0f, cardWidth - 2f * UixLoginScreenLayout.Padding);
        string title = Lang.Get("Download in progress");
        string cancelText = Lang.Get("Cancel");
        UixFontWeight heading = theme.Typography.HeadingWeight;
        UixUpdateScreenRects r = UixLoginScreenLayout.Update((float)UixLabel.Measure(title, UixTextSize.Lg, heading, inner, theme).Height,
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, (float)UixButton.MeasureWidth(cancelText, null, UixButtonSize.Md, theme),
            cardWidth);

        // Vanilla's literal (not a lang key) for the first status line, kept as is.
        CairoFont statusFont = MainMenuUi.Font(theme.Typography.Sizes.Get(UixTextSize.Base), theme.Typography.BodyWeight,
            UixFormStyles.MutedTextColor(theme));
        ElementBounds card = ElementBounds.Fixed(EnumDialogArea.CenterMiddle, 0, 0, r.Width, r.Height);
        UixRect button = r.Footer.Right[0];
        GuiComposer composer = ScreenManager.GuiComposers.Create(UpdateCode, ElementBounds.Fill)
            .BeginChildElements(card);
        var watcher = new MenuScreenWatcher(api);
        composer.AddInteractiveElement(watcher, KeyPrefix + "watcher");
        composer.AddInteractiveElement(new MenuCardBackdrop(api, ElementBounds.Fixed(0, 0, r.Width, r.Height)), KeyPrefix + "card");
        composer.AddInteractiveElement(new UixLabel(api, title, Fixed(r.Title), UixTextSize.Lg, heading), KeyPrefix + "title");
        composer.AddDynamicText("Downloading releases meta information...", statusFont, Fixed(r.Status), StatusKey);
        composer.AddInteractiveElement(new UixTextButton(api, cancelText, cancel,
            ElementBounds.Fixed(button.X, r.FooterTop + button.Y, button.Width, button.Height), UixButtonVariant.Outline, UixButtonSize.Md),
            KeyPrefix + "cancel");
        composer.EndChildElements();
        composer.Compose();
        watcher.Composer = composer;
        return composer;
    }

    /// <summary>Vanilla's two progress texts of the login status line ("Connecting..." / "Connecting..", blinking).</summary>
    private static bool IsConnectingText(string text)
        => text == Lang.Get("Connecting...").Trim() || text == Lang.Get("Connecting..").Trim();

    private static void AddLabel(GuiComposer composer, ICoreClientAPI api, string text, UixRect rect, string key)
        => composer.AddInteractiveElement(new UixLabel(api, text, Fixed(rect), UixTextSize.Base, wrap: false), KeyPrefix + key);

    /// <summary>A themed field whose editor carries vanilla's key (vanilla's GetTextInput(key) reads the editor; the field is the chrome).</summary>
    private static void AddField(GuiComposer composer, ICoreClientAPI api, UixRect rect, string vanillaKey)
    {
        var field = new UixTextInput(api, Fixed(rect));
        composer.AddInteractiveElement(field.Editor, vanillaKey);
        composer.AddInteractiveElement(field, KeyPrefix + vanillaKey + "-field");
    }

    private static ElementBounds Fixed(UixRect r) => ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);
}
