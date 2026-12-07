using System;
using System.Reflection;
using HarmonyLib;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Reads BetterMods' public marker <c>BetterMods.Gui.NativeModManagerLayout</c> (contract version 1): BetterMods lays the Mods screen
/// (and its in-game profiles dialog) out itself in the mod manager arrangement, so BetterUIX's own <see cref="ModManagerLayout"/>, its
/// card art and its notice banners stay out and only the paint-only restyle applies. An older BetterMods without the type reads as
/// "not native" everywhere, so behaviour there is unchanged. Resolved once per activation (cleared by <see cref="Reset"/>); never throws.
/// </summary>
internal static class BetterModsNativeLayout
{
    public const string TypeName = "BetterMods.Gui.NativeModManagerLayout";

    /// <summary>The lowest marker contract version this reader understands.</summary>
    public const int MinVersion = 1;

    private static bool resolved;
    private static Func<bool>? active;
    private static Func<object, bool>? isActiveOn;

    /// <summary>BetterMods' main-menu Mods screen's most recent build used its native layout (false without the marker).</summary>
    public static bool Active
    {
        get
        {
            try
            {
                Resolve();
                return active is not null && active();
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    /// <summary>BetterMods built <paramref name="composer"/> with its native layout (false without the marker, or for null).</summary>
    public static bool IsActiveOn(object? composer)
    {
        if (composer is null)
        {
            return false;
        }
        try
        {
            Resolve();
            return isActiveOn is not null && isActiveOn(composer);
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Forgets the resolved marker (patches removed / re-applied).</summary>
    public static void Reset()
    {
        resolved = false;
        active = null;
        isActiveOn = null;
    }

    private static void Resolve()
    {
        if (resolved)
        {
            return;
        }
        resolved = true;
        try
        {
            Type? type = AccessTools.TypeByName(TypeName);
            if (type is null)
            {
                return;
            }
            if (type.GetField("Version", BindingFlags.Public | BindingFlags.Static) is not { IsLiteral: true } version
                || version.GetRawConstantValue() is not int v || v < MinVersion)
            {
                return;
            }
            MethodInfo? getter = type.GetProperty("Active", BindingFlags.Public | BindingFlags.Static)?.GetGetMethod();
            MethodInfo? on = type.GetMethod("IsActiveOn", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(object) }, null);
            if (getter is not null && getter.ReturnType == typeof(bool))
            {
                active = getter.CreateDelegate<Func<bool>>();
            }
            if (on is not null && on.ReturnType == typeof(bool))
            {
                isActiveOn = on.CreateDelegate<Func<object, bool>>();
            }
        }
        catch (Exception)
        {
            active = null;
            isActiveOn = null;
        }
    }
}
