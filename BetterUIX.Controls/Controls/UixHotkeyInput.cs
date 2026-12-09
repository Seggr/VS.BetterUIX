using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>What a <see cref="UixHotkeyInput"/> shows.</summary>
public enum UixHotkeyInputState
{
    /// <summary>The bound combination as key caps.</summary>
    Idle,

    /// <summary>Waiting for a key combination (primary border, prompt or the keys pressed so far).</summary>
    Capturing,

    /// <summary>The combination is also bound elsewhere (<see cref="UixHotkeyInput.ConflictText"/>; warning border).</summary>
    Conflict,

    /// <summary>Something is wrong with the binding (<see cref="UixHotkeyInput.ErrorText"/>; danger border).</summary>
    Error,
}

/// <summary>
/// A key-combination capture field (gap TODO-0134; vanilla's key controls list rows). Shows the bound combination as key caps;
/// a click (or Enter / Space) starts a capture with the semantics of vanilla's <c>HotkeyCapturer</c>
/// (<see cref="UixHotkeyCaptureLogic"/>): modifiers, a main key or mouse button, a double tap as second key, Escape cancels.
/// While capturing, every key and mouse press goes to the capture (marked handled, so Escape does not close the dialog), the
/// host is asked to stop the game's hotkeys (<see cref="SuppressHotkeys"/>), and <see cref="OnCaptured"/> receives the result;
/// the host writes the binding and sets <see cref="Value"/> / <see cref="ConflictText"/>.
/// <para>
/// One capture runs at a time (<see cref="ActiveCapture"/>). In a composer with other clickable elements add a
/// <see cref="UixHotkeyCaptureGuard"/> FIRST: it routes every key / mouse event to the running capture before any other element
/// sees it, and keeps polling the capture's release timer when the field is scrolled out of view. Disposing or hiding a
/// capturing field cancels the capture.
/// </para>
/// </summary>
public class UixHotkeyInput : UixElement
{
    /// <summary>Default unscaled height (the Md input height).</summary>
    public const float DefaultHeight = 32f;

    /// <summary>Horizontal padding inside the field and between key caps (unscaled).</summary>
    public const float PaddingX = 8f;

    public const float CapGap = 4f;

    public const float CapPaddingX = 6f;

    /// <summary>Key cap height (unscaled; capped by the field height).</summary>
    public const float CapHeight = 20f;

    /// <summary>Key cap bottom edge (the key-cap look, unscaled).</summary>
    public const float CapEdge = 2f;

    /// <summary>Vertical room a key cap leaves free in a field lower than <see cref="CapHeight"/> (unscaled, both sides together).</summary>
    public const float CapClearanceY = 6f;

    /// <summary>Diameter of the conflict / error state dot at the field's right edge (unscaled).</summary>
    public const float StateDotSize = 6f;

    private readonly UixHotkeyCaptureLogic logic = new();
    private readonly List<UixTextTexture> caps = new();
    private readonly UixTextTexture prompt;
    private readonly UixTextTexture ellipsis;
    private readonly List<float> capWidths = new();
    private readonly UixTextTips textTips;
    private string capsFull = "";
    private string promptFull = "";
    private readonly AnimatedValue<float> capture = AnimatedValue.Float(0f);
    private string? value;
    private string shownKey = "\0";
    private bool composed;

    public UixHotkeyInput(ICoreClientAPI capi, ElementBounds bounds, string? value, Action<KeyCombination>? onCaptured = null, bool enabled = true)
        : base(capi, bounds, UixFormStyles.InputClass)
    {
        this.value = value;
        OnCaptured = onCaptured;
        prompt = new UixTextTexture(capi);
        ellipsis = new UixTextTexture(capi);
        textTips = new UixTextTips(capi);
        Enabled = enabled;
    }

    /// <summary>The field that is capturing right now (null when none).</summary>
    public static UixHotkeyInput? ActiveCapture { get; private set; }

    /// <summary>The bound combination's text as vanilla formats it (<c>KeyCombination.ToString()</c>); null / "?" = unbound.</summary>
    public string? Value
    {
        get => value;
        set => this.value = value;
    }

    /// <summary>Non-null marks a conflict (warning border); the host shows the text (e.g. "Same key as Sneak").</summary>
    public string? ConflictText { get; set; }

    /// <summary>Non-null marks an error (danger border; wins over a conflict).</summary>
    public string? ErrorText { get; set; }

    private string? capturePrompt;

