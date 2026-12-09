using System;
using System.Collections.Generic;
using System.Linq;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace BetterUIX.Vanilla;

/// <summary>A button read back from vanilla's composed escape menu (vanilla's or another mod's).</summary>
internal sealed record PauseButtonInfo(string Key, string Text, ActionConsumable? OnClick, bool Enabled, float Y);

/// <summary>A hosting status line read back from vanilla's composed escape menu.</summary>
internal sealed record PauseStatusInfo(string Key, string Vtml, Action<LinkTextComponent>? OnLink, UixPauseStatusTone Tone, float Y)
{
    /// <summary>Vanilla's hover text(s) for this line, shown as the info tooltip.</summary>
    public string Tip { get; set; } = "";
}

/// <summary>
/// Where the pause menu builder places its elements: the escape menu's full-screen composer, or a showcase stage (the showcase's
/// pause menu demo composes the same screens through <see cref="UixPauseMenuBuilder.ComposeHome"/> /
/// <see cref="UixPauseMenuBuilder.ComposeConfirm"/>).
/// </summary>
/// <param name="X">Offset of the stage's top-left corner (unscaled).</param>
/// <param name="Y">Offset of the stage's top-left corner (unscaled).</param>
/// <param name="Suffix">Appended to every element key (showcase stages share one composer).</param>
/// <param name="ScrimZ">Z depth of the scrim.</param>
internal readonly record struct PauseMenuOrigin(double X, double Y, string Suffix, float ScrimZ)
{
    /// <summary>
    /// The escape menu itself: no offset, vanilla's keys unchanged, the scrim just behind everything else of this dialog (and in
    /// front of every HUD: each dialog has its own z slice).
    /// </summary>
    public static PauseMenuOrigin Dialog { get; } = new(0, 0, "", 49f);

    /// <summary>A screen-pixel rect of the layouts as <c>fixed*</c> bounds at this origin (the one conversion, §9.4, PX-08).</summary>
    public ElementBounds Bounds(UixRect screen, float scale)
    {
        ElementBounds bounds = UixFixedBounds.OfScreen(screen, scale);
        bounds.fixedX += X;
        bounds.fixedY += Y;
        return bounds;
    }

    /// <summary>A screen-pixel rect in unscaled units at this origin, edges on whole device px (§9.4, PX-08).</summary>
    public UixRect Unscaled(UixRect screen, float scale) => UixFixedBounds.FromScreen(screen, scale).Offset((float)X, (float)Y);

    public string Key(string key) => key + Suffix;
}

/// <summary>
/// Builds the restyled escape menu composers (<see cref="PauseMenuPatch"/>) from what vanilla just composed: every element of vanilla's
/// composer is read back (heading, hosting rich texts and their hover texts, every text button with its own click handler, the
/// confirm's texts and switch); an element type it does not know (another mod added something that is not a button) makes it keep
/// vanilla's composer for that build (logged once per type). The new composer covers the whole window: scrim, panel (no logo), heading,
/// hosting lines (keys <c>hosttext</c> / <c>internethosttext</c> stay <see cref="GuiElementRichtext"/>), ornate buttons in vanilla's
/// order and groups (<see cref="UixPauseMenuLayout"/>), and for the confirm the switch under vanilla's key <c>switch</c>
/// (<see cref="GuiElementSwitch"/>, drawn by the RestyleSwitches look) and Cancel / Confirm (<see cref="UixPauseConfirmLayout"/>).
/// Buttons that carry a key of their own (not composer-generated) become <see cref="UixTextButton"/>s under that key, so a
/// <c>GetButton(key)</c> cast still works. The composition itself (<see cref="ComposeHome"/> / <see cref="ComposeConfirm"/>) also draws
/// the showcase's pause menu demo (Interfaces view) at a <see cref="PauseMenuOrigin"/>.
/// </summary>
internal static class UixPauseMenuBuilder
{
    public const string HostTextKey = "hosttext";
    public const string InternetHostTextKey = "internethosttext";
    public const string SwitchKey = "switch";

    // Inner metrics of a hosting line (playground statusHtml): padding, icon gap, tone icon, info icon (unscaled).
    private const float StatusPadding = 8f;
    private const float StatusIconGap = 6f;
    private const float StatusIconSize = UixIconScale.Md; // icon scale (TY-09; was 15)
    private const float InfoIconSize = UixIconScale.Sm;

