using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Finds the extra HUD status bars (TODO-0469) so they are treated like the built-in vitals bars of vanilla <see cref="HudStatbar"/>:
/// every <see cref="GuiElementStatbar"/> (or subclass) in a composer of an open <see cref="HudElement"/> other than <see cref="HudStatbar"/>
/// and <see cref="HudHotbar"/> (exact types), lying in the hotbar band of the lower screen half
/// (<see cref="UixHudPlacement.IsStatusBarCandidate"/>) - another mod's bar (first case: HydrateOrDiedrate 2.5.11 / 2.5.12's
/// <c>HudElementThirstBar</c>, a plain vanilla stat bar 20 above its satiety bar) or a vanilla one. Detection is by type and position, never a
/// list of mods. Boss bars (top of the screen) and bars in ordinary dialogs (character window, machines) are not extra HUD bars.
/// <list type="bullet">
/// <item>Styling (<see cref="UixVanillaUiConfig.RestyleStatbars"/>, <see cref="LegacyStatbarPatch"/>): a bar with its own caller colour is
/// filled through its style class (<see cref="BarColor"/>, <see cref="UixExtraStatbarStyles"/>), default = that colour made opaque.</item>
/// <item>Cinematic HUD fade (<see cref="UixVanillaUiConfig.CinematicHudFade"/>, <see cref="CinematicHudFadePatch"/>): the HUDs holding them
/// (<see cref="IsVitalsHud"/>) fade and slide with the vitals, and their values wake the vitals (<see cref="UixExtraStatbars"/>). So does
/// every other HUD that draws an element of any type over the vitals bars (vanilla's or the extra ones; <see cref="UixVitalsOverlays"/>,
/// by geometry: e.g. HydrateOrDiedrate 2.5.12's <c>HudElementNutritionDeficitBar</c>, whose <c>GuiElementCustomStatbar</c> lays baked
/// segment ticks over the satiety bar and otherwise stayed visible while the vitals were faded). Such overlays are not styled generically;
/// their baked textures take no partial alpha, they vanish at alpha 0 with the rest of the group. HydrateOrDiedrate's deficit bar has its
/// own restyle (TODO-0471, <see cref="HydrateOrDiedrateDeficitStrip"/>): drawn as a strip of the satiety bar, its own drawing skipped.</item>
/// <item>Placement: the bars keep their owner's bounds like the built-in bars (never moved); the moved block info panel and held-item name
/// already stack above the highest bar of any HUD (<see cref="HudPlacementProbe"/>).</item>
/// </list>
/// The scan runs at most every <see cref="RefreshMs"/> ms, main thread only (render / Before stage). Any failure logs once and leaves the
/// previous result (nothing extra is treated when the first scan fails).
/// </summary>
internal static class HudExtraStatbars
{
    /// <summary>How long one scan is reused (bars appear when a mod's HUD composes, move on resize / GUI scale).</summary>
    public const long RefreshMs = 250;

    private static readonly FieldInfo? InteractiveElementsField = AccessTools.Field(typeof(GuiComposer), "interactiveElements");
    private static readonly FieldInfo? StaticElementsField = AccessTools.Field(typeof(GuiComposer), "staticElements");

    private static readonly AccessTools.FieldRef<GuiElementStatbar, float>? MinRef = FloatRef("minValue");
    private static readonly AccessTools.FieldRef<GuiElementStatbar, float>? MaxRef = FloatRef("maxValue");
    private static readonly AccessTools.FieldRef<GuiElementStatbar, float>? LineIntervalRef = FloatRef("lineInterval");
    private static readonly AccessTools.FieldRef<GuiElementStatbar, double[]>? ColorRef =
        AccessTools.Field(typeof(GuiElementStatbar), "color")?.FieldType == typeof(double[])
            ? AccessTools.FieldRefAccess<GuiElementStatbar, double[]>("color")
            : null;

    /// <summary>The extra bars of the last scan and the ones adopted by the showcase.</summary>
    private static readonly ConditionalWeakTable<GuiElementStatbar, Entry> ByBar = new();

    /// <summary>Owner mod id per HUD type (null value: unknown).</summary>
    private static readonly Dictionary<Type, string?> Owners = new();

    private static Entry[] bars = Array.Empty<Entry>();
    private static GuiDialog[] huds = Array.Empty<GuiDialog>();
    private static long lastMs = long.MinValue;
    private static bool loggedFailure;

    /// <summary>HUD types already logged as drawing over the vitals bars (one Notification per type and session).</summary>
    private static readonly HashSet<Type> LoggedOverlayHuds = new();

    /// <summary>One extra bar: the element, its HUD, its style class and the caller colour it was created with.</summary>
    internal sealed class Entry(GuiElementStatbar bar, GuiDialog? hud, string className, UixColor? own)
    {
        public GuiElementStatbar Bar { get; } = bar;
        public GuiDialog? Hud { get; } = hud;
        public string ClassName { get; } = className;
        public UixColor? Own { get; } = own;
    }

    /// <summary>The extra bars of the last scan (fresh array per scan; never mutated).</summary>
    public static IReadOnlyList<Entry> Bars => bars;

