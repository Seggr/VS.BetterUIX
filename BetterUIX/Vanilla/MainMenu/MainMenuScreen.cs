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
/// The home screen part of the main menu (screen layout 2026-12-05, <see cref="UixMainMenuScreenLayout"/>), applied together with
/// <see cref="MainMenuLeftPatch"/> (all or nothing) and active only while its rebuilt sidebar is live:
/// <list type="bullet">
/// <item>PREFIX on <c>GuiScreenMainRight.Render(float, long, bool)</c>: rebuilds vanilla's <c>welcomedialog</c> composer at the
/// layout's greeting rect with the translucent <c>mainmenu.greeting</c> look (vanilla's text and links; disabled when it does not
/// fit or the player closed this exact text with its <see cref="MainMenuGreetingClose"/> button, see
/// <see cref="UixGreetingDismissal"/>) whenever the window, GUI scale, theme, text or dismissal changed; then draws the credits column
/// (<see cref="MainMenuMovieCreditsRenderer"/>, or <see cref="MainMenuCreditsRenderer"/> with <see cref="UixVanillaUiConfig.ShowMovieCredits"/> off,
/// at <see cref="MainMenuLogoRenderer.CreditsZ"/>) and over it the logo (<see cref="MainMenuLogoRenderer"/>, the whole window, at
/// <see cref="MainMenuLogoRenderer.HomeZ"/>; the title lies over the credits where they overlap, user decision 2026-12-18)
/// BEFORE vanilla's greeting, so the box, the buttons and the bar lie over both. The same two renderers also draw behind every
/// other menu screen, dimmed (<see cref="RenderLayerBehind"/>, <see cref="MainMenuHomeLayerFeature"/>, user decision 2026-12-08); the
/// greeting and the quote stay home-only. The logo is a plain draw (no element), so clicks still reach the buttons, links and
/// vanilla's home-click zone. It also hands vanilla a blank texture for its grey quote strip and its quote (the bar draws them).</item>
/// <item>POSTFIX on the same method: draws vanilla's quote centred in the free middle of the bottom bar (after the bar).</item>
/// <item>FINALIZER on the same method: puts vanilla's quote textures back, also when vanilla threw.</item>
/// <item>PREFIX + FINALIZER on <c>ScreenManager.RenderMainMenuParts</c>: while the menu shows, vanilla's version number texture is
/// swapped for a blank one for that call (<see cref="MainMenuBarElement"/> draws the version in the bar).</item>
/// </list>
/// <c>OnScreenLoaded</c> stays untouched (BetterMods patches it). Any failure logs once and leaves vanilla's drawing for the session.
/// <see cref="Reset"/> (patches removed) composes vanilla's greeting again and frees every texture.
/// </summary>
internal static class MainMenuHomePatch
{
    public const string Name = "main menu home screen";

    private static AccessTools.FieldRef<GuiScreenMainRight, LoadedTexture>? grayBgRef;
    private static AccessTools.FieldRef<GuiScreenMainRight, LoadedTexture>? quoteTextureRef;
    private static AccessTools.FieldRef<GuiScreenMainRight, string>? quoteRef;
    private static AccessTools.FieldRef<ScreenManager, LoadedTexture>? versionRef;
    private static MethodInfo? homeRender, menuParts;

    private static LoadedTexture? blank;
    private static MainMenuLogoRenderer? logo;
    private static MainMenuCreditsRenderer? credits;
    private static MainMenuMovieCreditsRenderer? movieCredits;
    private static LoadedTexture? quoteTexture;
    private static (string Text, float Scale, UixTheme? Theme, float Room) quoteKey;
    private static WeakReference<GuiScreenMainRight>? greetingScreen;
    private static GuiComposer? greetingComposer;
    private static (UixRect Rect, UixRect Close, float Scale, UixTheme? Theme, string? Text, bool Dismissed, float FontSize) greetingKey;
    private static (UixRect Bar, UixRect Logo, float Scale, UixTheme? Theme, string? Text) greetingFitKey;
    private static UixGreetingFit greetingFit;
    private static string? greetingHash;
    private static bool failed;

