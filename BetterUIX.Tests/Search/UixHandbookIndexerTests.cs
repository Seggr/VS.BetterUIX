using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BetterUIX.Search;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>
/// <see cref="UixHandbookIndexer"/>: the single background writer. Phase transitions (milestones, Failed sticky), pending work,
/// completion, enqueue after complete / dispose, and the full title → body → stale-delete session. Waits poll with a deadline
/// (<see cref="HandbookCorpus.WaitUntil"/>) or await <see cref="UixHandbookIndexer.Completion"/> with a timeout; no fixed sleeps.
/// </summary>
public sealed class UixHandbookIndexerTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private static UixHandbookEntry Page(string key, string title, string body = "", int order = 0) =>
        new() { Key = key, Title = title, Body = body, Order = order, CategoryCode = "stack", Kind = UixHandbookKind.Stack };

    private static void WaitIdle(UixHandbookIndexer indexer) =>
        Assert.True(HandbookCorpus.WaitUntil(() => indexer.Status.PendingWork == 0, Timeout), "the indexer did not drain its queue in time");

    private static async Task CompleteAndWait(UixHandbookIndexer indexer)
    {
        indexer.Complete();
        Task finished = await Task.WhenAny(indexer.Completion, Task.Delay(Timeout));
        Assert.Same(indexer.Completion, finished);
        await indexer.Completion;
    }

    private static string[] SearchKeys(UixHandbookIndex index, string text) =>
        index.Search(new UixHandbookQuery { Text = text }).Hits.Select(h => h.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray();

    [Fact]
    public void StartsNotStarted()
    {
        using var indexer = new UixHandbookIndexer();
        UixHandbookSearchStatus status = indexer.Status;
        Assert.Equal(UixHandbookSearchPhase.NotStarted, status.Phase);
        Assert.Equal(0, status.IndexedCount);
        Assert.Equal(0, status.PendingWork);
        Assert.Null(status.Error);
        Assert.False(status.IsSearchable);
        Assert.False(status.IsSettled);
    }

    [Fact]
    public void ABatchMovesToIndexingAndMilestonesSetThePhase()
    {
        using var indexer = new UixHandbookIndexer();
        Assert.True(indexer.Enqueue(new[] { Page("a", "Iron ingot") }, generation: 1));
        WaitIdle(indexer);
        Assert.Equal(UixHandbookSearchPhase.Indexing, indexer.Status.Phase);

        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        WaitIdle(indexer);
        Assert.Equal(UixHandbookSearchPhase.TitlesReady, indexer.Status.Phase);
        Assert.True(indexer.Status.IsSearchable);
        Assert.False(indexer.Status.IsFullText);

        // A later batch keeps the reached phase.
        Assert.True(indexer.Enqueue(new[] { Page("b", "Copper ingot") }, generation: 1));
        WaitIdle(indexer);
        Assert.Equal(UixHandbookSearchPhase.TitlesReady, indexer.Status.Phase);

        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.FullTextReady));
        WaitIdle(indexer);
        Assert.Equal(UixHandbookSearchPhase.FullTextReady, indexer.Status.Phase);
        Assert.True(indexer.Status.IsSettled);

        // A re-index may go back to titles.
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        WaitIdle(indexer);
        Assert.Equal(UixHandbookSearchPhase.TitlesReady, indexer.Status.Phase);
        Assert.Equal(2, indexer.Status.IndexedCount);
    }

    [Fact]
    public async Task FailureIsStickyAndStopsFurtherWork()
    {
        using var indexer = new UixHandbookIndexer();
        Assert.True(indexer.Enqueue(new[] { Page("a", "Iron") }, generation: 1));
        // An empty key makes UixHandbookIndex.Upsert throw on the worker.
        Assert.True(indexer.Enqueue(new[] { new UixHandbookEntry { Key = "", Title = "broken" } }, generation: 1));
        Assert.True(HandbookCorpus.WaitUntil(() => indexer.Status.Phase == UixHandbookSearchPhase.Failed, Timeout), "never failed");

        UixHandbookSearchStatus failed = indexer.Status;
        Assert.NotNull(failed.Error);
        Assert.StartsWith("ArgumentException", failed.Error);
        Assert.False(failed.IsSearchable);

        Assert.False(indexer.EnqueueMilestone(UixHandbookSearchPhase.FullTextReady));
        Assert.False(indexer.Enqueue(new[] { Page("b", "Copper") }));
        Assert.False(indexer.EnqueueDeleteStale(2));
        Assert.False(indexer.EnqueueClear());

        await CompleteAndWait(indexer);
        Assert.Equal(UixHandbookSearchPhase.Failed, indexer.Status.Phase);
        Assert.Equal(0, indexer.Status.PendingWork);
        Assert.True(indexer.Status.IsSettled);
    }

    [Fact]
    public void FailedDropsWorkQueuedBeforeTheFailure()
    {
        using var indexer = new UixHandbookIndexer();
        // Queue everything at once: the milestone and the batch after the failing one are dropped, not processed.
        var batches = new List<UixHandbookEntry[]>
        {
            new[] { new UixHandbookEntry { Key = "", Title = "broken" } },
            new[] { Page("late", "Late page") },
        };
        Assert.True(indexer.Enqueue(batches[0]));
        indexer.Enqueue(batches[1]);
        indexer.EnqueueMilestone(UixHandbookSearchPhase.FullTextReady);
        WaitIdle(indexer);
        Assert.Equal(UixHandbookSearchPhase.Failed, indexer.Status.Phase);
        Assert.False(indexer.Index.TryGet("late", out _));
    }

    [Fact]
    public async Task CompletionCompletesAfterTheQueueDrains()
    {
        using var indexer = new UixHandbookIndexer();
        for (int i = 0; i < 20; i++)
        {
            Assert.True(indexer.Enqueue(Enumerable.Range(0, 50).Select(j => Page($"p{i}-{j}", $"Page {i} {j}"))));
        }
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        Assert.False(indexer.Completion.IsCompleted); // not before Complete()

        await CompleteAndWait(indexer);
        UixHandbookSearchStatus status = indexer.Status;
        Assert.Equal(0, status.PendingWork);
        Assert.Equal(1000, status.IndexedCount);
        Assert.Equal(UixHandbookSearchPhase.TitlesReady, status.Phase);
        Assert.Equal(1000, indexer.Index.Search(new UixHandbookQuery { Text = "page" }).TotalHits);

        indexer.Complete(); // idempotent
    }

    [Fact]
    public async Task EnqueueReturnsFalseAfterComplete()
    {
        using var indexer = new UixHandbookIndexer();
        indexer.Complete();
        Assert.False(indexer.Enqueue(new[] { Page("a", "Iron") }));
        Assert.False(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        Assert.False(indexer.EnqueueDeleteStale(1));
        Assert.False(indexer.EnqueueClear());
        await CompleteAndWait(indexer);
        Assert.Equal(0, indexer.Status.PendingWork);
        Assert.Equal(UixHandbookSearchPhase.NotStarted, indexer.Status.Phase);
    }

    [Fact]
    public async Task DisposeStopsCompletesAndDisposesTheOwnedIndex()
    {
        var indexer = new UixHandbookIndexer();
        Assert.True(indexer.Enqueue(new[] { Page("a", "Iron") }));
        indexer.Dispose();
        indexer.Dispose(); // idempotent

        Assert.False(indexer.Enqueue(new[] { Page("b", "Copper") }));
        Assert.False(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        indexer.Complete(); // no throw after dispose
        // Dispose only starts the cleanup: the owned index is disposed in the background (Disposed), not by the time Dispose returns.
        Task finished = await Task.WhenAny(indexer.Disposed, Task.Delay(Timeout));
        Assert.Same(indexer.Disposed, finished);
        Assert.True(indexer.Completion.IsCompleted, "Completion must be complete once Disposed is");

        Assert.Throws<ObjectDisposedException>(() => indexer.Index.Upsert(new[] { Page("c", "Tin") }));
        Assert.Equal(0, indexer.Status.IndexedCount);
        Assert.Empty(indexer.Index.Search(new UixHandbookQuery { Text = "iron" }).Hits);
    }

    [Fact]
    public async Task DisposeDoesNotWaitForABatchInFlight()
    {
        // The game's main thread calls Dispose (leaving the world): it must not block on the worker's current batch.
        List<UixHandbookEntry> pages = HandbookCorpus.Generate(20_000, seed: 31);
        var indexer = new UixHandbookIndexer();
        Assert.True(indexer.Enqueue(pages, generation: 1));
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        // The batch is in flight once its first entries are in (the entry map is updated per entry, Lucene behind it).
        Assert.True(HandbookCorpus.WaitUntil(() => indexer.Index.Count > 0, Timeout), "the worker never started the batch");

        var watch = System.Diagnostics.Stopwatch.StartNew();
        indexer.Dispose();
        TimeSpan disposeTook = watch.Elapsed;
        int countAtReturn = indexer.Index.Count;
        bool disposedAtReturn = indexer.Disposed.IsCompleted;

        // A blocking Dispose would have waited for the batch and cleared the index: entries still there and Disposed pending
        // mean it returned while the worker was busy.
        Assert.False(disposedAtReturn, $"Disposed completed before Dispose returned (count {countAtReturn} / {pages.Count})");
        Assert.InRange(countAtReturn, 1, pages.Count);
        Assert.True(disposeTook < TimeSpan.FromSeconds(2), $"Dispose took {disposeTook.TotalMilliseconds:F0} ms");
        Assert.False(indexer.Enqueue(new[] { Page("late", "Late") }), "queued work is dropped at once");

        Task finished = await Task.WhenAny(indexer.Disposed, Task.Delay(Timeout));
        Assert.Same(indexer.Disposed, finished);
        await indexer.Disposed;
        Assert.True(indexer.Completion.IsCompleted);
        Assert.Equal(0, indexer.Index.Count);
        Assert.Throws<ObjectDisposedException>(() => indexer.Index.Refresh());
        // The milestone queued behind the batch was dropped: the phase never reached TitlesReady.
        Assert.NotEqual(UixHandbookSearchPhase.TitlesReady, indexer.Status.Phase);
    }

    [Fact]
    public async Task DisposedCompletesForAnIdleIndexerAndDisposeIsIdempotent()
    {
        var indexer = new UixHandbookIndexer();
        indexer.Dispose();
        indexer.Dispose();
        Task finished = await Task.WhenAny(indexer.Disposed, Task.Delay(Timeout));
        Assert.Same(indexer.Disposed, finished);
        Assert.True(indexer.Completion.IsCompleted);
        Assert.Throws<ObjectDisposedException>(() => indexer.Index.Clear());
    }

    [Fact]
    public void StopTimeoutsAreBounded()
    {
        Assert.Equal(TimeSpan.FromSeconds(10), UixHandbookIndexer.WorkerStopTimeout);
        Assert.Equal(TimeSpan.FromSeconds(10), UixHandbookIndex.DisposeTimeout);
    }

    [Fact]
    public async Task DisposeLeavesAnIndexItDoesNotOwn()
    {
        using var index = new UixHandbookIndex();
        var indexer = new UixHandbookIndexer(index, ownsIndex: false);
        Assert.Same(index, indexer.Index);
        Assert.True(indexer.Enqueue(new[] { Page("a", "Iron") }));
        WaitIdle(indexer);
        indexer.Dispose();
        Assert.Same(indexer.Disposed, await Task.WhenAny(indexer.Disposed, Task.Delay(Timeout)));

        Assert.Equal(1, index.Count);
        index.Upsert(new[] { Page("b", "Copper") });
        Assert.Equal(new[] { "b" }, SearchKeys(index, "copper"));
    }

    [Fact]
    public void EnqueueCopiesTheBatch()
    {
        using var indexer = new UixHandbookIndexer();
        var batch = new List<UixHandbookEntry> { Page("a", "Iron"), Page("b", "Copper") };
        Assert.True(indexer.Enqueue(batch));
        batch.Clear();
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        WaitIdle(indexer);
        Assert.Equal(2, indexer.Index.Count);
    }

    [Fact]
    public async Task FullSessionTitlesThenBodiesThenStaleDelete()
    {
        List<UixHandbookEntry> pages = HandbookCorpus.Generate(600, seed: 42);
        using var indexer = new UixHandbookIndexer();

        // Phase 1: titles only (generation 1), in chunks.
        foreach (UixHandbookEntry[] chunk in pages.Select(p => p with { Body = "" }).Chunk(64))
        {
            Assert.True(indexer.Enqueue(chunk, generation: 1));
        }
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady));
        Assert.True(HandbookCorpus.WaitUntil(() => indexer.Status.Phase == UixHandbookSearchPhase.TitlesReady, Timeout));

        UixHandbookSearchStatus titles = indexer.Status;
        Assert.Equal(pages.Count, titles.IndexedCount);
        Assert.True(titles.IsSearchable);
        Assert.False(titles.IsFullText);
        UixHandbookEntry[] titleOnly = pages.Select(p => p with { Body = "" }).ToArray();
        foreach (string text in new[] { "smelted", "ingot", "ore" })
        {
            var query = new UixHandbookQuery { Text = text };
            HandbookCorpus.AssertSameResults(UixHandbookLinearSearch.Search(titleOnly, query), indexer.Index.Search(query), $"titles '{text}'");
        }
        int smeltedInTitles = indexer.Index.Search(new UixHandbookQuery { Text = "smelted" }).TotalHits;
        Assert.NotEmpty(SearchKeys(indexer.Index, "ingot"));

        // Phase 2: bodies (generation 2) for all but 25 pages (removed from the handbook meanwhile), then the stale delete.
        UixHandbookEntry[] kept = pages.Skip(25).ToArray();
        string[] removed = pages.Take(25).Select(p => p.Key).ToArray();
        foreach (UixHandbookEntry[] chunk in kept.Chunk(64))
        {
            Assert.True(indexer.Enqueue(chunk, generation: 2));
        }
        Assert.True(indexer.EnqueueDeleteStale(2));
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.FullTextReady));
        await CompleteAndWait(indexer);

        UixHandbookSearchStatus full = indexer.Status;
        Assert.Equal(UixHandbookSearchPhase.FullTextReady, full.Phase);
        Assert.Equal(kept.Length, full.IndexedCount);
        Assert.Equal(0, full.PendingWork);
        Assert.Null(full.Error);
        Assert.True(full.IsSettled);
        Assert.True(full.IsFullText);

        Assert.True(indexer.Index.Search(new UixHandbookQuery { Text = "smelted" }).TotalHits > smeltedInTitles, "bodies not searchable");

        foreach (string key in removed)
        {
            Assert.False(indexer.Index.TryGet(key, out _), key + " survived DeleteStale");
        }

        // The final index searches exactly like the linear reference over the kept pages.
        foreach (string text in new[] { "smelted", "ingot", "ore", "saw-blade", "(", " " })
        {
            foreach (bool duplicates in new[] { false, true })
            {
                var query = new UixHandbookQuery { Text = text, IncludeDuplicates = duplicates };
                HandbookCorpus.AssertSameResults(UixHandbookLinearSearch.Search(kept, query), indexer.Index.Search(query), $"session '{text}' dups={duplicates}");
            }
        }
    }

    [Fact]
    public async Task SearchesFromOtherThreadsWhileIndexingDoNotThrow()
    {
        List<UixHandbookEntry> pages = HandbookCorpus.Generate(1500, seed: 5);
        using var indexer = new UixHandbookIndexer();
        using var stop = new CancellationTokenSource();
        Task[] readers = Enumerable.Range(0, 3).Select(r => Task.Run(() =>
        {
            string[] texts = { "iron", "ore", "(", "saw-blade", "", "pickaxw" };
            int n = 0;
            while (!stop.IsCancellationRequested)
            {
                string text = texts[(n++ + r) % texts.Length];
                indexer.Index.Search(new UixHandbookQuery { Text = text }, max: 50);
                indexer.Index.Suggest(new UixHandbookQuery { Text = text });
                _ = indexer.Status;
            }
        })).ToArray();

        foreach (UixHandbookEntry[] chunk in pages.Chunk(100))
        {
            Assert.True(indexer.Enqueue(chunk, generation: 1));
        }
        Assert.True(indexer.EnqueueMilestone(UixHandbookSearchPhase.FullTextReady));
        await CompleteAndWait(indexer);
        stop.Cancel();
        Task all = Task.WhenAll(readers);
        Assert.Same(all, await Task.WhenAny(all, Task.Delay(Timeout)));
        await all; // rethrows a reader exception

        Assert.Equal(UixHandbookSearchPhase.FullTextReady, indexer.Status.Phase);
        HandbookCorpus.AssertSameResults(UixHandbookLinearSearch.Search(pages, new UixHandbookQuery { Text = "iron" }),
            indexer.Index.Search(new UixHandbookQuery { Text = "iron" }), "after concurrent indexing");
    }
}

