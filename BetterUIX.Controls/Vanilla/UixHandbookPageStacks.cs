using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Reads the stacks a handbook page shows when the page is not a plain item page: a generic rule (not tied to any mod) for page
/// classes that expose their stacks as a public readable instance property or field named <see cref="MemberName"/> whose type is
/// <c>TStack[]</c> or any <see cref="IEnumerable{T}"/> of <typeparamref name="TStack"/> (vanilla's
/// <c>GuiHandbookGroupedItemstackPage.Stacks</c>, mods' grouped / cycling item pages). The member is looked up once per page type
/// and cached (thread-safe). Pages without such a member, or whose member reads null / throws, give null: "stacks unknown".
/// </summary>
/// <typeparam name="TStack">The stack type (<c>ItemStack</c> in the game).</typeparam>
public static class UixHandbookPageStacks<TStack> where TStack : class
{
    /// <summary>The member name looked for.</summary>
    public const string MemberName = "Stacks";

    private static readonly Dictionary<Type, Func<object, IEnumerable<TStack>?>?> Readers = new();
    private static readonly object Gate = new();

    /// <summary>
    /// A copy (new array) of the page's stacks, taken at call time, or null when its type exposes none (or the member reads null,
    /// throws, or its enumeration throws / is modified concurrently).
    /// </summary>
    public static IEnumerable<TStack>? Read(object? page)
    {
        if (page is null || ReaderFor(page.GetType()) is not { } reader)
        {
            return null;
        }
        try
        {
            return reader(page)?.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Whether pages of <paramref name="pageType"/> expose a readable <see cref="MemberName"/> member (cached).</summary>
    public static bool Exposes(Type pageType) => ReaderFor(pageType) is not null;

    private static Func<object, IEnumerable<TStack>?>? ReaderFor(Type pageType)
    {
        ArgumentNullException.ThrowIfNull(pageType);
        lock (Gate)
        {
            if (!Readers.TryGetValue(pageType, out Func<object, IEnumerable<TStack>?>? reader))
            {
                reader = Resolve(pageType);
                Readers[pageType] = reader;
            }
            return reader;
        }
    }

    /// <summary>The reader of <paramref name="pageType"/>'s public <see cref="MemberName"/> member, or null (uncached).</summary>
    internal static Func<object, IEnumerable<TStack>?>? Resolve(Type pageType)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
        PropertyInfo? property;
        try
        {
            property = pageType.GetProperty(MemberName, flags);
        }
        catch (AmbiguousMatchException)
        {
            property = null;
        }
        if (property is { CanRead: true } && property.GetIndexParameters().Length == 0 && Fits(property.PropertyType)
            && property.GetGetMethod() is not null)
        {
            return page => property.GetValue(page) as IEnumerable<TStack>;
        }
        FieldInfo? field = pageType.GetField(MemberName, flags);
        if (field is not null && Fits(field.FieldType))
        {
            return page => field.GetValue(page) as IEnumerable<TStack>;
        }
        return null;
    }

    /// <summary>Whether a member of <paramref name="type"/> can be read as stacks: <c>TStack[]</c> or an <see cref="IEnumerable{T}"/> of them.</summary>
    private static bool Fits(Type type) => typeof(IEnumerable<TStack>).IsAssignableFrom(type);
}
