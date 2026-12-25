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
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Replaces the world map's vertical layer tabs (vanilla <c>AddVerticalToggleTabs(…, "verticalTabs")</c>, hanging 200 px
/// left of the dialog) with <see cref="UixMapLayerSidebar"/>: a compact translucent panel overlaid at the top-left inside
/// the map. Patches (all or nothing, Harmony id <see cref="VanillaUiHost.HarmonyId"/>):
/// <list type="bullet">
/// <item>PREFIX <c>GuiComposerHelpers.AddVerticalToggleTabs</c>: for the <c>"worldmapDialog"</c> composer only, adds the
/// sidebar (a <see cref="GuiElementVerticalTabs"/> subclass, same tabs / handler / key, so <c>GetVerticalTab</c> and vanilla's
/// <c>OnTabClicked</c> → <c>MapLayer.Active</c> + <c>updateMaplayerExtrasState</c> are unchanged);</item>
/// <item>PREFIX <c>GuiDialogWorldMap.OnMouseUp</c>: over the sidebar (or an open BetterUIX popup) only the composers get the
/// release, not the map layers / right-click "add waypoint" handling;</item>
/// <item>POSTFIX <c>GuiDialogWorldMap.OnFinalizeFrame</c>: hides the map's coordinate hover text over the sidebar;</item>
/// <item>POSTFIX <c>GuiDialogWorldMap.OnGuiOpened</c>: moves the sidebar's extras composer after the main composer (so it
/// renders on top of the sidebar panel);</item>
/// <item>POSTFIX <c>GuiDialogWorldMap.OnRenderGUI</c>: the mouse cursor of the main composer is not overwritten by the
/// (later) extras composer.</item>
/// </list>
/// Exceptions in a patch → that call runs vanilla (logged once).
/// </summary>
internal static class WorldMapSidebarPatch
{
    public const string Name = "world map layer sidebar";

    private static bool loggedFailure;
    private static Action<GuiDialog, MouseEvent>? baseMouseUp;

    public static IReadOnlyList<MethodBase>? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? tabs = AccessTools.DeclaredMethod(typeof(Vintagestory.API.Client.GuiComposerHelpers), nameof(Vintagestory.API.Client.GuiComposerHelpers.AddVerticalToggleTabs),
            new[] { typeof(GuiComposer), typeof(GuiTab[]), typeof(ElementBounds), typeof(Action<int, GuiTab>), typeof(string) });
        MethodInfo? mouseUp = AccessTools.DeclaredMethod(typeof(GuiDialogWorldMap), nameof(GuiDialogWorldMap.OnMouseUp), new[] { typeof(MouseEvent) });
        MethodInfo? finalize = AccessTools.DeclaredMethod(typeof(GuiDialogWorldMap), nameof(GuiDialogWorldMap.OnFinalizeFrame), new[] { typeof(float) });
        MethodInfo? opened = AccessTools.DeclaredMethod(typeof(GuiDialogWorldMap), nameof(GuiDialogWorldMap.OnGuiOpened), Type.EmptyTypes);
        MethodInfo? render = AccessTools.DeclaredMethod(typeof(GuiDialogWorldMap), nameof(GuiDialogWorldMap.OnRenderGUI), new[] { typeof(float) });
        MethodInfo? dialogMouseUp = AccessTools.DeclaredMethod(typeof(GuiDialog), nameof(GuiDialog.OnMouseUp), new[] { typeof(MouseEvent) });
        if (tabs is null || mouseUp is null || finalize is null || opened is null || render is null || dialogMouseUp is null)
        {
            logger.Warning("[BetterUIX] {0}: AddVerticalToggleTabs / GuiDialogWorldMap members not found; keeping the vanilla layer tabs.", Name);
            return null;
        }
        // The over-the-sidebar path calls GuiDialog.OnMouseUp non-virtually (a virtual call would re-enter the map's override).
        baseMouseUp = AccessTools.MethodDelegate<Action<GuiDialog, MouseEvent>>(dialogMouseUp, null, false, null);

