using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// The main menu's sidebar composer (<see cref="UixVanillaUiConfig.ReplaceMainMenu"/>, screen layout 2026-12-05). A POSTFIX on
/// <see cref="GuiCompositeMainMenuLeft.Compose"/> lets vanilla build everything (background, particles, its composer, its logo),
/// then rebuilds only the sidebar composer <c>compositemainmenu</c> WITHOUT vanilla's panel (no shaded sidebar background, no oak
/// plank, no tree): the children still hang off vanilla's own <c>sidebarBounds</c>, so <c>Width</c> (the right screens' offset and
/// BetterMods' 303 px sidebar maths) is unchanged. It holds (<see cref="UixMainMenuScreenLayout"/>) the menu buttons as floating
/// ornate buttons in the left column (<see cref="MainMenuOrnateButton"/>, real
/// <see cref="GuiElementTextButton"/>s under vanilla's keys): Worlds (key <c>singleplayer</c>, opens the Singleplayer screen, whose
/// <see cref="WorldsTabsPatch"/> tab strip reaches Multiplayer; without the tab strip: Singleplayer + Multiplayer), Your Game
/// Server (if any), Settings, Mods, Quit; the edge-to-edge bottom bar (<see cref="MainMenuBarElement"/>) with vanilla's login text
/// / logout links inline on its left (<c>mainmenu.footer</c> colour, vanilla's handlers); vanilla's new-version link with its
/// handler. No Credits button. The logo, the credits and the greeting box are the home screen's (<see cref="MainMenuHomePatch"/>,
/// patched together with this class).
/// <para>
/// A PREFIX + FINALIZER on <c>GuiCompositeMainMenuLeft.Render</c> hide vanilla's big title logo (drawn right of the sidebar,
/// behind the right screens) while the menu shows, by handing vanilla a blank texture for that one call; screens without the menu
/// keep vanilla's logo unless they are restyled loading screens (they show no logo). A PREFIX replaces <see cref="GuiCompositeMainMenuLeft.updateButtonActiveFlag"/> with
/// a null-safe version (<c>multiplayer</c> marks the Worlds button). The prefix alone is not enough: a Harmony replacement compiled
/// before this patch (BetterMods' postfix on <c>GuiScreenMainRight.OnScreenLoaded</c>, applied by its startup hook first) can carry
/// vanilla's body inlined, so every key vanilla reads (<see cref="UixMainMenuLayout.VanillaRequiredButtonKeys"/>) exists in the
/// rebuilt composer, the absent ones as hidden, disabled placeholders. A failed rebuild logs once and composes vanilla's sidebar
/// again.
/// </para>
/// <para>
/// The composer is laid out for one window size / GUI scale / theme; the Render prefix rebuilds it whenever any of them changed
/// (window resize, maximize / restore, GUI scale, theme switch: vanilla itself only ReComposes the same fixed bounds, see
/// <see cref="EnsureCurrentLayout"/>). A PREFIX on <see cref="GuiScreen.OnMouseDown"/> hands a press on a menu button to the
/// button before vanilla's invisible home-click zone (the centred buttons may sit in it).
/// </para>
/// </summary>
internal static class MainMenuLeftPatch
{
    public const string Name = "main menu sidebar and logo";

    /// <summary>Vanilla's sidebar composer name (other code looks it up through <c>ScreenManager.mainMenuComposer</c>).</summary>
    public const string ComposerName = "compositemainmenu";

    /// <summary>Every button key vanilla or this patch may add (<see cref="FlagPrefix"/> walks them all).</summary>
    private static readonly string[] ButtonKeys = { "singleplayer", "multiplayer", "gameserver", "settings", "mods", "credits", "quit" };

    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, ScreenManager>? screenManagerRef;
    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, ElementBounds>? sidebarBoundsRef;
    private static AccessTools.FieldRef<GuiCompositeMainMenuLeft, LoadedTexture>? logoTextureRef;
    private static AccessTools.FieldRef<ScreenManager, GuiComposer>? mainMenuComposerRef;
    private static MethodInfo? clickLink, updateGame, openSettings, openMods, openGameServer;
    private static ConstructorInfo? newVersionCtor;
    private static FieldInfo? newVersionOnClicked;
    private static FieldInfo? newVersionVisible, newVersionNumber, newVersionOffsetY;
    private static MethodInfo? newVersionActivate;
    private static LoadedTexture? blankLogo;
    private static bool composing;
    private static bool failed;
    private static bool loggedClickFailure;

