using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using EnumMouseButton = Vintagestory.API.Common.EnumMouseButton;

namespace BetterUIX.Vanilla.MainMenu.WorldsWindow;

/// <summary>A shape of one style class over the element's bounds (the hover text panel's background).</summary>
internal sealed class WorldsPanelElement : UixElement
{
    public WorldsPanelElement(ICoreClientAPI capi, ElementBounds bounds, string styleClass)
        : base(capi, bounds, styleClass)
    {
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime) => DrawShape(runtime, visual);
}

/// <summary>One mode tab of the window (icon, label, count).</summary>
internal sealed record WorldsTab(WorldsGlyph Glyph, string Label, string Count);

/// <summary>
/// The window shell, drawn first: the window surface (<c>card</c>: the converted in-game shells' card look; the playground's
/// <c>window</c> class has no C# registration), the compact title bar (title, hairline, close = Escape; no Movable switch on the menu),
/// the Singleplayer | Multiplayer underline tabs with counts (<c>mainmenu.worldtab</c> / <c>.active</c> on the
/// <c>mainmenu.worldtabs</c> hairline), the toolbar's count text and the public filter row's "Show" label. Presses on the close
/// icon or a tab are taken (<see cref="OnClose"/>, <see cref="OnTab"/>); everything else passes on to the elements above.
/// </summary>
internal sealed class WorldsShellElement : UixElement
{
    private const float TabGlyphSize = UixWorldsWindowLayout.TabGlyphSize;
    private const float TabInnerGap = UixWorldsWindowLayout.TabInnerGap;

    private readonly WorldsGlyphCache glyphs;
    private readonly UixTextTexture title;
    private readonly UixTextTexture count;
    private readonly UixTextTexture extraLabel;
    private readonly UixTextTexture[] tabLabels;
    private readonly UixTextTexture[] tabCounts;
    private readonly UixIconTexture closeIcon;
    private readonly WorldsTab[] tabs;
    private readonly AnimatedValue<float> closeHover = AnimatedValue.Float(0f);
    private readonly UixTextTips textTips;
    private UixRect[] tabRects;
    private string countText = "";
    private bool composed;

    /// <summary>
    /// Drawn before every other element of its composer, text fields included: Uix text fields draw at -0.01 (their chrome under their
    /// editor), so a background at the default 0 painted OVER the search / password / modal inputs (placeholder and icon nearly
    /// invisible, 2026-12-05). -0.1 like the library's own backgrounds (<c>UixCard</c>, <c>UixAlert</c>).
    /// </summary>
    public override double DrawOrder => -0.1;

    public WorldsShellElement(ICoreClientAPI capi, ElementBounds bounds, string titleText, IReadOnlyList<WorldsTab> tabs, int activeTab,
        UixWorldsShell shell)
        : base(capi, bounds, UixCardStyles.DefaultClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        TitleText = titleText;
        this.tabs = new List<WorldsTab>(tabs).ToArray();
        ActiveTab = activeTab;
        Shell = shell;
        title = new UixTextTexture(capi);
        count = new UixTextTexture(capi);
        extraLabel = new UixTextTexture(capi);
        closeIcon = new UixIconTexture(capi);
        textTips = new UixTextTips(capi);
        tabLabels = new UixTextTexture[this.tabs.Length];
        tabCounts = new UixTextTexture[this.tabs.Length];
        // The design widths until the labels are measured at compose.
        tabRects = UixWorldsWindowLayout.Tabs(shell.Tabs, new float[this.tabs.Length]);
        for (int i = 0; i < this.tabs.Length; i++)
        {
            tabLabels[i] = new UixTextTexture(capi);
            tabCounts[i] = new UixTextTexture(capi);
        }
    }

    public string TitleText { get; }

    public int ActiveTab { get; }

    public UixWorldsShell Shell { get; }

    /// <summary>Window-relative rect of the toolbar's count / summary text (unscaled).</summary>
    public UixRect CountRect { get; set; }

    /// <summary>Window-relative rect of the extra row's leading label (public filters' "Show"), unscaled; empty for none.</summary>
    public UixRect ExtraLabelRect { get; set; }

