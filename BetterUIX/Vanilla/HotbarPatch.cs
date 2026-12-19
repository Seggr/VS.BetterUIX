using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Replaces the look of the hotbar HUD while keeping vanilla <c>HudHotbar</c> loaded, open and in charge of all input
/// (wheel, number keys, offhand swap, slot clicks / drags, hover triggers) and of everything it draws itself (temporal
/// gear, tool-mode icon, skill item). <c>HudHotbar.OnRenderGUI</c> renders its composers through exactly one
/// <c>call HudElement::OnRenderGUI(float32)</c>; a transpiler swaps that call for <see cref="RenderComposers"/>, which
/// renders every composer of the dialog except <c>"hotbar"</c> (held-item interaction help keeps rendering) and draws
/// <see cref="UixHotbarHud"/> in its place, aligned to the vanilla slot grids so their invisible hit areas match.
/// <para>
/// The hidden composer still gets its per-frame work: <c>PostRender</c> (dirty slots, durability overlays, resize
/// recompose) runs in <c>OnFinalizeFrame</c>, mouse handling in the mouse events; only <c>Render</c>'s pending
/// "recompose on render" flag (GUI scale change) is consumed here. Anything off (replacement disabled, no BetterUIX
/// runtime, overlay failed) renders exactly like vanilla through a non-virtual call of the original base method.
/// </para>
/// </summary>
internal static class HotbarPatch
{
    public const string Name = "hotbar";
    public const string HudHotbarTypeName = "Vintagestory.Client.NoObf.HudHotbar";
    public const string HotbarComposerKey = "hotbar";

    private static readonly MethodInfo? BaseRender = AccessTools.DeclaredMethod(typeof(HudElement), nameof(HudElement.OnRenderGUI),
        new[] { typeof(float) });

    private static readonly MethodInfo? Replacement = AccessTools.Method(typeof(HotbarPatch), nameof(RenderComposers));

    private static readonly FieldInfo? RecomposeOnRenderField = AccessTools.Field(typeof(GuiComposer), "recomposeOnRender");

    private static Action<HudElement, float>? vanillaRender;
    private static UixHotbarHud? hud;
    private static bool overlayFailed;
    private static bool loggedRecomposeFailure;

