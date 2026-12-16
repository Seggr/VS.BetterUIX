using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>How the arrow keys of a tab list act.</summary>
public enum UixTabActivation
{
    /// <summary>Arrow keys move and select at once (tabs, the playground default).</summary>
    Automatic,

    /// <summary>Arrow keys move the focus only; Enter / Space select (nav lists, where selecting is costly).</summary>
    Manual,
}

/// <summary>
/// A tab list (playground <c>.uix-tabs</c>) in three looks (<see cref="UixTabsVariant"/>): underline tabs
/// with a sliding primary indicator, pill tabs with a sliding raised thumb, and vertical tabs with a
/// filled selected tab and a sliding rail indicator. Tabs have an optional icon and count badge;
/// disabled tabs are faded and skipped. The indicator slides with motion-normal / emphasized easing.
/// One tab stop: Left / Right (Up / Down when vertical), Home / End move between enabled tabs (and select
/// them in <see cref="UixTabActivation.Automatic"/> mode); Enter / Space select. The control does not own
/// panels: show / hide panel elements in <see cref="OnChanged"/> (see <see cref="UixElement.Visible"/>).
/// A tab's <see cref="UixTabItem.GapBefore"/> starts a group (extra space before it along the list axis, vanilla
/// <c>GuiTab.PaddingTop</c>). Leave width / height at 0 for the content size (vertical: width 180).
/// </summary>
public class UixTabs : UixElement
{
    /// <summary>Default width of a vertical list (playground grid column 180px).</summary>
    public const float DefaultVerticalWidth = 180f;

    private readonly UixTabItem[] items;
    private readonly UixTextTexture[] labels;
    private readonly UixTextTexture[] counts;
    private readonly UixIconTexture?[] icons;
    private readonly AnimatedValue<float>[] hover;
    private readonly AnimatedValue<float>[] press;
    private readonly AnimatedValue<float>[] selectedness;
    private readonly AnimatedValue<float> indicatorPos = AnimatedValue.Float(0f);
    private readonly AnimatedValue<float> indicatorSize = AnimatedValue.Float(0f);
    private float[] sizes = Array.Empty<float>();
    private float[] offsets = Array.Empty<float>();
    private float[] countWidths = Array.Empty<float>();
    private bool[] truncated = Array.Empty<bool>();
    private float badgeSlot;
    private UixTooltipPresenter? labelTip;
    private int labelTipIndex = -1;
    private int selected;
    private int focusIndex;

    /// <summary>
    /// Whether the current focus came from the keyboard (Tab into the strip, or a navigation / activation key while focused). Only then the
    /// focus ring shows: a composer focuses its first focusable element on every compose, so a window rebuilt after a tab click (the
    /// character window) focused the strip and outlined the selected tab although nobody used the keyboard. The underline marks selection.
    /// </summary>
    private bool keyboardFocus;
    private int pressedTab = -1;
    private int releasedTab = -1;
    private bool pointerRelease;
    private bool indicatorPlaced;
    private bool measured;

    // Horizontal overflow (UixTabOverflow): the tabs' extent along the strip (unscaled, pill insets included), the scroll target and its
    // animated value (unscaled content units), and the two arrows' icons and item states (index 0 = back / left, 1 = forward / right).
    private float contentExtent;
    private float scrollTarget;
    private bool scrollPlaced;
    private readonly AnimatedValue<float> scroll = AnimatedValue.Float(0f);
    private readonly UixIconTexture backIcon;
    private readonly UixIconTexture forwardIcon;
    private readonly AnimatedValue<float>[] arrowHover = { AnimatedValue.Float(0f), AnimatedValue.Float(0f) };
    private readonly AnimatedValue<float>[] arrowPress = { AnimatedValue.Float(0f), AnimatedValue.Float(0f) };
    private readonly AnimatedValue<float>[] arrowEnabled = { AnimatedValue.Float(1f), AnimatedValue.Float(1f) };
    private int pressedArrow = -1;

