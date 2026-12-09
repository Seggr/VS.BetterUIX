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

/// <summary>
/// Accordion (playground <c>.uix-accordion</c>): a bordered box of sections, each a header (title and a
/// chevron that flips) and a muted text body. Opening a section grows its region with motion-slow /
/// emphasized easing (the body is clipped while it grows, like the CSS grid-rows animation), pushing the
/// following sections down inside the box. Single mode closes the others when one opens;
/// <c>multiple</c> lets any number stay open. One tab stop: Up / Down move between headers (wrapping),
/// Enter / Space toggle. The box shrinks and grows inside its bounds: give it a fixed width; height 0
/// reserves the largest possible height (<see cref="UixAccordionLogic.MaxHeight"/>).
/// </summary>
public class UixAccordion : UixElement
{
    /// <summary>Default width when none is given.</summary>
    public const float DefaultWidth = 320f;

    private const float Border = 1f;
    private const float Separator = 1f;

    private readonly UixAccordionItem[] items;
    private readonly UixTextTexture[] titles;
    private readonly UixTextTexture[] bodies;
    private readonly UixFlipIcon[] chevrons;
    private readonly AnimatedValue<float>[] progress;
    private readonly AnimatedValue<float>[] hover;
    private readonly AnimatedValue<float>[] press;
    private bool[] expanded;
    private float[] headerHeights = Array.Empty<float>();
    private float[] contentHeights = Array.Empty<float>();
    private int focusIndex;
    private int pressed = -1;
    private int released = -1;
    private bool pointerRelease;
    private bool measured;

    public UixAccordion(
        ICoreClientAPI capi,
        ElementBounds bounds,
        IReadOnlyList<UixAccordionItem> items,
        bool multiple = false,
        IEnumerable<int>? expandedIndices = null,
        Action<int, bool>? onToggled = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.items = items.ToArray();
        Multiple = multiple;
        OnToggled = onToggled;
        expanded = new bool[this.items.Length];
        foreach (int i in expandedIndices ?? Array.Empty<int>())
        {
            if (i >= 0 && i < expanded.Length)
            {
                if (!multiple)
                {
                    Array.Clear(expanded);
                }
                expanded[i] = true;
            }
        }
        titles = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        bodies = this.items.Select(_ => new UixTextTexture(capi)).ToArray();
        chevrons = this.items.Select(_ => new UixFlipIcon(capi)).ToArray();
        progress = expanded.Select(e => AnimatedValue.Float(e ? 1f : 0f)).ToArray();
        hover = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        press = this.items.Select(_ => AnimatedValue.Float(0f)).ToArray();
        for (int i = 0; i < chevrons.Length; i++)
        {
            chevrons[i].Snap(expanded[i]);
        }
    }

    /// <summary>Whether several sections may be open at once.</summary>
    public bool Multiple { get; }

    /// <summary>Raised with (index, now expanded) when the user toggles a section.</summary>
    public Action<int, bool>? OnToggled { get; set; }

    public bool PlaySound { get; set; } = true;

    public IReadOnlyList<UixAccordionItem> Items => items;

    public IReadOnlyList<bool> Expanded => expanded;

    protected override bool IsClickable => true;

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Opens / closes section <paramref name="index"/> (single mode closes the others when opening).</summary>
    public void Toggle(int index, bool notify)
    {
        if (index < 0 || index >= items.Length)
        {
            return;
        }
        expanded = UixAccordionLogic.Toggle(expanded, index, Multiple);
        if (notify)
        {
            if (PlaySound)
            {
                api.Gui.PlaySound("menubutton_press");
            }
            OnToggled?.Invoke(index, expanded[index]);
        }
    }

