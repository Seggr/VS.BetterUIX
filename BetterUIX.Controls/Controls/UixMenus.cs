using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// A button that opens a dropdown menu (playground <c>data-uix="menu"</c>): any button variant / size,
/// a label with a trailing icon (usually <see cref="UixIcon.ChevronDown"/>), or an icon alone (square,
/// e.g. <see cref="UixIcon.More"/> with <see cref="UixPopupPlacement.BottomEnd"/>). Click, Enter, Space
/// or Down open the menu on its first item. Commands and radio items close the menu, checkbox items toggle
/// in place; every activation raises <see cref="OnItemActivated"/>. Width 0 = content-driven.
/// </summary>
public class UixMenuButton : UixPopupElement
{
    private readonly UixTextTexture label;
    private readonly UixIconTexture icon;
    private readonly string text;
    private readonly UixIcon? iconKind;
    private readonly UixButtonSize size;

    public UixMenuButton(
        ICoreClientAPI capi,
        string text,
        UixIcon? icon,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds bounds,
        UixButtonVariant variant = UixButtonVariant.Outline,
        UixButtonSize size = UixButtonSize.Md,
        UixPopupPlacement placement = UixPopupPlacement.BottomStart,
        bool enabled = true)
        : base(capi, bounds, UixButtonStyles.ClassName(variant), listbox: false)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.text = text ?? "";
        iconKind = icon;
        this.size = size;
        OnItemActivated = onItemActivated;
        label = new UixTextTexture(capi);
        this.icon = new UixIconTexture(capi);
        Placement = placement;
        Panel.SetItems(items);
        Enabled = enabled;
    }

    /// <summary>Raised for every activated item (with its checked state for checkbox / radio items).</summary>
    public Action<UixMenuActivation>? OnItemActivated { get; set; }

    /// <summary>Current checked state of item <paramref name="index"/> (checkbox / radio items).</summary>
    public bool IsItemChecked(int index) => Panel.IsChecked(index);

    private CairoFont Font(UixTheme theme)
        => UixFonts.Create(theme.Typography, UixButtonStyles.Metrics(size, theme).FontSize, theme.Typography.ButtonWeight);

    protected override UixStateStyles BuildStyles(UixTheme theme)
    {
        UixStateStyles s = base.BuildStyles(theme);
        float radius = UixButtonStyles.Metrics(size, theme).Radius;
        return new UixStateStyles(s.Normal with { Radius = radius }, s.Hover with { Radius = radius },
            s.Active with { Radius = radius }, s.Disabled with { Radius = radius });
    }

    public override void BeforeCalcBounds()
    {
        UixTheme theme = CurrentTheme;
        UixButtonMetrics m = UixButtonStyles.Metrics(size, theme);
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = m.Height;
        }
        if (Bounds.fixedWidth <= 0)
        {
            if (text.Length == 0)
            {
                Bounds.fixedWidth = m.Height;
            }
            else
            {
                double textWidth = UixTextTexture.Measure(text, Font(theme)).Width / UixPixel.SafeScale(RuntimeEnv.GUIScale);
                double iconPart = iconKind.HasValue ? theme.Spacing.Get(2) + UixMenuMetrics.IconSize : 0;
                Bounds.fixedWidth = Math.Ceiling(2 * m.PaddingX + textWidth + iconPart);
            }
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        Panel.Compose(theme);
        label.Generate(text, Font(theme));
        if (iconKind.HasValue)
        {
            icon.Generate(iconKind.Value, UixMenuMetrics.IconSize);
        }
    }

    protected override void OnActivated()
    {
        if (Enabled)
        {
            TogglePopup(UixListNavigation.First(Panel.Selectable));
        }
    }

    protected override bool OnClosedKeyDown(KeyEvent args)
    {
        if (args.KeyCode == (int)GlKeys.Down)
        {
            OpenPopup(UixListNavigation.First(Panel.Selectable));
            return true;
        }
        return false;
    }

    protected override void OnRowActivated(int row)
    {
        UixMenuActivationResult result = UixMenuLogic.Activate(Panel.Items, Panel.CheckedStates, row);
        if (result == UixMenuActivationResult.None)
        {
            return;
        }
        if (result == UixMenuActivationResult.Close)
        {
            ClosePopup();
        }
        OnItemActivated?.Invoke(new UixMenuActivation(row, Panel.Items[row], Panel.IsChecked(row)));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        DrawShape(runtime, visual);
        float scale = GuiScale;
        UixRect rect = visual.Translate(LayoutRect, scale);
        UixColor color = visual.TextColor.MultiplyAlpha(visual.Opacity);
        if (text.Length == 0)
        {
            icon.RenderCentered(rect.CenterX, rect.CenterY, color, ZDepth);
            return;
        }
        float gap = runtime.Theme.Spacing.Get(2) * scale;
        float iconPart = iconKind.HasValue ? gap + UixMenuMetrics.IconSize * scale : 0f;
        float x = UixPixel.RoundHalfUp(rect.CenterX - (label.Width + iconPart) * 0.5f);
        label.Render(x, rect.CenterY - label.Height * 0.5f, color, ZDepth);
        if (iconKind.HasValue)
        {
            icon.RenderCentered(x + label.Width + gap + UixMenuMetrics.IconSize * scale * 0.5f, rect.CenterY, color, ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        label.Dispose();
        icon.Dispose();
    }
}

/// <summary>
/// The dropdown menu of a search field's trailing action icon (<see cref="UixSearchInput.ActionIcon"/>; playground: an
/// <c>.uix-input-group__action</c> with <c>data-uix="menu"</c>): the field draws the icon (<c>input.action</c>) and handles the press
/// (<see cref="UixSearchInput.OnAction"/> toggles this menu); this element only holds the menu, anchored to the icon, and draws nothing
/// itself. Its bounds are the icon's (<see cref="UixSearchInput.ActionBounds"/>), so a second press on the icon closes the menu and a
/// tooltip can target it (the tooltip hit-tests the bounds, so it shows although this element is not clickable). The icon shows its
/// pressed look while the menu is open (<see cref="UixSearchInput.ActionActive"/>). It takes no keyboard focus: the field's editor keeps
/// it, and the field routes the keys (<see cref="UixSearchKeys"/>): Down / Alt+Down in the field open the menu, and while it is open Up /
/// Down / Home / End / PageUp / PageDown move the highlight, Enter activates it, Alt+Up / Alt+Down, Escape and Tab close it
/// (<see cref="HandleFieldKey"/>); typing stays with the field. A press outside, on the field itself (text, padding, clear button: the
/// composer never passes those on to this element, so the field reports them, <see cref="UixSearchInput.OnActionDismiss"/>) or Escape
/// (<see cref="UixPopups.HandleEscape"/>) closes it. Commands and radio items close the menu, checkbox items toggle in place; every
/// activation raises <see cref="OnItemActivated"/>. Add it (with its popup layer) AFTER the field: <c>AddUixFieldActionMenu</c>.
/// </summary>
public class UixFieldActionMenu : UixPopupElement
{
    private readonly UixSearchInput field;

    /// <param name="bounds">The action icon's bounds; null = <see cref="UixSearchInput.ActionBounds"/>.</param>
    public UixFieldActionMenu(
        ICoreClientAPI capi,
        UixSearchInput field,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds? bounds = null,
        UixPopupPlacement placement = UixPopupPlacement.BottomEnd)
        : base(capi, bounds ?? (field ?? throw new ArgumentNullException(nameof(field))).ActionBounds(), UixFormStyles.InputActionClass, listbox: false)
    {
        ArgumentNullException.ThrowIfNull(items);
        this.field = field;
        OnItemActivated = onItemActivated;
        Placement = placement;
        Panel.SetItems(items);
        field.OnAction = Toggle;
        field.ActionKeyHandler = HandleFieldKey;
        field.OnActionDismiss = ClosePopup;
    }

    /// <summary>Raised for every activated item (with its checked state for checkbox / radio items).</summary>
    public Action<UixMenuActivation>? OnItemActivated { get; set; }

    /// <summary>Current checked state of item <paramref name="index"/> (checkbox / radio items).</summary>
    public bool IsItemChecked(int index) => Panel.IsChecked(index);

    /// <summary>The field handles presses on the icon (and draws it): no activation, hover or cursor of its own.</summary>
    protected override bool IsClickable => false;

    /// <summary>The field keeps the keyboard focus.</summary>
    public override bool Focusable => false;

    /// <summary>Opens the menu (first item highlighted) or closes it; the field's <see cref="UixSearchInput.OnAction"/>.</summary>
    public void Toggle()
    {
        if (IsPopupOpen)
        {
            ClosePopup();
        }
        else
        {
            OpenPopup(UixListNavigation.First(Panel.Selectable));
        }
    }

    /// <summary>
    /// A key from the field's editor while the menu is open (<see cref="UixSearchInput.ActionKeyHandler"/>; the field keeps the focus):
    /// the open list's navigation (Up / Down / Home / End / PageUp / PageDown, Enter activates, Escape closes; not Space, which types);
    /// Tab closes the menu and returns false so the focus moves on. False for every other key (it stays with the editor) and while closed.
    /// </summary>
    public bool HandleFieldKey(KeyEvent args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (!IsPopupOpen)
        {
            return false;
        }
        if (args.KeyCode == (int)GlKeys.Tab)
        {
            ClosePopup();
            return false;
        }
        return NavigateOpenList(args.KeyCode, spaceActivates: false);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        Panel.Compose(CurrentTheme);
    }

    protected override void OnPopupOpened() => field.ActionActive = true;

    protected override void OnPopupClosed() => field.ActionActive = false;

    protected override void OnRowActivated(int row)
    {
        UixMenuActivationResult result = UixMenuLogic.Activate(Panel.Items, Panel.CheckedStates, row);
        if (result == UixMenuActivationResult.None)
        {
            return;
        }
        if (result == UixMenuActivationResult.Close)
        {
            ClosePopup();
        }
        OnItemActivated?.Invoke(new UixMenuActivation(row, Panel.Items[row], Panel.IsChecked(row)));
    }

    /// <summary>Nothing of its own: the field draws the icon; the popup layer draws the menu.</summary>
    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
    }
}

