using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Pagination (playground <c>.uix-pagination</c>): previous / next chevrons around the page buttons of
/// <see cref="UixPaginationLogic.PageItems"/> (ellipses for gaps), all ghost sm icon buttons; the current
/// page uses the outline look with a focus-ring border and a primary wash. Previous / next are disabled at
/// the ends. One tab stop (deviation: the playground has one per button): Left / Right / Home / End move
/// between the buttons, Enter / Space press the focused one. Height 0 = 28; width 0 = the widest layout.
/// </summary>
public class UixPagination : UixElement
{
    private const int PrevSlot = -1;
    private const int NextSlot = -2;

    private readonly Dictionary<int, UixTextTexture> numbers = new();
    private readonly UixTextTexture ellipsis;
    private readonly UixIconTexture prevIcon;
    private readonly UixIconTexture nextIcon;
    private AnimatedValue<UixVisual>?[] visuals = Array.Empty<AnimatedValue<UixVisual>?>();
    private int[] slots = Array.Empty<int>();
    private int pages;
    private int page;
    private int focusSlot;
    private int pressed = -1;
    private int released = -1;
    private bool pointerRelease;
    private bool composed;

    public UixPagination(ICoreClientAPI capi, ElementBounds bounds, int pages, int page = 1, Action<int>? onChanged = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        this.pages = Math.Max(1, pages);
        this.page = UixPaginationLogic.Clamp(page, this.pages);
        OnChanged = onChanged;
        ellipsis = new UixTextTexture(capi);
        prevIcon = new UixIconTexture(capi);
        nextIcon = new UixIconTexture(capi);
        RebuildSlots();
    }

    /// <summary>Raised with the new page (1-based) when the user changes it.</summary>
    public Action<int>? OnChanged { get; set; }

    public bool PlaySound { get; set; } = true;

    public int Pages => pages;

    /// <summary>The current page (1-based). Setting it does not raise <see cref="OnChanged"/>.</summary>
    public int Page
    {
        get => page;
        set => SetPage(value, notify: false);
    }

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public void SetPage(int value, bool notify)
    {
        int next = UixPaginationLogic.Clamp(value, pages);
        if (next == page)
        {
            return;
        }
        page = next;
        RebuildSlots();
        if (notify)
        {
            if (PlaySound)
            {
                api.Gui.PlaySound("menubutton_press");
            }
            OnChanged?.Invoke(page);
        }
    }

    /// <summary>Slots: <see cref="PrevSlot"/>, the page items (0 = ellipsis), <see cref="NextSlot"/>.</summary>
    private void RebuildSlots()
    {
        slots = new[] { PrevSlot }.Concat(UixPaginationLogic.PageItems(page, pages)).Append(NextSlot).ToArray();
        if (visuals.Length != slots.Length)
        {
            visuals = new AnimatedValue<UixVisual>?[slots.Length];
        }
        if (composed)
        {
            EnsureNumbers();
        }
    }

