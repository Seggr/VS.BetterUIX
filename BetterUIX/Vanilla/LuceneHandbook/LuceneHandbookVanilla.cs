using System;
using System.Collections.Generic;
using System.Reflection;
using BetterUIX.Controls.Core;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// Read-only access to the game's survival handbook for the handbook search preview (no Harmony patches): the handbook mod system's
/// private dialog, the dialog's internal page list and its protected load flag (VS 1.22.7 <c>ModSystemSurvivalHandbook.dialog</c>,
/// <c>GuiDialogHandbook.allHandbookPages</c>, <c>loadingPagesAsync</c>), and vanilla's page code / handbook attribute rules for stacks.
/// </summary>
internal static class LuceneHandbookVanilla
{
    /// <summary>The ObjectCache key of every stack the handbook shows (built by vanilla at LevelFinalize).</summary>
    public const string AllStacksKey = "handbookallstacks";

    private static readonly FieldInfo? DialogField = AccessTools.Field(typeof(ModSystemSurvivalHandbook), "dialog");
    private static readonly FieldInfo? AllPagesField = AccessTools.Field(typeof(GuiDialogHandbook), "allHandbookPages");

    /// <summary>The first member that was not found (the feature then stays off), or null.</summary>
    public static string? MissingMember()
        => DialogField is null ? "ModSystemSurvivalHandbook.dialog"
            : AllPagesField is null ? "GuiDialogHandbook.allHandbookPages"
            : null;

    /// <summary>The game's survival handbook dialog (null before LevelFinalize, or when the handbook mod system is not loaded).</summary>
    public static GuiDialogHandbook? Dialog(ICoreClientAPI capi)
    {
        ModSystemSurvivalHandbook? system = capi.ModLoader.GetModSystem<ModSystemSurvivalHandbook>();
        return system is null ? null : DialogField?.GetValue(system) as GuiDialogHandbook;
    }

    /// <summary>Whether the dialog's pages are still loading on vanilla's worker thread (volatile read; false when unknown).</summary>
    public static bool IsLoading(GuiDialogHandbook dialog) => UixHandbookDialog.IsLoading(dialog);

    /// <summary>The number of pages in the dialog's list (-1 when unreadable). Only meaningful while it is not loading.</summary>
    public static int PageCount(GuiDialogHandbook dialog)
        => AllPagesField?.GetValue(dialog) is List<GuiHandbookPage> pages ? pages.Count : -1;

    /// <summary>
    /// A snapshot of the dialog's page list. Only call while it is not loading (vanilla's worker thread appends to the list).
    /// Empty when unreadable.
    /// </summary>
    public static GuiHandbookPage[] PagesSnapshot(GuiDialogHandbook dialog)
        => AllPagesField?.GetValue(dialog) is List<GuiHandbookPage> pages ? pages.ToArray() : Array.Empty<GuiHandbookPage>();

    /// <summary>Every stack the handbook shows (vanilla ObjectCache), or null before vanilla built it.</summary>
    public static ItemStack[]? AllStacks(ICoreClientAPI capi) => ObjectCacheUtil.TryGet<ItemStack[]>(capi, AllStacksKey);

    /// <summary>The page code vanilla's item page uses for a stack (<c>GuiHandbookItemStackPage.PageCodeForStack</c>).</summary>
    public static string PageCodeForStack(ItemStack stack) => GuiHandbookItemStackPage.PageCodeForStack(stack);

    /// <summary>
    /// The page code to open for a stack (hotkey on a hovered slot, vanilla <c>OnSurvivalHandbookHotkey</c>): the collectible's
    /// <see cref="IHandBookPageCodeProvider"/>, else <see cref="PageCodeForStack"/>.
    /// </summary>
    public static string PageCodeToOpen(ICoreClientAPI capi, ItemStack stack)
        => (UixSafeApi.World(capi) is { } world
                ? stack.Collectible.GetCollectibleInterface<IHandBookPageCodeProvider>()?.HandbookPageCodeForStack(world, stack)
                : null)
            ?? PageCodeForStack(stack);

    /// <summary>Vanilla's item page <c>isDuplicate</c> from <c>attributes.handbook.isDuplicate</c>.</summary>
    public static bool IsDuplicate(ItemStack stack)
    {
        JsonObject? handbook = stack.Collectible?.Attributes?["handbook"];
        return handbook is not null && handbook.Exists && handbook["isDuplicate"].AsBool(false);
    }

    /// <summary>Vanilla's item page <c>searchWeightOffset</c> from <c>attributes.handbook.searchWeightOffset</c> (default 0).</summary>
    public static float SearchWeightOffset(ItemStack stack)
    {
        JsonObject? handbook = stack.Collectible?.Attributes?["handbook"];
        return handbook is not null && handbook.Exists ? handbook["searchWeightOffset"].AsFloat(0f) : 0f;
    }

    /// <summary>The creative inventory tabs of a collectible (its tab list and its tab-specific stack lists), distinct, in order.</summary>
    public static IReadOnlyList<string> CreativeTabs(CollectibleObject? collectible)
    {
        if (collectible is null)
        {
            return Array.Empty<string>();
        }
        List<string>? tabs = null;
        void Add(string? tab)
        {
            if (string.IsNullOrEmpty(tab))
            {
                return;
            }
            tabs ??= new List<string>();
            if (!tabs.Contains(tab))
            {
                tabs.Add(tab);
            }
        }
        if (collectible.CreativeInventoryTabs is { } list)
        {
            foreach (string tab in list)
            {
                Add(tab);
            }
        }
        if (collectible.CreativeInventoryStacks is { } lists)
        {
            foreach (CreativeTabAndStackList entry in lists)
            {
                if (entry?.Tabs is { } stackTabs)
                {
                    foreach (string tab in stackTabs)
                    {
                        Add(tab);
                    }
                }
            }
        }
        return (IReadOnlyList<string>?)tabs ?? Array.Empty<string>();
    }
}
