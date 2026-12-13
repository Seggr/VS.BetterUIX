using System;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// Parsing of BetterMods' <c>SettingsTabsApi</c> v1 payloads (<see cref="UixModSettingsTabs.ParseTabs"/>, <see cref="UixModSettingsTabs.ParseFile"/>,
/// <see cref="UixModSettingsTabs.ParseEntry"/>, <see cref="UixModSettingsTabs.ParseSaveResult"/>): lenient, never throws, numbers of any boxed
/// type. Payload robustness: missing / wrong-typed fields, null dictionaries, unknown kinds, empty file lists.
/// </summary>
public class UixModSettingsTabsParseTests
{
    private static Dictionary<string, object?> D(params (string Key, object? Value)[] pairs)
        => pairs.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);

    private static Dictionary<string, object?> Tab(object? modId, object? title = null, object? files = null, object? guessed = null,
        object? note = null)
        => D(("modId", modId), ("title", title), ("files", files ?? new[] { "a.json" }), ("guessed", guessed), ("guessNote", note));

    private static Dictionary<string, object?> Setting(string kind, object? value, string path = "p", params (string Key, object? Value)[] extra)
    {
        Dictionary<string, object?> d = D(("kind", kind), ("path", path), ("title", "T"), ("value", value));
        foreach ((string key, object? v) in extra)
        {
            d[key] = v;
        }
        return d;
    }

    // ---------- ParseTabs ----------

    [Fact]
    public void ParseTabs_ContractPayload_KeepsOrderAndFields()
    {
        var payload = new List<IReadOnlyDictionary<string, object>>
        {
            new Dictionary<string, object> { ["modId"] = "alpha", ["title"] = "Alpha", ["guessed"] = false, ["files"] = new[] { "alpha.json" } },
            new Dictionary<string, object>
            {
                ["modId"] = "beta", ["title"] = "Beta", ["guessed"] = true, ["guessNote"] = "Matched by file name.",
                ["files"] = new[] { "beta.json", "beta-client.json" },
            },
        };

        IReadOnlyList<UixModSettingsTab> tabs = UixModSettingsTabs.ParseTabs(payload);

        Assert.Equal(new[] { "alpha", "beta" }, tabs.Select(t => t.ModId));
        Assert.Equal(new UixModSettingsTab("alpha", "Alpha", false, null, tabs[0].Files), tabs[0]);
        Assert.Equal(new[] { "alpha.json" }, tabs[0].Files);
        Assert.True(tabs[1].Guessed);
        Assert.Equal("Matched by file name.", tabs[1].GuessNote);
        Assert.Equal(new[] { "beta.json", "beta-client.json" }, tabs[1].Files);
        Assert.Equal("mod:beta", tabs[1].PageId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not a list")]
    [InlineData(42)]
    public void ParseTabs_NotAList_Empty(object? payload)
    {
        Assert.Empty(UixModSettingsTabs.ParseTabs(payload));
    }

    [Fact]
    public void ParseTabs_EmptyList_Empty()
    {
        Assert.Empty(UixModSettingsTabs.ParseTabs(Array.Empty<object>()));
    }

    [Fact]
    public void ParseTabs_SkipsNullItems_NonDictionaries_AndBadModIds()
    {
        object?[] payload =
        {
            null,
            "x",
            7,
            Tab(null),
            Tab(12),
            Tab(""),
            Tab("   "),
            Tab(" ok "),
        };

        UixModSettingsTab tab = Assert.Single(UixModSettingsTabs.ParseTabs(payload));
        Assert.Equal("ok", tab.ModId);
    }

    [Fact]
    public void ParseTabs_EmptyOrMissingFiles_TabSkipped()
    {
        object?[] payload =
        {
            D(("modId", "nofiles")),
            Tab("empty", files: Array.Empty<string>()),
            Tab("blanks", files: new[] { "", "  " }),
            Tab("stringfiles", files: "single.json"), // a string is not a list
            Tab("wrongtype", files: 5),
            Tab("ok"),
        };

        Assert.Equal(new[] { "ok" }, UixModSettingsTabs.ParseTabs(payload).Select(t => t.ModId));
    }

    [Fact]
    public void ParseTabs_FileList_DropsBlanksAndNonStrings_AnyEnumerable()
    {
        var files = new ArrayList { "a.json", null, 3, "", "b.json" };

        UixModSettingsTab tab = Assert.Single(UixModSettingsTabs.ParseTabs(new[] { Tab("m", files: files) }));

        Assert.Equal(new[] { "a.json", "b.json" }, tab.Files);
    }

    [Fact]
    public void ParseTabs_DuplicateModId_CaseInsensitive_FirstKept()
    {
        var payload = new[] { Tab("Mod", "First"), Tab("mod", "Second"), Tab(" MOD ", "Third") };

        UixModSettingsTab tab = Assert.Single(UixModSettingsTabs.ParseTabs(payload));
        Assert.Equal("Mod", tab.ModId);
        Assert.Equal("First", tab.Title);
    }

    [Fact]
    public void ParseTabs_DuplicateAfterASkippedEntry_NotBlockedBySkip()
    {
        // The first "mod" has no files and is skipped before it is recorded, so the second one is kept.
        var payload = new[] { Tab("mod", "NoFiles", files: Array.Empty<string>()), Tab("mod", "Good") };

        Assert.Equal("Good", Assert.Single(UixModSettingsTabs.ParseTabs(payload)).Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(5)]
    public void ParseTabs_BlankOrWrongTitle_FallsBackToModId(object? title)
    {
        Assert.Equal("the.mod", Assert.Single(UixModSettingsTabs.ParseTabs(new[] { Tab("the.mod", title) })).Title);
    }

    [Fact]
    public void ParseTabs_TitleAndNoteTrimmed_BlankNoteNull()
    {
        IReadOnlyList<UixModSettingsTab> tabs = UixModSettingsTabs.ParseTabs(new[]
        {
            Tab("a", "  Alpha  ", guessed: true, note: "  why  "),
            Tab("b", "B", guessed: true, note: "  "),
        });

        Assert.Equal("Alpha", tabs[0].Title);
        Assert.Equal("why", tabs[0].GuessNote);
        Assert.Null(tabs[1].GuessNote);
    }

    [Theory]
    [InlineData("true")]
    [InlineData(1)]
    [InlineData(null)]
    public void ParseTabs_GuessedNotABool_False(object? guessed)
    {
        Assert.False(Assert.Single(UixModSettingsTabs.ParseTabs(new[] { Tab("m", guessed: guessed) })).Guessed);
    }

    [Fact]
    public void ParseTabs_AcceptsMutableNonGenericAndExpandoDictionaries()
    {
        var hashtable = new Hashtable { ["modId"] = "ht", ["files"] = new[] { "h.json" }, [42] = "non-string key ignored" };
        dynamic expando = new ExpandoObject();
        expando.modId = "ex";
        expando.files = new List<string> { "e.json" };
        var payload = new List<object> { hashtable, (object)expando, new SortedDictionary<string, object?> { ["modId"] = "sd", ["files"] = new[] { "s.json" } } };

        Assert.Equal(new[] { "ht", "ex", "sd" }, UixModSettingsTabs.ParseTabs(payload).Select(t => t.ModId));
    }

    [Fact]
    public void ParseTabs_ModIdKeysAreCaseSensitive()
    {
        // The contract's keys are exact; "ModId" is not "modId".
        Assert.Empty(UixModSettingsTabs.ParseTabs(new[] { D(("ModId", "x"), ("files", new[] { "a" })) }));
    }

    // ---------- ParseFile ----------

    [Fact]
    public void ParseFile_ContractPayload_AllFields()
    {
        var payload = new Dictionary<string, object>
        {
            ["fileName"] = "mod.json",
            ["declared"] = true,
            ["readOnly"] = true,
            ["applies"] = "live",
            ["error"] = "  " + FakeModSettingsSource.ServerSetting + " ",
            ["status"] = " Saved. ",
            ["statusKind"] = "ok",
            ["hasChanges"] = true,
            ["entries"] = new object[]
            {
                new Dictionary<string, object> { ["kind"] = "heading", ["title"] = "General", ["level"] = 1 },
                Setting("switch", true),
            },
        };

        UixModSettingsFile file = UixModSettingsTabs.ParseFile(payload)!;

        Assert.Equal("mod.json", file.FileName);
        Assert.True(file.Declared);
        Assert.True(file.ReadOnly);
        Assert.Equal(UixModSettingsApplies.Live, file.Applies);
        Assert.Equal(FakeModSettingsSource.ServerSetting, file.Error);
        Assert.Equal("Saved.", file.Status);
        Assert.Equal(UixSettingsStatusKind.Ok, file.StatusKind);
        Assert.True(file.HasChanges);
        Assert.Equal(2, file.Entries.Count);
        Assert.True(file.Entries[0].IsHeading);
        Assert.Equal(UixModSettingKind.Switch, file.Entries[1].Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("text")]
    [InlineData(3)]
    public void ParseFile_NotADictionary_Null(object? payload)
    {
        Assert.Null(UixModSettingsTabs.ParseFile(payload));
    }

    [Fact]
    public void ParseFile_ListPayload_Null()
    {
        Assert.Null(UixModSettingsTabs.ParseFile(new[] { Setting("switch", true) }));
    }

    [Fact]
    public void ParseFile_EmptyDictionary_Defaults()
    {
        UixModSettingsFile file = UixModSettingsTabs.ParseFile(new Dictionary<string, object>())!;

        Assert.Equal("", file.FileName);
        Assert.False(file.Declared);
        Assert.False(file.ReadOnly);
        Assert.Equal(UixModSettingsApplies.NextWorldLoad, file.Applies);
        Assert.Null(file.Error);
        Assert.Null(file.Status);
        Assert.Equal(UixSettingsStatusKind.Info, file.StatusKind);
        Assert.False(file.HasChanges);
        Assert.Empty(file.Entries);
    }

    [Fact]
    public void ParseFile_WrongTypedFields_Defaults()
    {
        UixModSettingsFile file = UixModSettingsTabs.ParseFile(D(
            ("fileName", 5), ("readOnly", "true"), ("hasChanges", 1), ("applies", 1), ("status", 2), ("error", false),
            ("statusKind", 3), ("entries", "nope")))!;

        Assert.Equal("", file.FileName);
        Assert.False(file.ReadOnly);
        Assert.False(file.HasChanges);
        Assert.Equal(UixModSettingsApplies.NextWorldLoad, file.Applies);
        Assert.Null(file.Status);
        Assert.Null(file.Error);
        Assert.Equal(UixSettingsStatusKind.Info, file.StatusKind);
        Assert.Empty(file.Entries);
    }

    [Theory]
    [InlineData("live", UixModSettingsApplies.Live)]
    [InlineData("LIVE", UixModSettingsApplies.Live)]
    [InlineData("nextWorldLoad", UixModSettingsApplies.NextWorldLoad)]
    [InlineData("soon", UixModSettingsApplies.NextWorldLoad)]
    [InlineData(null, UixModSettingsApplies.NextWorldLoad)]
    public void ParseFile_Applies(string? applies, UixModSettingsApplies expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.ParseFile(D(("applies", applies)))!.Applies);
    }

    [Fact]
    public void ParseFile_SkipsUnusableEntries_KeepsTheRestInOrder()
    {
        UixModSettingsFile file = UixModSettingsTabs.ParseFile(D(("entries", new object?[]
        {
            null,
            "x",
            Setting("switch", true, "a"),
            Setting("colour", "#fff", "b"),       // unknown kind
            Setting("switch", "yes", "c"),        // wrong value type
            D(("kind", "heading")),               // heading without a title
            Setting("text", "t", "d"),
        })))!;

        Assert.Equal(new[] { "a", "d" }, file.Entries.Select(e => e.Path));
    }

    [Fact]
    public void ParseFile_Unpaged_KeepsEveryEntry()
    {
        object[] entries = Enumerable.Range(0, 250).Select(i => (object)Setting("number", (double)i, "n" + i)).ToArray();

        UixModSettingsFile file = UixModSettingsTabs.ParseFile(D(("entries", entries)))!;

        Assert.Equal(250, file.Entries.Count);
        Assert.Equal(249d, file.Entries[^1].NumberValue);
    }

    // ---------- ParseEntry ----------

    [Theory]
    [InlineData(null)]
    [InlineData(5)]
    [InlineData("switch")]
    public void ParseEntry_NotADictionary_Null(object? item)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(item));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(3)]
    [InlineData("")]
    [InlineData("toggle")]
    [InlineData("color")]
    public void ParseEntry_MissingOrUnknownKind_Null(object? kind)
    {
        Dictionary<string, object?> d = Setting("switch", true);
        d["kind"] = kind;
        Assert.Null(UixModSettingsTabs.ParseEntry(d));
    }

    [Theory]
    [InlineData("heading")]
    [InlineData("HEADING")]
    public void ParseEntry_Heading(string kind)
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(D(("kind", kind), ("title", " Network "), ("level", 2)))!;

        Assert.True(e.IsHeading);
        Assert.Equal("Network", e.Title);
        Assert.Equal(2, e.Level);
    }

    [Theory]
    [InlineData(null, 1)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    [InlineData(3L, 3)]
    [InlineData(2.0, 2)]
    [InlineData(2.5, 1)]
    [InlineData("2", 1)]
    public void ParseEntry_HeadingLevel_AnyIntegralNumber_AtLeastOne(object? level, int expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.ParseEntry(D(("kind", "heading"), ("title", "H"), ("level", level)))!.Level);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(7)]
    public void ParseEntry_HeadingWithoutTitle_Null(object? title)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(D(("kind", "heading"), ("title", title))));
    }

    [Theory]
    [InlineData("switch", UixModSettingKind.Switch)]
    [InlineData("Switch", UixModSettingKind.Switch)]
    [InlineData(" number ", UixModSettingKind.Number)]
    [InlineData("TEXT", UixModSettingKind.Text)]
    [InlineData("list", UixModSettingKind.List)]
    [InlineData("json", UixModSettingKind.Json)]
    [InlineData("dropdown", UixModSettingKind.Dropdown)]
    [InlineData("slider", UixModSettingKind.Slider)]
    public void TryKind_KnownKinds_CaseInsensitive_Trimmed(string kind, UixModSettingKind expected)
    {
        Assert.True(UixModSettingsTabs.TryKind(kind, out UixModSettingKind k));
        Assert.Equal(expected, k);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("heading")]
    [InlineData("toggle")]
    public void TryKind_Unknown_False(string? kind)
    {
        Assert.False(UixModSettingsTabs.TryKind(kind, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(4)]
    public void ParseEntry_SettingWithoutPath_Null(object? path)
    {
        Dictionary<string, object?> d = Setting("switch", true);
        d["path"] = path;
        Assert.Null(UixModSettingsTabs.ParseEntry(d));
    }

    [Fact]
    public void ParseEntry_CommonFields_TrimmedAndDefaulted()
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("text", "v", " a.b ",
            ("title", "  "), ("description", " Desc "), ("defaultText", " d "), ("canReset", true), ("changed", true), ("error", "  ")))!;

        Assert.False(e.IsHeading);
        Assert.Equal("a.b", e.Path);
        Assert.Equal("a.b", e.Title); // blank title -> the path
        Assert.Equal("Desc", e.Description);
        Assert.Equal(" d ", e.DefaultText); // shown verbatim in the reset tooltip
        Assert.True(e.CanReset);
        Assert.True(e.Changed);
        Assert.Null(e.Error);
    }

    [Fact]
    public void ParseEntry_Error_Trimmed()
    {
        Assert.Equal(FakeModSettingsSource.InvalidJson,
            UixModSettingsTabs.ParseEntry(Setting("json", "{", "p", ("error", " " + FakeModSettingsSource.InvalidJson + " ")))!.Error);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ParseEntry_Switch_BoolValue(bool value)
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("switch", value))!;
        Assert.Equal(UixModSettingKind.Switch, e.Kind);
        Assert.Equal(value, e.BoolValue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    [InlineData(1)]
    public void ParseEntry_Switch_NonBoolValue_Null(object? value)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("switch", value)));
    }

    public static IEnumerable<object[]> BoxedFives() => new[]
    {
        new object[] { 5 }, new object[] { 5L }, new object[] { 5.0 }, new object[] { 5f }, new object[] { (short)5 },
        new object[] { (byte)5 }, new object[] { (sbyte)5 }, new object[] { (ushort)5 }, new object[] { 5u }, new object[] { 5ul },
        new object[] { 5m },
    };

    [Theory]
    [MemberData(nameof(BoxedFives))]
    public void ParseEntry_Number_AnyBoxedNumericType(object value)
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("number", value))!;
        Assert.Equal(UixModSettingKind.Number, e.Kind);
        Assert.Equal(5d, e.NumberValue);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("5")]
    [InlineData(true)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void ParseEntry_Number_NonNumericOrNonFinite_Null(object? value)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("number", value)));
    }

    [Fact]
    public void ParseEntry_Slider_WithRange_StaysSlider_RangeAndStepFromAnyNumericType()
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("slider", 3L, "s", ("min", 0), ("max", 10L), ("step", 0.5f), ("integer", false)))!;

        Assert.Equal(UixModSettingKind.Slider, e.Kind);
        Assert.Equal(3d, e.NumberValue);
        Assert.Equal(0d, e.Min);
        Assert.Equal(10d, e.Max);
        Assert.Equal(0.5d, e.Step);
        Assert.False(e.Integer);
    }

    [Theory]
    [InlineData(null, 10.0)]
    [InlineData(0.0, null)]
    [InlineData(5.0, 5.0)]
    [InlineData(10.0, 0.0)]
    public void ParseEntry_Slider_WithoutAFiniteRange_BecomesNumber(double? min, double? max)
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("slider", 1.0, "s", ("min", min), ("max", max)))!;
        Assert.Equal(UixModSettingKind.Number, e.Kind);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    public void ParseEntry_NonPositiveOrInvalidStep_Null(double step)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("number", 1.0, "n", ("step", step)))!.Step);
    }

    [Fact]
    public void ParseEntry_WrongTypedRange_Ignored()
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("number", 1.0, "n", ("min", "0"), ("max", true), ("integer", "yes")))!;
        Assert.Null(e.Min);
        Assert.Null(e.Max);
        Assert.False(e.Integer);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2L, 2)]
    [InlineData(1.0, 1)]
    [InlineData(-1, -1)]
    [InlineData(3, -1)]
    [InlineData(99L, -1)]
    public void ParseEntry_Dropdown_IndexFromAnyIntegralNumber_OutOfRangeIsNone(object value, int expected)
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("dropdown", value, "d", ("options", new[] { "A", "B", "C" })))!;
        Assert.Equal(UixModSettingKind.Dropdown, e.Kind);
        Assert.Equal(new[] { "A", "B", "C" }, e.Options);
        Assert.Equal(expected, e.OptionIndex);
    }

    [Fact]
    public void ParseEntry_Dropdown_NotListedValue_ExtraLabelKept_ExtraLabelSelected()
    {
        // BetterMods: the stored value matches no option -> extra last label "<value> (not a listed choice)" and value -1; the window
        // selects that extra label so the field shows the file's actual value.
        string[] options = { "low", "high", "medium" + FakeModSettingsSource.NotListed };
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("dropdown", -1, "d", ("options", options)))!;

        Assert.Equal(options, e.Options);
        Assert.Equal(2, e.OptionIndex);
    }

    [Fact]
    public void ParseEntry_Dropdown_OutOfRangeIndex_WithExtraLabel_SelectsIt()
    {
        string[] options = { "low", "high", "medium" + FakeModSettingsSource.NotListed };
        Assert.Equal(2, UixModSettingsTabs.ParseEntry(Setting("dropdown", 9, "d", ("options", options)))!.OptionIndex);
    }

    [Fact]
    public void ParseEntry_HeadingKind_Trimmed()
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(D(("kind", " Heading "), ("title", "General")))!;
        Assert.True(e.IsHeading);
        Assert.Equal("General", e.Title);
    }

    [Fact]
    public void ParseEntry_Dropdown_NonStringOptions_KeptAsBlank_SoIndicesStayAligned()
    {
        UixModSettingEntry e = UixModSettingsTabs.ParseEntry(Setting("dropdown", 2, "d", ("options", new object?[] { "A", null, "C" })))!;
        Assert.Equal(new[] { "A", "", "C" }, e.Options);
        Assert.Equal(2, e.OptionIndex);
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData("1")]
    [InlineData(null)]
    [InlineData(true)]
    public void ParseEntry_Dropdown_NonIntegralOrNonNumericValue_Null(object? value)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("dropdown", value, "d", ("options", new[] { "A", "B" }))));
    }

    [Fact]
    public void ParseEntry_Dropdown_MissingOrEmptyOptions_Null()
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("dropdown", 0)));
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("dropdown", 0, "d", ("options", Array.Empty<string>()))));
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting("dropdown", 0, "d", ("options", "A"))));
    }

    [Theory]
    [InlineData("text")]
    [InlineData("list")]
    [InlineData("json")]
    public void ParseEntry_TextKinds_StringValue_NullIsEmpty(string kind)
    {
        Assert.Equal("[1, 2]", UixModSettingsTabs.ParseEntry(Setting(kind, "[1, 2]"))!.TextValue);
        Assert.Equal("", UixModSettingsTabs.ParseEntry(Setting(kind, null))!.TextValue);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("list")]
    [InlineData("json")]
    public void ParseEntry_TextKinds_NonStringValue_Null(string kind)
    {
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting(kind, 5)));
        Assert.Null(UixModSettingsTabs.ParseEntry(Setting(kind, new[] { "a" })));
    }

    // ---------- ParseSaveResult / Outcome ----------

    [Fact]
    public void ParseSaveResult_ContractPayload()
    {
        var payload = new Dictionary<string, object> { ["ok"] = true, ["status"] = "Saved.", ["needsConfirm"] = false, ["commentsLost"] = 2 };
        Assert.Equal(new UixModSettingsSaveResult(true, "Saved.", false, 2), UixModSettingsTabs.ParseSaveResult(payload));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ok")]
    [InlineData(true)]
    public void ParseSaveResult_NotADictionary_FailedWithoutStatus(object? payload)
    {
        Assert.Equal(new UixModSettingsSaveResult(false, null, false, 0), UixModSettingsTabs.ParseSaveResult(payload));
    }

    [Fact]
    public void ParseSaveResult_WrongTypes_Defaults()
    {
        Assert.Equal(new UixModSettingsSaveResult(false, null, false, 0),
            UixModSettingsTabs.ParseSaveResult(D(("ok", "true"), ("status", "  "), ("needsConfirm", 1), ("commentsLost", "3"))));
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(3L, 3)]
    [InlineData(3.0, 3)]
    [InlineData(-2, 0)]
    [InlineData(2.5, 0)]
    [InlineData(1e12, 0)]
    public void ParseSaveResult_CommentsLost_AnyIntegralNumber_NeverNegative(object lost, int expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.ParseSaveResult(D(("ok", true), ("commentsLost", lost))).CommentsLost);
    }

    [Fact]
    public void Outcome_NoChanges_Failed_WithBetterModsStatus()
    {
        UixModSettingsSaveResult r = UixModSettingsTabs.ParseSaveResult(D(("ok", false), ("status", FakeModSettingsSource.NoChanges)));
        Assert.Equal(UixModSettingsSaveOutcome.Failed, UixModSettingsTabs.Outcome(r));
        Assert.Equal(FakeModSettingsSource.NoChanges, r.Status);
    }

    [Theory]
    [InlineData(true, false, UixModSettingsSaveOutcome.Saved)]
    [InlineData(false, false, UixModSettingsSaveOutcome.Failed)]
    [InlineData(false, true, UixModSettingsSaveOutcome.Confirm)]
    [InlineData(true, true, UixModSettingsSaveOutcome.Confirm)] // nothing was written when asked
    public void Outcome_ByOkAndNeedsConfirm(bool ok, bool confirm, UixModSettingsSaveOutcome expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.Outcome(new UixModSettingsSaveResult(ok, null, confirm, 0)));
    }

    [Fact]
    public void Outcome_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.Outcome(null!));
    }

    // ---------- ParseStatusKind / Number ----------

    [Theory]
    [InlineData("info", UixSettingsStatusKind.Info)]
    [InlineData("ok", UixSettingsStatusKind.Ok)]
    [InlineData(" OK ", UixSettingsStatusKind.Ok)]
    [InlineData("warning", UixSettingsStatusKind.Warning)]
    [InlineData("Error", UixSettingsStatusKind.Error)]
    [InlineData("success", UixSettingsStatusKind.Info)]
    [InlineData("", UixSettingsStatusKind.Info)]
    [InlineData(null, UixSettingsStatusKind.Info)]
    public void ParseStatusKind(string? kind, UixSettingsStatusKind expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.ParseStatusKind(kind));
    }

    [Theory]
    [MemberData(nameof(BoxedFives))]
    public void Number_AnyNumericType(object value)
    {
        Assert.Equal(5d, UixModSettingsTabs.Number(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("5")]
    [InlineData(true)]
    [InlineData('5')]
    [InlineData(double.NaN)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NaN)]
    public void Number_NonNumericOrNonFinite_Null(object? value)
    {
        Assert.Null(UixModSettingsTabs.Number(value));
    }

    [Fact]
    public void Number_LargeAndNegative()
    {
        Assert.Equal(-2.5d, UixModSettingsTabs.Number(-2.5));
        Assert.Equal((double)long.MaxValue, UixModSettingsTabs.Number(long.MaxValue));
        Assert.Equal((double)ulong.MaxValue, UixModSettingsTabs.Number(ulong.MaxValue));
    }
}

