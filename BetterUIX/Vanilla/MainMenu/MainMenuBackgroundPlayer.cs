using System;
using System.Threading;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Cairo;
using SkiaSharp;
using Vintagestory.API.Client;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Plays one animated image (GIF / animated WebP, or any still image SkiaSharp decodes) into one GL texture for the main menu
/// background (<see cref="MainMenuBackgroundFeature"/>). Frames are STREAMED, never pre-decoded: the game's SkiaSharp
/// (<c>Lib/SkiaSharp.dll</c>) decodes them in order, on a background worker thread with its own <see cref="SKCodec"/>, into ONE
/// Cairo image surface (straight-alpha BGRA, the layout of vanilla's background bitmap). The surface keeps the last frame, which
/// GIF / WebP frames build on (<see cref="UixMainMenuBackground.PriorFrameFor"/>). The render thread uploads it in place
/// (<c>IGuiAPI.LoadOrUpdateCairoTexture</c>: the same size updates the texture with <c>TexSubImage2D</c>, linear filtering, no
/// mipmaps that would go stale) and only then lets the worker decode the next frame, so the two never touch the buffer at once and
/// no frame is copied. <see cref="UixFrameTimeline"/> decides when the next frame is due; when decoding is slower than the file's
/// timing the animation slows down instead of skipping (frames depend on each other).
/// <para>
/// Lifetime: created on the render thread (the first frame is decoded there, so the menu never flashes vanilla's image), disposed on
/// the render thread. <see cref="Freeze"/> stops the worker and frees the codec and the decode buffer but keeps the texture (the
/// last frame stays on screen): a world session starts, a finite animation ended, or a still image was uploaded. Nothing is allocated
/// per rendered frame.
/// </para>
/// </summary>
internal sealed class MainMenuBackgroundPlayer : IDisposable
{
    /// <summary>How long <see cref="Dispose"/> / <see cref="Freeze"/> wait for the worker to finish the frame it is decoding.</summary>
    private const int WorkerJoinTimeoutMs = 2000;

    private readonly ICoreClientAPI api;
    private readonly string path;
    private readonly UixFrameTimeline timeline;
    private readonly SKCodecFrameInfo[] frames;
    private readonly SKImageInfo info;
    private readonly int rowBytes;

    private SKCodec? codec;
    private ImageSurface? buffer;
    private IntPtr bufferPtr;
    private LoadedTexture texture;

    private Thread? worker;
    private AutoResetEvent? wake;
    private volatile bool stopping;

    /// <summary>The frame the worker published in the buffer (-1: none ready). Written by the worker, cleared by the render thread.</summary>
    private int readyFrame = -1;

    /// <summary>Worker failure message (null while healthy).</summary>
    private volatile string? workerError;

    /// <summary>The frame the buffer holds (decode thread state: the render thread before the worker starts, the worker after).</summary>
    private int bufferFrame = -1;

    private int displayedFrame;
    private long startMs = -1;
    private bool frozen;
    private bool disposed;

    private MainMenuBackgroundPlayer(ICoreClientAPI api, string path, SKCodec codec, SKCodecFrameInfo[] frames, UixFrameTimeline timeline,
        SKImageInfo info, ImageSurface buffer)
    {
        this.api = api;
        this.path = path;
        this.codec = codec;
        this.frames = frames;
        this.timeline = timeline;
        this.info = info;
        this.buffer = buffer;
        bufferPtr = buffer.DataPtr;
        rowBytes = buffer.Stride;
        texture = new LoadedTexture(api, 0, info.Width, info.Height);
    }

    /// <summary>The animation's width in pixels.</summary>
    public int Width => info.Width;

    /// <summary>The animation's height in pixels.</summary>
    public int Height => info.Height;

    /// <summary>The file being played.</summary>
    public string FilePath => path;

    /// <summary>The texture holding the current frame (its <see cref="LoadedTexture.Width"/> / Height are the animation's size).</summary>
    public LoadedTexture Texture => texture;

    /// <summary>True when the animation no longer changes (frozen, finished or a still image).</summary>
    public bool IsFrozen => frozen;

