using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Geometry of the restyled mod download screen (<see cref="UixModDownloadsLayout"/>, main menu run 2, key
/// <c>ReplaceMainMenuModDownloads</c>): constants, list height, row tops, the content area and the parts of a mod row.
/// </summary>
public class UixModDownloadsLayoutTests
{
    [Fact]
    public void Constants()
    {
        Assert.Equal(480f, UixModDownloadsLayout.DisclaimerWidth);
        Assert.Equal(640f, UixModDownloadsLayout.ListWidth);
        Assert.Equal(20f, UixModDownloadsLayout.Padding);
        Assert.Equal(12f, UixModDownloadsLayout.BlockGap);
        Assert.Equal(72f, UixModDownloadsLayout.BodyMinHeight);
        Assert.Equal(8f, UixModDownloadsLayout.RowGap);
        Assert.Equal(12f, UixModDownloadsLayout.RowPaddingX);
        Assert.Equal(10f, UixModDownloadsLayout.RowPaddingY);
        Assert.Equal(22f, UixModDownloadsLayout.LineHeight);
        Assert.Equal(4f, UixModDownloadsLayout.ProgressGap);
        Assert.Equal(200f, UixModDownloadsLayout.NameColumnWidth);
        Assert.Equal(12f, UixModDownloadsLayout.ColumnGap);
        Assert.Equal(8f, UixModDownloadsLayout.ProgressHeight);
        Assert.Equal(76f, UixModDownloadsLayout.RowHeight);
        Assert.Equal(76f, UixModDownloadsLayout.ListMinHeight);
    }

    [Fact]
    public void Constants_DerivedFromTheirSources()
    {
        Assert.Equal(UixModalLayout.DefaultWidth, UixModDownloadsLayout.DisclaimerWidth);
        Assert.Equal(UixModalLayout.LargeWidth, UixModDownloadsLayout.ListWidth);
        Assert.Equal(UixWorldsModalLayout.Padding, UixModDownloadsLayout.Padding);
        Assert.Equal(UixWorldsModalLayout.RowGap, UixModDownloadsLayout.BlockGap);
        Assert.Equal(UixFeedbackStyles.ProgressHeight, UixModDownloadsLayout.ProgressHeight);
        Assert.Equal(
            2f * UixModDownloadsLayout.RowPaddingY + 2f * UixModDownloadsLayout.LineHeight + UixModDownloadsLayout.ProgressGap
            + UixModDownloadsLayout.ProgressHeight,
            UixModDownloadsLayout.RowHeight);
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(1, 76f)]
    [InlineData(3, 244f)]
    [InlineData(-1, 0f)]
    public void ListHeight(int rows, float expected) => Assert.Equal(expected, UixModDownloadsLayout.ListHeight(rows));

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(2, 168f)]
    public void RowTop(int index, float expected) => Assert.Equal(expected, UixModDownloadsLayout.RowTop(index));

    [Fact]
    public void RowTop_LastRowBottom_IsListHeight()
        => Assert.Equal(UixModDownloadsLayout.ListHeight(3), UixModDownloadsLayout.RowTop(2) + UixModDownloadsLayout.RowHeight);

    [Fact]
    public void Area_Scale1_RightOfSidebar_AboveBar()
        => Assert.Equal(new UixRect(303f, 0f, 1617f, 1048f), UixModDownloadsLayout.Area(1920f, 1080f, 1f, 303f, 32f));

    [Fact]
    public void Area_Scale2_UnscaledAndSnapped()
        => Assert.Equal(new UixRect(152f, 0f, 808f, 508f), UixModDownloadsLayout.Area(1920f, 1080f, 2f, 303f, 64f));

    [Fact]
    public void Area_NonFiniteAndNegativeInputs_CountAsZero()
        => Assert.Equal(new UixRect(0f, 0f, 0f, 1080f), UixModDownloadsLayout.Area(float.NaN, 1080f, 1f, -5f, 0f));

    [Fact]
    public void Row_WithError_ErrorOverStatus_ProgressAlongTheBottom()
    {
        UixModDownloadRow r = UixModDownloadsLayout.Row(588f, true);
        Assert.Equal(new UixRect(0f, 0f, 588f, 76f), r.Row);
        Assert.Equal(new UixRect(12f, 10f, 200f, 22f), r.Name);
        Assert.Equal(new UixRect(12f, 32f, 200f, 22f), r.Version);
        Assert.Equal(new UixRect(224f, 10f, 352f, 22f), r.Error);
        Assert.Equal(new UixRect(224f, 32f, 352f, 22f), r.Status);
        Assert.Equal(new UixRect(224f, 58f, 352f, 8f), r.Progress);
    }

    [Fact]
    public void Row_WithoutError_EmptyError_StatusOnTop()
    {
        UixModDownloadRow r = UixModDownloadsLayout.Row(588f, false);
        Assert.Equal(new UixRect(224f, 10f, 352f, 0f), r.Error);
        Assert.Equal(new UixRect(224f, 10f, 352f, 22f), r.Status);
        Assert.Equal(new UixRect(224f, 58f, 352f, 8f), r.Progress);
    }

    [Fact]
    public void Row_Narrow_NameShrinks_RightColumnZero()
    {
        UixModDownloadRow r = UixModDownloadsLayout.Row(100f, false);
        Assert.Equal(76f, r.Name.Width);
        Assert.Equal(76f, r.Version.Width);
        Assert.Equal(0f, r.Status.Width);
        Assert.Equal(0f, r.Progress.Width);
    }

    [Fact]
    public void Row_NaNWidth_AllWidthsZero()
    {
        UixModDownloadRow r = UixModDownloadsLayout.Row(float.NaN, true);
        Assert.All(new[] { r.Row, r.Name, r.Version, r.Error, r.Status, r.Progress }, rect => Assert.Equal(0f, rect.Width));
        Assert.Equal(76f, r.Row.Height);
    }
}

