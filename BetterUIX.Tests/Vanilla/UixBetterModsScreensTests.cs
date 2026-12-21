using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Vanilla;
using Xunit;

namespace BetterUIX.Tests.Vanilla;

/// <summary>BetterMods popups / screens restyle (main menu round 3): <see cref="UixBetterModsPopupKinds"/> and button roles.</summary>
public class UixBetterModsPopupKindsTests
{
    private static void AssertKind(string title, UixIcon? icon, UixBetterModsTone tone, UixButtonVariant confirm)
        => Assert.Equal(new UixBetterModsPopupKind(icon, tone, confirm), UixBetterModsPopupKinds.For(title));

    [Theory]
    [InlineData("Delete playstyle?")]
    [InlineData("Delete profile \"Survival\"?")]
    [InlineData("Delete ")]
    public void Delete_TrashDangerDanger(string title) => AssertKind(title, UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger);

    [Theory]
    [InlineData("Cannot install this mod")]
    [InlineData("Could not download")]
    [InlineData("Nothing to import")]
    [InlineData("Profile not copied")]
    public void Failures_XCircleDangerPrimary(string title) => AssertKind(title, UixIcon.XCircle, UixBetterModsTone.Danger, UixButtonVariant.Primary);

    [Theory]
    [InlineData("Install a release made for 1.21?")]
    [InlineData("Install an untagged release?")]
    [InlineData("Install a release for another game version?")]
    [InlineData("Install releases made for 1.21?")]
    [InlineData("Some mods were not installed")]
    [InlineData("Releases for 1.21 only")]
    [InlineData("Replace playstyle?")]
    [InlineData("Remove comments?")]
    public void Warnings_AlertTriangleWarningPrimary(string title)
        => AssertKind(title, UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary);

    [Fact]
    public void Restart_RefreshWarningPrimary() => AssertKind("Restart the game?", UixIcon.Refresh, UixBetterModsTone.Warning, UixButtonVariant.Primary);

    [Fact]
    public void PleaseWait_ClockInfo() => AssertKind("Please wait", UixIcon.Clock, UixBetterModsTone.Info, UixButtonVariant.Primary);

    [Fact]
    public void OpenModPage_ExternalLinkInfo() => AssertKind("Open mod page?", UixIcon.ExternalLink, UixBetterModsTone.Info, UixButtonVariant.Primary);

    [Theory]
    [InlineData("Import profile")]
    [InlineData("Migrate profile")]
    [InlineData("Install queued")]
    public void ImportMigrateQueued_DownloadInfo(string title) => AssertKind(title, UixIcon.Download, UixBetterModsTone.Info, UixButtonVariant.Primary);

    [Fact]
    public void ChooseAProfile_LayersInfo() => AssertKind("Choose a profile", UixIcon.Layers, UixBetterModsTone.Info, UixButtonVariant.Primary);

    [Fact]
    public void SavePlaystyle_BookmarkInfo() => AssertKind("Save playstyle", UixIcon.Bookmark, UixBetterModsTone.Info, UixButtonVariant.Primary);

    /// <summary>The headlines of <c>GuiScreenProfileMismatch</c> (playground <c>mismatchHeadline</c>).</summary>
    [Theory]
    [InlineData("1 mod this world used is not enabled")]
    [InlineData("3 mods this world used are not enabled")]
    [InlineData("A profile matches this world exactly")]
    [InlineData("This world's profile is for 1.21.x")]
    [InlineData("The mods set now are for 1.21.x")]
    [InlineData("Mod Profile Mismatch")]
    public void MismatchHeadlines_LayersWarning(string title) => AssertKind(title, UixIcon.Layers, UixBetterModsTone.Warning, UixButtonVariant.Primary);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Please confirm")]
    [InlineData("delete playstyle?")] // case-sensitive, like the JS regexes
    [InlineData("Undelete thing")]
    [InlineData(" Delete with a leading space")]
    public void Unknown_Neutral(string? title)
    {
        Assert.Equal(UixBetterModsPopupKinds.Neutral, UixBetterModsPopupKinds.For(title));
        Assert.Equal(new UixBetterModsPopupKind(null, UixBetterModsTone.Neutral, UixButtonVariant.Primary), UixBetterModsPopupKinds.Neutral);
    }

    [Fact]
    public void FirstMatchWins()
    {
        // "Delete" row before the failure row; the Install-release row before "Releases for".
        AssertKind("Delete failed: Cannot undo", UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger);
        AssertKind("Install releases made for 1.20? Releases for ", UixIcon.AlertTriangle, UixBetterModsTone.Warning, UixButtonVariant.Primary);
        // the mismatch row is not anchored, but every earlier anchored row is tried first
        AssertKind("Delete 2 mods this world used", UixIcon.Trash, UixBetterModsTone.Danger, UixButtonVariant.Danger);
        AssertKind("Warning: 2 mods this world used", UixIcon.Layers, UixBetterModsTone.Warning, UixButtonVariant.Primary);
    }

    [Fact]
    public void Table_FourteenRows_OnlyDeleteIsDanger()
    {
        Assert.Equal(14, UixBetterModsPopupKinds.Table.Count);
        Assert.Single(UixBetterModsPopupKinds.Table, r => r.Kind.Confirm == UixButtonVariant.Danger);
        Assert.All(UixBetterModsPopupKinds.Table, r => Assert.NotNull(r.Kind.Icon));
    }

    // ---------- by BetterMods' popup id ----------

    /// <summary>
    /// A row of <see cref="UixBetterModsPopupKinds.Table"/>: BetterMods' id for it (null = none) and the English titles BetterMods gives such
    /// a pop-up, as they are written in its code (the keys of its language files).
    /// </summary>
    internal static readonly IReadOnlyList<(string? Id, string[] Titles)> Rows = new (string?, string[])[]
    {
        ("delete", new[] { "Delete playstyle" }),
        ("failed", new[] { "Cannot import profile", "Could not save playstyle", "Nothing to import", "Profile not copied" }),
        ("install-other-game-version", new[]
        {
            "Install a release made for {0}?", "Install an untagged release?", "Install releases made for {0}?", "Install a release for another game version?",
        }),
        ("restart", new[] { "Restart the game" }),
        ("wait", new[] { "Please wait" }),
        ("open-mod-page", new[] { "Open mod page" }),
        ("import-profile", new[] { "Import profile", "Migrate profile" }),
        ("choose-profile", new[] { "Choose a profile" }),
        (null, new[] { "Install queued" }),
        ("import-result", new[] { "Some mods were not installed", "Releases for {0}" }),
        ("replace-playstyle", new[] { "Replace playstyle?" }),
        ("remove-comments", new[] { "Remove comments?" }),
        ("save-playstyle", new[] { "Save playstyle" }),
        ("profile-mismatch", new[]
        {
            "{0} mods this world used are not enabled", "A profile matches this world exactly", "This world's profile is for {0}",
            "The mods set now are for {0}", "Mod Profile Mismatch",
        }),
    };

