using System;
using System.Collections.Generic;
using BetterUIX.Api;
using BetterUIX.Compat;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Deps;
using BetterUIX.Fonts;
using BetterUIX.Showcase;
using BetterUIX.Vanilla;
using BetterUIX.Vanilla.LuceneHandbook;
using BetterUIX.Vanilla.MainMenu;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX;

/// <summary>
/// Client entry point: loads the theme, registers the bundled fonts, starts the BetterUIX runtime
/// (which compiles the SDF shader), applies the theme to GuiStyle and wires the showcase hotkey.
/// </summary>
public sealed class BetterUixModSystem : ModSystem
{
    public const string AssetDomain = "betteruix";
    private const string ShowcaseHotkey = "betteruix-showcase";

    private ICoreClientAPI? capi;
    private FontRegistrar? fonts;
    private UixRuntime? runtime;
    private ThemeHost? themeHost;
    private UixShowcaseDialog? showcase;
    private VanillaUiHost? vanillaUi;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

    /// <summary>Early, so the theme and fonts are in place before other mods build their dialogs.</summary>
    public override double ExecuteOrder() => 0.01;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        ILogger logger = Mod.Logger;

        // Which build is loaded: version + git stamp (branch@hash[-dirty], see BetterUIX.csproj BetterUixBuildStamp). Builds from
        // different checkouts share one zip name, so this line is the only way to tell them apart in client-main.log.
        logger.Notification("[BetterUIX] Starting {0}",
            UixBuildStamp.Describe("BetterUIX", Mod.Info?.Version, UixBuildStamp.Read(typeof(BetterUixModSystem).Assembly)));

        // Lucene.NET ships inside BetterUIX.dll (resources BetterUIX.Deps.*.dll); the module initializer already installed the resolver,
        // this binds the logger (a load failure only disables the Lucene handbook search).
        EmbeddedDependencies.Bind(logger);

        // Workarounds for other mods' mistakes ask ModCompat whether the offending mod is loaded: bind this session first.
        ModCompat.Init(api, logger);

        // The main menu's BetterUIX runtime and theme host step aside for this session (restarted on the next menu frame after Dispose).
        MainMenuUi.OnSessionStarting();
        // A world-exit re-check still queued for the previous world stops: this start re-activates the menu patches itself.
        MainMenuWorldExitRecheck.SessionStarted();

        themeHost = ThemeHost.Load(logger);

        // Data-defined style classes (ModConfig/betteruix-styles/*.json), registered before any element resolves a class.
        StyleConfig.Load(logger);

