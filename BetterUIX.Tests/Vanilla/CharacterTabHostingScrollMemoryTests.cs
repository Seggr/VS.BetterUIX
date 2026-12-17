using System;
using System.Runtime.CompilerServices;
using BetterUIX.Tests.Vanilla.CrashRepro;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The character window's per-tab scroll memory (TODO-0436: both axes): <c>CharacterTabHosting.RememberScroll(tabKey, y, x)</c> /
/// <c>RememberedScroll(tabKey)</c> -> (Y, X). Reflects over the SHIPPED mod assembly (the class is internal); skipped when the game is not
/// installed. The store is process-wide, so every test uses its own keys.
/// </summary>
public sealed class CharacterTabHostingScrollMemoryTests
{
    private static Type Hosting => CrashReproHost.ModType("BetterUIX.Vanilla.CharacterTabHosting");

    private static string Key() => "test-scroll-" + Guid.NewGuid().ToString("N");

    private static void Remember(string key, float y, float x) => CrashReproHost.Static(Hosting, "RememberScroll", key, y, x);

    private static (float Y, float X) Remembered(string key)
    {
        object? value = CrashReproHost.Static(Hosting, "RememberedScroll", key);
        var tuple = Assert.IsAssignableFrom<ITuple>(value);
        Assert.Equal(2, tuple.Length);
        return ((float)tuple[0]!, (float)tuple[1]!);
    }

    [GameInstalledFact]
    public void RememberedScroll_UnknownTab_Zero()
    {
        Assert.Equal((0f, 0f), Remembered(Key()));
    }

    [GameInstalledFact]
    public void RememberScroll_KeepsBothAxes_PerTab()
    {
        string a = Key();
        string b = Key();
        Remember(a, 120f, 64f);
        Remember(b, 7f, 0f);
        Assert.Equal((120f, 64f), Remembered(a));
        Assert.Equal((7f, 0f), Remembered(b));
        Remember(a, 0f, 33.5f); // overwritten, not merged
        Assert.Equal((0f, 33.5f), Remembered(a));
    }

    [GameInstalledTheory]
    [InlineData(float.NaN, 10f, 0f, 10f)]
    [InlineData(10f, float.NaN, 10f, 0f)]
    [InlineData(float.PositiveInfinity, float.NegativeInfinity, 0f, 0f)]
    [InlineData(-5f, 12f, 0f, 12f)]
    [InlineData(40f, -1f, 40f, 0f)]
    public void RememberScroll_NonFiniteOrNegative_EachAxisZero(float y, float x, float expectedY, float expectedX)
    {
        string key = Key();
        Remember(key, y, x);
        Assert.Equal((expectedY, expectedX), Remembered(key));
    }
}
