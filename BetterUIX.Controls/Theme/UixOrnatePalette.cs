using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace BetterUIX.Controls.Theme;

/// <summary>
/// The fixed colours of one ornate (fantasy menu-bar) button style: a coloured panel inside a bevelled frame,
/// a thin inset line, diamond gems on the top and bottom edge and an embossed label. Ornate palettes are NOT
/// theme-derived. The built-in palettes mirror <c>playground/ornate-palettes.json</c> (see
/// <see cref="UixOrnatePaletteJson"/>) and the mock-up in <c>playground/fantasy-buttons.html</c>.
/// </summary>
public sealed record UixOrnatePalette
{
    /// <summary>Lowercase id, used in the style class name (<c>button.ornate.{name}</c>) and the playground classes.</summary>
    public required string Name { get; init; }

    /// <summary>Display name.</summary>
    public required string Label { get; init; }

    /// <summary>Panel gradient top colour.</summary>
    public required UixColor Panel { get; init; }

    /// <summary>Panel gradient bottom colour.</summary>
    public required UixColor PanelDark { get; init; }

    /// <summary>Label colour.</summary>
    public required UixColor Ink { get; init; }

    /// <summary>Emboss pass drawn BELOW the label (offset down): dark on dark panels, light on parchment.</summary>
    public required UixColor InkShadow { get; init; }

    /// <summary>Emboss pass drawn ABOVE the label (offset up): a faint light on dark panels, faint dark on parchment.</summary>
    public required UixColor InkHighlight { get; init; }

    /// <summary>Frame bevel: lit side (top-left of the outer rim).</summary>
    public required UixColor FrameLight { get; init; }

    /// <summary>
    /// Frame bevel: mid tone. The middle stop of the playground's three-stop frame gradients; the C# renderer's
    /// two-stop gradients (light to dark) pass close to it, so it is carried for parity only.
    /// </summary>
    public required UixColor FrameMid { get; init; }

    /// <summary>Frame bevel: shaded side (bottom-right of the outer rim).</summary>
    public required UixColor FrameDark { get; init; }

    /// <summary>The thin inset decorative line.</summary>
    public required UixColor Line { get; init; }

    /// <summary>Edge darkening of the panel; alpha is the strength at the edge.</summary>
    public required UixColor Vignette { get; init; }

    /// <summary>Gem centre gradient start (top-left).</summary>
    public required UixColor GemCore { get; init; }

    /// <summary>Gem centre gradient end (bottom-right).</summary>
    public required UixColor GemCoreDark { get; init; }

    private static UixColor Hex(string hex) => UixColor.FromHex(hex);

    /// <summary>Brown leather panel, gold frame and ink.</summary>
    public static UixOrnatePalette Adventure { get; } = new()
    {
        Name = "adventure",
        Label = "Adventure",
        Panel = Hex("#4a3520"),
        PanelDark = Hex("#2e2012"),
        Ink = Hex("#e8cf8a"),
        InkShadow = Hex("#000000bf"),
        InkHighlight = Hex("#fff0c82e"),
        FrameLight = Hex("#f3d68a"),
        FrameMid = Hex("#c9a14a"),
        FrameDark = Hex("#7a5a22"),
        Line = Hex("#c9a14a"),
        Vignette = Hex("#00000080"),
        GemCore = Hex("#6b4a18"),
        GemCoreDark = Hex("#1e1206"),
    };

    /// <summary>Parchment panel, dark ink with a light emboss (reversed), gold frame.</summary>
    public static UixOrnatePalette Quests { get; } = Adventure with
    {
        Name = "quests",
        Label = "Quests",
        Panel = Hex("#efe3c4"),
        PanelDark = Hex("#d9c69c"),
        Ink = Hex("#3a2a18"),
        InkShadow = Hex("#fffae8b3"),
        InkHighlight = Hex("#00000026"),
        Line = Hex("#a07c38"),
        Vignette = Hex("#6e4e1e6b"),
    };

    /// <summary>Forest-green panel, gold ink, olive frame.</summary>
    public static UixOrnatePalette Inventory { get; } = Adventure with
    {
        Name = "inventory",
        Label = "Inventory",
        Panel = Hex("#2f4a26"),
        PanelDark = Hex("#1d3318"),
        FrameLight = Hex("#a8b07a"),
        FrameMid = Hex("#6f7a45"),
        FrameDark = Hex("#3d4524"),
        Line = Hex("#b3a868"),
    };

