using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Shared base of the labelled two-state controls (checkbox, radio, switch): a small control part at the
/// left, vertically centred on the label's first line, with the label and an optional muted description
/// stacked to its right. The whole row is clickable (like an HTML <c>&lt;label&gt;</c>), keyboard
/// activation and the focus ring (around the control part) come from <see cref="UixElement"/>.
/// The element visual describes the control part; the checked state switches the style class and a
/// separate 0..1 progress animates the inner mark (tick, dot, thumb) with the emphasized easing.
/// Leave the bounds' fixed width / height at 0 to size from the text.
/// </summary>
public abstract class UixToggle : UixElement
{
    private readonly UixTextTexture labelText;
    private readonly UixTextTexture descriptionText;
    private readonly string uncheckedClass;
    private readonly string checkedClass;
    private readonly AnimatedValue<float> progress;
    private string label;
    private string? description;
    private bool isChecked;
    private bool composed;
    private float firstLineHeight;

    protected UixToggle(
        ICoreClientAPI capi,
        string label,
        string? description,
        ElementBounds bounds,
        bool isChecked,
        bool enabled,
        string uncheckedClass,
        string checkedClass)
        : base(capi, bounds, isChecked ? checkedClass : uncheckedClass)
    {
        this.label = label ?? "";
        this.description = description;
        this.isChecked = isChecked;
        this.uncheckedClass = uncheckedClass;
        this.checkedClass = checkedClass;
        progress = AnimatedValue.Float(isChecked ? 1f : 0f);
        labelText = new UixTextTexture(capi);
        descriptionText = new UixTextTexture(capi);
        // Decided before the composer assigns tab indices.
        Enabled = enabled;
    }

    /// <summary>Plays the vanilla toggle sound when the user changes the value.</summary>
    public bool PlaySound { get; set; } = true;

    public string Label
    {
        get => label;
        set
        {
            label = value ?? "";
            RegenerateIfComposed();
        }
    }

    public string? Description
    {
        get => description;
        set
        {
            description = value;
            RegenerateIfComposed();
        }
    }

    /// <summary>The checked value. Setting it does not raise the change callback.</summary>
    public bool Checked
    {
        get => isChecked;
        set => SetChecked(value, notify: false);
    }

    /// <summary>Unscaled size of the control part (box, circle or track).</summary>
    protected abstract float ControlWidth { get; }

    protected abstract float ControlHeight { get; }

    /// <summary>Target of the mark animation: 1 when the mark is shown.</summary>
    protected virtual bool MarkVisible => isChecked;

    /// <summary>Current (eased) mark progress 0..1.</summary>
    protected float MarkProgress => progress.Value;

    protected override bool IsClickable => true;

    protected static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Changes the checked value; raises <see cref="OnCheckedChanged"/> when <paramref name="notify"/> is set.</summary>
    public void SetChecked(bool value, bool notify)
    {
        if (value == isChecked)
        {
            RefreshStyleClass();
            return;
        }
        isChecked = value;
        RefreshStyleClass();
        if (notify)
        {
            OnCheckedChanged();
        }
    }

    /// <summary>Re-applies the checked / unchecked style class (subclasses with extra states call this).</summary>
    protected void RefreshStyleClass()
    {
        string wanted = MarkVisible ? checkedClass : uncheckedClass;
        if (!string.Equals(StyleClass, wanted, StringComparison.Ordinal))
        {
            StyleClass = wanted;
        }
    }

    /// <summary>Jumps the mark animation to its target (initial state set by a subclass constructor).</summary>
    protected void SnapMark() => progress.SnapTo(MarkVisible ? 1f : 0f);

    /// <summary>Called after a user-driven change of <see cref="Checked"/>.</summary>
    protected virtual void OnCheckedChanged()
    {
    }

    protected void PlayToggleSound()
    {
        if (PlaySound)
        {
            api.Gui.PlaySound("toggleswitch");
        }
    }

