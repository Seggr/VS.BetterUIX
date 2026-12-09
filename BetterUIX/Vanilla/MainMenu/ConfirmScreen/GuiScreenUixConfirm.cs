using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using OpenTK.Graphics.OpenGL;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.ConfirmScreen;

/// <summary>
/// Vanilla's main-menu confirmation (<c>GuiScreenConfirmAction</c>) as a themed modal card over the menu (run 2 item m1,
/// <see cref="MainMenuConfirmFeature"/>). Loaded in place of the vanilla instance it wraps, with that instance's parent; same title,
/// VTML text (links keep working: <c>bettermods.link</c> colour), button texts and answer delegate as vanilla.
/// <para>
/// Look: the library's modal surface (<see cref="UixModalContent"/>: <c>card</c> at elevation 4, title bar with the question's icon
/// (<see cref="UixMainMenuConfirm.Classify"/>) and close button, body in the <c>label.muted</c> colour, footer Cancel (<c>button.outline</c>)
/// / Confirm (<c>button.primary</c>, <c>button.danger</c> for destructive answers; D8)), width by the D17 presets
/// (<see cref="UixMainMenuConfirm.PreferredWidth"/>), centred a little above the middle of the window, a long text scrolls
/// (<see cref="UixMainMenuConfirm.MaxBodyHeight"/>). The menu (home layer, sidebar) draws first, then the <c>modal.scrim</c> over the
/// whole window (sidebar included: it is a modal, the sidebar takes no input while it shows), then the card; it fades in like the
/// in-game modal. Rebuilt when the window size, GUI scale, theme or style registry changes.
/// </para>
/// <para>
/// Answers: Cancel, the close button and Escape answer false, Confirm answers true (then disabled, like vanilla's); the answer runs right
/// after the input event, outside BetterUIX's crash guard, so vanilla's handler behaves (and fails) exactly as vanilla. The modal
/// registers with <see cref="UixOverlays"/> only for the duration of its own frame, so a screen that is left without an answer (a link
/// opens another confirmation, the menu is rebuilt) never leaves a modal count behind.
/// </para>
/// <para>
/// Crash containment (DES-0012 main-menu lessons): every entry point vanilla's ScreenManager calls is guarded; a failure logs once,
/// switches the feature off and loads the wrapped vanilla instance (composed in its constructor, so it shows exactly like vanilla);
/// home when even that fails. Runtime gone or the feature off: the vanilla instance as well.
/// </para>
/// </summary>
internal sealed class GuiScreenUixConfirm : GuiScreen
{
    private const string ComposerPrefix = "betteruix-mmconfirm-";
    private const string BodyKey = "betteruix-mmconfirm-text";
    private static int instances;

    private readonly string composerKey = ComposerPrefix + (++instances);
    private readonly GuiScreen vanilla;
    private readonly MainMenuConfirmArgs args;
    private readonly UixMainMenuConfirmLook look;
    private readonly AnimatedValue<float> openness = AnimatedValue.Float(0f);
    private UixModalParts? parts;
    private GuiElementRichtext? body;
    private UixButton? confirmButton;
    private (int Width, int Height, float Scale, int Generation) builtFor;
    private int seenVersion = -1;
    private bool? pending;
    private bool confirmed;
    private bool opened;
    private bool released;

    public GuiScreenUixConfirm(ScreenManager screenManager, GuiScreen vanilla, MainMenuConfirmArgs args)
        : base(screenManager, vanilla.ParentScreen)
    {
        this.vanilla = vanilla;
        this.args = args;
        ShowMainMenu = true;
        System.Reflection.MethodInfo handler = args.Answer.Method;
        look = UixMainMenuConfirm.Classify(handler.DeclaringType?.FullName, handler.Name, args.ComposerSubcode);
    }

    /// <summary>Like vanilla's confirmation: the screen underneath (the parent) stays alive while the question shows.</summary>
    public override bool ShouldDisposePreviousScreen => false;

    private ICoreClientAPI? Api => MainMenuUi.Api(ScreenManager);

    // ---------- Showing ----------

    public override void OnScreenLoaded()
    {
        try
        {
            // GuiScreen's session-key check (may switch to the login screen).
            base.OnScreenLoaded();
            if (!IsOpened || released)
            {
                return;
            }
            ICoreClientAPI? api = Api;
            MainMenuUi.Poll(api, ref seenVersion);
            if (!MainMenuConfirmFeature.CanUseUix || !MainMenuUi.TryGetRuntime(api, out _))
            {
                HandBack();
                return;
            }
            if (parts is null || ElementComposer is null)
            {
                Build(api!);
            }
        }
        catch (Exception ex)
        {
            Crashed("opening", ex);
        }
    }

