namespace BetterUIX.Search;

/// <summary>Where the handbook search is in its build-up.</summary>
public enum UixHandbookSearchPhase
{
    /// <summary>Nothing indexed yet.</summary>
    NotStarted = 0,

    /// <summary>Batches are being indexed; no milestone reached yet.</summary>
    Indexing,

    /// <summary>Every page's title is searchable (bodies may still be missing or arriving).</summary>
    TitlesReady,

    /// <summary>Titles and full text are searchable.</summary>
    FullTextReady,

    /// <summary>Indexing failed; the search is off for this session.</summary>
    Failed,
}

/// <summary>
/// Immutable snapshot of the handbook search state for the UI (poll <see cref="UixHandbookIndexer.Status"/> each frame).
/// </summary>
/// <param name="Phase">The phase reached.</param>
/// <param name="IndexedCount">Pages in the index (by key).</param>
/// <param name="PendingWork">Batches / commands queued and not yet processed.</param>
/// <param name="Error">The failure message when <paramref name="Phase"/> is <see cref="UixHandbookSearchPhase.Failed"/>.</param>
public sealed record UixHandbookSearchStatus(UixHandbookSearchPhase Phase, int IndexedCount, int PendingWork, string? Error = null)
{
    /// <summary>The initial state.</summary>
    public static UixHandbookSearchStatus NotStarted { get; } = new(UixHandbookSearchPhase.NotStarted, 0, 0);

    /// <summary>At least titles can be searched.</summary>
    public bool IsSearchable => Phase is UixHandbookSearchPhase.TitlesReady or UixHandbookSearchPhase.FullTextReady;

    /// <summary>Full text can be searched.</summary>
    public bool IsFullText => Phase == UixHandbookSearchPhase.FullTextReady;

    /// <summary>Nothing is queued and the phase is final (full text ready or failed).</summary>
    public bool IsSettled => PendingWork == 0 && Phase is UixHandbookSearchPhase.FullTextReady or UixHandbookSearchPhase.Failed;

    /// <summary>
    /// The phase after a batch was processed: <see cref="UixHandbookSearchPhase.NotStarted"/> becomes
    /// <see cref="UixHandbookSearchPhase.Indexing"/>; later phases never go back.
    /// </summary>
    public static UixHandbookSearchPhase AfterBatch(UixHandbookSearchPhase phase) =>
        phase == UixHandbookSearchPhase.NotStarted ? UixHandbookSearchPhase.Indexing : phase;

    /// <summary>
    /// The phase after a milestone: <see cref="UixHandbookSearchPhase.Failed"/> is sticky, otherwise the milestone applies
    /// (a re-index may go from full text back to titles).
    /// </summary>
    public static UixHandbookSearchPhase AfterMilestone(UixHandbookSearchPhase phase, UixHandbookSearchPhase milestone) =>
        phase == UixHandbookSearchPhase.Failed ? phase : milestone;
}
