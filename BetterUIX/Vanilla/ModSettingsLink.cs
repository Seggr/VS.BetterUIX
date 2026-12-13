using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;
using Vintagestory.ClientNative;

namespace BetterUIX.Vanilla;

/// <summary>
/// The "Mod settings" page of the BetterUIX settings window (in game and on the main menu, <see cref="UixSettingsPages"/>), config
/// <see cref="UixVanillaUiConfig.SettingsModTabsPage"/>. VS 1.22.7 has no API for mods to add settings tabs, so mods patch
/// <c>GuiCompositeSettings</c>: found with BetterMods 1.2.10, which adds its per-mod config tabs through postfixes on the private
/// <c>updateButtonBounds()</c> and <c>ComposerHeader(string, string)</c> and drops unsaved tab edits in a void prefix on
/// <c>OpenSettingsMenu()</c>. BetterUIX's window calls none of the header or page builders, so such tabs and rows would be lost: the page
/// lists every foreign owner that patches them (<see cref="UixForeignSettingsTabs.Sources"/>; mods with a page of their own, Komet, are
/// left out) and offers a button that shows vanilla's settings window for this one open (in game <see cref="SettingsWindowPatch.OpenClassicOnce"/>,
/// on the main menu the screen's vanilla pages), where those tabs and rows work. The next open uses BetterUIX's window again.
/// <para>
/// Not a workaround (the other mods do nothing wrong; BetterUIX bypasses their hooks): nothing is logged as an error. The other mods'
/// bypassed hooks are reported once per owner per session (<see cref="ReportBypassed"/>, CLAUDE.md replacing-prefix rule).
/// </para>
/// </summary>
internal static class ModSettingsLink
{
    public const string PageId = "mod-settings";

    public const string RowId = "modSettingsClassic";

    /// <summary>Composer base name of the page (gets the host's suffix); not one the escape menu treats as a vanilla page.</summary>
    private const string DialogName = "gamesettings-betteruix-modsettings";

    /// <summary><c>Type.Method</c> display name of <c>OpenSettingsMenu</c>, as the yield policy (<see cref="VanillaCompat"/>) names it.</summary>
    public static readonly string OpenTarget = nameof(GuiCompositeSettings) + "." + UixForeignSettingsTabs.OpenMethod;

    private static readonly object Gate = new();
    private static (string Name, MethodBase Method)[]? targets;
    private static volatile bool readFailed;
    private static volatile bool reportFailed;

    /// <summary>
    /// <c>OpenSettingsMenu()</c>, <c>ComposerHeader(string, string)</c>, <c>updateButtonBounds()</c> and the seven <c>On*Options(bool)</c>
    /// builders, resolved by name and signature once (a method missing on this game version is skipped).
    /// </summary>
    private static (string Name, MethodBase Method)[] Targets()
    {
        lock (Gate)
        {
            if (targets is not null)
            {
                return targets;
            }
            var found = new List<(string, MethodBase)>();
            void Add(string name, Type[] args)
            {
                if (AccessTools.Method(typeof(GuiCompositeSettings), name, args) is { } method)
                {
                    found.Add((name, method));
                }
            }
            Add(UixForeignSettingsTabs.OpenMethod, Type.EmptyTypes);
            Add(UixForeignSettingsTabs.HeaderMethod, new[] { typeof(string), typeof(string) });
            Add(UixForeignSettingsTabs.ButtonBoundsMethod, Type.EmptyTypes);
            foreach (UixSettingsPageBuilder builder in UixForeignSettingsTabs.PageBuilders)
            {
                Add(builder.Method, new[] { typeof(bool) });
            }
            targets = found.ToArray();
            return targets;
        }
    }

