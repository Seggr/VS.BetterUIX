using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// Writes the relevant theme tokens into the public static <see cref="GuiStyle"/> fields so vanilla
/// dialogs composed afterwards pick up the theme's font, colours and radii. Font sizes are left alone
/// on purpose: vanilla layouts are tuned to the vanilla sizes.
/// </summary>
public static class UixGuiStyleBridge
{
    /// <summary>Applies the theme and returns a snapshot that restores the previous values.</summary>
    public static GuiStyleSnapshot Apply(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        GuiStyleSnapshot snapshot = GuiStyleSnapshot.Capture();

        UixColorTokens c = theme.Colors;
        UixTypography t = theme.Typography;

        GuiStyle.StandardFontName = t.FontFamily;
        GuiStyle.DecorativeFontName = t.DecorativeFontFamily;

        GuiStyle.DialogBGRadius = theme.Radii.Lg;
        GuiStyle.ElementBGRadius = theme.Radii.Sm;

        GuiStyle.DialogStrongBgColor = c.Background.ToDoubles();
        GuiStyle.DialogDefaultBgColor = c.Surface.ToDoubles();
        GuiStyle.DialogLightBgColor = c.SurfaceRaised.WithAlpha(Math.Min(c.SurfaceRaised.A, 0.85f)).ToDoubles();
        GuiStyle.DialogBorderColor = c.Border.ToDoubles();
        GuiStyle.DialogHighlightColor = c.Primary.ToDoubles();
        GuiStyle.DialogDefaultTextColor = c.Text.ToDoubles();
        GuiStyle.TitleBarColor = c.SurfaceRaised.WithAlpha(0.6f).ToDoubles();
        // Vanilla slot grids: dark recessed wells like BetterUIX slots (vanilla: pale parchment squares).
        GuiStyle.DialogSlotBackColor = UixSlotStyles.VanillaSlotBack(theme).ToDoubles();
        GuiStyle.DialogSlotFrontColor = UixSlotStyles.VanillaSlotFront(theme).ToDoubles();
        // Hover / highlight glow around vanilla slots (vanilla: green).
        GuiStyle.ActiveSlotColor = UixSlotStyles.VanillaActiveSlot(theme).ToDoubles();

        GuiStyle.ButtonBackColor = c.Secondary.ToDoubles();
        GuiStyle.ButtonTextColor = c.Text.ToDoubles();
        GuiStyle.ActiveButtonTextColor = c.FocusRing.ToDoubles();
        GuiStyle.DisabledTextColor = c.TextMuted.WithAlpha(0.6f).ToDoubles();

        GuiStyle.SuccessTextColor = c.Success.ToDoubles();
        GuiStyle.SuccessTextColorHex = c.Success.WithAlpha(1f).ToHex();
        GuiStyle.ErrorTextColor = c.Danger.ToDoubles();
        GuiStyle.ErrorTextColorHex = c.Danger.WithAlpha(1f).ToHex();
        GuiStyle.WarningTextColor = c.Warning.ToDoubles();
        GuiStyle.LinkTextColor = c.FocusRing.ToDoubles();

        return snapshot;
    }
}

/// <summary>
/// Yield-mode writer of the theme into GuiStyle (feature <see cref="Vanilla.UixCompatFeatures.GuiStyleBridge"/>), field by field. The
/// values present when the first writer of the process is created (at client start, before other mods start) are the vanilla
/// snapshot. On every <see cref="Apply"/> a field is written only while it is still BetterUIX's: its current value is the vanilla
/// snapshot or a value BetterUIX wrote into it earlier in this process, by any writer (<see cref="Vanilla.UixStaticValueOwnership.SameValue"/>).
/// Both are process-wide like GuiStyle itself: a mod that snapshots GuiStyle after our write and restores that snapshot when the
/// session ends (ConfiGUI does) hands our own values to the next session's writer, which must still recognise them as ours.
/// A field another mod changed yields to it for the writer's lifetime: it is neither overwritten nor restored
/// (<see cref="YieldedFields"/>). With <c>force</c> every field is written anyway.
/// Values are compared with their content AT WRITE / CAPTURE TIME (<see cref="Vanilla.UixStaticValueOwnership.Snapshot"/>): vanilla
/// writes into some GuiStyle arrays in place (<see cref="ListMenuHoverAlpha"/>), which changes the instance we wrote and remembered
/// but not a copy another mod snapshotted earlier and restores later; both the mutated instance and that copy are still ours.
/// </summary>
public sealed class UixGuiStyleWriter
{
    /// <summary>
    /// The alpha vanilla's <c>GuiElementListMenu</c> (every dropdown's list) writes into <c>GuiStyle.DialogHighlightColor[3]</c> in place
    /// when it composes its hover texture. <c>DialogHighlightColor</c> with this alpha and otherwise a value we know is still ours.
    /// </summary>
    public const double ListMenuHoverAlpha = 0.5;

