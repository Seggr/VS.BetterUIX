using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>
/// The names and slot ids of Overhaul lib legacy compat's Character tab (mod id <see cref="ModId"/>; the Combat Overhaul fork and
/// armoryfork depend on it), which BetterUIX rebuilds natively (<see cref="UixCombatOverhaulTabLayout"/>, config
/// <see cref="UixVanillaUiConfig.ReplaceCombatOverhaulCharacterTab"/>). Built and checked against <see cref="BuiltAgainstVersion"/>:
/// its <c>CombatOverhaul.Integration.CharacterTabPatch.GuiDialogCharacter_ComposeCharacterTab</c> is a replacing prefix on
/// <c>GuiDialogCharacter.ComposeCharacterTab</c> (Harmony id <see cref="HarmonyOwner"/>) that draws either its Character view or, after its
/// "to vanity tab" button (shown while its public static <c>VanityTabEnabled</c> is set), its Vanity view. Not a workaround: the mod does
/// nothing wrong; BetterUIX shows the same slots, bound to the same inventories and slot ids, with its own elements. Pure, Harmony-free.
/// </summary>
public static class UixCombatOverhaulCompat
{
    /// <summary>The mod id (modinfo.json).</summary>
    public const string ModId = "overhaulliblegacycompat";

    /// <summary>The version the native tab was built and checked against.</summary>
    public const string BuiltAgainstVersion = "1.2.18";

    /// <summary>The Harmony id its <c>GuiDialogPatches.Patch</c> patches the character dialog with (informational; the patch is matched by type).</summary>
    public const string HarmonyOwner = "OverhaulLib:GuiDialog";

    /// <summary>Full name of the static class holding the Character tab prefix, its slot flags and its vanity switch.</summary>
    public const string TabPatchTypeName = "CombatOverhaul.Integration.CharacterTabPatch";

    /// <summary>The prefix on <c>GuiDialogCharacter.ComposeCharacterTab</c> (public static, returns false).</summary>
    public const string ComposePrefixName = "GuiDialogCharacter_ComposeCharacterTab";

    /// <summary>Public static property: <c>CharacterSlotsStatus</c> (which optional slot groups exist; set while the mod loads its gear config).</summary>
    public const string SlotsStatusPropertyName = "SlotsStatus";

    /// <summary>Public static bool property: whether the Vanity view is offered (its "to vanity tab" button).</summary>
    public const string VanityTabEnabledPropertyName = "VanityTabEnabled";

    /// <summary>Private static <c>bool IsBackpackHidden()</c> of the tab patch (the player's <c>combatoverhaul:hide-backpack</c> attribute).</summary>
    public const string IsBackpackHiddenMethodName = "IsBackpackHidden";

    /// <summary>Private static <c>void SetHideBackpack(bool)</c> of the tab patch (sends the mod's backpack vanity packet).</summary>
    public const string SetHideBackpackMethodName = "SetHideBackpack";

    /// <summary>Private static slot-click callback the Vanity view assigns to every <c>IClickableSlot</c> of the vanity inventory.</summary>
    public const string OnSlotClickedMethodName = "OnSlotClicked";

    /// <summary>The armour inventory type (the player's "character" inventory while the mod is loaded).</summary>
    public const string ArmorInventoryTypeName = "CombatOverhaul.Armor.ArmorInventory";

    /// <summary>Internal static bool: the vanilla head / body / legs armour slots are disabled (Combat Overhaul or its fork loaded).</summary>
    public const string DisableVanillaArmorFieldName = "_disableVanillaArmorSlots";

    /// <summary>Internal static readonly int: the first gear slot id (after the clothes, vanilla armour and modded armour slots).</summary>
    public const string ArmorSlotsLastIndexFieldName = "_armorSlotsLastIndex";

    /// <summary>Internal static readonly int: one past the last gear slot id.</summary>
    public const string GearSlotsLastIndexFieldName = "_gearSlotsLastIndex";

    /// <summary>Internal static <c>bool IsVanillaArmorSlot(int)</c>.</summary>
    public const string IsVanillaArmorSlotMethodName = "IsVanillaArmorSlot";

    /// <summary>Internal static <c>bool IsModdedArmorSlot(int)</c>.</summary>
    public const string IsModdedArmorSlotMethodName = "IsModdedArmorSlot";