    /// <summary>
    /// Opens <paramref name="filePath"/>, decodes its first frame and uploads it; with more than one frame, starts the decode worker.
    /// Render thread only. Returns null with <paramref name="problem"/> set when the file cannot be played (nothing is left open).
    /// </summary>
    public static MainMenuBackgroundPlayer? TryOpen(ICoreClientAPI api, string filePath, out string? problem)
    {
        problem = null;
        SKCodec? codec = null;
        ImageSurface? surface = null;
        MainMenuBackgroundPlayer? player = null;
        try
        {
            codec = SKCodec.Create(filePath, out SKCodecResult created);
            if (codec is null)
            {
                problem = $"the file could not be opened as an image ({created})";
                return null;
            }
            SKImageInfo source = codec.Info;
            if (!UixMainMenuBackground.WithinPixelBudget(source.Width, source.Height))
            {
                problem = $"the image is {source.Width} x {source.Height}; at most {UixMainMenuBackground.MaxPixels} pixels are played";
                codec.Dispose();
                return null;
            }
            int count = Math.Max(1, codec.FrameCount);
            SKCodecFrameInfo[] frames = codec.FrameCount > 0 ? codec.FrameInfo : Array.Empty<SKCodecFrameInfo>();
            var delays = new int[count];
            for (int i = 0; i < count; i++)
            {
                delays[i] = i < frames.Length ? frames[i].Duration : 0;
            }
            var timeline = new UixFrameTimeline(delays, codec.RepetitionCount);
            // Straight alpha, BGRA bytes: the layout of vanilla's own background bitmap, drawn the same way (Render2DTexture).
            var info = new SKImageInfo(source.Width, source.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            surface = new ImageSurface(Format.Argb32, source.Width, source.Height);
            if (surface.DataPtr == IntPtr.Zero || surface.Stride < source.Width * 4)
            {
                problem = "no decode buffer could be allocated";
                surface.Dispose();
                codec.Dispose();
                return null;
            }
            player = new MainMenuBackgroundPlayer(api, filePath, codec, frames, timeline, info, surface);
            codec = null;
            surface = null;
            player.DecodeFrame(0);
            player.Upload();
            player.displayedFrame = 0;
            if (timeline.FrameCount > 1)
            {
                player.StartWorker();
            }
            else
            {
                player.Freeze();
            }
            return player;
        }
        catch (Exception ex)
        {
            problem = ex.Message;
            player?.Dispose();
            surface?.Dispose();
            codec?.Dispose();
            return null;
        }
    }

    /// <summary>
    /// Advances the animation to <paramref name="nowMs"/> (the game's elapsed ms): when the timeline wants another frame and the worker
    /// has the next one ready, uploads it and lets the worker decode the one after. Render thread, every frame, allocation-free.
    /// Returns false (with <paramref name="problem"/>) when the worker failed: the caller drops the player.
    /// </summary>
    public bool Update(long nowMs, out string? problem)
    {
        problem = null;
        if (disposed)
        {
            problem = "the player was disposed";
            return false;
        }
        if (frozen)
        {
            return true;
        }
        if (workerError is { } error)
        {
            problem = error;
            return false;
        }
        if (startMs < 0)
        {
            startMs = nowMs;
        }
        long elapsed = nowMs - startMs;
        int target = timeline.FrameAt(elapsed);
        if (target == displayedFrame)
        {
            return true;
        }
        int ready = Volatile.Read(ref readyFrame);
        if (ready < 0)
        {
            return true;
        }
        Upload();
        displayedFrame = ready;
        Volatile.Write(ref readyFrame, -1);
        if (displayedFrame == timeline.FrameCount - 1 && timeline.IsFinished(elapsed))
        {
            // A finite animation played its last frame: keep it, free the decoder.
            Freeze();
            return true;
        }
        wake!.Set();
        return true;
    }

    /// <summary>Stops decoding for good and frees the codec and the decode buffer; the texture (last frame shown) stays. Render thread.</summary>
    public void Freeze()
    {
        if (frozen)
        {
            return;
        }
        frozen = true;
        StopDecoder();
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        frozen = true;
        StopDecoder();
        texture.Dispose();
    }

    private void StartWorker()
    {
        wake = new AutoResetEvent(false);
        worker = new Thread(WorkerLoop)
        {
            IsBackground = true,
            Name = "BetterUIX menu background decoder",
            Priority = ThreadPriority.BelowNormal,
        };
        worker.Start();
    }

    /// <summary>Decodes the next frame, publishes it, waits for the render thread to upload it; repeats until stopped.</summary>
    private void WorkerLoop()
    {
        try
        {
            int next = timeline.NextFrame(bufferFrame);
            while (!stopping)
            {
                DecodeFrame(next);
                Volatile.Write(ref readyFrame, next);
                next = timeline.NextFrame(next);
                wake!.WaitOne();
            }
        }
        catch (Exception ex)
        {
            workerError = ex.Message;
        }
    }

    /// <summary>Decodes frame <paramref name="index"/> into the buffer, building on the frame it holds where the codec allows.</summary>
    private void DecodeFrame(int index)
    {
        SKCodec current = codec ?? throw new ObjectDisposedException(nameof(MainMenuBackgroundPlayer));
        int required = index < frames.Length ? frames[index].RequiredFrame : -1;
        bool restoresPrevious = bufferFrame >= 0 && bufferFrame < frames.Length
            && frames[bufferFrame].DisposalMethod == SKCodecAnimationDisposalMethod.RestorePrevious;
        int prior = UixMainMenuBackground.PriorFrameFor(index, required, bufferFrame, restoresPrevious);
        SKCodecResult result = current.GetPixels(info, bufferPtr, rowBytes, new SKCodecOptions(index, prior));
        // IncompleteInput: a truncated frame is still drawn (the rest stays as it was), like browsers do.
        if (result != SKCodecResult.Success && result != SKCodecResult.IncompleteInput)
        {
            bufferFrame = -1;
            throw new InvalidOperationException($"decoding frame {index} failed ({result})");
        }
        bufferFrame = index;
    }

    /// <summary>Uploads the buffer into the texture (in place after the first upload). Render thread; the worker is waiting.</summary>
    private void Upload()
    {
        api.Gui.LoadOrUpdateCairoTexture(buffer!, true, ref texture);
    }

    /// <summary>Stops the worker (waits for the frame in progress) and frees the codec and the buffer it writes into.</summary>
    private void StopDecoder()
    {
        stopping = true;
        bool joined = true;
        if (worker is not null)
        {
            wake?.Set();
            joined = worker.Join(WorkerJoinTimeoutMs);
            worker = null;
        }
        if (!joined)
        {
            // The worker is stuck in a decode: leave the codec and buffer to it (freeing them now could crash the process).
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu background: the decoder of {0} did not stop in time; its buffers are left to it.", path);
            codec = null;
            buffer = null;
            bufferPtr = IntPtr.Zero;
            return;
        }
        wake?.Dispose();
        wake = null;
        codec?.Dispose();
        codec = null;
        buffer?.Dispose();
        buffer = null;
        bufferPtr = IntPtr.Zero;
    }
}
