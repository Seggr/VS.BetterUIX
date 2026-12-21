using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Draws a vertical list of <see cref="UixMenuItem"/> rows (playground <c>.uix-menu</c>): the popup lists
/// of selects and menus and the static list menu. Not an element: the owning control composes, renders
/// and hit-tests it. Rows are sm text with an optional leading icon, a right-aligned muted shortcut /
/// hint and, in listbox mode (selects), a trailing primary check on selected options; in menu mode
/// checkbox / radio items show the check in the leading slot and switch items a trailing switch (track and thumb
/// as <see cref="UixSwitch"/>, sliding with motion-normal). The active row (hover or keyboard) gets
/// the raised-surface highlight (danger rows a red wash), fading with motion-fast; the pressed row (<see cref="PressedIndex"/>)
/// darkens that wash in place and moves its content 1 px down (style classes <c>menu.item</c> / <c>menu.item.danger</c>, audit ST-01).
/// <para>
/// With a finite <see cref="MaxHeight"/> (popup lists: <see cref="UixMenuMetrics.PopupMaxHeight"/>, the
/// playground's <c>.uix-listbox</c> max-height) a taller list scrolls: rows are clipped to the box, a thin
/// scrollbar thumb shows the position, and the owner scrolls with <see cref="ScrollBy"/> (wheel) and
/// <see cref="ScrollIntoView"/> (keyboard).
/// </para>
/// </summary>
public sealed class UixMenuPanel : IDisposable
{
    private readonly ICoreClientAPI capi;
    private readonly Dictionary<UixIcon, UixIconTexture> icons = new();
    private readonly UixIconTexture check;
    private UixMenuItem[] items = Array.Empty<UixMenuItem>();
    private bool[] checkedStates = Array.Empty<bool>();
    private bool[] selectable = Array.Empty<bool>();
    private string[] labelTexts = Array.Empty<string>();
    private UixTextTexture[] labels = Array.Empty<UixTextTexture>();
    private UixTextTexture[] shortcuts = Array.Empty<UixTextTexture>();
    private AnimatedValue<float>[] highlight = Array.Empty<AnimatedValue<float>>();
    private AnimatedValue<float>[] press = Array.Empty<AnimatedValue<float>>();
    private AnimatedValue<float>[] switchProgress = Array.Empty<AnimatedValue<float>>();
    private float[] heights = Array.Empty<float>();
    private float[] tops = Array.Empty<float>();
    private bool composed;
    private float maxHeight = float.PositiveInfinity;
    private float scrollOffset;

