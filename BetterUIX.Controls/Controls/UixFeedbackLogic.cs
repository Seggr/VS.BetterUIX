using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Controls;

/// <summary>Colour role of feedback controls (alerts, toasts, progress, tinted badges). Info uses the primary colour.</summary>
public enum UixFeedbackTone
{
    Info,
    Success,
    Warning,
    Danger,
}

/// <summary>Phase of a toast in a <see cref="UixToastStack"/>.</summary>
public enum UixToastPhase
{
    /// <summary>On screen; its timer runs (unless hovered).</summary>
    Live,

    /// <summary>Playing the leave animation; removed when it finishes.</summary>
    Leaving,
}

/// <summary>One toast of a <see cref="UixToastStack"/>. Mutated only by the stack.</summary>
public sealed class UixToastEntry
{
    internal UixToastEntry(int id, UixFeedbackTone tone, string title, string body, float lifeSeconds, UixIcon? icon = null,
        Action? onClick = null)
    {
        Id = id;
        Tone = tone;
        Title = title;
        Body = body;
        LifeSeconds = lifeSeconds;
        Icon = icon;
        OnClick = onClick;
    }

    public int Id { get; }

    public UixFeedbackTone Tone { get; internal set; }

    public string Title { get; internal set; }

    public string Body { get; internal set; }

    /// <summary>Auto-dismiss time; 0 or less keeps the toast until dismissed.</summary>
    public float LifeSeconds { get; internal set; }

    /// <summary>Icon override; null draws the tone icon.</summary>
    public UixIcon? Icon { get; internal set; }

    /// <summary>Called when the toast body (not its close button) is clicked; the toast then leaves. Null: the body is inert.</summary>
    public Action? OnClick { get; internal set; }

    /// <summary>Bumped by <see cref="UixToastStack.Replace"/> so views know to redraw the content.</summary>
    public int Revision { get; internal set; }

    /// <summary>Timer time used so far (does not advance while hovered).</summary>
    public float Elapsed { get; internal set; }

    /// <summary>Time since the toast was added (drives the enter animation).</summary>
    public float Age { get; internal set; }

    public UixToastPhase Phase { get; internal set; }

    /// <summary>Time spent leaving.</summary>
    public float LeaveElapsed { get; internal set; }

    /// <summary>Remaining fraction of the timer, 1 (full) .. 0 (expired); always 1 without a life time.</summary>
    public float TimerFraction => LifeSeconds <= 0f ? 1f : 1f - Math.Clamp(Elapsed / LifeSeconds, 0f, 1f);
}

/// <summary>
/// Pure state of a toast stack (playground <c>toast()</c>): at most <see cref="MaxVisible"/> live toasts
/// (adding more makes the oldest leave), auto-dismiss after the life time with the timer paused while
/// the pointer is over the toast, and a leave phase before removal. Time is passed in, so the class is
/// deterministic. Entries are ordered oldest first.
/// </summary>
public sealed class UixToastStack
{
    public const int DefaultMaxVisible = 4;

    public const float DefaultLifeSeconds = 5f;

    private readonly List<UixToastEntry> entries = new();
    private int nextId = 1;

    /// <param name="maxVisible">Live toasts kept at most (at least 1).</param>
    /// <param name="leaveSeconds">Duration of the leave phase (the theme's motion-normal).</param>
    public UixToastStack(int maxVisible = DefaultMaxVisible, float leaveSeconds = 0.16f)
    {
        MaxVisible = Math.Max(1, maxVisible);
        LeaveSeconds = Math.Max(0f, leaveSeconds);
    }

    public int MaxVisible { get; }

    public float LeaveSeconds { get; set; }

    /// <summary>All toasts, oldest first (leaving ones included until removed).</summary>
    public IReadOnlyList<UixToastEntry> Entries => entries;

    /// <summary>Toasts not leaving.</summary>
    public int LiveCount
    {
        get
        {
            int n = 0;
            foreach (UixToastEntry e in entries)
            {
                if (e.Phase == UixToastPhase.Live)
                {
                    n++;
                }
            }
            return n;
        }
    }

