using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Showcase.Views;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Showcase;

/// <summary>
/// In-game showcase (Ctrl+Shift+U). A shell with a sidebar of views (see <see cref="ShowcaseViews"/>)
/// and a content area showing one view at a time.
/// <para>
/// Two composers: the shell (root surface, title, Close, sidebar, "Last clicked" footer) and the
/// content (the selected view). Switching views disposes and rebuilds only the content composer. The
/// selected view is remembered for as long as this dialog instance lives (the game session).
/// </para>
/// <para>
/// All showcase text is drawn by Uix elements (card title/body/footer); nothing is baked into a
/// composer's static texture underneath a card (Uix draws after the static layer, see UixCard).
/// </para>
/// <para>
/// The content area is a <see cref="UixScrollView"/>, so views taller than it scroll. The window drags by
/// its title row (an invisible <see cref="UixTitleBar"/>; TODO-0011), clamped so the title stays on screen.
/// Escape is ignored while a modal is open above the showcase (<see cref="UixOverlays"/>).
/// </para>
/// </summary>
public sealed class UixShowcaseDialog : GuiDialog
{
    private const string ShellKey = "betteruix-showcase-shell";
    private const string ContentKey = "betteruix-showcase-content";
    private const string RootCardKey = "root";
    private const string NavKey = "nav";
    private const string DragKey = "drag";
    /// <summary>Key of the content area's <see cref="UixScrollView"/> in a view's composer (views hand it inner wheel areas).</summary>
    internal const string ScrollKey = "content-scroll";

    private const string DialogTitle = "BetterUIX showcase";
    private const string IdleStatus = "Last clicked: (nothing yet)";

    // Unscaled layout.
    private const double Width = 900;
    private const double Height = 640;
    private const double SidebarWidth = 180;
    private const double SidebarGap = 16;
    private const double CloseWidth = 72;

    private readonly ThemeHost themeHost;
    private string selectedViewId = ShowcaseViews.All[0].Id;
    private string status = IdleStatus;
    private ElementBounds? contentArea;
    private double offsetX;
    private double offsetY;

    internal UixShowcaseDialog(ICoreClientAPI capi, ThemeHost themeHost)
        : base(capi)
    {
        this.themeHost = themeHost;
        // Any preset change (this picker, the settings window, .uixtheme) rebuilds an open showcase.
        themeHost.PresetChanged += OnPresetChanged;
    }

    public override string? ToggleKeyCombinationCode => null;

    private GuiComposer? Shell => Composers[ShellKey];

    private GuiComposer? Content => Composers[ContentKey];

    private static UixTheme Theme => UixRuntime.Current?.Theme ?? UixDefaultTheme.Dark;

    /// <summary>
    /// Composes BEFORE the base class marks the dialog opened: this runs inside a hotkey handler, so an
    /// exception escaping here would take down the client. A failed compose is logged and the dialog
    /// simply stays closed (with no half-built composer left behind to render).
    /// </summary>
    public override bool TryOpen(bool withFocus)
    {
        if (!IsOpened())
        {
            try
            {
                ComposeShell();
                ComposeContent();
            }
            catch (Exception ex)
            {
                capi.Logger.Error("[BetterUIX] Showcase failed to compose; not opening it: {0}", ex);
                DisposeComposer(ShellKey);
                DisposeComposer(ContentKey);
                return false;
            }
        }
        return base.TryOpen(withFocus);
    }

    /// <summary>Shell first, then content on top; the content's cursor wins when it has one.</summary>
    public override void OnRenderGUI(float deltaTime)
    {
        GuiComposer? shell = Shell;
        GuiComposer? content = Content;
        shell?.Render(deltaTime);
        content?.Render(deltaTime);
        // Under a modal the pointer belongs to the modal (its backdrop covers the showcase).
        MouseOverCursor = UixOverlays.OpenModalCount > 0 ? null : content?.MouseOverCursor ?? shell?.MouseOverCursor;
    }

