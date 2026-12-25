using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B) of vanilla switches (<c>AddSwitch</c>, <see cref="GuiElementSwitch"/>): vanilla's bounds are a fixed
/// square (size 30, padding 4) and its hit area stays as is, so a compact BetterUIX switch
/// (<see cref="UixLegacySwitchLayout"/>, <see cref="UixLegacyStyles.SwitchTrack"/> / <see cref="UixLegacyStyles.SwitchThumb"/>)
/// is drawn centred inside the square: the <c>ComposeElements</c> PREFIX keeps only <c>Bounds.CalcWorldBounds()</c> (no baked
/// box, no "on" texture), the <c>RenderInteractiveElements</c> PREFIX draws track + thumb with the on state animated (starts
/// at the current value, no slide when a dialog opens), hover emphasis and the disabled fade. Toggle input, sound and handler
/// stay vanilla. Gated on <see cref="UixVanillaUiConfig.RestyleSwitches"/>, a running runtime and an element that still draws
/// like vanilla.
/// </summary>
internal static class LegacySwitchPatch
{
    public const string Name = "global switch restyle";

    private static readonly ConditionalWeakTable<GuiElementSwitch, SwitchMotion> Motions = new();

    /// <summary>Switches drawn as large as their box (<see cref="SetLarge"/>).</summary>
    private static readonly ConditionalWeakTable<GuiElementSwitch, object> Large = new();

    private static readonly Type[] VanillaTypes = { typeof(GuiElementSwitch) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementSwitch.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
        (nameof(GuiElementSwitch.RenderInteractiveElements), new[] { typeof(float) }),
    };

    /// <summary>Per-switch animation state.</summary>
    private sealed class SwitchMotion
    {
        public AnimatedValue<float> Progress { get; } = AnimatedValue.Float(0f);

        public AnimatedValue<float> Hover { get; } = AnimatedValue.Float(0f);

        public bool Started { get; set; }
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type type = typeof(GuiElementSwitch);
        MethodInfo? compose = AccessTools.DeclaredMethod(type, nameof(GuiElementSwitch.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) });
        MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementSwitch.RenderInteractiveElements), new[] { typeof(float) });
        if (compose is null || render is null)
        {
            logger.Warning("[BetterUIX] {0}: a GuiElementSwitch draw method was not found; keeping vanilla switches.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(compose, prefix: new HarmonyMethod(typeof(LegacySwitchPatch), nameof(ComposePrefix)));
            patched.Add(compose);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(LegacySwitchPatch), nameof(RenderPrefix)));
            patched.Add(render);
        }
        catch
        {
            // Only this class's prefixes: the Mods screen's shared switch patches on ComposeElements (same id) stay (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacySwitchPatch));
            throw;
        }
        return patched;
    }

    private static UixRuntime? Active(GuiElementSwitch sw)
        => LegacyRestyle.Runtime(Name, c => c.RestyleSwitches) is { } runtime
            && LegacyRestyle.DrawsLikeVanilla(sw.GetType(), VanillaTypes, DrawMethods)
                ? runtime
                : null;

    public static bool ComposePrefix(GuiElementSwitch __instance)
    {
        if (Active(__instance) is null)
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

    public static bool RenderPrefix(GuiElementSwitch __instance, float __0, double ___unscaledPadding)
    {
        if (Active(__instance) is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            UixTheme theme = runtime.Theme;
            UixMotion motion = theme.Motion;
            System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
            ElementBounds b = __instance.Bounds;
            bool enabled = __instance.Enabled;
            SwitchMotion m = Motions.GetValue(__instance, _ => new SwitchMotion());
            float target = __instance.On ? 1f : 0f;
            if (!m.Started)
            {
                m.Progress.SnapTo(target);
                m.Started = true;
            }
            m.Progress.AnimateTo(target, motion.Seconds(UixDuration.Normal), easing);
            m.Progress.Update(__0);
            IInputAPI input = host.Api.Input;
            m.Hover.AnimateTo(enabled && b.PointInside(input.MouseX, input.MouseY) ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
            m.Hover.Update(__0);
            float p = Math.Clamp(m.Progress.Value, 0f, 1f);
            float h = Math.Clamp(m.Hover.Value, 0f, 1f);

            float x = (float)(b.renderX + b.absPaddingX);
            float y = (float)(b.renderY + b.absPaddingY);
            float size = (float)Math.Min(b.InnerWidth, b.InnerHeight);
            UixLegacySwitchGeometry g = UixLegacySwitchLayout.Compute(x, y, size,
                Large.TryGetValue(__instance, out _) ? 0f : (float)GuiElement.scaled(___unscaledPadding));
            if (g.Unit <= 0f)
            {
                return false;
            }
            const float z = 50f;
            runtime.Shapes.Draw(UixLegacyStyles.SwitchTrack(theme, p, h, enabled).ToShapeStyle(g.Track, theme, g.Unit), z);
            runtime.Shapes.Draw(UixLegacyStyles.SwitchThumb(theme, p, enabled).ToShapeStyle(UixLegacySwitchLayout.Thumb(g, p), theme, g.Unit), z);
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    /// <summary>Draws <paramref name="sw"/> as large as its box, without vanilla's padding around it: for windows BetterUIX knows. <paramref name="large"/> false takes that back.</summary>
    public static void SetLarge(GuiElementSwitch sw, bool large = true)
    {
        if (large)
        {
            Large.AddOrUpdate(sw, sw);
        }
        else
        {
            Large.Remove(sw);
        }
    }

    /// <summary>Forgets the per-switch state (host disposal).</summary>
    public static void Reset()
    {
        Motions.Clear();
        Large.Clear();
    }
}