/// <summary>The pure phase rules and status flags of <see cref="UixHandbookSearchStatus"/>.</summary>
public sealed class UixHandbookSearchStatusTests
{
    [Theory]
    [InlineData(UixHandbookSearchPhase.NotStarted, UixHandbookSearchPhase.Indexing)]
    [InlineData(UixHandbookSearchPhase.Indexing, UixHandbookSearchPhase.Indexing)]
    [InlineData(UixHandbookSearchPhase.TitlesReady, UixHandbookSearchPhase.TitlesReady)]
    [InlineData(UixHandbookSearchPhase.FullTextReady, UixHandbookSearchPhase.FullTextReady)]
    [InlineData(UixHandbookSearchPhase.Failed, UixHandbookSearchPhase.Failed)]
    public void AfterBatchOnlyLeavesNotStarted(UixHandbookSearchPhase phase, UixHandbookSearchPhase expected)
    {
        Assert.Equal(expected, UixHandbookSearchStatus.AfterBatch(phase));
    }

    [Theory]
    [InlineData(UixHandbookSearchPhase.NotStarted, UixHandbookSearchPhase.TitlesReady, UixHandbookSearchPhase.TitlesReady)]
    [InlineData(UixHandbookSearchPhase.Indexing, UixHandbookSearchPhase.FullTextReady, UixHandbookSearchPhase.FullTextReady)]
    [InlineData(UixHandbookSearchPhase.FullTextReady, UixHandbookSearchPhase.TitlesReady, UixHandbookSearchPhase.TitlesReady)]
    [InlineData(UixHandbookSearchPhase.Failed, UixHandbookSearchPhase.FullTextReady, UixHandbookSearchPhase.Failed)]
    [InlineData(UixHandbookSearchPhase.Failed, UixHandbookSearchPhase.TitlesReady, UixHandbookSearchPhase.Failed)]
    public void AfterMilestoneAppliesUnlessFailed(UixHandbookSearchPhase phase, UixHandbookSearchPhase milestone, UixHandbookSearchPhase expected)
    {
        Assert.Equal(expected, UixHandbookSearchStatus.AfterMilestone(phase, milestone));
    }

