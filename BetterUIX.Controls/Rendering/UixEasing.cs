using System;
using System.Collections.Concurrent;
using System.Globalization;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// Easing functions mapping linear progress 0..1 to eased progress. Includes the CSS keywords
/// (<c>linear</c>, <c>ease</c>, <c>ease-in</c>, <c>ease-out</c>, <c>ease-in-out</c>), arbitrary
/// <c>cubic-bezier(x1, y1, x2, y2)</c> and a few named polynomial/back curves. Pure maths.
/// </summary>
public static class UixEasing
{
    public static readonly Func<float, float> Linear = t => Clamp01(t);

    public static readonly Func<float, float> Ease = CubicBezier(0.25f, 0.1f, 0.25f, 1f);
    public static readonly Func<float, float> EaseIn = CubicBezier(0.42f, 0f, 1f, 1f);
    public static readonly Func<float, float> EaseOut = CubicBezier(0f, 0f, 0.58f, 1f);
    public static readonly Func<float, float> EaseInOut = CubicBezier(0.42f, 0f, 0.58f, 1f);

    public static readonly Func<float, float> EaseInQuad = t => { t = Clamp01(t); return t * t; };
    public static readonly Func<float, float> EaseOutQuad = t => { t = Clamp01(t); return 1f - (1f - t) * (1f - t); };
    public static readonly Func<float, float> EaseInOutQuad = t =>
    {
        t = Clamp01(t);
        return t < 0.5f ? 2f * t * t : 1f - MathF.Pow(-2f * t + 2f, 2f) / 2f;
    };

    public static readonly Func<float, float> EaseInCubic = t => { t = Clamp01(t); return t * t * t; };
    public static readonly Func<float, float> EaseOutCubic = t => { t = Clamp01(t); return 1f - MathF.Pow(1f - t, 3f); };
    public static readonly Func<float, float> EaseInOutCubic = t =>
    {
        t = Clamp01(t);
        return t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) / 2f;
    };

    /// <summary>Overshoots slightly before settling (may return values above 1).</summary>
    public static readonly Func<float, float> EaseOutBack = t =>
    {
        t = Clamp01(t);
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * MathF.Pow(t - 1f, 3f) + c1 * MathF.Pow(t - 1f, 2f);
    };

    /// <summary>
    /// Resolves an easing by name. Accepts CSS keywords, <c>cubic-bezier(a, b, c, d)</c> and the
    /// named curves (<c>ease-out-cubic</c>, <c>ease-in-out-quad</c>, <c>ease-out-back</c>, ...).
    /// Unknown or malformed names fall back to <see cref="EaseOut"/>.
    /// </summary>
    public static Func<float, float> Resolve(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return EaseOut;
        }
        // Elements resolve their easing every frame; cache so cubic-bezier(...) is parsed once.
        return ResolveCache.GetOrAdd(name, static n => TryResolve(n, out Func<float, float> easing) ? easing : EaseOut);
    }

    private static readonly ConcurrentDictionary<string, Func<float, float>> ResolveCache = new(StringComparer.Ordinal);

    public static bool TryResolve(string? name, out Func<float, float> easing)
    {
        easing = EaseOut;
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        string key = name.Trim().ToLowerInvariant();
        if (key.StartsWith("cubic-bezier(", StringComparison.Ordinal) && key.EndsWith(')'))
        {
            string[] parts = key["cubic-bezier(".Length..^1].Split(',');
            if (parts.Length != 4)
            {
                return false;
            }
            var v = new float[4];
            for (int i = 0; i < 4; i++)
            {
                if (!float.TryParse(parts[i].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])
                    || !float.IsFinite(v[i]))
                {
                    return false;
                }
            }
            // CSS requires x1/x2 in [0, 1] so the curve is a function of x.
            if (v[0] < 0f || v[0] > 1f || v[2] < 0f || v[2] > 1f)
            {
                return false;
            }
            easing = CubicBezier(v[0], v[1], v[2], v[3]);
            return true;
        }

        Func<float, float>? named = key switch
        {
            "linear" => Linear,
            "ease" => Ease,
            "ease-in" => EaseIn,
            "ease-out" => EaseOut,
            "ease-in-out" => EaseInOut,
            "ease-in-quad" => EaseInQuad,
            "ease-out-quad" => EaseOutQuad,
            "ease-in-out-quad" => EaseInOutQuad,
            "ease-in-cubic" => EaseInCubic,
            "ease-out-cubic" => EaseOutCubic,
            "ease-in-out-cubic" => EaseInOutCubic,
            "ease-out-back" => EaseOutBack,
            _ => null,
        };
        if (named is null)
        {
            return false;
        }
        easing = named;
        return true;
    }

    /// <summary>
    /// A CSS <c>cubic-bezier()</c> timing function with P0 = (0,0) and P3 = (1,1).
    /// Solves x(s) = t with Newton-Raphson, falling back to bisection (same approach as WebKit's UnitBezier).
    /// </summary>
    public static Func<float, float> CubicBezier(float x1, float y1, float x2, float y2)
    {
        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;
        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;

        double SampleX(double s) => ((ax * s + bx) * s + cx) * s;
        double SampleY(double s) => ((ay * s + by) * s + cy) * s;
        double SampleDx(double s) => (3.0 * ax * s + 2.0 * bx) * s + cx;

        double SolveX(double x)
        {
            const double epsilon = 1e-7;
            double s = x;
            for (int i = 0; i < 8; i++)
            {
                double err = SampleX(s) - x;
                if (Math.Abs(err) < epsilon)
                {
                    return s;
                }
                double d = SampleDx(s);
                if (Math.Abs(d) < 1e-6)
                {
                    break;
                }
                s -= err / d;
            }

            double lo = 0.0;
            double hi = 1.0;
            s = x;
            for (int i = 0; i < 64 && lo < hi; i++)
            {
                double sx = SampleX(s);
                if (Math.Abs(sx - x) < epsilon)
                {
                    return s;
                }
                if (x > sx)
                {
                    lo = s;
                }
                else
                {
                    hi = s;
                }
                s = (lo + hi) * 0.5;
            }
            return s;
        }

        return t =>
        {
            if (t <= 0f)
            {
                return 0f;
            }
            if (t >= 1f)
            {
                return 1f;
            }
            return (float)SampleY(SolveX(t));
        };
    }

    private static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
}
