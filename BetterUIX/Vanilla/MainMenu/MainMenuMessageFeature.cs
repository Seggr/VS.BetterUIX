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
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Vanilla's main-menu message screen (<see cref="GuiScreenMessage"/>: a title, a text and a Back button; in 1.22.7 only Modify World's
/// "Unable to save changes / maybe corrupt" page, also reached from the BetterUIX world edit view's Save) as a themed card
/// (<see cref="UixVanillaUiConfig.ReplaceMainMenuMessage"/>, applied by <see cref="MainMenuHost"/> through the main-menu gate). The
/// screen OBJECT stays vanilla's (its <c>ShowMainMenu</c>, its private Back handler and the caller's continuation); only its composer
/// is replaced IN PLACE, under vanilla's composer code <see cref="Code"/>, with the modal surface (<see cref="UixModalContent"/>: card,
/// title bar with the close button, muted body that scrolls when it is taller than the area, a Primary Back) centred in the content
/// area right of the menu buttons (<see cref="UixMainMenuMessageLayout"/>), drawn on top of the home layer. Back, the close button and
/// Escape (the main-menu Escape route <c>GuiScreenMessage</c> -&gt; <c>OnBack</c>) all run vanilla's own <c>OnBack</c>. No new style
/// classes: the card, title bar, <c>button.close</c>, the Primary button and the muted label resolve their existing classes.
/// <para>
/// Patches (Harmony id betteruix.vanilla, only exact <see cref="GuiScreenMessage"/> instances, every other screen leaves at the first
/// check):
/// <list type="bullet">
/// <item>POSTFIX on the <c>GuiScreenMessage(string, string, Action, ScreenManager, GuiScreen)</c> constructor: remembers title, text and
/// the Back handler and shows the card (when the main-menu runtime is available; else vanilla's composer stays).</item>
/// <item>PREFIX on the base <c>GuiScreen.RenderToDefaultFramebuffer</c> (GuiScreenMessage does not override it): the per-frame check at a
/// safe point before the composer renders (STYLE-GUIDE §9.4): keeps the menu runtime current and rebuilds the card when the window
/// size, the GUI scale, the sidebar width or the theme / runtime version (<see cref="MainMenuUi.Version"/>) changed; shows vanilla's
/// composer again while the runtime is unavailable.</item>
/// <item>FINALIZER on the base <c>GuiScreen</c> render and input methods (<see cref="MainMenuScreenGuard.Contain"/>): an exception while
/// the card shows (and the screen is still the current one) that passed through BetterUIX code is logged once, switches the feature off
/// for the activation and puts vanilla's composer back (home when even that fails); vanilla's own <c>OnBack</c> (wrapped with
/// <see cref="MainMenuScreenGuard.VanillaHandler(ActionConsumable)"/>) and other screens' exceptions pass through unchanged.</item>
/// </list>
/// Inlining: the constructor runs through <c>newobj</c> and the base methods through virtual calls (no stale inlined copy).
/// </para>
/// </summary>
internal static class MainMenuMessageFeature
{
    public const string Name = "main menu message screen";

    /// <summary>Vanilla's composer code (<c>dialogBase("mainmenu-message")</c>); ours uses the same.</summary>
    public const string Code = "mainmenu-message";

    private const string KeyPrefix = "betteruix-message";

    private static ConditionalWeakTable<GuiScreen, MessageState> restyled = new();
    private static AccessTools.FieldRef<ScreenManager, GuiCompositeMainMenuLeft>? leftRef;
    private static MethodInfo? onBack;
    private static bool applied;

    /// <summary>True after the first failure (logged once): no further cards this activation, the screens stay vanilla.</summary>
    public static bool Failed { get; private set; }

    private static bool Active => applied && !Failed && MainMenuHost.IsActive;

