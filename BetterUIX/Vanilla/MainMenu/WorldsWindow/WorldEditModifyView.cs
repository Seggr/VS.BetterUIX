using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// Modify World (vanilla <see cref="GuiScreenSingleplayerModify"/>) in the Worlds window: sections World (world name, file name on
/// disk with a hint / warning), Details (the read-only facts: seed + copy, playstyle + "customized" + copy of the full configuration,
/// time played, world size, created with / by) and Maintenance (Create a backup, New world with this seed, Run in repair mode);
/// footer Delete | Customize, Save. A corrupt save shows vanilla's message and Delete. Every action is vanilla's own method on the
/// screen object (rename + save, backup, recycle-bin delete, repair / upgrade start, customize, copy); the confirmations are
/// in-window modals; leaving with unsaved edits asks first (decision 6); a blank or invalid file name blocks Save (decision 5).
/// </summary>
internal sealed class WorldEditModifyView : WorldEditView
{
    private const string NameKey = "worldname";
    private const string FileKey = "filename";
    private const string BackupTextKey = "dyntextbottom";

    private readonly GuiScreenSingleplayerModify modify;
    private SaveGame? save;
    private bool initialized;
    private string name = "";
    private string file = "";
    private string origName = "";
    private string origFile = "";
    private string? notice;
    private string? noticeBody;
    private bool noticeError;
    private UixLabel? fileHint;
    private float keepScroll;

    public WorldEditModifyView(GuiScreenSingleplayerModify screen)
        : base(screen)
    {
        modify = screen;
    }

    protected override string ComposerName => "mainmenu-singleplayermodifyworld";

    /// <summary>After vanilla's <c>initGui(savegame)</c>: remember the save, keep what the player typed across rebuilds, build the window.</summary>
    public void Init(SaveGame? savegame)
    {
        save = savegame;
        string onDisk = Path.GetFileName(WorldEditVanilla.ModifyFileName(modify) ?? "");
        string worldName = savegame?.WorldName ?? "";
        origName = worldName;
        origFile = onDisk;
        if (!initialized)
        {
            // A fresh screen (vanilla creates one per pen click): start from the save. Later rebuilds (back from Customize, after a
            // backup) keep the typed name / file name; vanilla reset them there.
            initialized = true;
            name = worldName;
            file = onDisk;
        }
        Compose();
    }

    /// <summary>The world's name as typed (Customize's header context).</summary>
    internal string WorldName => name;

    private bool Corrupt => save is null;

    private bool Dirty => !Corrupt && (name != origName || file != origFile || WorldEditVanilla.ModifyValuesChanged(modify));

    protected override string Title() => L("Modify World");

    protected override string BackLabel() => T("worlds-title", "Worlds");

    protected override void UpdateHeader(WorldEditHeaderElement header)
    {
        header.ContextText = Corrupt ? origFile : file;
        header.SetBadge(Dirty ? T("worlds-edit-unsaved", "Unsaved changes") : null, UixBadgeVariant.Warning);
    }

    protected override void BeforeCompose()
    {
        if (Screen.ElementComposer?.GetElement("we-scroll") is UixScrollView view)
        {
            keepScroll = view.TargetOffset;
        }
    }