    /// <summary>Every Harmony patch on the <see cref="Targets"/> (BetterUIX's own included; the pure rules skip them).</summary>
    public static List<UixSettingsHook> ReadHooks()
    {
        var hooks = new List<UixSettingsHook>();
        foreach ((string name, MethodBase method) in Targets())
        {
            if (Harmony.GetPatchInfo(method) is not { } info)
            {
                continue;
            }
            Collect(hooks, info.Prefixes, name, UixPatchKind.Prefix);
            Collect(hooks, info.Postfixes, name, UixPatchKind.Postfix);
            Collect(hooks, info.Transpilers, name, UixPatchKind.Transpiler);
            Collect(hooks, info.Finalizers, name, UixPatchKind.Finalizer);
            // Inner prefixes / postfixes rewrite calls inside the body: treated like a transpiler (as VanillaCompat does).
            Collect(hooks, info.InnerPrefixes, name, UixPatchKind.Transpiler);
            Collect(hooks, info.InnerPostfixes, name, UixPatchKind.Transpiler);
        }
        return hooks;
    }

    private static void Collect(List<UixSettingsHook> into, IEnumerable<Patch>? patches, string method, UixPatchKind kind)
    {
        foreach (Patch patch in patches ?? Array.Empty<Patch>())
        {
            bool returnsVoid = kind == UixPatchKind.Prefix && patch.PatchMethod?.ReturnType == typeof(void);
            into.Add(new UixSettingsHook(patch.owner, method, kind, returnsVoid));
        }
    }

    /// <summary>
    /// The yield policy's honoured hooks for the in-game window (registered by <see cref="SettingsWindowPatch.Apply"/> while the page is
    /// switched on): void prefixes on <c>OpenSettingsMenu</c> (<see cref="UixForeignSettingsTabs.HonouredOpenHooks"/>). Never throws (empty).
    /// </summary>
    public static IEnumerable<UixHonouredHook> HonouredOpenHooks()
    {
        try
        {
            return UixForeignSettingsTabs.HonouredOpenHooks(ReadHooks(), OpenTarget);
        }
        catch (Exception ex)
        {
            ReadFailed(VanillaUiHost.Current?.Logger, ex);
            return Array.Empty<UixHonouredHook>();
        }
    }

    /// <summary>Whether the page is switched on for <paramref name="handler"/>'s side (in game: the host's config; main menu: the menu's).</summary>
    public static bool Enabled(IGameSettingsHandler handler) => handler.IsIngame ? EnabledInGame() : EnabledOnMainMenu();

    // Separate methods: the main menu never touches the in-game host type (and the reverse).
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool EnabledInGame() => VanillaUiHost.Current is { Config.SettingsModTabsPage: true };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool EnabledOnMainMenu() => MainMenuHost.Config.SettingsModTabsPage;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ILogger? Logger(IGameSettingsHandler handler) => handler.IsIngame ? InGameLogger() : MainMenuHost.Logger;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static ILogger? InGameLogger() => VanillaUiHost.Current?.Logger;

    /// <summary>The foreign settings sources for <paramref name="handler"/>'s window (Komet left out where it has its own page). Never throws.</summary>
    public static IReadOnlyList<UixForeignSettingsSource> Sources(IGameSettingsHandler handler)
    {
        try
        {
            // Owners with their own page are not hand-off sources: Komet (in game) and BetterMods while its tabs are native pages.
            var dedicated = new List<string>();
            if (KometSettingsLink.Available(handler))
            {
                dedicated.Add(KometSettingsLink.ModId);
            }
            if (ModSettingsBridge.Active(handler))
            {
                dedicated.Add(BetterModsSettingsApi.ModId);
            }
            return UixForeignSettingsTabs.Sources(ReadHooks(), dedicated);
        }
        catch (Exception ex)
        {
            ReadFailed(Logger(handler), ex);
            return Array.Empty<UixForeignSettingsSource>();
        }
    }

