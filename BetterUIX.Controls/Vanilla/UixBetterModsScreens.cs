using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;

namespace BetterUIX.Controls.Vanilla;

// BetterMods' popups and screens restyled from BetterUIX (main menu round 3; gated by UixVanillaUiConfig.RestyleBetterModsScreen).
// Paint only: every number below is BetterMods 1.2.x's own geometry (read from its source), mirrored from the playground
// (js/mainmenu-bettermods-consts.js: BM_POPUP, BM_EDITOR, BM_BROWSER, BM_TEXT; POPUP_KINDS). BetterUIX never moves BetterMods'
// elements; these constants only describe where BetterMods put them (and a test can pin them to BetterMods' own constants).

/// <summary>
/// <c>BM_POPUP</c>: the geometry of BetterMods' question screens (<c>GuiScreenBetterModsConfirm</c>, <c>GuiScreenBetterModsTextPrompt</c>,
/// <c>GuiScreenProfileMismatch</c>), unscaled.
/// </summary>
public static class UixBetterModsPopupLayout
{
    public const double TitleHeight = 34;
    public const double TitleGap = 10;
    public const double ButtonGap = 14;
    public const double ButtonRowHeight = 40;
    public const double ScrollbarGutter = 40;
    public const double MinBodyHeight = 60;
    public const double MinBodyWidth = 200;
    public const double ConfirmWidth = 560;
    public const double ButtonPadX = 10;
    public const double ButtonSpacing = 12;
    public const double DialogPadding = 20;
    public const double WindowMargin = 15;
    public const double HeightReserve = 120;
    public const double MinWindowHeight = 300;
    public const double BodyInset = 3;
    public const double MismatchMinWidth = 400;
    public const double MismatchWidthFactor = 0.5;
    public const double MismatchExtraWidth = 40;
    public const double PromptWidth = 480;
    public const double PromptMinWidth = 260;
    public const double PromptLabelHeight = 24;
    public const double PromptInputHeight = 30;
    public const double PromptFieldGap = 10;
    public const double PromptErrorHeight = 22;
    public const double PromptButtonGap = 12;

    /// <summary>Size of the kind icon BetterUIX paints left of a question's title (unscaled).</summary>
    public const double TitleIconSize = 18;

    /// <summary>Gap between the kind icon and the title text (unscaled); the title text is shifted right by icon + gap.</summary>
    public const double TitleIconGap = 8;
}

/// <summary><c>BM_EDITOR</c>: the geometry of BetterMods' config editor screen (<c>GuiScreenConfigEditor</c> + <c>ConfigEditor</c>), unscaled.</summary>
public static class UixBetterModsEditorLayout
{
    public const double TitleHeight = 34;
    public const double TitleGap = 8;
    public const double PreferredWidth = 720;
    public const double MinWidth = 360;
    public const double MaxContentHeight = 680;
    public const double MinContentHeight = 260;
    public const double RowHeight = 26;
    public const double RowGap = 6;
    public const double LineGap = 8;
    public const double StatusHeight = 20;
    public const double ButtonHeight = 30;
    public const double LabelLineHeight = 20;
    public const double MaxLabelLines = 2;
    public const double NoteHeight = 16;
    public const double ScrollbarGutter = 26;
    public const double HoverWidth = 340;
    public const double FileLabelWidth = 44;
    public const double FileDropdownMaxWidth = 360;
    public const double ControlWidthFactor = 0.42;
    public const double ControlMinWidth = 110;
    public const double ControlMaxWidth = 320;
    public const double ListPadding = 10;

    // ConfigEditor.FillRows column rules (PG-04: the playground's editorColumns repeated them as literals).

    /// <summary>Least x of the control column.</summary>
    public const double ControlMinX = 60;

    /// <summary>Space between the control and the Reset button when any row can reset.</summary>
    public const double ResetGap = 8;

    /// <summary>Least width of the label column.</summary>
    public const double LabelMinWidth = 40;

    /// <summary>Space between the label column and the control.</summary>
    public const double LabelGap = 10;
}

