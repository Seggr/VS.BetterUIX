using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixVanillaUiConfigJsonTests
{
    private static readonly UixVanillaUiConfig AllOff = new()
    {
        ReplaceContainerDialog = false,
        ReplaceHotbar = false,
        ReplaceWaypointDialogs = false,
        ReplaceWorldMapFrame = false,
        ReplaceTitleBarMovableMenu = false,
        ReplaceMachineDialogs = false,
        ReplaceSelectorDialogs = false,
        ReplaceInventoryDialog = false,
        ReplaceCharacterDialog = false,
        ReplaceDeathScreen = false,
        ReplaceCharacterStatsPanel = false,
        ReplaceSettingsWindow = false,
        ReplaceTextInputDialogs = false,
        ReplaceBookDialogs = false,
        ReplaceJournalDialog = false,
        ReplaceConfirmDialog = false,
        ReplaceHandbookDialog = false,
        ReplaceCharacterCreation = false,
        ReplaceNpcDialogue = false,
        ReplaceSystemDialogs = false,
        ReplaceTraderDialogs = false,
        ReplaceChatDialog = false,
        ReplaceCreativeInventory = false,
        ReplaceCreativeToolDialogs = false,
        RouteEscapeToPopups = false,
        ReplaceJsonDialogs = false,
        ShowNutritionBar = false,
        MergeEnvironmentPanel = false,
        ReplaceMainMenu = false,
        ReplaceMainMenuWorlds = false,
        ReplaceMainMenuSettings = false,
        RestyleBetterModsScreen = false,
        RestyleLoadingScreens = false,
        RestylePauseMenu = false,
        CustomizePlaystyleAsDialog = false,
        ShowMovieCredits = false,
        ReplaceMainMenuWorldEdit = false,
        QuickReturnHome = false,
        ShowHomeLayerBehindScreens = false,
        ReplaceMainMenuConfirm = false,
        ReplaceMainMenuMessage = false,
        ReplaceMainMenuModDownloads = false,
        ReplaceMainMenuLoginUpdate = false,
        ReplaceMainMenuServerDashboard = false,
        RestyleMainMenuDevLog = false,
        SkinEvenBetterHandbook = false,
        RestyleBetterModsIconButtons = false,
        RestyleBetterModsLicense = false,
        RestyleBetterModsInstallQueue = false,
        RestyleBetterModsLog = false,
        RestyleBetterModsProgress = false,
        RestyleBetterModsToasts = false,
        RestyleBetterModsLicenseDialog = false,
        RestyleBetterModsOpenPageDialog = false,
        RestyleBetterModsPerformanceDialog = false,
        RestyleBetterModsProfilesDialog = false,
        RestyleBetterModsBrowserDialog = false,
        RestyleBetterModsConfigDialog = false,
    };

    private const string AllFalseJson = """
        {
          "ReplaceContainerDialog": false,
          "ReplaceHotbar": false,
          "ReplaceWaypointDialogs": false,
          "ReplaceWorldMapFrame": false,
          "ReplaceTitleBarMovableMenu": false,
          "ReplaceMachineDialogs": false,
          "ReplaceSelectorDialogs": false,
          "ReplaceInventoryDialog": false,
          "ReplaceCharacterDialog": false,
          "ReplaceDeathScreen": false,
          "ReplaceCharacterStatsPanel": false,
          "ReplaceSettingsWindow": false,
          "ReplaceTextInputDialogs": false,
          "ReplaceBookDialogs": false,
          "ReplaceJournalDialog": false,
          "ReplaceConfirmDialog": false,
          "ReplaceHandbookDialog": false,
          "ReplaceCharacterCreation": false,
          "ReplaceNpcDialogue": false,
          "ReplaceSystemDialogs": false,
          "ReplaceTraderDialogs": false,
          "ReplaceChatDialog": false,
          "ReplaceCreativeInventory": false,
          "ReplaceCreativeToolDialogs": false,
          "RouteEscapeToPopups": false,
          "ReplaceJsonDialogs": false,
          "ShowNutritionBar": false,
          "MergeEnvironmentPanel": false,
          "ReplaceMainMenu": false,
          "ReplaceMainMenuWorlds": false,
          "ReplaceMainMenuSettings": false,
          "RestyleBetterModsScreen": false,
          "RestyleLoadingScreens": false,
          "RestylePauseMenu": false,
          "CustomizePlaystyleAsDialog": false,
          "ShowMovieCredits": false,
          "ReplaceMainMenuWorldEdit": false,
          "QuickReturnHome": false,
          "ShowHomeLayerBehindScreens": false,
          "ReplaceMainMenuConfirm": false,
          "ReplaceMainMenuMessage": false,
          "ReplaceMainMenuModDownloads": false,
          "ReplaceMainMenuLoginUpdate": false,
          "ReplaceMainMenuServerDashboard": false,
          "RestyleMainMenuDevLog": false,
          "SkinEvenBetterHandbook": false,
          "RestyleBetterModsIconButtons": false,
          "RestyleBetterModsLicense": false,
          "RestyleBetterModsInstallQueue": false,
          "RestyleBetterModsLog": false,
          "RestyleBetterModsProgress": false,
          "RestyleBetterModsToasts": false,
          "RestyleBetterModsLicenseDialog": false,
          "RestyleBetterModsOpenPageDialog": false,
          "RestyleBetterModsPerformanceDialog": false,
          "RestyleBetterModsProfilesDialog": false,
          "RestyleBetterModsBrowserDialog": false,
          "RestyleBetterModsConfigDialog": false
        }
        """;

    // ---------- Bounded switch combinations (derived from UixVanillaUiConfigJson.Keys) ----------
    // Exhaustive 2^n enumeration grows with every new key, so the round-trip theory uses a bounded set that still catches
    // key mix-ups: all on / all off, each single key off / on, a pairwise covering array (every pair of keys in all four
    // on/off combinations) and a fixed-seed random sample. New keys are picked up automatically.

    private const int RandomSampleSize = 32;
    private const int RandomSampleSeed = 0x5EED;

    /// <summary>
    /// Pairwise (strength-2) binary covering array over <paramref name="keyCount"/> columns: each column is a distinct
    /// length-<c>rows</c> bit vector with bit 0 set and exactly <c>rows/2</c> ones. Two such columns always share bit 0
    /// (11), never dominate each other (10 and 01) and cannot cover every row between them (00).
    /// </summary>
    internal static List<bool[]> PairwiseCoveringRows(int keyCount)
    {
        var result = new List<bool[]>();
        if (keyCount == 0)
        {
            return result;
        }
        int rows = 2;
        while (Binomial(rows - 1, rows / 2 - 1) < keyCount)
        {
            rows++;
        }
        int weight = rows / 2;
        var columns = new List<int>();
        for (int mask = 0; mask < (1 << rows) && columns.Count < keyCount; mask++)
        {
            if ((mask & 1) != 0 && System.Numerics.BitOperations.PopCount((uint)mask) == weight)
            {
                columns.Add(mask);
            }
        }
        for (int row = 0; row < rows; row++)
        {
            result.Add(columns.Select(col => (col & (1 << row)) != 0).ToArray());
        }
        return result;
    }

    private static long Binomial(int n, int k)
    {
        if (k < 0 || k > n)
        {
            return 0;
        }
        long r = 1;
        for (int i = 1; i <= k; i++)
        {
            r = r * (n - k + i) / i;
        }
        return r;
    }

    /// <summary>Bounded on/off patterns over <see cref="UixVanillaUiConfigJson.Keys"/>, de-duplicated, with labels.</summary>
    internal static List<(string Label, bool[] Values)> SwitchPatterns()
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        int n = keys.Count;
        var patterns = new List<(string, bool[])>
        {
            ("all-on", Enumerable.Repeat(true, n).ToArray()),
            ("all-off", new bool[n]),
        };
        for (int i = 0; i < n; i++)
        {
            bool[] off = Enumerable.Repeat(true, n).ToArray();
            off[i] = false;
            patterns.Add(($"only-off:{keys[i]}", off));
            bool[] on = new bool[n];
            on[i] = true;
            patterns.Add(($"only-on:{keys[i]}", on));
        }
        List<bool[]> pairwise = PairwiseCoveringRows(n);
        for (int r = 0; r < pairwise.Count; r++)
        {
            patterns.Add(($"pairwise-{r}", pairwise[r]));
            patterns.Add(($"pairwise-{r}-inverted", pairwise[r].Select(v => !v).ToArray()));
        }
        var random = new Random(RandomSampleSeed);
        for (int s = 0; s < RandomSampleSize; s++)
        {
            patterns.Add(($"random-{s}", Enumerable.Range(0, n).Select(_ => random.Next(2) == 1).ToArray()));
        }
        var seen = new HashSet<string>();
        return patterns.Where(p => seen.Add(string.Concat(p.Item2.Select(v => v ? '1' : '0')))).ToList();
    }

    /// <summary>A default config with every <see cref="UixVanillaUiConfigJson.Keys"/> switch set from <paramref name="values"/>.</summary>
    internal static UixVanillaUiConfig ConfigFromSwitches(bool[] values)
    {
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.Keys;
        var config = new UixVanillaUiConfig();
        for (int i = 0; i < keys.Count; i++)
        {
            System.Reflection.PropertyInfo property = typeof(UixVanillaUiConfig).GetProperty(keys[i])
                ?? throw new InvalidOperationException($"UixVanillaUiConfig has no property for key {keys[i]}");
            property.SetValue(config, values[i]);
        }
        return config;
    }

    public static IEnumerable<object[]> AllCombinations() =>
        SwitchPatterns().Select(p => new object[] { p.Label, ConfigFromSwitches(p.Values) });

    [Fact]
    public void SwitchPatterns_BoundedAndPairwiseCovering()
    {
        int n = UixVanillaUiConfigJson.Keys.Count;
        List<bool[]> patterns = SwitchPatterns().Select(p => p.Values).ToList();

        Assert.InRange(patterns.Count, 2 * n + 2, 2 * n + 2 + 2 * PairwiseCoveringRows(n).Count + RandomSampleSize);
        for (int a = 0; a < n; a++)
        {
            for (int b = a + 1; b < n; b++)
            {
                var combos = new HashSet<(bool, bool)>(PairwiseCoveringRows(n).Select(row => (row[a], row[b])));
                Assert.True(combos.Count == 4,
                    $"Pairwise rows miss a combination of {UixVanillaUiConfigJson.Keys[a]} / {UixVanillaUiConfigJson.Keys[b]}");
            }
        }

        // Every key's property is reachable and set independently of its neighbours.
        for (int i = 0; i < n; i++)
        {
            bool[] on = new bool[n];
            on[i] = true;
            UixVanillaUiConfig config = ConfigFromSwitches(on);
            Assert.NotEqual(ConfigFromSwitches(new bool[n]), config);
            Assert.Equal(true, typeof(UixVanillaUiConfig).GetProperty(UixVanillaUiConfigJson.Keys[i])!.GetValue(config));
        }
    }

    // ---------- Config record / keys ----------

    [Fact]
    public void Default_EverySwitchOn()
    {
        UixVanillaUiConfig d = UixVanillaUiConfig.Default;
        Assert.True(d.ReplaceContainerDialog);
        Assert.True(d.ReplaceHotbar);
        Assert.True(d.ReplaceWaypointDialogs);
        Assert.True(d.ReplaceWorldMapFrame);
        Assert.Equal(d, new UixVanillaUiConfig());
        Assert.Same(UixVanillaUiConfig.Default, UixVanillaUiConfig.Default);
    }

    [Fact]
    public void Keys_InFileOrder_MatchPropertyNames()
    {
        Assert.Equal(
            new[] { "ReplaceContainerDialog", "ReplaceHotbar", "ReplaceWaypointDialogs", "ReplaceWorldMapFrame", "ReplaceTitleBarMovableMenu",
                "ReplaceMachineDialogs", "ReplaceSelectorDialogs", "ReplaceInventoryDialog", "ReplaceCharacterDialog", "ReplaceDeathScreen",
                "ReplaceCharacterStatsPanel", "ReplaceSettingsWindow", "ReplaceTextInputDialogs", "ReplaceBookDialogs", "ReplaceJournalDialog",
                "ReplaceConfirmDialog", "ReplaceHandbookDialog", "ReplaceCharacterCreation", "ReplaceNpcDialogue", "ReplaceSystemDialogs",
                "ReplaceTraderDialogs", "ReplaceChatDialog", "ReplaceCreativeInventory", "ReplaceCreativeToolDialogs", "RouteEscapeToPopups",
                "ReplaceJsonDialogs", "ShowNutritionBar", "MergeEnvironmentPanel", "ReplaceMainMenu", "ReplaceMainMenuWorlds",
                "ReplaceMainMenuSettings", "RestyleBetterModsScreen", "RestyleLoadingScreens", "RestylePauseMenu",
                "CustomizePlaystyleAsDialog", "ShowMovieCredits", "ReplaceMainMenuWorldEdit", "QuickReturnHome",
                "ShowHomeLayerBehindScreens", "ReplaceMainMenuConfirm", "ReplaceMainMenuMessage", "ReplaceMainMenuModDownloads",
                "ReplaceMainMenuLoginUpdate", "ReplaceMainMenuServerDashboard", "RestyleMainMenuDevLog", "SkinEvenBetterHandbook",
                "RestyleBetterModsIconButtons", "RestyleBetterModsLicense", "RestyleBetterModsInstallQueue", "RestyleBetterModsLog",
                "RestyleBetterModsProgress", "RestyleBetterModsToasts", "RestyleBetterModsLicenseDialog", "RestyleBetterModsOpenPageDialog",
                "RestyleBetterModsPerformanceDialog", "RestyleBetterModsProfilesDialog", "RestyleBetterModsBrowserDialog",
                "RestyleBetterModsConfigDialog" },
            UixVanillaUiConfigJson.Keys);
        Assert.Equal("ReplaceContainerDialog", UixVanillaUiConfigJson.ReplaceContainerDialogKey);
        Assert.Equal("ReplaceHotbar", UixVanillaUiConfigJson.ReplaceHotbarKey);
        Assert.Equal("ReplaceWaypointDialogs", UixVanillaUiConfigJson.ReplaceWaypointDialogsKey);
        Assert.Equal("ReplaceWorldMapFrame", UixVanillaUiConfigJson.ReplaceWorldMapFrameKey);
    }

    [Theory]
    [InlineData("ReplaceContainerDialog", true)]
    [InlineData("ReplaceHotbar", true)]
    [InlineData("ReplaceWaypointDialogs", true)]
    [InlineData("ReplaceWorldMapFrame", true)]
    [InlineData("replacehotbar", true)]
    [InlineData("REPLACEWORLDMAPFRAME", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Replace", false)]
    [InlineData(" ReplaceHotbar", false)]
    [InlineData("ReplaceHotbars", false)]
    public void IsKnownKey(string? key, bool expected)
    {
        Assert.Equal(expected, UixVanillaUiConfigJson.IsKnownKey(key));
    }

    // ---------- Parse: empty / malformed ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void Parse_Blank_DefaultsAndRewrite(string? json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Single(r.Warnings);
        Assert.Empty(r.Errors);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("not json")]
    [InlineData("""{ "ReplaceHotbar": }""")]
    [InlineData("""{ "ReplaceHotbar": false """)]
    [InlineData("""{ ReplaceHotbar: false }""")]
    public void Parse_Malformed_DefaultsNoRewrite(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("not valid JSON", warning);
        Assert.Empty(r.Errors);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""[ { "ReplaceHotbar": false } ]""")]
    [InlineData("true")]
    [InlineData("42")]
    [InlineData("\"ReplaceHotbar\"")]
    public void Parse_NotAnObject_DefaultsNoRewrite(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("JSON object", warning);
        Assert.Empty(r.Errors);
    }

    // ---------- Parse: valid documents ----------

    [Fact]
    public void Parse_Complete_NoWarningsNoRewrite()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(AllFalseJson);
        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
    }

    // ---------- Parse: Errors (invalid switch values) ----------

    [Fact]
    public void Errors_DefaultsToEmpty_WhenNotSet()
    {
        var r = new UixVanillaUiConfigResult(UixVanillaUiConfig.Default, NeedsRewrite: false, Array.Empty<string>());
        Assert.NotNull(r.Errors);
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void Errors_SerializedDefaults_Empty()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default));
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.Empty(r.Errors);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Errors_InvalidSwitchAndUnknownKey_OneErrorOneWarning()
    {
        string json = AllFalseJson.Replace("{", """{ "theme": "dark",""").Replace("\"ReplaceHotbar\": false", "\"ReplaceHotbar\": 1");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff with { ReplaceHotbar = true }, r.Config);
        Assert.Equal("\"ReplaceHotbar\" must be true or false (got 1); using the default (true).", Assert.Single(r.Errors));
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("theme", warning);
        Assert.DoesNotContain("ReplaceHotbar", warning);
    }

    [Theory]
    [InlineData("\"true\"", true)]
    [InlineData("\"false\"", false)]
    public void Errors_QuotedBool_NoErrorOneWarningValueAccepted(string value, bool expected)
    {
        string json = AllFalseJson.Replace("\"ReplaceHotbar\": false", $"\"ReplaceHotbar\": {value}");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff with { ReplaceHotbar = expected }, r.Config);
        Assert.Empty(r.Errors);
        Assert.Contains("should be true or false without quotes", Assert.Single(r.Warnings));
    }

    [Fact]
    public void Errors_LongMultilineValue_FlattenedAndCut()
    {
        string json = AllFalseJson.Replace("\"ReplaceHotbar\": false",
            "\"ReplaceHotbar\": [\n  \"aaaaaaaaaa\",\n\t\"bbbbbbbbbb\",\n  \"cccccccccc\"\n]");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.True(r.Config.ReplaceHotbar);
        string error = Assert.Single(r.Errors);
        Assert.Equal("\"ReplaceHotbar\" must be true or false (got [   \"aaaaaaaaaa\",  \"bbbbbbbbbb\",   \"cccc...); "
            + "using the default (true).", error);
        Assert.DoesNotContain("\n", error);
        Assert.DoesNotContain("\t", error);
    }

    [Fact]
    public void Parse_MixedValues_EachKeyReadIndependently()
    {
        const string json = """
            {
              "ReplaceContainerDialog": true,
              "ReplaceHotbar": false,
              "ReplaceWaypointDialogs": true,
              "ReplaceWorldMapFrame": false
            }
            """;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(new UixVanillaUiConfig { ReplaceHotbar = false, ReplaceWorldMapFrame = false }, r.Config);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_CommentsAndTrailingCommasAllowed()
    {
        const string json = """
            // vanilla UI replacement
            {
              /* chests */ "ReplaceContainerDialog": false,
              "ReplaceHotbar": false, // hud
              "ReplaceWaypointDialogs": false,
              "ReplaceWorldMapFrame": false,
              "ReplaceTitleBarMovableMenu": false,
              "ReplaceMachineDialogs": false,
              "ReplaceSelectorDialogs": false,
              "ReplaceInventoryDialog": false,
              "ReplaceCharacterDialog": false,
              "ReplaceDeathScreen": false, // batch 4
              "ReplaceCharacterStatsPanel": false,
              "ReplaceSettingsWindow": false,
              "ReplaceTextInputDialogs": false, // batch 5
              "ReplaceBookDialogs": false,
              "ReplaceJournalDialog": false,
              "ReplaceConfirmDialog": false,
              "ReplaceHandbookDialog": false, // batch 6a
              "ReplaceCharacterCreation": false, // batch 6b
              "ReplaceNpcDialogue": false, // batch 6c
              "ReplaceSystemDialogs": false,
              "ReplaceTraderDialogs": false, // batch 6d
              "ReplaceChatDialog": false, // batch 6e
              "ReplaceCreativeInventory": false, // batch 7a
              "ReplaceCreativeToolDialogs": false, // batch 7b
              "RouteEscapeToPopups": false,
              "ReplaceJsonDialogs": false, // batch 7c
              "ShowNutritionBar": false, // HUD nutrition bar
              "MergeEnvironmentPanel": false,
              "ReplaceMainMenu": false, // main menu welcome screen
              "ReplaceMainMenuWorlds": false, // main menu round 2
              "ReplaceMainMenuSettings": false,
              "RestyleBetterModsScreen": false,
              "RestyleLoadingScreens": false, // world loading screens
              "RestylePauseMenu": false, // in-game pause menu
              "CustomizePlaystyleAsDialog": false, // Customize Playstyle as a dialog
              "ShowMovieCredits": false, // movie credits
              "ReplaceMainMenuWorldEdit": false, // world edit screens (audit CF-01)
              "QuickReturnHome": false, // main menu continuity
              "ShowHomeLayerBehindScreens": false,
              "ReplaceMainMenuConfirm": false, // main-menu confirmation (run 2 m1)
              "ReplaceMainMenuMessage": false, // main menu message screen
              "ReplaceMainMenuModDownloads": false, // mod download screen (main menu run 2)
              "ReplaceMainMenuLoginUpdate": false, // login / update screens (run 2 item m4)
              "ReplaceMainMenuServerDashboard": false, // Vintagehosting server dashboard
              "RestyleMainMenuDevLog": false, // developer log screen
              "SkinEvenBetterHandbook": false, // EvenBetterHandbook skin
              "RestyleBetterModsIconButtons": false, // BetterMods icon card buttons
              "RestyleBetterModsLicense": false, // BetterMods windows
              "RestyleBetterModsInstallQueue": false,
              "RestyleBetterModsLog": false,
              "RestyleBetterModsProgress": false,
              "RestyleBetterModsToasts": false,
              "RestyleBetterModsLicenseDialog": false,
              "RestyleBetterModsOpenPageDialog": false,
              "RestyleBetterModsPerformanceDialog": false,
              "RestyleBetterModsProfilesDialog": false,
              "RestyleBetterModsBrowserDialog": false,
              "RestyleBetterModsConfigDialog": false,
            }
            """;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_KeysCaseInsensitive_NoWarnings()
    {
        const string json = """
            {
              "replacecontainerdialog": false,
              "REPLACEHOTBAR": false,
              "replaceWaypointDialogs": false,
              "ReplaceWorldmapFrame": false,
              "replacetitlebarmovablemenu": false,
              "REPLACEMACHINEDIALOGS": false,
              "replaceSelectorDIALOGS": false,
              "replaceinventorydialog": false,
              "REPLACECHARACTERDIALOG": false,
              "replaceDeathScreen": false,
              "REPLACECHARACTERSTATSPANEL": false,
              "replacesettingsWINDOW": false,
              "replacetextinputdialogs": false,
              "REPLACEBOOKDIALOGS": false,
              "replaceJournalDialog": false,
              "ReplaceConfirmDIALOG": false,
              "replaceHANDBOOKdialog": false,
              "REPLACEcharactercreation": false,
              "replacenpcdialogue": false,
              "REPLACESYSTEMDIALOGS": false,
              "REPLACETRADERDIALOGS": false,
              "replaceCHATdialog": false,
              "REPLACEcreativeINVENTORY": false,
              "replaceCreativeTOOLdialogs": false,
              "ROUTEescapeTOpopups": false,
              "replaceJSONdialogs": false,
              "SHOWnutritionBAR": false,
              "mergeenvironmentpanel": false,
              "REPLACEmainMENU": false,
              "replacemainmenuWORLDS": false,
              "REPLACEMAINMENUsettings": false,
              "restylebettermodsSCREEN": false,
              "RESTYLEloadingSCREENS": false,
              "restylePAUSEmenu": false,
              "customizePLAYSTYLEasdialog": false,
              "SHOWmovieCREDITS": false,
              "replaceMAINMENUworldEDIT": false,
              "quickRETURNhome": false,
              "SHOWHOMElayerBEHINDscreens": false,
              "replaceMAINmenuCONFIRM": false,
              "replaceMAINMENUmessage": false,
              "replaceMAINMENUmodDOWNLOADS": false,
              "replaceMAINMENUloginUPDATE": false,
              "replaceMAINmenuSERVERdashboard": false,
              "restyleMAINmenuDEVlog": false,
              "SKINevenBETTERhandbook": false,
              "restyleBETTERmodsICONbuttons": false,
              "restyleBETTERmodsLICENSE": false,
              "RESTYLEbettermodsinstallqueue": false,
              "restylebettermodsLOG": false,
              "RESTYLEBETTERMODSPROGRESS": false,
              "restylebettermodstoasts": false,
              "restyleBETTERmodsLICENSEdialog": false,
              "RestyleBetterModsOPENpageDIALOG": false,
              "restylebettermodsPERFORMANCEdialog": false,
              "RestyleBetterModsPROFILESdialog": false,
              "restylebettermodsbrowserdialog": false,
              "RESTYLEBETTERMODSCONFIGDIALOG": false
            }
            """;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_EmptyObject_DefaultsAndRewriteWithoutWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_SomeKeysMissing_ReadsPresentDefaultsRestAndRewrites()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceHotbar": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceHotbar = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    // ---------- Parse: lenient / invalid values ----------

    [Theory]
    [InlineData("\"false\"", false)]
    [InlineData("\"False\"", false)]
    [InlineData("\" FALSE \"", false)]
    [InlineData("\"true\"", true)]
    [InlineData("\"TRUE\"", true)]
    public void Parse_BoolString_AcceptedWithWarning(string value, bool expected)
    {
        string json = AllFalseJson.Replace("\"ReplaceHotbar\": false", $"\"ReplaceHotbar\": {value}");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff with { ReplaceHotbar = expected }, r.Config);
        Assert.False(r.NeedsRewrite);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("ReplaceHotbar", warning);
        Assert.Empty(r.Errors);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("null")]
    [InlineData("\"yes\"")]
    [InlineData("\"\"")]
    [InlineData("[]")]
    [InlineData("[false]")]
    [InlineData("{}")]
    [InlineData("{ \"value\": false }")]
    public void Parse_InvalidValue_KeyDefaultWithError(string value)
    {
        string json = AllFalseJson.Replace("\"ReplaceWorldMapFrame\": false", $"\"ReplaceWorldMapFrame\": {value}");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff with { ReplaceWorldMapFrame = true }, r.Config);
        Assert.False(r.NeedsRewrite);
        string error = Assert.Single(r.Errors);
        Assert.Equal($"\"ReplaceWorldMapFrame\" must be true or false (got {value}); using the default (true).", error);
        Assert.Empty(r.Warnings);
    }

    // ---------- Parse: a yield-mode word in a switch is explained, never accepted ----------

    [Theory]
    [InlineData("\"Force\"")]
    [InlineData("\" force \"")]
    public void Parse_SwitchForce_DefaultWithCompatModesHint_NoModeEntry(string value)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse($$"""{ "ReplaceInventoryDialog": {{value}} }""");

        string error = Assert.Single(r.Errors);
        Assert.Contains("\"CompatModes\": { \"ReplaceInventoryDialog\": \"Force\" }", error);
        Assert.Contains("using the default (true)", error);
        Assert.Contains($"(got {value})", error);
        Assert.Empty(r.Warnings);
        Assert.True(r.Config.ReplaceInventoryDialog);
        Assert.Empty(r.Config.CompatModes);
        Assert.Equal(UixCompatMode.Auto, r.Config.CompatModeOf(UixCompatFeatures.ReplaceInventoryDialog, true));
    }

    [Fact]
    public void Parse_SwitchOff_DefaultWithSetFalseHint_NoModeEntry()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceInventoryDialog": "Off" }""");

        string error = Assert.Single(r.Errors);
        Assert.Contains("(got \"Off\")", error);
        Assert.Contains("to turn it off, set \"ReplaceInventoryDialog\": false.", error);
        Assert.DoesNotContain("CompatModes", error);
        Assert.Empty(r.Warnings);
        Assert.True(r.Config.ReplaceInventoryDialog);
        Assert.Empty(r.Config.CompatModes);
        Assert.Equal(UixCompatMode.Auto, r.Config.CompatModeOf(UixCompatFeatures.ReplaceInventoryDialog, true));
    }

    [Fact]
    public void Parse_SwitchForce_InAllFalseFile_OnlyThatKeyDefaults()
    {
        string json = AllFalseJson.Replace("\"ReplaceInventoryDialog\": false", "\"ReplaceInventoryDialog\": \"Force\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff with { ReplaceInventoryDialog = true }, r.Config);
        Assert.False(r.NeedsRewrite);
        string error = Assert.Single(r.Errors);
        Assert.Contains("\"CompatModes\": { \"ReplaceInventoryDialog\": \"Force\" }", error);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_SwitchTrue_WithCompatModesForce_NoWarning_ModeIsForce()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""
            {
              "ReplaceInventoryDialog": true,
              "CompatModes": { "ReplaceInventoryDialog": "Force" }
            }
            """);

        Assert.Empty(r.Warnings);
        Assert.Empty(r.Errors);
        Assert.True(r.Config.ReplaceInventoryDialog);
        Assert.Equal(UixCompatMode.Force, r.Config.CompatModeOf(UixCompatFeatures.ReplaceInventoryDialog, true));
    }

    [Fact]
    public void Parse_EveryKeyInvalid_OneErrorPerKey()
    {
        const string json = """
            {
              "ReplaceContainerDialog": 1,
              "ReplaceHotbar": "nope",
              "ReplaceWaypointDialogs": null,
              "ReplaceWorldMapFrame": [],
              "ReplaceTitleBarMovableMenu": "x",
              "ReplaceMachineDialogs": {},
              "ReplaceSelectorDialogs": 0.5,
              "ReplaceInventoryDialog": "maybe",
              "ReplaceCharacterDialog": -1,
              "ReplaceDeathScreen": [true],
              "ReplaceCharacterStatsPanel": "no",
              "ReplaceSettingsWindow": "off",
              "ReplaceTextInputDialogs": 2,
              "ReplaceBookDialogs": "yes please",
              "ReplaceJournalDialog": {},
              "ReplaceConfirmDialog": [false],
              "ReplaceHandbookDialog": "maybe",
              "ReplaceCharacterCreation": "perhaps",
              "ReplaceNpcDialogue": 7,
              "ReplaceSystemDialogs": "sometimes",
              "ReplaceTraderDialogs": 0.5,
              "ReplaceChatDialog": "often",
              "ReplaceCreativeInventory": 3,
              "ReplaceCreativeToolDialogs": "seldom",
              "RouteEscapeToPopups": [],
              "ReplaceJsonDialogs": "rarely",
              "ShowNutritionBar": "thin",
              "MergeEnvironmentPanel": 4,
              "ReplaceMainMenu": "sometimes",
              "ReplaceMainMenuWorlds": 5,
              "ReplaceMainMenuSettings": "later",
              "RestyleBetterModsScreen": [1],
              "RestyleLoadingScreens": "soon",
              "RestylePauseMenu": {},
              "CustomizePlaystyleAsDialog": "dialog",
              "ShowMovieCredits": "film",
              "ReplaceMainMenuWorldEdit": "edit",
              "QuickReturnHome": "quick",
              "ShowHomeLayerBehindScreens": "behind",
              "ReplaceMainMenuConfirm": "ask",
              "ReplaceMainMenuMessage": "note",
              "ReplaceMainMenuModDownloads": "download",
              "ReplaceMainMenuLoginUpdate": "login",
              "ReplaceMainMenuServerDashboard": "host",
              "RestyleMainMenuDevLog": "devlog",
              "SkinEvenBetterHandbook": "ebh",
              "RestyleBetterModsIconButtons": "icons",
              "RestyleBetterModsLicense": "window0",
              "RestyleBetterModsInstallQueue": "window1",
              "RestyleBetterModsLog": "window2",
              "RestyleBetterModsProgress": "window3",
              "RestyleBetterModsToasts": "window4",
              "RestyleBetterModsLicenseDialog": "window5",
              "RestyleBetterModsOpenPageDialog": "window6",
              "RestyleBetterModsPerformanceDialog": "window7",
              "RestyleBetterModsProfilesDialog": "window8",
              "RestyleBetterModsBrowserDialog": "window9",
              "RestyleBetterModsConfigDialog": "window10"
            }
            """;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Equal(58, r.Errors.Count);
        Assert.Equal(UixVanillaUiConfigJson.Keys.Count, r.Errors.Count);
        foreach (string key in UixVanillaUiConfigJson.Keys)
        {
            Assert.Contains(r.Errors, e => e.StartsWith($"\"{key}\" must be true or false (got ", StringComparison.Ordinal));
        }
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_InvalidValueAndMissingKeys_RewriteStillRequested()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceHotbar": 5 }""");
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Equal("\"ReplaceHotbar\" must be true or false (got 5); using the default (true).", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_UnknownKeys_WarnedAndIgnored()
    {
        string json = AllFalseJson.Replace("{", """{ "ReplaceInventory": false, "theme": "dark",""");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Equal(2, r.Warnings.Count);
        Assert.Contains(r.Warnings, w => w.Contains("ReplaceInventory"));
        Assert.Contains(r.Warnings, w => w.Contains("theme"));
    }

    [Fact]
    public void Parse_UnknownKeyOnly_DefaultsRewriteAndWarning()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "foo": 1 }""");
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Contains("foo", Assert.Single(r.Warnings));
    }

    [Fact]
    public void Parse_DuplicateKeyDifferentCase_DoesNotThrow()
    {
        const string json = """{ "ReplaceHotbar": false, "replacehotbar": true }""";
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.False(r.Config.ReplaceHotbar); // first match wins
    }

    [Fact]
    public void Parse_DuplicateKeyExactCase_NeverThrows()
    {
        const string json = """{ "ReplaceHotbar": false, "ReplaceHotbar": true }""";
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.NotNull(r);
        Assert.NotNull(r.Config);
    }

    // ---------- Serialize ----------

    [Fact]
    public void Serialize_IndentedWithEveryKeyInOrder()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);

        Assert.Contains("\n", text);
        int previous = -1;
        foreach (string key in UixVanillaUiConfigJson.Keys)
        {
            int at = text.IndexOf($"\"{key}\": true", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order in:\n{text}");
            previous = at;
        }
    }

    [Theory]
    [MemberData(nameof(AllCombinations))]
    public void Serialize_RoundTripsThroughParse(string pattern, UixVanillaUiConfig config)
    {
        Assert.False(string.IsNullOrEmpty(pattern));
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_NullThrows()
    {
        Assert.Throws<ArgumentNullException>(() => UixVanillaUiConfigJson.Serialize(null!));
    }

    // ---------- Duplicate keys ----------

    [Fact]
    public void Parse_DuplicateKeyExactCase_FirstWinsWithOneWarning()
    {
        string json = AllFalseJson.Replace("\"ReplaceHotbar\": false", "\"ReplaceHotbar\": false, \"ReplaceHotbar\": true");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("\"ReplaceHotbar\"", warning);
        Assert.Contains("more than once", warning);
    }

    [Fact]
    public void Parse_DuplicateKeyCaseVariant_FirstWinsWithOneWarning()
    {
        string json = AllFalseJson.Replace("\"ReplaceHotbar\": false", "\"ReplaceHotbar\": false, \"REPLACEHOTBAR\": true, \"replacehotbar\": true");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(AllOff, r.Config);
        Assert.Contains("more than once", Assert.Single(r.Warnings));
    }

    [Fact]
    public void Parse_DuplicateModListKey_FirstWinsWithOneWarning()
    {
        string json = AllFalseJson.Replace("{", """{ "HotbarIncompatibleMods": ["a"], "hotbarincompatiblemods": ["b"],""");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(new[] { "a" }, r.Config.HotbarIncompatibleMods);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains("HotbarIncompatibleMods", warning);
        Assert.Contains("more than once", warning);
    }

    // ---------- HotbarIncompatibleMods ----------

    [Fact]
    public void HotbarIncompatibleMods_DefaultsAndKey()
    {
        Assert.Equal(new[] { "hudui", "openhand", "esconfiggui" }, UixVanillaUiConfig.DefaultHotbarIncompatibleMods);
        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, UixVanillaUiConfig.Default.HotbarIncompatibleMods);
        Assert.Equal("HotbarIncompatibleMods", UixVanillaUiConfigJson.HotbarIncompatibleModsKey);
        Assert.DoesNotContain(UixVanillaUiConfigJson.HotbarIncompatibleModsKey, UixVanillaUiConfigJson.Keys);
    }

    [Theory]
    [InlineData("HotbarIncompatibleMods")]
    [InlineData("hotbarincompatiblemods")]
    [InlineData("HOTBARINCOMPATIBLEMODS")]
    public void IsKnownKey_ModList(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" HudUI ", "hudui")]
    [InlineData("Open-Hand", "open-hand")]
    [InlineData("hudui", "hudui")]
    public void SanitizeModId(string? id, string? expected)
    {
        Assert.Equal(expected, UixVanillaUiConfigJson.SanitizeModId(id));
    }

    [Fact]
    public void Parse_ModListMissing_DefaultList_NoRewriteNoWarning()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(AllFalseJson);
        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, r.Config.HotbarIncompatibleMods);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_ModList_SanitisedDeduplicated_OneWarning()
    {
        string json = AllFalseJson.Replace("{", """{ "HotbarIncompatibleMods": [" HudUI ", "hudui", "", 5, null, "Other"],""");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(new[] { "hudui", "other" }, r.Config.HotbarIncompatibleMods);
        Assert.False(r.NeedsRewrite);
        Assert.Contains("HotbarIncompatibleMods", Assert.Single(r.Warnings));
    }

    [Fact]
    public void Parse_ModList_DuplicatesOnly_NoWarning()
    {
        string json = AllFalseJson.Replace("{", """{ "HotbarIncompatibleMods": ["HudUI", " hudui"],""");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(new[] { "hudui" }, r.Config.HotbarIncompatibleMods);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("\"hudui\"")]
    [InlineData("{ \"hudui\": true }")]
    [InlineData("5")]
    [InlineData("null")]
    [InlineData("true")]
    public void Parse_ModListNotAnArray_DefaultWithWarning(string value)
    {
        string json = AllFalseJson.Replace("{", $$"""{ "HotbarIncompatibleMods": {{value}},""");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, r.Config.HotbarIncompatibleMods);
        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Contains("HotbarIncompatibleMods", Assert.Single(r.Warnings));
    }

    [Fact]
    public void Parse_ModListEmptyArray_EmptyListNoWarning()
    {
        string json = AllFalseJson.Replace("{", """{ "HotbarIncompatibleMods": [],""");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Empty(r.Config.HotbarIncompatibleMods);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_ModListOnly_SwitchesMissing_RewriteRequested()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "HotbarIncompatibleMods": ["x"] }""");
        Assert.Equal(new[] { "x" }, r.Config.HotbarIncompatibleMods);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WritesModList_Sanitised()
    {
        var config = new UixVanillaUiConfig { HotbarIncompatibleMods = new[] { " HudUI ", "", "Other" } };
        string text = UixVanillaUiConfigJson.Serialize(config);

        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(new[] { "hudui", "other" }, r.Config.HotbarIncompatibleMods);
        Assert.Empty(r.Warnings);
        Assert.Contains("\"HotbarIncompatibleMods\"", text);
        Assert.DoesNotContain("HudUI", text);
    }

    [Fact]
    public void Serialize_DefaultWritesDefaultList()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        foreach (string id in UixVanillaUiConfig.DefaultHotbarIncompatibleMods)
        {
            Assert.Contains($"\"{id}\"", text);
        }
    }

    [Fact]
    public void Serialize_NullModList_WritesDefault()
    {
        var config = new UixVanillaUiConfig { HotbarIncompatibleMods = null! };
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(UixVanillaUiConfig.DefaultHotbarIncompatibleMods, r.Config.HotbarIncompatibleMods);
    }

    private static string[] WrittenModList(string text) =>
        System.Text.Json.Nodes.JsonNode.Parse(text)![UixVanillaUiConfigJson.HotbarIncompatibleModsKey]!
            .AsArray().Select(n => n!.GetValue<string>()).ToArray();

    [Fact]
    public void Serialize_ModList_DeduplicatesCaseInsensitive_FirstWins()
    {
        var config = new UixVanillaUiConfig { HotbarIncompatibleMods = new[] { "HudUI", "hudui", " HUDUI ", "other", "Other" } };
        string text = UixVanillaUiConfigJson.Serialize(config);

        Assert.Equal(new[] { "hudui", "other" }, WrittenModList(text));
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(new[] { "hudui", "other" }, r.Config.HotbarIncompatibleMods);
        Assert.Empty(r.Warnings);
        Assert.False(r.NeedsRewrite);
    }

    [Fact]
    public void Serialize_ModList_KeepsFirstOccurrenceOrder()
    {
        var config = new UixVanillaUiConfig { HotbarIncompatibleMods = new[] { "b", "A", "B", "c", "a", "", "  " } };
        Assert.Equal(new[] { "b", "a", "c" }, WrittenModList(UixVanillaUiConfigJson.Serialize(config)));
    }

    [Fact]
    public void Serialize_ModList_DuplicatesOnly_WritesSingleEntry()
    {
        var config = new UixVanillaUiConfig { HotbarIncompatibleMods = new[] { "OpenHand", "openhand", "OPENHAND" } };
        Assert.Equal(new[] { "openhand" }, WrittenModList(UixVanillaUiConfigJson.Serialize(config)));
    }

    [Fact]
    public void Serialize_Default_WritesDefaultListExactly()
    {
        Assert.Equal(new[] { "hudui", "openhand", "esconfiggui" },
            WrittenModList(UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default)));
        Assert.DoesNotContain("hudshelf", UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Serialize_ThenParse_OfDuplicateList_EqualsParseOfSameList()
    {
        string[] ids = { "Zeta", "zeta", " Alpha", "ALPHA ", "beta" };
        var config = new UixVanillaUiConfig { HotbarIncompatibleMods = ids };
        string json = AllFalseJson.Replace("{", $$"""{ "HotbarIncompatibleMods": [{{string.Join(",", ids.Select(i => $"\"{i}\""))}}],""");

        UixVanillaUiConfigResult viaSerialize = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        UixVanillaUiConfigResult viaParse = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(viaParse.Config.HotbarIncompatibleMods, viaSerialize.Config.HotbarIncompatibleMods);
        Assert.Equal(new[] { "zeta", "alpha", "beta" }, viaSerialize.Config.HotbarIncompatibleMods);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hudui")]
    [InlineData("a,b,c-d")]
    public void Serialize_ModList_RoundTrips(string csv)
    {
        string[] mods = csv.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var config = AllOff with { HotbarIncompatibleMods = mods };
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Equality_ModListByContent()
    {
        var a = new UixVanillaUiConfig { HotbarIncompatibleMods = new List<string> { "a", "b" } };
        var b = new UixVanillaUiConfig { HotbarIncompatibleMods = new[] { "a", "b" } };
        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());

        Assert.NotEqual(a, b with { HotbarIncompatibleMods = new[] { "b", "a" } });
        Assert.NotEqual(a, b with { HotbarIncompatibleMods = new[] { "a" } });
        Assert.NotEqual(a, b with { HotbarIncompatibleMods = new[] { "a", "B" } });
        Assert.NotEqual(a, b with { HotbarIncompatibleMods = null! });
        Assert.NotEqual(a, b with { ReplaceHotbar = false });
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void Equality_NullModLists_EqualAndHashable()
    {
        var a = new UixVanillaUiConfig { HotbarIncompatibleMods = null! };
        var b = new UixVanillaUiConfig { HotbarIncompatibleMods = null! };
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    // ---------- Global restyle switches (RestyleKeys) ----------

    private static readonly string[] RestyleNames =
        {
            "RestyleScrollbars", "RestyleSlotTints", "RestyleInsets", "RestyleSwitches", "RestyleDialogBackgrounds", "RestyleGameOverlays",
            "RestyleStatbars", "RestyleItemTooltips", "RestyleKeyHints", "HideVanillaFocusOverlay", "RestyleBlockInfoHud",
            "RestyleTutorialHud", "RestyleBossBarLabel", "RestyleDevToolDialogs", "RestyleTextButtons", "RestyleSliders",
            "RestyleDropDowns", "RestyleToggleButtons", "RestyleTextInputs", "RestyleSlotGrids",
        };

    private static readonly UixVanillaUiConfig RestyleOff = new()
    {
        RestyleScrollbars = false,
        RestyleSlotTints = false,
        RestyleInsets = false,
        RestyleSwitches = false,
        RestyleDialogBackgrounds = false,
        RestyleGameOverlays = false,
        RestyleStatbars = false,
        RestyleItemTooltips = false,
        RestyleKeyHints = false,
        HideVanillaFocusOverlay = false,
        RestyleBlockInfoHud = false,
        RestyleTutorialHud = false,
        RestyleBossBarLabel = false,
        RestyleDevToolDialogs = false,
        RestyleTextButtons = false,
        RestyleSliders = false,
        RestyleDropDowns = false,
        RestyleToggleButtons = false,
        RestyleTextInputs = false,
        RestyleSlotGrids = false,
    };

    /// <summary>
    /// A document with every replacement key true and every restyle key false, except <paramref name="omit"/> (left out) and
    /// <paramref name="overrides"/> (raw JSON text after the key, which may itself hold extra properties).
    /// </summary>
    private static string RestyleOffJson(string? omit = null, params (string Key, string Raw)[] overrides)
    {
        var entries = new List<string>();
        foreach (string key in UixVanillaUiConfigJson.Keys)
        {
            entries.Add($"\"{key}\": true");
        }
        foreach (string key in UixVanillaUiConfigJson.RestyleKeys)
        {
            if (key == omit)
            {
                continue;
            }
            string raw = overrides.FirstOrDefault(o => o.Key == key).Raw ?? "false";
            entries.Add($"\"{key}\": {raw}");
        }
        return "{\n  " + string.Join(",\n  ", entries) + "\n}";
    }

    public static IEnumerable<object[]> RestyleKeyNames() => RestyleNames.Select(k => new object[] { k });

    private static UixVanillaUiConfig WithRestyle(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "RestyleScrollbars" => c with { RestyleScrollbars = value },
        "RestyleSlotTints" => c with { RestyleSlotTints = value },
        "RestyleInsets" => c with { RestyleInsets = value },
        "RestyleSwitches" => c with { RestyleSwitches = value },
        "RestyleDialogBackgrounds" => c with { RestyleDialogBackgrounds = value },
        "RestyleGameOverlays" => c with { RestyleGameOverlays = value },
        "RestyleStatbars" => c with { RestyleStatbars = value },
        "RestyleItemTooltips" => c with { RestyleItemTooltips = value },
        "RestyleKeyHints" => c with { RestyleKeyHints = value },
        "HideVanillaFocusOverlay" => c with { HideVanillaFocusOverlay = value },
        "RestyleBlockInfoHud" => c with { RestyleBlockInfoHud = value },
        "RestyleTutorialHud" => c with { RestyleTutorialHud = value },
        "RestyleBossBarLabel" => c with { RestyleBossBarLabel = value },
        "RestyleDevToolDialogs" => c with { RestyleDevToolDialogs = value },
        "RestyleTextButtons" => c with { RestyleTextButtons = value },
        "RestyleSliders" => c with { RestyleSliders = value },
        "RestyleDropDowns" => c with { RestyleDropDowns = value },
        "RestyleToggleButtons" => c with { RestyleToggleButtons = value },
        "RestyleTextInputs" => c with { RestyleTextInputs = value },
        "RestyleSlotGrids" => c with { RestyleSlotGrids = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    [Fact]
    public void Default_EveryRestyleSwitchOn()
    {
        UixVanillaUiConfig d = UixVanillaUiConfig.Default;
        Assert.True(d.RestyleScrollbars);
        Assert.True(d.RestyleSlotTints);
        Assert.True(d.RestyleInsets);
        Assert.True(d.RestyleSwitches);
        Assert.True(d.RestyleDialogBackgrounds);
    }

    [Fact]
    public void RestyleKeys_InFileOrder_MatchPropertyNames_DisjointFromKeys()
    {
        Assert.Equal(RestyleNames, UixVanillaUiConfigJson.RestyleKeys);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleScrollbars), UixVanillaUiConfigJson.RestyleScrollbarsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleSlotTints), UixVanillaUiConfigJson.RestyleSlotTintsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleInsets), UixVanillaUiConfigJson.RestyleInsetsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleSwitches), UixVanillaUiConfigJson.RestyleSwitchesKey);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleDialogBackgrounds), UixVanillaUiConfigJson.RestyleDialogBackgroundsKey);
        Assert.Empty(UixVanillaUiConfigJson.RestyleKeys.Intersect(UixVanillaUiConfigJson.Keys, StringComparer.OrdinalIgnoreCase));
        Assert.DoesNotContain(UixVanillaUiConfigJson.HotbarIncompatibleModsKey, UixVanillaUiConfigJson.RestyleKeys);
    }

    [Theory]
    [MemberData(nameof(RestyleKeyNames))]
    public void IsKnownKey_RestyleKeys_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToUpperInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToLowerInvariant()));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key + "s"));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(" " + key));
    }

    [Theory]
    [MemberData(nameof(RestyleKeyNames))]
    public void Equality_IncludesEachRestyleSwitch(string key)
    {
        UixVanillaUiConfig off = WithRestyle(UixVanillaUiConfig.Default, key, false);
        UixVanillaUiConfig offAgain = WithRestyle(new UixVanillaUiConfig(), key, false);
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
    }

    [Fact]
    public void Parse_CompleteWithRestyleKeys_NoFlagsNoWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(RestyleOffJson());
        Assert.Equal(RestyleOff, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_OldFileWithoutRestyleKeys_DefaultsOn_MissingRestyle_NoRewriteNoWarnings()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(AllFalseJson);
        Assert.Equal(AllOff, r.Config);
        Assert.True(r.Config.RestyleScrollbars && r.Config.RestyleSlotTints && r.Config.RestyleInsets && r.Config.RestyleSwitches
            && r.Config.RestyleDialogBackgrounds);
        Assert.False(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(RestyleKeyNames))]
    public void Parse_OneRestyleKeyMissing_SetsMissingRestyleOnly(string key)
    {
        string json = RestyleOffJson(omit: key);
        Assert.DoesNotContain(key, json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(WithRestyle(RestyleOff, key, true), r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_ReplaceKeyMissingRestylePresent_NeedsRewriteOnly()
    {
        string json = RestyleOffJson().Replace("\"ReplaceHotbar\": true,", "");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(RestyleOff, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_EmptyObject_BothFlags()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("{}");
        Assert.True(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("[]")]
    public void Parse_EmptyOrMalformed_MissingRestyleNotSet(string json)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.False(r.MissingRestyleKeys);
    }

    [Fact]
    public void Parse_OnlyRestyleKeys_ReadsThemAndFlagsBoth()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "RestyleInsets": false, "RestyleSwitches": false }""");
        Assert.Equal(new UixVanillaUiConfig { RestyleInsets = false, RestyleSwitches = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_RestyleKeysCaseInsensitive()
    {
        string json = RestyleOffJson()
            .Replace("\"RestyleScrollbars\"", "\"restylescrollbars\"")
            .Replace("\"RestyleSlotTints\"", "\"RESTYLESLOTTINTS\"")
            .Replace("\"RestyleDialogBackgrounds\"", "\"restyleDialogbackgrounds\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(RestyleOff, r.Config);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(RestyleKeyNames))]
    public void Parse_DuplicateRestyleKey_FirstWinsWithOneWarning(string key)
    {
        string json = RestyleOffJson(null, (key, $"false, \"{key.ToLowerInvariant()}\": true, \"{key}\": true"));
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);

        Assert.Equal(RestyleOff, r.Config);
        Assert.False(r.MissingRestyleKeys);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains($"\"{key}\"", warning);
        Assert.Contains("more than once", warning);
    }

    [Theory]
    [InlineData("\"false\"", false, true, false)]
    [InlineData("\" True \"", true, true, false)]
    [InlineData("0", true, false, true)]
    [InlineData("null", true, false, true)]
    [InlineData("\"no\"", true, false, true)]
    [InlineData("[]", true, false, true)]
    [InlineData("{}", true, false, true)]
    [InlineData("false", false, false, false)]
    public void Parse_RestyleValue_LenientOrDefault(string raw, bool expected, bool warns, bool errs)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(RestyleOffJson(null, ("RestyleInsets", raw)));

        Assert.Equal(expected, r.Config.RestyleInsets);
        Assert.False(r.Config.RestyleSwitches); // neighbours unaffected
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        if (warns)
        {
            Assert.Contains("RestyleInsets", Assert.Single(r.Warnings));
        }
        else
        {
            Assert.Empty(r.Warnings);
        }
        if (errs)
        {
            Assert.Equal($"\"RestyleInsets\" must be true or false (got {raw}); using the default (true).", Assert.Single(r.Errors));
        }
        else
        {
            Assert.Empty(r.Errors);
        }
    }

    [Fact]
    public void Serialize_RestyleKeysAfterReplaceKeysBeforeModList()
    {
        string text = UixVanillaUiConfigJson.Serialize(RestyleOff);
        int previous = -1;
        foreach (string key in UixVanillaUiConfigJson.Keys)
        {
            int at = text.IndexOf($"\"{key}\": true", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order in:\n{text}");
            previous = at;
        }
        foreach (string key in UixVanillaUiConfigJson.RestyleKeys)
        {
            int at = text.IndexOf($"\"{key}\": false", StringComparison.Ordinal);
            Assert.True(at > previous, $"{key} missing or out of order in:\n{text}");
            previous = at;
        }
        Assert.True(text.IndexOf($"\"{UixVanillaUiConfigJson.HotbarIncompatibleModsKey}\"", StringComparison.Ordinal) > previous,
            $"HotbarIncompatibleMods must follow the restyle keys in:\n{text}");
    }

    public static IEnumerable<object[]> RestyleCombinations() =>
        Enumerable.Range(0, 32).Select(bits => new object[]
        {
            new UixVanillaUiConfig
            {
                ReplaceHotbar = (bits & 1) == 0,
                RestyleScrollbars = (bits & 1) != 0,
                RestyleSlotTints = (bits & 2) != 0,
                RestyleInsets = (bits & 4) != 0,
                RestyleSwitches = (bits & 8) != 0,
                RestyleDialogBackgrounds = (bits & 16) != 0,
            },
        });

    [Theory]
    [MemberData(nameof(RestyleCombinations))]
    public void Serialize_RestyleRoundTripsThroughParse(UixVanillaUiConfig config)
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(config));
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Rewrite_OldFile_KeepsReplaceValuesAndAddsRestyleDefaults()
    {
        // The host's rewrite path: parse an old file (MissingRestyleKeys), write Serialize(result.Config), parse again.
        UixVanillaUiConfigResult old = UixVanillaUiConfigJson.Parse(AllFalseJson);
        Assert.True(old.MissingRestyleKeys);

        string rewritten = UixVanillaUiConfigJson.Serialize(old.Config);
        foreach (string key in UixVanillaUiConfigJson.RestyleKeys)
        {
            Assert.Contains($"\"{key}\": true", rewritten);
        }
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(AllOff, again.Config);
        Assert.False(again.NeedsRewrite);
        Assert.False(again.MissingRestyleKeys);
        Assert.Empty(again.Warnings);
    }

    [Fact]
    public void Rewrite_PreservesExplicitRestyleValueWhenOthersMissing()
    {
        UixVanillaUiConfigResult partial = UixVanillaUiConfigJson.Parse(AllFalseJson.Replace("{", """{ "RestyleSlotTints": false,"""));
        Assert.True(partial.MissingRestyleKeys);
        Assert.False(partial.Config.RestyleSlotTints);

        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(UixVanillaUiConfigJson.Serialize(partial.Config));
        Assert.Equal(AllOff with { RestyleSlotTints = false }, again.Config);
        Assert.False(again.MissingRestyleKeys);
        Assert.False(again.NeedsRewrite);
    }

    [Fact]
    public void RestyleMissing_WithInvalidReplaceValue_FlagsIndependent()
    {
        string json = AllFalseJson.Replace("\"ReplaceHotbar\": false", "\"ReplaceHotbar\": 3");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.ReplaceHotbar); // invalid -> default
        Assert.False(r.NeedsRewrite);
        Assert.True(r.MissingRestyleKeys);
        Assert.Contains("ReplaceHotbar", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    // ---------- Batch 4 core-window keys (inventory / character / death screen) ----------

    private static readonly string[] CoreWindowNames =
        {
            "ReplaceInventoryDialog", "ReplaceCharacterDialog", "ReplaceDeathScreen", "ReplaceCharacterStatsPanel", "ReplaceSettingsWindow",
            "ReplaceTextInputDialogs", "ReplaceBookDialogs", "ReplaceJournalDialog", "ReplaceConfirmDialog", "ReplaceHandbookDialog",
            "ReplaceCharacterCreation", "ReplaceNpcDialogue", "ReplaceSystemDialogs", "ReplaceTraderDialogs",
            "ReplaceChatDialog", "ReplaceCreativeInventory", "ReplaceCreativeToolDialogs", "RouteEscapeToPopups",
            "ReplaceJsonDialogs", "ShowNutritionBar", "MergeEnvironmentPanel", "ReplaceMainMenu",
            "ReplaceMainMenuWorlds", "ReplaceMainMenuSettings", "RestyleBetterModsScreen", "RestyleLoadingScreens",
            "RestylePauseMenu", "CustomizePlaystyleAsDialog", "ShowMovieCredits", "ReplaceMainMenuWorldEdit",
            "QuickReturnHome", "ShowHomeLayerBehindScreens", "ReplaceMainMenuConfirm", "ReplaceMainMenuMessage",
            "ReplaceMainMenuModDownloads", "ReplaceMainMenuLoginUpdate", "ReplaceMainMenuServerDashboard", "RestyleMainMenuDevLog",
            "SkinEvenBetterHandbook", "RestyleBetterModsIconButtons", "RestyleBetterModsLicense", "RestyleBetterModsInstallQueue",
            "RestyleBetterModsLog", "RestyleBetterModsProgress", "RestyleBetterModsToasts", "RestyleBetterModsLicenseDialog",
            "RestyleBetterModsOpenPageDialog", "RestyleBetterModsPerformanceDialog", "RestyleBetterModsProfilesDialog",
            "RestyleBetterModsBrowserDialog", "RestyleBetterModsConfigDialog",
        };

    public static IEnumerable<object[]> CoreWindowKeyNames() => CoreWindowNames.Select(k => new object[] { k });

    private static UixVanillaUiConfig WithCoreWindow(UixVanillaUiConfig c, string key, bool value) => key switch
    {
        "ReplaceInventoryDialog" => c with { ReplaceInventoryDialog = value },
        "ReplaceCharacterDialog" => c with { ReplaceCharacterDialog = value },
        "ReplaceDeathScreen" => c with { ReplaceDeathScreen = value },
        "ReplaceCharacterStatsPanel" => c with { ReplaceCharacterStatsPanel = value },
        "ReplaceSettingsWindow" => c with { ReplaceSettingsWindow = value },
        "ReplaceTextInputDialogs" => c with { ReplaceTextInputDialogs = value },
        "ReplaceBookDialogs" => c with { ReplaceBookDialogs = value },
        "ReplaceJournalDialog" => c with { ReplaceJournalDialog = value },
        "ReplaceConfirmDialog" => c with { ReplaceConfirmDialog = value },
        "ReplaceHandbookDialog" => c with { ReplaceHandbookDialog = value },
        "ReplaceCharacterCreation" => c with { ReplaceCharacterCreation = value },
        "ReplaceNpcDialogue" => c with { ReplaceNpcDialogue = value },
        "ReplaceSystemDialogs" => c with { ReplaceSystemDialogs = value },
        "ReplaceTraderDialogs" => c with { ReplaceTraderDialogs = value },
        "ReplaceChatDialog" => c with { ReplaceChatDialog = value },
        "ReplaceCreativeInventory" => c with { ReplaceCreativeInventory = value },
        "ReplaceCreativeToolDialogs" => c with { ReplaceCreativeToolDialogs = value },
        "RouteEscapeToPopups" => c with { RouteEscapeToPopups = value },
        "ReplaceJsonDialogs" => c with { ReplaceJsonDialogs = value },
        "ShowNutritionBar" => c with { ShowNutritionBar = value },
        "MergeEnvironmentPanel" => c with { MergeEnvironmentPanel = value },
        "ReplaceMainMenu" => c with { ReplaceMainMenu = value },
        "ReplaceMainMenuWorlds" => c with { ReplaceMainMenuWorlds = value },
        "ReplaceMainMenuSettings" => c with { ReplaceMainMenuSettings = value },
        "RestyleBetterModsScreen" => c with { RestyleBetterModsScreen = value },
        "RestyleLoadingScreens" => c with { RestyleLoadingScreens = value },
        "RestylePauseMenu" => c with { RestylePauseMenu = value },
        "CustomizePlaystyleAsDialog" => c with { CustomizePlaystyleAsDialog = value },
        "ShowMovieCredits" => c with { ShowMovieCredits = value },
        "ReplaceMainMenuWorldEdit" => c with { ReplaceMainMenuWorldEdit = value },
        "QuickReturnHome" => c with { QuickReturnHome = value },
        "ShowHomeLayerBehindScreens" => c with { ShowHomeLayerBehindScreens = value },
        "ReplaceMainMenuConfirm" => c with { ReplaceMainMenuConfirm = value },
        "ReplaceMainMenuMessage" => c with { ReplaceMainMenuMessage = value },
        "ReplaceMainMenuModDownloads" => c with { ReplaceMainMenuModDownloads = value },
        "ReplaceMainMenuLoginUpdate" => c with { ReplaceMainMenuLoginUpdate = value },
        "ReplaceMainMenuServerDashboard" => c with { ReplaceMainMenuServerDashboard = value },
        "RestyleMainMenuDevLog" => c with { RestyleMainMenuDevLog = value },
        "SkinEvenBetterHandbook" => c with { SkinEvenBetterHandbook = value },
        "RestyleBetterModsIconButtons" => c with { RestyleBetterModsIconButtons = value },
        "RestyleBetterModsLicense" => c with { RestyleBetterModsLicense = value },
        "RestyleBetterModsInstallQueue" => c with { RestyleBetterModsInstallQueue = value },
        "RestyleBetterModsLog" => c with { RestyleBetterModsLog = value },
        "RestyleBetterModsProgress" => c with { RestyleBetterModsProgress = value },
        "RestyleBetterModsToasts" => c with { RestyleBetterModsToasts = value },
        "RestyleBetterModsLicenseDialog" => c with { RestyleBetterModsLicenseDialog = value },
        "RestyleBetterModsOpenPageDialog" => c with { RestyleBetterModsOpenPageDialog = value },
        "RestyleBetterModsPerformanceDialog" => c with { RestyleBetterModsPerformanceDialog = value },
        "RestyleBetterModsProfilesDialog" => c with { RestyleBetterModsProfilesDialog = value },
        "RestyleBetterModsBrowserDialog" => c with { RestyleBetterModsBrowserDialog = value },
        "RestyleBetterModsConfigDialog" => c with { RestyleBetterModsConfigDialog = value },
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    [Fact]
    public void CoreWindow_DefaultsOn_KeyConstants()
    {
        UixVanillaUiConfig d = UixVanillaUiConfig.Default;
        Assert.True(d.ReplaceInventoryDialog);
        Assert.True(d.ReplaceCharacterDialog);
        Assert.True(d.ReplaceDeathScreen);
        Assert.Equal("ReplaceInventoryDialog", UixVanillaUiConfigJson.ReplaceInventoryDialogKey);
        Assert.Equal("ReplaceCharacterDialog", UixVanillaUiConfigJson.ReplaceCharacterDialogKey);
        Assert.Equal("ReplaceDeathScreen", UixVanillaUiConfigJson.ReplaceDeathScreenKey);
    }

    [Fact]
    public void CoreWindow_KeysAppendedLast()
    {
        Assert.Equal(CoreWindowNames, UixVanillaUiConfigJson.Keys.Skip(UixVanillaUiConfigJson.Keys.Count - CoreWindowNames.Length));
        Assert.DoesNotContain(UixVanillaUiConfigJson.RestyleKeys, k => CoreWindowNames.Contains(k));
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToLowerInvariant()));
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key.ToUpperInvariant()));
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key + "s"));
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_EqualityAndHash_IncludeKey(string key)
    {
        UixVanillaUiConfig on = WithCoreWindow(AllOff, key, true);
        Assert.NotEqual(AllOff, on);
        Assert.Equal(on, WithCoreWindow(AllOff, key, true));
        Assert.Equal(on.GetHashCode(), WithCoreWindow(AllOff, key, true).GetHashCode());
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_Parse_SingleKeyOnOthersOff(string key)
    {
        string json = AllFalseJson.Replace($"\"{key}\": false", $"\"{key}\": true");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(WithCoreWindow(AllOff, key, true), r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void CoreWindow_Parse_OldFileWithoutTheKeys_DefaultsOnAndRewrites()
    {
        const string json = """
            {
              "ReplaceContainerDialog": false,
              "ReplaceHotbar": false,
              "ReplaceWaypointDialogs": false,
              "ReplaceWorldMapFrame": false,
              "ReplaceTitleBarMovableMenu": false,
              "ReplaceMachineDialogs": false,
              "ReplaceSelectorDialogs": false
            }
            """;
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(AllOff with { ReplaceInventoryDialog = true, ReplaceCharacterDialog = true, ReplaceDeathScreen = true, ReplaceCharacterStatsPanel = true,
                ReplaceSettingsWindow = true, ReplaceTextInputDialogs = true, ReplaceBookDialogs = true, ReplaceJournalDialog = true,
                ReplaceConfirmDialog = true, ReplaceHandbookDialog = true, ReplaceCharacterCreation = true, ReplaceNpcDialogue = true,
                ReplaceSystemDialogs = true, ReplaceTraderDialogs = true, ReplaceChatDialog = true, ReplaceCreativeInventory = true,
                ReplaceCreativeToolDialogs = true, RouteEscapeToPopups = true, ReplaceJsonDialogs = true, ShowNutritionBar = true,
                MergeEnvironmentPanel = true, ReplaceMainMenu = true, ReplaceMainMenuWorlds = true, ReplaceMainMenuSettings = true,
                RestyleBetterModsScreen = true, RestyleLoadingScreens = true, RestylePauseMenu = true,
                CustomizePlaystyleAsDialog = true, ShowMovieCredits = true, ReplaceMainMenuWorldEdit = true, QuickReturnHome = true,
                ShowHomeLayerBehindScreens = true, ReplaceMainMenuConfirm = true, ReplaceMainMenuMessage = true,
                ReplaceMainMenuModDownloads = true, ReplaceMainMenuLoginUpdate = true, ReplaceMainMenuServerDashboard = true,
                RestyleMainMenuDevLog = true, SkinEvenBetterHandbook = true,
                RestyleBetterModsIconButtons = true, RestyleBetterModsLicense = true, RestyleBetterModsInstallQueue = true,
                RestyleBetterModsLog = true, RestyleBetterModsProgress = true, RestyleBetterModsToasts = true,
                RestyleBetterModsLicenseDialog = true, RestyleBetterModsOpenPageDialog = true, RestyleBetterModsPerformanceDialog = true,
                RestyleBetterModsProfilesDialog = true, RestyleBetterModsBrowserDialog = true, RestyleBetterModsConfigDialog = true },
            r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_Parse_OneKeyMissing_DefaultsThatKeyOn(string key)
    {
        string json = AllFalseJson.Replace($",\n  \"{key}\": false", string.Empty).Replace($"\"{key}\": false,", string.Empty)
            .Replace($",\r\n  \"{key}\": false", string.Empty);
        Assert.DoesNotContain($"\"{key}\"", json); // quoted: ReplaceMainMenu is a prefix of ReplaceMainMenuWorlds / Settings
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(WithCoreWindow(AllOff, key, true), r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_Parse_InvalidValue_DefaultOnWithError(string key)
    {
        string json = AllFalseJson.Replace($"\"{key}\": false", $"\"{key}\": 1");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(WithCoreWindow(AllOff, key, true), r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.Equal($"\"{key}\" must be true or false (got 1); using the default (true).", Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_Parse_DuplicateExactCase_FirstWinsWithOneWarning(string key)
    {
        string json = AllFalseJson.Replace($"\"{key}\": false", $"\"{key}\": false, \"{key}\": true");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(AllOff, r.Config);
        Assert.False(r.NeedsRewrite);
        string warning = Assert.Single(r.Warnings);
        Assert.Contains($"\"{key}\"", warning);
        Assert.Contains("more than once", warning);
    }

    [Theory]
    [MemberData(nameof(CoreWindowKeyNames))]
    public void CoreWindow_Parse_DuplicateCaseVariant_FirstWins(string key)
    {
        string json = AllFalseJson.Replace($"\"{key}\": false",
            $"\"{key.ToLowerInvariant()}\": true, \"{key}\": false, \"{key.ToUpperInvariant()}\": false");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.Equal(WithCoreWindow(AllOff, key, true), r.Config);
        Assert.Contains("more than once", Assert.Single(r.Warnings));
    }

    [Fact]
    public void CoreWindow_Serialize_AfterSelectorDialogs_InOrder_WithValues()
    {
        UixVanillaUiConfig config = AllOff with { ReplaceInventoryDialog = true, ReplaceDeathScreen = true };
        string text = UixVanillaUiConfigJson.Serialize(config);

        int selector = text.IndexOf("\"ReplaceSelectorDialogs\": false", StringComparison.Ordinal);
        int inventory = text.IndexOf("\"ReplaceInventoryDialog\": true", StringComparison.Ordinal);
        int character = text.IndexOf("\"ReplaceCharacterDialog\": false", StringComparison.Ordinal);
        int death = text.IndexOf("\"ReplaceDeathScreen\": true", StringComparison.Ordinal);
        Assert.True(selector >= 0, text);
        Assert.True(inventory > selector, text);
        Assert.True(character > inventory, text);
        Assert.True(death > character, text);
        foreach (string restyle in UixVanillaUiConfigJson.RestyleKeys)
        {
            Assert.True(text.IndexOf($"\"{restyle}\"", StringComparison.Ordinal) > death, $"{restyle} before ReplaceDeathScreen:\n{text}");
        }
        Assert.Equal(config, UixVanillaUiConfigJson.Parse(text).Config);
    }

    // ---------- HideVanillaFocusOverlay (wave 5 review) ----------

    [Fact]
    public void HideVanillaFocusOverlay_DefaultTrue_KeyFollowsRestyleKeyHints()
    {
        Assert.True(UixVanillaUiConfig.Default.HideVanillaFocusOverlay);
        Assert.True(new UixVanillaUiConfig().HideVanillaFocusOverlay);
        Assert.Equal(nameof(UixVanillaUiConfig.HideVanillaFocusOverlay), UixVanillaUiConfigJson.HideVanillaFocusOverlayKey);
        List<string> keys = UixVanillaUiConfigJson.RestyleKeys.ToList();
        Assert.True(keys.IndexOf("RestyleKeyHints") >= 0);
        Assert.Equal(keys.IndexOf("RestyleKeyHints") + 1, keys.IndexOf("HideVanillaFocusOverlay"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HideVanillaFocusOverlay_SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"HideVanillaFocusOverlay\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.HideVanillaFocusOverlay);
        Assert.Equal(config, r.Config);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void HideVanillaFocusOverlay_InEqualityAndHash()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        UixVanillaUiConfig offAgain = new UixVanillaUiConfig { HideVanillaFocusOverlay = false };
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
    }

    [Fact]
    public void HideVanillaFocusOverlay_MissingKey_DefaultsTrue_SetsMissingRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = false });
        string json = System.Text.RegularExpressions.Regex.Replace(text, @"\s*""HideVanillaFocusOverlay"": false,?", "");
        Assert.DoesNotContain("HideVanillaFocusOverlay", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.HideVanillaFocusOverlay);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
    }

    // ---------- RestyleBlockInfoHud (run 2 h1) ----------

    [Fact]
    public void RestyleBlockInfoHud_DefaultTrue_KeyFollowsPredecessorInAppendOrder()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleBlockInfoHud);
        Assert.True(new UixVanillaUiConfig().RestyleBlockInfoHud);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleBlockInfoHud), UixVanillaUiConfigJson.RestyleBlockInfoHudKey);
        Assert.Equal("RestyleBlockInfoHud", UixVanillaUiConfigJson.RestyleBlockInfoHudKey);
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor("RestyleBlockInfoHud");
        Assert.Single(UixVanillaUiConfigJson.RestyleKeys, k => string.Equals(k, "RestyleBlockInfoHud", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("RestyleBlockInfoHud", UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain("RestyleBlockInfoHud", UixVanillaUiConfigJson.HudKeys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestyleBlockInfoHud_SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { RestyleBlockInfoHud = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"RestyleBlockInfoHud\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.RestyleBlockInfoHud);
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void RestyleBlockInfoHud_InEqualityAndHash()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { RestyleBlockInfoHud = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        UixVanillaUiConfig offAgain = new UixVanillaUiConfig { RestyleBlockInfoHud = false };
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        // Independent of the neighbouring restyle switch.
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = false });
    }

    [Fact]
    public void RestyleBlockInfoHud_MissingKey_DefaultsTrue_SetsMissingRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleBlockInfoHud = false });
        string json = System.Text.RegularExpressions.Regex.Replace(text, @"\s*""RestyleBlockInfoHud"": false,?", "");
        // The switch is gone from the root (the id still appears as a feature key inside IncompatibleMods).
        Assert.False(System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject().ContainsKey("RestyleBlockInfoHud"));
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.RestyleBlockInfoHud);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Theory]
    [InlineData("RestyleBlockInfoHud")]
    [InlineData("restyleblockinfohud")]
    [InlineData("RESTYLEBLOCKINFOHUD")]
    [InlineData("restyleBlockInfoHUD")]
    public void RestyleBlockInfoHud_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Fact]
    public void RestyleBlockInfoHud_ParsedCaseInsensitively()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleBlockInfoHud = false })
            .Replace("\"RestyleBlockInfoHud\"", "\"restyleblockinfohud\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.False(r.Config.RestyleBlockInfoHud);
        Assert.False(r.MissingRestyleKeys);
        Assert.Empty(r.Warnings);
    }

    // ---------- RestyleTutorialHud (TODO-0139) ----------

    [Fact]
    public void RestyleTutorialHud_DefaultTrue_KeyFollowsPredecessorInAppendOrder()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleTutorialHud);
        Assert.True(new UixVanillaUiConfig().RestyleTutorialHud);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleTutorialHud), UixVanillaUiConfigJson.RestyleTutorialHudKey);
        Assert.Equal("RestyleTutorialHud", UixVanillaUiConfigJson.RestyleTutorialHudKey);
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor("RestyleTutorialHud");
        Assert.Single(UixVanillaUiConfigJson.RestyleKeys, k => string.Equals(k, "RestyleTutorialHud", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("RestyleTutorialHud", UixVanillaUiConfigJson.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("RestyleTutorialHud", UixVanillaUiConfigJson.HudKeys, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("RestyleTutorialHud")]
    [InlineData("restyletutorialhud")]
    [InlineData("RESTYLETUTORIALHUD")]
    public void RestyleTutorialHud_IsKnownKey_CaseInsensitive(string key)
    {
        Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData("RestyleTutorialHuds")]
    [InlineData(" RestyleTutorialHud")]
    [InlineData("RestyleTutorial")]
    public void RestyleTutorialHud_NearMissNames_NotKnown(string key)
    {
        Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestyleTutorialHud_SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { RestyleTutorialHud = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"RestyleTutorialHud\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.RestyleTutorialHud);
        Assert.Equal(config, r.Config);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void RestyleTutorialHud_ReadIndependentlyOfNeighbours()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(RestyleOffJson(null, ("RestyleTutorialHud", "true")));
        Assert.Equal(RestyleOff with { RestyleTutorialHud = true }, r.Config);
        Assert.False(r.Config.HideVanillaFocusOverlay);
        Assert.False(r.Config.RestyleBlockInfoHud);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void RestyleTutorialHud_InEqualityAndHash()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { RestyleTutorialHud = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        UixVanillaUiConfig offAgain = new UixVanillaUiConfig { RestyleTutorialHud = false };
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = false });
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { RestyleBlockInfoHud = false });
    }

    [Fact]
    public void RestyleTutorialHud_MissingKey_DefaultsTrue_SetsMissingRestyleKeysOnly()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleTutorialHud = false });
        string json = System.Text.RegularExpressions.Regex.Replace(text, @"\s*""RestyleTutorialHud"": false,?", "");
        Assert.DoesNotContain("RestyleTutorialHud", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.RestyleTutorialHud);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    // ---------- RestyleBossBarLabel (TODO-0140) ----------

    [Fact]
    public void RestyleBossBarLabel_DefaultTrue_KeyFollowsPredecessorInAppendOrder()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleBossBarLabel);
        Assert.True(new UixVanillaUiConfig().RestyleBossBarLabel);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleBossBarLabel), UixVanillaUiConfigJson.RestyleBossBarLabelKey);
        Assert.Equal("RestyleBossBarLabel", UixVanillaUiConfigJson.RestyleBossBarLabelKey);
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor("RestyleBossBarLabel");
        Assert.Equal(1, UixVanillaUiConfigJson.RestyleKeys.Count(k => k == "RestyleBossBarLabel"));
    }

    [Fact]
    public void RestyleBossBarLabel_NotInReplaceOrHudKeys()
    {
        Assert.DoesNotContain("RestyleBossBarLabel", UixVanillaUiConfigJson.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("RestyleBossBarLabel", UixVanillaUiConfigJson.HudKeys, StringComparer.OrdinalIgnoreCase);
        Assert.True(UixVanillaUiConfigJson.IsKnownKey("restylebossbarlabel"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestyleBossBarLabel_SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { RestyleBossBarLabel = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"RestyleBossBarLabel\": {(value ? "true" : "false")}", text);
        Assert.True(text.IndexOf("\"HideVanillaFocusOverlay\"", StringComparison.Ordinal)
            < text.IndexOf("\"RestyleBossBarLabel\"", StringComparison.Ordinal), text);
        Assert.True(text.IndexOf("\"RestyleBossBarLabel\"", StringComparison.Ordinal)
            < text.IndexOf("\"ReplaceIngameError\"", StringComparison.Ordinal), text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.RestyleBossBarLabel);
        Assert.Equal(config, r.Config);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void RestyleBossBarLabel_InEqualityAndHash()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { RestyleBossBarLabel = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        UixVanillaUiConfig offAgain = new UixVanillaUiConfig { RestyleBossBarLabel = false };
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = false });
    }

    [Fact]
    public void RestyleBossBarLabel_MissingKey_DefaultsTrue_SetsMissingRestyleKeysOnly()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleBossBarLabel = false });
        string json = System.Text.RegularExpressions.Regex.Replace(text, @"\s*""RestyleBossBarLabel"": false,?", "");
        Assert.DoesNotContain("RestyleBossBarLabel", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.RestyleBossBarLabel);
        Assert.Equal(UixVanillaUiConfig.Default, r.Config);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.False(r.MissingHudKeys);
        Assert.Empty(r.Warnings);
    }

    // ---------- RestyleDevToolDialogs (run 2 item d1) ----------

    [Fact]
    public void RestyleDevToolDialogs_DefaultTrue_KeyFollowsPredecessorInAppendOrder()
    {
        Assert.True(UixVanillaUiConfig.Default.RestyleDevToolDialogs);
        Assert.True(new UixVanillaUiConfig().RestyleDevToolDialogs);
        Assert.Equal(nameof(UixVanillaUiConfig.RestyleDevToolDialogs), UixVanillaUiConfigJson.RestyleDevToolDialogsKey);
        Assert.Equal("RestyleDevToolDialogs", UixVanillaUiConfigJson.RestyleDevToolDialogsKey);
        IReadOnlyList<string> keys = UixVanillaUiConfigJson.RestyleKeys;
        UixVanillaUiConfigHudKeysTests.AssertRestyleKeyFollowsPredecessor(UixVanillaUiConfigJson.RestyleDevToolDialogsKey);
        Assert.Single(keys, k => k == UixVanillaUiConfigJson.RestyleDevToolDialogsKey);
        Assert.DoesNotContain(UixVanillaUiConfigJson.RestyleDevToolDialogsKey, UixVanillaUiConfigJson.Keys);
        Assert.DoesNotContain(UixVanillaUiConfigJson.RestyleDevToolDialogsKey, UixVanillaUiConfigJson.HudKeys);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RestyleDevToolDialogs_SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { RestyleDevToolDialogs = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"RestyleDevToolDialogs\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(value, r.Config.RestyleDevToolDialogs);
        Assert.Equal(config, r.Config);
        Assert.False(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void RestyleDevToolDialogs_InEqualityAndHash()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { RestyleDevToolDialogs = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        UixVanillaUiConfig offAgain = new UixVanillaUiConfig { RestyleDevToolDialogs = false };
        Assert.Equal(off, offAgain);
        Assert.Equal(off.GetHashCode(), offAgain.GetHashCode());
        Assert.NotEqual(off, UixVanillaUiConfig.Default with { HideVanillaFocusOverlay = false });
    }

    [Fact]
    public void RestyleDevToolDialogs_MissingKey_DefaultsTrue_SetsMissingRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { RestyleDevToolDialogs = false });
        string json = System.Text.RegularExpressions.Regex.Replace(text, @"\s*""RestyleDevToolDialogs"": false,?", "");
        Assert.DoesNotContain("RestyleDevToolDialogs", json);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(json);
        Assert.True(r.Config.RestyleDevToolDialogs);
        Assert.True(r.MissingRestyleKeys);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }
}
