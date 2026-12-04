using System;
using System.Collections.Generic;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// A value that eases towards a target over time (like a CSS transition). Retargeting mid-flight
/// starts the new transition from the current, partially animated value, so there are no jumps.
/// </summary>
public sealed class AnimatedValue<T>
{
    private readonly Func<T, T, float, T> lerp;
    private readonly IEqualityComparer<T> comparer;
    private T from;
    private Tween tween;

    public AnimatedValue(T initial, Func<T, T, float, T> lerp, IEqualityComparer<T>? comparer = null)
    {
        this.lerp = lerp ?? throw new ArgumentNullException(nameof(lerp));
        this.comparer = comparer ?? EqualityComparer<T>.Default;
        from = initial;
        Target = initial;
        Value = initial;
        tween = new Tween(0f, null);
    }

    public T Value { get; private set; }

    public T Target { get; private set; }

    public bool IsAnimating => !tween.IsComplete;

    /// <summary>
    /// Starts a transition to <paramref name="target"/>. Does nothing when already heading there.
    /// A non-positive duration snaps immediately.
    /// </summary>
    public void AnimateTo(T target, float durationSeconds, Func<float, float>? easing)
    {
        if (comparer.Equals(target, Target))
        {
            return;
        }
        Target = target;
        if (durationSeconds <= 0f)
        {
            SnapTo(target);
            return;
        }
        from = Value;
        tween = new Tween(durationSeconds, easing);
    }

    /// <summary>Jumps straight to <paramref name="value"/> and stops any transition.</summary>
    public void SnapTo(T value)
    {
        from = value;
        Target = value;
        Value = value;
        tween = new Tween(0f, null);
    }

    /// <summary>Advances the transition by the frame delta (seconds) and recomputes <see cref="Value"/>.</summary>
    public void Update(float deltaSeconds)
    {
        if (tween.IsComplete)
        {
            Value = Target;
            return;
        }
        tween.Advance(deltaSeconds);
        Value = tween.IsComplete ? Target : lerp(from, Target, tween.Progress);
    }
}

/// <summary>Factories for common animated value types.</summary>
public static class AnimatedValue
{
    public static AnimatedValue<float> Float(float initial)
        => new(initial, (a, b, t) => a + (b - a) * t);

    /// <summary>Colour transition (UixColor.Lerp clamps t, so overshooting easings do not overshoot colours).</summary>
    public static AnimatedValue<UixColor> Color(UixColor initial)
        => new(initial, UixColor.Lerp);
}