    /// <summary>The vanity inventory type (<c>RecolorSlots()</c> tints hidden slots before the Vanity view composes).</summary>
    public const string VanityInventoryTypeName = "CombatOverhaul.Vanity.VanityInventory";

    /// <summary>Public <c>void RecolorSlots()</c> of the vanity inventory.</summary>
    public const string RecolorSlotsMethodName = "RecolorSlots";

    /// <summary>The vanity inventory's class name (<c>GeneralUtils.GetVanityInventory</c>: the player's own inventory of this code).</summary>
    public const string VanityInventoryCode = "combatoverhaul:vanity";

    /// <summary>The clickable-slot interface (property <c>OnSlotClicked</c> of delegate type <c>SlotClickedDelegate</c>).</summary>
    public const string ClickableSlotTypeName = "CombatOverhaul.Armor.IClickableSlot";

    /// <summary>The clickable-slot callback property.</summary>
    public const string OnSlotClickedPropertyName = "OnSlotClicked";

    /// <summary>The slot-flag properties of <c>CharacterSlotsStatus</c>, in <see cref="UixCombatOverhaulSlotFlags"/> order (their spelling, "WaistHear" included).</summary>
    public static IReadOnlyList<string> SlotsStatusPropertyNames { get; } = Array.AsReadOnly(new[]
    {
        "Misc", "Belt", "Backpack", "Headgear", "FrontGear", "BackGear", "RightShoulderGear", "LeftShoulderGear", "WaistHear",
    });

    // ---------- element keys (theirs, so code that looks them up keeps finding castable elements) ----------

    public const string ArmorHeadKey = "armorSlotsHead";
    public const string ArmorBodyKey = "armorSlotsBody";
    public const string ArmorLegsKey = "armorSlotsLegs";
    public const string LeftSlotsKey = "leftSlots";
    public const string RightSlotsKey = "rightSlots";
    public const string VanitySlotsKey = "vanitySlots";
    public const string VanityScrollbarKey = "scrollbar";

    /// <summary>The misc slot key of misc slot <paramref name="index"/> (0..2): <c>miscSlot1</c>..<c>miscSlot3</c>.</summary>
    public static string MiscSlotKey(int index) => "miscSlot" + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The gear slot key of gear slot <paramref name="index"/> (0..5): <c>gearSlots1</c>..<c>gearSlots6</c>.</summary>
    public static string GearSlotKey(int index) => "gearSlots" + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The belt slot key of belt slot <paramref name="index"/> (0..3): <c>additionalSlots10</c>..<c>additionalSlots13</c>.</summary>
    public static string BeltSlotKey(int index) => "additionalSlots1" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The backpack slot key of backpack slot <paramref name="index"/> (0..3): <c>additionalSlots20</c>..<c>additionalSlots23</c>.</summary>
    public static string BackpackSlotKey(int index) => "additionalSlots2" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

    // ---------- slot labels (their lang keys; shown as hover text on the gear, belt and backpack slots) ----------

    /// <summary>Lang keys of the gear slots (headgear, front, back, right shoulder, left shoulder, waist).</summary>
    public static IReadOnlyList<string> GearLangKeys { get; } = Array.AsReadOnly(new[]
    {
        "combatoverhaul:slot-headgear", "combatoverhaul:slot-frontgear", "combatoverhaul:slot-backgear",
        "combatoverhaul:slot-rightshouldergear", "combatoverhaul:slot-leftshouldergear", "combatoverhaul:slot-waistgear",
    });

    /// <summary>Lang keys of the belt slots (left, right, back, front).</summary>
    public static IReadOnlyList<string> BeltLangKeys { get; } = Array.AsReadOnly(new[]
    {
        "combatoverhaul:slot-addBeltLeft", "combatoverhaul:slot-addBeltRight", "combatoverhaul:slot-addBeltBack", "combatoverhaul:slot-addBeltFront",
    });

    /// <summary>Lang keys of the backpack attachment slots (1..4).</summary>
    public static IReadOnlyList<string> BackpackLangKeys { get; } = Array.AsReadOnly(new[]
    {
        "combatoverhaul:slot-addBackpack1", "combatoverhaul:slot-addBackpack2", "combatoverhaul:slot-addBackpack3", "combatoverhaul:slot-addBackpack4",
    });

