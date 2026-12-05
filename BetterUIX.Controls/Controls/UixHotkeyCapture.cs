using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>What a capture step did (see <see cref="UixHotkeyCaptureLogic"/>).</summary>
public enum UixHotkeyCaptureStep
{
    /// <summary>Not capturing, or the event is not part of the capture: let it through.</summary>
    Ignored,

    /// <summary>The event belongs to the capture (mark it handled); the capture goes on.</summary>
    Handled,

    /// <summary>The capture ended with a combination (<see cref="UixHotkeyCaptureLogic.Captured"/>).</summary>
    Completed,

    /// <summary>The capture was cancelled (Escape).</summary>
    Cancelled,
}

/// <summary>
/// The key-combination capture state machine of vanilla's <c>Vintagestory.Client.HotkeyCapturer</c>, ported without the game's
/// static <c>ScreenManager</c> so it is pure and testable: the caller passes the time (milliseconds) and polls
/// <see cref="Poll"/> each frame instead of vanilla's main-thread task queue.
/// <list type="bullet">
/// <item><see cref="Begin"/> starts with an empty combination (refused while already capturing).</item>
/// <item>Key / mouse down: Escape (key code 50) cancels; Ctrl (3, 4), Alt (5, 6) and Shift (1, 2) are remembered as modifiers;
/// the first other key (mouse buttons are <c>240 + button</c>) is the main key, pressing the SAME key again adds it as the
/// second key (double tap), a different key is swallowed.</item>
/// <item>Key up of the main key (or of a lone modifier) / mouse up of the main button ends the capture: at once with a second
/// key, otherwise <see cref="ReleaseDelayMs"/> after the last release (so a modifier still held can join), via <see cref="Poll"/>.</item>
/// <item>A lone modifier becomes the main key itself (with the "higher" modifiers as flags: Shift + Ctrl + Alt, Alt + Ctrl, Ctrl).</item>
/// </list>
/// </summary>
public sealed class UixHotkeyCaptureLogic
{
    /// <summary>Vanilla's delay between the last release and the end of a capture without a second key.</summary>
    public const long ReleaseDelayMs = 150;

    /// <summary>Key code of Escape (<c>GlKeys.Escape</c>).</summary>
    public const int EscapeKeyCode = 50;

    /// <summary>First mouse-button key code (<see cref="KeyCombination.MouseStart"/>).</summary>
    public const int MouseStart = KeyCombination.MouseStart;

    private int? controlKeyCode;
    private int? altKeyCode;
    private int? shiftKeyCode;
    private int? otherKeyCode;
    private int? secondOtherKeyCode;
    private long lastKeyUpMs;
    private bool endPending;

    /// <summary>The combination being built (null when not capturing).</summary>
    public KeyCombination? Capturing { get; private set; }

    /// <summary>The finished combination of the last completed capture (null after a cancel or before the first one).</summary>
    public KeyCombination? Captured { get; private set; }

    /// <summary>Whether the last capture was cancelled.</summary>
    public bool WasCancelled { get; private set; }

    public bool IsCapturing => Capturing is not null;

    /// <summary>Starts capturing. False (and nothing changes) while a capture is running.</summary>
    public bool Begin()
    {
        WasCancelled = false;
        if (Capturing is not null)
        {
            return false;
        }
        Captured = null;
        Capturing = new KeyCombination();
        ResetKeys();
        return true;
    }

    /// <summary>Stops capturing (cancelled or not); <see cref="Captured"/> is left as it is.</summary>
    public void End(bool cancelled = false)
    {
        ResetKeys();
        Capturing = null;
        WasCancelled = cancelled;
    }

    private void ResetKeys()
    {
        controlKeyCode = null;
        altKeyCode = null;
        shiftKeyCode = null;
        otherKeyCode = null;
        secondOtherKeyCode = null;
        endPending = false;
    }

    /// <summary>A key went down.</summary>
    public UixHotkeyCaptureStep KeyDown(int keyCode) => Capturing is null ? UixHotkeyCaptureStep.Ignored : HandleKeyCode(keyCode);

    /// <summary>A mouse button went down (key code <c>240 + button</c>).</summary>
    public UixHotkeyCaptureStep MouseDown(EnumMouseButton button)
        => Capturing is null ? UixHotkeyCaptureStep.Ignored : HandleKeyCode((int)button + MouseStart);

    /// <summary>A key went up at <paramref name="nowMs"/>.</summary>
    public UixHotkeyCaptureStep KeyUp(long nowMs)
    {
        if (Capturing is null || (!otherKeyCode.HasValue && !IsShiftCtrlOrAlt(Capturing.KeyCode)))
        {
            return UixHotkeyCaptureStep.Ignored;
        }
        return CaptureEnded(nowMs);
    }

    /// <summary>A mouse button went up at <paramref name="nowMs"/>.</summary>
    public UixHotkeyCaptureStep MouseUp(long nowMs)
    {
        if (Capturing is null || !otherKeyCode.HasValue)
        {
            return UixHotkeyCaptureStep.Ignored;
        }
        return CaptureEnded(nowMs);
    }

