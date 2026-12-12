using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B) of vanilla insets (<c>AddInset</c>): a PREFIX on <see cref="GuiElementInset"/>.<c>ComposeElements</c>
/// paints a themed well (<see cref="UixLegacyStyles.Inset"/>: the <see cref="Controls.Controls.UixPanel"/> look, darker for a
/// lower vanilla brightness) into the static compose context instead of vanilla's black fill + emboss. Gated on
/// <see cref="UixVanillaUiConfig.RestyleInsets"/>, a running runtime and an element that still composes like vanilla.
/// </summary>
internal static class LegacyInsetPatch
{
    public const string Name = "global inset restyle";

    private static readonly Type[] VanillaTypes = { typeof(GuiElementInset) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementInset.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
    };

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? compose = AccessTools.DeclaredMethod(typeof(GuiElementInset), nameof(GuiElementInset.ComposeElements),
            new[] { typeof(Context), typeof(ImageSurface) });
        if (compose is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementInset.ComposeElements was not found; keeping vanilla insets.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleInsets, UixTargetRole.Compose, compose);
        harmony.Patch(compose, prefix: VanillaCompat.LastPrefix(typeof(LegacyInsetPatch), nameof(ComposePrefix)));
        return compose;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiElementInset __instance, Context __0, float ___brightness, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleInsets, c => c.RestyleInsets) is not { } runtime
            || !LegacyRestyle.DrawsLikeVanilla(__instance.GetType(), VanillaTypes, DrawMethods))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixVisual well = UixLegacyStyles.Inset(runtime.Theme, ___brightness);
            LegacyRestyle.FillVisual(__0, well, b.drawX, b.drawY, b.OuterWidth, b.OuterHeight, UixPixel.SafeScale(RuntimeEnv.GUIScale));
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
/// Global restyle (tier B) of vanilla dialog backgrounds (<c>AddDialogBG</c> / <c>AddShadedDialogBG</c>, every unconverted
/// vanilla or mod window): a PREFIX on <see cref="GuiElementDialogBackground"/>.<c>ComposeElements</c> paints the converted
/// shells' card look (<see cref="UixLegacyStyles.DialogBackground"/>) at vanilla's geometry (below the title bar when
/// <c>withTitlebar</c>) instead of the dirt pattern, the hardcoded brown stroke and vanilla's channel-mixed shade colour.
/// <c>Shade</c> keeps a soft outer shade (stroke 2 x strokeWidth in the theme shadow colour, blurred like vanilla, honouring
/// <c>FullBlur</c>); <c>Alpha</c> keeps scaling the border. Gated on <see cref="UixVanillaUiConfig.RestyleDialogBackgrounds"/>,
/// a running runtime and an element that still composes like vanilla.
/// </summary>
internal static class LegacyDialogBackgroundPatch
{
    public const string Name = "global dialog background restyle";

    private static readonly Type[] VanillaTypes = { typeof(GuiElementDialogBackground) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementDialogBackground.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
    };

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? compose = AccessTools.DeclaredMethod(typeof(GuiElementDialogBackground), nameof(GuiElementDialogBackground.ComposeElements),
            new[] { typeof(Context), typeof(ImageSurface) });
        if (compose is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementDialogBackground.ComposeElements was not found; keeping vanilla dialog backgrounds.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.RestyleDialogBackgrounds, UixTargetRole.Compose, compose);
        harmony.Patch(compose, prefix: VanillaCompat.LastPrefix(typeof(LegacyDialogBackgroundPatch), nameof(ComposePrefix)));
        return compose;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool ComposePrefix(GuiElementDialogBackground __instance, Context __0, ImageSurface __1, bool ___withTitlebar, double ___strokeWidth,
        bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (LegacyRestyle.Runtime(Name, UixCompatFeatures.RestyleDialogBackgrounds, c => c.RestyleDialogBackgrounds) is not { } runtime
            || !LegacyRestyle.DrawsLikeVanilla(__instance.GetType(), VanillaTypes, DrawMethods))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            double top = ___withTitlebar ? GuiElement.scaled(GuiStyle.TitleBarHeight) : 0.0;
            // Edges on whole device px (R2, PX-11); like vanilla the panel stops one px short of the bottom edge.
            double x = UixPixel.RoundHalfUp(b.bgDrawX);
            double y = UixPixel.RoundHalfUp(b.bgDrawY + top);
            double w = UixPixel.RoundHalfUp(b.bgDrawX + b.OuterWidth) - x;
            double h = UixPixel.RoundHalfUp(b.bgDrawY + b.OuterHeight) - 1.0 - y;
            if (w <= 0 || h <= 0)
            {
                return false;
            }
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            UixLegacyDialogBackground paint = UixLegacyStyles.DialogBackground(runtime.Theme, __instance.Shade, __instance.Alpha, (float)___strokeWidth);
            if (paint.ShadowWidth > 0f && paint.ShadowColor.A > 0f)
            {
                double radius = Math.Min(paint.Surface.Radius * scale, Math.Min(w, h) * 0.5);
                __0.NewPath();
                LegacyRestyle.RoundedRect(__0, x, y, w, h, radius);
                __0.SetSourceRGBA(paint.ShadowColor.R, paint.ShadowColor.G, paint.ShadowColor.B, paint.ShadowColor.A);
                __0.LineWidth = UixPixel.Line(paint.ShadowWidth, scale); // unscaled shade width, rounded per scale (R3)
                __0.Stroke();
                // Vanilla's blur of the shade (same radius and region). BlurPartial's last four arguments are corners (x1, y1, x2,
                // y2) that cairo-sharp never clamps: x2 = w is one column wider than the (int)OuterWidth surface for a width
                // fraction >= .5, which wrote one int past the native pixel buffer (heap corruption, crash to desktop). UixBlurRect
                // clamps to the surface and skips a rect smaller than the kernel (tiny dialogs overrun even in vanilla's call).
                double blur = GuiElement.scaled(9.0);
                if (__instance.FullBlur)
                {
                    if (UixBlurRect.CanBlurFull(__1.Width, __1.Height, blur))
                    {
                        __1.BlurFull(blur);
                    }
                }
                else if (UixBlurRect.TryClamp(__1.Width, __1.Height, blur, (int)x, (int)y, (int)w, (int)b.OuterHeight, out UixBlurRect rect))
                {
                    __1.BlurPartial(blur, (int)(2.0 * blur + 1.0), rect.X1, rect.Y1, rect.X2, rect.Y2);
                }
            }
            LegacyRestyle.FillVisual(__0, paint.Surface, x, y, w, h, scale);
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }
}
