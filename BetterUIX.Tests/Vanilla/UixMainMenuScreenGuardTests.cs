using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Pure rules of the main-menu screens' crash containment (<see cref="UixMainMenuScreenGuard"/>): an exception is BetterUIX's to
/// contain only when a frame of its stack trace is declared in one of BetterUIX's assemblies, not counting the guard's own patch class
/// (and the types nested in it). The test assembly plays "ours"; <see cref="Patch"/> plays the guard's patch class.
/// </summary>
public class UixMainMenuScreenGuardTests
{
    /// <summary>Stand-in for the guard's patch class (with nested types at two depths and a compiler-generated closure).</summary>
    public static class Patch
    {
        public static readonly Func<int> Closure = () => 1;

        public static class Inner
        {
            public static class Deeper
            {
            }
        }
    }

    /// <summary>A type of ours outside <see cref="Patch"/>.</summary>
    public static class Other
    {
        public static class Nested
        {
        }
    }

    private static readonly Assembly Ours = typeof(UixMainMenuScreenGuardTests).Assembly;
    private static readonly Assembly Controls = typeof(UixMainMenuScreenGuard).Assembly;

    private static bool Passed(Type?[] frames, Type? ignore = null) =>
        UixMainMenuScreenGuard.PassedThrough(frames, new[] { Ours }, ignore);

    // ---- PassedThrough ---------------------------------------------------------------------------------------------------------------

    [Fact]
    public void FrameFromAListedAssembly_PassedThrough()
    {
        Assert.True(Passed(new[] { typeof(string), typeof(Other), typeof(object) }));
    }

    [Fact]
    public void OnlyForeignFrames_DidNotPassThrough()
    {
        Assert.False(Passed(new[] { typeof(string), typeof(object), typeof(List<int>) }));
    }

    [Fact]
    public void NoFrames_DidNotPassThrough()
    {
        Assert.False(Passed(Array.Empty<Type?>()));
    }

    [Fact]
    public void NoListedAssemblies_DidNotPassThrough()
    {
        Assert.False(UixMainMenuScreenGuard.PassedThrough(new[] { typeof(Other) }, Array.Empty<Assembly>()));
    }

    [Fact]
    public void NullFrames_AreSkipped()
    {
        Assert.False(Passed(new Type?[] { null, null }));
        Assert.True(Passed(new Type?[] { null, typeof(Other), null }));
    }

    [Fact]
    public void AnyListedAssemblyCounts()
    {
        Type?[] frames = { typeof(string), typeof(UixSafeApi) };
        Assert.False(UixMainMenuScreenGuard.PassedThrough(frames, new[] { Ours }));
        Assert.True(UixMainMenuScreenGuard.PassedThrough(frames, new[] { Ours, Controls }));
        Assert.True(UixMainMenuScreenGuard.PassedThrough(frames, new[] { Controls }));
    }

    [Fact]
    public void NestedTypeOfOurs_PassedThrough()
    {
        Assert.True(Passed(new[] { typeof(Other.Nested) }));
    }

    [Fact]
    public void WithoutIgnore_ThePatchClassCounts()
    {
        Assert.True(Passed(new[] { typeof(Patch) }));
        Assert.True(Passed(new[] { typeof(Patch.Inner.Deeper) }, ignore: null));
    }

    [Fact]
    public void IgnoredType_DoesNotCount()
    {
        Assert.False(Passed(new[] { typeof(string), typeof(Patch) }, typeof(Patch)));
    }

    [Fact]
    public void TypesNestedInTheIgnoredType_DoNotCount_AtAnyDepth()
    {
        Type closure = Patch.Closure.Method.DeclaringType!;
        Assert.NotEqual(typeof(Patch), closure);
        Assert.True(closure.IsNested);

        Assert.False(Passed(new[] { typeof(Patch.Inner), typeof(Patch.Inner.Deeper), closure }, typeof(Patch)));
    }

    [Fact]
    public void IgnoredFrames_DoNotHideAnotherFrameOfOurs()
    {
        Assert.True(Passed(new[] { typeof(Patch), typeof(Patch.Inner), typeof(string), typeof(Other) }, typeof(Patch)));
    }

    [Fact]
    public void TheOuterTypeOfANestedIgnore_StillCounts()
    {
        // Only the ignored type and what is nested in it are skipped, never its enclosing types or siblings.
        Assert.True(Passed(new[] { typeof(Patch) }, typeof(Patch.Inner)));
        Assert.True(Passed(new[] { typeof(Patch.Inner) }, typeof(Patch.Inner.Deeper)));
        Assert.False(Passed(new[] { typeof(Patch.Inner.Deeper) }, typeof(Patch.Inner)));
    }

    [Fact]
    public void IgnoringAForeignType_ChangesNothing()
    {
        Assert.True(Passed(new[] { typeof(Patch) }, typeof(string)));
        Assert.False(Passed(new[] { typeof(string) }, typeof(string)));
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixMainMenuScreenGuard.PassedThrough(null!, new[] { Ours }));
        Assert.Throws<ArgumentNullException>(() => UixMainMenuScreenGuard.PassedThrough(new[] { typeof(Other) }, null!));
    }

    // ---- IsWithin ----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void IsWithin_SameType_IsTrue()
    {
        Assert.True(UixMainMenuScreenGuard.IsWithin(typeof(Patch), typeof(Patch)));
        Assert.True(UixMainMenuScreenGuard.IsWithin(typeof(string), typeof(string)));
    }

    [Fact]
    public void IsWithin_NestedAtAnyDepth_IsTrue()
    {
        Assert.True(UixMainMenuScreenGuard.IsWithin(typeof(Patch.Inner), typeof(Patch)));
        Assert.True(UixMainMenuScreenGuard.IsWithin(typeof(Patch.Inner.Deeper), typeof(Patch)));
        Assert.True(UixMainMenuScreenGuard.IsWithin(typeof(Patch.Inner.Deeper), typeof(Patch.Inner)));
        Assert.True(UixMainMenuScreenGuard.IsWithin(Patch.Closure.Method.DeclaringType!, typeof(Patch)));
        Assert.True(UixMainMenuScreenGuard.IsWithin(typeof(Patch), typeof(UixMainMenuScreenGuardTests)));
    }

    [Fact]
    public void IsWithin_OuterOrSiblingOrUnrelated_IsFalse()
    {
        Assert.False(UixMainMenuScreenGuard.IsWithin(typeof(Patch), typeof(Patch.Inner)));
        Assert.False(UixMainMenuScreenGuard.IsWithin(typeof(Other.Nested), typeof(Patch)));
        Assert.False(UixMainMenuScreenGuard.IsWithin(typeof(Other), typeof(Patch)));
        Assert.False(UixMainMenuScreenGuard.IsWithin(typeof(string), typeof(Patch)));
    }

    [Fact]
    public void IsWithin_NullOuter_IsFalse()
    {
        Assert.False(UixMainMenuScreenGuard.IsWithin(typeof(Patch), null));
        Assert.False(UixMainMenuScreenGuard.IsWithin(typeof(string), null));
    }
}
