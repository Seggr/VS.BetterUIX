using System;
using System.Collections.Generic;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Core;

/// <summary>Built-in stroke icons (Lucide-style, 24-unit view box, round caps and joins).</summary>
public enum UixIcon
{
    /// <summary>Checkbox tick (stroke 3).</summary>
    Check,

    /// <summary>Checkbox indeterminate dash (stroke 3).</summary>
    Dash,

    Minus,
    Plus,
    Search,

    /// <summary>"x" (clear / close).</summary>
    Close,

    /// <summary>Circle with an "x" (field error).</summary>
    ErrorCircle,

    // Playground icon set (playground/js/icons.js), drawn from the same SVG bodies (see UixIconPaths).
    ChevronDown,
    ChevronUp,
    ChevronLeft,
    ChevronRight,

    /// <summary>Horizontal ellipsis ("more" menu trigger).</summary>
    More,
    Folder,
    Edit,
    Copy,
    Trash,
    ExternalLink,
    Eye,
    Map,
    Pickaxe,
    Coin,
    Gem,
    Shield,
    Hammer,
    Star,
    Bookmark,
    User,
    Bell,
    MousePointer,
    PanelTop,
    List,
    Compass,
    Layers,
    Table,
    Palette,

    // Feedback / overlays (Batch C).
    Info,
    CheckCircle,
    AlertTriangle,
    XCircle,
    Settings,
    Refresh,
    File,
    Leaf,
    Sun,
    Heart,
    Clock,
    Sword,

    // Data / tokens (Batch D): the rest of the playground icon set, so the icon picker matches it.
    ChevronsUpDown,
    ArrowUp,
    ArrowDown,
    Apple,
    Droplet,
    Flame,
    Moon,
    Bold,
    Italic,
    Underline,
    AlignLeft,
    AlignCenter,
    AlignRight,
    Axe,
    Shovel,
    Bow,
    Home,
    Grip,
    Sliders,
    Type,
    Download,
    Upload,
    Log,

    /// <summary>Cooking pot (empty-slot hint of slots that take cooking containers, e.g. the A Culinary Artillery mixing bowl).</summary>
    CookingPot,

    /// <summary>Pulse / heartbeat trace (BetterMods' diagnostics toggle on its mod card, <c>mods.cardbutton.icon</c>).</summary>
    Activity,
}

