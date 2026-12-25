using System;
using System.Collections.Generic;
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
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Shared plumbing of the global restyle of vanilla form elements (tier B, TODO-0208): <see cref="LegacyDropDownPatch"/>
/// (<see cref="UixVanillaUiConfig.RestyleDropDowns"/>), <see cref="LegacyToggleButtonPatch"/> (<see cref="UixVanillaUiConfig.RestyleToggleButtons"/>)
/// and <see cref="LegacyTextInputPatch"/> (<see cref="UixVanillaUiConfig.RestyleTextInputs"/>). They reuse the looks of the castable subclasses
/// <see cref="UixDropDown"/> / <see cref="UixListMenu"/>, <see cref="UixToggleButton"/> and <see cref="UixNumberEditor"/> (same style classes, same
/// layout helpers, state mappings in <see cref="UixLegacyFormRestyle"/>); those subclasses override the patched draw methods, so
/// <see cref="LegacyRestyle.DrawsLikeVanilla"/> skips them and nothing is restyled twice. Elements of BetterMods' screens marked by
/// <see cref="ModsScreenState"/> keep the Mods screen's own paint.
/// </summary>
internal static class LegacyFormRestyle
{
    /// <summary>Ortho depth of the themed drawing (vanilla's default 2D texture depth, so vanilla's text draws over it in call order).</summary>
    public const float Z = 50f;

    private static readonly Dictionary<(UixIcon Icon, float Size, float GuiScale), UixIconTexture> Icons = new();

    /// <summary>A 1 x 1 compose target that swallows vanilla's baked well (the subclasses' "throwaway surface").</summary>
    internal sealed class Scratch : IDisposable
    {
        public Scratch()
        {
            Surface = new ImageSurface(Format.Argb32, 1, 1);
            Context = new Context(Surface);
        }

        public ImageSurface Surface { get; }

        public Context Context { get; }

        public void Dispose()
        {
            Context.Dispose();
            Surface.Dispose();
        }
    }

    /// <summary>Whether BetterMods' Mods screen paints <paramref name="element"/> itself (its look takes precedence).</summary>
    public static bool OnModsScreen(GuiElement element) => ModsScreenState.IsMarked(element);

    /// <summary>A shared white icon texture (chevrons), rasterised once per icon, size and GUI scale; tinted at render time.</summary>
    public static UixIconTexture Icon(ICoreClientAPI capi, UixIcon icon, float unscaledSize)
    {
        var key = (icon, unscaledSize, UixPixel.SafeScale(RuntimeEnv.GUIScale));
        if (!Icons.TryGetValue(key, out UixIconTexture? texture))
        {
            texture = new UixIconTexture(capi);
            texture.Generate(icon, unscaledSize);
            Icons[key] = texture;
        }
        return texture;
    }

    /// <summary>The animated state visual (the subclasses' Animate): Active transitions fast, the others normal; <paramref name="snap"/> jumps.</summary>
    public static UixVisual Animate(ref AnimatedValue<UixVisual>? value, UixVisual target, UixInteractionState state, UixTheme theme, float deltaTime,
        bool snap = false)
    {
        if (value is null || snap)
        {
            value = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
        }
        else
        {
            UixMotion motion = theme.Motion;
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            value.AnimateTo(target, motion.Seconds(duration), UixEasing.Resolve(motion.EasingStandard));
        }
        value.Update(deltaTime);
        return value.Value;
    }

    /// <summary>The element's render rectangle (render pixels).</summary>
    public static UixRect RenderRect(ElementBounds b) => new((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight);

    /// <summary>
    /// Whether a restyled vanilla dropdown or text field draws its own focus ring right now (<see cref="FocusOverlayPatch"/> then hides
    /// vanilla's white overlay, like for <see cref="IUixFocusRingOwner"/> elements).
    /// </summary>
    public static bool DrawsOwnFocusRing(GuiElement element)
        => element switch
        {
            GuiElementDropDown dropDown => LegacyDropDownPatch.DrawsOwnFocusRing(dropDown),
            GuiElementEditableTextBase field => LegacyTextInputPatch.DrawsOwnFocusRing(field),
            _ => false,
        };

    /// <summary>Frees the shared icon textures (host disposal).</summary>
    public static void Reset()
    {
        foreach (UixIconTexture texture in Icons.Values)
        {
            try
            {
                texture.Dispose();
            }
            catch (Exception)
            {
                // The GL context may be gone.
            }
        }
        Icons.Clear();
    }
}

/// <summary>
/// Global restyle (tier B) of vanilla dropdowns (<see cref="GuiElementDropDown"/>, single and multi select): the <see cref="UixDropDown"/> look.
/// A constructor POSTFIX only remembers that the dropdown may get the themed list; the plain vanilla list is swapped for a
/// <see cref="UixListMenu"/> wired to vanilla's own selection callback (<see cref="UixListMenu.TryInstall"/>: rows <c>dropdown.menu</c> /
/// <c>dropdown.option</c> / <c>dropdown.option.selected</c>, check boxes for multi select; selection, hover row, keyboard, type-ahead, scrolling and hit tests stay vanilla's)
/// at its first themed render, when BetterMods' mark is known (BetterMods marks its elements after its own first compose), carrying over the
/// list's current values, names, selection, hover row, scale and height. The <c>ComposeElements</c> PREFIX sends vanilla's embossed well to a
/// scratch target (vanilla still builds its value text and textures); the <c>RenderInteractiveElements</c> PREFIX draws the <c>dropdown</c>
/// field (state, focus ring), vanilla's value text and a chevron, then the list. Escape routing stays vanilla's (only <see cref="UixDropDown"/>
/// registers with <c>UixPopups</c>). Gated on <see cref="UixVanillaUiConfig.RestyleDropDowns"/>, a running runtime, an element that still
/// draws like vanilla and one the Mods screen does not paint (compose AND render check its mark). A failure mid-session (the patch is off
/// from then on) requests a recompose of the open dialogs holding a themed dropdown (<see cref="LegacyRestyle.RecomposeHolding"/>), so
/// vanilla bakes its well again; until that tick the field draws vanilla's value text without a well. A list already swapped stays the
/// themed list.
/// </summary>
internal static class LegacyDropDownPatch
{
    public const string Name = "global dropdown restyle";