    // Extra width for a single-line hosting text over its plain-text measure (VTML links), so it never wraps.
    private const float TextSlack = 6f;

    // Vanilla's switch size (AddSwitch default) and the gap to its label (playground switch row).
    private const float SwitchSize = 30f;
    private const float SwitchLabelGap = 12f;

    /// <summary>
    /// Builds the home composer under vanilla's name, or returns null and a reason when vanilla's composer holds something this
    /// restyle does not know (vanilla's composer then stays). Throws on any other failure (the caller falls back to vanilla).
    /// </summary>
    public static GuiComposer? BuildHome(ICoreClientAPI capi, GuiDialog dialog, GuiComposer vanilla, out string? skipReason)
    {
        skipReason = null;
        string? heading = null;
        var statuses = new List<PauseStatusInfo>();
        var hovers = new List<(string Text, float Y)>();
        var buttons = new List<PauseButtonInfo>();
        foreach ((string key, GuiElement element) in PauseMenuPatch.ElementsOf(vanilla))
        {
            Type type = element.GetType();
            if (type == typeof(GuiElementDialogBackground))
            {
                continue;
            }
            if (type == typeof(GuiElementStaticText) && heading is null)
            {
                heading = ((GuiElementStaticText)element).Text ?? "";
                continue;
            }
            if (type == typeof(GuiElementRichtext) && (key == HostTextKey || key == InternetHostTextKey))
            {
                statuses.Add(StatusOf(dialog, key, YOf(element)));
                continue;
            }
            if (type == typeof(GuiElementHoverText))
            {
                hovers.Add((((GuiElementHoverText)element).Text ?? "", YOf(element)));
                continue;
            }
            if (type == typeof(GuiElementTextButton))
            {
                buttons.Add(ButtonOf(key, (GuiElementTextButton)element));
                continue;
            }
            skipReason = $"{type.FullName} (key '{key}')";
            return null;
        }
        if (buttons.Count == 0)
        {
            skipReason = "no buttons";
            return null;
        }
        foreach ((string text, float y) in hovers)
        {
            if (statuses.Count == 0 || string.IsNullOrWhiteSpace(text))
            {
                continue;
            }
            PauseStatusInfo nearest = statuses.OrderBy(st => Math.Abs(st.Y - y)).First();
            nearest.Tip = nearest.Tip.Length > 0 ? nearest.Tip + "\n\n" + text : text;
        }

        float scale = Scale();
        float w = capi.Render.FrameWidth;
        float h = capi.Render.FrameHeight;
        GuiComposer composer = capi.Gui.CreateCompo(PauseMenuPatch.HomeComposer, ScreenBounds(w, h, scale));
        ComposeHome(capi, composer, PauseMenuOrigin.Dialog, w, h, scale, heading ?? "", statuses, buttons);
        composer.Compose(focusFirstElement: false);
        return composer;
    }