/// <summary>
/// Mapping of the parsed model to the settings window (<see cref="UixModSettingsTabs.NavPages"/>, <see cref="UixModSettingsTabs.Page"/>,
/// <see cref="UixModSettingsTabs.Row"/>, <see cref="UixModSettingsTabs.Bar"/>, ids and file index) and the round trips against a fake
/// BetterMods source (<see cref="FakeModSettingsSource"/>).
/// </summary>
public class UixModSettingsTabsMappingTests
{
    private static readonly UixModSettingsTexts Texts = new();

    private static UixModSettingsTab Tab(string modId = "mymod", string title = "My Mod", bool guessed = false, string? note = null,
        params string[] files)
        => new(modId, title, guessed, note, files.Length == 0 ? new[] { "mymod.json" } : files);

    private static UixModSettingsFile File(params UixModSettingEntry[] entries) => new() { FileName = "mymod.json", Entries = entries };

    private static UixModSettingEntry E(UixModSettingKind kind, string path = "p") => new() { Kind = kind, Path = path, Title = "Title " + path };

    private static UixModSettingEntry H(string title) => new() { IsHeading = true, Title = title };

    private static UixSettingPage P(string id) => new(id, id, UixIcon.Settings, "gamesettings-" + id, Array.Empty<UixSettingSection>());

