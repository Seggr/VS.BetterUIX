using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// The sidebar's profile list of the mod manager layout (<see cref="ModManagerLayout"/>): BetterMods' profiles as a vertical list
/// (<c>nav.item</c> / <c>nav.item.selected</c> for the viewed one, a check icon on it) with the applied profile's dot
/// (<c>mods.profiletab.applied</c>). Every click goes to BetterMods' own tab handler (left: view and edit, right: rename / delete),
/// exactly as a click on its tab strip would; the strip itself stays in the composer (key, type, rename-panel anchor) but no longer
/// draws or takes input while this list replaces it. Scrolls with the wheel when the profiles do not fit.
/// </summary>
internal sealed class ModsProfileList : GuiElement
{
    private readonly string[] names;
    private readonly int viewed;
    private readonly int active;
    private readonly Action<int, EnumMouseButton> onTab;
    private readonly UixTextTexture[] labels;
    private readonly UixIconTexture viewedIcon;
    private readonly UixIconTexture otherIcon;
    private readonly AnimatedValue<float>[] hover;
    private readonly bool[] cut;
    private readonly ModsTextTips tips = new();
    private double scroll;

    public ModsProfileList(ICoreClientAPI capi, ElementBounds bounds, string[] names, int viewed, int active, Action<int, EnumMouseButton> onTab)
        : base(capi, bounds)
    {
        this.names = names;
        this.viewed = viewed;
        this.active = active;
        this.onTab = onTab;
        labels = new UixTextTexture[names.Length];
        hover = new AnimatedValue<float>[names.Length];
        cut = new bool[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            labels[i] = new UixTextTexture(capi);
            hover[i] = AnimatedValue.Float(0f);
        }
        viewedIcon = new UixIconTexture(capi);
        otherIcon = new UixIconTexture(capi);
    }

    /// <summary>Unscaled size of the item icon, the item's horizontal padding, icon gap and the applied dot.</summary>
    public const double IconSize = 14;

    public const double PadX = 10;
    public const double IconGap = 8;
    public const double DotSize = 7;
    public const double DotInset = 10;

    public override bool Focusable => false;