/// <summary>
/// Status logic of the restyled mod download screen (<see cref="UixModDownloadStatus"/>): classifying vanilla's status strings
/// (English 1.22.7 texts), parsing progress, template matching and the VTML / HTML clean-up.
/// </summary>
public class UixModDownloadStatusTests
{
    private static readonly UixModDownloadTexts En = UixModDownloadTexts.English;

    private static void AssertState(UixModDownloadPhase phase, float fraction, bool indeterminate, UixModDownloadState actual)
    {
        Assert.Equal(phase, actual.Phase);
        Assert.Equal(fraction, actual.Fraction, 5);
        Assert.Equal(indeterminate, actual.Indeterminate);
    }

    [Fact]
    public void English_Texts()
    {
        Assert.Equal("Downloading {0} / {1} ...", En.ProgressBytes);
        Assert.Equal("Downloading {0} ...", En.ProgressUnknown);
        Assert.Equal("Installation complete!", En.Success);
        Assert.Equal("Mod was blocked from loading: {0}", En.Blocked);
        Assert.Same(UixModDownloadTexts.English, UixModDownloadTexts.English);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Classify_NullOrBlank_None(string? status)
    {
        UixModDownloadState s = UixModDownloadStatus.Classify(status, En, false);
        AssertState(UixModDownloadPhase.None, 0f, false, s);
        Assert.False(s.ShowsProgress);
    }

    [Fact]
    public void Classify_ProgressBytes_Fraction()
    {
        UixModDownloadState s = UixModDownloadStatus.Classify("Downloading 512 / 2048 ...", En, false);
        AssertState(UixModDownloadPhase.Downloading, 0.25f, false, s);
        Assert.True(s.ShowsProgress);
        Assert.Equal(UixFeedbackTone.Info, s.Tone);
    }

    [Fact]
    public void Classify_ProgressOverTotal_ClampedToOne()
        => AssertState(UixModDownloadPhase.Downloading, 1f, false, UixModDownloadStatus.Classify("Downloading 4096 / 2048 ...", En, false));

    [Fact]
    public void Classify_ZeroTotal_Indeterminate()
        => AssertState(UixModDownloadPhase.Downloading, 0f, true, UixModDownloadStatus.Classify("Downloading 10 / 0 ...", En, false));

    [Fact]
    public void Classify_NegativeDone_FractionZero()
        => AssertState(UixModDownloadPhase.Downloading, 0f, false, UixModDownloadStatus.Classify("Downloading -5 / 10 ...", En, false));

    [Fact]
    public void Classify_ProgressUnknownSize_Indeterminate()
        => AssertState(UixModDownloadPhase.Downloading, 0f, true, UixModDownloadStatus.Classify("Downloading 1024 ...", En, false));

    [Fact]
    public void Classify_Success_Done_SuccessTone()
    {
        UixModDownloadState s = UixModDownloadStatus.Classify("Installation complete!", En, true);
        AssertState(UixModDownloadPhase.Done, 1f, false, s);
        Assert.True(s.ShowsProgress);
        Assert.Equal(UixFeedbackTone.Success, s.Tone);
    }

    [Fact]
    public void Classify_Blocked_Failed_NoBar_DangerTone()
    {
        UixModDownloadState s = UixModDownloadStatus.Classify("Mod was blocked from loading: x", En, false);
        AssertState(UixModDownloadPhase.Failed, 0f, false, s);
        Assert.False(s.ShowsProgress);
        Assert.Equal(UixFeedbackTone.Danger, s.Tone);
    }

    [Fact]
    public void Classify_OtherTextBeforeDownload_Info()
    {
        UixModDownloadState s = UixModDownloadStatus.Classify("Already enabled.", En, false);
        AssertState(UixModDownloadPhase.Info, 0f, false, s);
        Assert.False(s.ShowsProgress);
        Assert.Equal(UixFeedbackTone.Info, s.Tone);
    }

    [Fact]
    public void Classify_OtherTextAfterDownload_FailedWithFullBar()
    {
        UixModDownloadState s = UixModDownloadStatus.Classify("Connection reset", En, true);
        AssertState(UixModDownloadPhase.Failed, 1f, false, s);
        Assert.True(s.ShowsProgress);
        Assert.Equal(UixFeedbackTone.Danger, s.Tone);
    }

    [Fact]
    public void Classify_NullTexts_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixModDownloadStatus.Classify("Downloading 1 / 2 ...", null!, false));

