using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using Vintagestory.API.Datastructures;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Turns vanilla's separate "Stats" window of the character window (<c>Vintagestory.GameContent.CharacterExtraDialogs</c>,
/// public virtual <c>ComposeStatsGui</c>, VSEssentials; found with <see cref="AccessTools.TypeByName"/>) into a collapsible
/// drawer attached to the right edge of the BetterUIX character window (<see cref="UixCharacterWindow"/>), gated by
/// <see cref="UixVanillaUiConfig.ReplaceCharacterStatsPanel"/>. A REPLACING prefix composes the drawer under vanilla's composer
/// name <c>"playerstats"</c> and honours vanilla's contract for code that reads or extends it (TODO-0370: "if mods use the API, honor
/// the API but use our styling"): every element key and type vanilla's update code reads back (<c>GetStatbar</c> on the five
/// nutrition bars → <see cref="UixStatbar"/>; <c>GetDynamicText</c> on health, satiety, walkspeed, healeffectiveness, hungerrate,
/// rangedweaponacc, rangedweaponchargespeed; <c>GetRichtext("bodytemp")</c>), the labels as <see cref="GuiElementStaticText"/>s
/// (<see cref="UixStaticText"/>) holding vanilla's lang texts in one-row label boxes, and the composer exists while collapsed too (hidden,
/// see <see cref="UixCharacterStatsDrawer"/>). So vanilla's watched-attribute listeners keep updating it, and another mod's handler on
/// the dialog's public <c>ComposeExtraGuis</c> event (Gourmand 1.9.7 appends a "gourmandBar" row by reflection over the composer's
/// static elements, sibling bounds and <c>Compose()</c>) works on the drawer; its elements are adopted into the drawer's look and scroll
/// range afterwards (<see cref="UixCharacterStatsDrawer.AfterExtraGuis"/>). Such handlers are no yield reason. HydrateOrDiedrate's transpiler
/// on <c>ComposeStatsGui</c> is reproduced by the drawer (<see cref="HydrateOrDiedrateStatsBridge"/>: its rows on the drawer's columns) and is
/// no yield reason either while that bridge is active.
/// <para>
/// Converted only for the exact vanilla type, when the character window was composed by BetterUIX, and not in yield mode
/// (<see cref="UixCompatFeatures.ReplaceCharacterStatsPanel"/>, re-evaluated per compose: another mod patching <c>ComposeStatsGui</c>
/// with Harmony keeps vanilla's window; the prefix runs last and does nothing when another prefix already skipped the original); any
/// exception logs once, marks the drawer failed for the session and lets vanilla's method run (its <c>CreateCompo</c> disposes
/// anything created under the same name). When a vanilla or foreign <c>ComposeExtraGuis</c> handler throws while the drawer is in use,
/// or adopting the handlers' elements fails (<see cref="UixCharacterWindow.AfterCompose"/>), <see cref="FailForSession"/> turns it off
/// and the window is recomposed once with vanilla's stats window. The environment panel (<c>ComposeEnvGui</c>) is handled separately
/// (<see cref="CharacterEnvironmentPatch"/>: merged into the window, or vanilla).
/// </para>
/// </summary>
internal static class CharacterStatsDrawerPatch
{
    public const string Name = "character stats drawer";
    public const string TypeName = "Vintagestory.GameContent.CharacterExtraDialogs";

    private static Type? extraType;
    private static MethodInfo? targetMethod;
    private static bool applied;
    private static bool failed;
    private static bool loggedFailure;
    private static bool loggedBridgeFailure;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        extraType = AccessTools.TypeByName(TypeName);
        targetMethod = extraType is null ? null : AccessTools.DeclaredMethod(extraType, "ComposeStatsGui", Type.EmptyTypes);
        string? missing = targetMethod is null ? "CharacterExtraDialogs.ComposeStatsGui" : UixCharacterStatsDrawer.MissingMember(extraType!);
        if (missing is not null)
        {
            logger.Warning("[BetterUIX] {0}: {1} was not found; keeping the vanilla stats window.", Name, missing);
            return null;
        }
        // Only Harmony patches on ComposeStatsGui decide yield mode. Other mods' ComposeExtraGuis handlers used to count as well
        // (UixPatchKind.EventHandler entries from a hook source); since the drawer honours the vanilla "playerstats" contract they
        // run against it and are adopted (TODO-0370), so they are no yield reason and no hook source is registered for them.
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceCharacterStatsPanel, UixTargetRole.Compose, targetMethod);
        harmony.Patch(targetMethod, prefix: VanillaCompat.LastPrefix(typeof(CharacterStatsDrawerPatch), nameof(Prefix)));
        // HydrateOrDiedrate's transpiler on ComposeStatsGui: reproduced by the drawer (honoured, no yield reason) when the bridge is on.
        HydrateOrDiedrateStatsBridge.Register(targetMethod!, extraType!);
        applied = true;
        return targetMethod;
    }

    /// <summary>Replaces <c>CharacterExtraDialogs.ComposeStatsGui</c> (see the class summary for the gates).</summary>
    [HarmonyPriority(Priority.Last)]
    public static bool Prefix(ModSystem __instance, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Converts(__instance, out GuiDialogCharacter? dialog) || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            UixCharacterStatsDrawer.Compose(__instance, dialog!, host.Api);
            return false;
        }
        catch (StatsBridgeFailedException ex)
        {
            // A bridged mod's row builder threw on the drawer: like a failing ComposeExtraGuis handler, vanilla's stats window (with that
            // mod's own hook) from now on and one queued recompose of the window without the drawer's tab (queued before `failed` is set:
            // it only queues while the drawer is in use).
            UixCharacterWindow.QueueStatsFallback(dialog!, host.Api);
            HydrateOrDiedrateStatsBridge.Fail();
            failed = true;
            UixCharacterStatsDrawer.Forget();
            if (!loggedBridgeFailure)
            {
                loggedBridgeFailure = true;
                host.Logger.Warning("[BetterUIX] {0}: {1}; using the vanilla stats window for this session: {2}", Name, ex.Message,
                    ex.InnerException ?? ex);
            }
            return true;
        }
        catch (Exception ex)
        {
            failed = true;
            UixCharacterStatsDrawer.Forget();
            if (!loggedFailure)
            {
                loggedFailure = true;
                host.Logger.Error("[BetterUIX] Composing the BetterUIX {0} failed; using the vanilla stats window: {1}", Name, ex);
            }
            return true;
        }
    }

    /// <summary>
    /// Whether the character window composing right now (not yet installed) should carry the collapsed drawer's toggle tab:
    /// the drawer would convert for <paramref name="dialog"/> and is collapsed.
    /// </summary>
    public static bool ShowsCollapsedToggle(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        if (!Enabled() || extraType is null || capi.ModLoader.GetModSystem(TypeName) is not { } extra || extra.GetType() != extraType
            || !ReferenceEquals(UixCharacterStatsDrawer.DialogOf(extra), dialog) || HasForeignPatches())
        {
            return false;
        }
        return !UixCharacterStatsDrawer.IsExpanded();
    }

    private static bool Enabled()
        => applied && !failed && UixRuntime.Current is not null && VanillaUiHost.Current is { Config.ReplaceCharacterStatsPanel: true };

    private static bool Converts(ModSystem extra, out GuiDialogCharacter? dialog)
    {
        dialog = null;
        if (!Enabled() || extra.GetType() != extraType || UixCharacterStatsDrawer.DialogOf(extra) is not GuiDialogCharacter character
            || character.GetType() != typeof(GuiDialogCharacter) || !UixCharacterWindow.IsComposedByBetterUix(character) || HasForeignPatches())
        {
            return false;
        }
        dialog = character;
        return true;
    }

    /// <summary>
    /// Whether the drawer is in use for <paramref name="dialog"/> right now (the conditions of the stats compose prefix, yield mode
    /// re-evaluated): a failing <c>ComposeExtraGuis</c> handler then turns it off (<see cref="FailForSession"/>).
    /// </summary>
    public static bool ConvertsFor(GuiDialogCharacter dialog)
        => CharacterDialog() is { } current && ReferenceEquals(current, dialog) && Enabled()
            && UixCharacterWindow.IsComposedByBetterUix(dialog) && !HasForeignPatches();

    /// <summary>
    /// Turns the drawer off for the rest of the session (vanilla's stats window from the next compose on), e.g. because a mod's
    /// <c>ComposeExtraGuis</c> handler failed on it. The caller logs.
    /// </summary>
    public static void FailForSession()
    {
        failed = true;
        UixCharacterStatsDrawer.Forget();
    }

    /// <summary>
    /// Yield mode, re-evaluated now (the character window's compose and the stats compose ask it): foreign Harmony patches on
    /// <c>ComposeStatsGui</c> (and the feature's mode / IncompatibleMods).
    /// </summary>
    private static bool HasForeignPatches() => VanillaUiHost.ShouldYieldOnOpen(UixCompatFeatures.ReplaceCharacterStatsPanel);

    /// <summary>The exact vanilla character dialog the vanilla extra-dialogs mod system decorates, or null.</summary>
    private static GuiDialogCharacter? CharacterDialog()
    {
        if (extraType is null || VanillaUiHost.Current?.Api.ModLoader.GetModSystem(TypeName) is not { } extra || extra.GetType() != extraType)
        {
            return null;
        }
        return UixCharacterStatsDrawer.DialogOf(extra) is GuiDialogCharacter dialog && dialog.GetType() == typeof(GuiDialogCharacter) ? dialog : null;
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        extraType = null;
        targetMethod = null;
        applied = false;
        failed = false;
        loggedFailure = false;
        loggedBridgeFailure = false;
        HydrateOrDiedrateStatsBridge.Reset();
        UixCharacterStatsDrawer.Reset();
    }
}

