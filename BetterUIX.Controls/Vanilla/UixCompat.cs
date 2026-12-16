using System;
using System.Collections.Generic;
using System.Linq;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// Per-feature compatibility mode ("yield mode", <c>CompatModes</c> in <c>ModConfig/betteruix-vanilla.json</c>). A feature's switch
/// set to false always means <see cref="Off"/>.
/// </summary>
public enum UixCompatMode
{
    /// <summary>Apply, but yield (vanilla + the other mod) when another mod changes the same target (default).</summary>
    Auto,

    /// <summary>Always apply, whatever other mods patch.</summary>
    Force,

    /// <summary>Never apply (same as the feature's switch set to false).</summary>
    Off,
}

/// <summary>The kind of a Harmony patch another owner put on a method BetterUIX patches.</summary>
public enum UixPatchKind
{
    Prefix,
    Postfix,

    /// <summary>A transpiler (inner prefixes / postfixes rewrite the body too and are reported as this kind).</summary>
    Transpiler,
    Finalizer,

    /// <summary>
    /// Not a Harmony patch: another mod's handler on a vanilla event (public API) that runs right after a compose BetterUIX replaces
    /// and works on its result (e.g. <c>GuiDialogCharacterBase.ComposeExtraGuis</c> reading the vanilla <c>"playerstats"</c>
    /// composer). Conflicts like a postfix: only on a <see cref="UixTargetRole.Compose"/> target. See <see cref="UixEventSubscribers"/>.
    /// </summary>
    EventHandler,
}

/// <summary>What a patched method is to the BetterUIX feature.</summary>
public enum UixTargetRole
{
    /// <summary>A compose / build method BetterUIX replaces entirely (a foreign postfix would act on vanilla's result we throw away).</summary>
    Compose,

    /// <summary>A per-frame render method (a foreign postfix draws after ours and coexists).</summary>
    Render,

    /// <summary>Anything else (input routing, helpers, packet handlers).</summary>
    Other,

    /// <summary>
    /// A vanilla method the code BetterUIX replaces would have called and the replacement does not (a skipped callee, e.g.
    /// <c>GuiElementItemSlotGridBase.DrawSlotBackgrounds</c> under the slot grid restyle): every foreign patch on it is bypassed, so
    /// every kind conflicts (prefix, postfix, transpiler and finalizer).
    /// </summary>
    Skipped,
}

/// <summary>How a feature ended up: the compat report's verb.</summary>
public enum UixCompatOutcome
{
    Applied,
    Yielded,

    /// <summary>Enabled but nothing took effect (target missing, IL did not match, the patch failed).</summary>
    NoOp,
    Disabled,
}

/// <summary>One patch of another Harmony owner on a method a BetterUIX feature patches.</summary>
/// <param name="Owner">The Harmony id of the patch's owner.</param>
/// <param name="Kind">Prefix, postfix, transpiler or finalizer.</param>
/// <param name="Role">What the patched method is to the BetterUIX feature.</param>
/// <param name="Target">Display name of the patched method (<c>Type.Method</c>), for the report.</param>
public readonly record struct UixForeignPatch(string Owner, UixPatchKind Kind, UixTargetRole Role, string Target);

/// <summary>
/// A foreign hook BetterUIX reproduces itself on a feature's surface (a compat bridge), so it is no yield reason: a patch matches when
/// its owner (case-insensitive, trimmed), kind and target (<c>Type.Method</c>, case-insensitive, trimmed) are equal
/// (<see cref="UixCompatClassifier.IsHonoured"/>). Every other patch of the same owner still counts.
/// </summary>
/// <param name="Owner">The Harmony id of the hook's owner.</param>
/// <param name="Kind">The hook's kind.</param>
/// <param name="Target">Display name of the patched method (<c>Type.Method</c>), as in <see cref="UixForeignPatch.Target"/>.</param>
public readonly record struct UixHonouredHook(string Owner, UixPatchKind Kind, string Target);

