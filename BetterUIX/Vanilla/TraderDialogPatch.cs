using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Converts the trader windows (batch 6d, tier C, <see cref="UixVanillaUiConfig.ReplaceTraderDialogs"/>), see <see cref="UixTraderDialogs"/>:
/// <list type="bullet">
/// <item><c>trader dialog</c>: REPLACING prefix on <c>GuiDialogTrader.Compose</c> (constructor and every tab click); any exception logs once
/// and runs vanilla's Compose (its CreateCompo replaces our partial composer and resets every field we set).</item>
/// <item><c>auction purchase dialog</c>: postfix on <c>GuiDialogConfirmPurchase.Init</c> (constructor-composed): set-aside fallback
/// (<see cref="VanillaDialogPatchKit.TrySetAside"/>).</item>
/// <item><c>create auction dialog</c>: postfix on <c>GuiDialogCreateAuction.Init</c> (set-aside fallback) and a prefix on
/// <c>OnCreateAuctionConfirm</c> that reads the duration from our select (G4: vanilla reads a GuiElementDropDown) while our composer is
/// installed; otherwise vanilla's method runs.</item>
/// </list>
/// Exact types only (mods' subclasses stay vanilla). Yield mode, one feature per window (<see cref="UixCompatFeatures.ReplaceTraderDialog"/>,
/// <see cref="UixCompatFeatures.ReplaceAuctionPurchaseDialog"/>, <see cref="UixCompatFeatures.ReplaceCreateAuctionDialog"/>, re-evaluated per
/// compose): another mod patching the compose / init methods (or a prefix / transpiler on <c>OnCreateAuctionConfirm</c>) keeps that window
/// vanilla. The replacing prefixes run last and do nothing when another prefix already skipped the original. A theme change
/// recomposes the open converted windows on the next tick (trader: tab, search and prices kept by vanilla's fields; create auction: typed
/// price and duration kept; purchase: delivery switch kept).
/// </summary>
internal static class TraderDialogPatch
{
    public const string TraderName = "trader dialog";
    public const string ConfirmName = "auction purchase dialog";
    public const string CreateName = "create auction dialog";

    private static readonly VanillaDialogPatchKit<TraderDialogState> Kit =
        new("dialog", ThemeRecomposeTiming.NextTickCoalesced, "betteruix-trader-theme", RecomposeOpenDialogs);

    private sealed class TraderDialogState : VanillaDialogState
    {
        /// <summary>Trader: our composer is installed.</summary>
        public bool Composed;

        /// <summary>Purchase / create auction: our installed composer (null before the first conversion or after a fallback).</summary>
        public GuiComposer? Composer;

        /// <summary>Create auction: the selected duration (index into <see cref="UixTraderDialogs.Durations"/>).</summary>
        public int DurationIndex;
    }

    // ---------- apply ----------

    public static IReadOnlyList<MethodBase>? ApplyTrader(Harmony harmony, ILogger logger)
    {
        if (Missing(logger, TraderName, UixTraderDialogs.MissingTraderMember()))
        {
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceTraderDialog, UixTargetRole.Compose, UixTraderDialogs.TraderComposeMethod);
        harmony.Patch(UixTraderDialogs.TraderComposeMethod!, prefix: VanillaCompat.LastPrefix(typeof(TraderDialogPatch), nameof(TraderComposePrefix)));
        return new MethodBase[] { UixTraderDialogs.TraderComposeMethod! };
    }

