using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Session state of the Mods screen restyle (FEAT-0063): the BetterMods bridge of this activation, which cells / elements belong to
/// the restyled screen (so BetterMods' in-game profile dialog, which reuses <see cref="GuiElementModCell"/>, and every other screen stay
/// untouched), and the per-part failure switches (log once, then that part draws like BetterMods again).
/// </summary>
internal static class ModsScreenState
{
    private static readonly HashSet<string> FailedParts = new(StringComparer.Ordinal);
    private static ConditionalWeakTable<object, object> marked = new();
    private static ConditionalWeakTable<object, ElementLook> looks = new();
    private static WeakReference<GuiScreenMods>? screen;

    /// <summary>Marker value of <see cref="Mark"/>.</summary>
    private static readonly object Marker = new();

    /// <summary>The bridge of this activation (null: the feature is not applied).</summary>
    public static BetterModsBridge? Bridge { get; set; }

    /// <summary>Main-menu log.</summary>
    public static ILogger Logger => MainMenuHost.Logger;

    /// <summary>The Mods screen last decorated.</summary>
    public static GuiScreenMods? Screen
    {
        get => screen is not null && screen.TryGetTarget(out GuiScreenMods? s) ? s : null;
        set => screen = value is null ? null : new WeakReference<GuiScreenMods>(value);
    }

    /// <summary>Marks a cell / element as part of the restyled screen.</summary>
    public static void Mark(object element)
    {
        marked.AddOrUpdate(element, Marker);
    }

    /// <summary>
    /// Marks an element AND gives it its own style class (BetterMods' popups: the body well is <c>bettermods.body</c>, a destructive
    /// confirm button <c>button.danger</c>, ...); the shared marked draws use the class instead of the Mods screen's look.
    /// <paramref name="fontSize"/> (unscaled) overrides the text size of a re-baked button.
    /// </summary>
    public static void MarkStyled(object element, string className, float? fontSize = null, ElementLookOptions options = ElementLookOptions.None)
    {
        Mark(element);
        looks.AddOrUpdate(element, new ElementLook(className, fontSize, options));
    }

    /// <summary>Takes back <see cref="Mark"/> and <see cref="MarkStyled"/>: the element draws like BetterMods' again from its next compose on.</summary>
    public static void Unmark(object element)
    {
        marked.Remove(element);
        looks.Remove(element);
    }

    /// <summary>The style class / text size given by <see cref="MarkStyled"/> (null: the Mods screen's own look).</summary>
    public static ElementLook? LookOf(object? element) => element is not null && looks.TryGetValue(element, out ElementLook? look) ? look : null;

    /// <summary>True when <paramref name="element"/> was marked by <see cref="Mark"/>.</summary>
    public static bool IsMarked(object? element) => element is not null && marked.TryGetValue(element, out _);

    /// <summary>True while <paramref name="part"/> has not failed this activation and the feature is applied.</summary>
    public static bool Active(string part)
    {
        if (Bridge is null)
        {
            return false;
        }
        lock (FailedParts)
        {
            return !FailedParts.Contains(part);
        }
    }

    /// <summary>Switches <paramref name="part"/> off for the activation and logs the first failure.</summary>
    public static void Fail(string part, Exception ex)
    {
        bool first;
        lock (FailedParts)
        {
            first = FailedParts.Add(part);
        }
        if (first)
        {
            Logger.Warning("[BetterUIX] Mods screen restyle: the {0} failed; it draws like BetterMods again: {1}", part, ex);
        }
    }

    /// <summary>Drops everything (patches removed / re-applied).</summary>
    public static void Reset()
    {
        Bridge = null;
        screen = null;
        marked = new ConditionalWeakTable<object, object>();
        looks = new ConditionalWeakTable<object, ElementLook>();
        lock (FailedParts)
        {
            FailedParts.Clear();
        }
    }
}

/// <summary>A per-element look of a marked element: its style class and, for re-baked buttons, the text size (unscaled; null = small).</summary>
internal sealed record ElementLook(string Class, float? FontSize, ElementLookOptions Options = ElementLookOptions.None)
{
    public bool Has(ElementLookOptions option) => (Options & option) != 0;
}

/// <summary>What a look changes besides its style class.</summary>
[Flags]
internal enum ElementLookOptions
{
    None = 0,

    /// <summary>A disabled button shows its class's Disabled look instead of vanilla's dark square over the normal one.</summary>
    DisabledLook = 1,

    /// <summary>BetterMods' config editor rows: the switch fills its square, the slider is a bar as high as vanilla's well.</summary>
    Large = 2,
}