    [Theory]
    [InlineData(UixHandbookSearchPhase.NotStarted, 0, false, false, false)]
    [InlineData(UixHandbookSearchPhase.Indexing, 0, false, false, false)]
    [InlineData(UixHandbookSearchPhase.TitlesReady, 0, true, false, false)]
    [InlineData(UixHandbookSearchPhase.FullTextReady, 0, true, true, true)]
    [InlineData(UixHandbookSearchPhase.FullTextReady, 2, true, true, false)]
    [InlineData(UixHandbookSearchPhase.Failed, 0, false, false, true)]
    [InlineData(UixHandbookSearchPhase.Failed, 1, false, false, false)]
    public void Flags(UixHandbookSearchPhase phase, int pending, bool searchable, bool fullText, bool settled)
    {
        var status = new UixHandbookSearchStatus(phase, 10, pending);
        Assert.Equal(searchable, status.IsSearchable);
        Assert.Equal(fullText, status.IsFullText);
        Assert.Equal(settled, status.IsSettled);
    }

    [Fact]
    public void NotStartedIsTheEmptyInitialState()
    {
        Assert.Equal(new UixHandbookSearchStatus(UixHandbookSearchPhase.NotStarted, 0, 0), UixHandbookSearchStatus.NotStarted);
    }
}
