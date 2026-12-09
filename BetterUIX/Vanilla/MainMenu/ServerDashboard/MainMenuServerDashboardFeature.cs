using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.ServerDashboard;

/// <summary>
/// The Vintagehosting server dashboard (vanilla <c>GuiScreenServerDashboard</c>, the sidebar's "Game server" screen) in the BetterUIX
/// look (<see cref="UixVanillaUiConfig.ReplaceMainMenuServerDashboard"/>, main-menu gate; registered in <see cref="MainMenuHost"/>'s
/// feature table). A faithful restyle, painted IN PLACE: vanilla keeps composing all of its sub-screens (loading, region / version
/// select, server settings, status dashboard, expired, log) through <c>screenBase</c> with its own element types, keys, handlers and
/// asynchronous status / download probes (which read the elements back with <c>GetButton</c> / <c>GetRichtext</c> / <c>GetDropDown</c>
/// ... and toggle every <see cref="GuiElementTextButton"/> through <c>interactiveElements</c>), so nothing is replaced, moved or re-keyed.
/// <list type="bullet">
/// <item>POSTFIX on the private <c>screenBase(bool)</c> (only this screen type calls it): remembers the new composer (weak).</item>
/// <item>PREFIX on <see cref="GuiComposer.Compose"/>: for a remembered, not yet composed composer, marks its vanilla dialog background
/// (the frame) and its vanilla text buttons (variant / size per <see cref="UixServerDashboardStyles.ButtonVariant"/> and the sub-screen
/// vanilla set in <c>currentScreen</c>), and adds the shared close X (<c>button.close</c>, <see cref="MainMenuUi.GoHome"/>) on the
/// frame's top right corner when the menu runtime runs.</item>
/// <item>Marked <c>GuiElementDialogBackground.ComposeElements</c> PREFIX: the frame painted as the <see cref="UixServerDashboardStyles.FrameClass"/>
/// card at vanilla's geometry instead of the dirt pattern.</item>
/// <item>Marked <c>GuiElementTextButton.ComposeElements</c> POSTFIX: vanilla's normal / hover / pressed / disabled textures re-baked in
/// the <c>button.*</c> look (the disabled one opaque over the frame colour, so vanilla's draw order shows the class's Disabled state);
/// bounds, input, sounds and Enabled stay vanilla's.</item>
/// <item>FINALIZERS on <c>GuiScreen</c>'s render and input methods (crash containment, <see cref="MainMenuScreenGuard.Contain"/>): while a
/// decorated composer shows, an exception that passed through BetterUIX code (the close X, its tooltip) switches the feature off, takes
/// the close X out and recomposes the composer in vanilla's look; vanilla's own exceptions pass through unchanged.</item>
/// </list>
/// Not restyled (vanilla look kept): static and rich text, the yellow notice overlay, text inputs, the text area, dropdowns, switches,
/// the copy icon buttons, hover texts and the (unreachable) log screen's inset / scrollbar. Any exception logs once
/// (<see cref="MainMenuScreenGuard.Report"/>) and switches the feature off for the activation: later composes draw vanilla's.
/// </summary>
internal static class MainMenuServerDashboardFeature
{
    public const string Name = "main menu server dashboard restyle";

    private static readonly object Marker = new();

    private static ConditionalWeakTable<GuiComposer, GuiScreenServerDashboard> builds = new();
    private static ConditionalWeakTable<GuiElementDialogBackground, object> frames = new();
    private static ConditionalWeakTable<GuiElementTextButton, ButtonLook> buttons = new();
    private static AccessTools.FieldRef<GuiScreenServerDashboard, string>? currentScreen;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElements;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? normalTexture;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? hoverTexture;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? activeTexture;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? disabledTexture;
    private static AccessTools.FieldRef<GuiElementTextButton, GuiElementStaticText>? normalText;
    private static AccessTools.FieldRef<GuiElement, ICoreClientAPI>? elementApi;

    /// <summary>True after the first failure (logged once): no further restyles this activation, vanilla draws.</summary>
    public static bool Failed { get; private set; }

    private static bool Active => !Failed && MainMenuHost.IsActive;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type dashboard = typeof(GuiScreenServerDashboard);
        MethodInfo? screenBase = AccessTools.DeclaredMethod(dashboard, "screenBase", new[] { typeof(bool) });
        FieldInfo? current = AccessTools.DeclaredField(dashboard, "currentScreen");
        MethodInfo? compose = AccessTools.DeclaredMethod(typeof(GuiComposer), nameof(GuiComposer.Compose), new[] { typeof(bool) });
        MethodInfo? frame = AccessTools.DeclaredMethod(typeof(GuiElementDialogBackground), nameof(GuiElement.ComposeElements),
            new[] { typeof(Context), typeof(ImageSurface) });
        MethodInfo? button = AccessTools.DeclaredMethod(typeof(GuiElementTextButton), nameof(GuiElement.ComposeElements),
            new[] { typeof(Context), typeof(ImageSurface) });
        MethodInfo? render = MainMenuScreenGuard.ScreenRenderMethod();
        MethodInfo[]? input = MainMenuScreenGuard.ScreenInputMethods();

