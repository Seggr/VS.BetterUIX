using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>The vanilla text dialogs converted by <see cref="TextDialogPatch"/> (one per composer they own).</summary>
internal enum TextDialogKind
{
    /// <summary><see cref="GuiDialogTextInput"/> and <see cref="GuiDialogBlockEntityTextInput"/> (signs, labels, block names).</summary>
    TextInput,
    SignPost,
    ReadonlyBook,
    EditableBook,

    /// <summary><see cref="GuiDialogJournal"/>'s entry list (composer <c>loreList</c>).</summary>
    JournalList,

    /// <summary><see cref="GuiDialogJournal"/>'s reading window (composer <c>loreItem</c>).</summary>
    JournalReader,
    Confirm,
}

/// <summary>Where shared content is placed: an origin added to every layout rect and a suffix added to every element key.</summary>
internal readonly record struct TextDialogOrigin(double X, double Y, string Suffix)
{
    /// <summary>The dialog itself: no offset, vanilla keys unchanged.</summary>
    public static TextDialogOrigin Dialog { get; } = new(0, 0, "");

    public ElementBounds Bounds(UixRect rect) => UixFixedBounds.Of(X, Y, rect); // whole units (R9)

    public string Key(string key) => key + Suffix;
}

/// <summary>
/// Composes the BetterUIX versions of the vanilla text dialogs (batch 5): sign / label / block name text
/// (<see cref="GuiDialogTextInput"/>, <see cref="GuiDialogBlockEntityTextInput"/>), sign post (<see cref="GuiDialogSignPost"/>),
/// books (<see cref="GuiDialogReadonlyBook"/>, <see cref="GuiDialogEditableBook"/>), the journal (<see cref="GuiDialogJournal"/>)
/// and the confirm dialog (<see cref="GuiDialogConfirm"/>), under the composer keys vanilla used. Every element key the vanilla
/// dialogs read back is kept with an element of a compatible type: text areas / inputs are the vanilla editors of
/// <see cref="UixTextArea"/> / <see cref="UixTextInput"/> (<see cref="GuiElementTextArea"/> / <see cref="GuiElementTextInput"/>
/// subclasses), page texts are vanilla <see cref="GuiElementRichtext"/> / <see cref="GuiElementDynamicText"/> with themed fonts,
/// so the dialogs' own private handlers (bound as delegates) keep doing all the work: saving, packets, pagination, page turns.
/// Text boxes that decide line breaking or pagination keep vanilla's size and font (<see cref="UixTextDialogLayout"/>).
/// The content builders (<c>Add…Content</c>) are shared with the showcase. Called by <see cref="TextDialogPatch"/>; exceptions
/// propagate to it (it restores the previous composer).
/// </summary>
internal static class UixTextDialogs
{
    // Vanilla element keys (read back by the vanilla dialogs).
    public const string TextKey = "text";
    public const string TitleKey = "title";
    public const string PageNumberKey = "pageNum";
    public const string JournalPageKey = "page";
    public const string JournalPageNumberKey = "currentpage";
    public const string SignPostInputKeyPrefix = "text";

    // Vanilla composer slots (dialog.Composers keys) and composer names.
    public const string SingleSlot = "single";
    public const string JournalListSlot = "loreList";
    public const string JournalReaderSlot = "loreItem";

    // Our own element keys.
    public const string FieldChromeKey = "betteruix-text";
    public const string TitleChromeKey = "betteruix-title";
    public const string CancelKey = "betteruix-cancel";
    public const string SaveKey = "betteruix-save";
    public const string SignKey = "betteruix-sign";
    public const string CloseKey = "betteruix-close";
    public const string TranscribeKey = "betteruix-transcribe";
    public const string FontSizeKey = "betteruix-fontsize";
    public const string InkSwatchKey = "betteruix-ink";
    public const string InkTextKey = "betteruix-ink-text";
    public const string PreviousKey = "betteruix-previous";
    public const string NextKey = "betteruix-next";
    public const string PageWellKey = "betteruix-page";
    public const string ListPanelKey = "betteruix-listpanel";
    public const string ListScrollKey = "betteruix-listscroll";
    public const string ListKey = "betteruix-list";
    public const string EmptyKey = "betteruix-empty";
    public const string ConfirmTextKey = "betteruix-confirmtext";
    public const string ConfirmKey = "betteruix-confirm";
    public const string SignPostLabelKeyPrefix = "betteruix-direction";
    public const string SignPostChromeKeyPrefix = "betteruix-text";

    /// <summary>The journal page font (vanilla <c>onClickItem</c>: detail text 17, line height 1.15; pagination depends on it).</summary>
    public static CairoFont JournalFont() => CairoFont.WhiteDetailText().WithFontSize(17f).WithLineHeightMultiplier(1.149999976158142);

    // ---------- reflection ----------

    private static readonly FieldInfo? ComposerManagerField = AccessTools.Field(typeof(GuiComposer), "composerManager");

    private static readonly FieldInfo? TextInputConfigField = AccessTools.Field(typeof(GuiDialogTextInput), "signConfig");
    private static readonly MethodInfo? TextInputChangedMethod = Method(typeof(GuiDialogTextInput), "OnTextAreaChanged", typeof(string));
    private static readonly MethodInfo? TextInputFontSizeMethod = Method(typeof(GuiDialogTextInput), "onfontsizechanged", typeof(string), typeof(bool));
    private static readonly MethodInfo? TextInputCancelMethod = Method(typeof(GuiDialogTextInput), "OnButtonCancel");
    private static readonly MethodInfo? TextInputSaveMethod = Method(typeof(GuiDialogTextInput), "OnButtonSave");
    private static readonly MethodInfo? TextInputCloseMethod = Method(typeof(GuiDialogTextInput), "OnTitleBarClose");
    private static readonly FieldInfo? BlockEntityPosField = AccessTools.Field(typeof(GuiDialogBlockEntityTextInput), "blockEntityPos");

