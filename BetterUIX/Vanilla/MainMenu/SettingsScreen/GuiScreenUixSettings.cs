using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.SettingsScreen;

/// <summary>
/// The main menu's Settings screen with the BetterUIX settings window (FEAT-0062; the in-game window of FEAT-0056 through
/// <see cref="UixSettingsWindow"/>, <see cref="UixSettingsPages"/> and <see cref="UixSettingsPanel"/>). Opened by
/// <see cref="MainMenuSettingsFeature"/> in place of vanilla's <see cref="GuiScreenSettings"/>, which it extends: it IS a
/// <c>GuiScreenSettings</c> (the <see cref="IGameSettingsHandler"/> the pages write through: <c>IsIngame</c> false, no view-distance
/// alarm, <c>ReloadShaders</c> = <c>ShaderRegistry.ReloadShaders</c>, <c>LoadComposer</c> sets <c>ElementComposer</c>), so everything that
/// checks for vanilla's screen (the sidebar's active button, <see cref="MainMenuHost.Recompose"/>) keeps working.
/// <para>
/// Every load runs vanilla's own <c>OnScreenLoaded</c> first (its page composer and the session-key check), then shows the BetterUIX
/// window when the main-menu runtime is available (<see cref="MainMenuUi.TryGetRuntime"/>), else vanilla's pages stay (vanilla mode).
/// The window sits in the area right of the buttons (<see cref="UixMainMenuSettingsLayout"/>, up to 950 x 740), fixed (no Movable
/// switch). It rebuilds after a theme switch / runtime change (<see cref="MainMenuUi.Poll"/>), a GUI scale or frame size change (its
/// ticker; a GUI scale commit also rebuilds the menu's sidebar). Confirms are <see cref="MainMenuSettingsConfirm"/>s drawn on top.
/// </para>
/// <para>
/// Escape (via <see cref="OnBackPressed"/>, routed by the main-menu Escape patch for <c>BetterUIX.</c> screens): a running key capture
/// takes it first (the window's capture guard), then the confirm, then an open popup, then home. Back / the title bar's close go home.
/// </para>
/// </summary>
internal sealed class GuiScreenUixSettings : GuiScreenSettings, IUixSettingsWindowHost
{
    private static readonly AccessTools.FieldRef<GuiScreenSettings, GuiCompositeSettings>? CompositeField =
        TryFieldRef<GuiScreenSettings, GuiCompositeSettings>("gameSettingsMenu");

    private static readonly AccessTools.FieldRef<GuiCompositeSettings, string>? StartupLanguageField =
        TryFieldRef<GuiCompositeSettings, string>("startupLanguage");

    private static readonly AccessTools.FieldRef<ScreenManager, GuiCompositeMainMenuLeft>? LeftField =
        TryFieldRef<ScreenManager, GuiCompositeMainMenuLeft>("guiMainmenuLeft");

    private UixSettingsWindow? window;
    private MainMenuSettingsConfirm? confirm;
    private bool uix;
    private int seenVersion = -1;
    private float seenScale;
    private bool escapeDown;

    public GuiScreenUixSettings(ScreenManager screenManager, GuiScreen parentScreen)
        : base(screenManager, parentScreen)
    {
    }

    /// <summary>True while the BetterUIX window shows (false: vanilla's pages).</summary>
    internal bool ShowsUix => uix;