    /// <summary>
    /// Prompt shown while capturing before any key is down: the value set, else the lang key's text (re-read whenever the texts are
    /// synced, so it follows Lang loading and language switches; LO-01).
    /// </summary>
    public string CapturePrompt
    {
        get => capturePrompt ?? UixStrings.Text(UixStrings.HotkeyPromptKey, UixStrings.HotkeyPromptDefault);
        set => capturePrompt = value;
    }

    /// <summary>Text shown for an unbound field.</summary>
    public string UnboundText { get; set; } = "?";

    /// <summary>Raised with the finished combination (a clone; the field keeps showing <see cref="Value"/> until the host sets it).</summary>
    public Action<KeyCombination>? OnCaptured { get; set; }

    /// <summary>Raised when a capture starts.</summary>
    public Action? OnCaptureStarted { get; set; }

    /// <summary>Raised when a capture ends (true = cancelled, also when disposed / hidden while capturing).</summary>
    public Action<bool>? OnCaptureEnded { get; set; }

    /// <summary>
    /// Asked to stop (true) and restore (false) the game's hotkeys around a capture (vanilla sets
    /// <c>ScreenManager.hotkeyManager.ShouldTriggerHotkeys</c>). Always called in pairs.
    /// </summary>
    public Action<bool>? SuppressHotkeys { get; set; }

    /// <summary>Clock in milliseconds for the release delay (defaults to <see cref="Environment.TickCount64"/>).</summary>
    public Func<long> Clock { get; set; } = () => Environment.TickCount64;

    public bool IsCapturing => logic.IsCapturing;