/// <summary>
/// The SVG bodies (24-unit view box) of the playground icons, copied verbatim from
/// <c>playground/js/icons.js</c> so the two stay in sync. Parsed by <see cref="UixSvgPath.ParseIcon"/>.
/// </summary>
public static class UixIconPaths
{
    private static readonly Dictionary<UixIcon, string> Bodies = new()
    {
        [UixIcon.ChevronDown] = """<path d="M6 9l6 6 6-6"/>""",
        [UixIcon.ChevronUp] = """<path d="M6 15l6-6 6 6"/>""",
        [UixIcon.ChevronLeft] = """<path d="M15 6l-6 6 6 6"/>""",
        [UixIcon.ChevronRight] = """<path d="M9 6l6 6-6 6"/>""",
        [UixIcon.More] = """<circle cx="5.5" cy="12" r="1.2"/><circle cx="12" cy="12" r="1.2"/><circle cx="18.5" cy="12" r="1.2"/>""",
        [UixIcon.Folder] = """<path d="M3.5 6.5a2 2 0 0 1 2-2h4l2 2.5h7a2 2 0 0 1 2 2v8.5a2 2 0 0 1-2 2h-13a2 2 0 0 1-2-2z"/>""",
        [UixIcon.Edit] = """<path d="M4 20h4L19 9l-4-4L4 16z"/><path d="M13.5 6.5l4 4"/>""",
        [UixIcon.Copy] = """<rect x="8.5" y="8.5" width="11" height="11" rx="2"/><path d="M15.5 8.5V6.5a2 2 0 0 0-2-2h-7a2 2 0 0 0-2 2v7a2 2 0 0 0 2 2h2"/>""",
        [UixIcon.Trash] = """<path d="M4.5 7h15M9.5 7V4.5h5V7M6.5 7l1 13h9l1-13M10 11v5.5M14 11v5.5"/>""",
        [UixIcon.ExternalLink] = """<path d="M14 4.5h5.5V10M19.5 4.5l-8 8M17 14v5.5H4.5V7H10"/>""",
        [UixIcon.Eye] = """<path d="M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z"/><circle cx="12" cy="12" r="3"/>""",
        [UixIcon.Map] = """<path d="M3.5 6.5l5.5-2 6 2 5.5-2v13l-5.5 2-6-2-5.5 2z"/><path d="M9 4.5v13M15 6.5v13"/>""",
        [UixIcon.Pickaxe] = """<path d="M4 20l9.5-9.5"/><path d="M8 5c4-2.5 8.5-1.5 11 1.5-1-1-3-1.5-5-1L19 10.5c.5-2 0-4-1-5"/>""",
        [UixIcon.Coin] = """<circle cx="12" cy="12" r="8.5"/><path d="M12 7.5v9M9.5 9.5c0-1 1-1.5 2.5-1.5s2.5.6 2.5 1.6c0 2.4-5 1.4-5 3.9 0 1 1 1.5 2.5 1.5s2.5-.6 2.5-1.5"/>""",
        [UixIcon.Gem] = """<path d="M6.5 4h11l3.5 5-9 11L3 9z"/><path d="M3 9h18M9 4l3 16 3-16"/>""",
        [UixIcon.Shield] = """<path d="M12 3.5l7.5 3V12c0 4.5-3.5 7.5-7.5 9-4-1.5-7.5-4.5-7.5-9V6.5z"/>""",
        [UixIcon.Hammer] = """<path d="M4 20l9-9"/><path d="M11 6.5l4-3 5.5 5.5-3 4z"/>""",
        [UixIcon.Star] = """<path d="M12 3.5l2.6 5.5 6 .8-4.4 4.1 1.1 6-5.3-2.9-5.3 2.9 1.1-6L3.4 9.8l6-.8z"/>""",
        [UixIcon.Bookmark] = """<path d="M6.5 3.5h11v17L12 16.5l-5.5 4z"/>""",
        [UixIcon.User] = """<circle cx="12" cy="8" r="4"/><path d="M4.5 20.5a7.5 7.5 0 0 1 15 0"/>""",
        [UixIcon.Bell] = """<path d="M6 16.5V11a6 6 0 0 1 12 0v5.5l1.5 2h-15z"/><path d="M10 20.5a2 2 0 0 0 4 0"/>""",
        [UixIcon.MousePointer] = """<path d="M5 3.5l13 7-6 1.5-2 6.5z"/>""",
        [UixIcon.PanelTop] = """<rect x="3.5" y="4.5" width="17" height="15" rx="2"/><path d="M3.5 9.5h17"/>""",
        [UixIcon.List] = """<path d="M9 6h11M9 12h11M9 18h11"/><circle cx="4.5" cy="6" r="1"/><circle cx="4.5" cy="12" r="1"/><circle cx="4.5" cy="18" r="1"/>""",
        [UixIcon.Compass] = """<circle cx="12" cy="12" r="9"/><path d="M15.5 8.5l-2 5-5 2 2-5z"/>""",
        [UixIcon.Layers] = """<path d="M12 3.5l9 5-9 5-9-5z"/><path d="M3 13l9 5 9-5"/>""",
        [UixIcon.Table] = """<rect x="3.5" y="4.5" width="17" height="15" rx="2"/><path d="M3.5 9.5h17M3.5 14.5h17M9.5 9.5v10"/>""",
        [UixIcon.Info] = """<circle cx="12" cy="12" r="9"/><path d="M12 11v5.5M12 7.6v.1"/>""",
        [UixIcon.CheckCircle] = """<circle cx="12" cy="12" r="9"/><path d="M8 12.5l2.8 2.8L16.5 9.5"/>""",
        [UixIcon.AlertTriangle] = """<path d="M12 3.5L2.5 20h19z"/><path d="M12 10v4.5M12 17.4v.1"/>""",
        [UixIcon.XCircle] = """<circle cx="12" cy="12" r="9"/><path d="M9 9l6 6M15 9l-6 6"/>""",
        [UixIcon.Settings] = """<circle cx="12" cy="12" r="3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/>""",
        [UixIcon.Refresh] = """<path d="M19.5 12a7.5 7.5 0 1 1-2.2-5.3M19.5 4v4.5H15"/>""",
        [UixIcon.File] = """<path d="M6.5 3.5h7l4.5 4.5v12.5h-11.5z"/><path d="M13.5 3.5V8H18"/>""",
        [UixIcon.Leaf] = """<path d="M5 19c0-9 6-14 15-14 0 9-5 15-14 15"/><path d="M5 19l8-8"/>""",
        [UixIcon.Sun] = """<circle cx="12" cy="12" r="4"/><path d="M12 2.5v2M12 19.5v2M2.5 12h2M19.5 12h2M5.3 5.3l1.4 1.4M17.3 17.3l1.4 1.4M5.3 18.7l1.4-1.4M17.3 6.7l1.4-1.4"/>""",
        [UixIcon.Heart] = """<path d="M12 20s-7.5-4.6-7.5-10.2A4.3 4.3 0 0 1 12 7.2a4.3 4.3 0 0 1 7.5 2.6C19.5 15.4 12 20 12 20z"/>""",
        [UixIcon.Clock] = """<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3.5 2"/>""",
        [UixIcon.Sword] = """<path d="M20 4l-10.5 10.5M20 4h-4l-9 9M20 4v4l-9 9M6 14l4 4M4 20l3-3"/>""",
        [UixIcon.Palette] = """<path d="M12 3.5a8.5 8.5 0 0 0 0 17c1.2 0 1.8-.8 1.8-1.7 0-1.4-1.3-1.6-1.3-2.8 0-1 .8-1.6 1.8-1.6h2.2a4 4 0 0 0 4-4c0-3.8-3.8-6.9-8.5-6.9z"/><circle cx="8" cy="11" r="1"/><circle cx="11" cy="7.5" r="1"/><circle cx="15.5" cy="8.5" r="1"/>""",
        [UixIcon.ChevronsUpDown] = """<path d="M7 9l5-5 5 5M7 15l5 5 5-5"/>""",
        [UixIcon.ArrowUp] = """<path d="M12 19V5M6 11l6-6 6 6"/>""",
        [UixIcon.ArrowDown] = """<path d="M12 5v14M6 13l6 6 6-6"/>""",
        [UixIcon.Apple] = """<path d="M12 7.5c-1.5-1.4-6.5-2-7 3.5-.4 4.3 2.6 9 5 9 1 0 1.3-.5 2-.5s1 .5 2 .5c2.4 0 5.4-4.7 5-9-.5-5.5-5.5-4.9-7-3.5z"/><path d="M12 7.5c0-2 1-3.5 3-4"/>""",
        [UixIcon.Droplet] = """<path d="M12 3.5s6 6.3 6 10.5a6 6 0 0 1-12 0c0-4.2 6-10.5 6-10.5z"/>""",
        [UixIcon.Flame] = """<path d="M12 21a6 6 0 0 0 6-6c0-4-3-6-3.5-9.5C12 7 11 9.5 11 11c-1-1-1.5-2-1.5-3C7.5 9.5 6 12 6 15a6 6 0 0 0 6 6z"/>""",
        [UixIcon.Moon] = """<path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5z"/>""",
        [UixIcon.Bold] = """<path d="M7 4.5h6a3.5 3.5 0 0 1 0 7H7zM7 11.5h7a3.8 3.8 0 0 1 0 7.5H7z"/>""",
        [UixIcon.Italic] = """<path d="M10 4.5h8M6 19.5h8M14.5 4.5l-5 15"/>""",
        [UixIcon.Underline] = """<path d="M7 4v7a5 5 0 0 0 10 0V4M5 20h14"/>""",
        [UixIcon.AlignLeft] = """<path d="M4 6h16M4 10h10M4 14h16M4 18h10"/>""",
        [UixIcon.AlignCenter] = """<path d="M4 6h16M7 10h10M4 14h16M7 18h10"/>""",
        [UixIcon.AlignRight] = """<path d="M4 6h16M10 10h10M4 14h16M10 18h10"/>""",
        [UixIcon.Axe] = """<path d="M5 20L15.5 9.5"/><path d="M13 7l3-3c2 0 4 2 4 4l-3 3c-1.5 0-3.5-1.5-4-4z"/>""",
        [UixIcon.Shovel] = """<path d="M5 19l9-9"/><path d="M12.5 8.5l3-3 3 3-3 3zM3.5 20.5l2-2"/>""",
        [UixIcon.Bow] = """<path d="M6 4c8 2 12 6 14 14"/><path d="M6 4l14 14M3.5 7.5L8 3M16.5 21L21 16.5"/>""",
        [UixIcon.Home] = """<path d="M4 11l8-7 8 7v9H4z"/><path d="M10 20v-5h4v5"/>""",
        [UixIcon.Grip] = """<circle cx="9" cy="6" r="1"/><circle cx="15" cy="6" r="1"/><circle cx="9" cy="12" r="1"/><circle cx="15" cy="12" r="1"/><circle cx="9" cy="18" r="1"/><circle cx="15" cy="18" r="1"/>""",
        [UixIcon.Sliders] = """<path d="M4 7h10M18 7h2M4 17h2M10 17h10"/><circle cx="16" cy="7" r="2"/><circle cx="8" cy="17" r="2"/>""",
        [UixIcon.Type] = """<path d="M5 7V5h14v2M12 5v14M9 19h6"/>""",
        [UixIcon.Download] = """<path d="M12 4v11M7 10.5l5 5 5-5M4.5 19.5h15"/>""",
        [UixIcon.Upload] = """<path d="M12 15V4M7 8.5l5-5 5 5M4.5 19.5h15"/>""",
        [UixIcon.Log] = """<path d="M4 9h16M4 15h16"/><circle cx="7" cy="12" r="1"/>""",
        [UixIcon.CookingPot] = """<path d="M3.5 11h17M5 11v6.5a2.5 2.5 0 0 0 2.5 2.5h9a2.5 2.5 0 0 0 2.5-2.5V11M8 11a4 4 0 0 1 8 0M12 6v1M2.5 13.5H5M19 13.5h2.5"/>""",
        [UixIcon.Activity] = """<path d="M22 12h-4l-3 9L9 3l-3 9H2"/>""",
    };

