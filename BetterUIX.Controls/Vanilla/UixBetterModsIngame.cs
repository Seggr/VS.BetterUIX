using System;
using System.Collections.Generic;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;

namespace BetterUIX.Controls.Vanilla;

/// <summary>The accent bar of the viewed profile (class <c>mods.profile.accent</c>), in game and in the main menu's profile list. Pure.</summary>
public static class UixProfileAccent
{
    /// <summary>Distance from the item's left edge (unscaled).</summary>
    public const float X = 3f;

    /// <summary>Distance from the item's top and bottom (unscaled).</summary>
    public const float InsetY = 6f;

    public const float Width = 3f;

    public const float Radius = 1.5f;

    /// <summary>The bar in <paramref name="item"/> (render px); empty for an item without room for it.</summary>
    public static UixRect Rect(UixRect item, float scale)
    {
        float s = UixPixel.SafeScale(scale);
        float height = item.Height - 2f * InsetY * s;
        return height <= 0f || item.Width < (X + Width) * s
            ? new UixRect(item.X, item.Y, 0f, 0f)
            : new UixRect(item.X + X * s, item.Y + InsetY * s, Width * s, height);
    }
}

/// <summary>
/// Lengths (unscaled) of BetterMods' in-game Mod Profiles window that BetterUIX paints to, as BetterMods lays them out
/// (<c>GuiElementProfileList</c>, <c>GuiElementProfileTabs</c>, <c>GuiElementModChips</c>, <c>GuiElementVersionMenu</c>,
/// <c>GuiElementRenamePanel</c>; playground: <c>BM_INGAME</c> in <c>js/ingame-bettermods-consts.js</c>).
/// </summary>
public static class UixBetterModsIngameLayout
{
    /// <summary>Profile list: an item, the gap below it, where its name starts.</summary>
    public const double ProfileItem = 30;

    public const double ProfileGap = 2;
    public const double ProfileLabelX = 14;

    /// <summary>Dot of the applied profile: diameter, distance from the right edge, gap to the name.</summary>
    public const double Dot = 7;

    public const double DotRight = 10;
    public const double DotGap = 6;

    /// <summary>Tab strip (classic layout): text padding, thickness of the viewed tab's underline.</summary>
    public const double TabPadX = 9;

    public const double TabUnderline = 2;

    /// <summary>Badge text size of a mod row and card.</summary>
    public const float BadgeSize = 11;

    /// <summary>Name on a classic card.</summary>
    public const float CardTitleSize = 18;

    /// <summary>"Update available" triangle on a classic card, its distance from the version, and the name's from both.</summary>
    public const double UpdateMarker = 16;

    public const double UpdateMarkerGap = 6;
    public const double CardTitleGap = 10;

    /// <summary>Gap between a classic card's version and the note after it.</summary>
    public const double VersionNoteGap = 5;

    /// <summary>Gap between two chips.</summary>
    public const double ChipGap = 8;

    /// <summary>Space between a chip's label and its count.</summary>
    public const double ChipCountGap = 5;

    /// <summary>Least distance of a chip's text from its ends.</summary>
    public const double ChipFitPad = 6;

    /// <summary>Space between a menu entry's text and the hint after it.</summary>
    public const double MenuHintGap = 4;

    /// <summary>Version menu: frame padding, entry padding, marker column and the gap after it.</summary>
    public const double MenuPad = 5;

    public const double MenuEntryX = 10;
    public const double MenuMarker = 14;
    public const double MenuMarkerGap = 7;

    /// <summary>Rename panel: frame padding, gap between the Delete button and the status line.</summary>
    public const double RenamePad = 6;

    public const double RenameStatusGap = 12;

    /// <summary>Icon over the "nothing found" text, and the distance of its two lines from the list's middle.</summary>
    public const double EmptyIcon = 30;

    public const double EmptyIconY = -31;
    public const double EmptyLineY = 5;
    public const double EmptyHintY = 32;