    public string ExtraLabelText { get; set; } = "";

    public Action? OnClose { get; set; }

    public Action<int>? OnTab { get; set; }

    /// <summary>The count / summary text of the toolbar (re-baked lazily).</summary>
    public string CountText
    {
        get => countText;
        set
        {
            value ??= "";
            if (value != countText)
            {
                countText = value;
                count.Dispose();
            }
        }
    }

    private UixRect TabRect(int i) => tabRects[i];

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = UixRuntime.Current?.Theme ?? MainMenuUi.Theme;
        title.Generate(TitleText, UixTitleBar.TitleFont(theme));
        closeIcon.Generate(UixIcon.Close, UixCloseButtonStyles.IconSize);
        CairoFont tabFont = WorldsFonts.Tab(theme);
        CairoFont small = UixFonts.Create(theme.Typography, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight); // xs (TY-02; was 11)
        float scale = GuiScale;
        float side = theme.Spacing.Get(3);
        // Each tab is as wide as its content measured at the drawn font (the player's UI font weight included; at least the design
        // width), so a heavier weight widens the tabs instead of cutting "Singleplayer"; squeezed only when the strip cannot hold them.
        var contentWidths = new float[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            tabCounts[i].Generate(tabs[i].Count, small);
            float labelW = (float)UixTextTexture.Measure(tabs[i].Label, tabFont).Width / scale;
            contentWidths[i] = UixWorldsWindowLayout.TabContentWidth(side, labelW, tabCounts[i].IsEmpty ? 0f : tabCounts[i].Width / scale);
        }
        tabRects = UixWorldsWindowLayout.Tabs(Shell.Tabs, contentWidths);
        for (int i = 0; i < tabs.Length; i++)
        {
            // TY-06: only a squeezed tab ellipsizes its label (side padding space-3, glyph, count pill), with its full text on hover.
            float countW = tabCounts[i].IsEmpty ? 0f : tabCounts[i].Width + UixWorldsWindowLayout.TabCountPadding * scale + TabInnerGap * scale;
            float room = (tabRects[i].Width - 2f * side - TabGlyphSize - TabInnerGap) * scale - countW;
            // + 0.5 device px: the tab width was rounded up from this very measurement, so float noise never cuts a label that fits.
            tabLabels[i].Generate(WorldsFonts.Fit(tabs[i].Label, tabFont, room + 0.5f), tabFont);
        }
        composed = true;
    }

    private UixRect Screen(UixRect r)
    {
        float s = GuiScale;
        return new UixRect((float)Bounds.renderX + r.X * s, (float)Bounds.renderY + r.Y * s, r.Width * s, r.Height * s);
    }

    private UixRect CloseRect() => UixWorldMapFrameLayout.CloseIconRect(Bounds.OuterWidth, GuiScale).Offset((float)Bounds.renderX, (float)Bounds.renderY);

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button != EnumMouseButton.Left)
        {
            return;
        }
        // Same padded hit as the hover (ST-03, D27).
        if (Contains(UixThemedDialogTitleBar.CloseHit(CloseRect(), GuiScale), args.X, args.Y))
        {
            args.Handled = true;
            api.Gui.PlaySound("menubutton_press");
            OnClose?.Invoke();
            return;
        }
        for (int i = 0; i < tabs.Length; i++)
        {
            if (Contains(Screen(TabRect(i)), args.X, args.Y))
            {
                args.Handled = true;
                if (i != ActiveTab)
                {
                    api.Gui.PlaySound("menubutton_press");
                    OnTab?.Invoke(i);
                }
                return;
            }
        }
    }

    private static bool Contains(UixRect r, int x, int y) => x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        float opacity = visual.Opacity;
        DrawShape(runtime, visual);
        if (!composed)
        {
            return;
        }
        textTips.Clear();

        // Title bar: title, hairline, close.
        UixRect bar = Screen(Shell.TitleBar);
        float thickness = UixPixel.Line(1f, scale);
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(bar.X + scale, bar.Bottom - thickness, bar.Width - 2f * scale, thickness),
            UixFeedbackStyles.DividerColor(theme), 0f) with { Opacity = opacity }, ZDepth);
        title.Render(bar.X + UixModalLayout.TitlePaddingLeft * scale, UixPixel.RoundHalfUp(bar.Y + (bar.Height - thickness - title.Height) * 0.5f),
            c.Text.MultiplyAlpha(opacity), ZDepth);
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        UixRect close = CloseRect();
        Func<float, float> easing = UixEasing.Resolve(theme.Motion.EasingStandard);
        closeHover.AnimateTo(IsPointerOver(mx, my) && Contains(UixThemedDialogTitleBar.CloseHit(close, scale), mx, my) ? 1f : 0f,
            theme.Motion.Seconds(UixDuration.Fast), easing);
        closeHover.Update(deltaTime);
        // The shared compact close recipe (button.close, CO-01 / ST-03): neutral hover, hit padded to 24.
        UixThemedDialogTitleBar.DrawCloseButton(runtime, closeIcon, close, closeHover.Value, 0f, opacity, theme, scale, ZDepth);

        // Mode tabs on the strip's hairline.
        UixRect strip = Screen(Shell.Tabs);
        UixVisual stripVisual = UixStyleRegistry.Resolve(UixMainMenuStyles.WorldTabsClass, theme).Normal;
        runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(strip.X, strip.Bottom - thickness, strip.Width, thickness),
            stripVisual.BorderColor, 0f) with { Opacity = opacity }, ZDepth);
        for (int i = 0; i < tabs.Length; i++)
        {
            bool active = i == ActiveTab;
            UixRect tab = Screen(TabRect(i));
            bool hovered = !active && IsPointerOver(mx, my) && Contains(tab, mx, my);
            UixStateStyles styles = UixStyleRegistry.Resolve(active ? UixMainMenuStyles.WorldTabActiveClass : UixMainMenuStyles.WorldTabClass, theme);
            UixVisual v = hovered ? styles.Hover : styles.Normal;
            float o = Math.Clamp(v.Opacity, 0f, 1f) * opacity;
            float radius = v.Radius * scale;
            tab = UixPixel.Snap(tab);
            runtime.Shapes.Draw(new UixShapeStyle
            {
                Rect = tab,
                Radii = new UixCornerRadii(radius, radius, 0f, 0f),
                FillFrom = v.FillFrom,
                FillTo = v.FillTo,
                Opacity = o,
            }, ZDepth);
            if (active && v.BorderColor.A > 0f && v.BorderWidth > 0f)
            {
                float ind = UixPixel.Line(v.BorderWidth, scale);
                runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(tab.X, tab.Bottom - ind, tab.Width, ind), v.BorderColor, 0f) with { Opacity = o }, ZDepth);
            }
            UixColor text = v.TextColor.MultiplyAlpha(o);
            float countW = tabCounts[i].IsEmpty ? 0f : tabCounts[i].Width + UixWorldsWindowLayout.TabCountPadding * scale;
            float contentW = TabGlyphSize * scale + TabInnerGap * scale + tabLabels[i].Width + (countW > 0f ? TabInnerGap * scale + countW : 0f);
            float x = UixPixel.RoundHalfUp(tab.CenterX - contentW * 0.5f);
            glyphs.Draw(tabs[i].Glyph, TabGlyphSize, x + TabGlyphSize * scale * 0.5f, tab.CenterY, text, ZDepth);
            x += (TabGlyphSize + TabInnerGap) * scale;
            tabLabels[i].Render(x, UixPixel.RoundHalfUp(tab.CenterY - tabLabels[i].Height * 0.5f), text, ZDepth);
            textTips.AddCut(tabLabels[i], x, UixPixel.RoundHalfUp(tab.CenterY - tabLabels[i].Height * 0.5f), tabs[i].Label);
            x += tabLabels[i].Width + TabInnerGap * scale;
            if (countW > 0f)
            {
                // A small count pill (the playground's .uix-tab__count).
                float h = 16f * scale;
                var pill = new UixRect(x, UixPixel.RoundHalfUp(tab.CenterY - h * 0.5f), countW, h);
                // CL-03: the pill is the worlds.tab.count class (style documents apply).
                UixVisual count = UixStyleRegistry.Resolve(UixWorldsStyles.TabCountClass, theme).Normal;
                runtime.Shapes.Draw(count.ToShapeStyle(pill, theme, scale) with { Opacity = count.Opacity * o }, ZDepth);
                tabCounts[i].Render(UixPixel.RoundHalfUp(pill.CenterX - tabCounts[i].Width * 0.5f), UixPixel.RoundHalfUp(pill.CenterY - tabCounts[i].Height * 0.5f),
                    count.TextColor.MultiplyAlpha(o), ZDepth);
            }
        }

        // Toolbar count / summary and the extra row's label.
        if (CountRect.Width > 0f && countText.Length > 0)
        {
            if (count.IsEmpty)
            {
                CairoFont font = WorldsFonts.Body(theme);
                count.Generate(WorldsFonts.Fit(countText, font, CountRect.Width * scale), font);
            }
            UixRect r = Screen(CountRect);
            count.Render(r.X, UixPixel.RoundHalfUp(r.CenterY - count.Height * 0.5f), c.TextMuted.MultiplyAlpha(opacity), ZDepth);
            textTips.AddCut(count, r.X, UixPixel.RoundHalfUp(r.CenterY - count.Height * 0.5f), countText);
        }
        if (ExtraLabelRect.Width > 0f && ExtraLabelText.Length > 0)
        {
            if (extraLabel.IsEmpty)
            {
                // TY-06: the "Show" label is sized to its text by the screen (at least 60); a cap ellipsizes it with a tooltip.
                CairoFont font = WorldsFonts.Body(theme);
                extraLabel.Generate(WorldsFonts.Fit(ExtraLabelText, font, ExtraLabelRect.Width * scale), font);
            }
            UixRect r = Screen(ExtraLabelRect);
            extraLabel.Render(r.X, UixPixel.RoundHalfUp(r.CenterY - extraLabel.Height * 0.5f), c.TextMuted.MultiplyAlpha(opacity), ZDepth);
            textTips.AddCut(extraLabel, r.X, UixPixel.RoundHalfUp(r.CenterY - extraLabel.Height * 0.5f), ExtraLabelText);
        }
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        title.Dispose();
        count.Dispose();
        extraLabel.Dispose();
        closeIcon.Dispose();
        textTips.Dispose();
        foreach (UixTextTexture t in tabLabels)
        {
            t.Dispose();
        }
        foreach (UixTextTexture t in tabCounts)
        {
            t.Dispose();
        }
    }
}

