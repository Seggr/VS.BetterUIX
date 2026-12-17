using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using BetterUIX.Controls.Core;
using BetterUIX.Search;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla.LuceneHandbook;

/// <summary>
/// One world's handbook search preview (DES-0018): the Lucene index and its writer thread (<see cref="UixHandbookIndexer"/>), the page
/// registry (<see cref="LuceneHandbookPages"/>), the main-thread ingestion (<see cref="LuceneHandbookIngest"/>), the dialog
/// (<see cref="UixLuceneHandbookDialog"/>, created on first open) and the wrapped <c>handbook://</c> / <c>handbooksearch://</c> link
/// protocols. Created by <see cref="LuceneHandbookFeature"/> in BetterUIX's LevelFinalize handler, which runs before vanilla's: it
/// subscribes to <see cref="ModSystemSurvivalHandbook.OnInitCustomPages"/> (raised by vanilla's handbook build moments later and on
/// every rebuild), and finishes its setup in a main-thread task once vanilla's dialog and link protocols exist. Main thread only,
/// except the indexer's own worker.
/// </summary>
internal sealed class LuceneHandbookSession : IDisposable
{
    private const string HandbookProtocol = "handbook";
    private const string SearchProtocol = "handbooksearch";

    private readonly ICoreClientAPI capi;
    private readonly ILogger logger;
    private readonly ModSystemSurvivalHandbook? handbookSystem;
    private Action<LinkTextComponent>? previousHandbookLink;
    private Action<LinkTextComponent>? previousSearchLink;
    private Action<LinkTextComponent>? ownHandbookLink;
    private Action<LinkTextComponent>? ownSearchLink;
    private bool rendererRegistered;
    private bool linkFailureLogged;
    private bool disposed;

    public LuceneHandbookSession(ICoreClientAPI capi, ILogger logger)
    {
        this.capi = capi;
        this.logger = logger;
        Indexer = new UixHandbookIndexer();
        Pages = new LuceneHandbookPages(capi, logger);
        Ingest = new LuceneHandbookIngest(capi, logger, Indexer, Pages);

        handbookSystem = capi.ModLoader.GetModSystem<ModSystemSurvivalHandbook>();
        if (handbookSystem is null)
        {
            logger.Warning("[BetterUIX] handbook search: the survival handbook mod system is not loaded; the search preview has no pages.");
        }
        else
        {
            handbookSystem.OnInitCustomPages += OnInitCustomPages;
        }
        // After vanilla's LevelFinalize handler (dialog built, handbookallstacks cached) and its link protocols (StartClientSide).
        capi.Event.EnqueueMainThreadTask(AfterGameFinalize, "betteruix-handbook2-start");
    }

    public UixHandbookIndexer Indexer { get; }

    public LuceneHandbookPages Pages { get; }

    public LuceneHandbookIngest Ingest { get; }

    public ICoreClientAPI Api => capi;

    public ILogger Logger => logger;

    /// <summary>The dialog, once opened the first time.</summary>
    public UixLuceneHandbookDialog? Dialog { get; private set; }

