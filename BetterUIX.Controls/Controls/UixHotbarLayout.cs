using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Controls;

/// <summary>Which part of the hotbar the active slot is in.</summary>
public enum UixHotbarBar
{
    /// <summary>No valid active slot.</summary>
    None,

    /// <summary>One of the ten hotbar slots (hotbar inventory slots 0..9).</summary>
    Hotbar,

    /// <summary>The skill slot (hotbar inventory slot 10), only selectable while it holds an item.</summary>
    Skill,

    /// <summary>One of the four backpack slots shown at the right of the bar.</summary>
    Backpack,

    /// <summary>The offhand slot at the left of the bar (never active: <see cref="UixHotbarLayout.ResolveActive"/> does not return it).</summary>
    Offhand,
}

/// <summary>The active slot as a bar and an index within that bar.</summary>
/// <param name="Bar">The bar the active slot is in.</param>
/// <param name="Index">Index within <paramref name="Bar"/> (0 for the skill slot, -1 for <see cref="UixHotbarBar.None"/>).</param>
public readonly record struct UixHotbarActive(UixHotbarBar Bar, int Index)
{
    public static UixHotbarActive None { get; } = new(UixHotbarBar.None, -1);
}

/// <summary>Slot rectangles of the hotbar HUD (render pixels).</summary>
/// <param name="Offhand">The offhand slot.</param>
/// <param name="Hotbar">The ten hotbar slots, left to right.</param>
/// <param name="Backpack">The four backpack slots, left to right.</param>
public sealed record UixHotbarSlotRects(UixRect Offhand, IReadOnlyList<UixRect> Hotbar, IReadOnlyList<UixRect> Backpack);

/// <summary>
/// Pure geometry and timing of the BetterUIX hotbar HUD. The HUD draws over the vanilla hotbar's slot grids (whose
/// invisible hit areas keep handling clicks), so slot rectangles normally come from the vanilla grids; the
/// <see cref="VanillaFallback"/> reproduces the vanilla layout (850 x 80 bar, centre bottom) when they cannot be read.
/// Everything here is game-independent so it can be unit tested.
/// </summary>
public static class UixHotbarLayout
{
    /// <summary>Hotbar slots in the bar (inventory slots 0..9).</summary>
    public const int HotbarSlotCount = 10;

    /// <summary>Backpack slots shown at the right of the bar.</summary>
    public const int BackpackSlotCount = 4;

    /// <summary>Hotbar inventory slot id of the skill slot.</summary>
    public const int SkillSlotId = 10;

    /// <summary>Hotbar inventory slot id of the offhand slot.</summary>
    public const int OffhandSlotId = 11;

    // Vanilla layout (HudHotbar.ComposeGuis), unscaled.
    public const float VanillaBarWidth = 850f;
    public const float VanillaBarHeight = 80f;

    /// <summary>The vanilla composer is the bar grown by 20 px in height.</summary>
    public const float VanillaComposerGrowY = 20f;

    /// <summary>Vanilla aligns the bar centre-bottom with a +5 px (downwards) offset.</summary>
    public const float VanillaAlignOffsetY = 5f;

    public const float VanillaSlotY = 10f;
    public const float VanillaOffhandX = 10f;
    public const float VanillaHotbarX = 110f;

    /// <summary>The backpack grid is right-aligned with a -10 px offset.</summary>
    public const float VanillaBackpackRightInset = 10f;

    // BetterUIX layout, unscaled.

    /// <summary>Padding of the themed panel around the slots.</summary>
    public const float PanelPadding = 6f;

    /// <summary>
    /// Distance from the panel top up to the item-name popup's TOP edge: vanilla's <c>"iteminfoHover"</c> top (bar bottom
    /// - 150 = panel top + <see cref="PanelPadding"/> - <see cref="VanillaSlotY"/> + <see cref="VanillaBarHeight"/> - 150).
    /// Vanilla's hover text grows DOWN from there (towards the temporal gear); the held-item interaction help ends
    /// above it (its last line's bottom is screen bottom - 150), so the popup must not grow upwards.
    /// </summary>
    public const float PopupGap = 74f;

    public const float PopupPaddingX = 10f;
    public const float PopupPaddingY = 4f;

    /// <summary>Unscaled maximum width of the item-name popup text (vanilla: 400; PG-02, was private in the mod's hotbar HUD).</summary>
    public const float PopupMaxWidth = 400f;

    /// <summary>Offset of the temporal-stability tooltip from the mouse (vanilla follow-mouse hover text: 10, 15).</summary>
    public const float TooltipOffsetX = 10f;

    public const float TooltipOffsetY = 15f;
    public const float TooltipPaddingX = 8f;
    public const float TooltipPaddingY = 4f;

