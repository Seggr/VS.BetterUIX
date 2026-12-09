using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A selectable cell list (playground <c>.uix-list</c>, a listbox): rows with an optional avatar icon, a
/// title in the button face, a muted subtitle and a trailing meta text or badge, in a 45%-background well.
/// Single selection (click / Enter / Space selects the row) or multiple selection (toggles). Up / Down /
/// Home / End move the keyboard row (no wrapping, disabled rows skipped), shown with the inset focus ring.
/// Hovered rows get the raised wash, selected rows primary 16% with a 3px primary accent at the left
/// (both fade with motion-fast); disabled rows are drawn at 50%. Height 0 = the content height.
/// </summary>
public class UixList : UixElement
{
    private readonly UixListItem[] items;
    private readonly bool[] selected;
    private readonly bool[] selectable;
    private readonly UixTextTexture[] titles;
    private readonly UixTextTexture[] subtitles;
    private readonly UixTextTexture[] metas;
    private readonly UixInlineBadge[] badges;
    private readonly Dictionary<UixIcon, UixIconTexture> icons = new();
    private readonly AnimatedValue<float>[] hover;
    private readonly AnimatedValue<float>[] press;
    private readonly AnimatedValue<float>[] selectedness;
    private readonly UixTextTips textTips;
    private float[] tops = Array.Empty<float>();
    private float[] heights = Array.Empty<float>();
    private int focusIndex = -1;
    private int pressedRow = -1;
    private int releasedRow = -1;
    private bool pointerRelease;
    private bool composed;

    public UixList(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixListItem> items, bool multiple = false,
        IEnumerable<int>? selectedIndices = null, Action<int, bool>? onChanged = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.items = items.ToArray();
        Multiple = multiple;
        OnSelectionChanged = onChanged;
        selected = new bool[this.items.Length];
        selectable = this.items.Select(i => i.Enabled).ToArray();
        foreach (int i in selectedIndices ?? Array.Empty<int>())
        {
            if (i >= 0 && i < selected.Length && (multiple || !selected.Any(s => s)))
            {
                selected[i] = true;
            }
        }
        titles = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        subtitles = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        metas = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        badges = this.items.Select(_ => new UixInlineBadge(capi)).ToArray();
        hover = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        press = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        selectedness = this.items.Select((_, i) => AnimatedValue.Float(selected[i] ? 1f : 0f)).ToArray();
        textTips = new UixTextTips(capi);
    }

    /// <summary>Multiple selection: rows toggle independently.</summary>
    public bool Multiple { get; }

    /// <summary>Raised with (row, now selected) when the user selects or toggles a row.</summary>
    public Action<int, bool>? OnSelectionChanged { get; set; }

    /// <summary>Plays the vanilla toggle sound when the user selects a row.</summary>
    public bool PlaySound { get; set; } = true;

    public IReadOnlyList<UixListItem> Items => items;

    /// <summary>The selected rows in order.</summary>
    public IReadOnlyList<int> SelectedIndices => Enumerable.Range(0, selected.Length).Where(i => selected[i]).ToArray();

    /// <summary>The first selected row, -1 for none.</summary>
    public int SelectedIndex => Array.IndexOf(selected, true);

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public bool IsSelected(int index) => index >= 0 && index < selected.Length && selected[index];

    /// <summary>Sets a row's selection without raising <see cref="OnSelectionChanged"/> (single lists deselect the others).</summary>
    public void SetSelected(int index, bool value)
    {
        if (index < 0 || index >= selected.Length || selected[index] == value)
        {
            return;
        }
        if (value && !Multiple)
        {
            UixListLogic.Choose(selected, index, multiple: false);
        }
        else
        {
            selected[index] = value;
        }
    }

    /// <summary>Changes a row's trailing badge (e.g. "Enabled" / "Disabled" following the selection).</summary>
    public void SetBadge(int index, string text, UixBadgeVariant variant)
    {
        if (index < 0 || index >= items.Length)
        {
            return;
        }
        items[index] = items[index] with { Badge = text, BadgeVariant = variant };
        if (composed)
        {
            badges[index].Generate(text, variant, CurrentTheme);
        }
    }