/// <summary>
/// An area that opens a context menu (playground <c>.uix-context-target</c>): right-click opens the menu
/// at the pointer, and when the area has keyboard focus Shift+F10 or the Menu key opens it at the
/// centre. A right-click while open re-opens at the new point. Shows a muted hint centred in a faint
/// raised wash (deviation: solid hairline instead of the playground's dashed border and stripes).
/// <para>
/// <see cref="Overlay"/> (BetterUIX addition): an invisible menu layer over other content (the chat history): draws nothing (only the
/// menu), takes no focus or keys, lets left presses through and opens on right-click only. <see cref="BeforeOpen"/> sees the point first
/// (and may cancel or <see cref="SetItems"/>); <see cref="KeepOpenWhile"/> closes the menu when its context goes away.
/// </para>
/// </summary>
public class UixContextMenuArea : UixPopupElement
{
    private readonly UixTextTexture hint;
    private readonly string hintText;
    private UixRect pointAnchor;

    public UixContextMenuArea(
        ICoreClientAPI capi,
        string hint,
        IReadOnlyList<UixMenuItem> items,
        Action<UixMenuActivation>? onItemActivated,
        ElementBounds bounds,
        bool enabled = true)
        : base(capi, bounds, UixSelectionStyles.NavClass, listbox: false)
    {
        ArgumentNullException.ThrowIfNull(items);
        hintText = hint ?? "";
        this.hint = new UixTextTexture(capi);
        OnItemActivated = onItemActivated;
        Placement = UixPopupPlacement.Point;
        Panel.SetItems(items);
        Enabled = enabled;
    }

