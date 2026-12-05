using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;
using Xunit;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Tests.Controls;

public class UixHotkeyCaptureLogicTests
{
    private const int Shift = 1;
    private const int ShiftRight = 2;
    private const int Ctrl = 3;
    private const int CtrlRight = 4;
    private const int Alt = 5;
    private static readonly int Q = (int)GlKeys.Q;
    private static readonly int W = (int)GlKeys.W;

    private static UixHotkeyCaptureLogic Started()
    {
        var logic = new UixHotkeyCaptureLogic();
        Assert.True(logic.Begin());
        return logic;
    }

    // ---------- Constants ----------

    [Fact]
    public void Constants_MatchVanilla()
    {
        Assert.Equal(150L, UixHotkeyCaptureLogic.ReleaseDelayMs);
        Assert.Equal(50, UixHotkeyCaptureLogic.EscapeKeyCode);
        Assert.Equal((int)GlKeys.Escape, UixHotkeyCaptureLogic.EscapeKeyCode);
        Assert.Equal(240, UixHotkeyCaptureLogic.MouseStart);
        Assert.Equal(Shift, (int)GlKeys.ShiftLeft);
        Assert.Equal(ShiftRight, (int)GlKeys.ShiftRight);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    [InlineData(7, false)]
    [InlineData(50, false)]
    [InlineData(240, false)]
    public void IsShiftCtrlOrAlt(int keyCode, bool expected)
    {
        Assert.Equal(expected, UixHotkeyCaptureLogic.IsShiftCtrlOrAlt(keyCode));
    }

    // ---------- Begin / End / not capturing ----------

    [Fact]
    public void New_NotCapturing()
    {
        var logic = new UixHotkeyCaptureLogic();
        Assert.False(logic.IsCapturing);
        Assert.Null(logic.Capturing);
        Assert.Null(logic.Captured);
        Assert.False(logic.WasCancelled);
    }

    [Fact]
    public void EventsBeforeBegin_Ignored()
    {
        var logic = new UixHotkeyCaptureLogic();
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.KeyDown(Q));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.KeyUp(100));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.MouseDown(EnumMouseButton.Left));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.MouseUp(100));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.Poll(10_000));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.KeyDown(UixHotkeyCaptureLogic.EscapeKeyCode));
        Assert.False(logic.WasCancelled);
    }

    [Fact]
    public void Begin_StartsWithEmptyCombination()
    {
        UixHotkeyCaptureLogic logic = Started();
        Assert.True(logic.IsCapturing);
        Assert.NotNull(logic.Capturing);
        Assert.Equal(0, logic.Capturing!.KeyCode);
        Assert.False(logic.Capturing.Ctrl || logic.Capturing.Alt || logic.Capturing.Shift);
    }

    [Fact]
    public void Begin_Twice_Refused_StateKept()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        Assert.False(logic.Begin());
        Assert.True(logic.IsCapturing);
        Assert.Equal(Q, logic.Capturing!.KeyCode);
    }

    [Fact]
    public void End_MidCapture_NotCancelled()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        logic.End();
        Assert.False(logic.IsCapturing);
        Assert.False(logic.WasCancelled);
        Assert.Null(logic.Captured);
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.KeyDown(W));
    }

    [Fact]
    public void End_Cancelled_Flag()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.End(cancelled: true);
        Assert.True(logic.WasCancelled);
        Assert.False(logic.IsCapturing);
    }

    // ---------- Escape ----------

    [Fact]
    public void Escape_Cancels()
    {
        UixHotkeyCaptureLogic logic = Started();
        Assert.Equal(UixHotkeyCaptureStep.Cancelled, logic.KeyDown(UixHotkeyCaptureLogic.EscapeKeyCode));
        Assert.True(logic.WasCancelled);
        Assert.False(logic.IsCapturing);
        Assert.Null(logic.Captured);
    }

    [Fact]
    public void Escape_WhileReleasePending_Cancels()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        logic.KeyUp(1000);
        Assert.Equal(UixHotkeyCaptureStep.Cancelled, logic.KeyDown(UixHotkeyCaptureLogic.EscapeKeyCode));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.Poll(2000));
        Assert.Null(logic.Captured);
    }

    [Fact]
    public void Begin_AfterCancel_ResetsFlag()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(UixHotkeyCaptureLogic.EscapeKeyCode);
        Assert.True(logic.Begin());
        Assert.False(logic.WasCancelled);
    }

    // ---------- Key combinations ----------

    [Fact]
    public void CtrlQ_CompletesAfterReleaseDelay()
    {
        UixHotkeyCaptureLogic logic = Started();
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyDown(Ctrl));
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyDown(Q));
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyUp(1000));
        Assert.True(logic.IsCapturing);

        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.Poll(1100));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.Poll(1150)); // strictly more than 150 ms
        Assert.Equal(UixHotkeyCaptureStep.Completed, logic.Poll(1151));

        Assert.False(logic.IsCapturing);
        Assert.False(logic.WasCancelled);
        KeyCombination c = logic.Captured!;
        Assert.Equal(Q, c.KeyCode);
        Assert.True(c.Ctrl);
        Assert.False(c.Alt);
        Assert.False(c.Shift);
        Assert.Null(c.SecondKeyCode);

        // Completed only once.
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.Poll(5000));
    }

    [Fact]
    public void ModifierPressedAfterRelease_JoinsBeforeDelay()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        logic.KeyUp(1000);
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyDown(Alt));
        Assert.Equal(UixHotkeyCaptureStep.Completed, logic.Poll(1151));
        Assert.Equal(Q, logic.Captured!.KeyCode);
        Assert.True(logic.Captured.Alt);
    }

    [Fact]
    public void ShiftCtrlAltQ_AllFlags()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(ShiftRight);
        logic.KeyDown(CtrlRight);
        logic.KeyDown(6);
        logic.KeyDown(Q);
        logic.KeyUp(0);
        logic.Poll(151);
        KeyCombination c = logic.Captured!;
        Assert.Equal(Q, c.KeyCode);
        Assert.True(c.Shift && c.Ctrl && c.Alt);
    }

    [Fact]
    public void DoubleTap_SecondKey_CompletesAtOnce()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyDown(Q));
        Assert.Equal(Q, logic.Capturing!.SecondKeyCode);
        Assert.Equal(UixHotkeyCaptureStep.Completed, logic.KeyUp(1000));
        Assert.False(logic.IsCapturing);
        Assert.Equal(Q, logic.Captured!.KeyCode);
        Assert.Equal(Q, logic.Captured.SecondKeyCode);
    }

    [Fact]
    public void DifferentSecondKey_Swallowed()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyDown(W));
        Assert.Equal(Q, logic.Capturing!.KeyCode);
        Assert.Null(logic.Capturing.SecondKeyCode);
        logic.KeyUp(0);
        logic.Poll(200);
        Assert.Equal(Q, logic.Captured!.KeyCode);
        Assert.Null(logic.Captured.SecondKeyCode);
    }

    [Fact]
    public void KeyUp_NothingPressed_Ignored()
    {
        UixHotkeyCaptureLogic logic = Started();
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.KeyUp(0));
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.Poll(1000));
        Assert.True(logic.IsCapturing);
    }

    // ---------- Modifier-only combinations ----------

    [Fact]
    public void LoneShift_BecomesMainKey()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Shift);
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyUp(0));
        Assert.Equal(UixHotkeyCaptureStep.Completed, logic.Poll(151));
        KeyCombination c = logic.Captured!;
        Assert.Equal(Shift, c.KeyCode);
        Assert.False(c.Shift || c.Ctrl || c.Alt);
    }

    [Fact]
    public void ShiftWithCtrl_ShiftIsMainKey_CtrlFlag()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Ctrl);
        logic.KeyDown(Shift);
        KeyCombination c = logic.Capturing!;
        Assert.Equal(Shift, c.KeyCode);
        Assert.True(c.Ctrl);
        Assert.False(c.Shift);
        Assert.False(c.Alt);
    }

    [Fact]
    public void ShiftWithCtrlAndAlt_BothFlags()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Alt);
        logic.KeyDown(Ctrl);
        logic.KeyDown(Shift);
        KeyCombination c = logic.Capturing!;
        Assert.Equal(Shift, c.KeyCode);
        Assert.True(c.Ctrl);
        Assert.True(c.Alt);
        Assert.False(c.Shift);
    }

    [Fact]
    public void AltWithCtrl_AltIsMainKey()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Ctrl);
        logic.KeyDown(Alt);
        KeyCombination c = logic.Capturing!;
        Assert.Equal(Alt, c.KeyCode);
        Assert.True(c.Ctrl);
        Assert.False(c.Alt);
    }

    [Fact]
    public void LoneCtrl_NoFlags()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Ctrl);
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.KeyUp(0));
        logic.Poll(151);
        KeyCombination c = logic.Captured!;
        Assert.Equal(Ctrl, c.KeyCode);
        Assert.False(c.Ctrl || c.Alt || c.Shift);
    }

    [Fact]
    public void ModifierThenMainKey_ModifierBecomesFlag()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Shift);
        Assert.Equal(Shift, logic.Capturing!.KeyCode);
        logic.KeyDown(Q);
        Assert.Equal(Q, logic.Capturing.KeyCode);
        Assert.True(logic.Capturing.Shift);
    }

    // ---------- Mouse ----------

    [Fact]
    public void MouseLeft_MainKey240()
    {
        UixHotkeyCaptureLogic logic = Started();
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.MouseDown(EnumMouseButton.Left));
        Assert.Equal(240, logic.Capturing!.KeyCode);
        Assert.Equal(UixHotkeyCaptureStep.Handled, logic.MouseUp(500));
        Assert.Equal(UixHotkeyCaptureStep.Completed, logic.Poll(651));
        Assert.Equal(240, logic.Captured!.KeyCode);
    }

    [Fact]
    public void CtrlMouseRight()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Ctrl);
        logic.MouseDown(EnumMouseButton.Right);
        logic.MouseUp(0);
        logic.Poll(151);
        Assert.Equal(240 + (int)EnumMouseButton.Right, logic.Captured!.KeyCode);
        Assert.True(logic.Captured.Ctrl);
    }

    [Fact]
    public void MouseDoubleClick_SecondKey()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.MouseDown(EnumMouseButton.Middle);
        logic.MouseDown(EnumMouseButton.Middle);
        Assert.Equal(UixHotkeyCaptureStep.Completed, logic.MouseUp(0));
        Assert.Equal(240 + (int)EnumMouseButton.Middle, logic.Captured!.SecondKeyCode);
    }

    [Fact]
    public void MouseUp_WithoutMainKey_Ignored()
    {
        UixHotkeyCaptureLogic logic = Started();
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.MouseUp(0));
        logic.KeyDown(Ctrl);
        Assert.Equal(UixHotkeyCaptureStep.Ignored, logic.MouseUp(0)); // a lone modifier ends on key up, not mouse up
        Assert.True(logic.IsCapturing);
    }

    [Fact]
    public void Begin_AfterCompletion_ClearsCaptured()
    {
        UixHotkeyCaptureLogic logic = Started();
        logic.KeyDown(Q);
        logic.KeyDown(Q);
        logic.KeyUp(0);
        Assert.NotNull(logic.Captured);
        Assert.True(logic.Begin());
        Assert.Null(logic.Captured);
        Assert.Equal(0, logic.Capturing!.KeyCode);
    }
}