    private static readonly Type[] VanillaTypes = { typeof(GuiElementDropDown) };

    private static readonly Type[] ComposeArgs = { typeof(Context), typeof(ImageSurface) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementDropDown.ComposeElements), ComposeArgs),
        (nameof(GuiElementDropDown.RenderInteractiveElements), new[] { typeof(float) }),
    };

    private static readonly ConditionalWeakTable<GuiElementDropDown, State> States = new();

    /// <summary>Per-dropdown restyle state.</summary>
    private sealed class State
    {
        /// <summary>The last compose sent vanilla's well to scratch (the themed field must be drawn).</summary>
        public bool Composed { get; set; }

        /// <summary>Built in game while the restyle was on: the themed list is swapped in at the first themed render.</summary>
        public bool ListPending { get; set; }

        /// <summary>The constructor's multi select flag (vanilla keeps it private).</summary>
        public bool MultiSelect { get; set; }

        public AnimatedValue<UixVisual>? Field;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type type = typeof(GuiElementDropDown);
        ConstructorInfo? ctor = AccessTools.DeclaredConstructor(type, new[]
        {
            typeof(ICoreClientAPI), typeof(string[]), typeof(string[]), typeof(int), typeof(SelectionChangedDelegate), typeof(ElementBounds),
            typeof(CairoFont), typeof(bool),
        });
        MethodInfo? compose = AccessTools.DeclaredMethod(type, nameof(GuiElementDropDown.ComposeElements), ComposeArgs);
        MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementDropDown.RenderInteractiveElements), new[] { typeof(float) });
        if (ctor is null || compose is null || render is null)
        {
            logger.Warning("[BetterUIX] {0}: a GuiElementDropDown constructor or draw method was not found; keeping vanilla dropdowns.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(ctor, postfix: new HarmonyMethod(typeof(LegacyDropDownPatch), nameof(ConstructorPostfix)));
            patched.Add(ctor);
            harmony.Patch(compose, prefix: new HarmonyMethod(typeof(LegacyDropDownPatch), nameof(ComposePrefix)),
                postfix: new HarmonyMethod(typeof(LegacyDropDownPatch), nameof(ComposePostfix)));
            patched.Add(compose);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(LegacyDropDownPatch), nameof(RenderPrefix)));
            patched.Add(render);
        }
        catch
        {
            // Only this class's patches: the Mods screen's shared dropdown compose patches (same id) stay.
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacyDropDownPatch));
            throw;
        }
        return patched;
    }

    private static UixRuntime? Active(GuiElementDropDown dropDown)
        => LegacyRestyle.Runtime(Name, c => c.RestyleDropDowns) is { } runtime
            && LegacyRestyle.DrawsLikeVanilla(dropDown.GetType(), VanillaTypes, DrawMethods)
                ? runtime
                : null;

    /// <summary>
    /// A vanilla dropdown built in game while the restyle is on gets the themed list later (<see cref="SwapList"/> at its first themed
    /// render): BetterMods marks its dropdowns only after their first compose, so the swap waits until the mark is known.
    /// </summary>
    public static void ConstructorPostfix(GuiElementDropDown __instance, bool __7)
    {
        if (Active(__instance) is null)
        {
            return;
        }
        try
        {
            if (!States.TryGetValue(__instance, out State? s))
            {
                s = new State();
                States.Add(__instance, s);
            }
            s.ListPending = true;
            s.MultiSelect = __7;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
        }
    }

    /// <summary>
    /// Swaps the dropdown's plain vanilla list for the themed list, carrying over what the list holds now (values, names, selection, hover
    /// row, scale, height; the font is the list's), and composes it (vanilla composed the old one in the dropdown's compose).
    /// </summary>
    private static void SwapList(GuiElementDropDown dropDown, ICoreClientAPI capi, bool multiSelect)
    {
        if (dropDown.listMenu is not { } old || old.GetType() != typeof(GuiElementListMenu))
        {
            return;
        }
        int[]? selected = old.SelectedIndices is { } indices ? (int[])indices.Clone() : null;
        double scale = old.Scale;
        int maxHeight = old.MaxHeight;
        if (!UixListMenu.TryInstall(dropDown, capi, old.Values, old.Names, old.SelectedIndex, old.Font, multiSelect))
        {
            return;
        }
        GuiElementListMenu list = dropDown.listMenu;
        list.SelectedIndices = selected!;
        list.Scale = scale;
        list.MaxHeight = maxHeight;
        list.ComposeDynamicElements();
    }

    public static void ComposePrefix(GuiElementDropDown __instance, ref Context __0, out object? __state)
    {
        __state = null;
        if (Active(__instance) is null || LegacyFormRestyle.OnModsScreen(__instance))
        {
            if (States.TryGetValue(__instance, out State? old))
            {
                old.Composed = false;
            }
            return;
        }
        try
        {
            var scratch = new LegacyFormRestyle.Scratch();
            __state = scratch;
            __0 = scratch.Context;
            States.GetValue(__instance, _ => new State()).Composed = true;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
        }
    }

    public static void ComposePostfix(object? __state) => (__state as IDisposable)?.Dispose();

    public static bool RenderPrefix(GuiElementDropDown __instance, float __0, LoadedTexture ___currentValueTexture)
    {
        if (!States.TryGetValue(__instance, out State? s) || !s.Composed || Active(__instance) is not { } runtime
            || LegacyFormRestyle.OnModsScreen(__instance) || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            ICoreClientAPI capi = host.Api;
            if (s.ListPending)
            {
                s.ListPending = false;
                SwapList(__instance, capi, s.MultiSelect);
            }
            UixTheme theme = runtime.Theme;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds b = __instance.Bounds;
            bool open = __instance.listMenu?.IsOpened ?? false;
            bool enabled = __instance.Enabled;
            UixRect rect = LegacyFormRestyle.RenderRect(b);
            UixInteractionState state = UixLegacyFormRestyle.DropDownState(enabled, open, b.PointInside(capi.Input.MouseX, capi.Input.MouseY));
            UixVisual v = LegacyFormRestyle.Animate(ref s.Field,
                UixStyleRegistry.Resolve(UixVanillaControlStyles.DropDownClass, theme).Resolve(state), state, theme, __0);
            runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), LegacyFormRestyle.Z);
            if (__instance.HasFocus && enabled && !open)
            {
                runtime.Shapes.Draw(UixFocusRing.Build(rect, v.Radius, theme.Colors.FocusRing, scale, 1f), LegacyFormRestyle.Z);
            }

            // Vanilla's value text (composed by vanilla in the caller's font), placed like UixDropDown.
            if (___currentValueTexture is { TextureId: not 0 } value)
            {
                capi.Render.Render2DTexturePremultipliedAlpha(value.TextureId, (int)b.renderX, (int)b.renderY + (b.InnerHeight - value.Height) / 2.0,
                    value.Width, value.Height, LegacyFormRestyle.Z);
            }
            float element = (float)__instance.Scale;
            UixRect arrow = UixVanillaControlLayout.DropDownArrowRect(rect, scale * element);
            UixIconTexture chevron = LegacyFormRestyle.Icon(capi, open ? UixIcon.ChevronUp : UixIcon.ChevronDown,
                UixVanillaControlLayout.DropDownChevronSize * element);
            chevron.RenderCentered(arrow.CenterX, arrow.CenterY, v.TextColor.MultiplyAlpha(v.Opacity), LegacyFormRestyle.Z);
        }
        catch (Exception ex)
        {
            Failed(ex);
            return true;
        }
        __instance.listMenu?.RenderInteractiveElements(__0);
        return false;
    }

    /// <summary>The patch is off from now on; dialogs holding a dropdown drawn themed recompose so vanilla bakes its well again.</summary>
    private static void Failed(Exception ex)
    {
        LegacyRestyle.Fail(Name, ex);
        LegacyRestyle.RecomposeHolding(static e => e is GuiElementDropDown d && States.TryGetValue(d, out State? s) && s.Composed);
    }

    /// <summary>Like <see cref="UixDropDown.DrawsOwnFocusRing"/>: the field ring while closed, the themed list's hovered row while open.</summary>
    public static bool DrawsOwnFocusRing(GuiElementDropDown dropDown)
        => States.TryGetValue(dropDown, out State? s) && s.Composed && dropDown.Enabled && Active(dropDown) is not null
            && (!(dropDown.listMenu?.IsOpened ?? false) || dropDown.listMenu is UixListMenu);

    /// <summary>Forgets the per-dropdown state (host disposal).</summary>
    public static void Reset() => States.Clear();
}

