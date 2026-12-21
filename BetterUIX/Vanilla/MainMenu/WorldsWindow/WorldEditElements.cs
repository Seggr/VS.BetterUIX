using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>Fonts of the world edit screens (theme typography, like the playground mock).</summary>
internal static class WorldEditFonts
{
    /// <summary>Settings row label (the settings window's label: base size, button weight).</summary>
    public static CairoFont Label(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Base, theme.Typography.ButtonWeight);

    /// <summary>Section header (heading face, small size).</summary>
    public static CairoFont Section(UixTheme theme) => UixFonts.Create(theme.Typography, theme.Typography.Sizes.Sm, theme.Typography.HeadingWeight);

    /// <summary>Unscaled height of a settings row's text block: the label (one line) and the wrapped description.</summary>
    public static float RowTextHeight(string label, string? description, float width, UixTheme theme)
    {
        float scale = MainMenuUi.GuiScale;
        float h = (float)UixTextTexture.Measure(string.IsNullOrEmpty(label) ? "Ag" : label, Label(theme)).Height / scale;
        if (!string.IsNullOrEmpty(description))
        {
            h += WorldEditRowElement.DescriptionGap
                + (float)UixTextTexture.Measure(description, WorldsFonts.Body(theme), Math.Max(1, (int)(width * scale))).Height / scale;
        }
        return MathF.Ceiling(h);
    }
}

/// <summary>
/// The header row in the Worlds window's tab strip slot (<c>worldedit.header</c>): the hairline under it, the screen title and a
/// right-aligned muted context (world / file name / playstyle) with an optional compact badge (e.g. "Unsaved changes") and lock
/// glyph. The back button is a real Uix button the view adds on top. Drawn behind the other elements.
/// </summary>
internal sealed class WorldEditHeaderElement : UixElement
{
    private readonly WorldsGlyphCache glyphs;
    private readonly UixTextTexture title;
    private readonly UixTextTexture context;
    private readonly UixWorldEditShell shell;
    private readonly UixTextTips textTips;
    private WorldsBadge? badge;
    private string contextText = "";
    private bool dirty = true;

    public override double DrawOrder => -0.05;

    public WorldEditHeaderElement(ICoreClientAPI capi, ElementBounds bounds, UixWorldEditShell shell, string titleText)
        : base(capi, bounds, UixWorldEditStyles.HeaderClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        title = new UixTextTexture(capi);
        context = new UixTextTexture(capi);
        textTips = new UixTextTips(capi);
        this.shell = shell;
        TitleText = titleText ?? "";
    }

    public string TitleText { get; }

    /// <summary>Shows the lock glyph before the context text (existing world on Customize).</summary>
    public bool ContextLock { get; set; }

    /// <summary>The muted context text (re-baked lazily when it changes, e.g. while typing a world name).</summary>
    public string ContextText
    {
        get => contextText;
        set
        {
            value ??= "";
            if (value != contextText)
            {
                contextText = value;
                dirty = true;
            }
        }
    }

    public void SetBadge(string? label, UixBadgeVariant variant)
    {
        badge?.Dispose();
        badge = string.IsNullOrEmpty(label) ? null : new WorldsBadge(api, label, variant, null);
        dirty = true;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        dirty = true;
    }