    /// <summary>BetterUIX's lang key of the Vanity tab label (domain betteruix).</summary>
    public const string VanityTabLangKey = "betteruix:charactertab-vanity";

    /// <summary>BetterUIX's lang key of the Vanity view's "Hide backpack" switch (theirs is an untranslated "Hide backpack").</summary>
    public const string HideBackpackLangKey = "betteruix:co-vanity-hidebackpack";

    // ---------- slot ids (their formulas) ----------

    /// <summary>Character inventory ids of the vanilla head, body and legs armour slots.</summary>
    public static int[] ArmorSlotIds() => new[] { 12, 13, 14 };

    /// <summary>Character inventory ids of the left gear column (vanilla order).</summary>
    public static int[] LeftSlotIds() => new[] { 0, 1, 2, 11, 3, 4 };

    /// <summary>Character inventory ids of the right gear column (vanilla order).</summary>
    public static int[] RightSlotIds() => new[] { 6, 7, 8, 10, 5, 9 };

    /// <summary>Gear slot <paramref name="index"/> (0..5): <c>_armorSlotsLastIndex + index</c>.</summary>
    public static int GearSlotId(int armorSlotsLastIndex, int index) => armorSlotsLastIndex + index;

    /// <summary>Misc slot <paramref name="index"/> (0..2): <c>_gearSlotsLastIndex - 11 + index</c>.</summary>
    public static int MiscSlotId(int gearSlotsLastIndex, int index) => gearSlotsLastIndex - 11 + index;

    /// <summary>Belt slot <paramref name="index"/> (0..3): <c>_armorSlotsLastIndex + 9 + index</c>.</summary>
    public static int BeltSlotId(int armorSlotsLastIndex, int index) => armorSlotsLastIndex + 9 + index;

    /// <summary>Backpack attachment slot <paramref name="index"/> (0..3): <c>_armorSlotsLastIndex + 13 + index</c>.</summary>
    public static int BackpackSlotId(int armorSlotsLastIndex, int index) => armorSlotsLastIndex + 13 + index;

    /// <summary>
    /// The vanity inventory slot ids the Vanity view shows (their filter, in slot order): every id of 0..<paramref name="slotCount"/>-1 except
    /// the vanilla armour slots while those are disabled (<paramref name="disableVanillaArmorSlots"/>) and the modded armour slots while they
    /// are not. Null predicates count as false; a negative count gives none.
    /// </summary>
    public static int[] VanitySlotIds(int slotCount, bool disableVanillaArmorSlots, Func<int, bool>? isVanillaArmorSlot,
        Func<int, bool>? isModdedArmorSlot)
    {
        var ids = new List<int>();
        for (int id = 0; id < slotCount; id++)
        {
            if (disableVanillaArmorSlots && isVanillaArmorSlot?.Invoke(id) == true)
            {
                continue;
            }
            if (!disableVanillaArmorSlots && isModdedArmorSlot?.Invoke(id) == true)
            {
                continue;
            }
            ids.Add(id);
        }
        return ids.ToArray();
    }

    /// <summary>
    /// Whether the patches on <c>GuiDialogCharacter.ComposeCharacterTab</c> are exactly what the native tab replaces: at least one patch whose
    /// method is declared by <see cref="TabPatchTypeName"/> and no other foreign patch (BetterUIX's own owners, <see cref="UixBypassedHooks.IsOwn"/>,
    /// are ignored). Another mod's patch there means the native tab would bypass it: the tab is hosted as is instead. Null counts as empty.
    /// </summary>
    public static bool OnlyTheirPatches(IEnumerable<(string? Owner, string? DeclaringType)>? patches)
    {
        bool theirs = false;
        foreach ((string? owner, string? type) in patches ?? Array.Empty<(string?, string?)>())
        {
            if (string.Equals(type, TabPatchTypeName, StringComparison.Ordinal))
            {
                theirs = true;
            }
            else if (!UixBypassedHooks.IsOwn(owner))
            {
                return false;
            }
        }
        return theirs;
    }