    private static CairoFont LabelFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.BodyWeight);

    private static CairoFont DescriptionFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    /// <summary>
    /// Unscaled content-driven size of a toggle with the given control size and texts (no wrapping).
    /// Main thread only (uses Cairo).
    /// </summary>
    public static (double Width, double Height) Measure(
        float controlWidth, float controlHeight, string? label, string? description, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        double scale = GuiScale;
        UixTextMeasurement l = UixTextTexture.Measure(label, LabelFont(theme));
        UixTextMeasurement d = UixTextTexture.Measure(description, DescriptionFont(theme));
        float firstLine = (float)(UixTextTexture.Measure("Ag", LabelFont(theme)).Height / scale);
        float textWidth = (float)(Math.Max(l.Width, d.Width) / scale);
        float gap = UixFormMetrics.ToggleGap(theme);
        return (
            UixToggleLayout.AutoWidth(controlWidth, gap, textWidth),
            UixToggleLayout.RowHeight(controlHeight, firstLine, (float)(l.Height / scale), (float)(d.Height / scale)));
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth > 0 && Bounds.fixedHeight > 0)
        {
            return;
        }
        (double w, double h) = Measure(ControlWidth, ControlHeight, label, description);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = w;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = h;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        GenerateTexts();
        OnCompose();
        composed = true;
    }

    /// <summary>Generates control-specific textures (icons). Called from ComposeElements.</summary>
    protected virtual void OnCompose()
    {
    }

    private void RegenerateIfComposed()
    {
        if (composed)
        {
            GenerateTexts();
        }
    }

    private void GenerateTexts()
    {
        UixTheme theme = CurrentTheme;
        CairoFont labelFont = LabelFont(theme);
        labelText.Generate(label, labelFont);
        descriptionText.Generate(description ?? "", DescriptionFont(theme));
        firstLineHeight = (float)(UixTextTexture.Measure("Ag", labelFont).Height / UixPixel.SafeScale(RuntimeEnv.GUIScale));
    }

    /// <summary>The control part's rectangle in render pixels.</summary>
    protected UixRect ControlRect
    {
        get
        {
            float scale = GuiScale;
            UixRect row = LayoutRect;
            float top = labelText.IsEmpty ? (row.Height / scale - ControlHeight) * 0.5f : UixToggleLayout.ControlTop(ControlHeight, firstLineHeight);
            return new UixRect(row.X, row.Y + UixPixel.RoundHalfUp(top * scale), ControlWidth * scale, ControlHeight * scale);
        }
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current) => (current.Translate(ControlRect, GuiScale), current.Radius);

    /// <summary>The pressed box moves 1 px (ST-01), the hit area stays on the rest rect.</summary>
    protected override bool HitFollowsOffset => false;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixMotion motion = runtime.Theme.Motion;
        progress.AnimateTo(MarkVisible ? 1f : 0f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingEmphasized));
        progress.Update(deltaTime);

        UixRect control = ControlRect;
        runtime.Shapes.Draw(visual.ToShapeStyle(control, runtime.Theme, GuiScale), ZDepth);
        // ST-01: the mark (tick, dot, thumb) follows the pressed box (OffsetY +1, whole px).
        RenderMark(visual, visual.Translate(control, GuiScale), runtime);

        float scale = GuiScale;
        UixRect row = LayoutRect;
        float x = row.X + UixToggleLayout.TextLeft(ControlWidth, UixFormMetrics.ToggleGap(runtime.Theme), true) * scale;
        float y = row.Y;
        if (!labelText.IsEmpty)
        {
            labelText.Render(x, y, visual.TextColor.MultiplyAlpha(visual.Opacity), ZDepth);
            y += labelText.Height;
        }
        if (!descriptionText.IsEmpty)
        {
            // label.muted (CL-04). Disabled (CO-04, STYLE-GUIDE 4.4): the muted text fades to the class's Disabled opacity (.6), not
            // the control's .5 (2.59:1): the fade is rescaled so a fully disabled control shows label.muted's Disabled opacity.
            UixStateStyles muted = UixStyleRegistry.Resolve(UixFormStyles.LabelMutedClass, runtime.Theme);
            float fade = visual.Opacity;
            if (!Enabled)
            {
                UixVisual disabledVisual = ResolveStyles(runtime.Theme).Disabled;
                float controlFade = disabledVisual.Opacity > 0f ? disabledVisual.Opacity : 1f;
                fade = Math.Min(1f, visual.Opacity * muted.Disabled.Opacity / controlFade);
            }
            descriptionText.Render(x, y, muted.Normal.TextColor.MultiplyAlpha(fade), ZDepth);
        }
    }

    /// <summary>Draws the inner mark (tick, dot, thumb) for the current <see cref="MarkProgress"/>.</summary>
    protected abstract void RenderMark(UixVisual visual, UixRect control, UixRuntime runtime);

    public override void Dispose()
    {
        base.Dispose();
        labelText.Dispose();
        descriptionText.Dispose();
    }
}