    private static readonly MethodInfo? SignPostChangedMethod = Method(typeof(GuiDialogSignPost), "OnTextChangedDlg", typeof(string));
    private static readonly MethodInfo? SignPostCancelMethod = Method(typeof(GuiDialogSignPost), "OnButtonCancel");
    private static readonly MethodInfo? SignPostSaveMethod = Method(typeof(GuiDialogSignPost), "OnButtonSave");
    private static readonly MethodInfo? SignPostCloseMethod = Method(typeof(GuiDialogSignPost), "OnTitleBarClose");

    private static readonly FieldInfo? BookFontField = AccessTools.Field(typeof(GuiDialogReadonlyBook), "font");
    private static readonly FieldInfo? BookMaxLinesField = AccessTools.Field(typeof(GuiDialogReadonlyBook), "maxLines");
    private static readonly FieldInfo? BookTranscribeField = AccessTools.Field(typeof(GuiDialogReadonlyBook), "onTranscribedPressed");
    private static readonly MethodInfo? BookPreviousMethod = Method(typeof(GuiDialogReadonlyBook), "prevPage");
    private static readonly MethodInfo? BookNextMethod = Method(typeof(GuiDialogReadonlyBook), "nextPage");
    private static readonly MethodInfo? BookTranscribeMethod = Method(typeof(GuiDialogReadonlyBook), "onButtonTranscribe");
    private static readonly MethodInfo? BookUpdatePageMethod = Method(typeof(GuiDialogReadonlyBook), "updatePage", typeof(bool));

    private static readonly MethodInfo? EditCloseMethod = Method(typeof(GuiDialogEditableBook), "OnTitleBarClose");
    private static readonly MethodInfo? EditCancelMethod = Method(typeof(GuiDialogEditableBook), "OnButtonCancel");
    private static readonly MethodInfo? EditSignMethod = Method(typeof(GuiDialogEditableBook), "OnButtonSign");
    private static readonly MethodInfo? EditSaveMethod = Method(typeof(GuiDialogEditableBook), "OnButtonSave");
    private static readonly MethodInfo? EditPreviousMethod = Method(typeof(GuiDialogEditableBook), "OnPreviousPage");
    private static readonly MethodInfo? EditNextMethod = Method(typeof(GuiDialogEditableBook), "OnNextPage");
    private static readonly MethodInfo? EditChangedMethod = Method(typeof(GuiDialogEditableBook), "onTextChanged", typeof(string));
    private static readonly MethodInfo? EditCaretMethod = Method(typeof(GuiDialogEditableBook), "onCaretPositionChanged", typeof(int), typeof(int));
    private static readonly MethodInfo? EditTryChangeMethod = Method(typeof(GuiDialogEditableBook), "onTryTextChange", typeof(List<string>));

    private static readonly FieldInfo? JournalItemsField = AccessTools.Field(typeof(GuiDialogJournal), "journalitems");
    private static readonly FieldInfo? JournalPagesField = AccessTools.Field(typeof(GuiDialogJournal), "pages");
    private static readonly FieldInfo? JournalPageField = AccessTools.Field(typeof(GuiDialogJournal), "page");
    private static readonly FieldInfo? JournalCurrentField = AccessTools.Field(typeof(GuiDialogJournal), "currentLoreItemIndex");
    private static readonly MethodInfo? JournalClickMethod = Method(typeof(GuiDialogJournal), "onClickItem", typeof(int));
    private static readonly MethodInfo? JournalCloseMethod = Method(typeof(GuiDialogJournal), "CloseIconPressed");
    private static readonly MethodInfo? JournalCloseItemMethod = Method(typeof(GuiDialogJournal), "CloseIconPressedLoreItem");
    private static readonly MethodInfo? JournalPreviousMethod = Method(typeof(GuiDialogJournal), "OnPrevPage");
    private static readonly MethodInfo? JournalNextMethod = Method(typeof(GuiDialogJournal), "OnNextPage");

    private static readonly FieldInfo? ConfirmTextField = AccessTools.Field(typeof(GuiDialogConfirm), "text");
    private static readonly FieldInfo? ConfirmCallbackField = AccessTools.Field(typeof(GuiDialogConfirm), "DidPressButton");

    // Optional (no ink row when missing): the pigment a sign / labelled chest will be written with.
    private static readonly FieldInfo? SignTempColorField = AccessTools.Field(typeof(BlockEntitySign), "tempColor");
    private static readonly FieldInfo? SignTempStackField = AccessTools.Field(typeof(BlockEntitySign), "tempStack");
    private static readonly FieldInfo? ChestTempColorField = AccessTools.Field(typeof(BlockEntityLabeledChest), "tempColor");
    private static readonly FieldInfo? ChestTempStackField = AccessTools.Field(typeof(BlockEntityLabeledChest), "tempStack");

    private static MethodInfo? Method(Type type, string name, params Type[] parameters)
        => AccessTools.DeclaredMethod(type, name, parameters);

