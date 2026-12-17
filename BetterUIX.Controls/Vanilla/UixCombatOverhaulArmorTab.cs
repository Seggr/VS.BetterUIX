using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// What Overhaul lib legacy compat's Armor tab shows in its stat columns (their <c>CombatOverhaul.Integration.DamageReceivedCalculationType</c>,
/// same values; their <c>TypesNumber</c> sentinel is not a mode). Their mode button cycles them in this order.
/// </summary>
public enum UixCombatOverhaulDamageMode
{
    /// <summary>"Armor protection": the share of the damage the armour blocks (1 − factor, whole percent).</summary>
    OnlyArmor = 0,

    /// <summary>"Damage received": the share received after armour and body part multipliers (whole percent).</summary>
    WithBodyParts = 1,

    /// <summary>"Hit chance": the chance to hit the body part (one value, the middle column, one decimal).</summary>
    HitChance = 2,

    /// <summary>"Average damage": hit chance, armour and body part multipliers together (one decimal).</summary>
    Average = 3,
}

/// <summary>
/// The names, slot ids, lang keys and stat formatting of Overhaul lib legacy compat's Armor character tab (mod id <see cref="ModId"/>,
/// built and checked against <see cref="BuiltAgainstVersion"/>), which BetterUIX rebuilds natively (<see cref="UixCombatOverhaulArmorTabLayout"/>,
/// config <see cref="UixVanillaUiConfig.ReplaceCombatOverhaulArmorTab"/>). The mod adds the tab ("charactertab-armor") in a postfix on
/// <c>CharacterSystem.StartClientSide</c> while Combat Overhaul (or its fork) is loaded, with the private static tab handler
/// <c>CombatOverhaul.Integration.GuiDialogPatches.composeArmorTab(GuiComposer)</c>: an attack-tier slider, a mode button, legends, one row per
/// damage zone (label, the Outer / Middle / Skin armour slots of the player's <c>ArmorInventory</c>, three stat columns: piercing, slashing,
/// blunt). Not a workaround: the mod does nothing wrong; BetterUIX shows the same slots and the same numbers (their public
/// <c>PlayerDamageModelBehavior.GetDamageReductionFactor</c>) with its own elements, sized to the character window. Pure, Harmony-free.
/// </summary>
public static class UixCombatOverhaulArmorCompat
{
    /// <summary>The mod id (modinfo.json; the same mod as <see cref="UixCombatOverhaulCompat.ModId"/>).</summary>
    public const string ModId = UixCombatOverhaulCompat.ModId;

    /// <summary>The version the native Armor tab was built and checked against.</summary>
    public const string BuiltAgainstVersion = UixCombatOverhaulCompat.BuiltAgainstVersion;

    /// <summary>The static class holding the tab handler, the attack tier and the mode.</summary>
    public const string GuiPatchesTypeName = "CombatOverhaul.Integration.GuiDialogPatches";

    /// <summary>The tab handler (private static <c>void composeArmorTab(GuiComposer)</c>, in <c>RenderTabHandlers</c>).</summary>
    public const string ComposeMethodName = "composeArmorTab";

    /// <summary>Their stat writer (private static; skipped with the native tab: its hooks are reported).</summary>
    public const string SetStatsValuesMethodName = "SetStatsValues";

    /// <summary>Their mode button handler (private static; skipped with the native tab).</summary>
    public const string ToggleModeMethodName = "ToggleBodyPartsMultipliers";

    /// <summary>Their mode label (private static; skipped with the native tab).</summary>
    public const string CalcTypeTextMethodName = "GetCalcTypeText";

    /// <summary>Their mode button hover text (private static; skipped with the native tab).</summary>
    public const string CalcTypeHoverTextMethodName = "GetCalcTypeHoverText";

    /// <summary>Their slot helpers (private static; skipped with the native tab).</summary>
    public const string AddSlotMethodName = "AddSlot";

    /// <summary>Their first-slot helper (private static; skipped with the native tab).</summary>
    public const string AddSlotHereMethodName = "AddSlotHere";

    /// <summary>Private static int: the attack tier of their slider (shared with their tab, so the choice survives a fallback).</summary>
    public const string AttackTierFieldName = "_currentAttackTier";

