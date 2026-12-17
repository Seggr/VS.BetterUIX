using System;
using System.Collections.Generic;
using System.Diagnostics;
using BetterUIX.Search;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// Feeds the handbook search preview's index from the game's handbook, on the MAIN thread in per-frame chunks (an
/// <see cref="IRenderer"/> at <see cref="EnumRenderStage.Before"/>, which also runs while the handbook pauses a single player game),
/// each frame within <see cref="FrameBudgetMs"/>; the batches go to the indexer's background thread. Never touches game objects
/// off the main thread and never calls <c>GetDescription</c> / <c>GetHeldItemInfo</c> itself.
/// <list type="number">
/// <item>Build (<see cref="OnBuild"/>, from vanilla's <c>OnInitCustomPages</c>): the custom pages (guides, tutorials, mod pages)
/// are snapshot; a new title generation starts (<see cref="UixHandbookIngestPlan"/>).</item>
/// <item>Phase A (titles): the custom pages with their full text, then every stack of <c>handbookallstacks</c> by page code and
/// search-friendly name (like vanilla's item page title; the body is the name until phase B), with vanilla's handbook attributes.</item>
/// <item>Phase B (full text): once vanilla's own page load finished (<c>loadingPagesAsync</c> false on a frame after the build), every
/// loaded page (<c>GetPageText</c>: item, meal, pie, grouped and mod pages) in vanilla's order; then older generations are deleted.</item>
/// </list>
/// Registered for the session and idle (one field read per frame) once done; a rebuild restarts it.
/// </summary>
internal sealed class LuceneHandbookIngest : IRenderer
{
    public const string RendererName = "betteruix-handbook2-ingest";

    /// <summary>Main-thread time spent per frame at most (the loop checks after each page).</summary>
    public const double FrameBudgetMs = 3.0;

    /// <summary>Entries per indexer batch.</summary>
    public const int BatchSize = 500;

    private readonly ICoreClientAPI capi;
    private readonly ILogger logger;
    private readonly UixHandbookIndexer indexer;
    private readonly LuceneHandbookPages pages;
    private readonly UixHandbookIngestPlan plan = new();
    private readonly List<UixHandbookEntry> batch = new(BatchSize);
    private readonly long budgetTicks = (long)(FrameBudgetMs * Stopwatch.Frequency / 1000.0);

    private GuiHandbookPage[] customPages = Array.Empty<GuiHandbookPage>();
    private ItemStack[]? stacks;
    private int cursor;
    private long buildFrame;
    private long frame;

    private GuiHandbookPage[] fullPages = Array.Empty<GuiHandbookPage>();
    private HashSet<string>? fullSeen;
    private long buildStartedMs;
    private int pageFailures;

    public LuceneHandbookIngest(ICoreClientAPI capi, ILogger logger, UixHandbookIndexer indexer, LuceneHandbookPages pages)
    {
        this.capi = capi;
        this.logger = logger;
        this.indexer = indexer;
        this.pages = pages;
    }

    public double RenderOrder => 0;

    public int RenderRange => 0;

    /// <summary>The current stage (for the status line).</summary>
    public UixHandbookIngestStage Stage => plan.Stage;

    /// <summary>Pages done / total of the running full-text pass.</summary>
    public (int Done, int Total) FullTextProgress => plan.Stage == UixHandbookIngestStage.FullText ? (cursor, fullPages.Length) : (0, 0);

    /// <summary>Increments whenever the set of pages / rows changes in a way the open dialog should re-filter for.</summary>
    public int Revision { get; private set; }

    /// <summary>The game's handbook dialog (set once it exists; read for its load flag and page list).</summary>
    public GuiDialogHandbook? GameDialog { get; set; }