    private UixRect Screen(UixRect r)
    {
        float s = GuiScale;
        return new UixRect((float)Bounds.renderX + r.X * s, (float)Bounds.renderY + r.Y * s, r.Width * s, r.Height * s);
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixColorTokens c = theme.Colors;
        float scale = GuiScale;
        float opacity = visual.Opacity;
        if (dirty)
        {
            dirty = false;
            UixRect t = Screen(shell.Title);
            CairoFont titleFont = WorldsFonts.Title(theme);
            title.Generate(WorldsFonts.Fit(TitleText, titleFont, t.Width), titleFont);
            badge?.Generate(theme);
            UixRect ctx = Screen(shell.Context);
            float reserved = (badge?.Width(scale) ?? 0f) + (badge is null ? 0f : UixWorldsListLayout.BadgeGap * scale)
                + (ContextLock ? UixWorldEditLayout.LockLead * scale : 0f);
            CairoFont body = WorldsFonts.Body(theme);
            if (contextText.Length > 0)
            {
                context.Generate(WorldsFonts.Fit(contextText, body, Math.Max(0f, ctx.Width - reserved)), body);
            }
            else
            {
                context.Dispose();
            }
        }

        // Hairline under the row (the tab strip's place).
        UixRect header = Screen(shell.Header);
        float thickness = UixPixel.Line(1f, scale);
        if (visual.BorderColor.A > 0f)
        {
            runtime.Shapes.Draw(UixShapeStyle.Solid(new UixRect(header.X, header.Bottom - thickness, header.Width, thickness), visual.BorderColor, 0f)
                with { Opacity = opacity }, ZDepth);
        }
        UixRect tr = Screen(shell.Title);
        // TY-06: an ellipsized title / context shows its full text on hover (hit rect = the drawn text).
        textTips.Clear();
        if (!title.IsEmpty)
        {
            title.Render(tr.X, UixPixel.RoundHalfUp(tr.CenterY - title.Height * 0.5f), visual.TextColor.MultiplyAlpha(opacity), ZDepth);
            textTips.AddCut(title, tr.X, UixPixel.RoundHalfUp(tr.CenterY - title.Height * 0.5f), TitleText);
        }
        UixRect cr = Screen(shell.Context);
        float x = cr.Right;
        UixColor muted = c.TextMuted.MultiplyAlpha(opacity);
        if (!context.IsEmpty)
        {
            x -= context.Width;
            context.Render(x, UixPixel.RoundHalfUp(cr.CenterY - context.Height * 0.5f), muted, ZDepth);
            textTips.AddCut(context, x, UixPixel.RoundHalfUp(cr.CenterY - context.Height * 0.5f), contextText);
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
        if (ContextLock)
        {
            x -= UixWorldEditLayout.ContextLockLead * scale;
            glyphs.Draw(WorldsGlyphs.Lock, UixWorldEditLayout.LockGlyphSize, x + UixWorldEditLayout.LockGlyphCenterX * scale, cr.CenterY, muted, ZDepth);
        }
        if (badge is not null)
        {
            x -= badge.Width(scale) + UixWorldsListLayout.BadgeGap * scale;
            badge.Draw(runtime, glyphs, x, cr.CenterY, opacity, ZDepth);
        }
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        title.Dispose();
        context.Dispose();
        badge?.Dispose();
        textTips.Dispose();
    }
}

/// <summary>A single line of text in a style class's text colour (section headers: <c>worldedit.section</c>), with an optional muted aside after it.</summary>
internal sealed class WorldEditTextElement : UixElement
{
    private readonly UixTextTexture text;
    private readonly UixTextTexture aside;
    private readonly UixTextTips textTips;
    private readonly Func<UixTheme, CairoFont> font;
    private string value;
    private string asideText;
    private bool dirty = true;

    public WorldEditTextElement(ICoreClientAPI capi, ElementBounds bounds, string styleClass, string text, Func<UixTheme, CairoFont> font, string? aside = null)
        : base(capi, bounds, styleClass)
    {
        this.text = new UixTextTexture(capi);
        this.aside = new UixTextTexture(capi);
        textTips = new UixTextTips(capi);
        this.font = font;
        value = text ?? "";
        asideText = aside ?? "";
    }

    /// <summary>Align the text to the bottom of the bounds (section headers sit on the row below them).</summary>
    public bool AlignBottom { get; init; }

