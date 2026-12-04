using System;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Screen-level overlay state shared by every dialog: how many modals are open (a modal covers every
/// dialog opened before it) and the Escape hand-off between dialogs.
/// <para>
/// Hover: Uix elements poll the mouse position while rendering, so a dialog underneath a modal would
/// still show hover effects through the backdrop. A modal therefore renders its composer inside
/// <see cref="EnterLayer"/>, and Uix elements ignore the pointer while <see cref="IsPointerCovered"/>
/// (a modal is open above the layer being rendered).
/// </para>
/// <para>
/// Escape: the client's GUI manager calls <c>GuiDialog.OnEscapePressed</c> on EVERY open dialog for one
/// key press (each dialog closes itself when it returns true). A dialog underneath a modal must ignore
/// that press: use <see cref="ShouldIgnoreEscape"/> before closing popups or itself.
/// </para>
/// </summary>
public static class UixOverlays
{
    /// <summary>After a modal consumed Escape, other dialogs ignore Escape for this long (same key press).</summary>
    public const long EscapeWindowMs = 250;

    private static long lastModalEscapeMs = long.MinValue / 2;

    /// <summary>Number of open modals.</summary>
    public static int OpenModalCount { get; private set; }

    /// <summary>The modal layer being rendered: 0 for ordinary dialogs, n while the n-th open modal renders.</summary>
    public static int RenderLayer { get; private set; }

    /// <summary>
    /// Opacity multiplier of the layer being rendered (a modal fading in or out); Uix elements, popups and
    /// tooltips multiply their opacity by it. 1 outside modal render passes.
    /// </summary>
    public static float RenderOpacity { get; private set; } = 1f;

    /// <summary>Whether a modal covers what is being rendered right now (Uix elements then ignore hover).</summary>
    public static bool IsPointerCovered => OpenModalCount > RenderLayer;

    /// <summary>Registers an opened modal; returns its layer (1 for the first).</summary>
    public static int ModalOpened() => ++OpenModalCount;

    /// <summary>Unregisters a closed modal.</summary>
    public static void ModalClosed() => OpenModalCount = Math.Max(0, OpenModalCount - 1);

    /// <summary>Marks the start of a modal's render pass (with its fade opacity); dispose the scope when done.</summary>
    public static LayerScope EnterLayer(int layer, float opacity = 1f)
    {
        var scope = new LayerScope(RenderLayer, RenderOpacity);
        RenderLayer = Math.Max(0, layer);
        RenderOpacity = Math.Clamp(float.IsNaN(opacity) ? 1f : opacity, 0f, 1f);
        return scope;
    }

    /// <summary>A modal handled Escape (closed a popup or itself) at <paramref name="nowMs"/>.</summary>
    public static void NoteModalEscape(long nowMs) => lastModalEscapeMs = nowMs;

    /// <summary>
    /// Whether an ordinary (non-modal) dialog must ignore Escape at <paramref name="nowMs"/>: a modal is
    /// open above it, or a modal handled this very key press already.
    /// </summary>
    public static bool ShouldIgnoreEscape(long nowMs)
        => OpenModalCount > 0 || nowMs - lastModalEscapeMs <= EscapeWindowMs;

    /// <summary><see cref="ShouldIgnoreEscape(long)"/> at the current time.</summary>
    public static bool ShouldIgnoreEscape() => ShouldIgnoreEscape(Environment.TickCount64);

    /// <summary>Forgets all state (tests, session end).</summary>
    public static void Reset()
    {
        OpenModalCount = 0;
        RenderLayer = 0;
        RenderOpacity = 1f;
        lastModalEscapeMs = long.MinValue / 2;
    }

    /// <summary>Restores the previous render layer and opacity when disposed.</summary>
    public readonly struct LayerScope : IDisposable
    {
        private readonly int previousLayer;
        private readonly float previousOpacity;

        internal LayerScope(int previousLayer, float previousOpacity)
        {
            this.previousLayer = previousLayer;
            this.previousOpacity = previousOpacity;
        }

        public void Dispose()
        {
            RenderLayer = previousLayer;
            RenderOpacity = previousOpacity;
        }
    }
}
