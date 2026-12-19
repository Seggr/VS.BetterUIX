using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// HydrateOrDiedrate's nutrition-deficit bar as a strip of the satiety bar (TODO-0471, <see cref="UixVanillaUiConfig.RestyleHydrateOrDiedrateDeficitBar"/>;
/// a restyle of another mod's HUD element, not a workaround: the mod does nothing wrong). Registered only while HydrateOrDiedrate is
/// loaded (<see cref="ModCompat.IsActive"/>) and <see cref="UixVanillaUiConfig.RestyleStatbars"/> is on; found in and checked against
/// HydrateOrDiedrate <see cref="UixHydrateOrDiedrateDeficit.CheckedVersion"/> (<see cref="UixHydrateOrDiedrateDeficit"/>).
/// <list type="bullet">
/// <item>A PREFIX (Priority.Last) on HydrateOrDiedrate's <c>GuiElementCustomStatbar.RenderInteractiveElements</c> (exact type) reads the
/// element's value, range, direction, flash flag and hover texture every frame its HUD renders (<see cref="Sample"/>), and skips the
/// element's own drawing (the baked orange fill and ticks, and its hover value) once the strip has been drawn and while it can be (key on,
/// stat bar restyle running, the bar tall enough to split); otherwise the element draws itself as before.</item>
/// <item>The satiety bar of vanilla's <see cref="HudStatbar"/> (by reference: <c>HudStatbar.saturationbar</c>), drawn by
/// <see cref="LegacyStatbarPatch"/>, is split (<see cref="UixSatietySplitLayout"/>) and still drawn as ONE bar (one track and border, no
/// divider; <see cref="UixStatbarRenderer.DrawSplit"/>): satiety fills the bottom two thirds of its fill area, the deficit strip the top
/// third, always reserved while samples arrive (<see cref="LiveWindowMs"/>; empty track there without a deficit, so the bar never
/// jumps), filled with HydrateOrDiedrate's value semantics through the class <see cref="UixHydrateOrDiedrateDeficitStyles.ClassName"/>; the
/// satiety ticks run through both parts; one flash pulse (ring around the bar in the strip colour) per rise of the mod's
/// <c>CustomShouldFlash</c> (<see cref="UixDeficitFlash"/>). The nutrition bar (<see cref="NutritionBarPatch"/>) reads only the satiety
/// bar's unchanged bounds and sits under it, so the split does not move it. Hovering the strip (the bar's top down to the split) shows the
/// mod's own hover value texture instead of the satiety value. Drawn inside the satiety bar's render, so it fades and slides with the
/// vitals (<see cref="CinematicHudFadePatch"/>) and is hidden whenever that bar is.</item>
/// </list>
/// The skipping prefix bypasses the body's callees (<see cref="SkippedMethods"/>); other mods' hooks on them are logged once per owner and
/// session (<see cref="VanillaBypassedHooks"/>), checked at most every <see cref="RecheckMs"/> while the element is skipped. Without
/// HydrateOrDiedrate, with the key off, or with the stat bar restyle off or failed, nothing changes. An exception while drawing the strip
/// logs once (<see cref="LegacyRestyle.Fail"/> under <see cref="Name"/>): the satiety bar keeps its full height and the mod gets its own
/// drawing back for the session.
/// </summary>
internal static class HydrateOrDiedrateDeficitStrip
{
    public const string Name = "HydrateOrDiedrate deficit strip";

    /// <summary>How long a sample of the mod's element counts as current (ms): the satiety bar is split only while samples arrive.</summary>
    public const long LiveWindowMs = 1000;

    /// <summary>How often (ms, while the element is skipped) other mods' hooks on the skipped methods are re-checked.</summary>
    private const long RecheckMs = 5000;

    /// <summary>How often (ms) vanilla's stat bar HUD is searched for while it is not found.</summary>
    private const long SearchMs = 1000;

    private static readonly UixBypassedHookLog BypassLog = new();

    /// <summary>Showcase bars drawn split with a sample source (no HUD, no skipping).</summary>
    private static readonly ConditionalWeakTable<GuiElementStatbar, Adopted> AdoptedBars = new();

