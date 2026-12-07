using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Core;

/// <summary>
/// <c>UixElement.GuiScale</c> (protected static, STYLE-GUIDE §9.1 / D10): <c>RuntimeEnv.GUIScale</c> sanitised by
/// <c>UixPixel.SafeScale</c>. Read by reflection (no element instance, no game runtime); mutates the global GUI scale, hence the
/// global-state collection.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixElementGuiScaleTests : IDisposable
{
    private readonly float savedScale;

    public UixElementGuiScaleTests()
    {
        savedScale = RuntimeEnv.GUIScale;
    }

    public void Dispose() => RuntimeEnv.GUIScale = savedScale;

    private static float GuiScale()
    {
        PropertyInfo? p = typeof(UixElement).GetProperty("GuiScale", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(p);
        return (float)p!.GetValue(null)!;
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(0f)]
    [InlineData(-1f)]
    public void GuiScale_InvalidRuntimeScale_FallsBackToOne(float raw)
    {
        RuntimeEnv.GUIScale = raw;
        Assert.Equal(1f, GuiScale());
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.125f)]
    [InlineData(1.375f)]
    [InlineData(2f)]
    public void GuiScale_ValidRuntimeScale_PassesThrough(float raw)
    {
        RuntimeEnv.GUIScale = raw;
        Assert.Equal(raw, GuiScale());
    }
}