/// <summary><c>BM_BROWSER</c>: the geometry of BetterMods' mod DB browser (<c>GuiScreenModDbBrowser</c>, <c>ModDbBrowserLayout</c>, <c>GuiElementModRow</c>), unscaled.</summary>
public static class UixBetterModsBrowserLayout
{
    public const double TitleHeight = 30;
    public const double ControlsY = 40;
    public const double FooterHeight = 30;
    public const double DetailHeaderY = 36;
    public const double DetailBodyTop = 58;
    public const double RowHeight = 50;
    public const double RowGap = 4;
    public const double RowPad = 5;
    public const double LogoBox = 40;
    public const double BarRowHeight = 30;
    public const double BarRowGap = 8;
    public const double SearchWidthFactor = 0.42;
    public const double SearchMaxWidth = 300;
    public const double SortWidth = 180;
    public const double MinWidth = 760;
    public const double WidthFactor = 0.7;
    public const double MinHeight = 460;
    public const double HeightFactor = 0.72;
    public const double HeightReserve = 90;
    public const double MinFitWidth = 320;
    public const double TocMinWidth = 120;
    public const double TocMaxWidth = 170;
    public const double TocWidthFactor = 0.22;
    public const double ColumnGap = 12;
    public const double InstallButtonWidth = 100;
    public const double InstallDropdownWidth = 210;
    public const double SidebarWidth = 303;
    public const double SidebarGap = 15;
    public const double WindowMargin = 15;

    /// <summary>Space after each facet unit in the wrapping top bar (ModDbBrowserLayout.AddTopBar; PG-04, was a playground literal).</summary>
    public const double FacetGap = 14;
}

/// <summary><c>BM_TEXT</c>: BetterMods strings BetterUIX matches on (verbatim from BetterMods 1.2.x, incl. its composer names).</summary>
public static class UixBetterModsText
{
    public const string ConfirmComposer = "mainmenu-bettermods-confirm";
    public const string PromptComposer = "mainmenu-bettermods-prompt";
    public const string MismatchComposer = "mainmenu-bettermods-profilemismatch";
    public const string EditorComposer = "mainmenu-bettermods-configeditor";
    public const string BrowserComposer = "bettermods-moddbbrowser";
    public const string LicenseComposer = "mainmenu-bettermods-license";
    public const string QueueComposer = "mainmenu-bettermods-installqueue";
    public const string LogComposer = "mainmenu-bettermods-log";
    public const string ProgressComposer = "mainmenu-bettermods-progress";
    public const string LicenseDialogComposer = "bettermods-license";
    public const string OpenPageDialogComposer = "bettermods-openmodpage";
    public const string PerformanceDialogComposer = "bettermods-performance";
    public const string ConfirmDefault = "Confirm";
    public const string CancelDefault = "Cancel";
    public const string TitleDefault = "Please confirm";
    public const string EditorTitlePrefix = "Settings: ";
    public const string ListHint = "Comma-separated";
    public const string UndeclaredNote = "This mod does not describe these settings; every value is shown as found in the file.";
    public const string SavedRestart = "Saved. Changes take effect the next time a world loads.";
    public const string NoChanges = "No changes to save.";
    public const string BrowserTitle = "Browse mods online";
    public const string InstalledMark = "[installed]";
    public const string DramaLink = "Engage In Mod Drama";
    public const string RenameHint = "Enter saves, Esc cancels";
    public const string RenameBlank = "Name cannot be empty";
    public const string RenameArmed = "Click again to delete";
}

/// <summary>The tone of a BetterMods popup kind (colours its title icon).</summary>
public enum UixBetterModsTone
{
    Neutral,
    Info,
    Warning,
    Danger,
}

/// <summary>What BetterUIX paints a BetterMods popup as: title icon (null = none), its tone, and the confirm button's variant.</summary>
public readonly record struct UixBetterModsPopupKind(UixIcon? Icon, UixBetterModsTone Tone, UixButtonVariant Confirm);

