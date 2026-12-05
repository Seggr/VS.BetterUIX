using System;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>Per creative inventory dialog: fallback flag, the window's resize state and the "keep the offsets" flag of a recompose.</summary>
internal sealed class CreativeInventoryState : VanillaDialogState
{
    /// <summary>The window's size (outlives the composers; created on the first compose).</summary>
    public SlotGridResizer? Resizer;

    /// <summary>Set by a theme / size recompose: the next compose keeps the grid and nav scroll offsets (an open starts at the top).</summary>
    public bool KeepScroll;

    /// <summary>The measured nav width and what it was measured for (tab labels, theme, GUI scale): the window composes on every open.</summary>
    public float NavWidth;

    public string? NavWidthKey;
}

/// <summary>
/// Converts the creative inventory (batch 7a, tier C, <see cref="UixVanillaUiConfig.ReplaceCreativeInventory"/>): a REPLACING prefix on
/// vanilla's private <c>GuiDialogInventory.ComposeCreativeInvDialog</c> builds the BetterUIX window (<see cref="UixCreativeInventory"/>)
/// and returns false. Only the exact type <see cref="GuiDialogInventory"/> is converted, and it stays vanilla when another Harmony owner
/// patches the creative compose, search (<c>OnTextChanged</c>) or tab (<c>OnTabClicked</c>) methods (search / creative mods) or when the
/// server sent no creative inventory (vanilla logs that). Any exception while building is logged (once, then as warnings), the instance
/// stays vanilla for the session and the prefix returns true so vanilla's compose runs (it disposes our partial composer). A BetterUIX
/// theme change recomposes the open window on the next tick (search text and scroll kept). Shared scaffolding:
/// <see cref="VanillaDialogPatchKit{TState}"/>. The survival window is <see cref="CoreWindowPatch"/>'s.
/// </summary>
internal static class CreativeInventoryPatch
{
    public const string Name = "creative inventory";

    private const string FailureKey = "creative";
    private const string ForeignKey = "creative";

    private static readonly VanillaDialogPatchKit<CreativeInventoryState> Kit =
        new("window", ThemeRecomposeTiming.NextTick, "betteruix-creative-theme", RecomposeOpenWindows);

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        if (UixCreativeInventory.MissingMember() is { } missing)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla window.", Name, missing);
            return null;
        }
        MethodInfo target = UixCreativeInventory.TargetMethod!;
        harmony.Patch(target, prefix: new HarmonyMethod(typeof(CreativeInventoryPatch), nameof(Prefix)));
        return target;
    }

    private static bool Enabled(GuiDialog dialog)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceCreativeInventory: true } && VanillaDialogPatchKit.IsExact(dialog, typeof(GuiDialogInventory));

    /// <summary>Another mod patches the creative compose / search / tab methods: the window stays vanilla (checked once, cached).</summary>
    private static bool HasForeignPatches()
        => Kit.HasForeignPatches(ForeignKey, Name, "the creative inventory (ComposeCreativeInvDialog / OnTextChanged / OnTabClicked)",
            UixCreativeInventory.TargetMethod, UixCreativeInventory.TextChangedMethod, UixCreativeInventory.TabClickedMethod);

    /// <summary>Replaces <c>GuiDialogInventory.ComposeCreativeInvDialog</c>.</summary>
    public static bool Prefix(GuiDialogInventory __instance)
    {
        if (!Enabled(__instance) || !UixCreativeInventory.HasInventory(__instance) || HasForeignPatches()
            || Kit.StateFor(__instance, true) is not { } state)
        {
            return true;
        }
        try
        {
            UixCreativeInventory.Compose(__instance, VanillaUiHost.Current!.Api, state,
                ex => VanillaDialogPatchKit.LogElementFailure(Name, ex));
            Kit.EnsureThemeSubscription();
            return false;
        }
        catch (Exception ex)
        {
            Kit.Fail(state, FailureKey, Name, ex);
            return true;
        }
    }

    /// <summary>Recomposes the open converted creative window (fonts and metrics are baked at compose time), keeping search and scroll.</summary>
    private static void RecomposeOpenWindows(ICoreClientAPI capi)
    {
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (dialog is not GuiDialogInventory inventory || !Enabled(dialog) || !Kit.TryGetLive(dialog, out CreativeInventoryState? state))
            {
                continue;
            }
            try
            {
                UixCreativeInventory.Recompose(inventory, state, keepCorner: false);
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the {0} after a theme change failed: {1}", Name, ex.Message);
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets window states and the session caches (host disposal).</summary>
    public static void Reset()
    {
        Kit.Reset();
        UixCreativeInventory.Reset();
    }
}