    private void ComposeShell()
    {
        // Rebuilt on every open; GuiDialog does not dispose a replaced composer, so do it here.
        DisposeComposer(ShellKey);
        UixTheme theme = Theme;

        // Root card: title at the top, status footer anchored at the bottom. The content area lies
        // between them, so no root-card text is ever covered by (or drawn under) a view's cards.
        UixCardTextHeights text = UixCard.MeasureTexts(Width, DialogTitle, null, status, theme: theme);
        float pad = theme.Spacing.Get(5);
        float gap = theme.Spacing.Get(1.5f);
        double top = UixCardLayout.ContentTop(pad, gap, text.Title, 0);
        double bottom = UixCardLayout.FooterTop(Height, pad, text.Footer) - gap;
        double contentX = pad + SidebarWidth + SidebarGap;
        contentArea = ElementBounds.Fixed(contentX, top, Width - contentX - pad, Math.Max(0, bottom - top));

        GuiComposer composer = capi.Gui.CreateCompo(ShellKey, DialogBounds());
        composer.AddUixCard(
            ElementBounds.Fixed(0, 0, Width, Height),
            title: DialogTitle,
            footer: status,
            elevation: 4,
            key: RootCardKey);

        // Drag handle over the title row (left of the Close button).
        composer.AddUixTitleBar(ElementBounds.Fixed(0, 0, Width - pad - CloseWidth - gap, pad + text.Title + gap), MoveBy, key: DragKey);

        composer.AddUixButton("Close", OnClose,
            ElementBounds.Fixed(Width - pad - CloseWidth, pad - 4, CloseWidth, 0),
            UixButtonVariant.Ghost, UixButtonSize.Sm);

        // Sidebar: a vertical nav list (arrows move the focus, Enter / click open the view).
        var items = new List<UixTabItem>();
        foreach (IShowcaseView view in ShowcaseViews.All)
        {
            items.Add(new UixTabItem(view.Title, view.Icon));
        }
        composer.AddUixNavList(items, SelectedViewIndex(), i => SelectView(ShowcaseViews.All[i].Id),
            ElementBounds.Fixed(pad, top, SidebarWidth, 0), showRail: true, key: NavKey);

        Composers[ShellKey] = composer.Compose(focusFirstElement: false);
        ApplyNavState();
    }

    private int SelectedViewIndex()
    {
        for (int i = 0; i < ShowcaseViews.All.Count; i++)
        {
            if (ShowcaseViews.All[i].Id == selectedViewId)
            {
                return i;
            }
        }
        return 0;
    }

    /// <summary>
    /// Escape closes an open select / menu first; only a second Escape closes the dialog. A modal open above
    /// the showcase takes the key (and the showcase ignores it).
    /// </summary>
    public override bool OnEscapePressed()
    {
        // A key field capturing in a preview: Escape cancels the capture (the GUI manager hands Escape to dialogs first).
        if (UixHotkeyInput.ActiveCapture is { } capture)
        {
            capture.CancelCapture();
            return false;
        }
        return !UixOverlays.ShouldIgnoreEscape() && !UixPopups.HandleEscape() && base.OnEscapePressed();
    }

    public override void OnGuiClosed()
    {
        UixPopups.CloseAll();
        base.OnGuiClosed();
    }

    private void ComposeContent()
    {
        DisposeComposer(ContentKey);
        if (contentArea is null)
        {
            return;
        }
        IShowcaseView view = ShowcaseViews.Find(selectedViewId);
        selectedViewId = view.Id;

        // Fresh bounds each time: bounds are parented into a composer's tree on compose.
        ElementBounds area = ElementBounds.Fixed(contentArea.fixedX, contentArea.fixedY, contentArea.fixedWidth, contentArea.fixedHeight);
        var context = new ShowcaseViewContext(capi, Theme, area.fixedWidth - UixScrollView.Gutter, area.fixedHeight, SetStatus,
            c => IsOpened() && ReferenceEquals(Content, c), themeHost.Preset, SwitchPreset);

        GuiComposer composer = capi.Gui.CreateCompo(ContentKey, DialogBounds());
        composer.BeginUixScroll(area, key: ScrollKey);
        view.Compose(composer, composer.GetUixScrollView(ScrollKey).ContentBounds, context);
        composer.EndUixScroll();
        Composers[ContentKey] = composer.Compose(focusFirstElement: false);
    }

