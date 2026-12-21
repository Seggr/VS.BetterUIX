using System;
using System.Collections.Generic;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace BetterUIX.Controls.Controls;

/// <summary>
/// Base of the controls that open a floating list (select, multi-select, dropdown menu, context menu).
/// The control itself is the trigger; the list is a <see cref="UixMenuPanel"/> drawn by a companion
/// <see cref="UixPopupLayer"/> (added to the composer right after the control, high draw order, so the
/// list draws above everything). The control handles all input:
/// <list type="bullet">
/// <item>it sees every press first while open (the composer stops at the first handler, and every
/// other <see cref="UixElement"/> ignores presses inside an open popup, see <see cref="UixPopups"/>);
/// presses on rows activate on release over the same row (click semantics);</item>
/// <item>a press outside closes the popup and is passed on (it still clicks whatever is there); losing
/// focus closes it too;</item>
/// <item>while open the focused control handles Up / Down / Home / End (skipping disabled rows), Enter /
/// Space (activate), type-ahead (characters typed within 700ms build a prefix), Tab (close and move on)
/// and Escape (when the dialog forwards it: <see cref="UixPopups.HandleEscape"/>).</item>
/// </list>
/// Popups open with motion-normal / emphasized easing (fade in, scale 0.96 to 1 from the edge facing the
/// trigger) and close with motion-fast (fade out, scale to 0.98). They flip above the trigger when
/// there is no room below on screen. Lists taller than <see cref="UixMenuMetrics.PopupMaxHeight"/> scroll
/// (wheel over the list; the keyboard highlight is kept in view).
/// </summary>
public abstract class UixPopupElement : UixElement, IUixPopupLayerHost
{
    private const float OpenScaleFrom = 0.96f;
    private const float CloseScaleTo = 0.98f;

    private readonly AnimatedValue<float> openness = AnimatedValue.Float(0f);
    private readonly UixTypeAhead typeAhead = new();
    private bool open;
    private UixRect popupRect;
    private UixPopupPlacement openedPlacement;
    private bool openedAbove;
    private int pressedRow = -1;
    private int lastMouseX = int.MinValue;
    private int lastMouseY = int.MinValue;

    /// <summary>The tooltip of cut row labels, made with the first one hovered.</summary>
    private UixTextTips? rowTips;

    protected UixPopupElement(ICoreClientAPI capi, ElementBounds bounds, string styleClass, bool listbox)
        : base(capi, bounds, styleClass)
    {
        Panel = new UixMenuPanel(capi, listbox) { MaxHeight = UixMenuMetrics.PopupMaxHeight };
        Layer = new UixPopupLayer(capi, this);
    }

    /// <summary>The popup layer element; add it to the composer right after this control.</summary>
    public UixPopupLayer Layer { get; }

    /// <summary>Where the popup opens relative to the trigger.</summary>
    public UixPopupPlacement Placement { get; set; } = UixPopupPlacement.BottomStart;

    /// <summary>Plays the vanilla menu sound when the popup opens.</summary>
    public bool PlaySound { get; set; } = true;

    public bool IsPopupOpen => open;

    public bool IsPopupVisible => open || openness.Value > 0.001f;

    GuiElement IUixPopupOwner.OwnerElement => this;

    /// <summary>The popup's rectangle in render pixels (at rest, ignoring the open animation).</summary>
    public UixRect PopupRect => popupRect;

    protected UixMenuPanel Panel { get; }

    protected override bool IsClickable => true;

    protected static UixTheme CurrentTheme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>Rectangle the popup attaches to (render pixels). Default: the control.</summary>
    protected virtual UixRect PopupAnchor => LayoutRect;

    /// <summary>Minimum popup width, unscaled. Default: the popup min width (180).</summary>
    protected virtual float PopupMinWidth => UixMenuMetrics.MinWidth;

    public bool PopupContains(int x, int y)
        => open && x >= popupRect.X && x < popupRect.Right && y >= popupRect.Y && y < popupRect.Bottom;

