using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Shared caret drawing for the Uix editors: a thin text-coloured bar drawn with the SDF renderer,
/// blinking 530 ms on / 530 ms off and restarting (visible) whenever the caret moves. Public for the global text input restyle
/// (tier B, <c>RestyleTextInputs</c>), which draws the same caret over vanilla text fields.
/// </summary>
public sealed class UixCaret
{
    private const float HalfPeriod = 0.53f;

    /// <summary>Caret bar width (unscaled; drawn as a whole-pixel line).</summary>
    private const float Width = 1.25f;
    private float time;

    public void Restart() => time = 0f;

    /// <summary>Advances the blink clock; true while the caret is in its visible half.</summary>
    public bool Advance(float deltaTime)
    {
        if (UixRuntime.Current?.Theme.Motion.ContinuousEnabled() == false)
        {
            // MO-01 (STYLE-GUIDE 12): with motion off the caret shows steadily (its off-state).
            time = 0f;
            return true;
        }
        if (deltaTime > 0f && !float.IsNaN(deltaTime))
        {
            time = (time + deltaTime) % (2f * HalfPeriod);
        }
        return time < HalfPeriod;
    }

    /// <summary>Draws the caret with its top-left at (x, y), render pixels.</summary>
    public static void Draw(float x, float y, float height, float opacity, float z)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null)
        {
            return;
        }
        float scale = UixPixel.SafeScale(Vintagestory.API.Config.RuntimeEnv.GUIScale);
        float width = UixPixel.Line(Width, scale);
        UixColor color = runtime.Theme.Colors.Text.MultiplyAlpha(opacity);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), width, height), color, 0f), z);
    }

    /// <summary>The shortened caret height (80% of the font's line box) and its offset inside the line box.</summary>
    public static (float Offset, float Height) Shorten(double lineHeight)
    {
        float h = (float)lineHeight * 0.8f;
        return (((float)lineHeight - h) * 0.5f, h);
    }
}

/// <summary>
/// Single-line editor used inside the Uix text fields: vanilla <see cref="GuiElementTextInput"/> for text
/// editing, selection, clipboard and keyboard handling, with every vanilla decoration removed (no emboss
/// baked into the static texture, no focus highlight, no vanilla caret). The owning Uix field draws the
/// chrome, placeholder and focus ring; this class draws a themed caret.
/// <para>
/// Password fields (vanilla's <c>HideCharacters()</c>, e.g. the main menu login): vanilla keeps the typed text unchanged in its
/// lines (<c>GetText()</c> returns exactly what was typed) and only DRAWS one <see cref="VanillaMaskChar"/> per character, measuring
/// its own caret on the same masked string. The themed caret does the same (<see cref="DrawCaret"/>); it used to measure the real
/// characters, so it sat a few pixels right of the drawn mask (seen as a trailing space).
/// </para>
/// </summary>
public class UixTextEditor : GuiElementTextInput, IUixFocusRingOwner
{
    /// <summary>
    /// The character vanilla draws (and measures the caret on) for each hidden character: <c>GuiElementEditableTextBase.RecomposeText</c>
    /// and <c>SetCaretPos</c> build the masked line with <c>Insert(0, "\a", length)</c> (1.22.7 decompile).
    /// </summary>
    public const char VanillaMaskChar = '\a';

    /// <summary>Reads vanilla's internal <c>hideCharacters</c> flag (null when the field is missing: the caret measures the text).</summary>
    private static readonly Func<GuiElementEditableTextBase, bool>? HidesCharacters = CompileHideFlagReader();

    private readonly UixCaret caret = new();
    private bool composedOnce;

    public UixTextEditor(ICoreClientAPI capi, ElementBounds bounds, CairoFont font)
        : base(capi, bounds, null, font)
    {
        disabledAlpha = enabledAlpha * UixFormStyles.DisabledOpacity;
        OnCaretPositionChanged = (_, _) => caret.Restart();
    }

    /// <summary>Sees focused key-downs first; return true to consume the key (e.g. Escape clears a search).</summary>
    public Func<KeyEvent, bool>? KeyFilter { get; set; }

    /// <summary>Raised after the editor lost focus (commit point for number inputs).</summary>
    public Action? FocusLostHandler { get; set; }

    /// <summary>Raised after the editor gained focus.</summary>
    public Action? FocusGainedHandler { get; set; }

    /// <summary>
    /// Raised after a left press on the (enabled) editor placed the caret. The composer stops at the element that handles a press, so
    /// elements added after the editor (a field's action menu) never see it: the owning field reports it (<see cref="UixSearchInput"/>).
    /// </summary>
    public Action? PressedHandler { get; set; }

