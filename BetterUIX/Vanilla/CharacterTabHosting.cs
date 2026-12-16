using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Cairo;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla;

/// <summary>
/// Hosting foreign tab content in the BetterUIX character window (generic: any mod, no mod id check; not a workaround, nobody did anything
/// wrong).
/// <list type="bullet">
/// <item>The dialog's own <c>ComposeCharacterTab</c> patched by another Harmony owner (e.g. a mod that composes its own Character tab):
/// with <see cref="UixVanillaUiConfig.HostForeignCharacterTab"/> the window no longer yields; it calls the real (patched) method inside the
/// tab area like any other mod tab (<see cref="ShouldHost"/>). Those patches are honoured hooks of the yield policy
/// (<see cref="Register"/>); a hosting failure stops honouring them for the session (<see cref="Fail"/>: the window yields again).</item>
/// <item>Sizing: after a hosted tab composed, its element rects are measured (<see cref="Measure"/>) and the window is sized to them
/// (<see cref="UixCharacterDialogLayout.ComputeForTabArea"/>), remembered per tab for the session (<see cref="RememberedArea"/>).</item>
/// <item>Static elements of hosted content (static texts, insets, static custom draws) are baked into the composer's static texture, which
/// vanilla draws before the per-frame BetterUIX card: <see cref="ComposerStaticLayer"/> draws that texture right after the card instead.</item>
/// <item>Foreign <c>BeginClip</c> / <c>BeginChildElements</c> left open by a handler are closed after it (<see cref="CloseOpenScopes"/>).</item>
/// </list>
/// </summary>
internal static class CharacterTabHosting
{
    private static readonly AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? StaticElementsRef = TryComposerField("staticElements");

    private static readonly Type? ClipType = AccessTools.TypeByName("Vintagestory.API.Client.GuiElementClip");

    private static readonly FieldInfo? ClipFlagField = ClipType is null ? null : AccessTools.Field(ClipType, "clip");

    private static readonly UixBypassedHookLog HostedLog = new();

    private static readonly Dictionary<string, (UixTabExtent Area, int Growths)> Areas = new(StringComparer.Ordinal);

    private static readonly object Gate = new();

    private static volatile bool failed;

    /// <summary>
    /// Registers the honoured-hooks source of <see cref="UixCompatFeatures.ReplaceCharacterDialog"/> when hosting is on (the character
    /// window's Apply; host start). Without it every foreign patch on <c>ComposeCharacterTab</c> makes the window yield, as before.
    /// </summary>
    public static void Register(UixVanillaUiConfig config)
    {
        if (config.HostForeignCharacterTab && UixCharacterWindow.CharacterTabMethod is not null)
        {
            VanillaUiHost.AddCompatHonouredSource(UixCompatFeatures.ReplaceCharacterDialog, HonouredHooks);
        }
    }

    /// <summary>
    /// Every foreign patch on <c>ComposeCharacterTab</c> while hosting is possible: calling the real method runs all of them (prefixes,
    /// postfixes, finalizers, transpilers). Empty once hosting failed. Never throws.
    /// </summary>
    private static IEnumerable<UixHonouredHook> HonouredHooks()
    {
        if (failed || UixCharacterWindow.CharacterTabMethod is not { } method)
        {
            return Array.Empty<UixHonouredHook>();
        }
        try
        {
            if (Harmony.GetPatchInfo(method) is not { } info)
            {
                return Array.Empty<UixHonouredHook>();
            }
            string target = method.DeclaringType?.Name + "." + method.Name;
            var hooks = new List<UixHonouredHook>();
            void Add(IEnumerable<Patch>? patches, UixPatchKind kind)
            {
                foreach (Patch patch in patches ?? Enumerable.Empty<Patch>())
                {
                    if (!string.IsNullOrWhiteSpace(patch.owner) && !UixBypassedHooks.IsOwn(patch.owner))
                    {
                        hooks.Add(new UixHonouredHook(patch.owner, kind, target));
                    }
                }
            }
            Add(info.Prefixes, UixPatchKind.Prefix);
            Add(info.Postfixes, UixPatchKind.Postfix);
            Add(info.Finalizers, UixPatchKind.Finalizer);
            Add(info.Transpilers, UixPatchKind.Transpiler);
            // The yield policy classifies inner prefixes / postfixes as transpilers (they rewrite calls inside the body).
            Add(info.InnerPrefixes, UixPatchKind.Transpiler);
            Add(info.InnerPostfixes, UixPatchKind.Transpiler);
            return hooks;
        }
        catch (Exception)
        {
            return Array.Empty<UixHonouredHook>();
        }
    }