    // Item-name popup timing, seconds. Vanilla hides the popup 3.5 s after the active slot changed.
    public const float PopupFadeInSeconds = 0.15f;
    public const float PopupFadeOutSeconds = 0.35f;
    public const float PopupShowSeconds = 3.5f;

    /// <summary>
    /// Whether the themed hotbar draws a slot's vanilla background icon when the slot is empty: only the hotbar's key
    /// labels (1..0) are kept; the offhand (left hand) and backpack (basket) symbols are not drawn, so those empty slots
    /// show just the themed frame. Skill and none: false.
    /// </summary>
    public static bool ShowsBackgroundIcon(UixHotbarBar bar) => bar == UixHotbarBar.Hotbar;

    /// <summary>
    /// Maps the player's active hotbar slot number to a bar and index, exactly like vanilla's
    /// <c>OnActiveSlotChanged</c>: numbers below 10 (+1 while the skill slot holds an item) are hotbar slots, number 10
    /// with a filled skill slot is the skill slot, higher numbers are backpack slots (offset by 10, +1 with a skill
    /// item). Out-of-range numbers give <see cref="UixHotbarActive.None"/>.
    /// </summary>
    public static UixHotbarActive ResolveActive(int activeSlotNumber, bool skillSlotFilled)
    {
        if (activeSlotNumber < 0)
        {
            return UixHotbarActive.None;
        }
        if (activeSlotNumber < HotbarSlotCount)
        {
            return new UixHotbarActive(UixHotbarBar.Hotbar, activeSlotNumber);
        }
        int skill = skillSlotFilled ? 1 : 0;
        if (skillSlotFilled && activeSlotNumber == SkillSlotId)
        {
            return new UixHotbarActive(UixHotbarBar.Skill, 0);
        }
        int backpack = activeSlotNumber - HotbarSlotCount - skill;
        return backpack >= 0 && backpack < BackpackSlotCount
            ? new UixHotbarActive(UixHotbarBar.Backpack, backpack)
            : UixHotbarActive.None;
    }

    /// <summary>Clamps <paramref name="index"/> into [0, count - 1]; -1 when <paramref name="count"/> is 0 or less.</summary>
    public static int ClampIndex(int index, int count)
        => count <= 0 ? -1 : Math.Clamp(index, 0, count - 1);

    /// <summary>
    /// The smallest rectangle containing every non-empty rectangle (zero width or height, or NaN, is ignored);
    /// null when there is none.
    /// </summary>
    public static UixRect? Union(IEnumerable<UixRect> rects)
    {
        ArgumentNullException.ThrowIfNull(rects);
        bool any = false;
        float left = 0f, top = 0f, right = 0f, bottom = 0f;
        foreach (UixRect r in rects)
        {
            if (!IsUsable(r))
            {
                continue;
            }
            if (!any)
            {
                left = r.X;
                top = r.Y;
                right = r.Right;
                bottom = r.Bottom;
                any = true;
                continue;
            }
            left = Math.Min(left, r.X);
            top = Math.Min(top, r.Y);
            right = Math.Max(right, r.Right);
            bottom = Math.Max(bottom, r.Bottom);
        }
        return any ? new UixRect(left, top, right - left, bottom - top) : null;
    }

    /// <summary>The themed panel behind the slots: their union inflated by <paramref name="padding"/>; null without slots.</summary>
    public static UixRect? PanelRect(IEnumerable<UixRect> slots, float padding)
    {
        UixRect? union = Union(slots);
        if (union is not { } u)
        {
            return null;
        }
        float pad = float.IsFinite(padding) ? Math.Max(0f, padding) : 0f;
        return u.Inflate(pad);
    }

    /// <summary>
    /// Horizontal gap between the offhand slot and the first hotbar slot (where vanilla draws the skill item);
    /// 0 when they touch or overlap.
    /// </summary>
    public static float OffhandGap(UixRect offhand, UixRect firstHotbarSlot)
        => Math.Max(0f, firstHotbarSlot.X - offhand.Right);

