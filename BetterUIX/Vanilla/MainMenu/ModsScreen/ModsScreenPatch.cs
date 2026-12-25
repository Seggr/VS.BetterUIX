using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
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
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// The screen part of the Mods screen restyle (FEAT-0063), all paint only.
/// <list type="bullet">
/// <item><c>GuiScreenMods.InitGui</c> POSTFIX after <c>bettermods</c> (BetterMods' Decorate has run and composed): when BetterMods
/// decorated the screen (its tab strip is there), marks the dialog background, the list inset, the list's scrollbar, the small text
/// buttons and the profile tabs of THIS composer; adds the notice banners (<see cref="ModsNoticeBanners"/>); then recomposes once the
/// way BetterMods does (dirty, calc, compose; scrollbar heights). No geometry changes (the detail pane was removed on user request,
/// 2026-12-05: the list keeps its full width and BetterMods' card tooltip is untouched).</item>
/// <item>Marked <c>GuiElementDialogBackground</c> / <c>GuiElementInset</c> compose PREFIXES: the window shell (the converted dialogs'
/// card look) and the list well; marked <c>GuiElementTextButton.ComposeElements</c> POSTFIX: the button textures re-baked as
/// <c>button.outline</c> (Apply Profile and Update all <c>button.primary</c>); input, text and bounds stay vanilla's. A render PREFIX
/// draws the disabled look of buttons that ask for it (<see cref="ElementLookOptions.DisabledLook"/>).</item>
/// <item>Marked <c>GuiElementScrollbar</c> (vanilla's <c>"scrollbar"</c> key, still a vanilla <see cref="GuiElementScrollbar"/>) PREFIXES
/// on ComposeElements / RecomposeHandle (bounds only, nothing baked) and RenderInteractiveElements: the BetterUIX scrollbar look
/// (<see cref="UixScrollbar.DrawThemed"/>: the <see cref="UixScrollbar"/> / global restyle geometry and <see cref="UixLegacyStyles"/>
/// colours); values, wheel, drag and BetterMods' scroll capture / restore stay vanilla's.</item>
/// <item>BetterMods' profile tab strip render POSTFIX: the active profile's dot (<c>mods.profiletab.applied</c>).</item>
/// </list>
/// </summary>
internal static class ModsScreenPatch
{
    public const string Part = "screen restyle";
    public const string ShellPart = "window shell";
    public const string ButtonPart = "button restyle";
    public const string TabsPart = "active profile dot";
    public const string ScrollbarPart = "scrollbar restyle";

    private static AccessTools.FieldRef<GuiScreenMods, ElementBounds>? listBounds;
    private static AccessTools.FieldRef<GuiScreenMods, ElementBounds>? clippingBounds;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElements;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? interactiveElements;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? buttonNormal;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? buttonHover;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? buttonActive;
    private static AccessTools.FieldRef<GuiElementTextButton, LoadedTexture>? buttonDisabled;
    private static AccessTools.FieldRef<GuiElement, ICoreClientAPI>? elementApi;
    private static ConditionalWeakTable<GuiElementTextButton, object> primary = new();
    private static ConditionalWeakTable<GuiElementScrollbar, AnimatedValue<float>> scrollbarHovers = new();
    private static (int Size, int Version, int Texture, ICoreClientAPI? Api) dot;
    private static readonly List<(MethodBase Original, MethodInfo Patch, bool Prefix)> SharedPatches = new();
    private static Harmony? sharedHarmony;

    // ---------- shared vanilla methods (dialog background, inset, text button) ----------

