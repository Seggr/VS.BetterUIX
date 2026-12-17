namespace BetterUIX.Controls.Vanilla;

/// <summary>What <see cref="UixHandbookLoadWatch.Observe"/> asks the caller to do.</summary>
public enum UixHandbookLoadStep
{
    /// <summary>Nothing changed that the open handbook has to show.</summary>
    None,

    /// <summary>The pages finished loading: re-run the list filter and rebuild what was composed from the empty page list.</summary>
    Refresh,
}

/// <summary>
/// Watches the survival handbook's background page load (vanilla <c>GuiDialogHandbook.loadingPagesAsync</c>: set by
/// <c>loadEntries</c>, cleared on a worker thread at the end of <c>LoadPages_Async</c>) while a converted handbook is open.
/// Vanilla's <c>FilterItems</c> shows nothing while loading and nothing re-runs it when the load completes, so a handbook opened
/// early stays empty until it is reopened. Feed the flag every frame; <see cref="UixHandbookLoadStep.Refresh"/> comes exactly
/// once per observed loading -> loaded transition. A watch that starts on an already loaded handbook never refreshes (the
/// compose / open path already filtered the loaded pages). Not thread-safe: observe from one thread (the main thread).
/// </summary>
public sealed class UixHandbookLoadWatch
{
    private bool sawLoading;

    /// <summary>Whether a load is in progress as far as this watch has seen (a <see cref="UixHandbookLoadStep.Refresh"/> is pending).</summary>
    public bool Pending => sawLoading;

    /// <summary>
    /// One sample of the loading flag: <see cref="UixHandbookLoadStep.Refresh"/> when <paramref name="loading"/> is false after
    /// at least one true sample since the last refresh / <see cref="Reset"/>, otherwise <see cref="UixHandbookLoadStep.None"/>
    /// (repeated true samples, repeated false samples, a first false sample). A later true sample (the pages reload, e.g. after a
    /// hotkey change or <c>.debug reloadhandbook</c>) arms the watch again.
    /// </summary>
    public UixHandbookLoadStep Observe(bool loading)
    {
        if (loading)
        {
            sawLoading = true;
            return UixHandbookLoadStep.None;
        }
        if (!sawLoading)
        {
            return UixHandbookLoadStep.None;
        }
        sawLoading = false;
        return UixHandbookLoadStep.Refresh;
    }

    /// <summary>Forgets what was seen (the handbook was closed / is watched anew).</summary>
    public void Reset() => sawLoading = false;
}
