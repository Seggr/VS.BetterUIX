using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>Why a modal closed.</summary>
public enum UixModalCloseReason
{
    Escape,
    CloseButton,
    Backdrop,

    /// <summary>A footer action that returned true.</summary>
    Action,
    Programmatic,
}

/// <summary>A modal footer button. <paramref name="OnClick"/> returns whether the modal closes (null closes).</summary>
public sealed record UixModalAction(
    string Text,
    UixButtonVariant Variant = UixButtonVariant.Primary,
    UixIcon? Icon = null,
    Func<bool>? OnClick = null);

/// <summary>What a modal shows.</summary>
public sealed class UixModalOptions
{
    public string Title { get; init; } = "";

    /// <summary>Title bar icon (muted, 18px).</summary>
    public UixIcon Icon { get; init; } = UixIcon.Layers;

    /// <summary>Unscaled width (480 by default; never wider than the screen minus 32px).</summary>
    public double Width { get; init; } = UixModalLayout.DefaultWidth;

    /// <summary>Muted body text (wrapped), used when <see cref="ComposeBody"/> is null.</summary>
    public string? Body { get; init; }

    /// <summary>
    /// Custom body: adds elements to the composer, positioned relative to the body area (the composer is
    /// inside <c>BeginChildElements</c> of it); the argument is the body width. Requires <see cref="BodyHeight"/>.
    /// </summary>
    public Action<GuiComposer, double>? ComposeBody { get; init; }

    /// <summary>Unscaled height of the custom body.</summary>
    public double BodyHeight { get; init; }

    /// <summary>A taller body scrolls inside a scroll view of this height (title bar and footer stay put); 0 = never.</summary>
    public double MaxBodyHeight { get; init; }

    /// <summary>Footer buttons, right-aligned in order.</summary>
    public IReadOnlyList<UixModalAction> Actions { get; init; } = Array.Empty<UixModalAction>();

    /// <summary>Key of the element focused on open (e.g. a text field's editor key); null focuses the first footer action.</summary>
    public string? FocusKey { get; init; }

    /// <summary>A press on the backdrop closes the modal.</summary>
    public bool CloseOnBackdrop { get; init; } = true;

    /// <summary>Whether the title bar drags the modal.</summary>
    public bool Draggable { get; init; } = true;

    /// <summary>Raised once the modal has closed.</summary>
    public Action<UixModalCloseReason>? OnClosed { get; init; }
}

/// <summary>
/// Pure layout of a modal (playground <c>.uix-modal</c>), unscaled pixels: a title bar (padding 12 12 12 20,
/// 18px icon, 8px gap, ghost sm close button, 1px divider), a body with 20px padding and a right-aligned
/// footer (8px gaps, padding 0 20 20).
/// </summary>
public static class UixModalLayout
{
    /// <summary>Width preset S (App. A D17): short confirmations and messages.</summary>
    public const float SmallWidth = 360f;

    /// <summary>Width preset M (App. A D17), the default: forms and longer questions.</summary>
    public const float DefaultWidth = 480f;

    /// <summary>Width preset L (App. A D17): wide content (tables, previews).</summary>
    public const float LargeWidth = 640f;

    public const float TitlePaddingY = 12f;
    public const float TitlePaddingLeft = 20f;
    public const float TitlePaddingRight = 12f;
    public const float TitleGap = 8f;
    public const float IconSize = 18f;
    public const float CloseSize = 28f;
    public const float BodyPadding = 20f;
    public const float FooterGap = 8f;

    /// <summary>The modal keeps this far from every screen edge (max-width / max-height: 100% - 32px, App. A D17).</summary>
    public const float ScreenMargin = 16f;

    /// <summary>Title bar height (divider included) for a title line of <paramref name="titleLine"/>.</summary>
    public static float TitleBarHeight(float titleLine)
        => 2f * TitlePaddingY + Math.Max(CloseSize, Math.Max(IconSize, titleLine)) + 1f;

    /// <summary>The modal width for a request on a screen of <paramref name="screenWidth"/>.</summary>
    public static float Width(float requested, float screenWidth)
        => Math.Max(0f, Math.Min(requested, screenWidth - 2f * ScreenMargin));