    private static WeakReference<GuiElementRichtext>? loginTextRef;

    /// <summary>The window size, GUI scale and theme the live sidebar composer was laid out for (see <see cref="EnsureCurrentLayout"/>).</summary>
    private static (int Width, int Height, float Scale, UixTheme? Theme) composedFor;

    /// <summary>Keys of the real (visible) menu buttons of the live composer.</summary>
    private static string[] liveButtonKeys = Array.Empty<string>();

    /// <summary>The key of vanilla's last <c>updateButtonActiveFlag</c> call: re-applied after a relayout.</summary>
    private static string? lastActiveKey;

    /// <summary>One Worlds button (the tab strip is in place) or vanilla's Singleplayer + Multiplayer pair.</summary>
    public static bool UseWorldsButton { get; set; }

    /// <summary>True while the rebuilt sidebar is showing (the home screen patches act only then).</summary>
    public static bool IsLive { get; private set; }

    /// <summary>Vanilla's sidebar width (screen pixels) at the last compose.</summary>
    public static float SidebarWidth { get; private set; }

    /// <summary>The number of menu buttons at the last compose.</summary>
    public static int ButtonCount { get; private set; }

    /// <summary>The menu buttons' unscaled height.</summary>
    public static float ButtonHeight => UixOrnateButtonStyles.Metrics(UixMainMenuStyles.ButtonSize).Height;

    /// <summary>Right edge (screen pixels) of the account text in the bar, or 0: the quote stays right of it.</summary>
    public static float AccountRight
        => loginTextRef is not null && loginTextRef.TryGetTarget(out GuiElementRichtext? text)
            ? (float)(text.Bounds.renderX + text.MaxLineWidth)
            : 0f;