    protected override void ComposeContent(GuiComposer c, UixTheme theme)
    {
        UixRect content = Shell.Content;
        // Vanilla's OnDidBackup writes "Ok, backup created" here after rebuilding the screen; read back right after (never shown itself).
        // A sink: never hit, so it cannot take a press at the window's origin like a hidden dynamic text would.
        c.AddInteractiveElement(new UixDynamicTextSink(c.Api), BackupTextKey);
        if (Corrupt)
        {
            ComposeCorrupt(c, content, theme);
            return;
        }
        float w = Math.Max(0f, content.Width - UixScrollView.Gutter);
        float pad = UixWorldEditLayout.FormPaddingX;
        var rows = new List<Action<GuiComposer, float>>();
        float y = 0f;

        // Measure first (the scroll view needs the content height), then add.
        float alertH = notice is null ? 0f : (float)Math.Ceiling(UixAlert.MeasureHeight(w, notice, noticeBody, false, 0f, theme));
        float factsW = w;
        int columns = UixWorldEditLayout.FactsColumns(factsW - 2f * UixWorldEditLayout.FactsPadding);
        WorldEditFact[] facts = Facts();
        float factsH = WorldEditFactsElement.Height(facts.Length, columns);
        (string Label, string Desc, string Button, UixIcon Icon, Action Run)[] actions =
        {
            (L("Create a backup"), T("worlds-edit-backup-desc", "Copies the save file to the BackupSaves folder."), L("Create a backup"),
                UixIcon.Download, AskBackup),
            (T("worlds-edit-newseed", "New world with this seed"), T("worlds-edit-newseed-desc", "Opens Create New World with this seed and playstyle."),
                T("worlds-edit-newseed-button", "New world..."), UixIcon.Plus, NewWorldWithSeed),
            (T("worlds-edit-repair", "Run in repair mode"),
                T("worlds-edit-repair-desc", "For worlds that crash while loading: no entity spawning, spectator mode, corrupted chunks regenerated."),
                T("worlds-edit-repair-button", "Repair..."), UixIcon.Settings, AskRepair),
        };
        // The row action design width is a minimum: the column grows to the widest button label at the drawn font (UI font weight
        // included, UixRowFit.Grow), still capped by the layout's control width.
        float widestAction = actions.Max(a => (float)UixButton.MeasureWidth(a.Button, a.Icon, UixButtonSize.Md, theme));
        float controlW = Math.Min(UixWorldEditLayout.ControlWidth(w),
            UixRowFit.Grow(UixWorldEditButtonWidths.RowActionWidth, widestAction) + UixWorldEditLayout.RowActionColumnExtra);
        float textW = Math.Max(0f, w - controlW - UixWorldEditLayout.LabelGap - 2f * pad);
        float buttonH = UixButtonStyles.Metrics(UixButtonSize.Md, theme).Height;
        var items = actions.Select(a => UixWorldEditRowItem.Row(WorldEditFonts.RowTextHeight(a.Label, a.Desc, textW, theme), buttonH)).ToList();
        items.Insert(0, UixWorldEditRowItem.Section());
        UixWorldEditRows maintenance = UixWorldEditLayout.Rows(items, w, textW, controlW);

        float contentH = (alertH > 0f ? alertH + UixWorldEditLayout.NoticeGap : 0f)
            + UixWorldEditLayout.SectionHeaderHeight + UixWorldEditLayout.RowGap + 2f * (UixWorldEditLayout.FieldHeight + 2f * UixWorldEditLayout.FormRowPaddingY)
            + UixWorldEditLayout.HintHeight
            + UixWorldEditLayout.SectionGap + UixWorldEditLayout.SectionHeaderHeight + UixWorldEditLayout.RowGap + factsH
            + UixWorldEditLayout.SectionGap + maintenance.Height;
        c.BeginUixScroll(B(content), Math.Max(1f, contentH), "we-scroll");

        if (notice is not null)
        {
            c.AddUixAlert(ElementBounds.Fixed(0, y, w, alertH), noticeError ? UixFeedbackTone.Danger : UixFeedbackTone.Success, notice, noticeBody,
                dismissible: true, onDismissed: () => { notice = null; RequestCompose(); }, key: "we-notice");
            y += alertH + UixWorldEditLayout.NoticeGap;
        }

        // World: name and file name.
        AddSection(c, T("worlds-edit-section-world", "World"), new UixRect(0f, y, w, UixWorldEditLayout.SectionHeaderHeight));
        y += UixWorldEditLayout.SectionHeaderHeight + UixWorldEditLayout.RowGap;
        y = AddFormRow(c, theme, L("World name"), NameKey, name, null, y, w, v =>
        {
            name = v ?? "";
            if (Header is { } h)
            {
                UpdateHeader(h);
            }
        });
        y = AddFormRow(c, theme, L("Filename on disk"), FileKey, file, null, y, w, v =>
        {
            file = v ?? "";
            UpdateFileHint();
            if (Header is { } h)
            {
                UpdateHeader(h);
            }
        });
        float fieldX = pad + UixWorldEditLayout.FormLabelWidth + UixWorldEditLayout.HeaderGap;
        c.AddUixLabel(FileHintText(out bool warn), ElementBounds.Fixed(fieldX, y - UixWorldEditLayout.FormRowPaddingY + 1f,
            Math.Min(UixWorldEditLayout.FieldMaxWidth, w - fieldX - pad), 0), UixTextSize.Xs, tone: warn ? UixLabelTone.Danger : UixLabelTone.Muted, key: "we-filehint");
        fileHint = c.LastAddedElement as UixLabel;
        y += UixWorldEditLayout.HintHeight;

        // Details: the read-only facts.
        y += UixWorldEditLayout.SectionGap;
        AddSection(c, T("worlds-edit-section-details", "Details"), new UixRect(0f, y, w, UixWorldEditLayout.SectionHeaderHeight));
        y += UixWorldEditLayout.SectionHeaderHeight + UixWorldEditLayout.RowGap;
        c.AddInteractiveElement(new WorldEditFactsElement(Api, ElementBounds.Fixed(0, y, factsW, factsH), facts, columns), "we-facts");
        for (int i = 0; i < facts.Length; i++)
        {
            if (!facts[i].HasCopy)
            {
                continue;
            }
            UixRect r = WorldEditFactsElement.CopyButtonRect(i, columns, factsW);
            bool seed = i == 0;
            c.AddUixButton("", () => { Defer(seed ? CopySeed : CopyPlaystyle); return true; }, ElementBounds.Fixed(r.X, y + r.Y, r.Width, r.Height),
                UixButtonVariant.Ghost, UixButtonSize.Sm, icon: UixIcon.Copy, key: seed ? "we-copyseed" : "we-copyplaystyle");
            c.AddUixTooltipForLast(seed ? L("Copies the seed to your clipboard")
                : T("worlds-edit-copyplaystyle-tip", "Copies the playstyle and full world configuration to your clipboard"));
        }
        y += factsH + UixWorldEditLayout.SectionGap;

        // Maintenance: settings rows with a button each.
        for (int i = 0; i < items.Count; i++)
        {
            UixRect row = maintenance.Rows[i];
            if (items[i].Header)
            {
                AddSection(c, T("worlds-edit-section-maintenance", "Maintenance"), new UixRect(row.X, y + row.Y, row.Width, row.Height));
                continue;
            }
            var a = actions[i - 1];
            UixRect t = maintenance.Texts[i];
            c.AddInteractiveElement(new WorldEditRowElement(Api, ElementBounds.Fixed(row.X, y + row.Y, row.Width, row.Height), UixWorldEditStyles.RowClass,
                new UixRect(t.X - row.X, t.Y - row.Y, t.Width, t.Height), a.Label, a.Desc, false, null), "we-row-" + i);
            UixRect ctl = maintenance.Controls[i];
            float bw = Math.Min(ctl.Width, (float)Math.Ceiling(UixButton.MeasureWidth(a.Button, a.Icon, UixButtonSize.Md, theme)));
            Action run = a.Run;
            c.AddUixButton(a.Button, () => { Defer(run); return true; }, ElementBounds.Fixed(ctl.Right - bw, y + ctl.Y, bw, ctl.Height),
                UixButtonVariant.Outline, icon: a.Icon, key: "we-action-" + i);
        }
        c.EndUixScroll();
    }

