using System;
using System.Threading;
using BetterUIX.Controls.Rendering;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// A list row for an item / block page the game has not loaded yet (the handbook search preview lists stacks from their names
/// while vanilla is still building its pages). Draws exactly like vanilla's <c>GuiHandbookItemStackPage.RenderListEntryTo</c> (item
/// icon in a 25 px scissor, name texture beside it; same dummy slot with an unspoilable one-slot <see cref="CreativeInventoryTab"/>)
/// without vanilla's page constructor, which builds the whole description (several ms per stack). The name texture is made on first
/// draw and dropped by <see cref="Dispose"/> (theme change).
/// <para>
/// Look: no own style class on purpose. The row must look exactly like the game's item page rows it sits between (and is replaced by
/// once the game loaded its pages); the converted handbook draws those with the page's own code, i.e. vanilla's
/// <see cref="CairoFont.WhiteSmallText"/>, whose font and colour come from GuiStyle, which the theme drives (tier A,
/// <c>UixGuiStyleBridge</c>). <see cref="RowFont"/> is that one source. Row hover / highlight is <c>UixFlatList</c>'s
/// (<c>UixFlatListStyles</c>).
/// </para>
/// A draw failure is logged once (per process) and the row draws nothing from then on. Main thread only.
/// </summary>
internal sealed class LuceneStackListItem : IFlatListItem
{
    private static int failureLogged;

    private readonly ILogger logger;
    private readonly DummySlot slot;
    private LoadedTexture? texture;
    private ElementBounds? scissor;
    private bool broken;

    public LuceneStackListItem(ItemStack stack, ILogger logger)
    {
        Stack = stack;
        this.logger = logger;
        // Vanilla's item page: new DummySlot(stack, new CreativeInventoryTab(1, "not-used", null)) (no spoiling in the handbook).
        slot = new DummySlot(stack, new CreativeInventoryTab(1, "not-used", null));
    }

    public ItemStack Stack { get; }

    public bool Visible => true;

    /// <summary>The name font of vanilla's handbook item rows (GuiStyle-driven, themed by the GuiStyle bridge).</summary>
    public static CairoFont RowFont() => CairoFont.WhiteSmallText();

    public void RenderListEntryTo(ICoreClientAPI capi, float dt, double x, double y, double cellWidth, double cellHeight)
    {
        if (broken)
        {
            return;
        }
        try
        {
            Render(capi, x, y);
        }
        catch (Exception ex)
        {
            broken = true;
            if (Interlocked.Exchange(ref failureLogged, 1) == 0)
            {
                logger.Error("[BetterUIX] handbook search: drawing the list row of {0} failed; the row stays empty: {1}",
                    Stack.Collectible?.Code, ex);
            }
        }
    }

    private void Render(ICoreClientAPI capi, double x, double y)
    {
        float size = (float)GuiElement.scaled(25.0);
        float pad = (float)GuiElement.scaled(10.0);
        if (texture is null || scissor is null)
        {
            texture?.Dispose();
            texture = new TextTextureUtil(capi).GenTextTexture(Stack.GetName(), RowFont(), null);
            scissor = ElementBounds.FixedSize(50.0, 50.0);
            scissor.ParentBounds = capi.Gui.WindowBounds;
        }
        float scale = UixPixel.SafeScale(RuntimeEnv.GUIScale);
        scissor.fixedX = (pad + x - size / 2f) / scale;
        scissor.fixedY = (y - size / 2f) / scale;
        scissor.CalcWorldBounds();
        if (scissor.InnerWidth <= 0.0 || scissor.InnerHeight <= 0.0)
        {
            return;
        }
        capi.Render.PushScissor(scissor, true);
        try
        {
            capi.Render.RenderItemstackToGui(slot, x + pad + size / 2f, y + size / 2f, 100.0, size, -1, true, false, false);
        }
        finally
        {
            capi.Render.PopScissor();
        }
        capi.Render.Render2DTexturePremultipliedAlpha(texture.TextureId, x + size + GuiElement.scaled(25.0),
            y + size / 4f - GuiElement.scaled(3.0), texture.Width, texture.Height, 50f, null);
    }

    public void Dispose()
    {
        texture?.Dispose();
        texture = null;
    }
}
