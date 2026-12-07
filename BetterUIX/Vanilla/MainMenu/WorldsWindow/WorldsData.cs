using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>One save of the world list: vanilla's loaded entry (by its index in vanilla's list) plus what the window shows.</summary>
internal sealed class WorldEntry
{
    public required int VanillaIndex { get; init; }
    public required string Filename { get; init; }
    public required UixWorldInfo Info { get; init; }

    /// <summary>Vanilla's row title (the world name, or the file name for an unreadable save).</summary>
    public required string Title { get; init; }

    /// <summary>Vanilla's detail text for unreadable saves (corrupt / in use / chunk version), else null.</summary>
    public string? ErrorText { get; init; }

    /// <summary>Vanilla's hover text (getHoverText, with BetterMods' appended block) or null for unreadable saves.</summary>
    public string? HoverText { get; init; }

    public string? PlaystyleCode { get; init; }

    /// <summary>Last saved in a newer game version (vanilla <c>versionmismatch-savegame</c>).</summary>
    public bool NewerVersion { get; init; }

    public int DatabaseVersion { get; init; }
}

/// <summary>
/// Data of the Worlds window, through vanilla's own code wherever it exists: the world list is vanilla's
/// <c>GuiScreenSingleplayer.LoadSaveGameCells</c> (save probing, vanilla's texts, <c>getHoverText</c> with BetterMods' postfix) run on a
/// throw-away <see cref="GuiScreenSingleplayer"/>; saved servers are vanilla's ClientSettings <c>multiplayerservers</c> list in vanilla's
/// "name,host,password" format; the public list is vanilla's <c>GuiScreenPublicServers.getServersAsync</c> (VSWebClient, master server
/// URL, vanilla's log lines). All members are resolved once by <see cref="Resolve"/> (feature apply); a missing one keeps the vanilla
/// screens.
/// </summary>
internal static class WorldsData
{
    private const string ServersKey = "multiplayerservers";

    private static MethodInfo? loadCells;
    private static FieldInfo? entriesField;
    private static FieldInfo? entryFilename;
    private static FieldInfo? entrySavegame;
    private static FieldInfo? entryDbVersion;
    private static FieldInfo? entryReadOnly;
    private static FieldInfo? entryModified;
    private static MethodInfo? getServers;
    private static AccessTools.FieldRef<StartServerArgs, List<string>>? argsDisabledMods;
    private static AccessTools.FieldRef<StartServerArgs, bool>? argsRepairMode;
    private static AccessTools.FieldRef<StartServerArgs, List<string>>? argsClientModPaths;

    /// <summary>Resolves vanilla's private members (world loader, public list fetch); false (logged) when one is missing.</summary>
    public static bool Resolve(ILogger logger)
    {
        loadCells = AccessTools.DeclaredMethod(typeof(GuiScreenSingleplayer), "LoadSaveGameCells", Type.EmptyTypes);
        entriesField = AccessTools.DeclaredField(typeof(GuiScreenSingleplayer), "entries");
        Type? entryType = entriesField?.FieldType.GetElementType();
        entryFilename = entryType is null ? null : AccessTools.Field(entryType, "Filename");
        entrySavegame = entryType is null ? null : AccessTools.Field(entryType, "Savegame");
        entryDbVersion = entryType is null ? null : AccessTools.Field(entryType, "DatabaseVersion");
        entryReadOnly = entryType is null ? null : AccessTools.Field(entryType, "IsReadOnly");
        entryModified = entryType is null ? null : AccessTools.Field(entryType, "Modificationdate");
        getServers = AccessTools.DeclaredMethod(typeof(GuiScreenPublicServers), "getServersAsync", new[] { typeof(string), typeof(Action<ResponsePacket>) });
        FieldInfo? disabledMods = AccessTools.Field(typeof(StartServerArgs), "DisabledMods");
        FieldInfo? repairMode = AccessTools.Field(typeof(StartServerArgs), "RepairMode");
        FieldInfo? clientModPaths = AccessTools.Field(typeof(StartServerArgs), "ClientModPaths");
        bool argsOk = disabledMods?.FieldType == typeof(List<string>) && repairMode?.FieldType == typeof(bool)
            && clientModPaths?.FieldType == typeof(List<string>);
        if (argsOk)
        {
            argsDisabledMods = AccessTools.FieldRefAccess<StartServerArgs, List<string>>(disabledMods!);
            argsRepairMode = AccessTools.FieldRefAccess<StartServerArgs, bool>(repairMode!);
            argsClientModPaths = AccessTools.FieldRefAccess<StartServerArgs, List<string>>(clientModPaths!);
        }
        bool ok = loadCells is not null && entriesField is not null && entryFilename is not null && entrySavegame is not null
            && entryDbVersion is not null && entryReadOnly is not null && entryModified is not null && getServers is not null && argsOk;
        if (!ok)
        {
            logger.Warning("[BetterUIX] {0}: vanilla's world list loader (GuiScreenSingleplayer.LoadSaveGameCells / entries), public list fetch " +
                "(GuiScreenPublicServers.getServersAsync) or StartServerArgs fields were not found; keeping the vanilla Singleplayer / Multiplayer screens.",
                MainMenuWorldsFeature.Name);
        }
        return ok;
    }