    /// <summary>
    /// The game (re)builds its handbook: <paramref name="custom"/> is the custom page list as <c>OnInitCustomPages</c> hands it over
    /// (copied here). Main thread (vanilla raises the event inside its LevelFinalize / hotkey / reload handlers).
    /// </summary>
    public void OnBuild(List<GuiHandbookPage> custom)
    {
        customPages = custom.ToArray();
        var categories = new List<string?>(customPages.Length);
        foreach (GuiHandbookPage page in customPages)
        {
            try
            {
                categories.Add(page?.CategoryCode);
            }
            catch (Exception ex)
            {
                LogPageFailure(page, ex);
            }
        }
        pages.SetCustomCategories(categories);
        plan.OnBuild();
        stacks = null;
        cursor = -customPages.Length; // negative cursor: custom pages first, then stacks from 0
        buildFrame = frame;
        buildStartedMs = capi.ElapsedMilliseconds;
        fullPages = Array.Empty<GuiHandbookPage>();
        fullSeen = null;
        batch.Clear();
        Revision++;
        logger.VerboseDebug("[BetterUIX] handbook search: build {0} started with {1} custom pages (title generation {2}).",
            plan.Builds, customPages.Length, plan.TitleGeneration);
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        frame++;
        UixHandbookIngestStage current = plan.Stage;
        if (current is UixHandbookIngestStage.Idle or UixHandbookIngestStage.Done)
        {
            return;
        }
        try
        {
            long deadline = Stopwatch.GetTimestamp() + budgetTicks;
            // The load flag is only meaningful on a frame after the build: vanilla sets it right after raising OnInitCustomPages.
            // Full text starts once the load was seen running for this build, or (a load never seen running: finished before our
            // first look, or a late flag on a rebuild) once titles are done and the game's list is plausibly complete.
            if (frame > buildFrame && GameDialog is { } dialog)
            {
                bool loading = LuceneHandbookVanilla.IsLoading(dialog);
                bool plausible = !loading && !plan.GameLoadingSeen && plan.Stage == UixHandbookIngestStage.WaitingForGame
                    && UixHandbookIngestPlan.IsPlausibleLoadedList(LuceneHandbookVanilla.PageCount(dialog), customPages.Length,
                        stacks?.Length ?? 0);
                if (plan.ObserveGame(loading, plausible))
                {
                    StartFullText(dialog);
                }
            }
            switch (plan.Stage)
            {
                case UixHandbookIngestStage.Titles:
                    StepTitles(deadline);
                    break;
                case UixHandbookIngestStage.FullText:
                    StepFullText(deadline);
                    break;
            }
        }
        catch (Exception ex)
        {
            // Settle: the search keeps what it has; a later rebuild starts over.
            logger.Error("[BetterUIX] handbook search: ingesting the handbook pages failed; the search keeps what it has: {0}", ex);
            batch.Clear();
            plan.Settle();
            Revision++;
        }
    }

    // ---------- phase A ----------