    private void EnsureNumbers()
    {
        UixTheme theme = CurrentTheme;
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight);
        foreach (int p in slots.Where(p => p > 0))
        {
            if (!numbers.ContainsKey(p))
            {
                var t = new UixTextTexture(api);
                t.Generate(p.ToString(CultureInfo.InvariantCulture), font);
                numbers[p] = t;
            }
        }
    }

    private bool SlotEnabled(int slot) => slots[slot] switch
    {
        PrevSlot => UixPaginationLogic.CanPrevious(page),
        NextSlot => UixPaginationLogic.CanNext(page, pages),
        UixPaginationLogic.Ellipsis => false,
        _ => true,
    };

    private bool[] Focusables => Enumerable.Range(0, slots.Length).Select(SlotEnabled).ToArray();

    private int CurrentSlot => Array.IndexOf(slots, page);

    private float SlotWidth(int slot, UixTheme theme)
        => slots[slot] == UixPaginationLogic.Ellipsis ? UixNavigationStyles.PageEllipsisWidth(theme) : UixNavigationStyles.PageButtonSize(theme);

    /// <summary>Widest possible layout (unscaled): every page when 7 or fewer, else 7 slots with two ellipses.</summary>
    private static float MaxWidth(int pages, UixTheme theme)
    {
        float button = UixNavigationStyles.PageButtonSize(theme);
        float gap = UixNavigationStyles.PageGap(theme);
        if (pages <= 7)
        {
            return (pages + 2) * button + (pages + 1) * gap;
        }
        return 7 * button + 2 * UixNavigationStyles.PageEllipsisWidth(theme) + 8 * gap;
    }

    public override void BeforeCalcBounds()
    {
        UixTheme theme = CurrentTheme;
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = UixNavigationStyles.PageButtonSize(theme);
        }
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = Math.Ceiling(MaxWidth(pages, theme));
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        ellipsis.Generate("…", UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight));
        prevIcon.Generate(UixIcon.ChevronLeft, UixNavigationStyles.IconSize);
        nextIcon.Generate(UixIcon.ChevronRight, UixNavigationStyles.IconSize);
        composed = true;
        EnsureNumbers();
    }

    private UixRect SlotRect(int slot, UixTheme theme)
    {
        float s = GuiScale;
        float gap = UixNavigationStyles.PageGap(theme);
        float x = 0f;
        for (int i = 0; i < slot; i++)
        {
            x += SlotWidth(i, theme) + gap;
        }
        UixRect r = LayoutRect;
        float size = UixNavigationStyles.PageButtonSize(theme);
        return new UixRect(r.X + x * s, r.Y + (r.Height / s - size) * 0.5f * s, SlotWidth(slot, theme) * s, size * s);
    }

    private int SlotAt(int x, int y)
    {
        UixTheme theme = CurrentTheme;
        for (int i = 0; i < slots.Length; i++)
        {
            UixRect r = SlotRect(i, theme);
            if (x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom)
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
            int slot = SlotAt(args.X, args.Y);
            pressed = slot >= 0 && SlotEnabled(slot) ? slot : -1;
            if (pressed >= 0)
            {
                focusSlot = pressed;
            }
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int at = SlotAt(args.X, args.Y);
        released = pressed >= 0 && at == pressed ? at : -1;
        pressed = -1;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    protected override void OnActivated()
    {
        int slot = pointerRelease ? released : focusSlot;
        if (slot < 0 || slot >= slots.Length || !SlotEnabled(slot))
        {
            return;
        }
        int kind = slots[slot];
        int target = kind switch
        {
            PrevSlot => page - 1,
            NextSlot => page + 1,
            _ => kind,
        };
        SetPage(target, notify: true);
        // Keep the focus on a still-enabled prev / next button, else move it to the current page.
        int keep = kind is PrevSlot ? 0 : kind is NextSlot ? slots.Length - 1 : -1;
        focusSlot = keep >= 0 && SlotEnabled(keep) ? keep : CurrentSlot;
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled)
        {
            bool[] focusables = Focusables;
            int next = args.KeyCode switch
            {
                (int)GlKeys.Right => UixListNavigation.Move(focusSlot, 1, focusables),
                (int)GlKeys.Left => UixListNavigation.Move(focusSlot, -1, focusables),
                (int)GlKeys.Home => UixListNavigation.First(focusables),
                (int)GlKeys.End => UixListNavigation.Last(focusables),
                _ => int.MinValue,
            };
            if (next != int.MinValue)
            {
                args.Handled = true;
                if (next >= 0)
                {
                    focusSlot = next;
                }
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        if (focusSlot < 0 || focusSlot >= slots.Length || !SlotEnabled(focusSlot))
        {
            focusSlot = CurrentSlot;
        }
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        UixTheme theme = CurrentTheme;
        if (focusSlot < 0 || focusSlot >= slots.Length)
        {
            return base.FocusRingShape(current);
        }
        return (SlotRect(focusSlot, theme), theme.Radii.Md);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (!composed)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        UixStateStyles ghost = UixButtonStyles.For(UixButtonVariant.Ghost, theme);
        UixStateStyles current = UixNavigationStyles.CurrentPage(theme);
        float s = GuiScale;
        float radius = theme.Radii.Md;
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        int hovered = Enabled && IsPointerOver(mx, my) ? SlotAt(mx, my) : -1;

        for (int i = 0; i < slots.Length; i++)
        {
            UixRect rect = SlotRect(i, theme);
            int kind = slots[i];
            if (kind == UixPaginationLogic.Ellipsis)
            {
                ellipsis.Render(rect.CenterX - ellipsis.Width * 0.5f, rect.CenterY - ellipsis.Height * 0.5f,
                    theme.Colors.TextMuted.MultiplyAlpha(visual.Opacity), ZDepth);
                continue;
            }
            UixStateStyles styles = kind == page ? current : ghost;
            bool enabled = Enabled && SlotEnabled(i);
            UixInteractionState state = !enabled ? UixInteractionState.Disabled
                : i == pressed && i == hovered ? UixInteractionState.Active
                : i == hovered ? UixInteractionState.Hover
                : UixInteractionState.Normal;
            UixVisual target = styles.Resolve(state) with { Radius = radius };
            AnimatedValue<UixVisual>? anim = visuals[i];
            if (anim is null)
            {
                anim = new AnimatedValue<UixVisual>(target, UixVisual.Lerp);
                visuals[i] = anim;
            }
            UixDuration duration = state == UixInteractionState.Active ? UixDuration.Fast : UixDuration.Normal;
            anim.AnimateTo(target, motion.Seconds(duration), standard);
            anim.Update(deltaTime);
            UixVisual v = anim.Value with { Opacity = anim.Value.Opacity * visual.Opacity };
            runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, s), ZDepth);

            UixRect content = v.Translate(rect, s);
            UixColor color = v.TextColor.MultiplyAlpha(v.Opacity);
            switch (kind)
            {
                case PrevSlot:
                    prevIcon.RenderCentered(content.CenterX, content.CenterY, color, ZDepth);
                    break;
                case NextSlot:
                    nextIcon.RenderCentered(content.CenterX, content.CenterY, color, ZDepth);
                    break;
                default:
                    if (numbers.TryGetValue(kind, out UixTextTexture? number))
                    {
                        number.Render(content.CenterX - number.Width * 0.5f, content.CenterY - number.Height * 0.5f, color, ZDepth);
                    }
                    break;
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in numbers.Values)
        {
            t.Dispose();
        }
        numbers.Clear();
        ellipsis.Dispose();
        prevIcon.Dispose();
        nextIcon.Dispose();
    }
}

/// <summary>
/// Stepper (playground <c>.uix-stepper</c>): numbered dots in equal columns joined by connectors, a label
/// and an optional muted sub-label under each. Steps before <see cref="Current"/> are complete (primary
/// dot with a tick), the current one has a primary ring and halo, later ones are muted. Connectors fill
/// with primary (motion-slow, emphasized) as steps are reached; dot colours fade with motion-normal.
/// Display only: drive it with <see cref="Next"/> / <see cref="Back"/> from buttons. <c>Current == Count</c>
/// means every step is complete. Height 0 = the content height.
/// </summary>
public class UixStepper : UixElement
{
    private readonly UixStepItem[] steps;
    private readonly UixTextTexture[] numberTexts;
    private readonly UixTextTexture[] labels;
    private readonly UixTextTexture[] subs;
    private readonly UixIconTexture tick;
    private readonly AnimatedValue<float>[] complete;
    private readonly AnimatedValue<float>[] currentness;
    private readonly AnimatedValue<float>[] connectors;
    private int current;

    public UixStepper(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixStepItem> steps, int current = 0)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(steps);
        this.steps = steps.ToArray();
        this.current = Math.Clamp(current, 0, this.steps.Length);
        numberTexts = this.steps.Select(_ => new UixTextTexture(capi)).ToArray();
        labels = this.steps.Select(_ => new UixTextTexture(capi)).ToArray();
        subs = this.steps.Select(_ => new UixTextTexture(capi)).ToArray();
        tick = new UixIconTexture(capi);
        complete = this.steps.Select((_, i) => AnimatedValue.Float(UixStepperLogic.State(i, this.current) == UixStepState.Complete ? 1f : 0f)).ToArray();
        currentness = this.steps.Select((_, i) => AnimatedValue.Float(i == this.current ? 1f : 0f)).ToArray();
        connectors = this.steps.Select((_, i) => AnimatedValue.Float(UixStepperLogic.ConnectorFill(i, this.current))).ToArray();
    }

    public int Count => steps.Length;

    /// <summary>The current step (0..Count; Count = all complete). Changes animate.</summary>
    public int Current
    {
        get => current;
        set => current = Math.Clamp(value, 0, steps.Length);
    }

    /// <summary>The label for a "Next" button in the current state (Next / Finish / Restart), localized (<see cref="UixStrings"/>).</summary>
    public string NextLabel
        => UixStrings.Text(UixStepperLogic.NextLabelKey(current, steps.Length), UixStepperLogic.NextLabel(current, steps.Length));

    public bool CanGoBack => UixStepperLogic.CanGoBack(current);

    /// <summary>Advances one step (restarting after the all-complete state); returns the new current step.</summary>
    public int Next()
    {
        current = UixStepperLogic.Next(current, steps.Length);
        return current;
    }

    public int Back()
    {
        current = UixStepperLogic.Back(current);
        return current;
    }

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    private static CairoFont StrongFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.ButtonWeight);

    private static CairoFont SubFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight);

    /// <summary>Unscaled content height: dot, gap, label line and (pulled up 6px) sub line.</summary>
    public static double MeasureHeight(bool withSubLabels, UixTheme? theme = null)
    {
        theme ??= CurrentTheme;
        double scale = GuiScale;
        double label = UixTextTexture.Measure("Ag", StrongFont(theme)).Height / scale;
        double sub = withSubLabels ? UixTextTexture.Measure("Ag", SubFont(theme)).Height / scale - UixNavigationStyles.StepSubPull : 0;
        return Math.Ceiling(UixNavigationStyles.StepDotSize + UixNavigationStyles.StepGap(theme) + label + Math.Max(0, sub));
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = MeasureHeight(steps.Any(s => !string.IsNullOrEmpty(s.Description)));
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        CairoFont strong = StrongFont(theme);
        CairoFont sub = SubFont(theme);
        for (int i = 0; i < steps.Length; i++)
        {
            numberTexts[i].Generate((i + 1).ToString(CultureInfo.InvariantCulture), strong);
            labels[i].Generate(steps[i].Label, strong);
            subs[i].Generate(steps[i].Description ?? "", sub);
        }
        tick.Generate(UixIcon.Check, UixNavigationStyles.IconSize, strokeWidth: 3.0);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        UixMotion motion = theme.Motion;
        Func<float, float> standard = UixEasing.Resolve(motion.EasingStandard);
        Func<float, float> emphasized = UixEasing.Resolve(motion.EasingEmphasized);
        float s = GuiScale;
        float opacity = visual.Opacity;
        UixRect r = LayoutRect;
        int n = steps.Length;
        float dot = UixNavigationStyles.StepDotSize * s;

        for (int i = 0; i < n; i++)
        {
            UixStepState state = UixStepperLogic.State(i, current);
            complete[i].AnimateTo(state == UixStepState.Complete ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            complete[i].Update(deltaTime);
            currentness[i].AnimateTo(state == UixStepState.Current ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            currentness[i].Update(deltaTime);
            connectors[i].AnimateTo(UixStepperLogic.ConnectorFill(i, current), motion.Seconds(UixDuration.Slow), emphasized);
            connectors[i].Update(deltaTime);
        }

        // Connectors first (under the dots): from the previous dot's edge zone to this one's.
        float lineH = UixPixel.Line(UixNavigationStyles.StepConnector, s);
        float lineY = UixPixel.Center(r.Y + dot * 0.5f, lineH);
        float connectorInset = UixNavigationStyles.StepConnectorInset * s;
        for (int i = 1; i < n; i++)
        {
            float from = r.X + UixStepperLogic.CenterX(i - 1, n, r.Width) + connectorInset;
            float to = r.X + UixStepperLogic.CenterX(i, n, r.Width) - connectorInset;
            if (to - from <= 1f)
            {
                continue;
            }
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(from, lineY, to - from, lineH), c.Border, lineH * 0.5f) with { Opacity = opacity }, ZDepth);
            float fill = connectors[i].Value;
            if (fill > 0.001f)
            {
                runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(from, lineY, (to - from) * fill, lineH), c.Primary, lineH * 0.5f) with { Opacity = opacity }, ZDepth);
            }
        }

        float labelY = r.Y + dot + UixNavigationStyles.StepGap(theme) * s;
        for (int i = 0; i < n; i++)
        {
            float cx = r.X + UixStepperLogic.CenterX(i, n, r.Width);
            float done = complete[i].Value;
            float now = currentness[i].Value;
            var dotRect = new UixRect(cx - dot * 0.5f, r.Y, dot, dot);
            if (now > 0.001f)
            {
                float halo = UixPixel.RoundHalfUp(UixNavigationStyles.StepHalo * s);
                runtime.Shapes.Draw(UixShapeStyle.Solid(dotRect.Inflate(halo), UixNavigationStyles.StepHaloColor(c).MultiplyAlpha(now), dot * 0.5f + halo)
                    with { Opacity = opacity }, ZDepth);
            }
            UixColor fill = UixColor.Lerp(c.Background, c.Primary, done);
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = UixPixel.Snap(dotRect),
                Radii = UixCornerRadii.All(dot * 0.5f),
                FillFrom = fill,
                FillTo = fill,
                BorderColor = UixColor.Lerp(c.Border, c.Primary, Math.Max(done, now)),
                BorderWidth = UixPixel.Line(UixNavigationStyles.StepDotBorder, s),
                Opacity = opacity,
            }, ZDepth);

            UixColor numberColor = UixColor.Lerp(c.TextMuted, c.Text, now).MultiplyAlpha(opacity * (1f - done));
            numberTexts[i].Render(cx - numberTexts[i].Width * 0.5f, dotRect.CenterY - numberTexts[i].Height * 0.5f, numberColor, ZDepth);
            tick.RenderCentered(cx, dotRect.CenterY, c.OnPrimary.MultiplyAlpha(opacity * done), ZDepth);

            float reached = Math.Max(done, now);
            labels[i].Render(cx - labels[i].Width * 0.5f, labelY, UixColor.Lerp(c.TextMuted, c.Text, reached).MultiplyAlpha(opacity), ZDepth);
            if (!subs[i].IsEmpty)
            {
                float subY = labelY + labels[i].Height - UixNavigationStyles.StepSubPull * s;
                subs[i].Render(cx - subs[i].Width * 0.5f, subY, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in numberTexts.Concat(labels).Concat(subs))
        {
            t.Dispose();
        }
        tick.Dispose();
    }
}
