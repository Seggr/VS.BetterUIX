using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla.MainMenu.ModsScreen;

/// <summary>
/// BetterMods' notices as banners (FEAT-0063, <c>alert.warning</c> / <c>alert.danger</c>): a NEW element (key <see cref="Key"/>) added after
/// BetterMods' notice texts, so its static compose paints over them in the composer's static texture - an opaque banner in the notice's
/// tone with the notice's own text (read from the element; BetterMods' elements, keys and bounds stay as they are). BetterMods' notice
/// slot (read-only, failed shortcut, restart, other-version profile; right of the tabs) keeps its place; its own restart notice already
/// spans the list's width.
/// </summary>
internal sealed class ModsNoticeBanners : UixPassiveElement
{
    public const string Key = "betteruix-mods-banners";
    public const string Part = "notice banners";

    private readonly GuiComposer composer;
    private readonly string noticeKey;
    private readonly string selfNoticeKey;
    private readonly TextDrawUtil textUtil = new();

    public ModsNoticeBanners(ICoreClientAPI capi, ElementBounds bounds, GuiComposer composer, string noticeKey, string selfNoticeKey)
        : base(capi, bounds)
    {
        this.composer = composer;
        this.noticeKey = noticeKey;
        this.selfNoticeKey = selfNoticeKey;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic)
    {
        Bounds.CalcWorldBounds();
        if (!ModsScreenState.Active(Part))
        {
            return;
        }
        try
        {
            UixTheme theme = MainMenuUi.Theme;
            Paint(ctxStatic, theme, composer.GetElement(noticeKey) as GuiElementTextBase, null);
            Paint(ctxStatic, theme, composer.GetElement(selfNoticeKey) as GuiElementTextBase, UixModsTone.Danger);
        }
        catch (Exception ex)
        {
            // Painted over the static texture: a half banner would hide the notice, so recompose without banners next time.
            ModsScreenState.Fail(Part, ex);
        }
    }

    /// <summary>The text is in the game's error colour; false when a theme gives errors and warnings the same colour (it tells nothing then).</summary>
    private static bool IsErrorColoured(CairoFont? font)
        => BetterModsPopups.Same(font?.Color, GuiStyle.ErrorTextColor) && !BetterModsPopups.Same(GuiStyle.ErrorTextColor, GuiStyle.WarningTextColor);

    private void Paint(Context ctx, UixTheme theme, GuiElementTextBase? notice, UixModsTone? fixedTone)
    {
        string? text = notice?.Text;
        if (notice is null || string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        double s = ModsPaint.Scale;
        ElementBounds b = notice.Bounds;
        b.CalcWorldBounds();
        double pad = UixModsScreenLayout.BannerPadding * s;
        double x = b.drawX - pad;
        double y = b.drawY - pad;
        double w = b.OuterWidth + 2 * pad;
        double h = b.OuterHeight + 2 * pad;
        UixModsTone tone = fixedTone ?? UixModsScreenText.NoticeTone(text, IsErrorColoured(notice.Font));
        UixFeedbackTone feedback = tone == UixModsTone.Danger ? UixFeedbackTone.Danger : UixFeedbackTone.Warning;
        UixVisual alert = UixStyleRegistry.Resolve(UixFeedbackStyles.AlertClass(feedback, callout: false), theme).Normal;
        // Opaque base first: the banner hides the notice text it replaces.
        ModsPaint.Fill(ctx, new UixVisual { Radius = alert.Radius }.WithFill(theme.Colors.Surface.WithAlpha(1f)), x, y, w, h);
        ModsPaint.Fill(ctx, alert, x, y, w, h);
        CairoFont font = ModsPaint.Font(theme, theme.Typography.Sizes.Xs, theme.Typography.ButtonWeight, UixModsScreenStyles.ToneText(theme, tone));
        double inner = Math.Max(1, w - 2 * pad - 8 * s);
        if (font.GetTextExtents(text).XAdvance <= inner)
        {
            ModsPaint.Line(ctx, font, text, x + pad + 4 * s, y + h / 2);
        }
        else
        {
            textUtil.AutobreakAndDrawMultilineTextAt(ctx, font, text, x + pad + 4 * s, y + pad, inner);
        }
    }
}