public class UixHotkeyTextTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("?")]
    [InlineData(" ? ")]
    public void Parts_Unbound_Empty(string? text)
    {
        Assert.Empty(UixHotkeyText.Parts(text));
    }

    [Theory]
    [InlineData("CTRL + Q", new[] { "CTRL", "Q" })]
    [InlineData("W", new[] { "W" })]
    [InlineData("  CTRL + SHIFT + A  ", new[] { "CTRL", "SHIFT", "A" })]
    [InlineData("CTRL +  + Q", new[] { "CTRL", "Q" })]
    [InlineData(" + Q", new[] { "Q" })]
    [InlineData("CTRL+Q", new[] { "CTRL+Q" })]
    public void Parts_Split(string text, string[] expected)
    {
        Assert.Equal(expected, UixHotkeyText.Parts(text));
    }

    [Fact]
    public void Separator_IsVanillas()
    {
        Assert.Equal(" + ", UixHotkeyText.Separator);
    }

    [Fact]
    public void PartsWhileCapturing_NothingYet_Empty()
    {
        Assert.Empty(UixHotkeyText.PartsWhileCapturing(null));
        Assert.Empty(UixHotkeyText.PartsWhileCapturing(new KeyCombination()));
    }

    [Fact]
    public void PartsWhileCapturing_ModifierFlagWithKeyCodeZero_ShowsParts()
    {
        var c = new KeyCombination { KeyCode = 0, Ctrl = true };
        IReadOnlyList<string> parts = UixHotkeyText.PartsWhileCapturing(c);
        Assert.NotEmpty(parts);
        Assert.Equal(UixHotkeyText.Parts(c.ToString()), parts);
    }

    // Printable keys (letters) are not covered here: KeyCombination.ToString resolves them through
    // OpenTK.Windowing.GraphicsLibraryFramework (GLFW), which the test host does not load.
}
