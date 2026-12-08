using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// The complete set of design tokens, the BetterUIX equivalent of a sheet of CSS custom properties.
/// Every property initialiser holds the built-in dark default, so a JSON file only needs to list the
/// tokens it overrides. Instances are immutable; derive variations with <c>with</c> expressions.
/// </summary>
public sealed record UixTheme
{
    public string Name { get; init; } = "dark";

    /// <summary>When true the mod also writes the relevant tokens into the vanilla <c>GuiStyle</c> statics.</summary>
    public bool ApplyToGuiStyle { get; init; } = true;

    public UixColorTokens Colors { get; init; } = new();
    public UixSpacing Spacing { get; init; } = new();
    public UixRadii Radii { get; init; } = new();
    public UixElevation Elevation { get; init; } = new();
    public UixTypography Typography { get; init; } = new();
    public UixMotion Motion { get; init; } = new();
}

/// <summary>Semantic colour roles (shadcn/Tailwind "zinc + indigo" dark palette by default).</summary>
public sealed record UixColorTokens
{
    public UixColor Background { get; init; } = UixColor.FromHex("#09090b");
    public UixColor Surface { get; init; } = UixColor.FromHex("#18181bf2");
    public UixColor SurfaceRaised { get; init; } = UixColor.FromHex("#27272a");
    public UixColor Primary { get; init; } = UixColor.FromHex("#6366f1");
    public UixColor OnPrimary { get; init; } = UixColor.FromHex("#ffffff");
    public UixColor Secondary { get; init; } = UixColor.FromHex("#27272a");
    public UixColor OnSecondary { get; init; } = UixColor.FromHex("#fafafa");
    public UixColor Danger { get; init; } = UixColor.FromHex("#ef4444");
    public UixColor OnDanger { get; init; } = UixColor.FromHex("#ffffff");
    public UixColor Success { get; init; } = UixColor.FromHex("#22c55e");
    public UixColor Warning { get; init; } = UixColor.FromHex("#f59e0b");
    public UixColor Border { get; init; } = UixColor.FromHex("#3f3f46");
    public UixColor Text { get; init; } = UixColor.FromHex("#fafafa");
    public UixColor TextMuted { get; init; } = UixColor.FromHex("#a1a1aa");
    public UixColor FocusRing { get; init; } = UixColor.FromHex("#818cf8");
    public UixColor Overlay { get; init; } = UixColor.FromHex("#00000099");
    /// <summary>Base colour of elevation shadows; the alpha comes from the elevation level.</summary>
    public UixColor Shadow { get; init; } = UixColor.FromHex("#000000");
}

/// <summary>Spacing scale. Step n is <c>n * Base</c> unscaled pixels (Tailwind-style: step 4 = 16px).</summary>
public sealed record UixSpacing
{
    public float Base { get; init; } = 4f;

    public float Get(float step) => step * Base;
}

public enum UixRadius
{
    None,
    Sm,
    Md,
    Lg,
    Full,
}

/// <summary>Corner radii in unscaled pixels. <see cref="Full"/> is clamped to a pill by the renderer.</summary>
public sealed record UixRadii
{
    public float Sm { get; init; } = 4f;
    public float Md { get; init; } = 6f;
    public float Lg { get; init; } = 10f;
    public float Full { get; init; } = 9999f;

    public float Get(UixRadius radius) => radius switch
    {
        UixRadius.None => 0f,
        UixRadius.Sm => Sm,
        UixRadius.Md => Md,
        UixRadius.Lg => Lg,
        UixRadius.Full => Full,
        _ => throw new ArgumentOutOfRangeException(nameof(radius), radius, null),
    };
}

/// <summary>One elevation level: a soft drop shadow (unscaled pixels; alpha 0..1).</summary>
public sealed record UixShadowToken
{
    public float Blur { get; init; }
    public float OffsetY { get; init; }
    public float Alpha { get; init; }

    public UixShadowToken() { }

    public UixShadowToken(float blur, float offsetY, float alpha)
    {
        Blur = blur;
        OffsetY = offsetY;
        Alpha = alpha;
    }

    public static UixShadowToken Lerp(UixShadowToken a, UixShadowToken b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new UixShadowToken(
            a.Blur + (b.Blur - a.Blur) * t,
            a.OffsetY + (b.OffsetY - a.OffsetY) * t,
            a.Alpha + (b.Alpha - a.Alpha) * t);
    }
}

/// <summary>Elevation levels 0..4. Fractional levels (used while animating) interpolate between neighbours.</summary>
public sealed record UixElevation
{
    public const int MaxLevel = 4;

    public IReadOnlyList<UixShadowToken> Levels { get; init; } = new[]
    {
        new UixShadowToken(0f, 0f, 0f),
        new UixShadowToken(3f, 1f, 0.30f),
        new UixShadowToken(8f, 3f, 0.35f),
        new UixShadowToken(16f, 8f, 0.40f),
        new UixShadowToken(28f, 14f, 0.45f),
    };

    /// <summary>Returns the shadow for a (possibly fractional) level, clamped to the defined range.</summary>
    public UixShadowToken Sample(float level)
    {
        if (Levels.Count == 0)
        {
            return new UixShadowToken();
        }
        float clamped = Math.Clamp(level, 0f, Levels.Count - 1);
        int lo = (int)MathF.Floor(clamped);
        int hi = Math.Min(lo + 1, Levels.Count - 1);
        return UixShadowToken.Lerp(Levels[lo], Levels[hi], clamped - lo);
    }
}

