using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using OpenTK.Graphics.OpenGL;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>A button of a world edit modal.</summary>
internal sealed record WorldEditModalButton(string Text, UixButtonVariant Variant, Action Run, UixIcon? Icon = null);

/// <summary>A world edit modal (the Worlds window's modal: scrim + dialog card): title, text, optional muted note, buttons.</summary>
internal sealed record WorldEditModal(string Title, WorldsGlyph? Glyph, string Text, string? Note, WorldEditModalButton? Left,
    IReadOnlyList<WorldEditModalButton> Right, bool Wide = false, Action? OnEscape = null);

/// <summary>A footer button: utilities go left (icon-only when the row is compact), the rest right (the primary last).</summary>
internal sealed record WorldEditFooterButton(float Width, string Label, UixIcon? Icon, UixButtonVariant Variant, Action Run, bool Enabled = true,
    string? Tooltip = null, string? Key = null);

/// <summary>
/// Base of the world edit views (main menu round 2, decision 12): a vanilla world sub-screen (Modify World, Customize Playstyle,
/// Create New World) shown INSIDE the Worlds window. The vanilla screen object stays the current screen and keeps all its data and
/// handlers (and BetterMods' patches on them); after vanilla built its GUI (<see cref="MainMenuWorldEditFeature"/>'s postfix on the
/// screen's init method) the view replaces <see cref="GuiScreen.ElementComposer"/> with the Worlds window shell (title bar
/// "Worlds" + close, a header row in the tab strip slot: back button, title, context; the Worlds footer) built from BetterUIX
/// controls, keeping every element key vanilla or BetterMods reads (text inputs, hover texts, bounds fields).
/// <para>
/// The feature's patches route the screen's frame and input here: deferred actions and rebuilds run at the start of the next frame
/// (a composer is never disposed while it delivers the event that asked for the rebuild), the in-window modal composer takes every
/// input while open and renders above the window. Escape (vanilla's own back handler, patched) goes one level: modal, then the
/// view's <see cref="Back"/> (unsaved changes ask first). Crash containment: every entry point is guarded by the feature (log once,
/// world edit off for the activation, vanilla screen rebuilt in place).
/// </para>
/// <para>
/// A view that <see cref="PresentAsDialog"/> (Customize Playstyle, <see cref="UixVanillaUiConfig.CustomizePlaystyleAsDialog"/>) is a
/// modal dialog instead: the PARENT screen's view renders its window frozen first (no input, no hover, rebuilt only when the size,
/// GUI scale or theme changed or vanilla disposed it), the depth buffer is cleared, then this view's composer draws a scrim over the
/// window and a card (<see cref="UixCustomizeDialogLayout"/>) with the header (title, context, badge, X = <see cref="Back"/>), the
/// content and the footer. The in-window modal layer (discard / paste prompts) still stacks above it. A failing frozen render only
/// switches the backdrop off (logged once).
/// </para>
/// </summary>
internal abstract class WorldEditView
{
    private readonly Queue<Action> deferred = new();
    private GuiComposer? modalComposer;
    private bool modalPending;
    private bool composePending;
    private bool overlaysOpened;
    private bool frameOk;
    private int seenVersion = -1;
    private float composedScale;
    private int composedWidth;
    private int composedHeight;
    private float composedSidebar;
    private int tabIndex;
    private bool backdropFailed;

    protected WorldEditView(GuiScreen screen)
    {
        Screen = screen;
    }

    /// <summary>The vanilla screen this view draws.</summary>
    public GuiScreen Screen { get; }

    protected ScreenManager Manager => Screen.ScreenManager;

    protected ICoreClientAPI Api => Manager.api;

    /// <summary>The composer name (vanilla's own, so vanilla's Dispose(name) and the next Create dispose ours).</summary>
    protected abstract string ComposerName { get; }

    /// <summary>The window rect (screen GUI units) of the last compose.</summary>
    protected UixRect WindowRect { get; private set; }

    /// <summary>The shell geometry (window units) of the last compose.</summary>
    protected UixWorldEditShell Shell { get; private set; }

    protected WorldEditHeaderElement? Header { get; private set; }

