using System;
using System.Collections.Generic;
using System.Reflection;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Pure rules of the main-menu screens' crash containment (the mod's <c>MainMenuScreenGuard</c>): which exceptions BetterUIX may swallow
/// on a screen it restyled. An exception is BetterUIX's to contain only when its stack trace passed through BetterUIX code
/// (<see cref="PassedThrough"/>) and it did not escape a vanilla handler BetterUIX called on vanilla's behalf (those stay vanilla's, like in
/// vanilla: the caller rethrows them).
/// </summary>
public static class UixMainMenuScreenGuard
{
    /// <summary>
    /// True when one of <paramref name="frameTypes"/> (the declaring types of a stack trace's frames, null for frames without one, e.g.
    /// dynamic methods) is declared in one of <paramref name="ours"/>, not counting <paramref name="ignore"/> and the types nested in it
    /// (compiler-generated closures of the guard's own patch class).
    /// </summary>
    public static bool PassedThrough(IEnumerable<Type?> frameTypes, IReadOnlyCollection<Assembly> ours, Type? ignore = null)
    {
        ArgumentNullException.ThrowIfNull(frameTypes);
        ArgumentNullException.ThrowIfNull(ours);
        foreach (Type? type in frameTypes)
        {
            if (type is null || IsWithin(type, ignore))
            {
                continue;
            }
            foreach (Assembly assembly in ours)
            {
                if (type.Assembly == assembly)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Whether <paramref name="type"/> is <paramref name="outer"/> or nested (at any depth) in it.</summary>
    public static bool IsWithin(Type type, Type? outer)
    {
        if (outer is null)
        {
            return false;
        }
        for (Type? t = type; t is not null; t = t.DeclaringType)
        {
            if (t == outer)
            {
                return true;
            }
        }
        return false;
    }
}