/// <summary>
/// Builds the stats drawer composer (<see cref="CharacterStatsDrawerPatch"/>) at the geometry of
/// <see cref="UixCharacterStatsDrawerLayout"/>: a themed card flush with the character window's right edge (left edge, or clamped
/// inside the screen, when it does not fit there: <see cref="UixDrawerPlacement"/>) and as tall as it, section headings and labels as
/// <see cref="UixStaticText"/>s (vanilla <see cref="GuiElementStaticText"/>s drawn per frame with the <c>label</c> / <c>label.muted</c>
/// classes, in one-row label boxes like vanilla's 20-unit ones; long labels wrap below their box as before), the nutrition bars as <see cref="UixStatbar"/>s and the values as
/// vanilla dynamic texts / the body temperature rich text in the theme font (vanilla keys), clipped and scrolled when they do not
/// fit, plus the collapse tab. Values are computed exactly like vanilla's compose; vanilla's own update methods keep them current. A
/// <see cref="StatsDrawerFollower"/> keeps the drawer glued to the window (and the tab on the drawer's side) when it is dragged
/// (Movable), moved or resized, or the screen / GUI scale changes. The expanded state is stored in <see cref="DialogSizeStore"/> under
/// <see cref="UixCharacterStatsDrawerLayout.StoreKey"/>.
/// <para>
/// The vanilla contract for mods extending the panel in a <c>ComposeExtraGuis</c> handler (TODO-0370; Gourmand 1.9.7 is the reference):
/// <list type="bullet">
/// <item>Collapsed, the same composer is built but disabled and moved <see cref="UixCharacterStatsDrawerLayout.HiddenOffset"/>
/// off-screen: a disabled composer skips Render, PostRender and every mouse, slot, wheel and key dispatch, and the dialog's own
/// "press inside a composer's bounds" checks never reach it there; it is composed without focusing an element. The open tab sits on
/// the window.</item>
/// <item>The rows are children of one content box inside the viewport clip, in content units; the composer's parent stack is left
/// on that box (the clip is not closed), so <c>AddStaticText</c> / <c>AddStatbar</c> / ... after our <c>Compose()</c> land in the
/// scrolling, clipped content, also with fresh bounds; sibling copies keep the content parent anyway.</item>
/// <item>Everything outside the content (card, follower, scrollbar, clip) sits at <c>fixedY</c> 0 or the padding, and the tab's
/// position is a fixed OFFSET, so a mod shifting every element below a row by <c>fixedY</c> moves only rows.</item>
/// <item>The clip end and the tab draw after every draw-order-0 element (<see cref="ClipEndDrawOrder"/>, <see cref="ToggleDrawOrder"/>),
/// so elements appended later are drawn inside the clip whatever their insertion order (vanilla sorts by draw order in every
/// <c>Compose()</c>; elements added without one do not draw until the next, which <see cref="AfterExtraGuis"/> runs). The clip end pops
/// exactly what is still open (<see cref="StatsDrawerClipEnd.PopCount"/>).</item>
/// <item>The composer renders only its interactive elements (<c>OnlyDynamic</c>: the card would cover a baked static texture anyway,
/// DES-0012 c52); a foreign <see cref="GuiElementStaticText"/> is drawn by an <see cref="UixAdoptedStaticText"/> in the look of the
/// label whose font it copied (else <c>label.muted</c>), a foreign vanilla stat bar gets the global restyle (<see cref="LegacyStatbarPatch"/>),
/// and the scroll range grows by what the foreign rows need (<see cref="AfterExtraGuis"/>). A foreign static element that is not a
/// text (custom draw, image, inset) could not show: logged once per owner / type, and the panel falls back to vanilla for the session.</item>
/// </list>
/// A recompose of the composer by a mod (<c>Composed = false</c>, add, <c>Compose()</c>) re-runs every element's compose: the Uix
/// elements re-bake in place (no new elements, textures replaced, not leaked), the content's scroll offset and the collapse state are
/// untouched. Across our own recomposes (theme or GUI scale change, toggle, relayout, tab switch) the scroll position is remembered
/// and re-applied, clamped to the new range. Queued recomposes never let an exception escape the main-thread task
/// (<see cref="UixCharacterWindow.RecomposeContained"/>).
/// </para>
/// </summary>
internal static class UixCharacterStatsDrawer
{
    public const string ComposerKey = "playerstats";
    public const string ToggleKey = "betteruix-stats-toggle";
    public const string ScrollbarKey = "betteruix-stats-scrollbar";
    private const string SurfaceKey = "betteruix-stats-surface";
    private const string FollowerKey = "betteruix-stats-follow";
    private const string ClipEndKey = "betteruix-stats-clip-end";
    private const string AdoptedKeyPrefix = "betteruix-stats-adopted-";

    /// <summary>
    /// Draw order of the clip end: after every draw-order-0 element (vanilla's default, our rows and whatever a mod appends later), before
    /// vanilla's drop-downs (0.5) and hover texts (0.9), which stay unclipped like popups.
    /// </summary>
    public const double ClipEndDrawOrder = 0.3;

    /// <summary>Draw order of the drawer's tab: after the clip end (the tab sticks out of the drawer, outside the clip).</summary>
    public const double ToggleDrawOrder = 0.4;

    /// <summary>Vanilla's nutrition bar keys and their label lang keys (vanilla order).</summary>
    private static readonly (string Key, string Lang)[] Bars =
    {
        ("fruitBar", "playerinfo-nutrition-Freeza"),
        ("vegetableBar", "playerinfo-nutrition-Vegita"),
        ("grainBar", "playerinfo-nutrition-Krillin"),
        ("proteinBar", "playerinfo-nutrition-Cell"),
        ("dairyBar", "playerinfo-nutrition-Dairy"),
    };

    private static FieldInfo? dialogField;
    private static MethodInfo? healthSatMethod;
    private static MethodInfo? bodyTempMethod;
    private static MethodInfo? updateBarsMethod;
    // GuiComposer.staticElements (internal): every element of a composer, static and interactive, by key. Vanilla-contract mods
    // read it by reflection too (Gourmand).
    private static readonly FieldInfo? ElementsField = AccessTools.Field(typeof(GuiComposer), "staticElements");
    // GuiComposer.interactiveElements (internal) and interactiveElementsInDrawOrder (protected, rebuilt only by Compose()).
    private static readonly FieldInfo? InteractiveField = AccessTools.Field(typeof(GuiComposer), "interactiveElements");
    private static readonly FieldInfo? DrawOrderField = AccessTools.Field(typeof(GuiComposer), "interactiveElementsInDrawOrder");
    // Vanilla's internal clip element (BeginClip pushes a scissor, EndClip pops one) and its private push / pop flag.
    private static readonly Type? ClipType = AccessTools.TypeByName("Vintagestory.API.Client.GuiElementClip");
    private static readonly FieldInfo? ClipFlagField = ClipType is null ? null : AccessTools.Field(ClipType, "clip");