/// <summary>
/// Global restyle (tier B) of vanilla toggle and icon buttons (<see cref="GuiElementToggleButton"/>: <c>AddToggleButton</c>, <c>AddIconButton</c>,
/// toggle button groups): the <see cref="UixToggleButton"/> look. Vanilla composes its pressed / released / hover textures into their own
/// surfaces (nothing baked into the dialog), so only the <c>RenderInteractiveElements</c> PREFIX changes: it draws <c>toggle</c> /
/// <c>toggle.on</c> (normal / hover / pressed / disabled), the vanilla icon (<c>capi.Gui.Icons</c>, tinted) and the text in the theme font.
/// The label and icon textures are built on first use and rebuilt when the text, icon, size, theme or GUI scale changes; a <c>Dispose</c>
/// POSTFIX frees them. On, Toggleable, the handler, the sound and the hit area stay vanilla's. Gated on
/// <see cref="UixVanillaUiConfig.RestyleToggleButtons"/>, a running runtime and an element that still draws like vanilla.
/// </summary>
internal static class LegacyToggleButtonPatch
{
    public const string Name = "global toggle button restyle";

    private static readonly Type[] VanillaTypes = { typeof(GuiElementToggleButton) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementToggleButton.ComposeElements), new[] { typeof(Context), typeof(ImageSurface) }),
        (nameof(GuiElementToggleButton.RenderInteractiveElements), new[] { typeof(float) }),
    };

    private static readonly ConditionalWeakTable<GuiElementToggleButton, State> States = new();

    /// <summary>Per-button textures and animation.</summary>
    private sealed class State : IDisposable
    {
        public State(ICoreClientAPI capi)
        {
            Icon = new UixVanillaIconTexture(capi);
            Label = new UixTextTexture(capi);
        }

        public UixVanillaIconTexture Icon { get; }

        public UixTextTexture Label { get; }

        public AnimatedValue<UixVisual>? Visual;

        public bool WasOn { get; set; }

        /// <summary>The theme the label was built with (compared by reference: themes are records).</summary>
        public UixTheme? Theme { get; set; }

        /// <summary>What else the textures were built for (GUI scale, text, font size, icon, icon size).</summary>
        public (float Scale, string Text, double FontSize, string? Icon, int IconW, int IconH) Key { get; set; }

        public void Dispose()
        {
            Icon.Dispose();
            Label.Dispose();
        }
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type type = typeof(GuiElementToggleButton);
        MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementToggleButton.RenderInteractiveElements), new[] { typeof(float) });
        MethodInfo? dispose = AccessTools.DeclaredMethod(type, nameof(GuiElementToggleButton.Dispose), Type.EmptyTypes);
        if (render is null || dispose is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiElementToggleButton.RenderInteractiveElements or Dispose was not found; keeping vanilla toggle buttons.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(LegacyToggleButtonPatch), nameof(RenderPrefix)));
            patched.Add(render);
            harmony.Patch(dispose, postfix: new HarmonyMethod(typeof(LegacyToggleButtonPatch), nameof(DisposePostfix)));
            patched.Add(dispose);
        }
        catch
        {
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacyToggleButtonPatch));
            throw;
        }
        return patched;
    }

    private static UixRuntime? Active(GuiElementToggleButton button)
        => LegacyRestyle.Runtime(Name, c => c.RestyleToggleButtons) is { } runtime
            && LegacyRestyle.DrawsLikeVanilla(button.GetType(), VanillaTypes, DrawMethods)
                ? runtime
                : null;

    public static bool RenderPrefix(GuiElementToggleButton __instance, float __0)
    {
        if (Active(__instance) is not { } runtime || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            ICoreClientAPI capi = host.Api;
            UixTheme theme = runtime.Theme;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds b = __instance.Bounds;
            UixRect rect = LegacyFormRestyle.RenderRect(b);
            UixRect iconRect = UixVanillaControlLayout.ToggleIconRect(rect, (float)(scale * __instance.Scale));
            if (!States.TryGetValue(__instance, out State? s))
            {
                s = new State(capi);
                States.Add(__instance, s);
            }
            EnsureTextures(s, __instance, theme, scale, iconRect);

            bool enabled = __instance.Enabled;
            bool toggleable = __instance.Toggleable;
            bool on = __instance.On;
            bool toggledOn = UixLegacyFormRestyle.ToggledOn(toggleable, on);
            UixInteractionState state = UixLegacyFormRestyle.ToggleState(enabled, toggleable, on, b.PointInside(capi.Input.MouseX, capi.Input.MouseY));
            UixVisual target = UixStyleRegistry.Resolve(UixLegacyFormRestyle.ToggleClass(toggleable, on), theme).Resolve(state);
            UixVisual v = LegacyFormRestyle.Animate(ref s.Visual, target, state, theme, __0, snap: toggledOn != s.WasOn);
            s.WasOn = toggledOn;
            runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), LegacyFormRestyle.Z);
            UixColor tint = v.TextColor.MultiplyAlpha(v.Opacity);
            if (!s.Icon.IsEmpty)
            {
                s.Icon.Render(iconRect.X, iconRect.Y, tint, LegacyFormRestyle.Z);
            }
            if (!s.Label.IsEmpty)
            {
                s.Label.Render(UixPixel.RoundHalfUp(rect.CenterX - s.Label.Width / 2f), UixPixel.RoundHalfUp(rect.CenterY - s.Label.Height / 2f), tint,
                    LegacyFormRestyle.Z);
            }
            return false;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
            return true;
        }
    }

    /// <summary>Builds the icon / label textures like <see cref="UixToggleButton"/>'s compose, only when what they show changed.</summary>
    private static void EnsureTextures(State s, GuiElementToggleButton button, UixTheme theme, float scale, UixRect iconRect)
    {
        string text = button.GetText() ?? "";
        double fontSize = button.Font is { UnscaledFontsize: > 0 } f ? f.UnscaledFontsize : theme.Typography.Sizes.Sm;
        string? icon = string.IsNullOrEmpty(button.icon) ? null : button.icon;
        int iconW = icon is null ? 0 : (int)UixPixel.RoundHalfUp(iconRect.Width);
        int iconH = icon is null ? 0 : (int)UixPixel.RoundHalfUp(iconRect.Height);
        var key = (scale, text, fontSize, icon, iconW, iconH);
        if (ReferenceEquals(s.Theme, theme) && s.Key == key)
        {
            return;
        }
        s.Theme = theme;
        s.Key = key;
        if (icon is not null)
        {
            s.Icon.Generate(icon, iconW, iconH);
        }
        else
        {
            s.Icon.Release();
        }
        // Empty text releases the label (icon buttons).
        s.Label.Generate(text, UixFonts.Create(theme.Typography, (float)fontSize, theme.Typography.ButtonWeight));
    }

    public static void DisposePostfix(GuiElementToggleButton __instance)
    {
        if (States.TryGetValue(__instance, out State? s))
        {
            States.Remove(__instance);
            s.Dispose();
        }
    }

    /// <summary>Frees every button's textures (host disposal).</summary>
    public static void Reset()
    {
        foreach (KeyValuePair<GuiElementToggleButton, State> entry in States)
        {
            try
            {
                entry.Value.Dispose();
            }
            catch (Exception)
            {
                // The GL context may be gone.
            }
        }
        States.Clear();
    }
}

