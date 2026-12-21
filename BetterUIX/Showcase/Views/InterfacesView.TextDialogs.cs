using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The text dialogs section of the Interfaces view (batch 5, <see cref="UixTextDialogLayout"/>): sign / label / block name text,
/// sign post, books (read / write), the journal (entry list + reading window) and the confirm dialog, each composed by the REAL
/// content builders of <see cref="UixTextDialogs"/> (the same code as the converted vanilla dialogs) inside a preview frame. Buttons
/// only report the click; nothing is saved. Mirrors the playground's text dialogs section.
/// </summary>
public sealed partial class InterfacesView
{
    private const string SignText = "Rivermouth\nFarmstead\n\nBread & flax\ntraded inside";
    private const string BookTitle = "Notes on Clay Forming";
    private const string BookPage = "Day 14. The river bank south of the farmstead has blue clay in plenty. Fire clay sits deeper, under the gravel bar at the bend.\n\n"
        + "Forming works best on a flat stone near the kiln. Lay the clay out, then shape one layer at a time; a crooked first layer ruins the whole pot.\n\n"
        + "Bowls: two layers. Cooking pots: four, and the rim must be closed.";
    private const int BookLines = 20;
    private const string JournalPage = "Part 1\n\nThe elders would tell it by the fire whenever a child wandered too close to the old mine: a boy from the river "
        + "villages, bored of the harvest, who slipped away one autumn to find something more exciting than wheat.\n\nHe found a cave mouth in the hills, "
        + "built himself a fire there and, when night fell, decided to see which would give out first - his courage or the cave.";
    private const string ConfirmText = "Save and sign book now? It can not be edited afterwards.";

    /// <summary>Journal entries shown in the preview (the showcase is a scroll view itself, so the list shows only rows that fit).</summary>
    private static readonly string[] JournalEntries =
    {
        "Blind Bat Rickhart", "Diet of Kings", "Brief Discussions with the Traveler", "Dmetri's Notes", "Letters", "Reflection", "The Morning",
        "An Inconvenience", "Tapestry",
    };

    private static readonly string[] SignPostTexts = { "Rivermouth village", "", "Copper deposit 400 m", "", "Home", "Old ruins", "Translocator", "" };

    private static double ComposeTextDialogsSection(GuiComposer composer, ShowcaseViewContext context, ShowcaseText t, double y, double width)
    {
        y = t.Header(composer, "Text dialogs (UixTextDialogLayout)", 0, y, width);
        y = t.Hint(composer, "Sign / label / block name text (the editor keeps vanilla's box, so the in-world wrap is unchanged; signs show the held ink), sign post, books (read / write: vanilla's 400 wide, 20 line pages), the journal (entry list + reading window) and the confirm dialog, composed by the same code as in game.", 0, y, width);
        y = t.Hint(composer, "Preview only: buttons report the click, nothing is saved; the journal list shows the rows that fit (in game it scrolls).", 0, y, width)
            + ShowcaseText.HeaderGap;
        var row = new Flow(composer, t, width, y);
        ComposeSignText(composer, context, row, "Edit Sign text", new TextAreaConfig(), SignText, ("Charcoal", "#24201d"), "-preview-sign");
        ComposeSignText(composer, context, row, "Edit Label text", new TextAreaConfig { MaxWidth = 200, MaxHeight = 96 }, "Copper ingots\n& bits", null,
            "-preview-label");
        ComposeSignText(composer, context, row, "Block name", new TextAreaConfig { MaxWidth = 500 }, "Stone archway (east gate)", null, "-preview-name");
        ComposeSignPost(composer, context, row);
        ComposeReadBook(composer, context, row);
        ComposeEditBook(composer, context, row);
        ComposeConfirm(composer, context, row);
        ComposeJournal(composer, context, row);
        return row.End();
    }

    private static ActionConsumable Report(ShowcaseViewContext context, string what) => () =>
    {
        context.ReportClick($"{what} (preview only)");
        return true;
    };

    private static void Frame(GuiComposer composer, ShowcaseViewContext context, double x, double y, string title, float width, float height)
        => composer.AddInteractiveElement(new ShowcaseWindowPreview(context.Capi, ElementBounds.Fixed(x, y, width, height), title, width, height,
            Array.Empty<PreviewPart>(), context.ReportClick));

