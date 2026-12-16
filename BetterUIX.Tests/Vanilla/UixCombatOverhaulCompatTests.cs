using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixCombatOverhaulCompat"/>: names, slot id formulas, the vanity slot filter, the patch check and the missing-member warning of
/// BetterUIX's native version of Overhaul lib legacy compat 1.2.18's Character tab.
/// </summary>
public class UixCombatOverhaulCompatTests
{
    private const string Theirs = UixCombatOverhaulCompat.TabPatchTypeName;

    // ---------- Names ----------

    [Fact]
    public void ModIdentity()
    {
        Assert.Equal("overhaulliblegacycompat", UixCombatOverhaulCompat.ModId);
        Assert.Equal("1.2.18", UixCombatOverhaulCompat.BuiltAgainstVersion);
        Assert.Equal("CombatOverhaul.Integration.CharacterTabPatch", UixCombatOverhaulCompat.TabPatchTypeName);
        Assert.Equal("GuiDialogCharacter_ComposeCharacterTab", UixCombatOverhaulCompat.ComposePrefixName);
        Assert.Equal("combatoverhaul:vanity", UixCombatOverhaulCompat.VanityInventoryCode);
    }

    [Fact]
    public void SlotsStatusPropertyNames_TheirSpellingAndOrder()
    {
        Assert.Equal(new[] { "Misc", "Belt", "Backpack", "Headgear", "FrontGear", "BackGear", "RightShoulderGear", "LeftShoulderGear", "WaistHear" },
            UixCombatOverhaulCompat.SlotsStatusPropertyNames);
    }

    // ---------- Element keys ----------

    [Fact]
    public void FixedKeys_TheirNames()
    {
        Assert.Equal("armorSlotsHead", UixCombatOverhaulCompat.ArmorHeadKey);
        Assert.Equal("armorSlotsBody", UixCombatOverhaulCompat.ArmorBodyKey);
        Assert.Equal("armorSlotsLegs", UixCombatOverhaulCompat.ArmorLegsKey);
        Assert.Equal("leftSlots", UixCombatOverhaulCompat.LeftSlotsKey);
        Assert.Equal("rightSlots", UixCombatOverhaulCompat.RightSlotsKey);
        Assert.Equal("vanitySlots", UixCombatOverhaulCompat.VanitySlotsKey);
        Assert.Equal("scrollbar", UixCombatOverhaulCompat.VanityScrollbarKey);
    }

    [Theory]
    [InlineData(0, "miscSlot1", "gearSlots1", "additionalSlots10", "additionalSlots20")]
    [InlineData(1, "miscSlot2", "gearSlots2", "additionalSlots11", "additionalSlots21")]
    [InlineData(2, "miscSlot3", "gearSlots3", "additionalSlots12", "additionalSlots22")]
    [InlineData(3, "miscSlot4", "gearSlots4", "additionalSlots13", "additionalSlots23")]
    public void KeyHelpers(int index, string misc, string gear, string belt, string backpack)
    {
        Assert.Equal(misc, UixCombatOverhaulCompat.MiscSlotKey(index));
        Assert.Equal(gear, UixCombatOverhaulCompat.GearSlotKey(index));
        Assert.Equal(belt, UixCombatOverhaulCompat.BeltSlotKey(index));
        Assert.Equal(backpack, UixCombatOverhaulCompat.BackpackSlotKey(index));
    }