    public string Aside
    {
        get => asideText;
        set
        {
            value ??= "";
            if (value != asideText)
            {
                asideText = value;
                dirty = true;
            }
        }
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        dirty = true;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        UixRect r = LayoutRect;
        float scale = GuiScale;
        if (dirty)
        {
            dirty = false;
            CairoFont f = font(theme);
            text.Generate(WorldsFonts.Fit(value, f, r.Width), f);
            if (asideText.Length > 0)
            {
                CairoFont small = WorldsFonts.Small(theme);
                aside.Generate(WorldsFonts.Fit(asideText, small,
                    Math.Max(0f, r.Width - text.Width - (UixWorldEditLayout.AsideGap + UixWorldEditLayout.AsideEndMargin) * scale)), small);
            }
            else
            {
                aside.Dispose();
            }
        }
        float opacity = visual.Opacity;
        textTips.Clear();
        if (!text.IsEmpty)
        {
            float y = AlignBottom ? r.Bottom - text.Height - UixWorldEditLayout.TextBottomInset * scale : UixPixel.RoundHalfUp(r.CenterY - text.Height * 0.5f);
            text.Render(r.X, UixPixel.RoundHalfUp(y), visual.TextColor.MultiplyAlpha(opacity), ZDepth);
            // TY-06: an ellipsized text / aside shows its full text on hover (hit rect = the drawn text).
            textTips.AddCut(text, r.X, UixPixel.RoundHalfUp(y), value);
            if (!aside.IsEmpty)
            {
                float ay = AlignBottom ? r.Bottom - aside.Height - UixWorldEditLayout.TextBottomInset * scale : UixPixel.RoundHalfUp(r.CenterY - aside.Height * 0.5f);
                float ax = r.X + text.Width + UixWorldEditLayout.AsideGap * scale;
                aside.Render(ax, UixPixel.RoundHalfUp(ay), theme.Colors.TextMuted.MultiplyAlpha(opacity), ZDepth);
                textTips.AddCut(aside, ax, UixPixel.RoundHalfUp(ay), asideText);
            }
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        text.Dispose();
        aside.Dispose();
        textTips.Dispose();
    }
}

/// <summary>
/// One settings row (<c>worldedit.row</c> / <c>.disabled</c> / <c>.mod</c>): the hover fill over the whole row, the label (style text
/// colour; a lock glyph before it on locked rows, the adding mod's name as a badge after it) and the short description (muted,
/// wrapped) in the text rect. The control is a real Uix element the view adds on top. Never takes presses. The row's one tooltip
/// (TY-06): with <see cref="Help"/> the whole text rect shows the help text (prefixed by the full label when the label is ellipsized);
/// without, an ellipsized label shows its full text over the drawn label.
/// </summary>
internal sealed class WorldEditRowElement : UixElement
{
    public const float DescriptionGap = 2f;

    private readonly WorldsGlyphCache glyphs;
    private readonly UixTextTexture label;
    private readonly UixTextTexture description;
    private readonly UixTextTips textTips;
    private readonly WorldsBadge? modBadge;
    private readonly UixRect textRect;
    private readonly string labelText;
    private readonly string? descriptionText;
    private readonly bool locked;
    private bool dirty = true;

    public override double DrawOrder => -0.05;

    protected override bool TracksHover => true;

    /// <param name="textRect">The label / description block relative to the row (unscaled).</param>
    public WorldEditRowElement(ICoreClientAPI capi, ElementBounds bounds, string styleClass, UixRect textRect, string label, string? description,
        bool locked, string? modName)
        : base(capi, bounds, styleClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        this.label = new UixTextTexture(capi);
        this.description = new UixTextTexture(capi);
        textTips = new UixTextTips(capi);
        this.textRect = textRect;
        labelText = label ?? "";
        descriptionText = description;
        this.locked = locked;
        modBadge = string.IsNullOrEmpty(modName) ? null : new WorldsBadge(capi, modName, UixBadgeVariant.Outline, null);
    }

