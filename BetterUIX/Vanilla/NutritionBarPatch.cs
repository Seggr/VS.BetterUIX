using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// The HUD nutrition bar (<see cref="UixVanillaUiConfig.ShowNutritionBar"/>): a thin stacked bar flush with the bottom edge of the
/// satiety (hunger) stat bar of vanilla's <see cref="HudStatbar"/> showing the five food categories
/// (<see cref="UixNutritionBarLayout"/>, colours from the <c>nutrition.*</c> style classes of <see cref="UixNutritionBarStyles"/>).
/// <para>
/// A POSTFIX on <see cref="GuiElementStatbar.RenderInteractiveElements"/> draws it right after the HUD's satiety bar instance
/// (identified by reference: <c>HudStatbar.saturationbar</c>), inside the same HUD transform: it therefore follows the bar's
/// visibility exactly (vanilla skips the whole HUD in spectator mode; a mod that stops the bar from rendering hides the strip too)
/// and works with vanilla's bar and the restyled one (<see cref="LegacyStatbarPatch"/>'s skipping prefix does not stop
/// postfixes). The bar's bounds are only read, never moved. Levels come from the player's <c>hunger</c> watched-attribute tree
/// (<c>fruitLevel</c>, <c>vegetableLevel</c>, <c>grainLevel</c>, <c>proteinLevel</c>, <c>dairyLevel</c>, max
/// <c>maxsaturation</c>, as vanilla's character stats bars) and are re-read only when that tree changes (modified listener);
/// the segment rects are recomputed only when the levels or the bar bounds change. No allocation per frame. Hovering the strip
/// with a free mouse cursor shows a small tooltip with the five percentages (texture rebuilt only when the levels changed).
/// Any exception logs once and disables the bar for the session.
/// </para>
/// </summary>
internal static class NutritionBarPatch
{
    public const string Name = "nutrition bar";

    private const float Z = 50f;
    private const float TooltipZ = 2000f;

    /// <summary>Vanilla's nutrition lang keys, in <see cref="UixNutritionCategory"/> order (the character stats labels).</summary>
    private static readonly string[] LangKeys =
    {
        "playerinfo-nutrition-Freeza", "playerinfo-nutrition-Vegita", "playerinfo-nutrition-Krillin", "playerinfo-nutrition-Cell",
        "playerinfo-nutrition-Dairy",
    };

    private static readonly Action OnHungerChangedAction = OnHungerChanged;

    private static AccessTools.FieldRef<HudStatbar, GuiElementStatbar>? satietyRef;
    private static AccessTools.FieldRef<GuiElementStatbar, bool>? rightToLeftRef;
    private static HudStatbar? hud;
    private static bool searchedHud;
    private static EntityPlayer? listenedEntity;
    private static UixNutritionLevels levels;
    private static bool hasLevels;
    private static UixNutritionBarRenderer? renderer;
    private static string[]? labels;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiElementStatbar), nameof(GuiElementStatbar.RenderInteractiveElements),
            new[] { typeof(float) });
        FieldInfo? satiety = AccessTools.Field(typeof(HudStatbar), "saturationbar");
        FieldInfo? rightToLeft = AccessTools.Field(typeof(GuiElementStatbar), "rightToLeft");
        string? missing = render is null ? "GuiElementStatbar.RenderInteractiveElements"
            : satiety is null || satiety.FieldType != typeof(GuiElementStatbar) ? "HudStatbar.saturationbar"
            : rightToLeft is null || rightToLeft.FieldType != typeof(bool) ? "GuiElementStatbar.rightToLeft"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; no nutrition bar.", Name, missing);
            return null;
        }
        satietyRef = AccessTools.FieldRefAccess<HudStatbar, GuiElementStatbar>(satiety!);
        rightToLeftRef = AccessTools.FieldRefAccess<GuiElementStatbar, bool>(rightToLeft!);
        harmony.Patch(render, postfix: new HarmonyMethod(typeof(NutritionBarPatch), nameof(RenderPostfix)));
        return render;
    }

    /// <summary>Draws the strip after the HUD satiety bar (every other stat bar returns at the reference check).</summary>
    public static void RenderPostfix(GuiElementStatbar __instance)
    {
        if (!ReferenceEquals(__instance, SatietyBar()) || __instance.HideWhenFull
            || LegacyRestyle.Runtime(Name, c => c.ShowNutritionBar) is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return;
        }
        try
        {
            Draw(host.Api, runtime, __instance);
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
        }
    }

    /// <summary>The HUD's satiety bar (null before the HUD composed it, or when the HUD is not vanilla's).</summary>
    private static GuiElementStatbar? SatietyBar()
    {
        if (hud is null)
        {
            if (searchedHud || VanillaUiHost.Current is not { } host)
            {
                return null;
            }
            searchedHud = true;
            foreach (GuiDialog dialog in host.Api.Gui.LoadedGuis)
            {
                if (dialog.GetType() == typeof(HudStatbar))
                {
                    hud = (HudStatbar)dialog;
                    break;
                }
            }
            if (hud is null)
            {
                host.Logger.Notification("[BetterUIX] {0}: vanilla's HudStatbar is not loaded; no nutrition bar.", Name);
                return null;
            }
        }
        return satietyRef!(hud);
    }

    private static void Draw(ICoreClientAPI capi, UixRuntime runtime, GuiElementStatbar bar)
    {
        EnsureListener(capi);
        if (!hasLevels)
        {
            return;
        }
        ElementBounds b = bar.Bounds;
        var barRect = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
        renderer ??= new UixNutritionBarRenderer();
        UixRect strip = renderer.Draw(runtime, barRect, levels, rightToLeftRef!(bar), Z);
        if (!capi.Input.MouseGrabbed)
        {
            labels ??= Array.ConvertAll(LangKeys, key => Lang.Get(key));
            renderer.DrawTooltip(capi, runtime, strip, levels, labels, TooltipZ);
        }
    }

    /// <summary>Listens to the own player's <c>hunger</c> tree (re-registered when the player entity changes) and reads it once.</summary>
    private static void EnsureListener(ICoreClientAPI capi)
    {
        EntityPlayer? entity = capi.World?.Player?.Entity;
        if (ReferenceEquals(entity, listenedEntity))
        {
            return;
        }
        listenedEntity?.WatchedAttributes.UnregisterListener(OnHungerChangedAction);
        listenedEntity = entity;
        entity?.WatchedAttributes.RegisterModifiedListener("hunger", OnHungerChangedAction);
        OnHungerChanged();
    }

    private static void OnHungerChanged()
    {
        ITreeAttribute? tree = listenedEntity?.WatchedAttributes.GetTreeAttribute("hunger");
        hasLevels = tree is not null;
        if (tree is not null)
        {
            levels = new UixNutritionLevels(tree.GetFloat("fruitLevel"), tree.GetFloat("vegetableLevel"), tree.GetFloat("grainLevel"),
                tree.GetFloat("proteinLevel"), tree.GetFloat("dairyLevel"), tree.GetFloat("maxsaturation"));
        }
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        listenedEntity?.WatchedAttributes.UnregisterListener(OnHungerChangedAction);
        listenedEntity = null;
        hud = null;
        searchedHud = false;
        satietyRef = null;
        rightToLeftRef = null;
        hasLevels = false;
        labels = null;
        renderer?.Dispose();
        renderer = null;
    }
}