    public Action<UixMenuActivation>? OnItemActivated { get; set; }

    /// <summary>
    /// Invisible overlay mode (set at creation): no wash or hint, no focus, no keyboard opening, left presses pass through to the content
    /// underneath (a left press while the menu is open only closes it); right-click opens the menu.
    /// </summary>
    public bool Overlay { get; init; }

    /// <summary>
    /// Called with the point (render pixels) before the menu opens there; return false to not open (an open menu then closes). The place to
    /// <see cref="SetItems"/> for what is under the pointer.
    /// </summary>
    public Func<int, int, bool>? BeforeOpen { get; set; }

    /// <summary>Checked every frame the area renders while the menu is open: false closes the menu (its context is gone).</summary>
    public Func<bool>? KeepOpenWhile { get; set; }

    public bool IsItemChecked(int index) => Panel.IsChecked(index);

    /// <summary>Replaces the menu's items (re-measured at once when composed); call while the menu is closed or from <see cref="BeforeOpen"/>.</summary>
    public void SetItems(IReadOnlyList<UixMenuItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        Panel.SetItems(items);
    }

    /// <summary>The area is not a link: keep the default cursor.</summary>
    public override string MouseOverCursor => null!;

    /// <summary>An overlay never takes focus or the pointer's activation (see <see cref="Overlay"/>).</summary>
    protected override bool IsClickable => !Overlay;