    public static IReadOnlyList<MethodBase>? ApplyConfirm(Harmony harmony, ILogger logger)
    {
        if (Missing(logger, ConfirmName, UixTraderDialogs.MissingConfirmMember()))
        {
            return null;
        }
        // Our postfix rebuilds the composer Init built: another owner's postfix there acts on the composer we replace.
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceAuctionPurchaseDialog, UixTargetRole.Compose, UixTraderDialogs.ConfirmInitMethod);
        harmony.Patch(UixTraderDialogs.ConfirmInitMethod!, postfix: new HarmonyMethod(typeof(TraderDialogPatch), nameof(ConfirmInitPostfix)));
        return new MethodBase[] { UixTraderDialogs.ConfirmInitMethod! };
    }

    public static IReadOnlyList<MethodBase>? ApplyCreate(Harmony harmony, ILogger logger)
    {
        if (Missing(logger, CreateName, UixTraderDialogs.MissingCreateMember()))
        {
            return null;
        }
        MethodBase[] targets = { UixTraderDialogs.CreateInitMethod!, UixTraderDialogs.CreateConfirmMethod! };
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceCreateAuctionDialog, UixTargetRole.Compose, UixTraderDialogs.CreateInitMethod);
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceCreateAuctionDialog, UixTargetRole.Other, UixTraderDialogs.CreateConfirmMethod);
        try
        {
            harmony.Patch(UixTraderDialogs.CreateInitMethod!, postfix: new HarmonyMethod(typeof(TraderDialogPatch), nameof(CreateInitPostfix)));
            harmony.Patch(UixTraderDialogs.CreateConfirmMethod!, prefix: VanillaCompat.LastPrefix(typeof(TraderDialogPatch), nameof(CreateConfirmPrefix)));
            return targets;
        }
        catch
        {
            // Only this class's own patch methods: other owners of the shared id keep theirs (TODO-0295).
            VanillaUiPatching.RollBack(harmony, targets, typeof(TraderDialogPatch));
            throw;
        }
    }

    private static bool Missing(ILogger logger, string name, string? missing)
    {
        if (missing is null)
        {
            return false;
        }
        logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla dialog.", name, missing);
        return true;
    }

    // ---------- gating ----------

    private static bool Enabled(GuiDialog dialog, Type type)
        => VanillaDialogPatchKit.ActiveConfig is { ReplaceTraderDialogs: true } && VanillaDialogPatchKit.IsExact(dialog, type);

    /// <summary>Yield mode of one window, re-evaluated now (once per compose / init).</summary>
    private static bool Yields(string feature) => VanillaUiHost.ShouldYieldOnOpen(feature);

    private static Action<Exception> ElementLog(string name) => ex => VanillaDialogPatchKit.LogElementFailure(name, ex);

    // ---------- trader ----------

    /// <summary>
    /// Replaces <c>GuiDialogTrader.Compose</c>; returns true (run vanilla) on any problem. Runs last among the prefixes: when another prefix
    /// already skipped the original, it does nothing.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool TraderComposePrefix(GuiDialogTrader __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        try
        {
            if (!Enabled(__instance, typeof(GuiDialogTrader)) || Yields(UixCompatFeatures.ReplaceTraderDialog) || Kit.StateFor(__instance, true) is not { } state
                || VanillaUiHost.Current?.Api is not { } capi)
            {
                return true;
            }
            bool composed = UixComposeFallback.TryCompose(() => UixTraderDialogs.ComposeTrader(__instance, capi, ElementLog(TraderName)),
                ex => Kit.Fail(state, TraderName, TraderName, ex));
            state.Composed = composed;
            if (composed)
            {
                Kit.EnsureThemeSubscription();
            }
            return !composed;
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", TraderName, ex.Message);
            return true;
        }
    }

    // ---------- purchase confirmation ----------

    public static void ConfirmInitPostfix(GuiDialogConfirmPurchase __instance)
    {
        try
        {
            if (!Enabled(__instance, typeof(GuiDialogConfirmPurchase)) || Yields(UixCompatFeatures.ReplaceAuctionPurchaseDialog)
                || Kit.StateFor(__instance, true) is not { } state)
            {
                return;
            }
            RebuildConfirm(__instance, state, deliveryOn: true);
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", ConfirmName, ex.Message);
        }
    }

    private static void RebuildConfirm(GuiDialogConfirmPurchase dialog, TraderDialogState state, bool deliveryOn)
    {
        if (VanillaUiHost.Current?.Api is not { } capi || dialog.Composers[UixTraderDialogs.ConfirmComposerKey] is not { } current)
        {
            return;
        }
        bool ok = VanillaDialogPatchKit.TrySetAside(current,
            () => UixTraderDialogs.BuildConfirmPurchase(dialog, capi, current.DialogName, deliveryOn, ElementLog(ConfirmName)),
            composer => UixTraderDialogs.InstallConfirm(dialog, composer),
            ex => Kit.Fail(state, ConfirmName, ConfirmName, ex),
            ConfirmName);
        state.Composer = ok ? dialog.Composers[UixTraderDialogs.ConfirmComposerKey] : null;
        if (ok)
        {
            Kit.EnsureThemeSubscription();
        }
    }

    // ---------- create auction ----------

    public static void CreateInitPostfix(GuiDialogCreateAuction __instance)
    {
        try
        {
            if (!Enabled(__instance, typeof(GuiDialogCreateAuction)) || Yields(UixCompatFeatures.ReplaceCreateAuctionDialog)
                || Kit.StateFor(__instance, true) is not { } state)
            {
                return;
            }
            RebuildCreate(__instance, state, null);
        }
        catch (Exception ex)
        {
            VanillaUiHost.Current?.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla dialog.", CreateName, ex.Message);
        }
    }

    private static void RebuildCreate(GuiDialogCreateAuction dialog, TraderDialogState state, string? typedPrice)
    {
        if (VanillaUiHost.Current?.Api is not { } capi || dialog.Composers[UixTraderDialogs.CreateComposerKey] is not { } current)
        {
            return;
        }
        bool ok = VanillaDialogPatchKit.TrySetAside(current,
            () => UixTraderDialogs.BuildCreateAuction(dialog, capi, current.DialogName, state.DurationIndex, i => state.DurationIndex = i,
                ElementLog(CreateName)),
            composer => UixTraderDialogs.InstallCreate(dialog, composer),
            ex => Kit.Fail(state, CreateName, CreateName, ex),
            CreateName);
        state.Composer = ok ? dialog.Composers[UixTraderDialogs.CreateComposerKey] : null;
        if (!ok || state.Composer is null)
        {
            return;
        }
        Kit.EnsureThemeSubscription();
        try
        {
            UixTraderDialogs.AfterCreateInstalled(dialog, state.Composer, typedPrice);
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(CreateName + " price", ex);
        }
    }

    /// <summary>
    /// Create Auction while our composer is installed: vanilla's checks and packet with our duration (vanilla otherwise). Runs last among the
    /// prefixes: when another prefix already skipped the original, it does nothing.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    public static bool CreateConfirmPrefix(GuiDialogCreateAuction __instance, ref bool __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Kit.TryGetLive(__instance, out TraderDialogState? state) || state.Composer is not { } composer
            || !ReferenceEquals(__instance.Composers[UixTraderDialogs.CreateComposerKey], composer) || VanillaUiHost.Current?.Api is not { } capi)
        {
            return true;
        }
        try
        {
            UixTraderDialogs.ConfirmCreate(__instance, capi, composer, state.DurationIndex);
        }
        catch (Exception ex)
        {
            VanillaDialogPatchKit.LogElementFailure(CreateName, ex);
        }
        __result = true;
        return false;
    }

    // ---------- theme ----------

    private static void RecomposeOpenDialogs(ICoreClientAPI capi)
    {
        if (VanillaDialogPatchKit.ActiveConfig is not { ReplaceTraderDialogs: true })
        {
            return;
        }
        foreach (GuiDialog dialog in VanillaDialogPatchKit.OpenDialogs(capi))
        {
            if (!Kit.TryGetLive(dialog, out TraderDialogState? state))
            {
                continue;
            }
            try
            {
                switch (dialog)
                {
                    case GuiDialogTrader trader when state.Composed:
                        trader.Compose();
                        break;
                    case GuiDialogConfirmPurchase confirm when state.Composer is { } own
                        && ReferenceEquals(confirm.Composers[UixTraderDialogs.ConfirmComposerKey], own):
                        RebuildConfirm(confirm, state, own.GetSwitch(UixTraderDialogs.DeliveryKey)?.On ?? true);
                        break;
                    case GuiDialogCreateAuction create when state.Composer is { } own
                        && ReferenceEquals(create.Composers[UixTraderDialogs.CreateComposerKey], own):
                        RebuildCreate(create, state, own.GetNumberInput(UixTraderDialogs.PriceKey)?.GetText());
                        break;
                }
            }
            catch (Exception ex)
            {
                VanillaUiHost.Current?.Logger.Warning("[BetterUIX] Recomposing the trader windows after a theme change failed: {0}", ex.Message);
            }
        }
    }

    /// <summary>Unsubscribes from the theme, forgets dialog states and clears the once-per-session flags (host disposal).</summary>
    public static void Reset() => Kit.Reset();
}