    /// <summary>(Re)composes the card for the current window, GUI scale, theme and style registry.</summary>
    private void Build(ICoreClientAPI api)
    {
        UixTheme theme = (UixRuntime.Current ?? throw new InvalidOperationException("no BetterUIX runtime on the menu")).Theme;
        float scale = MainMenuUi.GuiScale;
        int frameW = api.Render.FrameWidth;
        int frameH = api.Render.FrameHeight;
        float screenW = frameW / scale;
        float screenH = frameH / scale;

        float width = UixModalLayout.Width(UixMainMenuConfirm.PreferredWidth(args.Text), screenW);
        double bodyWidth = width - 2f * UixModalLayout.BodyPadding;
        float titleLine = UixTextTexture.Measure("Ag", UixTitleBar.TitleFont(theme)).Height / scale;
        float titleBar = MathF.Ceiling(UixModalLayout.TitleBarHeight(titleLine));
        float buttonH = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float maxBody = UixMainMenuConfirm.MaxBodyHeight(screenH, titleBar, buttonH);
        CairoFont font = BodyFont(theme);
        double bodyH = MeasureBody(api, font, theme, bodyWidth);
        if (bodyH > maxBody)
        {
            // It scrolls: UixModalContent narrows the body by the scrollbar gutter, so measure at that width.
            bodyH = MeasureBody(api, font, theme, bodyWidth - UixScrollView.Gutter);
        }

        UixMainMenuConfirmButton[] footer = UixMainMenuConfirm.Footer(args.OnlyCancel, look.Tone);
        var actions = new List<UixModalAction>(footer.Length);
        foreach (UixMainMenuConfirmButton button in footer)
        {
            bool value = button.Role == UixMainMenuConfirmRole.Confirm;
            string text = Lang.Get(value ? args.ConfirmText : args.CancelText);
            actions.Add(new UixModalAction(text, button.Variant, null, () =>
            {
                Answer(value);
                return false;
            }));
        }
        double measured = bodyH;
        var options = new UixModalOptions
        {
            Title = Lang.Get(args.Title),
            Icon = look.Icon,
            Width = width,
            ComposeBody = (c, w) => c.AddRichtext(Components(api, font, theme), ElementBounds.Fixed(0, 0, w, measured), BodyKey),
            BodyHeight = bodyH,
            MaxBodyHeight = maxBody,
            Actions = actions,
            CloseOnBackdrop = false,
            Draggable = false,
        };

        GuiComposer? previous = ElementComposer;
        parts = null;
        body = null;
        confirmButton = null;
        GuiComposer composer = ScreenManager.GuiComposers.Create(composerKey, ElementBounds.Fixed(0, 0, screenW, screenH));
        if (previous is not null && !ReferenceEquals(previous, composer))
        {
            // Create disposed the previous one already when it was registered under the same name.
            DisposeComposer(previous);
        }
        ElementComposer = composer;
        UixModalParts built = UixModalContent.Compose(composer, 0, 0, screenW, options, _ => Answer(false), interactive: true);
        (float x, float y) = UixDragLogic.Center((float)built.Width, (float)built.Height, screenW, screenH);
        built.Panel.fixedX = x;
        built.Panel.fixedY = y;
        composer.Compose(focusFirstElement: false);

        parts = built;
        body = composer.GetElement(BodyKey) as GuiElementRichtext;
        for (int i = 0; i < footer.Length && i < built.Actions.Count; i++)
        {
            if (footer[i].Role == UixMainMenuConfirmRole.Confirm)
            {
                confirmButton = built.Actions[i];
                confirmButton.Enabled = !confirmed;
            }
        }
        // Vanilla focuses its first button (Cancel): Enter never confirms a question by accident.
        if (built.Actions.Count > 0 && built.Actions[0].Focusable)
        {
            composer.FocusElement(built.Actions[0].TabIndex);
        }
        builtFor = (frameW, frameH, scale, UixStyleRegistry.Generation);
        if (!opened)
        {
            opened = true;
            UixMotion motion = theme.Motion;
            openness.SnapTo(0f);
            openness.AnimateTo(1f, motion.Seconds(UixDuration.Slow), UixEasing.Resolve(motion.EasingEmphasized));
        }
    }

    /// <summary>The body font: the label base size and weight in the <c>label.muted</c> colour (the modal's default body look).</summary>
    private static CairoFont BodyFont(UixTheme theme)
        => UixLabel.Font(theme, UixTextSize.Base, null).Clone().WithColor(UixFormStyles.MutedTextColor(theme).ToDoubles());

