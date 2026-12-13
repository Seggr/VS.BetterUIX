using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The native mod-settings review round (pure parts): dropdown "(not a listed choice)" selection (<see cref="UixModSettingsTabs.OptionIndexFor"/>),
/// <see cref="UixModSettingsTabs.FormatSafe"/>, save status tone (<see cref="UixModSettingsTabs.SaveStatusKind"/>), unsaved-edit tracking
/// (<see cref="UixModSettingsTabs.AnyPending"/>, <see cref="UixModSettingsTabs.HasErrors"/>), own-write patches
/// (<see cref="UixModSettingsTabs.WithValue"/>, <see cref="UixModSettingsTabs.WithRejected"/>), <see cref="UixModSettingsTabs.RowId"/>, the bar
/// with errors, typed getters following the last write, and the cache's debounced re-read after own writes.
/// </summary>
public class UixModSettingsReviewRoundTests
{
    private static readonly UixModSettingsTexts Texts = new();

    private static UixModSettingEntry E(UixModSettingKind kind, string path) => new() { Kind = kind, Path = path, Title = path };

    private static UixModSettingsFile File(params UixModSettingEntry[] entries) => new() { FileName = "f.json", Entries = entries };

    private static UixModSettingsFile EveryKind() => File(
        new UixModSettingEntry { IsHeading = true, Title = "General" },
        E(UixModSettingKind.Switch, "sw"),
        E(UixModSettingKind.Slider, "sl") with { Min = 0, Max = 10, NumberValue = 5 },
        E(UixModSettingKind.Number, "nu") with { NumberValue = 1 },
        E(UixModSettingKind.Dropdown, "dd") with { Options = new[] { "a", "b", "c" }, OptionIndex = 0 },
        E(UixModSettingKind.Text, "tx") with { TextValue = "old" },
        E(UixModSettingKind.List, "li") with { TextValue = "[]" },
        E(UixModSettingKind.Json, "js") with { TextValue = "{}", Error = "stale error" });

