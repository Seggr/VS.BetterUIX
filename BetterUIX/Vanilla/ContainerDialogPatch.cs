using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Replaces the container dialog of generic containers. <c>BlockEntityOpenableContainer.OnReceivedServerPacket</c>
/// builds its dialog with exactly one <c>newobj GuiDialogBlockEntityInventory(string, InventoryBase, BlockPos, int,
/// ICoreClientAPI)</c>; a transpiler turns that into <c>ldarg.0; call <see cref="Create"/></c> (same arguments plus the
/// block entity), and the result is stored into <c>invDialog</c> as before. <see cref="Create"/> returns a
/// <see cref="UixBlockEntityInventoryDialog"/> only for the container types in <see cref="IsReplacedType"/> (the exact vanilla
/// generic / typed / labelled containers, plus mod containers that leave the whole open flow to vanilla), and falls back to
/// vanilla on any error.
/// The bag-workspace construction site (<c>BlockEntityContainedBagWorkspace</c>) is deliberately not patched.
/// </summary>
internal static class ContainerDialogPatch
{
    public const string Name = "container dialog";

    private static readonly ConstructorInfo? VanillaCtor = AccessTools.Constructor(typeof(GuiDialogBlockEntityInventory),
        new[] { typeof(string), typeof(InventoryBase), typeof(BlockPos), typeof(int), typeof(ICoreClientAPI) });

    private static readonly MethodInfo FactoryMethod = AccessTools.Method(typeof(ContainerDialogPatch), nameof(Create));

    private static readonly MethodInfo? PacketHandler = AccessTools.DeclaredMethod(typeof(BlockEntityOpenableContainer),
        nameof(BlockEntityOpenableContainer.OnReceivedServerPacket), new[] { typeof(int), typeof(byte[]) });

    /// <summary><see cref="IsReplacedType"/> results per container type (main thread only).</summary>
    private static readonly Dictionary<Type, bool> ReplacedTypeCache = new();

    private static bool loggedFailure;