    /// <summary>The setting's help text, shown on hover over the row's text rect (null for none).</summary>
    public string? Help { get; init; }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        dirty = true;
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        UixRect r = LayoutRect;
        textTips.Clear();
        var t = new UixRect(r.X + textRect.X * scale, r.Y + textRect.Y * scale, textRect.Width * scale, textRect.Height * scale);
        float lead = locked ? UixWorldEditLayout.LockLead * scale : 0f;
        if (dirty)
        {
            dirty = false;
            modBadge?.Generate(theme);
            float badgeW = modBadge is null ? 0f : modBadge.Width(scale) + UixWorldsListLayout.BadgeGap * scale;
            CairoFont lf = WorldEditFonts.Label(theme);
            label.Generate(WorldsFonts.Fit(labelText, lf, Math.Max(0f, t.Width - lead - badgeW)), lf);
            if (!string.IsNullOrEmpty(descriptionText))
            {
                description.Generate(descriptionText, WorldsFonts.Body(theme), Math.Max(1, (int)t.Width));
            }
        }
        DrawShape(runtime, visual);
        float opacity = visual.Opacity;
        UixColor labelColor = visual.TextColor.MultiplyAlpha(opacity);
        float y = t.Y;
        if (locked)
        {
            glyphs.Draw(WorldsGlyphs.Lock, UixWorldEditLayout.LockGlyphSize, t.X + UixWorldEditLayout.LockGlyphCenterX * scale,
                y + Math.Max(label.Height, UixWorldEditLayout.LockMinLineHeight * scale) * 0.5f, labelColor, ZDepth);
        }
        string? cutLabel = UixTextFit.TooltipFor(labelText, label.Text);
        if (!string.IsNullOrEmpty(Help))
        {
            textTips.Add(t, cutLabel is null ? Help : cutLabel + "\n" + Help);
        }
        if (!label.IsEmpty)
        {
            label.Render(t.X + lead, y, labelColor, ZDepth);
            if (string.IsNullOrEmpty(Help))
            {
                textTips.AddCut(label, t.X + lead, y, labelText);
            }
            if (modBadge is not null)
            {
                modBadge.Draw(runtime, glyphs, t.X + lead + label.Width + UixWorldsListLayout.BadgeGap * scale, y + label.Height * 0.5f, opacity, ZDepth);
            }
            y += label.Height + DescriptionGap * scale;
        }
        if (!description.IsEmpty)
        {
            // Locked rows dim their whole text block (vanilla dims the label to 0.5).
            float dim = locked ? UixWorldEditStyles.DisabledTextAlpha : 1f;
            description.Render(t.X, y, theme.Colors.TextMuted.MultiplyAlpha(opacity * dim), ZDepth);
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        label.Dispose();
        description.Dispose();
        modBadge?.Dispose();
        textTips.Dispose();
    }
}

/// <summary>One read-only fact of Modify World (label, value, optional glyph and badge; room on the right for a copy button).</summary>
internal sealed record WorldEditFact(string Label, string Value, WorldsGlyph? Glyph = null, string? Badge = null, bool HasCopy = false);

/// <summary>
/// Modify World's details well (<c>worldedit.facts</c>): the facts in 1 or 2 columns (<see cref="UixWorldEditLayout.FactsColumns"/>),
/// label in the class's text colour, value in the text colour. Copy buttons are real Uix buttons the view places at
/// <see cref="CopyButtonRect"/>.
/// </summary>
internal sealed class WorldEditFactsElement : UixElement
{
    public const float CopyButtonSize = 26f;

    private readonly WorldsGlyphCache glyphs;
    private readonly IReadOnlyList<WorldEditFact> facts;
    private readonly List<(UixTextTexture Label, UixTextTexture Value, WorldsBadge? Badge)> textures = new();
    private readonly UixTextTips textTips;
    private readonly int columns;
    private float labelWidth = UixWorldEditLayout.FactsLabelWidth;
    private bool dirty = true;

    public override double DrawOrder => -0.05;

    public WorldEditFactsElement(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<WorldEditFact> facts, int columns)
        : base(capi, bounds, UixWorldEditStyles.FactsClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        textTips = new UixTextTips(capi);
        this.facts = facts;
        this.columns = Math.Max(1, columns);
    }

    /// <summary>Unscaled height of the well for <paramref name="count"/> facts in <paramref name="columns"/> columns.</summary>
    public static float Height(int count, int columns)
    {
        int rows = (Math.Max(0, count) + Math.Max(1, columns) - 1) / Math.Max(1, columns);
        return rows * UixWorldEditLayout.FactsRowHeight + UixWorldEditLayout.FactsPadding;
    }

    /// <summary>The cell of fact <paramref name="index"/> in well coordinates (unscaled).</summary>
    public static UixRect Cell(int index, int columns, float width)
    {
        int cols = Math.Max(1, columns);
        float pad = UixWorldEditLayout.FactsPadding;
        float gap = UixWorldEditLayout.FactsColumnGap;
        float cw = (width - 2f * pad - (cols - 1) * gap) / cols;
        int col = index % cols;
        int row = index / cols;
        return new UixRect(pad + col * (cw + gap), pad / 2f + row * UixWorldEditLayout.FactsRowHeight, Math.Max(0f, cw), UixWorldEditLayout.FactsRowHeight);
    }

    /// <summary>Where fact <paramref name="index"/>'s copy button goes (well coordinates, unscaled): the right end of its cell.</summary>
    public static UixRect CopyButtonRect(int index, int columns, float width)
    {
        UixRect cell = Cell(index, columns, width);
        return new UixRect(cell.Right - CopyButtonSize, cell.Y + (cell.Height - CopyButtonSize) / 2f, CopyButtonSize, CopyButtonSize);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        dirty = true;
    }

