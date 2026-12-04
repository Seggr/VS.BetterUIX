using System;
using System.Collections.Generic;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>Layout direction of a radio group.</summary>
public enum UixOrientation
{
    Vertical,
    Horizontal,
}

/// <summary>One option of a radio group.</summary>
public sealed record UixRadioOption(string Label, string? Description = null, bool Enabled = true);

/// <summary>
/// Single-selection group of <see cref="UixRadio"/> buttons. It draws nothing itself: it is registered with
/// the composer (so <c>GetUixRadioGroup</c> finds it) and owns the radios that
/// <see cref="UixComposerExtensions.AddUixRadioGroup"/> adds next to it. Selecting a radio unchecks the
/// others; the arrow keys move the selection (and focus) to the next / previous enabled radio, wrapping.
/// </summary>
public class UixRadioGroup : GuiElement
{
    private readonly List<UixRadio> radios = new();
    private int selectedIndex = -1;

    public UixRadioGroup(ICoreClientAPI capi, ElementBounds bounds, Action<int>? onChanged = null)
        : base(capi, bounds)
    {
        OnChanged = onChanged;
    }

    /// <summary>Raised with the new index when the user selects a radio.</summary>
    public Action<int>? OnChanged { get; set; }

    public IReadOnlyList<UixRadio> Radios => radios;

    /// <summary>The selected index (-1 for none). Setting it does not raise <see cref="OnChanged"/>.</summary>
    public int SelectedIndex
    {
        get => selectedIndex;
        set => Select(value, notify: false);
    }

    public override bool Focusable => false;

    /// <summary>
    /// Never handles presses: the group's bounds cover its radios, and a handled press would stop the
    /// composer from delivering it to them (GuiElement's default marks the event handled).
    /// </summary>
    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
    }

    /// <summary>Adds a radio to the group (its checked flag follows the group from now on).</summary>
    public void Add(UixRadio radio)
    {
        ArgumentNullException.ThrowIfNull(radio);
        radio.Group = this;
        radio.Index = radios.Count;
        radios.Add(radio);
        if (radio.Checked)
        {
            Select(radio.Index, notify: false);
        }
    }

    /// <summary>Selects <paramref name="index"/> (out of range clears the selection).</summary>
    public void Select(int index, bool notify)
    {
        int next = index >= 0 && index < radios.Count ? index : -1;
        for (int i = 0; i < radios.Count; i++)
        {
            radios[i].SetChecked(i == next, notify: false);
        }
        bool changed = next != selectedIndex;
        selectedIndex = next;
        if (changed && notify)
        {
            OnChanged?.Invoke(next);
        }
    }

    /// <summary>Arrow-key navigation from <paramref name="from"/>: selects and focuses the next enabled radio.</summary>
    internal void MoveSelection(UixRadio from, int direction)
    {
        var enabled = new bool[radios.Count];
        for (int i = 0; i < radios.Count; i++)
        {
            enabled[i] = radios[i].Enabled;
        }
        int next = UixCheckLogic.NextEnabled(from.Index, direction, enabled);
        if (next < 0 || next == from.Index)
        {
            return;
        }
        if (from.PlaySound)
        {
            api.Gui.PlaySound("toggleswitch");
        }
        Select(next, notify: true);
        from.OnFocusLost();
        radios[next].FocusFromKeyboard();
    }
}