    /// <summary>The vanilla instances (restored as they are; vanilla may have written into them since, see <see cref="vanillaContent"/>).</summary>
    private static Dictionary<string, object?>? vanilla;

    /// <summary>The vanilla values' content at capture time (copies). Reset together with <see cref="vanilla"/>.</summary>
    private static Dictionary<string, object?> vanillaContent = new(StringComparer.Ordinal);

    /// <summary>
    /// Every value BetterUIX wrote per field in this process (all writers, all sessions, theme switches included; content-deduplicated).
    /// Kept across <see cref="Restore"/> and writer instances: GuiStyle outlives a game session, so a value we wrote in an earlier
    /// session (and another mod restored afterwards) is still ours. Holds copies (content at write time). Reset together with
    /// <see cref="vanilla"/>.
    /// </summary>
    private static readonly Dictionary<string, List<object?>> writtenInProcess = new(StringComparer.Ordinal);

    private readonly List<string> yielded = new();

    public UixGuiStyleWriter()
    {
        CaptureVanilla();
    }

    /// <summary>
    /// Takes the process's vanilla snapshot now unless a writer already did (a no-op afterwards). Lets the theme host read vanilla's
    /// fonts (<see cref="VanillaStandardFontName"/>) before the first write.
    /// </summary>
    public static void CaptureVanilla()
    {
        if (vanilla is null)
        {
            vanilla = Capture();
            vanillaContent = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object?> pair in vanilla)
            {
                vanillaContent[pair.Key] = Vanilla.UixStaticValueOwnership.Snapshot(pair.Value);
            }
            writtenInProcess.Clear();
        }
    }

    /// <summary>GuiStyle.StandardFontName as vanilla set it (the process snapshot), null before <see cref="CaptureVanilla"/>.</summary>
    public static string? VanillaStandardFontName => vanilla?[nameof(GuiStyle.StandardFontName)] as string;

    /// <summary>GuiStyle.DecorativeFontName as vanilla set it (the process snapshot), null before <see cref="CaptureVanilla"/>.</summary>
    public static string? VanillaDecorativeFontName => vanilla?[nameof(GuiStyle.DecorativeFontName)] as string;

    /// <summary>The GuiStyle field names this writer leaves to another mod, in field order of first detection.</summary>
    public IReadOnlyList<string> YieldedFields => yielded;

    /// <summary>
    /// Writes <paramref name="theme"/>'s values (null: restores the vanilla snapshot) into every field still owned (or every field with
    /// <paramref name="force"/>). Returns the fields that yielded during this call.
    /// </summary>
    public IReadOnlyList<string> Apply(UixTheme? theme, bool force = false)
    {
        Dictionary<string, object?>? values = theme is null ? null : ThemeValues(theme);
        var newlyYielded = new List<string>();
        foreach (Field field in Fields)
        {
            if (!force && !Owns(field, newlyYielded))
            {
                continue;
            }
            object? target = values is null ? vanilla![field.Name] : values[field.Name];
            field.Set(target);
            if (values is not null)
            {
                Remember(field.Name, target);
            }
        }
        return newlyYielded;
    }

    /// <summary>Detects fields another mod changed since the last write (without writing); returns the newly yielded ones.</summary>
    public IReadOnlyList<string> Check()
    {
        var newlyYielded = new List<string>();
        foreach (Field field in Fields)
        {
            Owns(field, newlyYielded);
        }
        return newlyYielded;
    }

    /// <summary>Restores the vanilla snapshot into every field still owned (another mod's values stay).</summary>
    public void Restore() => Apply(null);

    /// <summary>
    /// Between sessions (no writer applying a theme): puts the vanilla snapshot back into every field that still holds a value
    /// BetterUIX wrote in this process (any writer, any session; <see cref="Vanilla.UixStaticValueOwnership.SameValueOrMutatedAlpha"/>,
    /// so <c>DialogHighlightColor</c> with vanilla's list-menu alpha counts too). Fields already holding the vanilla value and fields
    /// holding another mod's value are left untouched. Needed because a mod that snapshotted GuiStyle after our write and restores that
    /// snapshot when the session ends (ConfiGUI) does so after our own <see cref="Restore"/>, handing our theme to the vanilla menu
    /// screens. Process-wide like the ownership history; a no-op (empty) before the first writer captured the vanilla snapshot.
    /// Returns the names of the fields reset, in field order.
    /// </summary>
    public static IReadOnlyList<string> RestoreOursToVanilla()
    {
        if (vanilla is null)
        {
            return Array.Empty<string>();
        }
        var reset = new List<string>();
        foreach (Field field in Fields)
        {
            object? current = field.Get();
            if (Vanilla.UixStaticValueOwnership.SameValueOrMutatedAlpha(current, vanilla[field.Name], field.MutatedAlpha)
                || Vanilla.UixStaticValueOwnership.SameValueOrMutatedAlpha(current, vanillaContent[field.Name], field.MutatedAlpha)
                || !WrittenByUs(field, current))
            {
                continue;
            }
            field.Set(vanilla[field.Name]);
            reset.Add(field.Name);
        }
        return reset;
    }

    private bool Owns(Field field, List<string> newlyYielded)
    {
        if (yielded.Contains(field.Name))
        {
            return false;
        }
        object? current = field.Get();
        if (Vanilla.UixStaticValueOwnership.SameValueOrMutatedAlpha(current, vanilla![field.Name], field.MutatedAlpha)
            || Vanilla.UixStaticValueOwnership.SameValueOrMutatedAlpha(current, vanillaContent[field.Name], field.MutatedAlpha)
            || WrittenByUs(field, current))
        {
            return true;
        }
        yielded.Add(field.Name);
        newlyYielded.Add(field.Name);
        return false;
    }

    private static bool WrittenByUs(Field field, object? current)
    {
        if (!writtenInProcess.TryGetValue(field.Name, out List<object?>? values))
        {
            return false;
        }
        foreach (object? value in values)
        {
            if (Vanilla.UixStaticValueOwnership.SameValueOrMutatedAlpha(current, value, field.MutatedAlpha))
            {
                return true;
            }
        }
        return false;
    }

    private static void Remember(string name, object? written)
    {
        object? value = Vanilla.UixStaticValueOwnership.Snapshot(written);
        if (!writtenInProcess.TryGetValue(name, out List<object?>? values))
        {
            values = new List<object?>();
            writtenInProcess[name] = values;
        }
        foreach (object? known in values)
        {
            if (Vanilla.UixStaticValueOwnership.SameValue(known, value))
            {
                return;
            }
        }
        values.Add(value);
    }

    private static Dictionary<string, object?> Capture()
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (Field field in Fields)
        {
            values[field.Name] = field.Get();
        }
        return values;
    }

    /// <summary>The values <see cref="UixGuiStyleBridge.Apply"/> writes for <paramref name="theme"/>, by GuiStyle field name.</summary>
    private static Dictionary<string, object?> ThemeValues(UixTheme theme)
    {
        UixColorTokens c = theme.Colors;
        UixTypography t = theme.Typography;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            [nameof(GuiStyle.StandardFontName)] = t.FontFamily,
            [nameof(GuiStyle.DecorativeFontName)] = t.DecorativeFontFamily,
            [nameof(GuiStyle.DialogBGRadius)] = (double)theme.Radii.Lg,
            [nameof(GuiStyle.ElementBGRadius)] = (double)theme.Radii.Sm,
            [nameof(GuiStyle.DialogStrongBgColor)] = c.Background.ToDoubles(),
            [nameof(GuiStyle.DialogDefaultBgColor)] = c.Surface.ToDoubles(),
            [nameof(GuiStyle.DialogLightBgColor)] = c.SurfaceRaised.WithAlpha(Math.Min(c.SurfaceRaised.A, 0.85f)).ToDoubles(),
            [nameof(GuiStyle.DialogBorderColor)] = c.Border.ToDoubles(),
            [nameof(GuiStyle.DialogHighlightColor)] = c.Primary.ToDoubles(),
            [nameof(GuiStyle.DialogDefaultTextColor)] = c.Text.ToDoubles(),
            [nameof(GuiStyle.TitleBarColor)] = c.SurfaceRaised.WithAlpha(0.6f).ToDoubles(),
            [nameof(GuiStyle.DialogSlotBackColor)] = UixSlotStyles.VanillaSlotBack(theme).ToDoubles(),
            [nameof(GuiStyle.DialogSlotFrontColor)] = UixSlotStyles.VanillaSlotFront(theme).ToDoubles(),
            [nameof(GuiStyle.ActiveSlotColor)] = UixSlotStyles.VanillaActiveSlot(theme).ToDoubles(),
            [nameof(GuiStyle.ButtonBackColor)] = c.Secondary.ToDoubles(),
            [nameof(GuiStyle.ButtonTextColor)] = c.Text.ToDoubles(),
            [nameof(GuiStyle.ActiveButtonTextColor)] = c.FocusRing.ToDoubles(),
            [nameof(GuiStyle.DisabledTextColor)] = c.TextMuted.WithAlpha(0.6f).ToDoubles(),
            [nameof(GuiStyle.SuccessTextColor)] = c.Success.ToDoubles(),
            [nameof(GuiStyle.SuccessTextColorHex)] = c.Success.WithAlpha(1f).ToHex(),
            [nameof(GuiStyle.ErrorTextColor)] = c.Danger.ToDoubles(),
            [nameof(GuiStyle.ErrorTextColorHex)] = c.Danger.WithAlpha(1f).ToHex(),
            [nameof(GuiStyle.WarningTextColor)] = c.Warning.ToDoubles(),
            [nameof(GuiStyle.LinkTextColor)] = c.FocusRing.ToDoubles(),
        };
    }

    /// <param name="MutatedAlpha">The alpha vanilla writes into this field's array in place (<see cref="ListMenuHoverAlpha"/>), or null.</param>
    private sealed record Field(string Name, Func<object?> Get, Action<object?> Set, double? MutatedAlpha = null);

    /// <summary>The GuiStyle statics the bridge writes (same set as <see cref="GuiStyleSnapshot"/>).</summary>
    private static readonly Field[] Fields =
    {
        new(nameof(GuiStyle.StandardFontName), () => GuiStyle.StandardFontName, v => GuiStyle.StandardFontName = (string)v!),
        new(nameof(GuiStyle.DecorativeFontName), () => GuiStyle.DecorativeFontName, v => GuiStyle.DecorativeFontName = (string)v!),
        new(nameof(GuiStyle.DialogBGRadius), () => GuiStyle.DialogBGRadius, v => GuiStyle.DialogBGRadius = (double)v!),
        new(nameof(GuiStyle.ElementBGRadius), () => GuiStyle.ElementBGRadius, v => GuiStyle.ElementBGRadius = (double)v!),
        new(nameof(GuiStyle.DialogStrongBgColor), () => GuiStyle.DialogStrongBgColor, v => GuiStyle.DialogStrongBgColor = (double[])v!),
        new(nameof(GuiStyle.DialogDefaultBgColor), () => GuiStyle.DialogDefaultBgColor, v => GuiStyle.DialogDefaultBgColor = (double[])v!),
        new(nameof(GuiStyle.DialogLightBgColor), () => GuiStyle.DialogLightBgColor, v => GuiStyle.DialogLightBgColor = (double[])v!),
        new(nameof(GuiStyle.DialogBorderColor), () => GuiStyle.DialogBorderColor, v => GuiStyle.DialogBorderColor = (double[])v!),
        new(nameof(GuiStyle.DialogHighlightColor), () => GuiStyle.DialogHighlightColor, v => GuiStyle.DialogHighlightColor = (double[])v!,
            ListMenuHoverAlpha),
        new(nameof(GuiStyle.DialogDefaultTextColor), () => GuiStyle.DialogDefaultTextColor, v => GuiStyle.DialogDefaultTextColor = (double[])v!),
        new(nameof(GuiStyle.TitleBarColor), () => GuiStyle.TitleBarColor, v => GuiStyle.TitleBarColor = (double[])v!),
        new(nameof(GuiStyle.DialogSlotBackColor), () => GuiStyle.DialogSlotBackColor, v => GuiStyle.DialogSlotBackColor = (double[])v!),
        new(nameof(GuiStyle.DialogSlotFrontColor), () => GuiStyle.DialogSlotFrontColor, v => GuiStyle.DialogSlotFrontColor = (double[])v!),
        new(nameof(GuiStyle.ActiveSlotColor), () => GuiStyle.ActiveSlotColor, v => GuiStyle.ActiveSlotColor = (double[])v!),
        new(nameof(GuiStyle.ButtonBackColor), () => GuiStyle.ButtonBackColor, v => GuiStyle.ButtonBackColor = (double[])v!),
        new(nameof(GuiStyle.ButtonTextColor), () => GuiStyle.ButtonTextColor, v => GuiStyle.ButtonTextColor = (double[])v!),
        new(nameof(GuiStyle.ActiveButtonTextColor), () => GuiStyle.ActiveButtonTextColor, v => GuiStyle.ActiveButtonTextColor = (double[])v!),
        new(nameof(GuiStyle.DisabledTextColor), () => GuiStyle.DisabledTextColor, v => GuiStyle.DisabledTextColor = (double[])v!),
        new(nameof(GuiStyle.SuccessTextColor), () => GuiStyle.SuccessTextColor, v => GuiStyle.SuccessTextColor = (double[])v!),
        new(nameof(GuiStyle.SuccessTextColorHex), () => GuiStyle.SuccessTextColorHex, v => GuiStyle.SuccessTextColorHex = (string)v!),
        new(nameof(GuiStyle.ErrorTextColor), () => GuiStyle.ErrorTextColor, v => GuiStyle.ErrorTextColor = (double[])v!),
        new(nameof(GuiStyle.ErrorTextColorHex), () => GuiStyle.ErrorTextColorHex, v => GuiStyle.ErrorTextColorHex = (string)v!),
        new(nameof(GuiStyle.WarningTextColor), () => GuiStyle.WarningTextColor, v => GuiStyle.WarningTextColor = (double[])v!),
        new(nameof(GuiStyle.LinkTextColor), () => GuiStyle.LinkTextColor, v => GuiStyle.LinkTextColor = (double[])v!),
    };
}

