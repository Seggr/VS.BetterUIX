using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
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
/// Global restyle (tier B, TODO-0140) of the boss health bar name label (<c>Vintagestory.Client.NoObf.HudBosshealthBars</c>, key
/// <see cref="UixVanillaUiConfig.RestyleBossBarLabel"/>). Vanilla bakes the boss name as a <see cref="GuiElementStaticText"/>
/// (<c>CairoFont.WhiteSmallText</c>) into the <c>bosshealthbar</c> composer above the stat bar (the bar itself is
/// <see cref="LegacyStatbarPatch"/>'s). A POSTFIX on <c>ComposeGuis</c> gives that element the themed label font
/// (<see cref="UixBossBarLabelStyles"/>, class <c>bossbar.label</c>) and recomposes the composer once; a PREFIX on
/// <c>OnRenderGUI</c> re-applies it when the theme, the style registry or the GUI scale changed (the font is baked at compose
/// time). Element, key, text, bounds, timing and the stat bar stay vanilla. Exact type only; both patches or neither; any failure
/// logs once, puts vanilla's font back on that label and leaves every boss label vanilla from then on.
/// </summary>
internal static class BossBarLabelPatch
{
    public const string Name = "boss bar label restyle";

    /// <summary>Vanilla's composer key (<c>Composers["bosshealthbar"]</c>).</summary>
    private const string ComposerKey = "bosshealthbar";

    private static readonly ConditionalWeakTable<GuiDialog, LabelState> States = new();
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElementsRef;
    private static Type? hudType;
    private static bool failed;

    private sealed class LabelState
    {
        public GuiComposer? Composer;
        public GuiElementStaticText? Label;
        public UixTheme? Theme;
        public int Generation;
        public float Scale;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        hudType = AccessTools.TypeByName("Vintagestory.Client.NoObf.HudBosshealthBars");
        MethodInfo? compose = hudType is null ? null : AccessTools.DeclaredMethod(hudType, "ComposeGuis", Type.EmptyTypes);
        MethodInfo? render = hudType is null ? null : AccessTools.DeclaredMethod(hudType, "OnRenderGUI", new[] { typeof(float) });
        if (compose is null || render is null || AccessTools.Field(typeof(GuiComposer), "staticElements") is null)
        {
            logger.Warning("[BetterUIX] {0}: HudBosshealthBars.ComposeGuis / OnRenderGUI (or GuiComposer.staticElements) were not found; keeping the vanilla boss label.",
                Name);
            return null;
        }
        staticElementsRef = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(compose, postfix: new HarmonyMethod(typeof(BossBarLabelPatch), nameof(ComposePostfix)));
            patched.Add(compose);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(BossBarLabelPatch), nameof(RenderPrefix)));
            patched.Add(render);
        }
        catch
        {
            VanillaUiPatching.RollBack(harmony, patched, typeof(BossBarLabelPatch));
            throw;
        }
        return patched;
    }

    public static void ComposePostfix(GuiDialog __instance)
    {
        if (Active(__instance) is { } runtime)
        {
            Style(__instance, runtime.Theme);
        }
    }

    /// <summary>Per frame: a reference / value compare, restyles only after a theme, registry or scale change. Never skips vanilla.</summary>
    public static bool RenderPrefix(GuiDialog __instance)
    {
        if (Active(__instance) is { } runtime)
        {
            Style(__instance, runtime.Theme);
        }
        return true;
    }

    private static UixRuntime? Active(GuiDialog instance)
        => !failed && instance.GetType() == hudType && UixRuntime.Current is { } runtime
            && VanillaUiHost.Current is { Config.RestyleBossBarLabel: true } ? runtime : null;

    /// <summary>The themed label font at GUI scale <paramref name="scale"/> (also used by the showcase demo).</summary>
    public static CairoFont CreateFont(UixTheme theme, float scale)
    {
        UixBossBarLabelPaint paint = UixBossBarLabelStyles.Paint(theme, scale);
        // One line in vanilla's line box (like the discovery banner), so the name sits where vanilla's does.
        CairoFont font = UixFonts.Create(theme.Typography, paint.FontSize, paint.Weight, paint.TextColor).WithLineHeightMultiplier(1.0);
        return paint.StrokeWidth > 0f ? font.WithStroke(paint.StrokeColor.ToDoubles(), paint.StrokeWidth) : font;
    }

    /// <summary>Applies the themed font to the label of the HUD's current composer when anything it depends on changed.</summary>
    private static void Style(GuiDialog hud, UixTheme theme)
    {
        LabelState state = States.GetValue(hud, static _ => new LabelState());
        try
        {
            GuiComposer? composer = hud.Composers[ComposerKey];
            if (composer is null)
            {
                return;
            }
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            int generation = UixStyleRegistry.Generation;
            if (ReferenceEquals(state.Composer, composer) && ReferenceEquals(state.Theme, theme) && state.Generation == generation
                && state.Scale == scale)
            {
                return;
            }
            if (!ReferenceEquals(state.Composer, composer))
            {
                state.Composer = composer;
                state.Label = FindLabel(composer);
            }
            state.Theme = theme;
            state.Generation = generation;
            state.Scale = scale;
            if (state.Label is null)
            {
                // No health tree on the entity: vanilla composed no label (AddIf). Nothing to restyle.
                return;
            }
            state.Label.Font = CreateFont(theme, scale);
            composer.ReCompose();
        }
        catch (Exception ex)
        {
            failed = true;
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] The {0} failed; boss labels keep vanilla's look from now on: {1}", Name, ex);
            RestoreVanilla(state);
        }
    }

    /// <summary>The composer's boss name: its one static text of exactly the vanilla type.</summary>
    private static GuiElementStaticText? FindLabel(GuiComposer composer)
    {
        if (staticElementsRef is null)
        {
            return null;
        }
        foreach (GuiElement element in staticElementsRef(composer).Values)
        {
            if (element is GuiElementStaticText text && text.GetType() == typeof(GuiElementStaticText))
            {
                return text;
            }
        }
        return null;
    }

    /// <summary>Puts vanilla's font back on a label this patch restyled (best effort; the failure is already logged).</summary>
    private static void RestoreVanilla(LabelState state)
    {
        try
        {
            if (state.Label is { } label && state.Composer is { } composer)
            {
                label.Font = CairoFont.WhiteSmallText();
                composer.ReCompose();
            }
        }
        catch
        {
            // Cosmetic only; never break the HUD for it.
        }
    }

    /// <summary>Clears the session state (host disposal).</summary>
    public static void Reset()
    {
        States.Clear();
        staticElementsRef = null;
        hudType = null;
        failed = false;
    }
}