    /// <summary>Adds a toast and returns its id. When more than <see cref="MaxVisible"/> are live, the oldest live ones start leaving.</summary>
    public int Add(UixFeedbackTone tone, string? title, string? body = null, float lifeSeconds = DefaultLifeSeconds, UixIcon? icon = null,
        Action? onClick = null)
    {
        var entry = new UixToastEntry(nextId++, tone, title ?? "", body ?? "", float.IsNaN(lifeSeconds) ? 0f : lifeSeconds, icon, onClick);
        entries.Add(entry);
        int excess = LiveCount - MaxVisible;
        for (int i = 0; i < entries.Count && excess > 0; i++)
        {
            if (entries[i].Phase == UixToastPhase.Live)
            {
                Leave(entries[i]);
                excess--;
            }
        }
        return entry.Id;
    }

    /// <summary>
    /// Replaces the content of live toast <paramref name="id"/> in place (same id and stack position, timer restarted,
    /// <see cref="UixToastEntry.Revision"/> bumped). False when it is unknown or already leaving.
    /// </summary>
    public bool Replace(int id, UixFeedbackTone tone, string? title, string? body = null, float lifeSeconds = DefaultLifeSeconds,
        UixIcon? icon = null, Action? onClick = null)
    {
        UixToastEntry? e = Find(id);
        if (e is null || e.Phase != UixToastPhase.Live)
        {
            return false;
        }
        e.Tone = tone;
        e.Title = title ?? "";
        e.Body = body ?? "";
        e.LifeSeconds = float.IsNaN(lifeSeconds) ? 0f : lifeSeconds;
        e.Icon = icon;
        e.OnClick = onClick;
        e.Elapsed = 0f;
        e.Revision++;
        return true;
    }

    /// <summary>Whether toast <paramref name="id"/> is on screen and not leaving.</summary>
    public bool IsLive(int id) => Find(id) is { Phase: UixToastPhase.Live };

    /// <summary>Starts the leave phase of toast <paramref name="id"/>; false when it is unknown or already leaving.</summary>
    public bool Dismiss(int id)
    {
        UixToastEntry? e = Find(id);
        if (e is null || e.Phase != UixToastPhase.Live)
        {
            return false;
        }
        Leave(e);
        return true;
    }

    /// <summary>Starts the leave phase of every live toast.</summary>
    public void DismissAll()
    {
        foreach (UixToastEntry e in entries)
        {
            if (e.Phase == UixToastPhase.Live)
            {
                Leave(e);
            }
        }
    }

    public UixToastEntry? Find(int id)
    {
        foreach (UixToastEntry e in entries)
        {
            if (e.Id == id)
            {
                return e;
            }
        }
        return null;
    }

    /// <summary>
    /// Advances time by <paramref name="deltaSeconds"/>: timers run except for <paramref name="hoveredId"/>,
    /// expired toasts start leaving, and toasts that finished leaving are removed.
    /// </summary>
    public void Advance(float deltaSeconds, int hoveredId = -1)
    {
        float dt = float.IsNaN(deltaSeconds) ? 0f : Math.Max(0f, deltaSeconds);
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            UixToastEntry e = entries[i];
            e.Age += dt;
            if (e.Phase == UixToastPhase.Leaving)
            {
                e.LeaveElapsed += dt;
                if (e.LeaveElapsed >= LeaveSeconds)
                {
                    entries.RemoveAt(i);
                }
                continue;
            }
            if (e.Id != hoveredId && e.LifeSeconds > 0f)
            {
                e.Elapsed += dt;
                if (e.Elapsed >= e.LifeSeconds)
                {
                    Leave(e);
                }
            }
        }
    }

    /// <summary>Removes every toast immediately.</summary>
    public void Clear() => entries.Clear();

    private static void Leave(UixToastEntry e)
    {
        e.Phase = UixToastPhase.Leaving;
        e.LeaveElapsed = 0f;
    }
}