    /// <summary>Navy panel, gold ink, pewter-gold frame.</summary>
    public static UixOrnatePalette Map { get; } = Adventure with
    {
        Name = "map",
        Label = "Map",
        Panel = Hex("#1c3a5e"),
        PanelDark = Hex("#11263f"),
        FrameLight = Hex("#cdbf95"),
        FrameMid = Hex("#9a8b62"),
        FrameDark = Hex("#5a5038"),
        Line = Hex("#a8986c"),
    };

    /// <summary>Purple panel, lavender ink, gold frame.</summary>
    public static UixOrnatePalette Spells { get; } = Adventure with
    {
        Name = "spells",
        Label = "Spells",
        Panel = Hex("#4a2f63"),
        PanelDark = Hex("#2e1b42"),
        Ink = Hex("#d8bfe8"),
    };

    /// <summary>
    /// <see cref="FromColor"/>: panels with at least this relative luminance count as light (parchment-like) and get
    /// dark ink with the reversed emboss. 0.18 is where the default dark ink (<see cref="Quests"/>) starts to out-contrast
    /// the default gold ink (<see cref="Adventure"/>).
    /// </summary>
    public const float LightPanelLuminance = 0.18f;

    /// <summary><see cref="FromColor"/>: a dark panel's PanelDark is the panel darkened (mixed to black) by this.</summary>
    public const float DarkPanelShade = 0.37f;

    /// <summary><see cref="FromColor"/>: a light panel's PanelDark is the panel mixed towards FrameDark by this.</summary>
    public const float LightPanelShade = 0.2f;

    /// <summary><see cref="FromColor"/> with a frame colour: FrameLight is the frame colour lightened by this.</summary>
    public const float FrameLightAmount = 0.45f;

    /// <summary><see cref="FromColor"/> with a frame colour: FrameDark is the frame colour darkened by this.</summary>
    public const float FrameDarkAmount = 0.44f;

    /// <summary><see cref="FromColor"/> with a frame colour: GemCore is FrameDark darkened by this.</summary>
    public const float GemCoreShade = 0.15f;

    /// <summary><see cref="FromColor"/> with a frame colour: GemCoreDark is FrameDark darkened by this.</summary>
    public const float GemCoreDarkShade = 0.78f;

    /// <summary><see cref="FromColor"/>: on a light panel the inset line is FrameMid mixed towards FrameDark by this.</summary>
    public const float LightLineMix = 0.5f;

    /// <summary><see cref="FromColor"/>: on a light panel the vignette is FrameDark darkened by this (alpha 0x6b).</summary>
    public const float LightVignetteShade = 0.1f;

