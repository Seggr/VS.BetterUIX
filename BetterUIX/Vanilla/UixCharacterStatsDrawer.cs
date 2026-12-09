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
/// name <c>"playerstats"</c> with every element key and element type vanilla's update code reads back (<c>GetStatbar</c> on the
/// five nutrition bars → <see cref="UixStatbar"/>; <c>GetDynamicText</c> on health, satiety, walkspeed, healeffectiveness,
/// hungerrate, rangedweaponacc, rangedweaponchargespeed; <c>GetRichtext("bodytemp")</c>), so vanilla's watched-attribute
/// listeners keep updating it. Collapsed, there is no <c>"playerstats"</c> composer (vanilla's updates null-check it) and the
/// toggle tab sits on the character window (<see cref="UixCharacterWindow"/> asks <see cref="ShowsCollapsedToggle"/>).
/// <para>
/// Converted only for the exact vanilla type, when the character window was composed by BetterUIX, and when no other Harmony
/// owner patches <c>ComposeStatsGui</c>; any exception logs once, marks the drawer failed for the session and lets vanilla's
/// method run (its <c>CreateCompo</c> disposes anything created under the same name). The environment panel
/// (<c>ComposeEnvGui</c>) is handled separately (<see cref="CharacterEnvironmentPatch"/>: merged into the window, or vanilla).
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
    private static bool? foreignPatches;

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
        harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(CharacterStatsDrawerPatch), nameof(Prefix)));
        applied = true;
        return targetMethod;
    }

    /// <summary>Replaces <c>CharacterExtraDialogs.ComposeStatsGui</c> (see the class summary for the gates).</summary>
    public static bool Prefix(ModSystem __instance)
    {
        if (!Converts(__instance, out GuiDialogCharacter? dialog) || VanillaUiHost.Current is not { } host)
        {
            return true;
        }
        try
        {
            UixCharacterStatsDrawer.Compose(__instance, dialog!, host.Api);
            return false;
        }
        catch (Exception ex)
        {
            failed = true;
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
    /// Whether a Harmony owner other than <see cref="VanillaUiHost.HarmonyId"/> patches <c>ComposeStatsGui</c> (a mod adding its own
    /// stats lines: keep vanilla's window). Checked on first use and cached for the session; logged once.
    /// </summary>
    private static bool HasForeignPatches()
    {
        if (foreignPatches is { } known)
        {
            return known;
        }
        string? owner = targetMethod is not null && Harmony.GetPatchInfo(targetMethod) is { } info
            ? info.Owners.FirstOrDefault(o => !string.Equals(o, VanillaUiHost.HarmonyId, StringComparison.Ordinal))
            : null;
        foreignPatches = owner is not null;
        if (owner is not null)
        {
            VanillaUiHost.Current?.Logger.Notification(
                "[BetterUIX] {0}: Harmony owner '{1}' also patches CharacterExtraDialogs.ComposeStatsGui; keeping the vanilla stats window.", Name, owner);
        }
        return foreignPatches.Value;
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        extraType = null;
        targetMethod = null;
        applied = false;
        failed = false;
        loggedFailure = false;
        foreignPatches = null;
    }
}

/// <summary>
/// Builds the stats drawer composer (<see cref="CharacterStatsDrawerPatch"/>) at the geometry of
/// <see cref="UixCharacterStatsDrawerLayout"/>: a themed card flush with the character window's right edge (left edge, or clamped
/// inside the screen, when it does not fit there: <see cref="UixDrawerPlacement"/>) and as tall as it,
/// section headings and labels as <see cref="UixLabel"/>s, the nutrition bars as <see cref="UixStatbar"/>s and the values as
/// vanilla dynamic texts / the body temperature rich text in the theme font (vanilla keys), clipped and scrolled when they do
/// not fit, plus the collapse tab. Values are computed exactly like vanilla's compose; vanilla's own update methods keep them
/// current. A <see cref="StatsDrawerFollower"/> keeps the drawer glued to the window (and the tab on the drawer's side) when it
/// is dragged (Movable), moved or resized, or the screen / GUI scale changes. The expanded state is stored in <see cref="DialogSizeStore"/> under
/// <see cref="UixCharacterStatsDrawerLayout.StoreKey"/>.
/// </summary>
internal static class UixCharacterStatsDrawer
{
    public const string ComposerKey = "playerstats";
    public const string ToggleKey = "betteruix-stats-toggle";
    public const string ScrollbarKey = "betteruix-stats-scrollbar";
    private const string SurfaceKey = "betteruix-stats-surface";
    private const string FollowerKey = "betteruix-stats-follow";
    private const string ContentKey = "betteruix-stats-content";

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

    /// <summary>A row to compose: kind, label text, vanilla element key (values / bars), value text, rich text (bodytemp).</summary>
    private readonly record struct RowSpec(UixStatsDrawerRowKind Kind, string Label, string? Key = null, string? Value = null, bool Rich = false);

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
        var toggle = new UixDrawerToggle(capi, UixMachineDialogs.Bounds(UixCharacterStatsDrawerLayout.ToggleRect(windowWidth, windowHeight)),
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

    /// <summary>Composes the drawer (expanded) or removes it (collapsed); vanilla's <c>ComposeStatsGui</c> is skipped either way.</summary>
    public static void Compose(ModSystem extra, GuiDialogCharacter dialog, ICoreClientAPI capi)
    {
        if (!IsExpanded())
        {
            if (dialog.Composers[ComposerKey] is { } stale)
            {
                dialog.Composers.Remove(ComposerKey);
                stale.Dispose();
            }
            return;
        }

        GuiComposer window = dialog.Composers[UixCharacterWindow.ComposerKey]
            ?? throw new InvalidOperationException("The character window has no composer.");
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        ElementBounds wb = window.Bounds;
        List<RowSpec> specs = Rows(extra, capi);
        UixCharacterStatsDrawerGeometry g = UixCharacterStatsDrawerLayout.Compute((float)(wb.OuterHeight / scale), specs.Select(s => s.Kind).ToArray());
        UixDrawerPlacementResult placement = Place(capi, wb, g.Height * scale);
        UixRect at = UixFixedBounds.FromScreen(placement.Drawer, scale); // edges on whole device px (§9.4, PX-08)
        float x = at.X;
        float y = at.Y;

        UixTheme theme = UixMachineDialogs.Theme();
        CairoFont valueFont = UixMachineDialogs.BodyFont(theme, (float)GuiStyle.DetailFontSize, theme.Colors.Text);
        float lineHeight = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        float textOffset = MathF.Max(0f, MathF.Floor((UixCharacterStatsDrawerLayout.RowHeight - lineHeight) / 2f));

        // capi.Gui.CreateCompo disposes a previous composer with this name.
        GuiComposer composer = capi.Gui.CreateCompo(ComposerKey, ElementBounds.Fixed(x, y, g.Width, g.Height));
        var toggle = new UixDrawerToggle(capi, UixMachineDialogs.Bounds(g.Toggle), expanded: true, () => Toggle(dialog, capi, expand: false),
            placement.Side);
        composer.AddInteractiveElement(new StatsDrawerFollower(capi, dialog, composer, toggle), FollowerKey);
        composer.AddUixCard(ElementBounds.Fixed(0, 0, g.Width, g.Height), elevation: 2f, key: SurfaceKey);
        ElementBounds content = ElementBounds.Fixed(0, 0, g.Viewport.Width, g.ContentHeight);
        if (g.IsScrollable)
        {
            composer.AddUixScrollbar(value => Scroll(content, g, value), UixMachineDialogs.Bounds(g.Scrollbar), ScrollbarKey);
        }
        composer.BeginClip(UixMachineDialogs.Bounds(g.Viewport));
        composer.BeginChildElements(content);
        for (int i = 0; i < specs.Count; i++)
        {
            AddRow(composer, theme, specs[i], g.Rows[i], valueFont, textOffset);
        }
        composer.EndChildElements();
        composer.EndClip();
        composer.AddInteractiveElement(toggle, ToggleKey);
        dialog.Composers[ComposerKey] = composer.Compose();

        if (g.IsScrollable && composer.GetElement(ScrollbarKey) is GuiElementScrollbar scrollbar)
        {
            scrollbar.SetHeights(g.Viewport.Height, g.ContentHeight);
        }
        // Vanilla ends its compose with UpdateStatBars (bar values, line interval, satiety text).
        updateBarsMethod!.Invoke(extra, null);
    }

    private static void AddRow(GuiComposer composer, UixTheme theme, RowSpec spec, UixStatsDrawerRow row, CairoFont valueFont, float textOffset)
    {
        switch (spec.Kind)
        {
            case UixStatsDrawerRowKind.Header:
                composer.AddUixLabel(spec.Label, Text(row.Label, row.Label.Y + MathF.Max(0f, row.Label.Height - UixCharacterStatsDrawerLayout.RowHeight) + textOffset),
                    UixTextSize.Sm, theme.Typography.ButtonWeight, UixLabelTone.Default);
                break;
            case UixStatsDrawerRowKind.Bar:
                composer.AddUixLabel(spec.Label, Text(row.Label, row.Label.Y + textOffset), UixTextSize.Sm, null, UixLabelTone.Muted);
                composer.AddUixStatbar(UixMachineDialogs.Bounds(row.Value), GuiStyle.FoodBarColor, key: spec.Key);
                break;
            case UixStatsDrawerRowKind.Value:
                composer.AddUixLabel(spec.Label, Text(row.Label, row.Label.Y + textOffset), UixTextSize.Sm, null, UixLabelTone.Muted);
                ElementBounds value = ElementBounds.Fixed(row.Value.X, row.Value.Y + textOffset, row.Value.Width, row.Value.Height);
                if (spec.Rich)
                {
                    composer.AddRichtext(spec.Value ?? "", valueFont, value, spec.Key);
                }
                else
                {
                    composer.AddDynamicText(spec.Value ?? "", valueFont, value, spec.Key);
                }
                break;
            default:
                composer.AddUixLabel(spec.Label, Text(row.Label, row.Label.Y + textOffset), UixTextSize.Sm, null, UixLabelTone.Default);
                break;
        }
    }

    /// <summary>Label bounds: the rect's x / width at <paramref name="y"/>, auto height.</summary>
    private static ElementBounds Text(UixRect rect, float y) => ElementBounds.Fixed(rect.X, y, rect.Width, 0);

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

    /// <summary>Scrolls the rows inside the clip (children follow their parent's bounds).</summary>
    private static void Scroll(ElementBounds content, UixCharacterStatsDrawerGeometry g, float value)
    {
        content.fixedY = -Math.Clamp(value, 0f, UixCharacterStatsDrawerLayout.MaxScroll(g));
        content.CalcWorldBounds();
    }

    /// <summary>
    /// Remembers the new state and recomposes the character window (vanilla's ComposeGuis → our prefixes, which place the
    /// toggle on the window or build the drawer), queued: the click is handled inside a composer that the recompose replaces.
    /// </summary>
    private static void Toggle(GuiDialogCharacter dialog, ICoreClientAPI capi, bool expand)
    {
        DialogSizeStore.Set(UixCharacterStatsDrawerLayout.StoreKey, UixCharacterStatsDrawerLayout.Encode(expand));
        capi.Event.EnqueueMainThreadTask(() => UixCharacterWindow.Recompose(dialog), "betteruix-character-stats-drawer");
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
internal sealed class StatsDrawerFollower : GuiElement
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