        // Yield-mode targets: the methods whose original we may skip (the postfix-only ones coexist with other owners).
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceWorldMapFrame, UixTargetRole.Other, tabs, mouseUp);
        var patched = new List<MethodBase>();
        try
        {
            harmony.Patch(tabs, prefix: VanillaCompat.LastPrefix(typeof(WorldMapSidebarPatch), nameof(TabsPrefix)));
            patched.Add(tabs);
            harmony.Patch(mouseUp, prefix: VanillaCompat.LastPrefix(typeof(WorldMapSidebarPatch), nameof(MouseUpPrefix)));
            patched.Add(mouseUp);
            harmony.Patch(finalize, postfix: new HarmonyMethod(typeof(WorldMapSidebarPatch), nameof(FinalizeFramePostfix)));
            patched.Add(finalize);
            harmony.Patch(opened, postfix: new HarmonyMethod(typeof(WorldMapSidebarPatch), nameof(OpenedPostfix)));
            patched.Add(opened);
            harmony.Patch(render, postfix: new HarmonyMethod(typeof(WorldMapSidebarPatch), nameof(RenderPostfix)));
            patched.Add(render);
        }
        catch
        {
            // Only this class's own patch methods (AddVerticalToggleTabs is shared by every dialog; TODO-0295).
            VanillaUiPatching.RollBack(harmony, patched, typeof(WorldMapSidebarPatch));
            throw;
        }
        return patched;
    }

    /// <summary>The gate: cheap ordinal compare first, then the runtime / config checks.</summary>
    private static bool Applies(GuiComposer? composer)
        => composer is not null
            && UixWorldMapFrameLayout.IsWorldMapDialog(composer.DialogName)
            && UixRuntime.Current is not null
            && VanillaUiHost.Current is { Config.ReplaceWorldMapFrame: true }
            && !VanillaUiHost.ShouldYield(UixCompatFeatures.ReplaceWorldMapFrame);

    /// <summary>The themed sidebar of a world map dialog (dialog mode), or null.</summary>
    internal static UixMapLayerSidebar? SidebarOf(GuiDialog? dialog)
        => dialog?.Composers["single"] is { } single
            && UixWorldMapFrameLayout.IsWorldMapDialog(single.DialogName)
            && single.GetElement(UixMapLayerSidebar.Key) is UixMapLayerSidebar { IsThemed: true } sidebar
                ? sidebar
                : null;

    [HarmonyPriority(Priority.Last)]
    public static bool TabsPrefix(GuiComposer composer, GuiTab[] tabs, ElementBounds bounds, Action<int, GuiTab> onTabClicked, string key,
        ref GuiComposer __result, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (!Applies(composer) || tabs is null)
        {
            return true;
        }
        try
        {
            if (!composer.Composed)
            {
                // Inside the map (vanilla map bounds: (0, 28) in the same parent); size from BeforeCalcBounds.
                ElementBounds sidebarBounds = ElementBounds.Fixed(UixMapSidebarLayout.Inset, UixWorldMapSizing.VanillaMapTop + UixMapSidebarLayout.Inset,
                    UixMapSidebarLayout.MinWidth, UixMapSidebarLayout.RowsHeight(tabs.Length, false));
                composer.AddInteractiveElement(new UixMapLayerSidebar(composer.Api, tabs, sidebarBounds, onTabClicked), key);
            }
            __result = composer;
            return false;
        }
        catch (Exception ex)
        {
            LogFailure(ex);
            return true;
        }
    }

    [HarmonyPriority(Priority.Last)]
    public static bool MouseUpPrefix(GuiDialogWorldMap __instance, MouseEvent args, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (baseMouseUp is null || args is null || args.Handled)
        {
            return true;
        }
        try
        {
            if (SidebarOf(__instance) is not { } sidebar || !sidebar.CoversPointer(args.X, args.Y))
            {
                return true;
            }
            baseMouseUp(__instance, args);
            return false;
        }
        catch (Exception ex)
        {
            LogFailure(ex);
            return true;
        }
    }

    public static void FinalizeFramePostfix(GuiDialogWorldMap __instance)
    {
        try
        {
            if (SidebarOf(__instance) is { } sidebar && VanillaUiHost.Current?.Api is { } capi
                && sidebar.CoversPointer(capi.Input.MouseX, capi.Input.MouseY)
                && __instance.Composers["single"]?.GetElement("hoverText") is GuiElementHoverText hover)
            {
                hover.SetVisible(false);
                hover.SetAutoDisplay(false);
            }
        }
        catch (Exception ex)
        {
            LogFailure(ex);
        }
    }

    public static void OpenedPostfix(GuiDialogWorldMap __instance)
    {
        try
        {
            SidebarOf(__instance)?.MoveExtrasAfterMainComposer();
        }
        catch (Exception ex)
        {
            LogFailure(ex);
        }
    }

    public static void RenderPostfix(GuiDialogWorldMap __instance)
    {
        try
        {
            if (SidebarOf(__instance) is { } sidebar && __instance.Composers["single"] is { } single)
            {
                // GuiDialog.OnRenderGUI keeps the LAST composer's cursor; prefer the main composer's (sidebar rows, menu icon).
                __instance.MouseOverCursor = single.MouseOverCursor ?? sidebar.ExtrasCursor ?? __instance.MouseOverCursor;
            }
        }
        catch (Exception ex)
        {
            LogFailure(ex);
        }
    }

    internal static void LogFailure(Exception ex)
    {
        if (loggedFailure)
        {
            return;
        }
        loggedFailure = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] The world map layer sidebar failed; that part stays vanilla: {0}", ex);
    }

    public static void Reset()
    {
        loggedFailure = false;
        baseMouseUp = null;
    }
}

/// <summary>
/// Moves the prospecting ore filter into the world map: PREFIX on <c>OreMapLayer.ComposeDialogExtras</c> (exact type
/// only, and only when the map has a themed <see cref="UixMapLayerSidebar"/>) builds a BetterUIX composer under vanilla's
/// key <c>"worldmap-layer-prospecting"</c> — so vanilla's <c>updateMaplayerExtrasState</c> still enables / disables it with
/// the Prospecting tab — holding one <see cref="UixSelect"/> with vanilla's entries (<see cref="UixOreFilterOptions"/>). The
/// sidebar positions it under its layer rows and draws its section background. Picking an entry calls vanilla's private
/// <c>onSelectionChanged(code, true)</c> (sets <c>filterByOreCode</c>, <c>RebuildMapComponents()</c>). Any failure → vanilla's
/// floating window (logged once). Other mods' <c>"worldmap-layer-*"</c> composers are left where vanilla / the mod puts them.
/// </summary>
internal static class WorldMapProspectingPatch
{
    public const string Name = "world map prospecting filter";