    private void ComposeCorrupt(GuiComposer c, UixRect content, UixTheme theme)
    {
        string title = L("singleplayer-corrupt", origFile);
        string body = T("worlds-edit-corrupt-body", "The save could not be read, so it cannot be renamed or customized. Delete it, or try Repair from the Worlds list.");
        float iconSize = UixWorldsListLayout.EmptyIconSize;
        float textW = Math.Min(content.Width - 2f * UixWorldEditLayout.CorruptSideMargin, UixWorldEditLayout.CorruptTextMaxWidth);
        float y = content.Y + Math.Max(UixWorldEditLayout.CorruptMinTop, content.Height / 2f - UixWorldEditLayout.CorruptLift);
        float x = content.X + (content.Width - textW) / 2f;
        var icon = new WorldsPanelElement(Api, ElementBounds.Fixed(content.X + (content.Width - iconSize) / 2f, y, iconSize, iconSize), UixWorldsStyles.EmptyClass);
        c.AddInteractiveElement(icon, "we-corrupt-icon");
        float glyph = UixWorldEditLayout.CorruptGlyphSize;
        c.AddUixIcon(UixIcon.AlertTriangle, ElementBounds.Fixed(content.X + (content.Width - glyph) / 2f, y + (iconSize - glyph) / 2f, glyph, glyph), glyph,
            key: "we-corrupt-glyph");
        y += iconSize + UixWorldEditLayout.CorruptIconGap;
        c.AddUixLabel(title, ElementBounds.Fixed(x, y, textW, 0), UixTextSize.Base, theme.Typography.HeadingWeight, key: "we-corrupt-title");
        y += (float)UixLabel.Measure(title, UixTextSize.Base, theme.Typography.HeadingWeight, textW, theme).Height + UixWorldEditLayout.CorruptTitleGap;
        c.AddUixLabel(body, ElementBounds.Fixed(x, y, textW, 0), UixTextSize.Sm, tone: UixLabelTone.Muted, key: "we-corrupt-body");
    }

