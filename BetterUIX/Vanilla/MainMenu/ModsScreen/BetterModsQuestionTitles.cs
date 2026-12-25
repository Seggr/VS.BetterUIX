using System;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Asks BetterMods for the titles of its questions without a popup id (<see cref="UixBetterModsQuestions"/>), in the language it
/// uses now. Everything here is optional: an older BetterMods without a member just has no such question, and nothing is logged.
/// </summary>
internal static class BetterModsQuestionTitles
{
    /// <summary>The titles this BetterMods can give (looked up once per activation, asked again for every question).</summary>
    public static UixBetterModsQuestionTitles Resolve()
    {
        Type? purge = AccessTools.TypeByName(UixBetterModsPopupContract.PurgeRules);
        Type? restore = AccessTools.TypeByName(UixBetterModsPopupContract.RestoreRules);
        return new UixBetterModsQuestionTitles(Method<string>(purge, "ConfirmTitle"), Method<int>(restore, "PromptTitle"),
            Text(restore, "FailureTitle"), Text(restore, "RestartTitle"), Method<string>(purge, "UninstallTitle"));
    }

    private static Func<T, string?>? Method<T>(Type? type, string name)
    {
        try
        {
            return type?.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, new[] { typeof(T) }) is { } method
                && method.ReturnType == typeof(string) ? method.CreateDelegate<Func<T, string?>>() : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>A static text: a property since BetterMods translates it, a constant before.</summary>
    private static Func<string?>? Text(Type? type, string name)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        try
        {
            if (type?.GetProperty(name, flags) is { } property)
            {
                return property.PropertyType == typeof(string) ? property.GetGetMethod(true)?.CreateDelegate<Func<string?>>() : null;
            }
            return type?.GetField(name, flags) is { } field && field.FieldType == typeof(string) ? () => field.GetValue(null) as string : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
