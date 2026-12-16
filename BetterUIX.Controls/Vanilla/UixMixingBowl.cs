using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>Layout of the BetterUIX mixing bowl dialog (A Culinary Artillery); dialog-relative, unscaled.</summary>
/// <param name="Width">Dialog width.</param>
/// <param name="Height">Dialog height.</param>
/// <param name="Preview">The recipe preview well (ACA's "outputText").</param>
/// <param name="IngredientSlots">The 6 x 1 ingredient slot grid (ACA's "ingredSlots", inventory slots 2..7).</param>
/// <param name="PotSlot">The cooking container slot (ACA's "inputSlot", inventory slot 0).</param>
/// <param name="OutputSlot">The output slot (ACA's "outputslot", inventory slot 1).</param>
/// <param name="Progress">The mixing progress arrow (ACA's "symbolDrawer"), between the pot and the output slot.</param>
public readonly record struct UixMixingBowlGeometry(float Width, float Height, UixRect Preview, UixRect IngredientSlots, UixRect PotSlot,
    UixRect OutputSlot, UixRect Progress);

/// <summary>
/// Pure geometry of the BetterUIX mixing bowl dialog on the compact machine frame (<see cref="UixMachineDialogLayout"/>: padding, content
/// top, slot pitch): the recipe preview well across the ingredient row, the 6 ingredient slots below it, and below those the pot slot,
/// the progress arrow and the output slot, the pot under ingredient column <see cref="PotColumn"/> and the output under column
/// <see cref="OutputColumn"/> (ACA, like vanilla's quern, puts them at x 0 and 153 under a left-aligned row).
/// </summary>
public static class UixMixingBowlLayout
{
    /// <summary>Ingredient slot columns (ACA: one row of 6).</summary>
    public const int IngredientColumns = 6;

    /// <summary>Ingredient column the pot slot sits under.</summary>
    public const int PotColumn = 1;

    /// <summary>Ingredient column the output slot sits under.</summary>
    public const int OutputColumn = 4;

    /// <summary>Height of the recipe preview well (two lines of sm text plus its padding; ACA reserved 100 for the text).</summary>
    public const float PreviewHeight = 56f;

    /// <summary>Gap between the preview well and the ingredient row.</summary>
    public const float PreviewGap = 8f;

    /// <summary>Gap between the ingredient row and the pot / output row (ACA adds 10 to the ingredient grid height).</summary>
    public const float MachineRowGap = 10f;

    /// <summary>Gap between the progress arrow and the slots on either side (the quern's 60 - 48 and 153 - 141).</summary>
    public const float ProgressGap = 12f;

    /// <summary>The dialog layout (fixed: ACA's inventory always has 8 slots).</summary>
    public static UixMixingBowlGeometry Compute()
    {
        const float pad = UixMachineDialogLayout.Padding;
        const float pitch = UixMachineDialogLayout.Pitch;
        const float slot = UixMachineDialogLayout.SlotSize;
        float rowWidth = IngredientColumns * pitch;
        // The well ends where the last slot's 48 px frame ends (the grid's trailing 3 px slot padding stays outside).
        var preview = new UixRect(pad, pad + UixMachineDialogLayout.ContentTop, rowWidth - (pitch - slot), PreviewHeight);
        var ingredients = new UixRect(pad, preview.Bottom + PreviewGap, rowWidth, pitch);
        float machineTop = ingredients.Bottom + MachineRowGap;
        var pot = new UixRect(pad + PotColumn * pitch, machineTop, pitch, pitch);
        var output = new UixRect(pad + OutputColumn * pitch, machineTop, pitch, pitch);
        float progressLeft = pot.X + slot + ProgressGap;
        var progress = new UixRect(progressLeft, machineTop + UixPixel.CenterUnscaled(slot, UixMachineDialogLayout.ProgressHeight),
            Math.Max(0f, output.X - ProgressGap - progressLeft), UixMachineDialogLayout.ProgressHeight);
        return new UixMixingBowlGeometry(rowWidth + 2 * pad, output.Bottom + pad, preview, ingredients, pot, output, progress);
    }
}

/// <summary>
/// What BetterUIX relies on in A Culinary Artillery's mixing bowl dialog (<c>ACulinaryArtillery.GuiDialogBlockEntityMixingBowl</c>), checked
/// against the decompiled ACA 2.0.0-dev.33 (<see cref="BuiltAgainstVersion"/>; the type and its private <c>SetupDialog</c> are a near copy of
/// vanilla's quern dialog), plus the pure recipe-text parsing of the BetterUIX version. ACA is a dev build: a missing member keeps ACA's
/// own dialog (<see cref="MissingMemberMessage"/>, logged once per session).
/// </summary>
public static class UixMixingBowlCompat
{
    /// <summary>ACA's mod id (Expanded Foods and its modules pull it in).</summary>
    public const string ModId = "aculinaryartillery";

    /// <summary>The ACA version the conversion was built and checked against.</summary>
    public const string BuiltAgainstVersion = "2.0.0-dev.33";

    /// <summary>Full name of ACA's dialog type (public, not sealed; only the exact type is converted).</summary>
    public const string DialogTypeName = "ACulinaryArtillery.GuiDialogBlockEntityMixingBowl";

    /// <summary>ACA's private compose method (called from the constructor and, queued, on every slot change).</summary>
    public const string SetupMethodName = "SetupDialog";

    /// <summary>ACA's private float field: mixing time so far.</summary>
    public const string GrindTimeFieldName = "inputGrindTime";

    /// <summary>ACA's private float field: mixing time needed (0 when nothing mixes: guarded).</summary>
    public const string MaxGrindTimeFieldName = "maxGrindTime";