    /// <summary>
    /// The modal height for content of <paramref name="requested"/> on a screen of <paramref name="screenHeight"/>: at most the screen
    /// minus <see cref="ScreenMargin"/> top and bottom (App. A D17), never negative. The body scrolls or clips above the clamp.
    /// </summary>
    public static float ClampHeight(float requested, float screenHeight)
        => Math.Max(0f, Math.Min(requested, screenHeight - 2f * ScreenMargin));

    /// <summary>Footer height: the buttons plus the bottom padding (0 without actions).</summary>
    public static float FooterHeight(float buttonHeight, bool hasActions) => hasActions ? buttonHeight + BodyPadding : 0f;

    /// <summary>Total height.</summary>
    public static float Height(float titleBarHeight, float bodyHeight, float footerHeight)
        => titleBarHeight + 2f * BodyPadding + Math.Max(0f, bodyHeight) + footerHeight;

    /// <summary>Left edges of right-aligned footer buttons of <paramref name="widths"/> in a modal of <paramref name="width"/>.</summary>
    public static float[] FooterLefts(IReadOnlyList<float> widths, float width, float gap = FooterGap)
    {
        ArgumentNullException.ThrowIfNull(widths);
        var lefts = new float[widths.Count];
        float x = width - BodyPadding;
        for (int i = widths.Count - 1; i >= 0; i--)
        {
            x -= widths[i];
            lefts[i] = x;
            x -= gap;
        }
        return lefts;
    }
}

/// <summary>
/// Style class of the modal backdrop (audit CL-01, wave 3): <see cref="ScrimClass"/>, whose fill colour dims the screen behind a
/// <see cref="UixModalDialog"/> (default the theme's <c>overlay</c> token). The modal panel itself is a <c>card</c> at elevation 4.
/// Playground: <c>.uix-modal-backdrop</c> carries <c>data-uix-style="modal.scrim"</c>.
/// </summary>
public static class UixModalStyles
{
    public const string ScrimClass = "modal.scrim";

    /// <summary>Default <c>modal.scrim</c>: fill = overlay token.</summary>
    public static UixStateStyles Scrim(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixStateStyles.Uniform(new UixVisual().WithFill(theme.Colors.Overlay));
    }

    /// <summary>The scrim colour as drawn (style documents apply).</summary>
    public static UixColor ScrimColor(UixTheme theme) => UixFeedbackStyles.FillOf(ScrimClass, theme);
}

/// <summary>
/// A title bar strip (playground <c>.uix-modal__titlebar</c>): optional 18px muted icon, title (lg, heading
/// weight) and a bottom divider; drags its window when <see cref="Draggable"/> (move cursor, reports
/// unscaled deltas through <see cref="OnDrag"/>). With no title, icon and divider it is an invisible drag
/// handle (the showcase window).
/// </summary>
public class UixTitleBar : UixElement
{
    private readonly UixTextTexture titleText;
    private readonly UixIconTexture iconTexture;
    private readonly string? title;
    private readonly UixIcon? icon;
    private bool dragging;
    private int lastX;
    private int lastY;

