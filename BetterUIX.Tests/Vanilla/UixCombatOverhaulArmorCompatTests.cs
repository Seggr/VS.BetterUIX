using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixCombatOverhaulArmorCompat"/>: names, flags, slot ids (their <c>ArmorInventory.IndexFromArmorType</c> formula), modes, attack
/// tier, the stat texts exactly like their <c>GuiDialogPatches.SetStatsValues</c> (Overhaul lib legacy compat 1.2.18), the damage legend split,
/// the mode hover text, the patch check and the missing-member warning of BetterUIX's native version of the mod's Armor tab.
/// </summary>
public class UixCombatOverhaulArmorCompatTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    // ---------- Names ----------

    [Fact]
    public void ModIdentity_SameModAsTheCharacterTab()
    {
        Assert.Equal("overhaulliblegacycompat", UixCombatOverhaulArmorCompat.ModId);
        Assert.Equal(UixCombatOverhaulCompat.ModId, UixCombatOverhaulArmorCompat.ModId);
        Assert.Equal("1.2.18", UixCombatOverhaulArmorCompat.BuiltAgainstVersion);
        Assert.Equal(UixCombatOverhaulCompat.BuiltAgainstVersion, UixCombatOverhaulArmorCompat.BuiltAgainstVersion);
    }

    [Fact]
    public void MemberNames_Theirs()
    {
        Assert.Equal("CombatOverhaul.Integration.GuiDialogPatches", UixCombatOverhaulArmorCompat.GuiPatchesTypeName);
        Assert.Equal("composeArmorTab", UixCombatOverhaulArmorCompat.ComposeMethodName);
        Assert.Equal("SetStatsValues", UixCombatOverhaulArmorCompat.SetStatsValuesMethodName);
        Assert.Equal("ToggleBodyPartsMultipliers", UixCombatOverhaulArmorCompat.ToggleModeMethodName);
        Assert.Equal("GetCalcTypeText", UixCombatOverhaulArmorCompat.CalcTypeTextMethodName);
        Assert.Equal("GetCalcTypeHoverText", UixCombatOverhaulArmorCompat.CalcTypeHoverTextMethodName);
        Assert.Equal("AddSlot", UixCombatOverhaulArmorCompat.AddSlotMethodName);
        Assert.Equal("AddSlotHere", UixCombatOverhaulArmorCompat.AddSlotHereMethodName);
        Assert.Equal("_currentAttackTier", UixCombatOverhaulArmorCompat.AttackTierFieldName);
        Assert.Equal("_calculationType", UixCombatOverhaulArmorCompat.CalculationTypeFieldName);
        Assert.Equal("CombatOverhaul.Armor.ArmorInventory", UixCombatOverhaulArmorCompat.ArmorInventoryTypeName);
        Assert.Equal(UixCombatOverhaulCompat.ArmorInventoryTypeName, UixCombatOverhaulArmorCompat.ArmorInventoryTypeName);
        Assert.Equal("_disableVanillaArmorSlots", UixCombatOverhaulArmorCompat.DisableVanillaArmorFieldName);
        Assert.Equal("IndexFromArmorType", UixCombatOverhaulArmorCompat.IndexFromArmorTypeMethodName);
        Assert.Equal("OnSlotModified", UixCombatOverhaulArmorCompat.SlotModifiedEventName);
        Assert.Equal("CombatOverhaul.Armor.ArmorLayers", UixCombatOverhaulArmorCompat.ArmorLayersTypeName);
        Assert.Equal("CombatOverhaul.DamageSystems.DamageZone", UixCombatOverhaulArmorCompat.DamageZoneTypeName);
        Assert.Equal("CombatOverhaul.Integration.DamageReceivedCalculationType", UixCombatOverhaulArmorCompat.CalculationTypeTypeName);
        Assert.Equal("CombatOverhaul.DamageSystems.PlayerDamageModelBehavior", UixCombatOverhaulArmorCompat.DamageModelTypeName);
        Assert.Equal("GetDamageReductionFactor", UixCombatOverhaulArmorCompat.DamageReductionMethodName);
        Assert.Equal("character", UixCombatOverhaulArmorCompat.CharacterInventoryCode);
    }

    [Fact]
    public void Counts_AndTierRange()
    {
        Assert.Equal(8, UixCombatOverhaulArmorCompat.Zones);
        Assert.Equal(3, UixCombatOverhaulArmorCompat.Layers);
        Assert.Equal(3, UixCombatOverhaulArmorCompat.StatColumns);
        Assert.Equal(15, UixCombatOverhaulArmorCompat.FirstArmorSlotId);
        Assert.Equal(0, UixCombatOverhaulArmorCompat.MinTier);
        Assert.Equal(12, UixCombatOverhaulArmorCompat.MaxTier);
        Assert.Equal(1, UixCombatOverhaulArmorCompat.TierStep);
        Assert.Equal(1, UixCombatOverhaulArmorCompat.DefaultTier);
    }

    [Fact]
    public void LangKeys_Theirs()
    {
        Assert.Equal("charactertab-armor", UixCombatOverhaulArmorCompat.TabLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-tier", UixCombatOverhaulArmorCompat.TierLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-tier-hint", UixCombatOverhaulArmorCompat.TierHintLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-legend-left", UixCombatOverhaulArmorCompat.LegendLeftLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-legend-left-hint", UixCombatOverhaulArmorCompat.LegendLeftHintLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-legend-middle", UixCombatOverhaulArmorCompat.LegendMiddleLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-legend-middle-hint", UixCombatOverhaulArmorCompat.LegendMiddleHintLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-legend-right", UixCombatOverhaulArmorCompat.LegendRightLangKey);
        Assert.Equal("combatoverhaul:armor-inventory-dialog-attack-legend-right-hint", UixCombatOverhaulArmorCompat.LegendRightHintLangKey);
    }

    [Fact]
    public void ZoneLangKeys_EightInRowOrder()
    {
        Assert.Equal(new[]
        {
            "combatoverhaul:armor-inventory-dialog-head", "combatoverhaul:armor-inventory-dialog-face", "combatoverhaul:armor-inventory-dialog-neck",
            "combatoverhaul:armor-inventory-dialog-torso", "combatoverhaul:armor-inventory-dialog-arms", "combatoverhaul:armor-inventory-dialog-hands",
            "combatoverhaul:armor-inventory-dialog-legs", "combatoverhaul:armor-inventory-dialog-feet",
        }, UixCombatOverhaulArmorCompat.ZoneLangKeys);
        Assert.Equal(UixCombatOverhaulArmorCompat.Zones, UixCombatOverhaulArmorCompat.ZoneLangKeys.Count);
        Assert.Equal(8, UixCombatOverhaulArmorCompat.ZoneLangKeys.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void ZoneLangKeys_ReadOnly()
    {
        var list = Assert.IsAssignableFrom<IList<string>>(UixCombatOverhaulArmorCompat.ZoneLangKeys);
        Assert.Throws<NotSupportedException>(() => list[0] = "x");
    }

    /// <summary>Their <c>SetStatsValues</c>: column 1 = <c>(EnumDamageType)4</c> (piercing), column 2 = 3 (slashing), column 3 = 2 (blunt).</summary>
    [Fact]
    public void StatDamageTypes_PiercingSlashingBlunt()
    {
        Assert.Equal(new[] { 4, 3, 2 }, UixCombatOverhaulArmorCompat.StatDamageTypes);
        Assert.Equal(UixCombatOverhaulArmorCompat.StatColumns, UixCombatOverhaulArmorCompat.StatDamageTypes.Count);
        Assert.Equal(4, (int)Vintagestory.API.Common.EnumDamageType.PiercingAttack);
        Assert.Equal(3, (int)Vintagestory.API.Common.EnumDamageType.SlashingAttack);
        Assert.Equal(2, (int)Vintagestory.API.Common.EnumDamageType.BluntAttack);
    }

    // ---------- Flags ----------

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 8)]
    [InlineData(4, 16)]
    [InlineData(5, 32)]
    [InlineData(6, 64)]
    [InlineData(7, 128)]
    [InlineData(-1, 0)]
    [InlineData(8, 0)]
    [InlineData(int.MinValue, 0)]
    [InlineData(int.MaxValue, 0)]
    public void ZoneFlag_TheirDamageZone(int zone, int expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.ZoneFlag(zone));
    }

    [Theory]
    [InlineData(0, 4)] // Outer
    [InlineData(1, 2)] // Middle
    [InlineData(2, 1)] // Skin
    [InlineData(-1, 0)]
    [InlineData(3, 0)]
    [InlineData(int.MinValue, 0)]
    public void ColumnLayerFlag_TheirArmorLayers(int column, int expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.ColumnLayerFlag(column));
    }

    // ---------- Slot ids ----------

    [Theory]
    [InlineData(0, 0, 31)] // Head, Outer
    [InlineData(0, 1, 23)] // Head, Middle
    [InlineData(0, 2, 15)] // Head, Skin: their first armour slot
    [InlineData(7, 2, 22)] // Feet, Skin
    [InlineData(7, 0, 38)] // Feet, Outer: the last armour slot
    [InlineData(3, 1, 26)] // Torso, Middle
    public void SlotId_Examples(int zone, int column, int expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.SlotId(zone, column));
    }

    /// <summary>Their <c>IndexFromArmorType</c>: <c>_vanillaSlots + layerIndex * 8 + zoneIndex</c>, layer index Skin 0, Middle 1, Outer 2.</summary>
    [Fact]
    public void SlotId_TheirFormula_ForEveryCell()
    {
        for (int zone = 0; zone < 8; zone++)
        {
            for (int column = 0; column < 3; column++)
            {
                int layerIndex = UixCombatOverhaulArmorCompat.ColumnLayerFlag(column) switch { 1 => 0, 2 => 1, 4 => 2, _ => -1 };
                Assert.Equal(15 + layerIndex * 8 + zone, UixCombatOverhaulArmorCompat.SlotId(zone, column));
            }
        }
    }

    [Fact]
    public void SlotId_EveryCellDistinct_15To38()
    {
        int[] ids = Enumerable.Range(0, 8).SelectMany(z => Enumerable.Range(0, 3).Select(c => UixCombatOverhaulArmorCompat.SlotId(z, c))).ToArray();
        Assert.Equal(24, ids.Length);
        Assert.Equal(Enumerable.Range(15, 24), ids.OrderBy(i => i));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(8, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 3)]
    [InlineData(-1, -1)]
    [InlineData(int.MaxValue, int.MaxValue)]
    [InlineData(int.MinValue, 1)]
    public void SlotId_OutOfRange_MinusOne(int zone, int column)
    {
        Assert.Equal(-1, UixCombatOverhaulArmorCompat.SlotId(zone, column));
    }

    // ---------- Modes ----------

    [Fact]
    public void DamageMode_TheirValues()
    {
        Assert.Equal(0, (int)UixCombatOverhaulDamageMode.OnlyArmor);
        Assert.Equal(1, (int)UixCombatOverhaulDamageMode.WithBodyParts);
        Assert.Equal(2, (int)UixCombatOverhaulDamageMode.HitChance);
        Assert.Equal(3, (int)UixCombatOverhaulDamageMode.Average);
        // Their enum names (the lang keys use them); their TypesNumber sentinel is not a mode.
        Assert.Equal(new[] { "OnlyArmor", "WithBodyParts", "HitChance", "Average" }, Enum.GetNames<UixCombatOverhaulDamageMode>());
    }

    [Fact]
    public void Modes_CycleOrder()
    {
        Assert.Equal(new[]
        {
            UixCombatOverhaulDamageMode.OnlyArmor, UixCombatOverhaulDamageMode.WithBodyParts, UixCombatOverhaulDamageMode.HitChance,
            UixCombatOverhaulDamageMode.Average,
        }, UixCombatOverhaulArmorCompat.Modes);
    }

    [Theory]
    [InlineData(0, UixCombatOverhaulDamageMode.OnlyArmor)]
    [InlineData(1, UixCombatOverhaulDamageMode.WithBodyParts)]
    [InlineData(2, UixCombatOverhaulDamageMode.HitChance)]
    [InlineData(3, UixCombatOverhaulDamageMode.Average)]
    [InlineData(4, UixCombatOverhaulDamageMode.OnlyArmor)] // their TypesNumber
    [InlineData(-1, UixCombatOverhaulDamageMode.OnlyArmor)]
    [InlineData(int.MaxValue, UixCombatOverhaulDamageMode.OnlyArmor)]
    [InlineData(int.MinValue, UixCombatOverhaulDamageMode.OnlyArmor)]
    public void ModeFromValue(int value, UixCombatOverhaulDamageMode expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.ModeFromValue(value));
    }

    [Theory]
    [InlineData(UixCombatOverhaulDamageMode.OnlyArmor, UixCombatOverhaulDamageMode.WithBodyParts)]
    [InlineData(UixCombatOverhaulDamageMode.WithBodyParts, UixCombatOverhaulDamageMode.HitChance)]
    [InlineData(UixCombatOverhaulDamageMode.HitChance, UixCombatOverhaulDamageMode.Average)]
    [InlineData(UixCombatOverhaulDamageMode.Average, UixCombatOverhaulDamageMode.OnlyArmor)]
    [InlineData((UixCombatOverhaulDamageMode)4, UixCombatOverhaulDamageMode.WithBodyParts)] // out of range counts as OnlyArmor
    [InlineData((UixCombatOverhaulDamageMode)(-7), UixCombatOverhaulDamageMode.WithBodyParts)]
    public void NextMode_TheirButtonCycle(UixCombatOverhaulDamageMode mode, UixCombatOverhaulDamageMode expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.NextMode(mode));
    }

    [Fact]
    public void NextMode_FourStepsComeBack()
    {
        foreach (UixCombatOverhaulDamageMode start in UixCombatOverhaulArmorCompat.Modes)
        {
            UixCombatOverhaulDamageMode m = start;
            var seen = new HashSet<UixCombatOverhaulDamageMode>();
            for (int i = 0; i < 4; i++)
            {
                seen.Add(m);
                m = UixCombatOverhaulArmorCompat.NextMode(m);
            }
            Assert.Equal(start, m);
            Assert.Equal(4, seen.Count);
        }
    }

    [Theory]
    [InlineData(UixCombatOverhaulDamageMode.OnlyArmor, "OnlyArmor")]
    [InlineData(UixCombatOverhaulDamageMode.WithBodyParts, "WithBodyParts")]
    [InlineData(UixCombatOverhaulDamageMode.HitChance, "HitChance")]
    [InlineData(UixCombatOverhaulDamageMode.Average, "Average")]
    [InlineData((UixCombatOverhaulDamageMode)4, "OnlyArmor")]
    public void ModeLangKeys_TheirEnumNames(UixCombatOverhaulDamageMode mode, string name)
    {
        Assert.Equal("combatoverhaul:armor-inventory-calctype-" + name, UixCombatOverhaulArmorCompat.ModeLangKey(mode));
        Assert.Equal("combatoverhaul:armor-inventory-calctype-hint-" + name, UixCombatOverhaulArmorCompat.ModeHintLangKey(mode));
    }

    // ---------- Attack tier ----------

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(12, 12)]
    [InlineData(13, 12)]
    [InlineData(-1, 0)]
    [InlineData(int.MaxValue, 12)]
    [InlineData(int.MinValue, 0)]
    public void ClampTier(int tier, int expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.ClampTier(tier));
    }

    [Theory]
    [InlineData(float.NaN, 1)]
    [InlineData(0f, 0)]
    [InlineData(3f, 3)]
    [InlineData(2.4f, 2)]
    [InlineData(2.5f, 3)]   // half away from zero
    [InlineData(3.5f, 4)]   // not banker's rounding
    [InlineData(2.6f, 3)]
    [InlineData(11.5f, 12)]
    [InlineData(12.4f, 12)]
    [InlineData(12.6f, 12)]
    [InlineData(-0.4f, 0)]
    [InlineData(-0.5f, 0)]
    [InlineData(-3f, 0)]
    [InlineData(1e9f, 12)]
    [InlineData(-1e9f, 0)]
    [InlineData(float.PositiveInfinity, 12)]
    [InlineData(float.NegativeInfinity, 0)]
    [InlineData(float.MaxValue, 12)]
    [InlineData(float.MinValue, 0)]
    public void TierFromSlider(float value, int expected)
    {
        Assert.Equal(expected, UixCombatOverhaulArmorCompat.TierFromSlider(value));
    }

    // ---------- Stat texts (their SetStatsValues) ----------

    [Fact]
    public void FormatStats_OnlyArmor_OneMinusFactor_WholePercent()
    {
        Assert.Equal(new[] { "62%", "58%", "41%" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0.38f, 0.42f, 0.59f, EnUs));
        Assert.Equal(new[] { "0%", "0%", "0%" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 1f, 1f, 1f, EnUs));
        Assert.Equal(new[] { "100%", "75%", "-20%" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0f, 0.25f, 1.2f, EnUs));
    }

    [Fact]
    public void FormatStats_WithBodyParts_FactorAsIs_WholePercent()
    {
        Assert.Equal(new[] { "38%", "42%", "59%" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.WithBodyParts, 0.38f, 0.42f, 0.59f, EnUs));
        Assert.Equal(new[] { "150%", "0%", "100%" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.WithBodyParts, 1.5f, 0f, 1f, EnUs));
    }

    [Fact]
    public void FormatStats_Average_FactorAsIs_OneDecimal()
    {
        Assert.Equal(new[] { "12.3%", "50.0%", "100.0%" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.Average, 0.123f, 0.5f, 1f, EnUs));
    }

    /// <summary>Their HitChance case writes only column 2 (the slashing factor, <c>num3</c>), P1; columns 1 and 3 empty.</summary>
    [Fact]
    public void FormatStats_HitChance_OnlyTheMiddleColumn_Slashing_OneDecimal()
    {
        Assert.Equal(new[] { "", "25.6%", "" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.HitChance, 0.1f, 0.256f, 0.9f, EnUs));
        Assert.Equal(new[] { "", "0.0%", "" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.HitChance, 0.7f, 0f, 0.7f, EnUs));
    }

    [Fact]
    public void FormatStats_OutOfRangeMode_IsOnlyArmor()
    {
        Assert.Equal(UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0.38f, 0.42f, 0.59f, EnUs),
            UixCombatOverhaulArmorCompat.FormatStats((UixCombatOverhaulDamageMode)4, 0.38f, 0.42f, 0.59f, EnUs));
        Assert.Equal(UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0.38f, 0.42f, 0.59f, EnUs),
            UixCombatOverhaulArmorCompat.FormatStats((UixCombatOverhaulDamageMode)(-1), 0.38f, 0.42f, 0.59f, EnUs));
    }

    [Fact]
    public void FormatStats_Invariant_UsesTheProvidersPercentPattern()
    {
        Assert.Equal(new[] { "62 %", "58 %", "41 %" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0.38f, 0.42f, 0.59f, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "12.3 %", "50.0 %", "100.0 %" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.Average, 0.123f, 0.5f, 1f, CultureInfo.InvariantCulture));
        Assert.Equal(new[] { "", "25.6 %", "" },
            UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.HitChance, 0.1f, 0.256f, 0.9f, CultureInfo.InvariantCulture));
    }

    /// <summary>A null provider is the current culture, like their interpolated strings.</summary>
    [Fact]
    public void FormatStats_NullProvider_CurrentCulture()
    {
        CultureInfo saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = EnUs;
            Assert.Equal(new[] { "62%", "58%", "41%" },
                UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0.38f, 0.42f, 0.59f));
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Assert.Equal(new[] { "62 %", "58 %", "41 %" },
                UixCombatOverhaulArmorCompat.FormatStats(UixCombatOverhaulDamageMode.OnlyArmor, 0.38f, 0.42f, 0.59f));
        }
        finally
        {
            CultureInfo.CurrentCulture = saved;
        }
    }

    [Theory]
    [InlineData(UixCombatOverhaulDamageMode.OnlyArmor)]
    [InlineData(UixCombatOverhaulDamageMode.WithBodyParts)]
    [InlineData(UixCombatOverhaulDamageMode.HitChance)]
    [InlineData(UixCombatOverhaulDamageMode.Average)]
    public void FormatStats_AlwaysThreeColumns_FreshArray(UixCombatOverhaulDamageMode mode)
    {
        string[] a = UixCombatOverhaulArmorCompat.FormatStats(mode, 0.5f, 0.5f, 0.5f, EnUs);
        Assert.Equal(UixCombatOverhaulArmorCompat.StatColumns, a.Length);
        Assert.All(a, s => Assert.NotNull(s));
        a[1] = "changed";
        Assert.NotEqual("changed", UixCombatOverhaulArmorCompat.FormatStats(mode, 0.5f, 0.5f, 0.5f, EnUs)[1]);
    }

    // ---------- Damage legend ----------

    [Fact]
    public void SplitDamageLegend_TheirEnglishSpacing_ThreeHeaders()
    {
        Assert.Equal(new[] { "Piercing", "Slashing", "Blunt" }, UixCombatOverhaulArmorCompat.SplitDamageLegend("Piercing  Slashing  Blunt"));
        Assert.Equal(new[] { "Piercing", "Slashing", "Blunt" },
            UixCombatOverhaulArmorCompat.SplitDamageLegend("   Piercing      Slashing        Blunt   "));
        Assert.Equal(new[] { "Stich", "Hieb", "Wucht" }, UixCombatOverhaulArmorCompat.SplitDamageLegend("Stich\t\tHieb  Wucht"));
    }

    [Fact]
    public void SplitDamageLegend_MultiWordHeaders_KeepTheirSingleSpaces()
    {
        Assert.Equal(new[] { "Pierce dmg", "Slash dmg", "Blunt dmg" }, UixCombatOverhaulArmorCompat.SplitDamageLegend("Pierce dmg  Slash dmg  Blunt dmg"));
    }

    [Theory]
    [InlineData("Piercing Slashing Blunt", "Piercing Slashing Blunt")] // single spaces: not split
    [InlineData("  Piercing  Slashing  ", "Piercing  Slashing")]       // two parts
    [InlineData("A  B  C  D", "A  B  C  D")]                           // four parts
    [InlineData("Damage", "Damage")]
    [InlineData("", "")]
    [InlineData("    ", "")]
    [InlineData(null, "")]
    public void SplitDamageLegend_NotThree_OneTrimmedHeader(string? text, string expected)
    {
        Assert.Equal(new[] { expected }, UixCombatOverhaulArmorCompat.SplitDamageLegend(text));
    }

    // ---------- Mode hover text ----------

    [Fact]
    public void ModeHoverText_HintsBlankLineApart_NoTrailingLines()
    {
        // Their GetCalcTypeHoverText: AppendLine(hint) + AppendLine() per mode.
        Assert.Equal("Armor hint\n\nReceived hint\n\nHit hint\n\nAverage hint",
            UixCombatOverhaulArmorCompat.ModeHoverText(new[] { "Armor hint\r\n", "Received hint", " Hit hint ", "Average hint\n" }));
    }

    [Fact]
    public void ModeHoverText_SkipsNullAndEmpty()
    {
        Assert.Equal("a\n\nb", UixCombatOverhaulArmorCompat.ModeHoverText(new[] { null, "a", "", "  ", "b", null }));
        Assert.Equal("", UixCombatOverhaulArmorCompat.ModeHoverText(Array.Empty<string?>()));
        Assert.Equal("", UixCombatOverhaulArmorCompat.ModeHoverText(new string?[] { null, " " }));
    }

    [Fact]
    public void ModeHoverText_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixCombatOverhaulArmorCompat.ModeHoverText(null!));
    }

    // ---------- Patch check ----------

    [Fact]
    public void NoForeignPatches_NoneOrNull_True()
    {
        Assert.True(UixCombatOverhaulArmorCompat.NoForeignPatches(null));
        Assert.True(UixCombatOverhaulArmorCompat.NoForeignPatches(Array.Empty<string?>()));
        Assert.True(UixCombatOverhaulArmorCompat.NoForeignPatches(new List<string?>()));
    }

    [Fact]
    public void NoForeignPatches_OwnOnly_True()
    {
        Assert.True(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "betteruix.vanilla" }));
        Assert.True(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "BetterUIX.Vanilla", "betteruix.other" }));
    }

    [Fact]
    public void NoForeignPatches_AnyForeign_False()
    {
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "someothermod" }));
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "betteruix.vanilla", "someothermod" }));
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "someothermod", "betteruix.vanilla" }));
        // Their own Harmony id on their own handler would also be foreign: the native tab would bypass it.
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { UixCombatOverhaulCompat.HarmonyOwner }));
        // BetterMods is a separate mod (UixBypassedHooks.IsOwn) and a patch without an owner cannot be told apart from a foreign one.
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "bettermods" }));
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new string?[] { null }));
        Assert.False(UixCombatOverhaulArmorCompat.NoForeignPatches(new[] { "" }));
    }

    // ---------- Missing member warning ----------

    [Fact]
    public void MissingMemberMessage_NamesModVersionMemberAndSwitch()
    {
        string m = UixCombatOverhaulArmorCompat.MissingMemberMessage("1.3.0", "GuiDialogPatches._calculationType",
            UixVanillaUiConfigJson.ReplaceCombatOverhaulArmorTabKey, "betteruix-vanilla.json");
        Assert.Equal(
            "[BetterUIX] Character window: overhaulliblegacycompat 1.3.0 lacks GuiDialogPatches._calculationType, which BetterUIX's native version of its "
            + "Armor tab needs (built against 1.2.18); its own Armor tab is shown instead. Set \"ReplaceCombatOverhaulArmorTab\": false in "
            + "betteruix-vanilla.json to silence this.", m);
        Assert.DoesNotContain('\n', m);
    }

    [Fact]
    public void MissingMemberMessage_NullVersion_Unknown()
    {
        string m = UixCombatOverhaulArmorCompat.MissingMemberMessage(null, "X", "K", "f.json");
        Assert.Contains("overhaulliblegacycompat (unknown version) lacks X", m);
        Assert.Contains("Set \"K\": false in f.json", m);
    }
}
