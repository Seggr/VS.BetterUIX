using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Pure state and geometry of the globally restyled vanilla form elements (<see cref="UixLegacyFormRestyle"/>, tier B, TODO-0208):
/// field / dropdown / toggle state mappings, the toggle style class, the number input step halves and step column, and vanilla's caret
/// visibility test.
/// </summary>
public class UixLegacyFormRestyleTests
{
    // ---------- FieldState / DropDownState ----------

    [Theory]
    [InlineData(false, true, true, UixInteractionState.Disabled)]
    [InlineData(false, false, false, UixInteractionState.Disabled)]
    [InlineData(true, true, false, UixInteractionState.Active)]
    [InlineData(true, true, true, UixInteractionState.Active)]
    [InlineData(true, false, true, UixInteractionState.Hover)]
    [InlineData(true, false, false, UixInteractionState.Normal)]
    public void FieldState_DisabledThenFocusedThenHovered(bool enabled, bool focused, bool hovered, UixInteractionState expected)
    {
        Assert.Equal(expected, UixLegacyFormRestyle.FieldState(enabled, focused, hovered));
    }

    [Theory]
    [InlineData(false, true, true, UixInteractionState.Disabled)]
    [InlineData(false, false, false, UixInteractionState.Disabled)]
    [InlineData(true, true, false, UixInteractionState.Active)]
    [InlineData(true, true, true, UixInteractionState.Active)]
    [InlineData(true, false, true, UixInteractionState.Hover)]
    [InlineData(true, false, false, UixInteractionState.Normal)]
    public void DropDownState_DisabledThenOpenThenHovered(bool enabled, bool open, bool hovered, UixInteractionState expected)
    {
        Assert.Equal(expected, UixLegacyFormRestyle.DropDownState(enabled, open, hovered));
    }

    // ---------- ToggleState / ToggledOn / ToggleClass ----------

    [Theory]
    [InlineData(false, false, true, true, UixInteractionState.Disabled)]
    [InlineData(false, true, true, true, UixInteractionState.Disabled)]
    [InlineData(false, false, false, false, UixInteractionState.Disabled)]
    [InlineData(true, false, true, false, UixInteractionState.Active)]
    [InlineData(true, false, true, true, UixInteractionState.Active)]
    [InlineData(true, true, true, false, UixInteractionState.Normal)]
    [InlineData(true, true, true, true, UixInteractionState.Hover)]
    [InlineData(true, false, false, true, UixInteractionState.Hover)]
    [InlineData(true, false, false, false, UixInteractionState.Normal)]
    public void ToggleState_MomentaryPressedIsActive_ToggleableOnIsNotActive(bool enabled, bool toggleable, bool on, bool hovered,
        UixInteractionState expected)
    {
        Assert.Equal(expected, UixLegacyFormRestyle.ToggleState(enabled, toggleable, on, hovered));
    }

    [Theory]
    [InlineData(true, true, true, "toggle.on")]
    [InlineData(true, false, false, "toggle")]
    [InlineData(false, true, false, "toggle")]
    [InlineData(false, false, false, "toggle")]
    public void ToggledOn_And_ToggleClass(bool toggleable, bool on, bool expectedOn, string expectedClass)
    {
        Assert.Equal(expectedOn, UixLegacyFormRestyle.ToggledOn(toggleable, on));
        Assert.Equal(expectedClass, UixLegacyFormRestyle.ToggleClass(toggleable, on));
        // UixToggleButton's own mapping (RenderThemed): toggledOn = Toggleable && On; cls = toggledOn ? ToggleOnClass : ToggleClass.
        bool buttonToggledOn = toggleable && on;
        Assert.Equal(buttonToggledOn, UixLegacyFormRestyle.ToggledOn(toggleable, on));
        Assert.Equal(buttonToggledOn ? UixVanillaControlStyles.ToggleOnClass : UixVanillaControlStyles.ToggleClass,
            UixLegacyFormRestyle.ToggleClass(toggleable, on));
    }

    // ---------- StepperHalfAt ----------

