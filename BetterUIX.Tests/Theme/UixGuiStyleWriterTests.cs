using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Xunit;

namespace BetterUIX.Tests.Theme;

/// <summary>
/// The yield-mode GuiStyle writer (<see cref="UixGuiStyleWriter"/>, feature GuiStyleBridge): writes the theme field by field while
/// a field is still BetterUIX's, yields a field another mod changed (neither overwritten nor restored), force overwrites, Check
/// detects without writing. It mutates the real GuiStyle statics and keeps a once-per-process vanilla snapshot in a private static,
/// so every test saves the statics and that snapshot, starts from a fresh snapshot and restores both afterwards.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixGuiStyleWriterTests : IDisposable
{
    /// <summary>The GuiStyle statics the writer manages (same set as <see cref="GuiStyleSnapshot"/>).</summary>
    private static readonly string[] FieldNames =
    {
        nameof(GuiStyle.StandardFontName), nameof(GuiStyle.DecorativeFontName), nameof(GuiStyle.DialogBGRadius),
        nameof(GuiStyle.ElementBGRadius), nameof(GuiStyle.DialogStrongBgColor), nameof(GuiStyle.DialogDefaultBgColor),
        nameof(GuiStyle.DialogLightBgColor), nameof(GuiStyle.DialogBorderColor), nameof(GuiStyle.DialogHighlightColor),
        nameof(GuiStyle.DialogDefaultTextColor), nameof(GuiStyle.TitleBarColor), nameof(GuiStyle.DialogSlotBackColor),
        nameof(GuiStyle.DialogSlotFrontColor), nameof(GuiStyle.ActiveSlotColor), nameof(GuiStyle.ButtonBackColor),
        nameof(GuiStyle.ButtonTextColor), nameof(GuiStyle.ActiveButtonTextColor), nameof(GuiStyle.DisabledTextColor),
        nameof(GuiStyle.SuccessTextColor), nameof(GuiStyle.SuccessTextColorHex), nameof(GuiStyle.ErrorTextColor),
        nameof(GuiStyle.ErrorTextColorHex), nameof(GuiStyle.WarningTextColor), nameof(GuiStyle.LinkTextColor),
    };

    private static readonly FieldInfo VanillaSnapshotField =
        typeof(UixGuiStyleWriter).GetField("vanilla", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("UixGuiStyleWriter.vanilla (the once-per-process snapshot) was not found.");

    private static readonly FieldInfo WrittenHistoryField =
        typeof(UixGuiStyleWriter).GetField("writtenInProcess", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("UixGuiStyleWriter.writtenInProcess (the process-wide write history) was not found.");

    private static readonly FieldInfo VanillaContentField =
        typeof(UixGuiStyleWriter).GetField("vanillaContent", BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException("UixGuiStyleWriter.vanillaContent (the vanilla content snapshot) was not found.");

    private static Dictionary<string, List<object?>> WrittenHistory => (Dictionary<string, List<object?>>)WrittenHistoryField.GetValue(null)!;

    private static readonly UixTheme Dark = UixDefaultTheme.Dark;

    private static readonly UixTheme Red = Dark with
    {
        Colors = Dark.Colors with { Border = new UixColor(1f, 0f, 0f, 1f), Primary = new UixColor(0.9f, 0.1f, 0.1f, 1f) },
    };

    private readonly GuiStyleSnapshot saved;
    private readonly object? savedVanillaSnapshot;
    private readonly object? savedVanillaContent;
    private readonly List<(double[] Instance, double[] Content)> savedArrayContents = new();
    private readonly Dictionary<string, List<object?>> savedHistory;
    private readonly Dictionary<string, object?> vanilla;

    public UixGuiStyleWriterTests()
    {
        saved = GuiStyleSnapshot.Capture();
        savedVanillaSnapshot = VanillaSnapshotField.GetValue(null);
        savedVanillaContent = VanillaContentField.GetValue(null);
        // Some tests write into GuiStyle arrays in place (like vanilla's list menu): keep every live and snapshotted array's content.
        IEnumerable<object?> instances = ReadAll().Values;
        if (savedVanillaSnapshot is Dictionary<string, object?> snapshot)
        {
            instances = instances.Concat(snapshot.Values);
        }
        foreach (double[] array in instances.OfType<double[]>().Distinct())
        {
            savedArrayContents.Add((array, (double[])array.Clone()));
        }
        savedHistory = WrittenHistory.ToDictionary(kv => kv.Key, kv => new List<object?>(kv.Value), StringComparer.Ordinal);
        VanillaSnapshotField.SetValue(null, null); // the first writer of this test captures the "vanilla" values
        WrittenHistory.Clear(); // the first writer clears it too; cleared here so no test depends on that
        vanilla = ReadAll();
    }

    public void Dispose()
    {
        foreach ((double[] instance, double[] content) in savedArrayContents)
        {
            Array.Copy(content, instance, content.Length);
        }
        saved.Restore();
        VanillaSnapshotField.SetValue(null, savedVanillaSnapshot);
        VanillaContentField.SetValue(null, savedVanillaContent);
        WrittenHistory.Clear();
        foreach (KeyValuePair<string, List<object?>> entry in savedHistory)
        {
            WrittenHistory[entry.Key] = entry.Value;
        }
    }

    private static object? Get(string name) => typeof(GuiStyle).GetField(name, BindingFlags.Public | BindingFlags.Static)!.GetValue(null);

    private static void Set(string name, object? value)
        => typeof(GuiStyle).GetField(name, BindingFlags.Public | BindingFlags.Static)!.SetValue(null, value);

    private static Dictionary<string, object?> ReadAll() => FieldNames.ToDictionary(n => n, Get);

    /// <summary>What the classic bridge writes for <paramref name="theme"/> (the writer must write the same values).</summary>
    private static Dictionary<string, object?> ExpectedValues(UixTheme theme)
    {
        GuiStyleSnapshot before = GuiStyleSnapshot.Capture();
        GuiStyleSnapshot snap = UixGuiStyleBridge.Apply(theme);
        Dictionary<string, object?> values = ReadAll();
        snap.Restore();
        before.Restore();
        return values;
    }

    private static void AssertSameValues(IReadOnlyDictionary<string, object?> expected, IEnumerable<string> names)
    {
        foreach (string name in names)
        {
            Assert.True(UixStaticValueOwnership.SameValue(expected[name], Get(name)), $"GuiStyle.{name} differs from the expected value");
        }
    }

    [Fact]
    public void FieldList_MatchesGuiStyleStatics()
    {
        foreach (string name in FieldNames)
        {
            Assert.NotNull(typeof(GuiStyle).GetField(name, BindingFlags.Public | BindingFlags.Static));
        }
    }

    [Fact]
    public void Apply_WritesEveryField_LikeTheBridge()
    {
        Dictionary<string, object?> expected = ExpectedValues(Dark);
        var writer = new UixGuiStyleWriter();

        IReadOnlyList<string> yielded = writer.Apply(Dark);

        Assert.Empty(yielded);
        Assert.Empty(writer.YieldedFields);
        AssertSameValues(expected, FieldNames);
        Assert.Equal("Alegreya Sans", GuiStyle.StandardFontName);
        Assert.Equal(Dark.Radii.Lg, GuiStyle.DialogBGRadius, 5);
        Assert.Equal(Dark.Colors.Border.ToDoubles(), GuiStyle.DialogBorderColor);
    }

    [Fact]
    public void Apply_Repeatedly_AndThemeSwitch_NeverYieldsOwnWrites()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        Assert.Empty(writer.Apply(Dark));
        Assert.Empty(writer.Apply(Red));
        Assert.Empty(writer.Check());
        Assert.Empty(writer.YieldedFields);
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
        Assert.Empty(writer.Apply(Dark));
        AssertSameValues(ExpectedValues(Dark), FieldNames);
    }

    [Fact]
    public void Apply_ForeignChangedField_Yields_NotOverwritten()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        double[] foreign = { 0.12, 0.34, 0.56, 1 };
        GuiStyle.DialogBorderColor = foreign;

        IReadOnlyList<string> yielded = writer.Apply(Red);

        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, yielded);
        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, writer.YieldedFields);
        Assert.Same(foreign, GuiStyle.DialogBorderColor);
        AssertSameValues(ExpectedValues(Red), FieldNames.Where(n => n != nameof(GuiStyle.DialogBorderColor)));
    }

    [Fact]
    public void Apply_ForeignChangeBeforeFirstApply_Yields()
    {
        var writer = new UixGuiStyleWriter(); // snapshot taken here
        GuiStyle.StandardFontName = "Foreign Font";
        GuiStyle.DialogBGRadius = 42.0;

        IReadOnlyList<string> yielded = writer.Apply(Dark);

        Assert.Equal(new[] { nameof(GuiStyle.StandardFontName), nameof(GuiStyle.DialogBGRadius) }, yielded);
        Assert.Equal("Foreign Font", GuiStyle.StandardFontName);
        Assert.Equal(42.0, GuiStyle.DialogBGRadius);
        Assert.Equal(Dark.Typography.DecorativeFontFamily, GuiStyle.DecorativeFontName);
    }

    [Fact]
    public void Apply_ContentEqualCopyOfOwnWrite_StillOurs()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        GuiStyle.DialogBorderColor = (double[])GuiStyle.DialogBorderColor.Clone();

        Assert.Empty(writer.Apply(Red));
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
    }

    [Fact]
    public void YieldedField_StaysYielded_ForTheWritersLifetime()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        GuiStyle.DialogBorderColor = new double[] { 0.5, 0.5, 0.5, 1 };
        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, writer.Apply(Dark));

        // The other mod puts back the vanilla value: the field is still left alone and not reported again.
        double[] vanillaBorder = (double[])vanilla[nameof(GuiStyle.DialogBorderColor)]!;
        GuiStyle.DialogBorderColor = vanillaBorder;
        Assert.Empty(writer.Apply(Red));
        Assert.Same(vanillaBorder, GuiStyle.DialogBorderColor);
        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, writer.YieldedFields);
    }

    [Fact]
    public void Apply_Force_OverwritesForeignField()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        GuiStyle.DialogBorderColor = new double[] { 0.5, 0.5, 0.5, 1 };
        GuiStyle.ErrorTextColorHex = "#123456";

        IReadOnlyList<string> yielded = writer.Apply(Red, force: true);

        Assert.Empty(yielded);
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
        AssertSameValues(ExpectedValues(Red), FieldNames);
    }

    [Fact]
    public void Apply_Force_OverwritesAlreadyYieldedField()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        GuiStyle.DialogBorderColor = new double[] { 0.5, 0.5, 0.5, 1 };
        writer.Apply(Dark); // yields
        writer.Apply(Red, force: true);
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
    }

    [Fact]
    public void Check_DetectsForeignChange_WithoutWriting()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        GuiStyle.LinkTextColor = new double[] { 0, 1, 0, 1 };
        Dictionary<string, object?> before = ReadAll();

        IReadOnlyList<string> yielded = writer.Check();

        Assert.Equal(new[] { nameof(GuiStyle.LinkTextColor) }, yielded);
        Assert.Equal(new[] { nameof(GuiStyle.LinkTextColor) }, writer.YieldedFields);
        foreach (string name in FieldNames)
        {
            object? now = Get(name);
            if (now is ValueType)
            {
                Assert.Equal(before[name], now);
            }
            else
            {
                Assert.Same(before[name], now); // nothing written (same instances)
            }
        }
        Assert.Empty(writer.Check()); // reported once
    }

    [Fact]
    public void Check_FreshWriter_NothingChanged_IsEmpty()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Check());
        Assert.Empty(writer.YieldedFields);
    }

    [Fact]
    public void Restore_PutsBackVanilla_LeavesForeignFields()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        double[] foreign = { 0.2, 0.2, 0.9, 1 };
        GuiStyle.DialogHighlightColor = foreign;

        writer.Restore();

        Assert.Same(foreign, GuiStyle.DialogHighlightColor);
        Assert.Equal(new[] { nameof(GuiStyle.DialogHighlightColor) }, writer.YieldedFields);
        foreach (string name in FieldNames.Where(n => n != nameof(GuiStyle.DialogHighlightColor)))
        {
            Assert.True(UixStaticValueOwnership.SameValue(vanilla[name], Get(name)), $"GuiStyle.{name} not restored");
        }
        // Reference types are the snapshot's own instances.
        Assert.Same(vanilla[nameof(GuiStyle.DialogBorderColor)], GuiStyle.DialogBorderColor);
        Assert.Same(vanilla[nameof(GuiStyle.StandardFontName)], GuiStyle.StandardFontName);
    }

    [Fact]
    public void Restore_ThenApplyAgain_StillOwnsRestoredFields()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        writer.Restore();
        Assert.Empty(writer.Apply(Red));
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
    }

    [Fact]
    public void ApplyNull_IsRestore()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        Assert.Empty(writer.Apply(null));
        foreach (string name in FieldNames)
        {
            Assert.True(UixStaticValueOwnership.SameValue(vanilla[name], Get(name)), $"GuiStyle.{name} not restored");
        }
    }

    [Fact]
    public void VanillaSnapshot_IsTakenOncePerProcess_ByTheFirstWriter()
    {
        var first = new UixGuiStyleWriter();
        GuiStyle.TitleBarColor = new double[] { 0.3, 0.3, 0.3, 0.3 }; // another mod, after the first writer

        var second = new UixGuiStyleWriter(); // must not re-snapshot (would adopt the foreign value as vanilla)
        Assert.Equal(new[] { nameof(GuiStyle.TitleBarColor) }, second.Check());
        Assert.Equal(new[] { nameof(GuiStyle.TitleBarColor) }, first.Check());

        // Each writer tracks its own yields and writes.
        Assert.Equal(new[] { nameof(GuiStyle.TitleBarColor) }, second.YieldedFields);
        Assert.Equal(new[] { nameof(GuiStyle.TitleBarColor) }, first.YieldedFields);
    }

    [Fact]
    public void SecondWriter_TreatsFirstWritersValues_AsOurs()
    {
        var first = new UixGuiStyleWriter();
        first.Apply(Dark);
        var second = new UixGuiStyleWriter();

        // The write history is process-wide (any writer): the first writer's values are BetterUIX's for the second one too.
        Assert.Empty(second.Check());
        Assert.Empty(second.Apply(Red));
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
    }

    /// <summary>A content-equal copy that is a different instance (what a mod restoring its own GuiStyle snapshot writes back).</summary>
    private static object? CopyOf(object? value) => value switch
    {
        double[] array => (double[])array.Clone(),
        string text => new string(text.AsSpan()),
        _ => value,
    };

    /// <summary>Writes content-equal copies of <paramref name="values"/> into GuiStyle (simulates ConfiGUI restoring its snapshot).</summary>
    private static void WriteCopies(IReadOnlyDictionary<string, object?> values)
    {
        foreach (string name in FieldNames)
        {
            Set(name, CopyOf(values[name]));
        }
    }

    [Fact]
    public void NextWriter_OwnsCopiesOfAnEarlierWritersValues_RestoredByAnotherMod()
    {
        var a = new UixGuiStyleWriter();
        Assert.Empty(a.Apply(Dark));
        Dictionary<string, object?> aValues = ReadAll();
        a.Restore();
        WriteCopies(aValues); // ConfiGUI puts back the snapshot it took while A's theme was live
        Assert.NotSame(aValues[nameof(GuiStyle.DialogBorderColor)], GuiStyle.DialogBorderColor);

        var b = new UixGuiStyleWriter();
        Assert.Empty(b.Check());
        Assert.Empty(b.Apply(Dark));
        Assert.Empty(b.YieldedFields);
        AssertSameValues(ExpectedValues(Dark), FieldNames);

        Assert.Empty(b.Apply(Red)); // still owned: the next theme is written
        Assert.Equal(new double[] { 1, 0, 0, 1 }, GuiStyle.DialogBorderColor);
    }

    [Fact]
    public void NextWriter_OwnsCopiesOfAnOlderPreset_AfterTheEarlierWriterSwitched()
    {
        var a = new UixGuiStyleWriter();
        Assert.Empty(a.Apply(Dark));
        Dictionary<string, object?> olderPreset = ReadAll();
        Assert.Empty(a.Apply(Red));
        a.Restore();
        WriteCopies(olderPreset); // the snapshot another mod restores holds the preset before the switch

        var b = new UixGuiStyleWriter();
        Assert.Empty(b.Check());
        Assert.Empty(b.Apply(Red));
        Assert.Empty(b.YieldedFields);
        AssertSameValues(ExpectedValues(Red), FieldNames);
    }

    [Fact]
    public void NextWriter_OwnsMixOfPresets_FieldByField()
    {
        var a = new UixGuiStyleWriter();
        a.Apply(Dark);
        Dictionary<string, object?> dark = ReadAll();
        a.Apply(Red);
        Dictionary<string, object?> red = ReadAll();
        a.Restore();
        WriteCopies(dark);
        GuiStyle.DialogBorderColor = (double[])CopyOf(red[nameof(GuiStyle.DialogBorderColor)])!;

        var b = new UixGuiStyleWriter();
        Assert.Empty(b.Check());
        Assert.Empty(b.Apply(Dark));
        AssertSameValues(ExpectedValues(Dark), FieldNames);
    }

    [Fact]
    public void NextWriter_StillYieldsAGenuinelyForeignValue()
    {
        var a = new UixGuiStyleWriter();
        a.Apply(Dark);
        Dictionary<string, object?> aValues = ReadAll();
        a.Apply(Red);
        a.Restore();
        WriteCopies(aValues);
        double[] foreign = { 0.12, 0.34, 0.56, 1 };
        GuiStyle.DialogBorderColor = foreign; // never written by BetterUIX, not vanilla

        var b = new UixGuiStyleWriter();
        IReadOnlyList<string> yielded = b.Apply(Red);

        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, yielded);
        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, b.YieldedFields);
        Assert.Same(foreign, GuiStyle.DialogBorderColor);
        AssertSameValues(ExpectedValues(Red), FieldNames.Where(n => n != nameof(GuiStyle.DialogBorderColor)));

        var c = new UixGuiStyleWriter(); // the history did not adopt the foreign value either
        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, c.Check());
    }

    [Fact]
    public void Restore_DoesNotAddToTheHistory()
    {
        var a = new UixGuiStyleWriter();
        a.Apply(Dark);
        a.Apply(Dark);
        a.Restore();
        Assert.Equal(FieldNames.Length, WrittenHistory.Count);
        foreach (KeyValuePair<string, List<object?>> entry in WrittenHistory)
        {
            Assert.Single(entry.Value); // only the Dark value (content-deduplicated), nothing from the restore
        }
    }

    [Fact]
    public void NullingVanilla_ResetsTheHistory_OnNextConstruction()
    {
        var a = new UixGuiStyleWriter();
        a.Apply(Dark);
        Dictionary<string, object?> aValues = ReadAll();
        a.Restore();
        Assert.NotEmpty(WrittenHistory);

        VanillaSnapshotField.SetValue(null, null);
        Assert.NotEmpty(WrittenHistory); // nulling alone does not clear it ...
        var b = new UixGuiStyleWriter(); // ... the next construction re-snapshots (real vanilla values here) and clears it
        Assert.Empty(WrittenHistory);

        WriteCopies(aValues); // A's values are no longer known as ours
        IReadOnlyList<string> yielded = b.Check();
        Assert.Contains(nameof(GuiStyle.StandardFontName), yielded);
        Assert.Contains(nameof(GuiStyle.DialogBorderColor), yielded);

        var c = new UixGuiStyleWriter(); // snapshot already set: no second reset, and still nothing remembered
        Assert.Empty(WrittenHistory);
        Assert.Contains(nameof(GuiStyle.DialogBorderColor), c.Check());
    }

    [Fact]
    public void ExistingSnapshot_NewWriter_KeepsTheHistory()
    {
        var a = new UixGuiStyleWriter();
        a.Apply(Dark);
        int fields = WrittenHistory.Count;
        _ = new UixGuiStyleWriter();
        Assert.NotEqual(0, fields);
        Assert.Equal(fields, WrittenHistory.Count);
    }

    // ---------- In-place writes (vanilla's GuiElementListMenu: GuiStyle.DialogHighlightColor[3] = 0.5) ----------

    [Fact]
    public void InPlaceListMenuAlpha_OnOurHighlight_StaysOurs()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        GuiStyle.DialogHighlightColor[3] = UixGuiStyleWriter.ListMenuHoverAlpha;

        Assert.Empty(writer.Check());
        Assert.Empty(writer.YieldedFields);
        Assert.Empty(writer.Apply(Red));
        AssertSameValues(ExpectedValues(Red), FieldNames);
    }

    [Fact]
    public void CopyTakenBeforeInPlaceAlpha_RestoredByAnotherMod_StaysOurs()
    {
        var a = new UixGuiStyleWriter();
        Assert.Empty(a.Apply(Dark));
        double[] copy = (double[])GuiStyle.DialogHighlightColor.Clone(); // ConfiGUI's snapshot
        GuiStyle.DialogHighlightColor[3] = UixGuiStyleWriter.ListMenuHoverAlpha; // vanilla writes into the live array
        GuiStyle.DialogHighlightColor = copy; // ConfiGUI restores its snapshot

        var b = new UixGuiStyleWriter();
        Assert.Empty(b.Check());
        Assert.Empty(b.Apply(Red));
        Assert.Empty(b.YieldedFields);
        AssertSameValues(ExpectedValues(Red), FieldNames);
    }

    [Fact]
    public void CopyTakenAfterInPlaceAlpha_RestoredByAnotherMod_StaysOurs()
    {
        var a = new UixGuiStyleWriter();
        Assert.Empty(a.Apply(Dark));
        GuiStyle.DialogHighlightColor[3] = UixGuiStyleWriter.ListMenuHoverAlpha;
        double[] copy = (double[])GuiStyle.DialogHighlightColor.Clone(); // snapshot holds the mutated alpha
        GuiStyle.DialogHighlightColor = copy;

        var b = new UixGuiStyleWriter();
        Assert.Empty(b.Check());
        Assert.Empty(b.Apply(Red));
        Assert.Empty(b.YieldedFields);
        AssertSameValues(ExpectedValues(Red), FieldNames);
    }

    [Fact]
    public void InPlaceAlphaOnVanillaInstance_ThenPreMutationCopyRestored_StaysOurs()
    {
        var a = new UixGuiStyleWriter();
        Assert.Empty(a.Apply(Dark));
        a.Restore();
        double[] vanillaInstance = GuiStyle.DialogHighlightColor;
        Assert.Same(vanilla[nameof(GuiStyle.DialogHighlightColor)], vanillaInstance);
        double[] preMutation = (double[])vanillaInstance.Clone();
        vanillaInstance[3] = UixGuiStyleWriter.ListMenuHoverAlpha; // vanilla writes into its own instance
        GuiStyle.DialogHighlightColor = preMutation; // another mod restores the copy it took before

        Assert.Empty(a.Check());
        var b = new UixGuiStyleWriter();
        Assert.Empty(b.Check());
        Assert.Empty(b.Apply(Red));
        Assert.Empty(b.YieldedFields);
        AssertSameValues(ExpectedValues(Red), FieldNames);
    }

    [Fact]
    public void InPlaceAlphaChange_OnOtherField_StillYields()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        double[] live = GuiStyle.DialogBorderColor;
        live[3] = UixGuiStyleWriter.ListMenuHoverAlpha; // only DialogHighlightColor has the list-menu exemption

        Assert.Equal(new[] { nameof(GuiStyle.DialogBorderColor) }, writer.Check());
        Assert.Empty(writer.Apply(Red));
        Assert.Same(live, GuiStyle.DialogBorderColor);
    }

    [Fact]
    public void Highlight_SameRgbOtherAlpha_StillYields()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        double[] live = GuiStyle.DialogHighlightColor;
        live[3] = 0.3;

        Assert.Equal(new[] { nameof(GuiStyle.DialogHighlightColor) }, writer.Check());
        Assert.Empty(writer.Apply(Red));
        Assert.Same(live, GuiStyle.DialogHighlightColor);
        Assert.Equal(0.3, GuiStyle.DialogHighlightColor[3]);
    }

    // ---------- RestoreOursToVanilla (session-end reset of fields still holding a value BetterUIX wrote) ----------

    /// <summary>The fields whose value in <paramref name="themeValues"/> differs from the vanilla snapshot, in field order.</summary>
    private string[] DifferingFromVanilla(IReadOnlyDictionary<string, object?> themeValues)
        => FieldNames.Where(n => !UixStaticValueOwnership.SameValue(themeValues[n], vanilla[n])).ToArray();

    /// <summary>Every field (except <paramref name="except"/>) holds the vanilla value; reference types the snapshot's own instance.</summary>
    private void AssertVanilla(params string[] except)
    {
        foreach (string name in FieldNames.Except(except))
        {
            object? now = Get(name);
            if (now is ValueType)
            {
                Assert.Equal(vanilla[name], now);
            }
            else
            {
                Assert.Same(vanilla[name], now);
            }
        }
    }

    [Fact]
    public void RestoreOursToVanilla_NoWriterConstructed_ReturnsEmpty_ChangesNothing()
    {
        Assert.Null(VanillaSnapshotField.GetValue(null));
        GuiStyleSnapshot themed = UixGuiStyleBridge.Apply(Dark); // non-vanilla values, written without any writer
        Dictionary<string, object?> before = ReadAll();

        Assert.Empty(UixGuiStyleWriter.RestoreOursToVanilla());

        foreach (string name in FieldNames)
        {
            object? now = Get(name);
            if (now is ValueType)
            {
                Assert.Equal(before[name], now);
            }
            else
            {
                Assert.Same(before[name], now);
            }
        }
        Assert.Null(VanillaSnapshotField.GetValue(null)); // no snapshot taken as a side effect
        Assert.Empty(WrittenHistory);
        themed.Restore();
    }

    [Fact]
    public void RestoreOursToVanilla_ConfiGuiRestoredCopiesOfOurTheme_ResetsEveryDifferingField()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        Dictionary<string, object?> aValues = ReadAll();
        writer.Restore();
        WriteCopies(aValues); // ConfiGUI restores the snapshot it took while our theme was live, after our Restore
        string[] expected = DifferingFromVanilla(aValues);
        Assert.NotEmpty(expected);
        Assert.Contains(nameof(GuiStyle.DialogBorderColor), expected);
        Assert.Contains(nameof(GuiStyle.StandardFontName), expected);

        IReadOnlyList<string> reset = UixGuiStyleWriter.RestoreOursToVanilla();

        Assert.Equal(expected, reset);
        AssertVanilla(FieldNames.Except(expected).ToArray()); // the reset fields hold the snapshot's own instances
        foreach (string name in FieldNames)
        {
            Assert.True(UixStaticValueOwnership.SameValue(vanilla[name], Get(name)), $"GuiStyle.{name} is not the vanilla value");
        }
    }

    [Fact]
    public void RestoreOursToVanilla_SecondCall_ReturnsEmpty()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        Dictionary<string, object?> aValues = ReadAll();
        writer.Restore();
        WriteCopies(aValues);
        Assert.NotEmpty(UixGuiStyleWriter.RestoreOursToVanilla());
        Dictionary<string, object?> afterFirst = ReadAll();

        Assert.Empty(UixGuiStyleWriter.RestoreOursToVanilla());

        foreach (string name in FieldNames.Where(n => afterFirst[n] is not ValueType))
        {
            Assert.Same(afterFirst[name], Get(name));
        }
    }

    [Fact]
    public void RestoreOursToVanilla_ForeignValue_NotReset_NotReturned_OthersStillReset()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        Dictionary<string, object?> aValues = ReadAll();
        writer.Restore();
        WriteCopies(aValues);
        double[] foreign = { 0.12, 0.34, 0.56, 1 };
        GuiStyle.DialogBorderColor = foreign; // never written by BetterUIX, not vanilla
        string foreignFont = "Foreign Font";
        GuiStyle.StandardFontName = foreignFont;

        IReadOnlyList<string> reset = UixGuiStyleWriter.RestoreOursToVanilla();

        string[] foreignFields = { nameof(GuiStyle.DialogBorderColor), nameof(GuiStyle.StandardFontName) };
        Assert.Equal(DifferingFromVanilla(aValues).Except(foreignFields), reset);
        Assert.Same(foreign, GuiStyle.DialogBorderColor);
        Assert.Equal(new[] { 0.12, 0.34, 0.56, 1 }, GuiStyle.DialogBorderColor);
        Assert.Same(foreignFont, GuiStyle.StandardFontName);
        foreach (string name in FieldNames.Except(foreignFields))
        {
            Assert.True(UixStaticValueOwnership.SameValue(vanilla[name], Get(name)), $"GuiStyle.{name} not reset");
        }
    }

    [Fact]
    public void RestoreOursToVanilla_FieldsAlreadyVanilla_InstanceOrContentCopy_NotReturned()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        writer.Restore(); // every field holds the vanilla instance again
        double[] vanillaCopy = (double[])((double[])vanilla[nameof(GuiStyle.TitleBarColor)]!).Clone();
        GuiStyle.TitleBarColor = vanillaCopy;
        string fontCopy = new((string)vanilla[nameof(GuiStyle.DecorativeFontName)]!);
        GuiStyle.DecorativeFontName = fontCopy;

        Assert.Empty(UixGuiStyleWriter.RestoreOursToVanilla());
        Assert.Same(vanillaCopy, GuiStyle.TitleBarColor); // left as is (already vanilla), not swapped for the snapshot instance
        Assert.Same(fontCopy, GuiStyle.DecorativeFontName);
        AssertVanilla(nameof(GuiStyle.TitleBarColor), nameof(GuiStyle.DecorativeFontName));
    }

    [Fact]
    public void RestoreOursToVanilla_MixOfOursAndVanilla_ReturnsOnlyOurs()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        Dictionary<string, object?> aValues = ReadAll();
        writer.Restore();
        WriteCopies(aValues);
        GuiStyle.DialogBorderColor = (double[])vanilla[nameof(GuiStyle.DialogBorderColor)]!; // vanilla instance
        GuiStyle.LinkTextColor = (double[])((double[])vanilla[nameof(GuiStyle.LinkTextColor)]!).Clone(); // vanilla content copy

        IReadOnlyList<string> reset = UixGuiStyleWriter.RestoreOursToVanilla();

        Assert.DoesNotContain(nameof(GuiStyle.DialogBorderColor), reset);
        Assert.DoesNotContain(nameof(GuiStyle.LinkTextColor), reset);
        Assert.Equal(DifferingFromVanilla(aValues).Except(new[] { nameof(GuiStyle.DialogBorderColor), nameof(GuiStyle.LinkTextColor) }),
            reset);
    }

    [Fact]
    public void RestoreOursToVanilla_OurHighlightWithListMenuAlpha_IsResetAndReturned()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        double[] ours = GuiStyle.DialogHighlightColor;
        Assert.False(UixStaticValueOwnership.SameValue(ours, vanilla[nameof(GuiStyle.DialogHighlightColor)]));
        Assert.NotEqual(UixGuiStyleWriter.ListMenuHoverAlpha, ours[3]); // the in-place write below really changes the content
        ours[3] = UixGuiStyleWriter.ListMenuHoverAlpha; // vanilla's GuiElementListMenu writes into the live array

        IReadOnlyList<string> reset = UixGuiStyleWriter.RestoreOursToVanilla();

        Assert.Contains(nameof(GuiStyle.DialogHighlightColor), reset);
        Assert.Same(vanilla[nameof(GuiStyle.DialogHighlightColor)], GuiStyle.DialogHighlightColor);
    }

    [Fact]
    public void RestoreOursToVanilla_VanillaHighlightWithListMenuAlpha_NotReturned()
    {
        var writer = new UixGuiStyleWriter();
        writer.Apply(Dark);
        writer.Restore();
        double[] vanillaInstance = GuiStyle.DialogHighlightColor;
        Assert.Same(vanilla[nameof(GuiStyle.DialogHighlightColor)], vanillaInstance);
        vanillaInstance[3] = UixGuiStyleWriter.ListMenuHoverAlpha; // vanilla writes into its own instance

        Assert.Empty(UixGuiStyleWriter.RestoreOursToVanilla());
        Assert.Same(vanillaInstance, GuiStyle.DialogHighlightColor);

        // A copy of vanilla's original content with the list-menu alpha (another mod snapshotted it after the in-place write).
        double[] mutatedCopy = (double[])vanillaInstance.Clone();
        GuiStyle.DialogHighlightColor = mutatedCopy;
        Assert.Empty(UixGuiStyleWriter.RestoreOursToVanilla());
        Assert.Same(mutatedCopy, GuiStyle.DialogHighlightColor);
    }

    [Fact]
    public void RestoreOursToVanilla_EarlierThemeValues_StillRecognisedAndReset()
    {
        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(Dark));
        Dictionary<string, object?> aValues = ReadAll();
        Assert.Empty(writer.Apply(Red)); // theme switch: Red is the last written value
        writer.Restore();
        WriteCopies(aValues); // the snapshot another mod restores holds the theme before the switch
        string[] expected = DifferingFromVanilla(aValues);
        Assert.Contains(nameof(GuiStyle.DialogBorderColor), expected);

        IReadOnlyList<string> reset = UixGuiStyleWriter.RestoreOursToVanilla();

        Assert.Equal(expected, reset);
        foreach (string name in FieldNames)
        {
            Assert.True(UixStaticValueOwnership.SameValue(vanilla[name], Get(name)), $"GuiStyle.{name} not reset");
        }
    }

    [Fact]
    public void RestoreOursToVanilla_ThemeValueEqualToVanilla_NeverReturned()
    {
        string vanillaFont = Assert.IsType<string>(vanilla[nameof(GuiStyle.StandardFontName)]);
        string vanillaDecorative = Assert.IsType<string>(vanilla[nameof(GuiStyle.DecorativeFontName)]);
        UixTheme sameFonts = Dark with
        {
            Typography = Dark.Typography with { FontFamily = new string(vanillaFont.AsSpan()), DecorativeFontFamily = new string(vanillaDecorative.AsSpan()) },
        };
        string[] vanillaValued = { nameof(GuiStyle.StandardFontName), nameof(GuiStyle.DecorativeFontName) };

        var writer = new UixGuiStyleWriter();
        Assert.Empty(writer.Apply(sameFonts));
        Dictionary<string, object?> values = ReadAll();
        Assert.NotSame(vanillaFont, GuiStyle.StandardFontName); // a content-equal copy we wrote

        // Live (no Restore): the vanilla-valued fields are not reported, the others are.
        IReadOnlyList<string> live = UixGuiStyleWriter.RestoreOursToVanilla();
        Assert.Equal(DifferingFromVanilla(values), live);
        Assert.All(vanillaValued, name => Assert.DoesNotContain(name, live));
        Assert.NotEmpty(live);

        // ConfiGUI case: copies of those values written back after our Restore.
        WriteCopies(values);
        IReadOnlyList<string> restored = UixGuiStyleWriter.RestoreOursToVanilla();
        Assert.All(vanillaValued, name => Assert.DoesNotContain(name, restored));
        Assert.Equal(DifferingFromVanilla(values), restored);
    }
}