    public UixTitleBar(ICoreClientAPI capi, ElementBounds bounds, string? title = null, UixIcon? icon = null, bool divider = false, bool draggable = true)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.title = title;
        this.icon = icon;
        Divider = divider;
        Draggable = draggable;
        titleText = new UixTextTexture(capi);
        iconTexture = new UixIconTexture(capi);
    }

    public bool Divider { get; }

    public bool Draggable { get; set; }

    public bool IsDragging => dragging;

    /// <summary>Raised while dragging with the pointer movement in unscaled pixels (dx, dy).</summary>
    public Action<double, double>? OnDrag { get; set; }

    /// <summary>Raised when a drag ends.</summary>
    public Action? OnDragEnd { get; set; }

    protected override bool TracksHover => Draggable;

    public override string MouseOverCursor => Draggable && Enabled ? "move" : null!;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The title font: lg, heading weight.</summary>
    public static CairoFont TitleFont(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixFonts.Create(theme.Typography, theme.Typography.Sizes.Lg, theme.Typography.HeadingWeight);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        titleText.Generate(title ?? "", TitleFont(theme));
        if (icon.HasValue)
        {
            iconTexture.Generate(icon.Value, UixModalLayout.IconSize);
        }
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!Draggable || !Enabled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        dragging = true;
        lastX = args.X;
        lastY = args.Y;
        args.Handled = true;
    }

    public override void OnMouseMove(ICoreClientAPI capi, MouseEvent args)
    {
        if (!dragging)
        {
            return;
        }
        int dx = args.X - lastX;
        int dy = args.Y - lastY;
        lastX = args.X;
        lastY = args.Y;
        if (dx != 0 || dy != 0)
        {
            OnDrag?.Invoke(dx / GuiScale, dy / GuiScale);
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (!dragging)
        {
            return;
        }
        dragging = false;
        args.Handled = true;
        OnDragEnd?.Invoke();
    }

    protected override void OnHidden() => dragging = false;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixColorTokens c = runtime.Theme.Colors;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float contentBottom = Divider ? rect.Bottom - scale : rect.Bottom;
        float cy = (rect.Y + contentBottom) * 0.5f;
        float x = rect.X + UixModalLayout.TitlePaddingLeft * scale;
        if (icon.HasValue)
        {
            float s = UixModalLayout.IconSize * scale;
            iconTexture.RenderCentered(x + s * 0.5f, cy, c.TextMuted.MultiplyAlpha(visual.Opacity), ZDepth);
            x += s + UixModalLayout.TitleGap * scale;
        }
        if (!titleText.IsEmpty)
        {
            titleText.Render(x, cy - titleText.Height * 0.5f, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
        }
        if (Divider)
        {
            var line = new UixRect(rect.X + scale, rect.Bottom - UixPixel.Line(1f, scale), rect.Width - 2f * scale, UixPixel.Line(1f, scale));
            runtime.Shapes.Draw(UixShapeStyle.Solid(line, UixFeedbackStyles.DividerColor(runtime.Theme), 0f) with { Opacity = visual.Opacity }, ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        titleText.Dispose();
        iconTexture.Dispose();
    }
}

/// <summary>The elements of a composed modal surface (see <see cref="UixModalContent.Compose"/>).</summary>
public sealed class UixModalParts
{
    /// <summary>The panel bounds (position it, then compose); its size is set.</summary>
    public ElementBounds Panel { get; init; } = null!;

    public UixTitleBar TitleBar { get; init; } = null!;

    /// <summary>The Uix elements of the surface (card, title bar, close button, text body, actions); custom body elements are not listed.</summary>
    public List<UixElement> Elements { get; } = new();

    /// <summary>The footer buttons in order.</summary>
    public List<UixButton> Actions { get; } = new();

    public double Width { get; init; }

    public double Height { get; init; }
}

/// <summary>
/// Composes a modal's surface into a composer: the card surface (elevation 4), title bar, close button
/// (with an "Esc" tooltip), body (text or custom, optionally scrolling) and footer actions. Used by
/// <see cref="UixModalDialog"/> and for static modal previews (with <c>interactive: false</c> nothing
/// closes and the title bar does not drag).
/// </summary>
public static class UixModalContent
{
    /// <param name="x">Unscaled panel position relative to the current parent bounds.</param>
    /// <param name="close">Called with the reason when the close button or an action asks to close.</param>
    public static UixModalParts Compose(GuiComposer composer, double x, double y, double maxWidth, UixModalOptions options,
        Action<UixModalCloseReason>? close, bool interactive = true, string keyPrefix = "modal")
    {
        ArgumentNullException.ThrowIfNull(composer);
        ArgumentNullException.ThrowIfNull(options);
        UixTheme theme = UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;
        ICoreClientAPI capi = composer.Api;
        float width = UixModalLayout.Width((float)options.Width, (float)maxWidth);
        float titleLine = (float)(UixTextTexture.Measure("Ag", UixTitleBar.TitleFont(theme)).Height / (double)UixPixel.SafeScale(RuntimeEnv.GUIScale));
        float titleBar = MathF.Ceiling(UixModalLayout.TitleBarHeight(titleLine));
        double bodyWidth = width - 2 * UixModalLayout.BodyPadding;
        double bodyHeight = options.ComposeBody is not null
            ? Math.Max(0, options.BodyHeight)
            : Math.Ceiling(UixLabel.Measure(options.Body, UixTextSize.Base, null, bodyWidth, theme).Height);
        bool scrolls = options.MaxBodyHeight > 0 && bodyHeight > options.MaxBodyHeight;
        double viewHeight = scrolls ? options.MaxBodyHeight : bodyHeight;
        float buttonHeight = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float footer = UixModalLayout.FooterHeight(buttonHeight, options.Actions.Count > 0);
        float height = UixModalLayout.Height(titleBar, (float)viewHeight, footer);

        var panel = ElementBounds.Fixed(x, y, width, height);
        var card = new UixCard(capi, ElementBounds.Fixed(0, 0, width, height), elevation: 4f);
        var bar = new UixTitleBar(capi, ElementBounds.Fixed(0, 0, width, titleBar), options.Title, options.Icon, divider: true,
            draggable: interactive && options.Draggable);
        var parts = new UixModalParts { Panel = panel, TitleBar = bar, Width = width, Height = height };

        composer.BeginChildElements(panel);
        composer.AddInteractiveElement(card, keyPrefix + "-surface");
        composer.AddInteractiveElement(bar, keyPrefix + "-titlebar");
        parts.Elements.Add(card);
        parts.Elements.Add(bar);

        float closeSize = UixModalLayout.CloseSize;
        var closeButton = new UixButton(capi, "", interactive ? () => { close?.Invoke(UixModalCloseReason.CloseButton); return true; } : null,
            ElementBounds.Fixed(width - UixModalLayout.TitlePaddingRight - closeSize, (titleBar - 1 - closeSize) / 2, closeSize, closeSize),
            UixButtonVariant.Ghost, UixButtonSize.Sm)
        {
            Icon = UixIcon.Close,
            StyleClass = UixCloseButtonStyles.ClassName, // the shared close recipe (CO-01)
        };
        composer.AddInteractiveElement(closeButton, keyPrefix + "-close");
        parts.Elements.Add(closeButton);
        if (interactive)
        {
            composer.AddInteractiveElement(new UixTooltip(capi, closeButton, UixStrings.Text(UixStrings.ModalCloseKey, UixStrings.ModalCloseDefault),
                UixStrings.Text(UixStrings.ModalCloseHintKey, UixStrings.ModalCloseHintDefault)), keyPrefix + "-close-tip");
        }

        var bodyBounds = ElementBounds.Fixed(UixModalLayout.BodyPadding, titleBar + UixModalLayout.BodyPadding, bodyWidth, viewHeight);
        if (scrolls)
        {
            composer.BeginUixScroll(bodyBounds, bodyHeight, keyPrefix + "-scroll");
        }
        else
        {
            composer.BeginChildElements(bodyBounds);
        }
        double innerWidth = scrolls ? bodyWidth - UixScrollView.Gutter : bodyWidth;
        if (options.ComposeBody is not null)
        {
            options.ComposeBody(composer, innerWidth);
        }
        else if (!string.IsNullOrEmpty(options.Body))
        {
            var label = new UixLabel(capi, options.Body, ElementBounds.Fixed(0, 0, innerWidth, 0), UixTextSize.Base, tone: UixLabelTone.Muted);
            composer.AddInteractiveElement(label, keyPrefix + "-body");
            parts.Elements.Add(label);
        }
        if (scrolls)
        {
            composer.EndUixScroll();
        }
        else
        {
            composer.EndChildElements();
        }

        if (options.Actions.Count > 0)
        {
            var widths = new float[options.Actions.Count];
            for (int i = 0; i < widths.Length; i++)
            {
                UixModalAction a = options.Actions[i];
                widths[i] = (float)UixButton.MeasureWidth(a.Text, a.Icon, UixButtonSize.Md, theme);
            }
            float[] lefts = UixModalLayout.FooterLefts(widths, width);
            double footerY = height - UixModalLayout.BodyPadding - buttonHeight;
            for (int i = 0; i < widths.Length; i++)
            {
                UixModalAction a = options.Actions[i];
                ActionConsumable? onClick = interactive
                    ? () =>
                    {
                        if (a.OnClick?.Invoke() ?? true)
                        {
                            close?.Invoke(UixModalCloseReason.Action);
                        }
                        return true;
                    }
                    : null;
                var button = new UixButton(capi, a.Text, onClick, ElementBounds.Fixed(lefts[i], footerY, widths[i], buttonHeight), a.Variant, UixButtonSize.Md)
                {
                    Icon = a.Icon,
                };
                composer.AddInteractiveElement(button, $"{keyPrefix}-action-{i}");
                parts.Elements.Add(button);
                parts.Actions.Add(button);
            }
        }
        composer.EndChildElements();
        return parts;
    }
}

/// <summary>
/// A modal dialog (FEAT-0018; playground <c>openModal</c>): a backdrop in the overlay colour over the whole
/// screen, and the modal surface (<see cref="UixModalContent"/>) centred a little above the middle. Drag
/// it by its title bar (clamped so the title bar stays reachable). Escape (after closing any open popup),
/// the close button, a footer action or a press on the backdrop close it. It opens with motion-slow and
/// emphasized easing (fade, scale 0.95 to 1, rise 8px) and closes with motion-normal (fade, scale to 0.97).
/// <para>
/// While open, every dialog opened before it is covered: their Uix elements ignore hover, they receive no
/// presses (the modal takes them all) and ignore Escape (see <see cref="UixOverlays"/>). Tab cycles within
/// the modal (its own composer). One-shot: create, open, and let it close; see <see cref="Open"/>.
/// </para>
/// </summary>
public class UixModalDialog : GuiDialog
{
    private static int instances;

    private readonly string composerKey = "betteruix-modal-" + (++instances);
    private readonly UixModalOptions options;
    private readonly AnimatedValue<float> openness = AnimatedValue.Float(0f);
    private UixModalParts? parts;
    private bool closing;
    private bool closeQueued;
    private bool registered;
    private int layer;
    private UixModalCloseReason reason = UixModalCloseReason.Programmatic;

    public UixModalDialog(ICoreClientAPI capi, UixModalOptions options)
        : base(capi)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>Creates and opens a modal; returns it (null when it failed to compose).</summary>
    public static UixModalDialog? Open(ICoreClientAPI capi, UixModalOptions options)
    {
        var dialog = new UixModalDialog(capi, options);
        return dialog.TryOpen() ? dialog : null;
    }

    public override string? ToggleKeyCombinationCode => null;

    public override EnumDialogType DialogType => EnumDialogType.Dialog;

    public override bool UnregisterOnClose => true;

    /// <summary>The composer holding the modal (for looking up body elements by key).</summary>
    public GuiComposer? Composer => Composers[composerKey];

    public bool IsClosing => closing;

    public override bool TryOpen(bool withFocus)
    {
        if (!IsOpened())
        {
            try
            {
                Compose();
            }
            catch (Exception ex)
            {
                capi.Logger.Error("[BetterUIX] Modal '{0}' failed to compose: {1}", options.Title, ex);
                DisposeComposer();
                return false;
            }
        }
        return base.TryOpen(withFocus);
    }

    private void Compose()
    {
        DisposeComposer();
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double screenW = capi.Render.FrameWidth / scale;
        double screenH = capi.Render.FrameHeight / scale;
        GuiComposer composer = capi.Gui.CreateCompo(composerKey, ElementBounds.Fixed(0, 0, screenW, screenH));
        parts = UixModalContent.Compose(composer, 0, 0, screenW, options, Close, interactive: true);
        (float x, float y) = UixDragLogic.Center((float)parts.Width, (float)parts.Height, (float)screenW, (float)screenH);
        parts.Panel.fixedX = x;
        parts.Panel.fixedY = y;
        parts.TitleBar.OnDrag = MoveBy;
        Composers[composerKey] = composer.Compose(focusFirstElement: false);

        GuiElement? focus = options.FocusKey is not null ? composer.GetElement(options.FocusKey) : null;
        focus ??= parts.Actions.Count > 0 ? parts.Actions[0] : null;
        if (focus is not null && focus.Focusable)
        {
            composer.FocusElement(focus.TabIndex);
        }
    }

    /// <summary>Moves the modal by an unscaled delta, clamped to the screen.</summary>
    public void MoveBy(double dx, double dy)
    {
        if (parts is null || closing)
        {
            return;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        (float x, float y) = UixDragLogic.Clamp((float)(parts.Panel.fixedX + dx), (float)(parts.Panel.fixedY + dy),
            (float)parts.Width, capi.Render.FrameWidth / scale, capi.Render.FrameHeight / scale);
        parts.Panel.fixedX = x;
        parts.Panel.fixedY = y;
        parts.Panel.CalcWorldBounds();
        // Popups are positioned once, when they open.
        UixPopups.CloseAll();
    }

    public override void OnGuiOpened()
    {
        base.OnGuiOpened();
        if (!registered)
        {
            layer = UixOverlays.ModalOpened();
            registered = true;
        }
        UixPopups.CloseAll();
        closing = false;
        closeQueued = false;
        UixMotion motion = (UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark).Motion;
        openness.SnapTo(0f);
        openness.AnimateTo(1f, motion.Seconds(UixDuration.Slow), UixEasing.Resolve(motion.EasingEmphasized));
    }

    /// <summary>Starts the closing animation; the dialog closes when it ends.</summary>
    public void Close(UixModalCloseReason why)
    {
        if (closing || !IsOpened())
        {
            return;
        }
        closing = true;
        reason = why;
        UixPopups.CloseAll();
        UixMotion motion = (UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark).Motion;
        openness.AnimateTo(0f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingStandard));
    }

    public override void OnGuiClosed()
    {
        if (registered)
        {
            UixOverlays.ModalClosed();
            registered = false;
        }
        UixPopups.CloseAll();
        base.OnGuiClosed();
        DisposeComposer();
        // Closed by other means (the game closing every dialog) keeps the reason Programmatic.
        closing = true;
        options.OnClosed?.Invoke(reason);
    }

    public override bool OnEscapePressed()
    {
        // A newer modal above this one handles the key.
        if (layer < UixOverlays.OpenModalCount || closing)
        {
            return false;
        }
        UixOverlays.NoteModalEscape(Environment.TickCount64);
        if (!UixPopups.HandleEscape())
        {
            Close(UixModalCloseReason.Escape);
        }
        return false;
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

    public override void OnMouseDown(MouseEvent args)
    {
        if (!closing)
        {
            // A press outside an open popup only closes the popup.
            bool popupWasOpen = UixPopups.AnyOpen;
            // Not base.OnMouseDown: it marks every press inside the (full-screen) composer bounds handled.
            Composer?.OnMouseDown(args);
            if (!args.Handled && options.CloseOnBackdrop && !PanelContains(args.X, args.Y) && !popupWasOpen)
            {
                Close(UixModalCloseReason.Backdrop);
            }
        }
        args.Handled = true;
    }

    public override void OnMouseUp(MouseEvent args)
    {
        base.OnMouseUp(args);
        args.Handled = true;
    }

    public override void OnMouseMove(MouseEvent args)
    {
        base.OnMouseMove(args);
        args.Handled = true;
    }

    public override void OnMouseWheel(MouseWheelEventArgs args)
    {
        base.OnMouseWheel(args);
        args.SetHandled(true);
    }

    public override void OnRenderGUI(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        GuiComposer? composer = Composer;
        if (runtime is null || composer is null || parts is null)
        {
            return;
        }
        openness.Update(deltaTime);
        float p = Math.Clamp(openness.Value, 0f, 1f);
        if (closing && p <= 0.001f)
        {
            if (!closeQueued)
            {
                // Not from inside the render pass: the GUI manager is iterating its dialog list.
                closeQueued = true;
                capi.Event.EnqueueMainThreadTask(() => TryClose(), "betteruix-modal-close");
            }
            return;
        }

        UixTheme theme = runtime.Theme;
        var screen = new UixRect(0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight);
        runtime.Shapes.Draw(UixShapeStyle.Solid(screen, UixModalStyles.ScrimColor(theme), 0f) with { Opacity = p }, UixZ.ModalScrim);

        float animScale = closing ? 0.97f + 0.03f * p : 0.95f + 0.05f * p;
        float rise = closing ? 0f : 8f * (1f - p) * UixPixel.SafeScale(RuntimeEnv.GUIScale);
        ElementBounds panel = parts.Panel;
        float cx = (float)(panel.renderX + panel.OuterWidth * 0.5);
        float cy = (float)(panel.renderY + panel.OuterHeight * 0.5);
        IRenderAPI render = capi.Render;
        render.GlPushMatrix();
        try
        {
            render.GlTranslate(cx, cy + rise, 0f);
            UixSafeApi.GlScale(render, animScale, animScale, 1f);
            render.GlTranslate(-cx, -cy, 0f);
            using (UixOverlays.EnterLayer(layer, p))
            {
                composer.Render(deltaTime);
            }
        }
        finally
        {
            render.GlPopMatrix();
        }
        MouseOverCursor = closing ? null : composer.MouseOverCursor;
    }

    private void DisposeComposer()
    {
        GuiComposer? composer = Composers[composerKey];
        if (composer is not null)
        {
            Composers.Remove(composerKey);
            composer.Dispose();
        }
    }
}