    private void Generate(UixTheme theme)
    {
        dirty = false;
        foreach ((UixTextTexture l, UixTextTexture v, WorldsBadge? b) in textures)
        {
            l.Dispose();
            v.Dispose();
            b?.Dispose();
        }
        textures.Clear();
        float scale = GuiScale;
        CairoFont body = WorldsFonts.Body(theme);
        float width = (float)Bounds.fixedWidth;
        labelWidth = UixWorldEditLayout.FactsLabelColumn(facts.Count == 0 ? 0f : facts.Max(f => UixTextTexture.Measure(f.Label, body).Width / scale),
            Cell(0, columns, width).Width);
        for (int i = 0; i < facts.Count; i++)
        {
            WorldEditFact f = facts[i];
            UixRect cell = Cell(i, columns, width);
            var l = new UixTextTexture(api);
            l.Generate(WorldsFonts.Fit(f.Label, body, (labelWidth - UixWorldEditLayout.FactsLabelGap) * scale), body);
            WorldsBadge? badge = string.IsNullOrEmpty(f.Badge) ? null : new WorldsBadge(api, f.Badge, UixBadgeVariant.Secondary, null);
            badge?.Generate(theme);
            float valueW = (cell.Width - labelWidth - (f.HasCopy ? CopyButtonSize + UixWorldEditLayout.FactsCopyGap : 0f)
                    - (f.Glyph is null ? 0f : UixWorldEditLayout.FactsGlyphWidth)) * scale
                - (badge is null ? 0f : badge.Width(scale) + UixWorldsListLayout.BadgeGap * scale);
            var v = new UixTextTexture(api);
            v.Generate(WorldsFonts.Fit(f.Value, body, Math.Max(0f, valueW)), body);
            textures.Add((l, v, badge));
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        if (dirty)
        {
            Generate(theme);
        }
        DrawShape(runtime, visual);
        float scale = GuiScale;
        float opacity = visual.Opacity;
        float width = (float)Bounds.fixedWidth;
        UixRect r = LayoutRect;
        UixColor label = visual.TextColor.MultiplyAlpha(opacity);
        UixColor value = theme.Colors.Text.MultiplyAlpha(opacity);
        // TY-06: an ellipsized fact label / value shows its full text on hover (hit rect = the drawn text).
        textTips.Clear();
        for (int i = 0; i < textures.Count && i < facts.Count; i++)
        {
            UixRect cell = Cell(i, columns, width);
            float cy = r.Y + (cell.Y + cell.Height / 2f) * scale;
            float x = r.X + cell.X * scale;
            (UixTextTexture l, UixTextTexture v, WorldsBadge? b) = textures[i];
            l.Render(x, UixPixel.RoundHalfUp(cy - l.Height * 0.5f), label, ZDepth);
            textTips.AddCut(l, x, UixPixel.RoundHalfUp(cy - l.Height * 0.5f), facts[i].Label);
            x += labelWidth * scale;
            if (facts[i].Glyph is { } g)
            {
                glyphs.Draw(g, UixWorldEditLayout.FactsGlyphSize, x + UixWorldEditLayout.FactsGlyphSize * 0.5f * scale, cy,
                    theme.Colors.TextMuted.MultiplyAlpha(opacity), ZDepth);
                x += UixWorldEditLayout.FactsGlyphWidth * scale;
            }
            v.Render(x, UixPixel.RoundHalfUp(cy - v.Height * 0.5f), value, ZDepth);
            textTips.AddCut(v, x, UixPixel.RoundHalfUp(cy - v.Height * 0.5f), facts[i].Value);
            x += v.Width + UixWorldsListLayout.BadgeGap * scale;
            b?.Draw(runtime, glyphs, x, cy, opacity, ZDepth);
        }
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        textTips.Render(runtime, mx, my, IsPointerOver(mx, my), UixSafeApi.IsLeftMouseDown(api), deltaTime);
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        foreach ((UixTextTexture l, UixTextTexture v, WorldsBadge? b) in textures)
        {
            l.Dispose();
            v.Dispose();
            b?.Dispose();
        }
        textures.Clear();
        textTips.Dispose();
    }
}

/// <summary>One playstyle card of Create New World (vanilla's playstyle cell, BetterMods' dressing included).</summary>
internal sealed record WorldEditCard(string Title, string Description, string? Tag, bool TagWarning, bool Selected, bool Disabled, bool Customized,
    WorldsGlyph Glyph);

/// <summary>
/// Create New World's playstyle cards (<c>worldedit.playstyle</c> / <c>.selected</c> / <c>.disabled</c>) in the well's scroll view, laid out
/// by <see cref="UixWorldEditLayout.PlaystyleGrid"/>: icon well (<c>worlds.row.icon</c>), title (heading face), "Customized" badge on the
/// selected card, the tag badge (BetterMods' Custom / By author / Unavailable) at the right, and the description. A click on a card
/// raises <see cref="OnCardClick"/> (on mouse up), a double click <see cref="OnCardDoubleClick"/>; <see cref="HoverIndex"/> drives the
/// view's hover text.
/// </summary>
internal sealed class WorldEditCardsElement : UixElement
{
    private readonly WorldsGlyphCache glyphs;
    private IReadOnlyList<WorldEditCard> cards;
    private readonly List<(UixTextTexture Title, UixTextTexture Desc, WorldsBadge? Tag, WorldsBadge? Custom)> textures = new();
    private readonly AnimatedValue<float>[] hover;
    private readonly string customizedLabel;
    private UixPlaystyleGrid grid;
    private int pressed = -1;
    private long lastClickMs = long.MinValue / 2;
    private int lastClickCard = -1;
    private bool dirty = true;