    [Fact]
    public void KeyHelpers_GearUpToSix_AllDistinct()
    {
        Assert.Equal("gearSlots6", UixCombatOverhaulCompat.GearSlotKey(5));
        string[] keys = Enumerable.Range(0, 3).Select(UixCombatOverhaulCompat.MiscSlotKey)
            .Concat(Enumerable.Range(0, 6).Select(UixCombatOverhaulCompat.GearSlotKey))
            .Concat(Enumerable.Range(0, 4).Select(UixCombatOverhaulCompat.BeltSlotKey))
            .Concat(Enumerable.Range(0, 4).Select(UixCombatOverhaulCompat.BackpackSlotKey))
            .Concat(new[]
            {
                UixCombatOverhaulCompat.ArmorHeadKey, UixCombatOverhaulCompat.ArmorBodyKey, UixCombatOverhaulCompat.ArmorLegsKey,
                UixCombatOverhaulCompat.LeftSlotsKey, UixCombatOverhaulCompat.RightSlotsKey, UixCombatOverhaulCompat.VanitySlotsKey,
                UixCombatOverhaulCompat.VanityScrollbarKey,
            })
            .ToArray();
        Assert.Equal(keys.Length, keys.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void LangKeys_CountsAndDomains()
    {
        Assert.Equal(6, UixCombatOverhaulCompat.GearLangKeys.Count);
        Assert.Equal(4, UixCombatOverhaulCompat.BeltLangKeys.Count);
        Assert.Equal(4, UixCombatOverhaulCompat.BackpackLangKeys.Count);
        Assert.All(UixCombatOverhaulCompat.GearLangKeys.Concat(UixCombatOverhaulCompat.BeltLangKeys).Concat(UixCombatOverhaulCompat.BackpackLangKeys),
            k => Assert.StartsWith("combatoverhaul:slot-", k));
        Assert.Equal("betteruix:charactertab-vanity", UixCombatOverhaulCompat.VanityTabLangKey);
        Assert.Equal("betteruix:co-vanity-hidebackpack", UixCombatOverhaulCompat.HideBackpackLangKey);
    }

    /// <summary>BetterUIX's own lang keys of the tab (domain betteruix) exist in en.json with the showcase's fallback texts.</summary>
    [Theory]
    [InlineData(UixCombatOverhaulCompat.VanityTabLangKey, "Vanity")]
    [InlineData(UixCombatOverhaulCompat.HideBackpackLangKey, "Hide backpack")]
    public void OwnLangKeys_InEnJson(string key, string expected)
    {
        string path = System.IO.Path.Combine(BetterUIX.Tests.Theme.MainMenuPlaygroundJsSyncTests.FindRepoRoot(),
            "BetterUIX", "assets", "betteruix", "lang", "en.json");
        using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(path),
            new System.Text.Json.JsonDocumentOptions { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true });
        Assert.StartsWith("betteruix:", key);
        string local = key["betteruix:".Length..];
        Assert.True(doc.RootElement.TryGetProperty(local, out System.Text.Json.JsonElement value), $"en.json lacks '{local}'.");
        Assert.Equal(expected, value.GetString());
    }

    // ---------- Slot ids ----------

    [Fact]
    public void FixedSlotIds_VanillaOrder()
    {
        Assert.Equal(new[] { 12, 13, 14 }, UixCombatOverhaulCompat.ArmorSlotIds());
        Assert.Equal(new[] { 0, 1, 2, 11, 3, 4 }, UixCombatOverhaulCompat.LeftSlotIds());
        Assert.Equal(new[] { 6, 7, 8, 10, 5, 9 }, UixCombatOverhaulCompat.RightSlotIds());
        Assert.Equal(UixCharacterDialogLayout.LeftSlotIds(), UixCombatOverhaulCompat.LeftSlotIds());
        Assert.Equal(UixCharacterDialogLayout.RightSlotIds(), UixCombatOverhaulCompat.RightSlotIds());
        Assert.Equal(UixCharacterDialogLayout.ArmorSlotIds(), UixCombatOverhaulCompat.ArmorSlotIds());
    }

    [Fact]
    public void FixedSlotIds_FreshArrays()
    {
        int[] a = UixCombatOverhaulCompat.LeftSlotIds();
        a[0] = 99;
        Assert.Equal(0, UixCombatOverhaulCompat.LeftSlotIds()[0]);
    }

    [Theory]
    [InlineData(18, 28)]
    [InlineData(30, 40)]
    public void SlotIdFormulas(int armorSlotsLastIndex, int gearSlotsLastIndex)
    {
        for (int i = 0; i < 6; i++)
        {
            Assert.Equal(armorSlotsLastIndex + i, UixCombatOverhaulCompat.GearSlotId(armorSlotsLastIndex, i));
        }
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(gearSlotsLastIndex - 11 + i, UixCombatOverhaulCompat.MiscSlotId(gearSlotsLastIndex, i));
        }
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(armorSlotsLastIndex + 9 + i, UixCombatOverhaulCompat.BeltSlotId(armorSlotsLastIndex, i));
            Assert.Equal(armorSlotsLastIndex + 13 + i, UixCombatOverhaulCompat.BackpackSlotId(armorSlotsLastIndex, i));
        }
    }

    [Fact]
    public void SlotIdFormulas_ConcreteCase()
    {
        // armorSlotsLastIndex 20: gear 20..25, belt 29..32, backpack 33..36; gearSlotsLastIndex 37: misc 26..28.
        Assert.Equal(20, UixCombatOverhaulCompat.GearSlotId(20, 0));
        Assert.Equal(25, UixCombatOverhaulCompat.GearSlotId(20, 5));
        Assert.Equal(29, UixCombatOverhaulCompat.BeltSlotId(20, 0));
        Assert.Equal(36, UixCombatOverhaulCompat.BackpackSlotId(20, 3));
        Assert.Equal(26, UixCombatOverhaulCompat.MiscSlotId(37, 0));
        Assert.Equal(28, UixCombatOverhaulCompat.MiscSlotId(37, 2));
    }

    // ---------- Vanity slot filter ----------

    private static bool IsVanillaArmor(int id) => id is 12 or 13 or 14;

    private static bool IsModdedArmor(int id) => id is >= 15 and <= 17;

    [Fact]
    public void VanitySlotIds_VanillaArmorDisabled_DropsVanillaArmour_KeepsModded()
    {
        int[] ids = UixCombatOverhaulCompat.VanitySlotIds(20, disableVanillaArmorSlots: true, IsVanillaArmor, IsModdedArmor);
        Assert.Equal(Enumerable.Range(0, 20).Where(i => !IsVanillaArmor(i)).ToArray(), ids);
        Assert.Contains(15, ids);
    }

    [Fact]
    public void VanitySlotIds_VanillaArmorEnabled_DropsModdedArmour_KeepsVanilla()
    {
        int[] ids = UixCombatOverhaulCompat.VanitySlotIds(20, disableVanillaArmorSlots: false, IsVanillaArmor, IsModdedArmor);
        Assert.Equal(Enumerable.Range(0, 20).Where(i => !IsModdedArmor(i)).ToArray(), ids);
        Assert.Contains(12, ids);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void VanitySlotIds_NullPredicates_KeepEverything(bool disable)
    {
        Assert.Equal(Enumerable.Range(0, 10).ToArray(), UixCombatOverhaulCompat.VanitySlotIds(10, disable, null, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void VanitySlotIds_NonPositiveCount_None(int count)
    {
        Assert.Empty(UixCombatOverhaulCompat.VanitySlotIds(count, true, IsVanillaArmor, IsModdedArmor));
    }

    [Fact]
    public void VanitySlotIds_InSlotOrder()
    {
        int[] ids = UixCombatOverhaulCompat.VanitySlotIds(38, true, IsVanillaArmor, IsModdedArmor);
        Assert.Equal(ids.OrderBy(i => i).ToArray(), ids);
        Assert.Equal(35, ids.Length);
    }

    // ---------- Patch check ----------

    [Fact]
    public void OnlyTheirPatches_TheirsOnly_True()
    {
        Assert.True(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[] { ("OverhaulLib:GuiDialog", Theirs) }));
    }

    [Fact]
    public void OnlyTheirPatches_TheirsPlusOwn_True()
    {
        Assert.True(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[]
        {
            ("betteruix.vanilla", "BetterUIX.Vanilla.CoreWindowPatch"),
            ("OverhaulLib:GuiDialog", Theirs),
            ("betteruix.other", "BetterUIX.Something"),
        }));
    }

    [Fact]
    public void OnlyTheirPatches_TheirsPlusForeign_False()
    {
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[]
        {
            ("OverhaulLib:GuiDialog", Theirs),
            ("someothermod", "SomeOtherMod.CharacterPatch"),
        }));
        // Order does not matter.
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[]
        {
            ("someothermod", "SomeOtherMod.CharacterPatch"),
            ("OverhaulLib:GuiDialog", Theirs),
        }));
    }

    [Fact]
    public void OnlyTheirPatches_ForeignWithNullOwner_False()
    {
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[] { ("OverhaulLib:GuiDialog", Theirs), (null, "X.Y") }));
    }

    [Fact]
    public void OnlyTheirPatches_MatchedByDeclaringType_NotOwner()
    {
        // Another Harmony id on their type still counts as theirs; their Harmony id on another type does not.
        Assert.True(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[] { ("anything", Theirs) }));
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[] { ("OverhaulLib:GuiDialog", "CombatOverhaul.Other") }));
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[] { ("x", Theirs.ToLowerInvariant()) }));
    }

    [Fact]
    public void OnlyTheirPatches_OwnOnly_False()
    {
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new (string?, string?)[] { ("betteruix.vanilla", "BetterUIX.Vanilla.CoreWindowPatch") }));
    }

    [Fact]
    public void OnlyTheirPatches_NoneOrNull_False()
    {
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(Array.Empty<(string?, string?)>()));
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(new List<(string?, string?)>()));
        Assert.False(UixCombatOverhaulCompat.OnlyTheirPatches(null));
    }

    // ---------- Missing member warning ----------

    [Fact]
    public void MissingMemberMessage_NamesModVersionMemberAndSwitch()
    {
        string m = UixCombatOverhaulCompat.MissingMemberMessage("1.3.0", "CharacterTabPatch.SlotsStatus",
            UixVanillaUiConfigJson.ReplaceCombatOverhaulCharacterTabKey, "betteruix-vanilla.json");
        Assert.Equal(
            "[BetterUIX] Character window: overhaulliblegacycompat 1.3.0 lacks CharacterTabPatch.SlotsStatus, which BetterUIX's native version of its "
            + "Character tab needs (built against 1.2.18); its own Character tab is shown instead. Set \"ReplaceCombatOverhaulCharacterTab\": false in "
            + "betteruix-vanilla.json to silence this.", m);
        Assert.DoesNotContain('\n', m);
    }

    [Fact]
    public void MissingMemberMessage_NullVersion_Unknown()
    {
        string m = UixCombatOverhaulCompat.MissingMemberMessage(null, "X", "K", "f.json");
        Assert.Contains("overhaulliblegacycompat (unknown version) lacks X", m);
    }
}