    /// <summary>
    /// Loads the saves exactly like vanilla's Singleplayer screen (newest first). Runs vanilla's loader on a throw-away screen
    /// (disposed again: it only registers a GUI-scale watcher) whose parent is <paramref name="parent"/>.
    /// </summary>
    public static List<WorldEntry> LoadWorlds(ScreenManager manager, GuiScreen parent)
    {
        var result = new List<WorldEntry>();
        var helper = new GuiScreenSingleplayer(manager, parent);
        try
        {
            var cells = (List<SavegameCellEntry>)loadCells!.Invoke(helper, null)!;
            if (entriesField!.GetValue(helper) is not IList entries)
            {
                return result;
            }
            for (int i = 0; i < entries.Count && i < cells.Count; i++)
            {
                object? entry = entries[i];
                if (entry is null)
                {
                    continue;
                }
                result.Add(ToEntry(i, entry, cells[i]));
            }
        }
        finally
        {
            helper.Dispose();
        }
        return result;
    }

    private static WorldEntry ToEntry(int index, object entry, SavegameCellEntry cell)
    {
        string filename = (string?)entryFilename!.GetValue(entry) ?? "";
        var savegame = entrySavegame!.GetValue(entry) as SaveGame;
        int db = (int)(entryDbVersion!.GetValue(entry) ?? 0);
        bool readOnly = (bool)(entryReadOnly!.GetValue(entry) ?? false);
        var modified = (DateTime)(entryModified!.GetValue(entry) ?? DateTime.MinValue);
        long size = 0;
        try
        {
            size = new FileInfo(filename).Length;
        }
        catch (Exception)
        {
            // Size stays 0 (file vanished / no access).
        }
        string file = Path.GetFileName(filename);
        UixWorldState state = savegame is null
            ? readOnly ? UixWorldState.InUse : UixWorldState.Corrupt
            : savegame.HighestChunkdataVersion > 2 ? UixWorldState.ChunkVersion : UixWorldState.Ok;
        string? playstyleName = null;
        if (savegame is not null)
        {
            playstyleName = Lang.Get("playstyle-" + (savegame.PlayStyleLangCode ?? savegame.PlayStyle));
        }
        bool ok = state == UixWorldState.Ok;
        var info = new UixWorldInfo(
            ok ? savegame!.WorldName ?? file : cell.Title ?? file,
            file,
            state,
            ok ? playstyleName : null,
            ok ? savegame!.TotalSecondsPlayed : null,
            modified,
            size,
            ok && db != GameVersion.DatabaseVersion,
            readOnly);
        return new WorldEntry
        {
            VanillaIndex = index,
            Filename = filename,
            Info = info,
            Title = info.Name,
            ErrorText = ok ? null : cell.DetailText,
            HoverText = ok ? cell.HoverText : null,
            PlaystyleCode = ok ? savegame!.PlayStyle : null,
            NewerVersion = ok && GameVersion.IsNewerVersionThan(savegame!.LastSavedGameVersion, GameVersion.ShortGameVersion),
            DatabaseVersion = db,
        };
    }

    /// <summary>
    /// The start arguments exactly as vanilla's Singleplayer screen builds them (OnClickCellLeft / OnConfirmRepairMode /
    /// OnDidConfirmUpgrade): the save, ClientSettings' disabled mods, language and mod paths, and the repair flag. The three internal
    /// fields are set through the references resolved by <see cref="Resolve"/>.
    /// </summary>
    public static StartServerArgs StartArgs(string filename, bool repair)
    {
        var args = new StartServerArgs
        {
            SaveFileLocation = filename,
            Language = ClientSettings.Language,
        };
        argsDisabledMods!(args) = ClientSettings.DisabledMods;
        argsRepairMode!(args) = repair;
        argsClientModPaths!(args) = new List<string>(ClientSettings.ModPaths);
        return args;
    }

