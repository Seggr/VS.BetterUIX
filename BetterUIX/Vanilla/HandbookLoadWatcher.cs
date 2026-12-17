using System;
using BetterUIX.Controls.Vanilla;
using Vintagestory.API.Client;
using Vintagestory.GameContent;

namespace BetterUIX.Vanilla;

/// <summary>
/// Refreshes an open converted handbook when its pages finish loading (<see cref="UixHandbookLoadWatch"/>). Vanilla loads the
/// pages on a worker thread (<c>loadEntries</c> -> <c>LoadPages_Async</c>, which clears <c>loadingPagesAsync</c> at its end),
/// shows nothing while loading and never re-filters when the load completes: a handbook opened during the load stays empty
/// ("0 results") until it is reopened. With mods that add many recipe pages the load can take minutes.
/// Driven by an <see cref="IRenderer"/> (render stage Before; it runs while the game is paused, which the handbook does in single
/// player, unlike tick listeners) that is registered only while a converted handbook is open AND loading (<see cref="Watch"/>,
/// called from the overview compose on open), polls the flag with an allocation-free field read each frame, and unregisters
/// itself (through a main-thread task: never while the render loop iterates the renderer list) once the dialog closed or the
/// load finished; on finish the refresh runs in that main-thread task, outside the render loop. <see cref="Reset"/> on host disposal.
/// </summary>
internal sealed class HandbookLoadWatcher : IRenderer
{
    public const string RendererName = "betteruix-handbook-loadwatch";

    private readonly UixHandbookLoadWatch watch = new();
    private readonly Action<GuiDialogHandbook> onLoaded;
    private ICoreClientAPI? capi;
    private GuiDialogHandbook? dialog;
    private bool registered;
    private bool stopQueued;
    private long startedMs;

    /// <param name="onLoaded">Runs on the main thread when the watched, still open handbook's pages finished loading.</param>
    public HandbookLoadWatcher(Action<GuiDialogHandbook> onLoaded) => this.onLoaded = onLoaded;

    public double RenderOrder => 0;

    public int RenderRange => 0;

    /// <summary>Milliseconds since the current watch started (diagnostics).</summary>
    public long ElapsedMs => capi is null ? 0 : capi.ElapsedMilliseconds - startedMs;

    /// <summary>
    /// Starts (or keeps) watching <paramref name="handbook"/>, which is open and was seen loading. One handbook at a time (a newer
    /// call replaces the watched one). Main thread.
    /// </summary>
    public void Watch(ICoreClientAPI api, GuiDialogHandbook handbook)
    {
        capi = api;
        if (!ReferenceEquals(dialog, handbook))
        {
            watch.Reset();
            dialog = handbook;
            startedMs = api.ElapsedMilliseconds;
        }
        watch.Observe(true);
        if (!registered)
        {
            api.Event.RegisterRenderer(this, EnumRenderStage.Before, RendererName);
            registered = true;
        }
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        GuiDialogHandbook? watched = dialog;
        if (watched is null || stopQueued)
        {
            return;
        }
        if (!watched.IsOpened())
        {
            Stop(null);
            return;
        }
        if (watch.Observe(UixHandbookDialog.IsLoading(watched)) == UixHandbookLoadStep.Refresh)
        {
            Stop(watched);
        }
    }

    private void Stop(GuiDialogHandbook? loaded)
    {
        dialog = null;
        watch.Reset();
        stopQueued = true;
        ICoreClientAPI? api = capi;
        if (api is null)
        {
            stopQueued = false;
            return;
        }
        long elapsed = ElapsedMs;
        api.Event.EnqueueMainThreadTask(() => Finish(api, loaded, elapsed), RendererName);
    }

    private void Finish(ICoreClientAPI api, GuiDialogHandbook? loaded, long elapsedMs)
    {
        stopQueued = false;
        if (dialog is null && registered)
        {
            Unregister(api);
        }
        if (loaded is not null && loaded.IsOpened())
        {
            api.Logger.VerboseDebug("[BetterUIX] handbook dialog: pages finished loading {0} ms after the open handbook started waiting; refreshing the list.",
                elapsedMs);
            onLoaded(loaded);
        }
    }

    private void Unregister(ICoreClientAPI api)
    {
        registered = false;
        try
        {
            api.Event.UnregisterRenderer(this, EnumRenderStage.Before);
        }
        catch (Exception)
        {
            // The session's event bus may already be gone.
        }
    }

    /// <summary>Stops watching and unregisters the renderer (host disposal).</summary>
    public void Reset()
    {
        if (registered && capi is not null)
        {
            Unregister(capi);
        }
        registered = false;
        dialog = null;
        stopQueued = false;
        watch.Reset();
        capi = null;
    }

    public void Dispose()
    {
    }
}
