using System;
using System.Linq;
using System.Reflection;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Config;
using Xunit;

namespace BetterUIX.Tests.Vanilla.CrashRepro;

/// <summary>A vanilla composer's dialog background, positioned exactly as <c>GuiComposer.Compose</c> would see it.</summary>
internal sealed record DialogBackgroundCase(string Name, GuiComposer Composer, GuiElementDialogBackground Background, bool WithTitleBar,
    double StrokeWidth)
{
    /// <summary>Static surface size of the first compose: <c>(int)bounds.OuterWidth x (int)bounds.OuterHeight</c> (GuiComposer.cs ~381-388).
    /// Must be read before drawing: it also marks the composer bounds as the drawing surface, like Compose does.</summary>
    public (int Width, int Height) SurfaceSize
    {
        get
        {
            ElementBounds b = Composer.Bounds;
            // Exactly GuiComposer.Compose: world bounds first, then the composer bounds become the drawing surface, so the
            // elements' bgDrawX / bgDrawY (recomputed in their ComposeElements) are relative to the static surface.
            b.Initialized = false;
            b.CalcWorldBounds();
            b.IsDrawingSurface = true;
            return ((int)b.OuterWidth, (int)b.OuterHeight);
        }
    }

    public override string ToString() => Name;
}

/// <summary>
/// Builds the vanilla quern / firepit / tool mode composers' bounds trees (copied from vssurvivalmod
/// <c>GuiDialogBlockEntityQuern.SetupDialog</c>, <c>GuiDialogBlockEntityFirepit.SetupDialog</c> and VintagestoryLib
/// <c>GuiDialogToolMode.ComposeDialog</c>, game 1.22) through the real <c>GuiComposerManager</c> / <c>GuiComposer</c>; element
/// bodies that do not influence the background geometry (slot grids, the arrow drawer, the skill grids, the name text) are
/// custom-draw placeholders with the SAME bounds. Also runs the SHIPPED <c>LegacyDialogBackgroundPatch.ComposePrefix</c> (mod
/// assembly) - the restyled dialog background draw - on a given surface.
/// </summary>
internal static class VanillaDialogBackgrounds
{
    /// <summary>English Prospecting Pick tool mode names (vssurvivalmod ItemProspectingPick.cs ~35-36).</summary>
    public static readonly string[] ProspectingPickModes =
    {
        "Density Search Mode (Long range, chance based search)",
        "Node Search Mode (Short range, exact search)",
    };

    private static readonly DrawDelegateWithBounds Noop = (_, _, _) => { };

    /// <summary>
    /// <c>AddDialogTitleBar</c>'s bounds without the element (its constructor needs the game's Lang): <c>ElementStdBounds.TitleBar()</c>
    /// (full width, percentual) with the 100 x 25 child bounds of its hidden list menu (GuiElementDialogTitleBar ctor).
    /// </summary>
    private static void AddTitleBarPlaceholder(GuiComposer composer)
    {
        ElementBounds bounds = ElementStdBounds.TitleBar();
        bounds.WithChild(ElementBounds.Fixed(0.0, 0.0, 100.0, 25.0));
        composer.AddDynamicCustomDraw(bounds, Noop, "titlebar");
    }