    /// <summary>
    /// Call every frame: completes a pending capture once <see cref="ReleaseDelayMs"/> passed since the last release
    /// (returns <see cref="UixHotkeyCaptureStep.Completed"/> once), otherwise <see cref="UixHotkeyCaptureStep.Ignored"/>.
    /// </summary>
    public UixHotkeyCaptureStep Poll(long nowMs)
    {
        if (!endPending || Capturing is null)
        {
            return UixHotkeyCaptureStep.Ignored;
        }
        if (nowMs - lastKeyUpMs > ReleaseDelayMs)
        {
            Complete(nowMs);
            return UixHotkeyCaptureStep.Completed;
        }
        return UixHotkeyCaptureStep.Ignored;
    }

    private UixHotkeyCaptureStep CaptureEnded(long nowMs)
    {
        InterpretKeyPresses();
        if (secondOtherKeyCode.HasValue)
        {
            Complete(nowMs);
            return UixHotkeyCaptureStep.Completed;
        }
        lastKeyUpMs = nowMs;
        endPending = true;
        return UixHotkeyCaptureStep.Handled;
    }

    private void Complete(long nowMs)
    {
        Captured = Capturing!.Clone();
        End();
        lastKeyUpMs = nowMs;
    }

    /// <summary>Ctrl (3, 4), Alt (5, 6) or Shift (1, 2).</summary>
    public static bool IsShiftCtrlOrAlt(int keyCode) => keyCode is >= 1 and <= 6;

    private UixHotkeyCaptureStep HandleKeyCode(int keyCode)
    {
        switch (keyCode)
        {
            case EscapeKeyCode:
                End(cancelled: true);
                return UixHotkeyCaptureStep.Cancelled;
            case 3:
            case 4:
                controlKeyCode = keyCode;
                break;
            case 5:
            case 6:
                altKeyCode = keyCode;
                break;
            case 1:
            case 2:
                shiftKeyCode = keyCode;
                break;
            default:
                if (!otherKeyCode.HasValue)
                {
                    otherKeyCode = keyCode;
                }
                else
                {
                    if (keyCode != otherKeyCode)
                    {
                        return UixHotkeyCaptureStep.Handled;
                    }
                    secondOtherKeyCode = keyCode;
                }
                break;
        }
        InterpretKeyPresses();
        return UixHotkeyCaptureStep.Handled;
    }

    private void InterpretKeyPresses()
    {
        KeyCombination comb = Capturing!;
        if (!otherKeyCode.HasValue)
        {
            if (shiftKeyCode.HasValue)
            {
                comb.Ctrl = controlKeyCode.HasValue;
                comb.Alt = altKeyCode.HasValue;
                comb.Shift = false;
                comb.KeyCode = shiftKeyCode.Value;
            }
            else if (altKeyCode.HasValue)
            {
                comb.Ctrl = controlKeyCode.HasValue;
                comb.Alt = false;
                comb.Shift = false;
                comb.KeyCode = altKeyCode.Value;
            }
            else if (controlKeyCode.HasValue)
            {
                comb.Ctrl = false;
                comb.Alt = false;
                comb.Shift = false;
                comb.KeyCode = controlKeyCode.Value;
            }
        }
        else
        {
            comb.KeyCode = otherKeyCode.Value;
            comb.SecondKeyCode = secondOtherKeyCode;
            comb.Ctrl = controlKeyCode.HasValue;
            comb.Alt = altKeyCode.HasValue;
            comb.Shift = shiftKeyCode.HasValue;
        }
    }
}

/// <summary>Display helpers for key combinations (key-cap chips).</summary>
public static class UixHotkeyText
{
    /// <summary>The separator vanilla's <see cref="KeyCombination.ToString"/> puts between keys.</summary>
    public const string Separator = " + ";

    /// <summary>
    /// The key caps of a combination text as vanilla formats it (<c>"CTRL + Q"</c> → <c>["CTRL", "Q"]</c>); blanks are dropped,
    /// null / empty / "?" give no caps (unbound). A conflict suffix appended by the caller is not part of the text.
    /// </summary>
    public static IReadOnlyList<string> Parts(string? combination)
    {
        if (string.IsNullOrWhiteSpace(combination) || combination.Trim() == "?")
        {
            return Array.Empty<string>();
        }
        var parts = new List<string>();
        foreach (string part in combination.Split(Separator, StringSplitOptions.None))
        {
            string trimmed = part.Trim();
            if (trimmed.Length > 0)
            {
                parts.Add(trimmed);
            }
        }
        return parts;
    }

    /// <summary>
    /// The key caps of a combination being captured: none until a key is down (KeyCode 0 with no flags means "nothing yet",
    /// like vanilla's freshly created <see cref="KeyCombination"/>), else <see cref="Parts(string?)"/> of its text.
    /// </summary>
    public static IReadOnlyList<string> PartsWhileCapturing(KeyCombination? capturing)
    {
        if (capturing is null || (capturing.KeyCode == 0 && !capturing.Ctrl && !capturing.Alt && !capturing.Shift))
        {
            return Array.Empty<string>();
        }
        return Parts(capturing.ToString());
    }
}
