using System;
using System.Linq;
using System.Reflection;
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
/// Restyle of the developer tool dialogs (run 2 item d1, switch <see cref="UixVanillaUiConfig.RestyleDevToolDialogs"/>): a PREFIX on
/// <c>GuiComposerHelpers.AddVerticalTabs</c> adds <see cref="UixDevToolTabs"/> (a <see cref="GuiElementVerticalTabs"/> subclass, same
/// tabs, bounds, handler and key, so <c>GetVerticalTab("verticalTabs")</c> and vanilla's <c>OnTabClicked</c> are unchanged) for the
/// <c>"transformeditor"</c> composer only (vanilla <c>GuiDialogTransformEditor</c> and <c>GuiDialogSelboxEditor</c>). Every other
/// element of those dialogs follows its own global switch (dialog background, title bar, switches; text buttons, sliders, number
/// inputs and the text area are run 2 items t1 / t2); the tick profiler (<c>GuiDialogTickProfiler</c>) is a game overlay and dynamic
/// text, already covered by <see cref="UixVanillaUiConfig.RestyleGameOverlays"/> and the GuiStyle bridge. Any failure: logged once
/// (<see cref="LegacyRestyle.Fail"/>) and the tabs draw like vanilla from then on.
/// </summary>
internal static class DevToolTabsPatch
{
    public const string Name = "developer tool dialog tabs";

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? tabs = AccessTools.DeclaredMethod(typeof(GuiComposerHelpers), nameof(GuiComposerHelpers.AddVerticalTabs),
            new[] { typeof(GuiComposer), typeof(GuiTab[]), typeof(ElementBounds), typeof(Action<int, GuiTab>), typeof(string) });
        if (tabs is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiComposerHelpers.AddVerticalTabs was not found; keeping the vanilla dev tool tabs.", Name);
            return null;
        }
        harmony.Patch(tabs, prefix: new HarmonyMethod(typeof(DevToolTabsPatch), nameof(TabsPrefix)));
        return tabs;
    }

    /// <summary>Whether the themed tabs apply (runtime running, switch on, not failed this session).</summary>
    internal static UixRuntime? Runtime() => LegacyRestyle.Runtime(Name, c => c.RestyleDevToolDialogs);

    public static bool TabsPrefix(GuiComposer composer, GuiTab[] tabs, ElementBounds bounds, Action<int, GuiTab> onTabClicked, string key,
        ref GuiComposer __result)
    {
        if (composer is null || tabs is null || bounds is null || !UixDevToolTabsLayout.IsDevToolComposer(composer.DialogName)
            || Runtime() is null)
        {
            return true;
        }
        try
        {
            if (!composer.Composed)
            {
                composer.AddInteractiveElement(new UixDevToolTabs(composer.Api, tabs, bounds, onTabClicked), key);
            }
            __result = composer;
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
/// The themed vertical tabs of the developer tool dialogs: vanilla's tabs, bounds, handler, key and keyboard (Up / Down) with vanilla's
/// geometry (<see cref="UixDevToolTabsLayout"/>: right-aligned at the window's left edge, 25-unit rows, 5-unit spacing, padding-top),
/// drawn at render time as a rail panel (the window card look: class <see cref="UixCardStyles.DefaultClass"/>, elevation 0 like the
/// restyled dialog background; square right corners) holding one <see cref="UixNavigationStyles.ItemClass"/> /
/// <see cref="UixNavigationStyles.ItemSelectedClass"/> item per tab, with hover and pressed states (wash in place, label moves 1 px).
/// Labels: the theme font (base size, button weight), fitted with an ellipsis to the tab. Clicks activate on press like vanilla, through
/// the same hit test as the hover. No runtime at compose, or any failure → vanilla's textures and hit test inside the same bounds.
/// </summary>
internal sealed class UixDevToolTabs : GuiElementVerticalTabs
{
    private readonly UixTextTexture[] labels;
    private readonly AnimatedValue<float>[] hover;
    private readonly AnimatedValue<float>[] press;
    private readonly double[] paddingTops;
    private UixTheme? texturesTheme;
    private float texturesScale;
    private int texturesGeneration = -1;
    private double themedWidth;
    private bool themed;
    private int pressedIndex = UixDevToolTabsLayout.NoHit;

    public UixDevToolTabs(ICoreClientAPI capi, GuiTab[] tabs, ElementBounds bounds, Action<int, GuiTab> onTabClicked)
        // Vanilla AddVerticalTabs fonts: the fallback look stays vanilla's.
        : base(capi, tabs, CairoFont.WhiteDetailText().WithFontSize(17f),
            CairoFont.WhiteDetailText().WithFontSize(17f).WithColor(GuiStyle.ActiveButtonTextColor), bounds, onTabClicked)
    {
        labels = tabs.Select(_ => new UixTextTexture(capi)).ToArray();
        hover = tabs.Select(_ => AnimatedValue.Float(0f)).ToArray();
        press = tabs.Select(_ => AnimatedValue.Float(0f)).ToArray();
        paddingTops = tabs.Select(t => t?.PaddingTop ?? 0.0).ToArray();
    }

    /// <summary>
    /// Whether the BetterUIX look and hit test are active: composed themed, and the restyle still runs (switch on, runtime up, not
    /// failed this session), so the drawn tabs and the clicked tabs always agree.
    /// </summary>
    public bool IsThemed => themed && DevToolTabsPatch.Runtime() is not null;

    private static float UnitScale => UixPixel.SafeScale(RuntimeEnv.GUIScale);

    internal static CairoFont LabelFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    // ---------- Compose ----------

    public override void ComposeTextElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Vanilla textures and tab widths first: the fallback look, and vanilla's width is the themed minimum.
        base.ComposeTextElements(ctxStatic, surfaceStatic);
        themed = false;
        if (DevToolTabsPatch.Runtime() is not { } runtime)
        {
            return;
        }
        try
        {
            GenerateTextures(runtime.Theme);
            themed = true;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(DevToolTabsPatch.Name, ex);
        }
    }

    private void GenerateTextures(UixTheme theme)
    {
        float scale = UnitScale;
        CairoFont font = LabelFont(theme);
        double paddingX = UixNavigationStyles.TabPaddingX(theme) * scale;
        double panelPadding = UixDevToolTabsLayout.PanelPadding * scale;
        double widest = 0;
        int vanillaWidth = 0;
        for (int i = 0; i < tabs.Length; i++)
        {
            widest = Math.Max(widest, UixTextTexture.Measure(tabs[i]?.Name ?? "", font).Width);
            vanillaWidth = Math.Max(vanillaWidth, tabWidths[i]);
        }
        themedWidth = UixDevToolTabsLayout.TabWidth(vanillaWidth, widest, paddingX, panelPadding, Bounds.InnerWidth);
        float room = (float)UixDevToolTabsLayout.LabelRoom(themedWidth, paddingX, panelPadding);
        for (int i = 0; i < tabs.Length; i++)
        {
            string shown = UixTextFit.Truncate(tabs[i]?.Name ?? "", room, s => UixTextTexture.Measure(s, font).Width);
            labels[i].Generate(shown, font);
        }
        texturesTheme = theme;
        texturesScale = scale;
        texturesGeneration = UixStyleRegistry.Generation;
    }

    // ---------- Input (activation on press, like vanilla) ----------

    private int HitTest(int mouseX, int mouseY)
    {
        float scale = UnitScale;
        return UixDevToolTabsLayout.HitTest(mouseX - Bounds.absX, mouseY - Bounds.absY, Bounds.InnerWidth, themedWidth, paddingTops,
            UixDevToolTabsLayout.TabHeight * scale, UixDevToolTabsLayout.TabSpacing * scale);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!IsThemed)
        {
            base.OnMouseDownOnElement(capi, args);
            return;
        }
        int hit = HitTest(args.X, args.Y);
        if (hit < 0 || hit >= tabs.Length)
        {
            return;
        }
        pressedIndex = args.Button == EnumMouseButton.Left ? hit : UixDevToolTabsLayout.NoHit;
        // Vanilla: any button selects the tab (sound, handler; the editors recompose from the handler).
        SetValue(hit);
        args.Handled = true;
    }

    // ---------- Render ----------

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (themed && DevToolTabsPatch.Runtime() is { } runtime)
        {
            try
            {
                RenderThemed(runtime, deltaTime);
                return;
            }
            catch (Exception ex)
            {
                LegacyRestyle.Fail(DevToolTabsPatch.Name, ex);
                themed = false;
            }
        }
        base.RenderInteractiveElements(deltaTime);
    }

    private void RenderThemed(UixRuntime runtime, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        float scale = UnitScale;
        if (!ReferenceEquals(theme, texturesTheme) || scale != texturesScale || texturesGeneration != UixStyleRegistry.Generation)
        {
            GenerateTextures(theme);
        }
        if (tabs.Length == 0)
        {
            return;
        }

        float z = UixZ.Base;
        float x0 = (float)Bounds.renderX;
        float y0 = (float)Bounds.renderY;
        float right = x0 + (float)Bounds.InnerWidth;
        float width = (float)themedWidth;
        float tabHeight = (float)(UixDevToolTabsLayout.TabHeight * scale);
        float spacing = (float)(UixDevToolTabsLayout.TabSpacing * scale);
        float panelPadding = (float)(UixDevToolTabsLayout.PanelPadding * scale);
        float labelPadding = UixNavigationStyles.TabPaddingX(theme) * scale;

        // Rail panel: the window card look, square on the window side.
        float firstTop = y0 + (float)UixDevToolTabsLayout.TabTop(paddingTops, 0, tabHeight, spacing);
        float lastBottom = y0 + (float)UixDevToolTabsLayout.TabTop(paddingTops, tabs.Length - 1, tabHeight, spacing) + tabHeight;
        UixVisual card = UixStyleRegistry.Resolve(UixCardStyles.DefaultClass, theme).Normal with { Elevation = 0f };
        UixShapeStyle panel = card.ToShapeStyle(UixDevToolTabsLayout.PanelRect(right, width, firstTop, lastBottom, panelPadding), theme, scale);
        runtime.Shapes.Draw(panel with { Radii = UixDevToolTabsLayout.PanelRadii(card.Radius * scale) }, z);

        UixMotion motion = theme.Motion;
        System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        float fast = motion.Seconds(UixDuration.Fast);
        int hit = HitTest(api.Input.MouseX, api.Input.MouseY);
        if (!UixSafeApi.IsLeftMouseDown(api))
        {
            pressedIndex = UixDevToolTabsLayout.NoHit;
        }
        UixStateStyles item = UixStyleRegistry.Resolve(UixNavigationStyles.ItemClass, theme);
        UixStateStyles selected = UixStyleRegistry.Resolve(UixNavigationStyles.ItemSelectedClass, theme);
        for (int i = 0; i < tabs.Length; i++)
        {
            hover[i].AnimateTo(hit == i ? 1f : 0f, fast, easing);
            hover[i].Update(deltaTime);
            press[i].AnimateTo(UixItemStates.PressTarget(i, pressedIndex, hit), fast, easing);
            press[i].Update(deltaTime);
            bool active = tabs[i]?.Active == true;
            UixVisual visual = UixItemStates.Blend(active ? selected : item, hover[i].Value, press[i].Value);

            float top = y0 + (float)UixDevToolTabsLayout.TabTop(paddingTops, i, tabHeight, spacing);
            UixRect rect = UixDevToolTabsLayout.ItemRect(right, width, top, tabHeight, panelPadding);
            // Composite item (2026-12-08 decision): the wash stays in place, only the label moves when pressed.
            runtime.Shapes.Draw((visual with { OffsetY = 0f }).ToShapeStyle(rect, theme, scale), z);
            UixTextTexture label = labels[i];
            if (!label.IsEmpty)
            {
                float lx = UixPixel.RoundHalfUp(rect.X + labelPadding);
                float ly = UixPixel.RoundHalfUp(rect.Y + (rect.Height - label.Height) * 0.5f) + visual.OffsetPx(scale);
                label.Render(lx, ly, visual.TextColor.MultiplyAlpha(Math.Clamp(visual.Opacity, 0f, 1f)), z);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture label in labels)
        {
            label.Dispose();
        }
    }
}