    /// <summary>
    /// What of the "nothing found" text shows in a list <paramref name="height"/> high (unscaled): in a low window the icon goes and the two
    /// lines share the middle. The numbers are the lines' distance from it.
    /// </summary>
    public static (bool Icon, double LineY, double HintY) EmptyPlaces(double height)
        => height >= 2 * (EmptyIcon / 2 - EmptyIconY) ? (true, EmptyLineY, EmptyHintY) : (false, (EmptyLineY - EmptyHintY) / 2, (EmptyHintY - EmptyLineY) / 2);

    /// <summary>
    /// Height (px) of the surface of a row in the mod browser. BetterMods' status line may start in the lower part of the last row, and it is
    /// in the window's static texture, which the surface would cover: the surface ends above it.
    /// </summary>
    public static double BrowseRowHeight(double top, double height, double? statusTop)
        => statusTop is { } status && status > top + height / 2 && status < top + height ? status - top : height;

    /// <summary>Size of the "nothing found" line.</summary>
    public const double EmptyLineSize = 16;

    public const double EmptyHintSize = 13;

    /// <summary>Where a version menu entry's text starts.</summary>
    public const double MenuTextX = MenuPad + MenuEntryX + MenuMarker + MenuMarkerGap;

    /// <summary>
    /// Right end of a profile's name in an item <paramref name="width"/> px wide; <paramref name="applied"/>: the item carries the dot.
    /// </summary>
    public static double ProfileTextRight(double width, bool applied, double scale)
        => width - (DotRight + (applied ? Dot + DotGap : 0)) * scale;

    /// <summary>The badge variant of BetterMods' <c>ModBadgeTone</c> (its order: neutral, info, success, warning).</summary>
    public static UixBadgeVariant BadgeOf(int tone) => tone switch
    {
        1 => UixBadgeVariant.Info,
        2 => UixBadgeVariant.Success,
        3 => UixBadgeVariant.Warning,
        _ => UixBadgeVariant.Secondary,
    };

    /// <summary>The square of a compact row's switch (px, from the row's corner), in the middle of the switch column.</summary>
    public static UixRect RowSwitch(UixModRowParts parts, double scale)
    {
        ArgumentNullException.ThrowIfNull(parts);
        double side = UixModCardLayout.SwitchSquare * UixModCardLayout.SwitchScale * scale;
        return new UixRect((float)(parts.Switch.CenterX * scale - side / 2), (float)(parts.Switch.CenterY * scale - side / 2), (float)side, (float)side);
    }

    /// <summary>A colour as the 0xAARRGGBB number <c>IRenderAPI.RenderRectangle</c> takes.</summary>
    public static int Argb(UixColor color)
    {
        static int Byte(float v) => (int)(Math.Clamp(v, 0f, 1f) * 255f + 0.5f);
        return (Byte(color.A) << 24) | (Byte(color.R) << 16) | (Byte(color.G) << 8) | Byte(color.B);
    }

    /// <summary>The first item of the list that shows at <paramref name="scrollPx"/>.</summary>
    public static int FirstVisible(double scrollPx, double pitchPx)
        => pitchPx <= 0 || !double.IsFinite(scrollPx) ? 0 : Math.Max(0, (int)Math.Floor(scrollPx / pitchPx));

    /// <summary>Left edge of chip <paramref name="index"/> (unscaled).</summary>
    public static double ChipX(IReadOnlyList<double> widths, int index)
    {
        ArgumentNullException.ThrowIfNull(widths);
        double x = 0;
        for (int i = 0; i < index && i < widths.Count; i++)
        {
            x += widths[i] + ChipGap;
        }
        return x;
    }

    /// <summary>A square of <paramref name="size"/> in the middle of a box, on whole px (the toggle-all box in BetterMods' 25 px square).</summary>
    public static UixRect Centred(double x, double y, double width, double height, double size)
        => new(UixPixel.RoundHalfUp((float)(x + (width - size) / 2)), UixPixel.RoundHalfUp((float)(y + (height - size) / 2)), (float)size, (float)size);