    /// <summary>The owners of every patch on <c>ComposeCharacterTab</c> (any kind); empty when none or unreadable.</summary>
    private static IReadOnlyList<string?> PatchOwners()
    {
        if (UixCharacterWindow.CharacterTabMethod is not { } method)
        {
            return Array.Empty<string?>();
        }
        try
        {
            if (Harmony.GetPatchInfo(method) is not { } info)
            {
                return Array.Empty<string?>();
            }
            return info.Prefixes.Concat(info.Postfixes).Concat(info.Finalizers).Concat(info.Transpilers).Concat(info.InnerPrefixes)
                .Concat(info.InnerPostfixes).Select(p => (string?)p.owner).ToArray();
        }
        catch (Exception)
        {
            return Array.Empty<string?>();
        }
    }

    /// <summary>
    /// Whether this compose hosts the dialog's own patched <c>ComposeCharacterTab</c> (<see cref="UixHostedTabLayout.ShouldHostCharacterTab"/>);
    /// the first time per session (and per owner set) logs which owners are hosted (Notification).
    /// </summary>
    public static bool ShouldHost(ILogger logger)
    {
        bool enabled = VanillaUiHost.Current?.Config.HostForeignCharacterTab ?? false;
        IReadOnlyList<string?> owners = PatchOwners();
        if (!UixHostedTabLayout.ShouldHostCharacterTab(enabled, failed, owners))
        {
            return false;
        }
        IReadOnlyList<string> foreign = UixHostedTabLayout.ForeignOwners(owners);
        if (HostedLog.TryReport(string.Join("|", foreign)))
        {
            logger.Notification("{0}", UixHostedTabLayout.HostedMessage(foreign, UixVanillaUiConfigJson.HostForeignCharacterTabKey, VanillaUiConfig.FileName));
        }
        return true;
    }

    /// <summary>
    /// Hosting the patched Character tab threw: no more hosting this session; its patches are no longer honoured, so the window yields to vanilla
    /// from the next open on (the caller's fallback rebuilds vanilla now). One Warning. Never throws.
    /// </summary>
    public static void Fail(ILogger logger, Exception ex)
    {
        if (failed)
        {
            return;
        }
        failed = true;
        try
        {
            VanillaUiHost.InvalidateCompat(UixCompatFeatures.ReplaceCharacterDialog);
            logger.Warning("[BetterUIX] Character window: hosting another mod's Character tab failed; the character window is left to vanilla "
                + "for this session: {0}", ex is TargetInvocationException { InnerException: { } inner } ? inner : ex);
        }
        catch (Exception)
        {
            // Logging must never take the game down.
        }
    }

    /// <summary>
    /// The area size remembered for <paramref name="tabKey"/> this session and how often it grew (<see cref="UixHostedTabLayout.Settle"/>), or
    /// null (the first compose of a tab starts at the minimum).
    /// </summary>
    public static (UixTabExtent Area, int Growths)? RememberedArea(string tabKey)
    {
        lock (Gate)
        {
            return Areas.TryGetValue(tabKey, out (UixTabExtent, int) entry) ? entry : null;
        }
    }

    public static void Remember(string tabKey, UixTabExtent area, int growths)
    {
        lock (Gate)
        {
            Areas[tabKey] = (area, growths);
        }
    }

    /// <summary>A session key for a tab: its handler index and the handler method (stable while the mod set is).</summary>
    public static string TabKey(int handlerIndex, Delegate handler, bool hostedCharacterTab)
    {
        MethodInfo method = handler.Method;
        return handlerIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + method.DeclaringType?.FullName + "." + method.Name
            + (hostedCharacterTab ? "|hosted" : "");
    }

    /// <summary>The elements of <paramref name="composer"/> (static and interactive, insertion order), or empty when unreadable.</summary>
    public static IReadOnlyList<GuiElement> Elements(GuiComposer composer)
        => StaticElementsRef is null ? Array.Empty<GuiElement>() : StaticElementsRef(composer).Values.ToArray();

    /// <summary>
    /// After a handler added its content under <paramref name="area"/>: closes the clips it left open (one <c>EndClip</c> per unbalanced
    /// <c>BeginClip</c> among <paramref name="added"/>) and the child scopes it left open (back to the composer's root), so the window's own
    /// later elements (environment strip, drawer tab) are neither scissored nor nested in foreign bounds. Vanilla would have broken the same way;
    /// here it is contained. Returns whether anything had to be closed.
    /// </summary>
    public static bool CloseOpenScopes(GuiComposer composer, IEnumerable<GuiElement> added)
    {
        int open = 0;
        if (ClipType is not null && ClipFlagField is not null)
        {
            foreach (GuiElement element in added)
            {
                if (ClipType.IsInstanceOfType(element))
                {
                    open += ClipFlagField.GetValue(element) is true ? 1 : -1;
                }
            }
        }
        bool closed = false;
        for (int i = 0; i < open; i++)
        {
            composer.EndClip();
            closed = true;
        }
        for (int guard = 0; guard < 64 && !ReferenceEquals(composer.CurParentBounds, composer.Bounds); guard++)
        {
            composer.EndChildElements();
            closed = true;
        }
        return closed;
    }