    private static void ComposeSignText(GuiComposer composer, ShowcaseViewContext context, Flow row, string title, TextAreaConfig config, string text,
        (string Name, string Hex)? ink, string suffix)
    {
        UixTheme theme = context.Theme;
        float control = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float inkLine = ink is null ? 0f : (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        // Button widths measured at the drawn font like the real dialog (UixTextDialogs.MeasureButton, UixRowFit).
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(config.MaxWidth, config.MaxHeight, UixTextArea.EditorInsets(theme), control, inkLine,
            UixTextDialogs.MeasureButton(Lang.Get("general-cancel"), theme), UixTextDialogs.MeasureButton(Lang.Get("general-save"), theme));
        (double x, double y) = row.Place($"{title} ({config.MaxWidth} x {config.MaxHeight})", g.Width, g.Height);
        Frame(composer, context, x, y, title, g.Width, g.Height);
        IReadOnlyList<string> sizes = UixTextDialogLayout.FontSizes(config.FontSize.ToString());
        int sizeIndex = sizes.ToList().IndexOf(config.FontSize.ToString());
        (UixColor, string)? inkRow = ink is { } i ? (UixColor.FromHex(i.Hex), $"Ink: {i.Name}") : null;
        UixTextDialogs.AddTextInputContent(composer, context.Capi, g, new TextDialogOrigin(x, y, suffix),
            UixTextDialogs.SignFont(config, config.FontSize, theme), text, sizes, sizeIndex, null,
            (code, _) => context.ReportClick($"{title}: font size {code} (preview only)"), Report(context, $"{title}: Cancel"),
            Report(context, $"{title}: Save"), inkRow);
    }

    private static void ComposeSignPost(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        string[] labels = UixTextDialogLayout.SignPostDirectionKeys.Select(k => L(k, k)).ToArray();
        UixSignPostDialogGeometry g = UixTextDialogs.SignPostGeometry(context.Theme, labels);
        (double x, double y) = row.Place("Sign post", g.Width, g.Height);
        Frame(composer, context, x, y, L("Edit Sign Text", "Edit Sign Text"), g.Width, g.Height);
        UixTextDialogs.AddSignPostContent(composer, context.Capi, g, new TextDialogOrigin(x, y, "-preview-signpost"), labels, SignPostTexts, null,
            Report(context, "Sign post: Cancel"), Report(context, "Sign post: Save"), context.Theme);
    }

    /// <summary>The book font as vanilla builds it (text input font, 18), in the theme text colour.</summary>
    private static CairoFont PreviewBookFont(UixTheme theme)
    {
        CairoFont font = CairoFont.TextInput().WithFontSize(18f);
        font.Color = theme.Colors.Text.ToDoubles();
        return font;
    }

    private static void ComposeReadBook(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        CairoFont font = PreviewBookFont(theme);
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(UixTextDialogs.BookLineHeight(font), BookLines, true, true,
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, UixTextDialogs.MeasureButton(Lang.Get("general-close"), theme),
            UixTextDialogs.MeasureButton(Lang.Get("Transcribe"), theme));
        (double x, double y) = row.Place("Book (read)", g.Width, g.Height);
        Frame(composer, context, x, y, BookTitle, g.Width, g.Height);
        UixTextDialogs.AddReadonlyBookContent(composer, g, new TextDialogOrigin(x, y, "-preview-bookread"), font, BookPage, true, "1/2",
            Report(context, "Book: previous page"), Report(context, "Book: next page"), Report(context, "Book: Close"),
            Report(context, "Book: Transcribe"), theme);
    }

    private static void ComposeEditBook(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        CairoFont font = PreviewBookFont(theme);
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(UixTextDialogs.BookLineHeight(font), BookLines, UixTextArea.EditorInsets(theme),
            UixFormMetrics.Input(UixInputSize.Md, theme).Height, UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height,
            UixTextDialogs.MeasureButton(Lang.Get("general-cancel"), theme), UixTextDialogs.MeasureButton(Lang.Get("editablebook-sign"), theme),
            UixTextDialogs.MeasureButton(Lang.Get("editablebook-save"), theme));
        (double x, double y) = row.Place("Book (write)", g.Width, g.Height);
        Frame(composer, context, x, y, L("Edit book", "Edit book"), g.Width, g.Height);
        (_, UixTextArea area) = UixTextDialogs.AddEditableBookContent(composer, context.Capi, g, new TextDialogOrigin(x, y, "-preview-bookedit"), font,
            BookTitle, L("Book title", "Book title"), "1/2", null, null, Report(context, "Edit book: previous page"),
            Report(context, "Edit book: next page"), Report(context, "Edit book: Cancel"), Report(context, "Edit book: Sign (opens the confirm dialog)"),
            Report(context, "Edit book: Save & Close"), theme);
        area.Text = BookPage;
    }

    private static void ComposeConfirm(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixConfirmDialogGeometry g = UixTextDialogs.ConfirmGeometry(context.Theme, ConfirmText);
        (double x, double y) = row.Place("Confirm", g.Width, g.Height);
        Frame(composer, context, x, y, L("Please Confirm", "Please Confirm"), g.Width, g.Height);
        UixTextDialogs.AddConfirmContent(composer, g, new TextDialogOrigin(x, y, "-preview-confirm"), ConfirmText, Report(context, "Confirm: Cancel"),
            Report(context, "Confirm: Confirm"));
    }

    private static void ComposeJournal(GuiComposer composer, ShowcaseViewContext context, Flow row)
    {
        UixTheme theme = context.Theme;
        UixJournalListGeometry l = UixTextDialogLayout.JournalList();
        UixJournalReaderGeometry r = UixTextDialogLayout.JournalReader(UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, l.Width,
            UixTextDialogs.MeasureButton(Lang.Get("Previous Page"), theme), UixTextDialogs.MeasureButton(Lang.Get("Next Page"), theme));
        float gap = UixTextDialogLayout.JournalWindowGap;
        (double x, double y) = row.Place("Journal (entry list + reading window)", l.Width + gap + r.Width, Math.Max(l.Height, r.Height));
        Frame(composer, context, x, y, L("Journal Inventory", "Journal Inventory"), l.Width, l.Height);
        UixTextDialogs.AddJournalListContent(composer, l, new TextDialogOrigin(x, y, "-preview-journallist"), JournalEntries, 0,
            i => context.ReportClick($"Journal: open {JournalEntries[i]} (preview only)"), "", scroll: false);
        double rx = x + l.Width + gap;
        Frame(composer, context, rx, y, JournalEntries[0], r.Width, r.Height);
        UixTextDialogs.AddJournalReaderContent(composer, r, new TextDialogOrigin(rx, y, "-preview-journalreader"), JournalPage, UixTextDialogs.JournalFont(),
            "1 / 3", Report(context, "Journal: Previous Page"), Report(context, "Journal: Next Page"), theme);
    }
}