        string? missing = screenBase is null || screenBase.ReturnType != typeof(GuiComposer) ? "GuiScreenServerDashboard.screenBase(bool)"
            : current?.FieldType != typeof(string) ? "GuiScreenServerDashboard.currentScreen"
            : compose is null ? "GuiComposer.Compose(bool)"
            : frame is null ? "GuiElementDialogBackground.ComposeElements"
            : button is null ? "GuiElementTextButton.ComposeElements"
            : render is null || input is null ? "GuiScreen's render / input methods"
            : !ResolveFields(out string? field) ? field
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's server dashboard.", Name, missing);
            return null;
        }
        currentScreen = AccessTools.FieldRefAccess<GuiScreenServerDashboard, string>(current!);

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(screenBase, postfix: new HarmonyMethod(typeof(MainMenuServerDashboardFeature), nameof(ScreenBasePostfix)));
            patched.Add(screenBase!);
            harmony.Patch(compose, prefix: new HarmonyMethod(typeof(MainMenuServerDashboardFeature), nameof(ComposePrefix)));
            patched.Add(compose!);
            harmony.Patch(frame, prefix: new HarmonyMethod(typeof(MainMenuServerDashboardFeature), nameof(FramePrefix)));
            patched.Add(frame!);
            harmony.Patch(button, postfix: new HarmonyMethod(typeof(MainMenuServerDashboardFeature), nameof(ButtonPostfix)));
            patched.Add(button!);
            // The dashboard renders and takes input through GuiScreen's own methods (it overrides neither in 1.22.7).
            foreach (MethodInfo method in input!.Prepend(render!))
            {
                harmony.Patch(method, finalizer: new HarmonyMethod(typeof(MainMenuServerDashboardFeature), nameof(GuardFinalizer)));
                patched.Add(method);
            }
        }
        catch
        {
            // Only this class's own entries: the Mods screen and the in-game host patch the same element methods under the same id.
            VanillaUiPatching.RollBack(harmony, patched, typeof(MainMenuServerDashboardFeature));
            throw;
        }
        return patched;
    }

    /// <summary>Patches removed (or re-applied): forget every composer, mark and the failure.</summary>
    public static void Reset()
    {
        builds = new ConditionalWeakTable<GuiComposer, GuiScreenServerDashboard>();
        frames = new ConditionalWeakTable<GuiElementDialogBackground, object>();
        buttons = new ConditionalWeakTable<GuiElementTextButton, ButtonLook>();
        Failed = false;
    }

    /// <summary>Resolves the vanilla fields the restyle reads; false names the first missing one.</summary>
    private static bool ResolveFields(out string? missing)
    {
        missing = null;
        try
        {
            missing = "GuiComposer.staticElements / interactiveElements";
            staticElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
            interactiveElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("interactiveElements");
            missing = "GuiElementTextButton textures / normalText";
            normalTexture = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("normalTexture");
            hoverTexture = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("hoverTexture");
            activeTexture = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("activeTexture");
            disabledTexture = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("disabledTexture");
            normalText = AccessTools.FieldRefAccess<GuiElementTextButton, GuiElementStaticText>("normalText");
            missing = "GuiElement.api";
            elementApi = AccessTools.FieldRefAccess<GuiElement, ICoreClientAPI>("api");
            missing = null;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Logs the first failure (with the exception) and switches the feature off for the activation. Never throws.</summary>
    private static void Fail(string where, Exception ex)
    {
        Failed = true;
        MainMenuScreenGuard.Report(Name, where, ex);
    }

    // ---------- marking ----------

    private static void ScreenBasePostfix(GuiScreenServerDashboard __instance, GuiComposer __result)
    {
        if (!Active || __result is null)
        {
            return;
        }
        try
        {
            builds.AddOrUpdate(__result, __instance);
        }
        catch (Exception ex)
        {
            Fail("remembering the dashboard composer", ex);
        }
    }

    private static void ComposePrefix(GuiComposer __instance)
    {
        if (!Active || __instance.Composed || !builds.TryGetValue(__instance, out GuiScreenServerDashboard? screen))
        {
            return;
        }
        try
        {
            Decorate(screen, __instance);
        }
        catch (Exception ex)
        {
            Fail("decorating the dashboard", ex);
            RemoveClose(__instance);
        }
    }

    /// <summary>Marks the frame and the text buttons of one dashboard composer and adds the close X (composer still open).</summary>
    private static void Decorate(GuiScreenServerDashboard screen, GuiComposer composer)
    {
        string? sub = currentScreen!(screen);
        GuiElementDialogBackground? frame = null;
        foreach (GuiElement element in staticElements!(composer).Values)
        {
            // Exact vanilla types only: a subclass may draw differently.
            if (element.GetType() == typeof(GuiElementDialogBackground))
            {
                var background = (GuiElementDialogBackground)element;
                frames.AddOrUpdate(background, Marker);
                frame ??= background;
            }
        }
        foreach ((string key, GuiElement element) in interactiveElements!(composer))
        {
            if (element.GetType() == typeof(GuiElementTextButton))
            {
                var button = (GuiElementTextButton)element;
                double vanillaSize = normalText!(button)?.Font?.UnscaledFontsize ?? double.NaN;
                buttons.AddOrUpdate(button, new ButtonLook(UixServerDashboardStyles.ButtonVariant(sub, key),
                    UixServerDashboardStyles.ButtonSize(vanillaSize)));
            }
        }
        if (frame is not null)
        {
            AddClose(screen, composer, frame.Bounds);
        }
    }

    /// <summary>
    /// The shared compact close (<c>button.close</c>, 20 drawn, hit padded to 24) on the frame's top right corner, parented to the frame
    /// so it follows vanilla's recompose: a <see cref="UixButton"/> (Tab reaches it, Enter / Space press it) that goes home like the
    /// other menu windows' close (<see cref="MainMenuUi.GoHome"/>). Only with the menu runtime; once per composer.
    /// </summary>
    private static void AddClose(GuiScreenServerDashboard screen, GuiComposer composer, ElementBounds frame)
    {
        if (composer.GetElement(UixServerDashboardStyles.CloseKey) is not null || !MainMenuUi.TryGetRuntime(composer.Api, out _))
        {
            return;
        }
        UixRect r = UixServerDashboardStyles.CloseRect(frame.fixedWidth);
        ElementBounds bounds = ElementBounds.Fixed(r.X, r.Y, r.Width, r.Height);
        ScreenManager manager = screen.ScreenManager;
        composer.AddUixButton("", () => MainMenuUi.GoHome(manager), bounds, UixButtonVariant.Ghost, UixButtonSize.Sm,
            key: UixServerDashboardStyles.CloseKey, icon: UixIcon.Close);
        if (composer.GetElement(UixServerDashboardStyles.CloseKey) is not UixButton close)
        {
            return;
        }
        close.StyleClass = UixCloseButtonStyles.ClassName;
        close.HitSlop = UixModManagerLayout.CloseHitSlop;
        // Into the frame's coordinates (the composer parented it to its current child box).
        bounds.ParentBounds?.ChildBounds.Remove(bounds);
        bounds.ParentBounds = null;
        frame.WithChild(bounds);
        composer.AddUixTooltipForLast(MainMenuUi.Text("betteruix:controls-modal-close", "Close"));
    }

    /// <summary>
    /// After a failure: takes the close X (and its tooltip) out of the composer again, half-added or composed; a composed composer's
    /// removed elements are disposed (their textures). Never throws.
    /// </summary>
    private static void RemoveClose(GuiComposer composer)
    {
        try
        {
            if (staticElements is null || interactiveElements is null || composer.GetElement(UixServerDashboardStyles.CloseKey) is not { } close)
            {
                return;
            }
            Dictionary<string, GuiElement> interactive = interactiveElements(composer);
            Dictionary<string, GuiElement> statics = staticElements(composer);
            // The close and the tooltip that targets it (added right after it; vanilla's dashboard adds no tooltips of ours).
            var removed = new List<GuiElement>();
            foreach (string key in interactive.Where(kv => ReferenceEquals(kv.Value, close) || kv.Value is UixTooltip).Select(kv => kv.Key).ToList())
            {
                removed.Add(interactive[key]);
                interactive.Remove(key);
                statics.Remove(key);
            }
            close.Bounds.ParentBounds?.ChildBounds.Remove(close.Bounds);
            if (composer.Composed)
            {
                foreach (GuiElement element in removed)
                {
                    element.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: removing the close button after the failure failed: {1}", Name, ex.Message);
        }
    }

    // ---------- crash containment ----------

    /// <summary>
    /// Render / input crash containment while a decorated dashboard composer shows (<see cref="MainMenuScreenGuard.Contain"/>): an
    /// exception that passed through BetterUIX code (our close X, its tooltip, our compose patches) switches the feature off, takes the
    /// close X out and recomposes the composer, so vanilla paints its frame and buttons again; anything else passes through unchanged.
    /// </summary>
    private static Exception? GuardFinalizer(GuiScreen __instance, Exception? __exception)
    {
        if (__exception is null || Failed || __instance is not GuiScreenServerDashboard || __instance.ElementComposer is not { } composer
            || !builds.TryGetValue(composer, out _))
        {
            return __exception;
        }
        return MainMenuScreenGuard.Contain(Name, __exception, () =>
        {
            Fail("drawing or handling input on the dashboard", __exception);
            RemoveClose(composer);
            if (composer.Composed)
            {
                composer.ReCompose();
            }
        });
    }

    // ---------- frame ----------

    private static bool FramePrefix(GuiElementDialogBackground __instance, Context __0, bool ___withTitlebar)
    {
        if (!Active || !frames.TryGetValue(__instance, out _))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            double top = ___withTitlebar ? GuiElement.scaled(GuiStyle.TitleBarHeight) : 0.0;
            double w = b.OuterWidth;
            double h = b.OuterHeight - top - 1.0;
            if (w <= 0 || h <= 0)
            {
                return false;
            }
            ModsPaint.Fill(__0, FrameVisual(MainMenuUi.Theme), b.bgDrawX, b.bgDrawY + top, w, h);
            return false;
        }
        catch (Exception ex)
        {
            Fail("painting the window frame", ex);
            return true;
        }
    }

    /// <summary>The frame card (no elevation: a baked Cairo fill has no shadow pass).</summary>
    private static UixVisual FrameVisual(UixTheme theme)
        => UixStyleRegistry.Resolve(UixServerDashboardStyles.FrameClass, theme).Normal with { Elevation = 0f };

    // ---------- text buttons ----------

    private static void ButtonPostfix(GuiElementTextButton __instance)
    {
        if (!Active || !buttons.TryGetValue(__instance, out ButtonLook? look))
        {
            return;
        }
        try
        {
            ICoreClientAPI api = elementApi!(__instance);
            UixTheme theme = MainMenuUi.Theme;
            ElementBounds b = __instance.Bounds;
            int w = Math.Max(1, (int)b.OuterWidth);
            int h = Math.Max(1, (int)b.OuterHeight);
            UixStateStyles styles = UixButtonStyles.WithSizeRadius(
                UixStyleRegistry.Resolve(UixButtonStyles.ClassName(look.Variant), theme), look.Size, theme);
            float fontSize = UixButtonStyles.Metrics(look.Size, theme).FontSize;
            string text = __instance.Text ?? "";
            Bake(api, theme, styles.Normal, null, text, w, h, fontSize, ref normalTexture!(__instance));
            Bake(api, theme, styles.Hover, null, text, w, h, fontSize, ref hoverTexture!(__instance));
            Bake(api, theme, styles.Active, null, text, w, h, fontSize, ref activeTexture!(__instance));
            // Vanilla draws the disabled texture OVER the normal one: opaque over the frame colour, it shows the Disabled state alone.
            Bake(api, theme, styles.Disabled, FrameVisual(theme), text, w, h, fontSize, ref disabledTexture!(__instance));
        }
        catch (Exception ex)
        {
            Fail("painting the buttons", ex);
        }
    }

    private static void Bake(ICoreClientAPI api, UixTheme theme, UixVisual visual, UixVisual? backdrop, string text, int w, int h,
        float fontSize, ref LoadedTexture texture)
    {
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using (var ctx = new Context(surface))
        {
            if (backdrop is { } under)
            {
                ModsPaint.Fill(ctx, under with { Radius = visual.Radius, BorderWidth = 0f, Opacity = 1f }, 0, 0, w, h);
            }
            ModsPaint.Fill(ctx, visual with { Elevation = 0f }, 0, 0, w, h);
            UixColor color = visual.TextColor.MultiplyAlpha(Math.Clamp(visual.Opacity, 0f, 1f));
            UixFontWeight weight = theme.Typography.ButtonWeight;
            var fonts = new Dictionary<float, CairoFont>();
            CairoFont FontAt(float size)
            {
                if (!fonts.TryGetValue(size, out CairoFont? font))
                {
                    font = ModsPaint.Font(theme, size, weight, color);
                    fonts[size] = font;
                }
                return font;
            }
            float room = (float)Math.Max(0, w - 2 * UixServerDashboardStyles.LabelInset * ModsPaint.Scale);
            UixFittedText fit = UixTextFit.DisplayLabel(text, room, fontSize, theme.Typography.Sizes.Xs,
                (s, size) => (float)ModsPaint.Width(FontAt(size), s));
            ModsPaint.LineCentred(ctx, FontAt(fit.FontSize), fit.Text, 0, 0, w, h);
        }
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
    }

    /// <summary>The look one vanilla text button is repainted with.</summary>
    private sealed record ButtonLook(UixButtonVariant Variant, UixButtonSize Size);
}