    /// <summary>Element key of the ore filter select inside the extras composer (also marks the composer as ours).</summary>
    public const string SelectKey = "betteruix-orefilter";

    private static readonly FieldInfo? FilterField = AccessTools.Field(typeof(OreMapLayer), "filterByOreCode");
    private static readonly MethodInfo? SelectionChangedMethod =
        AccessTools.Method(typeof(OreMapLayer), "onSelectionChanged", new[] { typeof(string), typeof(bool) });

    private static bool loggedFailure;

    public static MethodBase? Apply(Harmony harmony, ILogger logger)
    {
        MethodInfo? extras = AccessTools.DeclaredMethod(typeof(OreMapLayer), nameof(OreMapLayer.ComposeDialogExtras),
            new[] { typeof(GuiDialogWorldMap), typeof(GuiComposer) });
        if (extras is null || FilterField is null || SelectionChangedMethod is null)
        {
            logger.Warning("[BetterUIX] {0}: OreMapLayer.ComposeDialogExtras / filterByOreCode / onSelectionChanged not found; "
                + "keeping the vanilla prospecting window.", Name);
            return null;
        }
        VanillaUiHost.AddCompatTargets(UixCompatFeatures.ReplaceWorldMapFrame, UixTargetRole.Compose, extras);
        harmony.Patch(extras, prefix: VanillaCompat.LastPrefix(typeof(WorldMapProspectingPatch), nameof(Prefix)));
        return extras;
    }

    [HarmonyPriority(Priority.Last)]
    public static bool Prefix(OreMapLayer __instance, GuiDialogWorldMap __0, GuiComposer __1, bool __runOriginal)
    {
        if (!__runOriginal)
        {
            return false;
        }
        if (__instance is null || __instance.GetType() != typeof(OreMapLayer) || __0 is null
            || VanillaUiHost.ShouldYield(UixCompatFeatures.ReplaceWorldMapFrame)
            || UixRuntime.Current is not { } runtime || VanillaUiHost.Current is not { Config.ReplaceWorldMapFrame: true } host
            || __1?.GetElement(UixMapLayerSidebar.Key) is not UixMapLayerSidebar { IsThemed: true } sidebar)
        {
            return true;
        }
        try
        {
            Build(host.Api, runtime.Theme, __instance, __0, sidebar);
            return false;
        }
        catch (Exception ex)
        {
            LogFailure(ex);
            return true;
        }
    }

    private static void Build(ICoreClientAPI capi, UixTheme theme, OreMapLayer layer, GuiDialogWorldMap dialog, UixMapLayerSidebar sidebar)
    {
        string key = "worldmap-layer-" + layer.LayerGroupCode;
        UixOreFilterOptions options = UixOreFilterOptions.Build(
            layer.ownPropickReadings.Select(r => r?.OreReadings?.Keys.AsEnumerable()),
            code => Lang.Get("ore-" + code),
            Lang.Get("worldmap-ores-everything"),
            FilterField!.GetValue(layer) as string);

        string title = Lang.Get("maplayer-prospecting");
        double titleHeight = UixMapLayerSidebar.MeasureSectionTitle(title, theme);
        double controlHeight = UixFormMetrics.Input(UixInputSize.Md, theme).Height;
        double width = sidebar.PanelWidth;
        double height = UixMapSidebarLayout.ExtrasHeight(titleHeight, controlHeight);
        (double x, double y) = sidebar.ExtrasOrigin();

        var selectBounds = ElementBounds.Fixed(UixMapSidebarLayout.Padding, UixMapSidebarLayout.ExtrasControlTop(titleHeight),
            Math.Max(1, width - 2 * UixMapSidebarLayout.Padding), controlHeight);
        GuiComposer composer = capi.Gui.CreateCompo(key, ElementBounds.Fixed(x, y, width, height))
            .AddUixSelect(selectBounds, options.Labels.Select(l => new UixSelectOption(l)).ToArray(), options.SelectedIndex,
                index => OnPicked(layer, options, index), key: SelectKey);
        UixSelect select = composer.GetUixSelect(SelectKey);
        select.ZDepth = UixMapLayerSidebar.ExtrasZ;
        composer.Compose(focusFirstElement: false);

        // Same key as vanilla (updateMaplayerExtrasState toggles it). Re-adding puts it after the main composer. The
        // previous composer of that name was already disposed by CreateCompo (the composer manager replaces by name).
        if (dialog.Composers.ContainsKey(key))
        {
            dialog.Composers.Remove(key);
        }
        dialog.Composers[key] = composer;
        composer.Enabled = false;
        sidebar.AttachExtras(dialog, key, composer, select, title, height);
    }