    /// <summary>Records every action call.</summary>
    private sealed class Recorder
    {
        public List<string> Calls { get; } = new();

        public UixModSettingsActions Actions => new()
        {
            SelectFile = (m, i) => Calls.Add($"file {m} {i}"),
            SetValue = (m, i, p, v) => Calls.Add($"set {m} {i} {p} {v.GetType().Name}:{Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)}"),
            Reset = (m, i, p) => Calls.Add($"reset {m} {i} {p}"),
            Save = (m, i) => Calls.Add($"save {m} {i}"),
            Revert = m => Calls.Add($"revert {m}"),
        };
    }

    // ---------- Ids ----------

    [Fact]
    public void Constants()
    {
        Assert.Equal("mod:", UixModSettingsTabs.PagePrefix);
        Assert.Equal("mods-heading", UixModSettingsTabs.HeadingPageId);
        Assert.Equal("gamesettings-betteruix-mod", UixModSettingsTabs.DialogName);
        Assert.Equal(1, UixModSettingsTabs.ApiVersion);
    }

    [Theory]
    [InlineData("bettermods", "mod:bettermods")]
    [InlineData("a.b", "mod:a.b")]
    [InlineData("", "mod:")]
    [InlineData(null, "mod:")]
    public void PageId(string? modId, string expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.PageId(modId!));
    }

    [Theory]
    [InlineData("mod:bettermods", true, "bettermods")]
    [InlineData("mod:a:b", true, "a:b")]
    [InlineData("mod:", false, "")]
    [InlineData("MOD:x", false, "")]
    [InlineData("mods-heading", false, "")]
    [InlineData("graphics", false, "")]
    [InlineData("", false, "")]
    [InlineData(null, false, "")]
    public void IsModPage(string? pageId, bool expected, string expectedModId)
    {
        Assert.Equal(expected, UixModSettingsTabs.IsModPage(pageId, out string modId));
        Assert.Equal(expectedModId, modId);
    }

    [Fact]
    public void IsModPage_RoundTripsPageId()
    {
        Assert.True(UixModSettingsTabs.IsModPage(Tab("x.y").PageId, out string modId));
        Assert.Equal("x.y", modId);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 2)]
    [InlineData(3, 0)]
    [InlineData(-1, 0)]
    [InlineData(int.MaxValue, 0)]
    [InlineData(int.MinValue, 0)]
    public void FileIndex_ClampedToTheFiles(int wanted, int expected)
    {
        Assert.Equal(expected, UixModSettingsTabs.FileIndex(Tab(files: new[] { "a", "b", "c" }), wanted));
    }

    [Fact]
    public void FileIndex_NullTab_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.FileIndex(null!, 0));
    }

    // ---------- NavPages / Heading / NavPage ----------

    [Fact]
    public void NavPages_BaseThenHeadingThenModsThenHandOff()
    {
        // Base order as the window builds it: vanilla pages, developer, Komet; then the "Mods" group.
        UixSettingPage[] basePages = { P("graphics"), P("controls"), P("developer"), P("komet") };
        UixSettingPage[] mods = { UixModSettingsTabs.NavPage(Tab("a", "Alpha")), UixModSettingsTabs.NavPage(Tab("b", "Beta")) };
        UixSettingPage handOff = P("modsettings");

        IReadOnlyList<UixSettingPage> pages = UixModSettingsTabs.NavPages(basePages, mods, handOff, "Mods");

        Assert.Equal(new[] { "graphics", "controls", "developer", "komet", "mods-heading", "mod:a", "mod:b", "modsettings" },
            pages.Select(p => p.Id));
        Assert.Same(basePages[3], pages[3]);
        Assert.Same(mods[1], pages[6]);
        Assert.Same(handOff, pages[7]);
        Assert.Equal(new[] { false, false, false, false, true, false, false, false }, pages.Select(p => p.IsHeading));
    }

    [Fact]
    public void NavPages_NoModsNoHandOff_BaseOnly_NoHeading()
    {
        UixSettingPage[] basePages = { P("graphics"), P("developer") };

        IReadOnlyList<UixSettingPage> pages = UixModSettingsTabs.NavPages(basePages, Array.Empty<UixSettingPage>(), null, "Mods");

        Assert.Equal(basePages, pages);
        Assert.NotSame(basePages, pages); // a copy
    }

    [Fact]
    public void NavPages_NullModPages_TreatedAsNone()
    {
        Assert.Equal(new[] { "graphics" }, UixModSettingsTabs.NavPages(new[] { P("graphics") }, null!, null, "Mods").Select(p => p.Id));
    }

    [Fact]
    public void NavPages_HandOffOnly_StillGetsTheHeading()
    {
        IReadOnlyList<UixSettingPage> pages = UixModSettingsTabs.NavPages(new[] { P("graphics") }, Array.Empty<UixSettingPage>(), P("modsettings"), "Mods");
        Assert.Equal(new[] { "graphics", "mods-heading", "modsettings" }, pages.Select(p => p.Id));
    }

    [Fact]
    public void NavPages_ModsOnly_NoHandOff()
    {
        IReadOnlyList<UixSettingPage> pages = UixModSettingsTabs.NavPages(Array.Empty<UixSettingPage>(),
            new[] { UixModSettingsTabs.NavPage(Tab("a")) }, null, "Mods");
        Assert.Equal(new[] { "mods-heading", "mod:a" }, pages.Select(p => p.Id));
    }

    [Fact]
    public void NavPages_NullBase_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.NavPages(null!, Array.Empty<UixSettingPage>(), null, "Mods"));
    }

    [Theory]
    [InlineData("Mods", "Mods")]
    [InlineData("Modifications", "Modifications")]
    [InlineData("", "Mods")]
    [InlineData("  ", "Mods")]
    [InlineData(null, "Mods")]
    public void Heading_TitleOrDefault_NotClickable_NoRows(string? title, string expected)
    {
        UixSettingPage h = UixModSettingsTabs.Heading(title!);

        Assert.Equal("mods-heading", h.Id);
        Assert.Equal(expected, h.Title);
        Assert.True(h.IsHeading);
        Assert.Empty(h.Sections);
        Assert.Null(h.ActionBar);
        Assert.Equal(UixModSettingsTabs.DialogName, h.DialogName);
    }

    [Fact]
    public void Heading_FoundByNoSearch()
    {
        UixSettingPage h = UixModSettingsTabs.Heading("Mods");
        Assert.Empty(UixSettingsSearch.Filter(new[] { h }, "mods"));
    }

    [Fact]
    public void NavPage_IdAndTitleOnly()
    {
        UixSettingPage page = UixModSettingsTabs.NavPage(Tab("bettermods", "BetterMods", true, "n", "a.json", "b.json"));

        Assert.Equal("mod:bettermods", page.Id);
        Assert.Equal("BetterMods", page.Title);
        Assert.Equal(UixIcon.Settings, page.Icon);
        Assert.Equal(UixModSettingsTabs.DialogName, page.DialogName);
        Assert.Empty(page.Sections);
        Assert.Null(page.ActionBar);
        Assert.False(page.IsHeading);
    }

    [Fact]
    public void NavPage_NullTab_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.NavPage(null!));
    }

    // ---------- Page ----------

    [Fact]
    public void Page_SingleFile_NoNotes_OnlyTheSettings()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(), 0, File(E(UixModSettingKind.Switch, "a"), E(UixModSettingKind.Text, "b")));

        Assert.Equal("mod:mymod", page.Id);
        Assert.Equal("My Mod", page.Title);
        Assert.Equal(UixIcon.Settings, page.Icon);
        Assert.Equal(UixModSettingsTabs.DialogName, page.DialogName);
        Assert.False(page.IsHeading);
        UixSettingSection section = Assert.Single(page.Sections);
        Assert.Equal("", section.Title);
        Assert.Equal(new[] { "mod-mymod-0-a", "mod-mymod-0-b" }, section.Rows.Select(r => r.Id));
        Assert.DoesNotContain(page.AllRows, r => r.Id.EndsWith("-file", StringComparison.Ordinal));
        Assert.NotNull(page.ActionBar);
    }

    [Fact]
    public void Page_MultipleFiles_FileDropdownFirst()
    {
        var rec = new Recorder();
        UixModSettingsTab tab = Tab(files: new[] { "server.json", "client.json" });

        UixSettingPage page = UixModSettingsTabs.Page(tab, 1, File(E(UixModSettingKind.Switch, "a")), Texts, rec.Actions);

        UixSettingSection top = page.Sections[0];
        Assert.Equal("", top.Title);
        UixSettingRow file = Assert.Single(top.Rows);
        Assert.Equal("mod-mymod-1-file", file.Id);
        Assert.Equal(UixSettingKind.Select, file.Kind);
        Assert.Equal("File", file.Label);
        Assert.Equal(Texts.FileDescription, file.Description);
        Assert.Equal(new[] { "server.json", "client.json" }, file.Options);
        Assert.True(file.RebuildsPage);
        Assert.Contains("file", file.Keywords);
        Assert.Equal(1, file.Int!.Get());
        file.Int.Set(0);
        Assert.Equal(new[] { "file mymod 0" }, rec.Calls);
        // The settings follow in their own section.
        Assert.Equal("mod-mymod-1-a", Assert.Single(page.Sections[1].Rows).Id);
    }

    [Fact]
    public void Page_FileIndexOutOfRange_ClampedToZero()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(files: new[] { "a.json", "b.json" }), 7, File(E(UixModSettingKind.Switch, "x")));

        Assert.Equal(0, page.Sections[0].Rows[0].Int!.Get());
        Assert.Contains(page.AllRows, r => r.Id == "mod-mymod-0-x");
    }

    [Fact]
    public void Page_GuessedTab_HintRowWithTheNote()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(guessed: true, note: "Matched by file name."), 0, File());

        UixSettingRow hint = Assert.Single(page.AllRows);
        Assert.Equal("mod-mymod-0-guessed", hint.Id);
        Assert.Equal(UixSettingKind.Info, hint.Kind);
        Assert.Equal("(?) BetterMods guessed which mod these settings belong to. Matched by file name.", hint.Label);
        Assert.False(hint.DescriptionIsError);
    }

    [Fact]
    public void Page_GuessedTabWithoutNote_HintTrimmed()
    {
        UixSettingRow hint = Assert.Single(UixModSettingsTabs.Page(Tab(guessed: true), 0, File()).AllRows);
        Assert.Equal("(?) BetterMods guessed which mod these settings belong to.", hint.Label);
    }

    [Fact]
    public void Page_NotGuessed_NoHint()
    {
        Assert.Empty(UixModSettingsTabs.Page(Tab(), 0, File()).Sections);
    }

    [Fact]
    public void Page_NoFile_CouldNotBeReadNote_BarDisabled()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(), 0, null);

        UixSettingRow note = Assert.Single(page.AllRows);
        Assert.Equal("mod-mymod-0-nofile", note.Id);
        Assert.Equal(Texts.NoFile, note.Label);
        Assert.True(note.DescriptionIsError);
        Assert.False(page.ActionBar!.SaveEnabled);
        Assert.False(page.ActionBar.RevertEnabled);
        Assert.Equal(Texts.NoFile, page.ActionBar.Status);
        Assert.Equal(UixSettingsStatusKind.Error, page.ActionBar.StatusKind);
    }

    [Fact]
    public void Page_ReadOnlyFile_NoteAndError_EveryRowDisabled_NoReset()
    {
        var file = new UixModSettingsFile
        {
            ReadOnly = true,
            Error = FakeModSettingsSource.ServerSetting,
            HasChanges = true,
            Entries = new[]
            {
                E(UixModSettingKind.Switch, "a") with { CanReset = true },
                E(UixModSettingKind.Slider, "b") with { Min = 0, Max = 1 },
                E(UixModSettingKind.Number, "c"),
                E(UixModSettingKind.Text, "d"),
                E(UixModSettingKind.Dropdown, "e") with { Options = new[] { "x" }, OptionIndex = 0 },
                E(UixModSettingKind.List, "f"),
                E(UixModSettingKind.Json, "g") with { CanReset = true },
            },
        };

        UixSettingPage page = UixModSettingsTabs.Page(Tab(), 0, file);

        UixSettingRow[] notes = page.Sections[0].Rows.ToArray();
        Assert.Equal(new[] { "mod-mymod-0-readonly", "mod-mymod-0-error" }, notes.Select(r => r.Id));
        Assert.Equal(Texts.ReadOnly, notes[0].Label);
        Assert.False(notes[0].DescriptionIsError);
        Assert.Equal(FakeModSettingsSource.ServerSetting, notes[1].Label);
        Assert.True(notes[1].DescriptionIsError);
        UixSettingRow[] rows = page.Sections[1].Rows.ToArray();
        Assert.Equal(7, rows.Length);
        Assert.All(rows, r =>
        {
            Assert.NotNull(r.IsEnabled);
            Assert.False(r.IsEnabled!());
            Assert.Null(r.OnReset);
        });
        Assert.False(page.ActionBar!.SaveEnabled);
        Assert.False(page.ActionBar.RevertEnabled);
    }

    [Fact]
    public void Page_FileErrorOnWritableFile_ErrorNoteOnly()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(), 0, File() with { Error = "Broken JSON at line 3." });

        UixSettingRow note = Assert.Single(page.AllRows);
        Assert.Equal("mod-mymod-0-error", note.Id);
        Assert.True(note.DescriptionIsError);
    }

    [Fact]
    public void Page_HeadingsStartSections_EmptySectionsDropped()
    {
        UixModSettingsFile file = File(
            E(UixModSettingKind.Switch, "a"),
            H("General"),
            E(UixModSettingKind.Switch, "b"),
            E(UixModSettingKind.Switch, "c"),
            H("Empty"),
            H("Network"),
            E(UixModSettingKind.Text, "d"),
            H("Trailing"));

        UixSettingPage page = UixModSettingsTabs.Page(Tab(), 0, file);

        Assert.Equal(new[] { "", "General", "Network" }, page.Sections.Select(s => s.Title));
        Assert.Equal(new[] { 1, 2, 1 }, page.Sections.Select(s => s.Rows.Count));
    }

    [Fact]
    public void Page_LeadingHeading_TitlesTheFirstSettingsSection_AfterTheNotes()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(guessed: true), 0, File(H("General"), E(UixModSettingKind.Switch, "a")));

        Assert.Equal(new[] { "", "General" }, page.Sections.Select(s => s.Title));
    }

    [Fact]
    public void Page_NullTab_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.Page(null!, 0, File()));
    }

    [Fact]
    public void Page_BarActions_SaveAndRevertTheShownFile()
    {
        var rec = new Recorder();
        UixSettingPage page = UixModSettingsTabs.Page(Tab(files: new[] { "a.json", "b.json" }), 1, File() with { HasChanges = true }, Texts, rec.Actions);

        page.ActionBar!.OnSave!();
        page.ActionBar.OnRevert!();

        Assert.Equal(new[] { "save mymod 1", "revert mymod" }, rec.Calls);
    }

    [Fact]
    public void Page_NoActions_ControlsDoNotThrow()
    {
        UixSettingPage page = UixModSettingsTabs.Page(Tab(files: new[] { "a", "b" }), 0,
            File(E(UixModSettingKind.Switch, "s") with { CanReset = true }) with { HasChanges = true });

        page.Sections[0].Rows[0].Int!.Set(1);
        UixSettingRow row = page.Sections[1].Rows[0];
        row.Bool!.Set(true);
        row.OnReset!();
        page.ActionBar!.OnSave!();
        page.ActionBar.OnRevert!();
    }

    // ---------- Row ----------

    private static UixSettingRow Row(UixModSettingEntry entry, Recorder? rec = null, bool readOnly = false)
        => UixModSettingsTabs.Row("mymod", 2, "mod-mymod-2-", entry, readOnly, Texts, rec?.Actions);

    [Fact]
    public void Row_Switch_RebuildsPage_WritesBool()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Switch, "enabled") with { BoolValue = true }, rec);

        Assert.Equal(UixSettingKind.Switch, row.Kind);
        Assert.Equal("mod-mymod-2-enabled", row.Id);
        Assert.Equal("Title enabled", row.Label);
        Assert.True(row.RebuildsPage);
        Assert.Null(row.IsEnabled);
        Assert.True(row.Bool!.Get());
        Assert.Null(row.Int);
        Assert.Null(row.Number);
        Assert.Null(row.Text);
        row.Bool.Set(false);
        Assert.Equal(new[] { "set mymod 2 enabled Boolean:False" }, rec.Calls);
        Assert.Equal(new[] { "enabled", "mymod" }, row.Keywords);
    }

    [Fact]
    public void Row_Slider_FractionalSpec_CommitOnRelease_ClampsBeforeWriting()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Slider, "speed") with { Min = 0.5, Max = 2.5, Step = 0.25, NumberValue = 1.25 }, rec);

        Assert.Equal(UixSettingKind.Slider, row.Kind);
        Assert.True(row.RebuildsPage);
        Assert.Null(row.Int); // a fractional slider reads Number, not Int
        Assert.Equal(new UixNumberSpec(0.5, 2.5, 0.25, false, null, CommitOnRelease: true), row.NumberSpec);
        Assert.Equal(1.25, row.Number!.Get());
        // BetterMods rejects an out-of-range slider value, so the UI clamps it first.
        row.Number.Set(9);
        row.Number.Set(-9);
        Assert.Equal(new[] { "set mymod 2 speed Double:2.5", "set mymod 2 speed Double:0.5" }, rec.Calls);
    }

    [Fact]
    public void Row_Slider_ValueOutsideRange_ShownClamped()
    {
        UixSettingRow row = Row(E(UixModSettingKind.Slider, "s") with { Min = 0, Max = 10, NumberValue = 42 });
        Assert.Equal(10d, row.Number!.Get());
    }

    [Theory]
    [InlineData(false, 0.1)] // (max - min) / 100
    [InlineData(true, 1.0)]
    public void Row_Slider_DefaultStep(bool integer, double expected)
    {
        UixSettingRow row = Row(E(UixModSettingKind.Slider, "s") with { Min = 0, Max = 10, Integer = integer });
        Assert.Equal(expected, row.NumberSpec!.Step, 10);
        Assert.Equal(integer, row.NumberSpec.Integer);
    }

    [Fact]
    public void Row_Slider_Integer_RoundsBeforeWriting()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Slider, "n") with { Min = 0, Max = 10, Integer = true }, rec);
        row.Number!.Set(3.5);
        Assert.Equal(new[] { "set mymod 2 n Double:4" }, rec.Calls);
    }

    [Fact]
    public void Row_Number_Unbounded_DoesNotRebuild()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Number, "radius") with { NumberValue = 12.5 }, rec);

        Assert.Equal(UixSettingKind.Number, row.Kind);
        Assert.False(row.RebuildsPage); // the field keeps its focus
        Assert.Equal(12.5, row.Number!.Get());
        Assert.False(row.NumberSpec!.IsBounded);
        Assert.Equal(double.NegativeInfinity, row.NumberSpec.Min);
        Assert.Equal(double.PositiveInfinity, row.NumberSpec.Max);
        Assert.Equal(0.1, row.NumberSpec.Step);
        Assert.False(row.NumberSpec.CommitOnRelease);
        row.Number.Set(-1e9);
        Assert.Equal(new[] { "set mymod 2 radius Double:-1000000000" }, rec.Calls);
    }

    [Fact]
    public void Row_Number_RangeAndInteger_NormalizedBeforeWriting()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Number, "n") with { Min = 1, Max = 5, Integer = true }, rec);

        Assert.Equal(1d, row.NumberSpec!.Step);
        row.Number!.Set(2.5);
        row.Number.Set(99);
        Assert.Equal(new[] { "set mymod 2 n Double:3", "set mymod 2 n Double:5" }, rec.Calls);
    }

    [Fact]
    public void Row_Number_ExplicitStep_Kept()
    {
        Assert.Equal(0.05, Row(E(UixModSettingKind.Number, "n") with { Step = 0.05 }).NumberSpec!.Step);
    }

    [Fact]
    public void Row_Text_OneLine_NullBecomesEmpty()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Text, "name") with { TextValue = "Bob" }, rec);

        Assert.Equal(UixSettingKind.Text, row.Kind);
        Assert.False(row.RebuildsPage);
        Assert.Equal("Bob", row.Text!.Get());
        row.Text.Set(null!);
        row.Text.Set("Al");
        Assert.Equal(new[] { "set mymod 2 name String:", "set mymod 2 name String:Al" }, rec.Calls);
    }

    [Theory]
    [InlineData(UixModSettingKind.List)]
    [InlineData(UixModSettingKind.Json)]
    public void Row_ListAndJson_MultiLine(UixModSettingKind kind)
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(kind, "items") with { TextValue = "[\n  1,\n  2\n]" }, rec);

        Assert.Equal(UixSettingKind.MultiLine, row.Kind);
        Assert.False(row.RebuildsPage);
        Assert.Equal("[\n  1,\n  2\n]", row.Text!.Get());
        row.Text.Set("[]");
        Assert.Equal(new[] { "set mymod 2 items String:[]" }, rec.Calls);
    }

    [Fact]
    public void Row_Dropdown_Select_WritesTheIndex()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Dropdown, "mode") with { Options = new[] { "a", "b" }, OptionIndex = 1 }, rec);

        Assert.Equal(UixSettingKind.Select, row.Kind);
        Assert.True(row.RebuildsPage);
        Assert.Equal(new[] { "a", "b" }, row.Options);
        Assert.Equal(1, row.Int!.Get());
        row.Int.Set(0);
        Assert.Equal(new[] { "set mymod 2 mode Int32:0" }, rec.Calls);
    }

    [Fact]
    public void Row_Dropdown_NoOptions_EmptyList()
    {
        Assert.Empty(Row(E(UixModSettingKind.Dropdown, "d")).Options!);
    }

    [Fact]
    public void Row_Error_ReplacesTheDescription()
    {
        UixSettingRow ok = Row(E(UixModSettingKind.Json, "j") with { Description = "A list of ids." });
        UixSettingRow bad = Row(E(UixModSettingKind.Json, "j") with { Description = "A list of ids.", Error = FakeModSettingsSource.InvalidJson });

        Assert.Equal("A list of ids.", ok.Description);
        Assert.False(ok.DescriptionIsError);
        Assert.Equal(FakeModSettingsSource.InvalidJson, bad.Description);
        Assert.True(bad.DescriptionIsError);
    }

    [Fact]
    public void Row_Changed_LabelGetsTheMarker()
    {
        Assert.Equal("Title p •", Row(E(UixModSettingKind.Switch) with { Changed = true }).Label);
        Assert.Equal("Title p *", UixModSettingsTabs.Row("m", 0, "", E(UixModSettingKind.Switch) with { Changed = true }, false,
            new UixModSettingsTexts { ChangedMarker = " *" }).Label);
    }

    [Fact]
    public void Row_CanReset_ResetButtonWithTheDefaultInTheTooltip()
    {
        var rec = new Recorder();
        UixSettingRow row = Row(E(UixModSettingKind.Number, "n") with { CanReset = true, DefaultText = "5" }, rec);

        Assert.Equal("Reset to the default (5)", row.ResetTooltip);
        row.OnReset!();
        Assert.Equal(new[] { "reset mymod 2 n" }, rec.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Row_NoDefaultText_PlainResetTooltip(string? defaultText)
    {
        Assert.Equal("Reset to the default", Row(E(UixModSettingKind.Switch) with { CanReset = true, DefaultText = defaultText }).ResetTooltip);
    }

    [Fact]
    public void Row_CannotReset_NoResetButton()
    {
        Assert.Null(Row(E(UixModSettingKind.Switch)).OnReset);
    }

    [Fact]
    public void Row_ReadOnly_Disabled_NoReset()
    {
        UixSettingRow row = Row(E(UixModSettingKind.Switch) with { CanReset = true }, readOnly: true);
        Assert.False(row.IsEnabled!());
        Assert.Null(row.OnReset);
    }

    [Fact]
    public void Row_NullEntry_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => UixModSettingsTabs.Row("m", 0, "", null!, false));
    }

    // ---------- Bar ----------

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, true, false)]
    public void Bar_EnabledOnlyWithPendingChangesOnAWritableFile(bool hasChanges, bool readOnly, bool enabled)
    {
        UixSettingsActionBar bar = UixModSettingsTabs.Bar(File() with { HasChanges = hasChanges, ReadOnly = readOnly });
        Assert.Equal(enabled, bar.SaveEnabled);
        Assert.Equal(enabled, bar.RevertEnabled);
    }

    [Fact]
    public void Bar_StatusFromTheFile_ThenTheError_ThenNone()
    {
        UixSettingsActionBar status = UixModSettingsTabs.Bar(File() with
        {
            Status = "Saved.", StatusKind = UixSettingsStatusKind.Ok, Error = "ignored while there is a status",
        });
        UixSettingsActionBar error = UixModSettingsTabs.Bar(File() with { Error = FakeModSettingsSource.ServerSetting });
        UixSettingsActionBar none = UixModSettingsTabs.Bar(File());

        Assert.Equal(("Saved.", UixSettingsStatusKind.Ok), (status.Status, status.StatusKind));
        Assert.Equal((FakeModSettingsSource.ServerSetting, UixSettingsStatusKind.Error), (error.Status, error.StatusKind));
        Assert.Equal(((string?)null, UixSettingsStatusKind.Info), (none.Status, none.StatusKind));
    }

    [Theory]
    [InlineData(UixModSettingsApplies.NextWorldLoad, "Applies on the next world load")]
    [InlineData(UixModSettingsApplies.Live, "Applies at once")]
    public void Bar_AppliesText(UixModSettingsApplies applies, string expected)
    {
        UixSettingsActionBar bar = UixModSettingsTabs.Bar(File() with { Applies = applies });
        Assert.Equal(expected, bar.AppliesText);
        Assert.Equal(expected, bar.Line);
    }

    [Fact]
    public void Bar_LocalisedButtonTexts_AndCallbacks()
    {
        int saves = 0, reverts = 0;
        var texts = new UixModSettingsTexts { Save = "Speichern", Revert = "Verwerfen" };

        UixSettingsActionBar bar = UixModSettingsTabs.Bar(File() with { Status = "s" }, texts, () => saves++, () => reverts++);
        bar.OnSave!();
        bar.OnRevert!();

        Assert.Equal("Speichern", bar.SaveText);
        Assert.Equal("Verwerfen", bar.RevertText);
        Assert.Equal((1, 1), (saves, reverts));
        Assert.Equal("s · Applies on the next world load", bar.Line);
    }

    [Fact]
    public void Bar_NoFile_DisabledWithTheErrorStatus_NoAppliesText()
    {
        UixSettingsActionBar bar = UixModSettingsTabs.Bar(null);
        Assert.False(bar.SaveEnabled);
        Assert.False(bar.RevertEnabled);
        Assert.Equal(Texts.NoFile, bar.Status);
        Assert.Equal(UixSettingsStatusKind.Error, bar.StatusKind);
        Assert.Null(bar.AppliesText);
        Assert.Equal(Texts.NoFile, bar.Line);
    }

    // ---------- Round trips against the fake BetterMods source ----------

    private static FakeModSettingsSource.FileState FileState(string name = "mymod.json", bool readOnly = false, int comments = 0)
        => new() { Name = name, ReadOnly = readOnly, CommentsAtRisk = comments };

    /// <summary>A file like BetterMods' declared configs: one of every kind under two headings.</summary>
    private static FakeModSettingsSource.FileState EveryKind(bool readOnly = false, int comments = 0)
    {
        FakeModSettingsSource.FileState f = FileState(readOnly: readOnly, comments: comments);
        f.Items.Add(new FakeModSettingsSource.HeadingItem("General"));
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "switch", Path = "enabled", Title = "Enabled", Saved = true, Default = true });
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "slider", Path = "speed", Title = "Speed", Min = 0, Max = 2, Step = 0.1, Saved = 1.0 });
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "number", Path = "radius", Title = "Radius", Min = 1, Max = 64, Integer = true, Saved = 8.0, Default = 8.0 });
        f.Items.Add(new FakeModSettingsSource.HeadingItem("Advanced"));
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "text", Path = "name", Title = "Name", Saved = "Bob" });
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "dropdown", Path = "mode", Title = "Mode", Options = new[] { "low", "high" }, Saved = "high" });
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "list", Path = "ids", Title = "Ids", Saved = "[1, 2]" });
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "json", Path = "extra", Title = "Extra", Saved = "{}" });
        return f;
    }

    private static (FakeModSettingsSource Source, UixModSettingsActions Actions) Bound(params FakeModSettingsSource.FileState[] files)
    {
        var source = new FakeModSettingsSource();
        source.Add("mymod", "My Mod", files);
        var actions = new UixModSettingsActions
        {
            SetValue = (m, i, p, v) => source.SetValue(m, i, p, v),
            Reset = (m, i, p) => source.ResetToDefault(m, i, p),
            Save = (m, i) => source.Save(m, i, false),
            Revert = m => source.Revert(m),
        };
        return (source, actions);
    }

    private static UixSettingPage Build(FakeModSettingsSource source, UixModSettingsActions actions, int fileIndex = 0)
    {
        UixModSettingsTab tab = UixModSettingsTabs.ParseTabs(source.GetTabs()).Single(t => t.ModId == "mymod");
        return UixModSettingsTabs.Page(tab, fileIndex, UixModSettingsTabs.ParseFile(source.GetFile(tab.ModId, fileIndex)), Texts, actions);
    }

    private static UixSettingRow RowOf(UixSettingPage page, string path) => page.AllRows.Single(r => r.Id == "mod-mymod-0-" + path);

    [Fact]
    public void Fake_EveryKind_MapsToTheRightRows()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        UixSettingPage page = Build(source, actions);

        Assert.Equal(new[] { "General", "Advanced" }, page.Sections.Select(s => s.Title));
        Assert.Equal(
            new[] { UixSettingKind.Switch, UixSettingKind.Slider, UixSettingKind.Number, UixSettingKind.Text, UixSettingKind.Select,
                UixSettingKind.MultiLine, UixSettingKind.MultiLine },
            page.AllRows.Select(r => r.Kind));
        Assert.True(RowOf(page, "enabled").Bool!.Get());
        Assert.Equal(1.0, RowOf(page, "speed").Number!.Get());
        Assert.Equal(8.0, RowOf(page, "radius").Number!.Get());
        Assert.Equal(1, RowOf(page, "mode").Int!.Get());
        Assert.Equal("[1, 2]", RowOf(page, "ids").Text!.Get());
        Assert.False(page.ActionBar!.SaveEnabled);
    }

    [Fact]
    public void Fake_Edit_MarksTheRowChanged_EnablesTheBar_SaveWrites()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());
        long before = source.Revision;

        RowOf(Build(source, actions), "enabled").Bool!.Set(false);
        Assert.True(source.Revision > before);
        UixSettingPage page = Build(source, actions);

        UixSettingRow row = RowOf(page, "enabled");
        Assert.False(row.Bool!.Get());
        Assert.Equal("Enabled •", row.Label);
        Assert.NotNull(row.OnReset); // differs from its default
        Assert.True(page.ActionBar!.SaveEnabled);
        Assert.True(page.ActionBar.RevertEnabled);

        UixModSettingsSaveResult result = UixModSettingsTabs.ParseSaveResult(source.Save("mymod", 0, false));
        Assert.Equal(UixModSettingsSaveOutcome.Saved, UixModSettingsTabs.Outcome(result));
        page = Build(source, actions);
        Assert.Equal("Enabled", RowOf(page, "enabled").Label);
        Assert.False(RowOf(page, "enabled").Bool!.Get());
        Assert.False(page.ActionBar!.SaveEnabled);
    }

    [Fact]
    public void Fake_SaveWithoutChanges_FailedWithNoChangesStatus()
    {
        (FakeModSettingsSource source, _) = Bound(EveryKind());

        UixModSettingsSaveResult result = UixModSettingsTabs.ParseSaveResult(source.Save("mymod", 0, false));

        Assert.Equal(UixModSettingsSaveOutcome.Failed, UixModSettingsTabs.Outcome(result));
        Assert.Equal("No changes to save.", result.Status);
    }

    [Fact]
    public void Fake_CommentLoss_ConfirmRoundTrip()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind(comments: 3));
        RowOf(Build(source, actions), "name").Text!.Set("Alice");

        UixModSettingsSaveResult ask = UixModSettingsTabs.ParseSaveResult(source.Save("mymod", 0, allowCommentLoss: false));
        Assert.Equal(UixModSettingsSaveOutcome.Confirm, UixModSettingsTabs.Outcome(ask));
        Assert.Equal(FakeModSettingsSource.ConfirmQuestion(3), ask.Status);
        Assert.Equal(3, ask.CommentsLost);
        // Nothing was written: the edit is still pending.
        Assert.True(Build(source, actions).ActionBar!.SaveEnabled);

        UixModSettingsSaveResult saved = UixModSettingsTabs.ParseSaveResult(source.Save("mymod", 0, allowCommentLoss: true));
        Assert.Equal(UixModSettingsSaveOutcome.Saved, UixModSettingsTabs.Outcome(saved));
        Assert.Equal(new[] { false, true }, source.SaveCalls.Select(c => c.AllowCommentLoss));
        UixSettingPage page = Build(source, actions);
        Assert.Equal("Alice", RowOf(page, "name").Text!.Get());
        Assert.False(page.ActionBar!.SaveEnabled);
    }

    [Fact]
    public void Fake_SliderOutOfRange_ClampedByTheRow_SoBetterModsAcceptsIt()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        RowOf(Build(source, actions), "speed").Number!.Set(5);

        Assert.Equal(2.0, source.SetValueCalls.Single().Value);
        Assert.Equal(2.0, RowOf(Build(source, actions), "speed").Number!.Get());
        // The API itself rejects (and does not store) an out-of-range slider value.
        Assert.False(source.SetValue("mymod", 0, "speed", 5.0));
        Assert.Null(RowOf(Build(source, actions), "speed").Description);
    }

    [Fact]
    public void Fake_RejectedSwitchAndDropdown_NotStored_NoError()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        Assert.False(source.SetValue("mymod", 0, "enabled", "yes"));
        Assert.False(source.SetValue("mymod", 0, "mode", 7));
        UixSettingPage page = Build(source, actions);

        Assert.True(RowOf(page, "enabled").Bool!.Get());
        Assert.False(RowOf(page, "enabled").DescriptionIsError);
        Assert.Equal(1, RowOf(page, "mode").Int!.Get());
        Assert.False(page.ActionBar!.SaveEnabled);
    }

    [Fact]
    public void Fake_RejectedJson_StoredWithError_RowShowsIt()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        RowOf(Build(source, actions), "extra").Text!.Set("{ broken");
        UixSettingPage page = Build(source, actions);

        UixSettingRow row = RowOf(page, "extra");
        Assert.Equal("{ broken", row.Text!.Get());
        Assert.Equal(FakeModSettingsSource.InvalidJson, row.Description);
        Assert.True(row.DescriptionIsError);
        UixModSettingsSaveResult result = UixModSettingsTabs.ParseSaveResult(source.Save("mymod", 0, false));
        Assert.Equal(UixModSettingsSaveOutcome.Failed, UixModSettingsTabs.Outcome(result));
    }

    [Fact]
    public void Fake_RejectedList_NotAnArray_ErrorOnTheRow()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        RowOf(Build(source, actions), "ids").Text!.Set("{\"a\": 1}");

        Assert.True(RowOf(Build(source, actions), "ids").DescriptionIsError);
    }

    [Fact]
    public void Fake_Number_AcceptsAString_RejectsOutOfRangeWithAnError()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        Assert.True(source.SetValue("mymod", 0, "radius", "12"));
        Assert.Equal(12.0, RowOf(Build(source, actions), "radius").Number!.Get());

        Assert.False(source.SetValue("mymod", 0, "radius", "abc"));
        UixSettingRow row = RowOf(Build(source, actions), "radius");
        Assert.Equal(FakeModSettingsSource.InvalidNumber, row.Description);
        Assert.True(row.DescriptionIsError);
    }

    [Fact]
    public void Fake_Number_RowClampsToTheRange_SoNoErrorFromTheUi()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());

        RowOf(Build(source, actions), "radius").Number!.Set(1000.4);

        Assert.Equal(64.0, source.SetValueCalls.Single().Value);
        Assert.False(RowOf(Build(source, actions), "radius").DescriptionIsError);
    }

    [Fact]
    public void Fake_DropdownValueNotListed_ExtraLabelSelected_PickingAnOptionWorks()
    {
        FakeModSettingsSource.FileState f = FileState();
        f.Items.Add(new FakeModSettingsSource.Setting { Kind = "dropdown", Path = "mode", Title = "Mode", Options = new[] { "low", "high" }, Saved = "medium" });
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(f);

        UixSettingRow row = RowOf(Build(source, actions), "mode");
        Assert.Equal(new[] { "low", "high", "medium (not a listed choice)" }, row.Options);
        Assert.Equal(2, row.Int!.Get()); // the appended "(not a listed choice)" label is selected

        row.Int.Set(0);
        UixSettingRow after = RowOf(Build(source, actions), "mode");
        Assert.Equal(new[] { "low", "high" }, after.Options);
        Assert.Equal(0, after.Int!.Get());
    }

    [Fact]
    public void Fake_Reset_GoesBackToTheDefault()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind());
        RowOf(Build(source, actions), "radius").Number!.Set(20);
        UixSettingRow changed = RowOf(Build(source, actions), "radius");
        Assert.Equal("Reset to the default (8)", changed.ResetTooltip);

        changed.OnReset!();

        UixSettingRow row = RowOf(Build(source, actions), "radius");
        Assert.Equal(8.0, row.Number!.Get());
        Assert.Null(row.OnReset);
        Assert.Equal("Radius", row.Label);
    }

    [Fact]
    public void Fake_ReadOnlyFile_ServerSettingError_NothingEditable()
    {
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind(readOnly: true));

        UixSettingPage page = Build(source, actions);

        Assert.Contains(page.AllRows, r => r.Kind == UixSettingKind.Info && r.Label == "Server setting: edit it on the server" && r.DescriptionIsError);
        Assert.All(page.AllRows.Where(r => r.Kind != UixSettingKind.Info), r => Assert.False(r.IsEnabled!()));
        Assert.False(page.ActionBar!.SaveEnabled);
        Assert.Equal(("Server setting: edit it on the server", UixSettingsStatusKind.Error), (page.ActionBar.Status, page.ActionBar.StatusKind));
        Assert.False(source.SetValue("mymod", 0, "enabled", false));
    }

    [Fact]
    public void Fake_Revert_DropsEveryFilesPendingEdits()
    {
        FakeModSettingsSource.FileState a = EveryKind();
        FakeModSettingsSource.FileState b = FileState("client.json");
        b.Items.Add(new FakeModSettingsSource.Setting { Kind = "switch", Path = "hud", Title = "Hud", Saved = false });
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(a, b);
        source.SetValue("mymod", 0, "enabled", false);
        source.SetValue("mymod", 1, "hud", true);

        Build(source, actions).ActionBar!.OnRevert!();

        Assert.Equal(new[] { "mymod" }, source.RevertCalls);
        Assert.False(Build(source, actions, 0).ActionBar!.SaveEnabled);
        Assert.False(Build(source, actions, 1).ActionBar!.SaveEnabled);
    }

    [Fact]
    public void Fake_MultiFileMod_FileDropdownSwitchesTheFile()
    {
        FakeModSettingsSource.FileState b = FileState("client.json");
        b.Items.Add(new FakeModSettingsSource.Setting { Kind = "switch", Path = "hud", Title = "Hud", Saved = false });
        (FakeModSettingsSource source, UixModSettingsActions actions) = Bound(EveryKind(), b);
        int selected = 0;
        actions = actions with { SelectFile = (_, i) => selected = i };

        UixSettingPage first = Build(source, actions);
        first.Sections[0].Rows[0].Int!.Set(1);
        UixSettingPage second = Build(source, actions, selected);

        Assert.Equal(new[] { "mymod.json", "client.json" }, first.Sections[0].Rows[0].Options);
        Assert.Equal(1, second.Sections[0].Rows[0].Int!.Get());
        Assert.Contains(second.AllRows, r => r.Id == "mod-mymod-1-hud");
        Assert.Equal(new[] { ("mymod", 0), ("mymod", 1) }, source.FileReads);
    }

    [Fact]
    public void Fake_UnknownModOrFile_NullFile_NoFileNote()
    {
        (FakeModSettingsSource source, _) = Bound(EveryKind());

        Assert.Null(UixModSettingsTabs.ParseFile(source.GetFile("other", 0)));
        Assert.Null(UixModSettingsTabs.ParseFile(source.GetFile("mymod", 5)));
    }
}
