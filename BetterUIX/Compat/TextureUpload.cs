using System;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;

namespace BetterUIX.Compat;

/// <summary>
/// Uploads a drawn surface into a texture object that may already hold a picture. Use it for every texture that is drawn AGAIN while a
/// world is open (our picture over a mod's or the game's, a recomposed label): never call <c>LoadOrUpdateCairoTexture</c> on such a
/// texture directly.
/// <para>
/// Without Komet this is <c>IGuiAPI.LoadOrUpdateCairoTexture</c>: the same size is updated in place. With Komet loaded (workaround
/// <see cref="Workaround"/>, found in Komet 3.2.0) an in-place update would keep the old picture on screen, so the surface goes into a new
/// texture. That one is made while the old one still exists, else the driver may hand out the same id again. Id and size are then moved
/// into the existing object, so every reference to it stays valid, and the old id is deleted.
/// </para>
/// </summary>
internal static class TextureUpload
{
    private const string KometModId = "komet";

    /// <summary>Found in Komet 3.2.0 (Vulkan-only lean mode). The block info HUD has its own, for textures the game uploads.</summary>
    internal static readonly UixWorkaround Workaround = new(
        Id: "komet-redrawn-gui-texture",
        OffendingModId: KometModId,
        FoundInVersion: "3.2.0",
        TheirMistake: "Komet (Vulkan-only lean mode) skips the GL upload for same-size in-place texture updates (glTexSubImage2D), but its "
            + "LoadOrUpdateCairoTexture postfix then reads the old GL pixels back, so a GUI texture that is redrawn in place keeps showing its "
            + "previous picture",
        OurWorkaround: "a redrawn GUI texture was uploaded into a new texture and the old one deleted, instead of updating it in place");

    /// <summary>Main thread only. With Komet, an upload that throws leaves <paramref name="texture"/> as it was.</summary>
    public static void Upload(ICoreClientAPI api, ImageSurface surface, ref LoadedTexture texture)
    {
        texture ??= new LoadedTexture(api);
        if (texture.TextureId == 0 || !ModCompat.IsActive(KometModId))
        {
            api.Gui.LoadOrUpdateCairoTexture(surface, true, ref texture);
            return;
        }
        var fresh = new LoadedTexture(api);
        api.Gui.LoadOrUpdateCairoTexture(surface, true, ref fresh);
        int old = texture.TextureId;
        // Of another size the game would have made a new texture too: nothing was worked around then.
        bool inPlace = texture.Width == surface.Width && texture.Height == surface.Height;
        texture.TextureId = fresh.TextureId;
        texture.Width = fresh.Width;
        texture.Height = fresh.Height;
        fresh.TextureId = 0; // belongs to the existing object now: nothing left to dispose
        fresh.Dispose();
        if (old != texture.TextureId)
        {
            api.Gui.DeleteTexture(old);
        }
        if (inPlace)
        {
            ModCompat.Used(Workaround);
        }
    }
}