    /// <summary>
    /// Room for a tab's name (px) in a tab <paramref name="width"/> px wide: it may use half of the padding on its right, because BetterMods
    /// measures the ink of the text and not its advance.
    /// </summary>
    public static double TabTextRoom(double width, double scale) => Math.Max(0, width - 1.5 * TabPadX * scale);

    /// <summary>Room for a chip's label and count (px).</summary>
    public static double ChipTextRoom(double width, double scale) => Math.Max(0, width - 2 * ChipFitPad * scale);

    /// <summary>Room for a menu entry's text and hint (px) in a menu <paramref name="width"/> px wide.</summary>
    public static double MenuTextRoom(double width, double scale) => Math.Max(0, width - (MenuTextX + MenuEntryX / 2 + MenuPad) * scale);

    /// <summary>
    /// Splits BetterMods' chip text into label and count: the count is <paramref name="label"/>'s remainder. Anything else: the whole
    /// text as label.
    /// </summary>
    public static (string Label, string Count) ChipText(string? text, string? label)
        => string.IsNullOrEmpty(text) ? ("", "")
            : !string.IsNullOrEmpty(label) && text.Length > label.Length && text.StartsWith(label, StringComparison.Ordinal)
                && text[label.Length..].Trim() is { Length: > 0 } count
                ? (label, count)
                : (text, "");
}

/// <summary>
/// A label and a second text after it that fit a box together. <paramref name="After"/> is "" when there is none or no room for it.
/// </summary>
public readonly record struct UixBetterModsFitText(string Label, string After, float Size)
{
    /// <summary>
    /// Both at <paramref name="size"/> when they fit <paramref name="room"/>, else smaller, then the label shortened
    /// (<see cref="UixTextFit.DisplayLabel"/>). When not even that is enough, the label stays and the second text goes.
    /// <paramref name="measure"/>: a text's width at a size, in the unit of the room.
    /// </summary>
    public static UixBetterModsFitText Of(string? label, string? after, float gap, float room, float size, float floor, Func<string, float, float> measure)
    {
        ArgumentNullException.ThrowIfNull(measure);
        string first = label ?? "";
        if (!string.IsNullOrEmpty(after))
        {
            UixFittedText both = UixTextFit.DisplayLabel(first, room, size, floor, (text, s) => measure(text, s) + gap + measure(after, s));
            if (both.Text.Length > 0 && both.Text != UixTextFit.Ellipsis)
            {
                return new UixBetterModsFitText(both.Text, after, both.FontSize);
            }
        }
        UixFittedText alone = UixTextFit.DisplayLabel(first, room, size, floor, measure);
        return new UixBetterModsFitText(alone.Text, "", alone.FontSize);
    }
}

/// <summary>
/// Pixels for a texture the game draws without premultiplied alpha (<c>IRenderAPI.Render2DTexture</c>): Cairo's are premultiplied, so
/// half-transparent parts would come out too dark. Pure.
/// </summary>
public static class UixStraightAlpha
{
    /// <summary>Converts 4-byte pixels with the alpha last (Cairo's ARGB32 on little-endian: B, G, R, A) in place.</summary>
    public static void FromPremultiplied(Span<byte> pixels)
    {
        for (int i = 0; i + 3 < pixels.Length; i += 4)
        {
            int a = pixels[i + 3];
            if (a is 0 or 255)
            {
                continue;
            }
            for (int c = i; c < i + 3; c++)
            {
                pixels[c] = (byte)Math.Min(255, (pixels[c] * 255 + a / 2) / a);
            }
        }
    }
}