/// <summary>A copy of the GuiStyle fields that <see cref="UixGuiStyleBridge"/> overwrites.</summary>
public sealed class GuiStyleSnapshot
{
    private string standardFontName = "";
    private string decorativeFontName = "";
    private double dialogBgRadius;
    private double elementBgRadius;
    private double[] dialogStrongBgColor = Array.Empty<double>();
    private double[] dialogDefaultBgColor = Array.Empty<double>();
    private double[] dialogLightBgColor = Array.Empty<double>();
    private double[] dialogBorderColor = Array.Empty<double>();
    private double[] dialogHighlightColor = Array.Empty<double>();
    private double[] dialogDefaultTextColor = Array.Empty<double>();
    private double[] titleBarColor = Array.Empty<double>();
    private double[] dialogSlotBackColor = Array.Empty<double>();
    private double[] dialogSlotFrontColor = Array.Empty<double>();
    private double[] activeSlotColor = Array.Empty<double>();
    private double[] buttonBackColor = Array.Empty<double>();
    private double[] buttonTextColor = Array.Empty<double>();
    private double[] activeButtonTextColor = Array.Empty<double>();
    private double[] disabledTextColor = Array.Empty<double>();
    private double[] successTextColor = Array.Empty<double>();
    private string successTextColorHex = "";
    private double[] errorTextColor = Array.Empty<double>();
    private string errorTextColorHex = "";
    private double[] warningTextColor = Array.Empty<double>();
    private double[] linkTextColor = Array.Empty<double>();