/// <summary>The role of a button in one of BetterMods' question screens (from its element key).</summary>
public enum UixBetterModsButtonRole
{
    /// <summary>Cancel (confirm / prompt / mismatch).</summary>
    Cancel,

    /// <summary>The confirm button (confirm screen) or OK / Next / Save (prompt).</summary>
    Confirm,

    /// <summary>The optional extra button left of the confirm button (confirm screen).</summary>
    Extra,

    /// <summary>"Play with ..." (profile mismatch).</summary>
    Play,

    /// <summary>"Switch to ..." (profile mismatch).</summary>
    Switch,

    /// <summary>"Copy for ..." / "Copy and play" (profile mismatch).</summary>
    Migrate,

    /// <summary>A setting row's "Reset" button (config editor).</summary>
    Reset,
}

/// <summary>
/// <c>POPUP_KINDS</c> / <c>popupKind</c> / <c>confirmButtons</c> / <c>mismatchButtons</c>: what BetterUIX paints a BetterMods question
/// as, decided from BetterMods' popup id first (<see cref="ById"/>), then from its title (<see cref="Table"/>; the title static text is on
/// the composer). BetterMods translates its titles, so the English table only matches in English; the ids are the same in every language
/// (first seen in BetterMods 1.2.15; older builds have none). Unknown id and title: neutral, no icon, confirm primary.
/// Destructive confirms (Delete ...) are danger red; everything else (Quit game included) is primary (user decision 2026-12-05).
/// </summary>
public static class UixBetterModsPopupKinds
{
    /// <summary>The kind of an unknown title.</summary>
    public static readonly UixBetterModsPopupKind Neutral = new(null, UixBetterModsTone.Neutral, UixButtonVariant.Primary);

    /// <summary>
    /// The one place a look is written: a row per kind with BetterMods' id for it (null = BetterMods has none) and the match on its English
    /// title. <see cref="Table"/> and <see cref="ById"/> are built from it, so it stays above them (static initialisers run in text order).
    /// </summary>
    private static readonly (string? Id, Regex Match, UixBetterModsPopupKind Kind)[] Rows =
    {
        ("delete", R("^Delete "), new(UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger)),
        ("failed", R("^(Cannot|Could not|Nothing to|Profile not copied)"), new(UixIcon.XCircle, UixBetterModsTone.Danger, UixButtonVariant.Primary)),
        ("install-other-game-version", R("^(Install a release made for|Install an untagged|Install a release for another|Install releases made for)"),
            new(UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary)),
        ("restart", R("^Restart the game"), new(UixIcon.Refresh, UixBetterModsTone.Warning, UixButtonVariant.Primary)),
        ("wait", R("^Please wait"), new(UixIcon.Clock, UixBetterModsTone.Info, UixButtonVariant.Primary)),
        ("open-mod-page", R("^Open mod page"), new(UixIcon.ExternalLink, UixBetterModsTone.Info, UixButtonVariant.Primary)),
        ("import-profile", R("^(Import|Migrate) profile"), new(UixIcon.Download, UixBetterModsTone.Info, UixButtonVariant.Primary)),
        ("choose-profile", R("^Choose a profile"), new(UixIcon.Layers, UixBetterModsTone.Info, UixButtonVariant.Primary)),
        (null, R("^Install queued"), new(UixIcon.Download, UixBetterModsTone.Info, UixButtonVariant.Primary)),
        ("import-result", R("^(Some mods were not installed|Releases for )"), new(UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary)),
        ("replace-playstyle", R("^Replace playstyle"), new(UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary)),
        ("remove-comments", R("^Remove comments"), new(UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary)),
        ("save-playstyle", R("^Save playstyle"), new(UixIcon.Bookmark, UixBetterModsTone.Info, UixButtonVariant.Primary)),
        ("profile-mismatch", R("(mod|mods) this world used|profile matches this world|profile is for|mods set now are for|Mod Profile Mismatch"),
            new(UixIcon.Layers, UixBetterModsTone.Warning, UixButtonVariant.Primary)),
    };