    private double MaxScroll => Math.Max(0, UixModManagerLayout.ProfileListHeight(names.Length) - Bounds.fixedHeight);

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        scroll = Math.Clamp(scroll, 0, MaxScroll);
        UixTheme theme = MainMenuUi.Theme;
        CairoFont font = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.BodyWeight);
        double s = ModsPaint.Scale;
        double labelMax = (Bounds.fixedWidth - 2 * PadX - IconSize - IconGap - DotSize - DotInset) * s;
        for (int i = 0; i < names.Length; i++)
        {
            labels[i].Generate(ModsPaint.Elide(names[i], font, Math.Max(1, labelMax), out cut[i]), font);
        }
        viewedIcon.Generate(UixIcon.CheckCircle, (float)IconSize);
        otherIcon.Generate(UixIcon.List, (float)IconSize);
    }

    /// <summary>The item's rect in absolute render px (false when out of range).</summary>
    public bool TryGetItemRect(int index, out double x, out double y, out double w, out double h)
    {
        x = y = w = h = 0;
        if (index < 0 || index >= names.Length)
        {
            return false;
        }
        double s = ModsPaint.Scale;
        UixRect r = UixModManagerLayout.ProfileItem(index, Bounds.fixedWidth, scroll);
        x = Bounds.absX + r.X * s;
        y = Bounds.absY + r.Y * s;
        w = r.Width * s;
        h = r.Height * s;
        return w > 1 && h > 1;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!ModsScreenState.Active(ModManagerLayout.Part) || !MainMenuUi.TryGetRuntime(api, out UixRuntime? rt))
        {
            return;
        }
        try
        {
            UixTheme theme = rt.Theme;
            UixMotion motion = theme.Motion;
            System.Func<float, float> easing = UixEasing.Resolve(motion.EasingStandard);
            float s = (float)ModsPaint.Scale;
            int mx = api.Input.MouseX;
            int my = api.Input.MouseY;
            int hovered = Bounds.PointInside(mx, my) && !UixPopups.IsBlocked(this, mx, my)
                ? UixModManagerLayout.ProfileIndexAt((my - Bounds.absY) / s, scroll, names.Length)
                : -1;
            UixStateStyles item = UixStyleRegistry.Resolve(UixNavigationStyles.ItemClass, theme);
            UixStateStyles chosen = UixStyleRegistry.Resolve(UixNavigationStyles.ItemSelectedClass, theme);
            UixVisual dot = UixStyleRegistry.Resolve(UixModsScreenStyles.ProfileTabAppliedClass, theme).Normal;
            UixVisual accent = UixStyleRegistry.Resolve(UixModsScreenStyles.ProfileAccentClass, theme).Normal;
            tips.Clear();
            api.Render.PushScissor(Bounds, true);
            try
            {
                for (int i = 0; i < names.Length; i++)
                {
                    hover[i].AnimateTo(i == hovered ? 1f : 0f, motion.Seconds(UixDuration.Fast), easing);
                    hover[i].Update(deltaTime);
                    if (!TryGetItemRect(i, out double x, out double y, out double w, out double h) || y + h < Bounds.absY || y > Bounds.absY + Bounds.OuterHeight)
                    {
                        continue;
                    }
                    UixStateStyles styles = i == viewed ? chosen : item;
                    UixVisual v = UixVisual.Lerp(styles.Normal, styles.Hover, Math.Clamp(hover[i].Value, 0f, 1f));
                    UixRect rect = ModsPaint.Rect(x, y, w, h);
                    rt.Shapes.Draw(v.ToShapeStyle(rect, theme, s), UixZ.Base);
                    if (i == viewed)
                    {
                        rt.Shapes.Draw(accent.ToShapeStyle(UixProfileAccent.Rect(rect, s), theme, s), UixZ.Base);
                    }
                    UixColor color = v.TextColor.MultiplyAlpha(Math.Clamp(v.Opacity, 0f, 1f));
                    float cy = rect.CenterY;
                    float ix = rect.X + (float)(PadX * s);
                    (i == viewed ? viewedIcon : otherIcon).RenderCentered(ix + (float)(IconSize * s / 2), cy, color, UixZ.Base);
                    UixTextTexture label = labels[i];
                    float lx = ix + (float)((IconSize + IconGap) * s);
                    label.Render(lx, cy - label.Height * 0.5f, color, UixZ.Base);
                    if (cut[i])
                    {
                        // The visible part of the drawn label (the list scrolls under its scissor) carries the full name (TY-06).
                        double top = Math.Max(cy - label.Height * 0.5f, Bounds.absY);
                        double bottom = Math.Min(cy + label.Height * 0.5f, Bounds.absY + Bounds.OuterHeight);
                        tips.Add(lx, top, label.Width, bottom - top, names[i]);
                    }
                    if (i == active)
                    {
                        float d = (float)(DotSize * s);
                        float dx = rect.Right - (float)(DotInset * s) - d / 2;
                        rt.Shapes.Draw(dot.ToShapeStyle(new UixRect(dx - d / 2, cy - d / 2, d, d), theme, s), UixZ.Base);
                    }
                }
            }
            finally
            {
                api.Render.PopScissor();
            }
            tips.Render(api, rt, 0, 0, hovered >= 0, deltaTime);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (UixPopups.IsBlocked(this, args.X, args.Y))
        {
            return;
        }
        int index = UixModManagerLayout.ProfileIndexAt((args.Y - Bounds.absY) / ModsPaint.Scale, scroll, names.Length);
        if (index < 0)
        {
            return;
        }
        // Mark handled and read the button first: BetterMods' handler rebuilds the screen (deferred), as its tab strip does.
        args.Handled = true;
        EnumMouseButton button = args.Button;
        capi.Gui.PlaySound("menubutton_wood");
        onTab(index, button);
    }

    public override void OnMouseWheel(ICoreClientAPI capi, MouseWheelEventArgs args)
    {
        if (MaxScroll <= 0 || !Bounds.PointInside(capi.Input.MouseX, capi.Input.MouseY))
        {
            return;
        }
        args.SetHandled();
        scroll = Math.Clamp(scroll - args.deltaPrecise * 20, 0, MaxScroll);
    }

    public override void Dispose()
    {
        base.Dispose();
        foreach (UixTextTexture label in labels)
        {
            label.Dispose();
        }
        viewedIcon.Dispose();
        otherIcon.Dispose();
        tips.Release();
    }
}

/// <summary>
/// The static chrome of the mod manager layout, painted into the composer's static texture: the sidebar's group label and
/// viewed-profile hint (<c>mods.note</c>), the sidebar divider and the status bar strip's rule (<c>statusbar</c>). The status text
/// itself is drawn per frame by <see cref="ModsStatusBar"/>.
/// </summary>
internal sealed class ModsLayoutChrome : GuiElement
{
    private readonly string groupLabel;
    private readonly string hint;
    private readonly UixRect labelRect;
    private readonly UixRect hintRect;
    private readonly UixRect divider;
    private readonly UixRect statusBar;
    private readonly ElementBounds content;
    private readonly TextDrawUtil textUtil = new();