    /// <summary>ACA's private slot packet sender (<c>void SendInvPacket(object)</c>).</summary>
    public const string SendPacketMethodName = "SendInvPacket";

    // ACA's element keys: its Update (GetDynamicText / GetCustomDraw) and OnGuiClosed (GetSlotGrid x 3) look them up, so they are kept
    // with castable types. Note "ingredSlots", not the firepit's "ingredientSlots".
    public const string OutputTextKey = "outputText";
    public const string SymbolDrawerKey = "symbolDrawer";
    public const string InputSlotKey = "inputSlot";
    public const string OutputSlotKey = "outputslot";
    public const string IngredientSlotsKey = "ingredSlots";

    /// <summary>Inventory slot of the cooking container (ACA <c>ItemSlotPotInput</c>: only <c>BlockCookingContainer</c>s).</summary>
    public const int PotSlotId = 0;

    /// <summary>Inventory slot of the output (ACA <c>ItemSlotWatertightOutput</c>).</summary>
    public const int OutputSlotId = 1;

    /// <summary>First ingredient slot (ACA: slots 2..7).</summary>
    public const int FirstIngredientSlotId = 2;

    /// <summary>Number of ingredient slots.</summary>
    public const int IngredientSlotCount = UixMixingBowlLayout.IngredientColumns;

    /// <summary>ACA's lang key of the lock marker it puts in front of the recipe text ("(Locked) ", trailing space included).</summary>
    public const string LockedLangKey = "aculinaryartillery:(Locked) ";

    /// <summary>The game's lang key of the recipe error text ACA shows ("The item ratios are wrong for {0}").</summary>
    public const string RecipeErrorLangKey = "mealcreation-recipeerror";

    /// <summary>English fallback of <see cref="RecipeErrorLangKey"/> (VS 1.22.7).</summary>
    public const string RecipeErrorFallback = "The item ratios are wrong for {0}";

    /// <summary>The ingredient slot ids, in grid order (2..7).</summary>
    public static int[] IngredientSlotIds()
    {
        int[] ids = new int[IngredientSlotCount];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = FirstIngredientSlotId + i;
        }
        return ids;
    }

    /// <summary>
    /// Parses ACA's recipe text (<c>BlockEntityMixingBowl.GetOutputText</c>): an optional <paramref name="lockedPrefix"/> (the localised
    /// "(Locked) ", matched with or without its trailing whitespace) becomes <see cref="UixRecipePreviewContent.Locked"/>; the rest, trimmed,
    /// is the text. No text = <see cref="UixRecipePreviewKind.Empty"/> (still locked when the prefix was there); a text matching
    /// <paramref name="errorTemplate"/> (the localised "mealcreation-recipeerror" with its <c>{0}</c> placeholder) =
    /// <see cref="UixRecipePreviewKind.Error"/>; anything else = <see cref="UixRecipePreviewKind.Recipe"/>. Null / empty prefix or template
    /// disable that check.
    /// </summary>
    public static UixRecipePreviewContent ParsePreview(string? text, string? lockedPrefix, string? errorTemplate)
    {
        string body = text ?? "";
        bool locked = false;
        string marker = (lockedPrefix ?? "").Trim();
        string trimmed = body.TrimStart();
        if (marker.Length > 0 && trimmed.StartsWith(marker, StringComparison.Ordinal))
        {
            locked = true;
            body = trimmed[marker.Length..];
        }
        body = body.Trim();
        if (body.Length == 0)
        {
            return new UixRecipePreviewContent(UixRecipePreviewKind.Empty, locked, "");
        }
        UixRecipePreviewKind kind = MatchesTemplate(body, errorTemplate) ? UixRecipePreviewKind.Error : UixRecipePreviewKind.Recipe;
        return new UixRecipePreviewContent(kind, locked, body);
    }

    /// <summary>
    /// Whether <paramref name="text"/> is <paramref name="template"/> with its first <c>{0}</c> filled in: the text starts with the part
    /// before the placeholder and ends with the part after it (both trimmed of outer whitespace, ordinal) without the two overlapping. A
    /// template without a placeholder must equal the text (trimmed). A template that is only the placeholder, or null / blank, matches nothing.
    /// </summary>
    public static bool MatchesTemplate(string? text, string? template)
    {
        string t = (text ?? "").Trim();
        string p = (template ?? "").Trim();
        if (t.Length == 0 || p.Length == 0)
        {
            return false;
        }
        int slot = p.IndexOf("{0}", StringComparison.Ordinal);
        if (slot < 0)
        {
            return string.Equals(t, p, StringComparison.Ordinal);
        }
        string head = p[..slot];
        string tail = p[(slot + 3)..];
        if (head.Length == 0 && tail.Length == 0)
        {
            return false;
        }
        return t.Length >= head.Length + tail.Length
            && t.StartsWith(head, StringComparison.Ordinal)
            && t.EndsWith(tail, StringComparison.Ordinal);
    }

    /// <summary>
    /// The warning logged once when ACA's dialog lacks <paramref name="member"/> (renamed in another dev build): names the loaded ACA
    /// <paramref name="modVersion"/> (null = unknown) and <see cref="BuiltAgainstVersion"/>, and says ACA's own dialog stays.
    /// </summary>
    public static string MissingMemberMessage(string member, string? modVersion)
        => $"[BetterUIX] A Culinary Artillery {(string.IsNullOrWhiteSpace(modVersion) ? "(unknown version)" : modVersion)}: its mixing bowl dialog has no "
            + $"{member} (BetterUIX was built against {BuiltAgainstVersion}); keeping A Culinary Artillery's own mixing bowl dialog.";
}
