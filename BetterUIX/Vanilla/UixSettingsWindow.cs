using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// The BetterUIX in-game settings window (see <see cref="SettingsWindowPatch"/>): one per vanilla <see cref="GuiCompositeSettings"/>
/// instance, loaded into the escape menu through <see cref="IGuiCompositeHandler.LoadComposer"/> like vanilla's pages.
/// <para>
/// The composer is named like vanilla's page composer (<c>gamesettings-&lt;page&gt;ingame</c>), so the escape menu's
/// <c>enteredGraphicsDlg</c> / <c>leftGraphicsDlg</c> events (FPS readout on the graphics page) and its dispose of the named
/// composers keep working. Pages, searches and structural changes rebuild the composer (queued one tick: the trigger is an
/// element of the composer being replaced); plain value changes only re-sync the controls. Values are written immediately to
/// <c>ClientSettings</c> (vanilla saves every 2 s) with vanilla's side effects (see <see cref="UixSettingsPages"/>). Confirms
/// (developer mode, reset controls) use a <see cref="UixModalDialog"/> that takes input before the escape menu.
/// </para>
/// </summary>
internal sealed partial class UixSettingsWindow
{
    public const string GuardKey = "betteruix-settings-guard";
    public const string TickerKey = "betteruix-settings-ticker";
    public const string DefaultPage = "graphics";

    /// <summary>Delay between the last search keystroke and the rebuild (ms).</summary>
    private const long SearchDebounceMs = 160;

    private readonly GuiCompositeSettings settings;
    private readonly IGameSettingsHandler handler;
    private readonly ICoreClientAPI capi;
    private readonly string startupLanguage;
    private readonly UixSettingsRestartTracker restart = new();

    private string pageId = DefaultPage;
    private string query = "";
    private string pendingQuery = "";
    private long searchDueMs = -1;
    private bool searchFocused;
    private float keepScroll;
    private bool rebuildQueued;
    private GuiComposer? composer;
    private IReadOnlyList<UixSettingRow> shownRows = Array.Empty<UixSettingRow>();
    private string bannerSignature = "";
    private UixTheme? builtTheme;
    private float builtScale;
    private int builtFrameWidth;
    private int builtFrameHeight;
    private bool capturing;
    private bool composing;
    private SettingsConfirmModal? modal;

    public UixSettingsWindow(GuiCompositeSettings settings, IGameSettingsHandler handler, string startupLanguage)
    {
        this.settings = settings;
        this.handler = handler;
        capi = handler.Api;
        this.startupLanguage = startupLanguage ?? "en";
    }

    private GuiDialog? Dialog => handler as GuiDialog;

    /// <summary>Whether our composer is the one the escape menu shows.</summary>
    private bool IsShowing => composer is not null && Dialog is { } d && d.IsOpened() && ReferenceEquals(d.SingleComposer, composer);

    /// <summary>Opens the window (vanilla <c>OpenSettingsMenu</c>: always lands on a page, here the last one used).</summary>
    public void Open()
    {
        query = "";
        pendingQuery = "";
        searchDueMs = -1;
        searchFocused = false;
        keepScroll = 0f;
        Compose();
    }

    private void Compose()
    {
        composing = true;
        try
        {
            ComposeWindow();
        }
        finally
        {
            composing = false;
        }
    }

    private void ComposeWindow()
    {
        UixTheme theme = UixRuntime.Current?.Theme ?? throw new InvalidOperationException("No BetterUIX runtime.");
        IReadOnlyList<UixSettingPage> pages = new UixSettingsPages(this).Build();
        int index = Math.Max(0, pages.ToList().FindIndex(p => p.Id == pageId));
        UixSettingPage page = pages[index];
        pageId = page.Id;

        float scale = RuntimeEnv.GUIScale;
        UixSettingsWindowGeometry g = UixSettingsWindowLayout.Compute(capi.Render.FrameWidth / scale, capi.Render.FrameHeight / scale);
        string name = page.DialogName + "ingame";
        CarryPosition(name, g, scale);
        ElementBounds placement = UixMachineDialogs.Placement(EnumDialogArea.CenterMiddle, 0, 0);
        GuiComposer c = UixMachineDialogs.CreateShellComposer(capi, name, placement, g.Width, g.Height);
        c.AddUixHotkeyCaptureGuard(GuardKey);
        c.AddInteractiveElement(new SettingsTicker(capi, this), TickerKey);
        c.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 4f, key: UixMachineDialogs.SurfaceKey);
        c.AddInteractiveElement(new UixThemedDialogTitleBar(capi, Lang.Get("mainmenu-settings"), c, Back, null, UixMachineDialogs.TitleBarBounds(),
            ex => capi.Logger.Warning("[BetterUIX] Settings window title bar: {0}", ex.Message)), UixMachineDialogs.TitleBarKey);

