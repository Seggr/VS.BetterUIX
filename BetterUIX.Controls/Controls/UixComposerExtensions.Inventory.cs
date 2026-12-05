using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Controls.Controls;

/// <summary>Inventory helpers: themed slot grids, skill item grids and the themed vanilla-compatible scrollbar.</summary>
public static partial class UixComposerExtensions
{
    /// <summary>
    /// Adds a <see cref="UixItemSlotGrid"/> showing every slot of <paramref name="inventory"/>; the themed
    /// counterpart of vanilla <c>AddItemSlotGrid(inventory, sendPacket, columns, bounds, key)</c>. Like vanilla it
    /// refreshes the composer's "last slot grid per inventory" flags so dirty slots are cleared.
    /// </summary>
    public static GuiComposer AddUixItemSlotGrid(this GuiComposer composer, IInventory inventory, Action<object> sendPacket, int columns,
        ElementBounds bounds, string? key = null)
        => composer.AddUixItemSlotGrid(inventory, sendPacket, columns, null, bounds, key);

    /// <summary>
    /// Adds a <see cref="UixItemSlotGrid"/> showing only <paramref name="selectiveSlots"/> (all slots when null); the
    /// themed counterpart of vanilla <c>AddItemSlotGrid(inventory, sendPacket, columns, selectiveSlots, bounds, key)</c>.
    /// </summary>
    public static GuiComposer AddUixItemSlotGrid(this GuiComposer composer, IInventory inventory, Action<object> sendPacket, int columns,
        int[]? selectiveSlots, ElementBounds bounds, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixItemSlotGrid(composer.Api, inventory, sendPacket, columns, selectiveSlots, bounds), key);
            GuiElementItemSlotGridBase.UpdateLastSlotGridFlag(composer);
        }
        return composer;
    }

    public static UixItemSlotGrid GetUixItemSlotGrid(this GuiComposer composer, string key) => (UixItemSlotGrid)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixItemSlotGridExcl"/> showing every slot of <paramref name="inventory"/> except
    /// <paramref name="excludingSlots"/>; the themed counterpart of vanilla
    /// <c>AddItemSlotGridExcl(inventory, sendPacket, columns, excludingSlots, bounds, key)</c> (the element is a
    /// <see cref="GuiElementItemSlotGridExcl"/>, so <c>GetSlotGridExcl(key)</c> keeps working).
    /// </summary>
    public static GuiComposer AddUixItemSlotGridExcl(this GuiComposer composer, IInventory inventory, Action<object> sendPacket, int columns,
        int[]? excludingSlots, ElementBounds bounds, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixItemSlotGridExcl(composer.Api, inventory, sendPacket, columns, excludingSlots, bounds), key);
            GuiElementItemSlotGridBase.UpdateLastSlotGridFlag(composer);
        }
        return composer;
    }

    public static UixItemSlotGridExcl GetUixItemSlotGridExcl(this GuiComposer composer, string key) => (UixItemSlotGridExcl)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixSkillItemGrid"/>; the themed counterpart of vanilla
    /// <c>AddSkillItemGrid(skillItems, columns, rows, onSlotClick, bounds, key)</c> (the element is a
    /// <see cref="GuiElementSkillItemGrid"/>, so <c>GetSkillItemGrid(key)</c> keeps working).
    /// </summary>
    public static GuiComposer AddUixSkillItemGrid(this GuiComposer composer, List<SkillItem> skillItems, int columns, int rows,
        Action<int> onSlotClick, ElementBounds bounds, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixSkillItemGrid(composer.Api, skillItems, columns, rows, onSlotClick, bounds), key);
        }
        return composer;
    }

    public static UixSkillItemGrid GetUixSkillItemGrid(this GuiComposer composer, string key) => (UixSkillItemGrid)composer.GetElement(key);

    /// <summary>
    /// Adds a <see cref="UixScrollbar"/>; the themed counterpart of vanilla <c>AddVerticalScrollbar</c> (the element
    /// is a <see cref="GuiElementScrollbar"/>, so <c>GetScrollbar(key)</c> keeps working).
    /// </summary>
    public static GuiComposer AddUixScrollbar(this GuiComposer composer, Action<float> onNewScrollbarValue, ElementBounds bounds, string? key = null)
    {
        if (!composer.Composed)
        {
            composer.AddInteractiveElement(new UixScrollbar(composer.Api, onNewScrollbarValue, bounds), key);
        }
        return composer;
    }

    public static UixScrollbar GetUixScrollbar(this GuiComposer composer, string key) => (UixScrollbar)composer.GetElement(key);
}
