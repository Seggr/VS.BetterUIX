using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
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
/// Global restyle (tier B) of vanilla HUD overlay panels: a PREFIX on <see cref="GuiElementGameOverlay"/>.<c>ComposeElements</c>
/// paints the themed HUD panel (<see cref="UixHudPanelStyles.Panel"/>) into the static compose context at vanilla's bounds
/// instead of the flat colour rectangle + border stroke. Covers block / entity info, coordinates, the tutorial, the chat
/// backdrop, the tick profiler and mod overlays. The vanilla colour is classified once per element (default / light by
/// reference or by vanilla's own values, anything else keeps the caller's fill). Static: theme changes recompose open
/// dialogs (<see cref="LegacyRestyle"/>). Gated on <see cref="UixVanillaUiConfig.RestyleGameOverlays"/>.
/// </summary>
internal static class LegacyGameOverlayPatch
{
    public const string Name = "global game overlay restyle";

    private static readonly ConditionalWeakTable<GuiElementGameOverlay, StrongBox<UixHudPanelKind>> Kinds = new();

    private static readonly Type[] VanillaTypes = { typeof(GuiElementGameOverlay) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementGameOverlay.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
    };

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? compose = AccessTools.DeclaredMethod(typeof(GuiElementGameOverlay), nameof(GuiElementGameOverlay.ComposeElements),
            new[] { typeof(Context), typeof(ImageSurface) });
        if (compose is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementGameOverlay.ComposeElements was not found; keeping vanilla overlays.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleGameOverlays, UixTargetRole.Compose, compose);
        harmony.Patch(compose, prefix: VanillaCompat.LastPrefix(typeof(LegacyGameOverlayPatch), nameof(ComposePrefix)));
        return compose;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiElementGameOverlay __instance, Context __0, double[] ___bgcolor, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleGameOverlays, c => c.RestyleGameOverlays) is not { } runtime
            || !LegacyRestyle.DrawsLikeVanilla(__instance.GetType(), VanillaTypes, DrawMethods))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixHudPanelKind kind = Kinds.GetValue(__instance,
                _ => new StrongBox<UixHudPanelKind>(UixHudPanelStyles.Classify(___bgcolor, GuiStyle.DialogDefaultBgColor, GuiStyle.DialogLightBgColor))).Value;
            UixVisual panel = UixHudPanelStyles.Panel(runtime.Theme, kind, UixHudPanelStyles.FromDoubles(___bgcolor));
            UixCairo.FillVisual(__0, panel, b.bgDrawX, b.bgDrawY, b.OuterWidth, b.OuterHeight, UixPixel.SafeScale(RuntimeEnv.GUIScale));
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }
}

/// <summary>
/// Global restyle (tier B) of every vanilla stat bar (<see cref="GuiElementStatbar"/>: the health / oxygen / satiety HUD, boss
/// bars, the nutrition bars of the character dialog, mod bars): a PREFIX on <c>RenderInteractiveElements</c> reads vanilla's
/// private values and draws the themed bar with SDF shapes at render time (<see cref="UixStatbarRenderer"/>), so no recompose
/// is needed and theme changes apply at once. Vanilla's own baking still runs (harmless; it also bakes the hover value text,
/// which is drawn like vanilla). Kept vanilla behaviour: bounds, HideWhenFull, the flash timing and jitter (ShouldFlash /
/// FlashTime are advanced here), the previous-value display time and shrink (prevValueSize), the tick count rule, the hover
/// value at z 2000. Colours: GuiStyle.HealthBarColor / FoodBarColor / OxygenBarColor / XPBarColor (by reference) map to the
/// theme; an extra HUD status bar with its own colour (<see cref="HudExtraStatbars"/>, TODO-0469: e.g. HydrateOrDiedrate's thirst bar)
/// fills through its style class <c>hud.statbar.{owner}.{key}</c> (default: its colour made opaque); any other caller colour is kept. With
/// HydrateOrDiedrate (TODO-0471, <see cref="UixVanillaUiConfig.RestyleHydrateOrDiedrateDeficitBar"/>) the HUD satiety bar stays one bar
/// (one track, no divider) whose fill area is split: satiety in the bottom two thirds, that mod's nutrition-deficit strip in the top third,
/// the satiety ticks through both (<see cref="HydrateOrDiedrateDeficitStrip"/>, hovering the strip shows the mod's value). Gated on
/// <see cref="UixVanillaUiConfig.RestyleStatbars"/>; <see cref="UixStatbar"/>
/// and other subclasses that override the render method draw themselves.
/// </summary>
internal static class LegacyStatbarPatch
{
    public const string Name = "global stat bar restyle";

