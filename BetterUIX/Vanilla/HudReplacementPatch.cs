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
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla;

/// <summary>
/// Per-HUD replacement of the in-game error (<c>Vintagestory.Client.NoObf.HudIngameError</c>, key
/// <see cref="UixVanillaUiConfig.ReplaceIngameError"/>): a PREFIX on its <c>OnRenderGUI</c> override draws a themed danger toast
/// (<see cref="UixIngameErrorLayout"/>: icon + text, centred in vanilla's 600 x 30 lane) at the lane's live position (vanilla's
/// shake moves the composer bounds, so the toast shakes too) and skips vanilla's stroked red text. Timing stays vanilla's
/// (raised by the InGameError event, hidden after 5000 ms by its own tick); the toast fades over the last
/// <see cref="UixIngameErrorLayout.FadeMs"/>. Exact type only (no subclasses); any failure logs once and leaves vanilla.
/// </summary>
internal static class IngameErrorPatch
{
    public const string Name = "in-game error toast";

    private static readonly ConditionalWeakTable<GuiDialog, ToastState> States = new();
    private static readonly List<ToastState> Owned = new();
    private static Type? hudType;
    private static bool failed;

    private sealed class ToastState
    {
        public UixTextTexture? Text;
        public UixIconTexture? Icon;
        public string? Shown;
        public UixTheme? Theme;
        public float Scale;
        public float LaneWidth;
    }

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        hudType = AccessTools.TypeByName("Vintagestory.Client.NoObf.HudIngameError");
        MethodInfo? render = hudType is null ? null : AccessTools.DeclaredMethod(hudType, "OnRenderGUI", new[] { typeof(float) });
        if (render is null || AccessTools.Field(hudType, "errorTextActiveMs") is null || AccessTools.Field(hudType, "elem") is null)
        {
            logger.Warning("[BetterUIX] {0}: HudIngameError.OnRenderGUI (or its fields) was not found; keeping the vanilla error text.", Name);
            return null;
        }
        harmony.Patch(render, prefix: new HarmonyMethod(typeof(IngameErrorPatch), nameof(RenderPrefix)));
        return render;
    }

    public static bool RenderPrefix(GuiDialog __instance, long ___errorTextActiveMs, GuiElementHoverText ___elem)
    {
        if (failed || __instance.GetType() != hudType || ___elem is null || ___errorTextActiveMs <= 0 || UixRuntime.Current is not { } runtime
            || VanillaUiHost.Current is not { Config.ReplaceIngameError: true } host)
        {
            return true;
        }
        try
        {
            ICoreClientAPI capi = host.Api;
            float alpha = UixIngameErrorLayout.Alpha(capi.InWorldEllapsedMilliseconds - ___errorTextActiveMs);
            if (alpha <= 0f)
            {
                return false;
            }
            UixTheme theme = runtime.Theme;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds b = ___elem.Bounds;
            var lane = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
            ToastState state = States.GetValue(__instance, _ =>
            {
                var created = new ToastState();
                lock (Owned)
                {
                    Owned.Add(created);
                }
                return created;
            });
            string text = ___elem.GetText() ?? "";
            if (state.Text is null || state.Icon is null || text != state.Shown || !ReferenceEquals(theme, state.Theme) || scale != state.Scale
                || lane.Width != state.LaneWidth)
            {
                state.Text ??= new UixTextTexture(capi);
                state.Icon ??= new UixIconTexture(capi);
                CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight);
                state.Text.Generate(text, font, (int)UixIngameErrorLayout.MaxTextWidth(lane.Width, scale));
                state.Icon.Generate(UixIcon.AlertTriangle, UixIngameErrorLayout.IconSize);
                state.Shown = text;
                state.Theme = theme;
                state.Scale = scale;
                state.LaneWidth = lane.Width;
            }

            UixIngameErrorGeometry g = UixIngameErrorLayout.Compute(lane, state.Text.Width, state.Text.Height, scale);
            UixShapeStyle toast = UixIngameErrorLayout.Toast(theme).ToShapeStyle(g.Toast, theme, scale);
            runtime.Shapes.Draw(toast with { Opacity = toast.Opacity * alpha }, UixZ.ErrorToast);
            state.Icon.RenderCentered(g.IconCenterX, g.IconCenterY, theme.Colors.Danger.MultiplyAlpha(alpha), 100f);
            state.Text.Render(g.TextX, g.TextY, theme.Colors.Text.MultiplyAlpha(alpha), 100f);
            return false;
        }
        catch (Exception ex)
        {
            failed = true;
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] The {0} failed; the vanilla error text is shown again: {1}", Name, ex);
            return true;
        }
    }

    /// <summary>Disposes the toast textures and clears the session state (host disposal).</summary>
    public static void Reset()
    {
        lock (Owned)
        {
            foreach (ToastState state in Owned)
            {
                state.Text?.Dispose();
                state.Icon?.Dispose();
            }
            Owned.Clear();
        }
        States.Clear();
        hudType = null;
        failed = false;
    }
}

