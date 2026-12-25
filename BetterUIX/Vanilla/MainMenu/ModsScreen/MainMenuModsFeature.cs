using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Main menu round 2, FEAT-0063: BetterMods' Mods screen restyled from BetterUIX (<see cref="UixVanillaUiConfig.RestyleBetterModsScreen"/>,
/// applied by <see cref="MainMenuHost"/> only through the main-menu gate, i.e. only while BetterMods is installed and enabled). Without
/// BetterMods the gate is closed and vanilla's <c>GuiScreenMods</c> stays vanilla: this feature never restyles the vanilla screen.
/// <para>
/// Paint only, AFTER BetterMods (every postfix on a method BetterMods patches is ordered <c>after: bettermods</c>; nothing is skipped
/// or transpiled; every element key, type, bounds and delegate BetterMods or vanilla reads stays as it was). A contract check
/// (<see cref="UixModsScreenContract"/> via <see cref="BetterModsBridge"/>) runs first: any BetterMods member missing and nothing is
/// patched (logged once), so the screen keeps BetterMods' look. At runtime each part (cards, screen, shell, buttons, scrollbar, banners,
/// tab dot) switches itself off for the activation on its first failure (logged once) and that part draws like BetterMods again; cards
/// stay BetterMods' whenever BetterMods' own card layout is off (its IL edits did not land). Patches: <see cref="ModsCardPatch"/>,
/// <see cref="ModsScreenPatch"/>; new element: <see cref="ModsNoticeBanners"/>. Round 3: BetterMods' question screens and config editor
/// (<see cref="BetterModsPopups"/>, same key, painted by the shared draws; applied only when the screen part is). (The detail pane and card selection were removed on
/// user request, 2026-12-05: BetterMods' hover tooltip behaves as BetterMods does.) 2026-12-06: the mod manager layout (approved mockup
/// variant C, <see cref="ModManagerLayout"/>, same key) re-arranges the screen on top of the restyle - BetterMods' elements are MOVED
/// (never removed or re-keyed), rows replace the cards; it needs <see cref="UixModManagerContract"/> and a window large enough for it,
/// else the paint-only restyle above stays.
/// </para>
/// </summary>
internal static class MainMenuModsFeature
{
    public const string Name = "main menu mods screen restyle";

    /// <summary>BetterMods' Harmony id: BetterUIX's postfixes on methods BetterMods patches run after BetterMods'.</summary>
    public const string BetterModsHarmonyId = "bettermods";

    /// <summary>Patches and returns the patched originals; null keeps the Mods screen as BetterMods draws it (logged).</summary>
    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        Reset();
        BetterModsBridge? bridge = BetterModsBridge.TryCreate(logger, MainMenuHost.Config.RestyleBetterModsIconButtons);
        if (bridge is null || !ModsCardPatch.ResolveFields(logger))
        {
            return null;
        }
        bool screen = ModsScreenPatch.ResolveFields(logger);

        MethodInfo compose = Declared(typeof(GuiElementModCell), "Compose", Type.EmptyTypes);
        MethodInfo render = Declared(typeof(GuiElementModCell), nameof(GuiElementModCell.OnRenderInteractiveElements), new[] { typeof(ICoreClientAPI), typeof(float) });
        MethodInfo createCell = Declared(typeof(GuiScreenMods), "createCellElem", new[] { typeof(ModCellEntry), typeof(ElementBounds) });
        MethodInfo initGui = Declared(typeof(GuiScreenMods), "InitGui", Type.EmptyTypes);
        Type[] composeArgs = { typeof(Context), typeof(ImageSurface) };
        MethodInfo dialogBackground = Declared(typeof(GuiElementDialogBackground), nameof(GuiElement.ComposeElements), composeArgs);
        MethodInfo inset = Declared(typeof(GuiElementInset), nameof(GuiElement.ComposeElements), composeArgs);
        MethodInfo textButton = Declared(typeof(GuiElementTextButton), nameof(GuiElement.ComposeElements), composeArgs);
        MethodInfo scrollbarCompose = Declared(typeof(GuiElementScrollbar), nameof(GuiElement.ComposeElements), composeArgs);
        MethodInfo scrollbarRecompose = Declared(typeof(GuiElementScrollbar), nameof(GuiElementScrollbar.RecomposeHandle), Type.EmptyTypes);
        MethodInfo scrollbarRender = Declared(typeof(GuiElementScrollbar), nameof(GuiElement.RenderInteractiveElements), new[] { typeof(float) });

