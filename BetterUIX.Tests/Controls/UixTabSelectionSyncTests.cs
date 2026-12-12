using BetterUIX.Controls.Controls;
using Xunit;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// <see cref="UixTabSelectionSync.Reconcile"/>: keeps a vanilla <c>GuiElementHorizontalTabs.activeElement</c> and the drawing
/// <c>UixTabs</c> strip on the same index (the vanilla side wins when both moved; a refused push is pulled back next step).
/// </summary>
public class UixTabSelectionSyncTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void NoChange_NothingMoves(int index)
    {
        Assert.Equal(new UixTabSyncStep(index, false, index), UixTabSelectionSync.Reconcile(index, index, index));
    }

    [Fact]
    public void OnlyActiveElementMoved_PushesToStrip()
    {
        Assert.Equal(new UixTabSyncStep(2, true, 2), UixTabSelectionSync.Reconcile(activeElement: 2, stripSelected: 1, synced: 1));
    }

    [Fact]
    public void OnlyStripMoved_PullsIntoActiveElement()
    {
        Assert.Equal(new UixTabSyncStep(2, false, 2), UixTabSelectionSync.Reconcile(activeElement: 1, stripSelected: 2, synced: 1));
    }

    [Fact]
    public void BothMoved_VanillaApiSideWins()
    {
        Assert.Equal(new UixTabSyncStep(2, true, 2), UixTabSelectionSync.Reconcile(activeElement: 2, stripSelected: 0, synced: 1));
    }

    [Fact]
    public void BothMovedToTheSameIndex_PushIsHarmless()
    {
        UixTabSyncStep step = UixTabSelectionSync.Reconcile(activeElement: 2, stripSelected: 2, synced: 1);
        Assert.Equal(2, step.ActiveElement);
        Assert.Equal(2, step.Synced);
    }

    /// <summary>A strip with three tabs refuses index 5: the step after the push pulls activeElement back to the shown tab.</summary>
    [Fact]
    public void RefusedPush_NextStepPullsBack()
    {
        int strip = 1;

        UixTabSyncStep first = UixTabSelectionSync.Reconcile(activeElement: 5, strip, synced: 1);
        Assert.Equal(new UixTabSyncStep(5, true, 5), first);
        // The strip refuses (out of range): it stays on 1.

        UixTabSyncStep second = UixTabSelectionSync.Reconcile(first.ActiveElement, strip, first.Synced);
        Assert.Equal(new UixTabSyncStep(1, false, 1), second);

        UixTabSyncStep third = UixTabSelectionSync.Reconcile(second.ActiveElement, strip, second.Synced);
        Assert.Equal(new UixTabSyncStep(1, false, 1), third);
    }

    [Fact]
    public void ActiveElementMinusOne_PushedThenPulledBackToStrip()
    {
        int strip = 0;

        UixTabSyncStep first = UixTabSelectionSync.Reconcile(activeElement: -1, strip, synced: 0);
        Assert.Equal(new UixTabSyncStep(-1, true, -1), first);
        // UixTabs.Select(-1) is a no-op: the strip stays on 0.

        UixTabSyncStep second = UixTabSelectionSync.Reconcile(first.ActiveElement, strip, first.Synced);
        Assert.Equal(new UixTabSyncStep(0, false, 0), second);
    }

    [Fact]
    public void SyncedMinusOne_BothSidesAgree_Stable()
    {
        Assert.Equal(new UixTabSyncStep(-1, false, -1), UixTabSelectionSync.Reconcile(-1, -1, -1));
    }

    /// <summary>
    /// Drives a model strip (accepts 0..count-1 except disabled tabs) through a sequence of API writes and user picks; after every
    /// settled step both sides agree on a tab the strip can show.
    /// </summary>
    [Fact]
    public void Sequence_ConvergesToAShownTab()
    {
        const int count = 4;
        const int disabled = 2;
        int strip = 0, active = 0, synced = 0;

        void Step()
        {
            UixTabSyncStep s = UixTabSelectionSync.Reconcile(active, strip, synced);
            if (s.PushToStrip && s.ActiveElement >= 0 && s.ActiveElement < count && s.ActiveElement != disabled)
            {
                strip = s.ActiveElement;
            }
            active = s.ActiveElement;
            synced = s.Synced;
        }

        void Settle()
        {
            Step();
            Step();
            Assert.Equal(strip, active);
            Assert.Equal(strip, synced);
            Assert.InRange(strip, 0, count - 1);
            Assert.NotEqual(disabled, strip);
        }

        active = 3; Settle(); Assert.Equal(3, strip);        // SetValue(3, false)
        strip = 1; Settle(); Assert.Equal(1, active);         // user picks tab 1
        active = disabled; Settle(); Assert.Equal(1, strip);  // write to a disabled tab: refused, pulled back
        active = 99; Settle(); Assert.Equal(1, strip);        // out of range: refused
        active = 0; strip = 3; Settle(); Assert.Equal(0, strip); // both moved: API wins
    }
}
