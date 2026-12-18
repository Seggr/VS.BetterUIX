using System;
using System.Threading;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.EvenBetterHandbook;

/// <summary>
/// One row of the EvenBetterHandbook skin's list: an EvenBetterHandbook page (<see cref="GuiHandbookPage"/>, which draws its own row
/// exactly like the game's handbook) behind a guard. EvenBetterHandbook owns the page, so <see cref="Dispose"/> does nothing (the flat
/// list or a composer disposing its items must never dispose a page EvenBetterHandbook still lists); <see cref="ResetTexture"/> drops the
/// page's row texture on a theme change (every vanilla page type and EvenBetterHandbook's stand-in rows rebuild it lazily on the next
/// draw). A page whose row drawing throws (a mod's page type) is logged once per process and draws nothing from then on, instead of
/// taking the window down.
/// <para>
/// Look: no own style class on purpose. The rows are the game's handbook rows (vanilla <c>CairoFont.WhiteSmallText</c> from GuiStyle,
/// which the theme drives through the GuiStyle bridge, tier A); row hover / highlight is <c>UixFlatList</c>'s (<c>UixFlatListStyles</c>).
/// </para>
/// Main thread only.
/// </summary>
internal sealed class EbhHandbookListItem : IFlatListItem
{
    private static int failureLogged;

    private readonly ILogger logger;
    private bool broken;

    public EbhHandbookListItem(GuiHandbookPage page, ILogger logger)
    {
        Page = page;
        this.logger = logger;
    }

    /// <summary>The EvenBetterHandbook page this row draws.</summary>
    public GuiHandbookPage Page { get; }

    public bool Visible => Page.Visible;

    public void RenderListEntryTo(ICoreClientAPI capi, float dt, double x, double y, double cellWidth, double cellHeight)
    {
        if (broken)
        {
            return;
        }
        try
        {
            Page.RenderListEntryTo(capi, dt, x, y, cellWidth, cellHeight);
        }
        catch (Exception ex)
        {
            broken = true;
            if (Interlocked.Exchange(ref failureLogged, 1) == 0)
            {
                string code;
                try
                {
                    code = Page.PageCode;
                }
                catch (Exception)
                {
                    code = "?";
                }
                logger.Error("[BetterUIX] EvenBetterHandbook skin: drawing the list row of the page {0} ({1}) failed; the row stays empty: {2}",
                    code, Page.GetType().FullName, ex);
            }
        }
    }

    /// <summary>Drops the page's row texture (theme change: fonts and colours are baked into it). Contained.</summary>
    public void ResetTexture()
    {
        try
        {
            Page.Dispose();
        }
        catch (Exception ex)
        {
            logger.VerboseDebug("[BetterUIX] EvenBetterHandbook skin: resetting a row texture failed: {0}", ex.Message);
        }
    }

    /// <summary>Nothing: EvenBetterHandbook owns and disposes its pages.</summary>
    public void Dispose()
    {
    }
}