    /// <summary>Private static <c>DamageReceivedCalculationType</c>: the mode of their button (shared like the tier).</summary>
    public const string CalculationTypeFieldName = "_calculationType";

    /// <summary>The armour inventory type (the player's "character" inventory while the mod is loaded).</summary>
    public const string ArmorInventoryTypeName = UixCombatOverhaulCompat.ArmorInventoryTypeName;

    /// <summary>Internal static bool of the armour inventory: their handler draws nothing while it is false.</summary>
    public const string DisableVanillaArmorFieldName = UixCombatOverhaulCompat.DisableVanillaArmorFieldName;

    /// <summary>Public static <c>int IndexFromArmorType(ArmorLayers, DamageZone)</c> of the armour inventory: the slot id of a layer and zone.</summary>
    public const string IndexFromArmorTypeMethodName = "IndexFromArmorType";

    /// <summary>
    /// Public event of the armour inventory (<c>SlotModifiedDelegate(bool itemChanged, bool durabilityChanged, bool isArmorSlot)</c>), raised
    /// for every slot change (armour slots included; their <c>OnArmorSlotModified</c> follows it for armour slots only), so the stats refresh
    /// from it once per change.
    /// </summary>
    public const string SlotModifiedEventName = "OnSlotModified";

    /// <summary>Their layer flags enum (None 0, Skin 1, Middle 2, Outer 4).</summary>
    public const string ArmorLayersTypeName = "CombatOverhaul.Armor.ArmorLayers";

    /// <summary>Their damage zone flags enum (Head 1 .. Feet 128).</summary>
    public const string DamageZoneTypeName = "CombatOverhaul.DamageSystems.DamageZone";

    /// <summary>Their mode enum (<see cref="UixCombatOverhaulDamageMode"/>).</summary>
    public const string CalculationTypeTypeName = "CombatOverhaul.Integration.DamageReceivedCalculationType";

    /// <summary>The behaviour whose public static <c>GetDamageReductionFactor</c> computes every stat.</summary>
    public const string DamageModelTypeName = "CombatOverhaul.DamageSystems.PlayerDamageModelBehavior";

    /// <summary>
    /// Public static <c>float GetDamageReductionFactor(IPlayer, DamageZone, EnumDamageType, int damageTier, DamageReceivedCalculationType)</c>.
    /// </summary>
    public const string DamageReductionMethodName = "GetDamageReductionFactor";

    /// <summary>The inventory class name of the player's own character inventory.</summary>
    public const string CharacterInventoryCode = "character";

    /// <summary>Damage zones, one row each (Head, Face, Neck, Torso, Arms, Hands, Legs, Feet).</summary>
    public const int Zones = 8;

    /// <summary>Armour layers, one slot column each (Outer, Middle, Skin from left to right).</summary>
    public const int Layers = 3;

    /// <summary>Stat columns (piercing, slashing, blunt).</summary>
    public const int StatColumns = 3;

    /// <summary>Their slot id of the first armour slot (their <c>_vanillaSlots</c>; the slots before it are clothes and vanilla armour).</summary>
    public const int FirstArmorSlotId = 15;

    /// <summary>Lowest attack tier of their slider.</summary>
    public const int MinTier = 0;

    /// <summary>Highest attack tier of their slider.</summary>
    public const int MaxTier = 12;

    /// <summary>Their slider's step.</summary>
    public const int TierStep = 1;

    /// <summary>Their initial attack tier (<c>_currentAttackTier = 1</c>).</summary>
    public const int DefaultTier = 1;

    /// <summary>The tab's lang key (domain game; their own en.json provides "Armor").</summary>
    public const string TabLangKey = "charactertab-armor";

    /// <summary>"Attack tier".</summary>
    public const string TierLangKey = "combatoverhaul:armor-inventory-dialog-attack-tier";

    /// <summary>The attack tier hover text.</summary>
    public const string TierHintLangKey = "combatoverhaul:armor-inventory-dialog-attack-tier-hint";

