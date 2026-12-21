using System;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// Optional reflection access to BetterMods' playstyle presets (<c>BetterMods.Playstyles.CustomPlaystyles</c>, seen in BetterMods 1.2.15; no
/// compile reference): whether a preset can be used, in every language. Anything missing = unknown, no log, and the card's English tag
/// decides (<see cref="UixWorldEditRules.IsUnusablePreset"/>). Bound once per process, but not while BetterMods' assembly is not loaded
/// yet. Main thread only.
/// </summary>
internal static class BetterModsPlaystyles
{
    private const string TypeName = "BetterMods.Playstyles.CustomPlaystyles";

    private static bool resolved;
    private static MethodInfo? find;
    private static FieldInfo? usable;

    /// <summary>
    /// Whether BetterMods can use its preset <paramref name="code"/>; null when unknown (no BetterMods or an older one, not one of its
    /// presets, or the call failed). Never throws.
    /// </summary>
    public static bool? Usable(string? code)
    {
        if (code is null)
        {
            return null;
        }
        try
        {
            if (!resolved)
            {
                Bind();
            }
            object? preset = find?.Invoke(null, new object[] { code });
            return preset is null ? null : usable?.GetValue(preset) as bool?;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void Bind()
    {
        // Not resolved while BetterMods' assembly is not loaded yet: try again on the next call.
        Assembly? assembly = AccessTools.AllAssemblies().FirstOrDefault(a => a.GetName().Name == BetterModsSettingsApi.AssemblyName);
        if (assembly is null)
        {
            return;
        }
        resolved = true;
        if (assembly.GetType(TypeName, throwOnError: false) is { } type
            && AccessTools.Method(type, "Find", new[] { typeof(string) }) is { IsStatic: true } method
            && AccessTools.Field(method.ReturnType, "Usable") is { IsStatic: false } field && field.FieldType == typeof(bool))
        {
            usable = field;
            find = method;
        }
    }
}
