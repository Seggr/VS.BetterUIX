using System;
using System.Linq.Expressions;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using ActionConsumable = Vintagestory.API.Common.ActionConsumable;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A themed push button that IS a vanilla <see cref="GuiElementTextButton"/>: vanilla code that reads it back with
/// <c>GetButton(key)</c> (a hard cast) keeps working, and <see cref="GuiElementControl.Enabled"/>,
/// <see cref="GuiElementTextButton.Visible"/>, <see cref="GuiElementTextButton.Text"/>, <c>SetActive</c>, <c>PlaySound</c>,
/// keyboard activation and the click / hover sounds stay vanilla's. Only the drawing changes: the <see cref="UixButton"/> look
/// (variant / size tokens, animated hover / press, faded when disabled) with SDF shapes and a themed label instead of the baked
/// Cairo textures. Leave the bounds' fixed width / height at 0 to size from the label (like <see cref="UixButton"/>). Without a
/// running <see cref="UixRuntime"/> (main menu) the vanilla drawing and sizing are used.
/// </summary>
public class UixTextButton : GuiElementTextButton
{
    /// <summary>Reads vanilla's private <c>active</c> flag (<c>SetActive</c>); null when the field is missing (treated as false).</summary>
    private static readonly Func<GuiElementTextButton, bool>? ActiveGetter = FieldGetter("active");

    private readonly UixTextTexture label;
    private AnimatedValue<UixVisual>? visual;
    private UixTheme? labelTheme;
    private float labelScale;
    private string labelText = "";
    private bool pressed;
    private bool themed;
    private UixButtonVariant variant;
    private UixButtonSize size;

    public UixTextButton(
        ICoreClientAPI capi,
        string text,
        ActionConsumable onClick,
        ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Secondary,
        UixButtonSize size = UixButtonSize.Md)
        : base(capi, text ?? "", VanillaFont(), VanillaFont(active: true), onClick, bounds, EnumButtonStyle.Normal)
    {
        this.variant = variant;
        this.size = size;
        label = new UixTextTexture(capi);
        SetOrientation(EnumTextOrientation.Center);
    }

    public UixButtonVariant Variant
    {
        get => variant;
        set
        {
            variant = value;
            visual = null;
        }
    }

    public UixButtonSize Size
    {
        get => size;
        set
        {
            size = value;
            labelTheme = null;
        }
    }

    /// <summary>Ortho depth of the themed drawing (vanilla's button textures render at 50).</summary>
    public float ZDepth { get; set; } = 50f;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The fonts vanilla's <c>AddSmallButton</c> passes (used by the fallback drawing).</summary>
    private static CairoFont VanillaFont(bool active = false)
    {
        CairoFont font = CairoFont.SmallButtonText(EnumButtonStyle.Normal);
        if (active)
        {
            font.Color = (double[])GuiStyle.ActiveButtonTextColor.Clone();
        }
        return font;
    }