    /// <summary>The open modal (null = none).</summary>
    protected WorldEditModal? Modal { get; private set; }

    /// <summary>An element key to focus after the next compose.</summary>
    protected string? FocusAfterCompose { get; set; }

    private GuiComposer? ActiveModal => Modal is not null ? modalComposer : null;

    /// <summary>True = this view is a modal dialog over its parent screen's frozen window (see the class remarks).</summary>
    protected virtual bool PresentAsDialog => false;

    protected static string T(string key, string fallback) => MainMenuUi.Text("betteruix:" + key, fallback);

    protected static string L(string key, params object[] args) => Lang.Get(key, args);

    /// <summary>The game's translation of <paramref name="key"/>, unformatted (<see cref="UixLang"/>), or <paramref name="fallback"/>.</summary>
    protected static string LangOr(string key, string fallback) => UixLang.Template(key, fallback);

    protected static ElementBounds B(UixRect r) => ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);

    // ------------------------------------------------------------------ compose

    /// <summary>Rebuilds the window now (vanilla init postfix, deferred rebuilds). Throws when the runtime is missing (the feature falls back).</summary>
    public void Compose()
    {
        if (!MainMenuUi.TryGetRuntime(Api, out UixRuntime? runtime))
        {
            throw new InvalidOperationException("the BetterUIX runtime is not available on the main menu");
        }
        UixTheme theme = runtime.Theme;
        float scale = MainMenuUi.GuiScale;
        int screenW = Manager.GamePlatform.WindowSize.Width;
        int screenH = Manager.GamePlatform.WindowSize.Height;
        float sidebar = MainMenuLeftPatch.SidebarWidth > 0f ? MainMenuLeftPatch.SidebarWidth : (float)UixModsScreenLayout.MenuColumn * scale;
        float barH = MainMenuLeftPatch.IsLive ? Math.Min(screenH, UixMainMenuScreenLayout.BarHeight * scale) : 0f;
        UixRect window = UixWorldsWindowLayout.WindowRect(screenW, screenH, scale, sidebar, barH);
        WindowRect = window;
        composedScale = scale;
        composedWidth = screenW;
        composedHeight = screenH;
        composedSidebar = sidebar;
        float w = window.Width;
        float h = window.Height;
        bool dialog = PresentAsDialog;
        UixWorldEditDialog dialogGeometry = UixCustomizeDialogLayout.Dialog(w, h);
        string back = BackLabel();
        // The back button's design width grows to its label at the drawn font (UI font weight included, UixRowFit.Grow).
        UixWorldEditShell shell = dialog ? dialogGeometry.Shell
            : UixWorldEditLayout.Shell(w, h, (float)UixButton.MeasureWidth(back, UixIcon.ChevronLeft, UixButtonSize.Md, theme));
        Shell = shell;

        BeforeCompose();
        // GuiComposers.Create disposes the previous composer of this name (vanilla's, or our previous build).
        GuiComposer c = ScreenManager.GuiComposers.Create(ComposerName, ElementBounds.Fixed(window.X, window.Y, w, h));
        string backTip = string.Format(T("worlds-edit-back-tip", "Back to {0} (Escape)"), back);
        if (dialog)
        {
            c.AddInteractiveElement(new WorldEditDialogFrameElement(Api, ElementBounds.Fixed(0, 0, w, h), dialogGeometry.Card), "we-dialog");
        }
        else
        {
            var shellElement = new WorldsShellElement(Api, ElementBounds.Fixed(0, 0, w, h), T("worlds-title", "Worlds"), Array.Empty<WorldsTab>(), -1,
                UixWorldsWindowLayout.Shell(w, h))
            {
                OnClose = () => Defer(Close),
            };
            c.AddInteractiveElement(shellElement, "we-shell");
        }
        Header = new WorldEditHeaderElement(Api, ElementBounds.Fixed(0, 0, w, h), shell, Title());
        c.AddInteractiveElement(Header, "we-header");
        UpdateHeader(Header);
        if (dialog)
        {
            // The dialog's X goes back one level like Escape and Cancel (unsaved changes ask first), never home.
            c.AddUixButton("", () => { Defer(Back); return true; }, B(dialogGeometry.Close), UixButtonVariant.Ghost, size: UixButtonSize.Sm,
                icon: UixIcon.Close, key: "we-dialog-close");
            c.AddUixTooltipForLast(backTip);
        }
        else
        {
            c.AddUixButton(back, () => { Defer(Back); return true; }, B(shell.Back), UixButtonVariant.Ghost, icon: UixIcon.ChevronLeft, key: "we-back");
            c.AddUixTooltipForLast(backTip);
        }

        ComposeContent(c, theme);
        AddFooter(c, theme);
        c.Compose(focusFirstElement: false);
        Screen.ElementComposer = c;
        tabIndex = 0;
        AfterCompose(c);
        seenVersion = MainMenuUi.Version;
        composePending = false;
        if (FocusAfterCompose is { } focus)
        {
            FocusAfterCompose = null;
            Focus(c, focus);
        }
        if (Modal is not null)
        {
            ComposeModal();
        }
    }

    /// <summary>
    /// A rebuild the view asked for (state change, theme switch, resize). Default: <see cref="Compose"/>. Create New World rebuilds through
    /// vanilla's InitGui instead, so BetterMods' postfix adds its playstyle buttons again.
    /// </summary>
    protected virtual void Rebuild() => Compose();

    /// <summary>Before the composer is replaced: read what must survive from the current one (typed texts, hover texts).</summary>
    protected virtual void BeforeCompose()
    {
    }

    /// <summary>After the new composer is the screen's: wire vanilla keys, set texts.</summary>
    protected virtual void AfterCompose(GuiComposer composer)
    {
    }

    protected abstract string Title();

    protected abstract string BackLabel();

    /// <summary>Sets the header's context text, badge and lock (also called when the state changes without a rebuild).</summary>
    protected abstract void UpdateHeader(WorldEditHeaderElement header);

    protected abstract void ComposeContent(GuiComposer c, UixTheme theme);

    protected abstract IReadOnlyList<WorldEditFooterButton> FooterLeft();

    protected abstract IReadOnlyList<WorldEditFooterButton> FooterRight();

    private void AddFooter(GuiComposer c, UixTheme theme)
    {
        IReadOnlyList<WorldEditFooterButton> left = FooterLeft();
        IReadOnlyList<WorldEditFooterButton> right = FooterRight();
        // As the Worlds footer: the design widths are minimums, grown to each label at the drawn font (the player's UI font weight
        // included), so a heavier weight widens the buttons instead of cutting the labels; the right group is squeezed only when the
        // row cannot hold it even with the utilities collapsed (UixRowFit).
        float Measure(WorldEditFooterButton b) => (float)UixButton.MeasureWidth(b.Label, b.Icon, UixButtonSize.Md, theme);
        float[] leftWidths = left.Select(b => UixRowFit.Grow(b.Width, Measure(b))).ToArray();
        float[] rightRequired = right.Select(Measure).ToArray();
        float[] rightWidths = UixRowFit.Grow(right.Select(b => b.Width).ToArray(), rightRequired);
        UixWorldsFooter layout = UixWorldsWindowLayout.Footer(Shell.Footer, leftWidths, rightWidths, rightRequired);
        for (int i = 0; i < left.Count; i++)
        {
            WorldEditFooterButton b = left[i];
            Action run = b.Run;
            c.AddUixButton(layout.Compact ? "" : b.Label, () => { Defer(run); return true; }, B(layout.Left[i]), b.Variant, enabled: b.Enabled, icon: b.Icon,
                key: b.Key ?? "we-left-" + i);
            string? tip = layout.Compact ? (b.Tooltip is null ? b.Label : b.Label + ": " + b.Tooltip) : b.Tooltip;
            if (!string.IsNullOrEmpty(tip))
            {
                c.AddUixTooltipForLast(tip);
            }
        }
        for (int i = 0; i < right.Count; i++)
        {
            WorldEditFooterButton b = right[i];
            Action run = b.Run;
            c.AddUixButton(b.Label, () => { Defer(run); return true; }, B(layout.Right[i]), b.Variant, enabled: b.Enabled, icon: b.Icon,
                key: b.Key ?? "we-right-" + i);
            if (!string.IsNullOrEmpty(b.Tooltip))
            {
                c.AddUixTooltipForLast(b.Tooltip);
            }
        }
    }

    /// <summary>Rebuilds the window at the start of the next frame (optionally focusing an element key afterwards).</summary>
    protected void RequestCompose(string? focus = null)
    {
        composePending = true;
        if (focus is not null)
        {
            FocusAfterCompose = focus;
        }
    }

    /// <summary>Runs <paramref name="action"/> at the start of the next frame (button handlers: never swap screens or composers inline).</summary>
    protected void Defer(Action action) => deferred.Enqueue(action);

    /// <summary>Moves the composer's keyboard focus to the element <paramref name="key"/> (its tab index, like Tab would).</summary>
    protected static void Focus(GuiComposer? composer, string key)
    {
        if (composer?.GetElement(key) is { Focusable: true } element)
        {
            composer.FocusElement(element.TabIndex);
        }
    }

    // ------------------------------------------------------------------ navigation

    /// <summary>Back one level (header back button, Escape without a modal): the view asks about unsaved changes, then runs vanilla's back.</summary>
    protected abstract void Back();

    /// <summary>The close icon (= home): asks about unsaved changes first like <see cref="Back"/>, nothing is saved.</summary>
    protected virtual void Close() => GoHome();

    protected void GoHome()
    {
        CloseModal(recompose: false);
        HideTip();
        MainMenuUi.GoHome(Manager);
    }

    /// <summary>The "Discard changes?" modal (decision 6): Keep editing closes it, Discard runs <paramref name="discard"/>.</summary>
    protected void AskDiscard(Action discard)
    {
        OpenModal(new WorldEditModal(
            T("worlds-edit-discard-title", "Discard changes?"),
            WorldsGlyph.Of(UixIcon.AlertTriangle),
            T("worlds-edit-discard-text", "You have unsaved changes. Leave without saving them?"),
            null,
            new WorldEditModalButton(T("worlds-edit-keep", "Keep editing"), UixButtonVariant.Outline, () => CloseModal()),
            new[] { new WorldEditModalButton(T("worlds-edit-discard", "Discard"), UixButtonVariant.Danger, () => { CloseModal(recompose: false); Defer(discard); }) }));
    }

    /// <summary>Shows a vanilla action's failure (logged) in a message modal instead of losing the window.</summary>
    protected void ShowError(string what, Exception ex)
    {
        MainMenuHost.Logger.Warning("[BetterUIX] {0}: {1} failed: {2}", MainMenuWorldEditFeature.Name, what, ex);
        OpenModal(new WorldEditModal(
            T("worlds-edit-error-title", "Something went wrong"),
            WorldsGlyph.Of(UixIcon.XCircle),
            ex.Message,
            T("worlds-edit-error-note", "Details are in the client log."),
            null,
            new[] { new WorldEditModalButton(T("worlds-ok", "Ok"), UixButtonVariant.Primary, () => CloseModal()) }));
    }

    /// <summary>Runs a vanilla action (save, backup, create, ...); its failure is shown in a modal (the window stays).</summary>
    protected void RunVanilla(string what, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            ShowError(what, ex);
        }
    }

    // ------------------------------------------------------------------ modals

    protected void OpenModal(WorldEditModal modal)
    {
        HideTip();
        Screen.ElementComposer?.UnfocusOwnElements();
        Modal = modal;
        modalPending = true;
    }

    protected void CloseModal(bool recompose = false)
    {
        Modal = null;
        modalPending = false;
        if (recompose)
        {
            RequestCompose();
        }
    }

    private void ComposeModal()
    {
        modalPending = false;
        modalComposer = null;
        if (Modal is null || !MainMenuUi.TryGetRuntime(Api, out UixRuntime? runtime))
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        WorldEditModal m = Modal;
        float w = WindowRect.Width;
        float h = WindowRect.Height;
        float pad = UixWorldsModalLayout.Padding;
        float gap = UixWorldsModalLayout.RowGap;
        float titleBarH = UixDialogShellLayout.TitleBarHeight;
        var scrim = new UixRect(0f, titleBarH, w, Math.Max(0f, h - titleBarH));
        // D17 presets (SP-05): wide questions M, confirmations S; clamped to the scrim minus the modal margin on both axes.
        float cardW = UixModalLayout.Width(m.Wide ? UixWorldsModalLayout.FormWidth : UixWorldsModalLayout.ConfirmWidth, scrim.Width);
        float inner = cardW - 2f * pad;
        float y = WorldsModalElement.BodyTop(theme);
        var blocks = new List<WorldsModalText>();
        float th = WorldsModalElement.MeasureHeight(m.Text, inner, theme);
        blocks.Add(new WorldsModalText(m.Text, new UixRect(pad, y, inner, 0f)));
        y += th + gap;
        if (!string.IsNullOrEmpty(m.Note))
        {
            float nh = WorldsModalElement.MeasureHeight(m.Note, inner, theme, small: true);
            blocks.Add(new WorldsModalText(m.Note, new UixRect(pad, y, inner, 0f), Muted: true, Small: true));
            y += nh + gap;
        }
        y += UixWorldsModalLayout.FooterGap;
        float bh = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float leftW = m.Left is { } l0 ? (float)UixButton.MeasureWidth(l0.Text, l0.Icon, UixButtonSize.Md, theme) : 0f;
        var rightWidths = new float[m.Right.Count];
        for (int i = 0; i < m.Right.Count; i++)
        {
            rightWidths[i] = (float)UixButton.MeasureWidth(m.Right[i].Text, m.Right[i].Icon, UixButtonSize.Md, theme);
        }
        // SP-05: the footer never overlaps (one row while it fits, else full-width rows); the card is clamped to the scrim and, when
        // clamped, keeps its footer at the bottom and clips the body above it.
        UixWorldsModalFooter footer = UixWorldsModalLayout.Footer(cardW, leftW, rightWidths, bh);
        UixRect card = UixWorldsModalLayout.Card(cardW, y + footer.Height + pad, scrim);
        float buttonsY = card.Height - pad - footer.Height;

        GuiComposer c = ScreenManager.GuiComposers.Create(ComposerName + "-modal", ElementBounds.Fixed(WindowRect.X, WindowRect.Y, w, h));
        c.AddInteractiveElement(new WorldsModalElement(Api, ElementBounds.Fixed(0, 0, w, h), scrim, card, m.Title, m.Glyph, blocks, buttonsY), "modal");
        if (m.Left is { } left)
        {
            UixRect lr = footer.Left;
            Action run = left.Run;
            c.AddUixButton(left.Text, () => { Defer(run); return true; }, ElementBounds.Fixed(card.X + lr.X, card.Y + buttonsY + lr.Y, lr.Width, lr.Height),
                left.Variant, icon: left.Icon, key: "m-left");
        }
        for (int i = m.Right.Count - 1; i >= 0; i--)
        {
            WorldEditModalButton b = m.Right[i];
            UixRect br = footer.Right[i];
            Action run = b.Run;
            c.AddUixButton(b.Text, () => { Defer(run); return true; }, ElementBounds.Fixed(card.X + br.X, card.Y + buttonsY + br.Y, br.Width, br.Height),
                b.Variant, icon: b.Icon, key: i == m.Right.Count - 1 ? "m-primary" : "m-right-" + i);
        }
        c.Compose(focusFirstElement: false);
        modalComposer = c;
    }

    private void ModalPrimary()
    {
        if (ActiveModal?.GetElement("m-primary") is UixButton button && button.Enabled)
        {
            button.OnClick?.Invoke();
        }
    }

    // ------------------------------------------------------------------ hover text (optional, per view)

    /// <summary>Hides the view's own hover text (Create New World's playstyle summary).</summary>
    protected virtual void HideTip()
    {
    }

    /// <summary>Per-frame work before the window renders (hover text timing, search debounce).</summary>
    protected virtual void Tick()
    {
    }

    /// <summary>Renders the view's extra layer above the window (hover text) when no modal is open.</summary>
    protected virtual void RenderExtras(float dt)
    {
    }

    // ------------------------------------------------------------------ frame (called by the feature's GuiScreen patches)

    /// <summary>
    /// Before vanilla's GuiScreen render: deferred actions, rebuilds, modal; a dialog view draws its parent's frozen window first.
    /// False = skip the frame (the screen was left).
    /// </summary>
    public bool BeforeRender(float dt)
    {
        frameOk = false;
        int guard = deferred.Count;
        while (guard-- > 0 && deferred.Count > 0)
        {
            Action action = deferred.Dequeue();
            action();
            if (!Screen.IsOpened)
            {
                deferred.Clear();
                return false;
            }
        }
        if (MainMenuUi.Poll(Api, ref seenVersion) || SizeChanged() || composePending)
        {
            composePending = false;
            Rebuild();
        }
        if (Screen.ElementComposer is null)
        {
            return false;
        }
        if (Modal is null && modalComposer is not null)
        {
            modalComposer.Dispose();
            modalComposer = null;
        }
        if (Modal is not null && (modalPending || modalComposer is null))
        {
            ComposeModal();
        }
        if (Modal is null)
        {
            Tick();
        }
        if (PresentAsDialog)
        {
            RenderBackdrop(dt);
        }
        if (ActiveModal is not null)
        {
            // The window underneath ignores the pointer while the modal is open (Uix hover).
            UixOverlays.ModalOpened();
            overlaysOpened = true;
        }
        frameOk = true;
        return true;
    }

    /// <summary>A dialog view: the parent screen's window, frozen, under this view's scrim (switched off on its first failure).</summary>
    private void RenderBackdrop(float dt)
    {
        if (backdropFailed || !MainMenuWorldEditFeature.TryGetView(Screen.ParentScreen, out WorldEditView? parent) || ReferenceEquals(parent, this))
        {
            return;
        }
        try
        {
            parent.RenderFrozen(dt);
        }
        catch (Exception ex)
        {
            backdropFailed = true;
            MainMenuScreenGuard.Report(MainMenuWorldEditFeature.Name, "rendering the frozen window under Customize", ex);
        }
    }

    /// <summary>
    /// This (not current) view's window as a frozen backdrop: rebuilt when vanilla disposed its composer (Modify World disposes it
    /// when Customize opens, a GUI scale change disposes New World's) or the size / theme changed; drawn with every Uix element's
    /// pointer covered (no hover, no tooltips); then the depth buffer is cleared so the dialog draws over all of it.
    /// </summary>
    internal void RenderFrozen(float dt)
    {
        if (Screen.ElementComposer is not { Composed: true } || SizeChanged() || MainMenuUi.Poll(Api, ref seenVersion))
        {
            // Our own build, not vanilla's init: the screen is not the current one, so the init postfixes stand aside.
            Compose();
        }
        if (Screen.ElementComposer is not { Composed: true } frozen)
        {
            return;
        }
        UixOverlays.ModalOpened();
        try
        {
            frozen.Render(dt);
        }
        finally
        {
            UixOverlays.ModalClosed();
        }
        float far = 20000f;
        GL.ClearBuffer(ClearBuffer.Depth, 0, ref far);
    }

    /// <summary>After vanilla's render: the modal layer above the window, else the view's hover text.</summary>
    public void AfterRender(float dt)
    {
        try
        {
            if (!frameOk || !Screen.IsOpened)
            {
                return;
            }
            if (ActiveModal is { } modal)
            {
                using (UixOverlays.EnterLayer(1))
                {
                    modal.Render(dt);
                    modal.PostRender(dt);
                }
            }
            else
            {
                RenderExtras(dt);
            }
        }
        finally
        {
            EndRender();
        }
    }

    /// <summary>Balances <see cref="UixOverlays.ModalOpened"/> (also from the render finalizer when vanilla's render threw).</summary>
    public void EndRender()
    {
        if (overlaysOpened)
        {
            overlaysOpened = false;
            UixOverlays.ModalClosed();
        }
    }

    private bool SizeChanged()
    {
        float scale = MainMenuUi.GuiScale;
        float sidebar = MainMenuLeftPatch.SidebarWidth > 0f ? MainMenuLeftPatch.SidebarWidth : (float)UixModsScreenLayout.MenuColumn * scale;
        return scale != composedScale || Manager.GamePlatform.WindowSize.Width != composedWidth
            || Manager.GamePlatform.WindowSize.Height != composedHeight || Math.Abs(sidebar - composedSidebar) > 0.5f;
    }

    // ------------------------------------------------------------------ input (true = handled here, skip vanilla)

    public bool MouseDown(MouseEvent e)
    {
        HideTip();
        if (ActiveModal is { } modal)
        {
            modal.OnMouseDown(e);
            return true;
        }
        return false;
    }

    public bool MouseUp(MouseEvent e)
    {
        if (ActiveModal is { } modal)
        {
            modal.OnMouseUp(e);
            return true;
        }
        return false;
    }

    public bool MouseMove(MouseEvent e)
    {
        if (ActiveModal is { } modal)
        {
            modal.OnMouseMove(e);
            return true;
        }
        return false;
    }

    public bool MouseWheel(MouseWheelEventArgs e)
    {
        HideTip();
        if (ActiveModal is { } modal)
        {
            modal.OnMouseWheel(e);
            return true;
        }
        return false;
    }

    public bool KeyPress(KeyEvent e)
    {
        if (ActiveModal is { } modal)
        {
            modal.OnKeyPress(e);
            return true;
        }
        return false;
    }

    /// <summary>A key down: the modal first (Enter = its primary, Tab cycles), else the view's own keys; true = handled here.</summary>
    public bool KeyDown(KeyEvent e)
    {
        if (ActiveModal is { } modal)
        {
            bool enter = e.KeyCode is (int)GlKeys.Enter or (int)GlKeys.KeypadEnter;
            modal.OnKeyDown(e, haveFocus: true);
            if (!e.Handled && enter)
            {
                e.Handled = true;
                ModalPrimary();
            }
            else if (!e.Handled && e.KeyCode == (int)GlKeys.Tab)
            {
                int index = modal.CurrentTabIndexElement is { } current ? current.TabIndex + 1 : 0;
                if (!modal.FocusElement(index))
                {
                    modal.FocusElement(0);
                }
                e.Handled = true;
            }
            return true;
        }
        return KeyDownCore(e);
    }

    /// <summary>The view's own keys while no modal is open (before vanilla's handling); true = handled.</summary>
    protected virtual bool KeyDownCore(KeyEvent e) => false;

    /// <summary>
    /// <c>GuiScreen.OnKeyDown</c>'s behaviour for views whose vanilla screen overrides OnKeyDown (Customize): the composer, then Tab
    /// moves the focus.
    /// </summary>
    protected void BaseKeyDown(KeyEvent e)
    {
        GuiComposer? c = Screen.ElementComposer;
        c?.OnKeyDown(e, haveFocus: true);
        if (c is not null && !e.Handled && e.KeyCode == (int)GlKeys.Tab)
        {
            c.FocusElement(++tabIndex);
            if (tabIndex > c.MaxTabIndex)
            {
                c.FocusElement(0);
                tabIndex = 0;
            }
            e.Handled = true;
        }
    }

    /// <summary>Escape (vanilla's back handler, patched): the modal first, else <see cref="Back"/>.</summary>
    public void BackPressed()
    {
        // An open select list / menu closes first (Uix popups are not vanilla dropdowns, so the Escape patch does not see them).
        if (UixPopups.HandleEscape())
        {
            return;
        }
        if (Modal is not null)
        {
            if (Modal.OnEscape is { } escape)
            {
                escape();
            }
            else
            {
                CloseModal();
            }
            return;
        }
        Defer(Back);
    }

    /// <summary>Drops the view's own composers (fallback to vanilla, patches removed).</summary>
    public virtual void Detach()
    {
        HideTip();
        deferred.Clear();
        Modal = null;
        try
        {
            modalComposer?.Dispose();
        }
        catch (Exception)
        {
            // Best effort.
        }
        modalComposer = null;
        EndRender();
    }
}