    /// <summary>
    /// The cut group label, recorded relative to the point the chrome paints from (<c>content.drawX / drawY</c>) and shown in full by a
    /// <see cref="ModsTextTipLayer"/> at <see cref="TipOrigin"/>.
    /// </summary>
    public ModsTextTips Tips { get; } = new();

    /// <summary>
    /// The screen position of the chrome's paint origin <c>content.drawX / drawY</c>: draw coordinates are relative to the composer's
    /// drawing surface and include the content box's padding, so the same point on screen is <c>absX + absPaddingX</c> (abs is the
    /// outer edge). Hit test and tooltip anchor use it, so they match the painted text.
    /// </summary>
    public (double X, double Y) TipOrigin => (content.absX + content.absPaddingX, content.absY + content.absPaddingY);

    public ModsLayoutChrome(ICoreClientAPI capi, ElementBounds bounds, ElementBounds content, string groupLabel, string hint,
        UixRect labelRect, UixRect hintRect, UixRect divider, UixRect statusBar)
        : base(capi, bounds)
    {
        this.content = content;
        this.groupLabel = groupLabel;
        this.hint = hint;
        this.labelRect = labelRect;
        this.hintRect = hintRect;
        this.divider = divider;
        this.statusBar = statusBar;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (!ModsScreenState.Active(ModManagerLayout.Part))
        {
            return;
        }
        try
        {
            UixTheme theme = MainMenuUi.Theme;
            double s = ModsPaint.Scale;
            content.CalcWorldBounds();
            double ox = content.drawX;
            double oy = content.drawY;
            UixVisual note = UixStyleRegistry.Resolve(UixModsScreenStyles.NoteClass, theme).Normal;
            UixVisual bar = UixStyleRegistry.Resolve(UixStatusBarStyles.StatusBarClass, theme).Normal;
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight, note.TextColor);
            string shownLabel = ModsPaint.Elide(groupLabel, font, labelRect.Width * s, out bool labelCut);
            ModsPaint.Line(ctxStatic, font, shownLabel, ox + labelRect.X * s, oy + labelRect.CenterY * s);
            Tips.Clear();
            if (labelCut)
            {
                Tips.AddLine(font, shownLabel, labelRect.X * s, labelRect.CenterY * s, groupLabel);
            }
            if (hintRect.Height > 0 && hint.Length > 0)
            {
                CairoFont hintFont = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, note.TextColor);
                textUtil.AutobreakAndDrawMultilineTextAt(ctxStatic, hintFont, hint, ox + hintRect.X * s, oy + hintRect.Y * s, hintRect.Width * s);
            }
            UixColor rule = bar.BorderColor;
            double rw = Math.Max(1, bar.BorderWidth * s);
            ctxStatic.SetSourceRGBA(rule.R, rule.G, rule.B, rule.A);
            ctxStatic.Rectangle(UixPixel.RoundHalfUp(ox + divider.X * s), oy + divider.Y * s, rw, divider.Height * s);
            ctxStatic.Fill();
            if (bar.FillFrom.A > 0.001f || bar.FillTo.A > 0.001f)
            {
                ModsPaint.Fill(ctxStatic, bar with { BorderWidth = 0f }, ox + statusBar.X * s, oy + statusBar.Y * s, statusBar.Width * s, statusBar.Height * s);
            }
            ctxStatic.SetSourceRGBA(rule.R, rule.G, rule.B, rule.A);
            ctxStatic.Rectangle(ox + statusBar.X * s, UixPixel.RoundHalfUp(oy + statusBar.Y * s), statusBar.Width * s, rw);
            ctxStatic.Fill();
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    /// <summary>Hint text height (unscaled) for <paramref name="hint"/> wrapped to <paramref name="width"/> (main thread).</summary>
    public static double HintHeight(string hint, double width)
    {
        if (string.IsNullOrEmpty(hint) || width <= 0)
        {
            return 0;
        }
        UixTheme theme = MainMenuUi.Theme;
        CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, theme.Colors.TextMuted);
        return new TextDrawUtil().GetMultilineTextHeight(font, hint, width * ModsPaint.Scale) / ModsPaint.Scale;
    }
}

