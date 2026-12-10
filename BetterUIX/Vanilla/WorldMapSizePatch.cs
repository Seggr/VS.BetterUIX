using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Vanilla;

/// <summary>
/// Keeps the world map dialog on screen. Root cause: vanilla <c>GuiDialogWorldMap.ComposeDialog(EnumDialogType)</c>
/// (private, re-run on every open, window resize and GUI-scale change) always composes a <c>mapWidth</c> x
/// <c>mapHeight</c> map (1200 x 800 unless changed with <c>/map worldmapsize</c>) plus 34 px of chrome, in unscaled
/// pixels, so above GUI scale ~1.27 at 1080p the dialog is taller than the screen. (The BetterUIX frame itself adds no
/// height: card, title bar and well use vanilla's bounds; only the card's shadow reaches outside them.)
/// <para>
/// A Harmony prefix on that method (dialog mode only, BetterUIX frame active) swaps in the size from
/// <see cref="UixWorldMapSizing.FitMapSize"/> for the duration of the compose; a finalizer restores the user's
/// values (so <c>/map worldmapsize</c> still reports and keeps them). Any exception → vanilla size (logged once).
/// </para>
/// <para>
/// Vanilla also puts a 1 x 350 spacer right of the map into the FitToChildren background (a minimum height, room for
/// its layer tabs, which the BetterUIX sidebar replaces), so a fitted map below 350 would still give a 384 px dialog.
/// A transpiler swaps that <c>350.0</c> for <see cref="ComposeSpacerHeight"/>: <see cref="UixWorldMapSizing.SpacerHeight"/>
/// of the fitted map while BetterUIX sizes the compose, 350 otherwise (HUD / frame off). If the constant is not found
/// exactly once, only the transpiler is skipped (logged).
/// </para>
/// </summary>
internal static class WorldMapSizePatch
{
    public const string Name = "world map size";

    private static bool loggedFailure;

    private static readonly MethodInfo WithFixedSize = AccessTools.DeclaredMethod(typeof(ElementBounds), nameof(ElementBounds.WithFixedSize),
        new[] { typeof(double), typeof(double) });

    private static readonly MethodInfo SpacerHeightMethod = AccessTools.DeclaredMethod(typeof(WorldMapSizePatch), nameof(ComposeSpacerHeight));