    /// <summary>A title as the player sees it.</summary>
    internal static string Shown(string title) => title.Replace("{0}", "1.21", StringComparison.Ordinal);

    [Fact]
    public void ById_ThirteenIds_EachIsItsTableRow()
    {
        Assert.Equal(UixBetterModsPopupKinds.Table.Count, Rows.Count);
        Assert.Equal(13, UixBetterModsPopupKinds.ById.Count);
        Assert.Equal(Rows.Select(r => r.Id).OfType<string>().Order(StringComparer.Ordinal), UixBetterModsPopupKinds.ById.Keys.Order(StringComparer.Ordinal));
        for (int i = 0; i < Rows.Count; i++)
        {
            if (Rows[i].Id is { } id)
            {
                Assert.True(UixBetterModsPopupKinds.ById[id] == UixBetterModsPopupKinds.Table[i].Kind, $"\"{id}\" is not the kind of table row {i}");
            }
        }
        Assert.Null(Rows[8].Id);
        Assert.Matches(UixBetterModsPopupKinds.Table[8].Match, "Install queued");
    }

    [Fact]
    public void KnownId_WinsOverAnyTitle()
    {
        foreach ((string id, UixBetterModsPopupKind kind) in UixBetterModsPopupKinds.ById)
        {
            foreach (string? title in Rows.SelectMany(r => r.Titles).Select(Shown).Concat(new[] { null, "", "Spielstil l\u00F6schen", "Please confirm" }))
            {
                Assert.True(UixBetterModsPopupKinds.For(id, title) == kind, $"For(\"{id}\", \"{title}\") is not the kind of the id");
            }
        }
    }

    /// <summary>No id, BetterMods' id for "nothing special", an id we do not know (ids are ordinal): the title decides, as without ids.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("other")]
    [InlineData("some-newer-id")]
    [InlineData("Delete")]
    public void NoKnownId_TheTitleDecides(string? id)
    {
        for (int i = 0; i < Rows.Count; i++)
        {
            foreach (string title in Rows[i].Titles.Select(Shown))
            {
                Assert.True(UixBetterModsPopupKinds.For(title) == UixBetterModsPopupKinds.Table[i].Kind, $"\"{title}\" is not table row {i}");
                Assert.Equal(UixBetterModsPopupKinds.For(title), UixBetterModsPopupKinds.For(id, title));
            }
        }
        foreach (string? title in new[] { null, "", "Please confirm" })
        {
            Assert.Equal(UixBetterModsPopupKinds.Neutral, UixBetterModsPopupKinds.For(id, title));
        }
    }

    // ---------- ButtonVariant ----------

    private static readonly UixBetterModsPopupKind DeleteKind = UixBetterModsPopupKinds.For("Delete x");
    private static readonly UixBetterModsPopupKind InfoKind = UixBetterModsPopupKinds.For("Open mod page");

    [Fact]
    public void ButtonVariant_Cancel_OutlineOrPrimaryWhenAlone()
    {
        Assert.Equal(UixButtonVariant.Outline, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Cancel, DeleteKind));
        Assert.Equal(UixButtonVariant.Primary, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Cancel, DeleteKind, onlyCancel: true));
    }

    [Fact]
    public void ButtonVariant_Confirm_ByKind_NeutralIsPrimary()
    {
        Assert.Equal(UixButtonVariant.Danger, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Confirm, DeleteKind));
        Assert.Equal(UixButtonVariant.Primary, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Confirm, InfoKind));
        Assert.Equal(UixButtonVariant.Primary, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Confirm, UixBetterModsPopupKinds.Neutral));
    }

    [Fact]
    public void ButtonVariant_Extra_Outline_Reset_Ghost()
    {
        Assert.Equal(UixButtonVariant.Outline, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Extra, DeleteKind));
        Assert.Equal(UixButtonVariant.Ghost, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Reset, UixBetterModsPopupKinds.Neutral));
    }

    [Fact]
    public void ButtonVariant_Mismatch_PlayPrimaryOnlyWithoutAlternative_SwitchMigratePrimary()
    {
        UixBetterModsPopupKind k = UixBetterModsPopupKinds.For("Mod Profile Mismatch");
        Assert.Equal(UixButtonVariant.Primary, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Play, k));
        Assert.Equal(UixButtonVariant.Outline, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Play, k, hasAlternative: true));
        Assert.Equal(UixButtonVariant.Primary, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Switch, k));
        Assert.Equal(UixButtonVariant.Primary, UixBetterModsPopupKinds.ButtonVariant(UixBetterModsButtonRole.Migrate, k, hasAlternative: true));
    }

    [Fact]
    public void ButtonVariant_UnknownRole_Outline()
        => Assert.Equal(UixButtonVariant.Outline, UixBetterModsPopupKinds.ButtonVariant((UixBetterModsButtonRole)99, InfoKind));
}

/// <summary>The BetterMods reflection contract (<see cref="UixBetterModsPopupContract"/>), pure side.</summary>
public class UixBetterModsPopupContractTests
{
    internal static IEnumerable<(string Name, IReadOnlyList<(string Type, string Member)> Members, int Count)> Lists()
    {
        yield return ("Confirm", UixBetterModsPopupContract.ConfirmMembers, 5);
        yield return ("TextPrompt", UixBetterModsPopupContract.TextPromptMembers, 5);
        yield return ("ProfileMismatch", UixBetterModsPopupContract.ProfileMismatchMembers, 6);
        yield return ("ConfigEditor", UixBetterModsPopupContract.ConfigEditorMembers, 4);
        yield return ("ModDbBrowser", UixBetterModsPopupContract.ModDbBrowserMembers, 8);
        yield return ("ModsPopups", UixBetterModsPopupContract.ModsPopupMembers, 5);
    }

