using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixToggleLayoutTests
{
    [Theory]
    [InlineData(18f, 24f, 3f)]
    [InlineData(20f, 20f, 0f)]
    [InlineData(18f, 12f, 0f)] // never above the row top
    public void ControlTop_CentresOnFirstLine(float controlHeight, float firstLine, float expected)
    {
        Assert.Equal(expected, UixToggleLayout.ControlTop(controlHeight, firstLine));
    }

    [Theory]
    [InlineData(true, 26f)]
    [InlineData(false, 18f)]
    public void TextLeft(bool hasText, float expected)
    {
        Assert.Equal(expected, UixToggleLayout.TextLeft(18f, 8f, hasText));
    }

    [Theory]
    [InlineData(20f, 16f, 36f)]
    [InlineData(20f, 0f, 20f)]
    [InlineData(-5f, 16f, 16f)]
    [InlineData(-5f, -5f, 0f)]
    public void TextHeight_StacksLabelAndDescription(float label, float description, float expected)
    {
        Assert.Equal(expected, UixToggleLayout.TextHeight(label, description));
    }

    [Theory]
    [InlineData(18f, 24f, 24f, 0f, 24f)]      // text taller than centred control
    [InlineData(18f, 24f, 0f, 0f, 18f)]       // no label: just the control
    [InlineData(20f, 16f, 16f, 0f, 20f)]      // control taller than text
    [InlineData(18f, 24f, 24f, 20f, 44f)]     // label + description
    [InlineData(18f, 20.5f, 20.5f, 10.2f, 31f)] // ceiled
    public void RowHeight(float control, float firstLine, float label, float description, float expected)
    {
        Assert.Equal(expected, UixToggleLayout.RowHeight(control, firstLine, label, description));
    }

    [Fact]
    public void RowHeight_ControlCentredBelowRowTopCounts()
    {
        // Control 18 centred on a 40px first line: top 11, bottom 29 > label 28.
        Assert.Equal(29f, UixToggleLayout.RowHeight(18f, 40f, 28f, 0f));
    }

    [Theory]
    [InlineData(50.2f, 77f)]
    [InlineData(50f, 76f)]
    [InlineData(0f, 18f)]
    [InlineData(-3f, 18f)]
    public void AutoWidth(float textWidth, float expected)
    {
        Assert.Equal(expected, UixToggleLayout.AutoWidth(18f, 8f, textWidth));
    }

    [Theory]
    [InlineData(0f, 2f)]      // playground: 1px border + left:1px
    [InlineData(1f, 18f)]     // translate 16px
    [InlineData(0.5f, 10f)]
    [InlineData(1.1f, 19.6f)] // overshoot allowed
    public void SwitchThumbX(float progress, float expected)
    {
        Assert.Equal(expected, UixToggleLayout.SwitchThumbX(progress), 4);
    }

    [Fact]
    public void SwitchThumbX_OnPositionKeepsInsetFromTrackEnd()
    {
        float right = UixToggleLayout.SwitchThumbX(1f) + UixFormMetrics.SwitchThumbSize;
        Assert.Equal(UixFormMetrics.SwitchWidth - UixFormMetrics.SwitchThumbInset, right);
    }
}