    /// <summary>The one-line Warning when the mod is loaded but a member the native tab needs is missing (its tab is then hosted as is).</summary>
    public static string MissingMemberMessage(string? loadedVersion, string member, string configKey, string fileName)
        => $"[BetterUIX] Character window: {ModId} {loadedVersion ?? "(unknown version)"} lacks {member}, which BetterUIX's native version of its "
            + $"Character tab needs (built against {BuiltAgainstVersion}); its own Character tab is shown instead. Set \"{configKey}\": false in "
            + $"{fileName} to silence this.";
}

/// <summary>
/// Which optional slot groups of Overhaul lib legacy compat's Character tab exist (its <c>CharacterSlotsStatus</c>, set from the loaded gear
/// config, plus whether the vanilla armour slots show: <c>!ArmorInventory._disableVanillaArmorSlots</c>). The left and right gear columns
/// and the preview well always show.
/// </summary>
public sealed record UixCombatOverhaulSlotFlags(
    bool VanillaArmor,
    bool Misc,
    bool Belt,
    bool Backpack,
    bool Headgear,
    bool FrontGear,
    bool BackGear,
    bool RightShoulderGear,
    bool LeftShoulderGear,
    bool WaistGear)
{
    /// <summary>Every optional group shown (the playground / showcase sample).</summary>
    public static UixCombatOverhaulSlotFlags All { get; } = new(true, true, true, true, true, true, true, true, true, true);

    /// <summary>Whether gear slot <paramref name="index"/> (0 headgear .. 5 waist) exists; out of range: false.</summary>
    public bool Gear(int index) => index switch
    {
        0 => Headgear,
        1 => FrontGear,
        2 => BackGear,
        3 => RightShoulderGear,
        4 => LeftShoulderGear,
        5 => WaistGear,
        _ => false,
    };

    /// <summary>Whether any gear slot exists (the gear column shows).</summary>
    public bool AnyGear => Headgear || FrontGear || BackGear || RightShoulderGear || LeftShoulderGear || WaistGear;

    /// <summary>Whether the first column shows (vanilla armour in rows 0..2, misc slots in rows 3..5).</summary>
    public bool FirstColumn => VanillaArmor || Misc;

    /// <summary>Whether the attachment row (belt, backpack) shows under the columns.</summary>
    public bool AttachmentRow => Belt || Backpack;
}

/// <summary>
/// The native Overhaul lib legacy compat Character tab (window-relative, unscaled). Slot cells are pitch-sized
/// (<see cref="UixSlotGridDialogLayout.Pitch"/>; the slot's 48 px frame at the cell's top-left); a group that does not exist has empty rects.
/// </summary>
/// <param name="Container">The panel holding the tab (the window content; the environment card lines up with it).</param>
/// <param name="ArmorHead">Vanilla head armour slot (first column, row 0).</param>
/// <param name="ArmorBody">Vanilla body armour slot (row 1).</param>
/// <param name="ArmorLegs">Vanilla legs armour slot (row 2).</param>
/// <param name="Misc">The 3 misc slots (first column, rows 3..5).</param>
/// <param name="LeftSlots">The left gear column (1 x 6 cells).</param>
/// <param name="Well">The player model well (vanilla's <c>insetSlotBounds</c>).</param>
/// <param name="RightSlots">The right gear column (1 x 6 cells).</param>
/// <param name="Gear">The 6 gear slots (last column, row = gear index).</param>
/// <param name="Belt">The 4 belt slots (attachment row, from the left edge).</param>
/// <param name="Backpack">The 4 backpack attachment slots (attachment row, after the belt).</param>
/// <param name="VanityWell">Vanity view: the player model well.</param>
/// <param name="VanityToggle">Vanity view: the band under the well holding the "Hide backpack" switch.</param>
/// <param name="VanityClip">Vanity view: the clip of the scrolling vanity slot grid (<see cref="UixCombatOverhaulTabLayout.VanityColumns"/> pitch cells wide).</param>
/// <param name="VanityScrollbar">Vanity view: the scrollbar lane right of the grid.</param>
public sealed record UixCombatOverhaulTabGeometry(
    UixRect Container,
    UixRect ArmorHead,
    UixRect ArmorBody,
    UixRect ArmorLegs,
    UixRect[] Misc,
    UixRect LeftSlots,
    UixRect Well,
    UixRect RightSlots,
    UixRect[] Gear,
    UixRect[] Belt,
    UixRect[] Backpack,
    UixRect VanityWell,
    UixRect VanityToggle,
    UixRect VanityClip,
    UixRect VanityScrollbar);