    private static readonly ConditionalWeakTable<GuiElementStatbar, UixStatbarTicks> Ticks = new();

    private static readonly Type[] VanillaTypes = { typeof(GuiElementStatbar) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementStatbar.RenderInteractiveElements), new[] { typeof(float) }),
    };

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiElementStatbar), nameof(GuiElementStatbar.RenderInteractiveElements),
            new[] { typeof(float) });
        if (render is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementStatbar.RenderInteractiveElements was not found; keeping vanilla stat bars.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleStatbars, UixTargetRole.Render, render);
        harmony.Patch(render, prefix: VanillaCompat.LastPrefix(typeof(LegacyStatbarPatch), nameof(RenderPrefix)));
        return render;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool RenderPrefix(GuiElementStatbar __instance, float __0, float ___minValue, float ___maxValue, float ___value,
        float? ___futureValue, float? ___previousValue, float ___lineInterval, ref float ___prevValueSize, double[] ___color,
        bool ___rightToLeft, LoadedTexture ___valueTexture, long ___visibleSinceMs, Func<long> ___getMs, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleStatbars, c => c.RestyleStatbars) is not { } runtime || VanillaUiHost.Current is not { } host
            || !LegacyRestyle.DrawsLikeVanilla(__instance.GetType(), VanillaTypes, DrawMethods))
        {
            return true;
        }
        try
        {
            if (UixStatbarLayout.IsHidden(___value, ___maxValue, __instance.HideWhenFull))
            {
                return false;
            }
            ICoreClientAPI capi = host.Api;
            UixStatbarFlash flash = UixStatbarLayout.AdvanceFlash(__instance.ShouldFlash, __instance.FlashTime, __0);
            __instance.ShouldFlash = flash.ShouldFlash;
            __instance.FlashTime = flash.FlashTime;

            ElementBounds b = __instance.Bounds;
            var bar = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
            if (flash.Alpha > 0f)
            {
                // Vanilla's jitter: (rand * 10 - 5) x strength, scaled and truncated.
                float jx = (int)GuiElement.scaled((capi.World.Rand.NextDouble() * 2.0 - 1.0) * UixStatbarLayout.JitterAmplitude * flash.Alpha);
                float jy = (int)GuiElement.scaled((capi.World.Rand.NextDouble() * 2.0 - 1.0) * UixStatbarLayout.JitterAmplitude * flash.Alpha);
                bar = bar.Offset(jx, jy);
            }

            // Vanilla: the previous-value ghost shrinks once it has been shown for PreviousValueDisplayTime seconds.
            if (___previousValue.HasValue && ___prevValueSize > UixStatbarLayout.MinFraction && ___getMs is not null
                && ___getMs() - ___visibleSinceMs > __instance.PreviousValueDisplayTime * 1000f)
            {
                ___prevValueSize = Math.Max(0f, ___prevValueSize - __0);
            }

            UixTheme theme = runtime.Theme;
            UixStatbarTone tone = UixStatbarStyles.Tone(___color, GuiStyle.HealthBarColor, GuiStyle.FoodBarColor, GuiStyle.OxygenBarColor,
                GuiStyle.XPBarColor);
            // TODO-0469: an extra HUD bar with its own colour (another mod's vitals-like bar) fills through its style class.
            UixColor color = tone == UixStatbarTone.Custom && ExtraBar(capi, __instance) is { } extra
                ? HudExtraStatbars.BarColor(extra, theme)
                : UixStatbarStyles.BarColor(theme, tone, UixHudPanelStyles.FromDoubles(___color));
            var frame = new UixStatbarFrame(bar, ___value, ___minValue, ___maxValue, ___previousValue, ___prevValueSize,
                ___futureValue, ___lineInterval, ___rightToLeft, color, flash.Alpha);
            UixStatbarTicks ticks = Ticks.GetValue(__instance, _ => new UixStatbarTicks());
            // TODO-0471: with HydrateOrDiedrate, the HUD satiety bar gives the top third of its fill area to that mod's nutrition-deficit
            // strip, drawn as one bar with it (one track, no divider, the satiety ticks through both parts).
            HydrateOrDiedrateDeficitStrip.Sample deficit = default;
            UixSatietySplit split = tone == UixStatbarTone.Food
                && HydrateOrDiedrateDeficitStrip.TryGetSample(__instance, out deficit, out bool showcase)
                ? DrawSplitBar(runtime, __instance, frame, ticks, deficit, showcase, __0)
                : default;
            if (!split.IsSplit)
            {
                UixStatbarRenderer.Draw(runtime, frame, ticks);
            }

            if (UixSatietySplitLayout.IsOnStrip(split, capi.Input.MouseX, capi.Input.MouseY)
                && HydrateOrDiedrateDeficitStrip.HoverTexture(deficit) is { } deficitTexture)
            {
                // The strip shows the mod's own hover value (its "deficit / max" texture) instead of the satiety value.
                capi.Render.RenderTexture(deficitTexture.TextureId, capi.Input.MouseX + 16, capi.Input.MouseY + deficitTexture.Height - 4,
                    deficitTexture.Width, deficitTexture.Height, 2000f);
            }
            else if (__instance.ShowValueOnHover && ___valueTexture is { TextureId: > 0 } valueTexture
                && b.PointInside(capi.Input.MouseX, capi.Input.MouseY))
            {
                capi.Render.RenderTexture(valueTexture.TextureId, capi.Input.MouseX + 16, capi.Input.MouseY + valueTexture.Height - 4,
                    valueTexture.Width, valueTexture.Height, 2000f);
            }
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            // Vanilla's textures are baked independently of this prefix, so its own render below works.
            return true;
        }
    }

    /// <summary>The extra HUD bar entry of <paramref name="bar"/> (<see cref="HudExtraStatbars"/>; rescans at most every 250 ms when unknown).</summary>
    private static HudExtraStatbars.Entry? ExtraBar(ICoreClientAPI capi, GuiElementStatbar bar)
    {
        if (HudExtraStatbars.TryGet(bar, out HudExtraStatbars.Entry entry))
        {
            return entry;
        }
        HudExtraStatbars.Refresh(capi);
        return HudExtraStatbars.TryGet(bar, out entry) ? entry : null;
    }

    /// <summary>
    /// Splits the satiety bar of <paramref name="frame"/> (<see cref="UixSatietySplitLayout"/>) and draws it as one bar with
    /// HydrateOrDiedrate's deficit strip in the top part of its fill area (<see cref="HydrateOrDiedrateDeficitStrip"/>,
    /// <see cref="UixStatbarRenderer.DrawSplit"/>). Returns a split that is not split (the caller then draws the full-height bar) when the
    /// bar is too short or the strip fails (logged once; the strip is then off for the session).
    /// </summary>
    private static UixSatietySplit DrawSplitBar(UixRuntime runtime, GuiElementStatbar instance, in UixStatbarFrame frame, UixStatbarTicks ticks,
        in HydrateOrDiedrateDeficitStrip.Sample deficit, bool showcase, float deltaTime)
    {
        UixSatietySplit split = UixSatietySplitLayout.Compute(frame.Bar, UixPixel.SafeScale(RuntimeEnv.GUIScale));
        if (!split.IsSplit)
        {
            HydrateOrDiedrateDeficitStrip.NotSplit(showcase);
            return split;
        }
        try
        {
            UixStatbarFrame strip = HydrateOrDiedrateDeficitStrip.StripFrame(runtime, instance, deficit, showcase, deltaTime);
            UixStatbarRenderer.DrawSplit(runtime, split, frame, strip, ticks);
            return split;
        }
        catch (Exception ex)
        {
            HydrateOrDiedrateDeficitStrip.NotSplit(showcase);
            LegacyRestyle.Fail(HydrateOrDiedrateDeficitStrip.Name, ex);
            return default;
        }
    }

    /// <summary>Forgets the cached tick geometry (host disposal).</summary>
    public static void Reset() => Ticks.Clear();
}