    /// <summary>"Body parts" (over the zone labels).</summary>
    public const string LegendLeftLangKey = "combatoverhaul:armor-inventory-dialog-attack-legend-left";

    /// <summary>The "Body parts" hover text (VTML).</summary>
    public const string LegendLeftHintLangKey = "combatoverhaul:armor-inventory-dialog-attack-legend-left-hint";

    /// <summary>"Layers" (over the slots).</summary>
    public const string LegendMiddleLangKey = "combatoverhaul:armor-inventory-dialog-attack-legend-middle";

    /// <summary>The "Layers" hover text.</summary>
    public const string LegendMiddleHintLangKey = "combatoverhaul:armor-inventory-dialog-attack-legend-middle-hint";

    /// <summary>"Piercing  Slashing  Blunt" (one string over the stat columns; <see cref="SplitDamageLegend"/>).</summary>
    public const string LegendRightLangKey = "combatoverhaul:armor-inventory-dialog-attack-legend-right";

    /// <summary>The damage type hover text (VTML).</summary>
    public const string LegendRightHintLangKey = "combatoverhaul:armor-inventory-dialog-attack-legend-right-hint";

    /// <summary>The zone labels ("Head:" .. "Feet:"), in row order.</summary>
    public static IReadOnlyList<string> ZoneLangKeys { get; } = Array.AsReadOnly(new[]
    {
        "combatoverhaul:armor-inventory-dialog-head", "combatoverhaul:armor-inventory-dialog-face", "combatoverhaul:armor-inventory-dialog-neck",
        "combatoverhaul:armor-inventory-dialog-torso", "combatoverhaul:armor-inventory-dialog-arms", "combatoverhaul:armor-inventory-dialog-hands",
        "combatoverhaul:armor-inventory-dialog-legs", "combatoverhaul:armor-inventory-dialog-feet",
    });

    /// <summary>
    /// The vanilla <c>EnumDamageType</c> value of each stat column, left to right: piercing (4), slashing (3), blunt (2) (their
    /// <c>SetStatsValues</c>: column 1 = <c>(EnumDamageType)4</c>, column 2 = <c>3</c>, column 3 = <c>2</c>).
    /// </summary>
    public static IReadOnlyList<int> StatDamageTypes { get; } = Array.AsReadOnly(new[] { 4, 3, 2 });

    /// <summary>Their <c>DamageZone</c> flag of zone row <paramref name="zone"/> (0 Head .. 7 Feet): 1 &lt;&lt; zone; out of range: 0 (None).</summary>
    public static int ZoneFlag(int zone) => zone is >= 0 and < Zones ? 1 << zone : 0;

    /// <summary>
    /// Their <c>ArmorLayers</c> flag of slot column <paramref name="column"/> (0 Outer, 1 Middle, 2 Skin, their on-screen order): 4, 2, 1;
    /// out of range: 0 (None).
    /// </summary>
    public static int ColumnLayerFlag(int column) => column is >= 0 and < Layers ? 1 << (Layers - 1 - column) : 0;

    /// <summary>
    /// The slot id of zone row <paramref name="zone"/> and slot column <paramref name="column"/> by their formula
    /// (<c>_vanillaSlots + layerIndex * 8 + zoneIndex</c>, layer index Skin 0, Middle 1, Outer 2): <see cref="FirstArmorSlotId"/> +
    /// (2 − column) × <see cref="Zones"/> + zone. In game their own <c>IndexFromArmorType</c> is called; this is the reference for tests and the
    /// playground. Out of range: −1.
    /// </summary>
    public static int SlotId(int zone, int column)
        => zone is >= 0 and < Zones && column is >= 0 and < Layers ? FirstArmorSlotId + (Layers - 1 - column) * Zones + zone : -1;

    /// <summary>A mode from their enum's value; anything else (their <c>TypesNumber</c>, garbage) is <see cref="UixCombatOverhaulDamageMode.OnlyArmor"/>.</summary>
    public static UixCombatOverhaulDamageMode ModeFromValue(int value)
        => value is >= 0 and <= (int)UixCombatOverhaulDamageMode.Average ? (UixCombatOverhaulDamageMode)value : UixCombatOverhaulDamageMode.OnlyArmor;

