using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure state and geometry of the globally restyled vanilla form elements (tier B, TODO-0208): <c>GuiElementDropDown</c>,
/// <c>GuiElementToggleButton</c>, <c>GuiElementTextInput</c> / <c>GuiElementTextArea</c> / <c>GuiElementNumberInput</c>. The restyle reuses the
/// looks of the castable subclasses (<see cref="UixDropDown"/>, <see cref="UixToggleButton"/>, <see cref="UixNumberEditor"/>): these helpers
/// are the same state mappings and the same step-column geometry, so a vanilla element and its BetterUIX subclass draw alike. Hit areas,
/// values and input stay vanilla's.
/// </summary>
public static class UixLegacyFormRestyle
{
    /// <summary>
    /// A text field's state (<see cref="UixNumberEditor"/>'s mapping): disabled first, then focused (Active), then hovered, else normal.
    /// </summary>
    public static UixInteractionState FieldState(bool enabled, bool focused, bool hovered)
        => !enabled ? UixInteractionState.Disabled
            : focused ? UixInteractionState.Active
            : hovered ? UixInteractionState.Hover : UixInteractionState.Normal;

    /// <summary>A dropdown field's state (<see cref="UixDropDown"/>'s mapping): disabled, open (Active), hovered, normal.</summary>
    public static UixInteractionState DropDownState(bool enabled, bool open, bool hovered)
        => !enabled ? UixInteractionState.Disabled
            : open ? UixInteractionState.Active
            : hovered ? UixInteractionState.Hover : UixInteractionState.Normal;

    /// <summary>
    /// A toggle / icon button's state (<see cref="UixToggleButton"/>'s mapping): a momentary button (not <paramref name="toggleable"/>) is
    /// <paramref name="on"/> only while pressed, which is its Active look; a toggleable one shows on / off through <see cref="ToggleClass"/>.
    /// </summary>
    public static UixInteractionState ToggleState(bool enabled, bool toggleable, bool on, bool hovered)
        => !enabled ? UixInteractionState.Disabled
            : !toggleable && on ? UixInteractionState.Active
            : hovered ? UixInteractionState.Hover : UixInteractionState.Normal;

    /// <summary>Whether a toggle button shows its "on" class: only a toggleable button that is on.</summary>
    public static bool ToggledOn(bool toggleable, bool on) => toggleable && on;

    /// <summary>The style class of a toggle button: <see cref="UixVanillaControlStyles.ToggleOnClass"/> when toggled on, else <see cref="UixVanillaControlStyles.ToggleClass"/>.</summary>
    public static string ToggleClass(bool toggleable, bool on)
        => ToggledOn(toggleable, on) ? UixVanillaControlStyles.ToggleOnClass : UixVanillaControlStyles.ToggleClass;

    /// <summary>
    /// The step half of a number input under (<paramref name="x"/>, <paramref name="y"/>) (absolute pixels): +1 upper (increment), -1 lower
    /// (decrement), 0 elsewhere. Same areas as vanilla's <c>GuiElementNumberInput.OnMouseDownOnElement</c> (the right
    /// <paramref name="stepperWidth"/> px of the field; the lower half starts below <c>outerHeight / 2 - 1 + 1</c>) and
    /// <see cref="UixNumberEditor.StepperHalfAt"/>.
    /// </summary>
    public static int StepperHalfAt(double x, double y, double absX, double absY, double outerWidth, double outerHeight, double stepperWidth)
    {
        if (!Finite(x) || !Finite(y) || x < absX || x > absX + outerWidth || y < absY || y > absY + outerHeight)
        {
            return 0;
        }
        if (x < absX + outerWidth - Math.Max(0.0, stepperWidth))
        {
            return 0;
        }
        double half = outerHeight / 2.0 - 1.0;
        return y > absY + half + 1.0 ? -1 : 1;
    }

    /// <summary>
    /// The step column of a number field <paramref name="field"/> (render pixels), as <see cref="UixNumberEditor"/> draws it: inside the field's
    /// border (<paramref name="border"/> px), the right <paramref name="stepperWidth"/> px, split into an upper half of
    /// <c>RoundHalfUp(inner height / 2)</c> and the rest; the hairline dividers run along the column's left edge and between the halves.
    /// </summary>
    public static UixLegacyStepperGeometry Steppers(UixRect field, float border, float stepperWidth)
    {
        float b = Math.Max(0f, Finite(border) ? border : 0f);
        float sw = Math.Max(0f, Finite(stepperWidth) ? stepperWidth : 0f);
        float top = field.Y + b;
        float innerHeight = Math.Max(0f, field.Height - 2f * b);
        float upHeight = UixPixel.RoundHalfUp(innerHeight / 2f);
        float x = field.Right - sw;
        float width = Math.Max(0f, sw - b);
        return new UixLegacyStepperGeometry(
            new UixRect(x, top, width, upHeight),
            new UixRect(x, top + upHeight, width, Math.Max(0f, innerHeight - upHeight)),
            x, top, innerHeight, top + upHeight);
    }

    /// <summary>Vanilla's caret visibility test (<c>GuiElementEditableTextBase.RenderInteractiveElements</c>): <c>caretX - leftOffset &lt; innerWidth</c>.</summary>
    public static bool CaretVisible(double caretX, double renderLeftOffset, double innerWidth) => caretX - renderLeftOffset < innerWidth;

    private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
}

/// <summary>Result of <see cref="UixLegacyFormRestyle.Steppers"/> (render pixels).</summary>
/// <param name="Up">The upper (increment) half.</param>
/// <param name="Down">The lower (decrement) half.</param>
/// <param name="DividerX">Left edge of the column (vertical hairline).</param>
/// <param name="DividerTop">Top of the vertical hairline.</param>
/// <param name="DividerHeight">Height of the vertical hairline (the field's inner height).</param>
/// <param name="SplitY">Y of the hairline between the halves.</param>
public readonly record struct UixLegacyStepperGeometry(UixRect Up, UixRect Down, float DividerX, float DividerTop, float DividerHeight, float SplitY);