    // ---------- OptionIndexFor ----------

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(2.0, 2)]
    [InlineData(-1.0, -1)]
    [InlineData(3.0, -1)]
    public void OptionIndexFor_PlainOptions_InRangeElseNone(double index, int expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.OptionIndexFor(index, new[] { "a", "b", "c" }));
    }

    [Theory]
    [InlineData(-1.0, 2)]
    [InlineData(5.0, 2)]
    [InlineData(1.0, 1)]
    public void OptionIndexFor_NotListedExtraLabel_SelectedWhenNoMatch(double index, int expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.OptionIndexFor(index, new[] { "low", "high", "medium (not a listed choice)" }));
    }

    [Theory]
    [InlineData("medium (NOT A LISTED CHOICE)")]
    [InlineData("medium (not a listed choice)  ")]
    public void OptionIndexFor_SuffixCaseInsensitive_TrailingSpaceIgnored(string last)
    {
        Assert.Equal(1, UixModSettingsTabs.OptionIndexFor(-1, new[] { "low", last }));
    }

    [Theory]
    [InlineData("(not a listed choice) medium")]
    [InlineData("not a listed choice")]
    public void OptionIndexFor_SuffixNotAtTheEnd_None(string last)
    {
        Assert.Equal(-1, UixModSettingsTabs.OptionIndexFor(-1, new[] { "low", last }));
    }

    [Fact]
    public void OptionIndexFor_ExtraLabelOnlyOnTheLastOption()
    {
        Assert.Equal(-1, UixModSettingsTabs.OptionIndexFor(-1, new[] { "x (not a listed choice)", "low" }));
    }

    [Fact]
    public void OptionIndexFor_EmptyOptions_None_NullThrows()
    {
        Assert.Equal(-1, UixModSettingsTabs.OptionIndexFor(-1, Array.Empty<string>()));
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.OptionIndexFor(0, null!));
        Assert.Equal("(not a listed choice)", UixModSettingsTabs.NotListedSuffix);
    }

    // ---------- FormatSafe ----------

    [Fact]
    public void FormatSafe_Template()
    {
        Assert.Equal("Zurücksetzen (5)", UixModSettingsTabs.FormatSafe("Zurücksetzen ({0})", "Reset to the default ({0})", "5"));
    }

    [Theory]
    [InlineData("Zurücksetzen ({1})")]
    [InlineData("Zurücksetzen ({0)")]
    [InlineData("Zurücksetzen {")]
    [InlineData(null)]
    public void FormatSafe_BrokenOrMissingTranslation_FallsBackToEnglish(string? template)
    {
        Assert.Equal("Reset to the default (5)", UixModSettingsTabs.FormatSafe(template, "Reset to the default ({0})", "5"));
    }

    [Fact]
    public void FormatSafe_BothBroken_TheBareArgument()
    {
        Assert.Equal("5", UixModSettingsTabs.FormatSafe("{1}", "{2}", "5"));
        Assert.Equal("", UixModSettingsTabs.FormatSafe("{1}", "{2}", null));
    }

    [Fact]
    public void FormatSafe_NullArg_FormatsAsEmpty()
    {
        Assert.Equal("Discard unsaved changes in all files of ?", UixModSettingsTabs.FormatSafe("Discard unsaved changes in all files of {0}?", "x", null));
    }

    [Fact]
    public void FormatSafe_NoPlaceholder_TemplateAsIs()
    {
        Assert.Equal("Discard?", UixModSettingsTabs.FormatSafe("Discard?", "{0}", "x"));
    }

    [Fact]
    public void Page_BrokenGuessedHintTranslation_EnglishHint()
    {
        var tab = new UixModSettingsTab("m", "M", true, "why", new[] { "m.json" });
        UixSettingRow hint = UixModSettingsTabs.Page(tab, 0, File(), new UixModSettingsTexts { GuessedHint = "(?) {1}" }).AllRows.Single();
        Assert.Equal("(?) BetterMods guessed which mod these settings belong to. why", hint.Label);
    }

    [Fact]
    public void Row_BrokenResetToTranslation_EnglishTooltip()
    {
        UixSettingRow row = UixModSettingsTabs.Row("m", 0, "", E(UixModSettingKind.Number, "n") with { CanReset = true, DefaultText = "5" }, false,
            new UixModSettingsTexts { ResetTo = "Zurück {" });
        Assert.Equal("Reset to the default (5)", row.ResetTooltip);
    }

    // ---------- SaveStatusKind ----------

    [Theory]
    [InlineData(true, false, true, UixSettingsStatusKind.Ok)]
    [InlineData(true, false, false, UixSettingsStatusKind.Ok)]
    [InlineData(false, true, true, UixSettingsStatusKind.Info)]   // asked to confirm
    [InlineData(false, false, true, UixSettingsStatusKind.Error)] // a real failure
    [InlineData(false, false, false, UixSettingsStatusKind.Info)] // nothing pending ("No changes to save.")
    public void SaveStatusKind_ByOutcomeAndPending(bool ok, bool confirm, bool hadChanges, UixSettingsStatusKind expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.SaveStatusKind(new UixModSettingsSaveResult(ok, null, confirm, 0), hadChanges));
    }

    [Fact]
    public void SaveStatusKind_BetterModsNoChanges_InfoTone()
    {
        var source = new FakeModSettingsSource();
        var file = new FakeModSettingsSource.FileState();
        file.Items.Add(new FakeModSettingsSource.Setting { Kind = "switch", Path = "on", Title = "On", Saved = true });
        source.Add("m", "M", file);
        bool hadChanges = UixModSettingsTabs.ParseFile(source.GetFile("m", 0))!.HasChanges;

        UixModSettingsSaveResult result = UixModSettingsTabs.ParseSaveResult(source.Save("m", 0, false));

        Assert.Equal("No changes to save.", result.Status);
        Assert.Equal(UixSettingsStatusKind.Info, UixModSettingsTabs.SaveStatusKind(result, hadChanges));
    }

    [Fact]
    public void SaveStatusKind_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.SaveStatusKind(null!, true));
    }

    // ---------- AnyPending / HasErrors ----------

    [Fact]
    public void AnyPending_AnyFileWithChanges_NullFilesIgnored()
    {
        Assert.False(UixModSettingsTabs.AnyPending(Array.Empty<UixModSettingsFile?>()));
        Assert.False(UixModSettingsTabs.AnyPending(new[] { null, File() }));
        Assert.True(UixModSettingsTabs.AnyPending(new[] { null, File(), File() with { HasChanges = true } }));
        Assert.False(UixModSettingsTabs.AnyPending(null!));
    }

    [Fact]
    public void HasErrors_AnySettingWithAnError()
    {
        Assert.False(UixModSettingsTabs.HasErrors(null));
        Assert.False(UixModSettingsTabs.HasErrors(File(E(UixModSettingKind.Text, "a"))));
        Assert.True(UixModSettingsTabs.HasErrors(File(E(UixModSettingKind.Text, "a"), E(UixModSettingKind.Json, "b") with { Error = "bad" })));
        // A file-level error (e.g. a server setting) is not a setting error.
        Assert.False(UixModSettingsTabs.HasErrors(File(E(UixModSettingKind.Text, "a")) with { Error = FakeModSettingsSource.ServerSetting }));
    }

    // ---------- Bar with errors ----------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Bar_SettingError_SaveDisabled_RevertEnabled_FixErrorsStatus(bool hasChanges)
    {
        UixModSettingsFile file = File(E(UixModSettingKind.Json, "j") with { Error = "Not valid JSON." }) with
        {
            HasChanges = hasChanges, Status = "Saved.", StatusKind = UixSettingsStatusKind.Ok,
        };

        UixSettingsActionBar bar = UixModSettingsTabs.Bar(file);

        Assert.False(bar.SaveEnabled);
        Assert.True(bar.RevertEnabled);
        Assert.Equal("Fix the errors to save", bar.Status);
        Assert.Equal(UixSettingsStatusKind.Error, bar.StatusKind);
    }

    [Fact]
    public void Bar_SettingError_OnReadOnlyFile_NothingEnabled_FileStatus()
    {
        UixModSettingsFile file = File(E(UixModSettingKind.Json, "j") with { Error = "x" }) with
        {
            ReadOnly = true, Error = FakeModSettingsSource.ServerSetting,
        };

        UixSettingsActionBar bar = UixModSettingsTabs.Bar(file);

        Assert.False(bar.SaveEnabled);
        Assert.False(bar.RevertEnabled);
        Assert.Equal(FakeModSettingsSource.ServerSetting, bar.Status);
    }

    [Fact]
    public void Bar_LocalisedFixErrors()
    {
        UixSettingsActionBar bar = UixModSettingsTabs.Bar(File(E(UixModSettingKind.Text, "t") with { Error = "x" }),
            new UixModSettingsTexts { FixErrors = "Fehler beheben" });
        Assert.Equal("Fehler beheben", bar.Status);
    }

    [Fact]
    public void Fake_RejectedJson_SaveDisabledUntilFixed()
    {
        var source = new FakeModSettingsSource();
        var f = new FakeModSettingsSource.FileState();
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "json", Path = "j", Title = "J", Saved = "{}" });
        source.Add("m", "M", f);

        source.SetValue("m", 0, "j", "{ broken");
        UixSettingsActionBar broken = UixModSettingsTabs.Bar(UixModSettingsTabs.ParseFile(source.GetFile("m", 0)));
        source.SetValue("m", 0, "j", "{\"a\": 1}");
        UixSettingsActionBar fixedBar = UixModSettingsTabs.Bar(UixModSettingsTabs.ParseFile(source.GetFile("m", 0)));

        Assert.False(broken.SaveEnabled);
        Assert.Equal("Fix the errors to save", broken.Status);
        Assert.True(fixedBar.SaveEnabled);
        Assert.Null(fixedBar.Status);
    }

    // ---------- WithValue ----------

    public static IEnumerable<object[]> AcceptedWrites() => new[]
    {
        new object[] { "sw", true },
        new object[] { "sl", 7.5 },
        new object[] { "sl", 7 },
        new object[] { "sl", 7f },
        new object[] { "nu", 3L },
        new object[] { "dd", 2 },
        new object[] { "tx", "new" },
        new object[] { "li", "[1]" },
        new object[] { "js", "{\"a\":1}" },
    };

    [Theory]
    [MemberData(nameof(AcceptedWrites))]
    public void WithValue_PatchesTheOneEntry_ChangedNoError_FileHasChanges(string path, object value)
    {
        UixModSettingsFile file = EveryKind() with { Status = "Saved.", StatusKind = UixSettingsStatusKind.Ok };

        UixModSettingsFile patched = UixModSettingsTabs.WithValue(file, path, value);

        UixModSettingEntry e = patched.Entries.Single(x => x.Path == path && !x.IsHeading);
        Assert.True(e.Changed);
        Assert.Null(e.Error);
        Assert.True(patched.HasChanges);
        Assert.Null(patched.Status);
        switch (e.Kind)
        {
            case UixModSettingKind.Switch: Assert.Equal(value, e.BoolValue); break;
            case UixModSettingKind.Slider:
            case UixModSettingKind.Number: Assert.Equal(UixModSettingsTabs.Number(value), e.NumberValue); break;
            case UixModSettingKind.Dropdown: Assert.Equal(value, e.OptionIndex); break;
            default: Assert.Equal(value, e.TextValue); break;
        }
        // Every other entry is untouched.
        Assert.Equal(file.Entries.Where(x => x.Path != path), patched.Entries.Where(x => x.Path != path));
        Assert.Equal(file.Entries.Count, patched.Entries.Count);
    }

    public static IEnumerable<object?[]> IgnoredWrites() => new[]
    {
        new object?[] { "sw", "true" },
        new object?[] { "sl", "7" },
        new object?[] { "nu", true },
        new object?[] { "nu", double.NaN },
        new object?[] { "dd", 2L },
        new object?[] { "dd", "b" },
        new object?[] { "tx", 5 },
        new object?[] { "tx", null },
        new object?[] { "missing", true },
        new object?[] { "General", true }, // a heading's title is not a path
    };

    [Theory]
    [MemberData(nameof(IgnoredWrites))]
    public void WithValue_WrongTypeOrUnknownPath_SameFile(string path, object? value)
    {
        UixModSettingsFile file = EveryKind();
        Assert.Same(file, UixModSettingsTabs.WithValue(file, path, value));
    }

    [Fact]
    public void WithValue_NullFile_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.WithValue(null!, "a", true));
    }

    // ---------- WithRejected ----------

    [Fact]
    public void WithRejected_TypedTextKept_ErrorFromEntryThenRejectionThenFallback()
    {
        UixModSettingsFile file = File(
            E(UixModSettingKind.Text, "a") with { TextValue = "ok" },
            E(UixModSettingKind.List, "b") with { TextValue = "[]" },
            E(UixModSettingKind.Json, "c") with { TextValue = "{}", Error = "BetterMods says no" },
            E(UixModSettingKind.Text, "d") with { TextValue = "untouched" });
        var rejected = new Dictionary<string, (string Text, string? Error)>
        {
            ["a"] = ("typed a", null),
            ["b"] = ("[1,", "Unclosed list."),
            ["c"] = ("{ bad", "ignored: the entry has its own"),
        };

        UixModSettingsFile shown = UixModSettingsTabs.WithRejected(file, rejected, Texts.Rejected);

        Assert.Equal(("typed a", "This value was not accepted.", true), Triple(shown, "a"));
        Assert.Equal(("[1,", "Unclosed list.", true), Triple(shown, "b"));
        Assert.Equal(("{ bad", "BetterMods says no", true), Triple(shown, "c"));
        Assert.Equal(("untouched", (string?)null, false), Triple(shown, "d"));
        Assert.True(UixModSettingsTabs.HasErrors(shown));
        Assert.False(UixModSettingsTabs.Bar(shown).SaveEnabled);
        Assert.True(UixModSettingsTabs.Bar(shown).RevertEnabled);

        static (string, string?, bool) Triple(UixModSettingsFile f, string path)
        {
            UixModSettingEntry e = f.Entries.Single(x => x.Path == path);
            return (e.TextValue, e.Error, e.Changed);
        }
    }

    [Fact]
    public void WithRejected_OnlyTypedKinds()
    {
        UixModSettingsFile file = File(E(UixModSettingKind.Switch, "s"), E(UixModSettingKind.Number, "n") with { NumberValue = 2 });
        var rejected = new Dictionary<string, (string Text, string? Error)> { ["s"] = ("x", "e"), ["n"] = ("abc", "e") };

        UixModSettingsFile shown = UixModSettingsTabs.WithRejected(file, rejected, "fallback");

        Assert.Equal(file.Entries, shown.Entries);
    }

    [Fact]
    public void WithRejected_NoneOrNull_SameFile()
    {
        UixModSettingsFile file = EveryKind();
        Assert.Same(file, UixModSettingsTabs.WithRejected(file, new Dictionary<string, (string, string?)>(), "x"));
        Assert.Same(file, UixModSettingsTabs.WithRejected(file, null!, "x"));
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.WithRejected(null!, new Dictionary<string, (string, string?)>(), "x"));
    }

    // ---------- RowId ----------

    [Fact]
    public void RowId_MatchesThePagesRowIds()
    {
        Assert.Equal("mod-bettermods-2-general.speed", UixModSettingsTabs.RowId("bettermods", 2, "general.speed"));
        var tab = new UixModSettingsTab("m", "M", false, null, new[] { "a.json", "b.json" });
        UixSettingPage page = UixModSettingsTabs.Page(tab, 1, EveryKind());
        foreach (UixModSettingEntry e in EveryKind().Entries.Where(e => !e.IsHeading))
        {
            Assert.Contains(page.AllRows, r => r.Id == UixModSettingsTabs.RowId("m", 1, e.Path));
        }
    }

    // ---------- Typed getters follow the last write ----------

    [Fact]
    public void Row_TypedGetters_FollowTheLastWrite_SoASyncKeepsIt()
    {
        UixSettingRow number = UixModSettingsTabs.Row("m", 0, "", E(UixModSettingKind.Number, "n") with { Min = 0, Max = 10, NumberValue = 1 }, false);
        UixSettingRow text = UixModSettingsTabs.Row("m", 0, "", E(UixModSettingKind.Text, "t") with { TextValue = "a" }, false);
        UixSettingRow multi = UixModSettingsTabs.Row("m", 0, "", E(UixModSettingKind.Json, "j") with { TextValue = "{}" }, false);

        number.Number!.Set(42);
        text.Text!.Set("typed");
        multi.Text!.Set(null!);

        Assert.Equal(10d, number.Number.Get()); // normalized like the write
        Assert.Equal("typed", text.Text.Get());
        Assert.Equal("", multi.Text.Get());
    }

    [Fact]
    public void Row_RebuildingKinds_GetterKeepsTheBuildValue()
    {
        // Switch / slider / dropdown rebuild the page, which reads the new value from the source.
        UixSettingRow sw = UixModSettingsTabs.Row("m", 0, "", E(UixModSettingKind.Switch, "s") with { BoolValue = false }, false);
        sw.Bool!.Set(true);
        Assert.False(sw.Bool.Get());
    }

    // ---------- Number never "-0" ----------

    [Theory]
    [InlineData(-0.0, false, "0")]
    [InlineData(-0.0001, false, "0")]
    [InlineData(-0.0004, false, "0")]
    [InlineData(-0.4, true, "0")]
    [InlineData(-0.0, true, "0")]
    [InlineData(0.0004, false, "0")]
    [InlineData(-0.001, false, "-0.001")]
    [InlineData(-0.5, true, "-1")]
    [InlineData(-1.25, false, "-1.25")]
    public void FormatNumber_NeverMinusZero(double value, bool integer, string expected)
    {
        Assert.Equal(expected, UixSettingsFormat.Number(value, integer));
    }

    [Fact]
    public void NumberSpec_Text_RoundedNegativeZero_IsZero()
    {
        var spec = new UixNumberSpec(-10, 10, 1, Integer: true);
        Assert.Equal("0", spec.Text(spec.Normalize(-0.4)));
    }

    // ---------- Multi-line height from wrapped lines ----------

    [Theory]
    [InlineData(null, 1)]
    [InlineData("", 1)]
    [InlineData("abc", 1)]
    [InlineData("a\nb", 2)]
    [InlineData("a\r\nb", 2)]
    [InlineData("a\rb", 2)]
    [InlineData("\n", 2)]
    [InlineData("a\n\nb", 3)]
    public void TextLines_ByLineBreaks(string? text, int expected)
    {
        Assert.Equal(expected, UixSettingsWindowLayout.TextLines(text));
    }

    [Theory]
    [InlineData(-5, 4)]
    [InlineData(0, 4)]
    [InlineData(1, 4)]
    [InlineData(2, 5)]
    [InlineData(13, 16)]
    [InlineData(15, 16)]
    [InlineData(16, 17)]
    [InlineData(100, 101)]
    public void MultiLineVisibleLines_HeadroomClamp_NeverCut(int contentLines, int expected)
    {
        Assert.Equal(expected, UixSettingsWindowLayout.MultiLineVisibleLines(contentLines));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("a\nb\nc")]
    [InlineData("x\r\ny")]
    public void MultiLineLines_IsVisibleLinesOfTheTextLines(string? text)
    {
        Assert.Equal(UixSettingsWindowLayout.MultiLineVisibleLines(UixSettingsWindowLayout.TextLines(text)), UixSettingsWindowLayout.MultiLineLines(text));
    }

    /// <summary>
    /// The grow decision (UixSettingsPanel.MultiLineOutgrown, pure part): the field is rebuilt taller once the wrapped lines need a height
    /// above the one built (+ 0.5 px tolerance).
    /// </summary>
    private static bool Outgrown(int wrappedLines, float builtHeight)
        => UixSettingsWindowLayout.MultiLineFieldHeight(UixSettingsWindowLayout.MultiLineVisibleLines(wrappedLines), 18f, 12f) > builtHeight + 0.5;

    [Fact]
    public void GrowDecision_WrappedBeyondTheBuiltLines_Grows_OtherwiseNot()
    {
        // A one-line JSON value: built for 4 visible lines (1 + 3 headroom).
        float built = UixSettingsWindowLayout.MultiLineFieldHeight(UixSettingsWindowLayout.MultiLineLines("{\"a\": 1}"), 18f, 12f);
        Assert.Equal(84f, built);

        Assert.False(Outgrown(1, built)); // still one wrapped line
        Assert.True(Outgrown(2, built));  // wraps to a second line: needs 5 visible lines
        Assert.True(Outgrown(40, built));

        // Built for the wrapped count: no further growth until it wraps again.
        float rebuilt = UixSettingsWindowLayout.MultiLineFieldHeight(UixSettingsWindowLayout.MultiLineVisibleLines(2), 18f, 12f);
        Assert.False(Outgrown(2, rebuilt));
        Assert.True(Outgrown(3, rebuilt));
    }

    // ---------- Cache: own writes, debounced re-read ----------

    private static (FakeModSettingsSource Source, UixModSettingsCache Cache) Loaded()
    {
        var source = new FakeModSettingsSource();
        var f = new FakeModSettingsSource.FileState();
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "text", Path = "name", Title = "Name", Saved = "Bob" });
        var g = new FakeModSettingsSource.FileState { Name = "b.json" };
        source.Add("m", "M", f, g);
        var cache = new UixModSettingsCache();
        cache.Tabs(source.Revision, source.GetTabs);
        cache.File("m", 0, source.Revision, () => source.GetFile("m", 0));
        return (source, cache);
    }

    [Fact]
    public void DebounceDue()
    {
        Assert.False(UixModSettingsCache.DebounceDue(null, 1000));
        Assert.False(UixModSettingsCache.DebounceDue(1250, 1249));
        Assert.True(UixModSettingsCache.DebounceDue(1250, 1250));
        Assert.True(UixModSettingsCache.DebounceDue(1250, 5000));
        Assert.Equal(250L, UixModSettingsCache.OwnWriteDebounceMs);
    }

    [Fact]
    public void OwnWrite_NoReRead_TabsAndFileReKeyedToTheNewRevision()
    {
        (FakeModSettingsSource source, UixModSettingsCache cache) = Loaded();

        source.SetValue("m", 0, "name", "Al");
        cache.OwnWrite(source.Revision, nowMs: 1000);
        cache.Patch(f => UixModSettingsTabs.WithValue(f, "name", "Al"));
        cache.Tabs(source.Revision, source.GetTabs);
        UixModSettingsFile? file = cache.File("m", 0, source.Revision, () => source.GetFile("m", 0));

        Assert.Equal(1, source.GetTabsCalls);
        Assert.Single(source.FileReads);
        Assert.Equal("Al", file!.Entries.Single().TextValue);
        Assert.True(file.HasChanges);
        Assert.Same(file, cache.Cached);
        Assert.Equal(1250L, cache.ReloadDueMs);
    }

    [Fact]
    public void OwnWrite_TypingPushesTheReReadBack_OneReadPerPause()
    {
        (FakeModSettingsSource source, UixModSettingsCache cache) = Loaded();
        Func<string, int, object?> get = (m, i) => source.GetFile(m, i);

        foreach (long t in new long[] { 1000, 1100, 1200, 1300 })
        {
            source.SetValue("m", 0, "name", "x" + t);
            cache.OwnWrite(source.Revision, t);
            Assert.False(cache.ReloadIfDue(t + 100, get));
        }

        Assert.False(cache.ReloadIfDue(1549, get));
        Assert.True(cache.ReloadIfDue(1550, get));
        Assert.False(cache.ReloadIfDue(5000, get)); // cleared once done
        Assert.Null(cache.ReloadDueMs);
        Assert.Equal(new[] { ("m", 0), ("m", 0) }, source.FileReads);
        Assert.Equal("x1300", cache.Cached!.Entries.Single().TextValue);
        // The re-read is keyed to the latest revision: no extra read on the next build.
        cache.File("m", 0, source.Revision, () => source.GetFile("m", 0));
        Assert.Equal(2, source.FileReads.Count);
    }

    [Fact]
    public void OwnWrite_CustomAndNegativeDebounce()
    {
        (FakeModSettingsSource source, UixModSettingsCache cache) = Loaded();
        cache.OwnWrite(source.Revision, 1000, debounceMs: 40);
        Assert.Equal(1040L, cache.ReloadDueMs);
        cache.OwnWrite(source.Revision, 1000, debounceMs: -5);
        Assert.Equal(1000L, cache.ReloadDueMs);
    }

    [Fact]
    public void OwnWrite_ForeignChange_StillReadsWhenTheRevisionMovesOnWithoutUs()
    {
        (FakeModSettingsSource source, UixModSettingsCache cache) = Loaded();
        cache.OwnWrite(source.Revision, 1000);

        source.Bump(); // someone else (BetterMods' own window, a reload) changed the list
        cache.Tabs(source.Revision, source.GetTabs);
        cache.File("m", 0, source.Revision, () => source.GetFile("m", 0));

        Assert.Equal(2, source.GetTabsCalls);
        Assert.Equal(2, source.FileReads.Count);
    }

    [Fact]
    public void OwnWrite_BeforeAnyRead_TabsStillReadOnce()
    {
        var source = new FakeModSettingsSource();
        source.Add("m", "M", new FakeModSettingsSource.FileState());
        var cache = new UixModSettingsCache();

        cache.OwnWrite(source.Revision, 0);
        cache.Tabs(source.Revision, source.GetTabs);

        Assert.Equal(1, source.GetTabsCalls);
    }

    [Fact]
    public void ReloadIfDue_NoCachedFile_ClearsTheScheduleWithoutReading()
    {
        var cache = new UixModSettingsCache();
        int reads = 0;
        cache.OwnWrite(5, 0);

        Assert.False(cache.ReloadIfDue(300, (_, _) => { reads++; return null; }));
        Assert.Null(cache.ReloadDueMs);
        Assert.Equal(0, reads);
    }

    [Fact]
    public void ReloadIfDue_ReadsTheCachedKey()
    {
        (FakeModSettingsSource source, UixModSettingsCache cache) = Loaded();
        cache.File("m", 1, source.Revision, () => source.GetFile("m", 1));
        cache.OwnWrite(source.Revision, 0);

        Assert.True(cache.ReloadIfDue(250, (m, i) => source.GetFile(m, i)));

        Assert.Equal(("m", 1), source.FileReads[^1]);
        Assert.Throws<ArgumentNullException>(() => cache.ReloadIfDue(0, null!));
    }

    [Fact]
    public void InvalidateFile_NextBuildReads_ScheduleDropped()
    {
        // A rejected switch / slider / dropdown: the file is invalidated and read again on the rebuild.
        (FakeModSettingsSource source, UixModSettingsCache cache) = Loaded();
        cache.OwnWrite(source.Revision, 0);

        cache.InvalidateFile();

        Assert.Null(cache.Cached);
        Assert.Null(cache.ReloadDueMs);
        cache.File("m", 0, source.Revision, () => source.GetFile("m", 0));
        Assert.Equal(2, source.FileReads.Count);
    }

    [Fact]
    public void Patch_NoFile_NoCall_NullThrows()
    {
        var cache = new UixModSettingsCache();
        int calls = 0;
        cache.Patch(f => { calls++; return f; });
        Assert.Equal(0, calls);
        Assert.Throws<ArgumentNullException>(() => cache.Patch(null!));
    }

    [Fact]
    public void Clear_DropsTheSchedule()
    {
        (_, UixModSettingsCache cache) = Loaded();
        cache.OwnWrite(9, 0);
        cache.Clear();
        Assert.Null(cache.ReloadDueMs);
        Assert.Null(cache.Cached);
    }
}