/// <summary>A label / value line of the public server detail panel.</summary>
internal sealed record WorldsDetailLine(string Label, string Value, bool Warning = false, bool Small = false);

/// <summary>What the public server detail panel shows (vanilla GuiScreenPublicServerView merged into the browser).</summary>
internal sealed record WorldsDetailModel(string Name, bool NeedsPassword, string PasswordLabel, IReadOnlyList<WorldsDetailLine> Lines);

/// <summary>
/// The public browser's detail panel (<c>panel</c>): the server name, room for the password field (a real text input placed by
/// the screen at <see cref="PasswordFieldTop"/>), then vanilla's server view lines (description, playstyle, online,
/// configuration, version, mods). Without a selection it shows a centred hint. Content below the panel is clipped.
/// </summary>
internal sealed class WorldsDetailElement : UixElement
{
    public const float Padding = UixWorldsPublicLayout.DetailPanelPadding;
    public const float Gap = UixWorldsPublicLayout.DetailPanelGap;
    public const float LabelGap = UixWorldsPublicLayout.DetailPanelLabelGap;

    private readonly WorldsGlyphCache glyphs;
    private readonly List<(UixTextTexture Label, UixTextTexture Value, WorldsDetailLine Line)> lines = new();
    private readonly UixTextTexture name;
    private readonly UixTextTexture passwordLabel;
    private readonly UixTextTexture hint;
    private readonly UixTextTips textTips;
    private WorldsDetailModel? model;
    private string hintText = "";
    private bool dirty = true;

