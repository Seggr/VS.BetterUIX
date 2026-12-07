using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Common;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>
/// The vanilla members the world edit views use (GuiScreenSingleplayerModify, GuiScreenWorldCustomize, GuiScreenSingleplayerNewWorld;
/// checked against the 1.22.7 VintagestoryLib.dll, identical to the 1.22.3 decompile). The views keep the vanilla screen objects
/// and call their OWN methods for every action (save, rename, backup, delete, repair, customize, create, dice, playstyle click),
/// so vanilla's data paths and BetterMods' patches on them run unchanged. Resolved once by <see cref="Resolve"/>; a missing member
/// keeps the vanilla screens (logged).
/// </summary>
internal static class WorldEditVanilla
{
    // GuiScreenSingleplayerModify
    public static MethodInfo ModifyInitGui = null!;
    public static MethodInfo ModifyOnSave = null!;
    public static MethodInfo ModifyOnCustomize = null!;
    public static MethodInfo ModifyOnDidBackup = null!;
    public static MethodInfo ModifyOnDidConfirmDelete = null!;
    public static MethodInfo ModifyOnDidConfirmUpgrade = null!;
    public static MethodInfo ModifyRepairGame = null!;
    public static MethodInfo ModifyGetSaveGame = null!;
    public static MethodInfo ModifyOnCancel = null!;
    public static MethodInfo ModifyOnCopySeed = null!;
    public static MethodInfo ModifyOnCopyPlaystyle = null!;
    public static MethodInfo ModifyOnNewWorldWithSeed = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerModify, string> ModifyFileName = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerModify, int> ModifySeed = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerModify, string> ModifyPlaystyleLangCode = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerModify, bool> ModifyValuesChanged = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerModify, WorldConfig> ModifyWcu = null!;

    // GuiScreenWorldCustomize
    public static MethodInfo CustomizeInitGui = null!;
    public static MethodInfo CustomizePlayStyleChanged = null!;
    public static MethodInfo CustomizeOnBack = null!;
    public static MethodInfo CustomizeOnKeyDown = null!;
    public static AccessTools.FieldRef<GuiScreenWorldCustomize, List<PlaystyleListEntry>> CustomizeCells = null!;
    public static AccessTools.FieldRef<GuiScreenWorldCustomize, List<WorldConfigurationAttribute>> CustomizeAttributes = null!;
    public static AccessTools.FieldRef<GuiScreenWorldCustomize, Action<bool>> CustomizeDidApply = null!;

    // GuiScreenSingleplayerNewWorld
    public static MethodInfo NewWorldInitGui = null!;
    public static MethodInfo NewWorldOnClickCellLeft = null!;
    public static MethodInfo NewWorldOnCustomize = null!;
    public static MethodInfo NewWorldOnPressDice = null!;
    public static MethodInfo NewWorldCreateWorld = null!;
    public static MethodInfo NewWorldOnBack = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerNewWorld, List<PlaystyleListEntry>> NewWorldCells = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerNewWorld, WorldConfig> NewWorldWcu = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerNewWorld, bool> NewWorldCustomName = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerNewWorld, ElementBounds> NewWorldClippingBounds = null!;
    public static AccessTools.FieldRef<GuiScreenSingleplayerNewWorld, ElementBounds> NewWorldListBounds = null!;

    // ScreenManager
    private static AccessTools.FieldRef<ScreenManager, GuiScreen> managerCurrentScreen = null!;

    /// <summary>The screen manager's current screen (internal field).</summary>
    public static GuiScreen? CurrentScreen(ScreenManager manager) => managerCurrentScreen(manager);