    /// <summary>The mode after <paramref name="mode"/> (their button: <c>(type + 1) % 4</c>).</summary>
    public static UixCombatOverhaulDamageMode NextMode(UixCombatOverhaulDamageMode mode)
        => (UixCombatOverhaulDamageMode)((((int)ModeFromValue((int)mode)) + 1) % 4);

    /// <summary>Every mode in their cycle order.</summary>
    public static IReadOnlyList<UixCombatOverhaulDamageMode> Modes { get; } = Array.AsReadOnly(new[]
    {
        UixCombatOverhaulDamageMode.OnlyArmor, UixCombatOverhaulDamageMode.WithBodyParts, UixCombatOverhaulDamageMode.HitChance,
        UixCombatOverhaulDamageMode.Average,
    });

    /// <summary>The mode button's label key: <c>combatoverhaul:armor-inventory-calctype-{Mode}</c> (their enum names).</summary>
    public static string ModeLangKey(UixCombatOverhaulDamageMode mode) => "combatoverhaul:armor-inventory-calctype-" + ModeFromValue((int)mode);

    /// <summary>The mode's hint key: <c>combatoverhaul:armor-inventory-calctype-hint-{Mode}</c>.</summary>
    public static string ModeHintLangKey(UixCombatOverhaulDamageMode mode) => "combatoverhaul:armor-inventory-calctype-hint-" + ModeFromValue((int)mode);

    /// <summary>An attack tier clamped to <see cref="MinTier"/>..<see cref="MaxTier"/>.</summary>
    public static int ClampTier(int tier) => Math.Clamp(tier, MinTier, MaxTier);

    /// <summary>A slider value (float) as a tier: rounded half away from zero, clamped; NaN: <see cref="DefaultTier"/>.</summary>
    public static int TierFromSlider(float value)
        => float.IsNaN(value) ? DefaultTier : ClampTier((int)Math.Clamp(MathF.Round(value, MidpointRounding.AwayFromZero), int.MinValue / 2, int.MaxValue / 2));

    /// <summary>
    /// One zone row's three stat texts exactly like their <c>SetStatsValues</c>, from the raw factors of
    /// <c>GetDamageReductionFactor</c> per damage type: <see cref="UixCombatOverhaulDamageMode.OnlyArmor"/> shows 1 − factor and, like
    /// <see cref="UixCombatOverhaulDamageMode.WithBodyParts"/>, whole percent (<c>P0</c>); <see cref="UixCombatOverhaulDamageMode.Average"/>
    /// one decimal (<c>P1</c>); <see cref="UixCombatOverhaulDamageMode.HitChance"/> only the middle column (the slashing factor, <c>P1</c>),
    /// the others empty. Columns: piercing, slashing, blunt. <paramref name="provider"/> null = the current culture (theirs).
    /// </summary>
    public static string[] FormatStats(UixCombatOverhaulDamageMode mode, float piercing, float slashing, float blunt, IFormatProvider? provider = null)
    {
        provider ??= CultureInfo.CurrentCulture;
        mode = ModeFromValue((int)mode);
        if (mode == UixCombatOverhaulDamageMode.OnlyArmor)
        {
            piercing = 1f - piercing;
            slashing = 1f - slashing;
            blunt = 1f - blunt;
        }
        string F(float v, string format) => v.ToString(format, provider);
        return mode switch
        {
            UixCombatOverhaulDamageMode.HitChance => new[] { "", F(slashing, "P1"), "" },
            UixCombatOverhaulDamageMode.Average => new[] { F(piercing, "P1"), F(slashing, "P1"), F(blunt, "P1") },
            _ => new[] { F(piercing, "P0"), F(slashing, "P0"), F(blunt, "P0") },
        };
    }

    private static readonly Regex LegendSeparator = new(@"\s{2,}", RegexOptions.CultureInvariant);