    // Session state (Reset on host disposal): the drawer composed last, the content height foreign rows needed at the last compose
    // (used by the next one), the scroll position (kept across recomposes), a relayout queued / running, and the foreign static
    // elements already reported.
    private static DrawerState? current;
    private static float foreignExtra;
    // Whether foreignExtra was measured at least once this session (AfterExtraGuis). Until then a bridged mod's known rows seed it.
    private static bool foreignMeasured;
    private static bool loggedBridgeMissing;
    private static float scrollValue;
    private static bool relayoutPending;
    private static bool relayoutComposing;
    private static bool loggedRelayoutMismatch;
    private static readonly UixBypassedHookLog StaticElementLog = new();

    /// <summary>A row to compose: kind, label text, vanilla element key (values / bars), value text, rich text (bodytemp).</summary>
    private readonly record struct RowSpec(UixStatsDrawerRowKind Kind, string Label, string? Key = null, string? Value = null, bool Rich = false);

    /// <summary>The drawer composed last: what <see cref="AfterExtraGuis"/> and the scroll callback work on.</summary>
    private sealed class DrawerState
    {
        public required GuiDialogCharacter Dialog { get; init; }
        public required GuiComposer Composer { get; init; }
        public required ElementBounds Content { get; init; }
        public required UixCharacterStatsDrawerGeometry Geometry { get; init; }

        /// <summary>Height of our own rows (the geometry's content height without the foreign extra).</summary>
        public required float RowsHeight { get; init; }

        public required bool Expanded { get; init; }

        /// <summary>This compose is the relayout queued by the previous one (no further relayout from it).</summary>
        public required bool IsRelayout { get; init; }

        /// <summary>The current scroll range's content height (rows + what foreign rows need).</summary>
        public float ContentHeight { get; set; }

        public GuiElementScrollbar? Scrollbar { get; set; }

        public required StatsDrawerClipEnd ClipEnd { get; init; }

        /// <summary>Our own elements (snapshot after our compose) and the adopters added since.</summary>
        public HashSet<GuiElement> Own { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>Our own row elements: their fixedY at compose and the bottom of their row (content units).</summary>
        public Dictionary<GuiElement, (double FixedY, float RowBottom)> Rows { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>Foreign static texts already given an adopter.</summary>
        public HashSet<GuiElement> Adopted { get; } = new(ReferenceEqualityComparer.Instance);

        public int AdoptedCount { get; set; }
    }

    /// <summary>Resolves the private vanilla members; returns the first missing one, or null.</summary>
    public static string? MissingMember(Type extraType)
    {
        dialogField = AccessTools.Field(extraType, "dlg");
        healthSatMethod = AccessTools.Method(extraType, "getHealthSat");
        bodyTempMethod = AccessTools.Method(extraType, "getBodyTempText", new[] { typeof(ITreeAttribute) });
        updateBarsMethod = AccessTools.Method(extraType, "UpdateStatBars", Type.EmptyTypes);
        return dialogField is null ? "CharacterExtraDialogs.dlg"
            : healthSatMethod is null || healthSatMethod.GetParameters().Length != 4 ? "CharacterExtraDialogs.getHealthSat"
            : bodyTempMethod is null ? "CharacterExtraDialogs.getBodyTempText"
            : updateBarsMethod is null ? "CharacterExtraDialogs.UpdateStatBars"
            : ElementsField is null || ElementsField.FieldType != typeof(Dictionary<string, GuiElement>) ? "GuiComposer.staticElements"
            : InteractiveField is null || InteractiveField.FieldType != typeof(Dictionary<string, GuiElement>) ? "GuiComposer.interactiveElements"
            : DrawOrderField is null || DrawOrderField.FieldType != typeof(List<GuiElement>) ? "GuiComposer.interactiveElementsInDrawOrder"
            : ClipFlagField is null || ClipFlagField.FieldType != typeof(bool) ? "GuiElementClip.clip"
            : null;
    }

    /// <summary>The character dialog an extra-dialogs mod system decorates (its private <c>dlg</c>).</summary>
    public static GuiDialog? DialogOf(ModSystem extra) => dialogField?.GetValue(extra) as GuiDialog;

    /// <summary>The remembered expanded state (<see cref="UixCharacterStatsDrawerLayout.DefaultExpanded"/> when nothing is stored).</summary>
    public static bool IsExpanded()
        => UixCharacterStatsDrawerLayout.IsExpanded(DialogSizeStore.TryGet(UixCharacterStatsDrawerLayout.StoreKey, out UixGridSize size) ? size : null);

    /// <summary>
    /// The toggle tab on the character window's right edge (collapsed drawer), host-relative to the window
    /// (<paramref name="windowWidth"/> x <paramref name="windowHeight"/>).
    /// </summary>
    public static void AddCollapsedToggle(GuiComposer composer, GuiDialogCharacter dialog, ICoreClientAPI capi, float windowWidth, float windowHeight)
    {
        // The tab starts on the right edge; the follower (first to render) moves it to the side the drawer would open on.
        var toggle = new UixDrawerToggle(capi, ToggleBounds(UixCharacterStatsDrawerLayout.ToggleRect(windowWidth, windowHeight)),
            expanded: false, () => Toggle(dialog, capi, expand: true));
        composer.AddInteractiveElement(new StatsDrawerFollower(capi, dialog, drawer: null, toggle), FollowerKey);
        composer.AddInteractiveElement(toggle, ToggleKey);
    }

    /// <summary>
    /// Where the drawer opens for the character window's current <paramref name="window"/> bounds: the right edge when it fits,
    /// else the left, else the roomier side clamped inside the screen (<see cref="UixDrawerPlacement"/>; render pixels, screen =
    /// the frame). <paramref name="drawerHeight"/> is in render pixels.
    /// </summary>
    public static UixDrawerPlacementResult Place(ICoreClientAPI capi, ElementBounds window, double drawerHeight)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        return UixDrawerPlacement.Compute(
            new UixRect((float)window.renderX, (float)window.renderY, (float)window.OuterWidth, (float)window.OuterHeight),
            UixCharacterStatsDrawerLayout.Width * scale, (float)drawerHeight,
            UixCharacterStatsDrawerLayout.ToggleWidth * scale, UixCharacterStatsDrawerLayout.ToggleHeight * scale,
            capi.Render.FrameWidth, capi.Render.FrameHeight);
    }