    /// <summary>The title table in match order (first match wins), verbatim from the playground's <c>POPUP_KINDS</c>; the fallback of <see cref="ById"/>.</summary>
    public static readonly IReadOnlyList<(Regex Match, UixBetterModsPopupKind Kind)> Table = Rows.Select(r => (r.Match, r.Kind)).ToArray();

    /// <summary>
    /// The kinds by BetterMods' language-free id (<see cref="UixBetterModsPopupContract.PopupKindProperty"/>, ordinal): the rows above and
    /// the questions of <see cref="UixBetterModsQuestions"/>, which older versions leave without an id.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, UixBetterModsPopupKind> ById =
        Rows.Where(r => r.Id is not null).Select(r => (Id: r.Id!, r.Kind))
            .Concat(UixBetterModsQuestions.Kinds.Select(q => (Id: UixBetterModsQuestions.Ids[q.Key], Kind: q.Value)))
            .ToDictionary(r => r.Id, r => r.Kind, StringComparer.Ordinal);

    /// <summary>
    /// The kind of a BetterMods popup: by its <paramref name="popupKind"/> id when that is one we know, else (null, empty, "other", a newer
    /// id, a BetterMods without ids) by its <paramref name="title"/> as <see cref="For(string?)"/>.
    /// </summary>
    public static UixBetterModsPopupKind For(string? popupKind, string? title)
        => popupKind is not null && ById.TryGetValue(popupKind, out UixBetterModsPopupKind kind) ? kind : For(title);

    /// <summary>The kind of a BetterMods popup title (null / empty / unknown: <see cref="Neutral"/>).</summary>
    public static UixBetterModsPopupKind For(string? title)
    {
        string t = title ?? "";
        foreach ((Regex match, UixBetterModsPopupKind kind) in Table)
        {
            if (match.IsMatch(t))
            {
                return kind;
            }
        }
        return Neutral;
    }

    /// <summary>
    /// The variant BetterUIX paints a question's button in: Cancel outline (primary when it is the only button), the extra button
    /// outline, the confirm button by <paramref name="kind"/> (the config editor's Save: neutral kind = primary), a setting's Reset
    /// outline; on the profile mismatch Play is primary only when there is no Switch /
    /// Copy button (<paramref name="hasAlternative"/>), Switch and Copy are primary.
    /// </summary>
    public static UixButtonVariant ButtonVariant(UixBetterModsButtonRole role, UixBetterModsPopupKind kind, bool onlyCancel = false,
        bool hasAlternative = false) => role switch
    {
        UixBetterModsButtonRole.Cancel => onlyCancel ? UixButtonVariant.Primary : UixButtonVariant.Outline,
        UixBetterModsButtonRole.Confirm => kind.Confirm,
        UixBetterModsButtonRole.Extra => UixButtonVariant.Outline,
        UixBetterModsButtonRole.Play => hasAlternative ? UixButtonVariant.Outline : UixButtonVariant.Primary,
        UixBetterModsButtonRole.Switch or UixBetterModsButtonRole.Migrate => UixButtonVariant.Primary,
        UixBetterModsButtonRole.Reset => UixButtonVariant.Outline,
        _ => UixButtonVariant.Outline,
    };

    private static Regex R(string pattern) => new(pattern, RegexOptions.CultureInvariant);
}