    /// <summary>
    /// The extent of the hosted content after <c>Compose()</c>: every element whose bounds descend from <paramref name="area"/> (the area's own
    /// parent element excluded), with content inside a clip counted only by its clip box (scrolled content is taller than what shows), in
    /// area-relative unscaled units (<see cref="UixHostedTabLayout.Extent"/>).
    /// </summary>
    public static UixTabExtent Measure(GuiComposer composer, ElementBounds area)
    {
        IReadOnlyList<GuiElement> elements = Elements(composer);
        var clips = new HashSet<ElementBounds>(ReferenceEqualityComparer.Instance);
        if (ClipType is not null)
        {
            foreach (GuiElement element in elements)
            {
                if (ClipType.IsInstanceOfType(element) && element.Bounds is { } b)
                {
                    clips.Add(b);
                }
            }
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        var rects = new List<UixRect>();
        foreach (GuiElement element in elements)
        {
            ElementBounds? b = element.Bounds;
            if (b is null || ReferenceEquals(b, area) || !Inside(b, area, clips))
            {
                continue;
            }
            rects.Add(UixHostedTabLayout.ToAreaUnits(b.absX, b.absY, b.OuterWidth, b.OuterHeight, area.absX, area.absY, scale));
        }
        return UixHostedTabLayout.Extent(rects);
    }

    /// <summary>Whether <paramref name="bounds"/> descends from <paramref name="area"/> without passing through a clip box on the way.</summary>
    private static bool Inside(ElementBounds bounds, ElementBounds area, HashSet<ElementBounds> clips)
    {
        ElementBounds? parent = bounds.ParentBounds;
        for (int guard = 0; guard < 128 && parent is not null; guard++)
        {
            if (ReferenceEquals(parent, area))
            {
                return true;
            }
            if (clips.Contains(parent))
            {
                return false;
            }
            parent = parent.ParentBounds;
        }
        return false;
    }

    private static AccessTools.FieldRef<GuiComposer, Dictionary<string, GuiElement>>? TryComposerField(string name)
    {
        try
        {
            return AccessTools.Field(typeof(GuiComposer), name) is null ? null : AccessTools.FieldRefAccess<GuiComposer, Dictionary<string, GuiElement>>(name);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Forgets the session state (host disposal).</summary>
    public static void Reset()
    {
        failed = false;
        HostedLog.Reset();
        lock (Gate)
        {
            Areas.Clear();
        }
    }
}

/// <summary>
/// Draws a composer's static texture right after the BetterUIX card (draw order −0.05: the card is −0.1, content 0) instead of before every
/// interactive element, so static elements of hosted foreign content (<c>AddStaticText</c>, <c>AddInset</c>, static custom draws: baked into
/// that texture at compose time) show on the per-frame card instead of under it (lesson TODO-0349). Installed with <see cref="TryInstall"/>,
/// which also switches the composer's own static pass off (<c>OnlyDynamic</c>). Same draw call as vanilla's <c>GuiComposer.Render</c>
/// (texture at the composer's render position, at least the composer's size, its z depth and colour). Never takes a press.
/// </summary>
internal sealed class ComposerStaticLayer : UixPassiveElement
{
    public const double LayerDrawOrder = -0.05;

    private static readonly AccessTools.FieldRef<GuiComposer, LoadedTexture>? TextureRef = TryTextureRef();

    private readonly GuiComposer composer;

    private ComposerStaticLayer(ICoreClientAPI capi, GuiComposer composer)
        : base(capi, ElementBounds.Fixed(0, 0, 0, 0))
    {
        this.composer = composer;
    }

    public override double DrawOrder => LayerDrawOrder;

    /// <summary>Adds the layer to <paramref name="composer"/> (not composed yet) and turns its static pass off; false (nothing changed) when the texture field is missing.</summary>
    public static bool TryInstall(ICoreClientAPI capi, GuiComposer composer)
    {
        if (TextureRef is null)
        {
            return false;
        }
        composer.AddInteractiveElement(new ComposerStaticLayer(capi, composer), "betteruix-static-layer");
        composer.OnlyDynamic();
        return true;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surface) => Bounds.CalcWorldBounds();

    public override void RenderInteractiveElements(float deltaTime)
    {
        LoadedTexture? texture = TextureRef?.Invoke(composer);
        if (texture is null || texture.TextureId == 0)
        {
            return;
        }
        ElementBounds b = composer.Bounds;
        int width = Math.Max(b.OuterWidthInt, texture.Width);
        int height = Math.Max(b.OuterHeightInt, texture.Height);
        api.Render.Render2DTexture(texture.TextureId, (int)b.renderX, (int)b.renderY, width, height, composer.zDepth, composer.Color);
    }

    public override bool IsPositionInside(int posX, int posY) => false;

    private static AccessTools.FieldRef<GuiComposer, LoadedTexture>? TryTextureRef()
    {
        try
        {
            return AccessTools.Field(typeof(GuiComposer), "staticElementsTexture") is null
                ? null
                : AccessTools.FieldRefAccess<GuiComposer, LoadedTexture>("staticElementsTexture");
        }
        catch
        {
            return null;
        }
    }
}