/// <summary>
/// Per-HUD replacement of the discovery banner (<c>Vintagestory.Client.NoObf.HudIngameDiscovery</c>, key
/// <see cref="UixVanillaUiConfig.ReplaceIngameDiscovery"/>): a POSTFIX on <c>ComposeGuis</c> re-centres the 700 wide text box on
/// the screen (vanilla leaves it 50 px right of centre) and gives it the theme's decorative font tinted toward warning with a
/// shadow stroke (<see cref="UixIngameDiscoveryLayout"/>); a PREFIX on <c>OnRenderGUI</c> re-applies the font after a theme
/// change and draws two short rules flanking the text at vanilla's fade alpha, then lets vanilla render its rich text (VTML),
/// queue and 6 s fade unchanged. Exact type only; both patches or neither.
/// </summary>
internal static class IngameDiscoveryPatch
{
    public const string Name = "discovery banner restyle";

    private static readonly ConditionalWeakTable<GuiDialog, StyleState> States = new();
    private static Type? hudType;
    private static AccessTools.FieldRef<GuiElementHoverText, GuiElementRichtext>? richTextRef;
    private static bool failed;

    private sealed class StyleState
    {
        public GuiElementHoverText? Elem;
        public UixTheme? Theme;
        public float Scale;
        public double HalfLine;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        hudType = AccessTools.TypeByName("Vintagestory.Client.NoObf.HudIngameDiscovery");
        MethodInfo? compose = hudType is null ? null : AccessTools.DeclaredMethod(hudType, "ComposeGuis", Type.EmptyTypes);
        MethodInfo? render = hudType is null ? null : AccessTools.DeclaredMethod(hudType, "OnRenderGUI", new[] { typeof(float) });
        if (compose is null || render is null || AccessTools.Field(hudType, "elem") is null || AccessTools.Field(hudType, "fadeCol") is null)
        {
            logger.Warning("[BetterUIX] {0}: HudIngameDiscovery.ComposeGuis / OnRenderGUI (or their fields) were not found; keeping the vanilla banner.",
                Name);
            return null;
        }
        if (AccessTools.Field(typeof(GuiElementHoverText), "descriptionElement") is not null)
        {
            richTextRef = AccessTools.FieldRefAccess<GuiElementHoverText, GuiElementRichtext>("descriptionElement");
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(compose, postfix: new HarmonyMethod(typeof(IngameDiscoveryPatch), nameof(ComposePostfix)));
            patched.Add(compose);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(IngameDiscoveryPatch), nameof(RenderPrefix)));
            patched.Add(render);
        }
        catch
        {
            foreach (MethodBase method in patched)
            {
                harmony.Unpatch(method, HarmonyPatchType.All, harmony.Id);
            }
            throw;
        }
        return patched;
    }

    public static void ComposePostfix(GuiDialog __instance, GuiElementHoverText ___elem)
    {
        if (Active(__instance, ___elem) is { } runtime)
        {
            Guard(() => EnsureStyled(__instance, ___elem, runtime.Theme));
        }
    }

    public static bool RenderPrefix(GuiDialog __instance, GuiElementHoverText ___elem, Vec4f ___fadeCol)
    {
        if (Active(__instance, ___elem) is not { } runtime)
        {
            return true;
        }
        Guard(() =>
        {
            StyleState state = EnsureStyled(__instance, ___elem, runtime.Theme);
            float alpha = ___fadeCol?.A ?? 0f;
            if (alpha <= 0f || ___elem.GetText() is not { Length: > 0 })
            {
                return;
            }
            double width = richTextRef is not null && richTextRef(___elem) is { } rich ? rich.MaxLineWidth : 0.0;
            if (width <= 0.0)
            {
                return;
            }
            ElementBounds b = ___elem.Bounds;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            (UixRect left, UixRect right) = UixIngameDiscoveryLayout.Rules((float)(b.renderX + b.OuterWidth * 0.5),
                (float)(b.renderY + state.HalfLine), (float)width, scale);
            UixColor color = UixIngameDiscoveryLayout.RuleColor(runtime.Theme).MultiplyAlpha(Math.Clamp(alpha, 0f, 1f));
            runtime.Shapes.Draw(UixShapeStyle.Solid(left, color, 0f), UixZ.Discovery);
            runtime.Shapes.Draw(UixShapeStyle.Solid(right, color, 0f), UixZ.Discovery);
        });
        return true;
    }

    private static UixRuntime? Active(GuiDialog instance, GuiElementHoverText? elem)
        => !failed && elem is not null && instance.GetType() == hudType && UixRuntime.Current is { } runtime
            && VanillaUiHost.Current is { Config.ReplaceIngameDiscovery: true } ? runtime : null;

    /// <summary>Centres the text box and applies the themed font once per element and theme.</summary>
    private static StyleState EnsureStyled(GuiDialog hud, GuiElementHoverText elem, UixTheme theme)
    {
        StyleState state = States.GetValue(hud, _ => new StyleState());
        if (!ReferenceEquals(state.Elem, elem))
        {
            elem.Bounds.fixedX = UixIngameDiscoveryLayout.CenteredTextX();
            elem.Bounds.CalcWorldBounds();
            state.Elem = elem;
            state.Theme = null;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        if (!ReferenceEquals(state.Theme, theme) || state.Scale != scale)
        {
            // Text stroke 2 units wide, rounded per scale (R3); the cache follows the GUI scale.
            // TY-01: the heading face (Alegreya Sans Bold) via UixFonts, not the unshipped decorative family; vanilla's medium size.
            CairoFont font = UixFonts.Create(theme.Typography, (float)CairoFont.WhiteMediumText().UnscaledFontsize, theme.Typography.HeadingWeight,
                    UixIngameDiscoveryLayout.TextColor(theme))
                .WithLineHeightMultiplier(1.0) // vanilla's line box, so the centring below is unchanged
                .WithStroke(theme.Colors.Shadow.MultiplyAlpha(UixIngameDiscoveryLayout.StrokeAlpha).ToDoubles(), UixPixel.Line(2f, scale))
                .WithOrientation(EnumTextOrientation.Center);
            elem.Font = font;
            state.HalfLine = font.GetFontExtents().Height * 0.5;
            state.Theme = theme;
            state.Scale = scale;
        }
        return state;
    }

    private static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            failed = true;
            VanillaUiHost.Current?.Logger.Error("[BetterUIX] The {0} failed; the banner keeps vanilla's look from now on: {1}", Name, ex);
        }
    }

    /// <summary>Clears the session state (host disposal).</summary>
    public static void Reset()
    {
        States.Clear();
        hudType = null;
        richTextRef = null;
        failed = false;
    }
}
