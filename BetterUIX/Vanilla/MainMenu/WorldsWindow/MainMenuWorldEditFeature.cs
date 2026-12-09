using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// Main menu round 2, decision 12: Modify World, Customize Playstyle and Create New World inside the Worlds window shell. Part of the
/// Worlds window feature (applied by <see cref="MainMenuWorldsFeature.Apply"/>, reset with it) behind its own config key
/// <c>ReplaceMainMenuWorldEdit</c> (audit CF-01; needs <c>ReplaceMainMenuWorlds</c>); its own failure keeps just these three screens vanilla.
/// <para>
/// The vanilla screen OBJECTS stay (cached New World included): their data, handlers and BetterMods' patches run unchanged. Patches
/// (Harmony id betteruix.vanilla):
/// <list type="bullet">
/// <item>POSTFIX on <c>GuiScreenSingleplayerModify.initGui(SaveGame)</c>, <c>GuiScreenWorldCustomize.InitGui()</c> and (priority First,
/// i.e. before BetterMods' postfix that adds Save / Delete playstyle) <c>GuiScreenSingleplayerNewWorld.InitGui()</c>: while the screen is
/// the current one, the gate is open and the menu runtime runs, the screen's <see cref="WorldEditView"/> replaces the composer vanilla
/// just built (vanilla element keys kept).</item>
/// <item>PREFIX (priority Last, after BetterMods' preset-height prefix) on <c>GuiScreenWorldCustomize.onPlayStyleChanged</c>: vanilla's data
/// part only (custom values cleared, playstyle selected); its control updates are the view's.</item>
/// <item>PREFIX on <c>GuiScreenWorldCustomize.OnKeyDown</c> and on the base <c>GuiScreen</c> render / mouse / key methods: route to the
/// view (modal layer, own keys; filtered by instance, every other screen runs unchanged); render postfix + finalizer for the modal layer.</item>
/// <item>PREFIX on vanilla's back handlers <c>OnCancel</c> / <c>OnBack</c> (the main-menu Escape route calls them): the view goes one level
/// (modal first, unsaved changes ask); the view's own back calls them through <see cref="RunBypassed"/>.</item>
/// </list>
/// Inlining: every patched method is reached through a virtual call, a delegate or reflection (no stale inlined copy). Any exception
/// from a view logs once (<see cref="MainMenuScreenGuard"/>), switches the world edit screens off for the activation and rebuilds the
/// vanilla screen in place (home when that fails too).
/// </para>
/// </summary>
internal static class MainMenuWorldEditFeature
{
    public const string Name = "main menu world edit screens";

    private static readonly ConditionalWeakTable<GuiScreen, WorldEditView> Views = new();
    private static bool applied;
    private static bool disabled;
    private static int bypass;