    public WorldEditCardsElement(ICoreClientAPI capi, ElementBounds bounds, IReadOnlyList<WorldEditCard> cards, string customizedLabel)
        : base(capi, bounds, UixWorldEditStyles.PlaystyleClass)
    {
        glyphs = new WorldsGlyphCache(capi);
        this.cards = cards;
        this.customizedLabel = customizedLabel;
        hover = new AnimatedValue<float>[cards.Count];
        for (int i = 0; i < hover.Length; i++)
        {
            hover[i] = AnimatedValue.Float(0f);
        }
        grid = UixWorldEditLayout.PlaystyleGrid(cards.Count, (float)bounds.fixedWidth);
    }

    public Action<int>? OnCardClick { get; set; }

    public Action<int>? OnCardDoubleClick { get; set; }

    /// <summary>New state of the same cards (selection, "Customized"; a playstyle click), re-baked on the next frame.</summary>
    public void SetCards(IReadOnlyList<WorldEditCard> value)
    {
        if (value.Count != cards.Count)
        {
            return;
        }
        cards = value;
        dirty = true;
    }

    /// <summary>The card under the pointer (-1 = none).</summary>
    public int HoverIndex { get; private set; } = -1;

    /// <summary>The render-pixel rect of card <paramref name="index"/> (where the hover text goes).</summary>
    public UixRect CardScreenRect(int index)
    {
        if (index < 0 || index >= grid.Cards.Length)
        {
            return default;
        }
        float s = GuiScale;
        UixRect c = grid.Cards[index];
        UixRect r = LayoutRect;
        return new UixRect(r.X + c.X * s, r.Y + c.Y * s, c.Width * s, c.Height * s);
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        grid = UixWorldEditLayout.PlaystyleGrid(cards.Count, (float)Bounds.fixedWidth);
        dirty = true;
    }

    private int CardAt(int x, int y)
    {
        if (!IsPositionInside(x, y))
        {
            return -1;
        }
        for (int i = 0; i < grid.Cards.Length; i++)
        {
            UixRect r = CardScreenRect(i);
            if (x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom)
            {
                return i;
            }
        }
        return -1;
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        if (args.Button != EnumMouseButton.Left || !Enabled)
        {
            return;
        }
        pressed = CardAt(args.X, args.Y);
        if (pressed >= 0)
        {
            args.Handled = true;
        }
    }

    public override void OnMouseUp(ICoreClientAPI capi, MouseEvent args)
    {
        int card = CardAt(args.X, args.Y);
        int was = pressed;
        pressed = -1;
        if (card < 0 || card != was || args.Button != EnumMouseButton.Left)
        {
            return;
        }
        args.Handled = true;
        long now = Environment.TickCount64;
        bool twice = UixWorldListFormat.IsDoubleClick(lastClickMs, now, lastClickCard, card);
        lastClickMs = now;
        lastClickCard = card;
        if (cards[card].Disabled)
        {
            // Unusable presets: BetterMods refuses the click; still let it (it logs / ignores), but never double-click create.
            OnCardClick?.Invoke(card);
            return;
        }
        api.Gui.PlaySound("menubutton_press");
        if (twice)
        {
            lastClickCard = -1;
            OnCardDoubleClick?.Invoke(card);
        }
        else
        {
            OnCardClick?.Invoke(card);
        }
    }