    [Fact]
    public void MemberCounts_5_5_6_4_8_5_NoDuplicates()
    {
        foreach ((string name, IReadOnlyList<(string Type, string Member)> members, int count) in Lists())
        {
            Assert.True(members.Count == count, $"{name}: {members.Count} members, expected {count}");
            Assert.True(members.Distinct().Count() == members.Count, $"{name}: duplicate members");
            Assert.All(members, m => Assert.StartsWith("BetterMods.Gui.", m.Type, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void TypeNameConstants()
    {
        Assert.Equal("BetterMods.Gui.GuiScreenBetterModsConfirm", UixBetterModsPopupContract.Confirm);
        Assert.Equal("BetterMods.Gui.GuiScreenBetterModsTextPrompt", UixBetterModsPopupContract.TextPrompt);
        Assert.Equal("BetterMods.Gui.GuiScreenProfileMismatch", UixBetterModsPopupContract.ProfileMismatch);
        Assert.Equal("BetterMods.Gui.GuiScreenConfigEditor", UixBetterModsPopupContract.ConfigEditorScreen);
        Assert.Equal("BetterMods.Gui.ConfigEditor", UixBetterModsPopupContract.ConfigEditor);
        Assert.Equal("BetterMods.Gui.GuiScreenModDbBrowser", UixBetterModsPopupContract.ModDbBrowserScreen);
        Assert.Equal("BetterMods.Gui.ModDbBrowserUi", UixBetterModsPopupContract.ModDbBrowserUi);
        Assert.Equal("BetterMods.Gui.GuiElementModRow", UixBetterModsPopupContract.ModRow);
        Assert.Equal("BetterMods.Gui.GuiElementVersionMenu", UixBetterModsPopupContract.VersionMenu);
        Assert.Equal("BetterMods.Gui.GuiElementRenamePanel", UixBetterModsPopupContract.RenamePanel);
        Assert.Equal("BetterMods.Gui.PopupChrome", UixBetterModsPopupContract.PopupChrome);
    }

    /// <summary>The popup id is optional: a BetterMods without it must not count as a contract miss (the title decides then).</summary>
    [Fact]
    public void PopupKindProperty_IsNotARequiredMember()
    {
        Assert.Equal("PopupKind", UixBetterModsPopupContract.PopupKindProperty);
        Assert.DoesNotContain(
            UixBetterModsPopupContract.ConfirmMembers.Concat(UixBetterModsPopupContract.TextPromptMembers).Concat(UixBetterModsPopupContract.ProfileMismatchMembers),
            m => m.Member == UixBetterModsPopupContract.PopupKindProperty);
    }

    [Fact]
    public void Missing_AllFound_Empty()
        => Assert.Empty(UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ConfirmMembers, (_, _) => true));

    [Fact]
    public void Missing_OneFalse_ListsTypeDotMember()
    {
        IReadOnlyList<string> missing = UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ConfirmMembers, (_, m) => m != "BodyKey");
        Assert.Equal(new[] { "BetterMods.Gui.GuiScreenBetterModsConfirm.BodyKey" }, missing);
    }

    [Fact]
    public void Missing_ThrowingResolver_CountsAsMissing_InOrder()
    {
        IReadOnlyList<string> missing = UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ModsPopupMembers,
            (t, _) => t == UixBetterModsPopupContract.PopupChrome ? throw new InvalidOperationException("boom") : true);
        Assert.Equal(new[] { "BetterMods.Gui.PopupChrome.ComposeFrame" }, missing);
        Assert.Equal(5, UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ModsPopupMembers, (_, _) => throw new Exception()).Count);
    }

    [Fact]
    public void Missing_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => UixBetterModsPopupContract.Missing(null!, (_, _) => true));
        Assert.Throws<ArgumentNullException>(() => UixBetterModsPopupContract.Missing(UixBetterModsPopupContract.ConfirmMembers, null!));
    }
}

/// <summary>
/// The BetterMods layout / text constants BetterUIX mirrors, pinned to BetterMods 1.2.x's own private constants: the C# side always
/// (literal pins), and BetterMods.dll itself when it is installed (read through System.Reflection.Metadata; nothing is loaded).
/// </summary>
public class UixBetterModsLayoutPinTests
{
    private const string Confirm = "GuiScreenBetterModsConfirm";
    private const string Prompt = "GuiScreenBetterModsTextPrompt";
    private const string Mismatch = "GuiScreenProfileMismatch";
    private const string EditorScreen = "GuiScreenConfigEditor";
    private const string Editor = "ConfigEditor";
    private const string Browser = "GuiScreenModDbBrowser";
    private const string BrowserLayout = "ModDbBrowserLayout";
    private const string ModRow = "GuiElementModRow";

    /// <summary>(C# const, BetterMods type in BetterMods.Gui, BetterMods const, value).</summary>
    public static IEnumerable<object[]> NumericPins()
    {
        Type p = typeof(UixBetterModsPopupLayout);
        Type e = typeof(UixBetterModsEditorLayout);
        Type b = typeof(UixBetterModsBrowserLayout);
        object[] Pin(Type t, string cs, string bmType, string bm, double v) => new object[] { t.Name, cs, bmType, bm, v };
        return new[]
        {
            Pin(p, "TitleHeight", Confirm, "TitleHeight", 34), Pin(p, "TitleGap", Confirm, "TitleGap", 10), Pin(p, "ButtonGap", Confirm, "ButtonGap", 14),
            Pin(p, "ButtonRowHeight", Confirm, "ButtonRowHeight", 40), Pin(p, "ScrollbarGutter", Confirm, "ScrollbarGutter", 40),
            Pin(p, "MinBodyHeight", Confirm, "MinBodyHeight", 60), Pin(p, "ConfirmWidth", Confirm, "PreferredDialogWidth", 560),
            Pin(p, "ButtonPadX", Confirm, "ButtonPadX", 10), Pin(p, "ButtonSpacing", Confirm, "ButtonSpacing", 12),
            Pin(p, "TitleHeight", Mismatch, "TitleHeight", 34), Pin(p, "TitleGap", Mismatch, "TitleGap", 10), Pin(p, "ButtonGap", Mismatch, "ButtonGap", 14),
            Pin(p, "ButtonRowHeight", Mismatch, "ButtonRowHeight", 40), Pin(p, "ScrollbarGutter", Mismatch, "ScrollbarGutter", 40),
            Pin(p, "MinBodyHeight", Mismatch, "MinBodyHeight", 60),
            Pin(p, "TitleHeight", Prompt, "TitleHeight", 34), Pin(p, "ButtonRowHeight", Prompt, "ButtonRowHeight", 40),
            Pin(p, "PromptWidth", Prompt, "PreferredDialogWidth", 480), Pin(p, "PromptMinWidth", Prompt, "MinDialogWidth", 260),
            Pin(p, "PromptLabelHeight", Prompt, "LabelHeight", 24), Pin(p, "PromptInputHeight", Prompt, "InputHeight", 30),
            Pin(p, "PromptFieldGap", Prompt, "FieldGap", 10), Pin(p, "PromptErrorHeight", Prompt, "ErrorHeight", 22),
            Pin(p, "PromptButtonGap", Prompt, "ButtonGap", 12),

            Pin(e, "TitleHeight", EditorScreen, "TitleHeight", 34), Pin(e, "TitleGap", EditorScreen, "TitleGap", 8),
            Pin(e, "PreferredWidth", EditorScreen, "PreferredWidth", 720), Pin(e, "MinWidth", EditorScreen, "MinWidth", 360),
            Pin(e, "MaxContentHeight", EditorScreen, "MaxContentHeight", 680), Pin(e, "MinContentHeight", EditorScreen, "MinContentHeight", 260),
            Pin(e, "RowHeight", Editor, "RowHeight", 26), Pin(e, "RowGap", Editor, "RowGap", 6), Pin(e, "LineGap", Editor, "LineGap", 8),
            Pin(e, "StatusHeight", Editor, "StatusHeight", 20), Pin(e, "ButtonHeight", Editor, "ButtonHeight", 30),
            Pin(e, "LabelLineHeight", Editor, "LabelLineHeight", 20), Pin(e, "MaxLabelLines", Editor, "MaxLabelLines", 2),
            Pin(e, "NoteHeight", Editor, "NoteHeight", 16), Pin(e, "ScrollbarGutter", Editor, "ScrollbarGutter", 26),
            Pin(e, "HoverWidth", Editor, "HoverWidth", 340),

            Pin(b, "TitleHeight", Browser, "TitleHeight", 30), Pin(b, "ControlsY", Browser, "ControlsY", 40),
            Pin(b, "FooterHeight", Browser, "FooterHeight", 30), Pin(b, "DetailHeaderY", Browser, "DetailHeaderY", 36),
            Pin(b, "DetailBodyTop", Browser, "DetailBodyTop", 58), Pin(b, "RowHeight", BrowserLayout, "RowHeight", 50),
            Pin(b, "RowGap", BrowserLayout, "RowGap", 4), Pin(b, "BarRowHeight", BrowserLayout, "BarRowHeight", 30),
            Pin(b, "BarRowGap", BrowserLayout, "BarRowGap", 8), Pin(b, "RowHeight", ModRow, "UnscaledHeight", 50),
            Pin(b, "RowPad", ModRow, "Pad", 5), Pin(b, "LogoBox", ModRow, "LogoBox", 40),
        };
    }