    private static Func<GuiElementTextButton, bool>? FieldGetter(string name)
    {
        FieldInfo? field = typeof(GuiElementTextButton).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field is null || field.FieldType != typeof(bool))
        {
            return null;
        }
        ParameterExpression button = Expression.Parameter(typeof(GuiElementTextButton), "button");
        return Expression.Lambda<Func<GuiElementTextButton, bool>>(Expression.Field(button, field), button).Compile();
    }

    /// <summary>Whether vanilla's <c>SetActive(true)</c> is in effect.</summary>
    public bool IsActive => ActiveGetter?.Invoke(this) ?? false;

    public override void BeforeCalcBounds()
    {
        if (UixRuntime.Current is null)
        {
            base.BeforeCalcBounds();
            return;
        }
        UixTheme theme = CurrentTheme;
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = UixButton.MeasureWidth(Text, null, size, theme);
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixButtonStyles.Metrics(size, theme).Height;
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        themed = UixRuntime.Current is not null;
        if (!themed)
        {
            base.ComposeElements(ctxStatic, surfaceStatic);
            return;
        }
        // Nothing is baked: the shape is drawn by the SDF shader every frame, the label is a themed text texture.
        Bounds.CalcWorldBounds();
        GenerateLabel(CurrentTheme);
    }

    private void GenerateLabel(UixTheme theme)
    {
        labelText = Text ?? "";
        labelTheme = theme;
        labelScale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixButtonMetrics metrics = UixButtonStyles.Metrics(size, theme);
        // Not disposed: see UixFonts.Create.
        label.Generate(labelText, UixFonts.Create(theme.Typography, metrics.FontSize, theme.Typography.ButtonWeight));
    }

    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
        base.OnMouseDownOnElement(api, args);
        if (Visible && enabled)
        {
            pressed = true;
        }
    }

    public override void OnMouseUp(ICoreClientAPI api, MouseEvent args)
    {
        base.OnMouseUp(api, args);
        pressed = false;
    }

    public override void OnMouseUpOnElement(ICoreClientAPI api, MouseEvent args)
    {
        base.OnMouseUpOnElement(api, args);
        pressed = false;
    }

    /// <summary>The interaction state the themed drawing shows (disabled, pressed / <c>SetActive</c>, hovered, normal).</summary>
    public UixInteractionState CurrentState(int mouseX, int mouseY)
    {
        if (!enabled)
        {
            return UixInteractionState.Disabled;
        }
        if (pressed || IsActive)
        {
            return UixInteractionState.Active;
        }
        return Bounds.PointInside(mouseX, mouseY) ? UixInteractionState.Hover : UixInteractionState.Normal;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (runtime is null || !themed)
        {
            base.RenderInteractiveElements(deltaTime);
            return;
        }
        if (!Visible)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        if (!ReferenceEquals(theme, labelTheme) || !string.Equals(Text ?? "", labelText, StringComparison.Ordinal)
            || labelScale != UixPixel.SafeScale(RuntimeEnv.GUIScale))
        {
            // The text was changed through GuiElementTextButton.Text, or the theme or GUI scale changed without a recompose.
            GenerateLabel(theme);
        }

        UixInteractionState state = CurrentState(api.Input.MouseX, api.Input.MouseY);
        UixVisual target = Styles(theme).Resolve(state);
        UixMotion motion = theme.Motion;
        if (visual is null)
        {
            visual = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            visual.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
        }
        visual.Update(deltaTime);
        UixVisual v = visual.Value;

        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        var layout = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        runtime.Shapes.Draw(v.ToShapeStyle(layout, theme, scale), ZDepth);
        if (label.IsEmpty)
        {
            return;
        }
        UixRect rect = v.Translate(layout, scale);
        float x = UixPixel.RoundHalfUp(rect.X + (rect.Width - label.Width) * 0.5f);
        float y = rect.Y + (rect.Height - label.Height) * 0.5f;
        label.Render(x, y, v.TextColor.MultiplyAlpha(v.Opacity), ZDepth);
    }

    private UixStateStyles? cachedStyles;
    private UixTheme? cachedStylesTheme;
    private UixButtonVariant cachedVariant;
    private UixButtonSize cachedSize;

    /// <summary>The <see cref="UixButton"/> styles of this variant with the size's corner radius (cached per theme).</summary>
    private UixStateStyles Styles(UixTheme theme)
    {
        if (cachedStyles is null || !ReferenceEquals(theme, cachedStylesTheme) || cachedVariant != variant || cachedSize != size)
        {
            UixStateStyles s = UixStyleRegistry.Resolve(UixButtonStyles.ClassName(variant), theme);
            float radius = UixButtonStyles.Metrics(size, theme).Radius;
            cachedStyles = new UixStateStyles(
                s.Normal with { Radius = radius },
                s.Hover with { Radius = radius },
                s.Active with { Radius = radius },
                s.Disabled with { Radius = radius });
            cachedStylesTheme = theme;
            cachedVariant = variant;
            cachedSize = size;
        }
        return cachedStyles;
    }

    public override void Dispose()
    {
        base.Dispose();
        label.Dispose();
    }
}