    private GuiStyleSnapshot() { }

    public static GuiStyleSnapshot Capture() => new()
    {
        standardFontName = GuiStyle.StandardFontName,
        decorativeFontName = GuiStyle.DecorativeFontName,
        dialogBgRadius = GuiStyle.DialogBGRadius,
        elementBgRadius = GuiStyle.ElementBGRadius,
        dialogStrongBgColor = GuiStyle.DialogStrongBgColor,
        dialogDefaultBgColor = GuiStyle.DialogDefaultBgColor,
        dialogLightBgColor = GuiStyle.DialogLightBgColor,
        dialogBorderColor = GuiStyle.DialogBorderColor,
        dialogHighlightColor = GuiStyle.DialogHighlightColor,
        dialogDefaultTextColor = GuiStyle.DialogDefaultTextColor,
        titleBarColor = GuiStyle.TitleBarColor,
        dialogSlotBackColor = GuiStyle.DialogSlotBackColor,
        dialogSlotFrontColor = GuiStyle.DialogSlotFrontColor,
        activeSlotColor = GuiStyle.ActiveSlotColor,
        buttonBackColor = GuiStyle.ButtonBackColor,
        buttonTextColor = GuiStyle.ButtonTextColor,
        activeButtonTextColor = GuiStyle.ActiveButtonTextColor,
        disabledTextColor = GuiStyle.DisabledTextColor,
        successTextColor = GuiStyle.SuccessTextColor,
        successTextColorHex = GuiStyle.SuccessTextColorHex,
        errorTextColor = GuiStyle.ErrorTextColor,
        errorTextColorHex = GuiStyle.ErrorTextColorHex,
        warningTextColor = GuiStyle.WarningTextColor,
        linkTextColor = GuiStyle.LinkTextColor,
    };

