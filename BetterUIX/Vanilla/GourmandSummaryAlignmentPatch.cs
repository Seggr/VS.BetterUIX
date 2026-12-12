using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Compat;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Workaround for ANOTHER mod's bug (<see cref="ModCompat"/> rules; config <see cref="UixVanillaUiConfig.FixGourmandSummaryAlignment"/>).
/// <para>
/// Found in Gourmand 1.9.7: <c>Gourmand.Gui.GourmandTab.AddGourmandSummary(List&lt;RichTextComponentBase&gt; components, ...)</c>
/// appends a two-column summary table to the character tab's rich text, one description <see cref="RichTextComponent"/> and one value
/// <see cref="RichTextComponent"/> (text ending in a line break) per row. It aligns the value column by adding
/// <c>widest - width + 10</c> to each description's <see cref="RichTextComponentBase.PaddingRight"/>, where the widths come from
/// <c>CairoFont.GetTextExtents</c> (device pixels) but PaddingRight is unscaled (<c>RichTextComponent.CalcBounds</c> applies
/// <c>GuiElement.scaled</c>), so at GUI scale g each value is off by (g - 1) x (widest - width) device pixels.
/// </para>
/// <para>
/// A prefix remembers the list's count, a postfix takes exactly the components the method appended, checks they have the 1.9.7
/// shape (an even number, description / value pairs of plain <see cref="RichTextComponent"/>s sharing one font, values ending in a
/// line break), re-measures each description with its own font (what Gourmand measured) and rewrites only the descriptions'
/// PaddingRight to the scaled value (<see cref="UixGourmandSummaryPadding"/>; it also refuses paddings that do not fit the buggy
/// formula, so a fixed Gourmand is left alone). Anything unexpected changes nothing (logged once). At GUI scale 1 nothing changes and
/// <see cref="ModCompat.Used"/> is not called. Patched only while Gourmand is loaded; the target is found by name (no compile-time
/// dependency on Gourmand); a missing target logs and skips.
/// </para>
/// </summary>
internal static class GourmandSummaryAlignmentPatch
{
    public const string Name = "Gourmand summary alignment workaround";

    /// <summary>Gourmand's modinfo id.</summary>
    public const string GourmandModId = "gourmand";

    private const string TabTypeName = "Gourmand.Gui.GourmandTab";
    private const string SummaryMethodName = "AddGourmandSummary";

    /// <summary>Sanity cap on the appended components (1.9.7 appends 10: five rows).</summary>
    private const int MaxAppended = 64;

    /// <summary>Found in Gourmand 1.9.7 (GourmandTab.AddGourmandSummary).</summary>
    internal static readonly UixWorkaround Workaround = new(
        Id: "gourmand-summary-padding-scale",
        OffendingModId: GourmandModId,
        FoundInVersion: "1.9.7",
        TheirMistake: "GourmandTab.AddGourmandSummary measures the summary descriptions with CairoFont.GetTextExtents (device pixels, "
            + "already multiplied by the GUI scale) and adds that difference to RichTextComponent.PaddingRight, which is unscaled "
            + "(CalcBounds applies GuiElement.scaled), so the value column is misaligned at any GUI scale other than 1; the fix is "
            + "(widest - field.Width) divided by the GUI scale, plus descToValueSpace",
        OurWorkaround: "rescaled the PaddingRight of the character tab summary descriptions to unscaled units so the value column lines up");

    private static bool failed;
    private static bool loggedShape;