    public static DialogBackgroundCase Quern(FakeGame game)
    {
        ElementBounds quernBounds = ElementBounds.Fixed(0, 0, 200, 90);
        ElementBounds inputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, 30, 1, 1);
        ElementBounds outputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 153, 30, 1, 1);
        ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        bgBounds.BothSizing = ElementSizing.FitToChildren;
        bgBounds.WithChildren(quernBounds);
        ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.RightMiddle)
            .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0);

        GuiComposer composer = game.Api.Gui.CreateCompo("blockentitymillstone0, 0, 0", dialogBounds);
        var bg = new GuiElementDialogBackground(game.Api, bgBounds, true, 5.0, 0.75f); // AddShadedDialogBG defaults
        composer.AddStaticElement(bg);
        AddTitleBarPlaceholder(composer);
        composer.BeginChildElements(bgBounds)
            .AddDynamicCustomDraw(quernBounds, Noop, "symbolDrawer")
            .AddStaticCustomDraw(inputSlotBounds, Noop)
            .AddStaticCustomDraw(outputSlotBounds, Noop)
            .EndChildElements();
        return new DialogBackgroundCase($"quern @{RuntimeEnv.GUIScale}", composer, bg, true, 5.0);
    }

    public static DialogBackgroundCase Firepit(FakeGame game, bool haveCookingContainer, int quantityCookingSlots = 4)
    {
        ElementBounds stoveBounds = ElementBounds.Fixed(0, 0, 210, 250);
        ElementBounds cookingSlotsSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, 30 + 45, 4, quantityCookingSlots / 4);
        cookingSlotsSlotBounds.fixedHeight += 10;
        double top = cookingSlotsSlotBounds.fixedHeight + cookingSlotsSlotBounds.fixedY;
        ElementBounds inputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, top, 1, 1);
        ElementBounds fuelSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 0, 110 + top, 1, 1);
        ElementBounds outputSlotBounds = ElementStdBounds.SlotGrid(EnumDialogArea.None, 153, top, 1, 1);
        ElementBounds bgBounds = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        bgBounds.BothSizing = ElementSizing.FitToChildren;
        bgBounds.WithChildren(stoveBounds);
        ElementBounds dialogBounds = ElementStdBounds.AutosizedMainDialog
            .WithFixedAlignmentOffset(-GuiStyle.DialogToScreenPadding, 0)
            .WithAlignment(EnumDialogArea.RightMiddle);
        // immersiveMouseMode off (default): vanilla shifts the dialog next to the block.
        dialogBounds.fixedOffsetY += (stoveBounds.fixedHeight + 65 + (haveCookingContainer ? 25 : 0)) * -0.5;
        dialogBounds.fixedOffsetX += (stoveBounds.fixedWidth + 10) * 1;

        GuiComposer composer = game.Api.Gui.CreateCompo("blockentitystove0, 0, 0", dialogBounds);
        var bg = new GuiElementDialogBackground(game.Api, bgBounds, true, 5.0, 0.75f);
        composer.AddStaticElement(bg);
        AddTitleBarPlaceholder(composer);
        composer.BeginChildElements(bgBounds)
            .AddDynamicCustomDraw(stoveBounds, Noop, "symbolDrawer")
            .AddStaticCustomDraw(ElementBounds.Fixed(0, 30, 210, 45), Noop);
        if (haveCookingContainer)
        {
            composer.AddStaticCustomDraw(cookingSlotsSlotBounds, Noop);
        }
        composer.AddStaticCustomDraw(fuelSlotBounds, Noop)
            .AddStaticCustomDraw(fuelSlotBounds.RightCopy(17, 16).WithFixedSize(60, 30), Noop)
            .AddStaticCustomDraw(inputSlotBounds, Noop)
            .AddStaticCustomDraw(inputSlotBounds.RightCopy(23, 16).WithFixedSize(60, 30), Noop)
            .AddStaticCustomDraw(outputSlotBounds, Noop)
            .EndChildElements();
        return new DialogBackgroundCase($"firepit pot={haveCookingContainer} @{RuntimeEnv.GUIScale}", composer, bg, true, 5.0);
    }

    /// <summary>
    /// Tool mode menu (GuiDialogToolMode.ComposeDialog). <paramref name="nameWidths"/>: the mode names' text widths in device px
    /// (vanilla: <c>CairoFont.WhiteSmallishText().GetTextExtents(name).Width</c>); null = measured with the real CairoFont.
    /// </summary>
    public static DialogBackgroundCase ToolMode(FakeGame game, string[] names, double[]? nameWidths = null)
    {
        double slot = GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;
        double width = names.Length * slot;
        for (int i = 0; i < names.Length; i++)
        {
            double textWidth = nameWidths?[i] ?? CairoFont.WhiteSmallishText().GetTextExtents(names[i]).Width;
            width = Math.Max(width, textWidth / RuntimeEnv.GUIScale + 1.0);
        }
        const int lines = 1;
        ElementBounds gridBounds = ElementBounds.Fixed(0.0, 0.0, width, lines * slot);
        ElementBounds nameBounds = ElementBounds.Fixed(0.0, lines * (slot + 2.0) + 5.0, width, 25.0);
        ElementBounds bgBounds = ElementStdBounds.DialogBackground().WithFixedPadding(GuiStyle.ElementToDialogPadding / 2.0);

        GuiComposer composer = game.Api.Gui.CreateCompo("toolmodeselect", ElementStdBounds.AutosizedMainDialog);
        var bg = new GuiElementDialogBackground(game.Api, bgBounds, false, 5.0, 0.75f); // AddShadedDialogBG(withTitleBar: false)
        composer.AddStaticElement(bg);
        composer.BeginChildElements()
            .AddDynamicCustomDraw(gridBounds, Noop, "skillitemgrid-0")
            .AddDynamicCustomDraw(nameBounds, Noop, "name")
            .EndChildElements();
        return new DialogBackgroundCase($"toolmode w={width:0.###} @{RuntimeEnv.GUIScale}", composer, bg, false, 5.0);
    }

    /// <summary>A bare dialog background whose composer is exactly <paramref name="outerWidth"/> x <paramref name="outerHeight"/>
    /// device px (fractional allowed) at the current GUI scale.</summary>
    public static DialogBackgroundCase Sized(FakeGame game, double outerWidth, double outerHeight, bool withTitleBar)
    {
        double scale = RuntimeEnv.GUIScale;
        ElementBounds bgBounds = ElementBounds.Fixed(0, 0, outerWidth / scale, outerHeight / scale);
        ElementBounds dialogBounds = ElementBounds.Fixed(EnumDialogArea.CenterMiddle, 0, 0, outerWidth / scale, outerHeight / scale);
        GuiComposer composer = game.Api.Gui.CreateCompo("sized", dialogBounds);
        var bg = new GuiElementDialogBackground(game.Api, bgBounds, withTitleBar, 5.0, 0.75f);
        composer.AddStaticElement(bg);
        return new DialogBackgroundCase($"sized {outerWidth}x{outerHeight} @{scale}", composer, bg, withTitleBar, 5.0);
    }

    /// <summary>
    /// Runs the SHIPPED restyled dialog background draw (<c>LegacyDialogBackgroundPatch.ComposePrefix</c>) on
    /// <paramref name="surface"/>. Asserts it really handled the element (returned false, no restyle failure logged): otherwise
    /// vanilla would draw and the test would prove nothing.
    /// </summary>
    public static void RunShippedRestyle(ModSession session, DialogBackgroundCase c, ImageSurface surface)
    {
        MethodInfo prefix = CrashReproHost.ModType("BetterUIX.Vanilla.LegacyDialogBackgroundPatch")
            .GetMethod("ComposePrefix", BindingFlags.Static | BindingFlags.Public)!;
        using var ctx = new Context(surface);
        ctx.SetSourceRGBA(0, 0, 0, 0);
        ctx.Paint();
        ctx.Antialias = Antialias.Best;
        object? runOriginal = CrashReproHost.Invoke(prefix, null, new object?[] { c.Background, ctx, surface, c.WithTitleBar, c.StrokeWidth, true });
        Assert.True(session.Game.Ledger.Errors.Count == 0, "Restyle failure logged: " + string.Join(" || ", session.Game.Ledger.Errors));
        Assert.Equal(false, runOriginal);
    }

    /// <summary>The blur rectangle the shipped prefix passes to <c>BlurPartial(range, edge, x1, y1, x2, y2)</c> (mirror of
    /// LegacyStaticRestylePatch.cs ~126-152, for the failure message only; the tests run the real prefix).</summary>
    public static string DescribeShippedBlurRect(DialogBackgroundCase c, (int Width, int Height) surface)
    {
        ElementBounds b = c.Background.Bounds;
        b.CalcWorldBounds();
        double top = c.WithTitleBar ? GuiElement.scaled(GuiStyle.TitleBarHeight) : 0.0;
        double x = Math.Floor(b.bgDrawX + 0.5);
        double y = Math.Floor(b.bgDrawY + top + 0.5);
        double w = Math.Floor(b.bgDrawX + b.OuterWidth + 0.5) - x;
        return $"{c.Name}: surface {surface.Width}x{surface.Height}, bg OuterWidth {b.OuterWidth:0.###} OuterHeight {b.OuterHeight:0.###}, "
            + $"BlurPartial(x1={(int)x}, y1={(int)y}, x2={(int)w}, y2={(int)b.OuterHeight}) vs vanilla x2={(int)b.OuterWidth}";
    }

    public static string Join(params string[] lines) => string.Join(Environment.NewLine, lines.Where(l => l.Length > 0));
}