    private void AddSection(GuiComposer c, string text, UixRect rect)
    {
        var section = new WorldEditTextElement(Api, B(new UixRect(rect.X + UixWorldEditLayout.FormPaddingX, rect.Y, Math.Max(0f, rect.Width - 2f * UixWorldEditLayout.FormPaddingX), rect.Height)),
            UixWorldEditStyles.SectionClass, text, WorldEditFonts.Section) { AlignBottom = true };
        c.AddInteractiveElement(section, "we-section-" + text);
    }

    /// <summary>A label | field row (34 high field, vanilla key on the editor so vanilla's OnSave reads it); returns the next row's top.</summary>
    private float AddFormRow(GuiComposer c, UixTheme theme, string label, string key, string value, string? placeholder, float y, float w, Action<string> changed)
    {
        float pad = UixWorldEditLayout.FormPaddingX;
        float fieldY = y + UixWorldEditLayout.FormRowPaddingY;
        float labelH = (float)UixLabel.Measure(label, UixTextSize.Base, theme.Typography.ButtonWeight, UixWorldEditLayout.FormLabelWidth, theme).Height;
        c.AddUixLabel(label, ElementBounds.Fixed(pad, fieldY + (UixWorldEditLayout.FieldHeight - labelH) / 2f, UixWorldEditLayout.FormLabelWidth, 0),
            UixTextSize.Base, theme.Typography.ButtonWeight, key: key + "-label");
        float x = pad + UixWorldEditLayout.FormLabelWidth + UixWorldEditLayout.HeaderGap;
        float fw = Math.Max(40f, Math.Min(UixWorldEditLayout.FieldMaxWidth, w - x - pad));
        AddVanillaKeyedInput(c, ElementBounds.Fixed(x, fieldY, fw, UixWorldEditLayout.FieldHeight), key, value, placeholder, changed);
        return fieldY + UixWorldEditLayout.FieldHeight + UixWorldEditLayout.FormRowPaddingY;
    }

    /// <summary>
    /// A Uix text input whose EDITOR has the vanilla element key (<paramref name="key"/>: vanilla's <c>GetTextInput(key)</c> keeps working)
    /// and whose chrome is "<paramref name="key"/>-field".
    /// </summary>
    internal static UixTextInput AddVanillaKeyedInput(GuiComposer c, ElementBounds bounds, string key, string value, string? placeholder, Action<string> changed)
    {
        var field = new UixTextInput(c.Api, bounds, value, placeholder, v => changed(v ?? ""));
        c.AddInteractiveElement(field.Editor, key);
        c.AddInteractiveElement(field, key + "-field");
        return field;
    }

