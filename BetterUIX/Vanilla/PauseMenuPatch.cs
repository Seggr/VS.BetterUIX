using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// The in-game pause (escape) menu restyle (<see cref="UixVanillaUiConfig.RestylePauseMenu"/>): vanilla's internal
/// <c>GuiDialogEscapeMenu</c> is repainted IN PLACE, never replaced. Patches (Harmony id <see cref="VanillaUiHost.HarmonyId"/>):
/// <list type="bullet">
/// <item>POSTFIX (priority last, so other mods' postfixes ran first and their buttons are included) on <c>EscapeMenuHome</c> and on
/// <c>RequireConfirm(int, string, bool)</c>: vanilla's freshly composed <c>escapemenu</c> / <c>escapemenu-confirm</c> composer is read
/// back and rebuilt under the same name by <see cref="UixPauseMenuBuilder"/> (keys <c>hosttext</c>, <c>internethosttext</c>,
/// <c>switch</c> keep vanilla's castable types; every button keeps its own click handler).</item>
/// <item>PREFIX on <c>OnKeyCombinationToggle</c> and <c>OnEscapePressed</c>: Escape on the restyled confirm returns to the menu (vanilla's
/// Cancel) instead of closing the whole menu.</item>
/// <item>PREFIX on <c>OnRenderGUI</c>: rebuilds the open restyled screen after a window resize or GUI scale change (queued to the next
/// main-thread tick) and draws <c>pause.scrim</c> behind the settings window opened from the menu.</item>
/// </list>
/// Any build failure is logged once, the restyle is switched off for the session and vanilla's composer is composed again; a drawing
/// failure does the same on the next tick. Not gated on BetterMods (in-game UI, normal runtime).
/// </summary>
internal static class PauseMenuPatch
{
    public const string Name = "pause menu";
    public const string HomeComposer = "escapemenu";
    public const string ConfirmComposer = "escapemenu-confirm";

    private const string EscapeMenuTypeName = "Vintagestory.Client.NoObf.GuiDialogEscapeMenu";
    private const string SettingsComposerPrefix = "gamesettings-";

    private static MethodInfo? homeMethod;
    private static MethodInfo? confirmMethod;
    private static MethodInfo? revealLocalMethod;
    private static MethodInfo? revealInetMethod;
    private static FieldInfo? internetHostingField;
    private static FieldInfo? internetWarnField;
    private static FieldInfo? advertiseStatusField;
    private static AccessTools.FieldRef<GuiElementTextButton, ActionConsumable>? onClickRef;
    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? staticElementsRef;

    private static bool failed;
    private static bool building;
    private static readonly HashSet<string> Warned = new();