    private static CairoFont TitleFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    private static CairoFont SmallFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);

    private static float LineHeight(CairoFont font) => UixTextTexture.Measure("Ag", font).Height / GuiScale;

    /// <summary>Unscaled height of one row: the padding plus the taller of the avatar and the text block.</summary>
    public static float RowHeight(UixTheme theme, bool hasAvatar, bool hasSubtitle)
    {
        ArgumentNullException.ThrowIfNull(theme);
        float text = LineHeight(TitleFont(theme)) + (hasSubtitle ? LineHeight(SmallFont(theme)) : 0f);
        float content = Math.Max(text, hasAvatar ? UixDataMetrics.AvatarSize : 0f);
        return MathF.Ceiling(2f * UixDataMetrics.ItemPaddingY(theme) + content);
    }

    /// <summary>Unscaled content height of a list of <paramref name="items"/>. Main thread (Cairo).</summary>
    public static float MeasureHeight(IReadOnlyList<UixListItem> items, UixTheme? theme = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        theme ??= CurrentTheme;
        float row = RowHeight(theme, items.Any(i => i.Icon.HasValue), items.Any(i => !string.IsNullOrEmpty(i.Subtitle)));
        return 2f * (UixDataMetrics.Border + UixDataMetrics.ListPadding(theme)) + items.Count * row;
    }

    private static float Inset(UixTheme theme) => UixDataMetrics.Border + UixDataMetrics.ListPadding(theme);

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = MeasureHeight(items);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        bool hasAvatar = items.Any(i => i.Icon.HasValue);
        bool hasSub = items.Any(i => !string.IsNullOrEmpty(i.Subtitle));
        float rowHeight = RowHeight(theme, hasAvatar, hasSub);
        heights = items.Select(_ => rowHeight).ToArray();
        tops = UixMenuLayout.Tops(heights, Inset(theme), 0f);

        CairoFont titleFont = TitleFont(theme);
        CairoFont smallFont = SmallFont(theme);
        float scale = GuiScale;
        float rowWidth = (float)Bounds.fixedWidth - 2f * Inset(theme);
        float padX = UixDataMetrics.ItemPaddingX(theme);
        float gap = UixDataMetrics.ItemGap(theme);
        foreach (UixIcon icon in items.Where(i => i.Icon.HasValue).Select(i => i.Icon!.Value).Distinct())
        {
            if (!icons.TryGetValue(icon, out UixIconTexture? texture))
            {
                texture = new UixIconTexture(api);
                icons[icon] = texture;
            }
            texture.Generate(icon, UixDataMetrics.AvatarIconSize);
        }
        for (int i = 0; i < items.Length; i++)
        {
            UixListItem item = items[i];
            float trailing = 0f;
            if (!string.IsNullOrEmpty(item.Badge))
            {
                badges[i].Generate(item.Badge, item.BadgeVariant, theme);
                trailing = badges[i].Width(theme, scale) / scale;
            }
            else if (!string.IsNullOrEmpty(item.Meta))
            {
                metas[i].Generate(item.Meta, smallFont);
                trailing = metas[i].Width / scale;
            }
            float textWidth = rowWidth - 2f * padX - (hasAvatar ? UixDataMetrics.AvatarSize + gap : 0f) - (trailing > 0f ? trailing + gap : 0f);
            titles[i].Generate(Fit(item.Title, titleFont, textWidth), titleFont);
            if (!string.IsNullOrEmpty(item.Subtitle))
            {
                subtitles[i].Generate(Fit(item.Subtitle, smallFont, textWidth), smallFont);
            }
        }
        composed = true;
    }

    /// <summary>A title / subtitle cut to its room with the ellipsis; the full text shows on hover (TY-06, see RenderElement).</summary>
    private static string Fit(string text, CairoFont font, float maxWidth)
        => UixTextFit.Truncate(text, maxWidth, s => UixTextTexture.Measure(s, font).Width / GuiScale);

    /// <summary>The row under (x, y) render pixels, -1 for none.</summary>
    private int RowAt(int x, int y)
    {
        if (!composed)
        {
            return -1;
        }
        UixTheme theme = CurrentTheme;
        UixRect rect = LayoutRect;
        float inset = Inset(theme) * GuiScale;
        if (x < rect.X + inset || x >= rect.Right - inset)
        {
            return -1;
        }
        return UixMenuLayout.IndexAt(tops, heights, (y - rect.Y) / GuiScale);
    }

    private UixRect RowRect(int index, UixTheme theme)
    {
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float inset = Inset(theme) * scale;
        return new UixRect(rect.X + inset, rect.Y + tops[index] * scale, rect.Width - 2f * inset, heights[index] * scale);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            int row = RowAt(args.X, args.Y);
            pressedRow = row >= 0 && selectable[row] ? row : -1;
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int row = RowAt(args.X, args.Y);
        releasedRow = pressedRow >= 0 && row == pressedRow ? row : -1;
        pressedRow = -1;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled)
        {
            int next = args.KeyCode switch
            {
                (int)GlKeys.Down => UixListLogic.Step(focusIndex, 1, selectable),
                (int)GlKeys.Up => UixListLogic.Step(focusIndex, -1, selectable),
                (int)GlKeys.Home => UixListNavigation.First(selectable),
                (int)GlKeys.End => UixListNavigation.Last(selectable),
                _ => int.MinValue,
            };
            if (next != int.MinValue)
            {
                args.Handled = true;
                if (next >= 0)
                {
                    focusIndex = next;
                }
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        bool pointer = Interaction.IsPressed;
        base.OnFocusGained();
        if (pointer && pressedRow >= 0)
        {
            focusIndex = pressedRow;
        }
        else if (focusIndex < 0 || !selectable[focusIndex])
        {
            int first = Array.FindIndex(selected, s => s);
            focusIndex = UixListNavigation.Initial(first, selectable);
        }
    }

    protected override void OnActivated()
    {
        int row = pointerRelease ? releasedRow : focusIndex;
        if (row < 0 || row >= items.Length || !selectable[row])
        {
            return;
        }
        focusIndex = row;
        if (UixListLogic.Choose(selected, row, Multiple))
        {
            if (PlaySound)
            {
                api.Gui.PlaySound("toggleswitch");
            }
            OnSelectionChanged?.Invoke(row, selected[row]);
        }
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        UixTheme theme = CurrentTheme;
        if (!composed || focusIndex < 0 || focusIndex >= items.Length)
        {
            return base.FocusRingShape(current);
        }
        // CSS outline-offset -2px: the ring sits just inside the row.
        UixRect row = RowRect(focusIndex, theme);
        float d = 2f * UixFocusRing.Offset * GuiScale;
        return (new UixRect(row.X + d, row.Y + d, row.Width - 2f * d, row.Height - 2f * d),
            Math.Max(0f, theme.Radii.Sm - 2f * UixFocusRing.Offset));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float scale = GuiScale;
        float opacity = visual.Opacity;

        DrawShape(runtime, UixDataStyles.Well(theme) with { Opacity = opacity });
        if (!composed)
        {
            return;
        }

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Clear();
        int hovered = Enabled && Interaction.IsHovered ? RowAt(mx, my) : -1;
        float padX = UixDataMetrics.ItemPaddingX(theme) * scale;
        float gap = UixDataMetrics.ItemGap(theme) * scale;
        float avatar = UixDataMetrics.AvatarSize * scale;
        bool hasAvatar = icons.Count > 0;
        float radius = theme.Radii.Sm * scale;
        UixVisual avatarVisual = UixDataStyles.Avatar(theme);
        UixStateStyles rowStyles = UixStyleRegistry.Resolve(UixDataStyles.ListRowClass, theme);
        // CO-04 (STYLE-GUIDE 4.4): disabled, the muted text (subtitle, meta) fades only to label.muted's Disabled opacity (.6), not
        // the row's / list's .5 (2.6:1); the title (text) keeps the row fade.
        float mutedDisabled = UixStyleRegistry.Resolve(UixFormStyles.LabelMutedClass, theme).Disabled.Opacity;
        float listMuted = Enabled ? opacity : UixFormStyles.DisabledMutedFade(opacity, ResolveStyles(theme).Disabled.Opacity, mutedDisabled);
        for (int i = 0; i < items.Length; i++)
        {
            UixListItem item = items[i];
            hover[i].AnimateTo(i == hovered && selectable[i] ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            hover[i].Update(deltaTime);
            press[i].AnimateTo(UixItemStates.PressTarget(i, pressedRow, hovered), motion.Seconds(UixDuration.Fast), standard);
            press[i].Update(deltaTime);
            selectedness[i].AnimateTo(selected[i] ? 1f : 0f, motion.Seconds(UixDuration.Fast), standard);
            selectedness[i].Update(deltaTime);

            // ST-01: list.row (hover wash, pressed = darker wash with the whole row 1 px down); the selected primary wash blends over
            // the rest look, the press over both.
            UixVisual look = UixItemStates.Blend(rowStyles, hover[i].Value, 0f);
            UixVisual pressedLook = rowStyles.Active;
            float h = hover[i].Value;
            float s = selectedness[i].Value;
            float p = Math.Clamp(press[i].Value, 0f, 1f);
            UixRect row = RowRect(i, theme).Offset(0f, UixPixel.RoundHalfUp(pressedLook.OffsetY * p * scale));
            float rowOpacity = opacity * (item.Enabled ? 1f : rowStyles.Disabled.Opacity);
            float mutedOpacity = item.Enabled ? listMuted : listMuted * mutedDisabled;
            if (h > 0.001f || s > 0.001f || p > 0.001f)
            {
                UixColor fill = UixColor.Lerp(UixColor.Lerp(look.FillFrom, UixDataStyles.ItemSelected(c), s), pressedLook.FillFrom, p);
                runtime.Shapes.Draw(UixShapeStyle.Solid(row, fill, look.Radius * scale) with { Opacity = rowOpacity }, ZDepth);
            }
            if (s > 0.001f)
            {
                float bar = UixPixel.Line(UixDataMetrics.SelectedBarWidth, scale);
                UixRect snappedRow = UixPixel.Snap(row);
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = new UixRect(snappedRow.X, snappedRow.Y, bar, snappedRow.Height),
                    Radii = new UixCornerRadii(Math.Min(radius, bar), 0f, 0f, Math.Min(radius, bar)),
                    FillFrom = c.Primary.MultiplyAlpha(s),
                    FillTo = c.Primary.MultiplyAlpha(s),
                    Opacity = rowOpacity,
                }, ZDepth);
            }

            float cy = row.CenterY;
            float x = row.X + padX;
            if (hasAvatar)
            {
                var box = new UixRect(x, UixPixel.RoundHalfUp(cy - avatar * 0.5f), avatar, avatar);
                runtime.Shapes.Draw(avatarVisual.ToShapeStyle(box, theme, scale) with { Opacity = rowOpacity }, ZDepth);
                if (item.Icon.HasValue && icons.TryGetValue(item.Icon.Value, out UixIconTexture? icon))
                {
                    icon.RenderCentered(box.CenterX, box.CenterY, avatarVisual.TextColor.MultiplyAlpha(rowOpacity), ZDepth);
                }
                x += avatar + gap;
            }

            float blockHeight = titles[i].Height + subtitles[i].Height;
            float top = cy - blockHeight * 0.5f;
            titles[i].Render(x, top, c.Text.MultiplyAlpha(rowOpacity), ZDepth);
            subtitles[i].Render(x, top + titles[i].Height, c.TextMuted.MultiplyAlpha(mutedOpacity), ZDepth);
            // TY-06: an ellipsized title / subtitle shows its full text on hover; the hit rect is the drawn text at the row's rest
            // position (the press offset never moves it).
            float restTop = top - (row.Y - RowRect(i, theme).Y);
            textTips.AddCut(titles[i], x, restTop, item.Title);
            textTips.AddCut(subtitles[i], x, restTop + titles[i].Height, item.Subtitle);

            float right = row.Right - padX;
            if (!badges[i].IsEmpty)
            {
                badges[i].Render(runtime, right - badges[i].Width(theme, scale), cy, rowOpacity, ZDepth);
            }
            else if (!metas[i].IsEmpty)
            {
                metas[i].Render(right - metas[i].Width, cy - metas[i].Height * 0.5f, c.TextMuted.MultiplyAlpha(mutedOpacity), ZDepth);
            }
        }
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in titles.Concat(subtitles).Concat(metas))
        {
            t.Dispose();
        }
        foreach (UixInlineBadge b in badges)
        {
            b.Dispose();
        }
        foreach (UixIconTexture icon in icons.Values)
        {
            icon.Dispose();
        }
        icons.Clear();
        textTips.Dispose();
    }
}