/// <summary>Pure layout of the toast region (CSS <c>flex-direction: column-reverse</c>).</summary>
public static class UixToastLayout
{
    /// <summary>
    /// Distance from the region's bottom edge to each toast's bottom edge, for toasts ordered oldest first:
    /// the oldest sits at the bottom and newer ones stack upwards with <paramref name="gap"/> between them.
    /// </summary>
    public static float[] BottomOffsets(IReadOnlyList<float> heights, float gap)
    {
        ArgumentNullException.ThrowIfNull(heights);
        var offsets = new float[heights.Count];
        float y = 0f;
        for (int i = 0; i < offsets.Length; i++)
        {
            offsets[i] = y;
            y += Math.Max(0f, heights[i]) + gap;
        }
        return offsets;
    }

    /// <summary>Enter animation (opacity 0 to 1, rise 16px, scale 0.97 to 1) at progress <paramref name="t"/> (already eased).</summary>
    public static (float Opacity, float OffsetY, float Scale) Enter(float t)
    {
        float p = Math.Clamp(t, 0f, 1f);
        return (p, 16f * (1f - p), 0.97f + 0.03f * p);
    }

    /// <summary>Leave animation (fade out, slide right by 110% of the width) at progress <paramref name="t"/> (already eased).</summary>
    public static (float Opacity, float OffsetX) Leave(float t, float width)
    {
        float p = Math.Clamp(t, 0f, 1f);
        return (1f - p, 1.1f * width * p);
    }
}

/// <summary>
/// Pure tooltip timing (playground <c>showTip</c>): a tooltip shows after <see cref="Delay"/> of continuous
/// hover, immediately on keyboard (focus-visible) focus, and hides when the pointer leaves and focus goes.
/// A press hides it until the pointer has left and focus has gone (it does not come back while the user
/// clicks the target).
/// </summary>
public sealed class UixTooltipTimer
{
    /// <summary>Hover delay (450 ms).</summary>
    public const float DefaultDelaySeconds = 0.45f;

    private float hoverTime;
    private bool suppressed;

    public UixTooltipTimer(float delaySeconds = DefaultDelaySeconds)
    {
        Delay = Math.Max(0f, delaySeconds);
    }

    public float Delay { get; }

    public bool IsVisible { get; private set; }

    /// <summary>Advances by <paramref name="deltaSeconds"/> and returns whether the tooltip shows.</summary>
    public bool Update(bool hovered, bool focusVisible, bool pointerPressed, float deltaSeconds)
    {
        if (pointerPressed)
        {
            suppressed = true;
        }
        if (!hovered)
        {
            hoverTime = 0f;
        }
        if (!hovered && !focusVisible)
        {
            suppressed = false;
            return IsVisible = false;
        }
        if (suppressed)
        {
            return IsVisible = false;
        }
        if (focusVisible)
        {
            return IsVisible = true;
        }
        hoverTime += float.IsNaN(deltaSeconds) ? 0f : Math.Max(0f, deltaSeconds);
        return IsVisible = hoverTime >= Delay;
    }

    /// <summary>Hides the tooltip until the pointer leaves and focus goes (Escape, programmatic).</summary>
    public void Dismiss()
    {
        suppressed = true;
        IsVisible = false;
    }
}

/// <summary>Pure maths of progress bars, spinners and skeleton shimmer (playground keyframes).</summary>
public static class UixProgressLogic
{
    /// <summary>Indeterminate bar: one sweep every 1.4 s.</summary>
    public const float IndeterminatePeriod = 1.4f;

    /// <summary>Indeterminate bar length as a fraction of the track (40%).</summary>
    public const float IndeterminateLength = 0.4f;

    /// <summary>Spinner: one turn every 0.8 s, linear.</summary>
    public const float SpinnerPeriod = 0.8f;

    /// <summary>Skeleton shimmer: one sweep every 1.6 s, ease-in-out.</summary>
    public const float ShimmerPeriod = 1.6f;