    /// <summary>
    /// Their damage type legend (one lang string, "Piercing  Slashing  Blunt", spaced for their fixed columns) split into one header per stat
    /// column at runs of two or more spaces. Exactly <see cref="StatColumns"/> parts: those; anything else (another translation's spacing):
    /// one trimmed header spanning the stat columns. Null: one empty header.
    /// </summary>
    public static IReadOnlyList<string> SplitDamageLegend(string? text)
    {
        string trimmed = (text ?? "").Trim();
        string[] parts = LegendSeparator.Split(trimmed).Where(p => p.Length > 0).ToArray();
        return parts.Length == StatColumns ? parts : new[] { trimmed };
    }

    /// <summary>
    /// The mode button's hover text like their <c>GetCalcTypeHoverText</c>: every mode's hint (in cycle order), a blank line between them,
    /// without their trailing blank lines. Null or empty hints are skipped.
    /// </summary>
    public static string ModeHoverText(IEnumerable<string?> hints)
    {
        ArgumentNullException.ThrowIfNull(hints);
        return string.Join("\n\n", hints.Where(h => !string.IsNullOrWhiteSpace(h)).Select(h => h!.Trim()));
    }

    /// <summary>
    /// Whether the native tab may replace their handler: no foreign Harmony patch on <c>composeArmorTab</c> (BetterUIX's own owners,
    /// <see cref="UixBypassedHooks.IsOwn"/>, ignored). A foreign one means the native tab would bypass it: their tab is hosted instead. Null
    /// counts as empty (true).
    /// </summary>
    public static bool NoForeignPatches(IEnumerable<string?>? owners)
        => (owners ?? Array.Empty<string?>()).All(UixBypassedHooks.IsOwn);

    /// <summary>The one-line Warning when the mod is loaded but a member the native Armor tab needs is missing (its tab is then hosted as is).</summary>
    public static string MissingMemberMessage(string? loadedVersion, string member, string configKey, string fileName)
        => $"[BetterUIX] Character window: {ModId} {loadedVersion ?? "(unknown version)"} lacks {member}, which BetterUIX's native version of its "
            + $"Armor tab needs (built against {BuiltAgainstVersion}); its own Armor tab is shown instead. Set \"{configKey}\": false in "
            + $"{fileName} to silence this.";
}

/// <summary>
/// Measured text widths the Armor tab is laid out from (unscaled; measured at the font actually drawn, <see cref="UixRowFit"/> convention).
/// </summary>
/// <param name="TierLabelWidth">"Attack tier".</param>
/// <param name="ModeButtonWidth">The widest mode button (every mode's label, so the button keeps its width while cycling).</param>
/// <param name="LabelColumnWidth">The widest zone label ("Head:" .. "Feet:") or "Body parts" legend above them.</param>
public sealed record UixCombatOverhaulArmorMeasures(float TierLabelWidth, float ModeButtonWidth, float LabelColumnWidth);

/// <summary>
/// The native Armor tab (unscaled; in the coordinates <see cref="UixCombatOverhaulArmorTabLayout.Compute"/> was given). Slot cells are
/// pitch-sized (<see cref="UixSlotGridDialogLayout.Pitch"/>; the slot's 48 px frame at the cell's top-left); text boxes are
/// <see cref="UixCombatOverhaulArmorTabLayout.TextHeight"/> high, centred on their row.
/// </summary>
/// <param name="Panel">The panel holding the tab (the given width; at least the given minimum height).</param>
/// <param name="TierLabel">"Attack tier" (header row, left).</param>
/// <param name="TierSlider">The attack tier slider (after the label, up to the mode button).</param>
/// <param name="ModeButton">The mode button (header row, on the inner right edge).</param>
/// <param name="BodyPartsLegend">"Body parts", over the zone label column.</param>
/// <param name="LayersLegend">"Layers", over the three slot columns.</param>
/// <param name="DamageLegends">One header per stat column (piercing, slashing, blunt).</param>
/// <param name="DamageLegendSpan">The three stat columns together (the legend when it does not split into three).</param>
/// <param name="ZoneLabels">The zone labels, one per row (Head .. Feet).</param>
/// <param name="Slots">The armour slot cells, index <c>zone * 3 + column</c> (columns Outer, Middle, Skin).</param>
/// <param name="Stats">The stat texts, index <c>zone * 3 + column</c> (columns piercing, slashing, blunt).</param>
/// <param name="StatColumnWidth">Width of one stat column.</param>
/// <param name="Fits">Whether every column got at least its minimum (<see cref="UixCombatOverhaulArmorTabLayout.MinStatWidth"/>, the label column its measured width).</param>
public sealed record UixCombatOverhaulArmorTabGeometry(
    UixRect Panel,
    UixRect TierLabel,
    UixRect TierSlider,
    UixRect ModeButton,
    UixRect BodyPartsLegend,
    UixRect LayersLegend,
    UixRect[] DamageLegends,
    UixRect DamageLegendSpan,
    UixRect[] ZoneLabels,
    UixRect[] Slots,
    UixRect[] Stats,
    float StatColumnWidth,
    bool Fits)
{
    /// <summary>The slot cell of zone row <paramref name="zone"/> and slot column <paramref name="column"/>.</summary>
    public UixRect Slot(int zone, int column) => Slots[zone * UixCombatOverhaulArmorCompat.Layers + column];

    /// <summary>The stat text box of zone row <paramref name="zone"/> and stat column <paramref name="column"/>.</summary>
    public UixRect Stat(int zone, int column) => Stats[zone * UixCombatOverhaulArmorCompat.StatColumns + column];
}