    public UixHotkeyInputState InputState => logic.IsCapturing ? UixHotkeyInputState.Capturing
        : ErrorText is not null ? UixHotkeyInputState.Error
        : ConflictText is not null ? UixHotkeyInputState.Conflict
        : UixHotkeyInputState.Idle;

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Starts a capture (stops any other field's capture first). False when disabled, hidden or already capturing.</summary>
    public bool BeginCapture()
    {
        if (!Enabled || !Visible || logic.IsCapturing)
        {
            return false;
        }
        ActiveCapture?.CancelCapture();
        if (!logic.Begin())
        {
            return false;
        }
        ActiveCapture = this;
        SuppressHotkeys?.Invoke(true);
        OnCaptureStarted?.Invoke();
        return true;
    }

    /// <summary>Cancels a running capture (nothing is written).</summary>
    public void CancelCapture()
    {
        if (!logic.IsCapturing)
        {
            return;
        }
        logic.End(cancelled: true);
        Finish(cancelled: true);
    }

    private void Finish(bool cancelled)
    {
        if (ReferenceEquals(ActiveCapture, this))
        {
            ActiveCapture = null;
        }
        SuppressHotkeys?.Invoke(false);
        OnCaptureEnded?.Invoke(cancelled);
        if (!cancelled && logic.Captured is { } captured)
        {
            OnCaptured?.Invoke(captured.Clone());
        }
    }

    private bool Apply(UixHotkeyCaptureStep step)
    {
        switch (step)
        {
            case UixHotkeyCaptureStep.Completed:
                Finish(cancelled: false);
                return true;
            case UixHotkeyCaptureStep.Cancelled:
                Finish(cancelled: true);
                return true;
            case UixHotkeyCaptureStep.Handled:
                return true;
            default:
                return false;
        }
    }

    /// <summary>Routes a key press to the running capture; true when it was consumed (marked handled).</summary>
    public bool RouteKeyDown(KeyEvent args)
    {
        if (!logic.IsCapturing)
        {
            return false;
        }
        Apply(logic.KeyDown(args.KeyCode));
        // Vanilla marks every key down handled while capturing (also swallowed keys).
        args.Handled = true;
        return true;
    }

    public bool RouteKeyUp(KeyEvent args)
    {
        if (!logic.IsCapturing)
        {
            return false;
        }
        if (Apply(logic.KeyUp(Clock())))
        {
            args.Handled = true;
            return true;
        }
        return false;
    }

    public bool RouteMouseDown(MouseEvent args)
    {
        if (!logic.IsCapturing)
        {
            return false;
        }
        Apply(logic.MouseDown(args.Button));
        args.Handled = true;
        return true;
    }

    public bool RouteMouseUp(MouseEvent args)
    {
        if (!logic.IsCapturing)
        {
            return false;
        }
        if (Apply(logic.MouseUp(Clock())))
        {
            args.Handled = true;
            return true;
        }
        return false;
    }

    /// <summary>Completes a capture whose release delay has passed (call every frame; the field and the guard do).</summary>
    public void PollCapture() => Apply(logic.Poll(Clock()));

    protected override void OnActivated()
    {
        if (!logic.IsCapturing)
        {
            BeginCapture();
        }
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (RouteKeyDown(args))
        {
            return;
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnKeyUp(ICoreClientAPI capi, KeyEvent args)
    {
        if (RouteKeyUp(args))
        {
            return;
        }
        base.OnKeyUp(capi, args);
    }

    public override void OnKeyPress(ICoreClientAPI capi, KeyEvent args)
    {
        if (logic.IsCapturing)
        {
            args.Handled = true;
            return;
        }
        base.OnKeyPress(capi, args);
    }

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        if (RouteMouseDown(args))
        {
            return;
        }
        base.OnMouseDown(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (RouteMouseUp(args))
        {
            return;
        }
        base.OnMouseUp(capi, args);
    }

    protected override void OnHidden() => CancelCapture();

    /// <summary>
    /// The focus ring also marks a running capture (STYLE-GUIDE 12, App. A D15, audit MO-01): the capture state is shown statically
    /// (ring + primary well edge + the "Press a key" prompt), whether the capture started from the keyboard or a click.
    /// </summary>
    protected override bool ShowFocusRing => base.ShowFocusRing || logic.IsCapturing;

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = DefaultHeight;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        composed = true;
        shownKey = "\0";
    }

    /// <summary>(Re)generates the key cap / prompt textures when what is shown changed.</summary>
    private void SyncTexts(UixTheme theme)
    {
        IReadOnlyList<string> parts = logic.IsCapturing ? UixHotkeyText.PartsWhileCapturing(logic.Capturing) : UixHotkeyText.Parts(value);
        string promptText = logic.IsCapturing ? CapturePrompt : UnboundText;
        string key = (logic.IsCapturing ? "c|" : "i|") + string.Join("\u0001", parts) + "|" + promptText;
        if (key == shownKey)
        {
            return;
        }
        shownKey = key;
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight); // key caps: essential, sm (TY-03)
        while (caps.Count > parts.Count)
        {
            caps[^1].Dispose();
            caps.RemoveAt(caps.Count - 1);
        }
        for (int i = 0; i < parts.Count; i++)
        {
            if (i >= caps.Count)
            {
                caps.Add(new UixTextTexture(api));
            }
            caps[i].Generate(parts[i], font);
        }
        capsFull = string.Join(" + ", parts);
        ellipsis.Generate(UixTextFit.Ellipsis, font);
        // TY-06: a prompt wider than the field ellipsizes with its full text on hover.
        CairoFont promptFont = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);
        promptFull = promptText ?? "";
        float room = (float)Bounds.OuterWidth - 2f * PaddingX * GuiScale;
        prompt.Generate(UixTextFit.Truncate(promptFull, room, s => UixTextTexture.Measure(s, promptFont).Width), promptFont);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        PollCapture();
        if (!composed)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        SyncTexts(theme);

        bool capturing = logic.IsCapturing;
        capture.AnimateTo(capturing ? 1f : 0f, theme.Motion.Seconds(UixDuration.Fast), UixEasing.Resolve(theme.Motion.EasingStandard));
        capture.Update(deltaTime);

        UixColor border = InputState switch
        {
            UixHotkeyInputState.Error => c.Danger,
            UixHotkeyInputState.Conflict => c.Warning,
            _ => visual.BorderColor,
        };
        float p = capture.Value;
        if (p > 0.001f)
        {
            // D15: a steady primary edge while capturing (the former 1.6 s "breathe" pulse is banned, STYLE-GUIDE 12).
            border = UixColor.Lerp(border, c.Primary, p);
        }
        UixVisual chrome = visual with
        {
            BorderColor = border,
            BorderWidth = Math.Max(visual.BorderWidth, InputState is UixHotkeyInputState.Idle ? visual.BorderWidth : 1.5f),
        };
        if (p > 0.001f)
        {
            chrome = chrome.WithFill(UixColor.Lerp(visual.FillFrom, c.Primary.MultiplyAlpha(0.12f), p * 0.6f));
        }
        DrawShape(runtime, chrome);

        float x = rect.X + PaddingX * scale;
        float cy = rect.CenterY;
        textTips.Clear();
        if (caps.Count == 0)
        {
            UixColor tone = capturing ? c.TextMuted : UixFormStyles.Placeholder(c);
            prompt.Render(x, cy - prompt.Height * 0.5f, tone.MultiplyAlpha(visual.Opacity), ZDepth);
            textTips.AddCut(prompt, x, cy - prompt.Height * 0.5f, promptFull);
        }
        else
        {
            float capH = Math.Min(CapHeight * scale, rect.Height - CapClearanceY * scale);
            float right = rect.Right - PaddingX * scale;
            float start = x;
            // TY-06: caps that do not fit are never dropped silently: the ones that fit, then a muted ellipsis, and the whole
            // combination on hover (hit rect = the drawn caps and ellipsis).
            capWidths.Clear();
            foreach (UixTextTexture cap in caps)
            {
                capWidths.Add(cap.Width + 2f * CapPaddingX * scale);
            }
            float ellipsisW = ellipsis.Width;
            int fit = UixChipLayout.FitCount(capWidths, right - x, CapGap * scale, _ => ellipsisW);
            for (int i = 0; i < fit; i++)
            {
                UixTextTexture cap = caps[i];
                float w = capWidths[i];
                var capRect = new UixRect(x, cy - capH * 0.5f, w, capH);
                float edge = CapEdge * scale;
                runtime.Shapes.Draw(UixShapeStyle.Solid(capRect, c.Border, theme.Radii.Sm * scale) with { Opacity = visual.Opacity }, ZDepth);
                var face = new UixRect(capRect.X, capRect.Y, capRect.Width, capRect.Height - edge);
                UixColor faceFill = UixColor.Lerp(c.SurfaceRaised, c.Primary, 0.25f * p);
                runtime.Shapes.Draw(UixShapeStyle.Solid(face, faceFill, theme.Radii.Sm * scale) with { Opacity = visual.Opacity }, ZDepth);
                cap.Render(capRect.X + CapPaddingX * scale, face.CenterY - cap.Height * 0.5f, c.Text.MultiplyAlpha(visual.Opacity), ZDepth);
                x += w + CapGap * scale;
            }
            if (fit < caps.Count)
            {
                if (!ellipsis.IsEmpty && x + ellipsisW <= right)
                {
                    ellipsis.Render(x, cy - ellipsis.Height * 0.5f, c.TextMuted.MultiplyAlpha(visual.Opacity), ZDepth);
                    x += ellipsisW;
                }
                textTips.Add(start, cy - capH * 0.5f, Math.Max(0f, x - start), capH, capsFull);
            }
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);

        // State dot at the right edge (conflict / error).
        if (!capturing && InputState is UixHotkeyInputState.Conflict or UixHotkeyInputState.Error)
        {
            float d = StateDotSize * scale;
            UixColor dot = InputState == UixHotkeyInputState.Error ? c.Danger : c.Warning;
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(rect.Right - PaddingX * scale - d, cy - d * 0.5f, d, d), dot, d * 0.5f)
                with { Opacity = visual.Opacity }, ZDepth);
        }
    }

    public override void Dispose()
    {
        CancelCapture();
        base.Dispose();
        foreach (UixTextTexture cap in caps)
        {
            cap.Dispose();
        }
        caps.Clear();
        prompt.Dispose();
        ellipsis.Dispose();
        textTips.Dispose();
    }
}

/// <summary>
/// Invisible routing element for composers that host <see cref="UixHotkeyInput"/>s next to other clickable elements: add it
/// FIRST (it must see events before any other element). While a field captures, every key / mouse event goes to that field
/// (handled), so no button, list or text editor reacts to the keys being bound; it also polls the capture every frame.
/// </summary>
public class UixHotkeyCaptureGuard : GuiElement
{
    public UixHotkeyCaptureGuard(ICoreClientAPI capi)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
    }

    public override void RenderInteractiveElements(float deltaTime) => UixHotkeyInput.ActiveCapture?.PollCapture();

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args) => UixHotkeyInput.ActiveCapture?.RouteKeyDown(args);

    public override void OnKeyUp(ICoreClientAPI capi, KeyEvent args) => UixHotkeyInput.ActiveCapture?.RouteKeyUp(args);

    public override void OnKeyPress(ICoreClientAPI capi, KeyEvent args)
    {
        if (UixHotkeyInput.ActiveCapture is not null)
        {
            args.Handled = true;
        }
    }

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args) => UixHotkeyInput.ActiveCapture?.RouteMouseDown(args);

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args) => UixHotkeyInput.ActiveCapture?.RouteMouseUp(args);
}