    /// <summary>
    /// Spacer height used by the running compose (read by the transpiled <c>WithFixedSize(1, 350)</c>): vanilla's 350
    /// unless the prefix decided BetterUIX sizes this compose. Main thread only; reset by the finalizer.
    /// </summary>
    private static double composeSpacerHeight = UixWorldMapSizing.VanillaSpacerHeight;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? compose = AccessTools.DeclaredMethod(typeof(GuiDialogWorldMap), "ComposeDialog", new[] { typeof(EnumDialogType) });
        if (compose is null || AccessTools.Field(typeof(GuiDialogWorldMap), "mapWidth") is null
            || AccessTools.Field(typeof(GuiDialogWorldMap), "mapHeight") is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiDialogWorldMap.ComposeDialog / mapWidth / mapHeight not found; keeping the vanilla map size.", Name);
            return null;
        }
        int spacers = WithFixedSize is null || SpacerHeightMethod is null ? 0
            : SpacerHeightIndices(PatchProcessor.GetOriginalInstructions(compose)).Count;
        HarmonyMethod? transpiler = null;
        if (spacers == 1)
        {
            transpiler = new HarmonyMethod(typeof(WorldMapSizePatch), nameof(Transpiler));
        }
        else
        {
            // Map still fitted; a fitted height below 350 then leaves the dialog 384 px tall (DialogSize with the vanilla
            // spacer) and the title-bar clamp keeps it reachable.
            logger.Warning("[BetterUIX] {0}: expected one WithFixedSize(1, 350) spacer in GuiDialogWorldMap.ComposeDialog, found {1}; "
                + "keeping the vanilla spacer (small screens may overflow).", Name, spacers);
        }
        // ComposeDialog runs on every open: the world map feature's yield mode is re-evaluated in its prefix (Applies).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceWorldMapFrame, UixTargetRole.Other, compose);
        harmony.Patch(compose,
            prefix: new HarmonyMethod(typeof(WorldMapSizePatch), nameof(Prefix)),
            transpiler: transpiler,
            finalizer: new HarmonyMethod(typeof(WorldMapSizePatch), nameof(Finalizer)));
        return compose;
    }

    /// <summary>Dialog-mode compose gate; re-evaluates the world map feature's yield mode (once per open / resize).</summary>
    private static bool Applies()
        => UixRuntime.Current is not null && VanillaUiHost.Current is { Config.ReplaceWorldMapFrame: true }
            && !VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceWorldMapFrame);

    /// <summary>The <c>350.0</c> pushed right before vanilla's spacer <c>WithFixedSize(1, 350)</c> call.</summary>
    private static bool IsSpacerHeight(CodeInstruction instruction)
        => instruction.opcode == OpCodes.Ldc_R8 && instruction.operand is double d && d == UixWorldMapSizing.VanillaSpacerHeight;

    private static bool IsWithFixedSizeCall(CodeInstruction instruction)
        => (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt)
            && instruction.operand is MethodInfo method && method == WithFixedSize;

    /// <summary>Indices of <c>ldc.r8 350</c> directly followed by an <c>ElementBounds.WithFixedSize</c> call.</summary>
    private static List<int> SpacerHeightIndices(IList<CodeInstruction> list)
    {
        var found = new List<int>();
        for (int i = 0; i + 1 < list.Count; i++)
        {
            if (IsSpacerHeight(list[i]) && IsWithFixedSizeCall(list[i + 1]))
            {
                found.Add(i);
            }
        }
        return found;
    }

    /// <summary>
    /// Replaces the spacer height constant (exactly one <c>ldc.r8 350</c> directly followed by
    /// <c>ElementBounds.WithFixedSize</c>) with <see cref="ComposeSpacerHeight"/>; returns the IL unchanged otherwise.
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = new List<CodeInstruction>(instructions);
        List<int> found = SpacerHeightIndices(list);
        if (found.Count != 1)
        {
            return list;
        }
        int index = found[0];
        var call = new CodeInstruction(OpCodes.Call, SpacerHeightMethod);
        call.labels.AddRange(list[index].labels);
        call.blocks.AddRange(list[index].blocks);
        list[index] = call;
        return list;
    }

    /// <summary>Spacer height for the running compose (called from the transpiled IL).</summary>
    public static double ComposeSpacerHeight() => composeSpacerHeight;

    public static void Prefix(EnumDialogType __0, ref int ___mapWidth, ref int ___mapHeight, out UixMapSize? __state)
    {
        __state = null;
        composeSpacerHeight = UixWorldMapSizing.VanillaSpacerHeight;
        if (__0 != EnumDialogType.Dialog || !Applies() || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        try
        {
            IRenderAPI render = host.Api.Render;
            UixMapSize fit = UixWorldMapSizing.FitMapSize(___mapWidth, ___mapHeight, render.FrameWidth, render.FrameHeight, UixPixel.SafeScale(RuntimeEnv.GUIScale));
            composeSpacerHeight = UixWorldMapSizing.SpacerHeight(fit.Height);
            if (fit.Width == ___mapWidth && fit.Height == ___mapHeight)
            {
                return;
            }
            __state = new UixMapSize(___mapWidth, ___mapHeight);
            ___mapWidth = fit.Width;
            ___mapHeight = fit.Height;
        }
        catch (Exception ex)
        {
            composeSpacerHeight = UixWorldMapSizing.VanillaSpacerHeight;
            LogFailure(ex);
        }
    }

    /// <summary>Restores the user's map size and the vanilla spacer height (also when the compose threw).</summary>
    public static void Finalizer(ref int ___mapWidth, ref int ___mapHeight, UixMapSize? __state)
    {
        composeSpacerHeight = UixWorldMapSizing.VanillaSpacerHeight;
        if (__state is { } user)
        {
            ___mapWidth = user.Width;
            ___mapHeight = user.Height;
        }
    }

    private static void LogFailure(Exception ex)
    {
        if (loggedFailure)
        {
            return;
        }
        loggedFailure = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] Fitting the world map to the screen failed; using the vanilla size: {0}", ex);
    }

    public static void Reset() => loggedFailure = false;
}