    private void Generate(UixTheme theme)
    {
        dirty = false;
        DisposeTextures();
        float scale = GuiScale;
        CairoFont name = WorldsFonts.Name(theme);
        CairoFont body = WorldsFonts.Body(theme);
        for (int i = 0; i < cards.Count; i++)
        {
            WorldEditCard card = cards[i];
            UixRect r = i < grid.Cards.Length ? grid.Cards[i] : default;
            float textW = Math.Max(UixWorldEditLayout.CardMinTextWidth,
                r.Width - 2f * UixWorldEditLayout.CardPadding - UixWorldEditLayout.CardIconSize - UixWorldEditLayout.CardTextGap) * scale;
            WorldsBadge? tag = string.IsNullOrEmpty(card.Tag) ? null
                : new WorldsBadge(api, card.Tag, card.TagWarning ? UixBadgeVariant.Warning : UixBadgeVariant.Secondary, null);
            tag?.Generate(theme);
            WorldsBadge? custom = card.Selected && card.Customized ? new WorldsBadge(api, customizedLabel, UixBadgeVariant.Secondary, null) : null;
            custom?.Generate(theme);
            float badgeGap = UixWorldsListLayout.BadgeGap * scale;
            float badges = (tag is null ? 0f : tag.Width(scale) + badgeGap) + (custom is null ? 0f : custom.Width(scale) + badgeGap);
            var title = new UixTextTexture(api);
            title.Generate(WorldsFonts.Fit(card.Title, name, Math.Max(0f, textW - badges)), name);
            var desc = new UixTextTexture(api);
            if (!string.IsNullOrEmpty(card.Description))
            {
                desc.Generate(card.Description, body, (int)textW);
            }
            textures.Add((title, desc, tag, custom));
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        if (dirty)
        {
            Generate(theme);
        }
        float scale = GuiScale;
        int mx = api.Input.MouseX;
        int my = api.Input.MouseY;
        HoverIndex = IsPointerOver(mx, my) ? CardAt(mx, my) : -1;
        Func<float, float> easing = UixEasing.Resolve(theme.Motion.EasingStandard);
        UixStateStyles normalStyles = UixStyleRegistry.Resolve(UixWorldEditStyles.PlaystyleClass, theme);
        UixStateStyles selectedStyles = UixStyleRegistry.Resolve(UixWorldEditStyles.PlaystyleSelectedClass, theme);
        UixStateStyles disabledStyles = UixStyleRegistry.Resolve(UixWorldEditStyles.PlaystyleDisabledClass, theme);
        UixVisual iconWell = UixStyleRegistry.Resolve(UixWorldsStyles.RowIconClass, theme).Normal;
        float pad = UixWorldEditLayout.CardPadding * scale;
        float iconSize = UixWorldEditLayout.CardIconSize * scale;
        for (int i = 0; i < cards.Count && i < textures.Count; i++)
        {
            WorldEditCard card = cards[i];
            UixRect rect = CardScreenRect(i);
            hover[i].AnimateTo(HoverIndex == i && !card.Disabled ? 1f : 0f, theme.Motion.Seconds(UixDuration.Fast), easing);
            hover[i].Update(deltaTime);
            UixStateStyles styles = card.Disabled ? disabledStyles : card.Selected ? selectedStyles : normalStyles;
            UixVisual v = UixVisual.Lerp(styles.Normal, styles.Hover, hover[i].Value);
            // The surface at full strength; the content at the class opacity (.disabled = BetterMods' unusable presets).
            runtime.Shapes.Draw(v.ToShapeStyle(rect, theme, scale) with { Opacity = visual.Opacity }, ZDepth);
            float content = Math.Clamp(v.Opacity, 0f, 1f) * visual.Opacity;
            var icon = new UixRect(rect.X + pad, rect.Y + pad, iconSize, iconSize);
            runtime.Shapes.Draw(iconWell.ToShapeStyle(icon, theme, scale) with { Opacity = iconWell.Opacity * content }, ZDepth);
            glyphs.Draw(card.Glyph, UixWorldEditLayout.CardGlyphSize, icon.CenterX, icon.CenterY, v.TextColor.MultiplyAlpha(content), ZDepth);
            (UixTextTexture title, UixTextTexture desc, WorldsBadge? tag, WorldsBadge? custom) = textures[i];
            float tx = icon.Right + UixWorldEditLayout.CardTextGap * scale;
            float ty = rect.Y + pad;
            float lineH = Math.Max(title.Height, WorldsBadge.Height * scale);
            if (!title.IsEmpty)
            {
                title.Render(tx, UixPixel.RoundHalfUp(ty + (lineH - title.Height) * 0.5f), theme.Colors.Text.MultiplyAlpha(content), ZDepth);
            }
            float cy = ty + lineH * 0.5f;
            if (custom is not null)
            {
                custom.Draw(runtime, glyphs, tx + title.Width + UixWorldsListLayout.BadgeGap * scale, cy, content, ZDepth);
            }
            if (tag is not null)
            {
                tag.Draw(runtime, glyphs, rect.Right - pad - tag.Width(scale), cy, content, ZDepth);
            }
            if (!desc.IsEmpty)
            {
                float titleGap = UixWorldEditLayout.CardTitleGap * scale;
                var clip = new UixRect(tx, ty + lineH + titleGap, Math.Max(0f, rect.Right - pad - tx),
                    Math.Max(0f, rect.Bottom - UixWorldEditLayout.CardDescriptionBottomInset * scale - ty - lineH - titleGap));
                UixScissor.Push(api, clip);
                try
                {
                    desc.Render(tx, clip.Y, theme.Colors.TextMuted.MultiplyAlpha(content), ZDepth);
                }
                finally
                {
                    UixScissor.Pop(api);
                }
            }
        }
    }

    private void DisposeTextures()
    {
        foreach ((UixTextTexture t, UixTextTexture d, WorldsBadge? a, WorldsBadge? b) in textures)
        {
            t.Dispose();
            d.Dispose();
            a?.Dispose();
            b?.Dispose();
        }
        textures.Clear();
    }

    public override void Dispose()
    {
        base.Dispose();
        glyphs.Dispose();
        DisposeTextures();
    }
}


/// <summary>
/// The frame of a world edit view shown as a dialog (Customize Playstyle, <see cref="UixVanillaUiConfig.CustomizePlaystyleAsDialog"/>):
/// the scrim (<c>worlds.scrim</c>) over the whole Worlds window, dimming the frozen parent window drawn under it, and the dialog card
/// (<c>card.raised</c>, the Worlds modals' card). Presses outside the card are swallowed (nothing under the scrim reacts; the dialog
/// closes through its X, Cancel, Apply or Escape only, so a stray click never drops the edits).
/// </summary>
internal sealed class WorldEditDialogFrameElement : UixElement
{
    private readonly UixRect card;