/// <summary>
/// Pure geometry of BetterUIX's native version of Overhaul lib legacy compat's Armor tab, in a panel exactly as wide as the character
/// window's content, so it never scrolls sideways (the tab's viewport scrolls vertically; its thumb sits in the shell padding,
/// <see cref="UixCharacterDialogLayout.ScrollbarOverhang"/>). Inside <see cref="EdgeGap"/> on every side:
/// <list type="bullet">
/// <item>header row (<see cref="HeaderHeight"/>): "Attack tier", <see cref="TierLabelGap"/>, the slider (the rest), <see cref="ColumnGap"/>,
/// the mode button on the inner right edge (measured to its widest mode);</item>
/// <item><see cref="RowGap"/> below it the legend row (<see cref="TextHeight"/>): "Body parts" over the label column, "Layers" over the slots,
/// one damage type over each stat column;</item>
/// <item><see cref="LegendGap"/> below it one row per zone (<see cref="UixSlotGridDialogLayout.Pitch"/> apart): the zone label column (the
/// measured width, at least <see cref="MinLabelColumnWidth"/>), <see cref="ColumnGap"/>, the 3 slots (Outer, Middle, Skin; slot padding
/// apart like any slot grid), <see cref="ColumnGap"/>, the 3 stat columns sharing what is left of the inner width equally.</item>
/// </list>
/// When the stat columns would be narrower than <see cref="MinStatWidth"/>, the label column gives up room first (down to its minimum; zone
/// labels then ellipsize); the panel never grows past the given width. All values are unscaled GUI units.
/// </summary>
public static class UixCombatOverhaulArmorTabLayout
{
    /// <summary>Panel edge to the content, on all four sides (compact section role, like the Character tab).</summary>
    public const float EdgeGap = UixGapRoles.CompactSection;

    /// <summary>Between the label, slot and stat columns, and between the slider and the mode button (compact column role).</summary>
    public const float ColumnGap = UixGapRoles.CompactColumn;

    /// <summary>Header row to legend row (compact section role).</summary>
    public const float RowGap = UixGapRoles.CompactSection;

    /// <summary>Legend row to the first zone row.</summary>
    public const float LegendGap = 4f;

    /// <summary>Height of the header row (the mode button's height; label and slider centred in it).</summary>
    public const float HeaderHeight = 28f;

    /// <summary>Height of every text box (legends, zone labels, stats, the tier label); centred on its row.</summary>
    public const float TextHeight = 20f;

    /// <summary>"Attack tier" to the slider (switch label role).</summary>
    public const float TierLabelGap = UixGapRoles.SwitchLabel;

    /// <summary>The slider's own value label column (the tier number, right of the track).</summary>
    public const float TierValueWidth = 24f;

    /// <summary>Narrowest slider (track plus value label); the mode button gives up room first.</summary>
    public const float MinSliderWidth = 96f;