    public string? PopupCursor
    {
        get
        {
            int row = Panel.IndexAt(popupRect, api.Input.MouseX, api.Input.MouseY);
            return open && Panel.IsSelectable(row) ? "linkselect" : null;
        }
    }

    /// <summary>Bakes the list with labels cut at the width the popup can have (<see cref="PopupMinWidth"/> wins over the max width).</summary>
    protected void ComposePanel(UixTheme theme)
    {
        Panel.MaxWidth = Math.Max(PopupMinWidth, UixMenuMetrics.MaxWidth);
        Panel.Compose(theme);
    }

    /// <summary>Opens the popup with <paramref name="activeRow"/> highlighted (-1 for none).</summary>
    public void OpenPopup(int activeRow)
    {
        if (open || !Enabled || !Visible)
        {
            return;
        }
        OnPopupOpening();
        if (!Panel.IsComposed)
        {
            return;
        }
        UixTheme theme = CurrentTheme;
        float scale = GuiScale;
        UixRect anchor = PopupAnchor;
        float min = Math.Max(PopupMinWidth, 0f);
        float width = UixMenuLayout.PanelWidth(Panel.ContentWidth - 2f * UixMenuMetrics.Inset(theme), UixMenuMetrics.Inset(theme), min, UixMenuMetrics.MaxWidth);
        float w = UixPixel.RoundHalfUp(width * scale);
        float h = UixPixel.RoundHalfUp(Panel.Height * scale);
        var screen = new UixRect(0f, 0f, api.Render.FrameWidth, api.Render.FrameHeight);
        UixPopupPosition pos = UixPopupLayout.Place(anchor, w, h, screen, Placement,
            UixPopupLayout.Offset * scale, UixPopupLayout.Margin * scale);
        popupRect = new UixRect(UixPixel.RoundHalfUp(pos.X), UixPixel.RoundHalfUp(pos.Y), w, h);
        openedPlacement = Placement;
        openedAbove = pos.Above;

        open = true;
        pressedRow = -1;
        typeAhead.Reset();
        Panel.ActiveIndex = activeRow;
        Panel.ScrollOffset = 0f;
        Panel.ScrollIntoView(activeRow, theme);
        Panel.SnapHighlights();
        lastMouseX = api.Input.MouseX;
        lastMouseY = api.Input.MouseY;
        UixMotion motion = theme.Motion;
        openness.SnapTo(0f);
        openness.AnimateTo(1f, motion.Seconds(UixDuration.Normal), UixEasing.Resolve(motion.EasingEmphasized));
        UixPopups.Opened(this);
        if (PlaySound)
        {
            api.Gui.PlaySound("menubutton");
        }
        OnPopupOpened();
    }

    public void ClosePopup()
    {
        if (!open)
        {
            return;
        }
        open = false;
        pressedRow = -1;
        UixMotion motion = CurrentTheme.Motion;
        openness.AnimateTo(0f, motion.Seconds(UixDuration.Fast), UixEasing.Resolve(motion.EasingStandard));
        UixPopups.Closed(this);
        OnPopupClosed();
    }

    /// <summary>Toggles the popup (trigger activation), opening at <paramref name="activeRow"/>.</summary>
    protected void TogglePopup(int activeRow)
    {
        if (open)
        {
            ClosePopup();
        }
        else
        {
            OpenPopup(activeRow);
        }
    }

    /// <summary>Just before the list is measured and shown: the last chance to compose <see cref="Panel"/>.</summary>
    protected virtual void OnPopupOpening()
    {
    }

    protected virtual void OnPopupOpened()
    {
    }

    protected virtual void OnPopupClosed()
    {
    }

    /// <summary>A row was activated (click or Enter / Space). Subclasses select / toggle / run and decide whether to close.</summary>
    protected abstract void OnRowActivated(int row);

    /// <summary>
    /// A press landed on the trigger while the popup is open. Default: close it and consume the press
    /// (a second click on the trigger toggles the popup closed). Return false to let the press through.
    /// </summary>
    protected virtual bool OnTriggerPressWhileOpen(MouseEvent args)
    {
        ClosePopup();
        return true;
    }