    protected override UixRect PopupAnchor => pointAnchor;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = CurrentTheme;
        Panel.Compose(theme);
        if (!Overlay)
        {
            hint.Generate(hintText, UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight));
        }
    }

    /// <summary>Opens the menu at (x, y) render pixels (unless <see cref="BeforeOpen"/> declines).</summary>
    public void OpenAt(int x, int y)
    {
        ClosePopup();
        if (BeforeOpen is { } hook && !hook(x, y))
        {
            return;
        }
        pointAnchor = new UixRect(x, y, 0f, 0f);
        OpenPopup(UixListNavigation.First(Panel.Selectable));
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (Enabled && args.Button == EnumMouseButton.Right)
        {
            if (!Overlay)
            {
                // A pointer press, so focusing the area does not show the keyboard focus ring.
                Interaction.PointerDown();
            }
            OpenAt(args.X, args.Y);
            // An overlay claims the press only when its menu opened (BeforeOpen may decline: the content's own right-click stays).
            args.Handled = !Overlay || IsPopupOpen;
            return;
        }
        base.OnMouseDownOnElement(capi, args);
    }

    protected override bool OnTriggerPressWhileOpen(MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Right)
        {
            OpenAt(args.X, args.Y);
            return true;
        }
        if (Overlay)
        {
            // Close, and let the press reach the content underneath (links in the chat history).
            ClosePopup();
            return false;
        }
        return base.OnTriggerPressWhileOpen(args);
    }

    protected override bool OnClosedKeyDown(KeyEvent args)
    {
        bool shiftF10 = args.KeyCode == (int)GlKeys.F10 && args.ShiftPressed;
        if (shiftF10 || args.KeyCode == (int)GlKeys.Menu)
        {
            UixRect r = LayoutRect;
            OpenAt((int)r.CenterX, (int)r.CenterY);
            return true;
        }
        return false;
    }

    protected override void OnRowActivated(int row)
    {
        UixMenuActivationResult result = UixMenuLogic.Activate(Panel.Items, Panel.CheckedStates, row);
        if (result == UixMenuActivationResult.None)
        {
            return;
        }
        if (result == UixMenuActivationResult.Close)
        {
            ClosePopup();
        }
        OnItemActivated?.Invoke(new UixMenuActivation(row, Panel.Items[row], Panel.IsChecked(row)));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        if (IsPopupOpen && KeepOpenWhile is { } keepOpen && !keepOpen())
        {
            ClosePopup();
        }
        if (Overlay)
        {
            return;
        }
        UixTheme theme = runtime.Theme;
        UixRect rect = LayoutRect;
        UixVisual area = UixSelectionStyles.ResolvedContextArea(theme) with { Opacity = visual.Opacity };
        runtime.Shapes.Draw(area.ToShapeStyle(rect, theme, GuiScale), ZDepth);
        hint.Render(rect.CenterX - hint.Width * 0.5f, rect.CenterY - hint.Height * 0.5f,
            theme.Colors.TextMuted.MultiplyAlpha(visual.Opacity), ZDepth);
    }

    public override void Dispose()
    {
        base.Dispose();
        hint.Dispose();
    }
}

/// <summary>
/// A static list menu (playground <c>.uix-menu--static</c>): the menu rows on a raised card (elevation 2,
/// 260 wide by default), always visible. One tab stop: Up / Down / Home / End move the active row
/// (wrapping, skipping disabled rows), Enter / Space activate it; the pointer highlights and clicks rows.
/// Checkbox rows toggle. Width / height 0 = 260 / the rows' height.
/// </summary>
public class UixMenuList : UixElement
{
    private const int NoRow = -1;

    private readonly UixMenuPanel panel;
    private int focusRow = NoRow;
    private int pressedRow = NoRow;
    private int releasedRow = NoRow;
    private bool pointerRelease;
    private int lastMouseX = int.MinValue;
    private int lastMouseY = int.MinValue;

    public UixMenuList(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<UixMenuItem> items, Action<UixMenuActivation>? onItemActivated = null)
        : base(capi, bounds, UixSelectionStyles.NavClass)
    {
        ArgumentNullException.ThrowIfNull(items);
        panel = new UixMenuPanel(capi, listbox: false);
        panel.SetItems(items);
        OnItemActivated = onItemActivated;
    }