    private static readonly Dictionary<UixIcon, IReadOnlyList<UixPathCommand>> Parsed = new();

    /// <summary>The SVG body of a playground icon, or null for the hand-drawn built-ins (Check, Dash, ...).</summary>
    public static string? Body(UixIcon icon) => Bodies.TryGetValue(icon, out string? body) ? body : null;

    /// <summary>The parsed commands of a playground icon (cached), or null for the hand-drawn built-ins.</summary>
    public static IReadOnlyList<UixPathCommand>? Commands(UixIcon icon)
    {
        lock (Parsed)
        {
            if (Parsed.TryGetValue(icon, out IReadOnlyList<UixPathCommand>? cached))
            {
                return cached;
            }
            string? body = Body(icon);
            if (body is null)
            {
                return null;
            }
            IReadOnlyList<UixPathCommand> commands = UixSvgPath.ParseIcon(body);
            Parsed[icon] = commands;
            return commands;
        }
    }
}

/// <summary>
/// A Cairo-baked white icon texture, tinted and positioned at render time (like <see cref="UixTextTexture"/>).
/// Owns its <see cref="LoadedTexture"/>. Generate from a main-thread GUI callback (e.g. ComposeElements).
/// </summary>
public sealed class UixIconTexture : IDisposable
{
    private const double ViewBox = 24.0;

