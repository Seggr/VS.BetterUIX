using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Search;
using Xunit;

namespace BetterUIX.Tests.Search;

/// <summary>
/// <see cref="UixHandbookStatusLine"/>: the status line for every indexer phase x ingestion stage, with and without indexed pages.
/// Precedence: Failed, then the full-text stage, then "full text ready and done", then Loading (nothing indexed), then the title pass /
/// an indexer that has not reached a milestone, then the milestone reached.
/// </summary>
public sealed class UixHandbookStatusLineTests
{
    private const UixHandbookSearchPhase NotStarted = UixHandbookSearchPhase.NotStarted;
    private const UixHandbookSearchPhase Indexing = UixHandbookSearchPhase.Indexing;
    private const UixHandbookSearchPhase TitlesReady = UixHandbookSearchPhase.TitlesReady;
    private const UixHandbookSearchPhase FullTextReady = UixHandbookSearchPhase.FullTextReady;
    private const UixHandbookSearchPhase Failed = UixHandbookSearchPhase.Failed;

    private const UixHandbookIngestStage Idle = UixHandbookIngestStage.Idle;
    private const UixHandbookIngestStage Titles = UixHandbookIngestStage.Titles;
    private const UixHandbookIngestStage Waiting = UixHandbookIngestStage.WaitingForGame;
    private const UixHandbookIngestStage FullText = UixHandbookIngestStage.FullText;
    private const UixHandbookIngestStage Done = UixHandbookIngestStage.Done;

    private const UixHandbookStatusKind Loading = UixHandbookStatusKind.Loading;
    private const UixHandbookStatusKind Names = UixHandbookStatusKind.IndexingNames;
    private const UixHandbookStatusKind NamesReady = UixHandbookStatusKind.NamesReady;
    private const UixHandbookStatusKind IndexingFull = UixHandbookStatusKind.IndexingFullText;
    private const UixHandbookStatusKind Ready = UixHandbookStatusKind.FullTextReady;
    private const UixHandbookStatusKind Fail = UixHandbookStatusKind.Failed;

    private static UixHandbookStatusKind Kind(UixHandbookSearchPhase phase, int count, UixHandbookIngestStage stage) =>
        UixHandbookStatusLine.Kind(new UixHandbookSearchStatus(phase, count, 0, phase == Failed ? "boom" : null), stage);

    [Theory]
    // Pages in the index.
    [InlineData(NotStarted, 10, Idle, Names)]
    [InlineData(NotStarted, 10, Titles, Names)]
    [InlineData(NotStarted, 10, Waiting, Names)]
    [InlineData(NotStarted, 10, FullText, IndexingFull)]
    [InlineData(NotStarted, 10, Done, Names)]
    [InlineData(Indexing, 10, Idle, Names)]
    [InlineData(Indexing, 10, Titles, Names)]
    [InlineData(Indexing, 10, Waiting, Names)]
    [InlineData(Indexing, 10, FullText, IndexingFull)]
    [InlineData(Indexing, 10, Done, Names)]
    [InlineData(TitlesReady, 10, Idle, NamesReady)]
    [InlineData(TitlesReady, 10, Titles, Names)]
    [InlineData(TitlesReady, 10, Waiting, NamesReady)]
    [InlineData(TitlesReady, 10, FullText, IndexingFull)]
    [InlineData(TitlesReady, 10, Done, NamesReady)]
    [InlineData(FullTextReady, 10, Idle, Ready)]
    [InlineData(FullTextReady, 10, Titles, Names)] // a rebuild re-indexes the names: the old phase does not claim "ready"
    [InlineData(FullTextReady, 10, Waiting, Ready)]
    [InlineData(FullTextReady, 10, FullText, IndexingFull)]
    [InlineData(FullTextReady, 10, Done, Ready)]
    [InlineData(Failed, 10, Idle, Fail)]
    [InlineData(Failed, 10, Titles, Fail)]
    [InlineData(Failed, 10, Waiting, Fail)]
    [InlineData(Failed, 10, FullText, Fail)]
    [InlineData(Failed, 10, Done, Fail)]
    // Nothing indexed yet: Loading, except a full-text pass in progress, a finished empty full text, and Failed.
    [InlineData(NotStarted, 0, Idle, Loading)]
    [InlineData(NotStarted, 0, Titles, Loading)]
    [InlineData(NotStarted, 0, Waiting, Loading)]
    [InlineData(NotStarted, 0, FullText, IndexingFull)]
    [InlineData(NotStarted, 0, Done, Loading)]
    [InlineData(Indexing, 0, Idle, Loading)]
    [InlineData(Indexing, 0, Titles, Loading)]
    [InlineData(Indexing, 0, Waiting, Loading)]
    [InlineData(Indexing, 0, FullText, IndexingFull)]
    [InlineData(Indexing, 0, Done, Loading)]
    [InlineData(TitlesReady, 0, Idle, Loading)]
    [InlineData(TitlesReady, 0, Titles, Loading)]
    [InlineData(TitlesReady, 0, Waiting, Loading)]
    [InlineData(TitlesReady, 0, FullText, IndexingFull)]
    [InlineData(TitlesReady, 0, Done, Loading)]
    [InlineData(FullTextReady, 0, Idle, Loading)]
    [InlineData(FullTextReady, 0, Titles, Loading)]
    [InlineData(FullTextReady, 0, Waiting, Loading)]
    [InlineData(FullTextReady, 0, FullText, IndexingFull)]
    [InlineData(FullTextReady, 0, Done, Ready)]
    [InlineData(Failed, 0, Idle, Fail)]
    [InlineData(Failed, 0, Titles, Fail)]
    [InlineData(Failed, 0, Waiting, Fail)]
    [InlineData(Failed, 0, FullText, Fail)]
    [InlineData(Failed, 0, Done, Fail)]
    public void KindForEveryPhaseAndStage(UixHandbookSearchPhase phase, int count, UixHandbookIngestStage stage, UixHandbookStatusKind expected)
    {
        Assert.Equal(expected, Kind(phase, count, stage));
    }