    /// <summary>Resolves every member; false (logged once by the caller) when one is missing or has another shape.</summary>
    public static bool Resolve(ILogger logger, string feature)
    {
        var missing = new List<string>();
        managerCurrentScreen = F<ScreenManager, GuiScreen>("CurrentScreen", missing);
        Type modify = typeof(GuiScreenSingleplayerModify);
        Type customize = typeof(GuiScreenWorldCustomize);
        Type newWorld = typeof(GuiScreenSingleplayerNewWorld);

        ModifyInitGui = M(modify, "initGui", missing, typeof(SaveGame));
        ModifyOnSave = M(modify, "OnSave", missing);
        ModifyOnCustomize = M(modify, "OnCustomize", missing);
        ModifyOnDidBackup = M(modify, "OnDidBackup", missing, typeof(bool));
        ModifyOnDidConfirmDelete = M(modify, "OnDidConfirmDelete", missing, typeof(bool));
        ModifyOnDidConfirmUpgrade = M(modify, "OnDidConfirmUpgrade", missing, typeof(bool));
        ModifyRepairGame = M(modify, "repairGame", missing);
        ModifyGetSaveGame = M(modify, "getSaveGame", missing, typeof(int).MakeByRefType(), typeof(bool).MakeByRefType(), typeof(bool));
        ModifyOnCancel = M(modify, "OnCancel", missing);
        ModifyOnCopySeed = M(modify, "OnCopySeed", missing, typeof(bool));
        ModifyOnCopyPlaystyle = M(modify, "OnCopyPlaystyle", missing, typeof(bool));
        ModifyOnNewWorldWithSeed = M(modify, "OnNewWorldWithSeed", missing);
        ModifyFileName = F<GuiScreenSingleplayerModify, string>("worldfilename", missing);
        ModifySeed = F<GuiScreenSingleplayerModify, int>("worldSeed", missing);
        ModifyPlaystyleLangCode = F<GuiScreenSingleplayerModify, string>("playstylelangcode", missing);
        ModifyValuesChanged = F<GuiScreenSingleplayerModify, bool>("valuesChanged", missing);
        ModifyWcu = F<GuiScreenSingleplayerModify, WorldConfig>("wcu", missing);

        CustomizeInitGui = M(customize, "InitGui", missing);
        CustomizePlayStyleChanged = M(customize, "onPlayStyleChanged", missing, typeof(string), typeof(bool));
        CustomizeOnBack = M(customize, "OnBack", missing);
        CustomizeOnKeyDown = M(customize, "OnKeyDown", missing, typeof(KeyEvent));
        CustomizeCells = F<GuiScreenWorldCustomize, List<PlaystyleListEntry>>("cells", missing);
        CustomizeAttributes = F<GuiScreenWorldCustomize, List<WorldConfigurationAttribute>>("sortedAttributes", missing);
        CustomizeDidApply = F<GuiScreenWorldCustomize, Action<bool>>("didApply", missing);

        NewWorldInitGui = M(newWorld, "InitGui", missing);
        NewWorldOnClickCellLeft = M(newWorld, "OnClickCellLeft", missing, typeof(int));
        NewWorldOnCustomize = M(newWorld, "OnCustomize", missing);
        NewWorldOnPressDice = M(newWorld, "OnPressDice", missing, typeof(bool));
        NewWorldCreateWorld = M(newWorld, "CreateWorld", missing);
        NewWorldOnBack = M(newWorld, "OnBack", missing);
        NewWorldCells = F<GuiScreenSingleplayerNewWorld, List<PlaystyleListEntry>>("cells", missing);
        NewWorldWcu = F<GuiScreenSingleplayerNewWorld, WorldConfig>("wcu", missing);
        NewWorldCustomName = F<GuiScreenSingleplayerNewWorld, bool>("isCustomWorldName", missing);
        NewWorldClippingBounds = F<GuiScreenSingleplayerNewWorld, ElementBounds>("clippingBounds", missing);
        NewWorldListBounds = F<GuiScreenSingleplayerNewWorld, ElementBounds>("listBounds", missing);

        if (missing.Count > 0)
        {
            logger.Warning("[BetterUIX] {0}: vanilla member(s) not found: {1}; Modify World / Customize / Create New World stay vanilla.",
                feature, string.Join(", ", missing));
            return false;
        }
        return true;
    }

    private static MethodInfo M(Type type, string name, List<string> missing, params Type[] args)
    {
        MethodInfo? method = AccessTools.DeclaredMethod(type, name, args);
        if (method is null || method.IsStatic)
        {
            missing.Add(type.Name + "." + name);
            return null!;
        }
        return method;
    }

    private static AccessTools.FieldRef<TOwner, TField> F<TOwner, TField>(string name, List<string> missing)
    {
        FieldInfo? field = AccessTools.Field(typeof(TOwner), name);
        if (field is null || field.IsStatic || field.FieldType != typeof(TField))
        {
            missing.Add(typeof(TOwner).Name + "." + name);
            return null!;
        }
        return AccessTools.FieldRefAccess<TOwner, TField>(field);
    }

    /// <summary>Invokes a vanilla instance method; the method's own exception is rethrown unwrapped (not as TargetInvocationException).</summary>
    public static object? Call(MethodInfo method, object instance, params object?[] args)
    {
        try
        {
            return method.Invoke(instance, args);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }
}