/// <summary>
/// For a texture drawn over another one that has the same text in another colour and stays: the soft edges of both would add up and the
/// text would look bolder. Pure.
/// </summary>
public static class UixShowThrough
{
    /// <summary>
    /// Takes out of <paramref name="top"/>, in place, what shows of <paramref name="below"/> through it, so that both together look like the
    /// top alone. Pixels are premultiplied, 4 bytes with the alpha last (Cairo's ARGB32 on little-endian), of the same size;
    /// <paramref name="below"/> is drawn without premultiplied alpha (<see cref="UixStraightAlpha"/>). <paramref name="ground"/> is about the
    /// colour behind both: it only matters at the edges of the text, where both are empty nothing changes.
    /// </summary>
    public static void Remove(Span<byte> top, ReadOnlySpan<byte> below, UixColor ground)
    {
        ReadOnlySpan<float> behind = stackalloc float[] { ground.B, ground.G, ground.R };
        for (int i = 0; i + 3 < top.Length && i + 3 < below.Length; i += 4)
        {
            int covered = below[i + 3];
            float through = 1f - top[i + 3] / 255f;
            if (covered == 0 || through <= 0f)
            {
                continue;
            }
            for (int c = 0; c < 3; c++)
            {
                float shown = Math.Min(below[i + c], covered) - covered * behind[c];
                top[i + c] = (byte)Math.Clamp(MathF.Round(top[i + c] - shown * through), 0f, 255f);
            }
        }
    }
}

/// <summary>What a text of BetterMods' in-game windows says, from its font (never from its words).</summary>
public enum UixBetterModsTextRole
{
    /// <summary>A colour of its own: stays as it is.</summary>
    Plain,

    /// <summary>Text in the game's text colour.</summary>
    Body,

    /// <summary>A heading (the game's "smallish" size).</summary>
    Heading,

    /// <summary>Dimmed text: notes, counts, group labels.</summary>
    Muted,

    Success,
    Warning,
    Error,
}

/// <summary>Telling BetterMods' texts apart and their colours. Pure.</summary>
public static class UixBetterModsTexts
{
    /// <summary>Text below this alpha is one BetterMods dimmed.</summary>
    public const double MutedBelow = 0.95;

    private const double SameColor = 0.01;

    /// <summary>
    /// The role of a text of size <paramref name="fontSize"/> in <paramref name="color"/> (RGBA, 0 to 1), given the game's heading size, its
    /// text colour and its message colours of that moment.
    /// </summary>
    public static UixBetterModsTextRole RoleOf(double fontSize, double[]? color, double headingSize, double[]? text, double[]? success, double[]? warning,
        double[]? error)
    {
        if (color is not { Length: >= 3 })
        {
            return UixBetterModsTextRole.Plain;
        }
        if (Same(color, error))
        {
            return UixBetterModsTextRole.Error;
        }
        if (Same(color, warning))
        {
            return UixBetterModsTextRole.Warning;
        }
        if (Same(color, success))
        {
            return UixBetterModsTextRole.Success;
        }
        if (color.Length >= 4 && color[3] < MutedBelow)
        {
            return UixBetterModsTextRole.Muted;
        }
        return Math.Abs(fontSize - headingSize) < 0.01 ? UixBetterModsTextRole.Heading
            : Same(color, text) ? UixBetterModsTextRole.Body : UixBetterModsTextRole.Plain;
    }

    /// <summary>The colour of a role; null for <see cref="UixBetterModsTextRole.Plain"/> (stays as it is).</summary>
    public static UixColor? Color(UixTheme theme, UixBetterModsTextRole role)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return role switch
        {
            UixBetterModsTextRole.Body or UixBetterModsTextRole.Heading => theme.Colors.Text,
            UixBetterModsTextRole.Muted => UixStyleRegistry.Resolve(UixModsScreenStyles.NoteClass, theme).Normal.TextColor,
            UixBetterModsTextRole.Success => UixModsScreenStyles.ToneText(theme, UixModsTone.Success),
            UixBetterModsTextRole.Warning => UixBetterModsStyles.ToneColor(theme, UixBetterModsTone.Warning),
            UixBetterModsTextRole.Error => UixBetterModsStyles.ErrorText(theme),
            _ => null,
        };
    }

    private static bool Same(double[] a, double[]? b)
        => b is { Length: >= 3 } && Math.Abs(a[0] - b[0]) < SameColor && Math.Abs(a[1] - b[1]) < SameColor && Math.Abs(a[2] - b[2]) < SameColor;
}