    /// <summary>
    /// Switches the session's theme preset (not saved; the settings window's Theme row saves). The rebuild follows from
    /// <see cref="OnPresetChanged"/>. Deferred to the next main-thread tick: this is called from an element of the content
    /// composer, which the rebuild disposes.
    /// </summary>
    private void SwitchPreset(string presetId)
    {
        capi.Event.EnqueueMainThreadTask(() =>
        {
            try
            {
                themeHost.SwitchPreset(presetId);
            }
            catch (Exception ex)
            {
                capi.Logger.Error("[BetterUIX] Switching the theme preset to '{0}' failed: {1}", presetId, ex);
            }
        }, "betteruix-switch-preset");
    }

    /// <summary>Rebuilds the whole dialog with the new preset (next tick: the change may come from one of our elements).</summary>
    private void OnPresetChanged(UixThemePreset preset)
    {
        capi.Event.EnqueueMainThreadTask(() =>
        {
            try
            {
                SetStatus($"Theme preset: {preset.Label}");
                if (IsOpened())
                {
                    UixPopups.CloseAll();
                    ComposeShell();
                    ComposeContent();
                }
            }
            catch (Exception ex)
            {
                capi.Logger.Error("[BetterUIX] Rebuilding the showcase for theme preset '{0}' failed: {1}", preset.Id, ex);
            }
        }, "betteruix-showcase-preset");
    }

    public override void Dispose()
    {
        themeHost.PresetChanged -= OnPresetChanged;
        base.Dispose();
    }

    private bool SelectView(string id)
    {
        if (id == selectedViewId && Content is not null)
        {
            return true;
        }
        selectedViewId = id;
        try
        {
            ComposeContent();
        }
        catch (Exception ex)
        {
            // Runs inside a click handler: never let a broken view take down the client. The content
            // area stays empty; the nav still shows which view failed.
            capi.Logger.Error("[BetterUIX] Showcase view '{0}' failed to compose: {1}", id, ex);
            DisposeComposer(ContentKey);
        }
        ApplyNavState();
        return true;
    }

    /// <summary>Keeps the sidebar's selection in step with the shown view (without re-raising the change).</summary>
    private void ApplyNavState()
    {
        if (Shell?.GetElement(NavKey) is UixNavList nav)
        {
            nav.SelectedIndex = SelectedViewIndex();
        }
    }

    private void SetStatus(string what)
    {
        status = $"Last clicked: {what}";
        if (Shell?.GetElement(RootCardKey) is UixCard root)
        {
            root.Footer = status;
        }
    }

    private ElementBounds DialogBounds()
        => ElementBounds.Fixed(EnumDialogArea.CenterMiddle, 0, 0, Width, Height).WithFixedOffset(offsetX, offsetY);

    /// <summary>Drags the window by an unscaled delta, keeping the title row reachable on screen.</summary>
    private void MoveBy(double dx, double dy)
    {
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        double screenW = capi.Render.FrameWidth / scale;
        double screenH = capi.Render.FrameHeight / scale;
        double baseX = (screenW - Width) / 2;
        double baseY = (screenH - Height) / 2;
        (float x, float y) = UixDragLogic.Clamp((float)(baseX + offsetX + dx), (float)(baseY + offsetY + dy), (float)Width, (float)screenW, (float)screenH);
        offsetX = x - baseX;
        offsetY = y - baseY;
        foreach (GuiComposer? composer in new[] { Shell, Content })
        {
            if (composer is null)
            {
                continue;
            }
            composer.Bounds.fixedOffsetX = offsetX;
            composer.Bounds.fixedOffsetY = offsetY;
            composer.Bounds.CalcWorldBounds();
        }
        // Popups are positioned once, when they open.
        UixPopups.CloseAll();
    }

    private void DisposeComposer(string key)
    {
        GuiComposer? composer = Composers[key];
        if (composer is not null)
        {
            Composers.Remove(key);
            composer.Dispose();
        }
    }

    private bool OnClose()
    {
        TryClose();
        return true;
    }
}