/// <summary>
/// Pure geometry of BetterUIX's native version of Overhaul lib legacy compat's Character tab, on one uniform grid inside a panel
/// (<see cref="UixCombatOverhaulTabGeometry.Container"/>): <see cref="EdgeGap"/> from the panel edge to the outer slots on every side, columns
/// <see cref="ColumnGap"/> apart (first column: vanilla armour rows 0..2 and misc rows 3..5; left gear column; the 190 wide model well;
/// right gear column; gear column), all <see cref="ColumnRows"/> rows high, and, <see cref="RowGap"/> below them, the attachment row
/// (the 4 belt slots from the inner left edge, the 4 backpack slots ending on the inner right edge, so both groups keep the edge gap; with
/// every column present they are 20 apart, at least <see cref="ColumnGap"/>). The mod's own layout hard-codes positions (2 px between the first two columns, no gap before the gear column,
/// misc at x 0, backpack row at x 2 / +161). The Vanity view fills the same panel: model well and "Hide backpack" band on the left, the
/// vanity slot grid (<see cref="VanityColumns"/> columns) with its scrollbar on the right, the scrollbar on the panel's inner right edge.
/// The window takes the panel as its content (<see cref="Window"/>), the same size for every tab. All values are unscaled GUI units.
/// </summary>
public static class UixCombatOverhaulTabLayout
{
    /// <summary>Panel edge to the outer slots, on all four sides (compact section role).</summary>
    public const float EdgeGap = UixGapRoles.CompactSection;

    /// <summary>Column to column, around the model well, and belt group to backpack group (compact column role).</summary>
    public const float ColumnGap = UixGapRoles.CompactColumn;

    /// <summary>The columns to the attachment row (compact section role).</summary>
    public const float RowGap = UixGapRoles.CompactSection;

    /// <summary>Rows of every column (and the model well's height in slots).</summary>
    public const int ColumnRows = 6;

    /// <summary>Slots per attachment group (belt, backpack).</summary>
    public const int AttachmentSlots = 4;

    /// <summary>Columns of the Vanity view's slot grid (theirs).</summary>
    public const int VanityColumns = 4;

    /// <summary>Width of the model well (vanilla's <c>insetSlotBounds</c>, <see cref="UixCharacterDialogLayout.InsetWidth"/>).</summary>
    public const float WellWidth = UixCharacterDialogLayout.InsetWidth;

    /// <summary>
    /// Narrowest Vanity view model well (theirs is 174): the panel is widened when the slot grid and scrollbar would leave less (only with
    /// optional columns missing; with every column the Vanity well is 193).
    /// </summary>
    public const float MinVanityWellWidth = 174f;

