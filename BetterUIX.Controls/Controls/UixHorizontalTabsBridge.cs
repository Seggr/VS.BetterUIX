using System;
using System.Reflection;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Controls;

/// <summary>One step of <see cref="UixTabSelectionSync.Reconcile"/>.</summary>
/// <param name="ActiveElement">The value <c>activeElement</c> of the vanilla tabs should hold now.</param>
/// <param name="PushToStrip">Whether the strip must select <see cref="ActiveElement"/> (without raising its change handler).</param>
/// <param name="Synced">The index both sides agreed on, for the next step.</param>
public readonly record struct UixTabSyncStep(int ActiveElement, bool PushToStrip, int Synced);

/// <summary>
/// Keeps the vanilla face of a tab strip (<see cref="GuiElementHorizontalTabs.activeElement"/>, a public field mods read and write)
/// and the BetterUIX strip that draws the tabs (<see cref="UixTabs.SelectedIndex"/>) on the same index. Pure, Harmony-free.
/// </summary>
public static class UixTabSelectionSync
{
    /// <summary>
    /// Reconciles the two sides against the index they last agreed on (<paramref name="synced"/>):
    /// <list type="bullet">
    /// <item>the vanilla side moved (<c>SetValue(i, ...)</c> or a direct <c>activeElement</c> write) → the strip follows; this wins when
    /// both moved in the same step;</item>
    /// <item>only the strip moved (the user picked a tab) → <c>activeElement</c> follows;</item>
    /// <item>neither moved → nothing changes.</item>
    /// </list>
    /// When the strip refuses the pushed index (out of range, disabled tab), the next step finds only the strip "moved" and brings
    /// <c>activeElement</c> back to the tab actually shown.
    /// </summary>
    public static UixTabSyncStep Reconcile(int activeElement, int stripSelected, int synced)
    {
        if (activeElement != synced)
        {
            return new UixTabSyncStep(activeElement, true, activeElement);
        }
        if (stripSelected != synced)
        {
            return new UixTabSyncStep(stripSelected, false, stripSelected);
        }
        return new UixTabSyncStep(activeElement, false, synced);
    }
}

/// <summary>
/// The vanilla API face of a <see cref="UixTabs"/> strip: a <see cref="GuiElementHorizontalTabs"/> registered under the vanilla key
/// (e.g. <c>"tabs"</c>) so <c>composer.GetHorizontalTabs(key)</c> (a hard cast) works for mods, while the <see cref="UixTabs"/> strip
/// (its own key) keeps drawing and handling the tabs with the BetterUIX look (<c>tabs.item</c> / <c>tabs.indicator</c>, release
/// activation, keyboard focus). The bridge itself draws nothing and takes no input (never inside, not focusable, no wheel / keys):
/// <list type="bullet">
/// <item><c>tabs</c> is the same <see cref="GuiTab"/> array the strip was built from (same objects as the dialog's list);</item>
/// <item>the private vanilla <c>handler</c> is the <c>onTabClicked</c> passed here, so <c>SetValue(i, true)</c> calls it with
/// <c>tabs[i].DataInt</c> exactly like vanilla (and plays vanilla's sound); the owner routes it the way the strip's own clicks go
/// (e.g. queued to the next main-thread tick, so a call from a mouse handler inside the tab's own content is safe);</item>
/// <item><c>activeElement</c> starts at the strip's selection and is kept in step both ways once per frame
/// (<see cref="UixTabSelectionSync"/>): <c>SetValue(i, false)</c> or a direct write moves the strip's highlight without raising its
/// handler (vanilla: highlight only), and a tab the user picks on the strip shows up in <c>activeElement</c>.</item>
/// </list>
/// <c>TabHasAlarm</c> is kept (vanilla's array) but not drawn: vanilla itself only draws it after <c>WithAlarmTabs</c>.
/// </summary>
public class UixHorizontalTabsBridge : GuiElementHorizontalTabs
{
    private int synced;