/// <summary>How BetterMods arranged its Mod Profiles window.</summary>
public enum UixBetterModsProfilesLayout
{
    /// <summary>Not as expected: the window keeps BetterMods' look.</summary>
    Unknown,

    /// <summary>Profiles in a list on the left, chips above the mods (<c>TryComposeNative</c>).</summary>
    Native,

    /// <summary>Profiles in a tab strip, no chips.</summary>
    Classic,
}

/// <summary>Reading the arrangement of BetterMods' Mod Profiles window from its elements. Pure.</summary>
public static class UixBetterModsProfiles
{
    /// <summary>
    /// The arrangement: <paramref name="hasList"/> = the profile element is BetterMods' list (not its tab strip), <paramref name="hasTabs"/>
    /// = it is the tab strip; both need the mod list.
    /// </summary>
    public static UixBetterModsProfilesLayout LayoutOf(bool hasList, bool hasTabs, bool hasCells)
        => !hasCells || hasList == hasTabs ? UixBetterModsProfilesLayout.Unknown
            : hasList ? UixBetterModsProfilesLayout.Native : UixBetterModsProfilesLayout.Classic;

    /// <summary>
    /// The unkeyed "Apply Profile" of the classic layout: the one button at the left edge of its row (Export stands right of it with an
    /// offset, Browse in the middle, the rest at the right). Null when there is not exactly one.
    /// </summary>
    public static string? ClassicApply(IReadOnlyList<UixBetterModsPlacedButton> buttons)
    {
        ArgumentNullException.ThrowIfNull(buttons);
        string? found = null;
        foreach (UixBetterModsPlacedButton b in buttons)
        {
            if (b.Side != UixBetterModsButtonSide.Left || Math.Abs(b.Offset) > 0.5)
            {
                continue;
            }
            if (found is not null)
            {
                return null;
            }
            found = b.Key;
        }
        return found;
    }

    /// <summary>
    /// Whether the list says that nothing was found: no rows although a text or a chip narrows them (an empty profile without either says
    /// nothing).
    /// </summary>
    public static bool ShowsEmpty(int rows, string? filter, bool chipOn) => rows == 0 && (chipOn || !string.IsNullOrWhiteSpace(filter));
}

/// <summary>Which edge of the window BetterMods aligned a button to.</summary>
public enum UixBetterModsButtonSide
{
    None,
    Left,
    Middle,
    Right,
}

/// <summary>A text button by its element key, side and offset from that side (unscaled).</summary>
public readonly record struct UixBetterModsPlacedButton(string Key, UixBetterModsButtonSide Side, double Offset);

/// <summary>
/// What BetterUIX reads from BetterMods for its three big in-game windows (1.2.9 and later). A missing window type or member: that window
/// is not touched, without a message. The key constants are read from BetterMods itself.
/// </summary>
public static class UixBetterModsIngameContract
{
    public const string ProfilesDialog = "BetterMods.Gui.GuiDialogModProfiles";
    public const string BrowserDialog = "BetterMods.Gui.GuiDialogModDbBrowser";
    public const string ConfigDialog = "BetterMods.Gui.GuiDialogConfigEditor";
    public const string ProfileTabs = "BetterMods.Gui.GuiElementProfileTabs";
    public const string ProfileList = "BetterMods.Gui.GuiElementProfileList";
    public const string ModChips = "BetterMods.Gui.GuiElementModChips";
    public const string ChipRules = "BetterMods.Profiles.ModListChips";
    public const string BulkToggle = "BetterMods.Gui.GuiElementBulkToggle";
    public const string Chrome = "BetterMods.Gui.GuiElementModManagerChrome";
    public const string CellLayout = "BetterMods.Gui.ModCellLayout";
    public const string Card = "BetterMods.Gui.ModCard";
    public const string ProfileUi = "BetterMods.Gui.ModsScreenProfileUi";