    /// <summary>Narrowest zone label column.</summary>
    public const float MinLabelColumnWidth = 48f;

    /// <summary>Narrowest stat column ("100.0%" at the small text size).</summary>
    public const float MinStatWidth = 44f;

    private const float Pitch = UixSlotGridDialogLayout.Pitch;
    private const float Slot = UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>The visible width of the 3 slot columns (150).</summary>
    public static float SlotsWidth() => UixCombatOverhaulArmorCompat.Layers * Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>The visible height of the 8 zone rows (405).</summary>
    public static float RowsHeight() => UixCombatOverhaulArmorCompat.Zones * Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>The panel height the content needs (487): edge gaps, header, row gap, legend, legend gap, the zone rows.</summary>
    public static float ContentHeight() => EdgeGap + HeaderHeight + RowGap + TextHeight + LegendGap + RowsHeight() + EdgeGap;

    /// <summary>
    /// The narrowest panel that gives every column its minimum with <paramref name="measures"/> (label column at its measured width, at least
    /// <see cref="MinLabelColumnWidth"/>; stat columns <see cref="MinStatWidth"/>; header: label, slider minimum and the measured button).
    /// </summary>
    public static float MinWidth(UixCombatOverhaulArmorMeasures measures)
    {
        ArgumentNullException.ThrowIfNull(measures);
        float label = Math.Max(MinLabelColumnWidth, WholeUp(measures.LabelColumnWidth));
        float body = label + ColumnGap + SlotsWidth() + ColumnGap + UixCombatOverhaulArmorCompat.StatColumns * MinStatWidth;
        float header = WholeUp(measures.TierLabelWidth) + TierLabelGap + MinSliderWidth + ColumnGap + WholeUp(measures.ModeButtonWidth);
        return Math.Max(body, header) + 2f * EdgeGap;
    }

