using System;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>
/// Composes the BetterUIX version of A Culinary Artillery's mixing bowl dialog (<c>ACulinaryArtillery.GuiDialogBlockEntityMixingBowl</c>,
/// built against ACA 2.0.0-dev.33, <see cref="UixMixingBowlCompat.BuiltAgainstVersion"/>) into the dialog's <c>SingleComposer</c> under ACA's
/// composer key, like the quern (<see cref="UixMachineDialogs.ComposeQuern"/>). ACA's element keys stay, with castable types, because ACA's
/// <c>Update</c> and <c>OnGuiClosed</c> read them: <c>"outputText"</c> is a hidden <see cref="UixDynamicTextSink"/> ACA writes the recipe
/// text into (shown by the <see cref="UixRecipePreview"/> well), <c>"symbolDrawer"</c> the themed progress arrow
/// (<see cref="UixMachineSymbols"/>, a <see cref="GuiElementCustomDraw"/>, reading ACA's private mix times), <c>"inputSlot"</c> /
/// <c>"outputslot"</c> / <c>"ingredSlots"</c> <see cref="UixItemSlotGrid"/>s sending through ACA's private <c>SendInvPacket</c>. The empty pot
/// slot shows a cooking pot hint and a "Cooking container" tooltip (<see cref="UixSlotHint"/>). Geometry: <see cref="UixMixingBowlLayout"/>.
/// Called by <see cref="MixingBowlDialogPatch"/>; any exception propagates to it (it falls back to ACA's dialog).
/// </summary>
internal static class UixMixingBowlDialog
{
    public const string PreviewKey = "betteruix-recipepreview";

    // Lang keys (BetterUIX's lang file).
    public const string EmptyLangKey = "betteruix:mixingbowl-empty";
    public const string LockedLangKey = "betteruix:mixingbowl-locked";
    public const string PotHintLangKey = "betteruix:mixingbowl-pot-hint";

    private static FieldInfo? grindTimeField;
    private static FieldInfo? maxGrindTimeField;
    private static MethodInfo? sendMethod;

    /// <summary>
    /// Resolves ACA's private members on <paramref name="dialogType"/>; returns the first missing one (for the log line) or null when all
    /// were found. Called once when the patch is applied.
    /// </summary>
    public static string? Bind(Type dialogType)
    {
        grindTimeField = AccessTools.DeclaredField(dialogType, UixMixingBowlCompat.GrindTimeFieldName);
        maxGrindTimeField = AccessTools.DeclaredField(dialogType, UixMixingBowlCompat.MaxGrindTimeFieldName);
        sendMethod = AccessTools.DeclaredMethod(dialogType, UixMixingBowlCompat.SendPacketMethodName, new[] { typeof(object) });
        if (grindTimeField is null || grindTimeField.FieldType != typeof(float))
        {
            return "float field " + UixMixingBowlCompat.GrindTimeFieldName;
        }
        if (maxGrindTimeField is null || maxGrindTimeField.FieldType != typeof(float))
        {
            return "float field " + UixMixingBowlCompat.MaxGrindTimeFieldName;
        }
        if (sendMethod is null || sendMethod.ReturnType != typeof(void))
        {
            return "method void " + UixMixingBowlCompat.SendPacketMethodName + "(object)";
        }
        return null;
    }

    /// <summary>Forgets the resolved members (host disposal).</summary>
    public static void Reset()
    {
        grindTimeField = null;
        maxGrindTimeField = null;
        sendMethod = null;
    }

    public static void Compose(GuiDialogBlockEntity dialog, ICoreClientAPI capi, ElementBounds vanillaBounds, Action<Exception> log)
    {
        if (grindTimeField is null || maxGrindTimeField is null || sendMethod is null)
        {
            throw new InvalidOperationException("A Culinary Artillery's mixing bowl members are not bound.");
        }
        InventoryBase inv = dialog.Inventory;
        if (inv.Count < UixMixingBowlCompat.FirstIngredientSlotId + UixMixingBowlCompat.IngredientSlotCount)
        {
            throw new InvalidOperationException($"The mixing bowl inventory has {inv.Count} slots; expected 8.");
        }
        Action<object> send = UixMachineDialogs.Bind<Action<object>>(dialog, sendMethod);
        FieldInfo grind = grindTimeField;
        FieldInfo maxGrind = maxGrindTimeField;
        UixMixingBowlGeometry l = UixMixingBowlLayout.Compute();
        // ACA's composer carries its cached recipe text (globalOutputText): keep it until ACA's next Update.
        string text = UixMachineDialogs.TextOf(dialog.SingleComposer, UixMixingBowlCompat.OutputTextKey);
        // Localised strings are resolved here, at compose time (Lang loading order, language switches).
        string lockedPrefix = Lang.Get(UixMixingBowlCompat.LockedLangKey);
        string errorTemplate = UixLang.Template(UixMixingBowlCompat.RecipeErrorLangKey, UixMixingBowlCompat.RecipeErrorFallback);
        string emptyText = UixLang.Template(EmptyLangKey, "Add ingredients");
        string lockedText = UixLang.Template(LockedLangKey, "Locked");
        string potHint = UixLang.Template(PotHintLangKey, "Cooking container");

        // max 0 (nothing mixing) gives 0 (UixMachineGauges.Fraction); ACA's own arrow divides by it unguarded.
        float MixFraction() => UixMachineGauges.Fraction((float)(grind.GetValue(dialog) ?? 0f), (float)(maxGrind.GetValue(dialog) ?? 0f));

        GuiComposer composer = UixMachineDialogs.BeginShell(dialog, capi, vanillaBounds, l.Width, l.Height, dialog.DialogTitle, log);
        var sink = new UixDynamicTextSink(capi, text);
        composer.AddInteractiveElement(sink, UixMixingBowlCompat.OutputTextKey);
        composer.AddInteractiveElement(new UixRecipePreview(capi, UixMachineDialogs.Bounds(l.Preview), () => sink.Text,
            raw => UixMixingBowlCompat.ParsePreview(raw, lockedPrefix, errorTemplate), emptyText, lockedText), PreviewKey);
        composer.AddUixItemSlotGrid(inv, send, UixMixingBowlLayout.IngredientColumns, UixMixingBowlCompat.IngredientSlotIds(),
            UixMachineDialogs.Bounds(l.IngredientSlots), UixMixingBowlCompat.IngredientSlotsKey);
        composer.AddInteractiveElement(UixMachineSymbols.Create(capi, UixMachineDialogs.Bounds(l.Progress), new[]
        {
            new UixMachineGauge(UixMachineGaugeKind.ProgressArrow, l.Progress with { X = 0f, Y = 0f }, MixFraction),
        }, log), UixMixingBowlCompat.SymbolDrawerKey);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { UixMixingBowlCompat.PotSlotId }, UixMachineDialogs.Bounds(l.PotSlot),
            UixMixingBowlCompat.InputSlotKey);
        composer.GetUixItemSlotGrid(UixMixingBowlCompat.InputSlotKey).EmptySlotHint = new UixSlotHint(UixIcon.CookingPot, potHint);
        composer.AddUixItemSlotGrid(inv, send, 1, new[] { UixMixingBowlCompat.OutputSlotId }, UixMachineDialogs.Bounds(l.OutputSlot),
            UixMixingBowlCompat.OutputSlotKey);
        UixMachineDialogs.Finish(dialog, capi, composer, inv);
    }
}