public class UixInputLayoutTests
{
    [Theory]
    [InlineData(1f, 3f)]
    [InlineData(2f, 1.5f)]
    [InlineData(4f, 0.75f)]
    [InlineData(0f, 3f)]
    [InlineData(-1f, 3f)]
    public void TextInset_ConvertsRenderPixels(float scale, float expected)
    {
        Assert.Equal(expected, UixInputLayout.TextInset(scale));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void TextInset_InvalidScale_FallsBackToScaleOne(float scale)
    {
        Assert.Equal(3f, UixInputLayout.TextInset(scale));
        Assert.Equal(UixInputLayout.TextInset(1f), UixInputLayout.TextInset(scale));
    }

    [Fact]
    public void TextInput_TextStartsAtPadding()
    {
        Assert.Equal(new UixInsets(10.5f, 0f, 12f, 0f), UixInputLayout.TextInput(12f, 1.5f));
        Assert.Equal(new UixInsets(0f, 0f, 1f, 0f), UixInputLayout.TextInput(1f, 3f));
    }

    [Fact]
    public void Search_TextAfterIconAndReservesAction()
    {
        Assert.Equal(new UixInsets(34.5f, 0f, 32f, 0f), UixInputLayout.Search(12f, 16f, 8f, 28f, 4f, 1.5f));
        Assert.Equal(0f, UixInputLayout.Search(0f, 0f, 0f, 28f, 4f, 3f).Left);
    }

    [Theory]
    [InlineData(1, 32f)]
    [InlineData(2, 64f)]
    [InlineData(3, 96f)]
    public void Search_TrailingActions_ReserveEverySlot(int trailingActions, float right)
    {
        // right inset = n * (actionSize + actionMargin); the leading side is unchanged.
        Assert.Equal(new UixInsets(34.5f, 0f, right, 0f), UixInputLayout.Search(12f, 16f, 8f, 28f, 4f, 1.5f, trailingActions));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Search_TrailingActions_BelowOne_CountsAsOne(int trailingActions)
    {
        Assert.Equal(new UixInsets(34.5f, 0f, 32f, 0f), UixInputLayout.Search(12f, 16f, 8f, 28f, 4f, 1.5f, trailingActions));
    }

    [Fact]
    public void Search_OneTrailingAction_EqualsTheSixArgumentOverload()
    {
        Assert.Equal(UixInputLayout.Search(12f, 16f, 8f, 28f, 4f, 1.5f), UixInputLayout.Search(12f, 16f, 8f, 28f, 4f, 1.5f, 1));
        Assert.Equal(UixInputLayout.Search(0f, 0f, 0f, 28f, 4f, 3f), UixInputLayout.Search(0f, 0f, 0f, 28f, 4f, 3f, 1));
        Assert.Equal(0f, UixInputLayout.Search(0f, 0f, 0f, 28f, 4f, 3f, 2).Left);
    }

    [Fact]
    public void TextArea_PaddingOnAllSides()
    {
        Assert.Equal(new UixInsets(10.5f, 8f, 12f, 8f), UixInputLayout.TextArea(12f, 8f, 1.5f));
        Assert.Equal(new UixInsets(0f, 8f, 2f, 8f), UixInputLayout.TextArea(2f, 8f, 3f));
    }

    [Fact]
    public void Insets_Horizontal()
    {
        Assert.Equal(new UixInsets(3f, 0f, 4f, 0f), UixInsets.Horizontal(3f, 4f));
    }

    [Fact]
    public void CenteredEditor_CentresText()
    {
        (float left, float width) = UixInputLayout.CenteredEditor(36f, 100f, 20f, 1.5f);
        Assert.Equal(27.5f, width);   // text + inset + caret slack
        Assert.Equal(74.5f, left);
        // Text drawn at left + inset is centred in the middle area.
        Assert.Equal(36f + 50f, left + 1.5f + 20f * 0.5f);
    }

    [Fact]
    public void CenteredEditor_WideTextFillsMiddleArea()
    {
        Assert.Equal((36f, 100f), UixInputLayout.CenteredEditor(36f, 100f, 200f, 1.5f));
    }

    [Fact]
    public void CenteredEditor_EmptyTextUsesMinWidth()
    {
        (float left, float width) = UixInputLayout.CenteredEditor(36f, 100f, 0f, 1.5f);
        Assert.Equal(8f, width);
        Assert.Equal(84.5f, left);
        Assert.Equal(20f, UixInputLayout.CenteredEditor(36f, 100f, 0f, 1.5f, minWidth: 20f).Width);
    }

    [Fact]
    public void CenteredEditor_MiddleNarrowerThanMinWidth()
    {
        Assert.Equal((36f, 5f), UixInputLayout.CenteredEditor(36f, 5f, 0f, 1.5f));
        Assert.Equal((36f, 0f), UixInputLayout.CenteredEditor(36f, -10f, 10f, 1.5f));
    }

    [Theory]
    [InlineData(0f, 100f, 0f, 3f, 8f)]
    [InlineData(0f, 100f, 50f, 3f, 8f)]
    [InlineData(10f, 100f, 95f, 3f, 8f)]
    [InlineData(10f, 100f, 300f, 1.5f, 8f)]
    [InlineData(36f, 40f, 2f, 0.75f, 8f)]
    [InlineData(36f, 6f, 2f, 3f, 8f)]
    [InlineData(36f, 64f, 20f, 3f, 30f)]
    [InlineData(5f, 100f, -10f, 3f, 8f)]
    public void CenteredEditor_StaysInsideMiddleArea(float middleLeft, float middleWidth, float textWidth, float inset, float minWidth)
    {
        (float left, float width) = UixInputLayout.CenteredEditor(middleLeft, middleWidth, textWidth, inset, minWidth);
        Assert.True(left >= middleLeft - 1e-4f, $"left {left} < {middleLeft}");
        Assert.True(left + width <= middleLeft + middleWidth + 1e-4f, $"right {left + width} > {middleLeft + middleWidth}");
        Assert.True(width >= System.Math.Min(minWidth, middleWidth) - 1e-4f, $"width {width} below min");
    }

    [Fact]
    public void TrailingAction_RightAlignedAndCentred()
    {
        Assert.Equal((168f, 4f), UixInputLayout.TrailingAction(200f, 36f, 28f, 4f));
    }

    [Theory]
    [InlineData(200f, 36f, 28f, 4f)]
    [InlineData(230f, 30f, 24f, 2f)]
    [InlineData(10f, 36f, 28f, 4f)]
    public void TrailingAction_Slot0_EqualsTheExistingOverload(float width, float height, float size, float margin)
    {
        Assert.Equal(UixInputLayout.TrailingAction(width, height, size, margin), UixInputLayout.TrailingAction(width, height, size, margin, 0));
    }

    [Theory]
    [InlineData(1, 136f)]
    [InlineData(2, 104f)]
    [InlineData(3, 72f)]
    public void TrailingAction_EachSlotOneActionAndMarginFurtherLeft(int slot, float left)
    {
        Assert.Equal((left, 4f), UixInputLayout.TrailingAction(200f, 36f, 28f, 4f, slot));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-5)]
    [InlineData(int.MinValue)]
    public void TrailingAction_NegativeSlot_CountsAsZero(int slot)
    {
        Assert.Equal(UixInputLayout.TrailingAction(200f, 36f, 28f, 4f, 0), UixInputLayout.TrailingAction(200f, 36f, 28f, 4f, slot));
        Assert.Equal((168f, 4f), UixInputLayout.TrailingAction(200f, 36f, 28f, 4f, slot));
    }

    [Fact]
    public void TrailingAction_SlotsMatchTheSearchInsets()
    {
        // The editor's right inset with n actions ends exactly at the left edge of the last (n-1) slot.
        for (int n = 1; n <= 3; n++)
        {
            UixInsets insets = UixInputLayout.Search(12f, 16f, 8f, 28f, 4f, 1.5f, n);
            (float left, _) = UixInputLayout.TrailingAction(200f, 36f, 28f, 4f, n - 1);
            Assert.Equal(200f - insets.Right, left, 4);
        }
    }

    [Fact]
    public void HelperLine()
    {
        Assert.Equal(42f, UixInputLayout.HelperTop(36f, 6f));
        Assert.Equal(22f, UixInputLayout.HelperBlockHeight(6f, 16f));
        Assert.Equal(6f, UixInputLayout.HelperBlockHeight(6f, -1f));
    }

    [Theory]
    [InlineData(100.0, 20.0, 5)]
    [InlineData(99.0, 20.0, 4)]
    [InlineData(10.0, 20.0, 1)]
    [InlineData(0.0, 20.0, 1)]
    [InlineData(100.0, 0.0, 1)]
    [InlineData(100.0, -5.0, 1)]
    public void MaxVisibleLines(double editorHeight, double lineHeight, int expected)
    {
        Assert.Equal(expected, UixInputLayout.MaxVisibleLines(editorHeight, lineHeight));
    }
}