    [Fact]
    public void TheMatrixCoversEveryPhaseAndStage()
    {
        // Guards the theory above against a new enum value slipping through.
        Assert.Equal(5, Enum.GetValues<UixHandbookSearchPhase>().Length);
        Assert.Equal(5, Enum.GetValues<UixHandbookIngestStage>().Length);
        Assert.Equal(6, Enum.GetValues<UixHandbookStatusKind>().Length);
    }

    [Fact]
    public void FailedWinsRegardlessOfCountPendingAndStage()
    {
        foreach (UixHandbookIngestStage stage in Enum.GetValues<UixHandbookIngestStage>())
        {
            var status = new UixHandbookSearchStatus(Failed, 1234, 7, "IOException: x");
            Assert.Equal(Fail, UixHandbookStatusLine.Kind(status, stage));
        }
    }

    [Fact]
    public void PendingWorkDoesNotChangeTheKind()
    {
        foreach (UixHandbookSearchPhase phase in Enum.GetValues<UixHandbookSearchPhase>())
        {
            foreach (UixHandbookIngestStage stage in Enum.GetValues<UixHandbookIngestStage>())
            {
                foreach (int count in new[] { 0, 1, 500 })
                {
                    Assert.Equal(
                        UixHandbookStatusLine.Kind(new UixHandbookSearchStatus(phase, count, 0), stage),
                        UixHandbookStatusLine.Kind(new UixHandbookSearchStatus(phase, count, 42), stage));
                }
            }
        }
    }

    [Fact]
    public void InitialStatusIsLoading()
    {
        Assert.Equal(Loading, UixHandbookStatusLine.Kind(UixHandbookSearchStatus.NotStarted, Idle));
        Assert.Equal(Loading, UixHandbookStatusLine.Kind(UixHandbookSearchStatus.NotStarted, Titles));
    }

    [Fact]
    public void NullStatusThrows() =>
        Assert.Throws<ArgumentNullException>(() => UixHandbookStatusLine.Kind(null!, Idle));

    public static IEnumerable<object[]> AllKinds() => Enum.GetValues<UixHandbookStatusKind>().Select(k => new object[] { k });

    [Theory]
    [MemberData(nameof(AllKinds))]
    public void ShowsCountExceptWhileLoading(UixHandbookStatusKind kind)
    {
        Assert.Equal(kind != Loading, UixHandbookStatusLine.ShowsCount(kind));
    }
}
