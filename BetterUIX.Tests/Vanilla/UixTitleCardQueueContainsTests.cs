using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixTitleCardQueue.Contains"/> (FEAT-0077, the intro's <see cref="UixCinematicSignals.WelcomeInProgress"/> input): true while a
/// card of the kind waits in the queue or is on screen in its fade in, hold or fade out; false in the gap, when idle and after <c>Clear</c>.
/// </summary>
public class UixTitleCardQueueContainsTests
{
    /// <summary>Binary-exact durations: fade in 0.5, hold 1, fade out 0.5, gap 0.25.</summary>
    private static readonly UixTitleCardTiming Exact = new()
    {
        FadeInSeconds = 0.5f, HoldSeconds = 1f, FadeOutSeconds = 0.5f, GapSeconds = 0.25f, RiseUnits = 8f,
    };

    private static readonly UixTitleCardKind[] Kinds = { UixTitleCardKind.Custom, UixTitleCardKind.Welcome, UixTitleCardKind.Storm };

    private static void AssertOnly(UixTitleCardQueue q, params UixTitleCardKind[] expected)
    {
        foreach (UixTitleCardKind kind in Kinds)
        {
            Assert.True(System.Array.IndexOf(expected, kind) >= 0 == q.Contains(kind), $"{kind} in phase {q.Phase}");
        }
    }

    [Fact]
    public void EmptyQueue_False()
    {
        var q = new UixTitleCardQueue(Exact);
        AssertOnly(q);
        Assert.False(q.Contains((UixTitleCardKind)99));
    }

    [Fact]
    public void Welcome_QueuedFadeInHoldFadeOut_True_GapIdle_False()
    {
        var q = new UixTitleCardQueue(Exact);
        Assert.True(q.Enqueue(new UixTitleCard("Welcome", null, UixTitleCardKind.Welcome)));
        AssertOnly(q, UixTitleCardKind.Welcome); // queued

        q.Advance(0f);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(0.5f);
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(1f);
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome); // unlike ShowsOrAwaits: not finished yet
        Assert.False(q.ShowsOrAwaits(UixTitleCardKind.Welcome));

        q.Advance(0.25f);
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(0.25f);
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        AssertOnly(q);

        q.Advance(0.25f);
        Assert.Equal(UixTitleCardPhase.Idle, q.Phase);
        AssertOnly(q);
    }

    [Fact]
    public void WaitingBehindAnotherKind_Counts_GapBeforeIt_StillTrue()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(new UixTitleCard("Storm approaching", null, UixTitleCardKind.Storm));
        q.Enqueue(new UixTitleCard("Welcome", null, UixTitleCardKind.Welcome));
        q.Advance(0f);
        Assert.Equal(UixTitleCardKind.Storm, q.Current!.Kind);
        AssertOnly(q, UixTitleCardKind.Storm, UixTitleCardKind.Welcome);

        q.Advance(1.5f); // storm fading out
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        AssertOnly(q, UixTitleCardKind.Storm, UixTitleCardKind.Welcome);

        q.Advance(0.5f); // gap after the storm card: the welcome card still waits
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(0.25f);
        Assert.Equal(UixTitleCardKind.Welcome, q.Current!.Kind);
        AssertOnly(q, UixTitleCardKind.Welcome);
    }

    [Fact]
    public void Clear_False()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(new UixTitleCard("Welcome", null, UixTitleCardKind.Welcome));
        q.Enqueue(new UixTitleCard("Hello", null, UixTitleCardKind.Custom));
        q.Advance(1.75f); // welcome fading out, hello waiting
        AssertOnly(q, UixTitleCardKind.Welcome, UixTitleCardKind.Custom);
        q.Clear();
        AssertOnly(q);
    }
}