/// <summary>
/// Global restyle (tier B) of vanilla text fields: <see cref="GuiElementTextInput"/>, <see cref="GuiElementTextArea"/> and
/// <see cref="GuiElementNumberInput"/> (<c>AddTextInput</c>, <c>AddTextArea</c>, <c>AddNumberInput</c>), with the look of the BetterUIX fields
/// (<see cref="UixNumberEditor"/> / <see cref="UixTextFieldBase"/>): the <c>input</c> class (normal / hover / focused / disabled), the focus ring,
/// the themed caret and, for number inputs, the <c>input.stepper</c> halves with chevrons over vanilla's step buttons. The
/// <c>ComposeTextElements</c> PREFIXES send vanilla's embossed well (and the number input's baked step buttons) to a scratch target; the
/// <c>RenderInteractiveElements</c> PREFIX draws the field, then lets vanilla draw its text, selection and placeholder with its focus hidden
/// (no white highlight, no vanilla caret; a focused field's placeholder stays hidden like vanilla's), and the FINALIZER restores the
/// element and draws the themed caret. Reentrant for the number input (its render calls the text input's). Text editing, selection,
/// clipboard, wheel / key stepping and every hit area stay vanilla's. <see cref="GuiElementChatInput"/> is not covered (chat is out of
/// scope; the vanilla chat is converted by <c>ReplaceChatDialog</c>): in 1.22.7 it derives from <see cref="GuiElementEditableTextBase"/>, not
/// from <see cref="GuiElementTextInput"/>, and declares its own draw methods, so none of the patched methods runs for it and
/// <see cref="LegacyRestyle.DrawsLikeVanilla"/> rejects it. Only the types that declare a draw method get it patched; a type inheriting one
/// from another covered type is served by that type's patch. Gated on <see cref="UixVanillaUiConfig.RestyleTextInputs"/>, a running runtime,
/// an element that still draws like vanilla and one the Mods screen does not paint (compose AND render check its mark). A failure
/// mid-session (the patch is off from then on) requests a recompose of the open dialogs holding a themed field
/// (<see cref="LegacyRestyle.RecomposeHolding"/>), so vanilla bakes its well again; until that tick the field draws vanilla's text without
/// a well.
/// </summary>
internal static class LegacyTextInputPatch
{
    public const string Name = "global text input restyle";