    // The restyled screen on show (resize detection, Escape on the confirm, failure fallback).
    private static WeakReference<GuiDialog>? dialogRef;
    private static GuiComposer? builtComposer;
    private static bool builtConfirm;
    private static (int Type, string Text, bool Checkbox) lastConfirm;
    private static int builtWidth;
    private static int builtHeight;
    private static float builtScale;
    private static bool rebuildQueued;
    private static long lastCancelMs = NoCancel;
    private const long NoCancel = -100_000L;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Type menu = AccessTools.TypeByName(EscapeMenuTypeName) ?? throw new MissingMemberException(EscapeMenuTypeName);
        MethodInfo home = Require(AccessTools.Method(menu, "EscapeMenuHome", Type.EmptyTypes), menu, "EscapeMenuHome");
        MethodInfo confirm = Require(AccessTools.Method(menu, "RequireConfirm", new[] { typeof(int), typeof(string), typeof(bool) }), menu,
            "RequireConfirm");
        MethodInfo escape = Require(AccessTools.DeclaredMethod(menu, "OnEscapePressed", Type.EmptyTypes), menu, "OnEscapePressed");
        MethodInfo toggle = Require(AccessTools.DeclaredMethod(menu, "OnKeyCombinationToggle"), menu, "OnKeyCombinationToggle");
        MethodInfo render = Require(AccessTools.DeclaredMethod(menu, "OnRenderGUI", new[] { typeof(float) }), menu, "OnRenderGUI");
        revealLocalMethod = Require(AccessTools.Method(menu, "revealLocalIp", new[] { typeof(LinkTextComponent) }), menu, "revealLocalIp");
        revealInetMethod = Require(AccessTools.Method(menu, "revealInetIp", new[] { typeof(LinkTextComponent) }), menu, "revealInetIp");
        internetHostingField = AccessTools.Field(menu, "internethosting") ?? throw new MissingFieldException(menu.Name, "internethosting");
        // Tone only: missing -> neutral lines.
        internetWarnField = AccessTools.Field(menu, "internethostingWarn");
        advertiseStatusField = AccessTools.Field(menu, "advertiseStatus");
        onClickRef = AccessTools.FieldRefAccess<GuiElementTextButton, ActionConsumable>("onClick");
        staticElementsRef = AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>("staticElements");
        homeMethod = home;
        confirmMethod = confirm;

        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(home, postfix: new HarmonyMethod(typeof(PauseMenuPatch), nameof(HomePostfix)) { priority = Priority.Last });
            patched.Add(home);
            harmony.Patch(confirm, postfix: new HarmonyMethod(typeof(PauseMenuPatch), nameof(ConfirmPostfix)) { priority = Priority.Last });
            patched.Add(confirm);
            harmony.Patch(escape, prefix: new HarmonyMethod(typeof(PauseMenuPatch), nameof(EscapePrefix)));
            patched.Add(escape);
            harmony.Patch(toggle, prefix: new HarmonyMethod(typeof(PauseMenuPatch), nameof(TogglePrefix)));
            patched.Add(toggle);
            harmony.Patch(render, prefix: new HarmonyMethod(typeof(PauseMenuPatch), nameof(RenderPrefix)));
            patched.Add(render);
        }
        catch
        {
            // Only this class's patches: SettingsWindowPatch's prefix on the escape menu's OnEscapePressed (same id) stays (TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(PauseMenuPatch));
            throw;
        }
        return patched;
    }

    /// <summary>Whether the restyle runs right now (runtime present, switch on, no earlier failure this session).</summary>
    internal static bool Active => !failed && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.RestylePauseMenu: true };

    internal static UixTheme Theme() => UixRuntime.Current?.Theme ?? throw new InvalidOperationException("No BetterUIX runtime.");

    // ---------- vanilla state readers (used by the builder) ----------

    /// <summary>The composer's elements in composition order (key, element).</summary>
    internal static IEnumerable<KeyValuePair<string, GuiElement>> ElementsOf(GuiComposer composer)
        => staticElementsRef is { } r ? r(composer) : throw new InvalidOperationException("GuiComposer.staticElements is not resolved.");

    internal static ActionConsumable? OnClickOf(GuiElementTextButton button) => onClickRef?.Invoke(button);

    internal static Action<LinkTextComponent>? LinkHandler(GuiDialog dialog, bool local)
    {
        MethodInfo? method = local ? revealLocalMethod : revealInetMethod;
        return method is null ? null : (Action<LinkTextComponent>)Delegate.CreateDelegate(typeof(Action<LinkTextComponent>), dialog, method);
    }

    internal static string InternetHosting(GuiDialog dialog) => internetHostingField?.GetValue(dialog) as string ?? "";

    internal static bool InternetWarn(GuiDialog dialog) => internetWarnField?.GetValue(dialog) is true;

    internal static string? AdvertiseStatus(GuiDialog dialog) => advertiseStatusField?.GetValue(dialog) as string;

    // ---------- patches ----------

    public static void HomePostfix(GuiDialog __instance)
    {
        if (building || !Active)
        {
            return;
        }
        building = true;
        try
        {
            if (__instance.SingleComposer is not { } vanilla || vanilla.DialogName != HomeComposer)
            {
                return;
            }
            GuiComposer? ours = UixPauseMenuBuilder.BuildHome(__instance.Api(), __instance, vanilla, out string? skip);
            if (ours is null)
            {
                WarnOnce("home:" + skip, $"[BetterUIX] Pause menu: the escape menu holds {skip}; keeping vanilla's look for it.");
                return;
            }
            __instance.SingleComposer = ours;
            Remember(__instance, ours, confirm: false);
        }
        catch (Exception ex)
        {
            Fail(ex);
            Rebuild(__instance, confirm: false);
        }
        finally
        {
            building = false;
        }
    }

    public static void ConfirmPostfix(GuiDialog __instance, int type, string text, bool checkbox)
    {
        if (building || !Active)
        {
            return;
        }
        building = true;
        try
        {
            lastConfirm = (type, text, checkbox);
            if (__instance.SingleComposer is not { } vanilla || vanilla.DialogName != ConfirmComposer)
            {
                return;
            }
            GuiComposer? ours = UixPauseMenuBuilder.BuildConfirm(__instance.Api(), vanilla, text, out string? skip);
            if (ours is null)
            {
                WarnOnce("confirm:" + skip, $"[BetterUIX] Pause menu: the confirm holds {skip}; keeping vanilla's look for it.");
                return;
            }
            __instance.SingleComposer = ours;
            Remember(__instance, ours, confirm: true);
        }
        catch (Exception ex)
        {
            Fail(ex);
            Rebuild(__instance, confirm: true);
        }
        finally
        {
            building = false;
        }
    }

    /// <summary>Escape while the restyled confirm shows: back to the menu (vanilla closes the whole menu).</summary>
    public static bool EscapePrefix(GuiDialog __instance, ref bool __result)
    {
        if (!TryCancelConfirm(__instance))
        {
            return true;
        }
        __result = false;
        return false;
    }

    /// <summary>The escape menu's hotkey (Escape) while the restyled confirm shows: back to the menu instead of closing it.</summary>
    public static bool TogglePrefix(GuiDialog __instance, ref bool __result)
    {
        if (!TryCancelConfirm(__instance))
        {
            return true;
        }
        __result = true;
        return false;
    }

    public static void RenderPrefix(GuiDialog __instance)
    {
        if (failed || UixRuntime.Current is not { } runtime || VanillaUiHost.Current is not { Config.RestylePauseMenu: true } host)
        {
            return;
        }
        try
        {
            GuiComposer? composer = __instance.SingleComposer;
            if (composer is null)
            {
                return;
            }
            ICoreClientAPI capi = host.Api;
            if (ReferenceEquals(composer, builtComposer))
            {
                if (!rebuildQueued && (capi.Render.FrameWidth != builtWidth || capi.Render.FrameHeight != builtHeight
                    || Math.Abs(UixPixel.SafeScale(RuntimeEnv.GUIScale) - builtScale) > 0.0001f))
                {
                    rebuildQueued = true;
                    capi.Event.EnqueueMainThreadTask(() => RebuildForResize(__instance), "betteruix-pause-menu-resize");
                }
                return;
            }
            if (composer.DialogName is { } name && name.StartsWith(SettingsComposerPrefix, StringComparison.Ordinal))
            {
                // Decision 5: the scrim stays behind the settings window (which replaces the menu's composer while open).
                UixColor color = UixStyleRegistry.Resolve(UixPauseMenuStyles.ScrimClass, runtime.Theme).Normal.FillFrom;
                var screen = new UixRect(0f, 0f, capi.Render.FrameWidth, capi.Render.FrameHeight);
                runtime.Shapes.Draw(UixShapeStyle.Solid(screen, color, 0f), composer.zDepth - 1f);
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
        }
    }

    // ---------- state ----------

    private static void Remember(GuiDialog dialog, GuiComposer composer, bool confirm)
    {
        ICoreClientAPI capi = dialog.Api();
        dialogRef = new WeakReference<GuiDialog>(dialog);
        builtComposer = composer;
        builtConfirm = confirm;
        builtWidth = capi.Render.FrameWidth;
        builtHeight = capi.Render.FrameHeight;
        builtScale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
    }

    private static bool TryCancelConfirm(GuiDialog dialog)
    {
        try
        {
            if (VanillaUiHost.Current is not { } host)
            {
                return false;
            }
            long now = host.Api.World.ElapsedMilliseconds;
            // One Escape press can reach both hooks (hotkey toggle and GuiManager's Escape pass): swallow the second one.
            if (now - lastCancelMs < 150 && dialog.IsOpened())
            {
                return true;
            }
            if (!Active || !builtConfirm || builtComposer is null || !dialog.IsOpened() || !ReferenceEquals(dialog.SingleComposer, builtComposer))
            {
                return false;
            }
            lastCancelMs = now;
            // Vanilla's Cancel (OnCancel) is exactly EscapeMenuHome.
            homeMethod?.Invoke(dialog, null);
            return true;
        }
        catch (Exception ex)
        {
            Fail(ex);
            return false;
        }
    }

    private static void RebuildForResize(GuiDialog dialog)
    {
        rebuildQueued = false;
        try
        {
            if (!Active || builtComposer is null || !dialog.IsOpened() || !ReferenceEquals(dialog.SingleComposer, builtComposer))
            {
                return;
            }
            if (!builtConfirm)
            {
                homeMethod?.Invoke(dialog, null);
                return;
            }
            bool? on = builtComposer.GetSwitch(UixPauseMenuBuilder.SwitchKey)?.On;
            confirmMethod?.Invoke(dialog, new object[] { lastConfirm.Type, lastConfirm.Text, lastConfirm.Checkbox });
            if (on is { } value && dialog.SingleComposer?.GetSwitch(UixPauseMenuBuilder.SwitchKey) is { } sw)
            {
                sw.On = value;
            }
        }
        catch (Exception ex)
        {
            Fail(ex);
            Rebuild(dialog, builtConfirm);
        }
    }

    /// <summary>Composes vanilla's screen again (after <see cref="Fail"/> the postfixes do nothing, so vanilla's composer stays).</summary>
    private static void Rebuild(GuiDialog dialog, bool confirm)
    {
        bool wasBuilding = building;
        building = true;
        try
        {
            if (confirm)
            {
                confirmMethod?.Invoke(dialog, new object[] { lastConfirm.Type, lastConfirm.Text ?? "", lastConfirm.Checkbox });
            }
            else
            {
                homeMethod?.Invoke(dialog, null);
            }
        }
        catch (Exception inner)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Pause menu: composing vanilla's escape menu again failed: {0}", inner.Message);
        }
        finally
        {
            building = wasBuilding;
            builtComposer = null;
        }
    }

    /// <summary>A restyled element failed while drawing: log once, switch the restyle off and put vanilla's screen back next tick.</summary>
    internal static void RenderFailed(Exception ex)
    {
        bool first = !failed;
        Fail(ex);
        if (!first || VanillaUiHost.Current is not { } host || dialogRef is null || !dialogRef.TryGetTarget(out GuiDialog? dialog))
        {
            return;
        }
        bool confirm = builtConfirm;
        host.Api.Event.EnqueueMainThreadTask(() =>
        {
            if (dialog.IsOpened())
            {
                Rebuild(dialog, confirm);
            }
        }, "betteruix-pause-menu-fallback");
    }

    /// <summary>Logs a non-fatal problem once per <paramref name="what"/>.</summary>
    internal static void Warn(string what, Exception ex)
        => WarnOnce("warn:" + what, $"[BetterUIX] Pause menu: {what} failed: {ex.Message}");

    private static void WarnOnce(string key, string message)
    {
        if (Warned.Add(key))
        {
            VanillaUiHost.Current?.Logger.Warning("{0}", message);
        }
    }

    internal static void Fail(Exception ex)
    {
        if (failed)
        {
            return;
        }
        failed = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] The pause menu restyle failed; using vanilla's escape menu for this session: {0}", ex);
    }

    public static void Reset()
    {
        failed = false;
        building = false;
        Warned.Clear();
        dialogRef = null;
        builtComposer = null;
        builtConfirm = false;
        lastConfirm = default;
        rebuildQueued = false;
        lastCancelMs = NoCancel;
        homeMethod = null;
        confirmMethod = null;
        revealLocalMethod = null;
        revealInetMethod = null;
        internetHostingField = null;
        internetWarnField = null;
        advertiseStatusField = null;
        onClickRef = null;
        staticElementsRef = null;
    }

    private static MethodInfo Require(MethodInfo? method, Type type, string name)
        => method ?? throw new MissingMethodException(type.Name, name);

    private static ICoreClientAPI Api(this GuiDialog dialog)
        => VanillaUiHost.Current?.Api ?? throw new InvalidOperationException("No vanilla UI host.");
}