    /// <summary>
    /// Composes the drawer under <c>"playerstats"</c>: shown when expanded, built but hidden (disabled, off-screen) when collapsed, so
    /// the vanilla contract holds for mods either way. Vanilla's <c>ComposeStatsGui</c> is skipped.
    /// </summary>
    public static void Compose(ModSystem extra, GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        bool expanded = IsExpanded();
        // Only the compose run by the queued relayout task counts as the relayout (an unrelated compose never does).
        bool isRelayout = relayoutComposing;
        current = null;

        GuiComposer window = dialog.Composers[UixCharacterWindow.ComposerKey]
            ?? throw new InvalidOperationException("The character window has no composer.");
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        ElementBounds wb = window.Bounds;
        List<RowSpec> specs = Rows(extra, capi);
        UixStatsDrawerRowKind[] kinds = specs.Select(s => s.Kind).ToArray();
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute((float)(wb.OuterHeight / scale), kinds, ExtraHint());
        float x;
        float y;
        UixDrawerSide side = UixDrawerSide.Right;
        if (expanded)
        {
            UixDrawerPlacementResult placement = Place(capi, wb, g.Height * scale);
            UixRect at = UixFixedBounds.FromScreen(placement.Drawer, scale); // edges on whole device px (§9.4, PX-08)
            x = at.X;
            y = at.Y;
            side = placement.Side;
        }
        else
        {
            x = -(UixCharacterStatsDrawerLayout.HiddenOffset + g.Width);
            y = 0f;
        }

        UixTheme theme = UixMachineDialogs.Theme();
        CairoFont valueFont = UixMachineDialogs.BodyFont(theme, (float)GuiStyle.DetailFontSize, theme.Colors.Text);
        float lineHeight = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        float textOffset = UixCharacterStatsDrawerLayout.LabelTextOffset(UixCharacterStatsDrawerLayout.RowHeight, lineHeight);

        // capi.Gui.CreateCompo disposes a previous composer with this name.
        GuiComposer composer = capi.Gui.CreateCompo(ComposerKey, ElementBounds.Fixed(x, y, g.Width, g.Height));
        composer.OnlyDynamic();
        ElementBounds content = ElementBounds.Fixed(0, 0, g.Viewport.Width, g.ContentHeight);
        var clipEnd = new StatsDrawerClipEnd(capi);
        var state = new DrawerState
        {
            Dialog = dialog,
            Composer = composer,
            Content = content,
            Geometry = g,
            RowsHeight = UixCharacterStatsDrawerLayout.ContentHeight(kinds),
            Expanded = expanded,
            IsRelayout = isRelayout,
            ContentHeight = g.ContentHeight,
            ClipEnd = clipEnd,
        };
        if (expanded)
        {
            var toggle = new UixDrawerToggle(capi, ToggleBounds(g.Toggle), expanded: true, () => Toggle(dialog, capi, expand: false), side);
            composer.AddInteractiveElement(new StatsDrawerFollower(capi, dialog, composer, toggle), FollowerKey);
            composer.AddInteractiveElement(toggle, ToggleKey);
        }
        composer.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 2f, key: SurfaceKey);
        if (g.IsScrollable)
        {
            composer.AddUixScrollbar(value => Scroll(state, value), UixMachineDialogs.Bounds(g.Scrollbar), ScrollbarKey);
        }
        composer.AddInteractiveElement(clipEnd, ClipEndKey);
        composer.BeginClip(UixMachineDialogs.Bounds(g.Viewport));
        composer.BeginChildElements(content);
        for (int i = 0; i < specs.Count; i++)
        {
            AddRow(composer, theme, specs[i], g.Rows[i], valueFont, textOffset, state);
        }
        // Deliberately left open (no EndChildElements / EndClip): elements other mods add after this compose land in the content box,
        // inside the clip (the clip end is already in place, see ClipEndDrawOrder).
        // No first-element focus: the scrollbar (focusable) would take it, and the hidden composer must never take focus.
        dialog.Composers[ComposerKey] = composer.Compose(focusFirstElement: false);
        if (!expanded)
        {
            composer.Enabled = false;
        }

        foreach (GuiElement element in Elements(composer).Values)
        {
            state.Own.Add(element);
        }
        if (g.IsScrollable && composer.GetElement(ScrollbarKey) is GuiElementScrollbar scrollbar)
        {
            state.Scrollbar = scrollbar;
            SetScrollRange(state, g.ContentHeight);
        }
        current = state;
        BridgeForeignRows(extra, dialog, capi, state, valueFont, textOffset);
        // Vanilla ends its compose with UpdateStatBars (bar values, line interval, satiety text).
        updateBarsMethod!.Invoke(extra, null);
    }

    /// <summary>
    /// Room below our rows for foreign rows: what the last compose measured (<see cref="foreignExtra"/>); before the first measurement of the
    /// session, at least the height of a bridged mod's known rows (<see cref="UixForeignStatRowLayout.Height"/> of
    /// <see cref="UixHydrateOrDiedrateStats.LayoutRows"/>) while that bridge is active, so the first open already has the scrollbar it needs
    /// instead of a relayout. If the mod then adds nothing (e.g. its thirst is off), the measurement corrects it with one relayout.
    /// </summary>
    private static float ExtraHint()
    {
        if (foreignMeasured || !HydrateOrDiedrateStatsBridge.Active)
        {
            return foreignExtra;
        }
        return Math.Max(foreignExtra, UixForeignStatRowLayout.Height(0f, UixHydrateOrDiedrateStats.LayoutRows));
    }

    /// <summary>
    /// Compat bridges (<see cref="HydrateOrDiedrateStatsBridge"/>): reproduces the transpiler HydrateOrDiedrate puts on <c>ComposeStatsGui</c>
    /// by calling its row builder on the drawer's composer (installed as <c>"playerstats"</c>; after the <see cref="DrawerState.Own"/>
    /// snapshot, so its elements count as foreign and are adopted by <see cref="AfterExtraGuis"/> like any vanilla-contract addition). The
    /// composer is marked uncomposed for the call (vanilla's <c>AddStaticText</c> / <c>AddDynamicText</c> / <c>AddRichtext</c> add nothing to
    /// a composed composer; vanilla calls the builder before its <c>Compose</c>), its rows are then moved onto the drawer's columns below our
    /// last row (<see cref="PlaceBridgedRows"/>) and the composer is composed again right away (draw order, fresh text textures). Nothing
    /// added: the composer is left as it was. A throwing builder throws <see cref="StatsBridgeFailedException"/>: the compose prefix queues
    /// the stats fallback (one window recompose), turns the bridge off (the feature then yields to the transpiler), logs one Warning and
    /// lets vanilla's (transpiled) stats window compose instead, for the rest of the session.
    /// </summary>
    private static void BridgeForeignRows(ModSystem extra, GuiDialogCharacter dialog, ICoreClientAPI capi, DrawerState state, CairoFont valueFont,
        float textOffset)
    {
        if (!HydrateOrDiedrateStatsBridge.Active)
        {
            return;
        }
        GuiComposer composer = state.Composer;
        int before = Elements(composer).Count;
        composer.Composed = false;
        try
        {
            HydrateOrDiedrateStatsBridge.Run(extra, dialog, capi);
        }
        catch (Exception ex)
        {
            // The compose prefix turns the bridge off (after queueing the fallback, which asks yield mode with the bridge still on).
            throw new StatsBridgeFailedException(UixHydrateOrDiedrateStats.ModId, HydrateOrDiedrateStatsBridge.Version, ex);
        }
        if (Elements(composer).Count == before)
        {
            // Nothing added (e.g. HydrateOrDiedrate's thirst is off): the composer is still exactly as composed.
            composer.Composed = true;
            return;
        }
        PlaceBridgedRows(state, valueFont, textOffset);
        composer.Compose(focusFirstElement: false);
    }