        (string? bannerTitle, string? bannerBody) = Banner();
        var state = new UixSettingsPanelState
        {
            Pages = pages,
            PageIndex = index,
            Query = query,
            ShowAdvanced = page.Id != DefaultPage || ClientSettings.ShowMoreGfxOptions,
            BannerTitle = bannerTitle,
            BannerBody = bannerBody,
            SearchPlaceholder = Lang.Get("Search..."),
            BackText = Lang.Get("general-back"),
            NoResultsText = L("settings-noresults", "No settings match \"{0}\"."),
            CapturePrompt = L("settings-pressakey", "Press a key..."),
        };
        var callbacks = new UixSettingsPanelCallbacks
        {
            SelectPage = i => SelectPage(pages, i),
            SearchChanged = OnSearchChanged,
            Back = Back,
            Write = Write,
            SuppressHotkeys = SuppressHotkeys,
        };
        shownRows = UixSettingsPanel.Compose(c, g, state, callbacks, scroll: true);
        bannerSignature = BannerSignature();

        c.Compose(focusFirstElement: false);
        GuiComposer? previous = composer;
        composer = c;
        handler.LoadComposer(c);
        if (previous is not null && !ReferenceEquals(previous, c) && previous.DialogName != name)
        {
            // Vanilla leaves earlier pages registered; free ours (a later Create under that name disposes again, harmlessly).
            previous.Dispose();
        }

        builtTheme = theme;
        builtScale = scale;
        builtFrameWidth = capi.Render.FrameWidth;
        builtFrameHeight = capi.Render.FrameHeight;