        var patched = new List<MethodBase>();
        try
        {
            Patch(harmony, patched, compose, postfix: After(nameof(ModsCardPatch.ComposePostfix), typeof(ModsCardPatch)));
            Patch(harmony, patched, render, prefix: Hm(nameof(ModsCardPatch.RenderPrefix), typeof(ModsCardPatch)),
                postfix: Hm(nameof(ModsCardPatch.RenderPostfix), typeof(ModsCardPatch)));
            Patch(harmony, patched, createCell, postfix: After(nameof(ModsCardPatch.CreateCellPostfix), typeof(ModsCardPatch)));
            if (screen)
            {
                Patch(harmony, patched, initGui, postfix: After(nameof(ModsScreenPatch.InitGuiPostfix), typeof(ModsScreenPatch)));
                // Shared with the in-game host (same id): managed by ModsScreenPatch itself, not returned (see ApplyShared).
                ModsScreenPatch.ApplyShared(harmony, dialogBackground, inset, textButton, scrollbarCompose, scrollbarRecompose, scrollbarRender);
                Patch(harmony, patched, bridge.TabsRender, postfix: After(nameof(ModsScreenPatch.TabsRenderPostfix), typeof(ModsScreenPatch)));
                // Round 3: BetterMods' question screens (painted by the shared draws above). Last, never throws, cleans up after itself.
                BetterModsPopups.Apply(harmony, logger, patched);
                // BetterMods' license, install queue, log and progress windows and its notifications (a key each): never throw either.
                BetterModsWindows.Apply(harmony, logger, patched);
                BetterModsToasts.Apply(harmony, logger, patched);
                // BetterMods 1.2.8+'s own close X in the shared close recipe: optional, never throws, cleans up after itself.
                ApplyCloseRestyle(harmony, logger, bridge, patched);
                // BetterMods 1.2.15+'s icon card buttons (key RestyleBetterModsIconButtons): optional, never throws, cleans up after itself.
                ApplyIconButtons(harmony, logger, bridge, patched);
                // The mod manager layout (variant C, same key): optional, never throws, cleans up after itself.
                ApplyLayout(harmony, logger, bridge, patched);
            }
        }
        catch
        {
            // Only the patch methods of this step's classes: other owners of the shared id keep theirs (TODO-0295). The shared draws
            // (ModsScreenPatch.ApplyShared) are on methods not listed here and stay with their reference count.
            VanillaUiPatching.RollBack(harmony, patched, PatchClasses);
            Reset();
            throw;
        }
        ModsScreenState.Bridge = bridge;
        logger.Notification("[BetterUIX] Mods screen restyle: BetterMods {0} matches; cards{1} restyled.", bridge.Version,
            screen ? ", window, list scrollbar, notices and buttons" : " only");
        return patched;
    }

    /// <summary>
    /// Patches the mod manager layout's extra methods (row height, chip filter, the replaced tab strip, the bulk checkbox, the rows'
    /// version zone). Any miss or failure leaves the layout out (logged) and keeps the paint-only restyle.
    /// </summary>
    private static void ApplyLayout(Harmony harmony, ILogger logger, BetterModsBridge bridge, List<MethodBase> patched)
    {
        ModManagerBridge? manager = ModManagerBridge.TryCreate(logger);
        if (manager is null)
        {
            return;
        }
        var applied = new List<(MethodBase Original, MethodInfo Patch)>();
        try
        {
            void Add(MethodBase original, string name, bool prefix, bool afterBetterMods = false)
            {
                MethodInfo patch = AccessTools.DeclaredMethod(name.StartsWith("Cards.", StringComparison.Ordinal) ? typeof(ModsCardPatch) : typeof(ModManagerLayout),
                    name.Replace("Cards.", "")) ?? throw new MissingMethodException(name);
                var hm = new HarmonyMethod(patch);
                if (afterBetterMods)
                {
                    hm.after = new[] { BetterModsHarmonyId };
                }
                harmony.Patch(original, prefix: prefix ? hm : null, postfix: prefix ? null : hm);
                applied.Add((original, patch));
            }

            Add(Declared(typeof(GuiElementModCell), "UpdateCellHeight", Type.EmptyTypes), "Cards." + nameof(ModsCardPatch.UpdateCellHeightPostfix), false, true);
            Add(Declared(typeof(GuiScreenMods), "LoadModCells", Type.EmptyTypes), nameof(ModManagerLayout.LoadModCellsPostfix), false, true);
            Add(manager.ReloadShownCells, nameof(ModManagerLayout.ReloadShownCellsPostfix), false);
            Add(bridge.TabsRender, nameof(ModManagerLayout.TabsRenderPrefix), true);
            Add(manager.TabsMouseDown, nameof(ModManagerLayout.TabsInputPrefix), true);
            Add(manager.TabsWheel, nameof(ModManagerLayout.TabsInputPrefix), true);
            Add(AccessTools.DeclaredMethod(bridge.ProfileTabsType, "TryGetTabRect") ?? throw new MissingMethodException(bridge.ProfileTabsType.Name, "TryGetTabRect"),
                nameof(ModManagerLayout.TabRectPostfix), false);
            Add(manager.BulkRender, nameof(ModManagerLayout.BulkRenderPrefix), true);
            Add(manager.BulkCompose, nameof(ModManagerLayout.BulkComposePrefix), true);
            Add(Declared(typeof(GuiScreenMods), "InitGui", Type.EmptyTypes), nameof(ModManagerLayout.InitGuiPrefix), true);
            Type cellLayout = AccessTools.TypeByName(UixModsScreenContract.ModCellLayout) ?? throw new TypeLoadException(UixModsScreenContract.ModCellLayout);
            Add(AccessTools.DeclaredMethod(cellLayout, "TryGetVersionZone") ?? throw new MissingMethodException(cellLayout.Name, "TryGetVersionZone"),
                "Cards." + nameof(ModsCardPatch.VersionZonePostfix), false);
        }
        catch (Exception ex)
        {
            foreach ((MethodBase original, MethodInfo patch) in applied)
            {
                try
                {
                    harmony.Unpatch(original, patch);
                }
                catch (Exception)
                {
                    // Best effort: the rest goes with the main-menu patches.
                }
            }
            logger.Warning("[BetterUIX] Mods screen layout: could not patch it; keeping BetterMods' arrangement: {0}", ex.Message);
            return;
        }
        foreach (MethodBase original in applied.Select(a => a.Original).Distinct())
        {
            if (!patched.Contains(original))
            {
                patched.Add(original);
            }
        }
        ModManagerLayout.Manager = manager;
        logger.Notification("[BetterUIX] Mods screen layout: sidebar + mod list applied (BetterMods {0}).", bridge.Version);
    }

    /// <summary>
    /// Patches BetterMods' own close X (<see cref="BetterModsCloseRestyle"/>) when this BetterMods has one (1.2.8+); without the type
    /// nothing is patched (BetterUIX adds its own X instead). A failure removes what it patched and keeps BetterMods' X as it is (logged).
    /// </summary>
    private static void ApplyCloseRestyle(Harmony harmony, ILogger logger, BetterModsBridge bridge, List<MethodBase> patched)
    {
        var own = new List<MethodBase>();
        try
        {
            BetterModsCloseRestyle.Apply(harmony, bridge, own, logger);
        }
        catch (Exception ex)
        {
            // Only BetterModsCloseRestyle's own patch methods (best effort): the rest goes with the main-menu patches.
            VanillaUiPatching.RollBack(harmony, own, typeof(BetterModsCloseRestyle));
            logger.Warning("[BetterUIX] Mods screen restyle: could not restyle BetterMods' close button; it keeps BetterMods' look: {0}", ex.Message);
            return;
        }
        patched.AddRange(own);
    }

    /// <summary>
    /// Patches BetterMods' icon card buttons (<see cref="BetterModsIconButtons"/>) when this BetterMods has them and the key is on; a failure
    /// removes what it patched and leaves them as BetterMods draws them (logged). The card and row drawing reads the bridge's icons either way.
    /// </summary>
    private static void ApplyIconButtons(Harmony harmony, ILogger logger, BetterModsBridge bridge, List<MethodBase> patched)
    {
        var own = new List<MethodBase>();
        try
        {
            BetterModsIconButtons.Apply(harmony, bridge, own, logger);
        }
        catch (Exception ex)
        {
            VanillaUiPatching.RollBack(harmony, own, typeof(BetterModsIconButtons));
            BetterModsIconButtons.Reset();
            // Logged once; the part stays off for the activation, so cards and rows draw these buttons as text buttons again.
            ModsScreenState.Fail(BetterModsIconButtons.Part, ex);
            return;
        }
        patched.AddRange(own);
    }

    /// <summary>Drops cached state, composers and textures after the main-menu patches were removed.</summary>
    public static void Reset()
    {
        ModManagerLayout.Reset();
        ModsScreenState.Reset();
        ModsCardPatch.Reset();
        ModsScreenPatch.Reset();
        BetterModsPopups.Reset();
        BetterModsWindows.Reset();
        BetterModsToasts.Reset();
        BetterModsCloseRestyle.Reset();
        BetterModsIconButtons.Reset();
        BetterModsNativeLayout.Reset();
    }

    private static MethodInfo Declared(Type type, string name, Type[] args)
        => AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.Name, name);

    private static HarmonyMethod Hm(string name, Type owner) => new(AccessTools.DeclaredMethod(owner, name));

    private static HarmonyMethod After(string name, Type owner) => new(AccessTools.DeclaredMethod(owner, name)) { after = new[] { BetterModsHarmonyId } };

    /// <summary>The classes whose methods this feature patches with (the rollback removes exactly theirs).</summary>
    private static readonly Type[] PatchClasses =
    {
        typeof(ModsCardPatch), typeof(ModsScreenPatch), typeof(ModManagerLayout), typeof(BetterModsPopups), typeof(BetterModsCloseRestyle),
        typeof(BetterModsIconButtons), typeof(BetterModsControls), typeof(BetterModsWindows), typeof(BetterModsToasts),
    };

    /// <summary>Patches <paramref name="original"/>, listed first so a failed patch is rolled back too.</summary>
    private static void Patch(Harmony harmony, List<MethodBase> patched, MethodBase original, HarmonyMethod? prefix = null, HarmonyMethod? postfix = null)
    {
        patched.Add(original);
        harmony.Patch(original, prefix: prefix, postfix: postfix);
    }
}