    /// <summary>Vanilla's VTML text as rich text components; links in <c>bettermods.link</c>.</summary>
    private RichTextComponentBase[] Components(ICoreClientAPI api, CairoFont font, UixTheme theme)
    {
        RichTextComponentBase[] components = VtmlUtil.Richtextify(api, args.Text, font);
        double[] link = UixStyleRegistry.Resolve(UixBetterModsStyles.LinkClass, theme).Normal.TextColor.ToDoubles();
        foreach (RichTextComponentBase component in components)
        {
            if (component is LinkTextComponent linkText && linkText.Font is { } linkFont)
            {
                linkText.Font = linkFont.Clone().WithColor(link);
            }
        }
        return components;
    }

    /// <summary>Unscaled height of the body text wrapped at <paramref name="width"/> (a probe element, disposed).</summary>
    private double MeasureBody(ICoreClientAPI api, CairoFont font, UixTheme theme, double width)
    {
        var bounds = ElementBounds.Fixed(0, 0, Math.Max(1.0, width), 100);
        bounds.ParentBounds = ElementBounds.Empty;
        var probe = new GuiElementRichtext(api, Components(api, font, theme), bounds);
        try
        {
            probe.BeforeCalcBounds();
            return Math.Ceiling(bounds.fixedY + bounds.fixedHeight);
        }
        finally
        {
            probe.Dispose();
        }
    }

    /// <summary>Records an answer; it runs after the current input event (<see cref="RunPending"/>). A second confirm is ignored.</summary>
    private void Answer(bool value)
    {
        if (value)
        {
            if (confirmed)
            {
                return;
            }
            // Vanilla disables its confirm button before calling the handler.
            confirmed = true;
            if (confirmButton is not null)
            {
                confirmButton.Enabled = false;
            }
        }
        pending = value;
    }

    /// <summary>Runs a recorded answer: vanilla's handler, unguarded like in vanilla (its own exceptions are vanilla's).</summary>
    private void RunPending()
    {
        if (pending is not bool value)
        {
            return;
        }
        pending = null;
        args.Answer(value);
    }

    // ---------- Frame ----------

    public override void RenderToDefaultFramebuffer(float dt)
    {
        try
        {
            RenderFrame(dt);
        }
        catch (Exception ex)
        {
            Crashed("rendering", ex);
        }
    }

    private void RenderFrame(float dt)
    {
        ICoreClientAPI? api = Api;
        bool themeChanged = MainMenuUi.Poll(api, ref seenVersion);
        if (released || api is null || !MainMenuConfirmFeature.CanUseUix || !MainMenuUi.TryGetRuntime(api, out UixRuntime? runtime))
        {
            HandBack();
            return;
        }
        if (themeChanged || parts is null || ElementComposer is null
            || builtFor != (api.Render.FrameWidth, api.Render.FrameHeight, MainMenuUi.GuiScale, UixStyleRegistry.Generation))
        {
            Build(api);
        }
        GuiComposer composer = ElementComposer!;
        // Registered for this frame only: the sidebar (drawn first) counts as covered, so it shows no hover under the scrim.
        int layer = UixOverlays.ModalOpened();
        try
        {
            MainMenuConfirmFeature.RenderMainMenuParts?.Invoke(ScreenManager, dt, composer.Bounds, ShowMainMenu, true);
            openness.Update(dt);
            float p = Math.Clamp(openness.Value, 0f, 1f);
            DrawScrim(api, runtime, p);
            if (body is not null)
            {
                // The rich text is a vanilla element: fade it with the card (vanilla's untinted draw once fully open).
                body.RenderColor = p < 1f ? new Vec4f(1f, 1f, 1f, p) : null!;
            }
            using (UixOverlays.EnterLayer(layer, p))
            {
                composer.Render(dt);
                composer.PostRender(dt);
            }
        }
        finally
        {
            UixOverlays.ModalClosed();
        }
        FocusedMouseCursor = composer.MouseOverCursor;
        ScreenManager.GamePlatform.UseMouseCursor(FocusedMouseCursor ?? UnfocusedMouseCursor);
    }

