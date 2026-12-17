using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// Page code to page object for the handbook search preview. Main thread only.
/// <list type="bullet">
/// <item>The game's pages: the custom pages (guides, tutorials, mod pages; known from <c>OnInitCustomPages</c>) and, once the game
/// finished loading, every page it loaded (<see cref="SetGamePage"/>; for a duplicate code the later page wins, like vanilla's
/// <c>pageNumberByPageCode</c>). These belong to the game's handbook, which draws them too: never disposed here.</item>
/// <item>Stacks known from their names before that (<see cref="SetStack"/>): listed with a lightweight <see cref="LuceneStackListItem"/>
/// and, when opened, given a vanilla <see cref="GuiHandbookItemStackPage"/> built on demand. Those pages are OWNED here. An owned
/// page that a game page replaces may still be drawn by the open list, so it is only queued (<see cref="PendingDisposals"/>) and
/// disposed by <see cref="FlushDisposals"/> once the dialog no longer shows it.</item>
/// </list>
/// </summary>
internal sealed class LuceneHandbookPages : IDisposable
{
    private readonly ICoreClientAPI capi;
    private readonly ILogger logger;
    private readonly Dictionary<string, GuiHandbookPage> pages = new(StringComparer.Ordinal);
    private readonly HashSet<GuiHandbookPage> owned = new();
    private readonly List<IFlatListItem> pendingDisposals = new();
    private readonly Dictionary<string, ItemStack> stacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LuceneStackListItem> rows = new(StringComparer.Ordinal);

    public LuceneHandbookPages(ICoreClientAPI capi, ILogger logger)
    {
        this.capi = capi;
        this.logger = logger;
    }

    /// <summary>The category codes of the custom pages, in page order (tabs; vanilla adds "stack").</summary>
    public IReadOnlyList<string?> CustomCategories { get; private set; } = Array.Empty<string?>();

    /// <summary>Owned pages / rows waiting for <see cref="FlushDisposals"/>.</summary>
    public int PendingDisposals => pendingDisposals.Count;

    /// <summary>Remembers the custom pages' categories (on every handbook build).</summary>
    public void SetCustomCategories(IReadOnlyList<string?> categories) => CustomCategories = categories;

    /// <summary>Registers a game page under its code (a later registration of the same code wins).</summary>
    public void SetGamePage(string code, GuiHandbookPage page)
    {
        if (pages.TryGetValue(code, out GuiHandbookPage? previous) && !ReferenceEquals(previous, page))
        {
            Retire(previous);
        }
        pages[code] = page;
    }

    /// <summary>Registers a stack (phase A) under its page code. A game page with that code keeps priority.</summary>
    public void SetStack(string code, ItemStack stack)
    {
        stacks[code] = stack;
    }

    /// <summary>Drops game pages not in <paramref name="keep"/> (after a full pass: pages that left the handbook).</summary>
    public void RetainGamePages(HashSet<string> keep)
    {
        List<string>? stale = null;
        foreach (KeyValuePair<string, GuiHandbookPage> pair in pages)
        {
            if (!keep.Contains(pair.Key))
            {
                (stale ??= new List<string>()).Add(pair.Key);
            }
        }
        if (stale is null)
        {
            return;
        }
        foreach (string code in stale)
        {
            if (pages.Remove(code, out GuiHandbookPage? page))
            {
                Retire(page);
            }
        }
    }

    /// <summary>An owned page leaves the registry: queued for disposal (it may still be on screen). Game pages are left alone.</summary>
    private void Retire(GuiHandbookPage page)
    {
        if (owned.Remove(page))
        {
            pendingDisposals.Add(page);
        }
    }

    /// <summary>
    /// Disposes the queued owned pages that <paramref name="inUse"/> (the dialog's shown list) does not contain; the others stay queued.
    /// Call after the list was rebuilt, or with an empty set when the dialog closed.
    /// </summary>
    public void FlushDisposals(ICollection<IFlatListItem> inUse)
    {
        if (pendingDisposals.Count == 0)
        {
            return;
        }
        for (int i = pendingDisposals.Count - 1; i >= 0; i--)
        {
            IFlatListItem item = pendingDisposals[i];
            if (inUse.Contains(item))
            {
                continue;
            }
            pendingDisposals.RemoveAt(i);
            try
            {
                item.Dispose();
            }
            catch (Exception ex)
            {
                logger.VerboseDebug("[BetterUIX] handbook search: disposing a retired page failed: {0}", ex.Message);
            }
        }
    }

    /// <summary>Whether a page can be opened for <paramref name="code"/> (a game page or a known stack).</summary>
    public bool Knows(string code) => pages.ContainsKey(code) || stacks.ContainsKey(code);

    /// <summary>
    /// The page for <paramref name="code"/>: the game's page, else a vanilla item page built now from the known stack (cached, owned).
    /// Null when unknown. Throws what the page constructor throws (the dialog contains it).
    /// </summary>
    public GuiHandbookPage? PageFor(string code)
    {
        if (pages.TryGetValue(code, out GuiHandbookPage? page))
        {
            return page;
        }
        if (!stacks.TryGetValue(code, out ItemStack? stack))
        {
            return null;
        }
        var built = new GuiHandbookItemStackPage(capi, stack) { Visible = true };
        pages[code] = built;
        owned.Add(built);
        return built;
    }

    /// <summary>
    /// The list row for <paramref name="code"/>: the game's page (it draws itself, like in vanilla's list), else a lightweight stack
    /// row (cached). Null when unknown.
    /// </summary>
    public IFlatListItem? RowFor(string code)
    {
        if (pages.TryGetValue(code, out GuiHandbookPage? page))
        {
            return page;
        }
        if (rows.TryGetValue(code, out LuceneStackListItem? row))
        {
            return row;
        }
        if (!stacks.TryGetValue(code, out ItemStack? stack))
        {
            return null;
        }
        row = new LuceneStackListItem(stack, logger);
        rows[code] = row;
        return row;
    }

    /// <summary>
    /// Drops the list textures this registry owns (theme change): our stack rows and our own item pages rebuild them on their next
    /// draw. The game's pages are not touched: its own handbook draws them too, and some page types do not survive a Dispose.
    /// </summary>
    public void DisposeTextures()
    {
        foreach (LuceneStackListItem row in rows.Values)
        {
            row.Dispose();
        }
        foreach (GuiHandbookPage page in owned)
        {
            page.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (LuceneStackListItem row in rows.Values)
        {
            row.Dispose();
        }
        rows.Clear();
        foreach (GuiHandbookPage page in owned)
        {
            page.Dispose();
        }
        owned.Clear();
        foreach (IFlatListItem item in pendingDisposals)
        {
            item.Dispose();
        }
        pendingDisposals.Clear();
        pages.Clear();
        stacks.Clear();
    }
}
