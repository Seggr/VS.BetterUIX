using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Patches one optional part of BetterMods: silently skipped when this BetterMods does not have it, one warning and no patch left behind
/// when it is there but looks different.
/// </summary>
internal sealed class BetterModsPatcher
{
    private readonly Harmony harmony;
    private readonly List<(MethodBase Original, MethodInfo Patch)> applied = new();

    private BetterModsPatcher(Harmony harmony, Type main)
    {
        this.harmony = harmony;
        Main = main;
    }

    /// <summary>The type the part is about.</summary>
    public Type Main { get; }

    /// <summary>
    /// Runs <paramref name="patch"/> when BetterMods has <paramref name="mainType"/> with all <paramref name="members"/>. Patched
    /// originals go to <paramref name="patched"/> only on success. Never throws.
    /// </summary>
    public static void Apply(Harmony harmony, ILogger logger, List<MethodBase> patched, string name, string mainType,
        IReadOnlyList<(string Type, string Member)> members, Action<BetterModsPatcher> patch)
    {
        if (AccessTools.TypeByName(mainType) is not { } main)
        {
            return; // an older BetterMods without it
        }
        IReadOnlyList<string> missing = UixBetterModsPopupContract.Missing(members, BetterModsPopups.MemberExists);
        if (missing.Count > 0)
        {
            logger.Warning("[BetterUIX] BetterMods {0}: BetterMods does not match the expected build (missing {1}); it keeps BetterMods' look.",
                name, string.Join(", ", missing));
            return;
        }
        var patcher = new BetterModsPatcher(harmony, main);
        try
        {
            patch(patcher);
        }
        catch (Exception ex)
        {
            Unpatch(harmony, patcher.applied);
            logger.Warning("[BetterUIX] BetterMods {0}: could not patch it; it keeps BetterMods' look: {1}", name, ex.Message);
            return;
        }
        patched.AddRange(patcher.applied.Select(a => a.Original).Distinct());
    }

    /// <summary>Removes exactly these patches, best effort: what is left goes with the main-menu patches.</summary>
    public static void Unpatch(Harmony harmony, IEnumerable<(MethodBase Original, MethodInfo Patch)> applied)
    {
        foreach ((MethodBase original, MethodInfo own) in applied)
        {
            try
            {
                harmony.Unpatch(original, own);
            }
            catch (Exception)
            {
                // The next one may still work.
            }
        }
    }

    /// <summary>A type of BetterMods by its full name.</summary>
    public Type Type(string name) => AccessTools.TypeByName(name) ?? throw new TypeLoadException(name);

    /// <summary>A string constant of <see cref="Main"/>.</summary>
    public string Constant(string name) => Constant(Main, name);

    /// <summary>A string constant of <paramref name="type"/> (any visibility).</summary>
    public static string Constant(Type type, string name)
        => type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as string
            ?? throw new MissingFieldException(type.Name, name);

    /// <summary>A method declared by <paramref name="type"/> itself with exactly these parameters.</summary>
    public MethodInfo Method(Type type, string name, params Type[] args)
        => AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.Name, name);

    public void Postfix(MethodInfo original, Type owner, string name) => Add(original, owner, name, prefix: false);

    public void Prefix(MethodInfo original, Type owner, string name) => Add(original, owner, name, prefix: true);

    /// <summary>A prefix that runs after every other mod's (as <see cref="VanillaCompat.LastPrefix"/>): for one that replaces the original.</summary>
    public void LastPrefix(MethodInfo original, Type owner, string name) => Add(original, owner, name, prefix: true, Priority.Last);

    private void Add(MethodInfo original, Type owner, string name, bool prefix, int priority = Priority.Normal)
    {
        MethodInfo own = AccessTools.DeclaredMethod(owner, name) ?? throw new MissingMethodException(owner.Name, name);
        applied.Add((original, own)); // listed first, so a failed patch is removed too
        var patch = new HarmonyMethod(own) { priority = priority };
        harmony.Patch(original, prefix: prefix ? patch : null, postfix: prefix ? null : patch);
    }

    /// <summary>Where the text buttons of a composer are, for <see cref="UixBetterModsButtons"/>.</summary>
    public static List<UixBetterModsButtonPlace> ButtonPlaces(IReadOnlyDictionary<string, GuiElement> interactive)
        => interactive.Where(e => e.Value.GetType() == typeof(GuiElementTextButton))
            .Select(e => new UixBetterModsButtonPlace(e.Key, e.Value.Bounds.Alignment == EnumDialogArea.RightFixed, e.Value.Bounds.fixedY,
                e.Value.Bounds.fixedOffsetX))
            .ToList();
}
