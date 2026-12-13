using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Controls.Rendering;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B) of every vanilla scrollbar: <see cref="GuiElementScrollbar"/> and <see cref="GuiElementCompactScrollbar"/>
/// (the latter overrides all three draw methods without calling base, so each class is patched separately; it is the scrollbar
/// of every dropdown popup / list menu and the chat). PREFIXES on <c>ComposeElements</c> and <c>RecomposeHandle</c> keep only
/// vanilla's <c>Bounds.CalcWorldBounds()</c> (no baked track, no handle texture); the <c>RenderInteractiveElements</c> PREFIX
/// draws the themed pill track + thumb (<see cref="UixScrollbar.DrawThemed"/>, compact = thinner thumb) at vanilla's z
/// <c>200 + zOffset</c>, honouring the active scissor. Hover / drag widen the thumb (animation per instance, weak table).
/// Hit testing, wheel, keys and values stay vanilla. Skipped (vanilla drawing) without a runtime, with
/// <see cref="Controls.Vanilla.UixVanillaUiConfig.RestyleScrollbars"/> off, for <see cref="UixScrollbar"/> (draws itself) and
/// for subclasses that override any of the draw methods.
/// </summary>
internal static class LegacyScrollbarPatch
{
    public const string Name = "global scrollbar restyle";

    private static readonly ConditionalWeakTable<GuiElementScrollbar, AnimatedValue<float>> Hovers = new();

    private static readonly Type[] VanillaTypes = { typeof(GuiElementScrollbar), typeof(GuiElementCompactScrollbar) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementScrollbar.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
        (nameof(GuiElementScrollbar.RecomposeHandle), Type.EmptyTypes),
        (nameof(GuiElementScrollbar.RenderInteractiveElements), new[] { typeof(float) }),
    };

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        var targets = new List<(MethodInfo Method, string Prefix)>();
        foreach (Type type in VanillaTypes)
        {
            MethodInfo? compose = AccessTools.DeclaredMethod(type, nameof(GuiElementScrollbar.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) });
            MethodInfo? recompose = AccessTools.DeclaredMethod(type, nameof(GuiElementScrollbar.RecomposeHandle), Type.EmptyTypes);
            MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementScrollbar.RenderInteractiveElements), new[] { typeof(float) });
            if (compose is null || recompose is null || render is null)
            {
                logger.Warning("[BetterUIX] {0}: a draw method of {1} was not found; keeping vanilla scrollbars.", Name, type.Name);
                return null;
            }
            targets.Add((compose, nameof(ComposePrefix)));
            targets.Add((recompose, nameof(RecomposePrefix)));
            targets.Add((render, nameof(RenderPrefix)));
        }

        foreach ((MethodInfo method, string prefix) in targets)
        {
            VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleScrollbars,
                prefix == nameof(RenderPrefix) ? UixTargetRole.Render : UixTargetRole.Compose, method);
        }
        var patched = new List<MethodBase>();
        try
        {
            foreach ((MethodInfo method, string prefix) in targets)
            {
                harmony.Patch(method, prefix: VanillaCompat.LastPrefix(typeof(LegacyScrollbarPatch), prefix));
                patched.Add(method);
            }
        }
        catch
        {
            // All or nothing: a scrollbar without its baked handle but with vanilla's render would show nothing. Only this class's
            // prefixes: the Mods screen's shared prefixes on GuiElementScrollbar (same id) stay (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacyScrollbarPatch));
            throw;
        }
        return patched;
    }

    private static bool Applies(GuiElementScrollbar? scrollbar)
        => scrollbar is not null and not UixScrollbar
            && LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleScrollbars, c => c.RestyleScrollbars) is not null
            && LegacyRestyle.DrawsLikeVanilla(scrollbar.GetType(), VanillaTypes, DrawMethods);

    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiElementScrollbar __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(__instance))
        {
            return true;
        }
        try
        {
            __instance.Bounds.CalcWorldBounds();
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static bool RecomposePrefix(GuiElementScrollbar __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(__instance))
        {
            return true;
        }
        try
        {
            __instance.Bounds.CalcWorldBounds();
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static bool RenderPrefix(GuiElementScrollbar __instance, float __0, float ___currentHandlePosition, float ___currentHandleHeight,
        bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(__instance) || UixRuntime.Current is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            IInputAPI input = host.Api.Input;
            bool hot = __instance.mouseDownOnScrollbarHandle || __instance.Bounds.PointInside(input.MouseX, input.MouseY);
            AnimatedValue<float> hover = Hovers.GetValue(__instance, _ => AnimatedValue.Float(0f));
            float h = UixScrollbar.UpdateHover(hover, hot, runtime.Theme, __0);
            // Cinematic chat fade: the chat's scrollbar fades with the chat (1 outside the chat's render).
            float group = CinematicChatFadePatch.ChatRenderAlpha;
            float ambient = runtime.Shapes.AmbientOpacity;
            if (group < 1f)
            {
                runtime.Shapes.AmbientOpacity = ambient * Math.Max(0f, group);
            }
            try
            {
                UixScrollbar.DrawThemed(runtime, UixScrollbar.InnerRect(__instance.Bounds), ___currentHandlePosition, ___currentHandleHeight, h,
                    200f + __instance.zOffset, compact: __instance is GuiElementCompactScrollbar);
            }
            finally
            {
                runtime.Shapes.AmbientOpacity = ambient;
            }
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            // The handle texture was never baked: bake it now so vanilla's render below shows a handle.
            try
            {
                __instance.RecomposeHandle();
            }
            catch
            {
                // Nothing more to do; vanilla's render draws what it has.
            }
            return true;
        }
    }

    /// <summary>Forgets the per-scrollbar hover animations (host disposal).</summary>
    public static void Reset() => Hovers.Clear();
}