    /// <summary>Rescans the open HUDs when the last scan is <see cref="RefreshMs"/> old (or <paramref name="force"/>). Main thread only.</summary>
    public static void Refresh(ICoreClientAPI capi, bool force = false)
    {
        long now = capi.ElapsedMilliseconds;
        if (!force && lastMs != long.MinValue && now - lastMs >= 0 && now - lastMs < RefreshMs)
        {
            return;
        }
        lastMs = now;
        try
        {
            Scan(capi);
        }
        catch (Exception ex)
        {
            if (!loggedFailure)
            {
                loggedFailure = true;
                capi.Logger.Warning("[BetterUIX] Extra HUD stat bars: scanning the open HUDs failed; keeping the last result: {0}", ex.Message);
            }
        }
    }

    /// <summary>
    /// Whether <paramref name="dialog"/> belongs to the vitals group (last scan): it holds an extra bar or an element drawn over the vitals
    /// bars (<see cref="UixVitalsOverlays"/>). Reference comparison; cheap.
    /// </summary>
    public static bool IsVitalsHud(GuiDialog dialog)
    {
        GuiDialog[] current = huds;
        for (int i = 0; i < current.Length; i++)
        {
            if (ReferenceEquals(current[i], dialog))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The entry of <paramref name="bar"/> when it is an extra bar (last scan) or adopted.</summary>
    public static bool TryGet(GuiElementStatbar bar, out Entry entry)
    {
        if (ByBar.TryGetValue(bar, out Entry? found))
        {
            entry = found;
            return true;
        }
        entry = null!;
        return false;
    }

    /// <summary>
    /// The fill colour of an extra bar through its style class (<see cref="UixExtraStatbarStyles"/>): the class is registered with the
    /// bar's own colour as default when the registry does not hold it (first sight, or after a style reload dropped it); a style document
    /// that names it wins.
    /// </summary>
    public static UixColor BarColor(Entry entry, UixTheme theme)
    {
        if (!UixStyleRegistry.TryGet(entry.ClassName, out UixVariant variant))
        {
            UixColor? own = entry.Own;
            UixStyleRegistry.Register(entry.ClassName, t => UixExtraStatbarStyles.Defaults(t, own));
            if (!UixStyleRegistry.TryGet(entry.ClassName, out variant))
            {
                return UixExtraStatbarStyles.DefaultColor(theme, own);
            }
        }
        return UixExtraStatbarStyles.BarColor(variant.Resolve(theme));
    }

    /// <summary>The bar's (value, min, max, line interval); NaN parts when a private field is missing.</summary>
    public static (float Value, float Min, float Max, float LineInterval) Read(GuiElementStatbar bar)
        => (bar.GetValue(), MinRef is null ? 0f : MinRef(bar), MaxRef is null ? float.NaN : MaxRef(bar),
            LineIntervalRef is null ? 0f : LineIntervalRef(bar));

    /// <summary>
    /// Showcase: treats <paramref name="bar"/> (not in a HUD) as an extra bar with class <paramref name="className"/> for styling only (it is
    /// in no HUD, so the cinematic fade ignores it).
    /// </summary>
    public static void Adopt(GuiElementStatbar bar, string className)
        => ByBar.AddOrUpdate(bar, new Entry(bar, null, className, OwnColor(bar)));

    /// <summary>Forgets every result (session end).</summary>
    public static void Reset()
    {
        bars = Array.Empty<Entry>();
        huds = Array.Empty<GuiDialog>();
        ByBar.Clear();
        LoggedOverlayHuds.Clear();
        lock (Owners)
        {
            Owners.Clear();
        }
        lastMs = long.MinValue;
        loggedFailure = false;
    }

    private static void Scan(ICoreClientAPI capi)
    {
        if (InteractiveElementsField is null)
        {
            return;
        }
        float width = capi.Render.FrameWidth;
        float height = capi.Render.FrameHeight;
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        var found = new List<Entry>();
        var foundHuds = new List<GuiDialog>();
        // Every vitals bar (vanilla HudStatbar's bars and the extra bars) for the overlay pass, and the HUDs without an extra bar.
        var vitals = new List<UixRect>();
        var others = new List<GuiDialog>();
        foreach (GuiDialog dialog in UixSafeApi.OpenedGuis(capi))
        {
            if (dialog is not HudElement || dialog.Composers is null)
            {
                continue;
            }
            Type type = dialog.GetType();
            if (type == typeof(HudHotbar))
            {
                continue;
            }
            if (type == typeof(HudStatbar))
            {
                foreach (GuiElement element in Elements(dialog, staticToo: false))
                {
                    if (element is GuiElementStatbar && RectOf(element) is { } vanillaBar)
                    {
                        vitals.Add(vanillaBar);
                    }
                }
                continue;
            }
            bool any = false;
            foreach (KeyValuePair<string, GuiComposer> pair in dialog.Composers)
            {
                if (pair.Value is not { } composer || InteractiveElementsField.GetValue(composer) is not Dictionary<string, GuiElement> elements)
                {
                    continue;
                }
                foreach (KeyValuePair<string, GuiElement> element in elements)
                {
                    if (element.Value is not GuiElementStatbar bar || RectOf(bar) is not { } rect
                        || !UixHudPlacement.IsStatusBarCandidate(rect, width / 2f, height, scale))
                    {
                        continue;
                    }
                    Entry entry = ByBar.TryGetValue(bar, out Entry? known) && ReferenceEquals(known.Hud, dialog)
                        ? known
                        : new Entry(bar, dialog, UixExtraStatbarStyles.ClassName(OwnerOf(capi, type), element.Key), OwnColor(bar));
                    ByBar.AddOrUpdate(bar, entry);
                    found.Add(entry);
                    vitals.Add(rect);
                    any = true;
                }
            }
            if (any)
            {
                foundHuds.Add(dialog);
            }
            else
            {
                others.Add(dialog);
            }
        }
        // Overlays: a HUD drawing any element (interactive or static, any type) over the vitals bars joins the vitals group too (e.g.
        // HydrateOrDiedrate's nutrition-deficit ticks over the satiety bar, a GuiElementCustomStatbar that is no GuiElementStatbar).
        if (vitals.Count > 0)
        {
            foreach (GuiDialog dialog in others)
            {
                foreach (GuiElement element in Elements(dialog, staticToo: true))
                {
                    if (RectOf(element) is { } rect && UixVitalsOverlays.IsOverlay(rect, vitals, scale))
                    {
                        foundHuds.Add(dialog);
                        LogOverlay(capi, dialog, element);
                        break;
                    }
                }
            }
        }
        // Bars that left the band (or whose HUD closed) are no longer extra: drop their entries (adopted showcase bars have no HUD).
        foreach (Entry old in bars)
        {
            if (!found.Contains(old))
            {
                ByBar.Remove(old.Bar);
            }
        }
        bars = found.ToArray();
        huds = foundHuds.ToArray();
    }

    /// <summary>The interactive (with <paramref name="staticToo"/> also the static) elements of every composer of <paramref name="dialog"/>.</summary>
    private static IEnumerable<GuiElement> Elements(GuiDialog dialog, bool staticToo)
    {
        foreach (KeyValuePair<string, GuiComposer> pair in dialog.Composers)
        {
            if (pair.Value is not { } composer)
            {
                continue;
            }
            if (InteractiveElementsField?.GetValue(composer) is Dictionary<string, GuiElement> interactive)
            {
                foreach (GuiElement element in interactive.Values)
                {
                    yield return element;
                }
            }
            if (staticToo && StaticElementsField?.GetValue(composer) is Dictionary<string, GuiElement> statics)
            {
                foreach (GuiElement element in statics.Values)
                {
                    yield return element;
                }
            }
        }
    }

    /// <summary>The element's render rectangle (render pixels), or null without bounds.</summary>
    private static UixRect? RectOf(GuiElement? element)
        => element?.Bounds is { } b ? new UixRect((float)b.renderX, (float)b.renderY, (float)b.OuterWidth, (float)b.OuterHeight) : null;

    /// <summary>One Notification per HUD type and session when it joins the vitals group as an overlay (in-game verification aid).</summary>
    private static void LogOverlay(ICoreClientAPI capi, GuiDialog dialog, GuiElement element)
    {
        Type type = dialog.GetType();
        if (!LoggedOverlayHuds.Add(type))
        {
            return;
        }
        capi.Logger.Notification("[BetterUIX] Extra HUD stat bars: {0} ({1}) draws a {2} over the vitals bars; it fades and slides with them.",
            type.FullName ?? type.Name, OwnerOf(capi, type) ?? UixExtraStatbarStyles.UnknownOwner, element.GetType().Name);
    }

    private static UixColor? OwnColor(GuiElementStatbar bar)
        => ColorRef?.Invoke(bar) is { Length: >= 3 } rgba ? UixHudPanelStyles.FromDoubles(rgba) : null;

    /// <summary>The id of the loaded mod one of whose mod systems lives in <paramref name="type"/>'s assembly; cached per type.</summary>
    private static string? OwnerOf(ICoreClientAPI capi, Type type)
    {
        lock (Owners)
        {
            if (Owners.TryGetValue(type, out string? cached))
            {
                return cached;
            }
        }
        string? id = null;
        try
        {
            Assembly assembly = type.Assembly;
            id = capi.ModLoader.Mods.FirstOrDefault(m => m.Systems.Any(s => s.GetType().Assembly == assembly))?.Info?.ModID;
        }
        catch (Exception)
        {
            // Unknown owner: the class uses UixExtraStatbarStyles.UnknownOwner.
        }
        lock (Owners)
        {
            Owners[type] = id;
        }
        return id;
    }

    private static AccessTools.FieldRef<GuiElementStatbar, float>? FloatRef(string name)
        => AccessTools.Field(typeof(GuiElementStatbar), name)?.FieldType == typeof(float)
            ? AccessTools.FieldRefAccess<GuiElementStatbar, float>(name)
            : null;
}