    private readonly ICoreClientAPI capi;
    private LoadedTexture? texture;

    public UixIconTexture(ICoreClientAPI capi)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
    }

    public UixIcon? Icon { get; private set; }

    /// <summary>Texture edge in render pixels (0 when not generated).</summary>
    public int Size => texture?.Width ?? 0;

    public bool IsEmpty => texture is null || texture.TextureId == 0;

    /// <summary>
    /// Rasterises <paramref name="icon"/> at <paramref name="unscaledSize"/> (GUI-scaled to render pixels).
    /// <paramref name="strokeWidth"/> overrides the icon's stroke width in view-box units (the playground's
    /// <c>stroke</c> option, e.g. 2.5 for chip remove buttons, 3 for the stepper tick).
    /// </summary>
    public void Generate(UixIcon icon, float unscaledSize, double? strokeWidth = null)
    {
        Release();
        Icon = icon;
        int px = Math.Max(1, (int)Math.Ceiling(GuiElement.scaled(unscaledSize)));
        var surface = new ImageSurface(Format.Argb32, px, px);
        var ctx = new Context(surface);
        try
        {
            ctx.Antialias = Antialias.Best;
            ctx.Scale(px / ViewBox, px / ViewBox);
            ctx.LineCap = LineCap.Round;
            ctx.LineJoin = LineJoin.Round;
            ctx.SetSourceRGBA(1, 1, 1, 1);
            // R3 (TY-09): the stroke lands on whole device px (2 units at 16 px = 1 px, at 24 px = 2 px), not 1.33 px.
            ctx.LineWidth = UixIconScale.ViewBoxStroke(strokeWidth ?? StrokeWidth(icon), px);
            AppendPath(ctx, icon);
            ctx.Stroke();
            var loaded = new LoadedTexture(capi);
            capi.Gui.LoadOrUpdateCairoTexture(surface, linearMag: true, ref loaded);
            texture = loaded;
        }
        finally
        {
            ctx.Dispose();
            surface.Dispose();
        }
    }

    private static double StrokeWidth(UixIcon icon) => icon is UixIcon.Check or UixIcon.Dash ? 3.0 : 2.0;

    private static void AppendPath(Context ctx, UixIcon icon)
    {
        IReadOnlyList<UixPathCommand>? commands = UixIconPaths.Commands(icon);
        if (commands is not null)
        {
            AppendCommands(ctx, commands);
            return;
        }
        switch (icon)
        {
            case UixIcon.Check:
                ctx.MoveTo(5, 12.5);
                ctx.LineTo(9.5, 17);
                ctx.LineTo(19, 7.5);
                break;
            case UixIcon.Dash:
                ctx.MoveTo(6, 12);
                ctx.LineTo(18, 12);
                break;
            case UixIcon.Minus:
                ctx.MoveTo(5, 12);
                ctx.LineTo(19, 12);
                break;
            case UixIcon.Plus:
                ctx.MoveTo(5, 12);
                ctx.LineTo(19, 12);
                ctx.MoveTo(12, 5);
                ctx.LineTo(12, 19);
                break;
            case UixIcon.Search:
                ctx.NewSubPath();
                ctx.Arc(11, 11, 8, 0, 2 * Math.PI);
                ctx.MoveTo(21, 21);
                ctx.LineTo(16.7, 16.7);
                break;
            case UixIcon.Close:
                ctx.MoveTo(18, 6);
                ctx.LineTo(6, 18);
                ctx.MoveTo(6, 6);
                ctx.LineTo(18, 18);
                break;
            case UixIcon.ErrorCircle:
                ctx.NewSubPath();
                ctx.Arc(12, 12, 10, 0, 2 * Math.PI);
                ctx.MoveTo(15, 9);
                ctx.LineTo(9, 15);
                ctx.MoveTo(9, 9);
                ctx.LineTo(15, 15);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(icon), icon, null);
        }
    }

    /// <summary>
    /// Draws the icon centred on (<paramref name="centerX"/>, <paramref name="centerY"/>) render pixels,
    /// scaled by <paramref name="scale"/> (e.g. the checkbox tick pop-in) and tinted by <paramref name="color"/>.
    /// </summary>
    public void RenderCentered(float centerX, float centerY, UixColor color, float z = UixZ.Base, float scale = 1f)
        => RenderCentered(centerX, centerY, color, z, scale, scale);

    /// <summary>
    /// Non-uniform variant: <paramref name="scaleY"/> squashes the icon vertically, which is how chevrons
    /// "rotate" by 180 degrees (a flip through zero height; textures cannot rotate in the 2D GUI pass).
    /// At rest (both scales 1) the top-left is <c>R(center - size / 2)</c> on whole pixels (STYLE-GUIDE R6, audit PX-09);
    /// while either scale animates the icon is placed unrounded so the motion stays smooth (R7).
    /// </summary>
    public void RenderCentered(float centerX, float centerY, UixColor color, float z, float scaleX, float scaleY)
    {
        if (texture is null || texture.TextureId == 0 || color.A <= 0f || scaleX <= 0.001f || scaleY <= 0.001f)
        {
            return;
        }
        float w = texture.Width * scaleX;
        float h = texture.Height * scaleY;
        UixColor p = color.Premultiplied();
        bool rest = UixPixel.IsAtRest(scaleX) && UixPixel.IsAtRest(scaleY);
        float x = rest ? UixPixel.Center(centerX, w) : centerX - w * 0.5f;
        float y = rest ? UixPixel.Center(centerY, h) : centerY - h * 0.5f;
        capi.Render.Render2DTexturePremultipliedAlpha(
            texture.TextureId,
            x, y, w, h, z,
            new Vec4f(p.R, p.G, p.B, p.A));
    }

    private static void AppendCommands(Context ctx, IReadOnlyList<UixPathCommand> commands)
    {
        foreach (UixPathCommand c in commands)
        {
            switch (c.Op)
            {
                case UixPathOp.MoveTo:
                    ctx.MoveTo(c.X, c.Y);
                    break;
                case UixPathOp.LineTo:
                    ctx.LineTo(c.X, c.Y);
                    break;
                case UixPathOp.CubicTo:
                    ctx.CurveTo(c.X1, c.Y1, c.X2, c.Y2, c.X, c.Y);
                    break;
                case UixPathOp.Close:
                    ctx.ClosePath();
                    break;
                case UixPathOp.Circle:
                    ctx.NewSubPath();
                    ctx.Arc(c.X, c.Y, c.X1, 0, 2 * Math.PI);
                    ctx.ClosePath();
                    break;
            }
        }
    }

    private void Release()
    {
        texture?.Dispose();
        texture = null;
    }

    public void Dispose() => Release();
}