    /// <summary>Keys while the popup is closed and the control focused; return true when handled.</summary>
    protected virtual bool OnClosedKeyDown(KeyEvent args) => false;

    public override void OnMouseDown(ICoreClientAPI capi, MouseEvent args)
    {
        if (open)
        {
            if (PopupContains(args.X, args.Y))
            {
                pressedRow = Panel.IndexAt(popupRect, args.X, args.Y);
                args.Handled = true;
                return;
            }
            if (IsPositionInside(args.X, args.Y))
            {
                if (OnTriggerPressWhileOpen(args))
                {
                    args.Handled = true;
                    return;
                }
            }
            else
            {
                // Outside: close and let the press reach whatever is there.
                ClosePopup();
            }
        }
        base.OnMouseDown(capi, args);
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        if (pressedRow >= 0)
        {
            int row = pressedRow;
            pressedRow = -1;
            if (open && Panel.IndexAt(popupRect, args.X, args.Y) == row && Panel.IsSelectable(row))
            {
                Panel.ActiveIndex = row;
                OnRowActivated(row);
            }
            args.Handled = true;
            return;
        }
        base.OnMouseUp(capi, args);
    }

    public override void OnKeyDown(ICoreClientAPI capi, KeyEvent args)
    {
        if (!hasFocus || !Enabled)
        {
            return;
        }
        if (open)
        {
            if (args.KeyCode == (int)GlKeys.Tab)
            {
                // Close and let the composer move the focus.
                ClosePopup();
                return;
            }
            // Other keys feed type-ahead (OnKeyPress); consume them so they do not reach game hotkeys.
            NavigateOpenList(args.KeyCode, spaceActivates: true);
            args.Handled = true;
            return;
        }
        if (OnClosedKeyDown(args))
        {
            args.Handled = true;
            return;
        }
        base.OnKeyDown(capi, args);
    }

    /// <summary>
    /// The open list's navigation keys: Up / Down move the highlight (skipping disabled rows), Home / PageUp and End / PageDown jump to the
    /// first / last row, Enter (and Space when <paramref name="spaceActivates"/>) activates the highlighted row, Escape closes the list.
    /// True when <paramref name="keyCode"/> is one of them (handled); false for any other key or while the list is closed. Shared by the
    /// focused control (<see cref="OnKeyDown"/>) and owners that keep the focus elsewhere (<see cref="UixFieldActionMenu.HandleFieldKey"/>).
    /// </summary>
    protected bool NavigateOpenList(int keyCode, bool spaceActivates)
    {
        if (!open)
        {
            return false;
        }
        IReadOnlyList<bool> selectable = Panel.Selectable;
        switch (keyCode)
        {
            case (int)GlKeys.Down:
                Panel.ActiveIndex = UixListNavigation.Move(Panel.ActiveIndex, 1, selectable);
                break;
            case (int)GlKeys.Up:
                Panel.ActiveIndex = UixListNavigation.Move(Panel.ActiveIndex, -1, selectable);
                break;
            case (int)GlKeys.Home:
            case (int)GlKeys.PageUp:
                Panel.ActiveIndex = UixListNavigation.First(selectable);
                break;
            case (int)GlKeys.End:
            case (int)GlKeys.PageDown:
                Panel.ActiveIndex = UixListNavigation.Last(selectable);
                break;
            case (int)GlKeys.Space when !spaceActivates:
                return false;
            case (int)GlKeys.Enter:
            case (int)GlKeys.KeypadEnter:
            case (int)GlKeys.Space:
                if (Panel.IsSelectable(Panel.ActiveIndex))
                {
                    OnRowActivated(Panel.ActiveIndex);
                }
                break;
            case (int)GlKeys.Escape:
                ClosePopup();
                return true;
            default:
                return false;
        }
        Panel.ScrollIntoView(Panel.ActiveIndex, CurrentTheme);
        return true;
    }