/// <summary>
/// Global restyle (tier B) of vanilla item tooltips (<see cref="GuiElementItemstackInfo"/>: the slot hover info of
/// HudMouseTools everywhere, the handbook's item stacks and every other user): a PREFIX on <c>RenderInteractiveElements</c>
/// draws the themed card (class <see cref="UixItemTooltipStyles.CardClass"/>, default <see cref="UixItemTooltipStyles.Card"/>, z 1000) and preview well (<see cref="UixItemTooltipLayout.Well"/>)
/// with SDF shapes instead of vanilla's baked texture, then vanilla's own title / description rich text (z 1001) and the
/// scissored item render exactly like vanilla (same gate: a stack, not Dirty, Render on). Baking, bounds, double buffering and
/// edge flipping stay vanilla. Also keeps vanilla's private static <c>backTint</c> (captured once from
/// GuiStyle.DialogStrongBgColor at type init, so stuck on the first theme) in step with the bridged colour, for the vanilla
/// fallback. Gated on <see cref="UixVanillaUiConfig.RestyleItemTooltips"/>.
/// </summary>
internal static class LegacyItemTooltipPatch
{
    public const string Name = "global item tooltip restyle";

    private static readonly FieldInfo? BackTintField =
        typeof(GuiElementItemstackInfo).GetField("backTint", BindingFlags.Static | BindingFlags.NonPublic);