    [Theory]
    [InlineData(250, 55, 1)]
    [InlineData(250, 65, 1)]
    [InlineData(250, 65.5, -1)]
    [InlineData(250, 79, -1)]
    [InlineData(243, 55, 1)]
    [InlineData(242.9, 55, 0)]
    [InlineData(260, 80, -1)]
    [InlineData(261, 55, 0)]
    [InlineData(250, 49, 0)]
    [InlineData(250, 81, 0)]
    [InlineData(double.NaN, 55, 0)]
    [InlineData(250, double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 55, 0)]
    public void StepperHalfAt_Field100x50_160x30_Stepper17(double x, double y, int expected)
    {
        Assert.Equal(expected, UixLegacyFormRestyle.StepperHalfAt(x, y, 100, 50, 160, 30, 17));
    }

    [Theory]
    [InlineData(260, 55, 1)]
    [InlineData(259, 55, 0)]
    public void StepperHalfAt_NegativeStepperWidth_ClampedToZero(double x, double y, int expected)
    {
        Assert.Equal(expected, UixLegacyFormRestyle.StepperHalfAt(x, y, 100, 50, 160, 30, -5));
    }

    // ---------- Steppers ----------

    [Fact]
    public void Steppers_Border1_EvenInnerHeight()
    {
        UixLegacyStepperGeometry g = UixLegacyFormRestyle.Steppers(new UixRect(10, 20, 160, 30), 1, 17);
        Assert.Equal(new UixRect(153, 21, 16, 14), g.Up);
        Assert.Equal(new UixRect(153, 35, 16, 14), g.Down);
        Assert.Equal(153f, g.DividerX);
        Assert.Equal(21f, g.DividerTop);
        Assert.Equal(28f, g.DividerHeight);
        Assert.Equal(35f, g.SplitY);
    }

    [Fact]
    public void Steppers_Border1_OddInnerHeight_UpperHalfRoundsUp()
    {
        UixLegacyStepperGeometry g = UixLegacyFormRestyle.Steppers(new UixRect(10, 20, 160, 31), 1, 17);
        Assert.Equal(new UixRect(153, 21, 16, 15), g.Up);
        Assert.Equal(new UixRect(153, 36, 16, 14), g.Down);
        Assert.Equal(29f, g.DividerHeight);
        Assert.Equal(36f, g.SplitY);
    }

    [Fact]
    public void Steppers_NoBorder()
    {
        UixLegacyStepperGeometry g = UixLegacyFormRestyle.Steppers(new UixRect(0, 0, 100, 30), 0, 17);
        Assert.Equal(new UixRect(83, 0, 17, 15), g.Up);
        Assert.Equal(new UixRect(83, 15, 17, 15), g.Down);
        Assert.Equal(83f, g.DividerX);
        Assert.Equal(0f, g.DividerTop);
        Assert.Equal(30f, g.DividerHeight);
        Assert.Equal(15f, g.SplitY);
    }

    [Fact]
    public void Steppers_FieldThinnerThanBorders_ZeroHeights()
    {
        UixLegacyStepperGeometry g = UixLegacyFormRestyle.Steppers(new UixRect(0, 0, 100, 1), 1, 17);
        Assert.Equal(0f, g.Up.Height);
        Assert.Equal(0f, g.Down.Height);
        Assert.Equal(0f, g.DividerHeight);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-3f)]
    [InlineData(float.PositiveInfinity)]
    public void Steppers_InvalidBorder_TreatedAsZero(float border)
    {
        UixLegacyStepperGeometry expected = UixLegacyFormRestyle.Steppers(new UixRect(0, 0, 100, 30), 0, 17);
        Assert.Equal(expected, UixLegacyFormRestyle.Steppers(new UixRect(0, 0, 100, 30), border, 17));
    }

    // ---------- CaretVisible ----------

    [Theory]
    [InlineData(10, 0, 100, true)]
    [InlineData(100, 0, 100, false)]
    [InlineData(120, 25, 100, true)]
    [InlineData(99.999, 0, 100, true)]
    public void CaretVisible_VanillaTest(double caretX, double leftOffset, double innerWidth, bool expected)
    {
        Assert.Equal(expected, UixLegacyFormRestyle.CaretVisible(caretX, leftOffset, innerWidth));
    }
}