    protected override void AfterCompose(GuiComposer composer)
    {
        if (keepScroll > 0f && composer.GetElement("we-scroll") is UixScrollView view)
        {
            view.ScrollTo(keepScroll, animate: false);
        }
    }

    private string FileHintText(out bool warn)
    {
        UixFileNameProblem problem = UixWorldEditRules.FileNameProblem(file);
        warn = problem != UixFileNameProblem.None;
        return problem switch
        {
            UixFileNameProblem.Extension => T("worlds-edit-file-extension", "Without .vcdbs the world no longer shows in the Worlds list."),
            UixFileNameProblem.Invalid => T("worlds-edit-file-invalid", "A file name cannot contain \\ / : * ? \" < > |"),
            UixFileNameProblem.Empty => T("worlds-edit-file-empty", "Enter a file name."),
            _ => T("worlds-edit-file-hint", "Renames the save file when you save."),
        };
    }

    private void UpdateFileHint()
    {
        if (fileHint is null)
        {
            return;
        }
        fileHint.Text = FileHintText(out bool warn);
        fileHint.Tone = warn ? UixLabelTone.Danger : UixLabelTone.Muted;
    }

    private WorldEditFact[] Facts()
    {
        SaveGame s = save!;
        string playstyleCode = s.PlayStyleLangCode ?? s.PlayStyle;
        string playstyle = L("playstyle-" + playstyleCode);
        bool customized = WorldEditVanilla.ModifyWcu(modify) is { } wcu && WorldEditCustomization.IsCustomized(wcu);
        return new[]
        {
            new WorldEditFact(L("Seed"), s.Seed.ToString(System.Globalization.CultureInfo.InvariantCulture), HasCopy: true),
            new WorldEditFact(L("Playstyle"), playstyle, WorldsGlyphs.Playstyle(s.PlayStyle),
                customized ? T("worlds-edit-customized-badge", "customized") : null, HasCopy: true),
            new WorldEditFact(L("Total Time Played"), GuiScreenSingleplayer.PrettyTime(s.TotalSecondsPlayed) ?? ""),
            new WorldEditFact(L("World Size"), s.MapSizeX + " x " + s.MapSizeY + " x " + s.MapSizeZ),
            new WorldEditFact(L("Created with"), L("versionnumber", s.CreatedGameVersion ?? "")),
            new WorldEditFact(Lang.GetWithFallback("singleplayer-world-creator", "Created by"), s.CreatedByPlayerName ?? ""),
        };
    }

    protected override IReadOnlyList<WorldEditFooterButton> FooterLeft() => new[]
    {
        new WorldEditFooterButton(UixWorldEditButtonWidths.DeleteWidth, L("Delete"), UixIcon.Trash, UixButtonVariant.Danger, AskDelete,
            Tooltip: T("worlds-edit-delete-tip", "Moves the save to the recycle bin (asks first)"), Key: "we-delete"),
    };

    protected override IReadOnlyList<WorldEditFooterButton> FooterRight() => Corrupt
        ? Array.Empty<WorldEditFooterButton>()
        : new[]
        {
            new WorldEditFooterButton(UixWorldEditButtonWidths.CustomizeWidth, L("Customize"), UixIcon.Sliders, UixButtonVariant.Secondary, Customize,
                Key: "we-customize"),
            new WorldEditFooterButton(UixWorldEditButtonWidths.SaveWidth, L("Save"), UixIcon.Check, UixButtonVariant.Primary, Save, Key: "we-save"),
        };

    // ------------------------------------------------------------------ actions (vanilla's own methods)

    protected override void Back()
    {
        if (Dirty)
        {
            AskDiscard(LeaveToWorlds);
            return;
        }
        LeaveToWorlds();
    }

