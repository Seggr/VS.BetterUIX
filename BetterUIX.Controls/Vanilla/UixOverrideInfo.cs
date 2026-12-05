using System;
using System.Reflection;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Pure reflection helper: which class's code runs for a virtual method on a given runtime type.</summary>
public static class UixOverrideInfo
{
    private const BindingFlags DeclaredInstance =
        BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    /// <summary>
    /// The type that declares the implementation of <paramref name="virtualMethod"/> that instances of
    /// <paramref name="type"/> run: the most-derived override along <paramref name="type"/>'s base chain (a <c>new</c>
    /// method hiding it does not count). Null when <paramref name="type"/> does not derive from (or is not) the method's
    /// declaring type.
    /// </summary>
    public static Type? ImplementingType(Type type, MethodInfo virtualMethod)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(virtualMethod);
        MethodInfo root = virtualMethod.GetBaseDefinition();
        for (Type? t = type; t is not null; t = t.BaseType)
        {
            foreach (MethodInfo method in t.GetMethods(DeclaredInstance))
            {
                if (method.Name != virtualMethod.Name)
                {
                    continue;
                }
                MethodInfo definition = method.GetBaseDefinition();
                // Token match alone is shared by every closed instantiation of a generic base
                // (Generic<string>.Run vs Generic<int>.Run); the closed declaring type tells them apart.
                if (definition.Module == root.Module && definition.MetadataToken == root.MetadataToken
                    && definition.DeclaringType == root.DeclaringType)
                {
                    return t;
                }
            }
        }
        return null;
    }
}
