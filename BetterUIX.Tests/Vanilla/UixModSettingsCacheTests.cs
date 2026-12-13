using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// What the settings window reads from BetterMods' API per build (<see cref="UixModSettingsCache"/>): the tab list once per
/// <c>Revision</c>, one config file (the shown page's) only when the revision, the mod or the file index changed; every other mod page is
/// nav-only (<see cref="UixModSettingsTabs.NavPage"/>). Calls are counted through <see cref="FakeModSettingsSource"/>.
/// </summary>
public class UixModSettingsCacheTests
{
    private static FakeModSettingsSource Source(int mods = 3)
    {
        var source = new FakeModSettingsSource();
        for (int i = 0; i < mods; i++)
        {
            var file = new FakeModSettingsSource.FileState { Name = $"m{i}.json" };
            file.Items.Add(new FakeModSettingsSource.Setting { Kind = "switch", Path = "on", Title = "On", Saved = true });
            var second = new FakeModSettingsSource.FileState { Name = $"m{i}-client.json" };
            second.Items.Add(new FakeModSettingsSource.Setting { Kind = "switch", Path = "hud", Title = "Hud", Saved = false });
            source.Add("m" + i, "Mod " + i, file, second);
        }
        return source;
    }

    /// <summary>
    /// The window's page build (as <c>ModSettingsBridge.Pages(shownPageId)</c> does it): tabs through the cache, the shown mod page with its
    /// file, every other mod page nav-only.
    /// </summary>
    private static IReadOnlyList<UixSettingPage> BuildPages(UixModSettingsCache cache, IUixModSettingsSource source, string? shownPageId, int fileIndex = 0)
    {
        long revision = source.Revision;
        IReadOnlyList<UixModSettingsTab> tabs = cache.Tabs(revision, source.GetTabs);
        bool shownIsMod = UixModSettingsTabs.IsModPage(shownPageId, out string shownMod);
        var modPages = tabs.Select(tab =>
        {
            if (!shownIsMod || !string.Equals(tab.ModId, shownMod, StringComparison.OrdinalIgnoreCase))
            {
                return UixModSettingsTabs.NavPage(tab);
            }
            int index = UixModSettingsTabs.FileIndex(tab, fileIndex);
            return UixModSettingsTabs.Page(tab, index, cache.File(tab.ModId, index, revision, () => source.GetFile(tab.ModId, index)));
        }).ToArray();
        return UixModSettingsTabs.NavPages(Array.Empty<UixSettingPage>(), modPages, null, "Mods");
    }

    // ---------- NeedsTabs / NeedsFile ----------

    [Theory]
    [InlineData(null, 1L, true)]
    [InlineData(1L, 1L, false)]
    [InlineData(1L, 2L, true)]
    [InlineData(5L, 2L, true)]
    [InlineData(0L, 0L, false)]
    public void NeedsTabs(long? cached, long revision, bool expected)
    {
        Assert.Equal(expected, UixModSettingsCache.NeedsTabs(cached, revision));
    }

    [Fact]
    public void NeedsFile_NothingCached_True()
    {
        Assert.True(UixModSettingsCache.NeedsFile(null, "m", 0, 1));
    }

    [Theory]
    [InlineData("m", 0, 1L, false)]
    [InlineData("M", 0, 1L, false)] // mod ids are case-insensitive
    [InlineData("other", 0, 1L, true)]
    [InlineData("m", 1, 1L, true)]
    [InlineData("m", 0, 2L, true)]
    public void NeedsFile_ByModFileAndRevision(string modId, int file, long revision, bool expected)
    {
        Assert.Equal(expected, UixModSettingsCache.NeedsFile(("m", 0, 1L), modId, file, revision));
    }

    // ---------- Tabs ----------

    [Fact]
    public void Tabs_ReadOncePerRevision()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();

        IReadOnlyList<UixModSettingsTab> first = cache.Tabs(source.Revision, source.GetTabs);
        IReadOnlyList<UixModSettingsTab> second = cache.Tabs(source.Revision, source.GetTabs);