        fonts = new FontRegistrar(logger);
        try
        {
            fonts.RegisterModFonts(Mod, AssetDomain);
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] Font registration failed: {0}", ex);
        }

        // Read before the runtime starts and the GuiStyle write: the UI font choice shapes the session theme, and the GuiStyle yield mode
        // (CompatModes "GuiStyleBridge") lives in the vanilla UI config too.
        UixVanillaUiConfig vanillaConfig = VanillaUiConfig.Load(logger);
        // As early as the config allows, long before this world can close: Overhaul lib legacy compat 1.2.18's UnpatchAll(null) on world
        // exit is scoped to its own Harmony id, so it cannot strip every mod's patches (process-lifetime prefix; gate per session).
        OverhaulLibUnpatchAllScope.Install(logger, vanillaConfig);
        // After the font registration: a weight Cairo cannot resolve falls back to Regular.
        themeHost.SetFontChoice(vanillaConfig.UiFontWeight, vanillaConfig.UiFontItalic, live: false);
        UixTheme theme = themeHost.Theme;
        VerifyFont(logger, theme.Typography.FontFamily);
        VerifyFont(logger, theme.Typography.MediumFontFamily);

        runtime = UixRuntime.Start(api, theme, AssetDomain);
        if (!runtime.Shapes.IsReady)
        {
            logger.Warning("[BetterUIX] SDF shape shader is not ready; shapes will use the flat fallback.");
        }

        themeHost.GuiStyleMode = vanillaConfig.CompatModeOf(UixCompatFeatures.GuiStyleBridge, true);
        themeHost.ApplyToGuiStyle();
        // After this world (TODO-0348): GuiStyle fields still holding our values once every mod disposed go back to vanilla.
        GuiStyleSessionEndReset.Install(logger, themeHost.GuiStyleMode);

        // Vanilla UI replacement (Harmony, id "betteruix.vanilla"): a failure leaves the vanilla UI in place.
        try
        {
            vanillaUi = VanillaUiHost.Start(api, logger, vanillaConfig);
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Vanilla UI replacement could not start; keeping the vanilla UI: {0}", ex);
        }

        // Main menu welcome screen (FEAT-0057): process-lifetime patches, only with BetterMods enabled; a no-op when BetterMods'
        // early-load hook already applied them. Never removed in Dispose (the menu shows after this session).
        MainMenuEarlyEntry.LoadFromModSystem(api);

        api.Input.RegisterHotKey(ShowcaseHotkey, "BetterUIX: toggle showcase", GlKeys.U, HotkeyType.GUIOrOtherControls,
            ctrlPressed: true, shiftPressed: true);
        api.Input.SetHotKeyHandler(ShowcaseHotkey, _ => ToggleShowcase());

        RegisterThemeCommand(api);
        RegisterCompatCommand(api);

        // Handbook search preview (DES-0018, EnableLuceneHandbook): hotkey + .uixhandbook now, the index from LevelFinalize on (only
        // when the embedded Lucene.NET dependencies load). Never throws.
        LuceneHandbookFeature.Start(api, logger, vanillaConfig);

        // Modder API (BetterUIX.Api): typed facade + event bus listeners (betteruix:toast, ...). A failure only disables the API.
        try
        {
            BetterUixApi.Start(api, vanillaConfig.AllowModToasts);
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] Modder API could not start: {0}", ex);
        }
    }

    /// <summary>
    /// <c>.uixtheme</c> lists the presets; <c>.uixtheme &lt;id or name&gt;</c> switches live and saves the preset (same path as
    /// the settings window's Theme row). The switch runs on the next tick, outside the chat dialog's input handling.
    /// </summary>
    private void RegisterThemeCommand(ICoreClientAPI api)
    {
        api.ChatCommands.Create("uixtheme")
            .WithDescription(Lang.Get("betteruix:command-uixtheme-desc"))
            .WithArgs(api.ChatCommands.Parsers.OptionalAll("preset"))
            .HandleWith(args =>
            {
                ThemeHost? host = themeHost;
                string? query = (args.Parsers[0].GetValue() as string)?.Trim();
                if (host is null)
                {
                    return TextCommandResult.Error("BetterUIX theme is not loaded.");
                }
                if (string.IsNullOrEmpty(query))
                {
                    return TextCommandResult.Success(Lang.Get("betteruix:command-uixtheme-list") + "\n"
                        + string.Join("\n", UixThemePresets.ListLines(host.Preset.Id)));
                }
                if (!UixThemePresets.TryFind(query, out UixThemePreset preset))
                {
                    return TextCommandResult.Error(Lang.Get("betteruix:command-uixtheme-unknown", query, string.Join(", ", UixThemePresets.Ids)));
                }
                api.Event.EnqueueMainThreadTask(() =>
                {
                    bool ok;
                    try
                    {
                        ok = host.SelectAndSave(preset.Id, "command .uixtheme");
                    }
                    catch (Exception ex)
                    {
                        api.Logger.Error("[BetterUIX] Switching the theme preset to '{0}' failed: {1}", preset.Id, ex);
                        ok = false;
                    }
                    if (!ok)
                    {
                        api.ShowChatMessage(Lang.Get("betteruix:command-uixtheme-failed", preset.Id));
                    }
                }, "betteruix-command-theme");
                return TextCommandResult.Success(Lang.Get("betteruix:command-uixtheme-done", preset.Label));
            });
    }

    /// <summary>
    /// <c>.uixcompat</c> prints the yield-mode report: one line per feature (applied / yielded to &lt;owner&gt;: reason / no-op /
    /// disabled), re-evaluated now, plus the GuiStyle fields left to other mods.
    /// </summary>
    private static void RegisterCompatCommand(ICoreClientAPI api)
    {
        api.ChatCommands.Create("uixcompat")
            .WithDescription(Lang.Get("betteruix:command-uixcompat-desc"))
            .HandleWith(_ =>
            {
                if (VanillaUiHost.Current is not { } host)
                {
                    return TextCommandResult.Error(Lang.Get("betteruix:command-uixcompat-none"));
                }
                // Chat renders VTML: escape the title and every report line (a literal '<' would swallow the rest), one line each.
                var lines = new List<string> { Lang.Get("betteruix:command-uixcompat-title") };
                lines.AddRange(host.CompatReport(reevaluate: true));
                return TextCommandResult.Success(UixVtml.EscapeLines(lines));
            });
    }

    private static void VerifyFont(ILogger logger, string family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            return;
        }
        try
        {
            if (FontRegistrar.CairoResolvesFamily(family))
            {
                logger.Notification("[BetterUIX] Cairo resolves font family '{0}'.", family);
            }
            else
            {
                logger.Warning("[BetterUIX] Cairo does NOT resolve font family '{0}'; text will use the fallback font.", family);
            }
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Could not verify font family '{0}': {1}", family, ex.Message);
        }
    }

    private bool ToggleShowcase()
    {
        if (capi is null || themeHost is null)
        {
            return false;
        }
        showcase ??= new UixShowcaseDialog(capi, themeHost);
        if (showcase.IsOpened())
        {
            showcase.TryClose();
        }
        else
        {
            showcase.TryOpen();
        }
        return true;
    }

    public override void Dispose()
    {
        // First, so a failing step below cannot skip it: on a later frame (after every mod's Dispose, in any order) re-apply the main
        // menu patches if another mod removed every Harmony patch while the world closed (e.g. UnpatchAll(null)). Never throws.
        MainMenuWorldExitRecheck.Schedule();
        if (showcase is not null)
        {
            if (showcase.IsOpened())
            {
                showcase.TryClose();
            }
            showcase.Dispose();
            showcase = null;
        }
        BetterUixApi.Stop();
        LuceneHandbookFeature.Dispose();
        vanillaUi?.Dispose();
        vanillaUi = null;
        UixToasts.Reset();
        UixOverlays.Reset();
        UixPopups.CloseAll();
        themeHost?.Dispose();
        themeHost = null;
        runtime?.Dispose();
        runtime = null;
        fonts?.Dispose();
        fonts = null;
        capi = null;
        // After the session's runtime and theme host are gone: the main menu may start its own again.
        MainMenuUi.OnSessionEnded();
        base.Dispose();
    }
}
