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
/// Composes the account screens (<see cref="UixLoginScreenLayout"/>) under vanilla's composer codes, full window: the backdrop (login
/// background art at the home logo's rect, <see cref="MenuCardBackdrop"/>) and card, then the card's content. The login card sits at the
/// art's lower left (<see cref="LoginCardBounds"/>), the update card centred (aligned bounds); both are recalculated by
/// vanilla's recompose after a window resize or a GUI-scale change, so nothing is rebuilt and typed text survives. The buttons are the
/// home screen's ornate menu buttons (<see cref="MainMenuOrnateButton"/>). Every element vanilla reads back keeps its key and a castable
/// type:
/// <list type="bullet">
/// <item>Login (<c>mainmenu-login</c>): <c>email</c>, <c>password</c>, <c>totpcode</c> are the editors of <see cref="UixTextInput"/>
/// fields (<see cref="UixTextEditor"/> : GuiElementTextInput; vanilla's GetTextInput / GetText / HideCharacters / SetValue work on them
/// unchanged), <c>login</c> is a <see cref="MainMenuOrnateButton"/> (GuiElementTextButton: vanilla toggles its Enabled), <c>status</c> a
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
        UixFontWeight heading = theme.Typography.HeadingWeight;
        float titleHeight = (float)UixLabel.Measure(title, UixTextSize.Lg, heading, inner, theme).Height;
        float labelHeight = (float)UixLabel.LineHeight(UixTextSize.Base, null, theme);
        UixLoginScreenRects r = UixLoginScreenLayout.Login(totp, titleHeight, labelHeight, MainMenuLeftPatch.ButtonHeight, cardWidth,
            MainMenuOrnateButton.RequiredWidth(Lang.Get("Forgot Password?")), MainMenuOrnateButton.RequiredWidth(Lang.Get("Quit")));

        // Left of the background's tree, a little below the window's vertical centre (under the image's title band); placed again on
        // every bounds recalculation (resize, GUI scale), see LoginCardBounds.
        var card = new LoginCardBounds(r.Width, r.Height);
        GuiComposer composer = ScreenManager.GuiComposers.Create(LoginCode, ElementBounds.Fill)
            .BeginChildElements(card);
        var watcher = new MenuScreenWatcher(api);
        composer.AddInteractiveElement(watcher, KeyPrefix + "watcher");
        var backdrop = new MenuCardBackdrop(api, ElementBounds.Fixed(0, 0, r.Width, r.Height));
        composer.AddInteractiveElement(backdrop, KeyPrefix + "card");
        composer.AddInteractiveElement(new UixLabel(api, title, Fixed(r.Title), UixTextSize.Lg, heading), KeyPrefix + "title");
        if (!totp)
        {
            AddLabel(composer, api, Lang.Get("E-Mail"), r.EmailLabel, "email-label");
            AddField(composer, api, r.Email, EmailKey);
            AddLabel(composer, api, Lang.Get("Password"), r.PasswordLabel, "password-label");
            AddField(composer, api, r.Password, PasswordKey);
        }
        else
        {
            AddLabel(composer, api, Lang.Get("TOTP Code"), r.TotpLabel, "totp-label");
            AddField(composer, api, r.Totp, TotpKey);
        }

        // The home screen's ornate menu buttons (MainMenuOrnateButton: button.ornate.adventure, Md). Added in reading order (Login on
        // its own row, then Forgot Password? and Quit), so Tab follows the card top-down; vanilla's handlers; Login keyed for vanilla.
        composer.AddInteractiveElement(new MainMenuOrnateButton(api, Lang.Get("Login"), handlers.Login, Fixed(r.Login)), LoginKey);
        if (!totp)
        {
            composer.AddInteractiveElement(new MainMenuOrnateButton(api, Lang.Get("Forgot Password?"), handlers.ForgotPassword, Fixed(r.Forgot)),
                KeyPrefix + "forgot");
        }
        composer.AddInteractiveElement(new MainMenuOrnateButton(api, Lang.Get("Quit"), handlers.Quit, Fixed(r.Quit)), KeyPrefix + "quit");

        // Vanilla: AddRichtext(string.Empty, CairoFont.WhiteSmallishText(), ..., "status"); its later SetNewText calls are restyled. The
        // line sits below the buttons; the card grows over it only while it shows text, so nothing above it moves.
        CairoFont statusFont = LoginStatusText.Font(theme, UixFormStyles.LabelMutedClass);
        var status = new LoginStatusText(api, VtmlUtil.Richtextify(api, string.Empty, statusFont, null), Fixed(r.Status), IsConnectingText);
        composer.AddInteractiveElement(status, StatusKey);
        backdrop.ExtraHeight = () => UixLoginScreenLayout.StatusExtraHeight(status.ContentHeight);
        composer.EndChildElements();
        composer.Compose();
        watcher.Composer = composer;
        return composer;
    }

    /// <summary>
    /// The update download composer (vanilla's Compose(): "Download in progress", the status text, Cancel). Vanilla composes with
    /// <c>dialogBase</c> right of the hidden sidebar; ours is the card centred in the window over the login background.
    /// </summary>
    public static GuiComposer BuildUpdate(ScreenManager manager, UixTheme theme, ActionConsumable cancel)
    {
        ICoreClientAPI api = manager.api;
        float cardWidth = UixModalLayout.Width(UixLoginScreenLayout.CardWidth, WindowWidth(manager));
        float inner = Math.Max(0f, cardWidth - 2f * UixLoginScreenLayout.Padding);
        string title = Lang.Get("Download in progress");
        string cancelText = Lang.Get("general-cancel");
        UixFontWeight heading = theme.Typography.HeadingWeight;
        UixUpdateScreenRects r = UixLoginScreenLayout.Update((float)UixLabel.Measure(title, UixTextSize.Lg, heading, inner, theme).Height,
            MainMenuLeftPatch.ButtonHeight, cardWidth);

        // The first status line: a literal in vanilla, translated here.
        CairoFont statusFont = MainMenuUi.Font(theme.Typography.Sizes.Get(UixTextSize.Base), theme.Typography.BodyWeight,
            UixFormStyles.MutedTextColor(theme));
        ElementBounds card = ElementBounds.Fixed(EnumDialogArea.CenterMiddle, 0, 0, r.Width, r.Height);
        GuiComposer composer = ScreenManager.GuiComposers.Create(UpdateCode, ElementBounds.Fill)
            .BeginChildElements(card);
        var watcher = new MenuScreenWatcher(api);
        composer.AddInteractiveElement(watcher, KeyPrefix + "watcher");
        composer.AddInteractiveElement(new MenuCardBackdrop(api, ElementBounds.Fixed(0, 0, r.Width, r.Height)), KeyPrefix + "card");
        composer.AddInteractiveElement(new UixLabel(api, title, Fixed(r.Title), UixTextSize.Lg, heading), KeyPrefix + "title");
        composer.AddDynamicText(MainMenuUi.Text("betteruix:mainmenu-update-status", "Downloading releases meta information..."), statusFont, Fixed(r.Status), StatusKey);
        // The home screen's ornate menu button, like the login card's.
        composer.AddInteractiveElement(new MainMenuOrnateButton(api, cancelText, cancel, Fixed(r.Cancel)), KeyPrefix + "cancel");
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
