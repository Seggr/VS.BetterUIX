using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.SettingsScreen;

/// <summary>
/// The settings window's confirm modal on the main menu (developer mode, reset controls). The menu has no dialog manager
/// (<c>MainMenuGuiAPI.LoadedGuis</c> throws), so <see cref="UixModalDialog"/> cannot open there: this is the same modal surface
/// (<see cref="UixModalContent"/>: card, title bar, close button, body, footer actions) in its own composer, rendered and fed input
/// by <see cref="GuiScreenUixSettings"/> on top of the window and the menu. Same behaviour as the in-game modal: backdrop in the
/// overlay colour, fade / scale in and out, drag by the title bar, Escape (after an open popup) / close / backdrop / an action close
/// it, everything below is covered (<see cref="UixOverlays"/>), every input goes to it while open.
/// </summary>
internal sealed class MainMenuSettingsConfirm
{
    private const string ComposerKey = "betteruix-mmsettings-confirm";

    private readonly ICoreClientAPI capi;
    private readonly GuiComposerManager composers;
    private readonly UixModalOptions options;
    private readonly AnimatedValue<float> openness = AnimatedValue.Float(0f);
    private GuiComposer? composer;
    private UixModalParts? parts;
    private bool closing;
    private bool finished;
    private int layer;
    private UixModalCloseReason reason = UixModalCloseReason.Programmatic;

    private MainMenuSettingsConfirm(ICoreClientAPI capi, GuiComposerManager composers, UixModalOptions options)
    {
        this.capi = capi;
        this.composers = composers;
        this.options = options;
    }

    /// <summary>True until the modal has closed (closing animation included).</summary>
    public bool IsOpen => !finished;

    /// <summary>Composes and opens the modal; null when it failed to compose (logged).</summary>
    public static MainMenuSettingsConfirm? Open(ICoreClientAPI capi, GuiComposerManager composers, UixModalOptions options)
    {
        var modal = new MainMenuSettingsConfirm(capi, composers, options);
        try
        {
            modal.Compose();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Error("[BetterUIX] Main menu settings: confirm '{0}' failed to compose: {1}", options.Title, ex);
            modal.DisposeComposer();
            return null;
        }
        modal.layer = UixOverlays.ModalOpened();
        UixPopups.CloseAll();
        UixMotion motion = (UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark).Motion;
        modal.openness.SnapTo(0f);
        modal.openness.AnimateTo(1f, motion.Seconds(UixDuration.Slow), UixEasing.Resolve(motion.EasingEmphasized));
        return modal;
    }

    private void Compose()
    {
        float scale = MainMenuUi.GuiScale;
        double screenW = capi.Render.FrameWidth / scale;
        double screenH = capi.Render.FrameHeight / scale;
        GuiComposer c = composers.Create(ComposerKey, ElementBounds.Fixed(0, 0, screenW, screenH));
        composer = c;
        parts = UixModalContent.Compose(c, 0, 0, screenW, options, Close, interactive: true);
        (float x, float y) = UixDragLogic.Center((float)parts.Width, (float)parts.Height, (float)screenW, (float)screenH);
        parts.Panel.fixedX = x;
        parts.Panel.fixedY = y;
        parts.TitleBar.OnDrag = MoveBy;
        c.Compose(focusFirstElement: false);

        GuiElement? focus = options.FocusKey is not null ? c.GetElement(options.FocusKey) : null;
        focus ??= parts.Actions.Count > 0 ? parts.Actions[0] : null;
        if (focus is not null && focus.Focusable)
        {
            c.FocusElement(focus.TabIndex);
        }
    }

    /// <summary>Moves the modal by an unscaled delta, clamped to the screen.</summary>
    private void MoveBy(double dx, double dy)
    {
        if (parts is null || closing)
        {
            return;
        }
        float scale = MainMenuUi.GuiScale;
        (float x, float y) = UixDragLogic.Clamp((float)(parts.Panel.fixedX + dx), (float)(parts.Panel.fixedY + dy),
            (float)parts.Width, capi.Render.FrameWidth / scale, capi.Render.FrameHeight / scale);
        parts.Panel.fixedX = x;
        parts.Panel.fixedY = y;
        parts.Panel.CalcWorldBounds();
        UixPopups.CloseAll();
    }