    private static Type CsType(string name) => typeof(UixBetterModsPopupLayout).Assembly.GetType("BetterUIX.Controls.Vanilla." + name, throwOnError: true)!;

    [Theory]
    [MemberData(nameof(NumericPins))]
    public void CSharpConst_EqualsTheBetterModsLiteral(string csType, string csName, string bmType, string bmName, double value)
    {
        FieldInfo? f = CsType(csType).GetField(csName, BindingFlags.Public | BindingFlags.Static);
        Assert.True(f is { IsLiteral: true }, $"{csType}.{csName} is not a public const");
        Assert.True(Convert.ToDouble(f!.GetRawConstantValue()) == value, $"{csType}.{csName} = {f.GetRawConstantValue()}, BetterMods {bmType}.{bmName} = {value}");
    }

    [BetterModsInstalledTheory]
    [MemberData(nameof(NumericPins))]
    public void BetterModsConst_EqualsTheLiteral(string csType, string csName, string bmType, string bmName, double value)
    {
        object? bm = BetterModsMetadata.Instance.Constant("BetterMods.Gui." + bmType, bmName);
        Assert.True(bm is not null, $"BetterMods.Gui.{bmType}.{bmName} (mirrored by {csType}.{csName}) is no longer a constant in {BetterModsMetadata.Instance.Source}");
        Assert.True(Convert.ToDouble(bm) == value, $"BetterMods.Gui.{bmType}.{bmName} = {bm}, BetterUIX mirrors {value} ({csType}.{csName})");
    }

    [Fact]
    public void Text_CSharpLiterals()
    {
        Assert.Equal("mainmenu-bettermods-configeditor", UixBetterModsText.EditorComposer);
        Assert.Equal("Comma-separated", UixBetterModsText.ListHint);
        Assert.Equal("This mod does not describe these settings; every value is shown as found in the file.", UixBetterModsText.UndeclaredNote);
    }

    [BetterModsInstalledFact]
    public void Text_ConstsMatchBetterMods()
    {
        BetterModsMetadata m = BetterModsMetadata.Instance;
        Assert.Equal(UixBetterModsText.EditorComposer, m.Constant("BetterMods.Gui.GuiScreenConfigEditor", "ComposerName"));
        Assert.Equal(UixBetterModsText.ListHint, m.EnglishText("BetterMods.Gui.ConfigEditor", "ListHint"));
        Assert.Equal(UixBetterModsText.UndeclaredNote, m.EnglishText("BetterMods.Gui.ConfigEditor", "UndeclaredNote"));
        // Neither a string nor a translated text.
        Assert.Null(m.EnglishText("BetterMods.Gui.ConfigEditor", "NoSuchMember"));
        Assert.Null(m.EnglishText("BetterMods.Gui.ConfigEditor", ".ctor"));
    }

    /// <summary>
    /// Only the body <c>return Tr.T("...")</c> gives its text: a string literal, the empty argument array, the call and the return, with
    /// nothing else but nops.
    /// </summary>
    [Fact]
    public void TranslatedLiteral_OnlyTheOneShape()
    {
        const int text = 0x70000123, empty = 0x2B000001, translate = 0x06000042, other = 0x06000043;
        static byte[] Op(byte code, int token) => new[] { code }.Concat(BitConverter.GetBytes(token)).ToArray();
        static byte[] Il(params byte[][] parts) => parts.SelectMany(p => p).ToArray();
        static int? Find(byte[] il) => BetterModsMetadata.TranslatedLiteral(il, t => t == empty, t => t == translate);
        byte[] load = Op(0x72, text), array = Op(0x28, empty), call = Op(0x28, translate), ret = { 0x2A }, nop = { 0x00 };

        Assert.Equal(text, Find(Il(load, array, call, ret)));
        Assert.Equal(text, Find(Il(nop, load, array, nop, call, nop, ret)));
        foreach (byte[] wrong in new[]
        {
            Array.Empty<byte>(), Il(ret), Il(load, ret), Il(load, array, call), Il(load, call, ret), Il(load, array, Op(0x28, other), ret),
            Il(load, Op(0x28, other), call, ret), Il(load, load, array, call, ret), Il(load, array, call, load, ret),
            Il(load, array, call, call, ret), Il(load, array, call, ret, ret), Il(Op(0x20, text), array, call, ret),
            Il(load, array, Op(0x6F, translate), ret), Il(load, array, call, ret)[..^3],
        })
        {
            Assert.Null(Find(wrong));
        }
    }

    /// <summary>Every BM_TEXT string BetterUIX matches on still occurs in BetterMods (as a string literal or a string const).</summary>
    [BetterModsInstalledFact]
    public void Text_EveryStringOccursInBetterMods()
    {
        IReadOnlyList<string> strings = BetterModsMetadata.Instance.AllStrings;
        string[] missing = typeof(UixBetterModsText).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (f.Name, Value: (string)f.GetRawConstantValue()!))
            .Where(t => !strings.Any(s => s.Contains(t.Value, StringComparison.Ordinal)))
            .Select(t => $"{t.Name} = \"{t.Value}\"")
            .ToArray();
        Assert.True(missing.Length == 0, $"UixBetterModsText strings not found in {BetterModsMetadata.Instance.Source}: [{string.Join(", ", missing)}]");
    }

    /// <summary>The installed BetterMods satisfies every member list of the contract (the restyle would otherwise stay off per screen).</summary>
    [BetterModsInstalledFact]
    public void Contract_HoldsAgainstTheInstalledBetterMods()
    {
        BetterModsMetadata m = BetterModsMetadata.Instance;
        var missing = new List<string>();
        foreach ((string name, IReadOnlyList<(string Type, string Member)> members, int _) in UixBetterModsPopupContractTests.Lists())
        {
            missing.AddRange(UixBetterModsPopupContract.Missing(members, m.HasMember).Select(x => name + ": " + x));
        }
        Assert.True(missing.Count == 0, $"Contract members missing in {m.Source}: [{string.Join(", ", missing)}]");
    }
}

