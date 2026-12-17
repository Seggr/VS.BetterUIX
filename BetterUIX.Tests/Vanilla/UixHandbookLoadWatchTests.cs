using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Tests.Theme;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// The handbook's page-load watch (<see cref="UixHandbookLoadWatch"/>): exactly one <see cref="UixHandbookLoadStep.Refresh"/> per
/// observed loading -> loaded transition, nothing for a watch that starts on loaded pages; plus the "Loading…" lang key.
/// </summary>
public class UixHandbookLoadWatchTests
{
    private static UixHandbookLoadStep[] Feed(UixHandbookLoadWatch w, params bool[] samples) => samples.Select(w.Observe).ToArray();

    [Fact]
    public void Fresh_NotPending()
    {
        var w = new UixHandbookLoadWatch();
        Assert.False(w.Pending);
    }

    [Fact]
    public void FirstSampleFalse_None()
    {
        var w = new UixHandbookLoadWatch();
        Assert.Equal(UixHandbookLoadStep.None, w.Observe(false));
        Assert.False(w.Pending);
    }

    [Fact]
    public void AlreadyLoaded_NeverRefreshes()
    {
        var w = new UixHandbookLoadWatch();
        Assert.All(Feed(w, false, false, false, false), s => Assert.Equal(UixHandbookLoadStep.None, s));
        Assert.False(w.Pending);
    }

    [Fact]
    public void LoadingThenLoaded_RefreshOnceOnTheTransition()
    {
        var w = new UixHandbookLoadWatch();
        Assert.Equal(new[] { UixHandbookLoadStep.None, UixHandbookLoadStep.None, UixHandbookLoadStep.Refresh }, Feed(w, true, true, false));
    }

    [Fact]
    public void FurtherFalseAfterRefresh_None()
    {
        var w = new UixHandbookLoadWatch();
        Feed(w, true, false);
        Assert.Equal(new[] { UixHandbookLoadStep.None, UixHandbookLoadStep.None }, Feed(w, false, false));
        Assert.False(w.Pending);
    }

    [Fact]
    public void FalseBeforeLoading_ThenLoadingThenLoaded_Refreshes()
    {
        var w = new UixHandbookLoadWatch();
        Assert.Equal(new[] { UixHandbookLoadStep.None, UixHandbookLoadStep.None, UixHandbookLoadStep.Refresh }, Feed(w, false, true, false));
    }

    [Fact]
    public void Reset_ForgetsTheLoad()
    {
        var w = new UixHandbookLoadWatch();
        w.Observe(true);
        Assert.True(w.Pending);
        w.Reset();
        Assert.False(w.Pending);
        Assert.Equal(UixHandbookLoadStep.None, w.Observe(false));
    }

    [Fact]
    public void Reset_OnFreshWatch_Harmless()
    {
        var w = new UixHandbookLoadWatch();
        w.Reset();
        w.Reset();
        Assert.False(w.Pending);
        Assert.Equal(UixHandbookLoadStep.None, w.Observe(false));
    }

    [Fact]
    public void ReArms_AfterALaterLoad()
    {
        var w = new UixHandbookLoadWatch();
        Assert.Equal(UixHandbookLoadStep.Refresh, Feed(w, true, false).Last());
        // The pages reload (hotkey change, .debug reloadhandbook): one more refresh.
        Assert.Equal(new[] { UixHandbookLoadStep.None, UixHandbookLoadStep.None, UixHandbookLoadStep.Refresh, UixHandbookLoadStep.None },
            Feed(w, false, true, false, false));
    }

    [Fact]
    public void ReArms_AfterReset()
    {
        var w = new UixHandbookLoadWatch();
        w.Observe(true);
        w.Reset();
        Assert.Equal(new[] { UixHandbookLoadStep.None, UixHandbookLoadStep.Refresh }, Feed(w, true, false));
    }

    [Fact]
    public void Pending_TracksTheSamples()
    {
        var w = new UixHandbookLoadWatch();
        var pending = new List<bool>();
        foreach (bool sample in new[] { false, true, true, false, false, true, false })
        {
            w.Observe(sample);
            pending.Add(w.Pending);
        }
        Assert.Equal(new[] { false, true, true, false, false, true, false }, pending);
    }

    [Fact]
    public void LongSequence_OneRefreshPerTransition()
    {
        var w = new UixHandbookLoadWatch();
        bool[] samples = { false, true, true, true, false, false, true, false, true, true, false, false };
        UixHandbookLoadStep[] steps = Feed(w, samples);
        int[] refreshAt = steps.Select((s, i) => (s, i)).Where(t => t.s == UixHandbookLoadStep.Refresh).Select(t => t.i).ToArray();
        Assert.Equal(new[] { 4, 7, 10 }, refreshAt);
    }

    [Fact]
    public void Steps_Values()
    {
        Assert.Equal(0, (int)UixHandbookLoadStep.None);
        Assert.Equal(new[] { UixHandbookLoadStep.None, UixHandbookLoadStep.Refresh }, System.Enum.GetValues<UixHandbookLoadStep>());
    }

    // ---------- lang ----------

    [Fact]
    public void LangFile_HasTheHandbookLoadingKey_WithTheFallback()
    {
        string path = Path.Combine(MainMenuPlaygroundJsSyncTests.FindRepoRoot(), "BetterUIX", "assets", "betteruix", "lang", "en.json");
        Assert.True(File.Exists(path), $"Missing en.json at '{path}'.");
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
        Assert.True(doc.RootElement.TryGetProperty("handbook-loading", out JsonElement value), "en.json has no handbook-loading.");
        // Same text as the English fallback in UixHandbookDialog.LoadingText (in-game assembly, not referenced by the tests).
        Assert.Equal("Loading…", value.GetString());
        // The neighbouring handbook keys the result count switches between.
        Assert.True(doc.RootElement.TryGetProperty("handbook-results", out _));
        Assert.True(doc.RootElement.TryGetProperty("handbook-result", out _));
    }
}