/// <summary>The compat decision for one feature: apply, yield to an owner (with the reason), no-op or disabled.</summary>
public sealed record UixCompatDecision(UixCompatOutcome Outcome, string? Owner, string Reason)
{
    public static UixCompatDecision Applied { get; } = new(UixCompatOutcome.Applied, null, "");

    public static UixCompatDecision Disabled { get; } = new(UixCompatOutcome.Disabled, null, "");

    public static UixCompatDecision Yield(string owner, string reason) => new(UixCompatOutcome.Yielded, owner, reason ?? "");

    public static UixCompatDecision NoOp(string reason) => new(UixCompatOutcome.NoOp, null, reason ?? "");

    /// <summary>True for every outcome except <see cref="UixCompatOutcome.Applied"/>: the feature's code must behave like vanilla.</summary>
    public bool KeepsVanilla => Outcome != UixCompatOutcome.Applied;

    /// <summary>"applied", "yielded to &lt;owner&gt;: &lt;reason&gt;", "no-op[: reason]" or "disabled".</summary>
    public string Describe() => Outcome switch
    {
        UixCompatOutcome.Applied => "applied",
        UixCompatOutcome.Yielded => string.IsNullOrEmpty(Reason) ? $"yielded to {Owner}" : $"yielded to {Owner}: {Reason}",
        UixCompatOutcome.NoOp => string.IsNullOrEmpty(Reason) ? "no-op" : $"no-op: {Reason}",
        _ => "disabled",
    };

    /// <summary>One compat report line: <c>"&lt;feature&gt;: &lt;Describe()&gt;"</c>.</summary>
    public string Line(string feature) => $"{feature}: {Describe()}";
}

/// <summary>
/// Yield-mode rules (Harmony-free, testable): given the foreign patches on a feature's targets, its mode, the Harmony owners to
/// ignore and the enabled incompatible mods, decides whether BetterUIX applies the feature or yields to vanilla + the other mod.
/// <list type="bullet">
/// <item><see cref="UixCompatMode.Off"/> = disabled; <see cref="UixCompatMode.Force"/> = always applied;</item>
/// <item>an enabled mod from the feature's <c>IncompatibleMods</c> list = yield to that mod;</item>
/// <item>a foreign prefix or transpiler on a target = yield; a foreign postfix on a <see cref="UixTargetRole.Compose"/> target (a
/// method BetterUIX replaces entirely) = yield, and so does a foreign event handler (<see cref="UixPatchKind.EventHandler"/>) on one;
/// any foreign patch on a <see cref="UixTargetRole.Skipped"/> target (a callee the replacement never calls) = yield;
/// postfixes on render / other targets and finalizers coexist;</item>
/// <item>BetterUIX's own id (<see cref="OwnHarmonyId"/>), blank owners and ignored owners are skipped, and so are hooks the feature
/// honours (<paramref name="honoured"/> in <see cref="Decide"/>: a compat bridge reproduces them, <see cref="IsHonoured"/>).</item>
/// </list>
/// The first conflict in input order names the owner.
/// </summary>
public static class UixCompatClassifier
{
    /// <summary>BetterUIX's own Harmony id (every BetterUIX patch uses it).</summary>
    public const string OwnHarmonyId = "betteruix.vanilla";