    public UixMenuPanel(ICoreClientAPI capi, bool listbox)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        Listbox = listbox;
        check = new UixIconTexture(capi);
    }

    /// <summary>Listbox mode (selects): checks trail the row and mark selected options.</summary>
    public bool Listbox { get; }

    public IReadOnlyList<UixMenuItem> Items => items;

    public IReadOnlyList<bool> Selectable => selectable;

    /// <summary>Row labels (for type-ahead).</summary>
    public IReadOnlyList<string> Labels => labelTexts;

    /// <summary>Checked / selected flag per row; mutable so <see cref="UixMenuLogic.Activate"/> can update it.</summary>
    public bool[] CheckedStates => checkedStates;

    /// <summary>The highlighted row (hover / keyboard), -1 for none.</summary>
    public int ActiveIndex { get; set; } = -1;

    /// <summary>
    /// The row shown pressed (audit ST-01): the owner sets it while the pointer that pressed a selectable row is still over it
    /// (<see cref="UixItemStates.PressTarget"/>), -1 for none. The row's <c>menu.item</c> wash darkens in place and its content
    /// moves 1 px down; hit-testing (<see cref="IndexAt"/>) never moves.
    /// </summary>
    public int PressedIndex { get; set; } = -1;

    /// <summary>Unscaled width needed by the widest row, insets included.</summary>
    public float ContentWidth { get; private set; }

    /// <summary>Unscaled panel height: the rows' height, capped at <see cref="MaxHeight"/>.</summary>
    public float Height => Math.Min(FullHeight, maxHeight);

    /// <summary>Unscaled height of all rows (insets included), i.e. the scrollable content height.</summary>
    public float FullHeight { get; private set; }

    /// <summary>Unscaled maximum panel height; taller lists scroll. Infinite (no cap) by default.</summary>
    public float MaxHeight
    {
        get => maxHeight;
        set
        {
            maxHeight = float.IsNaN(value) || value <= 0f ? float.PositiveInfinity : value;
            scrollOffset = UixScrollLogic.Clamp(scrollOffset, FullHeight, Height);
        }
    }

    /// <summary>
    /// Unscaled width the owner gives the panel at most (set before <see cref="Compose"/>): a longer label ends in the ellipsis instead of
    /// running out of the panel (<see cref="CutLabel"/>). Infinite (labels never cut) by default.
    /// </summary>
    public float MaxWidth { get; set; } = float.PositiveInfinity;

    /// <summary>The full label of row <paramref name="index"/> when it is drawn cut, else null.</summary>
    public string? CutLabel(int index)
        => composed && index >= 0 && index < items.Length && items[index].Kind is not (UixMenuItemKind.Separator or UixMenuItemKind.Header)
            ? UixTextFit.TooltipFor(items[index].Label, labels[index].Text) : null;

    /// <summary>Row <paramref name="index"/>'s own face (<see cref="UixMenuItem.LabelFont"/>), or null.</summary>
    public Func<CairoFont, CairoFont>? LabelFontOf(int index) => index >= 0 && index < items.Length ? items[index].LabelFont : null;

    /// <summary>Whether the rows are taller than the panel.</summary>
    public bool CanScroll => UixScrollLogic.CanScroll(FullHeight, Height);

    /// <summary>Unscaled scroll offset of the rows (0 = top).</summary>
    public float ScrollOffset
    {
        get => scrollOffset;
        set => scrollOffset = UixScrollLogic.Clamp(value, FullHeight, Height);
    }

    /// <summary>Scrolls by wheel notches (positive = up); returns whether the offset changed.</summary>
    public bool ScrollBy(float notches)
    {
        float before = scrollOffset;
        scrollOffset = UixScrollLogic.Wheel(scrollOffset, notches, FullHeight, Height);
        return MathF.Abs(before - scrollOffset) > 0.001f;
    }

    /// <summary>Scrolls the least amount that shows row <paramref name="index"/> with its surrounding inset.</summary>
    public void ScrollIntoView(int index, UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        if (!composed || index < 0 || index >= tops.Length || !CanScroll)
        {
            return;
        }
        float inset = UixMenuMetrics.Inset(theme);
        scrollOffset = UixScrollLogic.EnsureVisible(scrollOffset, tops[index] - inset, heights[index] + 2f * inset, Height, FullHeight);
    }

    public bool IsComposed => composed;

    public void SetItems(IReadOnlyList<UixMenuItem> newItems)
    {
        ArgumentNullException.ThrowIfNull(newItems);
        ReleaseTextures();
        items = newItems.ToArray();
        checkedStates = UixMenuLogic.InitialChecked(items);
        selectable = UixMenuLogic.Selectable(items);
        labelTexts = items.Select(i => i.Label).ToArray();
        labels = items.Select(_ => new UixTextTexture(capi)).ToArray();
        shortcuts = items.Select(_ => new UixTextTexture(capi)).ToArray();
        highlight = items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        press = items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        switchProgress = checkedStates.Select(on => AnimatedValue.Float(on ? 1f : 0f)).ToArray();
        ActiveIndex = -1;
        PressedIndex = -1;
        if (composed)
        {
            Compose(UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark);
        }
    }

    public bool IsChecked(int index) => index >= 0 && index < checkedStates.Length && checkedStates[index];

    public void SetChecked(int index, bool value)
    {
        if (index >= 0 && index < checkedStates.Length)
        {
            checkedStates[index] = value;
        }
    }

    public bool IsSelectable(int index) => index >= 0 && index < selectable.Length && selectable[index];

    /// <summary>Generates the textures and measures the rows. Main thread (Cairo / GL).</summary>
    public void Compose(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        UixTypography t = theme.Typography;
        CairoFont labelFont = UixFonts.Create(t, t.Sizes.Sm, t.BodyWeight);
        CairoFont smallFont = UixFonts.Create(t, t.Sizes.Xs, t.BodyWeight);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);

        check.Generate(UixIcon.Check, UixMenuMetrics.IconSize, strokeWidth: 2.0);
        foreach (UixIcon icon in items.Where(i => i.Icon.HasValue).Select(i => i.Icon!.Value).Distinct())
        {
            if (!icons.TryGetValue(icon, out UixIconTexture? texture))
            {
                texture = new UixIconTexture(capi);
                icons[icon] = texture;
            }
            texture.Generate(icon, UixMenuMetrics.IconSize);
        }

        float padX = UixMenuMetrics.ItemPaddingX(theme);
        float gap = UixMenuMetrics.ItemGap(theme);
        float shortcutPad = UixMenuMetrics.ShortcutPadding(theme);
        float smallLine = (float)(UixTextTexture.Measure("Ag", smallFont).Height / scale);
        float headerHeight = UixMenuMetrics.HeaderPaddingTop(theme) + smallLine + UixMenuMetrics.HeaderPaddingBottom(theme);
        heights = new float[items.Length];
        float widest = 0f;
        for (int i = 0; i < items.Length; i++)
        {
            UixMenuItem item = items[i];
            heights[i] = UixMenuLayout.ItemHeight(item.Kind, UixMenuMetrics.ItemHeight(theme), UixMenuMetrics.SeparatorHeight(theme), headerHeight);
            switch (item.Kind)
            {
                case UixMenuItemKind.Separator:
                    break;
                case UixMenuItemKind.Header:
                    labels[i].Generate(UixLetterCase.Upper(item.Label, UixLang.Language), smallFont);
                    widest = Math.Max(widest, 2f * padX + labels[i].Width / scale);
                    break;
                default:
                    if (!string.IsNullOrEmpty(item.Shortcut))
                    {
                        shortcuts[i].Generate(item.Shortcut, smallFont);
                    }
                    float lead = HasLead(item) ? UixMenuMetrics.IconSize : 0f;
                    float trail = Listbox ? UixMenuMetrics.IconSize : item.Kind == UixMenuItemKind.Switch ? UixFormMetrics.SwitchWidth : 0f;
                    float RowWidth(float label) => UixMenuLayout.RowWidth(padX, gap, lead, label, shortcuts[i].Width / scale, shortcutPad, trail);
                    CairoFont font = UixFonts.WithOverride(labelFont, item.LabelFont);
                    float room = (MaxWidth - 2f * UixMenuMetrics.Inset(theme) - (RowWidth(1f) - 1f)) * scale;
                    labels[i].Generate(float.IsFinite(room) ? UixTextFit.Truncate(item.Label, room, s => UixTextTexture.Measure(s, font).Width) : item.Label, font);
                    widest = Math.Max(widest, RowWidth(labels[i].Width / scale));
                    break;
            }
        }
        float inset = UixMenuMetrics.Inset(theme);
        tops = UixMenuLayout.Tops(heights, inset, UixMenuMetrics.RowGap);
        FullHeight = UixMenuLayout.TotalHeight(heights, inset, UixMenuMetrics.RowGap);
        scrollOffset = UixScrollLogic.Clamp(scrollOffset, FullHeight, Height);
        ContentWidth = MathF.Ceiling(widest + 2f * inset);
        composed = true;
    }

    /// <summary>Whether a row has a leading slot: its icon, or (menus) the check of a checkbox / radio item.</summary>
    private bool HasLead(UixMenuItem item)
        => item.Icon.HasValue || (!Listbox && item.Kind is UixMenuItemKind.Checkbox or UixMenuItemKind.Radio);

    /// <summary>The row under (x, y) render pixels for a panel drawn at <paramref name="rect"/> (unanimated), -1 for none.</summary>
    public int IndexAt(UixRect rect, int x, int y)
    {
        if (!composed || x < rect.X || x >= rect.Right || y < rect.Y || y >= rect.Bottom)
        {
            return -1;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        return UixMenuLayout.IndexAt(tops, heights, (y - rect.Y) / scale + scrollOffset);
    }

    /// <summary>The render-pixel rectangle of row <paramref name="index"/> for a panel at <paramref name="rect"/>.</summary>
    public UixRect RowRect(UixRect rect, int index, UixTheme theme, float unit)
    {
        float inset = UixMenuMetrics.Inset(theme) * unit;
        return new UixRect(rect.X + inset, rect.Y + (tops[index] - scrollOffset) * unit, rect.Width - 2f * inset, heights[index] * unit);
    }

    /// <summary>
    /// Draws the panel. <paramref name="rect"/> is the (possibly animation-scaled) box in render pixels and
    /// <paramref name="animScale"/> that animation scale (1 at rest); <paramref name="box"/> is the box
    /// visual (unscaled lengths). <paramref name="ringStrength"/> draws the inset focus ring on the active row.
    /// </summary>
    public void Render(UixRuntime runtime, UixRect rect, float animScale, UixVisual box, float opacity, float z, float deltaTime, float ringStrength = 0f)
    {
        if (!composed || opacity <= 0.001f)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        float unit = UixPixel.SafeScale(RuntimeEnv.GUIScale) * animScale;

        runtime.Shapes.Draw((box with { Opacity = box.Opacity * opacity }).ToShapeStyle(rect, theme, unit, animScale), z);

        bool scrolls = CanScroll;
        if (scrolls)
        {
            float b = UixMenuMetrics.Border * unit;
            UixScissor.Push(capi, new UixRect(rect.X + b, rect.Y + b, rect.Width - 2f * b, rect.Height - 2f * b));
        }
        try
        {
            RenderRows(runtime, rect, animScale, opacity, z, deltaTime, ringStrength, unit);
        }
        finally
        {
            if (scrolls)
            {
                UixScissor.Pop(capi);
            }
        }
        if (scrolls)
        {
            DrawScrollbar(runtime, rect, unit, animScale, opacity, z);
        }
    }

    private void DrawScrollbar(UixRuntime runtime, UixRect rect, float unit, float animScale, float opacity, float z)
    {
        UixTheme theme = runtime.Theme;
        float inset = UixMenuMetrics.Inset(theme);
        float track = Height - 2f * inset;
        float thumb = UixScrollLogic.ThumbLength(Height, FullHeight, track);
        float start = UixScrollLogic.ThumbStart(scrollOffset, FullHeight, Height, track, thumb);
        float w = UixMenuMetrics.ScrollbarWidth * unit;
        var r = new UixRect(rect.Right - (UixMenuMetrics.Border + UixMenuMetrics.ScrollbarInset) * unit - w, rect.Y + (inset + start) * unit, w, thumb * unit);
        // CL-10: the compact thumb resolves scrollbar.thumb at rest (style documents apply).
        runtime.Shapes.Draw(UixShapeStyle.Solid(r, UixScrollbarStyles.ThumbColor(theme, 0f), w * 0.5f, animScale) with { Opacity = opacity }, z);
    }

    private void RenderRows(UixRuntime runtime, UixRect rect, float animScale, float opacity, float z, float deltaTime, float ringStrength, float unit)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float padX = UixMenuMetrics.ItemPaddingX(theme) * unit;
        float gap = UixMenuMetrics.ItemGap(theme) * unit;
        float iconSlot = UixMenuMetrics.IconSize * unit;
        float inset = UixMenuMetrics.Inset(theme) * unit;
        UixStateStyles rowStyles = UixStyleRegistry.Resolve(UixSelectionStyles.MenuItemClass, theme);
        UixStateStyles dangerStyles = UixStyleRegistry.Resolve(UixSelectionStyles.MenuItemDangerClass, theme);
        float mutedDisabled = UixStyleRegistry.Resolve(UixFormStyles.LabelMutedClass, theme).Disabled.Opacity;
        for (int i = 0; i < items.Length; i++)
        {
            UixMenuItem item = items[i];
            float top = rect.Y + (tops[i] - scrollOffset) * unit;
            if (top > rect.Bottom || top + heights[i] * unit < rect.Y)
            {
                continue;
            }
            switch (item.Kind)
            {
                case UixMenuItemKind.Separator:
                {
                    float border = UixMenuMetrics.Border * unit;
                    var line = new UixRect(rect.X + border, top + UixMenuMetrics.SeparatorMargin(theme) * unit, rect.Width - 2f * border, UixPixel.Line(1f, unit));
                    runtime.Shapes.Draw(UixShapeStyle.Solid(line, c.Border, 0f, animScale) with { Opacity = opacity }, z);
                    continue;
                }
                case UixMenuItemKind.Header:
                    labels[i].RenderScaled(rect.X + inset + padX, top + UixMenuMetrics.HeaderPaddingTop(theme) * unit,
                        c.TextMuted.MultiplyAlpha(opacity), z, animScale);
                    continue;
            }

            highlight[i].AnimateTo(i == ActiveIndex && selectable[i] ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            highlight[i].Update(deltaTime);
            press[i].AnimateTo(i == PressedIndex && selectable[i] ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            press[i].Update(deltaTime);

            // ST-01: menu.item(.danger): the highlight wash (hover / keyboard) darkens 20 % in place while pressed; only the content
            // (lead, label, switch, check, shortcut) moves 1 px down, so the wash stays between its neighbours and the hit rows never move.
            UixStateStyles styles = item.Danger ? dangerStyles : rowStyles;
            var row = new UixRect(rect.X + inset, top, rect.Width - 2f * inset, heights[i] * unit);
            float rowOpacity = opacity * (item.Enabled ? 1f : styles.Disabled.Opacity);
            float hl = highlight[i].Value;
            float p = Math.Clamp(press[i].Value, 0f, 1f);
            UixVisual look = UixItemStates.Blend(styles, hl, p);
            if (hl > 0.001f || p > 0.001f)
            {
                runtime.Shapes.Draw(UixShapeStyle.Solid(row, look.FillFrom, look.Radius * unit, animScale) with { Opacity = rowOpacity }, z);
            }
            if (i == ActiveIndex && ringStrength > 0.001f)
            {
                float ringInset = UixFocusRing.ShrinkFor(UixFocusRing.InsideOutlineOffset);
                float d = ringInset * unit;
                var inner = new UixRect(row.X + d, row.Y + d, row.Width - 2f * d, row.Height - 2f * d);
                // The panel may be scale-animating (open .96 -> 1): the ring snaps only at rest (R7).
                runtime.Shapes.Draw(UixFocusRing.Build(inner, Math.Max(0f, theme.Radii.Sm - ringInset), c.FocusRing, unit,
                    ringStrength * opacity, animScale), z);
            }

            float cy = row.CenterY + UixPixel.RoundHalfUp(look.OffsetY * unit);
            float x = row.X + padX;
            UixColor textColor = look.TextColor.MultiplyAlpha(rowOpacity);
            if (HasLead(item))
            {
                bool isCheck = !Listbox && item.Kind is UixMenuItemKind.Checkbox or UixMenuItemKind.Radio;
                if (isCheck)
                {
                    if (checkedStates[i])
                    {
                        check.RenderCentered(x + iconSlot * 0.5f, cy, c.Primary.MultiplyAlpha(rowOpacity), z, animScale);
                    }
                }
                else if (item.Icon.HasValue && icons.TryGetValue(item.Icon.Value, out UixIconTexture? icon))
                {
                    icon.RenderCentered(x + iconSlot * 0.5f, cy,
                        UixSelectionStyles.ItemIcon(c, item.Danger).MultiplyAlpha(rowOpacity), z, animScale);
                }
                x += iconSlot + gap;
            }
            labels[i].RenderScaled(x, cy - labels[i].Height * animScale * 0.5f, textColor, z, animScale);

            float right = row.Right - padX;
            if (item.Kind == UixMenuItemKind.Switch && !Listbox)
            {
                switchProgress[i].AnimateTo(checkedStates[i] ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
                switchProgress[i].Update(deltaTime);
                float trackW = UixFormMetrics.SwitchWidth * unit;
                DrawSwitch(runtime, new UixRect(right - trackW, cy - UixFormMetrics.SwitchHeight * unit * 0.5f, trackW,
                    UixFormMetrics.SwitchHeight * unit), switchProgress[i].Value, rowOpacity, z, unit, animScale);
                right -= trackW + gap;
            }
            if (Listbox)
            {
                if (checkedStates[i])
                {
                    check.RenderCentered(right - iconSlot * 0.5f, cy, c.Primary.MultiplyAlpha(rowOpacity), z, animScale);
                }
                right -= iconSlot + gap;
            }
            if (!shortcuts[i].IsEmpty)
            {
                // CO-04 (STYLE-GUIDE 4.4): a disabled row's muted shortcut fades only to label.muted's Disabled opacity (.6).
                float shortcutOpacity = item.Enabled ? rowOpacity : opacity * mutedDisabled;
                shortcuts[i].RenderScaled(right - shortcuts[i].Width * animScale, cy - shortcuts[i].Height * animScale * 0.5f,
                    c.TextMuted.MultiplyAlpha(shortcutOpacity), z, animScale);
            }
        }
    }

    /// <summary>
    /// A switch item's track and thumb (the <see cref="UixSwitch"/> look: <see cref="UixFormStyles.Switch"/> off / on visuals
    /// blended by <paramref name="progress"/>, the thumb sliding by <see cref="UixToggleLayout.SwitchThumbX"/>).
    /// </summary>
    private static void DrawSwitch(UixRuntime runtime, UixRect track, float progress, float opacity, float z, float unit, float animScale)
    {
        UixTheme theme = runtime.Theme;
        float p = Math.Clamp(progress, 0f, 1f);
        UixVisual trackVisual = UixVisual.Lerp(UixFormStyles.Switch(theme, false).Normal, UixFormStyles.Switch(theme, true).Normal, p);
        runtime.Shapes.Draw((trackVisual with { Opacity = trackVisual.Opacity * opacity }).ToShapeStyle(track, theme, unit, animScale), z);
        float size = UixFormMetrics.SwitchThumbSize * unit;
        float x = track.X + UixToggleLayout.SwitchThumbX(p) * unit;
        float y = track.Y + UixFormMetrics.SwitchThumbInset * unit;
        UixColorTokens c = theme.Colors;
        UixVisual thumb = new UixVisual
        {
            Radius = UixFormMetrics.SwitchThumbSize * 0.5f,
            Elevation = 1f,
            Opacity = opacity,
        }.WithFill(UixColor.Lerp(UixFormStyles.SwitchThumb(c, false), UixFormStyles.SwitchThumb(c, true), p));
        runtime.Shapes.Draw(thumb.ToShapeStyle(new UixRect(x, y, size, size), theme, unit, animScale), z);
    }

    /// <summary>Jumps the row highlights (and switch thumbs) to their targets (e.g. when a popup opens).</summary>
    public void SnapHighlights()
    {
        for (int i = 0; i < highlight.Length; i++)
        {
            highlight[i].SnapTo(i == ActiveIndex && IsSelectable(i) ? 1f : 0f);
        }
        for (int i = 0; i < press.Length; i++)
        {
            press[i].SnapTo(i == PressedIndex && IsSelectable(i) ? 1f : 0f);
        }
        for (int i = 0; i < switchProgress.Length && i < checkedStates.Length; i++)
        {
            switchProgress[i].SnapTo(checkedStates[i] ? 1f : 0f);
        }
    }

    private void ReleaseTextures()
    {
        foreach (UixTextTexture t in labels)
        {
            t.Dispose();
        }
        foreach (UixTextTexture t in shortcuts)
        {
            t.Dispose();
        }
    }

    public void Dispose()
    {
        ReleaseTextures();
        check.Dispose();
        foreach (UixIconTexture icon in icons.Values)
        {
            icon.Dispose();
        }
        icons.Clear();
    }
}

/// <summary>
/// A chevron that "rotates" 180 degrees between two states (select trigger, accordion header): the
/// texture squashes vertically to zero and comes back as the opposite chevron, eased like the CSS
/// rotate transition (motion-normal, emphasized easing).
/// </summary>
public sealed class UixFlipIcon : IDisposable
{
    private readonly UixIconTexture off;
    private readonly UixIconTexture on;
    private readonly AnimatedValue<float> progress = AnimatedValue.Float(0f);

    public UixFlipIcon(ICoreClientAPI capi)
    {
        off = new UixIconTexture(capi);
        on = new UixIconTexture(capi);
    }

    public void Generate(UixIcon offIcon, UixIcon onIcon, float size)
    {
        off.Generate(offIcon, size);
        on.Generate(onIcon, size);
    }

    /// <summary>Jumps to a state without animating.</summary>
    public void Snap(bool flipped) => progress.SnapTo(flipped ? 1f : 0f);

    public void Render(float centerX, float centerY, bool flipped, UixColor color, float z, float deltaTime, UixMotion motion)
    {
        ArgumentNullException.ThrowIfNull(motion);
        progress.AnimateTo(flipped ? 1f : 0f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingEmphasized));
        progress.Update(deltaTime);
        float p = Math.Clamp(progress.Value, 0f, 1f);
        float squash = MathF.Abs(MathF.Cos(p * MathF.PI));
        (p < 0.5f ? off : on).RenderCentered(centerX, centerY, color, z, 1f, squash);
    }

    public void Dispose()
    {
        off.Dispose();
        on.Dispose();
    }
}