/// <summary>
/// Source guards for the review-round decisions that live in the mod assembly (not loaded by the tests; same approach as the other
/// source checks): Revert asks only on a multi-file mod, Back / the classic hand-off ask to discard unsaved mod settings, a BetterMods change
/// waits for no modal / capture before the rebuild, a multi-line field grows from its wrapped lines, and on <c>OpenSettingsMenu</c> only
/// transpilers count as bypassed. The pure parts are tested in <see cref="UixModSettingsReviewRoundTests"/>.
/// </summary>
public class ModSettingsBridgeSourceGuardTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (System.IO.File.Exists(Path.Combine(dir.FullName, "BetterUIX.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new InvalidOperationException($"Could not find BetterUIX.sln walking up from '{AppContext.BaseDirectory}'.");
    }

    private static string Source(params string[] parts)
    {
        string path = Path.Combine(new[] { FindRepoRoot() }.Concat(parts).ToArray());
        Assert.True(System.IO.File.Exists(path), $"Missing {string.Join('/', parts)}.");
        return System.IO.File.ReadAllText(path).Replace("\r\n", "\n");
    }

    /// <summary>The body of method <paramref name="name"/> (from its signature to the next member at the same indent).</summary>
    private static string Method(string source, string signaturePattern)
    {
        Match m = Regex.Match(source, signaturePattern + @"[^\n]*\n(?<body>    \{.*?\n    \})", RegexOptions.Singleline);
        Assert.True(m.Success, $"could not find a method matching '{signaturePattern}'.");
        return m.Groups["body"].Value;
    }

    private static string Squash(string s) => Regex.Replace(s, @"\s+", " ");

    [Fact]
    public void Revert_SingleFileAtOnce_MultiFileAsksWithDiscard()
    {
        string body = Squash(Method(Source("BetterUIX", "Vanilla", "ModSettingsBridge.cs"), @"private void Revert\(string modId\)"));

        Assert.Contains("is not { Files.Count: > 1 }", body);
        Assert.Matches(@"\{ RevertNow\(modId\); return; \}", body);
        Assert.Contains("window.Confirm(texts.RevertAllTitle, UixModSettingsTabs.FormatSafe(texts.RevertAllBody", body);
        Assert.Contains("texts.Discard, danger: true, () => RevertNow(modId))", body);
    }

    [Fact]
    public void HasPendingChanges_RejectedTextOrAnyPendingEditedFile()
    {
        string body = Squash(Method(Source("BetterUIX", "Vanilla", "ModSettingsBridge.cs"), @"public bool HasPendingChanges\(\)"));

        Assert.Contains("if (edited.Count == 0", body);
        Assert.Contains("rejected.Values.Any(r => r.Count > 0)", body);
        Assert.Contains("return UixModSettingsTabs.AnyPending(files);", body);
    }

    [Fact]
    public void Leave_AsksToDiscardUnsavedModSettings_DiscardRetries()
    {
        string body = Squash(Method(Source("BetterUIX", "Vanilla", "UixSettingsWindow.cs"), @"private bool ConfirmDiscardMods\(Action retry\)"));

        Assert.Contains("if (discardConfirmed || !mods.HasPendingChanges()) { discardConfirmed = false; return false; }", body);
        Assert.Contains("Confirm(texts.LeaveTitle, texts.LeaveBody, texts.Discard, danger: true, () => { discardConfirmed = true; retry(); });", body);
        Assert.EndsWith("return true; }", body.TrimEnd());
    }

    [Fact]
    public void Leave_BackAndClassicHandOff_BothGoThroughTheDiscardPrompt()
    {
        string window = Source("BetterUIX", "Vanilla", "UixSettingsWindow.cs");
        Assert.Matches(@"if \(ConfirmDiscardMods\(Back\)\)", window);
        Assert.Matches(@"if \(ConfirmDiscardMods\(OpenClassic\)\)", window);
    }

    [Fact]
    public void ModsChange_RebuildWaitsForNoCaptureAndNoModal()
    {
        string window = Squash(Source("BetterUIX", "Vanilla", "UixSettingsWindow.cs"));

        Assert.Contains("if (mods.Poll()) {", window);
        Assert.Contains("modsChangePending = true;", window);
        Assert.Contains("if (modsChangePending && !capturing && modal is null && UixHotkeyInput.ActiveCapture is null) { modsChangePending = false;", window);
    }

    [Fact]
    public void MultiLineOutgrown_UsesTheWrappedLineCount()
    {
        string body = Squash(Method(Source("BetterUIX", "Vanilla", "UixSettingsPanel.cs"), @"public static bool MultiLineOutgrown\("));

        Assert.Contains("UixSettingsWindowLayout.MultiLineVisibleLines(area.WrappedLineCount)", body);
        Assert.Contains("return needed > area.Bounds.fixedHeight + 0.5;", body);
    }

    [Fact]
    public void BypassReport_OnOpenSettingsMenu_OnlyTranspilersCount()
    {
        string body = Squash(Source("BetterUIX", "Vanilla", "ModSettingsLink.cs"));

        Assert.Contains(
            "if (string.Equals(hook.Method, UixForeignSettingsTabs.OpenMethod, StringComparison.Ordinal) && hook.Kind != UixPatchKind.Transpiler) { continue; }",
            body);
    }

    [Fact]
    public void MainMenuOpenPrefix_PriorityLast()
    {
        Assert.Matches(@"nameof\(OpenSettingsMenuPrefix\)\)\s*\{\s*priority\s*=\s*Priority\.Last\s*\}",
            Source("BetterUIX", "Vanilla", "MainMenu", "SettingsScreen", "MainMenuSettingsFeature.cs"));
    }
}