    /// <summary>The page, or null when it is switched off or no other mod adds settings to vanilla's window.</summary>
    public static UixSettingPage? Page(IGameSettingsHandler handler, Action openClassic)
    {
        if (!Enabled(handler))
        {
            return null;
        }
        IReadOnlyList<UixForeignSettingsSource> sources = Sources(handler);
        if (sources.Count == 0)
        {
            return null;
        }
        ICoreClientAPI? capi = handler.Api;
        string title = L("settings-modsettings-page", "Mod settings");
        var rows = new List<UixSettingRow>
        {
            new()
            {
                Id = "modSettingsNote",
                Kind = UixSettingKind.Info,
                Label = L("settings-modsettings-note",
                    "These mods add settings to the classic settings window, which BetterUIX's window does not show. Open the classic window to use them; the next time you open Settings, BetterUIX's window is back."),
                Keywords = new[] { "mod", "mods" },
            },
        };
        for (int i = 0; i < sources.Count; i++)
        {
            UixForeignSettingsSource source = sources[i];
            string name = DisplayName(capi, source.Owner);
            rows.Add(new UixSettingRow
            {
                Id = "modSettingsSource" + i,
                Kind = UixSettingKind.Info,
                Label = Format(L("settings-modsettings-source", "{0}: {1}"), "{0}: {1}", name, Describe(source)),
                Keywords = new[] { "mod", source.Owner, name },
            });
        }
        rows.Add(new UixSettingRow
        {
            Id = RowId,
            Kind = UixSettingKind.Button,
            Label = L("settings-modsettings-open-label", "Classic settings window"),
            Description = L("settings-modsettings-open-description",
                "Shows the game's own settings window once, with the tabs and options these mods add."),
            ButtonText = L("settings-modsettings-open", "Open classic settings window"),
            Keywords = new[] { "mod", "mods", "classic", "vanilla", "tabs" },
            OnClick = openClassic,
        });
        return new UixSettingPage(PageId, title, UixIcon.Layers, DialogName, new[] { new UixSettingSection(title, rows) });
    }

    /// <summary>"adds settings tabs", "adds options to Graphics, Sound" or both (localised).</summary>
    private static string Describe(UixForeignSettingsSource source)
    {
        var parts = new List<string>();
        if (source.AddsTabs)
        {
            parts.Add(L("settings-modsettings-tabs", "adds settings tabs"));
        }
        if (source.AddsRows)
        {
            string pages = string.Join(", ", source.Pages.Select(p => UixForeignSettingsTabs.HeaderLangKeyOf(p) is { } key ? Lang.Get(key) : p));
            parts.Add(Format(L("settings-modsettings-rows", "adds options to {0}"), "adds options to {0}", pages));
        }
        return string.Join("; ", parts);
    }

    /// <summary>
    /// The mod name of Harmony id <paramref name="owner"/> (<see cref="UixForeignSettingsTabs.ModIdCandidates"/>), else the id itself.
    /// Never throws. First the client API's mod loader (<c>capi.ModLoader.GetMod</c>): in game it knows every started mod. On the main
    /// menu that loader is <c>ScreenManager.modloader</c> (VS 1.22.7), which only ran <c>LoadModInfos</c> / <c>DisableAndVerify</c> and never
    /// <c>LoadMods</c>, so its <c>GetMod</c> / <c>Mods</c> (backed by <c>loadedMods</c>) are empty there. The fallback is the enabled,
    /// verified mod list the screen manager hands to <c>CrashReporter.LoadedMods</c> (public, set in <c>ScreenManager.loadMods</c>), the
    /// only public list of mods on the menu.
    /// </summary>
    public static string DisplayName(ICoreClientAPI? api, string owner)
    {
        foreach (string id in UixForeignSettingsTabs.ModIdCandidates(owner))
        {
            string? name = null;
            try
            {
                name = api?.ModLoader?.GetMod(id)?.Info?.Name;
            }
            catch (Exception)
            {
                // Main-menu API members may throw; the loaded-mod list below is the fallback.
            }
            if (string.IsNullOrWhiteSpace(name))
            {
                try
                {
                    name = CrashReporter.LoadedMods?
                        .FirstOrDefault(m => string.Equals(m?.Info?.ModID, id, StringComparison.OrdinalIgnoreCase))?.Info?.Name;
                }
                catch (Exception)
                {
                    name = null;
                }
            }
            if (!string.IsNullOrWhiteSpace(name))
            {
                return name.Trim();
            }
        }
        return owner;
    }