    /// <summary>
    /// Optional fields of <see cref="ProfileTabs"/>: which tab the two tab textures show, -1 before the first bake. Without them the viewed and
    /// the hovered tab keep their old colours until another tab becomes it.
    /// </summary>
    public const string BakedActiveTab = "composedActiveIndex";

    public const string BakedHoveredTab = "composedHoverIndex";

    /// <summary>The Mod Profiles window: its elements, what they bake and the fields that say what to paint.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ProfilesMembers = new (string, string)[]
    {
        (ProfilesDialog, "ComposerName"),
        (ProfilesDialog, "Compose"),
        (ProfilesDialog, "TabsKey"),
        (ProfilesDialog, "ListKey"),
        (ProfilesDialog, "CreateModCell"),
        (ProfilesDialog, "filterText"),
        (ProfilesDialog, "chipFilter"),
        (ProfileTabs, "ActiveIndex"),
        (ProfileTabs, "ComposeStrip"),
        (ProfileTabs, "ComposeHighlight"),
        (ProfileTabs, "stripTexture"),
        (ProfileTabs, "tabNames"),
        (ProfileTabs, "tabWidths"),
        (ProfileTabs, "tabOffsets"),
        (ProfileTabs, "scrollOffset"),
        (ProfileList, "ComposeList"),
        (ProfileList, "ComposeHover"),
        (ProfileList, "names"),
        (ProfileList, "appliedIndex"),
        (ProfileList, "listTexture"),
        (ProfileList, "hoverTexture"),
        (ProfileList, "scrollOffset"),
        (ModChips, "ComposeRow"),
        (ModChips, "ComposeHover"),
        (ModChips, "RenderInteractiveElements"),
        (ModChips, "chips"),
        (ModChips, "unscaledWidths"),
        (ModChips, "selected"),
        (ModChips, "counts"),
        (ModChips, "texture"),
        (ModChips, "hoverTexture"),
        (ChipRules, "Text"),
        (ChipRules, "Label"),
        (BulkToggle, "ComposeElements"),
        (BulkToggle, "RenderInteractiveElements"),
        (BulkToggle, "State"),
        (Chrome, "ComposeElements"),
        (Chrome, "rules"),
        (CellLayout, "IsCompact"),
        (CellLayout, "Badges"),
        (Card, "MenuButtons"),
        (ProfileUi, "ApplyButtonKey"),
    };

