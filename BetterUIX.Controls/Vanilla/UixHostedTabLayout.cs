using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Rendering;

namespace BetterUIX.Controls.Vanilla;

/// <summary>The measured extent of a hosted tab's content: how far right and down it reaches from the tab area's origin (unscaled).</summary>
public readonly record struct UixTabExtent(float Width, float Height);

/// <summary>
/// Pure measuring and hosting decisions for foreign tab content inside a BetterUIX window (the character window hosts other mods' tabs and,
/// when another mod patches it, the dialog's own <c>ComposeCharacterTab</c>, by calling their compose code with its composer inside a tab
/// area). The mod side collects the composed element rects (area-relative, unscaled); this class turns them into the size the area needs
/// (<see cref="UixCharacterDialogLayout.ComputeForCharacterTab"/> applies the minimum and the screen limit; only the Character tab sizes the
/// window, every other tab scrolls inside it), the tab's frame (<see cref="Frame"/>) and the pointer rule of the scrolling viewport
/// (<see cref="HidesPointer"/>).
/// </summary>
public static class UixHostedTabLayout
{
    /// <summary>
    /// The extent of <paramref name="rects"/> (element rects relative to the tab area's origin, unscaled): the largest right edge and the
    /// largest bottom edge. Rects with a non-finite coordinate or size, or without area (width or height 0 or less: vanilla's
    /// <c>EndClip</c> markers, zero-size watchers), are ignored; content left of / above the origin does not shrink it (only right / bottom
    /// edges count, never below 0). Null or no usable rect: (0, 0).
    /// </summary>
    public static UixTabExtent Extent(IEnumerable<UixRect>? rects)
    {
        float right = 0f;
        float bottom = 0f;
        foreach (UixRect r in rects ?? Enumerable.Empty<UixRect>())
        {
            if (!float.IsFinite(r.X) || !float.IsFinite(r.Y) || !float.IsFinite(r.Width) || !float.IsFinite(r.Height)
                || r.Width <= 0f || r.Height <= 0f)
            {
                continue;
            }
            right = Math.Max(right, r.Right);
            bottom = Math.Max(bottom, r.Bottom);
        }
        return new UixTabExtent(right, bottom);
    }

    /// <summary>
    /// How often in a row one tab's area may grow (<see cref="Settle"/>): content laid out from the area's own size plus a margin would
    /// otherwise grow the window a little on every compose, up to the screen. A compose that does not grow the area resets the count, so a
    /// tab that switches between a small and a large view (a mod's vanity view) still gets its large size every time.
    /// </summary>
    public const int MaxGrowths = 2;

    /// <summary>
    /// The area a measured <paramref name="extent"/> needs: the extent minus <paramref name="bleed"/> on the right and bottom (vanilla's
    /// convention lets tab content reach that far past the area's fixed size, and the window keeps that room around the area:
    /// <see cref="UixCharacterDialogLayout.VanillaTabBleed"/>). Without this, content drawn <paramref name="bleed"/> past the area's own size
    /// (a clip from −3 to width + 3) would grow the area on every compose. Never negative; non-finite → 0.
    /// </summary>
    public static UixTabExtent AreaFor(UixTabExtent extent, float bleed)
    {
        float b = float.IsFinite(bleed) ? Math.Max(0f, bleed) : 0f;
        return new UixTabExtent(Positive(extent.Width - b), Positive(extent.Height - b));
    }

    /// <summary>
    /// The area to keep after measuring a compose that used <paramref name="used"/>: <paramref name="fitted"/> (the measured need, already
    /// clamped to the minimum and the screen). A growth (larger in either dimension) counts: after <see cref="MaxGrowths"/> growths in a row
    /// (<paramref name="growths"/>) a further one is refused, <paramref name="used"/> is kept and the count stays (refused until the content
    /// stops asking for more). A compose without growth (same size or smaller; shrinking is always allowed) resets the count to 0.
    /// <paramref name="nextGrowths"/> is the count to remember.
    /// </summary>
    public static UixTabExtent Settle(UixTabExtent used, UixTabExtent fitted, int growths, out int nextGrowths)
    {
        bool grows = fitted.Width > used.Width || fitted.Height > used.Height;
        if (!grows)
        {
            nextGrowths = 0;
            return fitted;
        }
        if (growths >= MaxGrowths)
        {
            nextGrowths = growths;
            return used;
        }
        nextGrowths = growths + 1;
        return fitted;
    }

    private static float Positive(float value) => float.IsFinite(value) && value > 0f ? value : 0f;

    /// <summary>
    /// How much of the measured extent (each dimension) an inset must cover to count as the hosted tab's frame (<see cref="Frame"/>).
    /// </summary>
    public const float FrameMinCover = 0.8f;