    /// <summary>
    /// Adds the home screen for a window <paramref name="w"/> x <paramref name="h"/> (render pixels) at <paramref name="origin"/>:
    /// scrim, panel, heading, the hosting lines (one or two rows each) and the buttons in vanilla's order (row tops, composition
    /// order for equal rows) and groups (<see cref="UixPauseMenuLayout.GroupBreaks"/>).
    /// </summary>
    internal static void ComposeHome(ICoreClientAPI capi, GuiComposer composer, PauseMenuOrigin origin, float w, float h, float scale,
        string heading, IReadOnlyList<PauseStatusInfo> statuses, IReadOnlyList<PauseButtonInfo> buttons)
    {
        // Vanilla's order (composition order for equal rows) and groups from its row tops.
        List<PauseButtonInfo> sorted = buttons.OrderBy(b => b.Y).ToList();
        int[] groups = UixPauseMenuLayout.GroupBreaks(sorted.Select(b => b.Y).ToArray());

        UixTheme theme = PauseMenuPatch.Theme();

        // The content width does not depend on the row count: measure each line against it, then lay out with the real rows.
        float contentWidth = UixPauseMenuLayout.Compute(w, h, scale, UixPauseMenuMode.Panel, statuses.Count, groups).Heading.Width;
        CairoFont statusFont = UixFonts.Create(theme.Typography, UixPauseMenuLayout.StatusFontSize, theme.Typography.BodyWeight);
        var lines = new List<(PauseStatusInfo Info, int Rows, UixTextMeasurement Measure, float TextAvail)>();
        int totalRows = 0;
        foreach (PauseStatusInfo st in statuses)
        {
            float textAvail = TextAvail(contentWidth / scale, st);
            UixTextMeasurement m = UixTextTexture.Measure(UixPauseMenuLayout.PlainText(st.Vtml), statusFont, Math.Max(1, (int)(textAvail * scale)));
            int rows = UixPauseMenuLayout.StatusRowsFor(m.Lines.Length);
            lines.Add((st, rows, m, textAvail));
            totalRows += rows;
        }

        UixPauseMenuRects rects = UixPauseMenuLayout.Compute(w, h, scale, UixPauseMenuMode.Panel, totalRows, groups);
        AddBackdrop(capi, composer, origin, rects.Scrim, rects.Panel, rects.Floating, scale);
        composer.AddInteractiveElement(new PauseText(capi, origin.Bounds(rects.Heading, scale), UixPauseMenuStyles.HeadingClass, heading,
            UixPauseMenuLayout.HeadingFontSize, bold: true, center: true, wrap: false));

        int row = 0;
        foreach ((PauseStatusInfo st, int rows, UixTextMeasurement m, float textAvail) in lines)
        {
            UixRect rect = UixPauseMenuLayout.SpanRows(rects.Status, row, rows);
            row += rows;
            AddStatusLine(capi, composer, origin, theme, rect, st, rows, m, textAvail, scale);
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            AddButton(capi, composer, origin, sorted[i], origin.Bounds(rects.Buttons[i], scale));
        }
    }

    /// <summary>
    /// Builds the open-to-LAN / internet confirm under vanilla's name, or returns null and a reason when vanilla's composer is not the
    /// shape this restyle knows. <paramref name="text"/> is vanilla's confirm text (RequireConfirm's argument).
    /// </summary>
    public static GuiComposer? BuildConfirm(ICoreClientAPI capi, GuiComposer vanilla, string? text, out string? skipReason)
    {
        skipReason = null;
        var texts = new List<string>();
        GuiElementSwitch? vanillaSwitch = null;
        var buttons = new List<PauseButtonInfo>();
        foreach ((string key, GuiElement element) in PauseMenuPatch.ElementsOf(vanilla))
        {
            Type type = element.GetType();
            if (type == typeof(GuiElementDialogBackground))
            {
                continue;
            }
            if (type == typeof(GuiElementStaticText))
            {
                texts.Add(((GuiElementStaticText)element).Text ?? "");
                continue;
            }
            if (type == typeof(GuiElementSwitch) && key == SwitchKey && vanillaSwitch is null)
            {
                vanillaSwitch = (GuiElementSwitch)element;
                continue;
            }
            if (type == typeof(GuiElementTextButton))
            {
                buttons.Add(ButtonOf(key, (GuiElementTextButton)element));
                continue;
            }
            skipReason = $"{type.FullName} (key '{key}')";
            return null;
        }
        int expectedTexts = vanillaSwitch is null ? 2 : 3;
        if (buttons.Count != 2 || texts.Count != expectedTexts)
        {
            skipReason = $"{buttons.Count} buttons and {texts.Count} texts";
            return null;
        }

        float scale = Scale();
        float w = capi.Render.FrameWidth;
        float h = capi.Render.FrameHeight;
        GuiComposer composer = capi.Gui.CreateCompo(PauseMenuPatch.ConfirmComposer, ScreenBounds(w, h, scale));
        ComposeConfirm(capi, composer, PauseMenuOrigin.Dialog, w, h, scale, texts[0], string.IsNullOrEmpty(text) ? texts[1] : text,
            vanillaSwitch is null ? null : texts[2], _ => { }, buttons[0], buttons[1]);
        composer.Compose(focusFirstElement: false);
        if (vanillaSwitch is not null && composer.GetSwitch(SwitchKey) is { } ours)
        {
            ours.On = vanillaSwitch.On;
        }
        return composer;
    }

