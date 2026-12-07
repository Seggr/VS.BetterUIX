using System;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixBoundsPlacement"/>: re-placing already composed (aligned) vanilla bounds at a fixed rect, including the vanilla quirk
/// that <c>CalcWorldBounds</c> never resets <see cref="ElementBounds.absMarginX"/> / <see cref="ElementBounds.absMarginY"/> for
/// <see cref="EnumDialogArea.None"/>. Real <see cref="ElementBounds"/> maths at a non-1 GUI scale, hence the global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixBoundsPlacementTests : IDisposable
{
    private const float Scale = 2f;
    private const double Eps = 1e-9;

    private readonly float savedScale;

    public UixBoundsPlacementTests()
    {
        savedScale = RuntimeEnv.GUIScale;
        RuntimeEnv.GUIScale = Scale;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    /// <summary>A 400x300 parent at the origin with a 100x50 child aligned by <paramref name="area"/>, both calculated.</summary>
    private static (ElementBounds Parent, ElementBounds Child) ComposedChild(EnumDialogArea area)
    {
        ElementBounds parent = ElementBounds.Fixed(0, 0, 400, 300);
        parent.ParentBounds = ElementBounds.Empty;
        ElementBounds child = ElementBounds.Fixed(0, 0, 100, 50);
        child.Alignment = area;
        parent.WithChild(child);
        parent.CalcWorldBounds();
        child.CalcWorldBounds();
        return (parent, child);
    }

    private static void Recalculate(ElementBounds parent, ElementBounds child)
    {
        parent.MarkDirtyRecursive();
        parent.CalcWorldBounds();
        child.CalcWorldBounds();
    }

    [Theory]
    [InlineData(EnumDialogArea.CenterFixed)]
    [InlineData(EnumDialogArea.RightFixed)]
    [InlineData(EnumDialogArea.CenterMiddle)]
    public void Composition_AlignedChild_HasNonZeroMargin(EnumDialogArea area)
    {
        (_, ElementBounds child) = ComposedChild(area);

        Assert.NotEqual(0, child.absMarginX);
    }

    [Theory]
    [InlineData(EnumDialogArea.CenterFixed)]
    [InlineData(EnumDialogArea.RightFixed)]
    public void VanillaQuirk_SettingAlignmentNone_KeepsStaleMargin(EnumDialogArea area)
    {
        // Documents why the helper exists: if VS ever resets the margin for None this fails and the helper may be simplified.
        (ElementBounds parent, ElementBounds child) = ComposedChild(area);
        double staleMargin = child.absMarginX;

        child.Alignment = EnumDialogArea.None;
        Recalculate(parent, child);

        Assert.Equal(staleMargin, child.absMarginX);
    }

    [Theory]
    [InlineData(EnumDialogArea.CenterFixed)]
    [InlineData(EnumDialogArea.RightFixed)]
    [InlineData(EnumDialogArea.CenterMiddle)]
    public void PlaceFixed_AfterAlignedComposition_ClearsMarginAndPlacesAtScaledX(EnumDialogArea area)
    {
        (ElementBounds parent, ElementBounds child) = ComposedChild(area);

        UixBoundsPlacement.PlaceFixed(child, 30, 40, 120, 60);
        Recalculate(parent, child);

        Assert.Equal(EnumDialogArea.None, child.Alignment);
        Assert.Equal(0, child.absMarginX);
        Assert.Equal(0, child.absMarginY);
        Assert.Equal(ElementBounds.scaled(30), child.relX, Eps);
        Assert.Equal(ElementBounds.scaled(40), child.relY, Eps);
        Assert.Equal(ElementBounds.scaled(120), child.OuterWidth, Eps);
        Assert.Equal(ElementBounds.scaled(60), child.OuterHeight, Eps);
    }

    [Fact]
    public void PlaceFixed_ResetsOffsetsPaddingLeftOfAndSizing()
    {
        ElementBounds other = ElementBounds.Fixed(0, 0, 10, 10);
        ElementBounds bounds = ElementBounds.Fixed(5, 6, 7, 8);
        bounds.horizontalSizing = ElementSizing.Percentual;
        bounds.verticalSizing = ElementSizing.FitToChildren;
        bounds.fixedOffsetX = 11;
        bounds.fixedOffsetY = 12;
        bounds.fixedPaddingX = 13;
        bounds.fixedPaddingY = 14;
        bounds.LeftOfBounds = other;
        bounds.Alignment = EnumDialogArea.RightBottom;
        bounds.absMarginX = 15;
        bounds.absMarginY = 16;

        UixBoundsPlacement.PlaceFixed(bounds, 21, 22, 23, 24);

        Assert.Equal(ElementSizing.Fixed, bounds.horizontalSizing);
        Assert.Equal(ElementSizing.Fixed, bounds.verticalSizing);
        Assert.Equal(EnumDialogArea.None, bounds.Alignment);
        Assert.Equal(0, bounds.absMarginX);
        Assert.Equal(0, bounds.absMarginY);
        Assert.Null(bounds.LeftOfBounds);
        Assert.Equal(0, bounds.fixedOffsetX);
        Assert.Equal(0, bounds.fixedOffsetY);
        Assert.Equal(0, bounds.fixedPaddingX);
        Assert.Equal(0, bounds.fixedPaddingY);
        Assert.Equal(21, bounds.fixedX);
        Assert.Equal(22, bounds.fixedY);
        Assert.Equal(23, bounds.fixedWidth);
        Assert.Equal(24, bounds.fixedHeight);
    }

    [Fact]
    public void ClearAlignment_ResetsAlignmentAndMarginsOnly()
    {
        ElementBounds other = ElementBounds.Fixed(0, 0, 10, 10);
        ElementBounds bounds = ElementBounds.Fixed(5, 6, 7, 8);
        bounds.horizontalSizing = ElementSizing.Percentual;
        bounds.verticalSizing = ElementSizing.FitToChildren;
        bounds.fixedOffsetX = 11;
        bounds.fixedOffsetY = 12;
        bounds.fixedPaddingX = 13;
        bounds.fixedPaddingY = 14;
        bounds.LeftOfBounds = other;
        bounds.Alignment = EnumDialogArea.CenterFixed;
        bounds.absMarginX = 15;
        bounds.absMarginY = 16;

        UixBoundsPlacement.ClearAlignment(bounds);

        Assert.Equal(EnumDialogArea.None, bounds.Alignment);
        Assert.Equal(0, bounds.absMarginX);
        Assert.Equal(0, bounds.absMarginY);
        Assert.Equal(ElementSizing.Percentual, bounds.horizontalSizing);
        Assert.Equal(ElementSizing.FitToChildren, bounds.verticalSizing);
        Assert.Same(other, bounds.LeftOfBounds);
        Assert.Equal(11, bounds.fixedOffsetX);
        Assert.Equal(12, bounds.fixedOffsetY);
        Assert.Equal(13, bounds.fixedPaddingX);
        Assert.Equal(14, bounds.fixedPaddingY);
        Assert.Equal(5, bounds.fixedX);
        Assert.Equal(6, bounds.fixedY);
        Assert.Equal(7, bounds.fixedWidth);
        Assert.Equal(8, bounds.fixedHeight);
    }

    [Fact]
    public void ClearAlignment_AfterAlignedComposition_KeepsChildAtItsFixedX()
    {
        (ElementBounds parent, ElementBounds child) = ComposedChild(EnumDialogArea.RightFixed);

        UixBoundsPlacement.ClearAlignment(child);
        Recalculate(parent, child);

        Assert.Equal(0, child.absMarginX);
        Assert.Equal(0, child.absMarginY);
        Assert.Equal(ElementBounds.scaled(0), child.relX, Eps);
    }

    [Fact]
    public void PlaceFixed_NullBounds_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixBoundsPlacement.PlaceFixed(null!, 0, 0, 10, 10));

    [Fact]
    public void ClearAlignment_NullBounds_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixBoundsPlacement.ClearAlignment(null!));
}