/// <summary>
/// <see cref="UixBetterModsPopupKinds.ById"/> against the installed BetterMods: its id constants, the ids its code really gives its pop-ups,
/// and its translated titles. Skipped for a BetterMods without popup ids, where the title decides: a supported fallback.
/// </summary>
public class UixBetterModsPopupIdTests
{
    /// <summary>BetterMods' id for a pop-up of no special kind.</summary>
    private const string Other = "other";

    [BetterModsWithPopupIdsFact]
    public void Contract_SameIds_AndEveryQuestionScreenHasOne()
    {
        BetterModsMetadata m = BetterModsMetadata.Instance;
        Assert.Equal(UixBetterModsPopupKinds.ById.Keys.Append(Other).Order(StringComparer.Ordinal),
            m.Constants(BetterModsMetadata.PopupKinds).Values.Cast<string>().Order(StringComparer.Ordinal));
        Assert.All(BetterModsMetadata.QuestionScreens, screen => Assert.True(m.HasPublicStringProperty(screen, UixBetterModsPopupContract.PopupKindProperty),
            $"{screen} has no public string property {UixBetterModsPopupContract.PopupKindProperty} in {m.Source}"));
    }

    /// <summary>Every id BetterMods' code gives a pop-up is one we know (or <see cref="Other"/>).</summary>
    [BetterModsWithPopupIdsFact]
    public void EveryIdBetterModsPasses_IsKnown()
    {
        (string Method, string Id)[] passed = BetterModsMetadata.Instance.Methods.SelectMany(m => m.Questions.Select(q => (Method: m.Name, q.Id)))
            .Where(q => q.Id is not null).Select(q => (q.Method, q.Id!)).ToArray();
        Assert.NotEmpty(passed);
        string[] unknown = passed.Where(q => q.Id != Other && !UixBetterModsPopupKinds.ById.ContainsKey(q.Id)).Select(q => $"{q.Method}: \"{q.Id}\"").ToArray();
        Assert.True(unknown.Length == 0, $"BetterMods popup ids BetterUIX does not know: [{string.Join(", ", unknown)}]");
        // The mismatch screen has one fixed id, returned by its property.
        BetterModsMetadata.MethodUse getter = Assert.Single(BetterModsMetadata.Instance.Methods,
            m => m.Name == UixBetterModsPopupContract.ProfileMismatch + ".get_" + UixBetterModsPopupContract.PopupKindProperty);
        Assert.Equal(new[] { "profile-mismatch" }, getter.Literals);
    }

    /// <summary>
    /// The pop-ups BetterMods opens with a title written at the call: the method with that title passes the id we expect for it. (Restart, wait
    /// and remove-comments get their title from another method, so their pairs cannot be read this way.)
    /// </summary>
    [BetterModsWithPopupIdsTheory]
    [InlineData("Delete playstyle", "delete")]
    [InlineData("Replace playstyle?", "replace-playstyle")]
    [InlineData("Save playstyle", "save-playstyle")]
    [InlineData("Open mod page", "open-mod-page")]
    [InlineData("Choose a profile", "choose-profile")]
    [InlineData("Import profile", "import-profile")]
    [InlineData("Migrate profile", "import-profile")]
    [InlineData("Some mods were not installed", "import-result")]
    [InlineData("Releases for {0}", "import-result")]
    [InlineData("Install a release for another game version?", "install-other-game-version")]
    [InlineData("Profile not copied", "failed")]
    public void TitleAtTheCall_GetsTheExpectedId(string title, string id)
    {
        // Other methods use some of these texts too (as a button's label); they open no question.
        BetterModsMetadata.MethodUse[] calls = BetterModsMetadata.Instance.Methods.Where(m => m.Questions.Count > 0 && m.Literals.Contains(title)).ToArray();
        Assert.True(calls.Length > 0, $"No method of {BetterModsMetadata.Instance.Source} opens a question titled \"{title}\"");
        Assert.All(calls, m => Assert.All(m.Questions, q => Assert.True(q.Id == id, $"{m.Name} opens \"{title}\" as \"{q.Id}\", expected \"{id}\"")));
    }

    public static IEnumerable<object[]> RowsWithId()
        => UixBetterModsPopupKindsTests.Rows.Where(r => r.Id is not null).Select(r => new object[] { r.Id!, r.Titles });

