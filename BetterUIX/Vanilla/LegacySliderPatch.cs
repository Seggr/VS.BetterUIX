using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B, TODO-0127) of vanilla sliders (<c>AddSlider</c>, <see cref="GuiElementSlider"/>) in every unconverted vanilla or
/// mod window, drawn exactly like <see cref="UixSliderControl"/> (<see cref="UixSliderControl.DrawThemed"/>: slider.track, slider.alarm,
/// slider.fill, slider thumb, slider.value bubble and resting text). The <c>ComposeElements</c> PREFIX hands vanilla a 1 x 1 scratch surface
/// instead of the static one, so vanilla still sets its handle size and padding and builds its textures (fallback) but bakes no embossed
/// well; the <c>RenderInteractiveElements</c> PREFIX draws the themed slider at render time (theme changes apply at once) at vanilla's
/// depth 50, the value bubble in the popup band. Values, drag, wheel, keys, handler, skip values and hit area stay vanilla's. A
/// <c>Dispose</c> POSTFIX frees the text textures. Skipped (vanilla drawing) without a runtime, with
/// <see cref="UixVanillaUiConfig.RestyleSliders"/> off and for subclasses that override a draw method (<see cref="UixSliderControl"/>
/// draws itself).
/// </summary>
internal static class LegacySliderPatch
{
    public const string Name = "global slider restyle";

    private static readonly ConditionalWeakTable<GuiElementSlider, UixSliderTexts> Texts = new();

    /// <summary>Sliders with a bar as high as the element (<see cref="SetTall"/>).</summary>
    private static readonly ConditionalWeakTable<GuiElementSlider, object> Tall = new();

    private static readonly ConcurrentDictionary<Type, bool> VanillaDrawing = new();

    private static readonly Type[] VanillaTypes = { typeof(GuiElementSlider) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementSlider.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
        (nameof(GuiElementSlider.RenderInteractiveElements), new[] { typeof(float) }),
    };

    private static readonly string[] Fields =
    {
        "minValue", "maxValue", "alarmValue", "unit", "mouseDownOnSlider", "mouseOnSlider", "padding", "handleWidth",
    };

