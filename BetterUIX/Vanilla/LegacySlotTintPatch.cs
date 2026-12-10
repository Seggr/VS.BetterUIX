using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B) of vanilla slots that carry their own background colour (<c>ItemSlot.HexBackgroundColor</c>: bag
/// slots such as the sturdy mining bag's #74ffca, character gear slots, quivers, mod bags). Vanilla fills those slots solid in
/// the raw colour, bypassing the bridged <c>GuiStyle.DialogSlotBackColor</c>. A TRANSPILER on the private
/// <c>GuiElementItemSlotGridBase.DrawSlotBackgrounds(ItemSlot, double, double, double)</c> replaces its single
/// <c>ColorUtil.Hex2Doubles(hex)</c> call with <see cref="MapHex"/>, which returns
/// <see cref="UixSlotStyles.VanillaSlotTint"/> (the colour composited over the themed well at the fill strength of the
/// <c>slot.tinted</c> style class, 12 % by default) while a runtime runs and
/// <see cref="Controls.Vanilla.UixVanillaUiConfig.RestyleSlotTints"/> is on; vanilla's parsing otherwise (and for BetterUIX's
/// own <see cref="UixItemSlotGrid"/>, which draws its slots itself). Vanilla caches the textures per element, so a theme change
/// drops them (<see cref="InvalidateTints"/>) before the dialog is recomposed.
/// </summary>
internal static class LegacySlotTintPatch
{
    public const string Name = "global slot tint restyle";

    private static readonly MethodInfo? Hex2Doubles = AccessTools.DeclaredMethod(typeof(ColorUtil), nameof(ColorUtil.Hex2Doubles), new[] { typeof(string) });

    private static readonly AccessTools.FieldRef<GuiElementItemSlotGridBase, Dictionary<string, int>>? TextureCacheRef = TryCacheRef();

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? target = AccessTools.DeclaredMethod(typeof(GuiElementItemSlotGridBase), "DrawSlotBackgrounds",
            new[] { typeof(ItemSlot), typeof(double), typeof(double), typeof(double) });
        if (target is null || Hex2Doubles is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementItemSlotGridBase.DrawSlotBackgrounds or ColorUtil.Hex2Doubles was not found; keeping vanilla slot colours.", Name);
            return null;
        }
        // Transpiled IL cannot be taken back at runtime: MapHex is the gate (vanilla's colour while the feature yields).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleSlotTints, UixTargetRole.Render, target);
        harmony.Patch(target, transpiler: new HarmonyMethod(typeof(LegacySlotTintPatch), nameof(Transpiler)));
        return target;
    }

    /// <summary>
    /// Replaces the one <c>call ColorUtil.Hex2Doubles(string)</c> with <c>ldarg.0; call MapHex(string, GuiElementItemSlotGridBase)</c>.
    /// Throws (so the host keeps vanilla) when the call is not found exactly once.
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        int[] calls = code.Select((ins, i) => (ins, i)).Where(t => t.ins.Calls(Hex2Doubles!)).Select(t => t.i).ToArray();
        if (calls.Length != 1)
        {
            string reason = $"expected one ColorUtil.Hex2Doubles(string) call in DrawSlotBackgrounds, found {calls.Length}";
            VanillaUiHost.MarkCompatNoOp(UixCompatFeatures.RestyleSlotTints, "IL did not match: " + reason);
            throw new InvalidOperationException(reason);
        }
        int at = calls[0];
        CodeInstruction call = code[at];
        var load = new CodeInstruction(OpCodes.Ldarg_0);
        load.labels.AddRange(call.labels);
        call.labels.Clear();
        code[at] = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(LegacySlotTintPatch), nameof(MapHex)))
        {
            blocks = call.blocks,
        };
        code.Insert(at, load);
        return code;
    }

    /// <summary>The fill colour for a slot's hex background colour (see the class summary).</summary>
    public static double[] MapHex(string hex, GuiElementItemSlotGridBase grid)
    {
        if (grid is not UixItemSlotGrid and not UixItemSlotGridExcl && LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleSlotTints, c => c.RestyleSlotTints) is UixRuntime runtime)
        {
            try
            {
                if (UixSlotStyles.VanillaSlotTintDoubles(runtime.Theme, hex) is { } tint)
                {
                    return tint;
                }
            }
            catch (Exception ex)
            {
                LegacyRestyle.Fail(Name, ex);
            }
        }
        return ColorUtil.Hex2Doubles(hex);
    }

    /// <summary>Deletes a vanilla slot grid's cached background textures so the next compose / render re-bakes them.</summary>
    public static void InvalidateTints(GuiElementItemSlotGridBase grid)
    {
        if (TextureCacheRef is null || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        Dictionary<string, int> cache = TextureCacheRef(grid);
        foreach (int id in cache.Values)
        {
            if (id != 0)
            {
                host.Api.Render.GLDeleteTexture(id);
            }
        }
        cache.Clear();
    }

    private static AccessTools.FieldRef<GuiElementItemSlotGridBase, Dictionary<string, int>>? TryCacheRef()
    {
        try
        {
            return AccessTools.Field(typeof(GuiElementItemSlotGridBase), "slotTextureIdsByBgIconAndColor") is null
                ? null
                : AccessTools.FieldRefAccess<GuiElementItemSlotGridBase, Dictionary<string, int>>("slotTextureIdsByBgIconAndColor");
        }
        catch
        {
            return null;
        }
    }
}