    /// <summary>
    /// True when (<paramref name="x"/>, <paramref name="y"/>) (screen pixels) lies on the live account text (vanilla's
    /// <c>logintext</c> rich text with the Account Settings / Logout links: inside its box and left of its longest line's end); the
    /// bar lets such a press through to it (<see cref="MainMenuBarElement.OnMouseDownOnElement"/>).
    /// </summary>
    public static bool IsOverAccountText(int x, int y)
        => loginTextRef is not null && loginTextRef.TryGetTarget(out GuiElementRichtext? text) && text.IsPositionInside(x, y)
            && x <= text.Bounds.absX + text.MaxLineWidth;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type left = typeof(GuiCompositeMainMenuLeft);
        MethodInfo? compose = AccessTools.DeclaredMethod(left, nameof(GuiCompositeMainMenuLeft.Compose), Type.EmptyTypes);
        MethodInfo? flag = AccessTools.DeclaredMethod(left, nameof(GuiCompositeMainMenuLeft.updateButtonActiveFlag), new[] { typeof(string) });
        MethodInfo? render = AccessTools.DeclaredMethod(left, "Render", new[] { typeof(float), typeof(long), typeof(bool), typeof(bool) });
        FieldInfo? sm = AccessTools.Field(left, "screenManager");
        FieldInfo? sidebar = AccessTools.Field(left, "sidebarBounds");
        FieldInfo? logo = AccessTools.Field(left, "logoTexture");
        FieldInfo? menuComposer = AccessTools.Field(typeof(ScreenManager), "mainMenuComposer");
        clickLink = AccessTools.DeclaredMethod(left, "didClickLink");
        updateGame = AccessTools.DeclaredMethod(left, "onUpdateGame");
        openSettings = AccessTools.DeclaredMethod(left, "OnSettings");
        openMods = AccessTools.DeclaredMethod(left, "OnMods");
        openGameServer = AccessTools.DeclaredMethod(left, "OnGameServer");
        Type? newVersion = AccessTools.TypeByName("Vintagestory.API.Client.GuiElementNewVersionText");
        newVersionCtor = newVersion is null ? null
            : AccessTools.DeclaredConstructor(newVersion, new[] { typeof(ICoreClientAPI), typeof(CairoFont), typeof(ElementBounds) });
        newVersionOnClicked = newVersion is null ? null : AccessTools.Field(newVersion, "OnClicked");
        // Optional (a relayout carries an already shown new-version banner over; missing members only lose that).
        newVersionVisible = newVersion is null ? null : AccessTools.Field(newVersion, "visible");
        newVersionNumber = newVersion is null ? null : AccessTools.Field(newVersion, "versionnumber");
        newVersionOffsetY = newVersion is null ? null : AccessTools.Field(newVersion, "offsetY");
        newVersionActivate = newVersion is null ? null : AccessTools.DeclaredMethod(newVersion, "Activate", new[] { typeof(string) });
        MethodInfo? screenMouseDown = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseDown), new[] { typeof(MouseEvent) });

        string? missing = compose is null ? "GuiCompositeMainMenuLeft.Compose"
            : flag is null ? "GuiCompositeMainMenuLeft.updateButtonActiveFlag"
            : render is null ? "GuiCompositeMainMenuLeft.Render(float, long, bool, bool)"
            : sm?.FieldType != typeof(ScreenManager) ? "GuiCompositeMainMenuLeft.screenManager"
            : sidebar?.FieldType != typeof(ElementBounds) ? "GuiCompositeMainMenuLeft.sidebarBounds"
            : logo?.FieldType != typeof(LoadedTexture) ? "GuiCompositeMainMenuLeft.logoTexture"
            : menuComposer?.FieldType != typeof(GuiComposer) ? "ScreenManager.mainMenuComposer"
            : !IsButtonHandler(openSettings) ? "GuiCompositeMainMenuLeft.OnSettings"
            : !IsButtonHandler(openMods) ? "GuiCompositeMainMenuLeft.OnMods"
            : !IsButtonHandler(openGameServer) ? "GuiCompositeMainMenuLeft.OnGameServer"
            : clickLink is null || updateGame is null ? "GuiCompositeMainMenuLeft.didClickLink / onUpdateGame"
            : newVersionCtor is null || newVersionOnClicked?.FieldType != typeof(Action<string>) ? "GuiElementNewVersionText"
            : screenMouseDown is null ? "GuiScreen.OnMouseDown(MouseEvent)"
            : MainMenuHomePatch.Resolve();
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla sidebar.", Name, missing);
            return null;
        }

        screenManagerRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, ScreenManager>(sm!);
        sidebarBoundsRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, ElementBounds>(sidebar!);
        logoTextureRef = AccessTools.FieldRefAccess<GuiCompositeMainMenuLeft, LoadedTexture>(logo!);
        mainMenuComposerRef = AccessTools.FieldRefAccess<ScreenManager, GuiComposer>(menuComposer!);
        failed = false;

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(compose, postfix: new HarmonyMethod(typeof(MainMenuLeftPatch), nameof(ComposePostfix)));
            patched.Add(compose!);
            harmony.Patch(flag, prefix: new HarmonyMethod(typeof(MainMenuLeftPatch), nameof(FlagPrefix)));
            patched.Add(flag!);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(MainMenuLeftPatch), nameof(RenderPrefix)),
                finalizer: new HarmonyMethod(typeof(MainMenuLeftPatch), nameof(RenderFinalizer)));
            patched.Add(render!);
            MainMenuHomePatch.Patch(harmony, patched);
            // Last (nothing after it can fail, so the catch below never unpatches this shared method, which the Worlds tab strip
            // patches too): a click on a menu button reaches the button before vanilla's invisible home-click zone.
            harmony.Patch(screenMouseDown, prefix: new HarmonyMethod(typeof(MainMenuLeftPatch), nameof(ButtonsFirstPrefix)));
            patched.Add(screenMouseDown!);
        }
        catch
        {
            // Only this piece's own patch methods: the other menu pieces' patches of the same id on GuiScreen.OnMouseDown /
            // ScreenManager stay (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(MainMenuLeftPatch));
            VanillaUiPatching.RollBack(harmony, patched, typeof(MainMenuHomePatch));
            throw;
        }
        return patched;
    }

    public static void Reset()
    {
        composing = false;
        failed = false;
        IsLive = false;
        loginTextRef = null;
        composedFor = default;
        liveButtonKeys = Array.Empty<string>();
        lastActiveKey = null;
        loggedClickFailure = false;
        blankLogo?.Dispose();
        blankLogo = null;
        MainMenuHomePatch.Reset();
        MainMenuLogo.Reset();
        MainMenuHomeReturn.Reset();
    }

    private static bool IsButtonHandler(MethodInfo? method)
        => method is not null && method.GetParameters().Length == 0 && method.ReturnType == typeof(bool);

    private static void ComposePostfix(GuiCompositeMainMenuLeft __instance)
    {
        if (composing || screenManagerRef is null)
        {
            return;
        }
        ScreenManager manager = screenManagerRef(__instance);
        MainMenuHost.Remember(manager);
        // A new sidebar = vanilla's initMainMenu (StartMainMenu): the settings the menu is built with (quick return home).
        MainMenuHomeReturn.RecordBuild(__instance);
        if (!failed)
        {
            Rebuild(__instance, manager, refreshTheme: true, relayout: false);
        }
    }

    /// <summary>
    /// ROOT-CAUSE FIX (resize 2026-12-06). The sidebar composer's children are laid out once, in screen pixels for the window size
    /// and GUI scale of that compose (<see cref="UixMainMenuScreenLayout.Compute"/> baked into <c>ElementBounds.Fixed</c>). Vanilla
    /// calls <see cref="GuiCompositeMainMenuLeft.Compose"/> only from <c>ScreenManager.initMainMenu</c>; a window resize / maximize
    /// only makes <c>GuiComposer.PostRender</c> ReCompose the SAME composer (window bounds changed), and a GUI-scale change only
    /// marks it for ReCompose (<c>GuiComposerManager.MarkAllDialogsForRecompose</c>): both re-evaluate the stale fixed numbers, so
    /// the bar and the buttons stayed where the first layout put them. Here, once per frame (sidebar Render, before the screen and
    /// the composer draw), the composer is rebuilt from a fresh layout whenever the window size, the GUI scale or the theme differs
    /// from the one it was laid out for. Never throws; a failure falls back to the vanilla sidebar like a failed compose.
    /// </summary>
    private static void EnsureCurrentLayout(GuiCompositeMainMenuLeft left)
    {
        if (!IsLive || composing || failed || screenManagerRef is null)
        {
            return;
        }
        try
        {
            ScreenManager manager = screenManagerRef(left);
            if (manager?.GamePlatform is null)
            {
                return;
            }
            var key = CurrentLayoutKey(manager);
            // A minimised window reports 0 x 0: keep the last layout until it has a size again.
            if (key == composedFor || key.Width <= 0 || key.Height <= 0)
            {
                return;
            }
            Rebuild(left, manager, refreshTheme: false, relayout: true);
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: checking the window size failed: {1}", Name, ex.Message);
        }
    }

    private static (int Width, int Height, float Scale, UixTheme? Theme) CurrentLayoutKey(ScreenManager manager)
        => (manager.GamePlatform.WindowSize.Width, manager.GamePlatform.WindowSize.Height, MainMenuUi.GuiScale, MainMenuHost.Theme);

    /// <summary>Builds our sidebar composer (after vanilla's compose, or again for a new window size / scale / theme).</summary>
    private static void Rebuild(GuiCompositeMainMenuLeft left, ScreenManager manager, bool refreshTheme, bool relayout)
    {
        composing = true;
        try
        {
            if (refreshTheme)
            {
                MainMenuHost.RefreshTheme();
            }
            string? newVersion = relayout ? ShownNewVersion(manager) : null;
            ComposeSidebar(left, manager);
            if (relayout)
            {
                RestoreNewVersion(manager, newVersion);
                if (lastActiveKey is not null && mainMenuComposerRef!(manager) is { } composer)
                {
                    MarkActive(composer, lastActiveKey);
                }
            }
        }
        catch (Exception ex)
        {
            failed = true;
            IsLive = false;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: rebuilding the sidebar failed; keeping the vanilla sidebar: {1}", Name, ex);
            try
            {
                // Vanilla's greeting / quote / version come back with the vanilla sidebar.
                MainMenuHomePatch.Reset();
                left.Compose();
            }
            catch (Exception again)
            {
                MainMenuHost.Logger.Error("[BetterUIX] {0}: vanilla sidebar compose failed too: {1}", Name, again.Message);
            }
        }
        finally
        {
            composing = false;
        }
    }

    /// <summary>The version number of the live composer's new-version banner when it is showing, else null (best effort).</summary>
    private static string? ShownNewVersion(ScreenManager manager)
    {
        try
        {
            object? element = mainMenuComposerRef?.Invoke(manager)?.GetElement("newversion");
            return element is not null && newVersionVisible?.GetValue(element) is true ? newVersionNumber?.GetValue(element) as string : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Shows the banner again (already slid in) on the rebuilt composer (best effort).</summary>
    private static void RestoreNewVersion(ScreenManager manager, string? version)
    {
        if (string.IsNullOrEmpty(version) || newVersionActivate is null)
        {
            return;
        }
        try
        {
            object? element = mainMenuComposerRef?.Invoke(manager)?.GetElement("newversion");
            if (element is null)
            {
                return;
            }
            newVersionActivate.Invoke(element, new object[] { version });
            if (newVersionOffsetY?.FieldType == typeof(double))
            {
                newVersionOffsetY.SetValue(element, 0.0);
            }
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: restoring the new-version link failed: {1}", Name, ex.Message);
        }
    }

    /// <summary>Vanilla's sidebar width (screen pixels) at the CURRENT GUI scale: its bounds are recalculated first (a GUI-scale
    /// change only marks composers for recompose, so <c>Width</c> may still hold the old scale).</summary>
    private static float CurrentSidebarWidth(GuiCompositeMainMenuLeft left)
    {
        ElementBounds? bounds = sidebarBoundsRef?.Invoke(left);
        if (bounds?.ParentBounds is not null)
        {
            bounds.MarkDirtyRecursive();
            bounds.CalcWorldBounds();
        }
        return (float)left.Width;
    }

    private static void ComposeSidebar(GuiCompositeMainMenuLeft left, ScreenManager manager)
    {
        ICoreClientAPI api = manager.api;
        float scale = MainMenuUi.GuiScale;
        float sidebarWidth = CurrentSidebarWidth(left);
        CairoFont loginFont = MainMenuUi.Font(LoginFontSize, MainMenuUi.Theme.Typography.BodyWeight); // theme face (TY-04)
        loginFont.Color = UixStyleRegistry.Resolve(UixMainMenuStyles.FooterClass, MainMenuHost.Theme).Normal.TextColor.ToDoubles();
        // Vanilla's new-version banner keeps its place at the top (it slides in over the logo when an update exists). Vanilla-locked
        // literals (unscaled, STYLE-GUIDE 7.1): logo width - 11, height 60, padding 5, as GuiCompositeMainMenuLeft composes its
        // GuiElementNewVersionText.
        ElementBounds newVersionBounds = ElementBounds.Fixed(0.0, 0.0,
            ElementStdBounds.mainMenuUnscaledLogoSize + 2 * ElementStdBounds.mainMenuUnscaledLogoHorPadding - 11, 60.0).WithFixedPadding(5.0);
        // One line in the bar: vanilla's line break between "Logged in as" and the links becomes a separator.
        string loginText = InlineBreaks.Replace(Lang.Get("mainmenu-loggedin", ClientSettings.PlayerName), Separator);
        if (manager.ClientIsOffline)
        {
            loginText = loginText + Separator + Lang.Get("mainmenu-offline");
        }

        var buttons = new List<(string Key, string Text, ActionConsumable OnClick)>();
        if (UseWorldsButton)
        {
            buttons.Add(("singleplayer", MainMenuHost.Text("betteruix:mainmenu-worlds", "Worlds"), left.OnSingleplayer));
        }
        else
        {
            buttons.Add(("singleplayer", Lang.Get("mainmenu-sp"), left.OnSingleplayer));
            buttons.Add(("multiplayer", Lang.Get("mainmenu-mp"), left.OnMultiplayer));
        }
        if (ClientSettings.HasGameServer)
        {
            buttons.Add(("gameserver", Lang.Get("mainmenu-gameserver"), Handler(left, openGameServer!)));
        }
        buttons.Add(("settings", Lang.Get("mainmenu-settings"), Handler(left, openSettings!)));
        buttons.Add(("mods", MainMenuHost.Text("betteruix:mainmenu-mods", "Mods"), Handler(left, openMods!)));
        buttons.Add(("quit", Lang.Get("mainmenu-quit"), left.OnQuit));

        float buttonHeight = ButtonHeight;
        UixMainMenuScreen layout = UixMainMenuScreenLayout.Compute(manager.GamePlatform.WindowSize.Width, manager.GamePlatform.WindowSize.Height,
            scale, sidebarWidth, buttons.Count, buttonHeight, MainMenuLogo.Aspect(MainMenuHost.Logger));

        // No AddShadedDialogBG / tree / plank: the buttons float on the menu background. The children still hang off vanilla's
        // sidebarBounds (its Width is what the right screens and BetterMods read); the bar spans the whole window from there.
        ElementBounds sidebarBounds = sidebarBoundsRef!(left);
        GuiComposer composer = ScreenManager.GuiComposers.Create(ComposerName, ElementBounds.Fill)
            .BeginChildElements(sidebarBounds)
            .AddInteractiveElement(new MainMenuBarElement(api, Fixed(layout.Bar, scale)), "betteruix-bar");
        for (int i = 0; i < buttons.Count; i++)
        {
            (string key, string text, ActionConsumable onClick) = buttons[i];
            composer.AddInteractiveElement(new MainMenuOrnateButton(api, text, onClick, Fixed(layout.Buttons[i], scale)), key);
        }
        // Vanilla's updateButtonActiveFlag reads multiplayer / credits (and the rest) without a null check, and our prefix on it
        // is bypassed where a Harmony replacement compiled earlier inlined vanilla's body (BetterMods' OnScreenLoaded postfix,
        // crash 2026-12-05). Every key it reads therefore exists: hidden, disabled placeholders after the real buttons.
        var present = new List<string>(buttons.Count);
        foreach ((string key, _, _) in buttons)
        {
            present.Add(key);
        }
        CairoFont placeholderFont = MainMenuUi.Font(MainMenuUi.DetailFontSize, MainMenuUi.Theme.Typography.BodyWeight); // never drawn (hidden)
        foreach (string key in UixMainMenuLayout.MissingVanillaButtonKeys(present))
        {
            composer.AddButton(key, NoAction, Fixed(layout.Buttons.Length > 0 ? layout.Buttons[0] : layout.Bar, scale), placeholderFont,
                EnumButtonStyle.None, key);
            GuiElementTextButton placeholder = composer.GetButton(key);
            placeholder.Visible = false;
            placeholder.Enabled = false;
            placeholder.PlaySound = false;
        }
        var newVersionText = (GuiElement)newVersionCtor!.Invoke(new object[] { api, NewVersionFont(), newVersionBounds });
        newVersionOnClicked!.SetValue(newVersionText, (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), left, updateGame!));
        composer
            .AddRichtext(loginText, loginFont, Fixed(AccountRect(layout.Bar, scale), scale),
                (Action<LinkTextComponent>)Delegate.CreateDelegate(typeof(Action<LinkTextComponent>), left, clickLink!), "logintext")
            .AddInteractiveElement(newVersionText, "newversion")
            .EndChildElements()
            .Compose();
        mainMenuComposerRef!(manager) = composer;
        SidebarWidth = (float)left.Width;
        ButtonCount = buttons.Count;
        liveButtonKeys = present.ToArray();
        loginTextRef = composer.GetRichtext("logintext") is { } login ? new WeakReference<GuiElementRichtext>(login) : null;
        composedFor = CurrentLayoutKey(manager);
        IsLive = true;
    }

    /// <summary>Unscaled font size of the account text in the bar (playground <c>MAIN_MENU_SCREEN.barFontSize</c>, PG-01).</summary>
    private const float LoginFontSize = UixMainMenuScreenLayout.BarFontSize;

    /// <summary>Line height multiplier of vanilla's login VTML (<c>lineHeight="1.15"</c>; <c>MAIN_MENU_SCREEN.barAccountLineHeight</c>).</summary>
    private const float LoginLineHeight = UixMainMenuScreenLayout.BarAccountLineHeight;

    private const string Separator = "&nbsp;&nbsp;\u00B7&nbsp;&nbsp;";

    private static readonly System.Text.RegularExpressions.Regex InlineBreaks =
        new(@"<br\s*/?>|\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>The account text's box: the bar's left half, inset by the bar padding, the line centred vertically.</summary>
    private static UixRect AccountRect(UixRect bar, float scale)
    {
        float pad = UixMainMenuScreenLayout.BarPadding * scale;
        float line = LoginFontSize * LoginLineHeight * scale;
        float top = bar.Y + Math.Max(0f, (bar.Height - line) / 2f);
        return new UixRect(bar.X + pad, top, Math.Max(0f, bar.Width / 2f - pad), Math.Max(0f, bar.Bottom - top));
    }

    /// <summary>
    /// Unscaled fixed bounds for a rect in screen pixels (the sidebar bounds sit at the window's top-left): the screen's one
    /// rounded conversion (§9.4, PX-08), edges snapped to whole device px and divided by the scale, so the R13 button stack keeps
    /// its whole-pixel pitch.
    /// </summary>
    private static ElementBounds Fixed(UixRect rect, float scale)
        => UixFixedBounds.OfScreen(rect with { Width = Math.Max(0f, rect.Width), Height = Math.Max(0f, rect.Height) }, scale);

    private static bool NoAction() => false;

    private static CairoFont NewVersionFont()
        => MainMenuUi.Font(MainMenuUi.DetailFontSize, UixFontWeight.Bold).WithColor(GuiStyle.DarkBrownColor); // theme face (TY-04)

    private static ActionConsumable Handler(GuiCompositeMainMenuLeft left, MethodInfo method)
        => (ActionConsumable)Delegate.CreateDelegate(typeof(ActionConsumable), left, method);

    /// <summary>
    /// Vanilla draws its title logo right of the sidebar on every frame; while the current screen shows the menu column
    /// (<c>GuiScreen.ShowMainMenu</c>) it gets a blank texture for this call instead (our logo is on the home screen). Screens without
    /// the menu keep it, except the restyled loading screens (<see cref="LoadingScreens.LoadingScreensFeature.HidesVanillaLogo"/>: they
    /// show no logo). Decided from the CURRENT screen, not vanilla's one-frame-stale <paramref name="__2"/> (mainMenuVisible, see
    /// <see cref="UixMainMenuHome.HidesVanillaLogo"/>: after leaving a world the home screen's first frame got false and showed vanilla's
    /// logo); <paramref name="__2"/> only when the current screen cannot be read.
    /// </summary>
    private static void RenderPrefix(GuiCompositeMainMenuLeft __instance, bool __2, out LoadedTexture? __state)
    {
        __state = null;
        // Every frame, before the screen and the sidebar composer draw: re-lay out after a resize / GUI-scale / theme change.
        EnsureCurrentLayout(__instance);
        if (logoTextureRef is null)
        {
            return;
        }
        ScreenManager? manager = screenManagerRef?.Invoke(__instance);
        if (!UixMainMenuHome.HidesVanillaLogo(MainMenuHomeReturn.CurrentScreen(manager)?.ShowMainMenu, __2,
                LoadingScreens.LoadingScreensFeature.HidesVanillaLogo(manager)))
        {
            return;
        }
        try
        {
            LoadedTexture? blank = BlankLogo(__instance);
            if (blank is not null)
            {
                ref LoadedTexture current = ref logoTextureRef(__instance);
                __state = current;
                current = blank;
            }
        }
        catch (Exception ex)
        {
            __state = null;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: hiding the vanilla title logo failed: {1}", Name, ex.Message);
        }
    }

    /// <summary>Puts vanilla's logo texture back, also when vanilla's Render threw.</summary>
    private static Exception? RenderFinalizer(GuiCompositeMainMenuLeft __instance, LoadedTexture? __state, Exception? __exception)
    {
        if (__state is not null && logoTextureRef is not null)
        {
            logoTextureRef(__instance) = __state;
        }
        return __exception;
    }

    /// <summary>A fully transparent 2 x 2 texture (made once per activation).</summary>
    private static LoadedTexture? BlankLogo(GuiCompositeMainMenuLeft left)
    {
        if (blankLogo is not null || screenManagerRef is null)
        {
            return blankLogo;
        }
        ICoreClientAPI api = screenManagerRef(left).api;
        using var surface = new ImageSurface(Format.Argb32, 2, 2);
        var texture = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        blankLogo = texture;
        return blankLogo;
    }

    /// <summary>Null-safe replacement of vanilla's flag update; <c>multiplayer</c> marks the Worlds button when there is no MP button.</summary>
    private static bool FlagPrefix(GuiCompositeMainMenuLeft __instance, string __0)
    {
        try
        {
            GuiComposer? composer = screenManagerRef is null || mainMenuComposerRef is null ? null : mainMenuComposerRef(screenManagerRef(__instance));
            if (composer is null)
            {
                return true;
            }
            lastActiveKey = __0;
            MarkActive(composer, __0);
            return false;
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: button highlight failed: {1}", Name, ex.Message);
            return false;
        }
    }

    /// <summary>Marks the button of <paramref name="flag"/> (vanilla's updateButtonActiveFlag key) and unmarks the others.</summary>
    private static void MarkActive(GuiComposer composer, string? flag)
    {
        // A hidden placeholder (see ComposeSidebar) does not count: then the Worlds button stands for Multiplayer.
        string? key = flag == "multiplayer" && composer.GetElement("multiplayer") is not GuiElementTextButton { Visible: true }
            ? "singleplayer" : flag;
        foreach (string button in ButtonKeys)
        {
            (composer.GetElement(button) as GuiElementTextButton)?.SetActive(button == key);
        }
    }

    /// <summary>
    /// PREFIX on <see cref="GuiScreen.OnMouseDown"/> (the caller of the sidebar's OnMouseDown, so no inlined copy can bypass it):
    /// the buttons are centred in the window and may sit in vanilla's invisible top-left home-click zone, which
    /// <c>GuiCompositeMainMenuLeft.OnMouseDown</c> checks BEFORE its composer. A press on a visible, enabled menu button of the
    /// live sidebar therefore goes to the sidebar composer first (exactly what vanilla does outside the zone) and the original is
    /// skipped; every other press runs vanilla. Exceptions are contained (logged once, vanilla runs).
    /// </summary>
    private static bool ButtonsFirstPrefix(GuiScreen __instance, MouseEvent __0)
    {
        if (!IsLive || failed || __0 is null || __0.Handled || mainMenuComposerRef is null || __instance is null || !__instance.ShowMainMenu)
        {
            return true;
        }
        try
        {
            GuiComposer? composer = mainMenuComposerRef(__instance.ScreenManager);
            if (composer is null || !composer.Enabled)
            {
                return true;
            }
            foreach (string key in liveButtonKeys)
            {
                if (composer.GetElement(key) is GuiElementTextButton { Visible: true, Enabled: true } button && button.IsPositionInside(__0.X, __0.Y))
                {
                    composer.OnMouseDown(__0);
                    __0.Handled = true;
                    return false;
                }
            }
        }
        catch (Exception ex)
        {
            if (!loggedClickFailure)
            {
                loggedClickFailure = true;
                MainMenuHost.Logger.Warning("[BetterUIX] {0}: routing a click to a menu button failed; vanilla handles it: {1}", Name, ex);
            }
        }
        return true;
    }
}