    /// <summary>Behind every other element of the dialog composer (text fields draw their chrome at -0.01).</summary>
    public override double DrawOrder => -0.1;

    public WorldEditDialogFrameElement(ICoreClientAPI capi, ElementBounds bounds, UixRect card)
        : base(capi, bounds, UixWorldsStyles.ScrimClass)
    {
        this.card = card;
    }

    private UixRect Screen(UixRect r)
    {
        float s = GuiScale;
        return new UixRect((float)Bounds.renderX + r.X * s, (float)Bounds.renderY + r.Y * s, r.Width * s, r.Height * s);
    }

    public override void OnMouseDownOnElement(ICoreClientAPI capi, MouseEvent args)
    {
        UixRect c = Screen(card);
        bool inCard = args.X >= c.X && args.X < c.Right && args.Y >= c.Y && args.Y < c.Bottom;
        if (!inCard)
        {
            args.Handled = true;
        }
    }

    protected override void RenderElement(float deltaTime, UixVisual visual, UixRuntime runtime)
    {
        UixTheme theme = runtime.Theme;
        float scale = GuiScale;
        float opacity = visual.Opacity;
        runtime.Shapes.Draw(new UixShapeStyle
        {
            Rect = UixPixel.Snap(LayoutRect),
            Radii = UixCornerRadii.All(theme.Radii.Lg * scale),
            FillFrom = visual.FillFrom,
            FillTo = visual.FillTo,
            Opacity = opacity,
        }, ZDepth);
        UixVisual cardVisual = UixStyleRegistry.Resolve(UixCardStyles.RaisedClass, theme).Normal;
        runtime.Shapes.Draw(cardVisual.ToShapeStyle(Screen(card), theme, scale) with { Opacity = cardVisual.Opacity * opacity }, ZDepth);
    }
}