    /// <summary>
    /// The first private vanilla member a dialog kind needs that was not found (renamed in another game version), or null
    /// when all exist. The patch is not applied when one is missing.
    /// </summary>
    public static string? MissingMember(TextDialogKind kind)
    {
        if (ComposerManagerField is null)
        {
            return "GuiComposer.composerManager";
        }
        (string Name, MemberInfo? Member)[] members = kind switch
        {
            TextDialogKind.TextInput => new (string, MemberInfo?)[]
            {
                ("GuiDialogTextInput.signConfig", TextInputConfigField), ("GuiDialogTextInput.OnTextAreaChanged", TextInputChangedMethod),
                ("GuiDialogTextInput.onfontsizechanged", TextInputFontSizeMethod), ("GuiDialogTextInput.OnButtonCancel", TextInputCancelMethod),
                ("GuiDialogTextInput.OnButtonSave", TextInputSaveMethod), ("GuiDialogTextInput.OnTitleBarClose", TextInputCloseMethod),
                ("GuiDialogBlockEntityTextInput.blockEntityPos", BlockEntityPosField),
            },
            TextDialogKind.SignPost => new (string, MemberInfo?)[]
            {
                ("GuiDialogSignPost.OnTextChangedDlg", SignPostChangedMethod), ("GuiDialogSignPost.OnButtonCancel", SignPostCancelMethod),
                ("GuiDialogSignPost.OnButtonSave", SignPostSaveMethod), ("GuiDialogSignPost.OnTitleBarClose", SignPostCloseMethod),
            },
            TextDialogKind.ReadonlyBook or TextDialogKind.EditableBook => BookMembers(kind == TextDialogKind.EditableBook),
            TextDialogKind.JournalList or TextDialogKind.JournalReader => new (string, MemberInfo?)[]
            {
                ("GuiDialogJournal.journalitems", JournalItemsField), ("GuiDialogJournal.pages", JournalPagesField),
                ("GuiDialogJournal.page", JournalPageField), ("GuiDialogJournal.currentLoreItemIndex", JournalCurrentField),
                ("GuiDialogJournal.onClickItem", JournalClickMethod), ("GuiDialogJournal.CloseIconPressed", JournalCloseMethod),
                ("GuiDialogJournal.CloseIconPressedLoreItem", JournalCloseItemMethod), ("GuiDialogJournal.OnPrevPage", JournalPreviousMethod),
                ("GuiDialogJournal.OnNextPage", JournalNextMethod),
            },
            TextDialogKind.Confirm => new (string, MemberInfo?)[]
            {
                ("GuiDialogConfirm.text", ConfirmTextField), ("GuiDialogConfirm.DidPressButton", ConfirmCallbackField),
            },
            _ => new (string, MemberInfo?)[] { ("unknown dialog kind", null) },
        };
        return members.FirstOrDefault(m => m.Member is null).Name;
    }

    private static (string, MemberInfo?)[] BookMembers(bool editable)
    {
        var members = new List<(string, MemberInfo?)>
        {
            ("GuiDialogReadonlyBook.font", BookFontField), ("GuiDialogReadonlyBook.maxLines", BookMaxLinesField),
            ("GuiDialogReadonlyBook.onTranscribedPressed", BookTranscribeField), ("GuiDialogReadonlyBook.prevPage", BookPreviousMethod),
            ("GuiDialogReadonlyBook.nextPage", BookNextMethod), ("GuiDialogReadonlyBook.onButtonTranscribe", BookTranscribeMethod),
            ("GuiDialogReadonlyBook.updatePage", BookUpdatePageMethod),
        };
        if (editable)
        {
            members.AddRange(new (string, MemberInfo?)[]
            {
                ("GuiDialogEditableBook.OnTitleBarClose", EditCloseMethod), ("GuiDialogEditableBook.OnButtonCancel", EditCancelMethod),
                ("GuiDialogEditableBook.OnButtonSign", EditSignMethod), ("GuiDialogEditableBook.OnButtonSave", EditSaveMethod),
                ("GuiDialogEditableBook.OnPreviousPage", EditPreviousMethod), ("GuiDialogEditableBook.OnNextPage", EditNextMethod),
                ("GuiDialogEditableBook.onTextChanged", EditChangedMethod), ("GuiDialogEditableBook.onCaretPositionChanged", EditCaretMethod),
                ("GuiDialogEditableBook.onTryTextChange", EditTryChangeMethod),
            });
        }
        return members.ToArray();
    }

    /// <summary>
    /// The global composer registry a composer lives in (vanilla <c>GuiComposerManager.Composers</c>, by composer name), or
    /// null. <see cref="TextDialogPatch"/> detaches the current composer from it while building ours, so a failed build can
    /// restore it (creating a composer under the same name would otherwise dispose it).
    /// </summary>
    public static Dictionary<string, GuiComposer>? Registry(GuiComposer composer)
        => (ComposerManagerField?.GetValue(composer) as IGuiComposerManager)?.Composers;

    /// <summary>The dialog's composer slot for a kind.</summary>
    public static string SlotOf(TextDialogKind kind) => kind switch
    {
        TextDialogKind.JournalList => JournalListSlot,
        TextDialogKind.JournalReader => JournalReaderSlot,
        _ => SingleSlot,
    };

    // ---------- dialog builds (create, compose and return the composer; the patch installs it) ----------