    /// <summary>
    /// The vanilla slot layout for a <paramref name="frameWidth"/> x <paramref name="frameHeight"/> screen at GUI
    /// scale <paramref name="guiScale"/>: the 850 x 80 bar sits centre-bottom inside an 850 x 100 composer (both
    /// offset 5 px down), slots are 48 px with 3 px padding at y 10; offhand at x 10, hotbar at x 110, backpack
    /// right-aligned 10 px from the right edge. Used only when the vanilla grids cannot be read.
    /// </summary>
    public static UixHotbarSlotRects VanillaFallback(float frameWidth, float frameHeight, float guiScale)
    {
        float s = UixPixel.SafeScale(guiScale);
        float w = float.IsFinite(frameWidth) ? frameWidth : 0f;
        float h = float.IsFinite(frameHeight) ? frameHeight : 0f;
        float barLeft = (w - VanillaBarWidth * s) / 2f;
        float composerHeight = VanillaBarHeight + VanillaComposerGrowY;
        float composerTop = h - composerHeight * s + VanillaAlignOffsetY * s;
        float barTop = composerTop + (composerHeight - VanillaBarHeight + VanillaAlignOffsetY) * s;
        float slotTop = barTop + VanillaSlotY * s;
        float size = (float)UixSlotGridLayout.SlotSize * s;
        float pitch = (float)UixSlotGridLayout.Pitch * s;

        var offhand = new UixRect(barLeft + VanillaOffhandX * s, slotTop, size, size);
        var hotbar = new UixRect[HotbarSlotCount];
        for (int i = 0; i < hotbar.Length; i++)
        {
            hotbar[i] = new UixRect(barLeft + VanillaHotbarX * s + i * pitch, slotTop, size, size);
        }
        float backpackWidth = BackpackSlotCount * (float)UixSlotGridLayout.Pitch;
        float backpackLeft = barLeft + (VanillaBarWidth - backpackWidth - VanillaBackpackRightInset) * s;
        var backpack = new UixRect[BackpackSlotCount];
        for (int i = 0; i < backpack.Length; i++)
        {
            backpack[i] = new UixRect(backpackLeft + i * pitch, slotTop, size, size);
        }
        return new UixHotbarSlotRects(offhand, hotbar, backpack);
    }

    /// <summary>
    /// The item-name popup box (<paramref name="width"/> x <paramref name="height"/>, render pixels): centred on the
    /// panel, its TOP <paramref name="gap"/> above the panel top (vanilla's hover-text top; the box grows down like
    /// vanilla's, so it never covers the held-item interaction help above it), kept inside [0,
    /// <paramref name="screenWidth"/>] horizontally and below y 0.
    /// </summary>
    public static UixRect PopupRect(UixRect panel, float width, float height, float gap, float screenWidth)
    {
        float w = Math.Max(0f, width);
        float h = Math.Max(0f, height);
        float x = panel.CenterX - w / 2f;
        if (screenWidth > 0f)
        {
            x = Math.Min(x, screenWidth - w);
        }
        x = Math.Max(0f, x);
        float y = Math.Max(0f, panel.Y - Math.Max(0f, gap));
        return new UixRect(UixPixel.RoundHalfUp(x), UixPixel.RoundHalfUp(y), w, h);
    }

    /// <summary>
    /// A follow-mouse tooltip box like vanilla's hover text: offset from the mouse, pushed back inside the screen
    /// when it would cross the right or bottom edge (and never above / left of 0).
    /// </summary>
    public static UixRect TooltipRect(float mouseX, float mouseY, float width, float height, float offsetX, float offsetY,
        float screenWidth, float screenHeight)
    {
        float w = Math.Max(0f, width);
        float h = Math.Max(0f, height);
        float x = mouseX + offsetX;
        float y = mouseY + offsetY;
        if (screenWidth > 0f && x + w > screenWidth)
        {
            x = screenWidth - w;
        }
        if (screenHeight > 0f && y + h > screenHeight)
        {
            y = screenHeight - h;
        }
        return new UixRect(UixPixel.RoundHalfUp(Math.Max(0f, x)), UixPixel.RoundHalfUp(Math.Max(0f, y)), w, h);
    }

    /// <summary>
    /// Opacity of the item-name popup <paramref name="elapsed"/> seconds after it was shown: rises linearly over
    /// <paramref name="fadeIn"/>, holds at 1, and falls linearly over the last <paramref name="fadeOut"/> seconds of
    /// <paramref name="total"/>; 0 before 0 and from <paramref name="total"/> on. Non-positive fade durations switch
    /// instantly; NaN elapsed gives 0. When the fades overlap (total &lt; fadeIn + fadeOut) the lower of both wins.
    /// </summary>
    public static float PopupAlpha(float elapsed, float fadeIn, float total, float fadeOut)
    {
        if (!float.IsFinite(elapsed) || elapsed < 0f || !(total > 0f) || elapsed >= total)
        {
            return 0f;
        }
        float rise = fadeIn > 0f ? Math.Min(1f, elapsed / fadeIn) : 1f;
        float fall = fadeOut > 0f ? Math.Min(1f, (total - elapsed) / fadeOut) : 1f;
        return Math.Clamp(Math.Min(rise, fall), 0f, 1f);
    }

    /// <summary>The temporal-stability percentage shown on hover: stability × 100 clamped to 0..100, truncated (vanilla).</summary>
    public static int StabilityPercent(double stability)
        => double.IsNaN(stability) ? 0 : (int)Math.Clamp(stability * 100.0, 0.0, 100.0);

