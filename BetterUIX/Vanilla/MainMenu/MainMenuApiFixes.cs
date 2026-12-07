using System;
using System.Reflection;
using BetterUIX.Controls.Core;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client;
using Vintagestory.Client.Gui;
using Vintagestory.Client.NoObf;

namespace BetterUIX.Vanilla.MainMenu;

/// <summary>
/// Makes the parts of vanilla's main-menu API that BetterUIX's controls touch behave like the in-game API (crash fix round 2). Applied
/// from <see cref="MainMenuUixRuntime.Ensure"/> (every menu frame, main-menu gate open, no world running) and from the credits renderer;
/// undone by <see cref="Reset"/> (main-menu patches removed). Never throws.
/// <list type="bullet">
/// <item><b>Mouse buttons.</b> <c>MainMenuInputAPI.MouseButton</c> throws <see cref="NotImplementedException"/>. A mouse-button source for
/// that type is registered with <see cref="UixSafeApi"/>: the screen manager's own table (<c>ScreenManager.MouseButtonState</c>, written by
/// <c>ScreenManager.OnMouseDown / OnMouseUp</c> for every platform mouse event). Controls read buttons only through <see cref="UixSafeApi"/>.</item>
/// <item><b>Tinted textures.</b> <c>MainMenuRenderAPI.Render2DTexture(..., Vec4f color)</c> (also reached by every
/// <c>Render2DTexturePremultipliedAlpha</c> / <c>RenderTexture</c> overload with a colour) sets the gui shader's <c>applyColor = 1</c> when
/// a colour is given, which multiplies the colour by the vertex colour of its quad mesh; that mesh
/// (<c>QuadMeshUtilExt.GetQuadModelData</c>) has no RGBA, so the vertex colour is GL's default (0, 0, 0, 1) and every tinted texture is
/// drawn BLACK with the right alpha (in game <c>ClientMain.Render2DTexture</c> sets <c>applyColor = 0</c>, so the colour is used as is).
/// That is why BetterUIX text and icons (drawn with an opacity / fade tint) had the wrong colours on the main menu and the credits were
/// black. The fix puts the same quad WITH an opaque white RGBA into the menu render API's private <c>quadModel</c> (vanilla creates it
/// lazily and never replaces it): colour x white = colour, exactly the in-game result; untinted draws (<c>applyColor = 0</c>) and
/// <c>Draw2DShadedEdges</c> do not read the vertex colour and are unchanged.</item>
/// </list>
/// </summary>
internal static class MainMenuApiFixes
{
    private static readonly AccessTools.FieldRef<MainMenuRenderAPI, MeshRef>? QuadField = TryQuadField();

    private static bool sourceRegistered;
    private static bool quadFailed;
    private static MainMenuRenderAPI? fixedRender;
    private static MeshRef? whiteQuad;

    /// <summary>Applies both fixes to <paramref name="api"/> when it is the menu API (cheap when already applied).</summary>
    public static void Ensure(ICoreClientAPI? api)
    {
        if (api is not MainMenuAPI menu)
        {
            return;
        }
        if (!sourceRegistered)
        {
            UixSafeApi.RegisterMouseButtonSource(typeof(MainMenuInputAPI), IsMouseButtonDown);
            sourceRegistered = true;
        }
        EnsureWhiteQuad(menu);
    }

    /// <summary>The main-menu patches were removed: unregister the source and hand the quad back to vanilla (re-created lazily).</summary>
    public static void Reset()
    {
        if (sourceRegistered)
        {
            UixSafeApi.UnregisterMouseButtonSource(typeof(MainMenuInputAPI));
            sourceRegistered = false;
        }
        MainMenuRenderAPI? render = fixedRender;
        MeshRef? quad = whiteQuad;
        fixedRender = null;
        whiteQuad = null;
        quadFailed = false;
        if (render is null || quad is null || QuadField is null)
        {
            return;
        }
        try
        {
            if (ReferenceEquals(QuadField(render), quad))
            {
                QuadField(render) = null!;
            }
            quad.Dispose();
        }
        catch (Exception ex)
        {
            MainMenuHost.Logger.Warning("[BetterUIX] Main menu: restoring vanilla's menu quad failed: {0}", ex.Message);
        }
    }

    /// <summary>The menu's mouse-button state, as the screen manager recorded it from the platform's mouse events.</summary>
    internal static bool IsMouseButtonDown(EnumMouseButton button)
    {
        bool[]? state = ScreenManager.MouseButtonState;
        int index = (int)button;
        return state is not null && index >= 0 && index < state.Length && state[index];
    }

    private static void EnsureWhiteQuad(MainMenuAPI menu)
    {
        if (quadFailed)
        {
            return;
        }
        try
        {
            if (QuadField is null || menu.Render is not MainMenuRenderAPI render)
            {
                throw new MissingFieldException(nameof(MainMenuRenderAPI), "quadModel");
            }
            MeshRef? current = QuadField(render);
            if (whiteQuad is not null && ReferenceEquals(current, whiteQuad))
            {
                return;
            }
            MeshData data = QuadMeshUtilExt.GetQuadModelData();
            byte[] rgba = new byte[data.VerticesCount * 4];
            Array.Fill(rgba, (byte)255);
            data.Rgba = rgba;
            MeshRef quad = render.UploadMesh(data);
            QuadField(render) = quad;
            if (current is not null && !ReferenceEquals(current, whiteQuad))
            {
                current.Dispose();
            }
            // An earlier quad of ours is no longer in the field (vanilla never replaces it; defensive): free it.
            whiteQuad?.Dispose();
            whiteQuad = quad;
            fixedRender = render;
        }
        catch (Exception ex)
        {
            quadFailed = true;
            MainMenuHost.Logger.Warning(
                "[BetterUIX] Main menu: could not fix vanilla's tinted-texture quad; tinted BetterUIX text may draw dark on the menu: {0}", ex.Message);
        }
    }

    private static AccessTools.FieldRef<MainMenuRenderAPI, MeshRef>? TryQuadField()
    {
        try
        {
            FieldInfo? field = AccessTools.Field(typeof(MainMenuRenderAPI), "quadModel");
            return field?.FieldType == typeof(MeshRef) ? AccessTools.FieldRefAccess<MainMenuRenderAPI, MeshRef>(field) : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
