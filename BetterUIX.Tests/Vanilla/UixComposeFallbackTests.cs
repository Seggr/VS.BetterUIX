using System;
using System.Collections.Generic;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

public class UixComposeFallbackTests
{
    [Fact]
    public void TryCompose_Success_ReturnsTrue_OnFailureNotCalled()
    {
        bool composed = false;
        int failures = 0;
        bool result = UixComposeFallback.TryCompose(() => composed = true, _ => failures++);
        Assert.True(result);
        Assert.True(composed);
        Assert.Equal(0, failures);
    }

    [Fact]
    public void TryCompose_Throw_ReturnsFalse_OnFailureGetsSameException()
    {
        var thrown = new InvalidOperationException("boom");
        var received = new List<Exception>();
        bool result = UixComposeFallback.TryCompose(() => throw thrown, received.Add);
        Assert.False(result);
        Assert.Single(received);
        Assert.Same(thrown, received[0]);
    }

    [Fact]
    public void TryCompose_ThrowAfterPartialBuild_FallsBack()
    {
        var built = new List<string>();
        Exception? received = null;
        bool result = UixComposeFallback.TryCompose(() =>
        {
            built.Add("shell");
            built.Add("tabs");
            throw new NullReferenceException("part missing");
        }, ex => received = ex);
        Assert.False(result);
        Assert.Equal(new[] { "shell", "tabs" }, built);
        Assert.IsType<NullReferenceException>(received);
    }

    [Fact]
    public void TryCompose_OnFailureThrows_StillFalse()
    {
        bool result = UixComposeFallback.TryCompose(() => throw new InvalidOperationException(),
            _ => throw new InvalidOperationException("logger broke"));
        Assert.False(result);
    }

    [Fact]
    public void TryCompose_NullOnFailure_Throw_ReturnsFalse()
        => Assert.False(UixComposeFallback.TryCompose(() => throw new InvalidOperationException(), null));

    [Fact]
    public void TryCompose_NullOnFailure_Success_ReturnsTrue()
        => Assert.True(UixComposeFallback.TryCompose(() => { }, null));

    [Fact]
    public void TryCompose_NullCompose_Throws()
        => Assert.Throws<ArgumentNullException>(() => UixComposeFallback.TryCompose(null!, _ => { }));

    // Stand-in for VanillaDialogPatchKit.Fail (BetterUIX mod project, not referenced by the tests): marks the instance
    // vanilla-only and logs an error once per kind, warnings after. Verifies TryCompose drives that contract correctly.
    private sealed class FakeState
    {
        public bool Failed;
    }

    private sealed class FakeKit
    {
        private readonly HashSet<object> logged = new();
        public readonly List<string> Log = new();

        public void Fail(FakeState state, object key, Exception ex)
        {
            state.Failed = true;
            Log.Add((logged.Add(key) ? "error:" : "warning:") + key + ":" + ex.Message);
        }
    }

    [Fact]
    public void TryCompose_WithKitFail_MarksInstanceVanilla_LogsErrorOncePerKind()
    {
        var kit = new FakeKit();
        var create1 = new FakeState();
        var create2 = new FakeState();
        var barber = new FakeState();
        var ok = new FakeState();

        Assert.False(UixComposeFallback.TryCompose(() => throw new InvalidOperationException("c1"), ex => kit.Fail(create1, "create", ex)));
        Assert.False(UixComposeFallback.TryCompose(() => throw new InvalidOperationException("c2"), ex => kit.Fail(create2, "create", ex)));
        Assert.False(UixComposeFallback.TryCompose(() => throw new InvalidOperationException("b1"), ex => kit.Fail(barber, "barber", ex)));
        Assert.True(UixComposeFallback.TryCompose(() => { }, ex => kit.Fail(ok, "create", ex)));

        Assert.True(create1.Failed);
        Assert.True(create2.Failed);
        Assert.True(barber.Failed);
        Assert.False(ok.Failed);
        Assert.Equal(new[] { "error:create:c1", "warning:create:c2", "error:barber:b1" }, kit.Log);
    }

    [Fact]
    public void TryCompose_KitFailThrowsAfterMarking_InstanceStillVanilla()
    {
        var state = new FakeState();
        bool result = UixComposeFallback.TryCompose(() => throw new InvalidOperationException(), _ =>
        {
            state.Failed = true;
            throw new ObjectDisposedException("logger");
        });
        Assert.False(result);
        Assert.True(state.Failed);
    }
}