    private static CairoFont TitleFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    private static CairoFont BodyFont(UixTheme theme)
        => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.BodyWeight);

    private int BodyWrapPx(UixTheme theme, double width)
        => Math.Max(1, (int)Math.Floor(GuiElement.scaled(width - 2 * Border - 2 * UixNavigationStyles.AccordionPaddingX(theme))));

    private void Measure(UixTheme theme, double width)
    {
        float scale = GuiScale;
        float padY = UixNavigationStyles.AccordionPaddingY(theme);
        float padX = UixNavigationStyles.AccordionPaddingX(theme);
        float titleLine = (float)(UixTextTexture.Measure("Ag", TitleFont(theme)).Height / scale);
        int wrap = BodyWrapPx(theme, width);
        CairoFont body = BodyFont(theme);
        headerHeights = new float[items.Length];
        contentHeights = new float[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            // Titles are single lines (the playground trigger does not wrap in practice).
            headerHeights[i] = MathF.Ceiling(2f * padY + titleLine);
            float bodyH = (float)(UixTextTexture.Measure(items[i].Body, body, wrap).Height / scale);
            contentHeights[i] = MathF.Ceiling(bodyH + padX);
        }
        measured = true;
    }

    public override void BeforeCalcBounds()
    {
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = DefaultWidth;
        }
        UixTheme theme = CurrentTheme;
        Measure(theme, Bounds.fixedWidth);
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = Math.Ceiling(UixAccordionLogic.MaxHeight(headerHeights, contentHeights, Separator, Border, Multiple));
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        double width = Bounds.OuterWidth / UixPixel.SafeScale(RuntimeEnv.GUIScale);
        if (!measured)
        {
            Measure(theme, width);
        }
        CairoFont titleFont = TitleFont(theme);
        CairoFont bodyFont = BodyFont(theme);
        int wrap = BodyWrapPx(theme, width);
        for (int i = 0; i < items.Length; i++)
        {
            titles[i].Generate(items[i].Title, titleFont);
            bodies[i].Generate(items[i].Body, bodyFont, wrap);
            chevrons[i].Generate(UixIcon.ChevronDown, UixIcon.ChevronUp, UixNavigationStyles.IconSize);
        }
    }

    private float[] Progress => progress.Select(p => p.Value).ToArray();

    /// <summary>Render-pixel rectangle of header <paramref name="i"/> for the given item tops (unscaled).</summary>
    private UixRect HeaderRect(int i, float[] tops)
    {
        float s = GuiScale;
        UixRect r = LayoutRect;
        return new UixRect(r.X + Border * s, r.Y + tops[i] * s, r.Width - 2f * Border * s, headerHeights[i] * s);
    }

    private int HeaderAt(int x, int y)
    {
        if (!measured)
        {
            return -1;
        }
        UixRect r = LayoutRect;
        if (x < r.X || x >= r.Right)
        {
            return -1;
        }
        float[] tops = UixAccordionLogic.ItemTops(headerHeights, contentHeights, Progress, Separator, Border);
        return UixAccordionLogic.HeaderAt(tops, headerHeights, (y - r.Y) / GuiScale);
    }

    public override bool IsPositionInside(int posX, int posY)
    {
        if (!base.IsPositionInside(posX, posY) || !measured)
        {
            return false;
        }
        // Only the box as currently drawn counts (it shrinks inside its reserved bounds).
        float height = UixAccordionLogic.TotalHeight(headerHeights, contentHeights, Progress, Separator, Border) * GuiScale;
        return posY < LayoutRect.Y + height;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            pressed = HeaderAt(args.X, args.Y);
            if (pressed >= 0)
            {
                focusIndex = pressed;
            }
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int at = HeaderAt(args.X, args.Y);
        released = pressed >= 0 && at == pressed ? at : -1;
        pressed = -1;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    protected override void OnActivated()
    {
        int index = pointerRelease ? released : focusIndex;
        if (index >= 0)
        {
            Toggle(index, notify: true);
        }
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled && items.Length > 0)
        {
            int dir = args.KeyCode switch
            {
                (int)GlKeys.Down => 1,
                (int)GlKeys.Up => -1,
                _ => 0,
            };
            if (dir != 0)
            {
                args.Handled = true;
                focusIndex = ((focusIndex + dir) % items.Length + items.Length) % items.Length;
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    protected override (UixRect Rect, float Radius) FocusRingShape(UixVisual current)
    {
        if (!measured || focusIndex < 0 || focusIndex >= items.Length)
        {
            return base.FocusRingShape(current);
        }
        // Inset ring (outline-offset -2px) around the focused header.
        float[] tops = UixAccordionLogic.ItemTops(headerHeights, contentHeights, Progress, Separator, Border);
        UixRect h = HeaderRect(focusIndex, tops);
        float d = UixFocusRing.ShrinkFor(UixFocusRing.InsideOutlineOffset) * GuiScale;
        return (new UixRect(h.X + d, h.Y + d, h.Width - 2f * d, h.Height - 2f * d), 0f);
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
        float opacity = visual.Opacity;
        UixRect r = LayoutRect;

        for (int i = 0; i < items.Length; i++)
        {
            progress[i].AnimateTo(expanded[i] ? 1f : 0f, motion.Seconds(UixDuration.Slow), emphasized);
            progress[i].Update(deltaTime);
        }
        float[] p = Progress;
        float[] tops = UixAccordionLogic.ItemTops(headerHeights, contentHeights, p, Separator, Border);
        float total = UixAccordionLogic.TotalHeight(headerHeights, contentHeights, p, Separator, Border) * s;
        var box = new UixRect(r.X, r.Y, r.Width, total);
        float radius = theme.Radii.Md;
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(box),
            Radii = UixCornerRadii.All(radius * s),
            FillFrom = UixColor.Transparent,
            FillTo = UixColor.Transparent,
            BorderColor = c.Border,
            BorderWidth = UixPixel.Line(Border, s),
            Opacity = opacity,
        }, ZDepth);

        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        int hovered = Enabled && IsPointerOver(mx, my) ? HeaderAt(mx, my) : -1;
        float padX = UixNavigationStyles.AccordionPaddingX(theme) * s;
        float inner = Math.Max(0f, radius - Border) * s;
        UixStateStyles headerStyles = UixStyleRegistry.Resolve(UixNavigationStyles.AccordionHeaderClass, theme);
        for (int i = 0; i < items.Length; i++)
        {
            UixRect header = HeaderRect(i, tops);
            if (i > 0)
            {
                float sep = UixPixel.Line(Separator, s);
                var line = new UixRect(header.X, UixPixel.RoundHalfUp(header.Y) - sep, header.Width, sep);
                runtime.Shapes.Draw(UixShapeStyle.Solid(line, c.Border, 0f) with { Opacity = opacity }, ZDepth);
            }

            hover[i].AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Normal), standard);
            hover[i].Update(deltaTime);
            // ST-01: accordion.header, hover wash then the pressed state (wash darkened, title and chevron 1 px down).
            press[i].AnimateTo(UixItemStates.PressTarget(i, pressed, hovered), motion.Seconds(UixDuration.Fast), standard);
            press[i].Update(deltaTime);
            UixVisual look = UixItemStates.Blend(headerStyles, hover[i].Value, press[i].Value);
            if (look.FillFrom.A > 0.001f || look.FillTo.A > 0.001f)
            {
                // The box clips its children (overflow hidden): round the wash where it meets the box corners; it stays in place.
                bool last = i == items.Length - 1 && p[i] < 0.01f;
                float top = i == 0 ? inner : 0f;
                float bottom = last ? inner : 0f;
                runtime.Shapes.Draw(new UixShapeStyle
                {
                    Rect = UixPixel.Snap(header),
                    Radii = new UixCornerRadii(top, top, bottom, bottom),
                    FillFrom = look.FillFrom,
                    FillTo = look.FillTo,
                    GradientAngleDegrees = look.GradientAngle,
                    Opacity = opacity * look.Opacity,
                }, ZDepth);
            }

            // CL-04: the element class's text colour (nav by default), so exported text overrides apply.
            float dy = look.OffsetPx(s);
            titles[i].Render(header.X + padX, header.CenterY - titles[i].Height * 0.5f + dy, visual.TextColor.MultiplyAlpha(opacity), ZDepth);
            chevrons[i].Render(header.Right - padX - UixNavigationStyles.IconSize * s * 0.5f, header.CenterY + dy, expanded[i],
                c.TextMuted.MultiplyAlpha(opacity), ZDepth, deltaTime, motion);

            float regionH = contentHeights[i] * Math.Clamp(p[i], 0f, 1f) * s;
            if (regionH >= 1f && !bodies[i].IsEmpty)
            {
                var region = new UixRect(header.X, header.Bottom, header.Width, regionH);
                UixScissor.Push(api, region);
                try
                {
                    bodies[i].Render(header.X + padX, header.Bottom, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
                }
                finally
                {
                    UixScissor.Pop(api);
                }
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture t in titles.Concat(bodies))
        {
            t.Dispose();
        }
        foreach (UixFlipIcon chevron in chevrons)
        {
            chevron.Dispose();
        }
    }
}
