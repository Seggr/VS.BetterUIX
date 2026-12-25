using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Compat;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace BetterUIX.Vanilla;

/// <summary>
/// Global restyle (tier B, TODO-0127) of vanilla text buttons (<c>AddButton</c> / <c>AddSmallButton</c>, <see cref="GuiElementTextButton"/>)
/// in every unconverted vanilla or mod window: the <c>button.secondary</c> look (<see cref="UixLegacyTextButtonStyle"/>, the default look of
/// <see cref="Controls.Controls.UixTextButton"/>) drawn at render time with SDF shapes over vanilla's bounds, animated between vanilla's own
/// states (normal, hover = vanilla's <c>isOver</c>, active = <c>SetActive</c> or held, disabled). Vanilla's text keeps its font, size,
/// orientation and vertical offset: the <c>ComposeElements</c> POSTFIX bakes it once more in white into a texture of its own (vanilla's
/// textures stay intact for the fallback), the <c>RenderInteractiveElements</c> PREFIX draws the body and then that texture tinted with the
/// state's text colour (a window BetterUIX knows can give a button another class, <see cref="SetClass"/>); the press offset moves the drawing only (bounds and hit area never move). A <c>Dispose</c> POSTFIX frees the texture.
/// Skipped (vanilla drawing): without a runtime or with <see cref="UixVanillaUiConfig.RestyleTextButtons"/> off, for
/// <see cref="EnumButtonStyle.None"/> (text-only) buttons, for subclasses that override a draw method (<see cref="Controls.Controls.UixTextButton"/>,
/// the main-menu buttons, mods' own buttons), and for buttons the Mods screen restyle marked (<see cref="ModsScreenPatch.TextButtonPostfix"/>,
/// a separate owned postfix on the same <c>ComposeElements</c>; its marks take precedence so the Mods screen keeps its look).
/// </summary>
internal static class LegacyTextButtonPatch
{
    public const string Name = "global text button restyle";

    private static readonly ConditionalWeakTable<GuiElementTextButton, ButtonPaint> Paints = new();

    private static readonly ConcurrentDictionary<Type, bool> VanillaDrawing = new();

    private static readonly Type[] VanillaTypes = { typeof(GuiElementTextButton) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementTextButton.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
        (nameof(GuiElementTextButton.RenderInteractiveElements), new[] { typeof(float) }),
    };

    /// <summary>Buttons with a style class of their own (<see cref="SetClass"/>).</summary>
    private static ConditionalWeakTable<GuiElementTextButton, string> classes = new();

    /// <summary>The looks of those classes, for the current theme and registry generation.</summary>
    private static readonly Dictionary<string, UixStateStyles> ClassStyles = new(StringComparer.Ordinal);

    private static UixStateStyles? styles;
    private static UixTheme? stylesTheme;
    private static int stylesGeneration = -1;

    /// <summary>Per-button paint: vanilla's text baked white, the animated visual and a reused tint.</summary>
    private sealed class ButtonPaint
    {
        public ButtonPaint(ICoreClientAPI api) => Label = new LoadedTexture(api);

        public LoadedTexture Label { get; set; }

        public AnimatedValue<UixVisual>? Visual { get; set; }