    /// <summary>
    /// Drawn before every other element of its composer, text fields included: Uix text fields draw at -0.01 (their chrome under their
    /// editor), so a background at the default 0 painted OVER the search / password / modal inputs (placeholder and icon nearly
    /// invisible, 2026-12-05). -0.1 like the library's own backgrounds (<c>UixCard</c>, <c>UixAlert</c>).
    /// </summary>
    public override double DrawOrder => -0.1;

    public WorldsDetailElement(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds, UixFeedbackStyles.PanelClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        name = new UixTextTexture(capi);
        passwordLabel = new UixTextTexture(capi);
        hint = new UixTextTexture(capi);
        textTips = new UixTextTips(capi);
    }

    public void SetModel(WorldsDetailModel? value, string emptyHint)
    {
        model = value;
        hintText = emptyHint ?? "";
        dirty = true;
    }

    /// <summary>Panel-relative top of the password field (unscaled) for a theme: under the name and the field's label.</summary>
    public static float PasswordFieldTop(UixTheme theme)
    {
        float scale = GuiScale;
        float nameH = UixTextTexture.Measure("Ag", WorldsFonts.Title(theme)).Height / scale;
        float labelH = UixTextTexture.Measure("Ag", WorldsFonts.Body(theme)).Height / scale;
        return Padding + nameH + Gap + labelH + LabelGap;
    }

