using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Vanilla;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// Reflection access to the BetterMods members the mod manager layout needs on top of <see cref="BetterModsBridge"/>
/// (<see cref="UixModManagerContract"/>). Built once per activation; null = BetterMods is not the expected build and only the layout
/// is left out (the paint-only restyle stays). Every call is guarded by its caller.
/// </summary>
internal sealed class ModManagerBridge
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    private readonly FieldInfo allEntries;
    private readonly MethodInfo suppressNextViewReset;
    private readonly MethodInfo refreshToolbar;
    private readonly FieldInfo onTabAction;
    private readonly FieldInfo bulkState;

    private ModManagerBridge()
    {
        Type profileUi = Type(UixModsScreenContract.ModsScreenProfileUi);
        Type toolbar = Type(UixModManagerContract.ModListToolbar);
        Type share = Type(UixModManagerContract.ProfileShareUi);
        Type tabs = Type(UixModsScreenContract.ProfileTabs);
        BrowseKey = Const(profileUi, "BrowseButtonKey");
        UpdateStatusKey = Const(profileUi, "UpdateStatusKey");
        QueuedKey = Const(profileUi, "QueuedInstallButtonKey");
        OtherConfigsKey = Const(profileUi, "OtherConfigsButtonKey");
        FilterKey = Const(toolbar, "FilterKey");
        SortKey = Const(toolbar, "SortKey");
        CountKey = Const(toolbar, "CountKey");
        ToggleKey = Const(toolbar, "ToggleKey");
        ExportKey = Const(share, "ExportButtonKey");
        ImportKey = Const(share, "ImportButtonKey");
        allEntries = profileUi.GetField("AllEntries", All) ?? throw new MissingFieldException(profileUi.Name, "AllEntries");
        suppressNextViewReset = Single(profileUi, "SuppressNextViewReset");
        ReloadShownCells = Single(profileUi, "ReloadShownCells");
        refreshToolbar = Single(profileUi, "RefreshToolbar");
        onTabAction = tabs.GetField("onTabAction", All) ?? throw new MissingFieldException(tabs.Name, "onTabAction");
        TabsMouseDown = Single(tabs, "OnMouseDownOnElement");
        TabsWheel = Single(tabs, "OnMouseWheel");
        BulkToggleType = Type(UixModManagerContract.BulkToggle);
        bulkState = BulkToggleType.GetField("State", All) ?? throw new MissingFieldException(BulkToggleType.Name, "State");
        BulkRender = Single(BulkToggleType, "RenderInteractiveElements");
        BulkCompose = Single(BulkToggleType, "ComposeElements");
    }

    public string BrowseKey { get; }
    public string UpdateStatusKey { get; }
    public string QueuedKey { get; }
    public string OtherConfigsKey { get; }
    public string FilterKey { get; }
    public string SortKey { get; }
    public string CountKey { get; }
    public string ToggleKey { get; }
    public string ExportKey { get; }
    public string ImportKey { get; }

    /// <summary><c>ModsScreenProfileUi.ReloadShownCells</c> (the filter's in-place reload; postfixed to keep the chip applied).</summary>
    public MethodInfo ReloadShownCells { get; }

    /// <summary>The profile tab strip's mouse-down / wheel handlers (skipped while the sidebar list replaces the strip).</summary>
    public MethodInfo TabsMouseDown { get; }

    public MethodInfo TabsWheel { get; }

    /// <summary>BetterMods' bulk on/off checkbox and its render (painted as a BetterUIX checkbox).</summary>
    public Type BulkToggleType { get; }

    public MethodInfo BulkRender { get; }

    public MethodInfo BulkCompose { get; }

    /// <summary>Checks the contract and resolves every member; null (logged with every miss) on a mismatch. Never throws.</summary>
    public static ModManagerBridge? TryCreate(ILogger logger)
    {
        try
        {
            IReadOnlyList<string> missing = UixModManagerContract.Missing(Exists);
            if (missing.Count > 0)
            {
                logger.Warning("[BetterUIX] Mods screen layout: BetterMods does not match the expected build (missing {0}); keeping BetterMods' arrangement.",
                    string.Join(", ", missing));
                return null;
            }
            return new ModManagerBridge();
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Mods screen layout: could not read BetterMods' Mods screen; keeping BetterMods' arrangement: {0}", ex.Message);
            return null;
        }
    }

    /// <summary>Every row BetterMods built for the viewed profile (before its filter and sort; empty when unknown).</summary>
    public IReadOnlyList<ModCellEntry> AllEntries()
        => allEntries.GetValue(null) is IList list ? list.OfType<ModCellEntry>().ToList() : Array.Empty<ModCellEntry>();

    /// <summary>The next <c>OnScreenLoaded</c> is a rebuild, not a fresh open (keeps the viewed profile, filter and scroll).</summary>
    public void SuppressNextViewReset() => suppressNextViewReset.Invoke(null, null);

    /// <summary>BetterMods' count line and bulk checkbox brought in step with the shown rows.</summary>
    public void RefreshToolbar(GuiScreenMods screen) => refreshToolbar.Invoke(null, new object?[] { screen });

    /// <summary>The strip's tab handler (index, button): BetterMods' own <c>OnTabAction</c> for this screen.</summary>
    public Action<int, EnumMouseButton>? TabAction(object tabs) => onTabAction.GetValue(tabs) as Action<int, EnumMouseButton>;

    /// <summary>The bulk checkbox's state (BetterMods' <c>MasterToggleState</c>, read by name).</summary>
    public UixTriState BulkState(object toggle)
        => Enum.TryParse(bulkState.GetValue(toggle)?.ToString(), out UixTriState state) ? state : UixTriState.None;

    private static bool Exists(string typeName, string member)
    {
        Type? t = AccessTools.TypeByName(typeName);
        return t is not null && t.GetMember(member, All).Length > 0;
    }

    private static Type Type(string name) => AccessTools.TypeByName(name) ?? throw new TypeLoadException(name);

    private static string Const(Type type, string name)
        => type.GetField(name, All)?.GetValue(null) as string ?? throw new MissingFieldException(type.Name, name);

    private static MethodInfo Single(Type type, string name)
    {
        MethodInfo[] candidates = type.GetMethods(All | BindingFlags.DeclaredOnly).Where(m => m.Name == name).ToArray();
        return candidates.Length == 1 ? candidates[0] : throw new MissingMethodException(type.Name, name);
    }
}