    /// <summary>
    /// Moves HydrateOrDiedrate's rows (placed for vanilla's 0 / 165 columns under <c>"rangedweaponchargespeed"</c>) onto the drawer's own
    /// columns, appended below our last row with our row pitch (<see cref="UixForeignStatRowLayout.Append"/> of
    /// <see cref="UixHydrateOrDiedrateStats.LayoutRows"/>; our last row is <c>"rangedweaponchargespeed"</c>, so this is also where
    /// HydrateOrDiedrate puts them): labels into the label box of their row, values at our value column and text offset in our value font,
    /// the cooling bonuses rich text across the content width. Labels get the font of one of our <c>label.muted</c> labels, so
    /// <see cref="AfterExtraGuis"/> adopts them in exactly that look.
    /// <para>
    /// A known key whose element exists but is not where the drawer can place it (another parent than the content box, or not the expected
    /// element type) would stay at vanilla's 0 / 165 position over our rows: that is a bridge failure (<see cref="StatsBridgeFailedException"/>,
    /// nothing moved; the compose prefix falls back to vanilla's stats window). A known key that is absent while others were added (a changed
    /// HydrateOrDiedrate) only logs one Warning per session; its row is skipped and the rows below close up.
    /// </para>
    /// </summary>
    private static void PlaceBridgedRows(DrawerState s, CairoFont valueFont, float textOffset)
    {
        Dictionary<string, GuiElement> elements = Elements(s.Composer);
        var misplaced = new List<string>();
        var absent = new List<string>();
        T? InContent<T>(string key) where T : GuiElement
        {
            if (!elements.TryGetValue(key, out GuiElement? element))
            {
                absent.Add(key);
                return null;
            }
            if (element is T typed && ReferenceEquals(element.Bounds.ParentBounds, s.Content))
            {
                return typed;
            }
            misplaced.Add(key + " (" + element.GetType().Name + ")");
            return null;
        }

        CairoFont? labelFont = null;
        foreach (GuiElement element in s.Own)
        {
            if (element is UixStaticText label && label.Font is { } font
                && string.Equals(label.StyleClass, UixFormStyles.LabelMutedClass, StringComparison.Ordinal))
            {
                labelFont = font;
                break;
            }
        }

        var pairs = new List<(GuiElementStaticText? Label, GuiElementDynamicText? Value)>();
        foreach ((string labelKey, string valueKey) in UixHydrateOrDiedrateStats.Rows)
        {
            GuiElementStaticText? label = InContent<GuiElementStaticText>(labelKey);
            GuiElementDynamicText? value = InContent<GuiElementDynamicText>(valueKey);
            if (label is not null || value is not null)
            {
                pairs.Add((label, value));
            }
        }
        GuiElementRichtext? note = InContent<GuiElementRichtext>(UixHydrateOrDiedrateStats.CoolingBonusesKey);
        if (misplaced.Count > 0)
        {
            throw new StatsBridgeFailedException(UixHydrateOrDiedrateStats.ModId, HydrateOrDiedrateStatsBridge.Version,
                new InvalidOperationException("these rows are not in the drawer's content box or not of the expected type, so they would "
                    + "overlap the drawer's rows: " + string.Join(", ", misplaced)));
        }
        if (absent.Count > 0 && !loggedBridgeMissing)
        {
            loggedBridgeMissing = true;
            (VanillaUiHost.Current?.Logger ?? s.Composer.Api.Logger).Warning(
                "[BetterUIX] {0}: {1} {2} did not add the stats rows {3}; the drawer shows the others (checked against {1} {4}).",
                CharacterStatsDrawerPatch.Name, UixHydrateOrDiedrateStats.ModId, HydrateOrDiedrateStatsBridge.Version, string.Join(", ", absent),
                UixHydrateOrDiedrateStats.CheckedVersion);
        }
        var kinds = new List<UixForeignStatRow>();
        kinds.AddRange(pairs.Select(_ => new UixForeignStatRow(UixStatsDrawerRowKind.Value)));
        if (note is not null)
        {
            kinds.Add(new UixForeignStatRow(UixStatsDrawerRowKind.Note, UixHydrateOrDiedrateStats.CoolingBonusesHeight));
        }
        IReadOnlyList<UixStatsDrawerRow> rows = UixForeignStatRowLayout.Append(s.RowsHeight, s.Geometry.Viewport.Width, kinds);
        for (int i = 0; i < pairs.Count; i++)
        {
            UixStatsDrawerRow row = rows[i];
            if (pairs[i].Label is { } label)
            {
                UixRect box = UixCharacterStatsDrawerLayout.LabelBox(row);
                UixBoundsPlacement.PlaceFixed(label.Bounds, box.X, box.Y, box.Width, box.Height);
                if (labelFont is not null)
                {
                    label.Font = labelFont;
                }
            }
            if (pairs[i].Value is { } value)
            {
                UixBoundsPlacement.PlaceFixed(value.Bounds, row.Value.X, row.Value.Y + textOffset, row.Value.Width, row.Value.Height);
                value.Font = valueFont;
            }
        }
        if (note is not null)
        {
            UixRect r = rows[^1].Row;
            UixBoundsPlacement.PlaceFixed(note.Bounds, r.X, r.Y, r.Width, r.Height);
        }
    }

    /// <summary>
    /// After every <c>ComposeExtraGuis</c> handler ran (<see cref="UixCharacterWindow.AfterCompose"/>): adopts what other mods added to the
    /// drawer through the vanilla contract, generically (nothing mod-specific):
    /// <list type="bullet">
    /// <item>a foreign element that only draws into the baked static layer and is not a text (<c>AddStaticCustomDraw</c>, static
    /// images, insets) cannot show (the composer is <c>OnlyDynamic</c>, under a per-frame card): each owner / element type is logged once
    /// and the stats panel falls back to vanilla's window for the session (<see cref="UixCharacterWindow.QueueStatsFallback"/>; when no
    /// fallback is queued, the drawer stays consistent: clip balanced, texts adopted, range measured);</item>
    /// <item>foreign clip elements (<c>BeginClip</c> / <c>EndClip</c>) are counted, so the drawer's clip end pops exactly what is still
    /// open (<see cref="StatsDrawerClipEnd.PopCount"/>);</item>
    /// <item>each foreign <see cref="GuiElementStaticText"/> gets an <see cref="UixAdoptedStaticText"/>, in the look of our label whose
    /// font it copied, else <c>label.muted</c>;</item>
    /// <item>one <c>Compose()</c> when adopters were added or a mod added elements without composing (vanilla builds the draw order
    /// only in <c>Compose()</c>; until then such elements do not draw at all);</item>
    /// <item>the content height grows to the lowest foreign element in the content box and to our rows as they were shifted
    /// (<see cref="UixCharacterStatsDrawerLayout.ExtraContentHeight"/>); the scrollbar range follows in place (scroll position kept),
    /// and when the scrollbar must appear or go, one relayout (recompose of the window, using that height from the start) is queued.
    /// If the relayout itself still needs a scrollbar it does not have, a Warning is logged once and the panel falls back to vanilla.</item>
    /// </list>
    /// Foreign vanilla stat bars need nothing else: they draw per frame inside the clip and the global stat bar restyle themes them.
    /// Does nothing when the drawer is not the dialog's <c>"playerstats"</c> composer any more (vanilla fallback, or a mod replaced or
    /// removed it). Throws on failure (the caller contains it and falls back to vanilla).
    /// </summary>
    public static void AfterExtraGuis(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        if (current is not { } s || !ReferenceEquals(s.Dialog, dialog) || !ReferenceEquals(dialog.Composers[ComposerKey], s.Composer))
        {
            return;
        }
        GuiComposer composer = s.Composer;
        Dictionary<string, GuiElement> elements = Elements(composer);
        Dictionary<string, GuiElement> interactive = Interactive(composer);

        var unshowable = new List<GuiElement>();
        int pushes = 0;
        int pops = 0;
        foreach ((string key, GuiElement element) in elements)
        {
            if (s.Own.Contains(element))
            {
                continue;
            }
            if (ClipType!.IsInstanceOfType(element))
            {
                if (ClipFlagField!.GetValue(element) is true)
                {
                    pushes++;
                }
                else
                {
                    pops++;
                }
                continue;
            }
            if (!interactive.ContainsKey(key) && element is not GuiElementStaticText && element is not GuiElementParent)
            {
                unshowable.Add(element);
            }
        }
        // Our clip end closes our clip plus whatever a mod left open; a stray EndClip of a mod already closed ours. Set on every path:
        // the drawer stays on screen until a queued fallback recomposes, or for good when none is queued.
        s.ClipEnd.PopCount = Math.Max(0, 1 + pushes - pops);
        if (unshowable.Count > 0)
        {
            bool fallback = UixCharacterWindow.QueueStatsFallback(dialog, capi);
            ReportUnshowable(capi, unshowable, fallback);
            if (fallback)
            {
                return;
            }
            // No fallback (already queued, or the drawer is no longer in use): keep the drawer consistent, adopt and measure as usual.
        }

        var looks = new Dictionary<CairoFont, UixStaticText>(ReferenceEqualityComparer.Instance);
        foreach (GuiElement element in s.Own)
        {
            if (element is UixStaticText label && label.Font is { } font)
            {
                looks.TryAdd(font, label);
            }
        }
        var adopters = new List<UixAdoptedStaticText>();
        foreach (GuiElement element in elements.Values)
        {
            if (s.Own.Contains(element) || element is not GuiElementStaticText text || element is UixStaticText || !s.Adopted.Add(element))
            {
                continue;
            }
            adopters.Add(text.Font is { } font && looks.TryGetValue(font, out UixStaticText? look)
                ? new UixAdoptedStaticText(capi, text, look.StyleClass, look.TextSize, look.Weight, look.Wrap)
                : new UixAdoptedStaticText(capi, text));
        }
        bool needsCompose = adopters.Count > 0 || !composer.Composed || NotInDrawOrder(composer, interactive);
        if (needsCompose)
        {
            composer.Composed = false;
            foreach (UixAdoptedStaticText adopter in adopters)
            {
                s.Own.Add(adopter);
                composer.AddInteractiveElement(adopter, AdoptedKeyPrefix + ++s.AdoptedCount);
            }
            composer.Compose(focusFirstElement: false);
        }

        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        var boxes = new List<(float Top, float Height)>();
        foreach (GuiElement element in Elements(composer).Values)
        {
            ElementBounds b = element.Bounds;
            if (!ReferenceEquals(b.ParentBounds, s.Content))
            {
                continue;
            }
            if (s.Rows.TryGetValue(element, out (double FixedY, float RowBottom) row))
            {
                // Ours: where its row ends now (a mod may have shifted it down to make room).
                boxes.Add(((float)(row.RowBottom + (b.fixedY - row.FixedY)), 0f));
            }
            else if (!s.Own.Contains(element))
            {
                double height = b.fixedHeight > 0 ? b.fixedHeight + 2 * b.fixedPaddingY : b.OuterHeight / scale;
                boxes.Add(((float)(b.fixedY + b.fixedOffsetY), (float)height));
            }
        }
        float extra = UixCharacterStatsDrawerLayout.ExtraContentHeight(s.RowsHeight, boxes);
        float contentHeight = s.RowsHeight + extra;
        foreignExtra = extra;
        foreignMeasured = true;
        UixCharacterStatsDrawerGeometry g = s.Geometry;
        bool scrolls = UixCharacterStatsDrawerLayout.Scrolls(g.Viewport.Height, contentHeight);
        if (scrolls != g.IsScrollable && s.Expanded)
        {
            if (!s.IsRelayout)
            {
                // The scrollbar must appear (or go): rebuild with the new height (the rows get narrower for the scrollbar). Queued: we
                // are inside ComposeGuis. The next compose reads foreignExtra.
                QueueRelayout(dialog, capi);
                return;
            }
            if (scrolls)
            {
                // The relayout still lacks the scrollbar its content needs (a mod's rows change on every compose): never clip rows away
                // silently.
                bool fallback = UixCharacterWindow.QueueStatsFallback(dialog, capi);
                if (!loggedRelayoutMismatch)
                {
                    loggedRelayoutMismatch = true;
                    (VanillaUiHost.Current?.Logger ?? capi.Logger).Warning(
                        "[BetterUIX] {0}: the rows other mods add to the stats panel still do not fit after a relayout (content {1}, room {2}).{3}",
                        CharacterStatsDrawerPatch.Name, contentHeight, g.Viewport.Height,
                        fallback ? " Using the vanilla stats window for this session." : "");
                }
                return;
            }
        }
        if (Math.Abs(contentHeight - s.ContentHeight) >= 0.01f)
        {
            SetScrollRange(s, contentHeight);
        }
    }