    /// <summary>Builds the composer of <paramref name="kind"/> from the dialog's state and the <paramref name="current"/> composer's values.</summary>
    public static GuiComposer Build(TextDialogKind kind, GuiDialog dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log) => kind switch
    {
        TextDialogKind.TextInput => BuildTextInput((GuiDialogTextInput)dialog, capi, current, placement, log),
        TextDialogKind.SignPost => BuildSignPost((GuiDialogSignPost)dialog, capi, current, placement, log),
        TextDialogKind.ReadonlyBook => BuildReadonlyBook((GuiDialogReadonlyBook)dialog, capi, current, placement, log),
        TextDialogKind.EditableBook => BuildEditableBook((GuiDialogEditableBook)dialog, capi, current, placement, log),
        TextDialogKind.JournalList => BuildJournalList((GuiDialogJournal)dialog, capi, current, placement, log),
        TextDialogKind.JournalReader => BuildJournalReader((GuiDialogJournal)dialog, capi, current, placement, log),
        TextDialogKind.Confirm => BuildConfirm((GuiDialogConfirm)dialog, capi, current, placement, log),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>
    /// What vanilla does right after composing (on the installed composer): the sign text line limit, the book page text
    /// and editor hooks; then the keyboard focus vanilla gives the dialog when it is open.
    /// </summary>
    public static void AfterInstall(TextDialogKind kind, GuiDialog dialog, GuiComposer composer)
    {
        switch (kind)
        {
            case TextDialogKind.TextInput:
            {
                var config = (TextAreaConfig)TextInputConfigField!.GetValue(dialog)!;
                GuiElementTextArea area = composer.GetTextArea(TextKey);
                area.SetMaxHeight((int)(config.MaxHeight * UixPixel.SafeScale(RuntimeEnv.GUIScale)));
                if (dialog.IsOpened())
                {
                    composer.FocusElement(area.TabIndex);
                }
                break;
            }
            case TextDialogKind.ReadonlyBook:
                BookUpdatePageMethod!.Invoke(dialog, new object[] { true });
                break;
            case TextDialogKind.EditableBook:
            {
                GuiElementTextArea area = composer.GetTextArea(TextKey);
                area.SetMaxLength(80000);
                BookUpdatePageMethod!.Invoke(dialog, new object[] { false });
                area.OnTryTextChangeText = Bind<GuiElementEditableTextBase.OnTryTextChangeDelegate>(dialog, EditTryChangeMethod!);
                if (dialog.IsOpened())
                {
                    composer.FocusElement(area.TabIndex);
                }
                break;
            }
        }
    }

    private static GuiComposer BuildTextInput(GuiDialogTextInput dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        var config = (TextAreaConfig)(TextInputConfigField!.GetValue(dialog) ?? throw new InvalidOperationException("The text dialog has no config."));
        UixTheme theme = UixMachineDialogs.Theme();
        string text = (current.GetElement(TextKey) as GuiElementEditableTextBase)?.GetText() ?? "";
        (UixColor Color, string Text)? ink = Ink(dialog, capi);
        float control = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        float inkLine = ink is null ? 0f : (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        // The button design widths are minimums: grown to the labels measured at the drawn font (UI font weight included, UixRowFit).
        UixTextInputDialogGeometry g = UixTextDialogLayout.TextInput(config.MaxWidth, config.MaxHeight, UixTextArea.EditorInsets(theme), control, inkLine,
            MeasureButton(Lang.Get("general-cancel"), theme), MeasureButton(Lang.Get("general-save"), theme));

        IReadOnlyList<string> sizes = UixTextDialogLayout.FontSizes(config.FontSize.ToString());
        int sizeIndex = IndexOf(sizes, dialog.FontSize.ToString());
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.DialogTitle,
            Bind<Action>(dialog, TextInputCloseMethod!), log);
        AddTextInputContent(composer, capi, g, TextDialogOrigin.Dialog, SignFont(config, dialog.FontSize, theme), text, sizes, sizeIndex,
            Bind<Action<string>>(dialog, TextInputChangedMethod!), Bind<Action<string, bool>>(dialog, TextInputFontSizeMethod!),
            Bind<ActionConsumable>(dialog, TextInputCancelMethod!), Bind<ActionConsumable>(dialog, TextInputSaveMethod!), ink);
        return composer.Compose();
    }

    /// <summary>
    /// The sign's editor font, as vanilla: text input font in the sign's face, size and weight (the in-world text box), in the
    /// theme's text colour; natural line spacing (vanilla 0.9) so the themed caret lines up with the lines.
    /// </summary>
    public static CairoFont SignFont(TextAreaConfig config, float fontSize, UixTheme theme)
    {
        CairoFont font = CairoFont.TextInput().WithFontSize(fontSize).WithFont(config.FontName);
        if (config.BoldFont)
        {
            font.WithWeight(FontWeight.Bold);
        }
        font.LineHeightMultiplier = 1.0;
        font.Color = theme.Colors.Text.ToDoubles();
        return font;
    }

    /// <summary>
    /// The pigment a sign or labelled chest will be written with (set client side when the dialog opens), or null (writing
    /// surfaces, chiseled block names, or the field is unavailable).
    /// </summary>
    private static (UixColor Color, string Text)? Ink(GuiDialogTextInput dialog, ICoreClientAPI capi)
    {
        if (dialog is not GuiDialogBlockEntityTextInput || BlockEntityPosField?.GetValue(dialog) is not BlockPos pos)
        {
            return null;
        }
        BlockEntity? be = capi.World?.BlockAccessor?.GetBlockEntity(pos);
        (FieldInfo? colorField, FieldInfo? stackField) = be switch
        {
            BlockEntitySign => (SignTempColorField, SignTempStackField),
            BlockEntityLabeledChest => (ChestTempColorField, ChestTempStackField),
            _ => (null, null),
        };
        if (colorField?.GetValue(be) is not int color || stackField?.GetValue(be) is not ItemStack stack)
        {
            return null;
        }
        string name = stack.GetName() ?? "";
        return (UixTextDialogLayout.InkColor(color), UixSettingsPages.L("textdialog-ink", "Ink: {0}").Replace("{0}", name));
    }

    private static GuiComposer BuildSignPost(GuiDialogSignPost dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        string[] labels = UixTextDialogLayout.SignPostDirectionKeys.Select(k => Lang.Get(k)).ToArray();
        string[] texts = Enumerable.Range(0, labels.Length)
            .Select(i => (current.GetElement(SignPostInputKeyPrefix + i) as GuiElementEditableTextBase)?.GetText() ?? "").ToArray();
        UixSignPostDialogGeometry g = SignPostGeometry(theme, labels);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.DialogTitle,
            Bind<Action>(dialog, SignPostCloseMethod!), log);
        AddSignPostContent(composer, capi, g, TextDialogOrigin.Dialog, labels, texts, Bind<Action<string>>(dialog, SignPostChangedMethod!),
            Bind<ActionConsumable>(dialog, SignPostCancelMethod!), Bind<ActionConsumable>(dialog, SignPostSaveMethod!), theme);
        return composer.Compose();
    }