    private static readonly Type[] VanillaTypes = { typeof(GuiElementTextInput), typeof(GuiElementTextArea), typeof(GuiElementNumberInput) };

    private static readonly Type[] ComposeArgs = { typeof(Context), typeof(ImageSurface) };

    private static readonly (string, Type[])[] DrawMethods =
    {
        (nameof(GuiElementTextInput.ComposeTextElements), ComposeArgs),
        (nameof(GuiElementTextInput.RenderInteractiveElements), new[] { typeof(float) }),
    };

    private static readonly ConditionalWeakTable<GuiElement, State> States = new();

    /// <summary>Fields with a style class of their own (<see cref="SetClass"/>).</summary>
    private static readonly ConditionalWeakTable<GuiElement, string> Classes = new();

    private static AccessTools.FieldRef<GuiElement, bool>? hasFocusRef;
    private static AccessTools.FieldRef<GuiElementControl, bool>? enabledRef;
    private static AccessTools.FieldRef<GuiElementTextInput, LoadedTexture>? placeholderRef;
    private static AccessTools.FieldRef<GuiElementEditableTextBase, double>? caretXRef;
    private static AccessTools.FieldRef<GuiElementEditableTextBase, double>? caretYRef;
    private static AccessTools.FieldRef<GuiElementEditableTextBase, double>? caretHeightRef;
    private static AccessTools.FieldRef<GuiElementEditableTextBase, double>? topPaddingRef;
    private static AccessTools.FieldRef<GuiElementEditableTextBase, double>? leftOffsetRef;
    private static Action<GuiElement, string?>? setCursor;

    /// <summary>Per-field restyle state.</summary>
    private sealed class State
    {
        /// <summary>The last compose sent vanilla's well to scratch (the themed field must be drawn).</summary>
        public bool Composed { get; set; }