    /// <param name="mode">The feature's mode (Off / Force decide alone).</param>
    /// <param name="patches">The foreign patches and hooks on the feature's targets.</param>
    /// <param name="ignoreOwners">Owners never counted (<c>CompatIgnoreOwners</c>).</param>
    /// <param name="incompatibleModHits">Enabled mods from the feature's <c>IncompatibleMods</c> list (Auto: yield to the first).</param>
    /// <param name="honoured">Hooks BetterUIX reproduces for this feature (compat bridges): never a conflict. Null / empty: none.</param>
    public static UixCompatDecision Decide(UixCompatMode mode, IEnumerable<UixForeignPatch>? patches,
        IEnumerable<string>? ignoreOwners = null, IEnumerable<string>? incompatibleModHits = null,
        IEnumerable<UixHonouredHook>? honoured = null)
    {
        if (mode == UixCompatMode.Off)
        {
            return UixCompatDecision.Disabled;
        }
        if (mode == UixCompatMode.Force)
        {
            return UixCompatDecision.Applied;
        }
        if (incompatibleModHits is not null)
        {
            foreach (string hit in incompatibleModHits)
            {
                if (!string.IsNullOrWhiteSpace(hit))
                {
                    string mod = hit.Trim();
                    return UixCompatDecision.Yield(mod, $"mod '{mod}' is enabled (listed in IncompatibleMods)");
                }
            }
        }
        if (patches is null)
        {
            return UixCompatDecision.Applied;
        }
        var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (ignoreOwners is not null)
        {
            foreach (string owner in ignoreOwners)
            {
                if (!string.IsNullOrWhiteSpace(owner))
                {
                    ignored.Add(owner.Trim());
                }
            }
        }
        List<UixHonouredHook>? bridged = honoured?.ToList();
        foreach (UixForeignPatch patch in patches)
        {
            if (IsConflict(patch, ignored, bridged))
            {
                return UixCompatDecision.Yield(patch.Owner.Trim(), Reason(patch));
            }
        }
        return UixCompatDecision.Applied;
    }

    /// <summary>
    /// Every patch of <paramref name="patches"/> that would make an Auto feature yield (the same rules as <see cref="Decide"/>, mode and
    /// incompatible mods aside), in input order with the owner trimmed: BetterUIX's own id, blank owners, <paramref name="ignoreOwners"/>
    /// and <paramref name="honoured"/> hooks are left out, and so is every patch <see cref="Conflicts"/> says coexists. For one log line
    /// per owner when a feature steps aside (<see cref="Decide"/> only names the first). Null <paramref name="patches"/>: empty.
    /// </summary>
    public static IReadOnlyList<UixForeignPatch> ConflictingPatches(IEnumerable<UixForeignPatch>? patches,
        IEnumerable<string>? ignoreOwners = null, IEnumerable<UixHonouredHook>? honoured = null)
    {
        if (patches is null)
        {
            return Array.Empty<UixForeignPatch>();
        }
        var ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (ignoreOwners is not null)
        {
            foreach (string owner in ignoreOwners)
            {
                if (!string.IsNullOrWhiteSpace(owner))
                {
                    ignored.Add(owner.Trim());
                }
            }
        }
        List<UixHonouredHook>? bridged = honoured?.ToList();
        var result = new List<UixForeignPatch>();
        foreach (UixForeignPatch patch in patches)
        {
            if (IsConflict(patch, ignored, bridged))
            {
                result.Add(patch with { Owner = patch.Owner.Trim() });
            }
        }
        return result;
    }

    /// <summary>Whether one foreign patch conflicts with a BetterUIX feature on that target (ownership not considered).</summary>
    public static bool Conflicts(UixForeignPatch patch) => patch.Role == UixTargetRole.Skipped || patch.Kind switch
    {
        UixPatchKind.Prefix or UixPatchKind.Transpiler => true,
        UixPatchKind.Postfix or UixPatchKind.EventHandler => patch.Role == UixTargetRole.Compose,
        _ => false,
    };

    private static bool IsConflict(UixForeignPatch patch, HashSet<string> ignored, List<UixHonouredHook>? bridged)
    {
        if (string.IsNullOrWhiteSpace(patch.Owner))
        {
            return false;
        }
        string owner = patch.Owner.Trim();
        if (string.Equals(owner, OwnHarmonyId, StringComparison.OrdinalIgnoreCase) || ignored.Contains(owner)
            || (bridged is { Count: > 0 } && IsHonoured(patch, bridged)))
        {
            return false;
        }
        return Conflicts(patch);
    }

