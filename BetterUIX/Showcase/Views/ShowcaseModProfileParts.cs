using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using BetterUIX.Vanilla.MainMenu.ModsScreen;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Showcase.Views;

/// <summary>
/// The looks BetterUIX paints into BetterMods' Mod Profiles window, drawn from their style classes without BetterMods: a profile list with
/// the accent bar on the viewed profile and the dot on the applied one, the toggle-all box in its three states, and a version menu.
/// Static: hosted in a <see cref="ShowcaseStaticHost"/>.
/// </summary>
internal sealed class ShowcaseModProfileParts : UixPassiveElement
{
    private const double ListWidth = 184;
    private const double Gap = 24;
    private const double MenuWidth = 150;
    private const double MenuLine = 30;
    private const double BoxIcon = 12;

    public const double Width = ListWidth + 2 * Gap + UixFormMetrics.CheckSize + MenuWidth;
    public const double Height = 3 * MenuLine + 2 * UixBetterModsIngameLayout.MenuPad;

    private static readonly string[] Profiles = { "Default", "Building", "Testing" };
    private static readonly string[] Versions = { "1.5.0", "1.4.0", "1.3.2" };
    private static readonly UixTriState[] BulkStates = { UixTriState.None, UixTriState.Some, UixTriState.All };

    public ShowcaseModProfileParts(ICoreClientAPI capi, ElementBounds bounds)
        : base(capi, bounds)
    {
    }

    public override void ComposeElements(Context ctx, ImageSurface surface)
    {
        if (UixRuntime.Current?.Theme is not { } theme)
        {
            return;
        }
        Bounds.CalcWorldBounds();
        ctx.Save();
        ctx.Translate(Bounds.drawX, Bounds.drawY);
        PaintProfiles(ctx, theme);
        PaintBulk(ctx, theme, scaled(ListWidth + Gap));
        ctx.Translate(scaled(ListWidth + 2 * Gap + UixFormMetrics.CheckSize), 0);
        PaintMenu(ctx, theme);
        ctx.Restore();
    }

    private static UixVisual Look(string styleClass, UixTheme theme) => UixStyleRegistry.Resolve(styleClass, theme).Normal;

    /// <summary>The first profile is the viewed and the applied one.</summary>
    private static void PaintProfiles(Context ctx, UixTheme theme)
    {
        double width = scaled(ListWidth);
        double item = scaled(UixBetterModsIngameLayout.ProfileItem);
        double dot = scaled(UixBetterModsIngameLayout.Dot);
        for (int i = 0; i < Profiles.Length; i++)
        {
            bool viewed = i == 0;
            double y = i * scaled(UixBetterModsIngameLayout.ProfileItem + UixBetterModsIngameLayout.ProfileGap);
            UixVisual v = Look(viewed ? UixNavigationStyles.ItemSelectedClass : UixNavigationStyles.ItemClass, theme);
            if (viewed)
            {
                ModsPaint.Fill(ctx, v, 0, y, width, item);
                UixRect bar = UixProfileAccent.Rect(ModsPaint.Rect(0, y, width, item), (float)scaled(1));
                ModsPaint.Fill(ctx, Look(UixModsScreenStyles.ProfileAccentClass, theme), bar.X, bar.Y, bar.Width, bar.Height);
                ModsPaint.Fill(ctx, Look(UixModsScreenStyles.ProfileTabAppliedClass, theme) with { BorderWidth = 0f },
                    width - scaled(UixBetterModsIngameLayout.DotRight) - dot, y + (item - dot) / 2, dot, dot);
            }
            CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Base,
                viewed ? theme.Typography.HeadingWeight : theme.Typography.BodyWeight, v.TextColor);
            ModsPaint.Line(ctx, font, Profiles[i], scaled(UixBetterModsIngameLayout.ProfileLabelX), y + item / 2);
        }
    }

    private static void PaintBulk(Context ctx, UixTheme theme, double x)
    {
        double size = scaled(UixFormMetrics.CheckSize);
        double icon = scaled(BoxIcon);
        for (int i = 0; i < BulkStates.Length; i++)
        {
            UixVisual v = Look(UixModsScreenStyles.BulkClass(BulkStates[i]), theme);
            double y = i * scaled(MenuLine) + (scaled(MenuLine) - size) / 2;
            ModsPaint.Fill(ctx, v, x, y, size, size);
            if (BulkStates[i] != UixTriState.None)
            {
                ModsPaint.Icon(ctx, BulkStates[i] == UixTriState.All ? UixIcon.Check : UixIcon.Dash, x + (size - icon) / 2, y + (size - icon) / 2,
                    icon, v.TextColor);
            }
        }
    }

    /// <summary>The first entry (a download) as under the pointer, the second as the chosen one.</summary>
    private static void PaintMenu(Context ctx, UixTheme theme)
    {
        double width = scaled(MenuWidth);
        double pad = scaled(UixBetterModsIngameLayout.MenuPad);
        double line = scaled(MenuLine);
        double marker = scaled(UixBetterModsIngameLayout.MenuMarker);
        ModsPaint.Fill(ctx, Look(UixBetterModsStyles.PopupClass, theme), 0, 0, width, scaled(Height));
        UixStateStyles entry = UixStyleRegistry.Resolve(UixBetterModsStyles.MenuEntryClass, theme);
        UixVisual chosen = Look(UixVanillaControlStyles.DropDownOptionSelectedClass, theme) with { BorderWidth = 0f };
        UixColor mark = Look(UixBetterModsStyles.HighlightClass, theme).TextColor;
        CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Base, theme.Typography.BodyWeight, entry.Normal.TextColor);
        for (int i = 0; i < Versions.Length; i++)
        {
            double top = pad + i * line;
            UixVisual v = i == 0 ? entry.Hover : i == 1 ? chosen : entry.Normal;
            ModsPaint.Fill(ctx, v, pad, top, width - 2 * pad, line);
            if (i < 2)
            {
                ModsPaint.Icon(ctx, i == 0 ? UixIcon.Download : UixIcon.Check, pad + scaled(UixBetterModsIngameLayout.MenuEntryX),
                    top + (line - marker) / 2, marker, i == 1 ? mark : v.TextColor);
            }
            ModsPaint.Line(ctx, font, Versions[i], scaled(UixBetterModsIngameLayout.MenuTextX), top + line / 2);
        }
    }
}