    public void Restore()
    {
        GuiStyle.StandardFontName = standardFontName;
        GuiStyle.DecorativeFontName = decorativeFontName;
        GuiStyle.DialogBGRadius = dialogBgRadius;
        GuiStyle.ElementBGRadius = elementBgRadius;
        GuiStyle.DialogStrongBgColor = dialogStrongBgColor;
        GuiStyle.DialogDefaultBgColor = dialogDefaultBgColor;
        GuiStyle.DialogLightBgColor = dialogLightBgColor;
        GuiStyle.DialogBorderColor = dialogBorderColor;
        GuiStyle.DialogHighlightColor = dialogHighlightColor;
        GuiStyle.DialogDefaultTextColor = dialogDefaultTextColor;
        GuiStyle.TitleBarColor = titleBarColor;
        GuiStyle.DialogSlotBackColor = dialogSlotBackColor;
        GuiStyle.DialogSlotFrontColor = dialogSlotFrontColor;
        GuiStyle.ActiveSlotColor = activeSlotColor;
        GuiStyle.ButtonBackColor = buttonBackColor;
        GuiStyle.ButtonTextColor = buttonTextColor;
        GuiStyle.ActiveButtonTextColor = activeButtonTextColor;
        GuiStyle.DisabledTextColor = disabledTextColor;
        GuiStyle.SuccessTextColor = successTextColor;
        GuiStyle.SuccessTextColorHex = successTextColorHex;
        GuiStyle.ErrorTextColor = errorTextColor;
        GuiStyle.ErrorTextColorHex = errorTextColorHex;
        GuiStyle.WarningTextColor = warningTextColor;
        GuiStyle.LinkTextColor = linkTextColor;
    }
}