    /// <summary>The version menu and the rename panel (also used on the main menu, where <c>BetterModsBrowser</c> paints them).</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> PopupMembers = new (string, string)[]
    {
        (UixBetterModsPopupContract.PopupChrome, "ComposeFrame"),
        (UixBetterModsPopupContract.VersionMenu, "ComposeBody"),
        (UixBetterModsPopupContract.VersionMenu, "ComposeHover"),
        (UixBetterModsPopupContract.VersionMenu, "ComposeFrame"),
        (UixBetterModsPopupContract.VersionMenu, "ResetHoverBars"),
        (UixBetterModsPopupContract.VersionMenu, "popupWidth"),
        (UixBetterModsPopupContract.VersionMenu, "popupHeight"),
        (UixBetterModsPopupContract.VersionMenu, "contentTop"),
        (UixBetterModsPopupContract.VersionMenu, "lineHeight"),
        (UixBetterModsPopupContract.VersionMenu, "firstVisible"),
        (UixBetterModsPopupContract.VersionMenu, "visibleCount"),
        (UixBetterModsPopupContract.VersionMenu, "entries"),
        (UixBetterModsPopupContract.VersionMenu, "selectionShown"),
        (UixBetterModsPopupContract.VersionMenu, "hoverBars"),
        (UixBetterModsPopupContract.RenamePanel, "Compose"),
        (UixBetterModsPopupContract.RenamePanel, "IsOpen"),
        (UixBetterModsPopupContract.RenamePanel, "ComposeBody"),
        (UixBetterModsPopupContract.RenamePanel, "ComposeButtonState"),
        (UixBetterModsPopupContract.RenamePanel, "bodyTexture"),
        (UixBetterModsPopupContract.RenamePanel, "panelX"),
        (UixBetterModsPopupContract.RenamePanel, "panelY"),
        (UixBetterModsPopupContract.RenamePanel, "panelWidth"),
        (UixBetterModsPopupContract.RenamePanel, "panelHeight"),
        (UixBetterModsPopupContract.RenamePanel, "inputX"),
        (UixBetterModsPopupContract.RenamePanel, "inputY"),
        (UixBetterModsPopupContract.RenamePanel, "inputWidth"),
        (UixBetterModsPopupContract.RenamePanel, "inputHeight"),
        (UixBetterModsPopupContract.RenamePanel, "buttonX"),
        (UixBetterModsPopupContract.RenamePanel, "buttonY"),
        (UixBetterModsPopupContract.RenamePanel, "buttonWidth"),
        (UixBetterModsPopupContract.RenamePanel, "buttonHeight"),
        (UixBetterModsPopupContract.RenamePanel, "showDelete"),
        (UixBetterModsPopupContract.RenamePanel, "deleteArmed"),
        (UixBetterModsPopupContract.RenamePanel, "blankName"),
        (UixBetterModsPopupContract.RenamePanel, "HintText"),
        (UixBetterModsPopupContract.RenamePanel, "BlankNameText"),
        (UixBetterModsPopupContract.RenamePanel, "ArmedText"),
        (UixBetterModsPopupContract.RenamePanel, "DeleteLabel"),
        (UixBetterModsPopupContract.RenamePanel, "ConfirmLabel"),
    };

    /// <summary>The mod browser: its element keys and what its rows draw.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> BrowserMembers = new (string, string)[]
    {
        (BrowserDialog, "ComposerName"),
        (BrowserDialog, "Compose"),
        (UixBetterModsPopupContract.ModDbBrowserUi, "TitleKey"),
        (UixBetterModsPopupContract.ModDbBrowserUi, "InstallKey"),
        (UixBetterModsPopupContract.ModRow, "ComposeElements"),
        (UixBetterModsPopupContract.ModRow, "RenderInteractiveElements"),
        (UixBetterModsPopupContract.ModRow, "titleFont"),
        (UixBetterModsPopupContract.ModRow, "metaFont"),
        (UixBetterModsPopupContract.ModRow, "sublineFont"),
        (UixBetterModsPopupContract.ModRow, "authorFont"),
        (UixBetterModsPopupContract.ModRow, "authorLinkArgb"),
        (UixBetterModsPopupContract.ModRow, "hovering"),
        (UixBetterModsPopupContract.ModRow, "suppressHover"),
    };

    /// <summary>The config editor: its element keys.</summary>
    public static readonly IReadOnlyList<(string Type, string Member)> ConfigMembers = new (string, string)[]
    {
        (ConfigDialog, "ComposerName"),
        (ConfigDialog, "Compose"),
        (UixBetterModsPopupContract.ConfigEditor, "ContainerKey"),
        (UixBetterModsPopupContract.ConfigEditor, "SaveButtonKey"),
    };

    /// <summary>
    /// The vanilla controls BetterMods wraps to clip their drawing (<see cref="UixBetterModsPopupContract.ClippedPrefix"/> + this). Missing
    /// before BetterMods 1.2.10, which uses the game's own.
    /// </summary>
    public static readonly IReadOnlyList<string> ClippedControls = new[] { "TextInput", "NumberInput", "Switch", "Slider", "DropDown", "TextButton" };
}