    /// <summary>Forgets the drawer composed last (it is not in use any more: fallback to vanilla).</summary>
    public static void Forget() => current = null;

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        current = null;
        foreignExtra = 0f;
        foreignMeasured = false;
        loggedBridgeMissing = false;
        scrollValue = 0f;
        relayoutPending = false;
        relayoutComposing = false;
        loggedRelayoutMismatch = false;
        StaticElementLog.Reset();
    }

    /// <summary>
    /// Queues one relayout (a recompose of the window that reads <see cref="foreignExtra"/>), at most one pending at a time. The task's
    /// compose is the relayout (<see cref="relayoutComposing"/>); on a closed dialog it does nothing, and the next open composes with the
    /// stored height from the start anyway. Nothing escapes the task (<see cref="UixCharacterWindow.RecomposeContained"/>).
    /// </summary>
    private static void QueueRelayout(GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        if (relayoutPending)
        {
            return;
        }
        relayoutPending = true;
        capi.Event.EnqueueMainThreadTask(() =>
        {
            relayoutPending = false;
            relayoutComposing = true;
            try
            {
                UixCharacterWindow.RecomposeContained(dialog, capi, "stats drawer relayout");
            }
            finally
            {
                relayoutComposing = false;
            }
        }, "betteruix-character-stats-relayout");
    }

    /// <summary>
    /// One Warning per owner assembly and element type per session for foreign static elements the drawer cannot show; the vanilla
    /// fallback is mentioned only when it was actually queued (<paramref name="fallback"/>).
    /// </summary>
    private static void ReportUnshowable(ICoreClientAPI capi, IEnumerable<GuiElement> elements, bool fallback)
    {
        foreach (GuiElement element in elements)
        {
            Type type = element.GetType();
            string owner = type.Assembly.GetName().Name ?? "?";
            if (StaticElementLog.TryReport(owner + "|" + type.FullName))
            {
                (VanillaUiHost.Current?.Logger ?? capi.Logger).Warning(
                    "[BetterUIX] {0}: '{1}' adds a static {2} to the stats panel (\"playerstats\"); the drawer shows only interactive elements "
                    + "and static texts, so it cannot show it.{3}",
                    CharacterStatsDrawerPatch.Name, owner, type.FullName ?? type.Name,
                    fallback ? " The stats panel uses the vanilla window for this session." : "");
            }
        }
    }

    /// <summary>
    /// Sets the scroll range to <paramref name="contentHeight"/> and re-applies the remembered scroll position clamped to it (vanilla's
    /// <c>SetHeights</c> fires the scroll handler with its own, reset position first).
    /// </summary>
    private static void SetScrollRange(DrawerState s, float contentHeight)
    {
        float keep = scrollValue;
        float viewport = s.Geometry.Viewport.Height;
        s.ContentHeight = contentHeight;
        s.Content.fixedHeight = contentHeight;
        if (s.Scrollbar is not { } bar)
        {
            return;
        }
        bar.SetHeights(viewport, contentHeight);
        bar.CurrentYPosition = Math.Clamp(keep, 0f, UixCharacterStatsDrawerLayout.MaxScroll(viewport, contentHeight));
        bar.TriggerChanged();
    }

    /// <summary>Whether an interactive element is missing from the composer's draw order (added without a <c>Compose()</c>).</summary>
    private static bool NotInDrawOrder(GuiComposer composer, Dictionary<string, GuiElement> interactive)
    {
        if (DrawOrderField!.GetValue(composer) is not List<GuiElement> order)
        {
            return true;
        }
        var drawn = new HashSet<GuiElement>(order, ReferenceEqualityComparer.Instance);
        return interactive.Values.Any(e => !drawn.Contains(e));
    }

    /// <summary>The interactive elements of a composer by key (vanilla's internal <c>interactiveElements</c>).</summary>
    private static Dictionary<string, GuiElement> Interactive(GuiComposer composer)
        => InteractiveField!.GetValue(composer) as Dictionary<string, GuiElement>
            ?? throw new InvalidOperationException("GuiComposer.interactiveElements could not be read.");

    /// <summary>Every element of a composer by key (static and interactive: vanilla's internal <c>staticElements</c>).</summary>
    private static Dictionary<string, GuiElement> Elements(GuiComposer composer)
        => ElementsField!.GetValue(composer) as Dictionary<string, GuiElement>
            ?? throw new InvalidOperationException("GuiComposer.staticElements could not be read.");

    /// <summary>
    /// The tab's bounds for its host-relative rect: the vertical position goes into the fixed OFFSET, <c>fixedY</c> stays 0, so code
    /// that shifts every element of the composer below some row by <c>fixedY</c> (vanilla-contract mods) never moves the tab.
    /// </summary>
    private static ElementBounds ToggleBounds(UixRect rect)
    {
        ElementBounds bounds = UixMachineDialogs.Bounds(rect);
        bounds.fixedOffsetY = bounds.fixedY;
        bounds.fixedY = 0;
        return bounds;
    }

    private static void AddRow(GuiComposer composer, UixTheme theme, RowSpec spec, UixStatsDrawerRow row, CairoFont valueFont, float textOffset,
        DrawerState state)
    {
        ICoreClientAPI capi = composer.Api;
        ElementBounds labelBox = UixMachineDialogs.Bounds(UixCharacterStatsDrawerLayout.LabelBox(row));
        (UixFontWeight? weight, string cls) = spec.Kind switch
        {
            UixStatsDrawerRowKind.Header => (theme.Typography.ButtonWeight, UixFormStyles.LabelClass),
            UixStatsDrawerRowKind.Note => ((UixFontWeight?)null, UixFormStyles.LabelClass),
            _ => ((UixFontWeight?)null, UixFormStyles.LabelMutedClass),
        };
        var label = new UixStaticText(capi, spec.Label, labelBox, UixTextSize.Sm, weight, cls);
        composer.AddInteractiveElement(label);
        Track(state, label, row);
        switch (spec.Kind)
        {
            case UixStatsDrawerRowKind.Bar:
                var bar = new UixStatbar(capi, UixMachineDialogs.Bounds(row.Value), GuiStyle.FoodBarColor);
                composer.AddInteractiveElement(bar, spec.Key);
                Track(state, bar, row);
                break;
            case UixStatsDrawerRowKind.Value:
                ElementBounds value = ElementBounds.Fixed(row.Value.X, row.Value.Y + textOffset, row.Value.Width, row.Value.Height);
                if (spec.Rich)
                {
                    composer.AddRichtext(spec.Value ?? "", valueFont, value, spec.Key);
                }
                else
                {
                    composer.AddDynamicText(spec.Value ?? "", valueFont, value, spec.Key);
                }
                if (spec.Key is not null && composer.GetElement(spec.Key) is { } text)
                {
                    Track(state, text, row);
                }
                break;
        }
    }

    private static void Track(DrawerState state, GuiElement element, UixStatsDrawerRow row)
        => state.Rows[element] = (element.Bounds.fixedY, row.Row.Bottom);

    /// <summary>The rows and their initial texts, exactly as vanilla's <c>ComposeStatsGui</c> decides them.</summary>
    private static List<RowSpec> Rows(ModSystem extra, ICoreClientAPI capi)
    {
        EntityPlayer entity = capi.World.Player.Entity;
        object?[] args = new object?[4];
        healthSatMethod!.Invoke(extra, args);
        float? health = (float?)args[0];
        float? maxHealth = (float?)args[1];
        float? saturation = (float?)args[2];
        float? maxSaturation = (float?)args[3];
        float walk = entity.Stats.GetBlended("walkspeed");
        float heal = entity.Stats.GetBlended("healingeffectivness");
        float hunger = entity.Stats.GetBlended("hungerrate");
        float accuracy = entity.Stats.GetBlended("rangedWeaponsAcc");
        float charge = entity.Stats.GetBlended("rangedWeaponsSpeed");
        ITreeAttribute? bodyTemp = entity.WatchedAttributes.GetTreeAttribute("bodyTemp");
        float wetness = entity.WatchedAttributes.GetFloat("wetness");
        string wetText = wetness > 0.7 ? Lang.Get("wetness_soakingwet")
            : wetness > 0.4 ? Lang.Get("wetness_wet")
            : wetness > 0.1 ? Lang.Get("wetness_slightlywet")
            : "";
        static string Percent(float value) => (int)Math.Round(100f * value) + "%";

        var rows = new List<RowSpec>();
        if (saturation.HasValue)
        {
            rows.Add(new RowSpec(UixStatsDrawerRowKind.Header, Lang.Get("playerinfo-nutrition")));
            foreach ((string key, string lang) in Bars)
            {
                rows.Add(new RowSpec(UixStatsDrawerRowKind.Bar, Lang.Get(lang), key));
            }
        }
        rows.Add(new RowSpec(UixStatsDrawerRowKind.Header, Lang.Get("Physical")));
        if (health.HasValue)
        {
            rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Health Points"), "health", health + " / " + maxHealth));
        }
        if (saturation.HasValue)
        {
            rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Satiety"), "satiety",
                (int)Math.Round(saturation.Value) + " / " + (int)Math.Round(maxSaturation ?? 0f)));
        }
        if (bodyTemp is not null)
        {
            rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Body Temperature"), "bodytemp",
                (string?)bodyTempMethod!.Invoke(extra, new object[] { bodyTemp }) ?? "-", Rich: true));
        }
        if (wetText.Length > 0)
        {
            rows.Add(new RowSpec(UixStatsDrawerRowKind.Note, wetText));
        }
        rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Walk speed"), "walkspeed", Percent(walk)));
        rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Healing effectivness"), "healeffectiveness", Percent(heal)));
        if (saturation.HasValue)
        {
            rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Hunger rate"), "hungerrate", Percent(hunger)));
        }
        rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Ranged Accuracy"), "rangedweaponacc", Percent(accuracy)));
        rows.Add(new RowSpec(UixStatsDrawerRowKind.Value, Lang.Get("Ranged Charge Speed"), "rangedweaponchargespeed", Percent(charge)));
        return rows;
    }

    /// <summary>Scrolls the rows inside the clip (children compute their positions from their parent's).</summary>
    private static void Scroll(DrawerState state, float value)
    {
        ElementBounds content = state.Content;
        float clamped = Math.Clamp(value, 0f, UixCharacterStatsDrawerLayout.MaxScroll(state.Geometry.Viewport.Height, state.ContentHeight));
        // Remembered for the next compose (theme / GUI scale change, toggle, relayout, tab switch): SetScrollRange re-applies it.
        scrollValue = clamped;
        content.fixedY = -clamped;
        content.CalcWorldBounds();
    }

    /// <summary>
    /// Remembers the new state and recomposes the character window (vanilla's ComposeGuis → our prefixes, which place the
    /// toggle on the window or build the drawer), queued: the click is handled inside a composer that the recompose replaces.
    /// </summary>
    private static void Toggle(GuiDialogCharacter dialog, ICoreClientAPI capi, bool expand)
    {
        DialogSizeStore.Set(UixCharacterStatsDrawerLayout.StoreKey, UixCharacterStatsDrawerLayout.Encode(expand));
        capi.Event.EnqueueMainThreadTask(() => UixCharacterWindow.RecomposeContained(dialog, capi, "stats drawer toggle"),
            "betteruix-character-stats-drawer");
    }
}

