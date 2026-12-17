using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixTabIndexMap"/>: a tab strip with one extra BetterUIX tab (e.g. a second view of the Character tab right after it) mapped
/// to the dialog's vanilla tab list.
/// </summary>
public class UixTabIndexMapTests
{
    private static readonly UixTabIndexMap Extra = new(ExtraStripIndex: 1, HostVanillaIndex: 0);

    [Fact]
    public void Identity_NoExtra()
    {
        Assert.Equal(new UixTabIndexMap(-1, -1), UixTabIndexMap.Identity);
        Assert.False(UixTabIndexMap.Identity.HasExtra);
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(int.MaxValue)]
    public void Identity_MapsEveryIndexToItself(int index)
    {
        Assert.Equal(index, UixTabIndexMap.Identity.ToVanilla(index));
        Assert.Equal(index, UixTabIndexMap.Identity.ToStrip(index));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(-2, 0)]
    public void Identity_StripCount_IsTheVanillaCount(int vanillaCount, int expected)
    {
        Assert.Equal(expected, UixTabIndexMap.Identity.StripCount(vanillaCount));
    }

    [Fact]
    public void AnyNegativeExtraIndex_IsIdentity()
    {
        var map = new UixTabIndexMap(-5, 2);
        Assert.False(map.HasExtra);
        Assert.Equal(1, map.ToVanilla(1));
        Assert.Equal(3, map.ToStrip(3));
        Assert.Equal(3, map.StripCount(3));
    }

    [Fact]
    public void Default_IsNotIdentity()
    {
        // default(UixTabIndexMap) is an extra tab at strip 0 hosting vanilla 0: callers must pass Identity explicitly.
        Assert.True(default(UixTabIndexMap).HasExtra);
        Assert.NotEqual(UixTabIndexMap.Identity, default);
    }

    [Theory]
    [InlineData(0, 0)] // Character
    [InlineData(1, 0)] // the extra tab -> its host, Character
    [InlineData(2, 1)] // Traits
    [InlineData(3, 2)] // Gourmand
    [InlineData(-1, -1)]
    [InlineData(int.MinValue, int.MinValue)]
    public void ToVanilla(int strip, int expected)
    {
        Assert.True(Extra.HasExtra);
        Assert.Equal(expected, Extra.ToVanilla(strip));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(-1, -1)]
    [InlineData(int.MinValue, int.MinValue)]
    public void ToStrip_NeverTheExtraTab(int vanilla, int expected)
    {
        Assert.Equal(expected, Extra.ToStrip(vanilla));
        Assert.NotEqual(Extra.ExtraStripIndex, Extra.ToStrip(vanilla));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void ToStrip_ThenToVanilla_RoundTrips(int vanilla)
    {
        Assert.Equal(vanilla, Extra.ToVanilla(Extra.ToStrip(vanilla)));
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(1, 2)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    public void StripCount_OneMore(int vanillaCount, int expected)
    {
        Assert.Equal(expected, Extra.StripCount(vanillaCount));
    }

    [Fact]
    public void ExtraFirst_HostElsewhere()
    {
        var map = new UixTabIndexMap(ExtraStripIndex: 0, HostVanillaIndex: 2);
        Assert.Equal(2, map.ToVanilla(0));
        Assert.Equal(0, map.ToVanilla(1));
        Assert.Equal(1, map.ToStrip(0));
        Assert.Equal(3, map.ToStrip(2));
    }
}
