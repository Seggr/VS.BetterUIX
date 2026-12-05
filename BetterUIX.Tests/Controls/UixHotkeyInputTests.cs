using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Tests.Controls;

/// <summary>
/// State and capture routing of <see cref="UixHotkeyInput"/> (no rendering). Runs in the global-state collection because
/// <see cref="UixHotkeyInput.ActiveCapture"/> is static.
/// </summary>
[Collection(GlobalStateCollection.Name)]
public sealed class UixHotkeyInputTests : IDisposable
{
    private const int Ctrl = 3;
    private const int Escape = 50;
    private static readonly int Q = (int)GlKeys.Q;

    private readonly ICoreClientAPI capi = FakeClientApi.Create();
    private readonly List<UixHotkeyInput> created = new();
    private long now = 1000;

    public UixHotkeyInputTests()
    {
        UixHotkeyInput.ActiveCapture?.CancelCapture();
    }

    public void Dispose()
    {
        foreach (UixHotkeyInput input in created)
        {
            input.CancelCapture();
        }
        UixHotkeyInput.ActiveCapture?.CancelCapture();
    }

    private sealed class Log
    {
        public readonly List<string> Events = new();
        public readonly List<KeyCombination> Captured = new();
    }

    private UixHotkeyInput NewInput(Log log, string? value = "CTRL + Q", bool enabled = true)
    {
        var input = new UixHotkeyInput(capi, ElementBounds.Fixed(0, 0, 200, 32), value, c => log.Captured.Add(c), enabled)
        {
            Clock = () => now,
            OnCaptureStarted = () => log.Events.Add("started"),
            OnCaptureEnded = cancelled => log.Events.Add(cancelled ? "ended:cancelled" : "ended:ok"),
            SuppressHotkeys = suppress => log.Events.Add(suppress ? "suppress" : "restore"),
        };
        created.Add(input);
        return input;
    }

    private static KeyEvent Key(int code) => new() { KeyCode = code };

    private static MouseEvent Mouse(EnumMouseButton button) => new(0, 0, button, 0);

    // ---------- States ----------