    /// <summary>
    /// Adds the confirm for a window <paramref name="w"/> x <paramref name="h"/> (render pixels) at <paramref name="origin"/>: scrim,
    /// panel, title, text, the advertise switch row when <paramref name="switchLabel"/> is set (a vanilla <see cref="GuiElementSwitch"/>
    /// under <see cref="SwitchKey"/> + the origin's suffix, drawn by the RestyleSwitches look), Cancel left and Confirm right.
    /// </summary>
    internal static void ComposeConfirm(ICoreClientAPI capi, GuiComposer composer, PauseMenuOrigin origin, float w, float h, float scale,
        string title, string body, string? switchLabel, Action<bool> onSwitch, PauseButtonInfo cancel, PauseButtonInfo confirm)
    {
        UixPauseConfirmRects rects = UixPauseConfirmLayout.Compute(w, h, scale, switchLabel is not null);
        AddBackdrop(capi, composer, origin, rects.Scrim, rects.Panel, false, scale);
        composer.AddInteractiveElement(new PauseText(capi, origin.Bounds(rects.Title, scale), UixPauseMenuStyles.HeadingClass, title,
            UixPauseConfirmLayout.TitleFontSize, bold: true, center: false, wrap: false));
        composer.AddInteractiveElement(new PauseText(capi, origin.Bounds(rects.Body, scale), UixPauseMenuStyles.BodyClass, body,
            UixPauseConfirmLayout.BodyFontSize, bold: false, center: false, wrap: true));
        if (switchLabel is not null)
        {
            UixRect r = origin.Unscaled(rects.SwitchRow, scale); // edges on whole device px (§9.4, PX-08)
            double x = r.X;
            double y = r.Y + UixPixel.CenterUnscaled(r.Height, SwitchSize);
            composer.AddSwitch(onSwitch, ElementBounds.Fixed(x, y, SwitchSize, SwitchSize), origin.Key(SwitchKey), SwitchSize);
            double labelX = x + SwitchSize + SwitchLabelGap;
            composer.AddInteractiveElement(new PauseText(capi,
                ElementBounds.Fixed(labelX, r.Y, Math.Max(1.0, r.Right - labelX), r.Height),
                UixPauseMenuStyles.BodyClass, switchLabel, UixPauseConfirmLayout.BodyFontSize, bold: false, center: false, wrap: false));
        }
        AddButton(capi, composer, origin, cancel, origin.Bounds(rects.Cancel, scale));
        AddButton(capi, composer, origin, confirm, origin.Bounds(rects.Confirm, scale));
    }

    private static float Scale() => UixPixel.SafeScale(RuntimeEnv.GUIScale);

    /// <summary>The full-screen composer root (the frame size is whole device px).</summary>
    private static ElementBounds ScreenBounds(float w, float h, float scale) => PauseMenuOrigin.Dialog.Bounds(new UixRect(0f, 0f, w, h), scale);

    private static float YOf(GuiElement element) => (float)(element.Bounds.fixedY + element.Bounds.fixedOffsetY);

    private static PauseButtonInfo ButtonOf(string key, GuiElementTextButton button)
        => new(key, button.Text ?? "", PauseMenuPatch.OnClickOf(button), button.Enabled, YOf(button));

    private static PauseStatusInfo StatusOf(GuiDialog dialog, string key, float y)
    {
        if (key == HostTextKey)
        {
            return new PauseStatusInfo(key, Lang.Get("singleplayer-hosting-local"), PauseMenuPatch.LinkHandler(dialog, local: true),
                UixPauseStatusTone.Neutral, y);
        }
        string vtml = PauseMenuPatch.InternetHosting(dialog);
        if (vtml.Length == 0)
        {
            vtml = Lang.Get("Searching for UPnP devices...");
        }
        UixPauseStatusTone tone = UixPauseMenuLayout.InternetTone(PauseMenuPatch.InternetWarn(dialog), PauseMenuPatch.AdvertiseStatus(dialog));
        return new PauseStatusInfo(key, vtml, PauseMenuPatch.LinkHandler(dialog, local: false), tone, y);
    }

    /// <summary>Unscaled room for the text of a line in a content column <paramref name="contentWidth"/> wide.</summary>
    private static float TextAvail(float contentWidth, PauseStatusInfo st)
    {
        float lead = st.Tone == UixPauseStatusTone.Neutral ? 0f : StatusIconSize + StatusIconGap;
        float tip = st.Tip.Length > 0 ? StatusIconGap + InfoIconSize : 0f;
        return Math.Max(1f, contentWidth - 2f * StatusPadding - lead - tip);
    }