    private void StepTitles(long deadline)
    {
        long generation = plan.TitleGeneration;
        while (cursor < 0)
        {
            int index = customPages.Length + cursor;
            cursor++;
            if (FromGamePage(customPages[index], index) is { } entry)
            {
                Add(entry, generation);
            }
            if (Stopwatch.GetTimestamp() > deadline)
            {
                return;
            }
        }
        stacks ??= LuceneHandbookVanilla.AllStacks(capi);
        if (stacks is null)
        {
            // Vanilla builds handbookallstacks in its LevelFinalize: titles of the custom pages only until it exists.
            Flush(generation);
            return;
        }
        while (cursor < stacks.Length)
        {
            int index = cursor++;
            if (FromStack(stacks[index], customPages.Length + index) is { } entry)
            {
                Add(entry, generation);
            }
            if (Stopwatch.GetTimestamp() > deadline)
            {
                Flush(generation);
                return;
            }
        }
        Flush(generation);
        indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady);
        plan.TitlesDone();
        Revision++;
        logger.Notification("[BetterUIX] handbook search: {0} page names indexed in {1} ms (build {2}); full text follows when the game finished loading its pages.",
            customPages.Length + stacks.Length, capi.ElapsedMilliseconds - buildStartedMs, plan.Builds);
    }

    private UixHandbookEntry? FromStack(ItemStack? stack, int order)
    {
        if (stack?.Collectible is null)
        {
            return null;
        }
        try
        {
            string code = LuceneHandbookVanilla.PageCodeForStack(stack);
            string title = (stack.GetName() ?? "").ToSearchFriendly();
            pages.SetStack(code, stack);
            return new UixHandbookEntry
            {
                Key = code,
                Title = title,
                Body = title,
                Kind = UixHandbookKind.Stack,
                CategoryCode = UixHandbookTabs.Stack,
                Domain = stack.Collectible.Code?.Domain ?? "",
                CreativeTabs = LuceneHandbookVanilla.CreativeTabs(stack.Collectible),
                IsDuplicate = LuceneHandbookVanilla.IsDuplicate(stack),
                Order = order,
                SearchWeight = 1f + LuceneHandbookVanilla.SearchWeightOffset(stack),
            };
        }
        catch (Exception ex)
        {
            LogStackFailure(stack, ex);
            return null;
        }
    }

    // ---------- phase B ----------

    private void StartFullText(GuiDialogHandbook dialog)
    {
        Flush(plan.TitleGeneration);
        fullPages = LuceneHandbookVanilla.PagesSnapshot(dialog);
        fullSeen = new HashSet<string>(StringComparer.Ordinal);
        cursor = 0;
        logger.VerboseDebug("[BetterUIX] handbook search: the game finished loading {0} pages {1} ms after build {2}; indexing their full text.",
            fullPages.Length, capi.ElapsedMilliseconds - buildStartedMs, plan.Builds);
    }

    private void StepFullText(long deadline)
    {
        long generation = plan.FullTextGeneration;
        while (cursor < fullPages.Length)
        {
            int index = cursor++;
            GuiHandbookPage page = fullPages[index];
            if (FromGamePage(page, index) is { } entry)
            {
                fullSeen!.Add(entry.Key);
                Add(entry, generation);
            }
            if (Stopwatch.GetTimestamp() > deadline)
            {
                Flush(generation);
                return;
            }
        }
        Flush(generation);
        if (fullPages.Length == 0 || fullSeen!.Count == 0)
        {
            // Never delete on an empty snapshot: that would remove every title entry. Keep what the title pass indexed.
            logger.Warning("[BetterUIX] handbook search: the game's loaded page list was empty (build {0}); keeping the page names only.",
                plan.Builds);
            indexer.EnqueueMilestone(UixHandbookSearchPhase.TitlesReady);
            plan.FullTextDone();
            Revision++;
            fullPages = Array.Empty<GuiHandbookPage>();
            fullSeen = null;
            return;
        }
        indexer.EnqueueDeleteStale(generation);
        indexer.EnqueueMilestone(UixHandbookSearchPhase.FullTextReady);
        // Custom pages of this build stay registered even if the load dropped them (vanilla keeps them in its list).
        foreach (GuiHandbookPage custom in customPages)
        {
            try
            {
                if (custom?.PageCode is { } code)
                {
                    fullSeen!.Add(code);
                }
            }
            catch (Exception)
            {
            }
        }
        pages.RetainGamePages(fullSeen!);
        plan.FullTextDone();
        Revision++;
        logger.Notification("[BetterUIX] handbook search: full text of {0} pages indexed, {1} ms after build {2} started.",
            fullPages.Length, capi.ElapsedMilliseconds - buildStartedMs, plan.Builds);
        fullPages = Array.Empty<GuiHandbookPage>();
        fullSeen = null;
    }

    /// <summary>An entry from a game page (custom page or loaded page) and its registration; null when the page throws.</summary>
    private UixHandbookEntry? FromGamePage(GuiHandbookPage? page, int order)
    {
        if (page is null)
        {
            return null;
        }
        try
        {
            string code = page.PageCode;
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }
            PageText text = page.GetPageText();
            string? category = page.CategoryCode;
            ItemStack? stack = (page as GuiHandbookItemStackPage)?.Stack;
            pages.SetGamePage(code, page);
            return new UixHandbookEntry
            {
                Key = code,
                Title = text.Title ?? "",
                Body = text.Text ?? "",
                Kind = UixHandbookKinds.FromCategoryCode(category),
                CategoryCode = category,
                Domain = stack?.Collectible?.Code?.Domain ?? "",
                CreativeTabs = stack is null ? Array.Empty<string>() : LuceneHandbookVanilla.CreativeTabs(stack.Collectible),
                IsDuplicate = page.IsDuplicate,
                Order = order,
                SearchWeight = 1f + page.SearchWeightOffset,
                Visible = page.Visible,
            };
        }
        catch (Exception ex)
        {
            LogPageFailure(page, ex);
            return null;
        }
    }

    // ---------- batching ----------

    private void Add(UixHandbookEntry entry, long generation)
    {
        batch.Add(entry);
        if (batch.Count >= BatchSize)
        {
            Flush(generation);
        }
    }

    private void Flush(long generation)
    {
        if (batch.Count == 0)
        {
            return;
        }
        indexer.Enqueue(batch, generation);
        batch.Clear();
        Revision++;
    }

    private void LogPageFailure(GuiHandbookPage? page, Exception ex)
    {
        if (pageFailures++ == 0)
        {
            logger.Warning("[BetterUIX] handbook search: a handbook page ({0}) could not be read and is left out (further failures: VerboseDebug): {1}",
                page?.GetType().FullName ?? "null", ex);
        }
        else
        {
            logger.VerboseDebug("[BetterUIX] handbook search: page {0} left out: {1}", page?.GetType().FullName ?? "null", ex.Message);
        }
    }

    private void LogStackFailure(ItemStack stack, Exception ex)
    {
        if (pageFailures++ == 0)
        {
            logger.Warning("[BetterUIX] handbook search: the stack {0} could not be read and is left out (further failures: VerboseDebug): {1}",
                stack.Collectible?.Code, ex);
        }
        else
        {
            logger.VerboseDebug("[BetterUIX] handbook search: stack {0} left out: {1}", stack.Collectible?.Code, ex.Message);
        }
    }

    public void Dispose()
    {
    }
}