/// <summary>
/// A compat bridge's foreign row builder threw while the drawer composed (<see cref="UixCharacterStatsDrawer.Compose"/>): the stats compose
/// prefix logs one Warning and falls back to vanilla's stats window for the session (the bridge is already off).
/// </summary>
internal sealed class StatsBridgeFailedException : Exception
{
    public StatsBridgeFailedException(string modId, string version, Exception inner)
        : base($"{modId} {version}: its stats rows failed in the BetterUIX stats drawer", inner)
    {
        ModId = modId;
    }

    public string ModId { get; }
}

/// <summary>
/// Ends the drawer's viewport clip (pops the scissor vanilla's <c>BeginClip</c> pushed) at <see cref="UixCharacterStatsDrawer.ClipEndDrawOrder"/>
/// instead of at its insertion position, so every draw-order-0 element, including those a mod appends after the drawer was composed,
/// draws inside the clip. Vanilla's own clip element is internal; this one behaves the same (no static drawing, never handles input).
/// It pops <see cref="PopCount"/> scissors (default 1, ours): after the <c>ComposeExtraGuis</c> handlers the drawer counts the clip
/// elements mods added (<see cref="UixCharacterStatsDrawer.AfterExtraGuis"/>), so a stray <c>EndClip</c> that already closed ours is not
/// popped a second time, and a <c>BeginClip</c> left open is closed too. All of them draw at order 0, before this element.
/// </summary>
internal sealed class StatsDrawerClipEnd : GuiElement
{
    public StatsDrawerClipEnd(ICoreClientAPI capi)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
    }

    /// <summary>How many scissors to pop: 1 + foreign pushes - foreign pops, at least 0.</summary>
    public int PopCount { get; set; } = 1;

    public override double DrawOrder => UixCharacterStatsDrawer.ClipEndDrawOrder;

    public override void ComposeElements(Context ctxStatic, ImageSurface surface) => Bounds.CalcWorldBounds();

    public override void RenderInteractiveElements(float deltaTime)
    {
        for (int i = 0; i < PopCount; i++)
        {
            api.Render.PopScissor();
        }
    }

    public override bool IsPositionInside(int posX, int posY) => false;

    public override void OnMouseDown(ICoreClientAPI api, MouseEvent mouse)
    {
    }
}