    /// <summary>The first enabled mod from <paramref name="modIds"/>, or null when none is enabled.</summary>
    public static string? FindIncompatibleMod(ICoreClientAPI api, IReadOnlyList<string>? modIds)
    {
        if (modIds is null)
        {
            return null;
        }
        foreach (string id in modIds)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }
            try
            {
                if (api.ModLoader.IsModEnabled(id))
                {
                    return id;
                }
            }
            catch (Exception)
            {
                // A lookup failure means "not known as enabled".
            }
        }
        return null;
    }

    /// <summary>
    /// Patches <c>HudHotbar.OnRenderGUI</c> when its IL contains exactly one call of <c>HudElement.OnRenderGUI</c>;
    /// otherwise logs why and returns null without patching.
    /// </summary>
    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        Type? hudType = AccessTools.TypeByName(HudHotbarTypeName);
        MethodInfo? target = hudType is null ? null
            : AccessTools.DeclaredMethod(hudType, nameof(HudElement.OnRenderGUI), new[] { typeof(float) });
        if (target is null || BaseRender is null || Replacement is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.OnRenderGUI or HudElement.OnRenderGUI was not found; keeping the vanilla hotbar.",
                Name, HudHotbarTypeName);
            return null;
        }
        int matches = 0;
        foreach (CodeInstruction instruction in PatchProcessor.GetOriginalInstructions(target))
        {
            if (IsBaseRenderCall(instruction))
            {
                matches++;
            }
        }
        if (matches != 1)
        {
            logger.Warning("[BetterUIX] {0}: expected one 'base.OnRenderGUI(dt)' call in HudHotbar.OnRenderGUI, found {1}; "
                + "keeping the vanilla hotbar.", Name, matches);
            return null;
        }
        // The vanilla path must call HudElement.OnRenderGUI non-virtually (a virtual call would re-enter HudHotbar).
        vanillaRender = AccessTools.MethodDelegate<Action<HudElement, float>>(BaseRender, null, false, null);
        if (RecomposeOnRenderField is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiComposer.recomposeOnRender not found; after a GUI scale change the hidden vanilla "
                + "hotbar may keep its old slot positions until the window is resized.", Name);
        }
        // Transpiled IL cannot be taken back at runtime: RenderComposers is the gate (vanilla's render while the feature yields).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceHotbar, UixTargetRole.Render, target);
        harmony.Patch(target, transpiler: new HarmonyMethod(typeof(HotbarPatch), nameof(Transpiler)));
        return target;
    }

    private static bool IsBaseRenderCall(CodeInstruction instruction)
        => instruction.opcode == OpCodes.Call && instruction.operand is MethodInfo method && method == BaseRender;

    /// <summary>
    /// Swaps the single base render call for <see cref="RenderComposers"/> (same stack: this, deltaTime); returns the IL
    /// unchanged when it is not exactly one (<see cref="Apply"/> already checked, this is defence in depth).
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var list = new List<CodeInstruction>(instructions);
        int index = list.FindIndex(IsBaseRenderCall);
        if (index < 0 || list.FindIndex(index + 1, IsBaseRenderCall) >= 0 || Replacement is null)
        {
            // Another transpiler changed the IL since Apply's check: the patch is in place but does nothing.
            VanillaUiHost.MarkCompatNoOp(UixCompatFeatures.ReplaceHotbar, "IL did not match (one 'base.OnRenderGUI(dt)' call expected)");
            return list;
        }
        // Keep the instruction object so its labels and exception blocks stay attached.
        list[index].opcode = OpCodes.Call;
        list[index].operand = Replacement;
        return list;
    }

    /// <summary>
    /// Called by the patched <c>HudHotbar.OnRenderGUI</c> instead of <c>base.OnRenderGUI(deltaTime)</c>. Cinematic HUD fade: the composers
    /// (BetterUIX or vanilla hotbar, held-item help) draw under a model-view translate down by
    /// <see cref="CinematicHudFadePatch.HotbarComposerSlide"/> (0 = none); the gear, tool-mode icon and skill item vanilla draws outside this
    /// call are not translated here.
    /// </summary>
    public static void RenderComposers(HudElement self, float deltaTime)
    {
        float slide = CinematicHudFadePatch.HotbarComposerSlide();
        // TODO-0468: vanilla just positioned the held-item help; lift it above the moved block info panel when they would overlap.
        BlockInfoHudPatch.Placement.KeepHeldHelpClear(self, slide);
        IRenderAPI? slideRender = slide > 0f ? UixRuntime.Current?.Api.Render ?? VanillaUiHost.Current?.Api.Render : null;
        if (slideRender is null)
        {
            RenderComposersCore(self, deltaTime);
            return;
        }
        slideRender.GlPushMatrix();
        try
        {
            slideRender.GlTranslate(0f, slide, 0f);
            RenderComposersCore(self, deltaTime);
        }
        finally
        {
            slideRender.GlPopMatrix();
        }
    }

    private static void RenderComposersCore(HudElement self, float deltaTime)
    {
        UixRuntime? runtime = UixRuntime.Current;
        if (overlayFailed || runtime is null || VanillaUiHost.Current is not { Config.ReplaceHotbar: true }
            || VanillaUiHost.ShouldYield(UixCompatFeatures.ReplaceHotbar))
        {
            RenderVanilla(self, deltaTime);
            return;
        }

        // HudElement.OnRenderGUI + GuiDialog.OnRenderGUI, skipping the "hotbar" composer's own drawing.
        IRenderAPI render = runtime.Api.Render;
        render.GlPushMatrix();
        try
        {
            render.GlTranslate(0f, 0f, -150f);
            foreach (KeyValuePair<string, GuiComposer> pair in self.Composers)
            {
                GuiComposer composer = pair.Value;
                if (composer is null)
                {
                    continue;
                }
                if (string.Equals(pair.Key, HotbarComposerKey, StringComparison.Ordinal))
                {
                    RenderHotbar(runtime, self, composer, deltaTime);
                }
                else
                {
                    composer.Render(deltaTime);
                }
                self.MouseOverCursor = composer.MouseOverCursor;
            }
        }
        finally
        {
            render.GlPopMatrix();
        }
    }

    private static void RenderHotbar(UixRuntime runtime, HudElement self, GuiComposer composer, float deltaTime)
    {
        if (!composer.Enabled)
        {
            return;
        }
        ConsumeRecompose(composer);
        bool drawn = false;
        if (!overlayFailed)
        {
            try
            {
                hud ??= new UixHotbarHud(runtime.Api);
                // Cinematic HUD fade: the hotbar's alpha while HudHotbar renders (1 when the fade is off).
                drawn = hud.Render(self, composer, deltaTime, CinematicHudFadePatch.RenderAlpha, CinematicHudFadePatch.HotbarSlidePixels > 0f);
            }
            catch (Exception ex)
            {
                overlayFailed = true;
                Logger(runtime).Error("[BetterUIX] The BetterUIX hotbar failed and is disabled for this session; "
                    + "using the vanilla hotbar: {0}", ex);
                DisposeHud();
            }
        }
        if (!drawn)
        {
            composer.Render(deltaTime);
        }
    }

    /// <summary>What <c>GuiComposer.Render</c> does first: apply a pending "recompose on render" (e.g. GUI scale change).</summary>
    private static void ConsumeRecompose(GuiComposer composer)
    {
        if (RecomposeOnRenderField is null)
        {
            return;
        }
        try
        {
            if (RecomposeOnRenderField.GetValue(composer) is true)
            {
                composer.ReCompose();
                RecomposeOnRenderField.SetValue(composer, false);
            }
        }
        catch (Exception ex)
        {
            if (!loggedRecomposeFailure)
            {
                loggedRecomposeFailure = true;
                composer.Api.Logger.Warning("[BetterUIX] Could not recompose the vanilla hotbar: {0}", ex.Message);
            }
        }
    }

    private static void RenderVanilla(HudElement self, float deltaTime)
    {
        if (vanillaRender is not null)
        {
            vanillaRender(self, deltaTime);
            return;
        }
        // Not patched through Apply (should not happen): equivalent of HudElement.OnRenderGUI.
        IRenderAPI? render = UixRuntime.Current?.Api.Render ?? VanillaUiHost.Current?.Api.Render;
        if (render is null)
        {
            return;
        }
        render.GlPushMatrix();
        try
        {
            render.GlTranslate(0f, 0f, -150f);
            foreach (KeyValuePair<string, GuiComposer> pair in self.Composers)
            {
                pair.Value?.Render(deltaTime);
                self.MouseOverCursor = pair.Value?.MouseOverCursor;
            }
        }
        finally
        {
            render.GlPopMatrix();
        }
    }

    private static ILogger Logger(UixRuntime runtime) => VanillaUiHost.Current?.Logger ?? runtime.Api.Logger;

    private static void DisposeHud()
    {
        try
        {
            hud?.Dispose();
        }
        catch (Exception)
        {
            // Best effort: the overlay is being dropped anyway.
        }
        hud = null;
    }

    /// <summary>Drops the overlay and the session state (session end / host disposal).</summary>
    public static void Reset()
    {
        DisposeHud();
        overlayFailed = false;
        loggedRecomposeFailure = false;
    }
}