    /// <summary>Finds the methods and fields; null when all are there, else the name of the first one missing.</summary>
    public static string? Resolve()
    {
        Type home = typeof(GuiScreenMainRight);
        homeRender = AccessTools.DeclaredMethod(home, "Render", new[] { typeof(float), typeof(long), typeof(bool) });
        menuParts = AccessTools.DeclaredMethod(typeof(ScreenManager), "RenderMainMenuParts",
            new[] { typeof(float), typeof(ElementBounds), typeof(bool), typeof(bool) });
        FieldInfo? gray = AccessTools.Field(home, "grayBg");
        FieldInfo? quoteTex = AccessTools.Field(home, "quoteTexture");
        FieldInfo? quote = AccessTools.Field(home, "quote");
        FieldInfo? version = AccessTools.Field(typeof(ScreenManager), "versionNumberTexture");
        string? missing = homeRender is null ? "GuiScreenMainRight.Render(float, long, bool)"
            : menuParts is null ? "ScreenManager.RenderMainMenuParts"
            : gray?.FieldType != typeof(LoadedTexture) ? "GuiScreenMainRight.grayBg"
            : quoteTex?.FieldType != typeof(LoadedTexture) ? "GuiScreenMainRight.quoteTexture"
            : quote?.FieldType != typeof(string) ? "GuiScreenMainRight.quote"
            : version?.FieldType != typeof(LoadedTexture) ? "ScreenManager.versionNumberTexture"
            : null;
        if (missing is not null)
        {
            return missing;
        }
        grayBgRef = AccessTools.FieldRefAccess<GuiScreenMainRight, LoadedTexture>(gray!);
        quoteTextureRef = AccessTools.FieldRefAccess<GuiScreenMainRight, LoadedTexture>(quoteTex!);
        quoteRef = AccessTools.FieldRefAccess<GuiScreenMainRight, string>(quote!);
        versionRef = AccessTools.FieldRefAccess<ScreenManager, LoadedTexture>(version!);
        failed = false;
        return null;
    }

    /// <summary>Patches the resolved methods (after <see cref="Resolve"/>), adding each to <paramref name="patched"/>.</summary>
    public static void Patch(Harmony harmony, List<MethodBase> patched)
    {
        harmony.Patch(homeRender, prefix: new HarmonyMethod(typeof(MainMenuHomePatch), nameof(HomePrefix)),
            postfix: new HarmonyMethod(typeof(MainMenuHomePatch), nameof(HomePostfix)),
            finalizer: new HarmonyMethod(typeof(MainMenuHomePatch), nameof(HomeFinalizer)));
        patched.Add(homeRender!);
        harmony.Patch(menuParts, prefix: new HarmonyMethod(typeof(MainMenuHomePatch), nameof(PartsPrefix)),
            finalizer: new HarmonyMethod(typeof(MainMenuHomePatch), nameof(PartsFinalizer)));
        patched.Add(menuParts!);
    }

    /// <summary>Patches removed: vanilla's greeting composed again (with fresh quote textures), every texture of ours freed.</summary>
    public static void Reset()
    {
        try
        {
            RestoreGreeting();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: restoring vanilla's greeting failed: {1}", Name, ex.Message);
        }
        logo?.Dispose();
        logo = null;
        credits?.Dispose();
        credits = null;
        movieCredits?.Dispose();
        movieCredits = null;
        quoteTexture?.Dispose();
        quoteTexture = null;
        quoteKey = default;
        blank?.Dispose();
        blank = null;
        failed = false;
        greetingHash = null;
        MainMenuPrefsStore.Reset();
        MainMenuCreditsRenderer.Reset();
        MainMenuMovieCreditsRenderer.Reset();
    }

    private static bool Live => !failed && MainMenuLeftPatch.IsLive;

    /// <summary>The layout for the live window (the sidebar values are the last composed ones).</summary>
    private static UixMainMenuScreen Layout(ScreenManager manager, float scale, float greetingHeight = UixMainMenuScreenLayout.GreetingHeight)
        => UixMainMenuScreenLayout.Compute(manager.GamePlatform.WindowSize.Width, manager.GamePlatform.WindowSize.Height, scale,
            MainMenuLeftPatch.SidebarWidth, MainMenuLeftPatch.ButtonCount, MainMenuLeftPatch.ButtonHeight, MainMenuLogo.Aspect(MainMenuHost.Logger),
            greetingHeight);

