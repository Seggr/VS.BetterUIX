using System;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Theme;
using Vintagestory.API.Client;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Process-wide BetterUIX services for the current client session: the active theme and the shared
/// SDF shape renderer. Started by the host mod in StartClientSide and disposed with it; elements
/// look it up through <see cref="Current"/> (much like vanilla elements read the static GuiStyle).
/// </summary>
public sealed class UixRuntime : IDisposable
{
    private bool disposed;

    private UixRuntime(ICoreClientAPI api, UixTheme theme, SdfShapeRenderer shapes)
    {
        Api = api;
        Theme = theme;
        Shapes = shapes;
    }

    /// <summary>The running instance, or null outside a client session.</summary>
    public static UixRuntime? Current { get; private set; }

    public ICoreClientAPI Api { get; }

    public UixTheme Theme { get; private set; }

    public SdfShapeRenderer Shapes { get; }

    /// <summary>Raised after <see cref="SetTheme"/>. Elements pick the new theme up on their next frame.</summary>
    public event Action<UixTheme>? ThemeChanged;

    /// <summary>
    /// Creates the runtime (compiling the SDF shader from <paramref name="assetDomain"/>) and makes it
    /// <see cref="Current"/>. Any previous instance is disposed first. Must run on the main thread.
    /// </summary>
    public static UixRuntime Start(ICoreClientAPI api, UixTheme theme, string assetDomain)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(theme);
        Current?.Dispose();
        var runtime = new UixRuntime(api, theme, new SdfShapeRenderer(api, assetDomain));
        Current = runtime;
        return runtime;
    }

    public void SetTheme(UixTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        Theme = theme;
        ThemeChanged?.Invoke(theme);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        Shapes.Dispose();
        ThemeChanged = null;
        if (ReferenceEquals(Current, this))
        {
            Current = null;
        }
    }
}