    /// <summary>
    /// Patches the vanilla draw methods the in-game host (<see cref="VanillaUiHost"/>, same Harmony id) may patch too. They are
    /// NOT returned to <see cref="MainMenuHost"/> but managed here: removed one by one in <see cref="Reset"/> (the in-game restyle
    /// prefixes stay). Both hosts remove only their own recorded entries (<see cref="VanillaUiPatching.Unpatch"/>, TODO-0295), so the
    /// in-game host's disposal (leaving a world) leaves these in place; <see cref="EnsureShared"/> still re-applies them whenever the
    /// screen is built, in case another mod removed them (e.g. <c>UnpatchAll</c>).
    /// </summary>
    public static void ApplyShared(Harmony harmony, MethodBase dialogBackground, MethodBase inset, MethodBase textButton,
        MethodBase scrollbarCompose, MethodBase scrollbarRecompose, MethodBase scrollbarRender)
    {
        sharedHarmony = harmony;
        SharedPatches.Clear();
        SharedPatches.Add((dialogBackground, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(DialogBackgroundPrefix)), true));
        SharedPatches.Add((inset, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(InsetPrefix)), true));
        SharedPatches.Add((textButton, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(TextButtonPostfix)), false));
        if (buttonDisabled is not null && AccessTools.DeclaredMethod(typeof(GuiElementTextButton), nameof(GuiElementTextButton.RenderInteractiveElements),
            new[] { typeof(float) }) is { } textButtonRender)
        {
            SharedPatches.Add((textButtonRender, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(TextButtonRenderPrefix)), true));
        }
        SharedPatches.Add((scrollbarCompose, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(ScrollbarComposePrefix)), true));
        SharedPatches.Add((scrollbarRecompose, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(ScrollbarRecomposePrefix)), true));
        SharedPatches.Add((scrollbarRender, AccessTools.DeclaredMethod(typeof(ModsScreenPatch), nameof(ScrollbarRenderPrefix)), true));
        EnsureShared();
    }

    /// <summary>
    /// Re-applies the shared patches if another owner of the id removed them, for a screen other than the Mods screen (BetterMods'
    /// popups): a failure switches the shell, button and scrollbar parts off (logged once) and returns false.
    /// </summary>
    internal static bool TryEnsureShared()
    {
        try
        {
            EnsureShared();
            return true;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ShellPart, ex);
            ModsScreenState.Fail(ButtonPart, ex);
            ModsScreenState.Fail(ScrollbarPart, ex);
            return false;
        }
    }

    /// <summary>
    /// Adds one more self-managed shared patch (a vanilla method the in-game host patches under the same id too, e.g. the BetterMods
    /// config editor's switch restyle) and applies it. Throws when the shared patches are not applied or on a Harmony failure.
    /// </summary>
    internal static void AddShared(MethodBase original, MethodInfo patch, bool prefix)
    {
        if (sharedHarmony is null)
        {
            throw new InvalidOperationException("the Mods screen's shared patches are not applied");
        }
        if (!SharedPatches.Any(p => p.Original == original && p.Patch == patch))
        {
            SharedPatches.Add((original, patch, prefix));
        }
        EnsureShared();
    }

    /// <summary>Takes back <see cref="AddShared"/>, also when it threw: a patch that stays listed would fail again on every screen. Never throws.</summary>
    internal static void DropShared(MethodBase original, MethodInfo patch)
    {
        SharedPatches.RemoveAll(p => p.Original == original && p.Patch == patch);
        if (sharedHarmony is { } harmony)
        {
            BetterModsPatcher.Unpatch(harmony, new[] { (original, patch) });
        }
    }

    /// <summary>Re-applies a shared patch another owner of the id removed. Throws on a Harmony failure (callers log).</summary>
    private static void EnsureShared()
    {
        if (sharedHarmony is not { } harmony)
        {
            return;
        }
        foreach ((MethodBase original, MethodInfo patch, bool prefix) in SharedPatches)
        {
            Patches? info = Harmony.GetPatchInfo(original);
            IEnumerable<Patch> present = info is null ? Array.Empty<Patch>() : prefix ? info.Prefixes : info.Postfixes;
            if (present.Any(p => p.PatchMethod == patch && p.owner == harmony.Id))
            {
                continue;
            }
            var method = new HarmonyMethod(patch);
            harmony.Patch(original, prefix: prefix ? method : null, postfix: prefix ? null : method);
        }
    }

    private static void RemoveShared()
    {
        if (sharedHarmony is { } harmony)
        {
            foreach ((MethodBase original, MethodInfo patch, _) in SharedPatches)
            {
                try
                {
                    harmony.Unpatch(original, patch);
                }
                catch (Exception ex)
                {
                    ModsScreenState.Logger.Warning("[BetterUIX] Mods screen restyle: could not remove the patch of {0}.{1}: {2}",
                        original.DeclaringType?.Name, original.Name, ex.Message);
                }
            }
        }
        SharedPatches.Clear();
        sharedHarmony = null;
    }

    /// <summary>Resolves the vanilla fields the screen part reads (false: nothing of the screen is patched).</summary>
    public static bool ResolveFields(ILogger logger)
    {
        try
        {
            listBounds = AccessTools.FieldRefAccess<GuiScreenMods, ElementBounds>("listBounds");
            clippingBounds = AccessTools.FieldRefAccess<GuiScreenMods, ElementBounds>("clippingBounds");
            staticElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
            interactiveElements = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("interactiveElements");
            elementApi = AccessTools.FieldRefAccess<GuiElement, ICoreClientAPI>("api");
            ResolveButtonFields(logger);
            return true;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: GuiScreenMods / GuiComposer do not look like 1.22.7 ({0}); only the cards are restyled.", ex.Message);
            return false;
        }
    }

    /// <summary>The text button's textures. Without them only the buttons keep the game's look, or only the disabled ones.</summary>
    private static void ResolveButtonFields(ILogger logger)
    {
        buttonNormal = buttonHover = buttonActive = buttonDisabled = null;
        try
        {
            AccessTools.FieldRef<GuiElementTextButton, LoadedTexture> normal = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("normalTexture");
            buttonHover = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("hoverTexture");
            buttonActive = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("activeTexture");
            buttonNormal = normal;
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: GuiElementTextButton does not look like 1.22.7; the buttons keep the game's look: {0}", ex.Message);
            return;
        }
        try
        {
            buttonDisabled = AccessTools.FieldRefAccess<GuiElementTextButton, LoadedTexture>("disabledTexture");
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Mods screen restyle: GuiElementTextButton does not look like 1.22.7; disabled buttons keep the game's look: {0}", ex.Message);
        }
    }

    // ---------- InitGui ----------

    public static void InitGuiPostfix(GuiScreenMods __instance)
    {
        // The title bar / close X is its own part: it still runs when the restyle is off for the activation (failed earlier).
        bool restyle = ModsScreenState.Active(Part);
        if ((!restyle && !ModsScreenState.Active(ModManagerLayout.TitlePart)) || ModsScreenState.Bridge is not { } bridge || listBounds is null)
        {
            return;
        }
        GuiComposer? composer = __instance.ElementComposer;
        if (composer is null || !composer.Composed || composer.GetElement(bridge.TabsKey) is null)
        {
            // BetterMods did not decorate this screen (it fell back to vanilla): BetterUIX leaves it alone too.
            return;
        }
        if (!restyle)
        {
            AddTitleOnly(__instance, composer);
            return;
        }
        ModsScreenState.Screen = __instance;
        bool layoutFailed = false;
        try
        {
            try
            {
                EnsureShared();
            }
            catch (Exception ex)
            {
                ModsScreenState.Fail(ShellPart, ex);
                ModsScreenState.Fail(ButtonPart, ex);
                ModsScreenState.Fail(ScrollbarPart, ex);
            }
            Decorate(__instance, composer, bridge, ref layoutFailed);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(Part, ex);
            try
            {
                if (!composer.Composed)
                {
                    composer.Compose(focusFirstElement: false);
                }
            }
            catch (Exception recompose)
            {
                ModsScreenState.Logger.Warning("[BetterUIX] Mods screen restyle: recomposing after the failure failed: {0}", recompose.Message);
            }
            // The restyle failed on this build: the window still gets its close X (not over a layout that failed or applied).
            if (!layoutFailed && !ModManagerLayout.RowMode)
            {
                AddTitleOnly(__instance, composer);
            }
        }
    }

    /// <summary>
    /// The title bar / close X alone (<see cref="ModManagerLayout.AddTitleStrip"/>) on a screen the restyle does not decorate (the
    /// restyle part is off, or it failed on this build): opens the composer, adds it and recomposes the way BetterMods does. Never throws.
    /// </summary>
    private static void AddTitleOnly(GuiScreenMods screen, GuiComposer composer)
    {
        try
        {
            if (!TryFrame(screen, composer, out ElementBounds? clip, out ElementBounds? list, out _, out ElementBounds? content,
                out ElementBounds? background, out GuiElementScrollbar? scrollbar))
            {
                return;
            }
            bool wasComposed = composer.Composed;
            composer.Composed = false;
            if (!ModManagerLayout.AddTitleStrip(screen, composer, background, content, interactiveElements!(composer), staticElements!(composer)))
            {
                composer.Composed = wasComposed;
                return;
            }
            Recompose(composer, list, clip, scrollbar);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.TitlePart, ex);
            try
            {
                if (!composer.Composed)
                {
                    composer.Compose(focusFirstElement: false);
                }
            }
            catch (Exception recompose)
            {
                ModsScreenState.Logger.Warning("[BetterUIX] Mods screen title bar: recomposing after the failure failed: {0}", recompose.Message);
            }
        }
    }

    /// <summary>The screen's frame (vanilla dialogBase: background, content, inset, clip, list; the list scrollbar), or false.</summary>
    private static bool TryFrame(GuiScreenMods screen, GuiComposer composer, [NotNullWhen(true)] out ElementBounds? clip,
        [NotNullWhen(true)] out ElementBounds? list, [NotNullWhen(true)] out ElementBounds? inset, [NotNullWhen(true)] out ElementBounds? content,
        [NotNullWhen(true)] out ElementBounds? background, [NotNullWhen(true)] out GuiElementScrollbar? scrollbar)
    {
        clip = clippingBounds!(screen);
        list = listBounds!(screen);
        inset = clip?.ParentBounds;
        content = inset?.ParentBounds;
        background = content?.ParentBounds;
        scrollbar = composer.GetScrollbar("scrollbar");
        return clip is not null && list is not null && inset is not null && content is not null && background is not null && scrollbar is not null
            && !ReferenceEquals(background, composer.Bounds);
    }

    /// <summary>BetterMods' own recompose sequence (ModsScreenProfileUi.Decorate): dirty, calculate, compose; then the scrollbar's heights.</summary>
    private static void Recompose(GuiComposer composer, ElementBounds list, ElementBounds clip, GuiElementScrollbar scrollbar)
    {
        composer.Bounds.MarkDirtyRecursive();
        composer.Bounds.CalcWorldBounds();
        composer.Compose(focusFirstElement: false);
        list.CalcWorldBounds();
        clip.CalcWorldBounds();
        scrollbar.SetHeights((float)clip.fixedHeight, (float)list.fixedHeight);
    }

    /// <summary>The cell list's clip (vanilla's <c>clippingBounds</c> of the screen), or null when it cannot be read.</summary>
    internal static ElementBounds? ListClip(GuiScreenMods screen)
    {
        try
        {
            return clippingBounds is null ? null : clippingBounds(screen);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// The restyle of one screen build. <paramref name="layoutFailed"/>: the mod manager layout threw part-way on this build (the caller
    /// reads it even when this throws later).
    /// </summary>
    private static void Decorate(GuiScreenMods screen, GuiComposer composer, BetterModsBridge bridge, ref bool layoutFailed)
    {
        // A new screen build: the shared text tooltip of the previous one goes (it may still hold its textures).
        ModsTooltipHost.Reset();
        if (!TryFrame(screen, composer, out ElementBounds? clip, out ElementBounds? list, out ElementBounds? inset, out ElementBounds? content,
            out ElementBounds? background, out GuiElementScrollbar? scrollbar))
        {
            ModsScreenState.Logger.Notification("[BetterUIX] Mods screen restyle: the screen's layout is not the expected one; only the cards are restyled.");
            return;
        }

        foreach (GuiElement element in staticElements!(composer).Values.ToArray())
        {
            if (element.GetType() == typeof(GuiElementDialogBackground) || element.GetType() == typeof(GuiElementInset))
            {
                ModsScreenState.Mark(element);
            }
        }
        foreach ((string key, GuiElement element) in interactiveElements!(composer).ToArray())
        {
            if (element.GetType() == typeof(GuiElementTextButton))
            {
                var button = (GuiElementTextButton)element;
                ModsScreenState.Mark(button);
                if (key == bridge.ApplyButtonKey || (key == bridge.UpdateButtonKey && (bridge.UpdateButtonInstalls ?? button.Text == "Update all")))
                {
                    primary.AddOrUpdate(button, key);
                }
            }
            else if (element.GetType() == bridge.ProfileTabsType)
            {
                ModsScreenState.Mark(element);
            }
        }
        // Only vanilla's own scrollbar type (a subclass may draw differently); the element, key and handlers stay vanilla's.
        if (scrollbar.GetType() == typeof(GuiElementScrollbar))
        {
            ModsScreenState.Mark(scrollbar);
        }
        // BetterMods 1.2.8+'s own close X: painted with the shared close recipe on the recompose below (BetterModsCloseRestyle).
        if (bridge.OwnClose(composer) is { } ownClose)
        {
            ModsScreenState.Mark(ownClose);
        }

        composer.Composed = false;
        // The mod manager layout (variant C): moves BetterMods' elements and adds its own; false = BetterMods' arrangement stays.
        bool laidOut = ModManagerLayout.TryApply(screen, composer, bridge, background, content, inset, clip, list, scrollbar,
            interactiveElements!(composer), staticElements!(composer), out bool failed);
        layoutFailed = failed;
        if (!laidOut && !failed)
        {
            // BetterMods' arrangement stays (its native layout, or its classic one): the window still gets the title bar and close X of
            // the Worlds / Settings windows (the content box moves down as one block, or the X alone over the corner; never throws). Not
            // over a layout that threw part-way: its elements may already have moved (the next build falls back cleanly).
            ModManagerLayout.AddTitleStrip(screen, composer, background, content, interactiveElements!(composer), staticElements!(composer));
        }
        // Not over BetterMods' native layout: its banner padding would cover BetterMods' own chips.
        if (ModsScreenState.Active(ModsNoticeBanners.Part) && !BetterModsNativeLayout.IsActiveOn(composer))
        {
            ElementBounds bannerBounds = ElementBounds.Fixed(EnumDialogArea.LeftTop, 0, 0, 0, 0);
            composer.AddInteractiveElement(new ModsNoticeBanners(composer.Api, bannerBounds, composer, bridge.NoticeKey, bridge.SelfNoticeKey),
                ModsNoticeBanners.Key);
            ReParent(composer, bannerBounds, content);
        }

        Recompose(composer, list, clip, scrollbar);
    }

    private static void ReParent(GuiComposer composer, ElementBounds bounds, ElementBounds parent)
    {
        composer.Bounds.ChildBounds.Remove(bounds);
        bounds.ParentBounds = null;
        parent.WithChild(bounds);
    }

    // ---------- shell ----------

    public static bool DialogBackgroundPrefix(GuiElementDialogBackground __instance, Context __0, ImageSurface __1, bool ___withTitlebar)
    {
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(ShellPart))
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
            UixVisual surface = ModsScreenState.LookOf(__instance) is { } look
                ? UixStyleRegistry.Resolve(look.Class, MainMenuUi.Theme).Normal
                : UixLegacyStyles.DialogBackground(MainMenuUi.Theme, shade: false, __instance.Alpha, 0f).Surface;
            ModsPaint.Fill(__0, surface, b.bgDrawX, b.bgDrawY + top, w, h);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ShellPart, ex);
            return true;
        }
    }

    public static bool InsetPrefix(GuiElementInset __instance, Context __0, float ___brightness)
    {
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(ShellPart))
        {
            return true;
        }
        try
        {
            ElementBounds b = __instance.Bounds;
            b.CalcWorldBounds();
            UixVisual well = ModsScreenState.LookOf(__instance) is { } look
                ? UixStyleRegistry.Resolve(look.Class, MainMenuUi.Theme).Normal
                : UixLegacyStyles.Inset(MainMenuUi.Theme, ___brightness);
            ModsPaint.Fill(__0, well, b.drawX, b.drawY, b.OuterWidth, b.OuterHeight);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ShellPart, ex);
            return true;
        }
    }

    // ---------- small text buttons ----------

    public static void TextButtonPostfix(GuiElementTextButton __instance)
    {
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(ButtonPart) || buttonNormal is null)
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
            ElementLook? look = ModsScreenState.LookOf(__instance);
            string cls = look?.Class ?? (primary.TryGetValue(__instance, out _)
                ? UixButtonStyles.ClassName(UixButtonVariant.Primary) : UixButtonStyles.ClassName(UixButtonVariant.Outline));
            UixStateStyles styles = UixStyleRegistry.Resolve(cls, theme);
            string text = __instance.Text ?? "";
            float size = look?.FontSize ?? theme.Typography.Sizes.Sm;
            Bake(api, theme, styles.Normal, text, w, h, size, ref buttonNormal(__instance));
            Bake(api, theme, styles.Hover, text, w, h, size, ref buttonHover!(__instance));
            Bake(api, theme, styles.Active, text, w, h, size, ref buttonActive!(__instance));
            if (buttonDisabled is not null && look?.Has(ElementLookOptions.DisabledLook) == true)
            {
                Bake(api, theme, styles.Disabled, text, w, h, size, ref buttonDisabled(__instance));
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ButtonPart, ex);
        }
    }

    /// <summary>
    /// A disabled button with <see cref="ElementLookOptions.DisabledLook"/> draws only its own disabled texture (vanilla draws the normal
    /// one and stretches a dark 2 x 2 square over it, which shows past the rounded corners). Vanilla's body calls nothing but the texture
    /// draw, so no other mod's hook is bypassed.
    /// </summary>
    public static bool TextButtonRenderPrefix(GuiElementTextButton __instance)
    {
        if (__instance.Enabled || !__instance.Visible || buttonDisabled is null || !ModsScreenState.Active(ButtonPart)
            || ModsScreenState.LookOf(__instance)?.Has(ElementLookOptions.DisabledLook) != true)
        {
            return true;
        }
        try
        {
            elementApi!(__instance).Render.Render2DTexturePremultipliedAlpha(buttonDisabled(__instance).TextureId, __instance.Bounds);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ButtonPart, ex);
            return true;
        }
    }

    private static void Bake(ICoreClientAPI api, UixTheme theme, in UixVisual v, string text, int w, int h, float size, ref LoadedTexture texture)
    {
        using var surface = new ImageSurface(Format.Argb32, w, h);
        using var ctx = new Context(surface);
        ModsPaint.Fill(ctx, v, 0, 0, w, h);
        CairoFont font = ModsPaint.Font(theme, size, theme.Typography.ButtonWeight, v.TextColor.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f)));
        ModsPaint.LineCentred(ctx, font, ModsPaint.Elide(text, font, w - 8 * ModsPaint.Scale), 0, 0, w, h);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
    }

    // ---------- list scrollbar ----------

    /// <summary>True when the marked list scrollbar is drawn the BetterUIX way (needs the menu runtime).</summary>
    private static bool ScrollbarApplies(GuiElementScrollbar scrollbar, out UixRuntime? runtime)
    {
        runtime = null;
        return ModsScreenState.IsMarked(scrollbar) && ModsScreenState.Active(ScrollbarPart) && elementApi is not null
            && MainMenuUi.TryGetRuntime(elementApi(scrollbar), out runtime);
    }

    /// <summary>Vanilla bakes the track into the static texture here: bounds only (the track is drawn per frame).</summary>
    public static bool ScrollbarComposePrefix(GuiElementScrollbar __instance) => ScrollbarBoundsOnly(__instance);

    /// <summary>Vanilla bakes the handle texture here: bounds only.</summary>
    public static bool ScrollbarRecomposePrefix(GuiElementScrollbar __instance) => ScrollbarBoundsOnly(__instance);

    private static bool ScrollbarBoundsOnly(GuiElementScrollbar scrollbar)
    {
        if (!ModsScreenState.IsMarked(scrollbar))
        {
            return true;
        }
        try
        {
            if (!ScrollbarApplies(scrollbar, out _))
            {
                return true;
            }
            scrollbar.Bounds.CalcWorldBounds();
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ScrollbarPart, ex);
            return true;
        }
    }

    /// <summary>The BetterUIX scrollbar (pill track + thumb; hover / drag widen it) at vanilla's z, honouring the list's scissor.</summary>
    public static bool ScrollbarRenderPrefix(GuiElementScrollbar __instance, float __0, float ___currentHandlePosition, float ___currentHandleHeight)
    {
        if (!ModsScreenState.IsMarked(__instance))
        {
            return true;
        }
        try
        {
            if (!ScrollbarApplies(__instance, out UixRuntime? runtime) || runtime is null)
            {
                return true;
            }
            IInputAPI input = elementApi!(__instance).Input;
            bool hot = __instance.mouseDownOnScrollbarHandle || __instance.Bounds.PointInside(input.MouseX, input.MouseY);
            AnimatedValue<float> hover = scrollbarHovers.GetValue(__instance, _ => AnimatedValue.Float(0f));
            float h = UixScrollbar.UpdateHover(hover, hot, runtime.Theme, __0);
            UixScrollbar.DrawThemed(runtime, UixScrollbar.InnerRect(__instance.Bounds), ___currentHandlePosition, ___currentHandleHeight, h,
                200f + __instance.zOffset, compact: false);
            return false;
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ScrollbarPart, ex);
            // The handle texture was never baked: bake it now so vanilla's render shows a handle (the track stays unbaked).
            try
            {
                __instance.RecomposeHandle();
            }
            catch (Exception)
            {
                // Vanilla's render draws what it has.
            }
            return true;
        }
    }

    // ---------- BetterMods' tabs ----------

    /// <summary>The active profile's dot on its tab (top right; clipped to the strip like the tabs).</summary>
    public static void TabsRenderPostfix(GuiElement __instance)
    {
        if (!ModsScreenState.IsMarked(__instance) || !ModsScreenState.Active(TabsPart) || ModsScreenState.Bridge is not { } bridge
            || ModManagerLayout.IsReplaced(__instance))
        {
            return;
        }
        try
        {
            int index = bridge.ActiveProfileIndex();
            if (index < 0 || !bridge.TryGetTabRect(__instance, index, out double x, out double y, out double w, out double h))
            {
                return;
            }
            ICoreClientAPI api = elementApi!(__instance);
            double s = ModsPaint.Scale;
            double d = 7 * s;
            double cx = x + w - 7 * s;
            double cy = y + 7 * s;
            api.Render.PushScissor(__instance.Bounds, true);
            try
            {
                if (MainMenuUi.TryGetRuntime(api, out UixRuntime? rt))
                {
                    UixVisual v = UixStyleRegistry.Resolve(UixModsScreenStyles.ProfileTabAppliedClass, rt.Theme).Normal;
                    rt.Shapes.Draw(v.ToShapeStyle(ModsPaint.Rect(cx - d / 2, cy - d / 2, d, d), rt.Theme, (float)s), UixZ.Base);
                }
                else
                {
                    int texture = DotTexture(api, (int)Math.Ceiling(d + 4 * s));
                    int size = dot.Size;
                    api.Render.Render2DTexturePremultipliedAlpha(texture, cx - size / 2.0, cy - size / 2.0, size, size);
                }
            }
            finally
            {
                api.Render.PopScissor();
            }
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(TabsPart, ex);
        }
    }

    private static int DotTexture(ICoreClientAPI api, int size)
    {
        int version = MainMenuUi.Version;
        if (dot.Texture != 0 && dot.Size == size && dot.Version == version)
        {
            return dot.Texture;
        }
        using var surface = new ImageSurface(Format.Argb32, size, size);
        using var ctx = new Context(surface);
        UixVisual v = UixStyleRegistry.Resolve(UixModsScreenStyles.ProfileTabAppliedClass, MainMenuUi.Theme).Normal;
        double s = ModsPaint.Scale;
        ModsPaint.Fill(ctx, v, 2 * s, 2 * s, size - 4 * s, size - 4 * s);
        int texture = dot.Texture;
        ModsPaint.Upload(api, surface, ref texture);
        dot = (size, version, texture, api);
        return texture;
    }

    /// <summary>Drops the primary-button marks, the scrollbar hover animations and the cached dot texture.</summary>
    public static void Reset()
    {
        RemoveShared();
        primary = new ConditionalWeakTable<GuiElementTextButton, object>();
        scrollbarHovers = new ConditionalWeakTable<GuiElementScrollbar, AnimatedValue<float>>();
        if (dot.Texture != 0)
        {
            try
            {
                dot.Api?.Render.GLDeleteTexture(dot.Texture);
            }
            catch (Exception)
            {
                // The GL context may be gone.
            }
        }
        dot = default;
    }
}