    /// <summary>Opacity applied to the caret (the owning field's opacity).</summary>
    public float CaretOpacity { get; set; } = 1f;

    /// <summary>Ortho depth of the caret.</summary>
    public float ZDepth { get; set; } = 50f;

    /// <summary>True once the composer has composed this editor (bounds are parented and valid).</summary>
    public bool IsComposed => composedOnce;

    /// <summary>The field chrome that draws this editor's focus ring (set by <see cref="UixTextFieldBase"/>).</summary>
    public IUixFocusRingOwner? FocusRingOwner { get; set; }

    /// <summary>
    /// The composer's keyboard focus is on this editor, but the owning field draws the ring around the whole field: vanilla's focus
    /// overlay (a white rectangle at the editor's inset bounds after Tab) is hidden while the owner draws its ring, else it showed as a
    /// second, inner box inside the ring.
    /// </summary>
    public bool DrawsOwnFocusRing => FocusRingOwner?.DrawsOwnFocusRing == true;

    /// <summary>True while vanilla draws this editor's text masked (<c>HideCharacters()</c>).</summary>
    public bool IsHidingCharacters => HidesCharacters?.Invoke(this) == true;

    private static Func<GuiElementEditableTextBase, bool>? CompileHideFlagReader()
    {
        try
        {
            System.Reflection.FieldInfo? field = typeof(GuiElementEditableTextBase).GetField("hideCharacters",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (field is null || field.FieldType != typeof(bool))
            {
                return null;
            }
            // A compiled getter: no boxing per frame (the caret is drawn every frame while focused).
            var target = System.Linq.Expressions.Expression.Parameter(typeof(GuiElementEditableTextBase), "editor");
            return System.Linq.Expressions.Expression.Lambda<Func<GuiElementEditableTextBase, bool>>(
                System.Linq.Expressions.Expression.Field(target, field), target).Compile();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Sets enabled without recomposing (safe before the composer composed the editor).</summary>
    internal void SetEnabledState(bool value)
    {
        if (composedOnce)
        {
            Enabled = value;
            return;
        }
        enabled = value;
        MouseOverCursor = value ? "textselect" : null;
        Font.Color[3] = value ? enabledAlpha : disabledAlpha;
    }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
        // The vanilla implementation embosses a well into the composer's static texture; let it draw
        // into a throwaway surface instead (it also builds the highlight texture and the text texture).
        using var scratch = new ImageSurface(Format.Argb32, 1, 1);
        using var scratchCtx = new Context(scratch);
        // Vanilla also forces a disabled editor's text alpha to 0.35 here; keep ours (set by SetEnabledState).
        bool wasEnabled = enabled;
        enabled = true;
        try
        {
            base.ComposeTextElements(scratchCtx, scratch);
        }
        finally
        {
            enabled = wasEnabled;
        }
        composedOnce = true;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        // Vanilla positions the caret and claims the press even when disabled.
        if (!Enabled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        base.OnMouseDownOnElement(capi, args);
        PressedHandler?.Invoke();
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (HasFocus && Enabled && KeyFilter?.Invoke(args) == true)
        {
            args.Handled = true;
            return;
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        caret.Restart();
        FocusGainedHandler?.Invoke();
    }

    public override void OnFocusLost()
    {
        bool had = HasFocus;
        base.OnFocusLost();
        if (had)
        {
            FocusLostHandler?.Invoke();
        }
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        // Inside a scroll view: skip when scrolled out, and clip the vanilla scissor to the viewport.
        ElementBounds real = Bounds;
        ElementBounds? clip = InsideClipBounds;
        UixRect clipRect = default;
        if (clip is not null)
        {
            clipRect = UixScissor.RectOf(clip);
            var own = new UixRect((float)real.renderX, (float)real.renderY, (float)real.OuterWidth, (float)real.OuterHeight);
            if (!own.Intersects(clipRect))
            {
                return;
            }
            if (!clipRect.Contains(own))
            {
                Bounds = new UixClippedEditorBounds(real, clipRect);
            }
        }

        // Hide focus from the vanilla renderer: it would draw a white highlight and its own caret.
        bool focused = hasFocus;
        hasFocus = false;
        try
        {
            base.RenderInteractiveElements(deltaTime);
        }
        finally
        {
            hasFocus = focused;
            Bounds = real;
            if (clip is not null)
            {
                // Vanilla switched the scissor test off: restore the viewport's clip for later elements.
                UixScissor.Reapply(api);
            }
        }
        if (!focused || !caret.Advance(deltaTime))
        {
            return;
        }
        if (clip is not null)
        {
            UixScissor.Push(api, clipRect);
        }
        try
        {
            DrawCaret();
        }
        finally
        {
            if (clip is not null)
            {
                UixScissor.Pop(api);
            }
        }
    }

    private void DrawCaret()
    {
        // Same geometry as the vanilla caret (GuiElementEditableTextBase.SetCaretPos / RenderInteractiveElements), including its
        // masked measure for a password field: the caret follows the drawn mask characters, never the hidden text.
        string line = lines.Count > 0 ? lines[0] : "";
        int pos = Math.Clamp(CaretPosInLine, 0, line.Length);
        string measured = IsHidingCharacters ? new string(VanillaMaskChar, pos) : line.Substring(0, pos);
        double caretX = Font.GetTextExtents(measured).XAdvance;
        double leftOffset = Math.Max(0.0, caretX - Bounds.InnerWidth);
        if (caretX - leftOffset >= Bounds.InnerWidth + 1)
        {
            return;
        }
        double fontHeight = Font.GetFontExtents().Height;
        double top = Math.Max(0.0, Bounds.OuterHeight - fontHeight) / 2.0;
        (float offset, float height) = UixCaret.Shorten(fontHeight);
        UixCaret.Draw(
            (float)(Bounds.renderX + caretX + scaled(1.5) - leftOffset),
            (float)(Bounds.renderY + top) + offset,
            height, CaretOpacity, ZDepth + 0.5f);
    }

    /// <summary>Sets the text without raising <see cref="GuiElementEditableTextBase.OnTextChanged"/>.</summary>
    public void SetValueSilently(string text)
    {
        Action<string> handler = OnTextChanged;
        OnTextChanged = null;
        try
        {
            SetValue(text);
        }
        finally
        {
            OnTextChanged = handler;
        }
    }
}

/// <summary>
/// Multi-line editor used inside <see cref="UixTextArea"/>: vanilla <see cref="GuiElementTextArea"/> with
/// fixed height (no auto-grow), no emboss, no focus highlight and a themed caret.
/// </summary>
public class UixTextAreaEditor : GuiElementTextArea, IUixFocusRingOwner
{
    private readonly UixCaret caret = new();
    private readonly double enabledAlpha;
    private bool composedOnce;

    public UixTextAreaEditor(ICoreClientAPI capi, ElementBounds bounds, CairoFont font)
        : base(capi, bounds, null, font)
    {
        Autoheight = false;
        MouseOverCursor = "textselect";
        enabledAlpha = font.Color[3];
        OnCaretPositionChanged = (_, _) => caret.Restart();
    }

    /// <summary>The field chrome that draws this editor's focus ring (set by <see cref="UixTextFieldBase"/>).</summary>
    public IUixFocusRingOwner? FocusRingOwner { get; set; }

    /// <summary>Vanilla's focus overlay is hidden while the owning field draws its ring (see <see cref="UixTextEditor.DrawsOwnFocusRing"/>).</summary>
    public bool DrawsOwnFocusRing => FocusRingOwner?.DrawsOwnFocusRing == true;

    public Action? FocusLostHandler { get; set; }

    public float CaretOpacity { get; set; } = 1f;

    public float ZDepth { get; set; } = 50f;

    public bool IsComposed => composedOnce;

    public override bool Enabled
    {
        get => base.Enabled;
        set
        {
            bool changed = value != enabled;
            ApplyEnabled(value);
            if (changed && composedOnce)
            {
                // Re-rasterise the text with the new alpha.
                SetValueSilently(string.Join("", lines), keepCaret: true);
            }
        }
    }

    private void ApplyEnabled(bool value)
    {
        enabled = value;
        MouseOverCursor = value ? "textselect" : null;
        Font.Color[3] = value ? enabledAlpha : enabledAlpha * UixFormStyles.DisabledOpacity;
    }

    /// <summary>Sets enabled without recomposing (safe before the composer composed the editor).</summary>
    internal void SetEnabledState(bool value)
    {
        if (composedOnce)
        {
            Enabled = value;
        }
        else
        {
            ApplyEnabled(value);
        }
    }

    public override void ComposeTextElements(Context ctx, ImageSurface surface)
    {
        using var scratch = new ImageSurface(Format.Argb32, 1, 1);
        using var scratchCtx = new Context(scratch);
        base.ComposeTextElements(scratchCtx, scratch);
        composedOnce = true;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!Enabled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        caret.Restart();
    }

    public override void OnFocusLost()
    {
        bool had = HasFocus;
        base.OnFocusLost();
        if (had)
        {
            FocusLostHandler?.Invoke();
        }
    }

    /// <summary>The number of text lines the editor currently holds.</summary>
    public int LineCount => lines.Count;

    public override void RenderInteractiveElements(float deltaTime)
    {
        // Inside a scroll view: skip when scrolled out, otherwise clip to the viewport (the vanilla text
        // area sets no scissor of its own).
        ElementBounds? clip = InsideClipBounds;
        if (clip is not null)
        {
            UixRect clipRect = UixScissor.RectOf(clip);
            var own = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
            if (!own.Intersects(clipRect))
            {
                return;
            }
            UixScissor.Push(api, clipRect);
        }
        try
        {
            RenderClipped(deltaTime);
        }
        finally
        {
            if (clip is not null)
            {
                UixScissor.Pop(api);
            }
        }
    }

    private void RenderClipped(float deltaTime)
    {
        bool focused = hasFocus;
        hasFocus = false;
        try
        {
            base.RenderInteractiveElements(deltaTime);
        }
        finally
        {
            hasFocus = focused;
        }
        if (!focused || !caret.Advance(deltaTime) || lines.Count == 0)
        {
            return;
        }
        int lineIndex = Math.Clamp(CaretPosLine, 0, lines.Count - 1);
        string line = lines[lineIndex];
        int pos = Math.Clamp(CaretPosInLine, 0, line.Length);
        double caretX = Font.GetTextExtents(line.Substring(0, pos)).XAdvance;
        double fontHeight = Font.GetFontExtents().Height;
        (float offset, float height) = UixCaret.Shorten(fontHeight);
        UixCaret.Draw(
            (float)(Bounds.renderX + caretX + scaled(1.5)),
            (float)(Bounds.renderY + fontHeight * lineIndex) + offset,
            height, CaretOpacity, ZDepth + 0.5f);
    }

    /// <summary>Sets the text without raising <see cref="GuiElementEditableTextBase.OnTextChanged"/>.</summary>
    public void SetValueSilently(string text, bool keepCaret = false)
    {
        Action<string> handler = OnTextChanged;
        OnTextChanged = null;
        try
        {
            if (keepCaret)
            {
                LoadValue(Lineize(text));
            }
            else
            {
                SetValue(text);
            }
        }
        finally
        {
            OnTextChanged = handler;
        }
    }

    /// <summary>Current text lines (copy).</summary>
    public IReadOnlyList<string> Lines => GetLines();
}

/// <summary>
/// Stand-in bounds for a vanilla single-line editor that is partly scrolled out of a scroll view.
/// <para>
/// The vanilla <c>GuiElementTextInput</c> sets a raw GL scissor from its own bounds while drawing its text,
/// which would override the viewport's clip. It computes that scissor from <c>renderX</c>, <c>renderY</c>,
/// <c>InnerHeight</c>, <c>OuterWidthInt</c> and <c>OuterHeightInt</c>, and positions the text with
/// <c>renderX</c> / <c>renderY</c> only. These bounds keep the real position (so the text does not move)
/// but report sizes that make the vanilla scissor the editor's box intersected with the viewport
/// (vertically and on the right; vanilla's extra right / bottom spacing is assumed to be 0). Swapped in for
/// the duration of the vanilla render call only.
/// </para>
/// </summary>
internal sealed class UixClippedEditorBounds : ElementBounds
{
    private readonly ElementBounds real;
    private readonly double innerHeight;
    private readonly int outerWidth;
    private readonly int outerHeight;

    public UixClippedEditorBounds(ElementBounds real, UixRect clip)
    {
        this.real = real ?? throw new ArgumentNullException(nameof(real));
        double rx = real.renderX;
        double ry = real.renderY;
        double ih = real.InnerHeight;
        double bottom = Math.Min(ry + ih, clip.Bottom);
        double top = Math.Max(ry + ih - real.OuterHeightInt, clip.Y);
        innerHeight = bottom - ry;
        outerHeight = Math.Max(0, (int)Math.Floor(bottom - top));
        outerWidth = Math.Max(0, (int)Math.Floor(Math.Min(rx + real.OuterWidthInt, clip.Right) - rx));
    }

    public override double renderX => real.renderX;

    public override double renderY => real.renderY;

    public override double InnerWidth => real.InnerWidth;

    public override double InnerHeight => innerHeight;

    public override double OuterWidth => real.OuterWidth;

    public override double OuterHeight => real.OuterHeight;

    public override int OuterWidthInt => outerWidth;

    public override int OuterHeightInt => outerHeight;
}