    /// <summary>Vanilla's dropdown callback with the picked entry's code (null = everything).</summary>
    private static void OnPicked(OreMapLayer layer, UixOreFilterOptions options, int index)
    {
        if (index < 0 || index >= options.Codes.Count)
        {
            return;
        }
        try
        {
            SelectionChangedMethod!.Invoke(layer, new object?[] { options.Codes[index], true });
        }
        catch (Exception ex)
        {
            LogFailure(ex);
        }
    }

    private static void LogFailure(Exception ex)
    {
        if (loggedFailure)
        {
            return;
        }
        loggedFailure = true;
        VanillaUiHost.Current?.Logger.Error("[BetterUIX] The in-map prospecting filter failed; using the vanilla window: {0}", ex);
    }

    public static void Reset() => loggedFailure = false;
}

/// <summary>
/// The BetterUIX map layer sidebar: a <see cref="GuiElementVerticalTabs"/> subclass (vanilla tabs, handler and key, so
/// mods using <c>GetVerticalTab("verticalTabs")</c> keep working) drawn as a compact translucent panel at the map's top-left:
/// a header ("Map layers" + collapse chevron; collapsing to the header is remembered for the session) and one check row
/// per tab in vanilla order. Clicking a row runs vanilla's <see cref="GuiElementVerticalTabs.SetValue(int)"/> (sound, toggle,
/// vanilla <c>OnTabClicked</c>). Presses, releases and the wheel over the panel never reach the map.
/// <para>
/// Extras (<see cref="AttachExtras"/>, the prospecting filter): shown under the rows while vanilla enables their composer
/// (Prospecting tab active) and the panel is expanded; the sidebar draws the section (divider, title, background), keeps
/// the extras composer positioned under the rows every frame (also while the dialog is dragged) and forwards presses /
/// wheel / keys over the section (and over its open popup) to that composer, which comes after the main composer in the
/// dialog (see <see cref="MoveExtrasAfterMainComposer"/>).
/// </para>
/// No runtime at compose or any rendering failure → vanilla's tab drawing and hit-testing inside the same bounds.
/// <para>
/// Rows (the header and the layers): the registered <c>map.sidebar.row</c> class (<see cref="UixMapSidebarStyles"/>).
/// Check boxes (audit ST-04): the registered <c>checkbox</c> / <c>checkbox.checked</c> classes with their hover and pressed states.
/// Keyboard (ST-04 / ST-02, STYLE-GUIDE 10.2): a Tab stop; while it has keyboard focus, Tab / Shift+Tab step through the header and the
/// rows (<see cref="UixMapSidebarLayout.NextFocus"/>; past either end the composer's Tab moves on) and Enter toggles the focused row
/// (the header collapses / expands). Space (vanilla: centre the map on the player) and the arrow keys (map panning) stay the map's.
/// The focused stop shows the inset focus ring (<see cref="UixFocusRing.Inset"/>, App. A D23).
/// </para>
/// </summary>
internal sealed class UixMapLayerSidebar : GuiElementVerticalTabs, IUixFocusRingOwner
{
    public const string Key = "verticalTabs";

    /// <summary>Above the map's markers (vanilla map components draw at z 60).</summary>
    private const float PanelZ = 80f;

    /// <summary>The extras composer's controls draw above the panel.</summary>
    public const float ExtrasZ = 90f;

    private const string HeaderLangKey = "betteruix:maplayers-title";
    private const string HeaderFallback = "Map layers";

    /// <summary>Collapsed state, kept for the session (the map recomposes on every open).</summary>
    private static bool collapsed;

    private readonly UixTextTexture headerText;
    private readonly UixTextTexture extrasTitleText;
    private readonly UixTextTexture[] rowTexts;
    private readonly UixIconTexture checkIcon;
    private readonly UixIconTexture chevronUp;
    private readonly UixIconTexture chevronDown;
    private readonly AnimatedValue<float>[] rowHover;
    private readonly AnimatedValue<float> headerHover = AnimatedValue.Float(0f);
    private readonly string headerTitle;
    private readonly AnimatedValue<float>[] rowPress;
    private UixTheme? texturesTheme;
    private float texturesScale;
    private bool themed;
    private bool composedOnce;
    private int pressedHit = UixMapSidebarLayout.NoHit;
    private int focusStop = UixMapSidebarLayout.NoHit;
    private bool focusVisible;

    private GuiDialog? extrasDialog;
    private string? extrasKey;
    private GuiComposer? extras;
    private UixPopupElement? extrasControl;
    private string extrasTitle = "";
    private double extrasHeight;

    public UixMapLayerSidebar(ICoreClientAPI capi, GuiTab[] tabs, ElementBounds bounds, Action<int, GuiTab> onTabClicked)
        : base(capi, tabs, CairoFont.WhiteDetailText().WithFontSize(17f),
            CairoFont.WhiteDetailText().WithFontSize(17f).WithColor(GuiStyle.ActiveButtonTextColor), bounds, onTabClicked)
    {
        ToggleTabs = true;
        headerTitle = Lang.GetIfExists(HeaderLangKey) ?? HeaderFallback;
        headerText = new UixTextTexture(capi);
        extrasTitleText = new UixTextTexture(capi);
        rowTexts = tabs.Select(_ => new UixTextTexture(capi)).ToArray();
        rowHover = tabs.Select(_ => AnimatedValue.Float(0f)).ToArray();
        rowPress = tabs.Select(_ => AnimatedValue.Float(0f)).ToArray();
        checkIcon = new UixIconTexture(capi);
        chevronUp = new UixIconTexture(capi);
        chevronDown = new UixIconTexture(capi);
    }