/// <summary>
/// The BetterMods contract of the question-screen restyle: every BetterMods type and member BetterUIX reads by reflection (BetterUIX
/// never references BetterMods' dll). Checked once per screen when the feature is applied; any miss leaves THAT screen as BetterMods
/// draws it (logged once). The key constants are read from BetterMods itself (their values are the element keys BetterUIX looks up).
/// </summary>
public static class UixBetterModsPopupContract
{
    public const string Confirm = "BetterMods.Gui.GuiScreenBetterModsConfirm";
    public const string TextPrompt = "BetterMods.Gui.GuiScreenBetterModsTextPrompt";
    public const string ProfileMismatch = "BetterMods.Gui.GuiScreenProfileMismatch";
    public const string ConfigEditorScreen = "BetterMods.Gui.GuiScreenConfigEditor";
    public const string ConfigEditor = "BetterMods.Gui.ConfigEditor";
    public const string ModDbBrowserScreen = "BetterMods.Gui.GuiScreenModDbBrowser";
    public const string ModDbBrowserUi = "BetterMods.Gui.ModDbBrowserUi";
    public const string ModRow = "BetterMods.Gui.GuiElementModRow";
    public const string VersionMenu = "BetterMods.Gui.GuiElementVersionMenu";
    public const string RenamePanel = "BetterMods.Gui.GuiElementRenamePanel";
    public const string PopupChrome = "BetterMods.Gui.PopupChrome";
    public const string LicenseScreen = "BetterMods.Gui.GuiScreenLicensePrompt";
    public const string LicenseView = "BetterMods.Gui.LicensePromptView";
    public const string QueueScreen = "BetterMods.Gui.GuiScreenModInstallQueue";
    public const string QueueCard = "BetterMods.Gui.GuiElementQueueCard";
    public const string LogScreen = "BetterMods.Gui.GuiScreenBetterModsLog";
    public const string ProgressScreen = "BetterMods.Gui.GuiScreenBetterModsProgress";
    public const string Toast = "BetterMods.Gui.BetterModsToast";
    public const string ToastItem = "BetterMods.Gui.BetterModsToast+Toast";
    public const string LicenseDialog = "BetterMods.Gui.GuiDialogLicensePrompt";
    public const string OpenPageDialog = "BetterMods.Gui.GuiDialogOpenModPage";
    public const string PerformanceDialog = "BetterMods.Gui.GuiDialogModPerformance";
    public const string PurgeRules = "BetterMods.Profiles.VersionPurgeRules";
    public const string RestoreRules = "BetterMods.Profiles.WorldRestoreRules";

    /// <summary>
    /// The config editor's controls since BetterMods 1.2.10: subclasses of vanilla's that only add clipping to the drawing
    /// (<c>GuiElementClippedTextInput</c>, ...Switch, ...). Optional: older builds use vanilla's own types.
    /// </summary>
    public const string ClippedPrefix = "BetterMods.Gui.GuiElementClipped";

    /// <summary>
    /// OPTIONAL, so in none of the member lists below: the question screens' public string property with the popup's language-free id
    /// (<see cref="UixBetterModsPopupKinds.ById"/>; first seen in BetterMods 1.2.15). Missing = the kind comes from the title, no miss.
    /// </summary>
    public const string PopupKindProperty = "PopupKind";

    /// <summary>The confirm screen's key constants.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ConfirmMembers = new (string, string)[]
    {
        (Confirm, "CancelButtonKey"),
        (Confirm, "ConfirmButtonKey"),
        (Confirm, "ExtraButtonKey"),
        (Confirm, "BodyKey"),
        (Confirm, "ScrollbarKey"),
    };

    /// <summary>The text prompt's key constants.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> TextPromptMembers = new (string, string)[]
    {
        (TextPrompt, "CancelButtonKey"),
        (TextPrompt, "ConfirmButtonKey"),
        (TextPrompt, "NameKey"),
        (TextPrompt, "DescriptionKey"),
        (TextPrompt, "ErrorKey"),
    };

    /// <summary>The profile mismatch screen's key constants.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ProfileMismatchMembers = new (string, string)[]
    {
        (ProfileMismatch, "CancelButtonKey"),
        (ProfileMismatch, "PlayButtonKey"),
        (ProfileMismatch, "SwitchButtonKey"),
        (ProfileMismatch, "MigrateButtonKey"),
        (ProfileMismatch, "BodyKey"),
        (ProfileMismatch, "ScrollbarKey"),
    };

    /// <summary>The config editor's constants (its composer name; the shared editor's element keys). Its private <c>Compose()</c> is checked in the mod.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ConfigEditorMembers = new (string, string)[]
    {
        (ConfigEditorScreen, "ComposerName"),
        (ConfigEditor, "ScrollbarKey"),
        (ConfigEditor, "CancelButtonKey"),
        (ConfigEditor, "SaveButtonKey"),
    };

