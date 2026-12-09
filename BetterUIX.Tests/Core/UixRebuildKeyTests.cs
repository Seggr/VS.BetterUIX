using BetterUIX.Controls.Core;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// The compose-time size key (<see cref="UixRebuildKey"/>, audit SC-01 / SC-02, STYLE-GUIDE 9.3 / 9.4 rebuild rule): window size
/// in device px plus the sanitised GUI scale; a built key that no longer matches the current one means the layout is rebuilt.
/// Scale differences are tested well inside / outside <see cref="UixRebuildKey.ScaleEpsilon"/>, never at the boundary.
/// </summary>
public class UixRebuildKeyTests
{
    [Fact]
    public void ScaleEpsilon_Value()
    {
        Assert.Equal(0.0001f, UixRebuildKey.ScaleEpsilon);
    }

    [Fact]
    public void Of_KeepsSizeAndUsableScale()
    {
        UixRebuildKey key = UixRebuildKey.Of(1920, 1080, 1.5f);

        Assert.Equal(1920, key.Width);
        Assert.Equal(1080, key.Height);
        Assert.Equal(1.5f, key.Scale);
        Assert.Equal(new UixRebuildKey(1920, 1080, 1.5f), key);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(0f)]
    [InlineData(0.005f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(-2f)]
    public void Of_UnusableScale_FallsBackToOne(float rawScale)
    {
        UixRebuildKey key = UixRebuildKey.Of(800, 600, rawScale);

        Assert.Equal(1f, key.Scale);
        Assert.Equal(800, key.Width);
        Assert.Equal(600, key.Height);
    }

    [Fact]
    public void Matches_EqualKeys()
    {
        UixRebuildKey a = UixRebuildKey.Of(1920, 1080, 1.5f);
        UixRebuildKey b = UixRebuildKey.Of(1920, 1080, 1.5f);

        Assert.True(a.Matches(b));
        Assert.True(b.Matches(a));
    }

    [Fact]
    public void Matches_ScaleNoiseWithinEpsilon()
    {
        UixRebuildKey built = UixRebuildKey.Of(1920, 1080, 1f);

        Assert.True(built.Matches(UixRebuildKey.Of(1920, 1080, 1f + 0.00005f)));
        Assert.True(built.Matches(UixRebuildKey.Of(1920, 1080, 1f - 0.00005f)));
    }

    [Fact]
    public void Matches_ScaleChangeBeyondEpsilon_DoesNotMatch()
    {
        UixRebuildKey built = UixRebuildKey.Of(1920, 1080, 1f);

        Assert.False(built.Matches(UixRebuildKey.Of(1920, 1080, 1f + 0.001f)));
        Assert.False(built.Matches(UixRebuildKey.Of(1920, 1080, 1f - 0.001f)));
    }

    [Theory]
    [InlineData(1921, 1080)]
    [InlineData(1919, 1080)]
    [InlineData(1920, 1081)]
    [InlineData(1920, 1079)]
    public void Matches_SizeOffByOne_DoesNotMatch(int width, int height)
    {
        UixRebuildKey built = UixRebuildKey.Of(1920, 1080, 1f);

        Assert.False(built.Matches(UixRebuildKey.Of(width, height, 1f)));
    }

    [Fact]
    public void Default_IsNeverBuilt_MatchesNoKeyFromOf()
    {
        UixRebuildKey never = default;

        Assert.Equal(0, never.Width);
        Assert.Equal(0, never.Height);
        Assert.Equal(0f, never.Scale);
        Assert.False(never.Matches(UixRebuildKey.Of(0, 0, 1f)));
        Assert.False(never.Matches(UixRebuildKey.Of(0, 0, 0f)));
    }

    [Fact]
    public void NeedsRebuild_DefaultBuilt_True()
    {
        Assert.True(UixRebuildKey.NeedsRebuild(default, UixRebuildKey.Of(1920, 1080, 1f)));
    }

    [Fact]
    public void NeedsRebuild_SameKey_False()
    {
        UixRebuildKey key = UixRebuildKey.Of(1920, 1080, 1.25f);

        Assert.False(UixRebuildKey.NeedsRebuild(key, key));
        Assert.False(UixRebuildKey.NeedsRebuild(key, UixRebuildKey.Of(1920, 1080, 1.25f)));
    }

    [Fact]
    public void NeedsRebuild_SizeChange_True()
    {
        UixRebuildKey built = UixRebuildKey.Of(1920, 1080, 1f);

        Assert.True(UixRebuildKey.NeedsRebuild(built, UixRebuildKey.Of(1280, 720, 1f)));
        Assert.True(UixRebuildKey.NeedsRebuild(built, UixRebuildKey.Of(1920, 1200, 1f)));
    }

    [Fact]
    public void NeedsRebuild_ScaleChange_True()
    {
        Assert.True(UixRebuildKey.NeedsRebuild(UixRebuildKey.Of(1920, 1080, 1f), UixRebuildKey.Of(1920, 1080, 1.5f)));
    }

    [Theory]
    [InlineData(1920, 1080, 1f, 1920, 1080, 1f)]
    [InlineData(1920, 1080, 1f, 1920, 1080, 1.5f)]
    [InlineData(1920, 1080, 1f, 1921, 1080, 1f)]
    [InlineData(0, 0, 0f, 0, 0, 1f)]
    public void NeedsRebuild_IsNegationOfMatches(int bw, int bh, float bs, int cw, int ch, float cs)
    {
        var built = new UixRebuildKey(bw, bh, bs);
        var current = new UixRebuildKey(cw, ch, cs);

        Assert.Equal(!built.Matches(current), UixRebuildKey.NeedsRebuild(built, current));
    }
}