    /// <summary>
    /// The frame of a hosted tab: of <paramref name="insets"/> (the rects of its inset elements, area-relative, unscaled) the largest by area
    /// that covers at least <see cref="FrameMinCover"/> of <paramref name="extent"/> in both width and height (the dark container a mod draws
    /// behind its whole tab, e.g. a patched Character tab's 414 x 356 inset), first one on a tie, rounded to whole units; null when none
    /// does, the extent is empty, or the list is null. Rects with a non-finite value or without area are ignored.
    /// </summary>
    public static UixRect? Frame(IEnumerable<UixRect>? insets, UixTabExtent extent)
    {
        if (insets is null || !(extent.Width > 0f) || !(extent.Height > 0f) || !float.IsFinite(extent.Width) || !float.IsFinite(extent.Height))
        {
            return null;
        }
        UixRect? best = null;
        float bestArea = 0f;
        foreach (UixRect r in insets)
        {
            if (!float.IsFinite(r.X) || !float.IsFinite(r.Y) || !float.IsFinite(r.Width) || !float.IsFinite(r.Height)
                || r.Width <= 0f || r.Height <= 0f
                || r.Width < FrameMinCover * extent.Width || r.Height < FrameMinCover * extent.Height)
            {
                continue;
            }
            float area = r.Width * r.Height;
            if (area > bestArea)
            {
                best = r;
                bestArea = area;
            }
        }
        // Whole units (R9): measured from render pixels / GUI scale, so the remembered frame compares equal between composes.
        return best is { } f ? new UixRect(MathF.Round(f.X), MathF.Round(f.Y), MathF.Round(f.Width), MathF.Round(f.Height)) : null;
    }

    /// <summary>
    /// Whether a pointer event is hidden from a hosted tab's content (moved off screen for its elements; the window's own elements still see
    /// it): a press outside the visible viewport (clipped content must not be clicked), a move outside it while no mouse button is held
    /// (clipped content must not hover, show a tooltip or take a slot highlight). Moves while a button is held always pass, so drags that
    /// started inside (a scrollbar thumb, slot distribution) keep following the pointer.
    /// </summary>
    public static bool HidesPointer(bool insideViewport, bool isPress, bool buttonHeld)
        => !insideViewport && (isPress || !buttonHeld);

    /// <summary>
    /// A rect in tab-area units from render-pixel bounds: (<paramref name="absX"/> − <paramref name="areaAbsX"/>) / scale and so on, sizes
    /// divided by the scale (<see cref="UixPixel.SafeScale"/>, so a broken scale never divides by 0).
    /// </summary>
    public static UixRect ToAreaUnits(double absX, double absY, double width, double height, double areaAbsX, double areaAbsY, float guiScale)
    {
        float s = UixPixel.SafeScale(guiScale);
        return new UixRect((float)((absX - areaAbsX) / s), (float)((absY - areaAbsY) / s), (float)(width / s), (float)(height / s));
    }

    /// <summary>
    /// Whether the character window hosts the dialog's own (patched) <c>ComposeCharacterTab</c> instead of drawing BetterUIX's native Character
    /// tab: the switch (<see cref="UixVanillaUiConfig.HostForeignCharacterTab"/>) is on, hosting has not failed this session and at least one
    /// foreign Harmony owner (not BetterUIX's own, <see cref="UixBypassedHooks.IsOwn"/>; blank owners count as foreign) patches the method.
    /// </summary>
    public static bool ShouldHostCharacterTab(bool enabled, bool failed, IEnumerable<string?>? patchOwners)
        => enabled && !failed && (patchOwners ?? Enumerable.Empty<string?>()).Any(o => !UixBypassedHooks.IsOwn(o));

    /// <summary>
    /// The foreign owners of <paramref name="patchOwners"/>: BetterUIX's own left out, blanks as <see cref="UixBypassedHooks.UnknownOwner"/>,
    /// trimmed, distinct (ordinal, as Harmony compares ids) in first-seen order.
    /// </summary>
    public static IReadOnlyList<string> ForeignOwners(IEnumerable<string?>? patchOwners)
    {
        var owners = new List<string>();
        foreach (string? owner in patchOwners ?? Enumerable.Empty<string?>())
        {
            if (UixBypassedHooks.IsOwn(owner))
            {
                continue;
            }
            string id = string.IsNullOrWhiteSpace(owner) ? UixBypassedHooks.UnknownOwner : owner.Trim();
            if (!owners.Contains(id, StringComparer.Ordinal))
            {
                owners.Add(id);
            }
        }
        return owners;
    }

    /// <summary>
    /// The once-per-session Notification when the character window hosts a patched Character tab: which owners, what that means and how to
    /// get the old behaviour back (<paramref name="configKey"/> false in <paramref name="configFile"/>).
    /// </summary>
    public static string HostedMessage(IReadOnlyList<string> owners, string configKey, string configFile)
    {
        ArgumentNullException.ThrowIfNull(owners);
        string who = owners.Count == 0 ? UixBypassedHooks.UnknownOwner : string.Join(", ", owners.Select(o => "'" + o + "'"));
        return $"[BetterUIX] Character window: {who} {(owners.Count == 1 ? "patches" : "patch")} GuiDialogCharacter.ComposeCharacterTab; "
            + "the BetterUIX window stays and hosts that Character tab (their layout, sized to its content) instead of its own. "
            + $"Set \"{configKey}\": false in {configFile} to give the whole window back to vanilla instead.";
    }
}