    /// <summary>Shimmer band width as a fraction of the skeleton (background-size 60%).</summary>
    public const float ShimmerWidth = 0.6f;

    private static readonly Func<float, float> IndeterminateEasing = UixEasing.CubicBezier(0.65f, 0f, 0.35f, 1f);

    /// <summary><paramref name="value"/> as a 0..1 fraction of <paramref name="min"/>..<paramref name="max"/> (0 for an empty range or NaN).</summary>
    public static float Fraction(float value, float min, float max)
    {
        if (float.IsNaN(value) || !(max > min))
        {
            return 0f;
        }
        return Math.Clamp((value - min) / (max - min), 0f, 1f);
    }

    /// <summary>Position 0..1 within a repeating cycle of <paramref name="period"/> seconds.</summary>
    public static float Phase(float seconds, float period)
    {
        if (!(period > 0f) || float.IsNaN(seconds) || float.IsInfinity(seconds))
        {
            return 0f;
        }
        float p = seconds / period;
        p -= MathF.Floor(p);
        return Math.Clamp(p, 0f, 1f);
    }

    /// <summary>
    /// The visible part of the indeterminate bar at <paramref name="seconds"/>, as track fractions: a 40% bar
    /// translated from -100% to +250% of its own length per cycle (cubic-bezier(0.65, 0, 0.35, 1)), clipped
    /// to the track. Start == End when it is outside.
    /// </summary>
    public static (float Start, float End) IndeterminateSegment(float seconds)
    {
        float e = IndeterminateEasing(Phase(seconds, IndeterminatePeriod));
        float left = IndeterminateLength * (-1f + 3.5f * e);
        float start = Math.Clamp(left, 0f, 1f);
        float end = Math.Clamp(left + IndeterminateLength, 0f, 1f);
        return end > start ? (start, end) : (start, start);
    }

    /// <summary>
    /// The indeterminate bar's static off-state when continuous motion is off (STYLE-GUIDE 12, MO-01): a still 40 % bar at the track's
    /// start (the playground's motion-off rule leaves the bar at its base position).
    /// </summary>
    public static (float Start, float End) IndeterminateStatic => (0f, IndeterminateLength);

    /// <summary><see cref="IndeterminateSegment(float)"/> while <paramref name="animate"/>, else <see cref="IndeterminateStatic"/>.</summary>
    public static (float Start, float End) IndeterminateSegment(float seconds, bool animate)
        => animate ? IndeterminateSegment(seconds) : IndeterminateStatic;

    /// <summary>Spinner rotation in degrees (0..360) at <paramref name="seconds"/>.</summary>
    public static float SpinnerDegrees(float seconds) => 360f * Phase(seconds, SpinnerPeriod);

    /// <summary><see cref="SpinnerDegrees(float)"/> while <paramref name="animate"/>, else 0 (the static ring segment, MO-01).</summary>
    public static float SpinnerDegrees(float seconds, bool animate) => animate ? SpinnerDegrees(seconds) : 0f;

    /// <summary>
    /// The shimmer band at <paramref name="seconds"/>, as fractions of the skeleton width (may lie partly
    /// outside 0..1): a 60% wide band whose left edge moves from -60% to +100% (background-position -150% to
    /// 250% of the free space), ease-in-out.
    /// </summary>
    public static (float Start, float End) ShimmerBand(float seconds)
    {
        float e = UixEasing.EaseInOut(Phase(seconds, ShimmerPeriod));
        float start = -ShimmerWidth + (1f + ShimmerWidth) * e;
        return (start, start + ShimmerWidth);
    }

    /// <summary>
    /// <see cref="ShimmerBand(float)"/> while <paramref name="animate"/>, else null: the flat skeleton, no band (the static off-state,
    /// STYLE-GUIDE 12, MO-01).
    /// </summary>
    public static (float Start, float End)? ShimmerBand(float seconds, bool animate) => animate ? ShimmerBand(seconds) : null;
}