    /// <summary>
    /// The <c>modal.scrim</c> over the whole window (sidebar included), painter's order (depth test off), then the depth buffer cleared
    /// the way the ScreenManager does before a screen, so the card draws over everything the menu drew.
    /// </summary>
    private static void DrawScrim(ICoreClientAPI api, UixRuntime runtime, float opacity)
    {
        var screen = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        api.Render.GLDisableDepthTest();
        try
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(screen, UixModalStyles.ScrimColor(runtime.Theme), 0f) with { Opacity = opacity }, UixZ.ModalScrim);
        }
        finally
        {
            api.Render.GLEnableDepthTest();
            float far = 20000f;
            GL.ClearBuffer(ClearBuffer.Depth, 0, ref far);
        }
    }

    // ---------- Input (a modal: everything goes to the card) ----------

    public override void OnMouseDown(MouseEvent e)
    {
        try
        {
            ElementComposer?.OnMouseDown(e);
            e.Handled = true;
        }
        catch (Exception ex)
        {
            Crashed("mouse down", ex);
            return;
        }
        RunPending();
    }

    public override void OnMouseUp(MouseEvent e)
    {
        try
        {
            ElementComposer?.OnMouseUp(e);
            e.Handled = true;
        }
        catch (Exception ex)
        {
            Crashed("mouse up", ex);
            return;
        }
        RunPending();
    }

    public override void OnMouseMove(MouseEvent e)
    {
        try
        {
            ElementComposer?.OnMouseMove(e);
            e.Handled = true;
        }
        catch (Exception ex)
        {
            Crashed("mouse move", ex);
        }
    }

    public override void OnMouseWheel(MouseWheelEventArgs e)
    {
        try
        {
            ElementComposer?.OnMouseWheel(e);
            e.SetHandled(true);
        }
        catch (Exception ex)
        {
            Crashed("mouse wheel", ex);
        }
    }

    public override void OnKeyDown(KeyEvent e)
    {
        try
        {
            if (e.KeyCode == (int)GlKeys.Escape)
            {
                // Vanilla ignores Escape here; the card is a modal, so Escape cancels (an open popup first).
                if (!UixPopups.HandleEscape())
                {
                    Answer(false);
                }
                e.Handled = true;
            }
            else if (ElementComposer is not null)
            {
                // Vanilla's key handling: the focused element, then Tab cycles the buttons.
                base.OnKeyDown(e);
            }
        }
        catch (Exception ex)
        {
            Crashed("key down", ex);
            return;
        }
        RunPending();
    }

    public override void OnKeyPress(KeyEvent e)
    {
        try
        {
            ElementComposer?.OnKeyPress(e);
        }
        catch (Exception ex)
        {
            Crashed("key press", ex);
            return;
        }
        RunPending();
    }

    public override void OnKeyUp(KeyEvent e)
    {
        try
        {
            ElementComposer?.OnKeyUp(e);
        }
        catch (Exception ex)
        {
            Crashed("key up", ex);
        }
    }

    // ---------- Fallback and cleanup ----------

    /// <summary>
    /// Shows the wrapped vanilla confirmation instead (runtime gone, feature off or failed): it is never wrapped again, this screen's
    /// composer is dropped. Safe to call more than once.
    /// </summary>
    private void HandBack()
    {
        released = true;
        pending = null;
        MainMenuConfirmFeature.Release(vanilla);
        if (IsOpened)
        {
            ScreenManager.LoadScreen(vanilla);
        }
        DisposeOwn();
    }

    private void Crashed(string where, Exception ex)
    {
        MainMenuConfirmFeature.Fail(where, ex);
        try
        {
            HandBack();
        }
        catch (Exception fallbackEx)
        {
            MainMenuScreenGuard.Report(MainMenuConfirmFeature.Name + " fallback", "showing vanilla's confirmation", fallbackEx);
            MainMenuScreenGuard.GoHomeSafely(ScreenManager);
        }
    }

    public override void Dispose()
    {
        DisposeOwn();
        if (!released && vanilla.ElementComposer is { } vanillaComposer)
        {
            // Never shown: vanilla's dialog goes with this screen (as it would have with vanilla's screen).
            DisposeComposer(vanillaComposer);
        }
        base.Dispose();
    }

    private void DisposeOwn()
    {
        GuiComposer? composer = ElementComposer;
        ElementComposer = null!;
        parts = null;
        body = null;
        confirmButton = null;
        if (composer is not null)
        {
            DisposeComposer(composer);
        }
    }

    /// <summary>Disposes a composer (unregistering it when it is still the registered one under its name).</summary>
    private void DisposeComposer(GuiComposer composer)
    {
        try
        {
            string name = composer.DialogName;
            if (name is not null && ScreenManager.GuiComposers.Composers.TryGetValue(name, out GuiComposer? registered))
            {
                if (ReferenceEquals(registered, composer))
                {
                    ScreenManager.GuiComposers.Dispose(name);
                }
                // Replaced under the same name: Create already disposed it.
                return;
            }
            composer.Dispose();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: disposing a composer failed: {1}", MainMenuConfirmFeature.Name, ex.Message);
        }
    }
}