    /// <summary>
    /// A pop-up looks the same in every language BetterMods ships. The translated title alone is always neutral: that is why the ids are
    /// needed (without them, only English pop-ups have their look).
    /// </summary>
    [BetterModsWithPopupIdsTheory]
    [MemberData(nameof(RowsWithId))]
    public void Translated_SameKindAsEnglish_OnlyById(string id, string[] titles)
    {
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string[]>> languages = BetterModsMetadata.Instance.Languages;
        Assert.All(new[] { "de", "fr", "ru", "ja" }, l => Assert.Contains(l, languages.Keys));
        var wrong = new List<string>();
        foreach (string title in titles)
        {
            string english = UixBetterModsPopupKindsTests.Shown(title);
            UixBetterModsPopupKind kind = UixBetterModsPopupKinds.For(english);
            Assert.Equal(UixBetterModsPopupKinds.ById[id], kind);
            Assert.Equal(kind, UixBetterModsPopupKinds.For(id, english));
            foreach ((string language, IReadOnlyDictionary<string, string[]> texts) in languages)
            {
                if (!texts.TryGetValue(title, out string[]? forms) || forms.Length == 0)
                {
                    wrong.Add($"{language}: \"{title}\" is not translated");
                    continue;
                }
                foreach (string form in forms)
                {
                    string translated = UixBetterModsPopupKindsTests.Shown(form);
                    if (form.Length == 0 || form == title)
                    {
                        wrong.Add($"{language}: \"{title}\" is empty or still English");
                    }
                    if (UixBetterModsPopupKinds.For(id, translated) != kind)
                    {
                        wrong.Add($"{language}: \"{translated}\" with id \"{id}\" does not look like \"{english}\"");
                    }
                    if (UixBetterModsPopupKinds.For(null, translated) != UixBetterModsPopupKinds.Neutral)
                    {
                        wrong.Add($"{language}: \"{translated}\" is not neutral without an id");
                    }
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>The instruction reader behind these tests: operand sizes, two-byte opcodes, a prefix and a switch (no operand is read as code).</summary>
    [Fact]
    public void Instructions_SizesPrefixAndSwitch()
    {
        byte[] il =
        {
            0x1F, 0x72, // ldc.i4.s with the ldstr byte as its operand
            0x45, 2, 0, 0, 0, 0x73, 0x73, 0x73, 0x73, 0x72, 0x72, 0x72, 0x72, // switch, two targets of newobj / ldstr bytes
            0xFE, 0x16, 1, 0, 0, 0x02, 0x6F, 2, 0, 0, 0x0A, // constrained. + callvirt
            0x21, 1, 2, 3, 4, 5, 6, 7, 8, // ldc.i8
            0x72, 5, 0, 0, 0x70, // ldstr
            0x73, 6, 0, 0, 0x06, // newobj
            0x2A, // ret
        };
        Assert.Equal(new[]
        {
            ("ldc.i4.s", 0), ("switch", 0), ("constrained.", 0x02000001), ("callvirt", 0x0A000002), ("ldc.i8", 0), ("ldstr", 0x70000005),
            ("newobj", 0x06000006), ("ret", 0),
        }, BetterModsMetadata.Instructions(il).Select(i => (i.Code.Name!, i.Token)));
    }
}

/// <summary>Reads BetterMods.dll's metadata (types, members, constants, string literals, method bodies, language files) without loading it.</summary>
internal sealed class BetterModsMetadata
{
    /// <summary>BetterMods' popup id constants (first seen in 1.2.15).</summary>
    public const string PopupKinds = "BetterMods.Gui.PopupKinds";

    /// <summary>The screens that ask a question, so have a popup id.</summary>
    public static readonly IReadOnlyList<string> QuestionScreens = new[]
    {
        UixBetterModsPopupContract.Confirm, UixBetterModsPopupContract.TextPrompt, UixBetterModsPopupContract.ProfileMismatch,
    };

    private const string LanguagePrefix = "BetterMods.Localization.";

    /// <summary>
    /// A method ("Type.Method", nested types as "Outer+Inner"): its string literals, and the question screens it creates, each with the
    /// literal loaded directly before the call: the last argument, popupKind. Null = no literal there (a helper passes its parameter on).
    /// </summary>
    public sealed record MethodUse(string Name, IReadOnlyList<string> Literals, IReadOnlyList<(string Screen, string? Id)> Questions);

    private static readonly IReadOnlyDictionary<short, OpCode> OpCodesByValue = typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(f => (OpCode)f.GetValue(null)!).ToDictionary(c => c.Value);

    private static readonly Lazy<BetterModsMetadata?> Lazy = new(Load);

    private readonly Dictionary<string, (HashSet<string> Members, Dictionary<string, object?> Constants)> types;

    /// <summary>Type and property name -> the literal of a static getter that only translates it (<see cref="TranslatedLiteral"/>).</summary>
    private readonly Dictionary<(string Type, string Member), string> translated;

    /// <summary>"Type.Property" of the string properties with a public instance getter.</summary>
    private readonly HashSet<string> publicStrings;

    private BetterModsMetadata(string source, Dictionary<string, (HashSet<string>, Dictionary<string, object?>)> types, List<string> strings,
        Dictionary<(string, string), string> translated, HashSet<string> publicStrings, List<MethodUse> methods,
        Dictionary<string, IReadOnlyDictionary<string, string[]>> languages)
    {
        this.publicStrings = publicStrings;
        Methods = methods;
        Languages = languages;
        this.translated = translated;
        Source = source;
        this.types = types;
        AllStrings = strings;
    }

    public static BetterModsMetadata Instance => Lazy.Value ?? throw new InvalidOperationException("BetterMods.dll not found.");

    public static bool Available => Lazy.Value is not null;

    public string Source { get; }

    public IReadOnlyList<string> AllStrings { get; }

    /// <summary>The methods with a string literal or a question screen.</summary>
    public IReadOnlyList<MethodUse> Methods { get; }

    /// <summary>The embedded language files: language -> English text -> its translation (a plural text: every form).</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string[]>> Languages { get; }

    /// <summary>This BetterMods has popup ids. Any trace of them counts, so a half-changed contract fails its test instead of skipping it.</summary>
    public bool HasPopupIds => types.ContainsKey(PopupKinds) || QuestionScreens.Any(s => HasMember(s, UixBetterModsPopupContract.PopupKindProperty));

    public IReadOnlyDictionary<string, object?> Constants(string type)
        => types.TryGetValue(type, out var t) ? t.Constants : new Dictionary<string, object?>();

    public bool HasPublicStringProperty(string type, string property) => publicStrings.Contains(type + "." + property);

    public bool HasMember(string type, string member) => types.TryGetValue(type, out var t) && t.Members.Contains(member);

    public object? Constant(string type, string member)
        => types.TryGetValue(type, out var t) && t.Constants.TryGetValue(member, out object? v) ? v : null;

    /// <summary>
    /// The English wording of a text: a string const, or a static property that returns <c>Tr.T("...")</c> (BetterMods translates its texts
    /// by their English wording). Null for anything else.
    /// </summary>
    public string? EnglishText(string type, string member)
        => Constant(type, member) as string ?? translated.GetValueOrDefault((type, member));

    /// <summary>
    /// The user string token of a method body that is exactly <c>return Tr.T("...")</c>, nops aside: ldstr, <c>Array.Empty</c>
    /// (<paramref name="isEmptyArray"/>), <c>Tr.T</c> (<paramref name="isTranslate"/>), ret. Null for any other body.
    /// </summary>
    internal static int? TranslatedLiteral(byte[] il, Func<int, bool> isEmptyArray, Func<int, bool> isTranslate)
    {
        const byte nop = 0x00, ldstr = 0x72, call = 0x28, ret = 0x2A;
        int at = 0;
        int? Token(byte code)
        {
            while (at < il.Length && il[at] == nop)
            {
                at++;
            }
            if (at + 5 > il.Length || il[at] != code)
            {
                return null;
            }
            at += 5;
            return BitConverter.ToInt32(il, at - 4);
        }
        if (Token(ldstr) is not { } text || Token(call) is not { } array || !isEmptyArray(array) || Token(call) is not { } translate
            || !isTranslate(translate))
        {
            return null;
        }
        while (at < il.Length && il[at] == nop)
        {
            at++;
        }
        return at == il.Length - 1 && il[at] == ret ? text : null;
    }

    /// <summary>The instructions of a method body in order, prefixes as their own; Token = the operand when it is a metadata token, else 0.</summary>
    internal static IEnumerable<(OpCode Code, int Token)> Instructions(byte[] il)
    {
        int at = 0;
        while (at < il.Length)
        {
            short value = il[at++];
            if (value == 0xFE)
            {
                value = unchecked((short)(0xFE00 | il[at++]));
            }
            OpCode code = OpCodesByValue[value];
            int token = 0;
            switch (code.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar:
                    at += 1;
                    break;
                case OperandType.InlineVar:
                    at += 2;
                    break;
                case OperandType.InlineI8 or OperandType.InlineR:
                    at += 8;
                    break;
                case OperandType.InlineSwitch:
                    at += 4 + 4 * BitConverter.ToInt32(il, at);
                    break;
                case OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineString or OperandType.InlineTok
                    or OperandType.InlineType:
                    token = BitConverter.ToInt32(il, at);
                    at += 4;
                    break;
                default: // InlineBrTarget, InlineI, ShortInlineR
                    at += 4;
                    break;
            }
            yield return (code, token);
        }
    }

    /// <summary>BETTERMODS_DLL, else the unpacked mod folder, else the newest bettermods_*.zip in the VintagestoryData Mods folder.</summary>
    private static BetterModsMetadata? Load()
    {
        string? env = Environment.GetEnvironmentVariable("BETTERMODS_DLL");
        if (!string.IsNullOrEmpty(env) && File.Exists(env))
        {
            return Read(env, File.ReadAllBytes(env));
        }
        string mods = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VintagestoryData", "Mods");
        string folderDll = Path.Combine(mods, "bettermods", "BetterMods.dll");
        if (File.Exists(folderDll))
        {
            return Read(folderDll, File.ReadAllBytes(folderDll));
        }
        if (!Directory.Exists(mods))
        {
            return null;
        }
        foreach (string zip in Directory.GetFiles(mods, "bettermods*.zip").OrderByDescending(File.GetLastWriteTimeUtc))
        {
            using ZipArchive archive = ZipFile.OpenRead(zip);
            ZipArchiveEntry? entry = archive.GetEntry("BetterMods.dll");
            if (entry is null)
            {
                continue;
            }
            using Stream s = entry.Open();
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return Read(zip + "!BetterMods.dll", ms.ToArray());
        }
        return null;
    }

    private static BetterModsMetadata Read(string source, byte[] image)
    {
        using var pe = new PEReader(ImmutableArray.Create(image));
        MetadataReader md = pe.GetMetadataReader();
        var types = new Dictionary<string, (HashSet<string>, Dictionary<string, object?>)>(StringComparer.Ordinal);
        var strings = new List<string>();
        var translated = new Dictionary<(string, string), string>();
        var publicStrings = new HashSet<string>(StringComparer.Ordinal);
        var methods = new List<MethodUse>();
        foreach (TypeDefinitionHandle th in md.TypeDefinitions)
        {
            TypeDefinition td = md.GetTypeDefinition(th);
            string ns = md.GetString(td.Namespace);
            string name = md.GetString(td.Name);
            string full = ns.Length > 0 ? ns + "." + name : name;
            var members = new HashSet<string>(StringComparer.Ordinal);
            var constants = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (FieldDefinitionHandle fh in td.GetFields())
            {
                FieldDefinition fd = md.GetFieldDefinition(fh);
                string fn = md.GetString(fd.Name);
                members.Add(fn);
                ConstantHandle ch = fd.GetDefaultValue();
                if (!ch.IsNil)
                {
                    object? value = ReadConstant(md, md.GetConstant(ch));
                    constants[fn] = value;
                    if (value is string str)
                    {
                        strings.Add(str);
                    }
                }
            }
            foreach (MethodDefinitionHandle mh in td.GetMethods())
            {
                MethodDefinition method = md.GetMethodDefinition(mh);
                members.Add(md.GetString(method.Name));
                if (method.RelativeVirtualAddress != 0 && ReadUse(md, method, pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!) is { } use)
                {
                    methods.Add(use);
                }
            }
            foreach (PropertyDefinitionHandle ph in td.GetProperties())
            {
                PropertyDefinition property = md.GetPropertyDefinition(ph);
                string pn = md.GetString(property.Name);
                members.Add(pn);
                if (IsPublicInstanceString(md, property))
                {
                    publicStrings.Add(full + "." + pn);
                }
                if (property.GetAccessors().Getter is { IsNil: false } getter && md.GetMethodDefinition(getter) is { RelativeVirtualAddress: not 0 } method
                    && (method.Attributes & MethodAttributes.Static) != 0
                    && TranslatedLiteral(pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!, t => IsEmptyArray(md, t), t => IsTranslate(md, t)) is { } token)
                {
                    translated[(full, pn)] = md.GetUserString((UserStringHandle)MetadataTokens.Handle(token));
                }
            }
            types[full] = (members, constants);
        }
        UserStringHandle us = MetadataTokens.UserStringHandle(1);
        int heap = md.GetHeapSize(HeapIndex.UserString);
        while (!us.IsNil && MetadataTokens.GetHeapOffset(us) < heap)
        {
            strings.Add(md.GetUserString(us));
            us = md.GetNextHandle(us);
        }
        return new BetterModsMetadata(source, types, strings, translated, publicStrings, methods, ReadLanguages(pe, md));
    }

    /// <summary>The literals and question screens of a method body, or null when it has neither.</summary>
    private static MethodUse? ReadUse(MetadataReader md, MethodDefinition method, byte[] il)
    {
        var literals = new List<string>();
        var questions = new List<(string, string?)>();
        string? before = null; // the literal of the previous instruction
        foreach ((OpCode code, int token) in Instructions(il))
        {
            if (code == OpCodes.Nop)
            {
                continue;
            }
            string? literal = code == OpCodes.Ldstr ? md.GetUserString((UserStringHandle)MetadataTokens.Handle(token)) : null;
            if (literal is not null)
            {
                literals.Add(literal);
            }
            else if (code == OpCodes.Newobj && MetadataTokens.EntityHandle(token) is { Kind: HandleKind.MethodDefinition } ctor)
            {
                string type = FullName(md, md.GetMethodDefinition((MethodDefinitionHandle)ctor).GetDeclaringType());
                if (QuestionScreens.Contains(type))
                {
                    questions.Add((type, before));
                }
            }
            before = literal;
        }
        return literals.Count + questions.Count == 0 ? null
            : new MethodUse(FullName(md, method.GetDeclaringType()) + "." + md.GetString(method.Name), literals, questions);
    }

    private static string FullName(MetadataReader md, TypeDefinitionHandle handle)
    {
        TypeDefinition type = md.GetTypeDefinition(handle);
        string name = md.GetString(type.Name);
        if (type.GetDeclaringType() is { IsNil: false } outer)
        {
            return FullName(md, outer) + "+" + name;
        }
        string ns = md.GetString(type.Namespace);
        return ns.Length > 0 ? ns + "." + name : name;
    }

    /// <summary>What BetterUIX's lookup of the popup id takes: a non-indexed string property with a public instance getter.</summary>
    private static bool IsPublicInstanceString(MetadataReader md, PropertyDefinition property)
    {
        BlobReader signature = md.GetBlobReader(property.Signature);
        return property.GetAccessors().Getter is { IsNil: false } getter
            && (md.GetMethodDefinition(getter).Attributes & (MethodAttributes.MemberAccessMask | MethodAttributes.Static)) == MethodAttributes.Public
            && signature.ReadSignatureHeader().Kind == SignatureKind.Property
            && signature.ReadCompressedInteger() == 0
            && signature.ReadSignatureTypeCode() == SignatureTypeCode.String;
    }

    /// <summary>The <c>BetterMods.Localization.&lt;language&gt;.json</c> resources: a text, or an object with its plural forms.</summary>
    private static Dictionary<string, IReadOnlyDictionary<string, string[]>> ReadLanguages(PEReader pe, MetadataReader md)
    {
        var languages = new Dictionary<string, IReadOnlyDictionary<string, string[]>>(StringComparer.Ordinal);
        foreach (ManifestResourceHandle handle in md.ManifestResources)
        {
            ManifestResource resource = md.GetManifestResource(handle);
            string name = md.GetString(resource.Name);
            // game-keys maps BetterMods' texts to the game's language keys; it is no language.
            if (!resource.Implementation.IsNil || !name.StartsWith(LanguagePrefix, StringComparison.Ordinal) || !name.EndsWith(".json", StringComparison.Ordinal)
                || name == LanguagePrefix + "game-keys.json")
            {
                continue;
            }
            // A resource is its length (int32) and its bytes.
            BlobReader reader = pe.GetSectionData(pe.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress).GetReader();
            reader.Offset = checked((int)resource.Offset);
            using JsonDocument json = JsonDocument.Parse(reader.ReadBytes(reader.ReadInt32()));
            var texts = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (JsonProperty text in json.RootElement.EnumerateObject())
            {
                texts[text.Name] = text.Value.ValueKind == JsonValueKind.Object
                    ? text.Value.EnumerateObject().Select(form => form.Value.GetString()!).ToArray()
                    : new[] { text.Value.GetString()! };
            }
            languages[name[LanguagePrefix.Length..^".json".Length]] = texts;
        }
        return languages;
    }

    /// <summary><c>System.Array.Empty&lt;T&gt;()</c>.</summary>
    private static bool IsEmptyArray(MetadataReader md, int token)
    {
        if (MetadataTokens.EntityHandle(token) is not { Kind: HandleKind.MethodSpecification } handle
            || md.GetMethodSpecification((MethodSpecificationHandle)handle).Method is not { Kind: HandleKind.MemberReference } generic)
        {
            return false;
        }
        MemberReference method = md.GetMemberReference((MemberReferenceHandle)generic);
        return md.GetString(method.Name) == "Empty" && method.Parent.Kind == HandleKind.TypeReference
            && md.GetTypeReference((TypeReferenceHandle)method.Parent) is var type && md.GetString(type.Namespace) == "System" && md.GetString(type.Name) == "Array";
    }

    /// <summary><c>BetterMods.Localization.Tr.T</c>.</summary>
    private static bool IsTranslate(MetadataReader md, int token)
    {
        if (MetadataTokens.EntityHandle(token) is not { Kind: HandleKind.MethodDefinition } handle)
        {
            return false;
        }
        MethodDefinition method = md.GetMethodDefinition((MethodDefinitionHandle)handle);
        TypeDefinition type = md.GetTypeDefinition(method.GetDeclaringType());
        return md.GetString(method.Name) == "T" && md.GetString(type.Namespace) == "BetterMods.Localization" && md.GetString(type.Name) == "Tr";
    }

    private static object? ReadConstant(MetadataReader md, Constant c)
    {
        BlobReader r = md.GetBlobReader(c.Value);
        return c.TypeCode switch
        {
            ConstantTypeCode.Boolean => r.ReadBoolean(),
            ConstantTypeCode.Char => r.ReadChar(),
            ConstantTypeCode.SByte => r.ReadSByte(),
            ConstantTypeCode.Byte => r.ReadByte(),
            ConstantTypeCode.Int16 => r.ReadInt16(),
            ConstantTypeCode.UInt16 => r.ReadUInt16(),
            ConstantTypeCode.Int32 => r.ReadInt32(),
            ConstantTypeCode.UInt32 => r.ReadUInt32(),
            ConstantTypeCode.Int64 => r.ReadInt64(),
            ConstantTypeCode.UInt64 => r.ReadUInt64(),
            ConstantTypeCode.Single => r.ReadSingle(),
            ConstantTypeCode.Double => r.ReadDouble(),
            ConstantTypeCode.String => r.ReadUTF16(r.Length),
            _ => null,
        };
    }
}

/// <summary>A fact that is skipped when BetterMods.dll cannot be found (see <see cref="BetterModsMetadata"/>).</summary>
public sealed class BetterModsInstalledFactAttribute : FactAttribute
{
    public BetterModsInstalledFactAttribute()
    {
        if (!BetterModsMetadata.Available)
        {
            Skip = "BetterMods not installed (set BETTERMODS_DLL to BetterMods.dll).";
        }
    }
}

/// <summary>A theory that is skipped when BetterMods.dll cannot be found (see <see cref="BetterModsMetadata"/>).</summary>
public sealed class BetterModsInstalledTheoryAttribute : TheoryAttribute
{
    public BetterModsInstalledTheoryAttribute()
    {
        if (!BetterModsMetadata.Available)
        {
            Skip = "BetterMods not installed (set BETTERMODS_DLL to BetterMods.dll).";
        }
    }
}

/// <summary>Why a test of BetterMods' popup ids is skipped; null = it runs.</summary>
internal static class BetterModsPopupIds
{
    public static string? Skip => !BetterModsMetadata.Available ? "BetterMods not installed (set BETTERMODS_DLL to BetterMods.dll)."
        : !BetterModsMetadata.Instance.HasPopupIds ? "This BetterMods has no popup ids (older than 1.2.15); its titles decide." : null;
}

/// <summary>A fact that is skipped when BetterMods.dll cannot be found or has no popup ids (see <see cref="BetterModsMetadata.HasPopupIds"/>).</summary>
public sealed class BetterModsWithPopupIdsFactAttribute : FactAttribute
{
    public BetterModsWithPopupIdsFactAttribute() => Skip = BetterModsPopupIds.Skip;
}

/// <summary>A theory that is skipped when BetterMods.dll cannot be found or has no popup ids (see <see cref="BetterModsMetadata.HasPopupIds"/>).</summary>
public sealed class BetterModsWithPopupIdsTheoryAttribute : TheoryAttribute
{
    public BetterModsWithPopupIdsTheoryAttribute() => Skip = BetterModsPopupIds.Skip;
}