    public UixTabs(
        ICoreClientAPI capi,
        ElementBounds bounds,
        IReadOnlyList<UixTabItem> items,
        int selectedIndex = 0,
        Action<int>? onChanged = null,
        UixTabsVariant variant = UixTabsVariant.Underline,
        UixTabActivation activation = UixTabActivation.Automatic)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.items = items.ToArray();
        Variant = variant;
        Activation = activation;
        OnChanged = onChanged;
        labels = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        counts = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        icons = this.items.Select(i => i.Icon.HasValue ? new UixIconTexture(capi) : null).ToArray();
        hover = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        press = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        selected = UixListNavigation.Initial(selectedIndex, Enabledness);
        focusIndex = selected;
        selectedness = this.items.Select((_, i) => AnimatedValue.Float(i == selected ? 1f : 0f)).ToArray();
        backIcon = new UixIconTexture(capi);
        forwardIcon = new UixIconTexture(capi);
    }

    public UixTabsVariant Variant { get; }

    /// <summary>
    /// Horizontal strips (underline, pill) whose tabs are wider than the bounds: how far the tabs are scrolled (unscaled, 0 = the first tab
    /// at the left edge). Tabs that do not fit scroll between a left and a right arrow (class <c>tabs.scroll</c>, <see cref="UixTabOverflow"/>);
    /// a click on an arrow scrolls by one tab, the wheel scrolls freely, a selected or keyboard-focused tab is scrolled into view. Setting
    /// it (e.g. to carry the offset over to a rebuilt strip) applies on the next frame, clamped, with the selected tab still brought into
    /// view; it does not animate. Always 0 when everything fits and for vertical lists.
    /// </summary>
    public float ScrollOffset
    {
        get => scrollTarget;
        set
        {
            scrollTarget = float.IsFinite(value) ? Math.Max(0f, value) : 0f;
            scrollPlaced = false;
        }
    }

    /// <summary>Whether the tabs overflow the strip (horizontal only): the overflow arrows are shown and the tabs scroll.</summary>
    public bool Overflows => OverflowLayout(CurrentTheme).Scrolls;

    public UixTabActivation Activation { get; }

    /// <summary>Vertical only: draw the right hairline and the sliding rail indicator (default true).</summary>
    public bool ShowRail { get; set; } = true;

    /// <summary>Plays the vanilla button sound when the user selects a tab.</summary>
    public bool PlaySound { get; set; } = true;

    /// <summary>
    /// Tab height override (unscaled; 0 or less = the theme's <see cref="UixNavigationStyles.TabHeight"/>), for compact tab
    /// strips such as the character window's. Set it before the composer is composed (it sizes the auto bounds).
    /// </summary>
    public float TabHeightOverride { get; set; }

    /// <summary>Raised with the new index when the user selects a tab.</summary>
    public Action<int>? OnChanged { get; set; }

    /// <summary>
    /// Raised with the newly focused tab when the arrow keys / Home / End move the keyboard focus between tabs (not on clicks), e.g.
    /// so a scroll view holding a long list can bring that tab into view.
    /// </summary>
    public Action<int>? OnFocusMoved { get; set; }

    public IReadOnlyList<UixTabItem> Items => items;

    /// <summary>The selected tab. Setting it does not raise <see cref="OnChanged"/> (the indicator still slides).</summary>
    public int SelectedIndex
    {
        get => selected;
        set => Select(value, notify: false);
    }

    protected override bool IsClickable => true;

    private bool Vertical => Variant == UixTabsVariant.Vertical;

    private bool[] Enabledness => items.Select(i => i.Selectable).ToArray();

    /// <summary>The group gap before each tab (<see cref="UixTabItem.GapBefore"/>).</summary>
    private float[] GapsBefore => items.Select(i => i.GapBefore).ToArray();

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>The tab height in use: <see cref="TabHeightOverride"/> when set, else the theme's.</summary>
    private float TabHeightFor(UixTheme theme)
        => TabHeightOverride > 0f && float.IsFinite(TabHeightOverride) ? TabHeightOverride : UixNavigationStyles.TabHeight(Variant, theme);

    /// <summary>Selects an enabled tab; disabled or out-of-range indices are ignored.</summary>
    public void Select(int index, bool notify)
    {
        if (index < 0 || index >= items.Length || !items[index].Selectable || index == selected)
        {
            return;
        }
        selected = index;
        focusIndex = index;
        RevealTab(index);
        if (notify)
        {
            if (PlaySound)
            {
                api.Gui.PlaySound("menubutton_press");
            }
            OnChanged?.Invoke(index);
        }
    }

    /// <summary>
    /// The overflow split of a horizontal strip in unscaled, element-relative units (<see cref="UixTabOverflow.Layout"/>): the tab row (the
    /// whole height for pill tabs, the tab height above the underline otherwise) against the tabs' extent. Vertical lists and an unmeasured
    /// strip never scroll here (vertical lists scroll in a <see cref="UixScrollView"/> with <see cref="UixNavOverflow"/>).
    /// </summary>
    private UixTabOverflowLayout OverflowLayout(UixTheme theme)
    {
        float s = GuiScale;
        var whole = new UixRect(0f, 0f, (float)(Bounds.OuterWidth / s), (float)(Bounds.OuterHeight / s));
        if (Vertical || !measured)
        {
            return new UixTabOverflowLayout(default, whole, default, false);
        }
        float rowHeight = Variant == UixTabsVariant.Pill ? whole.Height : TabHeightFor(theme);
        return UixTabOverflow.Layout(new UixRect(0f, 0f, whole.Width, rowHeight), contentExtent);
    }

    /// <summary>Scrolls a horizontal strip so tab <paramref name="index"/> is fully visible (no-op when everything fits or before the first frame).</summary>
    private void RevealTab(int index)
    {
        if (!scrollPlaced)
        {
            return; // the first frame places the strip (selected tab in view)
        }
        UixTabOverflowLayout overflow = OverflowLayout(CurrentTheme);
        if (overflow.Scrolls)
        {
            scrollTarget = UixTabOverflow.ScrollIntoView(scrollTarget, index, offsets, sizes, overflow.Viewport.Width, contentExtent);
        }
    }

    /// <summary>One arrow click: <paramref name="arrow"/> 0 scrolls back (left), 1 forward (right) by one tab, when that arrow is enabled.</summary>
    private void StepArrow(int arrow)
    {
        UixTabOverflowLayout overflow = OverflowLayout(CurrentTheme);
        if (!overflow.Scrolls || !ArrowCanStep(arrow, overflow))
        {
            return;
        }
        scrollTarget = UixTabOverflow.Step(scrollTarget, arrow == 0 ? -1 : 1, offsets, sizes, overflow.Viewport.Width, contentExtent);
        if (PlaySound)
        {
            api.Gui.PlaySound("menubutton_press");
        }
    }

    /// <summary>Whether arrow <paramref name="arrow"/> (0 back, 1 forward) can scroll from the current target.</summary>
    private bool ArrowCanStep(int arrow, UixTabOverflowLayout overflow)
        => arrow == 0 ? UixTabOverflow.CanScrollBack(scrollTarget) : UixTabOverflow.CanScrollForward(scrollTarget, overflow.Viewport.Width, contentExtent);

    private static CairoFont LabelFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    /// <summary>A heading item's font (<see cref="UixTabItem.Heading"/>): small, the heading weight.</summary>
    private static CairoFont HeadingFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.HeadingWeight);

    private static CairoFont CountFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight);

    /// <summary>Measures the tabs (unscaled) and lays them out along the list axis.</summary>
    private void Measure(UixTheme theme)
    {
        float scale = GuiScale;
        CairoFont labelFont = LabelFont(theme);
        CairoFont countFont = CountFont(theme);
        float padX = UixNavigationStyles.TabPaddingX(theme);
        float gap = UixNavigationStyles.TabContentGap(theme);
        sizes = new float[items.Length];
        countWidths = new float[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            UixTabItem item = items[i];
            if (item.Count.HasValue)
            {
                countWidths[i] = CountWidth(item.Count.Value, countFont);
            }
            if (Vertical)
            {
                sizes[i] = TabHeightFor(theme);
            }
            else
            {
                float labelW = (float)(UixTextTexture.Measure(item.Label, labelFont).Width / scale);
                sizes[i] = UixTabsLayout.TabWidth(padX, gap, item.Icon.HasValue ? UixNavigationStyles.IconSize : 0f, labelW, countWidths[i]);
            }
        }
        badgeSlot = UixNavItemLayout.BadgeSlotWidth(countWidths);
        float start = Variant == UixTabsVariant.Pill ? UixNavigationStyles.TrackInset : 0f;
        float tabGap = UixNavigationStyles.TabGap(Variant, theme);
        offsets = UixTabsLayout.Offsets(sizes, start, tabGap, GapsBefore);
        contentExtent = UixTabsLayout.Total(sizes, tabGap, GapsBefore) + 2f * start;
        measured = true;
    }

    /// <summary>Unscaled width of a count badge showing <paramref name="count"/>.</summary>
    private static float CountWidth(int count, CairoFont countFont)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        float textW = (float)(UixTextTexture.Measure(count.ToString(), countFont).Width / scale);
        return Math.Max(UixNavigationStyles.CountMinWidth, textW + 2f * UixNavigationStyles.CountPaddingX);
    }

    /// <summary>
    /// The width (unscaled) a vertical list of <paramref name="items"/> needs so no label is truncated (icon, label, the right-aligned
    /// count badge slot and, with <paramref name="showRail"/>, the rail padding and hairline). Callers size their nav column with it.
    /// </summary>
    public static float PreferredVerticalWidth(IReadOnlyList<UixTabItem> items, UixTheme theme, bool showRail = true)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(theme);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        CairoFont labelFont = LabelFont(theme);
        CairoFont countFont = CountFont(theme);
        var labelWidths = new float[items.Count];
        var badges = new float[items.Count];
        var hasBadge = new bool[items.Count];
        bool anyIcon = false;
        for (int i = 0; i < items.Count; i++)
        {
            labelWidths[i] = (float)(UixTextTexture.Measure(items[i].Label ?? "", labelFont).Width / scale);
            if (items[i].Count.HasValue)
            {
                badges[i] = CountWidth(items[i].Count!.Value, countFont);
                hasBadge[i] = true;
            }
            anyIcon |= items[i].Icon.HasValue;
        }
        float rail = showRail ? UixNavigationStyles.VerticalListPaddingRight(theme) + 1f : 0f;
        return UixNavItemLayout.ListWidthFor(labelWidths, hasBadge, UixNavigationStyles.TabPaddingX(theme), UixNavigationStyles.TabContentGap(theme),
            anyIcon ? UixNavigationStyles.IconSize : 0f, UixNavItemLayout.BadgeSlotWidth(badges), rail);
    }

    /// <summary>Unscaled slots (icon, label budget, badge slot) of vertical tab <paramref name="i"/>.</summary>
    private UixNavItemSlots VerticalSlots(int i, UixTheme theme)
        => UixNavItemLayout.Slots(VerticalTabWidth(theme), UixNavigationStyles.TabPaddingX(theme), UixNavigationStyles.TabContentGap(theme),
            items[i].Icon.HasValue ? UixNavigationStyles.IconSize : 0f, items[i].Count.HasValue ? badgeSlot : 0f);

    public override void BeforeCalcBounds()
    {
        UixTheme theme = CurrentTheme;
        Measure(theme);
        float gap = UixNavigationStyles.TabGap(Variant, theme);
        float total = UixTabsLayout.Total(sizes, gap, GapsBefore);
        float tabH = TabHeightFor(theme);
        switch (Variant)
        {
            case UixTabsVariant.Underline:
                SetAuto(total, tabH + 1f);
                break;
            case UixTabsVariant.Pill:
                SetAuto(total + 2f * UixNavigationStyles.TrackInset, tabH + 2f * UixNavigationStyles.TrackInset);
                break;
            default:
                SetAuto(DefaultVerticalWidth, total);
                break;
        }
    }

    private void SetAuto(float width, float height)
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = Math.Ceiling(width);
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = Math.Ceiling(height);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        if (!measured)
        {
            Measure(theme);
        }
        CairoFont labelFont = LabelFont(theme);
        CairoFont countFont = CountFont(theme);
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        truncated = new bool[items.Length];
        DropLabelTip();
        for (int i = 0; i < items.Length; i++)
        {
            string label = items[i].Label ?? "";
            if (Vertical)
            {
                // The label never draws past the list: it gets the room between the icon and the badge slot (ellipsis + tooltip).
                label = UixNavItemLayout.FitLabel(label, VerticalSlots(i, theme).LabelWidth,
                    t => (float)(UixTextTexture.Measure(t, labelFont).Width / scale), out truncated[i]);
            }
            labels[i].Generate(label, items[i].Heading && Vertical ? HeadingFont(theme) : labelFont);
            if (items[i].Count.HasValue)
            {
                counts[i].Generate(items[i].Count!.Value.ToString(), countFont);
            }
            if (items[i].Icon.HasValue)
            {
                icons[i]!.Generate(items[i].Icon!.Value, UixNavigationStyles.IconSize);
            }
        }
        if (!Vertical)
        {
            backIcon.Generate(UixIcon.ChevronLeft, UixTabOverflow.IconSize);
            forwardIcon.Generate(UixIcon.ChevronRight, UixTabOverflow.IconSize);
        }
    }

    /// <summary>Width of a vertical tab (unscaled): the list minus its right padding and rail.</summary>
    private float VerticalTabWidth(UixTheme theme)
    {
        float width = (float)(Bounds.OuterWidth / UixPixel.SafeScale(RuntimeEnv.GUIScale));
        return ShowRail ? width - UixNavigationStyles.VerticalListPaddingRight(theme) - 1f : width;
    }

    /// <summary>
    /// Render-pixel rectangle of tab <paramref name="i"/>; horizontal tabs are placed in the overflow viewport, shifted by the current
    /// (animated) scroll (both 0 when everything fits).
    /// </summary>
    private UixRect TabRect(int i, UixTheme theme) => TabRect(i, theme, OverflowLayout(theme));

    private UixRect TabRect(int i, UixTheme theme, UixTabOverflowLayout overflow)
    {
        float s = GuiScale;
        UixRect r = LayoutRect;
        float tabH = TabHeightFor(theme);
        float x = r.X + (overflow.Viewport.X + offsets[i] - (overflow.Scrolls ? scroll.Value : 0f)) * s;
        return Variant switch
        {
            UixTabsVariant.Vertical => new UixRect(r.X, r.Y + offsets[i] * s, VerticalTabWidth(theme) * s, sizes[i] * s),
            UixTabsVariant.Pill => new UixRect(x, r.Y + UixNavigationStyles.TrackInset * s, sizes[i] * s, tabH * s),
            _ => new UixRect(x, r.Y, sizes[i] * s, tabH * s),
        };
    }

    /// <summary>An unscaled, element-relative rect of the overflow layout in render pixels.</summary>
    private UixRect ToRender(UixRect unscaled)
    {
        float s = GuiScale;
        UixRect r = LayoutRect;
        return new UixRect(r.X + unscaled.X * s, r.Y + unscaled.Y * s, unscaled.Width * s, unscaled.Height * s);
    }

    /// <summary>The overflow arrow under (x, y) in render pixels: 0 back (left), 1 forward (right), -1 none (or no arrows).</summary>
    private int ArrowAt(int x, int y, UixTabOverflowLayout overflow)
    {
        if (!overflow.Scrolls)
        {
            return -1;
        }
        UixRect back = ToRender(overflow.Back);
        if (x >= back.X && x < back.Right && y >= back.Y && y < back.Bottom)
        {
            return 0;
        }
        UixRect forward = ToRender(overflow.Forward);
        return x >= forward.X && x < forward.Right && y >= forward.Y && y < forward.Bottom ? 1 : -1;
    }

    private int TabAt(int x, int y)
    {
        if (!measured)
        {
            return -1;
        }
        UixTheme theme = CurrentTheme;
        UixTabOverflowLayout overflow = OverflowLayout(theme);
        if (overflow.Scrolls)
        {
            // Tabs scrolled under the arrows (or out of the strip) are not hit: only the viewport between the arrows is.
            UixRect viewport = ToRender(overflow.Viewport);
            if (x < viewport.X || x >= viewport.Right)
            {
                return -1;
            }
        }
        for (int i = 0; i < items.Length; i++)
        {
            UixRect t = TabRect(i, theme, overflow);
            if (x >= t.X && x < t.Right && y >= t.Y && y < t.Bottom)
            {
                return i;
            }
        }
        return -1;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            UixTabOverflowLayout overflow = OverflowLayout(CurrentTheme);
            int arrow = ArrowAt(args.X, args.Y, overflow);
            // A press on an arrow never selects a tab; on an arrow at its end (disabled) it does nothing.
            pressedArrow = arrow >= 0 && Enabled && ArrowCanStep(arrow, overflow) ? arrow : -1;
            int tab = arrow >= 0 ? -1 : TabAt(args.X, args.Y);
            pressedTab = tab >= 0 && items[tab].Selectable ? tab : -1;
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        // An arrow steps on release over the arrow it was pressed on (like a tab switches on release over the pressed tab).
        int stepArrow = pressedArrow >= 0 && ArrowAt(args.X, args.Y, OverflowLayout(CurrentTheme)) == pressedArrow ? pressedArrow : -1;
        pressedArrow = -1;
        int tab = TabAt(args.X, args.Y);
        releasedTab = pressedTab >= 0 && tab == pressedTab ? tab : -1;
        pressedTab = -1;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
        if (stepArrow >= 0)
        {
            StepArrow(stepArrow);
        }
    }

    /// <summary>Overflowing horizontal strips: the wheel over the strip scrolls the tabs (<see cref="UixTabOverflow.Wheel"/>); otherwise not handled.</summary>
    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        UixTabOverflowLayout overflow = OverflowLayout(CurrentTheme);
        if (!overflow.Scrolls || !Enabled || !IsPointerOver(capi.Input.MouseX, capi.Input.MouseY))
        {
            base.OnMouseWheel(capi, args);
            return;
        }
        scrollTarget = UixTabOverflow.Wheel(scrollTarget, args.deltaPrecise, overflow.Viewport.Width, contentExtent);
        args.SetHandled(true);
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled)
        {
            if (IsFocusKey(args.KeyCode))
            {
                keyboardFocus = true;
            }
            bool[] enabled = Enabledness;
            int next = args.KeyCode switch
            {
                (int)GlKeys.Right when !Vertical => UixListNavigation.Move(focusIndex, 1, enabled),
                (int)GlKeys.Left when !Vertical => UixListNavigation.Move(focusIndex, -1, enabled),
                (int)GlKeys.Down when Vertical => UixListNavigation.Move(focusIndex, 1, enabled),
                (int)GlKeys.Up when Vertical => UixListNavigation.Move(focusIndex, -1, enabled),
                (int)GlKeys.Home => UixListNavigation.First(enabled),
                (int)GlKeys.End => UixListNavigation.Last(enabled),
                _ => int.MinValue,
            };
            if (next != int.MinValue)
            {
                args.Handled = true;
                if (next >= 0)
                {
                    focusIndex = next;
                    RevealTab(next);
                    OnFocusMoved?.Invoke(next);
                    if (Activation == UixTabActivation.Automatic)
                    {
                        Select(next, notify: true);
                    }
                }
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        focusIndex = selected;
        // Tab into the strip (the composer moves focus while the Tab key event is dispatched): keyboard focus. Programmatic focus (a
        // composer's Compose focusing its first element) and pointer focus: no ring until a key is used.
        keyboardFocus = UixSafeApi.IsKeyDown(api.Input, (int)GlKeys.Tab);
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        keyboardFocus = false;
    }

    /// <summary>Keys that make an existing focus a keyboard focus: the strip's navigation keys, Enter / Space activation and Tab.</summary>
    private static bool IsFocusKey(int keyCode) => keyCode is (int)GlKeys.Left or (int)GlKeys.Right or (int)GlKeys.Up or (int)GlKeys.Down
        or (int)GlKeys.Home or (int)GlKeys.End or (int)GlKeys.Enter or (int)GlKeys.KeypadEnter or (int)GlKeys.Space or (int)GlKeys.Tab;

    /// <summary>The keyboard-focus ring (focus-visible), only after keyboard use (<see cref="keyboardFocus"/>); never for the selection alone.</summary>
    protected override bool ShowFocusRing => base.ShowFocusRing && keyboardFocus;

    /// <summary>
    /// A focus that is not a keyboard focus draws no ring of ours and hides vanilla's focus overlay as well (otherwise vanilla's overlay would
    /// outline the strip after every compose instead).
    /// </summary>
    public override bool DrawsOwnFocusRing => base.DrawsOwnFocusRing || (Runtime is not null && hasFocus && !keyboardFocus);

    protected override void OnActivated()
    {
        int tab = pointerRelease ? releasedTab : focusIndex;
        if (tab >= 0 && tab < items.Length && items[tab].Selectable)
        {
            focusIndex = tab;
            Select(tab, notify: true);
        }
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        UixTheme theme = CurrentTheme;
        if (!measured || focusIndex < 0)
        {
            return base.FocusRingShape(current);
        }
        // CSS outline offsets: underline 2px (default), pill 0, vertical -2px (inset).
        float inset = Variant switch
        {
            UixTabsVariant.Pill => UixFocusRing.ShrinkFor(0f),
            UixTabsVariant.Vertical => UixFocusRing.ShrinkFor(UixFocusRing.InsideOutlineOffset),
            _ => UixFocusRing.ShrinkFor(UixFocusRing.Offset),
        };
        UixRect t = TabRect(focusIndex, theme);
        float d = inset * GuiScale;
        var rect = new UixRect(t.X + d, t.Y + d, t.Width - 2f * d, t.Height - 2f * d);
        return (rect, Math.Max(0f, UixNavigationStyles.TabRadius(Variant, theme) - inset));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (!measured)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        Func<float, float> emphasized = UixEasing.Resolve(motion.EasingEmphasized);
        float s = GuiScale;
        UixRect r = LayoutRect;
        float opacity = visual.Opacity;

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        int hovered = Enabled && IsPointerOver(mx, my) ? TabAt(mx, my) : -1;
        for (int i = 0; i < items.Length; i++)
        {
            hover[i].AnimateTo(i == hovered && items[i].Selectable ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            hover[i].Update(deltaTime);
            // ST-01: the pressed tab shows its class's Active state (motion fast, like UixElement's Active).
            press[i].AnimateTo(UixItemStates.PressTarget(i, pressedTab, hovered), motion.Seconds(UixDuration.Fast), standard);
            press[i].Update(deltaTime);
            selectedness[i].AnimateTo(i == selected ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            selectedness[i].Update(deltaTime);
        }
        if (selected >= 0)
        {
            if (!indicatorPlaced)
            {
                indicatorPos.SnapTo(offsets[selected]);
                indicatorSize.SnapTo(sizes[selected]);
                indicatorPlaced = true;
            }
            indicatorPos.AnimateTo(offsets[selected], motion.Seconds(UixDuration.Normal), emphasized);
            indicatorSize.AnimateTo(sizes[selected], motion.Seconds(UixDuration.Normal), emphasized);
            indicatorPos.Update(deltaTime);
            indicatorSize.Update(deltaTime);
        }
        UixTabOverflowLayout overflow = OverflowLayout(theme);
        UpdateScroll(overflow, motion, standard, deltaTime);
        // Horizontal tabs (and their indicator / thumb) sit in the overflow viewport, shifted by the scroll; both 0 when everything fits.
        float stripX = Vertical ? r.X : r.X + (overflow.Viewport.X - (overflow.Scrolls ? scroll.Value : 0f)) * s;
        float pos = indicatorPos.Value * s;
        float size = indicatorSize.Value * s;
        float bar = UixPixel.Line(UixNavigationStyles.IndicatorThickness, s);
        float hair = UixPixel.Line(1f, s);
        float bottom = UixPixel.RoundHalfUp(r.Bottom);
        float right = UixPixel.RoundHalfUp(r.Right);
        UixRect viewport = ToRender(overflow.Viewport);

        // Parts that stay put under the scrolling tabs: the underline's base line (whole width) and the pill track (the viewport).
        if (Variant == UixTabsVariant.Underline)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(r.X, bottom - hair, r.Width, hair), c.Border, 0f) with { Opacity = opacity }, ZDepth);
        }
        else if (Variant == UixTabsVariant.Pill)
        {
            UixRect track = overflow.Scrolls ? new UixRect(viewport.X, r.Y, viewport.Width, r.Height) : r;
            runtime.Shapes.Draw((UixNavigationStyles.ResolvedTrack(theme) with { Opacity = opacity }).ToShapeStyle(track, theme, s), ZDepth);
        }

        // Overflow: the tabs are clipped to the viewport between the arrows (pill: inside the track's border).
        bool clipped = overflow.Scrolls;
        if (clipped)
        {
            float inset = Variant == UixTabsVariant.Pill ? UixNavigationStyles.TrackBorder * s : 0f;
            UixScissor.Push(api, new UixRect(viewport.X + inset, r.Y, Math.Max(0f, viewport.Width - 2f * inset), r.Height));
        }
        try
        {
            switch (Variant)
            {
                case UixTabsVariant.Underline:
                    for (int i = 0; i < items.Length; i++)
                    {
                        // tabs.item (ST-01): hover / pressed wash with sm top corners; it stays on the base line (only the content moves).
                        UixVisual item = ItemVisual(i, theme);
                        if (item.FillFrom.A > 0.001f || item.FillTo.A > 0.001f)
                        {
                            float radius = item.Radius * s;
                            runtime.Shapes.Draw(new UixShapeStyle
                            {
                                Rect = UixPixel.Snap(TabRect(i, theme, overflow)),
                                Radii = new UixCornerRadii(radius, radius, 0f, 0f),
                                FillFrom = item.FillFrom,
                                FillTo = item.FillTo,
                                GradientAngleDegrees = item.GradientAngle,
                                Opacity = opacity * item.Opacity,
                            }, ZDepth);
                        }
                    }
                    if (selected >= 0)
                    {
                        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(stripX + pos, bottom - bar, size, bar), UixNavigationStyles.IndicatorColor(theme), bar) with { Opacity = opacity }, ZDepth);
                    }
                    break;
                case UixTabsVariant.Pill:
                    if (selected >= 0)
                    {
                        float tabH = TabHeightFor(theme) * s;
                        var thumb = new UixRect(stripX + pos, r.Y + UixNavigationStyles.TrackInset * s, size, tabH);
                        runtime.Shapes.Draw((UixNavigationStyles.ResolvedThumb(theme) with { Opacity = opacity }).ToShapeStyle(thumb, theme, s), ZDepth);
                    }
                    for (int i = 0; i < items.Length; i++)
                    {
                        // tabs.segment (ST-01): no fill at rest or on hover (the thumb marks the selection); the pressed wash over it.
                        UixVisual item = ItemVisual(i, theme);
                        if (item.FillFrom.A > 0.001f || item.FillTo.A > 0.001f || item.BorderWidth > 0f)
                        {
                            runtime.Shapes.Draw((item with { Opacity = opacity * item.Opacity }).ToShapeStyle(TabRect(i, theme, overflow), theme, s), ZDepth);
                        }
                    }
                    break;
                default:
                    if (ShowRail)
                    {
                        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(right - hair, r.Y, hair, r.Height), c.Border, 0f) with { Opacity = opacity }, ZDepth);
                    }
                    for (int i = 0; i < items.Length; i++)
                    {
                        if (items[i].Heading)
                        {
                            // nav.heading: text only, no wash.
                            continue;
                        }
                        // nav.item / nav.item.selected (UixNavigationStyles): hover and selection blend between the two classes.
                        UixVisual item = VerticalItemVisual(i, theme);
                        if (item.FillFrom.A > 0.001f || item.FillTo.A > 0.001f || item.BorderWidth > 0f)
                        {
                            runtime.Shapes.Draw((item with { Opacity = opacity * item.Opacity }).ToShapeStyle(TabRect(i, theme, overflow), theme, s), ZDepth);
                        }
                    }
                    if (ShowRail && selected >= 0)
                    {
                        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(right - bar, r.Y + pos, bar, size), UixNavigationStyles.IndicatorColor(theme), bar * 0.5f) with { Opacity = opacity }, ZDepth);
                    }
                    break;
            }

            // Overflow: only the tabs at least partly in the viewport (the clip hides the rest anyway).
            (int first, int last) = overflow.Scrolls
                ? UixTabOverflow.VisibleRange(scroll.Value, offsets, sizes, overflow.Viewport.Width)
                : (0, items.Length - 1);
            for (int i = Math.Max(0, first); i <= last && i < items.Length; i++)
            {
                RenderTabContent(i, TabRect(i, theme, overflow), runtime, opacity);
            }
        }
        finally
        {
            if (clipped)
            {
                UixScissor.Pop(api);
            }
        }
        if (overflow.Scrolls)
        {
            RenderArrows(overflow, runtime, opacity, mx, my, deltaTime);
        }
        if (Vertical)
        {
            RenderLabelTip(UixOverlays.IsPointerCovered ? -1 : hovered, runtime, deltaTime);
        }
    }

    /// <summary>
    /// Places (first frame, or after <see cref="ScrollOffset"/> was set: clamped, the selected tab brought into view, no animation) and
    /// animates the horizontal scroll toward its target (motion-normal, standard easing); the target is re-clamped every frame, so a strip
    /// that grew or a re-measure never leaves it past the end. Everything fits: 0.
    /// </summary>
    private void UpdateScroll(UixTabOverflowLayout overflow, UixMotion motion, Func<float, float> standard, float deltaTime)
    {
        if (!overflow.Scrolls)
        {
            scrollTarget = 0f;
            scroll.SnapTo(0f);
            scrollPlaced = true;
            return;
        }
        float viewportWidth = overflow.Viewport.Width;
        scrollTarget = UixTabOverflow.Clamp(scrollTarget, contentExtent, viewportWidth);
        if (!scrollPlaced)
        {
            if (selected >= 0)
            {
                scrollTarget = UixTabOverflow.ScrollIntoView(scrollTarget, selected, offsets, sizes, viewportWidth, contentExtent);
            }
            scroll.SnapTo(scrollTarget);
            scrollPlaced = true;
        }
        scroll.AnimateTo(scrollTarget, motion.Seconds(UixDuration.Normal), standard);
        scroll.Update(deltaTime);
    }

    /// <summary>
    /// The two overflow arrows (class <c>tabs.scroll</c>, <see cref="UixNavigationStyles.TabScrollArrowClass"/>): hover / press blended like
    /// the tabs (ST-01), faded toward the class's Disabled state at their end; the chevron in the text colour, moved by the press offset.
    /// </summary>
    private void RenderArrows(UixTabOverflowLayout overflow, UixRuntime runtime, float opacity, int mx, int my, float deltaTime)
    {
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float s = GuiScale;
        UixStateStyles styles = UixStyleRegistry.Resolve(UixNavigationStyles.TabScrollArrowClass, theme);
        int hoveredArrow = Enabled && IsPointerOver(mx, my) ? ArrowAt(mx, my, overflow) : -1;
        for (int a = 0; a < 2; a++)
        {
            bool can = Enabled && ArrowCanStep(a, overflow);
            arrowEnabled[a].AnimateTo(can ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            arrowEnabled[a].Update(deltaTime);
            arrowHover[a].AnimateTo(can && hoveredArrow == a ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            arrowHover[a].Update(deltaTime);
            arrowPress[a].AnimateTo(can ? UixItemStates.PressTarget(a, pressedArrow, hoveredArrow) : 0f, motion.Seconds(UixDuration.Fast), standard);
            arrowPress[a].Update(deltaTime);

            UixVisual look = UixVisual.Lerp(styles.Disabled, UixItemStates.Blend(styles, arrowHover[a].Value, arrowPress[a].Value),
                Math.Clamp(arrowEnabled[a].Value, 0f, 1f));
            UixRect rect = UixPixel.Snap(ToRender(a == 0 ? overflow.Back : overflow.Forward));
            float alpha = opacity * look.Opacity;
            if (look.FillFrom.A > 0.001f || look.FillTo.A > 0.001f || look.BorderWidth > 0f)
            {
                runtime.Shapes.Draw((look with { Opacity = alpha }).ToShapeStyle(rect, theme, s), ZDepth);
            }
            UixIconTexture icon = a == 0 ? backIcon : forwardIcon;
            icon.RenderCentered(rect.CenterX, rect.CenterY + look.OffsetPx(s), look.TextColor.MultiplyAlpha(alpha), ZDepth);
        }
    }

    /// <summary>
    /// A vertical item's look: <see cref="UixNavigationStyles.ItemClass"/> blended from rest to hover by the hover animation, then
    /// toward <see cref="UixNavigationStyles.ItemSelectedClass"/> by the selection animation.
    /// </summary>
    private UixVisual VerticalItemVisual(int i, UixTheme theme)
    {
        UixStateStyles item = UixStyleRegistry.Resolve(UixNavigationStyles.ItemClass, theme);
        UixStateStyles chosen = UixStyleRegistry.Resolve(UixNavigationStyles.ItemSelectedClass, theme);
        UixVisual rest = UixItemStates.Blend(item, hover[i].Value, press[i].Value);
        UixVisual selectedLook = UixItemStates.Blend(chosen, hover[i].Value, press[i].Value);
        return UixVisual.Lerp(rest, selectedLook, Math.Clamp(selectedness[i].Value, 0f, 1f));
    }

    /// <summary>The class of an underline (<c>tabs.item</c>) or pill (<c>tabs.segment</c>) tab; vertical tabs use <c>nav.item*</c>.</summary>
    private UixStateStyles ItemStyles(UixTheme theme)
        => UixStyleRegistry.Resolve(Variant == UixTabsVariant.Pill ? UixNavigationStyles.SegmentClass : UixNavigationStyles.TabItemClass, theme);

    /// <summary>
    /// A horizontal tab's look (ST-01): its class blended by hover and press; the text colour blends Normal to Hover by the larger of
    /// hover and selection (the selected tab reads like a hovered one), then toward Active by the press.
    /// </summary>
    private UixVisual ItemVisual(int i, UixTheme theme)
    {
        UixStateStyles styles = ItemStyles(theme);
        UixVisual v = UixItemStates.Blend(styles, hover[i].Value, press[i].Value);
        float emphasis = Math.Clamp(Math.Max(hover[i].Value, selectedness[i].Value), 0f, 1f);
        UixColor text = UixColor.Lerp(UixColor.Lerp(styles.Normal.TextColor, styles.Hover.TextColor, emphasis), styles.Active.TextColor,
            Math.Clamp(press[i].Value, 0f, 1f));
        return v with { TextColor = text };
    }

    private void RenderTabContent(int i, UixRect tab, UixRuntime runtime, float opacity)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float s = GuiScale;
        if (Vertical && items[i].Heading)
        {
            // nav.heading (UixNavigationStyles): the class's text colour, bottom-aligned in the slot so it reads as the title of what follows.
            UixVisual heading = UixStyleRegistry.Resolve(UixNavigationStyles.HeadingClass, theme).Resolve(
                Enabled ? UixInteractionState.Normal : UixInteractionState.Disabled);
            float headingOpacity = opacity * heading.Opacity;
            UixTextTexture text = labels[i];
            float bottomInset = UixNavigationStyles.HeadingBottomInset * s;
            text.Render(tab.X + UixNavigationStyles.TabPaddingX(theme) * s, tab.Bottom - bottomInset - text.Height,
                heading.TextColor.MultiplyAlpha(headingOpacity), ZDepth);
            return;
        }
        if (Vertical)
        {
            UixVisual look = VerticalItemVisual(i, theme);
            // Disabled items: the class's Disabled opacity (nav.item: .6 for its muted text, CO-04).
            float verticalOpacity = opacity * (items[i].Enabled
                ? 1f
                : UixStyleRegistry.Resolve(UixNavigationStyles.ItemClass, theme).Disabled.Opacity);
            RenderVerticalContent(i, tab.Offset(0f, look.OffsetPx(s)), runtime, look.TextColor.MultiplyAlpha(verticalOpacity), verticalOpacity);
            return;
        }
        UixVisual item = ItemVisual(i, theme);
        float itemOpacity = opacity * (items[i].Enabled ? 1f : ItemStyles(theme).Disabled.Opacity);
        tab = tab.Offset(0f, item.OffsetPx(s)); // pressed: the content moves 1 px down
        UixColor color = item.TextColor.MultiplyAlpha(itemOpacity);
        float gap = UixNavigationStyles.TabContentGap(theme) * s;
        float x = tab.X + UixNavigationStyles.TabPaddingX(theme) * s;
        float cy = tab.CenterY;
        UixIconTexture? icon = icons[i];
        if (icon is not null)
        {
            icon.RenderCentered(x + UixNavigationStyles.IconSize * s * 0.5f, cy, color, ZDepth);
            x += UixNavigationStyles.IconSize * s + gap;
        }
        UixTextTexture label = labels[i];
        label.Render(x, cy - label.Height * 0.5f, color, ZDepth);
        x += label.Width + gap;
        if (items[i].Count.HasValue)
        {
            float w = countWidths[i] * s;
            float h = UixNavigationStyles.CountHeight * s;
            var badge = new UixRect(x, cy - h * 0.5f, w, h);
            runtime.Shapes.Draw(UixShapeStyle.Solid(badge, c.SurfaceRaised, h * 0.5f) with { Opacity = itemOpacity }, ZDepth);
            UixTextTexture count = counts[i];
            count.Render(badge.CenterX - count.Width * 0.5f, cy - count.Height * 0.5f, c.TextMuted.MultiplyAlpha(itemOpacity), ZDepth);
        }
    }

    /// <summary>A vertical tab's content in its slots: icon, label (fitted at compose), the badge right-aligned in the badge slot.</summary>
    private void RenderVerticalContent(int i, UixRect tab, UixRuntime runtime, UixColor color, float itemOpacity)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float s = GuiScale;
        float cy = tab.CenterY;
        UixNavItemSlots slots = VerticalSlots(i, theme);
        UixIconTexture? icon = icons[i];
        if (icon is not null)
        {
            icon.RenderCentered(tab.X + (slots.IconX + UixNavigationStyles.IconSize * 0.5f) * s, cy, color, ZDepth);
        }
        UixTextTexture label = labels[i];
        label.Render(tab.X + slots.LabelX * s, cy - label.Height * 0.5f, color, ZDepth);
        if (items[i].Count.HasValue)
        {
            float w = countWidths[i] * s;
            float h = UixNavigationStyles.CountHeight * s;
            var badge = new UixRect(tab.X + UixNavItemLayout.BadgeX(slots, countWidths[i]) * s, cy - h * 0.5f, w, h);
            runtime.Shapes.Draw(UixShapeStyle.Solid(badge, c.SurfaceRaised, h * 0.5f) with { Opacity = itemOpacity }, ZDepth);
            UixTextTexture count = counts[i];
            count.Render(badge.CenterX - count.Width * 0.5f, cy - count.Height * 0.5f, c.TextMuted.MultiplyAlpha(itemOpacity), ZDepth);
        }
    }

    /// <summary>The full label of a hovered, truncated vertical tab in a tooltip (same look and delay as every BetterUIX tooltip).</summary>
    private void RenderLabelTip(int hovered, UixRuntime runtime, float deltaTime)
    {
        int index = hovered >= 0 && hovered < truncated.Length && truncated[hovered] ? hovered : -1;
        if (index != labelTipIndex && index >= 0)
        {
            DropLabelTip();
            labelTip = new UixTooltipPresenter(api, items[index].Label, null, UixTooltipSide.Top);
            labelTipIndex = index;
        }
        if (labelTip is not null && labelTipIndex >= 0)
        {
            // Not hovered any more: the presenter's timer hides it (and resets) itself.
            labelTip.Render(runtime, TabRect(labelTipIndex, runtime.Theme), index == labelTipIndex, false, UixSafeApi.IsLeftMouseDown(api), deltaTime);
        }
    }

    private void DropLabelTip()
    {
        labelTip?.Dispose();
        labelTip = null;
        labelTipIndex = -1;
    }

    public override void Dispose()
    {
        base.Dispose();
        DropLabelTip();
        foreach (UixTextTexture t in labels.Concat(counts))
        {
            t.Dispose();
        }
        foreach (UixIconTexture? icon in icons)
        {
            icon?.Dispose();
        }
        backIcon.Dispose();
        forwardIcon.Dispose();
    }
}