    private static bool IsUsable(UixRect r)
        => float.IsFinite(r.X) && float.IsFinite(r.Y) && float.IsFinite(r.Width) && float.IsFinite(r.Height)
            && r.Width > 0f && r.Height > 0f;
}

/// <summary>
/// Drives the item-name popup from the vanilla popup's state each frame. Vanilla shows the name when the active slot
/// changes (stamping the time) and hides it 3.5 s later or when the new slot is empty; this mirrors it with a fade:
/// a new stamp, a new text or vanilla becoming visible restarts the fade-in; while vanilla shows it the alpha follows
/// <see cref="UixHotbarLayout.PopupAlpha"/>; when vanilla hides it early the popup fades out from its current alpha.
/// </summary>
public sealed class UixHotbarPopupTimer
{
    private long lastStamp = long.MinValue;
    private bool wasVisible;

    public UixHotbarPopupTimer(float fadeIn = UixHotbarLayout.PopupFadeInSeconds, float total = UixHotbarLayout.PopupShowSeconds,
        float fadeOut = UixHotbarLayout.PopupFadeOutSeconds)
    {
        FadeIn = Math.Max(0f, fadeIn);
        Total = Math.Max(0f, total);
        FadeOut = Math.Max(0f, fadeOut);
    }

    public float FadeIn { get; }

    public float Total { get; }

    public float FadeOut { get; }

    /// <summary>
    /// Whether the fades run (the theme's <c>motion.enabled</c>, set by the HUD each frame; MO-01, STYLE-GUIDE 12): false snaps the
    /// popup in and out (fade-in / fade-out 0); the 3.5 s show time is vanilla's timing and stays.
    /// </summary>
    public bool MotionEnabled { get; set; } = true;

    private float FadeInNow => MotionEnabled ? FadeIn : 0f;

    private float FadeOutNow => MotionEnabled ? FadeOut : 0f;

    /// <summary>The text being shown (or fading out); empty when none.</summary>
    public string Text { get; private set; } = "";

    /// <summary>Seconds since the popup was last (re)started.</summary>
    public float Elapsed { get; private set; }

    /// <summary>Current opacity, 0..1.</summary>
    public float Alpha { get; private set; }

    /// <summary>Whether anything should be drawn.</summary>
    public bool IsShowing => Alpha > 0.001f && Text.Length > 0;

    /// <summary>
    /// Advances by <paramref name="deltaSeconds"/> with vanilla's state: whether its popup is visible, its text and its
    /// show time stamp (any value that changes when vanilla re-shows the popup; pass 0 when unknown). Returns true when
    /// <see cref="Text"/> changed (the caller regenerates its text texture).
    /// </summary>
    public bool Update(bool visible, string? text, long stamp, float deltaSeconds)
    {
        float dt = float.IsFinite(deltaSeconds) && deltaSeconds > 0f ? deltaSeconds : 0f;
        string value = text ?? "";
        bool textChanged = false;
        if (visible && value.Length > 0)
        {
            bool restart = !wasVisible || stamp != lastStamp || !string.Equals(value, Text, StringComparison.Ordinal);
            if (restart)
            {
                textChanged = !string.Equals(value, Text, StringComparison.Ordinal);
                Text = value;
                Elapsed = 0f;
            }
            else
            {
                Elapsed += dt;
            }
            lastStamp = stamp;
            wasVisible = true;
            Alpha = UixHotbarLayout.PopupAlpha(Elapsed, FadeInNow, Total, FadeOutNow);
            return textChanged;
        }

        wasVisible = false;
        lastStamp = stamp;
        if (Alpha > 0f)
        {
            Alpha = FadeOutNow > 0f ? Math.Max(0f, Alpha - dt / FadeOutNow) : 0f;
            Elapsed += dt;
        }
        if (Alpha <= 0f && Text.Length > 0)
        {
            Alpha = 0f;
            Text = "";
            textChanged = true;
        }
        return textChanged;
    }

    /// <summary>Hides immediately and forgets the state.</summary>
    public void Reset()
    {
        Text = "";
        Alpha = 0f;
        Elapsed = 0f;
        wasVisible = false;
        lastStamp = long.MinValue;
    }
}

/// <summary>Pure styling of the hotbar HUD from theme tokens.</summary>
public static class UixHotbarStyles
{
    /// <summary>Corner radius of the panel behind the bar (theme radius lg).</summary>
    public static float PanelRadius(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return theme.Radii.Lg;
    }

    /// <summary>The panel behind the bar: the raised surface at elevation 3, radius lg.</summary>
    public static UixVisual Panel(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return UixSelectionStyles.RaisedSurface(theme, PanelRadius(theme), 3f);
    }

    /// <summary>The item-name popup and the stability tooltip: the tooltip surface.</summary>
    public static UixVisual Popup(UixTheme theme) => UixFeedbackStyles.ResolvedTooltip(theme);
}