    protected override void Close()
    {
        if (Dirty)
        {
            AskDiscard(GoHome);
            return;
        }
        GoHome();
    }

    /// <summary>Vanilla's Back (<c>OnCancel</c>: the Singleplayer list, i.e. the Worlds window).</summary>
    private void LeaveToWorlds() => MainMenuWorldEditFeature.RunBypassed(() => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnCancel, modify));

    private void Save()
    {
        if (UixWorldEditRules.BlocksSave(UixWorldEditRules.FileNameProblem(file)))
        {
            FocusAfterCompose = FileKey;
            RequestCompose(FileKey);
            return;
        }
        // Vanilla OnSave: renames the file when the name changed, writes the world name and (after Customize) the world config,
        // then goes back to the Singleplayer list (the Worlds window). It reads our "worldname" / "filename" editors.
        RunVanilla("saving the world", () => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnSave, modify));
    }

    private void Customize() => RunVanilla("opening Customize", () => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnCustomize, modify));

    private void CopySeed() => RunVanilla("copying the seed", () => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnCopySeed, modify, true));

    private void CopyPlaystyle() => RunVanilla("copying the playstyle", () => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnCopyPlaystyle, modify, true));

    private void AskDelete()
    {
        string path = WorldEditVanilla.ModifyFileName(modify) ?? origFile;
        OpenModal(new WorldEditModal(
            T("worlds-edit-delete-title", "Delete world"),
            WorldsGlyph.Of(UixIcon.Trash),
            L("Really delete world '{0}'?", path),
            T("worlds-edit-delete-note", "The file is moved to the recycle bin."),
            new WorldEditModalButton(L("general-cancel"), UixButtonVariant.Outline, () => CloseModal()),
            new[]
            {
                new WorldEditModalButton(L("general-delete"), UixButtonVariant.Danger, () =>
                {
                    CloseModal();
                    RunVanilla("deleting the world", () => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnDidConfirmDelete, modify, true));
                }, UixIcon.Trash),
            }));
    }

    private void AskBackup()
    {
        string stamp = UixWorldEditRules.BackupFileName(origFile, DateTime.Now);
        OpenModal(new WorldEditModal(
            L("Create a backup"),
            WorldsGlyph.Of(UixIcon.Download),
            L("Create back up now?"),
            string.Format(T("worlds-edit-backup-note", "Saved as {0} in the BackupSaves folder."), stamp),
            new WorldEditModalButton(L("general-cancel"), UixButtonVariant.Outline, () => CloseModal()),
            new[] { new WorldEditModalButton(T("worlds-edit-backup-confirm", "Create backup"), UixButtonVariant.Primary, () => { CloseModal(); Backup(); }) }));
    }

    /// <summary>Vanilla OnDidBackup(true): copies the save to BackupSaves, reloads the screen and writes "Ok, backup created".</summary>
    private void Backup()
    {
        string typedName = name;
        string typedFile = file;
        string prefix = origFile.Replace(UixWorldEditRules.SaveExtension, "") + "-bkp-";
        try
        {
            WorldEditVanilla.Call(WorldEditVanilla.ModifyOnDidBackup, modify, true);
        }
        catch (Exception ex)
        {
            noticeError = true;
            notice = T("worlds-edit-backup-failed", "The backup failed");
            noticeBody = ex.Message;
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: creating a backup failed: {1}", MainMenuWorldEditFeature.Name, ex);
            RequestCompose();
            return;
        }
        // The reload rebuilt us; vanilla wrote its message into the hidden dynamic text.
        name = typedName;
        file = typedFile;
        noticeError = false;
        string done = (Screen.ElementComposer?.GetElement(BackupTextKey) as GuiElementDynamicText)?.Text is { Length: > 0 } text ? text : L("Ok, backup created");
        notice = done;
        noticeBody = NewestBackup(prefix) is { } backup ? string.Format(T("worlds-edit-backup-saved", "Saved as {0}"), backup) : null;
        RequestCompose();
    }

    private static string? NewestBackup(string prefix)
    {
        try
        {
            return new DirectoryInfo(GamePaths.BackupSaves).GetFiles(prefix + "*" + UixWorldEditRules.SaveExtension)
                .OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.Name;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Decision 2: opens Create New World with this world's seed and playstyle selected (vanilla jumped on into Customize).</summary>
    private void NewWorldWithSeed()
    {
        int seed = WorldEditVanilla.ModifySeed(modify);
        string? langCode = WorldEditVanilla.ModifyPlaystyleLangCode(modify);
        RunVanilla("opening Create New World", () =>
        {
            Manager.LoadAndCacheScreen(typeof(GuiScreenSingleplayerNewWorld));
            if (WorldEditVanilla.CurrentScreen(Manager) is not GuiScreenSingleplayerNewWorld newWorld)
            {
                return;
            }
            if (!MainMenuWorldEditFeature.TryGetView(newWorld, out WorldEditView? view) || view is not WorldEditNewWorldView nw)
            {
                // Create New World is vanilla right now: vanilla's own path (it opens Customize with the seed).
                Manager.LoadScreen(modify);
                WorldEditVanilla.Call(WorldEditVanilla.ModifyOnNewWorldWithSeed, modify);
                return;
            }
            nw.Prefill(seed.ToString(System.Globalization.CultureInfo.InvariantCulture), langCode);
        });
    }

    private void AskRepair()
    {
        OpenModal(new WorldEditModal(
            T("worlds-edit-repair", "Run in repair mode"),
            WorldsGlyph.Of(UixIcon.Settings),
            L("confirm-repairmode"),
            null,
            new WorldEditModalButton(L("general-cancel"), UixButtonVariant.Outline, () => CloseModal()),
            new[] { new WorldEditModalButton(T("worlds-repair-start", "Start in repair mode"), UixButtonVariant.Primary, () => { CloseModal(); Repair(); }) },
            Wide: true));
    }

    /// <summary>Vanilla repairGame's checks as in-window modals (old file format: upgrade first; no write access: message), then its start.</summary>
    private void Repair()
    {
        RunVanilla("starting repair mode", () =>
        {
            object?[] args = { 0, false, false };
            WorldEditVanilla.Call(WorldEditVanilla.ModifyGetSaveGame, modify, args);
            int version = args[0] is int v ? v : GameVersion.DatabaseVersion;
            bool readOnly = args[1] is true;
            if (version != GameVersion.DatabaseVersion)
            {
                OpenModal(new WorldEditModal(
                    T("worlds-upgrade-title", "Upgrade world"),
                    WorldsGlyph.Of(UixIcon.AlertTriangle),
                    L("This world uses an old file format that needs upgrading. This might take a while. It is also suggested to first back up your savegame in case the upgrade fails. Proceed?"),
                    null,
                    new WorldEditModalButton(L("general-cancel"), UixButtonVariant.Outline, () => CloseModal()),
                    new[]
                    {
                        new WorldEditModalButton(T("worlds-upgrade-start", "Upgrade and play"), UixButtonVariant.Primary, () =>
                        {
                            CloseModal();
                            RunVanilla("upgrading the world", () => WorldEditVanilla.Call(WorldEditVanilla.ModifyOnDidConfirmUpgrade, modify, true));
                        }),
                    },
                    Wide: true));
                return;
            }
            if (readOnly)
            {
                OpenModal(new WorldEditModal(
                    T("worlds-readonly-title", "No write access"),
                    WorldsGlyph.Of(UixIcon.AlertTriangle),
                    L("Have no write access to this file, it seems in use. Make sure no other client or server is currently using this savegame."),
                    null,
                    null,
                    new[] { new WorldEditModalButton(T("worlds-ok", "Ok"), UixButtonVariant.Primary, () => CloseModal()) }));
                return;
            }
            WorldEditVanilla.Call(WorldEditVanilla.ModifyRepairGame, modify);
        });
    }
}