    /// <summary>While themed the sidebar draws its own inset ring: vanilla's focus overlay is hidden (<see cref="IUixFocusRingOwner"/>).</summary>
    public bool DrawsOwnFocusRing => themed;

    /// <summary>Whether the BetterUIX look (and hit-testing) is active.</summary>
    public bool IsThemed => themed;

    /// <summary>Panel width, unscaled (set before the bounds are calculated).</summary>
    public double PanelWidth => Bounds.fixedWidth;

    /// <summary>Drawn after the map (its translucent panel blends over the map).</summary>
    public override double DrawOrder => 1;

    /// <summary>
    /// A keyboard stop while themed (ST-04; the keys are this element's own, never vanilla's Up / Down tab switching). True before the
    /// first compose too, so the composer assigns a tab index when the element is added (it reads this once, at add time).
    /// </summary>
    public override bool Focusable => !composedOnce || themed;

    public override string MouseOverCursor
    {
        get
        {
            if (!themed)
            {
                return base.MouseOverCursor;
            }
            int hit = HitTest(api.Input.MouseX, api.Input.MouseY);
            return hit != UixMapSidebarLayout.NoHit ? "linkselect" : null!;
        }
    }

    /// <summary>The extras composer's cursor when it is shown (for the dialog's cursor fix-up).</summary>
    public string? ExtrasCursor => ExtrasShown ? extras!.MouseOverCursor : null;