    /// <summary>
    /// The tab with its panel's top-left at (<paramref name="x"/>, <paramref name="y"/>), exactly <paramref name="width"/> wide (whole
    /// units down; non-finite or negative: 0) and at least <paramref name="minHeight"/> high (whole units up; the panel fills the viewport when
    /// the content is shorter). Nothing reaches past the panel's inner right edge.
    /// </summary>
    public static UixCombatOverhaulArmorTabGeometry Compute(float x, float y, float width, float minHeight, UixCombatOverhaulArmorMeasures measures)
    {
        ArgumentNullException.ThrowIfNull(measures);
        float w = float.IsFinite(width) && width > 0f ? MathF.Floor(width) : 0f;
        float left = x + EdgeGap;
        float right = Math.Max(left, x + w - EdgeGap);
        float inner = right - left;
        float top = y + EdgeGap;
        const int zones = UixCombatOverhaulArmorCompat.Zones;
        const int layers = UixCombatOverhaulArmorCompat.Layers;
        const int stats = UixCombatOverhaulArmorCompat.StatColumns;

        // Header: label left, button right, slider in between; a narrow panel takes room from the button (its label ellipsizes) first.
        float tierWidth = Math.Min(WholeUp(measures.TierLabelWidth), inner);
        float buttonWidth = WholeUp(measures.ModeButtonWidth);
        float sliderX = left + tierWidth + TierLabelGap;
        float sliderWidth = right - ColumnGap - buttonWidth - sliderX;
        if (sliderWidth < MinSliderWidth)
        {
            buttonWidth = Math.Max(0f, buttonWidth - (MinSliderWidth - sliderWidth));
            sliderWidth = Math.Max(0f, right - ColumnGap - buttonWidth - sliderX);
        }
        float headerTextY = top + MathF.Floor((HeaderHeight - TextHeight) / 2f);
        var tierLabel = new UixRect(left, headerTextY, tierWidth, TextHeight);
        var slider = new UixRect(sliderX, top + MathF.Floor((HeaderHeight - UixFormMetrics.SliderHeight) / 2f), sliderWidth, UixFormMetrics.SliderHeight);
        var button = new UixRect(right - buttonWidth, top, buttonWidth, HeaderHeight);

        // Columns: label (measured), slots, stats share the rest; narrow stats take room from the label column first.
        float measuredLabel = Math.Max(MinLabelColumnWidth, WholeUp(measures.LabelColumnWidth));
        float labelWidth = measuredLabel;
        float StatWidth(float label) => MathF.Floor(Math.Max(0f, right - (left + label + ColumnGap + SlotsWidth() + ColumnGap)) / stats);
        float statWidth = StatWidth(labelWidth);
        if (statWidth < MinStatWidth)
        {
            float deficit = (MinStatWidth - statWidth) * stats;
            labelWidth = Math.Max(MinLabelColumnWidth, labelWidth - deficit);
            statWidth = StatWidth(labelWidth);
        }
        float slotsX = left + labelWidth + ColumnGap;
        float statsX = slotsX + SlotsWidth() + ColumnGap;
        bool fits = statWidth >= MinStatWidth && labelWidth >= measuredLabel && sliderWidth >= MinSliderWidth
            && buttonWidth >= WholeUp(measures.ModeButtonWidth);

        float legendY = top + HeaderHeight + RowGap;
        var bodyParts = new UixRect(left, legendY, labelWidth, TextHeight);
        var layersLegend = new UixRect(slotsX, legendY, SlotsWidth(), TextHeight);
        var damageLegends = new UixRect[stats];
        for (int i = 0; i < stats; i++)
        {
            damageLegends[i] = new UixRect(statsX + i * statWidth, legendY, statWidth, TextHeight);
        }
        var span = new UixRect(statsX, legendY, stats * statWidth, TextHeight);

        float bodyTop = legendY + TextHeight + LegendGap;
        float textOffset = MathF.Floor((Slot - TextHeight) / 2f);
        var labels = new UixRect[zones];
        var slots = new UixRect[zones * layers];
        var statRects = new UixRect[zones * stats];
        for (int zone = 0; zone < zones; zone++)
        {
            float rowY = bodyTop + zone * Pitch;
            labels[zone] = new UixRect(left, rowY + textOffset, labelWidth, TextHeight);
            for (int c = 0; c < layers; c++)
            {
                slots[zone * layers + c] = new UixRect(slotsX + c * Pitch, rowY, Pitch, Pitch);
            }
            for (int c = 0; c < stats; c++)
            {
                statRects[zone * stats + c] = new UixRect(statsX + c * statWidth, rowY + textOffset, statWidth, TextHeight);
            }
        }
        float height = Math.Max(ContentHeight(), WholeUp(minHeight));
        return new UixCombatOverhaulArmorTabGeometry(new UixRect(x, y, w, height), tierLabel, slider, button, bodyParts, layersLegend, damageLegends,
            span, labels, slots, statRects, statWidth, fits);
    }

    /// <summary>
    /// The tab inside the character window's tab viewport (<see cref="UixCharacterDialogLayout.Viewport"/>), viewport-relative (the scrolled
    /// content's origin): the panel on the window content (the viewport's bleed strip above it stays empty), as wide as the content, at least
    /// as high.
    /// </summary>
    public static UixCombatOverhaulArmorTabGeometry InViewport(UixCharacterDialogGeometry g, UixCombatOverhaulArmorMeasures measures)
    {
        ArgumentNullException.ThrowIfNull(g);
        UixRect v = UixCharacterDialogLayout.Viewport(g);
        return Compute(g.Content.X - v.X, g.Content.Y - v.Y, g.Content.Width, g.Content.Height, measures);
    }

    /// <summary>The scrolled content height for <paramref name="tab"/> in the viewport of <paramref name="g"/>: down to the panel's bottom, at least the viewport.</summary>
    public static float ScrollContentHeight(UixCharacterDialogGeometry g, UixCombatOverhaulArmorTabGeometry tab)
    {
        ArgumentNullException.ThrowIfNull(g);
        ArgumentNullException.ThrowIfNull(tab);
        return Math.Max(UixCharacterDialogLayout.Viewport(g).Height, tab.Panel.Bottom);
    }

    /// <summary>Rounded up to a whole unit; non-finite or negative → 0.</summary>
    private static float WholeUp(float value) => float.IsFinite(value) && value > 0f ? MathF.Ceiling(value) : 0f;
}