    /// <param name="capi">The client API.</param>
    /// <param name="tabs">The tabs, in strip order (index i = strip item i).</param>
    /// <param name="bounds">The strip's area (its own bounds instance; the bridge is never hit-tested).</param>
    /// <param name="onTabClicked">Receives the tab's <c>DataInt</c> on <c>SetValue(i, true)</c> (vanilla's handler contract).</param>
    /// <param name="strip">The strip that draws the tabs.</param>
    public UixHorizontalTabsBridge(ICoreClientAPI capi, GuiTab[] tabs, ElementBounds bounds, Action<int> onTabClicked, UixTabs strip)
        : base(capi, tabs, CairoFont.WhiteSmallText(), CairoFont.WhiteSmallText(), bounds, onTabClicked)
    {
        Strip = strip ?? throw new ArgumentNullException(nameof(strip));
        activeElement = strip.SelectedIndex;
        synced = activeElement;
        // The widths are never measured (no compose). Give each tab 1 unit so the public, non-virtual WithAlarmTabs (which bakes one
        // overlay surface per tab at its width) never builds a zero-width surface; SetValue's scroll still clamps to 0.
        if (TabWidthsField?.GetValue(this) is int[] widths)
        {
            Array.Fill(widths, 1);
        }
    }

    private static readonly FieldInfo? TabWidthsField =
        typeof(GuiElementHorizontalTabs).GetField("tabWidths", BindingFlags.Instance | BindingFlags.NonPublic);

    /// <summary>The strip that draws the tabs.</summary>
    public UixTabs Strip { get; }

    public override bool Focusable => false;

    /// <summary>
    /// Draws before every element at the default order 0, so the per-frame <see cref="Sync"/> runs before the strip draws whatever
    /// order the composer's element dictionary enumerates in (vanilla sorts interactive elements by <c>DrawOrder</c>, stable).
    /// The bridge draws nothing, so being first changes nothing on screen.
    /// </summary>
    public override double DrawOrder => -1.0;

    /// <summary>
    /// Brings <c>activeElement</c> and the strip's selection in step (<see cref="UixTabSelectionSync.Reconcile"/>). An index the strip
    /// cannot show (below 0, past the last tab, a disabled tab) is never pushed: the strip stays and <c>activeElement</c> is pulled
    /// back to the shown tab in the same step.
    /// </summary>
    public void Sync()
    {
        UixTabSyncStep step = UixTabSelectionSync.Reconcile(activeElement, Strip.SelectedIndex, synced);
        if (step.PushToStrip)
        {
            int index = step.ActiveElement;
            if (index >= 0 && index < Strip.Items.Count)
            {
                Strip.Select(index, notify: false);
            }
            if (Strip.SelectedIndex != index)
            {
                // Out of range or refused (disabled): keep the strip, pull the vanilla side back.
                step = new UixTabSyncStep(Strip.SelectedIndex, false, Strip.SelectedIndex);
            }
        }
        activeElement = step.ActiveElement;
        synced = step.Synced;
    }

    public override void ComposeTextElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        // Nothing to bake: the strip draws. Vanilla's SetValue still runs its scroll maths on the constructor's arrays (offsets 0,
        // widths 1, no arrow textures, total width 0): its clamp range is [0, max(0, ...)], so the scroll offset stays 0, and no base
        // member divides by a tab width. The private scroll offset is otherwise only moved by the wheel / click overrides below.
    }

    public override void RenderInteractiveElements(float deltaTime) => Sync();

    public override bool IsPositionInside(int posX, int posY) => false;

    // Every input virtual is a no-op: vanilla's tab handler is reached only through SetValue (the API), never from input.

    public override void OnMouseDown(ICoreClientAPI api, MouseEvent mouse)
    {
    }

    public override void OnMouseDownOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }

    public override void OnMouseUp(ICoreClientAPI api, MouseEvent args)
    {
    }

    public override void OnMouseUpOnElement(ICoreClientAPI api, MouseEvent args)
    {
    }

    public override void OnMouseMove(ICoreClientAPI api, MouseEvent args)
    {
    }

    public override void OnMouseWheel(ICoreClientAPI api, MouseWheelEventArgs args)
    {
    }

    public override void OnKeyDown(ICoreClientAPI api, KeyEvent args)
    {
    }

    public override void OnKeyUp(ICoreClientAPI api, KeyEvent args)
    {
    }

    public override void OnKeyPress(ICoreClientAPI api, KeyEvent args)
    {
    }
}