    /// <summary>
    /// Builds a palette from one panel colour (all other colours derived the way the built-ins relate to their panels),
    /// optionally a frame colour and an ink colour. Pure and deterministic; mirrored by <c>ornatePaletteFromColor</c> in
    /// <c>playground/js/ornate.js</c> with the same maths.
    /// <list type="bullet">
    /// <item>Light panel (relative luminance &gt;= <see cref="LightPanelLuminance"/>): PanelDark = panel mixed towards
    /// FrameDark by <see cref="LightPanelShade"/>; line = FrameMid mixed towards FrameDark by <see cref="LightLineMix"/>;
    /// vignette = FrameDark darkened by <see cref="LightVignetteShade"/> at alpha 0x6b (like <see cref="Quests"/>).</item>
    /// <item>Dark panel: PanelDark = panel darkened by <see cref="DarkPanelShade"/>; line = FrameMid; vignette = black
    /// at alpha 0x80 (like <see cref="Adventure"/>).</item>
    /// <item>Frame: null uses the built-in gold (FrameLight / FrameMid / FrameDark / GemCore / GemCoreDark of
    /// <see cref="Adventure"/>). A given colour is FrameMid; FrameLight = lightened by <see cref="FrameLightAmount"/>,
    /// FrameDark = darkened by <see cref="FrameDarkAmount"/>, GemCore / GemCoreDark = FrameDark darkened by
    /// <see cref="GemCoreShade"/> / <see cref="GemCoreDarkShade"/>.</item>
    /// <item>Ink: null gives the Quests dark-brown ink on a light panel, the Adventure gold ink on a dark one. The emboss
    /// is reversed (light shadow below, faint dark highlight above, as Quests) when the ink is darker than the panel,
    /// normal (as Adventure) otherwise.</item>
    /// <item>Name: <paramref name="name"/>, or <c>custom-{panel}</c> plus <c>-frame-{frame}</c> / <c>-ink-{ink}</c> when
    /// given (lowercase hex without '#', e.g. <c>custom-7a1f24</c>), so the style class is stable and valid. Label:
    /// <paramref name="name"/>, or <c>Custom #{panel}</c>.</item>
    /// </list>
    /// A custom name should be lowercase letters, digits and '-' and must not be a built-in palette's name (its
    /// registered style class would win over this palette's colours).
    /// </summary>
    public static UixOrnatePalette FromColor(UixColor panel, UixColor? frame = null, UixColor? ink = null, string? name = null)
    {
        UixOrnatePalette gold = Adventure;
        UixColor frameLight = gold.FrameLight, frameMid = gold.FrameMid, frameDark = gold.FrameDark;
        UixColor gemCore = gold.GemCore, gemCoreDark = gold.GemCoreDark;
        if (frame is UixColor f)
        {
            frameMid = f;
            frameLight = f.Lighten(FrameLightAmount);
            frameDark = f.Darken(FrameDarkAmount);
            gemCore = frameDark.Darken(GemCoreShade);
            gemCoreDark = frameDark.Darken(GemCoreDarkShade);
        }

        float panelLuminance = panel.RelativeLuminance();
        bool lightPanel = panelLuminance >= LightPanelLuminance;
        UixColor inkColor = ink ?? (lightPanel ? Quests.Ink : gold.Ink);
        bool reversedEmboss = inkColor.RelativeLuminance() < panelLuminance;
        UixOrnatePalette emboss = reversedEmboss ? Quests : gold;

        string Hex6(UixColor c) => c.ToHex().TrimStart('#');
        string defaultName = "custom-" + Hex6(panel)
            + (frame is UixColor fn ? "-frame-" + Hex6(fn) : "")
            + (ink is UixColor inn ? "-ink-" + Hex6(inn) : "");
        bool named = !string.IsNullOrWhiteSpace(name);

        return new UixOrnatePalette
        {
            Name = named ? name! : defaultName,
            Label = named ? name! : "Custom " + panel.ToHex(),
            Panel = panel,
            PanelDark = lightPanel ? panel.Mix(frameDark, LightPanelShade) : panel.Darken(DarkPanelShade),
            Ink = inkColor,
            InkShadow = emboss.InkShadow,
            InkHighlight = emboss.InkHighlight,
            FrameLight = frameLight,
            FrameMid = frameMid,
            FrameDark = frameDark,
            Line = lightPanel ? frameMid.Mix(frameDark, LightLineMix) : frameMid,
            Vignette = lightPanel
                ? frameDark.Darken(LightVignetteShade).WithAlpha(0x6b / 255f)
                : UixColor.Black.WithAlpha(0x80 / 255f),
            GemCore = gemCore,
            GemCoreDark = gemCoreDark,
        };
    }

    /// <summary>The built-in palettes in display order.</summary>
    public static IReadOnlyList<UixOrnatePalette> All { get; } = new[] { Adventure, Quests, Inventory, Map, Spells };

    /// <summary>The built-in palette named <paramref name="name"/> (case-insensitive), or null.</summary>
    public static UixOrnatePalette? Find(string? name)
        => name is null ? null : All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// (De)serialises ornate palettes in the repo's JSON style (kebab-case keys, hex colours; <see cref="UixThemeJson.Options"/>).
/// <c>playground/ornate-palettes.json</c> is exactly <c>Serialize()</c> of the built-in palettes.
/// </summary>
public static class UixOrnatePaletteJson
{
    /// <summary>Root object of the palette file: <c>{ "palettes": [ ... ] }</c>.</summary>
    private sealed class Document
    {
        public List<UixOrnatePalette> Palettes { get; set; } = new();
    }

    /// <summary>Serialises the built-in palettes (<see cref="UixOrnatePalette.All"/>).</summary>
    public static string Serialize() => Serialize(UixOrnatePalette.All);

    public static string Serialize(IEnumerable<UixOrnatePalette> palettes)
    {
        ArgumentNullException.ThrowIfNull(palettes);
        return JsonSerializer.Serialize(new Document { Palettes = palettes.ToList() }, UixThemeJson.Options);
    }

    /// <summary>Parses a palette file. Throws <see cref="JsonException"/> on malformed JSON, missing keys or invalid colours.</summary>
    public static IReadOnlyList<UixOrnatePalette> Deserialize(string json)
    {
        Document? doc = JsonSerializer.Deserialize<Document>(json, UixThemeJson.Options);
        return doc?.Palettes ?? new List<UixOrnatePalette>();
    }
}