    private const float Pitch = UixSlotGridDialogLayout.Pitch;
    private const float Slot = UixSlotGridDialogLayout.Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>The visible width of <paramref name="count"/> slots in a row (the last slot's trailing padding excluded).</summary>
    public static float SlotsWidth(int count) => count <= 0 ? 0f : count * Pitch - UixSlotGridDialogLayout.SlotPadding;

    /// <summary>The width of the columns block: optional first column, left column, well, right column, optional gear column.</summary>
    public static float ColumnsWidth(UixCombatOverhaulSlotFlags flags)
    {
        ArgumentNullException.ThrowIfNull(flags);
        float width = Slot + ColumnGap + WellWidth + ColumnGap + Slot;
        if (flags.FirstColumn)
        {
            width += Slot + ColumnGap;
        }
        if (flags.AnyGear)
        {
            width += ColumnGap + Slot;
        }
        return width;
    }

    /// <summary>The visible height of the columns and the model well (<see cref="ColumnRows"/> slots, 303).</summary>
    public static float ColumnsHeight() => SlotsWidth(ColumnRows);

    /// <summary>The narrowest attachment row: the belt group, the backpack group, <see cref="ColumnGap"/> between them when both exist.</summary>
    public static float AttachmentRowWidth(UixCombatOverhaulSlotFlags flags)
    {
        ArgumentNullException.ThrowIfNull(flags);
        float group = SlotsWidth(AttachmentSlots);
        return flags.Belt && flags.Backpack ? group + ColumnGap + group : flags.AttachmentRow ? group : 0f;
    }

    /// <summary>The Vanity view's grid, scrollbar gap and lane: what sits right of the Vanity well plus its <see cref="ColumnGap"/>.</summary>
    public static float VanityGridWidth()
        => ColumnGap + SlotsWidth(VanityColumns) + UixSlotGridDialogLayout.ScrollbarGap + UixSlotGridDialogLayout.ScrollbarWidth;

    /// <summary>
    /// The panel's inner width (inside <see cref="EdgeGap"/>): the widest of the columns, the attachment row and the narrowest Vanity view
    /// (<see cref="MinVanityWellWidth"/> + <see cref="VanityGridWidth"/>, only with <paramref name="vanityTab"/>).
    /// </summary>
    public static float InnerWidth(UixCombatOverhaulSlotFlags flags, bool vanityTab)
    {
        float width = Math.Max(ColumnsWidth(flags), AttachmentRowWidth(flags));
        return vanityTab ? Math.Max(width, MinVanityWellWidth + VanityGridWidth()) : width;
    }

    /// <summary>The panel's inner height: the columns, plus <see cref="RowGap"/> and a slot row when the attachment row exists.</summary>
    public static float InnerHeight(UixCombatOverhaulSlotFlags flags)
    {
        ArgumentNullException.ThrowIfNull(flags);
        return ColumnsHeight() + (flags.AttachmentRow ? RowGap + Slot : 0f);
    }

    /// <summary>The panel size: the inner size plus <see cref="EdgeGap"/> on every side (442 x 381 with every group).</summary>
    public static (float Width, float Height) ContainerSize(UixCombatOverhaulSlotFlags flags, bool vanityTab)
        => (InnerWidth(flags, vanityTab) + 2f * EdgeGap, InnerHeight(flags) + 2f * EdgeGap);

    /// <summary>
    /// The tab with its panel's top-left at (<paramref name="x"/>, <paramref name="y"/>). Rows are left-aligned on the panel's inner left
    /// edge; columns that do not exist take no room (the ones after them move left); gear slot i sits in row i whether the earlier gear
    /// slots exist or not (their positions stay put).
    /// </summary>
    public static UixCombatOverhaulTabGeometry Compute(UixCombatOverhaulSlotFlags flags, float x, float y, bool vanityTab)
    {
        ArgumentNullException.ThrowIfNull(flags);
        (float width, float height) = ContainerSize(flags, vanityTab);
        var container = new UixRect(x, y, width, height);
        float left = x + EdgeGap;
        float top = y + EdgeGap;
        float innerRight = container.Right - EdgeGap;
        float innerBottom = container.Bottom - EdgeGap;
        UixRect Cell(float cx, int row) => new(cx, top + row * Pitch, Pitch, Pitch);

        float cursor = left;
        UixRect head = default, body = default, legs = default;
        var misc = new UixRect[3];
        if (flags.FirstColumn)
        {
            if (flags.VanillaArmor)
            {
                head = Cell(cursor, 0);
                body = Cell(cursor, 1);
                legs = Cell(cursor, 2);
            }
            if (flags.Misc)
            {
                for (int i = 0; i < misc.Length; i++)
                {
                    misc[i] = Cell(cursor, 3 + i);
                }
            }
            cursor += Slot + ColumnGap;
        }
        var leftSlots = new UixRect(cursor, top, Pitch, ColumnRows * Pitch);
        cursor += Slot + ColumnGap;
        var well = new UixRect(cursor, top, WellWidth, ColumnsHeight());
        cursor = well.Right + ColumnGap;
        var rightSlots = new UixRect(cursor, top, Pitch, ColumnRows * Pitch);
        cursor += Slot + ColumnGap;
        var gear = new UixRect[ColumnRows];
        if (flags.AnyGear)
        {
            for (int i = 0; i < gear.Length; i++)
            {
                gear[i] = flags.Gear(i) ? Cell(cursor, i) : default;
            }
        }

        var belt = new UixRect[AttachmentSlots];
        var backpack = new UixRect[AttachmentSlots];
        if (flags.AttachmentRow)
        {
            float rowY = top + ColumnsHeight() + RowGap;
            float rowX = left;
            if (flags.Belt)
            {
                for (int i = 0; i < AttachmentSlots; i++)
                {
                    belt[i] = new UixRect(rowX + i * Pitch, rowY, Pitch, Pitch);
                }
            }
            if (flags.Backpack)
            {
                // After the belt: flush with the inner right edge (the edge gap on that side too); alone: from the left edge.
                rowX = flags.Belt ? innerRight - SlotsWidth(AttachmentSlots) : left;
                for (int i = 0; i < AttachmentSlots; i++)
                {
                    backpack[i] = new UixRect(rowX + i * Pitch, rowY, Pitch, Pitch);
                }
            }
        }

        // Vanity view: the scrollbar lane on the inner right edge, the grid a scrollbar gap left of it, the well fills the rest; the
        // "Hide backpack" band is a slot row high at the bottom (the attachment row's line), the well above it a row gap apart.
        float innerHeight = innerBottom - top;
        var scrollbar = new UixRect(innerRight - UixSlotGridDialogLayout.ScrollbarWidth, top, UixSlotGridDialogLayout.ScrollbarWidth, innerHeight);
        float gridX = scrollbar.X - UixSlotGridDialogLayout.ScrollbarGap - SlotsWidth(VanityColumns);
        var clip = new UixRect(gridX, top, VanityColumns * Pitch, innerHeight);
        float wellWidth = Math.Max(0f, gridX - ColumnGap - left);
        var toggle = new UixRect(left, innerBottom - Slot, wellWidth, Slot);
        var vanityWell = new UixRect(left, top, wellWidth, Math.Max(0f, toggle.Y - RowGap - top));

        return new UixCombatOverhaulTabGeometry(container, head, body, legs, misc, leftSlots, well, rightSlots, gear, belt, backpack,
            vanityWell, toggle, clip, scrollbar);
    }

    /// <summary>
    /// The character window for the native tab and the tab itself: the window's content is exactly the panel (at least vanilla's mod tab width
    /// plus the bleed, <see cref="UixCharacterDialogLayout.ComputeForContent"/>, for the other tabs; the panel then sits at the content's left
    /// and the environment card follows the panel through <see cref="UixCharacterDialogGeometry.Column"/>). Every tab uses this window size.
    /// </summary>
    public static (UixCharacterDialogGeometry Window, UixCombatOverhaulTabGeometry Tab) Window(float tabsHeight, bool showArmorSlots,
        UixCombatOverhaulSlotFlags flags, bool vanityTab)
    {
        (float width, float height) = ContainerSize(flags, vanityTab);
        float contentWidth = Math.Max(width, UixCharacterDialogLayout.ModTabContentWidth + 2f * UixCharacterDialogLayout.VanillaTabBleed);
        UixCharacterDialogGeometry g = UixCharacterDialogLayout.ComputeForContent(tabsHeight, showArmorSlots, contentWidth, height);
        UixCombatOverhaulTabGeometry tab = Compute(flags, g.Content.X, g.Content.Y, vanityTab);
        return (g with { Column = tab.Container }, tab);
    }

    /// <summary>
    /// How far the Vanity grid of <paramref name="slotCount"/> slots scrolls in a clip <paramref name="clipHeight"/> high: the grid's visible
    /// height (rows x pitch minus the last row's padding) minus the clip, at least 0. Non-finite or negative input counts as 0.
    /// </summary>
    public static float VanityMaxScroll(int slotCount, float clipHeight)
    {
        float content = VanityContentHeight(slotCount);
        float clip = float.IsFinite(clipHeight) ? Math.Max(0f, clipHeight) : 0f;
        return Math.Max(0f, content - clip);
    }

    /// <summary>The visible height of the Vanity grid of <paramref name="slotCount"/> slots (0 for none).</summary>
    public static float VanityContentHeight(int slotCount)
        => slotCount <= 0 ? 0f : SlotsWidth(UixSlotGridDialogLayout.RowsFor(slotCount, VanityColumns));

    /// <summary>A Vanity scroll offset clamped to 0..<see cref="VanityMaxScroll"/> (NaN: 0).</summary>
    public static float ClampVanityScroll(float offset, int slotCount, float clipHeight)
        => float.IsNaN(offset) ? 0f : Math.Clamp(offset, 0f, VanityMaxScroll(slotCount, clipHeight));
}
