using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Shared chrome of the text-entry controls (text input, search, number, text area). A field is TWO
/// composer elements:
/// <list type="bullet">
/// <item>a vanilla editor (<see cref="UixTextEditor"/> / <see cref="UixTextAreaEditor"/>) inset into the
/// field, which does all text editing, caret, selection, clipboard and keyboard work, and</item>
/// <item>this chrome, which draws the field (well, border, hover / invalid / disabled states, focus ring
/// while the editor has focus), the placeholder, extra parts (icons, steppers, clear button) and the
/// helper / error line below the field.</item>
/// </list>
/// The <c>AddUix*</c> composer extensions add the editor BEFORE the chrome (so the editor gets mouse
/// presses first) while the chrome's lower <see cref="DrawOrder"/> draws it underneath. Presses in the
/// field's padding focus the editor. Bounds must be fixed (x, y, width; height 0 = size token).
/// <para>
/// The helper / error line is drawn BELOW the bounds (gap + one xs line, see
/// <see cref="HelperBlockHeight"/>); reserve that space when laying out.
/// </para>
/// </summary>
public abstract class UixTextFieldBase : UixElement
{
    private const string TextCursor = "textselect";
    private const string PartCursor = "linkselect";

    private readonly UixTextTexture placeholderText;
    private readonly UixTextTexture helperText;
    private readonly UixIconTexture errorIcon;
    private string? placeholder;
    private string? helper;
    private string? error;
    private bool invalid;
    private bool composed;
    private string? pendingText;
    private bool suppressTextChanged;

    protected UixTextFieldBase(ICoreClientAPI capi, ElementBounds bounds, string? placeholder, string? text, float fontSize)
        : base(capi, bounds, UixFormStyles.InputClass)
    {
        this.placeholder = placeholder;
        pendingText = text;
        FontSize = fontSize;
        placeholderText = new UixTextTexture(capi);
        helperText = new UixTextTexture(capi);
        errorIcon = new UixIconTexture(capi);
    }

    /// <summary>Raised with the full text whenever the user edits it.</summary>
    public Action<string>? OnTextChanged { get; set; }

    /// <summary>Unscaled font size of the field text.</summary>
    protected float FontSize { get; }

    /// <summary>The inner vanilla editor (added to the composer together with this chrome).</summary>
    public abstract GuiElementEditableTextBase Editor { get; }

    /// <summary>Draw the chrome before the editor (the editor is added first for input priority).</summary>
    public override double DrawOrder => -0.01;

    protected override bool TracksHover => true;

    protected static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public override bool Enabled
    {
        get => base.Enabled;
        set
        {
            base.Enabled = value;
            if (!value && Editor.HasFocus)
            {
                Editor.OnFocusLost();
            }
            SetEditorEnabled(value);
        }
    }

    /// <summary>Applies the enabled flag to the editor (before compose without recomposing).</summary>
    protected abstract void SetEditorEnabled(bool value);

    public string Text
    {
        get => composed ? Editor.GetText() : pendingText ?? "";
        set
        {
            if (composed)
            {
                SetEditorText(value ?? "", notify: false);
            }
            else
            {
                pendingText = value;
            }
        }
    }

    public string? Placeholder
    {
        get => placeholder;
        set
        {
            placeholder = value;
            if (composed)
            {
                GeneratePlaceholder();
            }
        }
    }

    /// <summary>Muted hint line under the field (hidden while <see cref="ErrorText"/> is set).</summary>
    public string? HelperText
    {
        get => helper;
        set
        {
            helper = value;
            if (composed)
            {
                GenerateHelper();
            }
        }
    }

    /// <summary>Error line under the field; setting a non-empty error also marks the field invalid.</summary>
    public string? ErrorText
    {
        get => error;
        set
        {
            error = value;
            UpdateStyleClass();
            if (composed)
            {
                GenerateHelper();
            }
        }
    }