    /// <summary>
    /// Patches the method when its IL contains exactly one vanilla constructor call; otherwise logs why and returns
    /// null without patching (vanilla behaviour stays). Returns the patched method.
    /// </summary>
    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? target = AccessTools.DeclaredMethod(typeof(BlockEntityOpenableContainer),
            nameof(BlockEntityOpenableContainer.OnReceivedServerPacket), new[] { typeof(int), typeof(byte[]) });
        if (target is null || VanillaCtor is null || FactoryMethod is null)
        {
            logger.Warning("[BetterUIX] {0}: BlockEntityOpenableContainer.OnReceivedServerPacket or the vanilla dialog constructor "
                + "was not found; keeping the vanilla dialog.", Name);
            return null;
        }
        int matches = 0;
        foreach (CodeInstruction instruction in PatchProcessor.GetOriginalInstructions(target))
        {
            if (IsVanillaCtorCall(instruction))
            {
                matches++;
            }
        }
        if (matches != 1)
        {
            logger.Warning("[BetterUIX] {0}: expected one 'new GuiDialogBlockEntityInventory(...)' in "
                + "BlockEntityOpenableContainer.OnReceivedServerPacket, found {1}; keeping the vanilla dialog.", Name, matches);
            return null;
        }
        // Transpiled IL cannot be taken back at runtime: Create is the gate (vanilla's dialog while the feature yields).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceContainerDialog, UixTargetRole.Other, target);
        harmony.Patch(target, transpiler: new HarmonyMethod(typeof(ContainerDialogPatch), nameof(Transpiler)));
        return target;
    }

    private static bool IsVanillaCtorCall(CodeInstruction instruction)
        => instruction.opcode == OpCodes.Newobj && instruction.operand is ConstructorInfo ctor && ctor == VanillaCtor;

    /// <summary>
    /// Replaces the single vanilla constructor call; returns the IL unchanged when it is not exactly one
    /// (<see cref="Apply"/> already checked, this is defence in depth).
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = new List<CodeInstruction>(instructions);
        int index = list.FindIndex(IsVanillaCtorCall);
        if (index < 0 || list.FindIndex(index + 1, IsVanillaCtorCall) >= 0)
        {
            // Another transpiler changed the IL since Apply's check: the patch is in place but does nothing.
            VanillaUiHost.MarkCompatNoOp(UixCompatFeatures.ReplaceContainerDialog, "IL did not match (one 'new GuiDialogBlockEntityInventory' expected)");
            return list;
        }
        CodeInstruction newobj = list[index];
        // Stack before: ..., title, inventory, pos, cols, capi. Push the block entity, then call the factory.
        var loadThis = new CodeInstruction(OpCodes.Ldarg_0);
        loadThis.labels.AddRange(newobj.labels);
        loadThis.blocks.AddRange(newobj.blocks);
        list[index] = new CodeInstruction(OpCodes.Call, FactoryMethod);
        list.Insert(index, loadThis);
        return list;
    }

    /// <summary>
    /// Called instead of the vanilla constructor. Never throws for a failed BetterUIX dialog: it falls back to vanilla.
    /// </summary>
    public static GuiDialogBlockEntityInventory Create(string dialogTitle, InventoryBase inventory, BlockPos blockEntityPos, int cols,
        ICoreClientAPI capi, BlockEntityOpenableContainer container)
    {
        if (ShouldReplace(container))
        {
            try
            {
                return new UixBlockEntityInventoryDialog(dialogTitle, inventory, blockEntityPos, cols, capi);
            }
            catch (Exception ex)
            {
                // The vanilla dialog built below re-creates the composer under the same key, replacing any half-built one.
                if (!loggedFailure)
                {
                    loggedFailure = true;
                    capi.Logger.Warning("[BetterUIX] The BetterUIX container dialog failed; using the vanilla dialog: {0}", ex);
                }
                else
                {
                    capi.Logger.Warning("[BetterUIX] The BetterUIX container dialog failed; using the vanilla dialog: {0}", ex.Message);
                }
            }
        }
        return new GuiDialogBlockEntityInventory(dialogTitle, inventory, blockEntityPos, cols, capi);
    }

    /// <summary>The runtime gate of the transpiled call (yield mode re-evaluated per opened container).</summary>
    private static bool ShouldReplace(BlockEntityOpenableContainer? container)
        => container is not null
            && VanillaUiHost.Current is { Config.ReplaceContainerDialog: true }
            && UixRuntime.Current is not null
            && IsReplacedType(container.GetType())
            && !VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceContainerDialog);

    /// <summary>
    /// The container types whose dialog is replaced: exactly vanilla's <see cref="BlockEntityGenericTypedContainer"/>,
    /// <see cref="BlockEntityGenericContainer"/> and <see cref="BlockEntityLabeledChest"/>; and any MOD container type (not
    /// from vanilla's assembly) whose <c>OnReceivedServerPacket</c> is still <see cref="BlockEntityOpenableContainer"/>'s, i.e.
    /// the mod leaves opening the dialog entirely to vanilla (e.g. Primitive Survival's tree hollow,
    /// <c>BETreeHollowPlaced</c>). Other vanilla subclasses (chutes, ...) and mod types with their own packet handling keep
    /// vanilla's dialog.
    /// </summary>
    public static bool IsReplacedType(Type type)
    {
        if (type == typeof(BlockEntityGenericTypedContainer) || type == typeof(BlockEntityGenericContainer)
            || type == typeof(BlockEntityLabeledChest))
        {
            return true;
        }
        if (!ReplacedTypeCache.TryGetValue(type, out bool replaced))
        {
            replaced = PacketHandler is not null
                && type.Assembly != typeof(BlockEntityOpenableContainer).Assembly
                && typeof(BlockEntityOpenableContainer).IsAssignableFrom(type)
                && UixOverrideInfo.ImplementingType(type, PacketHandler) == typeof(BlockEntityOpenableContainer);
            ReplacedTypeCache[type] = replaced;
        }
        return replaced;
    }
}