    /// <summary>Vanilla's saved servers (ClientSettings <c>multiplayerservers</c>), parsed like GuiScreenMultiplayer.LoadServerEntries.</summary>
    public static List<UixSavedServer> LoadServers()
    {
        var result = new List<UixSavedServer>();
        foreach (string line in RawServers())
        {
            result.Add(UixWorldListFormat.ParseServerEntry(line));
        }
        return result;
    }

    private static List<string> RawServers()
        => ClientSettings.Inst.GetStringListSetting(ServersKey, new List<string>()) ?? new List<string>();

    /// <summary>Appends a saved server (vanilla GuiScreenMultiplayerNewServer / Add to Favorites) and saves the settings.</summary>
    public static void AddServer(string name, string host, string password)
    {
        List<string> list = RawServers();
        list.Add(UixWorldListFormat.SerializeServerEntry(name, host, password));
        Store(list);
    }

    /// <summary>Rewrites saved server <paramref name="index"/> (vanilla GuiScreenMultiplayerModify.OnSave). False when the index is gone.</summary>
    public static bool ReplaceServer(int index, string name, string host, string password)
    {
        List<string> list = RawServers();
        if (index < 0 || index >= list.Count)
        {
            return false;
        }
        list[index] = UixWorldListFormat.SerializeServerEntry(name, host, password);
        Store(list);
        return true;
    }

    /// <summary>Removes saved server <paramref name="index"/> (vanilla's delete confirmation). False when the index is gone.</summary>
    public static bool DeleteServer(int index)
    {
        List<string> list = RawServers();
        if (index < 0 || index >= list.Count)
        {
            return false;
        }
        list.RemoveAt(index);
        Store(list);
        return true;
    }

    private static void Store(List<string> list)
    {
        ClientSettings.Inst.Strings[ServersKey] = list;
        ClientSettings.Inst.Save(force: true);
    }

    /// <summary>
    /// Starts fetching the public server list through vanilla's <c>getServersAsync</c> (master server URL + "list") on a throw-away
    /// <see cref="GuiScreenPublicServers"/>. The answer arrives on a worker thread and is only stored in the returned handle; the screen
    /// polls <see cref="PublicFetch.TryTake"/> every frame on the main thread (no main-menu event API needed). A failure to start
    /// completes the handle with null at once (logged).
    /// </summary>
    public static PublicFetch FetchPublic(ScreenManager manager, GuiScreen parent)
    {
        var fetch = new PublicFetch();
        try
        {
            fetch.Helper = new GuiScreenPublicServers(manager, parent);
            Action<ResponsePacket> callback = fetch.Complete;
            getServers!.Invoke(fetch.Helper, new object[] { ClientSettings.MasterserverUrl + "list", callback });
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] {0}: fetching the public server list failed: {1}", MainMenuWorldsFeature.Name, ex.Message);
            fetch.Complete(null);
        }
        return fetch;
    }
}

/// <summary>A running public list fetch: completed from vanilla's worker thread, taken (once) on the main thread.</summary>
internal sealed class PublicFetch
{
    private readonly object gate = new();
    private bool completed;
    private bool taken;
    private ResponsePacket? packet;

    /// <summary>Vanilla's screen that runs the fetch (disposed on the main thread when the answer is taken or the fetch dropped).</summary>
    public GuiScreenPublicServers? Helper { get; set; }

    /// <summary>Worker thread: stores the answer (null = the master server could not be reached).</summary>
    public void Complete(ResponsePacket? value)
    {
        lock (gate)
        {
            packet = value;
            completed = true;
        }
    }

    /// <summary>Main thread: true once with the answer; disposes vanilla's helper screen.</summary>
    public bool TryTake(out ResponsePacket? value)
    {
        lock (gate)
        {
            value = packet;
            if (!completed || taken)
            {
                return false;
            }
            taken = true;
        }
        Drop();
        return true;
    }

    /// <summary>Main thread: disposes vanilla's helper screen (its GUI-scale watcher and composer).</summary>
    public void Drop()
    {
        try
        {
            Helper?.Dispose();
        }
        catch (Exception)
        {
            // The helper's composer may already be gone (the menu was rebuilt meanwhile).
        }
        Helper = null;
    }
}