    /// <summary>Invalid (aria-invalid) state: danger border and error-coloured focus ring.</summary>
    public bool Invalid
    {
        get => invalid || !string.IsNullOrEmpty(error);
        set
        {
            invalid = value;
            UpdateStyleClass();
        }
    }

    /// <summary>Space below the field the helper / error line takes (unscaled), for layout.</summary>
    public static float HelperBlockHeight(UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        float line = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        return UixInputLayout.HelperBlockHeight(UixFormMetrics.HelperGap(theme), line);
    }

    private void UpdateStyleClass()
    {
        string wanted = Invalid ? UixFormStyles.InputInvalidClass : UixFormStyles.InputClass;
        if (!string.Equals(StyleClass, wanted, StringComparison.Ordinal))
        {
            StyleClass = wanted;
        }
    }

    /// <summary>Editor bounds for this field's insets (both share the same parent bounds).</summary>
    protected static ElementBounds EditorBounds(ElementBounds field, UixInsets insets)
        => ElementBounds.Fixed(
            field.fixedX + insets.Left,
            field.fixedY + insets.Top,
            Math.Max(1, field.fixedWidth - insets.Left - insets.Right),
            Math.Max(1, field.fixedHeight - insets.Top - insets.Bottom));

    /// <summary>Editor font: body face at <paramref name="size"/>, text colour, natural line spacing.</summary>
    protected static CairoFont EditorFont(float size)
    {
        UixTheme theme = CurrentTheme;
        CairoFont font = UixFonts.Create(theme.Typography, size, theme.Typography.BodyWeight, theme.Colors.Text);
        // The vanilla editors place lines and the caret by the font extents; keep the font's natural spacing.
        font.LineHeightMultiplier = 1.0;
        return font;
    }

    /// <summary>Wires the editor's change / focus events to this chrome. Call from the subclass constructor.</summary>
    protected void AttachEditor()
    {
        Editor.OnTextChanged = HandleEditorTextChanged;
        // The chrome draws the focus ring around the whole field; the editor (the composer's focused element) defers to it, so
        // vanilla's focus overlay does not add a second box at the editor's inset bounds.
        switch (Editor)
        {
            case UixTextEditor single:
                single.FocusRingOwner = this;
                break;
            case UixTextAreaEditor area:
                area.FocusRingOwner = this;
                break;
        }
    }

    private void HandleEditorTextChanged(string text)
    {
        if (suppressTextChanged)
        {
            return;
        }
        OnEditorTextChanged(text, byUser: true);
        OnTextChanged?.Invoke(text);
    }

    /// <summary>
    /// Called whenever the editor text changed: by the user (<paramref name="byUser"/>; before
    /// <see cref="OnTextChanged"/>) or programmatically.
    /// </summary>
    protected virtual void OnEditorTextChanged(string text, bool byUser)
    {
    }

    /// <summary>Replaces the editor text; <paramref name="notify"/> raises the change callbacks.</summary>
    protected void SetEditorText(string text, bool notify)
    {
        suppressTextChanged = !notify;
        try
        {
            Editor.SetValue(text);
        }
        finally
        {
            suppressTextChanged = false;
        }
        if (!notify)
        {
            OnEditorTextChanged(Editor.GetText(), byUser: false);
        }
    }

    public override void BeforeCalcBounds()
    {
        // Height is resolved in the subclass constructors (the editor bounds are derived from it).
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        composed = true;
        GeneratePlaceholder();
        GenerateHelper();
        errorIcon.Generate(UixIcon.ErrorCircle, UixFormMetrics.ActionIconSize);
        OnCompose();
        // The editor was composed just before (it was added first): now its bounds are valid.
        string initial = pendingText ?? Editor.GetText();
        pendingText = null;
        SetEditorText(initial, notify: false);
    }

    /// <summary>Generates control-specific textures; called from ComposeElements.</summary>
    protected virtual void OnCompose()
    {
    }