public enum UixFontWeight
{
    Normal,
    Medium,
    Bold,
}

public enum UixTextSize
{
    Xs,
    Sm,
    Base,
    Lg,
    Xl,
    Xxl,
}

/// <summary>A concrete Cairo face: family name plus whether Cairo's bold weight is requested.</summary>
public readonly record struct UixFontFace(string Family, bool Bold);

/// <summary>Font sizes in unscaled pixels (the unit CairoFont expects).</summary>
public sealed record UixFontSizes
{
    public float Xs { get; init; } = 13f;
    public float Sm { get; init; } = 15f;
    public float Base { get; init; } = 17f;
    public float Lg { get; init; } = 20f;
    public float Xl { get; init; } = 24f;

    [JsonPropertyName("2xl")]
    public float Xxl { get; init; } = 30f;

    public float Get(UixTextSize size) => size switch
    {
        UixTextSize.Xs => Xs,
        UixTextSize.Sm => Sm,
        UixTextSize.Base => Base,
        UixTextSize.Lg => Lg,
        UixTextSize.Xl => Xl,
        UixTextSize.Xxl => Xxl,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, null),
    };
}

public sealed record UixTypography
{
    /// <summary>Base UI font family, written into GuiStyle.StandardFontName.</summary>
    public string FontFamily { get; init; } = "Alegreya Sans";

    /// <summary>
    /// Family used for the medium weight. Cairo's toy font API only knows normal/bold, and the medium
    /// cut of Alegreya Sans registers under its own legacy family name, so medium is selected by family.
    /// </summary>
    public string MediumFontFamily { get; init; } = "Alegreya Sans Medium";

    /// <summary>Decorative/heading family, written into GuiStyle.DecorativeFontName.</summary>
    public string DecorativeFontFamily { get; init; } = "Lora";

    public UixFontSizes Sizes { get; init; } = new();

    public UixFontWeight BodyWeight { get; init; } = UixFontWeight.Normal;
    public UixFontWeight HeadingWeight { get; init; } = UixFontWeight.Bold;
    public UixFontWeight ButtonWeight { get; init; } = UixFontWeight.Medium;

    /// <summary>Line height multiplier for multi-line text.</summary>
    public float LineHeight { get; init; } = 1.35f;

    public UixFontFace ResolveFace(UixFontWeight weight) => weight switch
    {
        UixFontWeight.Normal => new UixFontFace(FontFamily, false),
        UixFontWeight.Medium => new UixFontFace(string.IsNullOrWhiteSpace(MediumFontFamily) ? FontFamily : MediumFontFamily, false),
        UixFontWeight.Bold => new UixFontFace(FontFamily, true),
        _ => throw new ArgumentOutOfRangeException(nameof(weight), weight, null),
    };
}

public enum UixDuration
{
    Fast,
    Normal,
    Slow,
}

/// <summary>Motion tokens: durations in milliseconds and easing names (see <c>UixEasing.Resolve</c>).</summary>
public sealed record UixMotion
{
    public float FastMs { get; init; } = 100f;
    public float NormalMs { get; init; } = 160f;
    public float SlowMs { get; init; } = 260f;

    /// <summary>Default easing for state transitions (CSS keyword or cubic-bezier(...)).</summary>
    public string EasingStandard { get; init; } = "ease-out";

    /// <summary>Easing for larger, more noticeable movements (lift, open/close).</summary>
    public string EasingEmphasized { get; init; } = "cubic-bezier(0.2, 0, 0, 1)";

    /// <summary>Set to false to snap between states (accessibility "reduce motion").</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>
    /// The one gate for continuous motion (STYLE-GUIDE 12, App. A D15, audit MO-01): the spinner, skeleton shimmer, indeterminate
    /// progress and the BetterUIX caret blink run only while this is true; otherwise each draws its static off-state. A method, not a
    /// property, so theme JSON serialization does not emit it.
    /// </summary>
    public bool ContinuousEnabled() => Enabled;

    /// <summary>
    /// Advances a continuous-motion clock (<paramref name="clock"/> seconds) by <paramref name="deltaSeconds"/> while
    /// <see cref="ContinuousEnabled"/>; returns 0 when motion is off (the clock rests at the off-state's phase). NaN / negative deltas do not
    /// advance it.
    /// </summary>
    public float AdvanceContinuous(float clock, float deltaSeconds)
    {
        if (!ContinuousEnabled())
        {
            return 0f;
        }
        return deltaSeconds > 0f && float.IsFinite(deltaSeconds) ? clock + deltaSeconds : clock;
    }

    /// <summary>
    /// A literal functional duration (STYLE-GUIDE 12 deviations: hotbar popup fades, machine gauge smoothing) gated like the tokens:
    /// <paramref name="seconds"/> (at least 0) while motion is on, 0 (snap) when it is off.
    /// </summary>
    public float Gate(float seconds) => Enabled && seconds > 0f ? seconds : 0f;

    public float Seconds(UixDuration duration)
    {
        if (!Enabled)
        {
            return 0f;
        }
        float ms = duration switch
        {
            UixDuration.Fast => FastMs,
            UixDuration.Normal => NormalMs,
            UixDuration.Slow => SlowMs,
            _ => throw new ArgumentOutOfRangeException(nameof(duration), duration, null),
        };
        return Math.Max(0f, ms) / 1000f;
    }
}