        public Vec4f Tint { get; } = new();
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type type = typeof(GuiElementTextButton);
        MethodInfo? compose = AccessTools.DeclaredMethod(type, nameof(GuiElementTextButton.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) });
        MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementTextButton.RenderInteractiveElements), new[] { typeof(float) });
        MethodInfo? dispose = AccessTools.DeclaredMethod(type, nameof(GuiElementTextButton.Dispose), Type.EmptyTypes);
        if (compose is null || render is null || dispose is null
            || AccessTools.Field(type, "normalText") is null || AccessTools.Field(type, "textOffsetY") is null || AccessTools.Field(type, "isOver") is null
            || AccessTools.Field(type, "active") is null || AccessTools.Field(type, "currentlyMouseDownOnElement") is null
            || AccessTools.Field(type, "buttonStyle") is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementTextButton does not look like 1.22.7; keeping vanilla text buttons.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(compose, postfix: new HarmonyMethod(typeof(LegacyTextButtonPatch), nameof(ComposePostfix)));
            patched.Add(compose);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(LegacyTextButtonPatch), nameof(RenderPrefix)));
            patched.Add(render);
            harmony.Patch(dispose, postfix: new HarmonyMethod(typeof(LegacyTextButtonPatch), nameof(DisposePostfix)));
            patched.Add(dispose);
        }
        catch
        {
            // Only this class's patches: the Mods screen's shared postfix on ComposeElements (same id) stays (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacyTextButtonPatch));
            throw;
        }
        return patched;
    }

    private static UixRuntime? Active(GuiElementTextButton button, EnumButtonStyle style)
    {
        if (!UixLegacyTextButtonStyle.Restyles(style) || ModsScreenState.IsMarked(button)
            || LegacyRestyle.Runtime(Name, c => c.RestyleTextButtons) is not { } runtime)
        {
            return null;
        }
        bool vanilla = VanillaDrawing.GetOrAdd(button.GetType(), static t => LegacyRestyle.DrawsLikeVanilla(t, VanillaTypes, DrawMethods));
        return vanilla ? runtime : null;
    }

    /// <summary>
    /// After vanilla's compose (its textures stay for the fallback): bakes vanilla's text, exactly as <c>ComposeButton</c> places it, in
    /// white with no stroke into this button's label texture. Text changes without a recompose stay stale, as in vanilla.
    /// </summary>
    public static void ComposePostfix(GuiElementTextButton __instance, GuiElementStaticText ___normalText, EnumButtonStyle ___buttonStyle,
        double ___textOffsetY)
    {
        if (Active(__instance, ___buttonStyle) is null || VanillaUiHost.Current is not { } host || ___normalText is null)
        {
            Forget(__instance);
            return;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            int w = Math.Max(1, (int)b.OuterWidth);
            int h = Math.Max(1, (int)b.OuterHeight);
            ButtonPaint paint = Paints.GetValue(__instance, _ => new ButtonPaint(host.Api));
            CairoFont font = ___normalText.Font;
            double[] color = font.Color;
            double strokeWidth = font.StrokeWidth;
            using var surface = new ImageSurface(Format.Argb32, w, h);
            using Context ctx = GuiElement.GenContext(surface);
            try
            {
                font.Color = new[] { 1.0, 1.0, 1.0, 1.0 };
                font.StrokeWidth = 0;
                ___normalText.Bounds.fixedY += ___textOffsetY;
                ___normalText.ComposeElements(ctx, surface);
            }
            finally
            {
                ___normalText.Bounds.fixedY -= ___textOffsetY;
                font.Color = color;
                font.StrokeWidth = strokeWidth;
            }
            LoadedTexture label = paint.Label;
            TextureUpload.Upload(host.Api, surface, ref label);
            paint.Label = label;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            Forget(__instance);
        }
    }

    public static bool RenderPrefix(GuiElementTextButton __instance, float __0, EnumButtonStyle ___buttonStyle, bool ___isOver, bool ___active,
        bool ___currentlyMouseDownOnElement)
    {
        if (!__instance.Visible)
        {
            return true;
        }
        // Only buttons composed while the restyle applied carry a label texture; the others keep vanilla's textures and drawing.
        if (!Paints.TryGetValue(__instance, out ButtonPaint? paint) || paint.Label.TextureId == 0
            || Active(__instance, ___buttonStyle) is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            UixTheme theme = runtime.Theme;
            UixInteractionState state = UixLegacyTextButtonStyle.State(__instance.Enabled, ___active, ___currentlyMouseDownOnElement, ___isOver);
            UixVisual target = Styles(theme, __instance).Resolve(state);
            if (paint.Visual is null)
            {
                paint.Visual = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
            }
            else
            {
                UixMotion motion = theme.Motion;
                UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
                paint.Visual.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
            }
            paint.Visual.Update(__0);
            UixVisual v = paint.Visual.Value;

            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds b = __instance.Bounds;
            var layout = new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);
            runtime.Shapes.Draw(v.ToShapeStyle(layout, theme, scale), UixLegacyTextButtonStyle.Z);
            UixColor text = v.TextColor.MultiplyAlpha(v.Opacity);
            if (text.A <= 0f)
            {
                return false;
            }
            UixColor p = text.Premultiplied();
            Vec4f tint = paint.Tint;
            tint.X = p.R;
            tint.Y = p.G;
            tint.Z = p.B;
            tint.W = p.A;
            LoadedTexture label = paint.Label;
            // Whole device px: vanilla's text placement, moved by the visual's press offset only (the hit area never moves).
            float x = UixPixel.RoundHalfUp((float)b.renderX);
            float y = UixPixel.RoundHalfUp((float)b.renderY) + v.OffsetPx(scale);
            host.Api.Render.Render2DTexturePremultipliedAlpha(label.TextureId, x, y, label.Width, label.Height, UixLegacyTextButtonStyle.Z, tint);
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    public static void DisposePostfix(GuiElementTextButton __instance) => Forget(__instance);

    /// <summary>
    /// Draws <paramref name="button"/> with the button class <paramref name="className"/> (<c>button.primary</c>, <c>button.outline</c>)
    /// instead of <c>button.secondary</c> (null = that one again): for windows where BetterUIX knows what a button does. Takes effect with
    /// the next frame.
    /// </summary>
    public static void SetClass(GuiElementTextButton button, string? className)
    {
        if (className is null)
        {
            classes.Remove(button);
            return;
        }
        classes.AddOrUpdate(button, className);
    }

    /// <summary>Asks <see cref="LegacyRestyle.DrawsLikeVanilla"/> again for every type.</summary>
    internal static void ForgetTypes() => VanillaDrawing.Clear();

    private static UixStateStyles Styles(UixTheme theme, GuiElementTextButton button)
    {
        int generation = UixStyleRegistry.Generation;
        if (styles is null || !ReferenceEquals(theme, stylesTheme) || generation != stylesGeneration)
        {
            styles = UixLegacyTextButtonStyle.Styles(theme);
            ClassStyles.Clear();
            stylesTheme = theme;
            stylesGeneration = generation;
        }
        if (!classes.TryGetValue(button, out string? own))
        {
            return styles;
        }
        if (!ClassStyles.TryGetValue(own, out UixStateStyles? look))
        {
            look = UixLegacyTextButtonStyle.Styles(theme, own);
            ClassStyles[own] = look;
        }
        return look;
    }

    private static void Forget(GuiElementTextButton button)
    {
        if (Paints.TryGetValue(button, out ButtonPaint? paint))
        {
            Paints.Remove(button);
            paint.Label.Dispose();
        }
    }

    /// <summary>Frees the label textures and forgets the per-button state (host disposal).</summary>
    public static void Reset()
    {
        foreach (KeyValuePair<GuiElementTextButton, ButtonPaint> entry in Paints.ToArray())
        {
            entry.Value.Label.Dispose();
        }
        Paints.Clear();
        VanillaDrawing.Clear();
        classes = new ConditionalWeakTable<GuiElementTextButton, string>();
        ClassStyles.Clear();
        styles = null;
        stylesTheme = null;
        stylesGeneration = -1;
    }
}