/// <summary>
/// Keeps the stats drawer next to the character window and its edge tab on the drawer's side: every frame, before the host's
/// other elements draw (lowest draw order), it re-evaluates <see cref="UixCharacterStatsDrawer.Place"/> for the window's render
/// position / size and the screen, moves the drawer's composer when it changed (its children follow their parent bounds) and
/// moves the tab to the chosen side (<see cref="UixDrawerToggle.PlaceOn"/>). Covers dragging a Movable window, window moves and
/// resizes, screen resizes and GUI scale changes. Expanded it lives in the drawer composer (<c>drawer</c> set); collapsed it
/// lives in the window composer (<c>drawer</c> null) and only puts the open tab on the side the drawer would open on.
/// </summary>
internal sealed class StatsDrawerFollower : UixPassiveElement
{
    private readonly GuiDialog dialog;
    private readonly GuiComposer? drawer;
    private readonly UixDrawerToggle toggle;

    public StatsDrawerFollower(ICoreClientAPI capi, GuiDialog dialog, GuiComposer? drawer, UixDrawerToggle toggle)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.dialog = dialog;
        this.drawer = drawer;
        this.toggle = toggle;
    }

    public override double DrawOrder => -1;

    public override void ComposeElements(Context ctxStatic, ImageSurface surface) => Bounds.CalcWorldBounds();

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (dialog.Composers[UixCharacterWindow.ComposerKey] is not { } window)
        {
            return;
        }
        ElementBounds w = window.Bounds;
        if (drawer is null)
        {
            toggle.PlaceOn(UixCharacterStatsDrawer.Place(api, w, w.OuterHeight).Side);
            return;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        ElementBounds d = drawer.Bounds;
        UixDrawerPlacementResult placement = UixCharacterStatsDrawer.Place(api, w, d.OuterHeight);
        toggle.PlaceOn(placement.Side);
        UixRect at = UixFixedBounds.FromScreen(placement.Drawer, scale); // edges on whole device px (§9.4, PX-08)
        float x = at.X;
        float y = at.Y;
        if (Math.Abs(d.fixedX - x) < 0.01 && Math.Abs(d.fixedY - y) < 0.01 && d.Alignment == EnumDialogArea.None
            && d.absMarginX == 0 && d.absMarginY == 0)
        {
            return;
        }
        // PlaceFixed, not `Alignment = None`: None does not reset absMarginX/Y left by an earlier alignment (§7.6, DES-0012 c27).
        // The drawer composer is ElementBounds.Fixed (no padding), so keeping its fixed size changes nothing else.
        UixBoundsPlacement.PlaceFixed(d, x, y, d.fixedWidth, d.fixedHeight);
        d.CalcWorldBounds();
    }
}

/// <summary>
/// The small tab that opens / closes the stats drawer: sticks out of the outer edge of its host (the character window when
/// collapsed, the drawer when expanded) on the drawer's side (<see cref="UixDrawerSide"/>, right by default), outer corners
/// rounded, themed surface with a hairline border, a chevron pointing where the drawer will go (collapsed) or back toward the
/// window (expanded); brightens on hover, darkens with the chevron 1 px down while pressed (style class <c>drawer.toggle</c>,
/// audit ST-01). Clicking it runs the toggle action. The bounds given are the right-edge position,
/// host-relative (<see cref="UixCharacterStatsDrawerLayout.ToggleRect"/>); on <see cref="UixDrawerSide.Left"/> the tab sits
/// just outside the host's left edge (x = -width).
/// </summary>
internal sealed class UixDrawerToggle : UixElement
{
    private readonly bool expanded;
    private readonly Action onToggle;
    private readonly UixIconTexture icon;
    private readonly AnimatedValue<float> hover = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> press = AnimatedValue.Float(0f);
    private readonly double rightX;
    private UixDrawerSide side;

    public UixDrawerToggle(ICoreClientAPI capi, ElementBounds bounds, bool expanded, Action onToggle, UixDrawerSide side = UixDrawerSide.Right)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.expanded = expanded;
        this.onToggle = onToggle;
        icon = new UixIconTexture(capi);
        rightX = bounds.fixedX;
        this.side = side;
        bounds.fixedX = XFor(side);
    }

    /// <summary>The side the tab currently sits on.</summary>
    public UixDrawerSide Side => side;

    /// <summary>After the drawer's clip end (<see cref="UixCharacterStatsDrawer.ToggleDrawOrder"/>): the tab sticks out of its host.</summary>
    public override double DrawOrder => UixCharacterStatsDrawer.ToggleDrawOrder;

    /// <summary>
    /// Moves the tab to <paramref name="value"/>'s edge of its host (no-op when it is already there): new position, mirrored
    /// rounded corners and chevron. Allocation-free unless the side changes.
    /// </summary>
    public void PlaceOn(UixDrawerSide value)
    {
        if (value == side)
        {
            return;
        }
        side = value;
        Bounds.fixedX = XFor(value);
        Bounds.CalcWorldBounds();
        if (!icon.IsEmpty)
        {
            GenerateIcon();
        }
    }

    private double XFor(UixDrawerSide value) => value == UixDrawerSide.Left ? -Bounds.fixedWidth : rightX;

    /// <summary>Collapsed: points toward where the drawer opens; expanded: back toward the window.</summary>
    private UixIcon Chevron => expanded == (side == UixDrawerSide.Right) ? UixIcon.ChevronLeft : UixIcon.ChevronRight;

    /// <summary>
    /// ST-03 / D27: the 14 wide tab hits 24 wide through outward-only slop (<see cref="UixCharacterStatsDrawerLayout.ToggleHitRect"/>):
    /// away from the host, never over its content.
    /// </summary>
    public override bool IsPositionInside(int posX, int posY)
    {
        if (base.IsPositionInside(posX, posY))
        {
            return true;
        }
        if (!Visible)
        {
            return false;
        }
        var tab = new UixRect((float)Bounds.absX, (float)Bounds.absY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
        UixRect hit = UixCharacterStatsDrawerLayout.ToggleHitRect(tab, side == UixDrawerSide.Right, GuiScale);
        return posX >= hit.X && posX < hit.Right && posY >= hit.Y && posY < hit.Bottom;
    }

    private void GenerateIcon() => icon.Generate(Chevron, UixCharacterStatsDrawerLayout.ToggleWidth - 2f);

    protected override bool IsClickable => true;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        GenerateIcon();
    }

    protected override void OnActivated()
    {
        api.Gui.PlaySound("menubutton_press");
        onToggle();
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float s = GuiScale;
        UixRect r = LayoutRect;
        System.Func<float, float> standard = UixEasing.Resolve(theme.Motion.EasingStandard);
        hover.AnimateTo(Enabled && IsPointerOver(api.Input.MouseX, api.Input.MouseY) ? 1f : 0f, theme.Motion.Seconds(UixDuration.Fast), standard);
        hover.Update(deltaTime);
        // ST-01: drawer.toggle pressed (pointer or Space held, the element's Active state): the fill darkens 20 % in place, the
        // chevron moves 1 px down; the tab stays on its host's edge and the element's own class (nav) has no offset, so the hit
        // rect (with its outward slop) never moves.
        press.AnimateTo(Enabled && Interaction.State == UixInteractionState.Active ? 1f : 0f, theme.Motion.Seconds(UixDuration.Fast), standard);
        press.Update(deltaTime);
        UixVisual look = UixItemStates.Blend(UixStyleRegistry.Resolve(UixWindowPartStyles.DrawerToggleClass, theme), hover.Value, press.Value);
        float radius = look.Radius * s;
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(r),
            Radii = side == UixDrawerSide.Left ? new UixCornerRadii(radius, 0f, 0f, radius) : new UixCornerRadii(0f, radius, radius, 0f),
            FillFrom = look.FillFrom,
            FillTo = look.FillTo,
            BorderColor = look.BorderColor,
            BorderWidth = UixPixel.Line(look.BorderWidth, s),
            Opacity = visual.Opacity * look.Opacity,
        }, ZDepth);
        icon.RenderCentered(r.CenterX, r.CenterY + look.OffsetPx(s), look.TextColor.MultiplyAlpha(visual.Opacity * look.Opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        icon.Dispose();
    }
}