    private static Type? elementType;
    private static MethodBase? renderMethod;
    private static MethodBase? mouseOverMethod;
    private static AccessTools.FieldRef<HudStatbar, GuiElementStatbar>? satietyRef;
    private static HudStatbar? hud;
    private static long nextSearchMs;
    private static long nextHookCheckMs;
    private static bool applied;

    private static Sample latest;

    /// <summary>Whether the HUD strip was drawn (set by the satiety bar's draw, cleared when it could not split): the mod's element is skipped.</summary>
    private static bool stripShown;
    private static UixDeficitFlash hudFlash;

    /// <summary>One reading of HydrateOrDiedrate's deficit element (or a showcase sample).</summary>
    internal readonly record struct Sample(float Value, float Min, float Max, bool RightToLeft, bool ShouldFlash, bool ShowValueOnHover,
        LoadedTexture? ValueTexture, long Ms);

    private sealed class Adopted(Func<Sample> source)
    {
        public Func<Sample> Source { get; } = source;
        public UixDeficitFlash Flash;
    }

    /// <summary>
    /// Patches HydrateOrDiedrate's element render. Null (logged, nothing patched) when its type or a member the strip reads is missing (a
    /// HydrateOrDiedrate version other than <see cref="UixHydrateOrDiedrateDeficit.CheckedVersion"/> renamed it).
    /// </summary>
    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        Type? type = AccessTools.TypeByName(UixHydrateOrDiedrateDeficit.ElementTypeName);
        MethodInfo? render = type is null ? null
            : AccessTools.DeclaredMethod(type, nameof(GuiElement.RenderInteractiveElements), new[] { typeof(float) });
        FieldInfo? satiety = AccessTools.Field(typeof(HudStatbar), "saturationbar");
        string? missing = type is null ? UixHydrateOrDiedrateDeficit.ElementTypeName
            : render is null ? "GuiElementCustomStatbar.RenderInteractiveElements"
            : satiety is null || satiety.FieldType != typeof(GuiElementStatbar) ? "HudStatbar.saturationbar"
            : MissingField(type, UixHydrateOrDiedrateDeficit.ValueField, typeof(float))
              ?? MissingField(type, UixHydrateOrDiedrateDeficit.MinField, typeof(float))
              ?? MissingField(type, UixHydrateOrDiedrateDeficit.MaxField, typeof(float))
              ?? MissingField(type, UixHydrateOrDiedrateDeficit.RightToLeftField, typeof(bool))
              ?? MissingField(type, UixHydrateOrDiedrateDeficit.ShouldFlashField, typeof(bool))
              ?? MissingField(type, UixHydrateOrDiedrateDeficit.ShowValueOnHoverField, typeof(bool))
              ?? MissingField(type, UixHydrateOrDiedrateDeficit.ValueTextureField, typeof(LoadedTexture));
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found in {2} {3} (checked against {4}); HydrateOrDiedrate draws its own nutrition-deficit bar.",
                Name, missing, UixHydrateOrDiedrateDeficit.ModId, ModCompat.VersionOf(UixHydrateOrDiedrateDeficit.ModId) ?? "?",
                UixHydrateOrDiedrateDeficit.CheckedVersion);
            return null;
        }
        elementType = type;
        renderMethod = render;
        mouseOverMethod = AccessTools.DeclaredMethod(type!, UixHydrateOrDiedrateDeficit.MouseOverMethod, Type.EmptyTypes);
        satietyRef = AccessTools.FieldRefAccess<HudStatbar, GuiElementStatbar>(satiety!);
        harmony.Patch(render, prefix: VanillaCompat.LastPrefix(typeof(HydrateOrDiedrateDeficitStrip), nameof(RenderPrefix)));
        applied = true;
        logger.Notification("[BetterUIX] {0}: HydrateOrDiedrate {1}'s nutrition-deficit bar is drawn as a strip of the satiety bar.", Name,
            ModCompat.VersionOf(UixHydrateOrDiedrateDeficit.ModId) ?? "?");
        return render;
    }

    private static string? MissingField(Type type, string name, Type fieldType)
        => AccessTools.Field(type, name) is { } field && field.FieldType == fieldType ? null : type.Name + "." + name;

    /// <summary>
    /// HydrateOrDiedrate's element render: records the sample, then skips the element's own drawing while the strip is drawn (returns
    /// false), else lets it draw.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool RenderPrefix(object __instance, float ___customValue, float ___customMinValue, float ___customMaxValue,
        bool ___customRightToLeft, bool ___CustomShouldFlash, bool ___CustomShowValueOnHover, LoadedTexture ___customValueTexture,
        bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (__instance is null || __instance.GetType() != elementType)
        {
            return true; // a subclass draws itself
        }
        long now = Environment.TickCount64;
        latest = new Sample(___customValue, ___customMinValue, ___customMaxValue, ___customRightToLeft, ___CustomShouldFlash,
            ___CustomShowValueOnHover, ___customValueTexture, now);
        // Skipped once the strip was drawn and while it can still be drawn: kept across the cinematic fade's hidden phase (both HUDs then
        // render nothing), so the mod's baked texture (no partial alpha) cannot flash for a frame when the vitals come back.
        if (!stripShown || LegacyRestyle.Runtime(Name, c => c.RestyleHydrateOrDiedrateDeficitBar && c.RestyleStatbars) is null
            || LegacyRestyle.Runtime(LegacyStatbarPatch.Name, UixCompatFeatures.RestyleStatbars, c => c.RestyleStatbars) is null)
        {
            return true;
        }
        CheckHooksThrottled(now);
        return false;
    }

    /// <summary>
    /// For <see cref="LegacyStatbarPatch"/>: whether <paramref name="bar"/> is drawn split, with the deficit sample to draw. True for the
    /// HUD's satiety bar while the key is on and a sample of HydrateOrDiedrate's element is current, and for adopted showcase bars.
    /// </summary>
    public static bool TryGetSample(GuiElementStatbar bar, out Sample sample, out bool showcase)
    {
        showcase = false;
        if (AdoptedBars.TryGetValue(bar, out Adopted? adopted))
        {
            sample = adopted.Source();
            if (LegacyRestyle.Runtime(Name, _ => true) is null)
            {
                return false; // the strip failed this session: the showcase bar keeps its full height too
            }
            showcase = true;
            return true;
        }
        sample = latest;
        if (!applied || !IsCurrent(sample.Ms, Environment.TickCount64)
            || LegacyRestyle.Runtime(Name, c => c.RestyleHydrateOrDiedrateDeficitBar) is null)
        {
            return false;
        }
        return ReferenceEquals(bar, SatietyBar());
    }

    /// <summary>
    /// The strip's frame for <paramref name="sample"/> this frame (colour from its class, the flash pulse advanced by
    /// <paramref name="deltaTime"/>; drawn by <see cref="UixStatbarRenderer.DrawSplit"/> in the top part of the satiety bar's one track)
    /// and, for the HUD bar, marks the strip as drawn (HydrateOrDiedrate's element is then skipped). Its <c>Bar</c> is not used.
    /// </summary>
    public static UixStatbarFrame StripFrame(UixRuntime runtime, GuiElementStatbar bar, in Sample sample, bool showcase, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        UixColor color = UixStyleRegistry.TryGet(UixHydrateOrDiedrateDeficitStyles.ClassName, out UixVariant variant)
            ? UixHydrateOrDiedrateDeficitStyles.BarColor(variant.Resolve(theme))
            : UixHydrateOrDiedrateDeficitStyles.DefaultColor(theme);
        float flashAlpha;
        if (showcase && AdoptedBars.TryGetValue(bar, out Adopted? adopted))
        {
            adopted.Flash = UixDeficitFlash.Advance(adopted.Flash, sample.ShouldFlash, deltaTime);
            flashAlpha = adopted.Flash.Alpha;
        }
        else
        {
            hudFlash = UixDeficitFlash.Advance(hudFlash, sample.ShouldFlash, deltaTime);
            flashAlpha = hudFlash.Alpha;
            stripShown = true;
        }
        // HydrateOrDiedrate's value / (max - min) with the same 1 % cut (UixHydrateOrDiedrateDeficit.Fraction); no ghost, no future; the
        // ticks are the satiety bar's, through both parts (same max saturation, so they line up).
        return new UixStatbarFrame(default, sample.Value, sample.Min, sample.Max, null, 0f, null, 0f, sample.RightToLeft, color, flashAlpha);
    }

    /// <summary>The HUD satiety bar was not split this frame (too short at this GUI scale, or the strip failed): the mod draws its own bar again.</summary>
    public static void NotSplit(bool showcase)
    {
        if (!showcase)
        {
            stripShown = false;
        }
    }

    /// <summary>The mod's hover value texture of <paramref name="sample"/> when it shows one (null: none).</summary>
    public static LoadedTexture? HoverTexture(in Sample sample)
        => sample.ShowValueOnHover && sample.ValueTexture is { TextureId: > 0 } texture ? texture : null;

    /// <summary>Showcase: draws <paramref name="bar"/> (a satiety-coloured bar, not in a HUD) split with samples from <paramref name="source"/>.</summary>
    public static void Adopt(GuiElementStatbar bar, Func<Sample> source)
        => AdoptedBars.AddOrUpdate(bar, new Adopted(source ?? throw new ArgumentNullException(nameof(source))));

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        BypassLog.Reset();
        AdoptedBars.Clear();
        elementType = null;
        renderMethod = null;
        mouseOverMethod = null;
        satietyRef = null;
        hud = null;
        nextSearchMs = 0;
        nextHookCheckMs = 0;
        applied = false;
        latest = default;
        stripShown = false;
        hudFlash = default;
    }

    private static bool IsCurrent(long ms, long now) => ms != long.MinValue && ms != 0 && now - ms >= 0 && now - ms < LiveWindowMs;

    /// <summary>Vanilla's HUD satiety bar (null before vanilla's <see cref="HudStatbar"/> is loaded; searched at most every <see cref="SearchMs"/>).</summary>
    private static GuiElementStatbar? SatietyBar()
    {
        if (satietyRef is null)
        {
            return null;
        }
        if (hud is null)
        {
            long now = Environment.TickCount64;
            if (now < nextSearchMs || VanillaUiHost.Current is not { } host)
            {
                return null;
            }
            nextSearchMs = now + SearchMs;
            foreach (GuiDialog dialog in UixSafeApi.LoadedGuis(host.Api))
            {
                if (dialog.GetType() == typeof(HudStatbar))
                {
                    hud = (HudStatbar)dialog;
                    break;
                }
            }
            if (hud is null)
            {
                return null;
            }
        }
        return satietyRef(hud);
    }

    /// <summary>
    /// The CLAUDE.md replacing-prefix rule: at most every <see cref="RecheckMs"/> while the element is skipped, logs once per foreign owner
    /// and session the hooks the skip bypasses (<see cref="SkippedMethods"/>). Logging only.
    /// </summary>
    private static void CheckHooksThrottled(long now)
    {
        if (now < nextHookCheckMs || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        nextHookCheckMs = now + RecheckMs;
        VanillaBypassedHooks.Report(host.Logger, BypassLog, "BetterUIX's HydrateOrDiedrate deficit strip",
            $"Set \"{UixVanillaUiConfigJson.RestyleHydrateOrDiedrateDeficitBarKey}\": false in {VanillaUiConfig.FileName} for HydrateOrDiedrate's own bar",
            SkippedMethods());
    }

    /// <summary>
    /// What the skipped body of <c>GuiElementCustomStatbar.RenderInteractiveElements</c> (HydrateOrDiedrate 2.5.12) runs that the strip does
    /// not: the method's own body (its transpilers and inner patches; with our prefix last, other prefixes, postfixes and finalizers still
    /// run) and its private <c>IsMouseOverColoredPart</c>. Its other callees are engine-wide (<c>IRenderAPI.RenderTexture</c>,
    /// <c>ICoreClientAPI.Input</c> / <c>Render</c>, <c>ElementBounds</c> getters, <c>LoadedTexture.TextureId</c>): counting those would report
    /// UI-wide mods.
    /// </summary>
    private static IEnumerable<VanillaSkippedMethod> SkippedMethods()
    {
        yield return new VanillaSkippedMethod(renderMethod, BodyOnly: true);
        yield return new VanillaSkippedMethod(mouseOverMethod);
    }
}