/// <summary>
/// A vertical navigation list (sidebars): the vertical tabs look with icons, manual activation (Up / Down
/// move the focus, Enter / Space or a click select) and an optional rail (<see cref="UixTabs.ShowRail"/>). Items never draw past the
/// list: the count badges sit right-aligned in one slot and a label wider than its room is ellipsized (full text in a tooltip),
/// see <see cref="UixNavItemLayout"/>; size the list with <see cref="UixTabs.PreferredVerticalWidth"/> to avoid truncation.
/// </summary>
public class UixNavList : UixTabs
{
    public UixNavList(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixTabItem> items, int selectedIndex = 0, Action<int>? onChanged = null)
        : base(capi, bounds, items, selectedIndex, onChanged, UixTabsVariant.Vertical, UixTabActivation.Manual)
    {
    }
}

/// <summary>
/// Segmented control (playground <c>.uix-segmented</c>): equal-width segments in a recessed track with a
/// raised thumb that slides to the selected segment (motion-normal, emphasized easing). One tab stop; any
/// arrow key moves and selects (wrapping). Height 0 = 36 (28px segments in a 3px-padded track); width 0
/// = every segment as wide as the widest label.
/// </summary>
public class UixSegmented : UixElement
{
    private readonly string[] items;
    private readonly UixTextTexture[] labels;
    private readonly AnimatedValue<float>[] hover;
    private readonly AnimatedValue<float>[] press;
    private readonly AnimatedValue<float>[] checkedness;
    private readonly AnimatedValue<float> thumb;
    private int selected;
    private int pressed = -1;
    private int released = -1;
    private bool pointerRelease;