        /// <summary>Render nesting (the number input's render calls the text input's).</summary>
        public int Depth { get; set; }

        /// <summary>The outer prefix hid focus / placeholder (and the number input's enabled flag); the finalizer restores them.</summary>
        public bool Juggled { get; set; }

        public bool Focused { get; set; }

        public bool Enabled { get; set; }

        public LoadedTexture? Placeholder { get; set; }

        public bool PlaceholderHidden { get; set; }

        public bool WasFocused { get; set; }

        public double LastCaretX { get; set; } = double.NaN;

        public double LastCaretY { get; set; } = double.NaN;

        public UixCaret Caret { get; } = new();

        public AnimatedValue<UixVisual>? Field;

        public AnimatedValue<UixVisual>? Up;

        public AnimatedValue<UixVisual>? Down;
    }

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        hasFocusRef = AccessTools.FieldRefAccess<GuiElement, bool>("hasFocus");
        enabledRef = AccessTools.FieldRefAccess<GuiElementControl, bool>("enabled");
        placeholderRef = AccessTools.FieldRefAccess<GuiElementTextInput, LoadedTexture>("placeHolderTextTexture");
        caretXRef = AccessTools.FieldRefAccess<GuiElementEditableTextBase, double>("caretX");
        caretYRef = AccessTools.FieldRefAccess<GuiElementEditableTextBase, double>("caretY");
        caretHeightRef = AccessTools.FieldRefAccess<GuiElementEditableTextBase, double>("caretHeight");
        topPaddingRef = AccessTools.FieldRefAccess<GuiElementEditableTextBase, double>("topPadding");
        leftOffsetRef = AccessTools.FieldRefAccess<GuiElementEditableTextBase, double>("renderLeftOffset");
        try
        {
            // Only the number input's cursor over the step column needs it; without it vanilla's last cursor stays.
            MethodInfo? cursorSetter = AccessTools.PropertySetter(typeof(GuiElement), nameof(GuiElement.MouseOverCursor));
            setCursor = cursorSetter is null ? null : AccessTools.MethodDelegate<Action<GuiElement, string?>>(cursorSetter);
        }
        catch (Exception)
        {
            setCursor = null;
        }