    public Action<UixMenuActivation>? OnItemActivated { get; set; }

    public IReadOnlyList<UixMenuItem> Items => panel.Items;

    public bool IsItemChecked(int index) => panel.IsChecked(index);

    protected override bool IsClickable => true;

    /// <summary>The row carries the (inset) focus ring instead of the whole menu.</summary>
    protected override bool ShowFocusRing => false;

    public override string MouseOverCursor
    {
        get
        {
            int row = panel.IndexAt(LayoutRect, api.Input.MouseX, api.Input.MouseY);
            return panel.IsSelectable(row) ? "linkselect" : null!;
        }
    }

    private static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    public override void BeforeCalcBounds()
    {
        panel.Compose(CurrentTheme);
        if (Bounds.fixedWidth <= 0)
        {
            Bounds.fixedWidth = UixMenuMetrics.StaticWidth;
        }
        if (Bounds.fixedHeight <= 0)
        {
            Bounds.fixedHeight = Math.Ceiling(panel.Height);
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (!panel.IsComposed)
        {
            panel.Compose(CurrentTheme);
        }
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button == EnumMouseButton.Left)
        {
            int row = panel.IndexAt(LayoutRect, args.X, args.Y);
            pressedRow = panel.IsSelectable(row) ? row : NoRow;
            if (pressedRow != NoRow)
            {
                focusRow = pressedRow;
            }
        }
        base.OnMouseDownOnElement(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int row = panel.IndexAt(LayoutRect, args.X, args.Y);
        releasedRow = pressedRow != NoRow && row == pressedRow ? row : NoRow;
        pressedRow = NoRow;
        pointerRelease = true;
        base.OnMouseUp(capi, args);
        pointerRelease = false;
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (hasFocus && Enabled)
        {
            IReadOnlyList<bool> selectable = panel.Selectable;
            int next = args.KeyCode switch
            {
                (int)GlKeys.Down => UixListNavigation.Move(focusRow, 1, selectable),
                (int)GlKeys.Up => UixListNavigation.Move(focusRow, -1, selectable),
                (int)GlKeys.Home => UixListNavigation.First(selectable),
                (int)GlKeys.End => UixListNavigation.Last(selectable),
                _ => int.MinValue,
            };
            if (next != int.MinValue)
            {
                focusRow = next;
                args.Handled = true;
                return;
            }
        }
        base.OnKeyDown(capi, args);
    }

    public override void OnFocusGained()
    {
        base.OnFocusGained();
        if (!panel.IsSelectable(focusRow))
        {
            focusRow = UixListNavigation.First(panel.Selectable);
        }
    }

    protected override void OnActivated()
    {
        if (!Enabled)
        {
            return;
        }
        int row = pointerRelease ? releasedRow : focusRow;
        UixMenuActivationResult result = UixMenuLogic.Activate(panel.Items, panel.CheckedStates, row);
        if (result == UixMenuActivationResult.None)
        {
            return;
        }
        api.Gui.PlaySound("menubutton_press");
        OnItemActivated?.Invoke(new UixMenuActivation(row, panel.Items[row], panel.IsChecked(row)));
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixRect rect = LayoutRect;
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        bool moved = mx != lastMouseX || my != lastMouseY;
        lastMouseX = mx;
        lastMouseY = my;
        int hover = IsPointerOver(mx, my) && Enabled ? panel.IndexAt(rect, mx, my) : NoRow;
        if (moved && panel.IsSelectable(hover))
        {
            // Pointer and keyboard share one active row (like the playground's roving menus).
            focusRow = hover;
        }
        bool active = hasFocus || panel.IsSelectable(hover);
        panel.ActiveIndex = active ? focusRow : NoRow;
        // ST-01: the pressed row shows its pressed look while the pointer that pressed it is still over it.
        panel.PressedIndex = UixItemStates.PressTarget(pressedRow, pressedRow, hover) > 0f ? pressedRow : NoRow;
        float ring = hasFocus && Interaction.IsFocusVisible ? 1f : 0f;
        panel.Render(runtime, rect, 1f, UixSelectionStyles.ResolvedStaticMenu(runtime.Theme), visual.Opacity, ZDepth, deltaTime, ring);
    }

    public override void Dispose()
    {
        base.Dispose();
        panel.Dispose();
    }
}