    /// <summary>The mod DB browser: its rebuild, the keys BetterUIX reads, and the row element's fonts / compose (group 3).</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ModDbBrowserMembers = new (string, string)[]
    {
        (ModDbBrowserScreen, "Rebuild"),
        (ModDbBrowserUi, "TitleKey"),
        (ModDbBrowserUi, "InstallKey"),
        (ModRow, "ComposeElements"),
        (ModRow, "titleFont"),
        (ModRow, "metaFont"),
        (ModRow, "sublineFont"),
        (ModRow, "authorFont"),
    };

    /// <summary>The Mods screen's two popups (version picker, rename panel): the frame and the body / hover / button bakes (group 3).</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ModsPopupMembers = new (string, string)[]
    {
        (PopupChrome, "ComposeFrame"),
        (VersionMenu, "ComposeBody"),
        (VersionMenu, "ComposeHover"),
        (RenamePanel, "ComposeBody"),
        (RenamePanel, "ComposeButtonState"),
    };

    /// <summary>The license window: the shared view's element keys.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> LicenseMembers = new (string, string)[]
    {
        (LicenseScreen, "Compose"),
        (LicenseView, "AcceptKey"),
        (LicenseView, "BodyKey"),
        (LicenseView, "ScrollbarKey"),
    };

    /// <summary>The install queue: its element keys, and what its card draws.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> QueueMembers = new (string, string)[]
    {
        (QueueScreen, "Compose"),
        (QueueScreen, "BackButtonKey"),
        (QueueScreen, "ClearButtonKey"),
        (QueueScreen, "InstallButtonKey"),
        (QueueScreen, "ScrollbarKey"),
        (QueueScreen, "StatusKey"),
        (QueueCard, "ComposeElements"),
        (QueueCard, "title"),
        (QueueCard, "subline"),
        (QueueCard, "status"),
        (QueueCard, "statusIsError"),
        (QueueCard, "hasCheckbox"),
        (QueueCard, "isChecked"),
        (QueueCard, "dimmed"),
        (QueueCard, "cardTexture"),
    };

    /// <summary>The log window: its element keys and the method that writes the status line.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> LogMembers = new (string, string)[]
    {
        (LogScreen, "Compose"),
        (LogScreen, "SetStatus"),
        (LogScreen, "CloseButtonKey"),
        (LogScreen, "OpenFileButtonKey"),
        (LogScreen, "CopyButtonKey"),
        (LogScreen, "BodyKey"),
        (LogScreen, "StatusKey"),
        (LogScreen, "ScrollbarKey"),
    };

    /// <summary>The progress window.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ProgressMembers = new (string, string)[]
    {
        (ProgressScreen, "Compose"),
        (ProgressScreen, "StatusKey"),
    };

    /// <summary>The notifications: drawing, baking, and what one notification holds.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ToastMembers = new (string, string)[]
    {
        (Toast, "Render"),
        (Toast, "Bake"),
        (Toast, "Toasts"),
        (Toast, "Gate"),
        (ToastItem, "Kind"),
        (ToastItem, "Text"),
        (ToastItem, "Detail"),
        (ToastItem, "Texture"),
        (ToastItem, "BakedScale"),
        (ToastItem, "X"),
        (ToastItem, "Y"),
        (ToastItem, "Width"),
        (ToastItem, "Height"),
    };

    /// <summary>The pairs of <paramref name="members"/> that <paramref name="exists"/> does not find ("Type.Member"); empty = the contract holds.</summary>
    public static IReadOnlyList<string> Missing(IReadOnlyList<(string Type, string Member)> members, Func<string, string, bool> exists)
    {
        ArgumentNullException.ThrowIfNull(members);
        ArgumentNullException.ThrowIfNull(exists);
        var missing = new List<string>();
        foreach ((string type, string member) in members)
        {
            bool found;
            try
            {
                found = exists(type, member);
            }
            catch (Exception)
            {
                found = false;
            }
            if (!found)
            {
                missing.Add(type + "." + member);
            }
        }
        return missing;
    }
}