    [Fact]
    public void New_IdleWithValue()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        Assert.Equal(UixHotkeyInputState.Idle, input.InputState);
        Assert.False(input.IsCapturing);
        Assert.Equal("CTRL + Q", input.Value);
        Assert.Equal("Press a key...", input.CapturePrompt);
        Assert.Equal("?", input.UnboundText);
        Assert.Null(UixHotkeyInput.ActiveCapture);
        Assert.Empty(log.Events);
    }

    [Fact]
    public void State_ConflictErrorCapturing_Precedence()
    {
        UixHotkeyInput input = NewInput(new Log());
        input.ConflictText = "Same key as Sneak";
        Assert.Equal(UixHotkeyInputState.Conflict, input.InputState);
        input.ErrorText = "Invalid";
        Assert.Equal(UixHotkeyInputState.Error, input.InputState);
        Assert.True(input.BeginCapture());
        Assert.Equal(UixHotkeyInputState.Capturing, input.InputState);
        input.CancelCapture();
        Assert.Equal(UixHotkeyInputState.Error, input.InputState);
        input.ErrorText = null;
        input.ConflictText = null;
        Assert.Equal(UixHotkeyInputState.Idle, input.InputState);
    }

    [Fact]
    public void Value_SetByHost()
    {
        UixHotkeyInput input = NewInput(new Log(), value: null);
        Assert.Null(input.Value);
        input.Value = "SHIFT";
        Assert.Equal("SHIFT", input.Value);
    }

    // ---------- Begin / cancel ----------

    [Fact]
    public void BeginCapture_SuppressesHotkeysAndBecomesActive()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        Assert.True(input.BeginCapture());
        Assert.True(input.IsCapturing);
        Assert.Same(input, UixHotkeyInput.ActiveCapture);
        Assert.Equal(new[] { "suppress", "started" }, log.Events);

        Assert.False(input.BeginCapture()); // already capturing
        Assert.Equal(2, log.Events.Count);
    }

    [Fact]
    public void BeginCapture_Disabled_Refused()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log, enabled: false);
        Assert.False(input.BeginCapture());
        Assert.Null(UixHotkeyInput.ActiveCapture);
        Assert.Empty(log.Events);
    }

    [Fact]
    public void BeginCapture_Hidden_Refused()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.Visible = false;
        Assert.False(input.BeginCapture());
        Assert.Empty(log.Events);
    }

    [Fact]
    public void CancelCapture_Idle_NoCallbacks()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.CancelCapture();
        Assert.Empty(log.Events);
    }

    [Fact]
    public void CancelCapture_RestoresHotkeys_NothingCaptured()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        input.RouteKeyDown(Key(Q));
        input.CancelCapture();
        Assert.False(input.IsCapturing);
        Assert.Null(UixHotkeyInput.ActiveCapture);
        Assert.Equal(new[] { "suppress", "started", "restore", "ended:cancelled" }, log.Events);
        Assert.Empty(log.Captured);
    }

    [Fact]
    public void SecondField_CancelsFirst()
    {
        var logA = new Log();
        var logB = new Log();
        UixHotkeyInput a = NewInput(logA);
        UixHotkeyInput b = NewInput(logB);
        a.BeginCapture();
        Assert.True(b.BeginCapture());
        Assert.False(a.IsCapturing);
        Assert.Same(b, UixHotkeyInput.ActiveCapture);
        Assert.Equal(new[] { "suppress", "started", "restore", "ended:cancelled" }, logA.Events);
        Assert.Equal(new[] { "suppress", "started" }, logB.Events);
    }

    [Fact]
    public void Hiding_CancelsCapture()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        input.Visible = false;
        Assert.False(input.IsCapturing);
        Assert.Null(UixHotkeyInput.ActiveCapture);
        Assert.Contains("ended:cancelled", log.Events);
    }

    // ---------- Routing ----------

    [Fact]
    public void Route_NotCapturing_NotConsumed()
    {
        UixHotkeyInput input = NewInput(new Log());
        KeyEvent down = Key(Q);
        Assert.False(input.RouteKeyDown(down));
        Assert.False(down.Handled);
        Assert.False(input.RouteKeyUp(Key(Q)));
        MouseEvent m = Mouse(EnumMouseButton.Left);
        Assert.False(input.RouteMouseDown(m));
        Assert.False(m.Handled);
        Assert.False(input.RouteMouseUp(Mouse(EnumMouseButton.Left)));
    }

    [Fact]
    public void CtrlQ_CapturedAfterReleaseDelay()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log, value: "?");
        input.BeginCapture();

        KeyEvent ctrl = Key(Ctrl);
        Assert.True(input.RouteKeyDown(ctrl));
        Assert.True(ctrl.Handled);
        Assert.True(input.RouteKeyDown(Key(Q)));
        KeyEvent up = Key(Q);
        Assert.True(input.RouteKeyUp(up));
        Assert.True(up.Handled);

        now += 150;
        input.PollCapture();
        Assert.True(input.IsCapturing);
        Assert.Empty(log.Captured);

        now += 1;
        input.PollCapture();
        Assert.False(input.IsCapturing);
        Assert.Null(UixHotkeyInput.ActiveCapture);
        KeyCombination captured = Assert.Single(log.Captured);
        Assert.Equal(Q, captured.KeyCode);
        Assert.True(captured.Ctrl);
        Assert.Equal(new[] { "suppress", "started", "restore", "ended:ok" }, log.Events);
        Assert.Equal("?", input.Value); // the host writes the new value
        Assert.Equal(UixHotkeyInputState.Idle, input.InputState);
    }

    [Fact]
    public void Escape_CancelsAndIsConsumed()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        KeyEvent esc = Key(Escape);
        Assert.True(input.RouteKeyDown(esc));
        Assert.True(esc.Handled);
        Assert.False(input.IsCapturing);
        Assert.Empty(log.Captured);
        Assert.Equal("ended:cancelled", log.Events[^1]);
    }

    [Fact]
    public void SwallowedKey_StillMarkedHandled()
    {
        UixHotkeyInput input = NewInput(new Log());
        input.BeginCapture();
        input.RouteKeyDown(Key(Q));
        KeyEvent other = Key((int)GlKeys.W);
        Assert.True(input.RouteKeyDown(other));
        Assert.True(other.Handled);
    }

    [Fact]
    public void KeyUp_NothingPressed_NotConsumed()
    {
        UixHotkeyInput input = NewInput(new Log());
        input.BeginCapture();
        KeyEvent up = Key(Q);
        Assert.False(input.RouteKeyUp(up));
        Assert.False(up.Handled);
        Assert.True(input.IsCapturing);
    }

    [Fact]
    public void DoubleTap_CompletesOnKeyUp()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        input.RouteKeyDown(Key(Q));
        input.RouteKeyDown(Key(Q));
        Assert.True(input.RouteKeyUp(Key(Q)));
        KeyCombination captured = Assert.Single(log.Captured);
        Assert.Equal(Q, captured.SecondKeyCode);
    }

    [Fact]
    public void MouseButton_Captured()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        MouseEvent down = Mouse(EnumMouseButton.Right);
        Assert.True(input.RouteMouseDown(down));
        Assert.True(down.Handled);
        Assert.True(input.RouteMouseUp(Mouse(EnumMouseButton.Right)));
        now += 200;
        input.PollCapture();
        Assert.Equal(240 + (int)EnumMouseButton.Right, Assert.Single(log.Captured).KeyCode);
    }

    [Fact]
    public void ModifierOnly_Captured()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        input.RouteKeyDown(Key(Ctrl));
        Assert.True(input.RouteKeyUp(Key(Ctrl)));
        now += 151;
        input.PollCapture();
        KeyCombination captured = Assert.Single(log.Captured);
        Assert.Equal(Ctrl, captured.KeyCode);
        Assert.False(captured.Ctrl);
    }

    [Fact]
    public void KeyPress_WhileCapturing_Handled()
    {
        UixHotkeyInput input = NewInput(new Log());
        input.BeginCapture();
        KeyEvent press = Key(Q);
        input.OnKeyPress(capi, press);
        Assert.True(press.Handled);
    }

    [Fact]
    public void SuppressHotkeys_AlwaysPaired()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        for (int i = 0; i < 3; i++)
        {
            input.BeginCapture();
            input.RouteKeyDown(Key(i == 1 ? Escape : Q));
            if (input.IsCapturing)
            {
                input.CancelCapture();
            }
        }
        int suppress = log.Events.FindAll(e => e == "suppress").Count;
        int restore = log.Events.FindAll(e => e == "restore").Count;
        Assert.Equal(3, suppress);
        Assert.Equal(3, restore);
    }

    [Fact]
    public void CapturedCallback_ReceivesClone()
    {
        var log = new Log();
        UixHotkeyInput input = NewInput(log);
        input.BeginCapture();
        input.RouteKeyDown(Key(Q));
        input.RouteKeyDown(Key(Q));
        input.RouteKeyUp(Key(Q));
        KeyCombination first = Assert.Single(log.Captured);
        first.KeyCode = 0;

        input.BeginCapture();
        input.RouteKeyDown(Key(Q));
        input.RouteKeyDown(Key(Q));
        input.RouteKeyUp(Key(Q));
        Assert.Equal(Q, log.Captured[1].KeyCode);
    }
}