    private static float UnitScale => UixPixel.SafeScale(RuntimeEnv.GUIScale);

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    internal static CairoFont LabelFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    internal static CairoFont SectionFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight);

    /// <summary>Unscaled height of an extras section title in the section font.</summary>
    public static double MeasureSectionTitle(string text, UixTheme theme)
        => UixTextTexture.Measure(text, SectionFont(theme)).Height / (double)UnitScale;

    private bool ExtrasShown
        => themed && !collapsed && extras is { Enabled: true } && extrasDialog is not null && extrasKey is not null
            && ReferenceEquals(extrasDialog.Composers[extrasKey], extras);

    /// <summary>Attaches a layer's extras composer (built by <see cref="WorldMapProspectingPatch"/>).</summary>
    public void AttachExtras(GuiDialog dialog, string key, GuiComposer composer, UixPopupElement control, string title, double height)
    {
        extrasDialog = dialog;
        extrasKey = key;
        extras = composer;
        extrasControl = control;
        extrasTitle = title ?? "";
        extrasHeight = height;
        texturesTheme = null;
    }

    /// <summary>Unscaled screen position of the extras section (under the expanded rows).</summary>
    public (double X, double Y) ExtrasOrigin()
        => (Bounds.absX / UnitScale, Bounds.absY / UnitScale + UixMapSidebarLayout.RowsHeight(tabs.Length, false));

    /// <summary>Whether the dialog lists the extras composer after its main composer (<c>"single"</c>), i.e. delivers input to it later.</summary>
    private bool ExtrasAfterMain()
    {
        if (extrasDialog is null || extrasKey is null)
        {
            return false;
        }
        bool seenMain = false;
        foreach (KeyValuePair<string, GuiComposer> entry in extrasDialog.Composers)
        {
            if (entry.Key == "single")
            {
                seenMain = true;
            }
            else if (entry.Key == extrasKey)
            {
                return seenMain;
            }
        }
        return false;
    }

    /// <summary>Re-inserts the extras composer at the end of the dialog's composers (after <c>"single"</c>).</summary>
    public void MoveExtrasAfterMainComposer()
    {
        if (extrasDialog is null || extrasKey is null || extras is null || !ReferenceEquals(extrasDialog.Composers[extrasKey], extras))
        {
            return;
        }
        extrasDialog.Composers.Remove(extrasKey);
        extrasDialog.Composers[extrasKey] = extras;
    }

    /// <summary>Whether the pointer is over the panel, its extras section, the extras' open popup or any other open BetterUIX popup.</summary>
    public bool CoversPointer(int x, int y) => themed && (IsPositionInside(x, y) || UixPopups.IsBlocked(this, x, y));

    // ---------- Layout ----------

    public override void BeforeCalcBounds()
    {
        base.BeforeCalcBounds();
        UixTheme theme = CurrentTheme;
        float scale = UnitScale;
        CairoFont labelFont = LabelFont(theme);
        double widest = 0;
        foreach (GuiTab tab in tabs)
        {
            widest = Math.Max(widest, UixTextTexture.Measure(tab.Name ?? "", labelFont).Width / (double)scale);
        }
        double header = UixTextTexture.Measure(headerTitle, SectionFont(theme)).Width / (double)scale;
        Bounds.fixedWidth = UixMapSidebarLayout.Width(widest, header);
        Bounds.fixedHeight = UixMapSidebarLayout.RowsHeight(tabs.Length, false);
    }

    private UixRect RowsRect()
        => new((float)Bounds.absX, (float)Bounds.absY, (float)Bounds.OuterWidth,
            (float)(UixMapSidebarLayout.RowsHeight(tabs.Length, collapsed) * UnitScale));

    private UixRect ExtrasRect()
        => new((float)Bounds.absX, (float)(Bounds.absY + UixMapSidebarLayout.RowsHeight(tabs.Length, false) * UnitScale),
            (float)Bounds.OuterWidth, (float)(extrasHeight * UnitScale));

    private static bool Contains(UixRect r, int x, int y) => x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;

    private bool ExtrasPopupContains(int x, int y) => ExtrasShown && extrasControl is { IsPopupOpen: true } c && c.PopupContains(x, y);

    /// <summary>Header / row / none under an absolute point (rows part only).</summary>
    private int HitTest(int x, int y)
    {
        if (UixPopups.IsBlocked(this, x, y))
        {
            return UixMapSidebarLayout.NoHit;
        }
        float scale = UnitScale;
        return UixMapSidebarLayout.HitTest((x - Bounds.absX) / scale, (y - Bounds.absY) / scale, Bounds.OuterWidth / scale,
            tabs.Length, collapsed);
    }

    public override bool IsPositionInside(int posX, int posY)
    {
        if (!themed)
        {
            return base.IsPositionInside(posX, posY);
        }
        return Contains(RowsRect(), posX, posY)
            || (ExtrasShown && Contains(ExtrasRect(), posX, posY))
            || ExtrasPopupContains(posX, posY);
    }

    // ---------- Input ----------

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        if (!themed)
        {
            base.OnMouseDown(capi, args);
            return;
        }
        int x = args.X;
        int y = args.Y;
        if (ExtrasShown && extras is { } section)
        {
            bool inSection = Contains(ExtrasRect(), x, y);
            bool popupOpen = extrasControl is { IsPopupOpen: true };
            if (inSection || popupOpen)
            {
                bool inPopup = ExtrasPopupContains(x, y);
                // An open popup sees every press (a press outside closes it and is passed on). Only forwarded when the
                // dialog delivers to the extras composer after this one (else it already had the press).
                if (ExtrasAfterMain())
                {
                    section.OnMouseDown(args);
                }
                if (inSection || inPopup)
                {
                    args.Handled = true;
                    return;
                }
            }
        }
        if (args.Handled || !Contains(RowsRect(), x, y) || UixPopups.IsBlocked(this, x, y))
        {
            return;
        }
        // The whole panel swallows presses (the map must not start dragging under it).
        args.Handled = true;
        if (args.Button != EnumMouseButton.Left)
        {
            return;
        }
        int hit = HitTest(x, y);
        if (hit == UixMapSidebarLayout.HeaderHit)
        {
            collapsed = !collapsed;
            api.Gui.PlaySound("menubutton_press");
        }
        else if (hit >= 0 && hit < tabs.Length)
        {
            // Vanilla path: sound, toggle tab.Active, OnTabClicked (MapLayer.Active + updateMaplayerExtrasState).
            SetValue(hit);
        }
        pressedHit = hit; // the pressed look while the button is held (ST-01 / ST-04)
        focusVisible = false;
    }

    /// <summary>
    /// Focus from the keyboard shows the ring; focus from a press or from the dialog's compose (first focusable element) does not:
    /// keyboard focus is recognised by the Tab key being down when it arrives.
    /// </summary>
    public override void OnFocusGained()
    {
        base.OnFocusGained();
        bool tab = api.Input.KeyboardKeyStateRaw[(int)GlKeys.Tab];
        focusVisible = themed && tab;
        if (focusVisible)
        {
            bool shift = api.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftLeft] || api.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftRight];
            focusStop = UixMapSidebarLayout.NextFocus(UixMapSidebarLayout.NoHit, tabs.Length, collapsed, shift);
        }
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        focusVisible = false;
        focusStop = UixMapSidebarLayout.NoHit;
    }

    /// <summary>Tab / Shift+Tab step through the stops, Enter activates one (only with keyboard focus; see the class remarks).</summary>
    private bool HandleKey(KeyEvent args)
    {
        if (!themed || !HasFocus || !focusVisible || args.Handled)
        {
            return false;
        }
        if (args.KeyCode == (int)GlKeys.Tab)
        {
            int next = UixMapSidebarLayout.NextFocus(focusStop, tabs.Length, collapsed, args.ShiftPressed);
            if (next == UixMapSidebarLayout.NoHit)
            {
                return false; // leave: the composer focuses the next / previous element
            }
            focusStop = next;
            return true;
        }
        if (args.KeyCode == (int)GlKeys.Enter || args.KeyCode == (int)GlKeys.KeypadEnter)
        {
            if (focusStop == UixMapSidebarLayout.HeaderHit)
            {
                collapsed = !collapsed;
                api.Gui.PlaySound("menubutton_press");
            }
            else if (focusStop >= 0 && focusStop < tabs.Length && !collapsed)
            {
                SetValue(focusStop);
            }
            return true;
        }
        return false;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (!themed)
        {
            base.OnMouseDownOnElement(capi, args);
        }
    }

    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        if (!themed)
        {
            base.OnMouseWheel(capi, args);
            return;
        }
        int x = capi.Input.MouseX;
        int y = capi.Input.MouseY;
        if (ExtrasShown && extras is { } section && (Contains(ExtrasRect(), x, y) || ExtrasPopupContains(x, y)))
        {
            if (ExtrasAfterMain())
            {
                section.OnMouseWheel(args);
            }
            args.SetHandled(true);
            return;
        }
        if (Contains(RowsRect(), x, y) && !UixPopups.IsBlocked(this, x, y))
        {
            args.SetHandled(true);
        }
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        // The map consumes arrow keys before the (later) extras composer: forward while its popup is open.
        if (themed && ExtrasShown && extrasControl is { IsPopupOpen: true } && extras is { } section && ExtrasAfterMain())
        {
            section.OnKeyDown(args, true);
            return;
        }
        if (!themed)
        {
            base.OnKeyDown(capi, args);
            return;
        }
        if (HandleKey(args))
        {
            args.Handled = true;
        }
    }

    // ---------- Compose / render ----------

    public override void ComposeTextElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Vanilla textures first: the fallback look if the themed drawing fails later.
        base.ComposeTextElements(ctxStatic, surfaceStatic);
        composedOnce = true;
        themed = false;
        if (UixRuntime.Current is not { } runtime)
        {
            return;
        }
        try
        {
            GenerateTextures(runtime.Theme);
            themed = true;
        }
        catch (Exception ex)
        {
            WorldMapSidebarPatch.LogFailure(ex);
        }
    }

    private void GenerateTextures(UixTheme theme)
    {
        CairoFont labelFont = LabelFont(theme);
        CairoFont sectionFont = SectionFont(theme);
        headerText.Generate(headerTitle, sectionFont);
        for (int i = 0; i < rowTexts.Length && i < tabs.Length; i++)
        {
            rowTexts[i].Generate(tabs[i].Name ?? "", labelFont);
        }
        extrasTitleText.Generate(extrasTitle, sectionFont);
        checkIcon.Generate(UixIcon.Check, (float)UixMapSidebarLayout.CheckSize - 2f, strokeWidth: 2.0);
        chevronUp.Generate(UixIcon.ChevronUp, (float)UixMapSidebarLayout.ChevronSize);
        chevronDown.Generate(UixIcon.ChevronDown, (float)UixMapSidebarLayout.ChevronSize);
        texturesTheme = theme;
        texturesScale = UnitScale;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (themed && UixRuntime.Current is { } runtime)
        {
            try
            {
                RenderThemed(runtime, deltaTime);
                return;
            }
            catch (Exception ex)
            {
                WorldMapSidebarPatch.LogFailure(ex);
                themed = false;
                if (extrasControl is not null)
                {
                    extrasControl.Visible = true;
                }
            }
        }
        base.RenderInteractiveElements(deltaTime);
    }

    private void RenderThemed(UixRuntime runtime, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        float scale = UnitScale;
        if (!ReferenceEquals(theme, texturesTheme) || scale != texturesScale)
        {
            GenerateTextures(theme);
        }
        SyncExtras(scale);

        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
        float fast = motion.Seconds(UixDuration.Fast);
        float x0 = (float)Bounds.renderX;
        float y0 = (float)Bounds.renderY;
        float width = (float)Bounds.OuterWidth;
        float pad = (float)UixMapSidebarLayout.Padding * scale;
        bool showExtras = ExtrasShown;
        float rowsHeight = (float)(UixMapSidebarLayout.RowsHeight(tabs.Length, collapsed) * scale);
        float height = rowsHeight + (showExtras ? (float)(extrasHeight * scale) : 0f);

        UixVisual panel = UixSelectionStyles.RaisedSurface(theme, theme.Radii.Md, 2f);
        panel = panel with { Opacity = panel.Opacity * UixMapSidebarLayout.PanelOpacity };
        runtime.Shapes.Draw(panel.ToShapeStyle(new UixRect(x0, y0, width, height), theme, scale), PanelZ);

        int hit = HitTest(api.Input.MouseX, api.Input.MouseY);
        UixStateStyles rowStyles = UixStyleRegistry.Resolve(UixMapSidebarStyles.RowClass, theme);

        // Header: title and collapse chevron.
        float headerTop = y0 + pad;
        float headerHeight = (float)UixMapSidebarLayout.HeaderHeight * scale;
        headerHover.AnimateTo(hit == UixMapSidebarLayout.HeaderHit ? 1f : 0f, fast, easing);
        headerHover.Update(deltaTime);
        UixVisual headerLook = UixMapSidebarStyles.Blend(rowStyles, c.Text, on: false, headerHover.Value, pressed: 0f);
        UixColor headerColor = headerLook.TextColor.MultiplyAlpha(headerLook.Opacity);
        runtime.Shapes.Draw(headerLook.ToShapeStyle(new UixRect(x0 + pad * 0.5f, headerTop, width - pad, headerHeight), theme, scale), PanelZ);
        headerText.Render(x0 + pad, headerTop + (headerHeight - headerText.Height) * 0.5f, headerColor, PanelZ);
        (collapsed ? chevronDown : chevronUp).RenderCentered(x0 + width - pad - (float)UixMapSidebarLayout.ChevronSize * scale * 0.5f,
            headerTop + headerHeight * 0.5f, headerColor, PanelZ);

        bool keyboardFocus = HasFocus && focusVisible;
        if (keyboardFocus && focusStop == UixMapSidebarLayout.HeaderHit)
        {
            DrawFocusRing(runtime, new UixRect(x0 + pad * 0.5f, headerTop, width - pad, headerHeight), theme, scale);
        }

        if (!UixSafeApi.IsLeftMouseDown(api))
        {
            pressedHit = UixMapSidebarLayout.NoHit;
        }
        if (!collapsed)
        {
            float rowHeight = (float)UixMapSidebarLayout.RowHeight * scale;
            float box = (float)UixMapSidebarLayout.CheckSize * scale;
            UixStateStyles unchecked_ = UixStyleRegistry.Resolve(UixFormStyles.CheckboxClass, theme);
            UixStateStyles checkedStyles = UixStyleRegistry.Resolve(UixFormStyles.CheckboxCheckedClass, theme);
            for (int i = 0; i < tabs.Length; i++)
            {
                float top = y0 + (float)UixMapSidebarLayout.RowTop(i) * scale;
                rowHover[i].AnimateTo(hit == i ? 1f : 0f, fast, easing);
                rowHover[i].Update(deltaTime);
                rowPress[i].AnimateTo(UixItemStates.PressTarget(i, pressedHit, hit), fast, easing);
                rowPress[i].Update(deltaTime);
                var rowRect = new UixRect(x0 + pad * 0.5f, top, width - pad, rowHeight);
                bool active = tabs[i].Active;
                UixVisual look = UixMapSidebarStyles.Blend(rowStyles, c.Text, active, rowHover[i].Value, rowPress[i].Value);
                runtime.Shapes.Draw(look.ToShapeStyle(rowRect, theme, scale), PanelZ);
                if (keyboardFocus && focusStop == i)
                {
                    DrawFocusRing(runtime, rowRect, theme, scale);
                }

                // ST-04: the registered checkbox classes (well + control border unchecked, primary checked), hover and pressed states.
                float cy = top + rowHeight * 0.5f;
                var boxRect = new UixRect(x0 + pad, cy - box * 0.5f, box, box);
                UixVisual boxVisual = UixItemStates.Blend(active ? checkedStyles : unchecked_, rowHover[i].Value, rowPress[i].Value);
                runtime.Shapes.Draw(boxVisual.ToShapeStyle(boxRect, theme, scale), PanelZ);
                if (active)
                {
                    UixRect mark = boxVisual.Translate(boxRect, scale);
                    checkIcon.RenderCentered(mark.CenterX, mark.CenterY, c.OnPrimary.MultiplyAlpha(Math.Clamp(boxVisual.Opacity, 0f, 1f)), PanelZ);
                }
                UixTextTexture label = rowTexts[i];
                label.Render(boxRect.Right + (float)UixMapSidebarLayout.LabelGap * scale, cy - label.Height * 0.5f,
                    look.TextColor.MultiplyAlpha(look.Opacity), PanelZ);
            }
        }

        if (showExtras)
        {
            float top = y0 + (float)(UixMapSidebarLayout.RowsHeight(tabs.Length, false) * scale);
            float line = UixPixel.Line(1f, scale);
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(x0 + pad, top, width - 2f * pad, line), UixFeedbackStyles.DividerColor(theme), 0f), PanelZ);
            extrasTitleText.Render(x0 + pad, top + (float)UixMapSidebarLayout.SectionGap * scale, c.TextMuted, PanelZ);
        }
    }

    /// <summary>The inset keyboard focus ring (D23) inside a header / row wash rect.</summary>
    private static void DrawFocusRing(UixRuntime runtime, UixRect rect, UixTheme theme, float scale)
        => runtime.Shapes.Draw(UixFocusRing.Inset(rect, theme.Radii.Sm, theme.Colors.FocusRing, scale, 1f), PanelZ);

    /// <summary>Keeps the extras composer under the rows (dialog drag, first-frame clamp) and hides it while collapsed.</summary>
    private void SyncExtras(float scale)
    {
        if (extras is null)
        {
            return;
        }
        if (extrasControl is not null)
        {
            extrasControl.Visible = !collapsed;
        }
        (double x, double y) = ExtrasOrigin();
        ElementBounds bounds = extras.Bounds;
        if (Math.Abs(bounds.fixedX - x) > 0.01 || Math.Abs(bounds.fixedY - y) > 0.01)
        {
            bounds.fixedX = x;
            bounds.fixedY = y;
            bounds.CalcWorldBounds();
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        headerText.Dispose();
        extrasTitleText.Dispose();
        foreach (UixTextTexture text in rowTexts)
        {
            text.Dispose();
        }
        checkIcon.Dispose();
        chevronUp.Dispose();
        chevronDown.Dispose();
    }
}