/// <summary>
/// A checkbox with label and optional description, including the indeterminate (mixed) state used by
/// "select all" parents (see <see cref="UixCheckLogic.Aggregate(int, int)"/>). Clicking an
/// indeterminate checkbox checks it.
/// </summary>
public class UixCheckbox : UixToggle
{
    private readonly UixIconTexture checkIcon;
    private readonly UixIconTexture dashIcon;
    private bool indeterminate;

    public UixCheckbox(
        ICoreClientAPI capi,
        string label,
        bool isChecked,
        Action<bool>? onChanged,
        ElementBounds bounds,
        string? description = null,
        bool enabled = true,
        bool indeterminate = false)
        : base(capi, label, description, bounds, isChecked, enabled, UixFormStyles.CheckboxClass, UixFormStyles.CheckboxCheckedClass)
    {
        OnChanged = onChanged;
        checkIcon = new UixIconTexture(capi);
        dashIcon = new UixIconTexture(capi);
        this.indeterminate = indeterminate;
        RefreshStyleClass();
        SnapMark();
    }

    /// <summary>Raised with the new value when the user toggles the checkbox.</summary>
    public Action<bool>? OnChanged { get; set; }

    /// <summary>The mixed state (shows a dash). Setting it does not raise the change callback.</summary>
    public bool Indeterminate
    {
        get => indeterminate;
        set
        {
            indeterminate = value;
            RefreshStyleClass();
        }
    }

    /// <summary>Sets checked / unchecked / indeterminate at once, without raising the change callback.</summary>
    public UixCheckState CheckState
    {
        get => indeterminate ? UixCheckState.Indeterminate : Checked ? UixCheckState.Checked : UixCheckState.Unchecked;
        set
        {
            indeterminate = value == UixCheckState.Indeterminate;
            SetChecked(value == UixCheckState.Checked, notify: false);
            RefreshStyleClass();
        }
    }

    protected override float ControlWidth => UixFormMetrics.CheckSize;

    protected override float ControlHeight => UixFormMetrics.CheckSize;

    protected override bool MarkVisible => Checked || indeterminate;

    protected override void OnCompose()
    {
        checkIcon.Generate(UixIcon.Check, UixFormMetrics.CheckIconSize);
        dashIcon.Generate(UixIcon.Dash, UixFormMetrics.CheckIconSize);
    }

    protected override void OnActivated()
    {
        if (!Enabled)
        {
            return;
        }
        bool next = UixCheckLogic.NextChecked(Checked, indeterminate);
        indeterminate = false;
        PlayToggleSound();
        SetChecked(next, notify: true);
    }

    protected override void OnCheckedChanged() => OnChanged?.Invoke(Checked);

    protected override void RenderMark(UixVisual visual, UixRect control, UixRuntime runtime)
    {
        UixIconTexture icon = indeterminate ? dashIcon : checkIcon;
        UixColor color = runtime.Theme.Colors.OnPrimary.MultiplyAlpha(visual.Opacity);
        icon.RenderCentered(control.CenterX, control.CenterY, color, ZDepth, MarkProgress);
    }

    public override void Dispose()
    {
        base.Dispose();
        checkIcon.Dispose();
        dashIcon.Dispose();
    }
}

/// <summary>
/// A radio button. Radios are normally created through
/// <see cref="UixComposerExtensions.AddUixRadioGroup"/>, which puts them in a <see cref="UixRadioGroup"/>
/// that keeps a single selection and handles arrow-key navigation.
/// </summary>
public class UixRadio : UixToggle
{
    public UixRadio(
        ICoreClientAPI capi,
        string label,
        bool isChecked,
        ElementBounds bounds,
        string? description = null,
        bool enabled = true)
        : base(capi, label, description, bounds, isChecked, enabled, UixFormStyles.RadioClass, UixFormStyles.RadioCheckedClass)
    {
    }