/// <summary>
/// The status bar text ("6 of 11 mods on · 1 update available · Profile 1 applied", <c>statusbar</c> text colour) and the live chip
/// counts: re-read a few times a second (a row's own switch rebuilds nothing), the text texture and the chip labels re-baked only when
/// they change.
/// </summary>
internal sealed class ModsStatusBar : UixPassiveElement
{
    private const float RefreshSeconds = 0.25f;

    private readonly UixTextTexture text;
    private readonly System.Func<(string Status, int[] Counts)> read;
    private readonly Action<int[]> applyCounts;
    private readonly ModsTextTips tips = new();
    private string shown = "";
    private bool shownCut;
    private float wait;

    public ModsStatusBar(ICoreClientAPI capi, ElementBounds bounds, System.Func<(string Status, int[] Counts)> read, Action<int[]> applyCounts)
        : base(capi, bounds)
    {
        this.read = read;
        this.applyCounts = applyCounts;
        text = new UixTextTexture(capi);
    }

    public override bool Focusable => false;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        shown = "";
        wait = 0;
    }

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (!ModsScreenState.Active(ModManagerLayout.Part) || !MainMenuUi.TryGetRuntime(api, out UixRuntime? rt))
        {
            return;
        }
        try
        {
            wait -= deltaTime;
            if (wait <= 0)
            {
                wait = RefreshSeconds;
                (string status, int[] counts) = read();
                applyCounts(counts);
                if (status != shown)
                {
                    shown = status;
                    UixTheme theme = rt.Theme;
                    CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.BodyWeight, UixColor.White);
                    text.Generate(ModsPaint.Elide(status, font, Bounds.InnerWidth, out shownCut), font);
                }
            }
            tips.Clear();
            if (text.IsEmpty)
            {
                // Nothing drawn: no tip to hover, but a tooltip this bar owns still has to hide.
                tips.Render(api, rt, 0, 0, false, deltaTime);
                return;
            }
            UixVisual bar = UixStyleRegistry.Resolve(UixStatusBarStyles.StatusBarClass, rt.Theme).Normal;
            float y = (float)(Bounds.absY + Bounds.OuterHeight / 2) - text.Height * 0.5f;
            text.Render((float)Bounds.absX, y, bar.TextColor.MultiplyAlpha(Math.Clamp(bar.Opacity, 0f, 1f)), UixZ.Base);
            if (shownCut)
            {
                tips.Add(Bounds.absX, y, text.Width, text.Height, shown);
            }
            tips.Render(api, rt, 0, 0, !UixPopups.IsBlocked(this, api.Input.MouseX, api.Input.MouseY), deltaTime);
        }
        catch (Exception ex)
        {
            ModsScreenState.Fail(ModManagerLayout.Part, ex);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        text.Dispose();
        tips.Release();
    }
}

/// <summary>
/// The rows' overflow menu: one invisible popup host for the whole list (BetterUIX popup look, <c>dropdown.menu</c> via the menu
/// panel), opened under a row's "more" button with that row's actions (BetterMods' card buttons). Added FIRST to the composer so a
/// press on the open menu reaches it before the list or the buttons under it.
/// </summary>
internal sealed class ModsRowMenu : UixPopupElement
{
    private UixRect anchor;
    private IReadOnlyList<Action?> actions = Array.Empty<Action?>();

    public ModsRowMenu(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixSelectionStyles.NavClass, listbox: false)
    {
        Placement = UixPopupPlacement.BottomEnd;
    }

    protected override UixRect PopupAnchor => anchor;

    public override string MouseOverCursor => null!;

    /// <summary>Opens the menu under <paramref name="anchorPx"/> (render px) with <paramref name="items"/> running <paramref name="run"/>.</summary>
    public void OpenFor(UixRect anchorPx, IReadOnlyList<UixMenuItem> items, IReadOnlyList<Action?> run)
    {
        ClosePopup();
        Panel.SetItems(items);
        Panel.Compose(CurrentTheme);
        actions = run;
        anchor = anchorPx;
        OpenPopup(UixListNavigation.First(Panel.Selectable));
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
    }

    protected override void OnRowActivated(int row)
    {
        ClosePopup();
        if (row >= 0 && row < actions.Count && actions[row] is { } action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                ModsScreenState.Logger.Error("[BetterUIX] Mods screen layout: a row action failed: {0}", ex);
            }
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        // The host has no trigger of its own: the rows draw their "more" buttons.
    }
}