    /// <summary>Patches and returns the patched originals; null keeps vanilla's message screen (logged). Undoes its own partial patches.</summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        Type message = typeof(GuiScreenMessage);
        ConstructorInfo? ctor = AccessTools.DeclaredConstructor(message,
            new[] { typeof(string), typeof(string), typeof(Action), typeof(ScreenManager), typeof(GuiScreen) });
        MethodInfo? back = AccessTools.DeclaredMethod(message, "OnBack", Type.EmptyTypes);
        MethodInfo? render = MainMenuScreenGuard.ScreenRenderMethod();
        MethodInfo[]? input = MainMenuScreenGuard.ScreenInputMethods();
        FieldInfo? left = AccessTools.Field(typeof(ScreenManager), "guiMainmenuLeft");

        string? missing = ctor is null ? "GuiScreenMessage(string, string, Action, ScreenManager, GuiScreen)"
            : back is null || back.ReturnType != typeof(bool) ? "GuiScreenMessage.OnBack()"
            : render is null || input is null ? "GuiScreen's render / input methods"
            : left?.FieldType != typeof(GuiCompositeMainMenuLeft) ? "ScreenManager.guiMainmenuLeft"
            : null;
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping vanilla's message screen.", Name, missing);
            return null;
        }
        // The frame check and the crash containment sit on GuiScreen's own methods: the screen must not override them.
        foreach (MethodInfo method in input!.Prepend(render!))
        {
            if (AccessTools.DeclaredMethod(message, method.Name, new[] { method.GetParameters()[0].ParameterType }) is not null)
            {
                logger.Warning("[BetterUIX] {0}: GuiScreenMessage overrides {1}; keeping vanilla's message screen.", Name, method.Name);
                return null;
            }
        }
        onBack = back;
        leftRef = AccessTools.FieldRefAccess<ScreenManager, GuiCompositeMainMenuLeft>(left!);

        var done = new List<(MethodBase Original, MethodInfo Patch)>();
        try
        {
            Patch(harmony, done, ctor!, nameof(CtorPostfix), postfix: true);
            Patch(harmony, done, render!, nameof(RenderPrefix));
            Patch(harmony, done, render!, nameof(GuardFinalizer), finalizer: true);
            foreach (MethodInfo method in input!)
            {
                Patch(harmony, done, method, nameof(GuardFinalizer), finalizer: true);
            }
        }
        catch
        {
            // Only our own patch methods: other features patch GuiScreen's render / input methods under the same Harmony id.
            foreach ((MethodBase original, MethodInfo patch) in done)
            {
                try
                {
                    harmony.Unpatch(original, patch);
                }
                catch (Exception)
                {
                    // Best effort.
                }
            }
            throw;
        }
        applied = true;
        var originals = new List<MethodBase>();
        foreach ((MethodBase original, _) in done)
        {
            if (!originals.Contains(original))
            {
                originals.Add(original);
            }
        }
        return originals;
    }

    private static void Patch(Harmony harmony, List<(MethodBase, MethodInfo)> done, MethodBase original, string patchName,
        bool postfix = false, bool finalizer = false)
    {
        MethodInfo patch = AccessTools.DeclaredMethod(typeof(MainMenuMessageFeature), patchName)
            ?? throw new MissingMethodException(nameof(MainMenuMessageFeature), patchName);
        var hm = new HarmonyMethod(patch);
        if (finalizer)
        {
            harmony.Patch(original, finalizer: hm);
        }
        else if (postfix)
        {
            harmony.Patch(original, postfix: hm);
        }
        else
        {
            harmony.Patch(original, prefix: hm);
        }
        done.Add((original, patch));
    }

    /// <summary>
    /// Patches removed (or re-applied): a screen still showing our card gets vanilla's composer back (the menu runtime goes with the
    /// patches), then every screen, the failure and the handlers are forgotten.
    /// </summary>
    public static void Reset()
    {
        foreach (KeyValuePair<GuiScreen, MessageState> pair in restyled)
        {
            try
            {
                // Only a card still showing is replaced; for a screen that left, our registration is dropped.
                GuiComposer? ours = pair.Value.Composer;
                ShowVanilla(pair.Key, pair.Value, live: ours is not null && ReferenceEquals(pair.Key.ElementComposer, ours) && ours.Composed);
            }
            catch (Exception ex)
            {
                MainMenuHost.Logger.Warning("[BetterUIX] {0}: putting vanilla's message screen back failed: {1}", Name, ex.Message);
            }
        }
        restyled = new ConditionalWeakTable<GuiScreen, MessageState>();
        Failed = false;
        applied = false;
        onBack = null;
        leftRef = null;
    }

    /// <summary>Only vanilla's own class (a subclass may add elements to the composer after the base constructor).</summary>
    private static bool IsMessage(GuiScreen screen) => screen.GetType() == typeof(GuiScreenMessage);

    private static void CtorPostfix(GuiScreen __instance, string __0, string __1)
    {
        if (!Active || !IsMessage(__instance))
        {
            return;
        }
        try
        {
            if (__instance.ElementComposer is not { } vanilla || vanilla.DialogName != Code)
            {
                return;
            }
            // Vanilla's OnBack: what it throws stays vanilla's (the finalizer lets it through).
            ActionConsumable back = MainMenuScreenGuard.VanillaHandler(
                (ActionConsumable)Delegate.CreateDelegate(typeof(ActionConsumable), __instance, onBack!));
            var state = new MessageState(__0 ?? "", __1 ?? "", back, vanilla);
            restyled.AddOrUpdate(__instance, state);
            Refresh(__instance, state);
        }
        catch (Exception ex)
        {
            if (restyled.TryGetValue(__instance, out MessageState? state))
            {
                Fail(__instance, state, "showing the message card", ex);
            }
            else
            {
                Failed = true;
                MainMenuScreenGuard.Report(Name, "showing the message card", ex);
            }
        }
    }

    /// <summary>Before vanilla's render (outside the composer's own dispatch): the per-frame check.</summary>
    private static void RenderPrefix(GuiScreen __instance)
    {
        if (Failed || !applied || !restyled.TryGetValue(__instance, out MessageState? state))
        {
            return;
        }
        try
        {
            Refresh(__instance, state);
        }
        catch (Exception ex)
        {
            Fail(__instance, state, "rebuilding the message card", ex);
        }
    }

    /// <summary>
    /// Contains an exception from the card (render or input) while it shows on the current screen and only when it passed through
    /// BetterUIX code (<see cref="MainMenuScreenGuard.Contain"/>); anything else, vanilla's own <c>OnBack</c> included, passes through.
    /// </summary>
    private static Exception? GuardFinalizer(GuiScreen __instance, Exception? __exception)
    {
        if (__exception is null || !restyled.TryGetValue(__instance, out MessageState? state) || state.Composer is null
            || !ReferenceEquals(__instance.ElementComposer, state.Composer) || !__instance.IsOpened)
        {
            return __exception;
        }
        return MainMenuScreenGuard.Contain(Name, __exception,
            () => Fail(__instance, state, "drawing or handling the message card", __exception));
    }

    /// <summary>
    /// Shows the card when the menu runtime is available, rebuilt when the window, GUI scale, sidebar width or theme version changed;
    /// vanilla's composer while the runtime is unavailable.
    /// </summary>
    private static void Refresh(GuiScreen screen, MessageState state)
    {
        ScreenManager manager = screen.ScreenManager;
        ICoreClientAPI api = manager.api;
        if (!MainMenuUi.TryGetRuntime(api, out _))
        {
            if (state.Composer is not null)
            {
                ShowVanilla(screen, state, live: true);
            }
            return;
        }
        var key = new MessageKey(api.Render.FrameWidth, api.Render.FrameHeight, MainMenuUi.GuiScale, SidebarWidth(manager), MainMenuUi.Version);
        if (state.Composer is not null && ReferenceEquals(screen.ElementComposer, state.Composer) && key == state.Key)
        {
            return;
        }
        GuiComposer? previous = screen.ElementComposer;
        GuiComposer ours = Build(screen, state, key);
        screen.ElementComposer = ours;
        state.Composer = ours;
        state.Key = key;
        // Create(Code) disposed whatever was registered under the code (vanilla's or our previous card); dispose an unregistered one.
        if (previous is not null && !ReferenceEquals(previous, ours) && previous.Composed)
        {
            previous.Dispose();
        }
    }

    /// <summary>The card's composer (full window, the card centred in the content area), composed, Back focused.</summary>
    private static GuiComposer Build(GuiScreen screen, MessageState state, MessageKey key)
    {
        float s = UixPixel.SafeScale(key.Scale);
        UixRect area = UixMainMenuMessageLayout.Area(key.Width, key.Height, s, key.Sidebar);
        UixTheme theme = UixRuntime.Current?.Theme ?? MainMenuUi.Theme;
        // The card's chrome as UixModalContent lays it out (title line, title bar, Md footer), for the body's scroll limit.
        float titleLine = (float)(UixTextTexture.Measure("Ag", UixTitleBar.TitleFont(theme)).Height / (double)s);
        float titleBar = MathF.Ceiling(UixModalLayout.TitleBarHeight(titleLine));
        float footer = UixModalLayout.FooterHeight(UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, hasActions: true);
        var options = new UixModalOptions
        {
            Title = state.Title,
            Icon = UixIcon.Info,
            Width = UixMainMenuMessageLayout.Width,
            Body = state.Text,
            MaxBodyHeight = UixMainMenuMessageLayout.MaxBodyHeight(area.Height / s, titleBar, footer),
            Actions = new[] { new UixModalAction(Lang.Get("Back"), UixButtonVariant.Primary) },
            CloseOnBackdrop = false,
            Draggable = false,
        };

        var target = new WeakReference<GuiScreen>(screen);
        GuiComposer composer = ScreenManager.GuiComposers.Create(Code, ElementBounds.Fixed(0, 0, key.Width / s, key.Height / s));
        // Registered under the code from here on: a throw below leaves it to ShowVanilla (disposed, vanilla's registered again).
        state.Building = composer;
        // Back and the close button both "close": vanilla's Back handler (the caller's continuation, e.g. LoadScreen(Modify World)).
        UixModalParts parts = UixModalContent.Compose(composer, 0, 0, area.Width / s, options, _ => Back(target), interactive: true,
            keyPrefix: KeyPrefix);
        UixRect card = UixMainMenuMessageLayout.Card((float)parts.Width, (float)parts.Height, area, s);
        parts.Panel.fixedX = card.X / s;
        parts.Panel.fixedY = card.Y / s;
        composer.Compose(focusFirstElement: false);
        if (parts.Actions.Count > 0 && parts.Actions[0].Focusable)
        {
            composer.FocusElement(parts.Actions[0].TabIndex);
        }
        state.Building = null;
        return composer;
    }

    private static void Back(WeakReference<GuiScreen> target)
    {
        if (target.TryGetTarget(out GuiScreen? screen) && restyled.TryGetValue(screen, out MessageState? state))
        {
            state.Back();
        }
    }

    /// <summary>
    /// Leaves the card. <paramref name="live"/> (the screen shows or is about to show: a failure, the runtime gone, patches removed while
    /// the card shows): vanilla's composer is put back UNCONDITIONALLY, whatever the card's state, because every build's
    /// <c>Create(Code)</c> disposed it (a first build that threw after Create leaves no card at all): it is composed again when disposed,
    /// set as the screen's composer and registered under <see cref="Code"/>. Composing a disposed composer is valid in 1.22.7:
    /// <c>GuiComposer.Dispose</c> disposes the elements' textures and clears <c>Composed</c> but keeps the element tree, and
    /// <c>Compose</c> re-runs every element's compose and rebuilds the textures (vanilla's own <c>recomposeallguis</c> hotkey does exactly
    /// that for the disposed composers of screens that left). Not live (the screen left; its card went with it): only our registration
    /// is dropped. The card and a half-built card (<see cref="MessageState.Building"/>) are disposed.
    /// </summary>
    private static void ShowVanilla(GuiScreen screen, MessageState state, bool live)
    {
        GuiComposer? ours = state.Composer;
        GuiComposer? building = state.Building;
        state.Composer = null;
        state.Building = null;
        state.Key = default;
        Dictionary<string, GuiComposer> composers = ScreenManager.GuiComposers.Composers;
        if (live)
        {
            GuiComposer vanilla = state.Vanilla;
            if (!vanilla.Composed)
            {
                vanilla.Compose();
            }
            screen.ElementComposer = vanilla;
            composers[Code] = vanilla;
        }
        else if (composers.TryGetValue(Code, out GuiComposer? registered)
            && (ReferenceEquals(registered, ours) || ReferenceEquals(registered, building)))
        {
            composers.Remove(Code);
        }
        // A card still composed holds textures (one already disposed by Create or the screen leaving is not disposed twice); a half-built
        // card was never composed nor disposed.
        if (ours is not null && !ReferenceEquals(ours, state.Vanilla) && ours.Composed)
        {
            ours.Dispose();
        }
        if (building is not null && !ReferenceEquals(building, ours) && !ReferenceEquals(building, state.Vanilla))
        {
            try
            {
                building.Dispose();
            }
            catch (Exception ex)
            {
                MainMenuHost.Logger.Warning("[BetterUIX] {0}: disposing a half-built message card failed: {1}", Name, ex.Message);
            }
        }
    }

    /// <summary>Logs the first failure, switches the feature off for the activation and shows vanilla's composer (home if that fails).</summary>
    private static void Fail(GuiScreen screen, MessageState state, string where, Exception ex)
    {
        Failed = true;
        MainMenuScreenGuard.Report(Name, where, ex);
        try
        {
            ShowVanilla(screen, state, live: true);
        }
        catch (Exception again)
        {
            MainMenuScreenGuard.Report(Name + " fallback", "showing vanilla's message screen", again);
            if (screen.IsOpened)
            {
                MainMenuScreenGuard.GoHomeSafely(screen.ScreenManager);
            }
        }
    }

    /// <summary>Vanilla's sidebar width (screen pixels), else the width at the sidebar's last compose.</summary>
    private static float SidebarWidth(ScreenManager manager)
    {
        try
        {
            if (leftRef?.Invoke(manager) is { } left)
            {
                return (float)left.Width;
            }
        }
        catch (Exception)
        {
            // Keep the last composed width.
        }
        return MainMenuLeftPatch.SidebarWidth;
    }

    /// <summary>What the card was built for (screen pixels, GUI scale, sidebar width, theme / runtime version).</summary>
    private readonly record struct MessageKey(float Width, float Height, float Scale, float Sidebar, int Version);

    /// <summary>A message screen shown as a card: vanilla's texts, Back handler and composer, and our current composer.</summary>
    private sealed class MessageState
    {
        public MessageState(string title, string text, ActionConsumable back, GuiComposer vanilla)
        {
            Title = title;
            Text = text;
            Back = () => back();
            Vanilla = vanilla;
        }

        public string Title { get; }

        public string Text { get; }

        /// <summary>Vanilla's <c>OnBack</c>, bound to the screen.</summary>
        public Action Back { get; }

        /// <summary>
        /// Vanilla's composer, kept independently of <see cref="Composer"/> for the screen's life (disposed while the card shows; composed
        /// again by <see cref="ShowVanilla"/>).
        /// </summary>
        public GuiComposer Vanilla { get; }

        /// <summary>The card's composer while it shows, else null.</summary>
        public GuiComposer? Composer { get; set; }

        /// <summary>A card being built (registered under <see cref="Code"/> by Create, not yet composed); null outside a build.</summary>
        public GuiComposer? Building { get; set; }

        public MessageKey Key { get; set; }
    }
}