    private void GeneratePlaceholder()
    {
        UixTheme theme = CurrentTheme;
        CairoFont font = UixFonts.Create(theme.Typography, FontSize, theme.Typography.BodyWeight);
        // A translated placeholder can be longer than the field: it ends in the ellipsis instead of running out of it.
        placeholderText.Generate(PlaceholderRoom is { } room
            ? UixTextFit.Truncate(placeholder, room, s => UixTextTexture.Measure(s, font).Width) : placeholder ?? "", font);
    }

    /// <summary>The placeholder's room in render pixels; null (default) draws it in full.</summary>
    protected virtual float? PlaceholderRoom => null;

    private void GenerateHelper()
    {
        UixTheme theme = CurrentTheme;
        string text = !string.IsNullOrEmpty(error) ? error : helper ?? "";
        // Essential text (helper / error) at sm, the essential floor (TY-03, D5; was xs).
        helperText.Generate(text, UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight));
    }

    protected override void SyncInteraction()
    {
        // The chrome follows the editor when vanilla code disables / enables the editor itself (GetTextInput(key).Enabled = false, e.g.
        // the dungeon tile constraint dialog): dimmed, no focus ring, no text cursor, like the field's own Enabled.
        if (composed && Editor.Enabled != base.Enabled)
        {
            base.Enabled = Editor.Enabled;
        }
        bool focused = Editor.HasFocus;
        if (focused && !Interaction.IsFocused)
        {
            Interaction.Focus(viaPointer: true);
        }
        else if (!focused && Interaction.IsFocused)
        {
            Interaction.Blur();
        }
        // CSS :hover:not(:focus) - a focused field keeps its resting border under the pointer.
        if (focused)
        {
            Interaction.SetHovered(false);
        }
    }

    protected override bool ShowFocusRing => Enabled && Editor.HasFocus;

    protected override UixColor FocusRingColor(UixTheme theme)
        => Invalid ? UixFormStyles.ErrorText(theme.Colors) : theme.Colors.FocusRing;

    public override string MouseOverCursor
    {
        get
        {
            if (!Enabled)
            {
                return null!;
            }
            return IsOverPart(api.Input.MouseX, api.Input.MouseY) ? PartCursor : TextCursor;
        }
    }

    /// <summary>True when the pointer is over a clickable part (stepper, clear button).</summary>
    protected virtual bool IsOverPart(int mouseX, int mouseY) => false;

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!Enabled || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        args.Handled = true;
        if (!OnPartPressed(args.X, args.Y))
        {
            FocusEditorAt(args.X, args.Y);
        }
    }

    /// <summary>A press inside the field but outside the editor; return true when a part handled it.</summary>
    protected virtual bool OnPartPressed(int mouseX, int mouseY) => false;

    /// <summary>Focuses the editor and puts the caret nearest to the pointer.</summary>
    protected void FocusEditorAt(int mouseX, int mouseY)
    {
        GuiElementEditableTextBase editor = Editor;
        if (!editor.Focusable)
        {
            return;
        }
        if (!editor.HasFocus)
        {
            editor.OnFocusGained();
        }
        editor.SetCaretPos(mouseX - editor.Bounds.absX, Math.Clamp(mouseY - editor.Bounds.absY, 0, editor.Bounds.InnerHeight - 1));
    }

    /// <summary>Focuses the editor without moving the caret.</summary>
    protected void FocusEditor()
    {
        if (Editor.Focusable && !Editor.HasFocus)
        {
            Editor.OnFocusGained();
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        RenderParts(deltaTime, visual, runtime);

        if (!placeholderText.IsEmpty && Editor.GetText().Length == 0)
        {
            (float px, float py) = PlaceholderOrigin(placeholderText.Height);
            placeholderText.Render(px, py, UixFormStyles.Placeholder(runtime.Theme.Colors).MultiplyAlpha(visual.Opacity), ZDepth);
        }

        if (!helperText.IsEmpty)
        {
            RenderHelper(visual, runtime);
        }
    }

    /// <summary>Draws parts on top of the field shape (icons, steppers, actions).</summary>
    protected virtual void RenderParts(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
    }

    /// <summary>
    /// Top-left of the placeholder (render pixels). Default: where a single-line editor draws its text -
    /// the vanilla text inset right of the editor, vertically centred in the field.
    /// </summary>
    protected virtual (float X, float Y) PlaceholderOrigin(float textureHeight)
    {
        ElementBounds e = Editor.Bounds;
        UixRect field = LayoutRect;
        return ((float)e.renderX + UixInputLayout.EditorTextInsetPx, field.Y + UixPixel.RoundHalfUp((field.Height - textureHeight) * 0.5f));
    }

    private void RenderHelper(UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect field = LayoutRect;
        float x = field.X;
        float y = field.Y + UixInputLayout.HelperTop(field.Height / scale, UixFormMetrics.HelperGap(theme)) * scale;
        // Field opacity applies (disabled field), but the helper is not part of the shape's hover / focus look.
        float opacity = Enabled ? 1f : visual.Opacity;
        if (!string.IsNullOrEmpty(error))
        {
            UixColor color = UixFormStyles.ErrorText(theme.Colors).MultiplyAlpha(opacity);
            float iconSize = UixFormMetrics.ActionIconSize * scale;
            errorIcon.RenderCentered(x + iconSize * 0.5f, y + helperText.Height * 0.5f, color, ZDepth);
            x += iconSize + UixFormMetrics.HelperIconGap(theme) * scale;
            helperText.Render(x, y, color, ZDepth);
        }
        else
        {
            helperText.Render(x, y, theme.Colors.TextMuted.MultiplyAlpha(opacity), ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        placeholderText.Dispose();
        helperText.Dispose();
        errorIcon.Dispose();
    }

    /// <summary>Field height for a size token when the bounds leave it at 0.</summary>
    protected static void EnsureHeight(ElementBounds bounds, float height)
    {
        ArgumentNullException.ThrowIfNull(bounds);
        if (bounds.fixedHeight <= 0)
        {
            bounds.fixedHeight = height;
        }
    }

    /// <summary>The vanilla editor text inset in unscaled pixels at the current GUI scale.</summary>
    protected static float TextInset => UixInputLayout.TextInset(GuiScale);
}

/// <summary>A single-line text input (sizes sm / md) with placeholder, helper / error text and disabled state.</summary>
public class UixTextInput : UixTextFieldBase
{
    private readonly UixTextEditor editor;

    public UixTextInput(
        ICoreClientAPI capi,
        ElementBounds bounds,
        string? text = null,
        string? placeholder = null,
        Action<string>? onChanged = null,
        UixInputSize size = UixInputSize.Md,
        bool enabled = true)
        : base(capi, bounds, placeholder, text, UixFormMetrics.Input(size, CurrentTheme).FontSize)
    {
        UixInputMetrics m = UixFormMetrics.Input(size, CurrentTheme);
        EnsureHeight(bounds, m.Height);
        Size = size;
        editor = new UixTextEditor(capi, EditorBounds(bounds, UixInputLayout.TextInput(m.PaddingX, TextInset)), EditorFont(m.FontSize));
        AttachEditor();
        OnTextChanged = onChanged;
        Enabled = enabled;
    }

    public UixInputSize Size { get; }

    public override GuiElementEditableTextBase Editor => editor;

    /// <summary>The editor as its concrete type (key filter, focus hooks, max length).</summary>
    public UixTextEditor TextEditor => editor;

    protected override float? PlaceholderRoom => (float)editor.Bounds.OuterWidth - UixInputLayout.EditorTextInsetPx;

    protected override void SetEditorEnabled(bool value) => editor.SetEnabledState(value);

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        editor.CaretOpacity = visual.Opacity;
        base.RenderElement(deltaTime, visual, runtime);
    }
}