    /// <summary>The sign post geometry for the theme (label column = the widest direction name).</summary>
    public static UixSignPostDialogGeometry SignPostGeometry(UixTheme theme, IReadOnlyList<string> labels)
    {
        float labelWidth = (float)Math.Ceiling(labels.Max(l => UixLabel.Measure(l, UixTextSize.Sm, null, 0, theme).Width));
        return UixTextDialogLayout.SignPost(labelWidth, UixFormMetrics.Input(UixInputSize.Md, theme).Height,
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, MeasureButton(Lang.Get("general-cancel"), theme), MeasureButton(Lang.Get("general-save"), theme));
    }

    /// <summary>
    /// Unscaled width of an md text button with this label at the drawn font (the player's UI font weight included): what a dialog's
    /// button row grows its design widths to (<see cref="UixRowFit"/>). Main thread (Cairo).
    /// </summary>
    public static float MeasureButton(string text, UixTheme theme) => (float)UixButton.MeasureWidth(text, null, UixButtonSize.Md, theme);

    private static GuiComposer BuildReadonlyBook(GuiDialogReadonlyBook dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        CairoFont font = BookFont(dialog, theme);
        int maxLines = (int)BookMaxLinesField!.GetValue(dialog)!;
        bool paged = dialog.Pages.Count > 1;
        bool transcribe = BookTranscribeField!.GetValue(dialog) is not null;
        UixBookDialogGeometry g = UixTextDialogLayout.ReadonlyBook(BookLineHeight(font), maxLines, paged, transcribe,
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, MeasureButton(Lang.Get("general-close"), theme),
            transcribe ? MeasureButton(Lang.Get("Transcribe"), theme) : 0f);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, dialog.Title ?? "",
            () => dialog.TryClose(), log);
        AddReadonlyBookContent(composer, g, TextDialogOrigin.Dialog, font, "", paged, PageNumberOf(current),
            Bind<ActionConsumable>(dialog, BookPreviousMethod!), Bind<ActionConsumable>(dialog, BookNextMethod!), () => dialog.TryClose(),
            transcribe ? Bind<ActionConsumable>(dialog, BookTranscribeMethod!) : null, theme);
        return composer.Compose();
    }

    private static GuiComposer BuildEditableBook(GuiDialogEditableBook dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        CairoFont font = BookFont(dialog, theme);
        int maxLines = (int)BookMaxLinesField!.GetValue(dialog)!;
        string title = (current.GetElement(TitleKey) as GuiElementEditableTextBase)?.GetText() ?? dialog.Title ?? "";
        UixBookDialogGeometry g = UixTextDialogLayout.EditableBook(BookLineHeight(font), maxLines, UixTextArea.EditorInsets(theme),
            UixFormMetrics.Input(UixInputSize.Md, theme).Height, UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height,
            MeasureButton(Lang.Get("general-cancel"), theme), MeasureButton(Lang.Get("editablebook-sign"), theme),
            MeasureButton(Lang.Get("editablebook-save"), theme));
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, Lang.Get("Edit book"),
            Bind<Action>(dialog, EditCloseMethod!), log);
        AddEditableBookContent(composer, capi, g, TextDialogOrigin.Dialog, font, title, Lang.Get("Book title"), PageNumberOf(current),
            Bind<Action<string>>(dialog, EditChangedMethod!), Bind<Action<int, int>>(dialog, EditCaretMethod!),
            Bind<ActionConsumable>(dialog, EditPreviousMethod!), Bind<ActionConsumable>(dialog, EditNextMethod!),
            Bind<ActionConsumable>(dialog, EditCancelMethod!), Bind<ActionConsumable>(dialog, EditSignMethod!),
            Bind<ActionConsumable>(dialog, EditSaveMethod!), theme);
        return composer.Compose();
    }

    /// <summary>
    /// The book's own page font (vanilla <c>font</c>, which also paginates), recoloured to the theme text colour (the colour
    /// does not change the pagination).
    /// </summary>
    private static CairoFont BookFont(GuiDialogReadonlyBook dialog, UixTheme theme)
    {
        var font = (CairoFont)(BookFontField!.GetValue(dialog) ?? throw new InvalidOperationException("The book has no font."));
        font.Color = theme.Colors.Text.ToDoubles();
        return font;
    }

    /// <summary>Vanilla's unscaled book line height: font height x line height multiplier / GUI scale.</summary>
    public static float BookLineHeight(CairoFont font)
        => (float)(font.GetFontExtents().Height * font.LineHeightMultiplier / UixPixel.SafeScale(RuntimeEnv.GUIScale));

    private static string PageNumberOf(GuiComposer current)
        => UixMachineDialogs.TextOf(current, PageNumberKey) is { Length: > 0 } text ? text : "1/1";

    private static GuiComposer BuildJournalList(GuiDialogJournal dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        var items = JournalItemsField!.GetValue(dialog) as List<JournalEntry> ?? new List<JournalEntry>();
        string[] titles = items.Select(e => Lang.Get(e?.Title ?? "")).ToArray();
        int selected = dialog.Composers[JournalReaderSlot] is not null ? (int)JournalCurrentField!.GetValue(dialog)! : -1;
        UixJournalListGeometry g = UixTextDialogLayout.JournalList();
        System.Func<int, bool> open = Bind<System.Func<int, bool>>(dialog, JournalClickMethod!);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, Lang.Get("Journal Inventory"),
            Bind<Action>(dialog, JournalCloseMethod!), log);
        AddJournalListContent(composer, g, TextDialogOrigin.Dialog, titles, selected, i => open(i),
            StripTags(Lang.Get("No lore found. Collect lore in the world to fill this list!.")));
        return composer.Compose();
    }

    private static GuiComposer BuildJournalReader(GuiDialogJournal dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        var items = JournalItemsField!.GetValue(dialog) as List<JournalEntry> ?? new List<JournalEntry>();
        string[] pages = JournalPagesField!.GetValue(dialog) as string[] ?? Array.Empty<string>();
        int page = Math.Clamp((int)JournalPageField!.GetValue(dialog)!, 0, Math.Max(0, pages.Length - 1));
        int index = (int)JournalCurrentField!.GetValue(dialog)!;
        string title = index >= 0 && index < items.Count ? Lang.Get(items[index]?.Title ?? "") : "";
        UixJournalReaderGeometry g = UixTextDialogLayout.JournalReader(UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height,
            UixTextDialogLayout.JournalList().Width, MeasureButton(Lang.Get("Previous Page"), theme), MeasureButton(Lang.Get("Next Page"), theme));
        ElementBounds readerPlacement = UixMachineDialogs.Placement(EnumDialogArea.LeftMiddle, g.OffsetX, 0);
        Action closeVanilla = Bind<Action>(dialog, JournalCloseItemMethod!);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, readerPlacement, g.Width, g.Height, title, () =>
        {
            closeVanilla();
            // Deselect the entry so a click on it opens it again.
            if (dialog.Composers[JournalListSlot]?.GetElement(ListKey) is UixList list && list.SelectedIndex >= 0)
            {
                list.SetSelected(list.SelectedIndex, false);
            }
        }, log);
        AddJournalReaderContent(composer, g, TextDialogOrigin.Dialog, pages.Length > 0 ? pages[page] : "", JournalFont(),
            (page + 1) + " / " + pages.Length, Bind<ActionConsumable>(dialog, JournalPreviousMethod!), Bind<ActionConsumable>(dialog, JournalNextMethod!),
            theme);
        return composer.Compose();
    }

    private static GuiComposer BuildConfirm(GuiDialogConfirm dialog, ICoreClientAPI capi, GuiComposer current, ElementBounds placement,
        Action<Exception> log)
    {
        UixTheme theme = UixMachineDialogs.Theme();
        string text = ConfirmTextField!.GetValue(dialog) as string ?? "";
        var callback = ConfirmCallbackField!.GetValue(dialog) as Action<bool>;
        UixConfirmDialogGeometry g = ConfirmGeometry(theme, text);
        GuiComposer composer = UixMachineDialogs.BeginShell(capi, current.DialogName, placement, g.Width, g.Height, Lang.Get("Please Confirm"),
            () => dialog.TryClose(), log);
        AddConfirmContent(composer, g, TextDialogOrigin.Dialog, text, () =>
        {
            callback?.Invoke(false);
            dialog.TryClose();
            return true;
        }, () =>
        {
            callback?.Invoke(true);
            dialog.TryClose();
            return true;
        });
        return composer.Compose();
    }

    /// <summary>The confirm geometry for the theme (text measured at the vanilla 500 width, the buttons at their labels).</summary>
    public static UixConfirmDialogGeometry ConfirmGeometry(UixTheme theme, string text)
        => UixTextDialogLayout.Confirm((float)Math.Ceiling(UixLabel.Measure(text, UixTextSize.Base, null, UixTextDialogLayout.ConfirmTextWidth, theme).Height),
            UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height, MeasureButton(Lang.Get("general-cancel"), theme), MeasureButton(Lang.Get("Confirm"), theme));

    // ---------- shared content (dialogs and showcase) ----------

    /// <summary>
    /// Sign text content: the text area (editor key <c>text</c>, vanilla editor box and font), the optional ink row, Cancel,
    /// the font size select and Save. Returns the area.
    /// </summary>
    internal static UixTextArea AddTextInputContent(GuiComposer composer, ICoreClientAPI capi, UixTextInputDialogGeometry g, TextDialogOrigin o,
        CairoFont editorFont, string text, IReadOnlyList<string> sizes, int sizeIndex, Action<string>? onTextChanged,
        Action<string, bool>? onFontSize, ActionConsumable? onCancel, ActionConsumable? onSave, (UixColor Color, string Text)? ink)
    {
        var area = new UixTextArea(capi, o.Bounds(g.Field), text, null, onTextChanged, editorFont: editorFont);
        composer.AddInteractiveElement(area.Editor, o.Key(TextKey));
        composer.AddInteractiveElement(area, o.Key(FieldChromeKey));
        if (ink is { } i && g.HasInk)
        {
            composer.AddUixSwatch(o.Bounds(g.InkSwatch), i.Color, radius: 2f, borderColor: UixMachineDialogs.Theme().Colors.Border, borderWidth: 1f,
                key: o.Key(InkSwatchKey));
            composer.AddUixLabel(i.Text, o.Bounds(g.InkText), UixTextSize.Sm, tone: UixLabelTone.Muted, key: o.Key(InkTextKey));
        }
        composer.AddUixButton(Lang.Get("general-cancel"), onCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixSelect(o.Bounds(g.FontSize), sizes.Select(s => new UixSelectOption(s)).ToArray(), sizeIndex,
            index =>
            {
                if (index >= 0 && index < sizes.Count)
                {
                    onFontSize?.Invoke(sizes[index], true);
                }
            }, key: o.Key(FontSizeKey));
        composer.AddUixButton(Lang.Get("general-save"), onSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
        return area;
    }

    /// <summary>Sign post content: eight label + input rows (editor keys <c>text0</c>..<c>text7</c>), Cancel and Save.</summary>
    internal static void AddSignPostContent(GuiComposer composer, ICoreClientAPI capi, UixSignPostDialogGeometry g, TextDialogOrigin o,
        IReadOnlyList<string> labels, IReadOnlyList<string> texts, Action<string>? onChanged, ActionConsumable? onCancel, ActionConsumable? onSave,
        UixTheme theme)
    {
        float line = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        for (int i = 0; i < g.Inputs.Count; i++)
        {
            UixRect label = g.Labels[i];
            composer.AddUixLabel(i < labels.Count ? labels[i] : "", o.Bounds(label with { Y = label.Y + MathF.Floor((label.Height - line) / 2f), Height = line }),
                UixTextSize.Sm, tone: UixLabelTone.Muted, key: o.Key(SignPostLabelKeyPrefix + i));
            var input = new UixTextInput(capi, o.Bounds(g.Inputs[i]), i < texts.Count ? texts[i] : "", null, onChanged, UixInputSize.Md);
            composer.AddInteractiveElement(input.Editor, o.Key(SignPostInputKeyPrefix + i));
            composer.AddInteractiveElement(input, o.Key(SignPostChromeKeyPrefix + i));
        }
        composer.AddUixButton(Lang.Get("general-cancel"), onCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixButton(Lang.Get("general-save"), onSave, o.Bounds(g.Save), UixButtonVariant.Primary, key: o.Key(SaveKey));
    }

    /// <summary>
    /// Reading a book: the page well with the rich text (key <c>text</c>), the page row (<c>pageNum</c>, arrows when paged),
    /// Close and Transcribe (when <paramref name="onTranscribe"/> is set).
    /// </summary>
    internal static void AddReadonlyBookContent(GuiComposer composer, UixBookDialogGeometry g, TextDialogOrigin o, CairoFont font, string text,
        bool paged, string pageNumber, ActionConsumable? onPrevious, ActionConsumable? onNext, ActionConsumable? onClose, ActionConsumable? onTranscribe,
        UixTheme theme)
    {
        composer.AddUixPanel(o.Bounds(g.Page), key: o.Key(PageWellKey));
        composer.AddRichtext(text, font, o.Bounds(g.Text), o.Key(TextKey));
        AddPageRow(composer, g, o, pageNumber, paged ? onPrevious : null, paged ? onNext : null, paged, theme);
        composer.AddUixButton(Lang.Get("general-close"), onClose, o.Bounds(g.Close), UixButtonVariant.Outline, key: o.Key(CloseKey));
        if (onTranscribe is not null && g.Action.Width > 0)
        {
            composer.AddUixButton(Lang.Get("Transcribe"), onTranscribe, o.Bounds(g.Action), UixButtonVariant.Secondary, key: o.Key(TranscribeKey));
        }
    }

    /// <summary>
    /// Writing a book: the title input (editor key <c>title</c>, max 80 characters), the text area (editor key <c>text</c>, the
    /// book font and page width), the page row and Cancel / Sign / Save. Returns the title input and the text area.
    /// </summary>
    internal static (UixTextInput Title, UixTextArea Text) AddEditableBookContent(GuiComposer composer, ICoreClientAPI capi, UixBookDialogGeometry g,
        TextDialogOrigin o, CairoFont font, string title, string titlePlaceholder, string pageNumber, Action<string>? onTextChanged,
        Action<int, int>? onCaretMoved, ActionConsumable? onPrevious, ActionConsumable? onNext, ActionConsumable? onCancel, ActionConsumable? onSign,
        ActionConsumable? onSave, UixTheme theme)
    {
        var titleInput = new UixTextInput(capi, o.Bounds(g.Title), title, titlePlaceholder, null, UixInputSize.Md);
        titleInput.TextEditor.SetMaxLength(80);
        composer.AddInteractiveElement(titleInput.Editor, o.Key(TitleKey));
        composer.AddInteractiveElement(titleInput, o.Key(TitleChromeKey));

        var area = new UixTextArea(capi, o.Bounds(g.Page), null, null, onTextChanged, editorFont: font);
        UixTextAreaEditor editor = area.TextAreaEditor;
        editor.Autoheight = false;
        if (onCaretMoved is not null)
        {
            // Keep the themed caret's blink restart and add vanilla's page flow on caret moves.
            Action<int, int>? own = editor.OnCaretPositionChanged;
            editor.OnCaretPositionChanged = (line, pos) =>
            {
                own?.Invoke(line, pos);
                onCaretMoved(line, pos);
            };
        }
        composer.AddInteractiveElement(editor, o.Key(TextKey));
        composer.AddInteractiveElement(area, o.Key(FieldChromeKey));

        AddPageRow(composer, g, o, pageNumber, onPrevious, onNext, true, theme);
        composer.AddUixButton(Lang.Get("general-cancel"), onCancel, o.Bounds(g.Close), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixButton(Lang.Get("editablebook-sign"), onSign, o.Bounds(g.Sign), UixButtonVariant.Secondary, key: o.Key(SignKey));
        composer.AddUixButton(Lang.Get("editablebook-save"), onSave, o.Bounds(g.Action), UixButtonVariant.Primary, key: o.Key(SaveKey));
        return (titleInput, area);
    }

    private static void AddPageRow(GuiComposer composer, UixBookDialogGeometry g, TextDialogOrigin o, string pageNumber, ActionConsumable? onPrevious,
        ActionConsumable? onNext, bool arrows, UixTheme theme)
    {
        if (arrows && g.Previous.Width > 0)
        {
            composer.AddUixButton("", onPrevious, o.Bounds(g.Previous), UixButtonVariant.Outline, key: o.Key(PreviousKey), icon: UixIcon.ChevronLeft);
        }
        composer.AddDynamicText(pageNumber, CenteredFont(theme), o.Bounds(CenterLine(g.PageNumber, theme)), o.Key(PageNumberKey));
        if (arrows && g.Next.Width > 0)
        {
            composer.AddUixButton("", onNext, o.Bounds(g.Next), UixButtonVariant.Outline, key: o.Key(NextKey), icon: UixIcon.ChevronRight);
        }
    }

    /// <summary>
    /// The journal entry list: a well with a scroll view holding one <see cref="UixList"/> row per entry (click = vanilla
    /// <c>onClickItem</c>), or the muted "no lore" text. <paramref name="scroll"/> false (the showcase, itself a scroll view: they do
    /// not nest) places the list directly in the viewport rect; give it only the rows that fit.
    /// </summary>
    internal static void AddJournalListContent(GuiComposer composer, UixJournalListGeometry g, TextDialogOrigin o, IReadOnlyList<string> titles,
        int selected, Action<int>? onOpen, string emptyText, bool scroll = true)
    {
        composer.AddUixPanel(o.Bounds(g.Panel), key: o.Key(ListPanelKey));
        // Inside the scroll view children are relative to the scrolled content; without it, to the viewport's top-left.
        double cx = scroll ? 0 : o.X + g.Viewport.X;
        double cy = scroll ? 0 : o.Y + g.Viewport.Y;
        if (scroll)
        {
            composer.BeginUixScroll(o.Bounds(g.Viewport), key: o.Key(ListScrollKey));
        }
        if (titles.Count == 0)
        {
            composer.AddUixLabel(emptyText, ElementBounds.Fixed(cx + UixDialogShellLayout.InsetPadding, cy + UixDialogShellLayout.InsetPadding,
                g.ListWidth - 2 * UixDialogShellLayout.InsetPadding, 0), UixTextSize.Sm, tone: UixLabelTone.Muted, key: o.Key(EmptyKey));
        }
        else
        {
            composer.AddUixList(ElementBounds.Fixed(cx, cy, g.ListWidth, 0), titles.Select(t => new UixListItem(t)).ToArray(), false,
                selected >= 0 && selected < titles.Count ? new[] { selected } : null, (row, on) =>
                {
                    if (on)
                    {
                        onOpen?.Invoke(row);
                    }
                }, o.Key(ListKey));
        }
        if (scroll)
        {
            composer.EndUixScroll();
        }
    }

    /// <summary>The journal reading window: the page rich text (key <c>page</c>), Previous Page, <c>currentpage</c>, Next Page.</summary>
    internal static void AddJournalReaderContent(GuiComposer composer, UixJournalReaderGeometry g, TextDialogOrigin o, string pageText, CairoFont font,
        string pageNumber, ActionConsumable? onPrevious, ActionConsumable? onNext, UixTheme theme)
    {
        composer.AddRichtext(pageText, font, o.Bounds(g.Page), o.Key(JournalPageKey));
        composer.AddUixButton(Lang.Get("Previous Page"), onPrevious, o.Bounds(g.Previous), UixButtonVariant.Outline, key: o.Key(PreviousKey));
        composer.AddDynamicText(pageNumber, CenteredFont(theme), o.Bounds(CenterLine(g.PageNumber, theme)), o.Key(JournalPageNumberKey));
        composer.AddUixButton(Lang.Get("Next Page"), onNext, o.Bounds(g.Next), UixButtonVariant.Outline, key: o.Key(NextKey));
    }

    /// <summary>The confirm content: the question and Cancel / Confirm.</summary>
    internal static void AddConfirmContent(GuiComposer composer, UixConfirmDialogGeometry g, TextDialogOrigin o, string text, ActionConsumable? onCancel,
        ActionConsumable? onConfirm)
    {
        composer.AddUixLabel(text, o.Bounds(g.Text), UixTextSize.Base, key: o.Key(ConfirmTextKey));
        composer.AddUixButton(Lang.Get("general-cancel"), onCancel, o.Bounds(g.Cancel), UixButtonVariant.Outline, key: o.Key(CancelKey));
        composer.AddUixButton(Lang.Get("Confirm"), onConfirm, o.Bounds(g.Confirm), UixButtonVariant.Primary, key: o.Key(ConfirmKey));
    }

    // ---------- helpers ----------

    /// <summary>Page number font: theme Sm, text colour, centred.</summary>
    private static CairoFont CenteredFont(UixTheme theme)
        => UixMachineDialogs.BodyFont(theme, theme.Typography.Sizes.Sm, theme.Colors.Text).WithOrientation(EnumTextOrientation.Center);

    /// <summary>One Sm text line vertically centred in <paramref name="row"/> (dynamic texts draw from their top).</summary>
    private static UixRect CenterLine(UixRect row, UixTheme theme)
    {
        float line = (float)UixLabel.LineHeight(UixTextSize.Sm, null, theme);
        return row with { Y = row.Y + MathF.Floor((row.Height - line) / 2f), Height = line };
    }

    private static int IndexOf(IReadOnlyList<string> values, string value)
    {
        for (int i = 0; i < values.Count; i++)
        {
            if (values[i] == value)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Removes VTML tags (vanilla wraps the empty-journal text in &lt;i&gt;).</summary>
    private static string StripTags(string text) => System.Text.RegularExpressions.Regex.Replace(text ?? "", "<[^>]*>", "");

    private static T Bind<T>(object target, MethodInfo method) where T : Delegate => UixMachineDialogs.Bind<T>(target, method);
}