    public UixSegmented(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<string> items, int selectedIndex = 0, Action<int>? onChanged = null, bool enabled = true)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.items = items.ToArray();
        selected = Math.Clamp(selectedIndex, 0, Math.Max(0, this.items.Length - 1));
        OnChanged = onChanged;
        labels = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        hover = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        press = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        checkedness = this.items.Select((_, i) => AnimatedValue.Float(i == selected ? 1f : 0f)).ToArray();
        thumb = AnimatedValue.Float(selected);
        Enabled = enabled;
    }

    /// <summary>Raised with the new index when the user selects a segment.</summary>
    public Action<int>? OnChanged { get; set; }

    public bool PlaySound { get; set; } = true;

    public IReadOnlyList<string> Items => items;

    /// <summary>The selected segment. Setting it does not raise <see cref="OnChanged"/>.</summary>
    public int SelectedIndex
    {
        get => selected;
        set => Select(value, notify: false);
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public void Select(int index, bool notify)
    {
        if (index < 0 || index >= items.Length || index == selected)
        {
            return;
        }
        selected = index;
        if (notify)
        {
            if (PlaySound)
            {
                api.Gui.PlaySound("toggleswitch");
            }
            OnChanged?.Invoke(index);
        }
    }

    private static CairoFont Font(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight);

    public override void BeforeCalcBounds()
    {
        UixTheme theme = CurrentTheme;
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixNavigationStyles.SegmentHeight(theme) + 2f * UixNavigationStyles.TrackInset;
        }
        if (Bounds.fixedWidth <= 0)
        {
            CairoFont font = Font(theme);
            float widest = items.Length == 0 ? 0f : items.Max(l => (float)(UixTextTexture.Measure(l, font).Width / UixPixel.SafeScale(RuntimeEnv.GUIScale)));
            Bounds.fixedWidth = UixSegmentedLayout.AutoWidth(widest, UixNavigationStyles.SegmentPaddingX(theme), items.Length, UixNavigationStyles.TrackInset);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        CairoFont font = Font(CurrentTheme);
        for (int i = 0; i < items.Length; i++)
        {
            labels[i].Generate(items[i], font);
        }
    }

    /// <summary>Segment width in render pixels.</summary>
    private float SegmentWidth()
    {
        float inset = UixNavigationStyles.TrackInset * GuiScale;
        return UixSegmentedLayout.SegmentWidth((float)Bounds.OuterWidth - 2f * inset, items.Length);
    }

    private UixRect SegmentRect(float position, UixTheme theme)
    {
        float s = GuiScale;
        float inset = UixNavigationStyles.TrackInset * s;
        UixRect r = LayoutRect;
        float w = SegmentWidth();
        return new UixRect(r.X + UixSegmentedLayout.ThumbX(position, w, inset), r.Y + inset, w, UixNavigationStyles.SegmentHeight(theme) * s);
    }

    private int SegmentAt(int x, int y)
    {
        UixRect r = LayoutRect;
        if (y < r.Y || y >= r.Bottom)
        {
            return -1;
        }
        return UixSegmentedLayout.IndexAt(x - r.X, UixNavigationStyles.TrackInset * GuiScale, SegmentWidth(), items.Length);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            pressed = SegmentAt(args.X, args.Y);
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int at = SegmentAt(args.X, args.Y);
        released = pressed >= 0 && at == pressed ? at : -1;
        pressed = -1;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    protected override void OnActivated()
    {
        if (pointerRelease && released >= 0)
        {
            Select(released, notify: true);
        }
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled && items.Length > 0)
        {
            int dir = args.KeyCode switch
            {
                (int)GlKeys.Right or (int)GlKeys.Down => 1,
                (int)GlKeys.Left or (int)GlKeys.Up => -1,
                _ => 0,
            };
            if (dir != 0)
            {
                args.Handled = true;
                Select(((selected + dir) % items.Length + items.Length) % items.Length, notify: true);
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        // Outline offset 0 around the selected segment.
        UixTheme theme = CurrentTheme;
        UixRect seg = SegmentRect(selected, theme);
        float inset = UixFocusRing.ShrinkFor(0f);
        float d = inset * GuiScale;
        return (new UixRect(seg.X + d, seg.Y + d, seg.Width - 2f * d, seg.Height - 2f * d), Math.Max(0f, theme.Radii.Md - inset));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        float s = GuiScale;
        float opacity = visual.Opacity;
        UixRect r = LayoutRect;

        runtime.Shapes.Draw((UixNavigationStyles.ResolvedTrack(theme) with { Opacity = opacity }).ToShapeStyle(r, theme, s), ZDepth);
        thumb.AnimateTo(selected, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingEmphasized));
        thumb.Update(deltaTime);
        if (items.Length > 0)
        {
            runtime.Shapes.Draw((UixNavigationStyles.ResolvedThumb(theme) with { Opacity = opacity }).ToShapeStyle(SegmentRect(thumb.Value, theme), theme, s), ZDepth);
        }

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        int hovered = Enabled && IsPointerOver(mx, my) ? SegmentAt(mx, my) : -1;
        // tabs.segment (ST-01): text Normal -> Hover by the larger of hover and selection, the pressed wash and 1 px press offset.
        UixStateStyles styles = UixStyleRegistry.Resolve(UixNavigationStyles.SegmentClass, theme);
        // CO-04 (STYLE-GUIDE 4.4): disabled, the track and thumb fade with the element (nav, .5) but the labels (muted text) only to
        // tabs.segment's Disabled opacity (.6), rescaled from the element's fade so they animate with it.
        float labelOpacity = Enabled
            ? opacity
            : UixFormStyles.DisabledMutedFade(opacity, ResolveStyles(theme).Disabled.Opacity, styles.Disabled.Opacity);
        for (int i = 0; i < items.Length; i++)
        {
            hover[i].AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            hover[i].Update(deltaTime);
            press[i].AnimateTo(UixItemStates.PressTarget(i, pressed, hovered), motion.Seconds(UixDuration.Fast), standard);
            press[i].Update(deltaTime);
            checkedness[i].AnimateTo(i == selected ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            checkedness[i].Update(deltaTime);
            UixRect seg = SegmentRect(i, theme);
            float p = Math.Clamp(press[i].Value, 0f, 1f);
            UixVisual look = UixItemStates.Blend(styles, hover[i].Value, p);
            if (look.FillFrom.A > 0.001f || look.FillTo.A > 0.001f || look.BorderWidth > 0f)
            {
                runtime.Shapes.Draw((look with { Opacity = opacity * look.Opacity }).ToShapeStyle(seg, theme, s), ZDepth);
            }
            float emphasis = Math.Clamp(Math.Max(hover[i].Value, checkedness[i].Value), 0f, 1f);
            UixColor color = UixColor.Lerp(UixColor.Lerp(styles.Normal.TextColor, styles.Hover.TextColor, emphasis), styles.Active.TextColor, p)
                .MultiplyAlpha(labelOpacity);
            float dy = look.OffsetPx(s);
            labels[i].Render(seg.CenterX - labels[i].Width * 0.5f, seg.CenterY - labels[i].Height * 0.5f + dy, color, ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in labels)
        {
            t.Dispose();
        }
    }
}