    /// <summary>The throwaway static surface vanilla's compose draws its embossed well into (main thread only, reused).</summary>
    private static ImageSurface? scratch;
    private static Context? scratchContext;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type type = typeof(GuiElementSlider);
        MethodInfo? compose = AccessTools.DeclaredMethod(type, nameof(GuiElementSlider.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) });
        MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementSlider.RenderInteractiveElements), new[] { typeof(float) });
        MethodInfo? dispose = AccessTools.DeclaredMethod(type, nameof(GuiElementSlider.Dispose), Type.EmptyTypes);
        if (compose is null || render is null || dispose is null || Fields.Any(f => AccessTools.Field(type, f) is null))
        {
            logger.Warning("[BetterUIX] {0}: GuiElementSlider does not look like 1.22.7; keeping vanilla sliders.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(compose, prefix: new HarmonyMethod(typeof(LegacySliderPatch), nameof(ComposePrefix)));
            patched.Add(compose);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(LegacySliderPatch), nameof(RenderPrefix)));
            patched.Add(render);
            harmony.Patch(dispose, postfix: new HarmonyMethod(typeof(LegacySliderPatch), nameof(DisposePostfix)));
            patched.Add(dispose);
        }
        catch
        {
            // Only this class's patches (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacySliderPatch));
            throw;
        }
        return patched;
    }

    /// <summary>
    /// The runtime when this slider is drawn themed; null for sliders BetterMods' Mods screen paints itself (marked by
    /// <see cref="ModsScreenState"/>: its look takes precedence, like <see cref="LegacyTextButtonPatch"/>), subclasses with their own drawing,
    /// the switch off or the patch failed.
    /// </summary>
    private static UixRuntime? Active(GuiElementSlider slider)
    {
        if (ModsScreenState.IsMarked(slider) || LegacyRestyle.Runtime(Name, c => c.RestyleSliders) is not { } runtime)
        {
            return null;
        }
        bool vanilla = VanillaDrawing.GetOrAdd(slider.GetType(), static t => LegacyRestyle.DrawsLikeVanilla(t, VanillaTypes, DrawMethods));
        return vanilla ? runtime : null;
    }

    /// <summary>
    /// Vanilla's compose runs on (it sets handleWidth / padding and builds its textures) but into the scratch surface, so no embossed well is
    /// baked. Only a slider composed here is drawn themed (one composed before the restyle applied keeps its baked well and vanilla's look).
    /// A slider that is not drawn themed (marked by the Mods screen after its first compose, switch off, failed) forgets its state here, so
    /// the render prefix leaves it to vanilla's drawing with the well vanilla bakes in this compose.
    /// </summary>
    public static void ComposePrefix(GuiElementSlider __instance, ref Context __0, ref ImageSurface __1)
    {
        if (Active(__instance) is null || VanillaUiHost.Current is not { } host)
        {
            Forget(__instance);
            return;
        }
        try
        {
            if (scratch is null || scratchContext is null)
            {
                scratch = new ImageSurface(Format.Argb32, 1, 1);
                scratchContext = new Context(scratch);
            }
            Texts.GetValue(__instance, _ => new UixSliderTexts(host.Api)).Invalidate();
            __0 = scratchContext;
            __1 = scratch;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            Forget(__instance);
        }
    }

    public static bool RenderPrefix(GuiElementSlider __instance, int ___minValue, int ___maxValue, int ___alarmValue, string ___unit,
        bool ___mouseDownOnSlider, bool ___mouseOnSlider, double ___padding, double ___handleWidth)
    {
        if (!Texts.TryGetValue(__instance, out UixSliderTexts? texts) || Active(__instance) is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            var state = new UixVanillaSliderState(__instance.GetValue(), ___minValue, ___maxValue, ___alarmValue, ___unit, ___mouseDownOnSlider,
                ___mouseOnSlider, ___padding, ___handleWidth);
            if (Tall.TryGetValue(__instance, out _))
            {
                UixSliderControl.DrawThemedTall(runtime, host.Api, __instance, state, texts, UixZ.Base);
            }
            else
            {
                UixSliderControl.DrawThemed(runtime, host.Api, __instance, state, texts, UixZ.Base);
            }
            return false;
        }
        catch (Exception ex)
        {
            // Vanilla draws its handle and fill from here on (its textures exist; the well returns with the next recompose).
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    /// <summary>
    /// Draws <paramref name="slider"/> with a bar as high as the element and its value on it (<see cref="UixSliderControl.DrawThemedTall"/>):
    /// for windows BetterUIX knows. <paramref name="tall"/> false: the slim one again.
    /// </summary>
    public static void SetTall(GuiElementSlider slider, bool tall = true)
    {
        if (tall)
        {
            Tall.AddOrUpdate(slider, slider);
        }
        else
        {
            Tall.Remove(slider);
        }
    }

    /// <summary>Asks <see cref="LegacyRestyle.DrawsLikeVanilla"/> again for every type.</summary>
    internal static void ForgetTypes() => VanillaDrawing.Clear();

    public static void DisposePostfix(GuiElementSlider __instance) => Forget(__instance);

    private static void Forget(GuiElementSlider slider)
    {
        if (Texts.TryGetValue(slider, out UixSliderTexts? texts))
        {
            Texts.Remove(slider);
            texts.Dispose();
        }
    }

    /// <summary>Frees the text textures and the scratch surface and forgets the per-slider state (host disposal).</summary>
    public static void Reset()
    {
        foreach (KeyValuePair<GuiElementSlider, UixSliderTexts> entry in Texts.ToArray())
        {
            entry.Value.Dispose();
        }
        Texts.Clear();
        Tall.Clear();
        VanillaDrawing.Clear();
        scratchContext?.Dispose();
        scratchContext = null;
        scratch?.Dispose();
        scratch = null;
    }
}