        Assert.Equal(1, source.GetTabsCalls);
        Assert.Same(first, second);
        Assert.Equal(new[] { "m0", "m1", "m2" }, first.Select(t => t.ModId));
    }

    [Fact]
    public void Tabs_NewRevision_ReadsAgain()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        cache.Tabs(source.Revision, source.GetTabs);

        source.Bump();
        cache.Tabs(source.Revision, source.GetTabs);
        cache.Tabs(source.Revision, source.GetTabs);

        Assert.Equal(2, source.GetTabsCalls);
    }

    [Fact]
    public void Tabs_ParsedLikeParseTabs()
    {
        var cache = new UixModSettingsCache();
        object payload = new object[]
        {
            new Dictionary<string, object> { ["modId"] = "a", ["files"] = new[] { "a.json" } },
            new Dictionary<string, object> { ["modId"] = "A", ["files"] = new[] { "dup.json" } },
            new Dictionary<string, object> { ["modId"] = "b", ["files"] = Array.Empty<string>() },
        };

        Assert.Equal(new[] { "a" }, cache.Tabs(1, () => payload).Select(t => t.ModId));
    }

    [Fact]
    public void Tabs_NullPayload_EmptyAndCached()
    {
        var cache = new UixModSettingsCache();
        int calls = 0;

        Assert.Empty(cache.Tabs(1, () => { calls++; return null; }));
        Assert.Empty(cache.Tabs(1, () => { calls++; return null; }));
        Assert.Equal(1, calls);
    }

    [Fact]
    public void Tabs_NullGetter_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixModSettingsCache().Tabs(1, null!));
    }

    // ---------- File ----------

    [Fact]
    public void File_SameKey_ReadOnce()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();

        UixModSettingsFile? a = cache.File("m1", 0, source.Revision, () => source.GetFile("m1", 0));
        UixModSettingsFile? b = cache.File("M1", 0, source.Revision, () => source.GetFile("m1", 0));

        Assert.Single(source.FileReads);
        Assert.Same(a, b);
        Assert.Equal("m1.json", a!.FileName);
    }

    [Fact]
    public void File_RevisionChange_Reloads()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        cache.File("m1", 0, source.Revision, () => source.GetFile("m1", 0));

        source.SetValue("m1", 0, "on", false); // an edit bumps the revision
        UixModSettingsFile? after = cache.File("m1", 0, source.Revision, () => source.GetFile("m1", 0));

        Assert.Equal(2, source.FileReads.Count);
        Assert.False(after!.Entries.Single().BoolValue);
        Assert.True(after.HasChanges);
    }

    [Fact]
    public void File_ModChange_Reloads()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        cache.File("m1", 0, source.Revision, () => source.GetFile("m1", 0));
        cache.File("m2", 0, source.Revision, () => source.GetFile("m2", 0));

        Assert.Equal(new[] { ("m1", 0), ("m2", 0) }, source.FileReads);
    }

    [Fact]
    public void File_FileIndexChange_Reloads_AndBackAgainReloads()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        cache.File("m1", 0, source.Revision, () => source.GetFile("m1", 0));
        cache.File("m1", 1, source.Revision, () => source.GetFile("m1", 1));
        cache.File("m1", 0, source.Revision, () => source.GetFile("m1", 0)); // one file is cached, not every file

        Assert.Equal(new[] { ("m1", 0), ("m1", 1), ("m1", 0) }, source.FileReads);
    }

    [Fact]
    public void File_NullResult_CachedToo()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();

        Assert.Null(cache.File("unknown", 0, source.Revision, () => source.GetFile("unknown", 0)));
        Assert.Null(cache.File("unknown", 0, source.Revision, () => source.GetFile("unknown", 0)));

        Assert.Single(source.FileReads);
    }

    [Fact]
    public void File_NullModId_KeyedAsEmpty()
    {
        var cache = new UixModSettingsCache();
        int calls = 0;
        object? Get() { calls++; return new Dictionary<string, object>(); }

        cache.File(null!, 0, 1, Get);
        cache.File("", 0, 1, Get);

        Assert.Equal(1, calls);
    }

    [Fact]
    public void File_NullGetter_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new UixModSettingsCache().File("m", 0, 1, null!));
    }

    // ---------- Clear ----------

    [Fact]
    public void Clear_ForgetsTabsAndFile()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        cache.Tabs(source.Revision, source.GetTabs);
        cache.File("m0", 0, source.Revision, () => source.GetFile("m0", 0));

        cache.Clear();
        cache.Tabs(source.Revision, source.GetTabs);
        cache.File("m0", 0, source.Revision, () => source.GetFile("m0", 0));

        Assert.Equal(2, source.GetTabsCalls);
        Assert.Equal(2, source.FileReads.Count);
    }

    // ---------- A window build ----------

    [Fact]
    public void Build_NonModPageShown_NoFileRead_EveryModPageNavOnly()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();

        IReadOnlyList<UixSettingPage> pages = BuildPages(cache, source, "graphics");

        Assert.Empty(source.FileReads);
        Assert.Equal(new[] { "mods-heading", "mod:m0", "mod:m1", "mod:m2" }, pages.Select(p => p.Id));
        Assert.All(pages, p => Assert.Empty(p.Sections));
    }

    [Fact]
    public void Build_ModPageShown_OnlyItsFileRead()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();

        IReadOnlyList<UixSettingPage> pages = BuildPages(cache, source, "mod:m1", fileIndex: 1);

        Assert.Equal(new[] { ("m1", 1) }, source.FileReads);
        Assert.NotEmpty(pages.Single(p => p.Id == "mod:m1").Sections);
        Assert.NotNull(pages.Single(p => p.Id == "mod:m1").ActionBar);
        Assert.All(pages.Where(p => p.Id is "mod:m0" or "mod:m2"), p =>
        {
            Assert.Empty(p.Sections);
            Assert.Null(p.ActionBar);
        });
    }

    [Fact]
    public void Build_RepeatedRebuildsAtTheSameRevision_NoNewReads()
    {
        // A search keystroke, a theme change: the window rebuilds without anything changing in BetterMods.
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();

        for (int i = 0; i < 10; i++)
        {
            BuildPages(cache, source, "mod:m2");
        }

        Assert.Equal(1, source.GetTabsCalls);
        Assert.Equal(new[] { ("m2", 0) }, source.FileReads);
    }

    [Fact]
    public void Build_EditBumpsRevision_TabsAndTheShownFileReadAgain_OthersStillNot()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        BuildPages(cache, source, "mod:m0");

        source.SetValue("m0", 0, "on", false);
        IReadOnlyList<UixSettingPage> pages = BuildPages(cache, source, "mod:m0");

        Assert.Equal(2, source.GetTabsCalls);
        Assert.Equal(new[] { ("m0", 0), ("m0", 0) }, source.FileReads);
        Assert.True(pages.Single(p => p.Id == "mod:m0").ActionBar!.SaveEnabled);
    }

    [Fact]
    public void Build_SwitchingThePage_ReadsTheNewModsFileOnly()
    {
        FakeModSettingsSource source = Source();
        var cache = new UixModSettingsCache();
        BuildPages(cache, source, "mod:m0");

        BuildPages(cache, source, "mod:m2");
        BuildPages(cache, source, "graphics");

        Assert.Equal(1, source.GetTabsCalls);
        Assert.Equal(new[] { ("m0", 0), ("m2", 0) }, source.FileReads);
    }
}
