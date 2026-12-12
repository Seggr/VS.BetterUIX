using System;
using System.Collections.Generic;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixCompatHints"/> (Harmony-free): the config error for a switch holding an invalid value (shown value, yield-mode word explained), the "apply it anyway" hint of a
/// yield line, the foreign prefix owners and the note when another mod's prefix skipped a replaced window.
/// </summary>
public class UixCompatHintsTests
{
    private const string Inventory = "ReplaceInventoryDialog";
    private const string SurvivalTarget = "GuiDialogInventory.ComposeSurvivalInvDialog";

    // ---------- SwitchValueError: not a mode word ----------

    [Theory]
    [InlineData(null, "1", "1")]
    [InlineData(null, "0", "0")]
    [InlineData(null, "1.5", "1.5")]
    [InlineData(null, "null", "null")]
    [InlineData(null, "[]", "[]")]
    [InlineData(null, "{}", "{}")]
    [InlineData(null, "[true]", "[true]")]
    [InlineData(null, "{ \"value\": false }", "{ \"value\": false }")]
    [InlineData("", "\"\"", "\"\"")]
    [InlineData("   ", "\"   \"", "\"   \"")]
    [InlineData("yes", "\"yes\"", "\"yes\"")]
    [InlineData("nope", "\"nope\"", "\"nope\"")]
    [InlineData("forced", "\"forced\"", "\"forced\"")]
    [InlineData("on", "\"on\"", "\"on\"")]
    public void SwitchValueError_NotAModeWord_HeadOnly(string? stringValue, string rawValue, string shown)
    {
        Assert.Equal($"\"ReplaceHotbar\" must be true or false (got {shown}); using the default (true).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", stringValue, rawValue, fallback: true));
    }

    [Fact]
    public void SwitchValueError_NotAModeWord_FallbackFalse()
    {
        Assert.Equal("\"ReplaceHotbar\" must be true or false (got \"nope\"); using the default (false).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", "nope", "\"nope\"", fallback: false));
    }

    [Fact]
    public void SwitchValueError_ModeWordOnlyInRawValue_NotExplained()
    {
        // Mode detection uses stringValue only: a non-string value whose raw text looks like a mode word gets the plain head.
        Assert.Equal("\"ReplaceInventoryDialog\" must be true or false (got Force); using the default (true).",
            UixCompatHints.SwitchValueError(Inventory, null, "Force", fallback: true));
    }

    // ---------- SwitchValueError: shown value ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void SwitchValueError_NullOrEmptyRaw_ShowsNothing(string? rawValue)
    {
        Assert.Equal("\"ReplaceHotbar\" must be true or false (got nothing); using the default (true).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", null, rawValue, fallback: true));
    }

    [Theory]
    [InlineData("\"a\nb\"", "\"a b\"")]
    [InlineData("\"a\r\nb\"", "\"a b\"")]
    [InlineData("\"a\rb\"", "\"a b\"")]
    [InlineData("\"a\tb\"", "\"a b\"")]
    [InlineData("[\n\t1,\r\n\t2\n]", "[  1,  2 ]")]
    [InlineData("  \n 7 \t ", "7")]
    public void SwitchValueError_LineBreaksAndTabsBecomeSpaces_Trimmed(string rawValue, string shown)
    {
        Assert.Equal($"\"ReplaceHotbar\" must be true or false (got {shown}); using the default (true).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", null, rawValue, fallback: true));
    }

    [Fact]
    public void SwitchValueError_MaxShownValueLength_Is40()
    {
        Assert.Equal(40, UixCompatHints.MaxShownValueLength);
    }

    [Fact]
    public void SwitchValueError_ExactlyMaxLength_NotCut()
    {
        string raw = new string('x', UixCompatHints.MaxShownValueLength);
        Assert.Equal($"\"ReplaceHotbar\" must be true or false (got {raw}); using the default (true).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", null, raw, fallback: true));
    }

    [Fact]
    public void SwitchValueError_OverMaxLength_CutWithEllipsis()
    {
        string raw = new string('x', UixCompatHints.MaxShownValueLength) + "yz";
        Assert.Equal($"\"ReplaceHotbar\" must be true or false (got {new string('x', 40)}...); using the default (true).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", null, raw, fallback: true));
    }

    [Fact]
    public void SwitchValueError_LengthCountedAfterFlatteningAndTrim()
    {
        // 40 visible chars padded with whitespace and a line break: trimmed to exactly 40, so not cut.
        string body = new string('a', 20) + "\n" + new string('b', 19);
        Assert.Equal($"\"ReplaceHotbar\" must be true or false (got {new string('a', 20)} {new string('b', 19)}); using the default (true).",
            UixCompatHints.SwitchValueError("ReplaceHotbar", null, "\n  " + body + " \t", fallback: true));
    }

    [Fact]
    public void SwitchValueError_LongStringValue_CutKeepsOpeningQuote()
    {
        string value = new string('q', 60);
        string error = UixCompatHints.SwitchValueError("ReplaceHotbar", value, "\"" + value + "\"", fallback: true);
        Assert.Equal($"\"ReplaceHotbar\" must be true or false (got \"{new string('q', 39)}...); using the default (true).", error);
    }

    // ---------- SwitchValueError: Force ----------

    [Theory]
    [InlineData("Force", "\"Force\"")]
    [InlineData("force", "\"force\"")]
    [InlineData("FORCE", "\"FORCE\"")]
    [InlineData(" force ", "\" force \"")]
    public void SwitchValueError_Force_WithModeKey_NamesCompatModesEntry(string value, string raw)
    {
        Assert.Equal(
            $"\"ReplaceInventoryDialog\" must be true or false (got {raw}); using the default (true). Switches take no yield mode; "
            + "to always apply it, set \"ReplaceInventoryDialog\": true and \"CompatModes\": { \"ReplaceInventoryDialog\": \"Force\" }.",
            UixCompatHints.SwitchValueError(Inventory, value, raw, fallback: true));
    }

    [Fact]
    public void SwitchValueError_Force_TabAndNewlineInValue_ModeStillDetected_ShownFlattened()
    {
        Assert.Equal(
            "\"ReplaceInventoryDialog\" must be true or false (got \" FoRcE \"); using the default (true). Switches take no yield mode; "
            + "to always apply it, set \"ReplaceInventoryDialog\": true and \"CompatModes\": { \"ReplaceInventoryDialog\": \"Force\" }.",
            UixCompatHints.SwitchValueError(Inventory, "\tFoRcE\n", "\"\tFoRcE\n\"", fallback: true));
    }

    [Fact]
    public void SwitchValueError_Force_ParentSwitchKey_IsItsOwnModeKey()
    {
        Assert.Equal(
            "\"ReplaceSelectorDialogs\" must be true or false (got \"Force\"); using the default (true). Switches take no yield mode; "
            + "to always apply it, set \"ReplaceSelectorDialogs\": true and \"CompatModes\": { \"ReplaceSelectorDialogs\": \"Force\" }.",
            UixCompatHints.SwitchValueError("ReplaceSelectorDialogs", "Force", "\"Force\"", fallback: true));
    }

    [Fact]
    public void SwitchValueError_Force_WithoutModeKey_SaysNoYieldMode()
    {
        Assert.Null(UixCompatFeatures.CanonicalModeKey("ShowNutritionBar"));
        Assert.Equal(
            "\"ShowNutritionBar\" must be true or false (got \"force\"); using the default (true). Switches take no yield mode; "
            + "to apply it, set \"ShowNutritionBar\": true (it has no yield mode).",
            UixCompatHints.SwitchValueError("ShowNutritionBar", "force", "\"force\"", fallback: true));
    }

    [Fact]
    public void SwitchValueError_Force_FallbackFalse_StatedInHead()
    {
        string e = UixCompatHints.SwitchValueError(Inventory, "Force", "\"Force\"", fallback: false);
        Assert.StartsWith("\"ReplaceInventoryDialog\" must be true or false (got \"Force\"); using the default (false). ", e);
        Assert.Contains("\"CompatModes\": { \"ReplaceInventoryDialog\": \"Force\" }", e);
    }

    // ---------- SwitchValueError: Off ----------

    [Theory]
    [InlineData("ReplaceInventoryDialog", "Off")]
    [InlineData("ReplaceInventoryDialog", " OFF ")]
    [InlineData("ShowNutritionBar", "off")]
    [InlineData("ReplaceSelectorDialogs", "Off")]
    public void SwitchValueError_Off_SaysSetFalse(string key, string value)
    {
        Assert.Equal(
            $"\"{key}\" must be true or false (got \"{value}\"); using the default (true). Switches take no yield mode; "
            + $"to turn it off, set \"{key}\": false.",
            UixCompatHints.SwitchValueError(key, value, "\"" + value + "\"", fallback: true));
    }

    [Fact]
    public void SwitchValueError_Off_FallbackFalse()
    {
        Assert.Equal(
            "\"ReplaceInventoryDialog\" must be true or false (got \"off\"); using the default (false). Switches take no yield mode; "
            + "to turn it off, set \"ReplaceInventoryDialog\": false.",
            UixCompatHints.SwitchValueError(Inventory, "off", "\"off\"", fallback: false));
    }

    // ---------- SwitchValueError: Auto ----------

    [Theory]
    [InlineData("Auto")]
    [InlineData(" auto ")]
    public void SwitchValueError_Auto_WithModeKey_NamesDefaultYieldMode(string value)
    {
        Assert.Equal(
            $"\"ReplaceInventoryDialog\" must be true or false (got \"{value}\"); using the default (true). Switches take no yield mode; "
            + "to apply it with the default yield mode (Auto), set \"ReplaceInventoryDialog\": true.",
            UixCompatHints.SwitchValueError(Inventory, value, "\"" + value + "\"", fallback: true));
    }

    [Fact]
    public void SwitchValueError_Auto_WithoutModeKey_PlainApply()
    {
        Assert.Equal(
            "\"ShowNutritionBar\" must be true or false (got \"AUTO\"); using the default (true). Switches take no yield mode; "
            + "to apply it, set \"ShowNutritionBar\": true.",
            UixCompatHints.SwitchValueError("ShowNutritionBar", "AUTO", "\"AUTO\"", fallback: true));
    }

    // ---------- YieldHint ----------

    [Theory]
    [InlineData("ReplaceInventoryDialog")]
    [InlineData("replaceinventorydialog")]
    [InlineData("  REPLACEINVENTORYDIALOG ")]
    public void YieldHint_CanonicalSpelling_DefaultFile(string feature)
    {
        Assert.Equal(
            "to apply it anyway, add \"CompatModes\": { \"ReplaceInventoryDialog\": \"Force\" } to betteruix-vanilla.json",
            UixCompatHints.YieldHint(feature));
    }

    [Fact]
    public void YieldHint_CustomFileName()
    {
        Assert.Equal(
            "to apply it anyway, add \"CompatModes\": { \"ReplaceHotbar\": \"Force\" } to my-config.json",
            UixCompatHints.YieldHint("replacehotbar", "my-config.json"));
    }

    [Fact]
    public void YieldHint_UnknownFeature_TrimmedAsGiven()
    {
        Assert.Equal(
            "to apply it anyway, add \"CompatModes\": { \"SomethingElse\": \"Force\" } to betteruix-vanilla.json",
            UixCompatHints.YieldHint("  SomethingElse "));
    }

    [Fact]
    public void YieldHint_DefaultFileName_IsVanillaConfigFile()
    {
        Assert.Equal("betteruix-vanilla.json", UixCompatHints.VanillaConfigFileName);
        Assert.EndsWith(" to " + UixCompatHints.VanillaConfigFileName, UixCompatHints.YieldHint(Inventory));
    }

    // ---------- ForeignOwners ----------

    [Fact]
    public void ForeignOwners_NullOrEmpty_IsEmpty()
    {
        Assert.Empty(UixCompatHints.ForeignOwners(null));
        Assert.Empty(UixCompatHints.ForeignOwners(Array.Empty<string?>()));
    }

    [Fact]
    public void ForeignOwners_DropsOwnHarmonyId_CaseInsensitiveAndTrimmed()
    {
        Assert.Empty(UixCompatHints.ForeignOwners(new[] { "betteruix.vanilla", "BetterUIX.Vanilla", "  BETTERUIX.VANILLA " }));
        Assert.Equal(new[] { "modA" }, UixCompatHints.ForeignOwners(new[] { "betteruix.vanilla", "modA" }));
    }

    [Fact]
    public void ForeignOwners_TrimmedOrdinalDedupe_FirstSeenOrder()
    {
        IReadOnlyList<string> owners = UixCompatHints.ForeignOwners(new[] { " modB", "modA ", "modB", "ModA", "modA" });
        Assert.Equal(new[] { "modB", "modA", "ModA" }, owners);
    }

    [Fact]
    public void ForeignOwners_BlankOrNull_BecomeUnknownOwnerOnce()
    {
        IReadOnlyList<string> owners = UixCompatHints.ForeignOwners(new[] { null, "", "modA", "   ", "\t" });
        Assert.Equal(new[] { UixBypassedHooks.UnknownOwner, "modA" }, owners);
        Assert.Equal("(unknown owner)", owners[0]);
    }

    // ---------- ForeignPrefixSkipped ----------

    [Fact]
    public void ForeignPrefixSkipped_NamesOwners()
    {
        Assert.Equal(
            "ReplaceInventoryDialog: another mod's prefix (modA) skipped GuiDialogInventory.ComposeSurvivalInvDialog; BetterUIX cannot "
            + "replace this window.",
            UixCompatHints.ForeignPrefixSkipped(Inventory, SurvivalTarget, new[] { "modA" }));
    }

    [Fact]
    public void ForeignPrefixSkipped_SeveralOwners_CommaSeparated_OwnIdDropped()
    {
        Assert.Equal(
            "ReplaceInventoryDialog: another mod's prefix (modA, modB, (unknown owner)) skipped "
            + "GuiDialogInventory.ComposeSurvivalInvDialog; BetterUIX cannot replace this window.",
            UixCompatHints.ForeignPrefixSkipped(Inventory, SurvivalTarget,
                new[] { "modA", "betteruix.vanilla", " modB ", "modA", null }));
    }

    [Fact]
    public void ForeignPrefixSkipped_NoForeignOwners_OmitsParenthesis()
    {
        const string expected =
            "ReplaceInventoryDialog: another mod's prefix skipped GuiDialogInventory.ComposeSurvivalInvDialog; BetterUIX cannot replace "
            + "this window.";
        Assert.Equal(expected, UixCompatHints.ForeignPrefixSkipped(Inventory, SurvivalTarget, null));
        Assert.Equal(expected, UixCompatHints.ForeignPrefixSkipped(Inventory, SurvivalTarget, Array.Empty<string?>()));
        Assert.Equal(expected, UixCompatHints.ForeignPrefixSkipped(Inventory, SurvivalTarget, new[] { "BetterUIX.Vanilla" }));
    }
}