    public override void OnKeyUp(ICoreClientAPI capi, KeyEvent args)
    {
        if (open && args.KeyCode == (int)GlKeys.Space)
        {
            args.Handled = true;
            return;
        }
        base.OnKeyUp(capi, args);
    }

    public override void OnKeyPress(ICoreClientAPI capi, KeyEvent args)
    {
        if (!open || !hasFocus)
        {
            return;
        }
        char c = args.KeyChar;
        if (char.IsWhiteSpace(c) || char.IsControl(c))
        {
            return;
        }
        string prefix = typeAhead.Push(c, Environment.TickCount64);
        int hit = UixTypeAhead.Find(prefix, Panel.Labels, Panel.Selectable);
        if (hit >= 0)
        {
            Panel.ActiveIndex = hit;
            Panel.ScrollIntoView(hit, CurrentTheme);
        }
        args.Handled = true;
    }

    /// <summary>The wheel over an open, scrolling list scrolls it (forwarded by the popup layer too).</summary>
    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        if (open && PopupContains(capi.Input.MouseX, capi.Input.MouseY))
        {
            if (Panel.CanScroll)
            {
                Panel.ScrollBy(args.deltaPrecise);
            }
            args.SetHandled(true);
            return;
        }
        base.OnMouseWheel(capi, args);
    }

    public override void OnFocusLost()
    {
        base.OnFocusLost();
        ClosePopup();
    }

    protected override void OnHidden() => ClosePopup();

    public void RenderPopup(float deltaTime)
    {
        UixRuntime? runtime = Runtime;
        if (runtime is null)
        {
            return;
        }
        if (open)
        {
            UixPopups.Touch(this);
            TrackPointer();
        }
        // ST-01: the pressed row shows its pressed look while the pointer that pressed it is still over it (hit-tested on the
        // unanimated popup rect, like the release).
        Panel.PressedIndex = open && Panel.IsSelectable(pressedRow)
            && Panel.IndexAt(popupRect, api.Input.MouseX, api.Input.MouseY) == pressedRow ? pressedRow : -1;
        openness.Update(deltaTime);
        float p = Math.Clamp(openness.Value, 0f, 1f);
        if (p <= 0.001f)
        {
            return;
        }
        float animScale = open ? OpenScaleFrom + (1f - OpenScaleFrom) * p : CloseScaleTo + (1f - CloseScaleTo) * p;
        (float ox, float oy) = UixPopupLayout.Origin(popupRect, openedPlacement, openedAbove);
        UixRect rect = UixPopupLayout.ScaleAbout(popupRect, ox, oy, animScale);
        Panel.Render(runtime, rect, animScale, UixSelectionStyles.ResolvedPopover(runtime.Theme), p * UixOverlays.RenderOpacity, UixZ.Popup(ZDepth), deltaTime);
        RenderRowTip(runtime, deltaTime);
    }

    /// <summary>TY-06: a cut row label shows its full text (in the row's face) while the row is hovered.</summary>
    private void RenderRowTip(UixRuntime runtime, float deltaTime)
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        int row = open ? Panel.IndexAt(popupRect, mx, my) : -1;
        string? full = Panel.CutLabel(row);
        if (full is null && rowTips is null)
        {
            return;
        }
        rowTips ??= new UixTextTips(api);
        rowTips.Clear();
        if (full is not null)
        {
            rowTips.Add(Panel.RowRect(popupRect, row, runtime.Theme, GuiScale), full, Panel.LabelFontOf(row));
        }
        rowTips.Render(runtime, mx, my, open, UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    /// <summary>Pointer movement over the list moves the highlight (shared with the keyboard, like the playground).</summary>
    private void TrackPointer()
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        if (mx == lastMouseX && my == lastMouseY)
        {
            return;
        }
        lastMouseX = mx;
        lastMouseY = my;
        int row = Panel.IndexAt(popupRect, mx, my);
        if (Panel.IsSelectable(row))
        {
            Panel.ActiveIndex = row;
        }
    }

    public override void Dispose()
    {
        UixPopups.Closed(this);
        base.Dispose();
        Panel.Dispose();
        rowTips?.Dispose();
    }
}