    private static void AddBackdrop(ICoreClientAPI capi, GuiComposer composer, PauseMenuOrigin origin, UixRect scrim, UixRect panel,
        bool floating, float scale)
    {
        // The scrim draws first, at the origin's depth (the dialog: just behind everything else of it, see PauseMenuOrigin.Dialog).
        composer.AddInteractiveElement(new PauseBox(capi, origin.Bounds(scrim, scale), UixPauseMenuStyles.ScrimClass, -0.3)
        {
            ZDepth = origin.ScrimZ,
        });
        if (!floating)
        {
            composer.AddInteractiveElement(new PauseBox(capi, origin.Bounds(panel, scale), UixPauseMenuStyles.PanelClass, -0.2));
        }
    }

    private static void AddStatusLine(ICoreClientAPI capi, GuiComposer composer, PauseMenuOrigin origin, UixTheme theme, UixRect rect,
        PauseStatusInfo st, int rows, UixTextMeasurement measured, float textAvail, float scale)
    {
        if (rect.Width <= 0f)
        {
            return;
        }
        bool lead = st.Tone != UixPauseStatusTone.Neutral;
        bool tip = st.Tip.Length > 0;
        UixRect unit = origin.Unscaled(rect, scale); // edges on whole device px (§9.4, PX-08)
        float boxW = unit.Width;
        float boxH = unit.Height;
        float textW = rows > 1 ? textAvail : Math.Min(textAvail, MathF.Ceiling(measured.Width / scale) + TextSlack);
        float textH = Math.Min(boxH, Math.Max(1f, MathF.Ceiling(measured.Height / scale)));
        float leadW = lead ? StatusIconSize + StatusIconGap : 0f;
        float tipW = tip ? StatusIconGap + InfoIconSize : 0f;
        float start = Math.Max(StatusPadding, UixPixel.CenterUnscaled(boxW, leadW + textW + tipW));
        string styleClass = UixPauseMenuStyles.StatusClassFor(st.Tone);
        UixIcon? icon = st.Tone switch
        {
            UixPauseStatusTone.Ok => UixIcon.CheckCircle,
            UixPauseStatusTone.Warn => UixIcon.AlertTriangle,
            _ => null,
        };
        var box = new PauseBox(capi, origin.Bounds(rect, scale), styleClass, -0.1, icon, start + StatusIconSize / 2f, tip,
            start + leadW + textW + StatusIconGap + InfoIconSize / 2f, StatusIconSize);
        composer.AddInteractiveElement(box);

        UixColor color = UixStyleRegistry.Resolve(styleClass, theme).Normal.TextColor;
        CairoFont font = UixFonts.Create(theme.Typography, UixPauseMenuLayout.StatusFontSize, theme.Typography.BodyWeight, color)
            .WithOrientation(rows > 1 ? EnumTextOrientation.Center : EnumTextOrientation.Left);
        var bounds = ElementBounds.Fixed(unit.X + start + leadW, unit.Y + UixPixel.CenterUnscaled(boxH, textH), textW, textH);
        var richtext = new PauseStatusText(capi, VtmlUtil.Richtextify(capi, st.Vtml, font, st.OnLink), bounds,
            UixPauseMenuLayout.StatusFontSize, styleClass);
        composer.AddInteractiveElement(richtext, origin.Key(st.Key));
        if (tip)
        {
            composer.AddInteractiveElement(new UixTooltip(capi, box, st.Tip));
        }
    }

    private static void AddButton(ICoreClientAPI capi, GuiComposer composer, PauseMenuOrigin origin, PauseButtonInfo info, ElementBounds bounds)
    {
        if (UixPauseMenuLayout.IsGeneratedKey(info.Key))
        {
            composer.AddInteractiveElement(new UixOrnateButton(capi, info.Text, info.OnClick, bounds, UixOrnatePalette.Adventure,
                UixButtonSize.Md, info.Enabled));
            return;
        }
        // Another mod's button with its own key: keep a castable GuiElementTextButton under that key.
        ActionConsumable onClick = info.OnClick ?? (() => false);
        composer.AddInteractiveElement(new UixTextButton(capi, info.Text, onClick, bounds, UixButtonVariant.Secondary, UixButtonSize.Md)
        {
            Enabled = info.Enabled,
        }, origin.Key(info.Key));
    }
}