    /// <summary>
    /// About to replace vanilla's settings window (in game or on the main menu): one Notification per foreign Harmony owner per
    /// <paramref name="log"/> session that patches a vanilla header or page builder the BetterUIX window never calls. Owners whose
    /// tabs or options the "Mod settings" page lists get a hint to it; Komet (in game) a hint to its own page. Logging only; never throws.
    /// </summary>
    /// <param name="replacement">The replacement's name in the message (e.g. "BetterUIX's settings window").</param>
    /// <param name="restore">How to get vanilla's window back (the config key), or null.</param>
    public static void ReportBypassed(ILogger? logger, UixBypassedHookLog log, IGameSettingsHandler handler, string replacement, string? restore)
    {
        if (logger is null)
        {
            return;
        }
        try
        {
            var hooks = new List<UixBypassedHook>();
            foreach (UixSettingsHook hook in ReadHooks())
            {
                // OpenSettingsMenu itself: BetterUIX's replacing prefix (Priority.Last in game and on the main menu) skips only the ORIGINAL
                // body. VS 1.22.7's Harmony (MethodCreator.AddPrefixes / AddPostfixes, checked in the decompile) still runs every prefix that
                // sorts before it, every postfix and every finalizer; prefixes after a returns-false prefix run only when they do not affect the
                // original (void, no __result / ref args). With ours last, no foreign prefix sorts after it, so of the hooks on OpenSettingsMenu
                // only transpilers (they rewrite the skipped body) are bypassed. Its callees (On*Options, ComposerHeader, updateButtonBounds)
                // are listed separately.
                if (string.Equals(hook.Method, UixForeignSettingsTabs.OpenMethod, StringComparison.Ordinal) && hook.Kind != UixPatchKind.Transpiler)
                {
                    continue;
                }
                hooks.Add(new UixBypassedHook(hook.Owner, nameof(GuiCompositeSettings) + "." + hook.Method));
            }
            IReadOnlyList<UixBypassedHookGroup> groups = UixBypassedHooks.ByForeignOwner(hooks);
            if (groups.Count == 0)
            {
                return;
            }
            IReadOnlyList<UixForeignSettingsSource> sources = Enabled(handler) ? Sources(handler) : Array.Empty<UixForeignSettingsSource>();
            foreach (UixBypassedHookGroup group in groups)
            {
                if (!log.TryReport(group.Owner))
                {
                    continue;
                }
                string? hint = null;
                if (handler.IsIngame && UixBypassedHooks.IsOwnedBy(group.Owner, KometSettingsLink.ModId))
                {
                    hint = "Komet's options are reachable through the \"Komet\" page of BetterUIX's settings window (or the .komet chat command)";
                }
                else if (UixBypassedHooks.IsOwnedBy(group.Owner, BetterModsSettingsApi.ModId) && ModSettingsBridge.Active(handler))
                {
                    hint = "Its settings tabs are native pages under \"Mods\" in BetterUIX's settings window (BetterMods' settings tabs API)";
                }
                else if (sources.FirstOrDefault(s => string.Equals(s.Owner, group.Owner, StringComparison.OrdinalIgnoreCase)) is { } source)
                {
                    hint = (source.AddsTabs ? "Its settings tabs are" : "Its options are")
                        + " reachable through the \"Mod settings\" page of BetterUIX's settings window (button \"Open classic settings window\")";
                }
                logger.Notification("{0}", UixBypassedHooks.Message(replacement, group, restore, hint));
            }
        }
        catch (Exception ex)
        {
            if (!reportFailed)
            {
                reportFailed = true;
                logger.Warning("[BetterUIX] Settings window: checking other mods' patches on the vanilla settings pages failed: {0}", ex.Message);
            }
        }
    }

    private static void ReadFailed(ILogger? logger, Exception ex)
    {
        if (readFailed)
        {
            return;
        }
        readFailed = true;
        try
        {
            logger?.Warning("[BetterUIX] Settings: reading other mods' patches on the vanilla settings window failed: {0}", ex.Message);
        }
        catch (Exception)
        {
            // Logging must never break the settings window.
        }
    }

    private static string L(string key, string fallback) => UixSettingsPages.L(key, fallback);

    /// <summary><paramref name="template"/> filled with <paramref name="args"/>; a broken translation falls back to <paramref name="fallback"/>.</summary>
    private static string Format(string template, string fallback, params object[] args)
    {
        try
        {
            return string.Format(template, args);
        }
        catch (FormatException)
        {
            return string.Format(fallback, args);
        }
    }

    /// <summary>Session end: log a failure again.</summary>
    public static void Reset()
    {
        readFailed = false;
        reportFailed = false;
    }
}