    /// <summary>The owning group (null for a stand-alone radio).</summary>
    public UixRadioGroup? Group { get; internal set; }

    /// <summary>Index within <see cref="Group"/>.</summary>
    public int Index { get; internal set; }

    protected override float ControlWidth => UixFormMetrics.CheckSize;

    protected override float ControlHeight => UixFormMetrics.CheckSize;

    protected override void OnActivated()
    {
        if (!Enabled || Checked)
        {
            return;
        }
        PlayToggleSound();
        if (Group is not null)
        {
            Group.Select(Index, notify: true);
        }
        else
        {
            SetChecked(true, notify: true);
        }
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled && Group is not null)
        {
            int dir = args.KeyCode switch
            {
                (int)GlKeys.Up or (int)GlKeys.Left => -1,
                (int)GlKeys.Down or (int)GlKeys.Right => 1,
                _ => 0,
            };
            if (dir != 0)
            {
                args.Handled = true;
                Group.MoveSelection(this, dir);
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    /// <summary>Takes keyboard focus (focus-visible ring), e.g. when arrow keys move the group selection here.</summary>
    internal void FocusFromKeyboard()
    {
        if (Focusable)
        {
            OnFocusGained();
        }
    }

    protected override void RenderMark(UixVisual visual, UixRect control, UixRuntime runtime)
    {
        float p = MarkProgress;
        if (p <= 0.001f)
        {
            return;
        }
        float inset = UixFormMetrics.RadioDotInset * GuiScale;
        float size = (control.Width - 2f * inset) * p;
        var dot = new UixRect(control.CenterX - size * 0.5f, control.CenterY - size * 0.5f, size, size);
        UixColor fill = runtime.Theme.Colors.Primary;
        runtime.Shapes.Draw(
            UixShapeStyle.Solid(dot, fill, size * 0.5f) with { Opacity = visual.Opacity }, ZDepth);
    }
}

/// <summary>A switch / toggle: a 36 x 20 pill whose thumb slides across when switched on.</summary>
public class UixSwitch : UixToggle
{
    public UixSwitch(
        ICoreClientAPI capi,
        string label,
        bool isOn,
        Action<bool>? onChanged,
        ElementBounds bounds,
        string? description = null,
        bool enabled = true)
        : base(capi, label, description, bounds, isOn, enabled, UixFormStyles.SwitchClass, UixFormStyles.SwitchCheckedClass)
    {
        OnChanged = onChanged;
    }

    /// <summary>Raised with the new value when the user flips the switch.</summary>
    public Action<bool>? OnChanged { get; set; }

    protected override float ControlWidth => UixFormMetrics.SwitchWidth;

    protected override float ControlHeight => UixFormMetrics.SwitchHeight;

    protected override void OnActivated()
    {
        if (!Enabled)
        {
            return;
        }
        PlayToggleSound();
        SetChecked(!Checked, notify: true);
    }

    protected override void OnCheckedChanged() => OnChanged?.Invoke(Checked);

    protected override void RenderMark(UixVisual visual, UixRect control, UixRuntime runtime)
    {
        float scale = GuiScale;
        float p = MarkProgress;
        float size = UixFormMetrics.SwitchThumbSize * scale;
        float x = control.X + UixToggleLayout.SwitchThumbX(p) * scale;
        float y = control.Y + UixFormMetrics.SwitchThumbInset * scale;
        UixColorTokens c = runtime.Theme.Colors;
        UixColor fill = UixColor.Lerp(UixFormStyles.SwitchThumb(c, false), UixFormStyles.SwitchThumb(c, true), p);
        UixVisual thumb = new UixVisual
        {
            Radius = UixFormMetrics.SwitchThumbSize * 0.5f,
            Elevation = 1f,
            Opacity = visual.Opacity,
        }.WithFill(fill);
        runtime.Shapes.Draw(thumb.ToShapeStyle(new UixRect(x, y, size, size), runtime.Theme, scale), ZDepth);
    }
}