        if (keepScroll > 0f && c.GetElement(UixSettingsPanel.ScrollKey) is UixScrollView view)
        {
            view.ScrollTo(keepScroll, animate: false);
        }
        if (searchFocused && c.GetElement(UixSettingsPanel.SearchKey) is UixSearchInput search)
        {
            c.FocusElement(search.Editor.TabIndex);
            search.Editor.SetCaretPos(query.Length);
        }
    }

    /// <summary>
    /// Rebuilding while shown: carries the shown window's Fixed / Movable state and dragged position over to the composer
    /// about to be built (each page is its own composer name, and vanilla's title bar restores the position saved under
    /// that name). Movable → the current top-left, clamped onto the (possibly resized) screen
    /// (<see cref="UixSettingsWindowLayout.KeepPosition"/>); Fixed → the saved position is cleared, so the window centres.
    /// </summary>
    private void CarryPosition(string name, UixSettingsWindowGeometry g, float scale)
    {
        if (!IsShowing || composer!.GetElement(UixMachineDialogs.TitleBarKey) is not GuiElementDialogTitleBar bar)
        {
            return;
        }
        try
        {
            if (!bar.Movable)
            {
                capi.Gui.SetDialogPosition(name, null);
                return;
            }
            ElementBounds shown = composer.Bounds;
            (int X, int Y)? pos = UixSettingsWindowLayout.KeepPosition(shown.absX, shown.absY, builtScale > 0f ? builtScale : scale,
                g.Width, g.Height, capi.Render.FrameWidth / (double)scale, capi.Render.FrameHeight / (double)scale);
            if (pos is { } p)
            {
                capi.Gui.SetDialogPosition(name, new Vec2i(p.X, p.Y));
            }
        }
        catch (Exception ex)
        {
            capi.Logger.Warning("[BetterUIX] Settings window: keeping the dragged position failed: {0}", ex.Message);
        }
    }

    private static string L(string key, string fallback) => UixSettingsPages.L(key, fallback);

    // ---------- Events ----------

    private void SelectPage(IReadOnlyList<UixSettingPage> pages, int index)
    {
        if (index < 0 || index >= pages.Count)
        {
            return;
        }
        UixHotkeyInput.ActiveCapture?.CancelCapture();
        pageId = pages[index].Id;
        query = "";
        pendingQuery = "";
        searchDueMs = -1;
        searchFocused = false;
        keepScroll = 0f;
        QueueRebuild();
    }

    private void OnSearchChanged(string text)
    {
        pendingQuery = text ?? "";
        searchDueMs = Environment.TickCount64 + SearchDebounceMs;
    }

    /// <summary>Back / close: vanilla's Back button (cancel any capture, then the escape menu's home screen).</summary>
    private void Back()
    {
        UixHotkeyInput.ActiveCapture?.CancelCapture();
        modal?.Close(UixModalCloseReason.Programmatic);
        capi.Event.EnqueueMainThreadTask(() =>
        {
            if (IsShowing)
            {
                handler.OnBackPressed();
            }
        }, "betteruix-settings-back");
    }

    private void SuppressHotkeys(bool suppress)
    {
        capturing = suppress;
        if (ScreenManager.hotkeyManager is { } manager)
        {
            manager.ShouldTriggerHotkeys = !suppress;
        }
    }

    /// <summary>Runs a row's write with vanilla's side effects, then re-syncs the controls or rebuilds the page.</summary>
    private void Write(UixSettingRow row, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            capi.Logger.Warning("[BetterUIX] Settings: writing '{0}' failed: {1}", row.Id, ex);
        }
        if (row.RebuildsPage || BannerSignature() != bannerSignature)
        {
            keepScroll = composer?.GetElement(UixSettingsPanel.ScrollKey) is UixScrollView view ? view.TargetOffset : 0f;
            searchFocused = false;
            QueueRebuild();
            return;
        }
        if (composer is not null)
        {
            UixSettingsPanel.Sync(composer, shownRows);
        }
    }

    /// <summary>Rebuilds on the next main-thread tick (the caller is usually an element of the composer being replaced).</summary>
    private void QueueRebuild()
    {
        if (rebuildQueued)
        {
            return;
        }
        rebuildQueued = true;
        capi.Event.EnqueueMainThreadTask(() =>
        {
            rebuildQueued = false;
            if (!IsShowing)
            {
                return;
            }
            try
            {
                Compose();
            }
            catch (Exception ex)
            {
                SettingsWindowPatch.Fail(ex, settings);
            }
        }, "betteruix-settings-rebuild");
    }

    /// <summary>Every frame (from <see cref="SettingsTicker"/>): search debounce, live sepia / contrast, theme / scale changes.</summary>
    private void Tick()
    {
        if (composer is null)
        {
            return;
        }
        if (searchDueMs >= 0 && Environment.TickCount64 >= searchDueMs)
        {
            searchDueMs = -1;
            if (pendingQuery != query)
            {
                query = pendingQuery;
                searchFocused = true;
                keepScroll = 0f;
                UixHotkeyInput.ActiveCapture?.CancelCapture();
                QueueRebuild();
            }
        }
        if (!ReferenceEquals(UixRuntime.Current?.Theme, builtTheme) || RuntimeEnv.GUIScale != builtScale
            || capi.Render.FrameWidth != builtFrameWidth || capi.Render.FrameHeight != builtFrameHeight)
        {
            if (!capturing && modal is null)
            {
                keepScroll = composer.GetElement(UixSettingsPanel.ScrollKey) is UixScrollView view ? view.TargetOffset : 0f;
                builtTheme = UixRuntime.Current?.Theme;
                builtScale = RuntimeEnv.GUIScale;
                builtFrameWidth = capi.Render.FrameWidth;
                builtFrameHeight = capi.Render.FrameHeight;
                QueueRebuild();
            }
        }
        RefreshColorGrading();
    }

    /// <summary>Vanilla <c>Refresh()</c>: with dynamic colour grading on, sepia / contrast follow the shader uniforms every frame.</summary>
    private void RefreshColorGrading()
    {
        if (!ClientSettings.DynamicColorGrading || composer is null || ScreenManager.Platform?.ShaderUniforms is not { } uniforms)
        {
            return;
        }
        if (composer.GetElement(UixSettingsKeys.Control(UixSettingsPages.SepiaId)) is UixSlider sepia)
        {
            sepia.Value = (int)(uniforms.SepiaLevel * 100f);
        }
        if (composer.GetElement(UixSettingsKeys.Control(UixSettingsPages.ContrastId)) is UixSlider contrast)
        {
            contrast.Value = (int)(uniforms.ExtraContrastLevel * 100f) + 100;
        }
    }

    // ---------- Restart banner ----------

    private (string? Title, string? Body) Banner()
    {
        if (!restart.AnyPending)
        {
            return (null, null);
        }
        string title = UixSettingsText.StripVtml(Lang.GetL(ClientSettings.Language, "setting-notice-restart"));
        string body = L("settings-restart-changed", "Changed:") + " " + string.Join(", ", restart.PendingLabels);
        if (restart.IsPending(UixSettingsPages.LanguageId) && ClientSettings.Language != "en")
        {
            body += "\n" + UixSettingsText.StripVtml(Lang.GetL(ClientSettings.Language, "setting-notice-lang-communitycreated"));
        }
        if (LanguageFontNotice is { } notice)
        {
            body += "\n" + notice;
        }
        return (string.IsNullOrWhiteSpace(title) ? "Please restart the game for changes to take effect." : title, body);
    }

    private string BannerSignature() => restart.AnyPending ? string.Join("|", restart.PendingLabels) + "|" + LanguageFontNotice : "";

    /// <summary>Non-Windows CJK / Thai / Arabic font notice (vanilla adds it to the restart text).</summary>
    internal string? LanguageFontNotice { get; set; }

    internal UixSettingsRestartTracker Restart => restart;

    internal string StartupLanguage => startupLanguage;

    internal IGameSettingsHandler Handler => handler;

    internal ICoreClientAPI Capi => capi;

    // ---------- Confirm modal ----------

    /// <summary>Opens a confirm modal (Cancel / Confirm); <paramref name="onConfirm"/> runs on Confirm, <paramref name="onCancel"/> otherwise.</summary>
    internal void Confirm(string title, string body, string confirmText, bool danger, Action onConfirm, Action? onCancel = null)
    {
        UixHotkeyInput.ActiveCapture?.CancelCapture();
        modal?.Close(UixModalCloseReason.Programmatic);
        bool confirmed = false;
        var options = new UixModalOptions
        {
            Title = title,
            Icon = danger ? UixIcon.AlertTriangle : UixIcon.Info,
            Body = body,
            Actions = new[]
            {
                new UixModalAction(Lang.Get("Cancel"), UixButtonVariant.Outline),
                new UixModalAction(confirmText, danger ? UixButtonVariant.Danger : UixButtonVariant.Primary, null, () =>
                {
                    confirmed = true;
                    return true;
                }),
            },
            OnClosed = _ =>
            {
                modal = null;
                try
                {
                    if (confirmed)
                    {
                        onConfirm();
                    }
                    else
                    {
                        onCancel?.Invoke();
                    }
                }
                catch (Exception ex)
                {
                    capi.Logger.Warning("[BetterUIX] Settings: confirm action failed: {0}", ex);
                }
                searchFocused = false;
                QueueRebuild();
            },
        };
        var dialog = new SettingsConfirmModal(capi, options);
        if (dialog.TryOpen())
        {
            modal = dialog;
        }
        else
        {
            onCancel?.Invoke();
        }
    }

    /// <summary>Navigates to a page (after a confirm, e.g. developer mode on → the developer page).</summary>
    internal void ShowPage(string id)
    {
        pageId = id;
        query = "";
        keepScroll = 0f;
    }

    /// <summary>Our composer was disposed: by the escape menu (home screen / closed) a confirm modal closes too; not by our own rebuild.</summary>
    private void OnComposerDisposed()
    {
        if (!composing)
        {
            modal?.Close(UixModalCloseReason.Programmatic);
        }
    }

    /// <summary>
    /// Invisible per-frame hook added to the window composer: runs <see cref="Tick"/> and closes an open confirm modal when the
    /// composer is disposed (escape menu home / closed).
    /// </summary>
    private sealed class SettingsTicker : GuiElement
    {
        private readonly UixSettingsWindow window;

        public SettingsTicker(ICoreClientAPI capi, UixSettingsWindow window)
            : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
        {
            this.window = window;
        }

        public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

        public override void RenderInteractiveElements(float deltaTime)
        {
            try
            {
                window.Tick();
            }
            catch (Exception ex)
            {
                api.Logger.Warning("[BetterUIX] Settings window tick failed: {0}", ex.Message);
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            window.OnComposerDisposed();
        }
    }

    /// <summary>
    /// A <see cref="UixModalDialog"/> that works above the escape menu: the escape menu takes every input first (input order 0,
    /// captures all input), so this modal registers before it (input order -1), draws above it and captures all input itself;
    /// Escape closes the modal (not the escape menu).
    /// </summary>
    private sealed class SettingsConfirmModal : UixModalDialog
    {
        public SettingsConfirmModal(ICoreClientAPI capi, UixModalOptions options)
            : base(capi, options)
        {
        }

        public override double InputOrder => -1;

        public override double DrawOrder => 0.95;

        public override bool CaptureAllInputs() => IsOpened();

        public override bool CaptureRawMouse() => IsOpened();

        public override bool DisableMouseGrab => true;

        public override void OnKeyDown(KeyEvent args)
        {
            if (args.KeyCode == (int)GlKeys.Escape)
            {
                if (!UixPopups.HandleEscape())
                {
                    Close(UixModalCloseReason.Escape);
                }
                args.Handled = true;
                return;
            }
            base.OnKeyDown(args);
            args.Handled = true;
        }

        public override void OnKeyUp(KeyEvent args)
        {
            base.OnKeyUp(args);
            args.Handled = true;
        }

        public override void OnKeyPress(KeyEvent args)
        {
            base.OnKeyPress(args);
            args.Handled = true;
        }
    }
}