    private static readonly Type[] VanillaTypes = { typeof(GuiElementItemstackInfo) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementItemstackInfo.RenderInteractiveElements), new[] { typeof(float) }),
    };

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiElementItemstackInfo), nameof(GuiElementItemstackInfo.RenderInteractiveElements),
            new[] { typeof(float) });
        if (render is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementItemstackInfo.RenderInteractiveElements was not found; keeping vanilla tooltips.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleItemTooltips, UixTargetRole.Render, render);
        harmony.Patch(render, prefix: VanillaCompat.LastPrefix(typeof(LegacyItemTooltipPatch), nameof(RenderPrefix)));
        return render;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool RenderPrefix(GuiElementItemstackInfo __instance, float __0, ElementBounds ___scissorBounds, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleItemTooltips, c => c.RestyleItemTooltips) is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        SyncBackTint();
        if (!LegacyRestyle.DrawsLikeVanilla(__instance.GetType(), VanillaTypes, DrawMethods))
        {
            return true;
        }
        try
        {
            if (__instance.curSlot?.Itemstack is null || __instance.Dirty || !__instance.Render)
            {
                return false;
            }
            UixTheme theme = runtime.Theme;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds b = __instance.Bounds;
            var card = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
            // The card writes depth at TopHudTooltip like vanilla's tooltip texture, and is drawn mid composer loop (inside the hovered
            // dialog's render): a composer rendered after it, at a lower z, fails the depth test under the card. The class default is
            // opaque like vanilla's texture (UixItemTooltipStyles.Card); a style document may override it, and a translucent override
            // brings the see-through hole back (Gourmand 1.9.7 report). Its shadow writes no depth (SdfShapeRenderer's shadow pass).
            UixVisual cardVisual = UixStyleRegistry.Resolve(UixItemTooltipStyles.CardClass, theme).Normal;
            runtime.Shapes.Draw(cardVisual.ToShapeStyle(card, theme, scale), UixZ.TopHudTooltip);
            UixRect well = UixItemTooltipLayout.Well((float)(b.renderX + b.absPaddingX), (float)(b.renderY + b.absPaddingY),
                GuiElementItemstackInfo.MarginTop, (float)GuiElementItemstackInfo.ItemStackSize, scale);
            runtime.Shapes.Draw(UixSlotStyles.ToShape(UixItemTooltipStyles.Well(theme), well, scale), UixZ.TopHudTooltipInner);

            __instance.titleElement.RenderInteractiveElements(__0);
            __instance.descriptionElement.RenderInteractiveElements(__0);
            if (___scissorBounds is not null)
            {
                IRenderAPI render = host.Api.Render;
                render.PushScissor(___scissorBounds);
                try
                {
                    __instance.onRenderStack?.Invoke();
                }
                finally
                {
                    render.PopScissor();
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    /// <summary>Points vanilla's cached <c>backTint</c> at the current (bridged) GuiStyle.DialogStrongBgColor.</summary>
    private static void SyncBackTint()
    {
        try
        {
            if (BackTintField is not null && !ReferenceEquals(BackTintField.GetValue(null), GuiStyle.DialogStrongBgColor))
            {
                BackTintField.SetValue(null, GuiStyle.DialogStrongBgColor);
            }
        }
        catch
        {
            // Cosmetic only (the vanilla fallback texture); never break the tooltip for it.
        }
    }
}

/// <summary>
/// Global restyle (tier B) of key hints: a PREFIX on the public static <see cref="HotkeyComponent"/>.<c>DrawHotkey</c> (used by
/// the world interaction help, VTML <c>&lt;hk&gt;</c> hotkeys in the handbook / tutorial and mods) draws a themed key chip
/// (<see cref="UixKeyHint.DrawHotkey"/>) and returns EXACTLY vanilla's advance (callers pre-size their textures with vanilla's
/// formula). Static Cairo drawing, so the interaction help keeps vanilla's transparentCenter shader effect. Gated on
/// <see cref="UixVanillaUiConfig.RestyleKeyHints"/>.
/// </summary>
internal static class LegacyKeyHintPatch
{
    public const string Name = "global key hint restyle";

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? draw = AccessTools.DeclaredMethod(typeof(HotkeyComponent), nameof(HotkeyComponent.DrawHotkey), new[]
        {
            typeof(ICoreClientAPI), typeof(string), typeof(double), typeof(double), typeof(Context), typeof(CairoFont), typeof(double),
            typeof(double), typeof(double), typeof(double), typeof(double), typeof(double[]),
        });
        if (draw is null)
        {
            logger.Warning("[BetterUIX] {0}: HotkeyComponent.DrawHotkey was not found; keeping vanilla key hints.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleKeyHints, UixTargetRole.Other, draw);
        harmony.Patch(draw, prefix: VanillaCompat.LastPrefix(typeof(LegacyKeyHintPatch), nameof(DrawHotkeyPrefix)));
        return draw;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool DrawHotkeyPrefix(ICoreClientAPI __0, string __1, double __2, double __3, Context __4, CairoFont __5, double __6,
        double __7, double __8, double __9, double __10, ref double __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (__0 is null || __4 is null || __5 is null
            || LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleKeyHints, c => c.RestyleKeyHints) is not { } runtime)
        {
            return true;
        }
        try
        {
            __result = UixKeyHint.DrawHotkey(__0, runtime.Theme, __1, __2, __3, __4, __5, __6, __7, __8, __9, __10);
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }
}

/// <summary>
/// The world interaction help lines (<c>DrawWorldInteractionUtil.drawHelp</c>, VintagestoryLib: the placed-block help and the
/// hotbar's held-item help), behind <see cref="UixVanillaUiConfig.RestyleKeyHints"/>: a PREFIX that draws the same content in the
/// same order with the themed pieces (round item well, key chips via <see cref="UixKeyHint"/>, mouse icons and ": action" in the
/// theme text colour) and a translucent pill under each line, in the static compose context (Cairo; transparentCenter keeps
/// working). It keeps setting <c>ActualWidth</c> (now the pill width) because the HUDs centre the help box on it. The item stack
/// itself is still rendered by vanilla's custom render at the same spot.
/// </summary>
internal static class LegacyInteractionHelpPatch
{
    public const string Name = "interaction help pill restyle";

    /// <summary>Vanilla's spacing between symbols (drawHelp's local <c>num2</c>).</summary>
    private const double SymbolSpacing = 5.0;

    /// <summary>Alpha of the text stroke (theme shadow colour); width <see cref="StrokeWidth"/> (unscaled, rounded per scale, R3).</summary>
    private const float StrokeAlpha = 0.6f;

    private const double StrokeWidth = 1.5;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        Type? type = AccessTools.TypeByName("Vintagestory.Client.NoObf.DrawWorldInteractionUtil");
        MethodInfo? draw = type is null ? null : AccessTools.DeclaredMethod(type, "drawHelp", new[]
        {
            typeof(Context), typeof(ImageSurface), typeof(ElementBounds), typeof(ItemStack[]), typeof(double), typeof(WorldInteraction),
        });
        if (draw is null || AccessTools.Field(type, "ActualWidth") is null || AccessTools.Field(type, "FontSize") is null
            || AccessTools.Field(type, "capi") is null)
        {
            logger.Warning("[BetterUIX] {0}: DrawWorldInteractionUtil.drawHelp (or its fields) was not found; keeping vanilla help lines.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleInteractionHelp, UixTargetRole.Other, draw);
        harmony.Patch(draw, prefix: VanillaCompat.LastPrefix(typeof(LegacyInteractionHelpPatch), nameof(DrawHelpPrefix)));
        return draw;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool DrawHelpPrefix(Context __0, ElementBounds __2, ItemStack[] __3, double __4, WorldInteraction __5, ICoreClientAPI ___capi,
        float ___FontSize, ref double ___ActualWidth, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (__0 is null || __2 is null || __5 is null || ___capi is null
            || LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleInteractionHelp, c => c.RestyleKeyHints) is not { } runtime)
        {
            return true;
        }
        try
        {
            ___ActualWidth = DrawHelp(___capi, runtime.Theme, __0, __2.drawY, __3, __4, __5, ___FontSize);
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    /// <summary>Draws one themed help line at <paramref name="drawY"/>; returns its width (the pill width).</summary>
    private static double DrawHelp(ICoreClientAPI capi, UixTheme theme, Context ctx, double drawY, ItemStack[]? stacks, double lineHeight,
        WorldInteraction wi, float fontSize)
    {
        double scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        UixColor textColor = theme.Colors.Text;
        CairoFont font = CairoFont.WhiteMediumText().WithColor(textColor.ToDoubles()).WithFontSize(fontSize)
            .WithStroke(theme.Colors.Shadow.MultiplyAlpha(StrokeAlpha).ToDoubles(), UixPixel.Line((float)StrokeWidth, (float)scale));
        font.SetupContext(ctx);
        double textHeight = font.GetFontExtents().Height;
        double plusWidth = font.GetTextExtents("+").Width;

        bool hasWell = (stacks is not null && stacks.Length != 0) || wi.RequireFreeHand;
        // Without a well the pen starts at the pill's left padding; vanilla's "x > 0 -> '+'" rule must be measured from
        // there, or the first key gets a leading "+" (UixKeyHintLayout.HasSeparator).
        double x = UixKeyHintLayout.HelpContentStart(hasWell, scale);
        double lineStart = x;
        if (hasWell)
        {
            UixKeyHint.PaintItemWell(ctx, theme, 0, drawY + 1.0, lineHeight, scale);
            x += lineHeight + SymbolSpacing + 1.0;
            font.SetupContext(ctx);
        }

        // Same hotkey order as vanilla: ctrl, shift, then the rest.
        var hotkeys = new List<HotKey>();
        if (wi.HotKeyCodes is not null)
        {
            foreach (string code in wi.HotKeyCodes)
            {
                if (capi.Input.GetHotKeyByCode(code) is { } hk)
                {
                    hotkeys.Add(hk);
                }
            }
        }
        else if (capi.Input.GetHotKeyByCode(wi.HotKeyCode) is { } single)
        {
            hotkeys.Add(single);
        }
        foreach (HotKey hk in hotkeys)
        {
            if (hk.Code == "ctrl" || hk.CurrentMapping.Ctrl)
            {
                x = DrawKey(capi, theme, hk, x, lineStart, drawY, ctx, font, lineHeight, textHeight, plusWidth);
            }
        }
        foreach (HotKey hk in hotkeys)
        {
            if (hk.Code == "shift" || hk.CurrentMapping.Shift)
            {
                x = DrawKey(capi, theme, hk, x, lineStart, drawY, ctx, font, lineHeight, textHeight, plusWidth);
            }
        }
        foreach (HotKey hk in hotkeys)
        {
            if (hk.Code != "shift" && hk.Code != "ctrl" && !hk.CurrentMapping.Shift && !hk.CurrentMapping.Ctrl)
            {
                x = DrawKey(capi, theme, hk, x, lineStart, drawY, ctx, font, lineHeight, textHeight, plusWidth);
            }
        }
        if (wi.MouseButton == EnumMouseButton.Left && capi.Input.GetHotKeyByCode("primarymouse") is { } primary)
        {
            x = DrawKey(capi, theme, primary, x, lineStart, drawY, ctx, font, lineHeight, textHeight, plusWidth);
        }
        if (wi.MouseButton == EnumMouseButton.Right && capi.Input.GetHotKeyByCode("secondarymouse") is { } secondary)
        {
            x = DrawKey(capi, theme, secondary, x, lineStart, drawY, ctx, font, lineHeight, textHeight, plusWidth);
        }

        string action = ": " + Lang.Get(wi.ActionLangCode);
        capi.Gui.Text.DrawTextLine(ctx, font, action, x - 4.0, drawY + (lineHeight - textHeight) / 2.0 + 2.0);
        double end = x + font.GetTextExtents(action).Width;
        UixRect pill = UixKeyHintLayout.HelpPill(end, drawY, lineHeight, scale);
        UixKeyHint.PaintPillBehind(ctx, theme, pill);
        return pill.Width;
    }

    /// <summary>
    /// Port of vanilla's private <c>DrawWorldInteractionUtil.DrawHotkey</c> with themed chips; the "+" rule is measured from
    /// <paramref name="lineStart"/> (<see cref="UixKeyHintLayout.HasSeparator"/>).
    /// </summary>
    private static double DrawKey(ICoreClientAPI capi, UixTheme theme, HotKey hk, double x, double lineStart, double y, Context ctx,
        CairoFont font, double lineHeight, double textHeight, double plusWidth)
    {
        KeyCombination mapping = hk.CurrentMapping;
        if (mapping.IsMouseButton(mapping.KeyCode))
        {
            return DrawMouseButton(capi, theme, mapping.KeyCode - 240, x, lineStart, y, ctx, font, lineHeight, textHeight, plusWidth);
        }
        if (mapping.Ctrl)
        {
            x = UixKeyHint.DrawHotkey(capi, theme, GlKeyNames.ToString(GlKeys.LControl), x, y, ctx, font, lineHeight, textHeight, plusWidth,
                SymbolSpacing, 10.0, lineStart);
        }
        if (mapping.Shift)
        {
            x = UixKeyHint.DrawHotkey(capi, theme, GlKeyNames.ToString(GlKeys.LShift), x, y, ctx, font, lineHeight, textHeight, plusWidth,
                SymbolSpacing, 10.0, lineStart);
        }
        return UixKeyHint.DrawHotkey(capi, theme, mapping.PrimaryAsString(), x, y, ctx, font, lineHeight, textHeight, plusWidth, SymbolSpacing,
            10.0, lineStart);
    }

    /// <summary>Port of vanilla's private <c>DrawWorldInteractionUtil.DrawMouseButton</c> (icons in the theme text colour).</summary>
    private static double DrawMouseButton(ICoreClientAPI capi, UixTheme theme, int button, double x, double lineStart, double y, Context ctx,
        CairoFont font, double lineHeight, double textHeight, double plusWidth)
    {
        if (button is 0 or 2)
        {
            if (UixKeyHintLayout.HasSeparator(x, lineStart))
            {
                UixKeyHint.DrawText(capi, ctx, font, "+", (int)x + SymbolSpacing, y + (int)((lineHeight - textHeight) / 2.0) + 2.0,
                    UixKeyHintStyles.Plus(theme));
                x += plusWidth + 2.0 * SymbolSpacing;
            }
            capi.Gui.Icons.DrawIcon(ctx, button == 0 ? "leftmousebutton" : "rightmousebutton", x, y + 1.0, lineHeight, lineHeight,
                theme.Colors.Text.ToDoubles());
            return x + lineHeight + SymbolSpacing + 1.0;
        }
        string keycode = button == 1 ? "mb" : "b" + button;
        return UixKeyHint.DrawHotkey(capi, theme, keycode, x, y, ctx, font, lineHeight, textHeight, plusWidth, SymbolSpacing, 8.0, lineStart);
    }
}