    private static AccessTools.FieldRef<TObject, TField>? TryFieldRef<TObject, TField>(string name)
    {
        try
        {
            return AccessTools.Field(typeof(TObject), name)?.FieldType == typeof(TField) ? AccessTools.FieldRefAccess<TObject, TField>(name) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---------- Showing ----------

    public override void OnScreenLoaded()
    {
        // Vanilla first: its page composer (replaced below) and GuiScreen's session-key check (which may switch to the login screen).
        base.OnScreenLoaded();
        if (!IsOpened)
        {
            uix = false;
            return;
        }
        ShowUix(open: true);
    }

    /// <summary>Shows the BetterUIX window (or keeps / goes back to vanilla's pages when it cannot).</summary>
    private void ShowUix(bool open)
    {
        if (!MainMenuSettingsFeature.CanUseUix || !MainMenuUi.TryGetRuntime(Api, out _))
        {
            if (uix)
            {
                ShowVanilla();
            }
            return;
        }
        GuiComposer? previous = ElementComposer;
        try
        {
            // A confirm composed against the old runtime / theme does not survive a rebuild (it cancels).
            CloseConfirm();
            window ??= new UixSettingsWindow(this, this, StartupLanguage());
            seenVersion = MainMenuUi.Version;
            seenScale = RuntimeEnv.GUIScale;
            uix = true;
            if (open)
            {
                window.Open();
            }
            else
            {
                window.Rebuild();
            }
            if (previous is not null && !ReferenceEquals(previous, ElementComposer))
            {
                DisposeComposer(previous);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    /// <summary>Back to vanilla's pages (runtime gone, feature off or failed).</summary>
    private void ShowVanilla()
    {
        uix = false;
        CloseConfirm();
        UixHotkeyInput.ActiveCapture?.CancelCapture();
        GuiComposer? ours = ElementComposer;
        try
        {
            base.OnScreenLoaded();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu settings: reopening the vanilla settings failed: {0}", ex.Message);
        }
        if (ours is not null && !ReferenceEquals(ours, ElementComposer))
        {
            DisposeComposer(ours);
        }
    }

    /// <summary>Disposes a composer that is no longer shown (unregistering it when it is still the registered one under its name).</summary>
    private void DisposeComposer(GuiComposer composer)
    {
        try
        {
            string name = composer.DialogName;
            if (name is not null && GuiComposers.Composers.TryGetValue(name, out GuiComposer? registered))
            {
                if (ReferenceEquals(registered, composer))
                {
                    GuiComposers.Dispose(name);
                }
                // Replaced under the same name: Create already disposed it.
                return;
            }
            composer.Dispose();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu settings: disposing a page composer failed: {0}", ex.Message);
        }
    }

    private void CloseConfirm()
    {
        MainMenuSettingsConfirm? c = confirm;
        confirm = null;
        c?.CloseNow();
    }

    /// <summary>The language the game started with (restart banner baseline): vanilla's own record of it.</summary>
    private string StartupLanguage()
    {
        try
        {
            if (CompositeField is not null && StartupLanguageField is not null && CompositeField(this) is { } composite
                && StartupLanguageField(composite) is { Length: > 0 } language)
            {
                return language;
            }
        }
        catch (Exception)
        {
            // Fall through to the current language.
        }
        return ClientSettings.Language;
    }

    // ---------- Frame ----------

    public override void RenderToDefaultFramebuffer(float dt)
    {
        bool ours = uix;
        try
        {
            RenderFrame(dt);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    private void RenderFrame(float dt)
    {
        if (uix)
        {
            FrameChecks();
        }
        base.RenderToDefaultFramebuffer(dt);
        if (uix && confirm is { } c)
        {
            c.Render(dt);
            if (!c.IsOpen && ReferenceEquals(confirm, c))
            {
                confirm = null;
            }
        }
    }

    private void FrameChecks()
    {
        if (!MainMenuSettingsFeature.CanUseUix)
        {
            ShowVanilla();
            return;
        }
        if (RuntimeEnv.GUIScale != seenScale)
        {
            // A GUI scale commit: vanilla only marks the composers for recompose; the menu's sidebar is laid out in screen pixels at
            // compose time, so rebuild it (the window follows through its ticker, placed against the new sidebar).
            seenScale = RuntimeEnv.GUIScale;
            MainMenuHost.Recompose();
        }
        if (MainMenuUi.Poll(Api, ref seenVersion))
        {
            // Theme switched or the runtime came / went: rebuild with the current runtime, or fall back to vanilla's pages.
            ShowUix(open: false);
        }
    }

    // ---------- Input ----------

    // Crash containment (crash fix round 2): while the BetterUIX window shows, an exception from it is logged once
    // (MainMenuSettingsFeature.Fail), the feature is switched off for this activation and vanilla's pages are shown in this screen
    // (home when even that fails). In vanilla mode exceptions are vanilla's own and propagate unchanged.

    public override void OnKeyDown(KeyEvent e)
    {
        bool ours = uix;
        try
        {
            KeyDownCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override void OnKeyUp(KeyEvent e)
    {
        bool ours = uix;
        try
        {
            KeyUpCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override void OnKeyPress(KeyEvent e)
    {
        bool ours = uix;
        try
        {
            KeyPressCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        bool ours = uix;
        try
        {
            MouseDownCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override void OnMouseUp(MouseEvent e)
    {
        bool ours = uix;
        try
        {
            MouseUpCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override void OnMouseMove(MouseEvent e)
    {
        bool ours = uix;
        try
        {
            MouseMoveCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override void OnMouseWheel(MouseWheelEventArgs e)
    {
        bool ours = uix;
        try
        {
            MouseWheelCore(e);
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
        }
    }

    public override bool OnBackPressed()
    {
        bool ours = uix;
        try
        {
            return BackPressed();
        }
        catch (Exception ex) when (ours)
        {
            Crashed(ex);
            return true;
        }
    }

    private void Crashed(Exception ex)
    {
        try
        {
            Fail(ex);
        }
        catch (Exception fallbackEx)
        {
            MainMenuScreenGuard.Report(MainMenuSettingsFeature.Name + " fallback", "showing vanilla's settings pages", fallbackEx);
            uix = false;
            MainMenuScreenGuard.GoHomeSafely(ScreenManager);
        }
    }


    private void KeyDownCore(KeyEvent e)
    {
        escapeDown = e.KeyCode == (int)GlKeys.Escape;
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnKeyDown(e);
            return;
        }
        base.OnKeyDown(e);
    }

    private void KeyUpCore(KeyEvent e)
    {
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnKeyUp(e);
            return;
        }
        base.OnKeyUp(e);
    }

    private void KeyPressCore(KeyEvent e)
    {
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnKeyPress(e);
            return;
        }
        base.OnKeyPress(e);
    }

    private void MouseDownCore(MouseEvent e)
    {
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnMouseDown(e);
            return;
        }
        if (uix && UixHotkeyInput.ActiveCapture is not null && ElementComposer is { } composer)
        {
            // A running key capture takes mouse buttons before the sidebar (vanilla: its hotkey capturer goes first).
            composer.OnMouseDown(e);
            if (e.Handled)
            {
                return;
            }
        }
        base.OnMouseDown(e);
    }

    private void MouseUpCore(MouseEvent e)
    {
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnMouseUp(e);
            return;
        }
        if (uix && UixHotkeyInput.ActiveCapture is not null && ElementComposer is { } composer)
        {
            composer.OnMouseUp(e);
            if (e.Handled)
            {
                return;
            }
        }
        base.OnMouseUp(e);
    }

    private void MouseMoveCore(MouseEvent e)
    {
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnMouseMove(e);
            return;
        }
        base.OnMouseMove(e);
    }

    private void MouseWheelCore(MouseWheelEventArgs e)
    {
        if (uix && confirm is { IsOpen: true } c)
        {
            c.OnMouseWheel(e);
            return;
        }
        base.OnMouseWheel(e);
    }

    /// <summary>
    /// Escape (the main-menu Escape patch routes <c>BetterUIX.</c> screens here once nothing handled the key): the confirm, then an
    /// open popup, then home. Acts only for a real Escape key-down: vanilla also calls this for a typed "2" (a text event with code 50,
    /// normally swallowed by the "2" key fix).
    /// </summary>
    private bool BackPressed()
    {
        if (!escapeDown)
        {
            return true;
        }
        escapeDown = false;
        if (!uix || window is null)
        {
            // Vanilla's pages: Escape goes home like vanilla's Settings screen with the Escape patch.
            MainMenuUi.GoHome(ScreenManager);
            return true;
        }
        if (confirm is { IsOpen: true } c)
        {
            c.Close(UixModalCloseReason.Escape);
            return true;
        }
        if (UixPopups.HandleEscape())
        {
            return true;
        }
        window.Back();
        return true;
    }

    // ---------- IUixSettingsWindowHost ----------

    string IUixSettingsWindowHost.ComposerSuffix => "main";

    bool IUixSettingsWindowHost.OnMainMenu => true;

    UixSettingsWindowGeometry IUixSettingsWindowHost.Geometry()
    {
        UixMainMenuSettingsPlacement p = Placement();
        return UixSettingsWindowLayout.ComputeForSize(p.Width, p.Height);
    }

    GuiComposer IUixSettingsWindowHost.CreateComposer(string name, UixSettingsWindowGeometry g)
    {
        float scale = RuntimeEnv.GUIScale > 0f ? RuntimeEnv.GUIScale : 1f;
        UixMainMenuSettingsPlacement p = Placement();
        return GuiComposers.Create(name, ElementBounds.Fixed(p.Window.X / scale, p.Window.Y / scale, g.Width, g.Height));
    }

    bool IUixSettingsWindowHost.IsShowing(GuiComposer composer) => uix && IsOpened && ReferenceEquals(ElementComposer, composer);

    void IUixSettingsWindowHost.Leave() => MainMenuUi.GoHome(ScreenManager);

    Action<UixModalCloseReason>? IUixSettingsWindowHost.OpenConfirm(UixModalOptions options)
    {
        CloseConfirm();
        confirm = MainMenuSettingsConfirm.Open(Api, GuiComposers, options);
        return confirm is null ? null : confirm.Close;
    }

    void IUixSettingsWindowHost.Fail(Exception ex) => Fail(ex);

    private void Fail(Exception ex)
    {
        MainMenuSettingsFeature.Fail(ex);
        if (IsOpened)
        {
            ShowVanilla();
        }
        else
        {
            uix = false;
            CloseConfirm();
        }
    }

    /// <summary>The window placement for the current frame, GUI scale and sidebar width.</summary>
    private UixMainMenuSettingsPlacement Placement()
    {
        float scale = RuntimeEnv.GUIScale > 0f ? RuntimeEnv.GUIScale : 1f;
        float sidebar = MainMenuLeftPatch.SidebarWidth;
        try
        {
            if (LeftField?.Invoke(ScreenManager) is { } left)
            {
                sidebar = (float)left.Width;
            }
        }
        catch (Exception)
        {
            // Keep the last composed width.
        }
        return UixMainMenuSettingsLayout.Compute(Api.Render.FrameWidth, Api.Render.FrameHeight, scale, sidebar);
    }
}