    private static void HomePrefix(GuiScreenMainRight __instance, bool __2, out (LoadedTexture? Gray, LoadedTexture? Quote) __state)
    {
        __state = default;
        if (!Live || grayBgRef is null || quoteTextureRef is null)
        {
            return;
        }
        try
        {
            ICoreClientAPI api = __instance.ScreenManager.api;
            LoadedTexture? empty = Blank(api);
            ref LoadedTexture gray = ref grayBgRef(__instance);
            ref LoadedTexture quote = ref quoteTextureRef(__instance);
            if (empty is not null && gray is not null && quote is not null)
            {
                __state = (gray, quote);
                gray = empty;
                quote = empty;
            }
            if (__2)
            {
                return;
            }
            float scale = MainMenuUi.GuiScale;
            UixMainMenuScreen layout = Layout(__instance.ScreenManager, scale);
            string text = Lang.Get("mainmenu-greeting");
            UixGreetingFit fit = FitGreeting(api, layout, text, scale);
            if (fit.Height > UixMainMenuScreenLayout.GreetingHeight)
            {
                layout = Layout(__instance.ScreenManager, scale, fit.Height);
            }
            EnsureGreeting(__instance, api, layout.Greeting, layout.GreetingClose, text, fit.FontSize, scale);
            DrawLayer(api, layout);
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>
    /// The home layer behind another menu screen (<see cref="MainMenuHomeLayerFeature"/>, <see cref="UixVanillaUiConfig.ShowHomeLayerBehindScreens"/>):
    /// the same logo and credits renderers as the home screen (so the roll keeps its clock across screens), at the current layout; no
    /// greeting, no quote. False (nothing drawn) while the home screen patches are not live (sidebar gone or the home screen failed):
    /// the caller then draws no scrim either. Throws on failure (the caller contains it).
    /// </summary>
    public static bool RenderLayerBehind(ScreenManager manager)
    {
        if (!Live)
        {
            return false;
        }
        DrawLayer(manager.api, Layout(manager, MainMenuUi.GuiScale));
        return true;
    }

    /// <summary>
    /// The credits column (movie credits, else the plain list), then the full-window logo over it, at the layout's rects: where they
    /// overlap the title lies over the credits (user decision 2026-12-18). Both the order and the depths matter: the credits draw at
    /// <see cref="MainMenuLogoRenderer.CreditsZ"/>, below the logo's <see cref="MainMenuLogoRenderer.HomeZ"/>, so the logo wins with
    /// the depth test on (home screen) and off (home layer, painter's order); drawn first, the credits are never rejected by the depth
    /// the full-window logo quad writes.
    /// </summary>
    private static void DrawLayer(ICoreClientAPI api, UixMainMenuScreen layout)
    {
        if (MainMenuCredits.MovieLines is { Count: > 0 } movieLines)
        {
            (movieCredits ??= new MainMenuMovieCreditsRenderer(api)).Render(movieLines, layout.Credits, layout.CreditsMode);
        }
        else if (MainMenuCredits.Lines is { Count: > 0 } plainLines)
        {
            (credits ??= new MainMenuCreditsRenderer(api)).Render(plainLines, layout.Credits);
        }
        (logo ??= new MainMenuLogoRenderer(api)).Render(layout.Logo, MainMenuLogoRenderer.HomeZ);
    }

    private static void HomePostfix(GuiScreenMainRight __instance, bool __2)
    {
        if (__2 || !Live || quoteRef is null)
        {
            return;
        }
        try
        {
            DrawQuote(__instance, quoteRef(__instance));
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    private static Exception? HomeFinalizer(GuiScreenMainRight __instance, (LoadedTexture? Gray, LoadedTexture? Quote) __state, Exception? __exception)
    {
        if (__state.Gray is not null && __state.Quote is not null && grayBgRef is not null && quoteTextureRef is not null)
        {
            grayBgRef(__instance) = __state.Gray;
            quoteTextureRef(__instance) = __state.Quote;
        }
        return __exception;
    }

    private static void PartsPrefix(ScreenManager __instance, bool __2, out LoadedTexture? __state)
    {
        __state = null;
        if (!__2 || !Live || versionRef is null)
        {
            return;
        }
        try
        {
            LoadedTexture? empty = Blank(__instance.api);
            ref LoadedTexture version = ref versionRef(__instance);
            if (empty is not null && version is not null)
            {
                __state = version;
                version = empty;
            }
        }
        catch (Exception ex)
        {
            __state = null;
            Fail(ex);
        }
    }

    private static Exception? PartsFinalizer(ScreenManager __instance, LoadedTexture? __state, Exception? __exception)
    {
        if (__state is not null && versionRef is not null)
        {
            versionRef(__instance) = __state;
        }
        return __exception;
    }

    private static void Fail(Exception ex)
    {
        failed = true;
        MainMenuHost.Logger.Warning("[BetterUIX] {0}: drawing the home screen failed; vanilla's quote / version / greeting for this session: {1}", Name, ex);
        try
        {
            RestoreGreeting();
        }
        catch (Exception)
        {
            // Best effort.
        }
    }

    /// <summary>
    /// The font size and height the greeting <paramref name="text"/> needs in the menu's font (<see cref="UixMainMenuScreenLayout.FitGreeting"/>).
    /// The text is only measured when something it depends on changed.
    /// </summary>
    private static UixGreetingFit FitGreeting(ICoreClientAPI api, UixMainMenuScreen layout, string text, float scale)
    {
        if (layout.Greeting.Width <= 0f)
        {
            return UixGreetingFit.Default;
        }
        (UixRect, UixRect, float, UixTheme?, string?) key = (layout.Bar, layout.Logo, scale, MainMenuUi.Theme, text);
        if (greetingFitKey != key)
        {
            greetingFit = UixMainMenuScreenLayout.FitGreeting(layout, scale, size =>
            {
                (RichTextComponentBase[] components, float height) = UixGreetingText.Create(api, text, GreetingFont(size), GreetingTextWidth);
                foreach (RichTextComponentBase component in components)
                {
                    component.Dispose();
                }
                return height;
            });
            greetingFitKey = key;
        }
        return greetingFit;
    }

    private const double GreetingTextWidth = UixMainMenuScreenLayout.GreetingWidth - 2 * UixMainMenuScreenLayout.GreetingPadding;

    private static CairoFont GreetingFont(float size)
        => MainMenuUi.Font(size, MainMenuUi.Theme.Typography.BodyWeight)
            .WithLineHeightMultiplier(UixMainMenuScreenLayout.GreetingLineHeight); // theme face (TY-04); playground MAIN_MENU_SCREEN (PG-01)

    /// <summary>
    /// Vanilla's greeting box rebuilt at <paramref name="rect"/> (screen pixels) in the <c>mainmenu.greeting</c> look with its close
    /// button at <paramref name="close"/>, unless the screen already shows our box for the same rects, scale, theme, text and
    /// dismissal. An empty rect or a dismissed text (<see cref="UixGreetingDismissal"/>, <see cref="MainMenuPrefsStore"/>): the
    /// composer is disabled (no draw, no input). <paramref name="text"/> is vanilla's game lang entry <c>mainmenu-greeting</c>.
    /// </summary>
    private static void EnsureGreeting(GuiScreenMainRight screen, ICoreClientAPI api, UixRect rect, UixRect close, string text, float fontSize, float scale)
    {
        UixTheme theme = MainMenuHost.Theme;
        bool sameText = greetingKey.Text == text;
        if (!sameText || greetingHash is null)
        {
            greetingHash = UixGreetingDismissal.Hash(text);
        }
        bool dismissed = string.Equals(MainMenuPrefsStore.Current.DismissedGreetingHash, greetingHash, StringComparison.OrdinalIgnoreCase);
        if (greetingComposer is not null && ReferenceEquals(screen.ElementComposer, greetingComposer) && sameText
            && greetingKey.Rect == rect && greetingKey.Close == close && greetingKey.Scale == scale
            && ReferenceEquals(greetingKey.Theme, theme) && greetingKey.Dismissed == dismissed && greetingKey.FontSize == fontSize)
        {
            return;
        }
        UixVisual visual = UixStyleRegistry.Resolve(UixMainMenuStyles.GreetingClass, theme).Normal;
        CairoFont font = GreetingFont(fontSize);
        font.Color = visual.TextColor.ToDoubles();
        double pad = UixMainMenuScreenLayout.GreetingPadding;
        bool shown = rect.Width > 0f && !dismissed;
        ElementBounds bounds = rect.Width > 0f
            ? UixFixedBounds.OfScreen(rect, scale) // §9.4 rounded conversion (PX-08)
            : ElementBounds.Fixed(0.0, 0.0, UixMainMenuScreenLayout.GreetingWidth, UixMainMenuScreenLayout.GreetingHeight);
        GuiComposer composer = ScreenManager.GuiComposers.Create("welcomedialog", bounds)
            .AddStaticElement(new MainMenuGreetingBackground(api, ElementBounds.Fill, visual))
            .AddRichtext(UixGreetingText.Create(api, text, font, GreetingTextWidth).Components,
                ElementBounds.Fixed(pad, pad, GreetingTextWidth, UixMainMenuScreenLayout.GreetingHeight - 2 * pad));
        if (shown && close.Width > 0f)
        {
            // Only while the box shows: the close is a Tab stop, and vanilla's Tab fallback (ElementComposer.FocusElement) ignores
            // a disabled composer, so a dismissed box must not keep a focusable button (ST-02 review).
            // Relative to the box's snapped origin, both on whole device px (PX-08).
            ElementBounds closeBounds = UixFixedBounds.OfScreen(
                UixPixel.Snap(close).Offset(-UixPixel.RoundHalfUp(rect.X), -UixPixel.RoundHalfUp(rect.Y)), scale);
            composer.AddInteractiveElement(new MainMenuGreetingClose(api, closeBounds, theme,
                MainMenuHost.Text("betteruix:mainmenu-greeting-dismiss", "Hide until the message changes"), DismissGreeting), "betteruix-greeting-close");
        }
        composer.Compose();
        composer.Enabled = shown;
        screen.ElementComposer = composer;
        greetingComposer = composer;
        greetingKey = (rect, close, scale, theme, text, dismissed, fontSize);
        greetingScreen = new WeakReference<GuiScreenMainRight>(screen);
    }

    /// <summary>
    /// The close button's action: remembers the hash of the text shown (<c>betteruix-mainmenu.json</c>) and hides the box at once
    /// (only a flag: this runs inside the composer's own mouse handling; the next frame rebuilds it disabled). Never throws.
    /// </summary>
    private static void DismissGreeting()
    {
        try
        {
            string hash = greetingHash ?? UixGreetingDismissal.Hash(Lang.Get("mainmenu-greeting"));
            MainMenuPrefsStore.Update(MainMenuPrefsStore.Current with { DismissedGreetingHash = hash });
            if (greetingComposer is not null)
            {
                greetingComposer.Enabled = false;
            }
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: hiding the greeting failed: {1}", Name, ex.Message);
        }
    }

    /// <summary>Composes vanilla's greeting again on the screen that shows ours (vanilla recreates its quote textures: free the old).</summary>
    private static void RestoreGreeting()
    {
        GuiScreenMainRight? screen = null;
        if (greetingScreen is not null && greetingScreen.TryGetTarget(out GuiScreenMainRight? known))
        {
            screen = known;
        }
        bool ours = screen is not null && greetingComposer is not null && ReferenceEquals(screen.ElementComposer, greetingComposer);
        greetingScreen = null;
        greetingComposer = null;
        greetingKey = default;
        greetingFitKey = default;
        if (!ours || screen is null)
        {
            return;
        }
        if (grayBgRef is not null && quoteTextureRef is not null)
        {
            grayBgRef(screen)?.Dispose();
            quoteTextureRef(screen)?.Dispose();
        }
        screen.Compose();
    }

    /// <summary>The quote centred in the bar's free middle (between the account text and the version), a little smaller when it needs that to fit; skipped when it still does not.</summary>
    private static void DrawQuote(GuiScreenMainRight screen, string? quote)
    {
        if (string.IsNullOrEmpty(quote))
        {
            return;
        }
        ICoreClientAPI api = screen.ScreenManager.api;
        float scale = MainMenuUi.GuiScale;
        UixTheme theme = MainMenuHost.Theme;
        UixRect bar = Layout(screen.ScreenManager, scale).Bar;
        float gap = UixMainMenuScreenLayout.BarPadding * scale;
        float left = Math.Max(bar.X + gap, MainMenuLeftPatch.AccountRight + gap);
        float right = Math.Min(bar.Right - gap, MainMenuBarElement.VersionLeft - gap);
        if (quoteTexture is null || quoteKey != (quote, scale, theme, right - left))
        {
            quoteTexture?.Dispose();
            quoteTexture = QuoteTexture(api, quote, theme, UixMainMenuScreenLayout.BarFontSize); // bar size 14 (TY-04, PG-01)
            float size = UixMainMenuScreenLayout.FitBarText(quoteTexture.Width, right - left, UixMainMenuScreenLayout.BarFontSize,
                UixMainMenuScreenLayout.QuoteMinFontSize);
            if (size > 0f && size < UixMainMenuScreenLayout.BarFontSize)
            {
                quoteTexture.Dispose();
                quoteTexture = QuoteTexture(api, quote, theme, size);
            }
            quoteKey = (quote, scale, theme, right - left);
        }
        if (quoteTexture.Width > right - left || bar.Height <= 0f)
        {
            return;
        }
        float x = UixPixel.RoundHalfUp(left + (right - left - quoteTexture.Width) / 2f);
        float y = UixPixel.RoundHalfUp(bar.Y + (bar.Height - quoteTexture.Height) / 2f);
        api.Render.Render2DTexturePremultipliedAlpha(quoteTexture.TextureId, x, y, quoteTexture.Width, quoteTexture.Height);
    }

    private static LoadedTexture QuoteTexture(ICoreClientAPI api, string quote, UixTheme theme, float size)
    {
        CairoFont font = MainMenuUi.Font(size, MainMenuUi.Theme.Typography.BodyWeight).WithSlant(FontSlant.Italic); // theme face
        font.Color = UixStyleRegistry.Resolve(UixMainMenuStyles.BarClass, theme).Normal.TextColor.ToDoubles();
        string text = "“" + quote + "”";
        // The size GenTextTexture(text, font) takes, plus the pixels the ink starts right of the pen beyond its slack: with the wide
        // opening quote of the Chinese fonts the closing one was cut off.
        var bounds = new ElementBounds();
        font.AutoBoxSize(text, bounds);
        double beyond = Math.Max(0.0, font.GetTextExtents(text).XBearing - GuiElement.scaled(2.0));
        int width = (int)Math.Ceiling(GuiElement.scaled(bounds.fixedWidth + 1.0)) + (int)Math.Ceiling(beyond);
        int height = (int)Math.Ceiling(GuiElement.scaled(bounds.fixedHeight + 1.0));
        return api.Gui.TextTexture.GenTextTexture(text, font, width, height, background: null, orientation: EnumTextOrientation.Left);
    }

    /// <summary>A fully transparent 2 x 2 texture (made once per activation).</summary>
    private static LoadedTexture? Blank(ICoreClientAPI api)
    {
        if (blank is not null)
        {
            return blank;
        }
        using var surface = new ImageSurface(Format.Argb32, 2, 2);
        var texture = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        blank = texture;
        return blank;
    }
}

/// <summary>The greeting box's background (static): <c>mainmenu.greeting</c> painted over the element's bounds.</summary>
internal sealed class MainMenuGreetingBackground : GuiElement
{
    private readonly UixVisual visual;

    public MainMenuGreetingBackground(ICoreClientAPI capi, ElementBounds bounds, UixVisual visual)
        : base(capi, bounds)
    {
        this.visual = visual;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        float scale = MainMenuUi.GuiScale;
        UixCairo.FillVisual(ctxStatic, visual, Bounds.drawX, Bounds.drawY, Bounds.OuterWidth, Bounds.OuterHeight, scale);
    }
}

/// <summary>
/// The greeting box's close button ("x", class <c>mainmenu.greeting.close</c>: normal / hover / pressed baked with Cairo once per
/// compose). A press on it and a release on it runs the action (vanilla button semantics). While hovered it shows the BetterUIX
/// tooltip "Hide until the message changes" when the menu's UixRuntime is available (none otherwise). Pointer buttons are read
/// only through <see cref="UixSafeApi"/> (the main-menu input API throws on <c>MouseButton</c>); every draw and handler contains
/// its exceptions (logged once) so the box can never take the menu down.
/// <para>
/// Keyboard (audit ST-02, STYLE-GUIDE 10.2): focusable (the greeting composer is the home screen's element composer, so vanilla's Tab
/// reaches it); Enter / Space activate; a focus gained without a pointer press shows the <see cref="UixFocusRing"/> ring (a baked
/// texture, outset 2 + 2 around the button, inside the greeting box). Escape stays vanilla's.
/// </para>
/// </summary>
internal sealed class MainMenuGreetingClose : GuiElement, IUixFocusRingOwner
{
    private readonly UixTheme theme;
    private readonly string tooltipText;
    private readonly Action onClose;
    private LoadedTexture? normal, hover, active, ring;
    private int ringMargin;
    private UixTooltipPresenter? tooltip;
    private bool pressed;
    private bool focusVisible;
    private bool loggedFailure;

    public MainMenuGreetingClose(ICoreClientAPI capi, ElementBounds bounds, UixTheme theme, string tooltipText, Action onClose)
        : base(capi, bounds)
    {
        this.theme = theme;
        this.tooltipText = tooltipText;
        this.onClose = onClose;
        MouseOverCursor = "linkselect";
    }

    /// <summary>A keyboard stop (ST-02): Tab reaches the close button; Enter / Space activate it.</summary>
    public override bool Focusable => true;

    /// <summary>The baked ring replaces vanilla's focus overlay (<see cref="IUixFocusRingOwner"/>) once it exists.</summary>
    public bool DrawsOwnFocusRing => ring is not null;

    /// <summary>
    /// ST-03 / D27: the 20 drawn button's hit area is padded to <see cref="UixCloseButtonStyles.MinHit"/> (24) around its centre; the
    /// slop (2 units) stays inside the greeting box (close inset 6).
    /// </summary>
    public override bool IsPositionInside(int posX, int posY)
    {
        var drawn = new UixRect((float)Bounds.absX, (float)Bounds.absY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        UixRect hit = UixCloseButtonStyles.HitRect(drawn, MainMenuUi.GuiScale);
        return posX >= hit.X && posX < hit.Right && posY >= hit.Y && posY < hit.Bottom;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        DisposeTextures();
        try
        {
            int size = (int)UixPixel.RoundHalfUp(Math.Min(Bounds.OuterWidth, Bounds.OuterHeight));
            if (size <= 0)
            {
                return;
            }
            float scale = MainMenuUi.GuiScale;
            UixStateStyles styles = UixStyleRegistry.Resolve(UixMainMenuStyles.GreetingCloseClass, theme);
            normal = Bake(styles.Normal, size, scale);
            hover = Bake(styles.Hover, size, scale);
            active = Bake(styles.Active, size, scale);
            ring = BakeRing(styles.Normal, size, scale);
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    private LoadedTexture Bake(UixVisual visual, int size, float scale)
    {
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using (var ctx = new Context(surface))
        {
            UixCairo.FillVisual(ctx, visual, 0, 0, size, size, scale);
            // The "x": two strokes across the middle 36 % of the button.
            double opacity = Math.Clamp(visual.Opacity, 0f, 1f);
            double inset = size * 0.32;
            ctx.LineWidth = UixPixel.Line(1.6f, scale);
            ctx.LineCap = LineCap.Round;
            ctx.SetSourceRGBA(visual.TextColor.R, visual.TextColor.G, visual.TextColor.B, visual.TextColor.A * opacity);
            ctx.MoveTo(inset, inset);
            ctx.LineTo(size - inset, size - inset);
            ctx.MoveTo(size - inset, inset);
            ctx.LineTo(inset, size - inset);
            ctx.Stroke();
        }
        var texture = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        return texture;
    }

    /// <summary>The focus-visible ring alone (<see cref="UixFocusRing.Build(UixRect, float, UixTheme, float, float)"/>), in a texture grown by the ring.</summary>
    private LoadedTexture BakeRing(UixVisual visual, int size, float scale)
    {
        ringMargin = (int)UixFocusRing.Grow(scale) + 1;
        int full = size + 2 * ringMargin;
        using var surface = new ImageSurface(Format.Argb32, full, full);
        using (var ctx = new Context(surface))
        {
            UixCairo.FillShape(ctx, UixFocusRing.Build(new UixRect(ringMargin, ringMargin, size, size), visual.Radius, theme, scale, 1f));
        }
        var texture = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
        return texture;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        try
        {
            bool over = IsPositionInside(api.Input.MouseX, api.Input.MouseY);
            bool down = UixSafeApi.IsLeftMouseDown(api);
            if (!down)
            {
                pressed = false;
            }
            LoadedTexture? texture = over && pressed ? active : over ? hover : normal;
            double x = UixPixel.RoundHalfUp(Bounds.renderX);
            double y = UixPixel.RoundHalfUp(Bounds.renderY);
            if (texture is not null)
            {
                api.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, x, y, texture.Width, texture.Height);
            }
            if (HasFocus && focusVisible && ring is not null)
            {
                api.Render.Render2DTexturePremultipliedAlpha(ring.TextureId, x - ringMargin, y - ringMargin, ring.Width, ring.Height);
            }
            if (MainMenuUi.TryGetRuntime(api, out UixRuntime? runtime))
            {
                tooltip ??= new UixTooltipPresenter(api, tooltipText, null, UixTooltipSide.Top);
                var anchor = new UixRect((float)x, (float)y, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
                tooltip.Render(runtime, anchor, over, false, down, deltaTime);
            }
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        pressed = true;
        focusVisible = false;
        args.Handled = true;
    }

    /// <summary>
    /// The composer focuses right after the mouse-down: a focus that arrives while the left button is down is a click (no ring); any
    /// other (Tab) shows the ring. Reads the live button state like <see cref="MainMenuOrnateButton"/>, so a stale press flag (a press
    /// released off the button) can never hide a later keyboard ring.
    /// </summary>
    public override void OnFocusGained()
    {
        base.OnFocusGained();
        bool down = UixSafeApi.IsLeftMouseDown(api);
        if (!down)
        {
            pressed = false;
        }
        focusVisible = !down;
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        focusVisible = false;
        pressed = false;
    }

    /// <summary>Enter / Space on the focused button closes the box (ST-02); other keys (Escape included) stay vanilla's.</summary>
    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (!HasFocus || args.Handled
            || (args.KeyCode != (int)GlKeys.Enter && args.KeyCode != (int)GlKeys.KeypadEnter && args.KeyCode != (int)GlKeys.Space))
        {
            return;
        }
        args.Handled = true;
        Activate();
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        bool wasPressed = pressed;
        pressed = false;
        if (!wasPressed || !IsPositionInside(args.X, args.Y))
        {
            return;
        }
        args.Handled = true;
        Activate();
    }

    private void Activate()
    {
        try
        {
            tooltip?.Dismiss();
            api.Gui.PlaySound("menubutton_press");
            onClose();
        }
        catch (Exception ex)
        {
            Report(ex);
        }
    }

    private void Report(Exception ex)
    {
        if (!loggedFailure)
        {
            loggedFailure = true;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: the greeting close button failed: {1}", MainMenuHomePatch.Name, ex);
        }
    }

    private void DisposeTextures()
    {
        normal?.Dispose();
        normal = null;
        hover?.Dispose();
        hover = null;
        active?.Dispose();
        active = null;
        ring?.Dispose();
        ring = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeTextures();
        tooltip?.Dispose();
        tooltip = null;
    }
}

/// <summary>
/// The edge-to-edge bottom bar of the main menu (sidebar composer, so it shows on every menu screen): <c>mainmenu.bar</c> fill
/// and top hairline, and the game version at the right in the bar's text colour (vanilla's own version texture is blanked by
/// <see cref="MainMenuHomePatch"/>). The account text is vanilla's <c>logintext</c> rich text over it; the quote is drawn by
/// <see cref="MainMenuHomePatch"/> on the home screen.
/// </summary>
internal sealed class MainMenuBarElement : GuiElement
{
    private LoadedTexture? fill;
    private LoadedTexture? version;

    public MainMenuBarElement(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds)
    {
    }

    /// <summary>Left edge of the version text (screen pixels) at the last draw: the quote stays left of it.</summary>
    public static float VersionLeft { get; private set; } = float.MaxValue;

    /// <summary>
    /// A press on the bar. <see cref="GuiElement"/>'s default marks every press inside the element handled, and
    /// <c>GuiComposer.OnMouseDown</c> stops handing a press to later elements once one handled it; the bar is added to the sidebar
    /// composer BEFORE vanilla's <c>logintext</c> rich text (it must draw under it), so the default swallowed every press on the
    /// Account Settings / Logout links: their <c>LinkTextComponent</c> never saw the press and ignored the release (both links did
    /// nothing). A press on the account text is therefore left unhandled so it reaches the rich text (like vanilla, whose links lie
    /// on no bar); any other press on the bar stays swallowed as before (the bar is a surface over the screens below it).
    /// </summary>
    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!MainMenuLeftPatch.IsOverAccountText(args.X, args.Y))
        {
            args.Handled = true;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        DisposeTextures();
        int w = (int)UixPixel.RoundHalfUp(Bounds.OuterWidth);
        int h = (int)UixPixel.RoundHalfUp(Bounds.OuterHeight);
        if (w <= 0 || h <= 0)
        {
            return;
        }
        float scale = MainMenuUi.GuiScale;
        UixVisual visual = UixStyleRegistry.Resolve(UixMainMenuStyles.BarClass, MainMenuHost.Theme).Normal;
        double opacity = Math.Clamp(visual.Opacity, 0f, 1f);
        using (var surface = new ImageSurface(Format.Argb32, w, h))
        {
            using (var ctx = new Context(surface))
            {
                using (var gradient = new LinearGradient(0, 0, 0, h))
                {
                    gradient.AddColorStop(0, new Color(visual.FillFrom.R, visual.FillFrom.G, visual.FillFrom.B, visual.FillFrom.A * opacity));
                    gradient.AddColorStop(1, new Color(visual.FillTo.R, visual.FillTo.G, visual.FillTo.B, visual.FillTo.A * opacity));
                    ctx.Rectangle(0, 0, w, h);
                    ctx.SetSource(gradient);
                    ctx.Fill();
                }
                double line = Math.Max(1.0, UixPixel.RoundHalfUp(visual.BorderWidth * scale));
                if (visual.BorderWidth > 0f && visual.BorderColor.A > 0f)
                {
                    ctx.Rectangle(0, 0, w, line);
                    ctx.SetSourceRGBA(visual.BorderColor.R, visual.BorderColor.G, visual.BorderColor.B, visual.BorderColor.A * opacity);
                    ctx.Fill();
                }
            }
            fill = new LoadedTexture(api);
            api.Gui.LoadOrUpdateCairoTexture(surface, true, ref fill);
        }
        CairoFont font = MainMenuUi.Font(UixMainMenuScreenLayout.BarFontSize, MainMenuUi.Theme.Typography.BodyWeight); // theme face, bar size 14 (TY-04, PG-01)
        font.Color = visual.TextColor.ToDoubles();
        version = api.Gui.TextTexture.GenTextTexture(GameVersion.LongGameVersion, font);
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (fill is not null)
        {
            api.Render.Render2DTexturePremultipliedAlpha(fill.TextureId, UixPixel.RoundHalfUp(Bounds.renderX), UixPixel.RoundHalfUp(Bounds.renderY), fill.Width, fill.Height);
        }
        if (version is not null)
        {
            float scale = MainMenuUi.GuiScale;
            double x = UixPixel.RoundHalfUp(Bounds.renderX + Bounds.OuterWidth - UixMainMenuScreenLayout.BarPadding * scale - version.Width);
            double y = UixPixel.RoundHalfUp(Bounds.renderY + (Bounds.OuterHeight - version.Height) / 2.0);
            VersionLeft = (float)x;
            api.Render.Render2DTexturePremultipliedAlpha(version.TextureId, x, y, version.Width, version.Height);
        }
        // Keeps the main menu's BetterUIX runtime warm on every menu screen: started on the first frame (main thread, GL ready), theme
        // kept current, shader recompiled after vanilla's ShaderRegistry.ReloadShaders. A no-op once it failed or while a world runs.
        MainMenuUixRuntime.Ensure(api);
    }

    private void DisposeTextures()
    {
        fill?.Dispose();
        fill = null;
        version?.Dispose();
        version = null;
    }

    public override void Dispose()
    {
        base.Dispose();
        DisposeTextures();
    }
}
