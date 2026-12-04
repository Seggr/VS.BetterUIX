using System;
using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

public class UixCheckLogicTests
{
    [Theory]
    [InlineData(0, 3, UixCheckState.Unchecked)]
    [InlineData(1, 3, UixCheckState.Indeterminate)]
    [InlineData(2, 3, UixCheckState.Indeterminate)]
    [InlineData(3, 3, UixCheckState.Checked)]
    [InlineData(4, 3, UixCheckState.Checked)]
    [InlineData(0, 0, UixCheckState.Unchecked)]
    [InlineData(1, 0, UixCheckState.Unchecked)]
    [InlineData(-1, 3, UixCheckState.Unchecked)]
    public void Aggregate_Counts(int checkedCount, int total, UixCheckState expected)
    {
        Assert.Equal(expected, UixCheckLogic.Aggregate(checkedCount, total));
    }

    [Theory]
    [InlineData(new bool[0], UixCheckState.Unchecked)]
    [InlineData(new[] { false, false }, UixCheckState.Unchecked)]
    [InlineData(new[] { true, false, false }, UixCheckState.Indeterminate)]
    [InlineData(new[] { true, true }, UixCheckState.Checked)]
    [InlineData(new[] { true }, UixCheckState.Checked)]
    public void Aggregate_Children(bool[] children, UixCheckState expected)
    {
        Assert.Equal(expected, UixCheckLogic.Aggregate(children));
    }

    [Fact]
    public void Aggregate_NullChildrenThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixCheckLogic.Aggregate(null!));
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]  // indeterminate -> checked
    [InlineData(true, true, true)]
    public void NextChecked(bool isChecked, bool indeterminate, bool expected)
    {
        Assert.Equal(expected, UixCheckLogic.NextChecked(isChecked, indeterminate));
    }

    [Theory]
    [InlineData(0, 1, new[] { true, true, true }, 1)]
    [InlineData(2, 1, new[] { true, true, true }, 0)]   // wraps forwards
    [InlineData(0, -1, new[] { true, true, true }, 2)]  // wraps backwards
    [InlineData(0, 1, new[] { true, false, true }, 2)]  // skips disabled
    [InlineData(2, -1, new[] { true, false, true }, 0)]
    [InlineData(2, 1, new[] { true, false, true }, 0)]
    [InlineData(1, 1, new[] { false, true, false, false, true }, 4)]
    [InlineData(4, 1, new[] { false, true, false, false, true }, 1)]
    [InlineData(0, 0, new[] { true, true, true }, 1)]   // zero direction moves forwards
    public void NextEnabled_WrapsAndSkipsDisabled(int current, int direction, bool[] enabled, int expected)
    {
        Assert.Equal(expected, UixCheckLogic.NextEnabled(current, direction, enabled));
    }

    [Theory]
    [InlineData(-1, 1, new[] { false, true, true }, 1)]  // no current: first enabled
    [InlineData(-1, -1, new[] { true, true, false }, 1)] // no current backwards: last enabled
    [InlineData(9, 1, new[] { true, true }, 0)]          // out-of-range current treated as none
    public void NextEnabled_NoCurrent(int current, int direction, bool[] enabled, int expected)
    {
        Assert.Equal(expected, UixCheckLogic.NextEnabled(current, direction, enabled));
    }

    [Fact]
    public void NextEnabled_EmptyIsMinusOne()
    {
        Assert.Equal(-1, UixCheckLogic.NextEnabled(0, 1, Array.Empty<bool>()));
    }

    [Theory]
    [InlineData(0, 1, new[] { true, false, false })]
    [InlineData(0, -1, new[] { true, false, false })]
    [InlineData(1, 1, new[] { false, false, false })]
    public void NextEnabled_NoOtherEnabled_ReturnsCurrent(int current, int direction, bool[] enabled)
    {
        Assert.Equal(current, UixCheckLogic.NextEnabled(current, direction, enabled));
    }

    [Fact]
    public void NextEnabled_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixCheckLogic.NextEnabled(0, 1, null!));
    }
}