        // Per type, only what it declares: an inherited draw method is patched on the covered type that declares it (DrawsLikeVanilla
        // accepts a method declared by any covered type); one inherited from elsewhere makes DrawsLikeVanilla reject the type at run time.
        var composes = new List<MethodInfo>();
        var renders = new List<MethodInfo>();
        foreach (Type type in VanillaTypes)
        {
            MethodInfo? compose = AccessTools.DeclaredMethod(type, nameof(GuiElementTextInput.ComposeTextElements), ComposeArgs);
            MethodInfo? render = AccessTools.DeclaredMethod(type, nameof(GuiElementTextInput.RenderInteractiveElements), new[] { typeof(float) });
            if (compose is not null)
            {
                composes.Add(compose);
            }
            if (render is not null)
            {
                renders.Add(render);
            }
            if (compose is null || render is null)
            {
                logger.Notification("[BetterUIX] {0}: {1} does not declare {2}; it is restyled only if it inherits it from a covered type.", Name,
                    type.Name, compose is null ? "ComposeTextElements" : "RenderInteractiveElements");
            }
        }
        if (composes.Count == 0 || renders.Count == 0)
        {
            logger.Warning("[BetterUIX] {0}: no text input draw methods were found; keeping vanilla text inputs.", Name);
            return null;
        }
        var patched = new List<MethodBase>();
        try
        {
            foreach (MethodInfo compose in composes)
            {
                harmony.Patch(compose, prefix: new HarmonyMethod(typeof(LegacyTextInputPatch), nameof(ComposePrefix)),
                    postfix: new HarmonyMethod(typeof(LegacyTextInputPatch), nameof(ComposePostfix)));
                patched.Add(compose);
            }
            foreach (MethodInfo render in renders)
            {
                harmony.Patch(render, prefix: new HarmonyMethod(typeof(LegacyTextInputPatch), nameof(RenderPrefix)),
                    finalizer: new HarmonyMethod(typeof(LegacyTextInputPatch), nameof(RenderFinalizer)));
                patched.Add(render);
            }
        }
        catch
        {
            // Only this class's patches: the Mods screen's shared text / number input compose patches (same id) stay.
            VanillaUiPatching.RollBack(harmony, patched, typeof(LegacyTextInputPatch));
            throw;
        }
        return patched;
    }

    private static UixRuntime? Active(GuiElement field)
        => LegacyRestyle.Runtime(Name, c => c.RestyleTextInputs) is { } runtime
            && LegacyRestyle.DrawsLikeVanilla(field.GetType(), VanillaTypes, DrawMethods)
                ? runtime
                : null;

    public static void ComposePrefix(GuiElement __instance, ref Context __0, out object? __state)
    {
        __state = null;
        if (Active(__instance) is null || LegacyFormRestyle.OnModsScreen(__instance))
        {
            if (States.TryGetValue(__instance, out State? old))
            {
                old.Composed = false;
            }
            return;
        }
        try
        {
            var scratch = new LegacyFormRestyle.Scratch();
            __state = scratch;
            __0 = scratch.Context;
            States.GetValue(__instance, _ => new State()).Composed = true;
        }
        catch (Exception ex)
        {
            LegacyRestyle.Fail(Name, ex);
        }
    }

    public static void ComposePostfix(object? __state) => (__state as IDisposable)?.Dispose();

    public static void RenderPrefix(GuiElement __instance, float __0)
    {
        try
        {
            if (States.TryGetValue(__instance, out State? s) && s.Depth > 0)
            {
                // Inner call (the number input's base render): the outer prefix already drew and hid focus.
                s.Depth++;
                return;
            }
            if (s is null || !s.Composed || Active(__instance) is not { } runtime || LegacyFormRestyle.OnModsScreen(__instance)
                || VanillaUiHost.Current is not { } host || hasFocusRef is null || enabledRef is null || placeholderRef is null
                || __instance is not GuiElementControl control)
            {
                return;
            }
            s.Depth = 1;
            ICoreClientAPI capi = host.Api;
            UixTheme theme = runtime.Theme;
            float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
            ElementBounds b = __instance.Bounds;
            UixRect rect = LegacyFormRestyle.RenderRect(b);
            int mouseX = capi.Input.MouseX;
            int mouseY = capi.Input.MouseY;
            bool focused = hasFocusRef(__instance);
            bool enabled = enabledRef(control);

            UixInteractionState state = UixLegacyFormRestyle.FieldState(enabled, focused, b.PointInside(mouseX, mouseY));
            string look = Classes.TryGetValue(__instance, out string? own) ? own : UixFormStyles.InputClass;
            UixVisual v = LegacyFormRestyle.Animate(ref s.Field, UixStyleRegistry.Resolve(look, theme).Resolve(state), state, theme, __0);
            runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale), LegacyFormRestyle.Z);
            if (__instance is GuiElementNumberInput)
            {
                DrawSteppers(runtime, capi, s, theme, b, rect, v, scale, enabled, mouseX, mouseY, __0);
            }
            if (focused && enabled)
            {
                runtime.Shapes.Draw(UixFocusRing.Build(rect, v.Radius, theme.Colors.FocusRing, scale, 1f), LegacyFormRestyle.Z);
            }

            // Vanilla draws text, selection and placeholder; hide its focus (white highlight, vanilla caret) and, for the number input,
            // its white step highlight (it returns early while disabled). A focused field keeps its placeholder hidden, like vanilla.
            s.Focused = focused;
            s.Enabled = enabled;
            s.PlaceholderHidden = false;
            s.Juggled = true;
            hasFocusRef(__instance) = false;
            if (__instance is GuiElementNumberInput)
            {
                enabledRef(control) = false;
            }
            if (focused && __instance is GuiElementTextInput input)
            {
                s.Placeholder = placeholderRef(input);
                placeholderRef(input) = null!;
                s.PlaceholderHidden = true;
            }
        }
        catch (Exception ex)
        {
            Failed(ex);
        }
    }

    public static void RenderFinalizer(GuiElement __instance, float __0, Exception? __exception)
    {
        if (!States.TryGetValue(__instance, out State? s) || s.Depth == 0)
        {
            return;
        }
        s.Depth--;
        if (s.Depth > 0 || !s.Juggled)
        {
            return;
        }
        s.Juggled = false;
        hasFocusRef!(__instance) = s.Focused;
        if (__instance is GuiElementNumberInput number)
        {
            enabledRef!(number) = s.Enabled;
        }
        if (s.PlaceholderHidden && __instance is GuiElementTextInput input)
        {
            placeholderRef!(input) = s.Placeholder!;
            s.Placeholder = null;
            s.PlaceholderHidden = false;
        }
        if (__exception is not null)
        {
            return;
        }
        try
        {
            if (__instance is GuiElementNumberInput && setCursor is not null)
            {
                ElementBounds nb = __instance.Bounds;
                int half = UixLegacyFormRestyle.StepperHalfAt(VanillaUiHost.Current?.Api.Input.MouseX ?? -1, VanillaUiHost.Current?.Api.Input.MouseY ?? -1,
                    nb.absX, nb.absY, nb.OuterWidth, nb.OuterHeight, GuiElement.scaled(UixNumberEditor.StepperWidth));
                setCursor(__instance, !s.Enabled || half != 0 ? null : "textselect");
            }
            DrawCaret(s, (GuiElementEditableTextBase)__instance, __0);
        }
        catch (Exception ex)
        {
            Failed(ex);
        }
    }

    /// <summary>The patch is off from now on; dialogs holding a field drawn themed recompose so vanilla bakes its well again.</summary>
    private static void Failed(Exception ex)
    {
        LegacyRestyle.Fail(Name, ex);
        LegacyRestyle.RecomposeHolding(static e => States.TryGetValue(e, out State? s) && s.Composed);
    }

    /// <summary>The themed caret at vanilla's caret position (<c>GuiElementEditableTextBase.RenderInteractiveElements</c>), blinking like UixCaret.</summary>
    private static void DrawCaret(State s, GuiElementEditableTextBase field, float deltaTime)
    {
        bool focused = s.Focused;
        bool gained = focused && !s.WasFocused;
        s.WasFocused = focused;
        if (!focused || caretXRef is null || caretYRef is null || caretHeightRef is null || topPaddingRef is null || leftOffsetRef is null)
        {
            return;
        }
        double caretX = caretXRef(field);
        double caretY = caretYRef(field);
        if (gained || !caretX.Equals(s.LastCaretX) || !caretY.Equals(s.LastCaretY))
        {
            s.Caret.Restart();
        }
        s.LastCaretX = caretX;
        s.LastCaretY = caretY;
        bool visible = s.Caret.Advance(deltaTime);
        double leftOffset = leftOffsetRef(field);
        ElementBounds b = field.Bounds;
        if (!visible || !UixLegacyFormRestyle.CaretVisible(caretX, leftOffset, b.InnerWidth))
        {
            return;
        }
        (float offset, float height) = UixCaret.Shorten(caretHeightRef(field));
        UixCaret.Draw((float)(b.renderX + caretX + GuiElement.scaled(1.5) - leftOffset), (float)(b.renderY + caretY + topPaddingRef(field)) + offset,
            height, 1f, LegacyFormRestyle.Z + 0.5f);
    }

    /// <summary>The step halves of a number input, as <see cref="UixNumberEditor"/> draws them (<c>input.stepper</c>, chevrons, hairlines).</summary>
    private static void DrawSteppers(UixRuntime runtime, ICoreClientAPI capi, State s, UixTheme theme, ElementBounds b, UixRect rect, UixVisual field,
        float scale, bool enabled, int mouseX, int mouseY, float deltaTime)
    {
        UixStateStyles styles = UixStyleRegistry.Resolve(UixNumberEditor.StepperClass, theme);
        int hovered = enabled
            ? UixLegacyFormRestyle.StepperHalfAt(mouseX, mouseY, b.absX, b.absY, b.OuterWidth, b.OuterHeight, GuiElement.scaled(UixNumberEditor.StepperWidth))
            : 0;
        bool pressed = UixSafeApi.IsLeftMouseDown(capi);
        UixLegacyStepperGeometry g = UixLegacyFormRestyle.Steppers(rect, field.BorderWidth * scale, (float)GuiElement.scaled(UixNumberEditor.StepperWidth));
        UixInteractionState upState = StepState(1, hovered, pressed, enabled);
        UixInteractionState downState = StepState(-1, hovered, pressed, enabled);
        UixVisual u = LegacyFormRestyle.Animate(ref s.Up, styles.Resolve(upState), upState, theme, deltaTime);
        UixVisual d = LegacyFormRestyle.Animate(ref s.Down, styles.Resolve(downState), downState, theme, deltaTime);
        float radius = Math.Max(0f, field.Radius * scale - field.BorderWidth * scale);
        float opacity = field.Opacity;
        DrawHalf(runtime, g.Up, new UixCornerRadii(0f, radius, 0f, 0f), u, opacity,
            LegacyFormRestyle.Icon(capi, UixIcon.ChevronUp, UixNumberEditor.StepperIconSize));
        DrawHalf(runtime, g.Down, new UixCornerRadii(0f, 0f, radius, 0f), d, opacity,
            LegacyFormRestyle.Icon(capi, UixIcon.ChevronDown, UixNumberEditor.StepperIconSize));
        float hair = UixPixel.Line(1f, scale);
        UixColor line = field.BorderColor;
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(g.DividerX, g.DividerTop, hair, g.DividerHeight), line, 0f) with { Opacity = opacity },
            LegacyFormRestyle.Z);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(g.DividerX, g.SplitY, g.Up.Width, hair), line, 0f) with { Opacity = opacity },
            LegacyFormRestyle.Z);
    }

    private static UixInteractionState StepState(int half, int hovered, bool pressed, bool enabled)
    {
        if (!enabled)
        {
            return UixInteractionState.Disabled;
        }
        if (hovered != half)
        {
            return UixInteractionState.Normal;
        }
        return pressed ? UixInteractionState.Active : UixInteractionState.Hover;
    }

    private static void DrawHalf(UixRuntime runtime, UixRect rect, UixCornerRadii radii, UixVisual v, float fieldOpacity, UixIconTexture icon)
    {
        float opacity = v.Opacity * fieldOpacity;
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(rect),
            Radii = radii,
            FillFrom = v.FillFrom,
            FillTo = v.FillTo,
            Opacity = opacity,
        }, LegacyFormRestyle.Z);
        icon.RenderCentered(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f, v.TextColor.MultiplyAlpha(opacity), LegacyFormRestyle.Z);
    }

    /// <summary>Like <see cref="UixNumberEditor.DrawsOwnFocusRing"/>: while the themed field draws (it draws the ring when focused).</summary>
    public static bool DrawsOwnFocusRing(GuiElementEditableTextBase field)
        => States.TryGetValue(field, out State? s) && s.Composed && Active(field) is not null;

    /// <summary>
    /// Draws <paramref name="field"/> with the field class <paramref name="className"/> (<c>input.invalid</c>) instead of <c>input</c>
    /// (null = that one again): for windows where BetterUIX knows that its value is wrong.
    /// </summary>
    public static void SetClass(GuiElementTextInput field, string? className)
    {
        if (className is null)
        {
            Classes.Remove(field);
            return;
        }
        Classes.AddOrUpdate(field, className);
    }

    /// <summary>Forgets the per-field state (host disposal).</summary>
    public static void Reset()
    {
        States.Clear();
        Classes.Clear();
    }
}