    private void OnInitCustomPages(List<GuiHandbookPage> pages)
    {
        if (disposed)
        {
            return;
        }
        try
        {
            Ingest.OnBuild(pages);
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] handbook search: reading the handbook's custom pages failed: {0}", ex);
        }
    }

    private void AfterGameFinalize()
    {
        if (disposed)
        {
            return;
        }
        try
        {
            Ingest.GameDialog = LuceneHandbookVanilla.Dialog(capi);
            if (Ingest.GameDialog is null)
            {
                logger.Warning("[BetterUIX] handbook search: the game's handbook dialog was not found; only page names will be searchable.");
            }
            capi.Event.RegisterRenderer(Ingest, EnumRenderStage.Before, LuceneHandbookIngest.RendererName);
            rendererRegistered = true;
            WrapLinkProtocols();
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] handbook search: starting the ingestion failed: {0}", ex);
        }
    }

    // ---------- opening ----------

    /// <summary>The dialog (created now if needed).</summary>
    public UixLuceneHandbookDialog EnsureDialog() => Dialog ??= new UixLuceneHandbookDialog(capi, this);

    /// <summary>
    /// The hotkey (vanilla <c>OnSurvivalHandbookHotkey</c>): closes the open dialog, else opens it and, when an inventory slot with a
    /// stack is hovered (or, with Shift held, a block is targeted), opens that stack's page (falling back to the plain collectible's).
    /// </summary>
    public bool OnHotkey(KeyCombination? key)
    {
        UixLuceneHandbookDialog dialog = EnsureDialog();
        if (dialog.IsOpened())
        {
            dialog.TryClose();
            return true;
        }
        if (!dialog.TryOpen())
        {
            return true;
        }
        dialog.ignoreNextKeyPress = true;
        IClientWorldAccessor? world = UixSafeApi.World(capi);
        IPlayer? player = world?.Player;
        ItemStack? stack = player?.InventoryManager?.CurrentHoveredSlot?.Itemstack;
        if (key is { Shift: true } && world is not null && player?.CurrentBlockSelection?.Position is BlockPos pos)
        {
            stack = world.BlockAccessor.GetBlock(pos).OnPickBlock(world, pos);
        }
        if (stack?.Collectible is not null)
        {
            string code = LuceneHandbookVanilla.PageCodeToOpen(capi, stack);
            if (!dialog.OpenDetailPageFor(code))
            {
                dialog.OpenDetailPageFor(LuceneHandbookVanilla.PageCodeForStack(new ItemStack(stack.Collectible, 1)));
            }
        }
        return true;
    }

    /// <summary>The chat command: toggles, or (with text) opens and searches.</summary>
    public void OnCommand(string? text)
    {
        UixLuceneHandbookDialog dialog = EnsureDialog();
        if (string.IsNullOrEmpty(text))
        {
            if (dialog.IsOpened())
            {
                dialog.TryClose();
            }
            else
            {
                dialog.TryOpen();
            }
            return;
        }
        if (!dialog.IsOpened())
        {
            dialog.TryOpen();
        }
        dialog.Search(text);
    }

    // ---------- link protocols ----------

    /// <summary>
    /// Routes <c>handbook://</c> and <c>handbooksearch://</c> links to this dialog while it is open; otherwise to the handler
    /// registered before (vanilla's, or another mod's wrapper). <c>RegisterLinkProtocol</c> is a dictionary set, so wrapping it is
    /// replacing the entry and chaining the previous delegate.
    /// </summary>
    private void WrapLinkProtocols()
    {
        Dictionary<string, Action<LinkTextComponent>> protocols = capi.LinkProtocols;
        protocols.TryGetValue(HandbookProtocol, out previousHandbookLink);
        protocols.TryGetValue(SearchProtocol, out previousSearchLink);
        ownHandbookLink = OnHandbookLink;
        ownSearchLink = OnSearchLink;
        protocols[HandbookProtocol] = ownHandbookLink;
        protocols[SearchProtocol] = ownSearchLink;
    }

    private void RestoreLinkProtocols()
    {
        Dictionary<string, Action<LinkTextComponent>>? protocols;
        try
        {
            protocols = capi.LinkProtocols;
        }
        catch (Exception)
        {
            return;
        }
        if (protocols is null)
        {
            return;
        }
        Restore(protocols, HandbookProtocol, ownHandbookLink, previousHandbookLink);
        Restore(protocols, SearchProtocol, ownSearchLink, previousSearchLink);
        ownHandbookLink = ownSearchLink = null;
    }

    private static void Restore(Dictionary<string, Action<LinkTextComponent>> protocols, string name, Action<LinkTextComponent>? own,
        Action<LinkTextComponent>? previous)
    {
        // Only while the entry is still ours: a mod that wrapped it after us keeps its wrapper (which chains to ours, now inert).
        if (own is null || !protocols.TryGetValue(name, out Action<LinkTextComponent>? current) || !ReferenceEquals(current, own))
        {
            return;
        }
        if (previous is null)
        {
            protocols.Remove(name);
        }
        else
        {
            protocols[name] = previous;
        }
    }

    private void OnHandbookLink(LinkTextComponent comp)
    {
        if (!SafeRoutesLinks(out UixLuceneHandbookDialog? dialog))
        {
            // The previous handler (vanilla's / another mod's) runs as it would without us: its own exceptions stay its own.
            previousHandbookLink?.Invoke(comp);
            return;
        }
        try
        {
            string href = comp.Href ?? "";
            string code = (href.Length > "handbook://".Length ? href.Substring("handbook://".Length) : "").Replace("\\", "");
            if (code.StartsWith("tab-", StringComparison.Ordinal))
            {
                dialog.SelectTabFromLink(code.Substring(4));
            }
            else
            {
                dialog.OpenDetailPageFor(code);
            }
        }
        catch (Exception ex)
        {
            LogLinkFailure(ex);
        }
    }

    private void OnSearchLink(LinkTextComponent comp)
    {
        if (!SafeRoutesLinks(out UixLuceneHandbookDialog? dialog))
        {
            previousSearchLink?.Invoke(comp);
            return;
        }
        try
        {
            string href = comp.Href ?? "";
            dialog.Search(href.Length > "handbooksearch://".Length ? href.Substring("handbooksearch://".Length) : "");
        }
        catch (Exception ex)
        {
            LogLinkFailure(ex);
        }
    }

    /// <summary>
    /// Links go to this dialog while it is open, unless the game's own handbook is open too and this one does not have the focus
    /// (a link clicked in the game's handbook stays there).
    /// </summary>
    private bool RoutesLinks([NotNullWhen(true)] out UixLuceneHandbookDialog? dialog)
    {
        dialog = Dialog;
        if (disposed || dialog is null || !dialog.IsOpened())
        {
            return false;
        }
        GuiDialogHandbook? game = Ingest.GameDialog;
        return game is null || !game.IsOpened() || dialog.Focused;
    }

    private bool SafeRoutesLinks([NotNullWhen(true)] out UixLuceneHandbookDialog? dialog)
    {
        try
        {
            return RoutesLinks(out dialog);
        }
        catch (Exception ex)
        {
            LogLinkFailure(ex);
            dialog = null;
            return false;
        }
    }

    private void LogLinkFailure(Exception ex)
    {
        if (!linkFailureLogged)
        {
            linkFailureLogged = true;
            logger.Error("[BetterUIX] handbook search: following a handbook link failed: {0}", ex);
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        try
        {
            if (handbookSystem is not null)
            {
                handbookSystem.OnInitCustomPages -= OnInitCustomPages;
            }
            RestoreLinkProtocols();
            if (rendererRegistered)
            {
                rendererRegistered = false;
                capi.Event.UnregisterRenderer(Ingest, EnumRenderStage.Before);
            }
        }
        catch (Exception ex)
        {
            logger.VerboseDebug("[BetterUIX] handbook search: session cleanup: {0}", ex.Message);
        }
        try
        {
            if (Dialog is { } dialog)
            {
                if (dialog.IsOpened())
                {
                    dialog.TryClose();
                }
                dialog.Dispose();
                Dialog = null;
            }
        }
        catch (Exception ex)
        {
            logger.VerboseDebug("[BetterUIX] handbook search: dialog cleanup: {0}", ex.Message);
        }
        Pages.Dispose();
        Indexer.Dispose();
    }
}
