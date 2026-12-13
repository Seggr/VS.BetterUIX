using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>
/// <see cref="UixTitleCardQueue.ShowsOrAwaits"/> (FEAT-0077, the welcome letterbox input): true while a card of the kind is on screen in
/// its fade in or hold, or waits in the queue; false from its fade out on, in the gap, when idle and after <c>Clear</c>.
/// </summary>
public class UixTitleCardQueueShowsOrAwaitsTests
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
            Assert.True(System.Array.IndexOf(expected, kind) >= 0 == q.ShowsOrAwaits(kind), $"{kind} in phase {q.Phase}");
        }
    }

    [Fact]
    public void EmptyQueue_False()
    {
        var q = new UixTitleCardQueue(Exact);
        AssertOnly(q);
        Assert.False(q.ShowsOrAwaits((UixTitleCardKind)99));
    }

    [Fact]
    public void Welcome_ThroughEveryPhase()
    {
        var q = new UixTitleCardQueue(Exact);
        Assert.True(q.Enqueue(new UixTitleCard("Welcome", null, UixTitleCardKind.Welcome)));
        AssertOnly(q, UixTitleCardKind.Welcome); // waiting

        q.Advance(0f);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(0.5f);
        Assert.Equal(UixTitleCardPhase.Hold, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(1f);
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        AssertOnly(q); // the bars ease out as the card starts to fade out

        q.Advance(0.5f);
        Assert.Equal(UixTitleCardPhase.Gap, q.Phase);
        AssertOnly(q);

        q.Advance(0.25f);
        Assert.Equal(UixTitleCardPhase.Idle, q.Phase);
        AssertOnly(q);
    }

    [Fact]
    public void WaitingBehindAnotherKind_Counts()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(new UixTitleCard("Storm approaching", null, UixTitleCardKind.Storm));
        q.Enqueue(new UixTitleCard("Welcome", null, UixTitleCardKind.Welcome));
        q.Advance(0f);
        Assert.Equal(UixTitleCardKind.Storm, q.Current!.Kind);
        AssertOnly(q, UixTitleCardKind.Storm, UixTitleCardKind.Welcome);

        q.Advance(1.5f); // storm fading out, welcome still waiting
        Assert.Equal(UixTitleCardPhase.FadeOut, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);

        q.Advance(0.75f); // fade out + gap: the welcome card starts
        Assert.Equal(UixTitleCardKind.Welcome, q.Current!.Kind);
        Assert.Equal(UixTitleCardPhase.FadeIn, q.Phase);
        AssertOnly(q, UixTitleCardKind.Welcome);
    }

    [Fact]
    public void Clear_False()
    {
        var q = new UixTitleCardQueue(Exact);
        q.Enqueue(new UixTitleCard("Welcome", null, UixTitleCardKind.Welcome));
        q.Enqueue(new UixTitleCard("Hello", null, UixTitleCardKind.Custom));
        q.Advance(0.25f);
        AssertOnly(q, UixTitleCardKind.Welcome, UixTitleCardKind.Custom);
        q.Clear();
        AssertOnly(q);
    }
}