    /// <summary>Starts the closing animation; <see cref="UixModalOptions.OnClosed"/> runs when it ends.</summary>
    public void Close(UixModalCloseReason why)
    {
        if (closing || finished)
        {
            return;
        }
        closing = true;
        reason = why;
        UixPopups.CloseAll();
        UixMotion motion = (UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark).Motion;
        openness.AnimateTo(0f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingStandard));
    }

    /// <summary>Closes at once (screen left / rebuilt / gone vanilla), without the animation.</summary>
    public void CloseNow()
    {
        if (!finished)
        {
            Finish();
        }
    }

    private void Finish()
    {
        finished = true;
        closing = true;
        UixOverlays.ModalClosed();
        UixPopups.CloseAll();
        DisposeComposer();
        try
        {
            options.OnClosed?.Invoke(reason);
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu settings: confirm close handler failed: {0}", ex);
        }
    }

    private void DisposeComposer()
    {
        GuiComposer? c = composer;
        composer = null;
        if (c is null)
        {
            return;
        }
        if (composers.Composers.TryGetValue(ComposerKey, out GuiComposer? registered) && ReferenceEquals(registered, c))
        {
            composers.Dispose(ComposerKey);
        }
        else
        {
            c.Dispose();
        }
    }

    /// <summary>Draws the backdrop and the modal over everything (after the screen rendered).</summary>
    public void Render(float deltaTime)
    {
        if (finished)
        {
            return;
        }
        UixRuntime? runtime = UixRuntime.Current;
        GuiComposer? c = composer;
        if (runtime is null || c is null || parts is null)
        {
            Finish();
            return;
        }
        openness.Update(deltaTime);
        float p = Math.Clamp(openness.Value, 0f, 1f);
        if (closing && p <= 0.001f)
        {
            Finish();
            return;
        }

        UixTheme theme = runtime.Theme;
        var screen = new UixRect(0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight);
        runtime.Shapes.Draw(UixShapeStyle.Solid(screen, theme.Colors.Overlay, 0f) with { Opacity = p }, UixZ.ModalScrim);

        float animScale = closing ? 0.97f + 0.03f * p : 0.95f + 0.05f * p;
        float rise = closing ? 0f : 8f * (1f - p) * MainMenuUi.GuiScale;
        ElementBounds panel = parts.Panel;
        float cx = (float)(panel.renderX + panel.OuterWidth * 0.5);
        float cy = (float)(panel.renderY + panel.OuterHeight * 0.5);
        IRenderAPI render = capi.Render;
        render.GlPushMatrix();
        try
        {
            render.GlTranslate(cx, cy + rise, 0f);
            // MainMenuRenderAPI inherits GlScale unimplemented (throws): UixSafeApi skips the scale there (the menu resets its model-view
            // matrix on every draw anyway, so the open animation is fade-only on the menu).
            UixSafeApi.GlScale(render, animScale, animScale, 1f);
            render.GlTranslate(-cx, -cy, 0f);
            using (UixOverlays.EnterLayer(layer, p))
            {
                c.Render(deltaTime);
                c.PostRender(deltaTime);
            }
        }
        finally
        {
            render.GlPopMatrix();
        }
    }

    private bool PanelContains(int x, int y)
    {
        if (parts is null)
        {
            return false;
        }
        ElementBounds p = parts.Panel;
        return x >= p.renderX && x < p.renderX + p.OuterWidth && y >= p.renderY && y < p.renderY + p.OuterHeight;
    }

    // ---------- Input (everything is handled while open) ----------

    public void OnKeyDown(KeyEvent args)
    {
        if (!closing && composer is { } c)
        {
            if (args.KeyCode == (int)GlKeys.Escape)
            {
                if (!UixPopups.HandleEscape())
                {
                    Close(UixModalCloseReason.Escape);
                }
            }
            else
            {
                c.OnKeyDown(args, haveFocus: true);
            }
        }
        args.Handled = true;
    }

    public void OnKeyUp(KeyEvent args)
    {
        composer?.OnKeyUp(args);
        args.Handled = true;
    }

    public void OnKeyPress(KeyEvent args)
    {
        if (!closing)
        {
            composer?.OnKeyPress(args);
        }
        args.Handled = true;
    }

    public void OnMouseDown(MouseEvent args)
    {
        if (!closing && composer is { } c)
        {
            bool popupWasOpen = UixPopups.AnyOpen;
            c.OnMouseDown(args);
            if (!args.Handled && options.CloseOnBackdrop && !PanelContains(args.X, args.Y) && !popupWasOpen)
            {
                Close(UixModalCloseReason.Backdrop);
            }
        }
        args.Handled = true;
    }

    public void OnMouseUp(MouseEvent args)
    {
        composer?.OnMouseUp(args);
        args.Handled = true;
    }

    public void OnMouseMove(MouseEvent args)
    {
        composer?.OnMouseMove(args);
        args.Handled = true;
    }

    public void OnMouseWheel(MouseWheelEventArgs args)
    {
        composer?.OnMouseWheel(args);
        args.SetHandled(true);
    }
}