    [Fact]
    public void TryParseProgress_Matches_ReadsCounts()
    {
        Assert.True(UixModDownloadStatus.TryParseProgress("Downloading 5 / 9 ...", "Downloading {0} / {1} ...", out long done, out long total));
        Assert.Equal(5L, done);
        Assert.Equal(9L, total);
    }

    [Fact]
    public void TryParseProgress_TemplateWithoutTotalPlaceholder_False()
        => Assert.False(UixModDownloadStatus.TryParseProgress("Downloading 5 ...", "Downloading {0} ...", out _, out _));

    [Fact]
    public void TryParseProgress_NonNumericCount_False()
        => Assert.False(UixModDownloadStatus.TryParseProgress("Downloading a / 9 ...", "Downloading {0} / {1} ...", out _, out _));

    [Fact]
    public void TryParseProgress_RegexMetacharactersInTemplate_Literal()
    {
        Assert.True(UixModDownloadStatus.TryParseProgress("Got 1 (of 2) [ok]", "Got {0} (of {1}) [ok]", out long done, out long total));
        Assert.Equal(1L, done);
        Assert.Equal(2L, total);
    }

    [Fact]
    public void Matches_BlockedTemplate()
    {
        Assert.True(UixModDownloadStatus.Matches("Mod was blocked from loading: x", En.Blocked));
        Assert.False(UixModDownloadStatus.Matches("Mod was blocked", En.Blocked));
        Assert.False(UixModDownloadStatus.Matches(null, En.Blocked));
    }

    [Fact]
    public void StripVtml_RemovesTags()
    {
        Assert.Equal("Already installed. Will not download, but will enable instead.",
            UixModDownloadStatus.StripVtml("<font color=\"#80ff80\">Already installed.</font> Will not download, but will enable instead."));
        Assert.Equal("", UixModDownloadStatus.StripVtml(null));
    }

    [Fact]
    public void CleanRetractionReason_NbspAndBreaks_TagsRemoved()
    {
        Assert.Equal("Broken on 1.22\nUse 2.0", UixModDownloadStatus.CleanRetractionReason("Broken&nbsp;on 1.22<br>Use <b>2.0</b>"));
        Assert.Equal("A\nB", UixModDownloadStatus.CleanRetractionReason("<p class=\"x\">A<br/>B</p>"));
        Assert.Equal("", UixModDownloadStatus.CleanRetractionReason(null));
    }
}

/// <summary>
/// The <c>ReplaceMainMenuModDownloads</c> switch of <c>betteruix-vanilla.json</c> (main menu run 2, default on, appended after
/// ShowHomeLayerBehindScreens; a plain replacement key, so a missing one requests a rewrite).
/// </summary>
public class UixVanillaUiConfigModDownloadsKeyTests
{
    private const string Key = "ReplaceMainMenuModDownloads";