    /// <summary>
    /// Whether <paramref name="patch"/> is one of the <paramref name="honoured"/> hooks: same owner (case-insensitive, trimmed; a blank
    /// owner never matches), same kind and same target (case-insensitive, trimmed). Null / empty <paramref name="honoured"/>: false.
    /// </summary>
    public static bool IsHonoured(UixForeignPatch patch, IEnumerable<UixHonouredHook>? honoured)
    {
        if (honoured is null || string.IsNullOrWhiteSpace(patch.Owner))
        {
            return false;
        }
        string owner = patch.Owner.Trim();
        string target = patch.Target?.Trim() ?? "";
        foreach (UixHonouredHook hook in honoured)
        {
            if (hook.Kind == patch.Kind && !string.IsNullOrWhiteSpace(hook.Owner)
                && string.Equals(hook.Owner.Trim(), owner, StringComparison.OrdinalIgnoreCase)
                && string.Equals(hook.Target?.Trim() ?? "", target, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Parses "auto" / "force" / "off" (case-insensitive, trimmed).</summary>
    public static bool TryParseMode(string? text, out UixCompatMode mode)
    {
        mode = UixCompatMode.Auto;
        switch (text?.Trim().ToLowerInvariant())
        {
            case "auto":
                mode = UixCompatMode.Auto;
                return true;
            case "force":
                mode = UixCompatMode.Force;
                return true;
            case "off":
                mode = UixCompatMode.Off;
                return true;
            default:
                return false;
        }
    }

    private static string Reason(UixForeignPatch patch)
    {
        string target = string.IsNullOrWhiteSpace(patch.Target) ? "the target" : patch.Target;
        string kind = patch.Kind.ToString().ToLowerInvariant();
        if (patch.Role == UixTargetRole.Skipped)
        {
            return $"{kind} on {target} (a vanilla method BetterUIX's replacement does not call)";
        }
        return patch.Kind switch
        {
            UixPatchKind.Postfix => $"{kind} on {target} (a method BetterUIX replaces)",
            UixPatchKind.EventHandler => $"event handler on {target} (expects the vanilla result BetterUIX replaces)",
            _ => $"{kind} on {target}",
        };
    }
}

/// <summary>
/// The features under the yield policy: their ids (used as keys of <c>CompatModes</c> and <c>IncompatibleMods</c> and in the compat
/// report), the config switch each one hangs off (<see cref="ConfigKeyOf"/>) and the default <see cref="DefaultIncompatibleMods"/>.
/// Most ids are the switch's own key; sub-features (one switch, several independent pieces) have their own id and inherit the
/// switch and a mode set for the switch's key.
/// </summary>
public static class UixCompatFeatures
{
    public const string ReplaceContainerDialog = UixVanillaUiConfigJson.ReplaceContainerDialogKey;
    public const string ReplaceCreatureContents = "ReplaceCreatureContents";
    public const string ReplaceQuernDialog = "ReplaceQuernDialog";
    public const string ReplaceBarrelDialog = "ReplaceBarrelDialog";
    public const string ReplaceFirepitDialog = "ReplaceFirepitDialog";
    public const string ReplaceHotbar = UixVanillaUiConfigJson.ReplaceHotbarKey;
    public const string ReplaceWorldMapFrame = UixVanillaUiConfigJson.ReplaceWorldMapFrameKey;
    public const string ReplaceInventoryDialog = UixVanillaUiConfigJson.ReplaceInventoryDialogKey;
    public const string ReplaceCharacterDialog = UixVanillaUiConfigJson.ReplaceCharacterDialogKey;
    public const string ReplaceDeathScreen = UixVanillaUiConfigJson.ReplaceDeathScreenKey;
    public const string ReplaceSettingsWindow = UixVanillaUiConfigJson.ReplaceSettingsWindowKey;
    public const string ReplaceHandbookDialog = UixVanillaUiConfigJson.ReplaceHandbookDialogKey;
    public const string ReplaceNpcDialogue = UixVanillaUiConfigJson.ReplaceNpcDialogueKey;
    public const string RouteEscapeToPopups = UixVanillaUiConfigJson.RouteEscapeToPopupsKey;
    public const string RestyleTutorialHud = UixVanillaUiConfigJson.RestyleTutorialHudKey;
    public const string RestyleScrollbars = UixVanillaUiConfigJson.RestyleScrollbarsKey;
    public const string RestyleSlotTints = UixVanillaUiConfigJson.RestyleSlotTintsKey;
    public const string RestyleSlotGrids = UixVanillaUiConfigJson.RestyleSlotGridsKey;
    public const string RestyleInsets = UixVanillaUiConfigJson.RestyleInsetsKey;
    public const string RestyleDialogBackgrounds = UixVanillaUiConfigJson.RestyleDialogBackgroundsKey;
    public const string RestyleGameOverlays = UixVanillaUiConfigJson.RestyleGameOverlaysKey;
    public const string RestyleStatbars = UixVanillaUiConfigJson.RestyleStatbarsKey;
    public const string RestyleItemTooltips = UixVanillaUiConfigJson.RestyleItemTooltipsKey;
    public const string RestyleKeyHints = UixVanillaUiConfigJson.RestyleKeyHintsKey;
    public const string RestyleInteractionHelp = "RestyleInteractionHelp";
    public const string RestyleBlockInfoHud = UixVanillaUiConfigJson.RestyleBlockInfoHudKey;
    public const string MoveBlockInfoHud = UixVanillaUiConfigJson.MoveBlockInfoHudKey;
    public const string MoveToolModeIcon = UixVanillaUiConfigJson.MoveToolModeIconKey;
    public const string MoveHeldItemName = UixVanillaUiConfigJson.MoveHeldItemNameKey;

    // Converted dialogs (TODO-0345). Sub-features of one switch (one window each) inherit the switch and a mode set for its key.
    public const string ReplaceAddWaypointDialog = "ReplaceAddWaypointDialog";
    public const string ReplaceEditWaypointDialog = "ReplaceEditWaypointDialog";
    public const string ReplaceToolModeDialog = "ReplaceToolModeDialog";
    public const string ReplaceRecipeSelectorDialog = "ReplaceRecipeSelectorDialog";
    public const string ReplaceCharacterStatsPanel = UixVanillaUiConfigJson.ReplaceCharacterStatsPanelKey;
    public const string MergeEnvironmentPanel = UixVanillaUiConfigJson.MergeEnvironmentPanelKey;
    public const string ReplaceTextInputDialog = "ReplaceTextInputDialog";
    public const string ReplaceSignPostDialog = "ReplaceSignPostDialog";
    public const string ReplaceReadonlyBookDialog = "ReplaceReadonlyBookDialog";
    public const string ReplaceEditableBookDialog = "ReplaceEditableBookDialog";
    public const string ReplaceJournalDialog = UixVanillaUiConfigJson.ReplaceJournalDialogKey;
    public const string ReplaceConfirmDialog = UixVanillaUiConfigJson.ReplaceConfirmDialogKey;
    public const string ReplaceCharacterCreation = UixVanillaUiConfigJson.ReplaceCharacterCreationKey;
    public const string ReplaceFirstLaunchDialog = "ReplaceFirstLaunchDialog";
    public const string ReplaceStoryGenFailedDialog = "ReplaceStoryGenFailedDialog";
    public const string ReplaceConfirmRemappingDialog = "ReplaceConfirmRemappingDialog";
    public const string ReplaceLogViewerDialog = "ReplaceLogViewerDialog";
    public const string ReplaceDisconnectedHud = "ReplaceDisconnectedHud";
    public const string ReplaceTraderDialog = "ReplaceTraderDialog";
    public const string ReplaceAuctionPurchaseDialog = "ReplaceAuctionPurchaseDialog";
    public const string ReplaceCreateAuctionDialog = "ReplaceCreateAuctionDialog";
    public const string ReplaceChatDialog = UixVanillaUiConfigJson.ReplaceChatDialogKey;
    public const string ReplaceCreativeInventory = UixVanillaUiConfigJson.ReplaceCreativeInventoryKey;
    public const string ReplaceCommandBlockDialog = "ReplaceCommandBlockDialog";
    public const string ReplaceConditionalBlockDialog = "ReplaceConditionalBlockDialog";
    public const string ReplaceTickerBlockDialog = "ReplaceTickerBlockDialog";
    public const string ReplaceLootRandomizerDialog = "ReplaceLootRandomizerDialog";
    public const string ReplaceStackRandomizerDialog = "ReplaceStackRandomizerDialog";
    public const string ReplaceTiledDungeonDialog = "ReplaceTiledDungeonDialog";
    public const string ReplaceMacroEditorDialog = "ReplaceMacroEditorDialog";
    public const string ReplaceScrollToolModeDialog = "ReplaceScrollToolModeDialog";
    public const string ReplaceConfirmAcceptFileDialog = "ReplaceConfirmAcceptFileDialog";
    public const string ReplaceSpawnerDialog = "ReplaceSpawnerDialog";
    public const string ReplaceJsonDialogs = UixVanillaUiConfigJson.ReplaceJsonDialogsKey;

    /// <summary>
    /// Native conversion of A Culinary Artillery's mixing bowl dialog (another mod's window, registered only while that mod is loaded): yields
    /// like the vanilla machine dialogs when a third mod patches ACA's <c>SetupDialog</c>.
    /// </summary>
    public const string ReplaceMixingBowlDialog = UixVanillaUiConfigJson.ReplaceMixingBowlDialogKey;

    /// <summary>
    /// VS 1.22.7 backport of 1.23's crafting grid batching (not a UI look): one recipe match per left-drag split step instead of one per
    /// slot change (<see cref="UixCraftingMatchBatch"/>). Yields to <c>itemsyncfixes</c> by default (it patches the same drag path).
    /// </summary>
    public const string CoalesceCraftingGridMatching = UixVanillaUiConfigJson.CoalesceCraftingGridMatchingKey;

    /// <summary>The theme written into vanilla's GuiStyle statics (per field: a field another mod changed is left to it).</summary>
    public const string GuiStyleBridge = "GuiStyleBridge";

    /// <summary>Every feature id, in report order.</summary>
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        ReplaceContainerDialog, ReplaceCreatureContents, ReplaceQuernDialog, ReplaceBarrelDialog, ReplaceFirepitDialog, ReplaceHotbar,
        ReplaceWorldMapFrame, ReplaceInventoryDialog, ReplaceCharacterDialog, ReplaceDeathScreen, ReplaceSettingsWindow,
        ReplaceHandbookDialog, ReplaceNpcDialogue, RouteEscapeToPopups, RestyleTutorialHud, RestyleScrollbars, RestyleSlotTints,
        RestyleInsets, RestyleDialogBackgrounds, RestyleGameOverlays, RestyleStatbars, RestyleItemTooltips, RestyleKeyHints,
        RestyleInteractionHelp, RestyleBlockInfoHud, RestyleSlotGrids, MoveBlockInfoHud, MoveToolModeIcon, MoveHeldItemName, ReplaceAddWaypointDialog,
        ReplaceEditWaypointDialog, ReplaceToolModeDialog,
        ReplaceRecipeSelectorDialog, ReplaceCharacterStatsPanel, MergeEnvironmentPanel, ReplaceTextInputDialog, ReplaceSignPostDialog,
        ReplaceReadonlyBookDialog, ReplaceEditableBookDialog, ReplaceJournalDialog, ReplaceConfirmDialog, ReplaceCharacterCreation,
        ReplaceFirstLaunchDialog, ReplaceStoryGenFailedDialog, ReplaceConfirmRemappingDialog, ReplaceLogViewerDialog, ReplaceDisconnectedHud,
        ReplaceTraderDialog, ReplaceAuctionPurchaseDialog, ReplaceCreateAuctionDialog, ReplaceChatDialog, ReplaceCreativeInventory,
        ReplaceCommandBlockDialog, ReplaceConditionalBlockDialog, ReplaceTickerBlockDialog, ReplaceLootRandomizerDialog,
        ReplaceStackRandomizerDialog, ReplaceTiledDungeonDialog, ReplaceMacroEditorDialog, ReplaceScrollToolModeDialog,
        ReplaceConfirmAcceptFileDialog, ReplaceSpawnerDialog, ReplaceJsonDialogs, ReplaceMixingBowlDialog, CoalesceCraftingGridMatching,
        GuiStyleBridge,
    });

    /// <summary>
    /// Default per-feature incompatible mods (modinfo ids): a feature yields while one of its mods is enabled. The hotbar keeps its own
    /// list (<see cref="UixVanillaUiConfig.HotbarIncompatibleMods"/>).
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> DefaultIncompatibleMods { get; } = BuildDefaults();

    /// <summary>Whether <paramref name="feature"/> is a known feature id (case-insensitive).</summary>
    public static bool IsKnown(string? feature) => Canonical(feature) is not null;

    /// <summary>The known id spelled as declared, or null.</summary>
    public static string? Canonical(string? feature)
    {
        if (string.IsNullOrWhiteSpace(feature))
        {
            return null;
        }
        string trimmed = feature.Trim();
        foreach (string id in All)
        {
            if (string.Equals(id, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return id;
            }
        }
        return null;
    }

    /// <summary>
    /// A valid <c>CompatModes</c> key spelled as declared, or null: a feature id (<see cref="Canonical"/>) or a parent switch key that
    /// <see cref="ConfigKeyOf"/> returns for a sub-feature (e.g. <c>ReplaceMachineDialogs</c>, covering quern / barrel / firepit).
    /// Parent keys are mode keys only, not features of their own in the report.
    /// </summary>
    public static string? CanonicalModeKey(string? key)
    {
        if (Canonical(key) is { } feature)
        {
            return feature;
        }
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }
        string trimmed = key.Trim();
        foreach (string id in All)
        {
            if (ConfigKeyOf(id) is { } parent && string.Equals(parent, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return parent;
            }
        }
        return null;
    }

    /// <summary>
    /// The config switch key a feature hangs off: its own id for most, the parent switch for sub-features
    /// (<see cref="ReplaceCreatureContents"/>: <c>ReplaceContainerDialog</c>; quern / barrel / firepit: <c>ReplaceMachineDialogs</c>;
    /// <see cref="RestyleInteractionHelp"/>: <c>RestyleKeyHints</c>; the waypoint, selector, text input, book, system, trader and creative
    /// tool windows: <c>ReplaceWaypointDialogs</c>, <c>ReplaceSelectorDialogs</c>, <c>ReplaceTextInputDialogs</c>, <c>ReplaceBookDialogs</c>,
    /// <c>ReplaceSystemDialogs</c>, <c>ReplaceTraderDialogs</c>, <c>ReplaceCreativeToolDialogs</c>), null for <see cref="GuiStyleBridge"/>
    /// (the theme decides).
    /// </summary>
    public static string? ConfigKeyOf(string feature) => feature switch
    {
        ReplaceCreatureContents => UixVanillaUiConfigJson.ReplaceContainerDialogKey,
        ReplaceQuernDialog or ReplaceBarrelDialog or ReplaceFirepitDialog => UixVanillaUiConfigJson.ReplaceMachineDialogsKey,
        RestyleInteractionHelp => UixVanillaUiConfigJson.RestyleKeyHintsKey,
        ReplaceAddWaypointDialog or ReplaceEditWaypointDialog => UixVanillaUiConfigJson.ReplaceWaypointDialogsKey,
        ReplaceToolModeDialog or ReplaceRecipeSelectorDialog => UixVanillaUiConfigJson.ReplaceSelectorDialogsKey,
        ReplaceTextInputDialog or ReplaceSignPostDialog => UixVanillaUiConfigJson.ReplaceTextInputDialogsKey,
        ReplaceReadonlyBookDialog or ReplaceEditableBookDialog => UixVanillaUiConfigJson.ReplaceBookDialogsKey,
        ReplaceFirstLaunchDialog or ReplaceStoryGenFailedDialog or ReplaceConfirmRemappingDialog or ReplaceLogViewerDialog
            or ReplaceDisconnectedHud => UixVanillaUiConfigJson.ReplaceSystemDialogsKey,
        ReplaceTraderDialog or ReplaceAuctionPurchaseDialog or ReplaceCreateAuctionDialog => UixVanillaUiConfigJson.ReplaceTraderDialogsKey,
        ReplaceCommandBlockDialog or ReplaceConditionalBlockDialog or ReplaceTickerBlockDialog or ReplaceLootRandomizerDialog
            or ReplaceStackRandomizerDialog or ReplaceTiledDungeonDialog or ReplaceMacroEditorDialog or ReplaceScrollToolModeDialog
            or ReplaceConfirmAcceptFileDialog or ReplaceSpawnerDialog => UixVanillaUiConfigJson.ReplaceCreativeToolDialogsKey,
        GuiStyleBridge => null,
        _ => feature,
    };

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> BuildDefaults()
    {
        static IReadOnlyList<string> L(params string[] ids) => Array.AsReadOnly(ids);
        var map = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [RestyleBlockInfoHud] = L("fancyhud"),
            [RestyleInteractionHelp] = L("fancyhud"),
            [MoveBlockInfoHud] = L("fancyhud", "hudui"),
            [MoveToolModeIcon] = L("fancyhud", "hudui"),
            [MoveHeldItemName] = L("fancyhud", "hudui"),
            [ReplaceHandbookDialog] = L("betterhandbook"),
            [ReplaceNpcDialogue] = L("betterdialogue"),
            [ReplaceInventoryDialog] = L("playerinventorylib"),
            [ReplaceCharacterDialog] = L("playerinventorylib"),
            [RestyleSlotTints] = L("esconfiggui"),
            [RestyleItemTooltips] = L("esconfiggui"),
            [RestyleDialogBackgrounds] = L("esconfiggui"),
            [CoalesceCraftingGridMatching] = L("itemsyncfixes"),
        };
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<string>>(map);
    }
}

/// <summary>
/// Value comparison for "did someone else change this static?" checks (the GuiStyle bridge's per-field ownership): strings and
/// numbers by value, arrays (vanilla's <c>double[]</c> colours) element by element, null equal only to null.
/// </summary>
public static class UixStaticValueOwnership
{
    public static bool SameValue(object? a, object? b)
    {
        if (ReferenceEquals(a, b))
        {
            return true;
        }
        if (a is null || b is null)
        {
            return false;
        }
        if (a is double[] da && b is double[] db)
        {
            return da.AsSpan().SequenceEqual(db);
        }
        if (a is Array aa && b is Array ab)
        {
            return aa.Length == ab.Length && aa.Cast<object?>().SequenceEqual(ab.Cast<object?>());
        }
        return a.Equals(b);
    }

    /// <summary>
    /// <see cref="SameValue"/>, or (with <paramref name="mutatedAlpha"/>) the RGBA colour <paramref name="known"/> after vanilla's own
    /// in-place alpha write: same length-4 <c>double[]</c>, same R, G and B, alpha = <paramref name="mutatedAlpha"/>. Vanilla's
    /// <c>GuiElementListMenu</c> does <c>GuiStyle.DialogHighlightColor[3] = 0.5</c> on the array it reads, so whatever array sits in that
    /// field (ours or vanilla's) changes alpha under us; a snapshot another mod took before that write still holds the original alpha.
    /// </summary>
    public static bool SameValueOrMutatedAlpha(object? current, object? known, double? mutatedAlpha)
    {
        if (SameValue(current, known))
        {
            return true;
        }
        return mutatedAlpha is { } alpha && current is double[] { Length: 4 } c && known is double[] { Length: 4 } k
            && c[0].Equals(k[0]) && c[1].Equals(k[1]) && c[2].Equals(k[2]) && c[3].Equals(alpha);
    }

    /// <summary>A copy of <paramref name="value"/> that later in-place writes to the original cannot change (arrays cloned; others as is).</summary>
    public static object? Snapshot(object? value) => value is Array array ? array.Clone() : value;

    /// <summary>
    /// Whether the static still belongs to BetterUIX: its current value is the startup (vanilla) value or the value BetterUIX last wrote
    /// (<paramref name="hasWritten"/>). Anything else was set by another mod: that field yields to it.
    /// </summary>
    public static bool IsOurs(object? current, object? vanilla, object? written, bool hasWritten)
        => SameValue(current, vanilla) || (hasWritten && SameValue(current, written));
}