    /// <summary>Patches; returns the patched originals (empty = stay vanilla, logged). Undoes its own partial patches on failure.</summary>
    public static IReadOnlyList<MethodBase> Apply(Harmony harmony, ILogger logger)
    {
        applied = false;
        disabled = false;
        bypass = 0;
        if (!WorldEditVanilla.Resolve(logger, Name))
        {
            return Array.Empty<MethodBase>();
        }
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.RenderToDefaultFramebuffer), new[] { typeof(float) });
        MethodInfo? down = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseDown), new[] { typeof(MouseEvent) });
        MethodInfo? up = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseUp), new[] { typeof(MouseEvent) });
        MethodInfo? move = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseMove), new[] { typeof(MouseEvent) });
        MethodInfo? wheel = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnMouseWheel), new[] { typeof(MouseWheelEventArgs) });
        MethodInfo? keyDown = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnKeyDown), new[] { typeof(KeyEvent) });
        MethodInfo? keyPress = AccessTools.DeclaredMethod(typeof(GuiScreen), nameof(GuiScreen.OnKeyPress), new[] { typeof(KeyEvent) });
        if (render is null || down is null || up is null || move is null || wheel is null || keyDown is null || keyPress is null)
        {
            logger.Warning("[BetterUIX] {0}: GuiScreen's render / input methods were not found; the world edit screens stay vanilla.", Name);
            return Array.Empty<MethodBase>();
        }
        // The views rely on Modify World and Create New World using GuiScreen's own input / render (Customize's OnKeyDown is patched itself).
        foreach (Type screen in new[] { typeof(GuiScreenSingleplayerModify), typeof(GuiScreenSingleplayerNewWorld), typeof(GuiScreenWorldCustomize) })
        {
            foreach (MethodInfo method in new[] { render, down, up, move, wheel, keyPress })
            {
                if (AccessTools.DeclaredMethod(screen, method.Name, new[] { method.GetParameters()[0].ParameterType }) is not null)
                {
                    logger.Warning("[BetterUIX] {0}: {1} overrides {2}; the world edit screens stay vanilla.", Name, screen.Name, method.Name);
                    return Array.Empty<MethodBase>();
                }
            }
        }

        var done = new List<(MethodBase Original, MethodInfo Patch)>();
        try
        {
            Patch(harmony, done, WorldEditVanilla.ModifyInitGui, nameof(ModifyInitPostfix), postfix: true);
            Patch(harmony, done, WorldEditVanilla.CustomizeInitGui, nameof(CustomizeInitPostfix), postfix: true);
            Patch(harmony, done, WorldEditVanilla.NewWorldInitGui, nameof(NewWorldInitPostfix), postfix: true, priority: Priority.First);
            Patch(harmony, done, WorldEditVanilla.CustomizePlayStyleChanged, nameof(PlayStyleChangedPrefix), priority: Priority.Last);
            Patch(harmony, done, WorldEditVanilla.CustomizeOnKeyDown, nameof(CustomizeKeyDownPrefix));
            Patch(harmony, done, WorldEditVanilla.ModifyOnCancel, nameof(BackPrefix));
            Patch(harmony, done, WorldEditVanilla.NewWorldOnBack, nameof(BackPrefix));
            Patch(harmony, done, WorldEditVanilla.CustomizeOnBack, nameof(BackPrefix));
            Patch(harmony, done, render, nameof(RenderPrefix));
            Patch(harmony, done, render, nameof(RenderPostfix), postfix: true);
            Patch(harmony, done, render, nameof(RenderFinalizer), finalizer: true);
            Patch(harmony, done, down, nameof(MouseDownPrefix));
            Patch(harmony, done, up, nameof(MouseUpPrefix));
            Patch(harmony, done, move, nameof(MouseMovePrefix));
            Patch(harmony, done, wheel, nameof(MouseWheelPrefix));
            Patch(harmony, done, keyDown, nameof(KeyDownPrefix));
            Patch(harmony, done, keyPress, nameof(KeyPressPrefix));
        }
        catch
        {
            // Only our own patches: other features patch some of these methods (GuiScreen render / mouse) under the same Harmony id.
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

    private static void Patch(Harmony harmony, List<(MethodBase, MethodInfo)> done, MethodBase original, string patchName, bool postfix = false,
        bool finalizer = false, int priority = Priority.Normal)
    {
        MethodInfo patch = AccessTools.DeclaredMethod(typeof(MainMenuWorldEditFeature), patchName)
            ?? throw new MissingMethodException(nameof(MainMenuWorldEditFeature), patchName);
        var hm = new HarmonyMethod(patch) { priority = priority };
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

    /// <summary>Drops every view (their composers go with the vanilla screens) after the patches were removed.</summary>
    public static void Reset()
    {
        foreach (KeyValuePair<GuiScreen, WorldEditView> pair in Views)
        {
            try
            {
                pair.Value.Detach();
            }
            catch (Exception)
            {
                // Best effort.
            }
        }
        Views.Clear();
        applied = false;
        disabled = false;
        bypass = 0;
    }

    /// <summary>The view of a vanilla screen, if it is shown in the Worlds window right now.</summary>
    internal static bool TryGetView(GuiScreen? screen, [NotNullWhen(true)] out WorldEditView? view)
    {
        view = null;
        return screen is not null && applied && !disabled && Views.TryGetValue(screen, out view);
    }

    /// <summary>Runs a vanilla back handler without the Escape redirect (the views' own back buttons).</summary>
    internal static void RunBypassed(Action action)
    {
        bypass++;
        try
        {
            action();
        }
        finally
        {
            bypass--;
        }
    }

    private static bool Active(GuiScreen screen)
        => applied && !disabled && screen.IsOpened && MainMenuUi.IsGateOpen && MainMenuUi.Config.ReplaceMainMenuWorldEdit
            && MainMenuUi.IsApplied(MainMenuWorldsFeature.Name) && MainMenuUi.TryGetRuntime(MainMenuUi.Api(screen.ScreenManager), out _);

    private static TView Ensure<TView>(GuiScreen screen, System.Func<TView> create)
        where TView : WorldEditView
    {
        if (Views.TryGetValue(screen, out WorldEditView? view) && view is TView typed)
        {
            return typed;
        }
        TView created = create();
        Views.AddOrUpdate(screen, created);
        return created;
    }

    // ------------------------------------------------------------------ crash containment

    /// <summary>
    /// A view threw from <paramref name="where"/>: log once, switch the world edit screens off for this activation, rebuild the vanilla
    /// screen in place (its OnScreenLoaded runs vanilla's init; the postfixes now stand aside); home when that throws too.
    /// </summary>
    private static void Fail(GuiScreen screen, string where, Exception ex)
    {
        MainMenuScreenGuard.Report(Name, where, ex);
        disabled = true;
        if (Views.TryGetValue(screen, out WorldEditView? view))
        {
            try
            {
                view.Detach();
            }
            catch (Exception)
            {
                // Best effort.
            }
            Views.Remove(screen);
        }
        try
        {
            if (screen.IsOpened)
            {
                screen.OnScreenLoaded();
            }
        }
        catch (Exception fallbackEx)
        {
            MainMenuScreenGuard.Report(Name + " fallback", "rebuilding the vanilla screen", fallbackEx);
            MainMenuScreenGuard.GoHomeSafely(screen.ScreenManager);
        }
    }

    /// <summary>The view of an active screen for an input / render hook, or null (vanilla runs).</summary>
    private static WorldEditView? Live(GuiScreen screen)
    {
        if (!applied || disabled || !Views.TryGetValue(screen, out WorldEditView? view))
        {
            return null;
        }
        if (!MainMenuUi.TryGetRuntime(MainMenuUi.Api(screen.ScreenManager), out _))
        {
            // The runtime went away (BetterUIX switched off, theme failure): vanilla's screen in place.
            view.Detach();
            Views.Remove(screen);
            try
            {
                screen.OnScreenLoaded();
            }
            catch (Exception ex)
            {
                MainMenuScreenGuard.Report(Name + " fallback", "rebuilding the vanilla screen", ex);
                MainMenuScreenGuard.GoHomeSafely(screen.ScreenManager);
            }
            return null;
        }
        return view;
    }

    // ------------------------------------------------------------------ init postfixes

    private static void ModifyInitPostfix(GuiScreenSingleplayerModify __instance, SaveGame __0)
    {
        if (!Active(__instance))
        {
            return;
        }
        try
        {
            Ensure(__instance, () => new WorldEditModifyView(__instance)).Init(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "opening Modify World", ex);
        }
    }

    private static void CustomizeInitPostfix(GuiScreenWorldCustomize __instance)
    {
        if (!Active(__instance))
        {
            return;
        }
        try
        {
            Ensure(__instance, () => new WorldEditCustomizeView(__instance)).Init();
        }
        catch (Exception ex)
        {
            Fail(__instance, "opening Customize Playstyle", ex);
        }
    }

    private static void NewWorldInitPostfix(GuiScreenSingleplayerNewWorld __instance)
    {
        if (!Active(__instance))
        {
            return;
        }
        try
        {
            Ensure(__instance, () => new WorldEditNewWorldView(__instance)).Init();
        }
        catch (Exception ex)
        {
            Fail(__instance, "opening Create New World", ex);
        }
    }

    // ------------------------------------------------------------------ vanilla handlers

    private static bool PlayStyleChangedPrefix(GuiScreenWorldCustomize __instance, string __0)
    {
        if (!TryGetView(__instance, out WorldEditView? view) || view is not WorldEditCustomizeView customize)
        {
            return true;
        }
        try
        {
            customize.PlaystyleChangedData(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "changing the playstyle", ex);
        }
        return false;
    }

    private static bool CustomizeKeyDownPrefix(GuiScreenWorldCustomize __instance, KeyEvent __0)
    {
        if (Live(__instance) is not WorldEditCustomizeView view)
        {
            return true;
        }
        try
        {
            view.ScreenKeyDown(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "key down", ex);
        }
        return false;
    }

    /// <summary>Vanilla's back handlers (Escape): the view goes one level instead, unless the view itself runs them.</summary>
    private static bool BackPrefix(GuiScreen __instance, ref bool __result)
    {
        if (bypass > 0 || Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            view.BackPressed();
        }
        catch (Exception ex)
        {
            Fail(__instance, "Escape", ex);
        }
        __result = true;
        return false;
    }

    // ------------------------------------------------------------------ GuiScreen frame and input (filtered by instance)

    private static bool RenderPrefix(GuiScreen __instance, float __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return view.BeforeRender(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "rendering", ex);
            return false;
        }
    }

    private static void RenderPostfix(GuiScreen __instance, float __0)
    {
        if (!applied || disabled || !Views.TryGetValue(__instance, out WorldEditView? view))
        {
            return;
        }
        try
        {
            view.AfterRender(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "rendering the modal layer", ex);
        }
    }

    private static Exception? RenderFinalizer(GuiScreen __instance, Exception? __exception)
    {
        if (__exception is not null && Views.TryGetValue(__instance, out WorldEditView? view))
        {
            try
            {
                view.EndRender();
            }
            catch (Exception)
            {
                // Best effort: the original exception wins.
            }
        }
        return __exception;
    }

    // Input prefixes: every main-menu screen passes here (GuiScreen's own methods); screens without a view leave at the first check,
    // without allocating. True = run vanilla, false = the view handled it (or failed and rebuilt the vanilla screen).

    private static bool MouseDownPrefix(GuiScreen __instance, MouseEvent __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return !view.MouseDown(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "mouse down", ex);
            return false;
        }
    }

    private static bool MouseUpPrefix(GuiScreen __instance, MouseEvent __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return !view.MouseUp(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "mouse up", ex);
            return false;
        }
    }

    private static bool MouseMovePrefix(GuiScreen __instance, MouseEvent __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return !view.MouseMove(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "mouse move", ex);
            return false;
        }
    }

    private static bool MouseWheelPrefix(GuiScreen __instance, MouseWheelEventArgs __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return !view.MouseWheel(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "mouse wheel", ex);
            return false;
        }
    }

    private static bool KeyDownPrefix(GuiScreen __instance, KeyEvent __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return !view.KeyDown(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "key down", ex);
            return false;
        }
    }

    private static bool KeyPressPrefix(GuiScreen __instance, KeyEvent __0)
    {
        if (Live(__instance) is not { } view)
        {
            return true;
        }
        try
        {
            return !view.KeyPress(__0);
        }
        catch (Exception ex)
        {
            Fail(__instance, "key press", ex);
            return false;
        }
    }
}