    /// <summary>Height of the password field (the md input).</summary>
    public static float PasswordFieldHeight(UixTheme theme) => UixFormMetrics.Input(UixInputSize.Md, theme).Height;

    private void Generate(UixTheme theme)
    {
        dirty = false;
        float scale = GuiScale;
        float innerW = Math.Max(10f, (float)Bounds.fixedWidth - 2f * Padding) * scale;
        foreach ((UixTextTexture l, UixTextTexture v, _) in lines)
        {
            l.Dispose();
            v.Dispose();
        }
        lines.Clear();
        name.Dispose();
        passwordLabel.Dispose();
        hint.Dispose();
        if (model is null)
        {
            if (hintText.Length > 0)
            {
                hint.Generate(hintText, WorldsFonts.Body(theme), (int)innerW);
            }
            return;
        }
        CairoFont title = WorldsFonts.Title(theme);
        name.Generate(WorldsFonts.Fit(model.Name, title, innerW), title);
        CairoFont body = WorldsFonts.Body(theme);
        CairoFont small = WorldsFonts.Small(theme);
        if (model.NeedsPassword)
        {
            passwordLabel.Generate(model.PasswordLabel, body);
        }
        foreach (WorldsDetailLine line in model.Lines)
        {
            var l = new UixTextTexture(api);
            l.Generate(line.Label, body);
            var v = new UixTextTexture(api);
            v.Generate(line.Value, line.Small ? small : body, (int)innerW);
            lines.Add((l, v, line));
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        if (dirty)
        {
            Generate(theme);
        }
        DrawShape(runtime, visual);
        float scale = GuiScale;
        UixRect rect = LayoutRect;
        float opacity = visual.Opacity;
        textTips.Clear();
        if (model is null)
        {
            glyphs.Draw(WorldsGlyphs.Globe, 28f, rect.CenterX, rect.CenterY - 24f * scale, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
            if (!hint.IsEmpty)
            {
                hint.Render(UixPixel.RoundHalfUp(rect.CenterX - hint.Width * 0.5f), rect.CenterY, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
            }
            RenderTextTips(runtime, deltaTime);
            return;
        }
        UixScissor.Push(api, rect.Inflate(-1f));
        try
        {
            float x = rect.X + Padding * scale;
            float y = rect.Y + Padding * scale;
            name.Render(x, y, c.Text.MultiplyAlpha(opacity), ZDepth);
            // TY-06: an ellipsized server name shows its full text on hover (hit rect = the drawn name).
            textTips.AddCut(name, x, y, model.Name);
            if (model.NeedsPassword)
            {
                float top = rect.Y + Padding * scale + name.Height + Gap * scale;
                passwordLabel.Render(x, top, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
                y = rect.Y + (PasswordFieldTop(theme) + PasswordFieldHeight(theme) + Gap) * scale;
            }
            else
            {
                y += name.Height + Gap * scale;
            }
            foreach ((UixTextTexture label, UixTextTexture value, WorldsDetailLine line) in lines)
            {
                label.Render(x, y, c.TextMuted.MultiplyAlpha(opacity), ZDepth);
                y += label.Height + 2f * scale;
                value.Render(x, y, (line.Warning ? c.Warning : line.Small ? c.TextMuted : c.Text).MultiplyAlpha(opacity), ZDepth);
                y += value.Height + Gap * scale * 0.8f;
                if (y > rect.Bottom)
                {
                    break;
                }
            }
        }
        finally
        {
            UixScissor.Pop(api);
        }
        RenderTextTips(runtime, deltaTime);
    }

    private void RenderTextTips(UixRuntime runtime, float deltaTime)
    {
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        name.Dispose();
        passwordLabel.Dispose();
        hint.Dispose();
        textTips.Dispose();
        foreach ((UixTextTexture l, UixTextTexture v, _) in lines)
        {
            l.Dispose();
            v.Dispose();
        }
        lines.Clear();
    }
}

/// <summary>A text block of a modal card: label (form row) or paragraph, at a card-relative position (unscaled).</summary>
internal sealed record WorldsModalText(string Text, UixRect Rect, bool Muted = false, bool Danger = false, bool Small = false);

/// <summary>
/// The modal layer of the window: the <c>worlds.scrim</c> over the window below its title bar and the dialog card
/// (<c>card.raised</c>; the playground's <c>dialog</c> class has no C# registration) with its title (and glyph), paragraphs,
/// form labels and the error line. The inputs and buttons are real Uix elements the screen adds on top. Presses anywhere on the
/// scrim are swallowed (a modal), so nothing underneath reacts.
/// </summary>
internal sealed class WorldsModalElement : UixElement
{
    private readonly WorldsGlyphCache glyphs;
    private readonly UixTextTexture titleText;
    private readonly List<(UixTextTexture Texture, WorldsModalText Text)> texts = new();
    private readonly UixRect scrim;
    private readonly UixRect card;
    private readonly string title;
    private readonly WorldsGlyph? glyph;
    private readonly IReadOnlyList<WorldsModalText> blocks;
    private readonly float bodyBottom;
    private bool composed;

    /// <summary>
    /// Drawn before every other element of its composer, text fields included: Uix text fields draw at -0.01 (their chrome under their
    /// editor), so a background at the default 0 painted OVER the search / password / modal inputs (placeholder and icon nearly
    /// invisible, 2026-12-05). -0.1 like the library's own backgrounds (<c>UixCard</c>, <c>UixAlert</c>).
    /// </summary>
    public override double DrawOrder => -0.1;

    /// <param name="bodyBottom">
    /// Card-relative bottom of the body (the footer's top): text blocks are clipped above it, so a card clamped to the scrim
    /// (<see cref="UixWorldsModalLayout.Card"/>, SP-05) never draws text over its buttons. Infinity = no clip.
    /// </param>
    public WorldsModalElement(ICoreClientAPI capi, ElementBounds bounds, UixRect scrim, UixRect card, string title, WorldsGlyph? glyph,
        IReadOnlyList<WorldsModalText> blocks, float bodyBottom = float.PositiveInfinity)
        : base(capi, bounds, UixWorldsStyles.ScrimClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        titleText = new UixTextTexture(capi);
        this.scrim = scrim;
        this.card = card;
        this.title = title;
        this.glyph = glyph;
        this.blocks = blocks;
        this.bodyBottom = bodyBottom;
    }

    /// <summary>Card-relative top of the first row under the title (unscaled).</summary>
    public static float BodyTop(UixTheme theme)
        => UixWorldsModalLayout.Padding + UixTextTexture.Measure("Ag", UixTitleBar.TitleFont(theme)).Height / GuiScale + UixWorldsModalLayout.RowGap;

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        UixTheme theme = UixRuntime.Current?.Theme ?? MainMenuUi.Theme;
        float scale = GuiScale;
        titleText.Generate(title, UixTitleBar.TitleFont(theme));
        foreach (WorldsModalText block in blocks)
        {
            var t = new UixTextTexture(api);
            CairoFont font = block.Small ? WorldsFonts.Small(theme) : WorldsFonts.Body(theme);
            t.Generate(block.Text, font, (int)(block.Rect.Width * scale));
            texts.Add((t, block));
        }
        composed = true;
    }

    /// <summary>Unscaled height of <paramref name="text"/> wrapped at <paramref name="width"/>.</summary>
    public static float MeasureHeight(string text, float width, UixTheme theme, bool small = false)
    {
        float scale = GuiScale;
        if (string.IsNullOrEmpty(text))
        {
            return 0f;
        }
        return UixTextTexture.Measure(text, small ? WorldsFonts.Small(theme) : WorldsFonts.Body(theme), (int)(width * scale)).Height / scale;
    }

    private UixRect Screen(UixRect r)
    {
        float s = GuiScale;
        return new UixRect((float)Bounds.renderX + r.X * s, (float)Bounds.renderY + r.Y * s, r.Width * s, r.Height * s);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        // Nothing under the scrim reacts. The composer delivers presses in insertion order (this element first), so presses inside
        // the card are left for the card's inputs and buttons.
        UixRect s = Screen(scrim);
        UixRect c = Screen(card);
        bool inCard = args.X >= c.X && args.X < c.Right && args.Y >= c.Y && args.Y < c.Bottom;
        if (!inCard && args.X >= s.X && args.X < s.Right && args.Y >= s.Y && args.Y < s.Bottom)
        {
            args.Handled = true;
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        float opacity = visual.Opacity;
        UixRect s = Screen(scrim);
        float r = theme.Radii.Lg * scale;
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(s),
            Radii = new UixCornerRadii(0f, 0f, r, r),
            FillFrom = visual.FillFrom,
            FillTo = visual.FillTo,
            Opacity = opacity,
        }, ZDepth);
        UixVisual cardVisual = UixStyleRegistry.Resolve(UixCardStyles.RaisedClass, theme).Normal;
        UixRect cr = Screen(card);
        runtime.Shapes.Draw(cardVisual.ToShapeStyle(cr, theme, scale) with { Opacity = cardVisual.Opacity * opacity }, ZDepth);
        if (!composed)
        {
            return;
        }
        float x = cr.X + UixWorldsModalLayout.Padding * scale;
        float y = cr.Y + UixWorldsModalLayout.Padding * scale;
        if (glyph is { } g)
        {
            glyphs.Draw(g, 18f, x + 9f * scale, y + titleText.Height * 0.5f, c.Text.MultiplyAlpha(opacity), ZDepth);
            x += 26f * scale;
        }
        titleText.Render(x, y, c.Text.MultiplyAlpha(opacity), ZDepth);
        bool clip = float.IsFinite(bodyBottom);
        if (clip)
        {
            UixScissor.Push(api, Screen(new UixRect(card.X, card.Y, card.Width, Math.Max(0f, bodyBottom))));
        }
        try
        {
            foreach ((UixTextTexture texture, WorldsModalText block) in texts)
            {
                UixRect br = Screen(new UixRect(card.X + block.Rect.X, card.Y + block.Rect.Y, block.Rect.Width, block.Rect.Height));
                UixColor color = block.Danger ? UixStyleRegistry.Resolve(UixWorldsStyles.ModalErrorClass, theme).Normal.TextColor : block.Muted ? c.TextMuted : c.Text;
                float ty = block.Rect.Height > 0f ? UixPixel.RoundHalfUp(br.CenterY - texture.Height * 0.5f) : br.Y;
                float tx = br.X;
                if (block.Danger)
                {
                    glyphs.Draw(WorldsGlyph.Of(UixIcon.XCircle), 14f, tx + 7f * scale, ty + texture.Height * 0.5f, color.MultiplyAlpha(opacity), ZDepth);
                    tx += 20f * scale;
                }
                texture.Render(tx, ty, color.MultiplyAlpha(opacity), ZDepth);
            }
        }
        finally
        {
            if (clip)
            {
                UixScissor.Pop(api);
            }
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        titleText.Dispose();
        foreach ((UixTextTexture t, _) in texts)
        {
            t.Dispose();
        }
        texts.Clear();
    }
}