    [Fact]
    public void Default_On_KeyConstant()
    {
        Assert.True(UixVanillaUiConfig.Default.ReplaceMainMenuModDownloads);
        Assert.True(new UixVanillaUiConfig().ReplaceMainMenuModDownloads);
        Assert.Equal(Key, UixVanillaUiConfigJson.ReplaceMainMenuModDownloadsKey);
        Assert.Equal(nameof(UixVanillaUiConfig.ReplaceMainMenuModDownloads), UixVanillaUiConfigJson.ReplaceMainMenuModDownloadsKey);
    }

    /// <summary>
    /// Main Keys append order across the run 2 branches: ReplaceMainMenuConfirm, ReplaceMainMenuMessage, ReplaceMainMenuModDownloads,
    /// ... ; the predecessor is the nearest earlier one present, else ShowHomeLayerBehindScreens.
    /// </summary>
    [Fact]
    public void Keys_AfterItsPredecessor_Once_NotInOtherGroups()
    {
        List<string> keys = new(UixVanillaUiConfigJson.Keys);
        string predecessor = new[] { "ReplaceMainMenuMessage", "ReplaceMainMenuConfirm" }.FirstOrDefault(keys.Contains) ?? "ShowHomeLayerBehindScreens";
        Assert.True(keys.IndexOf(predecessor) >= 0);
        Assert.Equal(keys.IndexOf(predecessor) + 1, keys.IndexOf(Key));
        Assert.Single(keys, k => string.Equals(k, Key, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.RestyleKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.HudKeys);
        Assert.DoesNotContain(Key, UixVanillaUiConfigJson.ModApiKeys);
    }

    [Theory]
    [InlineData("ReplaceMainMenuModDownloads")]
    [InlineData("replacemainmenumoddownloads")]
    [InlineData("REPLACEMAINMENUMODDOWNLOADS")]
    public void IsKnownKey_CaseInsensitive(string key) => Assert.True(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData("ReplaceMainMenuModDownload")]
    [InlineData("ReplaceMainMenuModDownloadss")]
    [InlineData("ReplaceModDownloads")]
    public void IsKnownKey_NearMisses_Unknown(string key) => Assert.False(UixVanillaUiConfigJson.IsKnownKey(key));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SerializeParse_RoundTrips(bool value)
    {
        UixVanillaUiConfig config = UixVanillaUiConfig.Default with { ReplaceMainMenuModDownloads = value };
        string text = UixVanillaUiConfigJson.Serialize(config);
        Assert.Contains($"\"{Key}\": {(value ? "true" : "false")}", text);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.Equal(config, r.Config);
        Assert.Equal(value, r.Config.ReplaceMainMenuModDownloads);
        Assert.False(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Serialize_WrittenAfterShowHomeLayerBehindScreens_BeforeRestyleKeys()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default);
        int layer = text.IndexOf("\"ShowHomeLayerBehindScreens\"", StringComparison.Ordinal);
        int downloads = text.IndexOf($"\"{Key}\"", StringComparison.Ordinal);
        int scrollbars = text.IndexOf("\"RestyleScrollbars\"", StringComparison.Ordinal);
        Assert.True(layer >= 0 && downloads > layer && scrollbars > downloads, text);
        Assert.Equal(downloads, text.LastIndexOf($"\"{Key}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_Off_OnlyThatSwitch_MissingOthersRewrite()
    {
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse("""{ "ReplaceMainMenuModDownloads": false }""");
        Assert.Equal(new UixVanillaUiConfig { ReplaceMainMenuModDownloads = false }, r.Config);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void Parse_MissingKey_DefaultsOn_NeedsRewrite_RewriteAddsIt()
    {
        string full = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default with { ReplaceMainMenu = false });
        string old = Regex.Replace(full, @",?\s*""" + Key + @"""\s*:\s*true", string.Empty);
        Assert.DoesNotContain(Key, old);
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(old);
        Assert.True(r.Config.ReplaceMainMenuModDownloads);
        Assert.False(r.Config.ReplaceMainMenu);
        Assert.True(r.NeedsRewrite);
        Assert.Empty(r.Warnings);

        string rewritten = UixVanillaUiConfigJson.Serialize(r.Config);
        Assert.Contains($"\"{Key}\": true", rewritten);
        UixVanillaUiConfigResult again = UixVanillaUiConfigJson.Parse(rewritten);
        Assert.Equal(r.Config, again.Config);
        Assert.False(again.NeedsRewrite);
    }

    [Fact]
    public void Parse_InvalidValue_DefaultOnWithOneError()
    {
        string text = UixVanillaUiConfigJson.Serialize(UixVanillaUiConfig.Default)
            .Replace($"\"{Key}\": true", $"\"{Key}\": \"download\"");
        UixVanillaUiConfigResult r = UixVanillaUiConfigJson.Parse(text);
        Assert.True(r.Config.ReplaceMainMenuModDownloads);
        Assert.False(r.NeedsRewrite);
        Assert.Contains(Key, Assert.Single(r.Errors));
        Assert.Empty(r.Warnings);
    }

    [Fact]
    public void EqualityAndHash_IncludeTheKey()
    {
        UixVanillaUiConfig off = UixVanillaUiConfig.Default with { ReplaceMainMenuModDownloads = false };
        Assert.NotEqual(UixVanillaUiConfig.Default, off);
        Assert.NotEqual(UixVanillaUiConfig.Default.GetHashCode(), off.GetHashCode());
        Assert.Equal(off, new UixVanillaUiConfig { ReplaceMainMenuModDownloads = false });
        Assert.Equal(off.GetHashCode(), new UixVanillaUiConfig { ReplaceMainMenuModDownloads = false }.GetHashCode());
    }

    [Fact]
    public void Playground_VanillaUiSwitches_ListsTheKeyAfterItsPredecessor_DefaultTrue()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "playground", "js", "inventory.js");
        Match m = Regex.Match(File.ReadAllText(path), @"export\s+const\s+VANILLA_UI_SWITCHES\s*=\s*\{(?<body>[^{}]*)\}");
        Assert.True(m.Success, "VANILLA_UI_SWITCHES not found in playground/js/inventory.js.");
        string[] keys = Regex.Matches(m.Groups["body"].Value, @"(?m)^\s*(?<k>[A-Za-z]\w*)\s*:\s*(?<v>true|false)")
            .Select(x => x.Groups["k"].Value + "=" + x.Groups["v"].Value).ToArray();
        string predecessor = new[] { "replaceMainMenuMessage=true", "replaceMainMenuConfirm=true" }.FirstOrDefault(keys.Contains)
            ?? "showHomeLayerBehindScreens=true";
        int at = Array.IndexOf(keys, "replaceMainMenuModDownloads=true");
        Assert.True(at >= 0, string.Join(", ", keys));
        Assert.Equal(Array.IndexOf(keys, predecessor) + 1, at);
    }
}

/// <summary>
/// <see cref="UixModDownloadsForwarding"/>: elements retired by the last <see cref="UixModDownloadsForwarding.RetiredGenerations"/>
/// builds (the current one included) stay forwarded; older ones are dropped.
/// </summary>
public class UixModDownloadsForwardingTests
{
    [Fact]
    public void RetiredGenerations_IsThree() => Assert.Equal(3, UixModDownloadsForwarding.RetiredGenerations);

    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(4, 5, true)]
    [InlineData(3, 5, true)]
    [InlineData(2, 5, false)]
    [InlineData(0, 5, false)]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, true)]
    [InlineData(0, 2, true)]
    [InlineData(0, 3, false)]
    [InlineData(97, 100, false)]
    [InlineData(98, 100, true)]
    public void Keep(int retiredAt, int current, bool expected) =>
        Assert.Equal(expected, UixModDownloadsForwarding.Keep(retiredAt, current));

    [Fact]
    public void Keep_Boundary_FollowsRetiredGenerations()
    {
        const int current = 10;
        Assert.True(UixModDownloadsForwarding.Keep(current - UixModDownloadsForwarding.RetiredGenerations + 1, current));
        Assert.False(UixModDownloadsForwarding.Keep(current - UixModDownloadsForwarding.RetiredGenerations, current));
    }

    [Fact]
    public void Keep_SlidingWindow_NeverHoldsMoreThanRetiredGenerations()
    {
        for (int current = 0; current <= 12; current++)
        {
            int kept = 0;
            for (int retiredAt = 0; retiredAt <= current; retiredAt++)
            {
                if (UixModDownloadsForwarding.Keep(retiredAt, current))
                {
                    kept++;
                    // The kept builds are the newest ones: everything newer than a kept build is kept too.
                    Assert.True(retiredAt == current || UixModDownloadsForwarding.Keep(retiredAt + 1, current));
                }
            }
            Assert.Equal(Math.Min(current + 1, UixModDownloadsForwarding.RetiredGenerations), kept);
        }
    }
}
