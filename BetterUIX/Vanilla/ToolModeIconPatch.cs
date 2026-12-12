using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Moves the tool-mode icon next to the crosshair (<see cref="UixVanillaUiConfig.MoveToolModeIcon"/>, approved HUD layout mockup).
/// Vanilla <c>HudHotbar.OnRenderGUI</c> (1.22.7) draws it after the composers as
/// <c>if (currentToolModeTexture != null) { Render2DTexture(toolModeBgTexture, centre + scaled(200), scaled(8), 38 square);
/// Render2DTexture(currentToolModeTexture, ...) }</c>. A TRANSPILER passes the field read of that one null check through
/// <see cref="Gate"/> (<c>ldarg.0; call Gate(LoadedTexture, HudElement)</c> after the <c>ldfld</c>): while the move is active it draws
/// the icon at <see cref="UixHudPlacement.ToolModeIconRect"/> on the <c>hud.toolmode</c> box (<see cref="UixHudToolModeStyles"/>) and
/// returns null, so vanilla skips its two draws; otherwise (key off, yielded, no runtime, failure) it returns the texture and vanilla
/// draws as always. Skipped vanilla calls are two <c>IRenderAPI.Render2DTexture</c> calls only (no hookable vanilla methods). Coexists
/// with <see cref="HotbarPatch"/>'s transpiler on the same method (different IL).
/// </summary>
internal static class ToolModeIconPatch
{
    public const string Name = "tool-mode icon at the crosshair";

    /// <summary>z of the box (vanilla's icon draws at the default 50); the glyph one above.</summary>
    private const float BoxZ = 50f;

    private static readonly MethodInfo? GateMethod = AccessTools.DeclaredMethod(typeof(ToolModeIconPatch), nameof(Gate));

    private static FieldInfo? textureField;
    private static bool failed;
    private static UixTheme? visualTheme;
    private static int visualGeneration = -1;
    private static UixVisual visual;

    /// <summary>Whether the move is active now (key on, not yielded, not failed, runtime present).</summary>
    public static bool Active()
        => !failed && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.MoveToolModeIcon: true }
            && !VanillaUiHost.ShouldYield(UixCompatFeatures.MoveToolModeIcon);

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        Type? hudType = AccessTools.TypeByName(HotbarPatch.HudHotbarTypeName);
        MethodInfo? target = hudType is null ? null : AccessTools.DeclaredMethod(hudType, nameof(HudElement.OnRenderGUI), new[] { typeof(float) });
        textureField = hudType is null ? null : AccessTools.DeclaredField(hudType, "currentToolModeTexture");
        if (target is null || textureField is null || GateMethod is null)
        {
            logger.Warning("[BetterUIX] {0}: HudHotbar.OnRenderGUI or its currentToolModeTexture field was not found; keeping vanilla's tool-mode icon.",
                Name);
            return null;
        }
        int sites = CountSites(new List<CodeInstruction>(PatchProcessor.GetOriginalInstructions(target)));
        if (sites != 1)
        {
            logger.Warning("[BetterUIX] {0}: expected one 'currentToolModeTexture != null' check in HudHotbar.OnRenderGUI, found {1}; "
                + "keeping vanilla's tool-mode icon.", Name, sites);
            return null;
        }
        // Transpiled IL cannot be taken back at runtime: Gate is the gate (vanilla's icon while the feature yields).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.MoveToolModeIcon, UixTargetRole.Render, target);
        harmony.Patch(target, transpiler: new HarmonyMethod(typeof(ToolModeIconPatch), nameof(Transpiler)));
        return target;
    }

    /// <summary>
    /// After the one <c>ldfld currentToolModeTexture</c> that feeds a <c>brfalse</c>, inserts <c>ldarg.0; call Gate</c>. Returns the IL
    /// unchanged (reported as no-op) when that site is not found exactly once.
    /// </summary>
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var code = new List<CodeInstruction>(instructions);
        int at = -1;
        for (int i = 0; i < code.Count; i++)
        {
            if (IsSite(code, i))
            {
                if (at >= 0)
                {
                    at = -2;
                    break;
                }
                at = i;
            }
        }
        if (at < 0)
        {
            VanillaUiHost.MarkCompatNoOp(UixCompatFeatures.MoveToolModeIcon, "IL did not match (one 'currentToolModeTexture != null' check expected)");
            return code;
        }
        code.Insert(at + 1, new CodeInstruction(OpCodes.Ldarg_0));
        code.Insert(at + 2, new CodeInstruction(OpCodes.Call, GateMethod));
        return code;
    }

    private static int CountSites(List<CodeInstruction> code)
    {
        int count = 0;
        for (int i = 0; i < code.Count; i++)
        {
            if (IsSite(code, i))
            {
                count++;
            }
        }
        return count;
    }

    private static bool IsSite(List<CodeInstruction> code, int i)
        => textureField is not null && code[i].LoadsField(textureField) && i + 1 < code.Count
            && (code[i + 1].opcode == OpCodes.Brfalse || code[i + 1].opcode == OpCodes.Brfalse_S);

    /// <summary>
    /// Called by the patched <c>HudHotbar.OnRenderGUI</c> with the tool-mode texture: draws it at the crosshair and returns null (vanilla
    /// skips its own draw) while the move is active, else returns <paramref name="texture"/> unchanged. Never throws.
    /// </summary>
    public static LoadedTexture? Gate(LoadedTexture? texture, HudElement hud)
    {
        if (texture is not { TextureId: not 0 } || !Active() || UixRuntime.Current is not { } runtime)
        {
            return texture;
        }
        try
        {
            Draw(runtime, texture);
            return null;
        }
        catch (Exception ex)
        {
            failed = true;
            (VanillaUiHost.Current?.Logger ?? runtime.Api.Logger).Error(
                "[BetterUIX] {0} failed and is off for this session (vanilla's icon at the top again): {1}", Name, ex);
            return texture;
        }
    }

    private static void Draw(UixRuntime runtime, LoadedTexture texture)
    {
        ICoreClientAPI capi = runtime.Api;
        UixTheme theme = runtime.Theme;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixRect box = UixHudPlacement.ToolModeIconRect(capi.Render.FrameWidth / 2f, capi.Render.FrameHeight / 2f, scale);
        runtime.Shapes.Draw(Visual(theme).ToShapeStyle(box, theme, scale), BoxZ);
        UixRect glyph = UixHudPlacement.ToolModeGlyphRect(box, scale);
        capi.Render.Render2DTexture(texture.TextureId, glyph.X, glyph.Y, glyph.Width, glyph.Height, BoxZ + 1f);
    }

    /// <summary>The <c>hud.toolmode</c> visual, cached per theme and style registry generation (no per-frame resolve).</summary>
    private static UixVisual Visual(UixTheme theme)
    {
        int generation = UixStyleRegistry.Generation;
        if (!ReferenceEquals(theme, visualTheme) || generation != visualGeneration)
        {
            visual = UixHudToolModeStyles.Resolve(theme);
            visualTheme = theme;
            visualGeneration = generation;
        }
        return visual;
    }

    /// <summary>Session end: clears the failure flag and the cached visual.</summary>
    public static void Reset()
    {
        failed = false;
        visualTheme = null;
        visualGeneration = -1;
        visual = default;
    }
}