    /// <summary>Patches Gourmand's summary builder; null (logged) when Gourmand is not loaded or the method is not the expected one.</summary>
    public static MethodBase? Apply(Harmony harmony, ILogger logger, ICoreClientAPI api)
    {
        failed = false;
        loggedShape = false;
        if (!ModCompat.IsActive(GourmandModId))
        {
            return null;
        }
        Type? tab = FindTabType(api);
        MethodInfo? method = tab is null ? null : AccessTools.DeclaredMethod(tab, SummaryMethodName);
        if (method is null)
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2} was not found in Gourmand; its summary stays as Gourmand draws it.",
                Name, TabTypeName, SummaryMethodName);
            return null;
        }
        ParameterInfo[] parameters = method.GetParameters();
        if (method.IsStatic || method.ReturnType != typeof(void) || parameters.Length == 0
            || parameters[0].ParameterType != typeof(List<RichTextComponentBase>))
        {
            logger.Warning("[BetterUIX] {0}: {1}.{2} has an unexpected signature ({3}); its summary stays as Gourmand draws it.",
                Name, TabTypeName, SummaryMethodName, method);
            return null;
        }
        harmony.Patch(method,
            prefix: new HarmonyMethod(typeof(GourmandSummaryAlignmentPatch), nameof(Prefix)),
            postfix: new HarmonyMethod(typeof(GourmandSummaryAlignmentPatch), nameof(Postfix)));
        return method;
    }

    /// <summary>Remembers how many components the list held before Gourmand appended its summary.</summary>
    public static void Prefix(List<RichTextComponentBase>? __0, out int __state)
    {
        __state = __0?.Count ?? -1;
    }

    /// <summary>Rescales the PaddingRight of the description components the method appended (see the class summary).</summary>
    public static void Postfix(List<RichTextComponentBase>? __0, int __state)
    {
        if (failed || __0 is null || __state < 0)
        {
            return;
        }
        try
        {
            Correct(__0, __state);
        }
        catch (Exception ex)
        {
            failed = true;
            VanillaUiHost.Current?.Logger.Warning(
                "[BetterUIX] {0} failed and is off for this session (Gourmand's own layout): {1}", Name, ex);
        }
    }

    private static void Correct(List<RichTextComponentBase> components, int before)
    {
        int appended = components.Count - before;
        if (appended == 0)
        {
            // Another prefix skipped the original: nothing was appended.
            return;
        }
        if (appended < 2 || appended % 2 != 0 || appended > MaxAppended)
        {
            UnexpectedShape($"{appended} components appended");
            return;
        }
        int rows = appended / 2;
        var descriptions = new RichTextComponent[rows];
        var paddings = new double[rows];
        var widths = new double[rows];
        CairoFont? font = null;
        for (int row = 0; row < rows; row++)
        {
            RichTextComponentBase desc = components[before + 2 * row];
            RichTextComponentBase value = components[before + 2 * row + 1];
            if (desc is not RichTextComponent d || d.GetType() != typeof(RichTextComponent)
                || value is not RichTextComponent v || v.GetType() != typeof(RichTextComponent)
                || d.Font is null || string.IsNullOrEmpty(d.DisplayText) || d.DisplayText.Contains('\n')
                || v.DisplayText is null || !v.DisplayText.EndsWith('\n'))
            {
                UnexpectedShape($"row {row} is not a description / value pair of plain rich text components");
                return;
            }
            font ??= d.Font;
            if (!ReferenceEquals(font, d.Font))
            {
                UnexpectedShape($"row {row} uses another font");
                return;
            }
            descriptions[row] = d;
            paddings[row] = d.PaddingRight;
            // Same font and same metric as Gourmand 1.9.7 (font.GetTextExtents(field.Description).Width). DisplayText is the
            // description with its leading / trailing spaces moved into the paddings by the constructor; TextExtents.Width is the ink
            // extent, which spaces at either end do not change, so the width equals Gourmand's.
            widths[row] = d.Font.GetTextExtents(d.DisplayText).Width;
        }

        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        if (!UixGourmandSummaryPadding.ScaleNeedsCorrection(scale))
        {
            return;
        }
        // The space width RichTextComponent's constructor added per trailing space (same font, same formula as vanilla 1.22.7).
        double spaceWidth = UixGourmandSummaryPadding.SpaceWidth(font!.GetTextExtents("a b").Width, font.GetTextExtents("ab").Width, scale);
        UixGourmandPaddingOutcome outcome = UixGourmandSummaryPadding.TryCorrect(paddings, widths, scale, spaceWidth, out double[]? corrected);
        switch (outcome)
        {
            case UixGourmandPaddingOutcome.UnexpectedShape:
                UnexpectedShape("the description paddings or widths are not usable numbers");
                return;
            case UixGourmandPaddingOutcome.PaddingBelowBuggyFormula:
                UnexpectedShape("a description's padding is smaller than Gourmand 1.9.7's unscaled formula gives; "
                    + "this Gourmand probably scales it correctly already");
                return;
            case UixGourmandPaddingOutcome.UnexplainedPadding:
                UnexpectedShape("a description's padding differs from Gourmand 1.9.7's formula by something other than trailing spaces; "
                    + "Gourmand's summary layout changed");
                return;
            case UixGourmandPaddingOutcome.Corrected when corrected is not null:
                break;
            default:
                return;
        }
        for (int row = 0; row < rows; row++)
        {
            descriptions[row].PaddingRight = corrected[row];
        }
        ModCompat.Used(Workaround);
    }

    private static void UnexpectedShape(string why)
    {
        if (loggedShape)
        {
            return;
        }
        loggedShape = true;
        VanillaUiHost.Current?.Logger.Notification(
            "[BetterUIX] {0}: Gourmand's summary is not laid out as in Gourmand 1.9.7 ({1}); left unchanged.", Name, why);
    }

    /// <summary>The GourmandTab type from Gourmand's own assembly (its mod systems), else any loaded assembly.</summary>
    private static Type? FindTabType(ICoreClientAPI api)
    {
        try
        {
            if (api.ModLoader.GetMod(GourmandModId) is { } mod)
            {
                foreach (ModSystem system in mod.Systems)
                {
                    if (system.GetType().Assembly.GetType(TabTypeName, throwOnError: false) is { } type)
                    {
                        return type;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Fall through to the name lookup.
        }
        return AccessTools.TypeByName(TabTypeName);
    }
}
