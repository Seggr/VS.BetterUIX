using System;
using BetterUIX.Controls.Controls;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Theme;
using BetterUIX.Fonts;
using BetterUIX.Showcase;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace BetterUIX;

/// <summary>
/// Client entry point: loads the theme, registers the bundled fonts, starts the BetterUIX runtime
/// (which compiles the SDF shader), applies the theme to GuiStyle and wires the showcase hotkey.
/// </summary>
public sealed class BetterUixModSystem : ModSystem
{
    public const string AssetDomain = "betteruix";
    private const string ShowcaseHotkey = "betteruix-showcase";

    private ICoreClientAPI? capi;
    private FontRegistrar? fonts;
    private UixRuntime? runtime;
    private GuiStyleSnapshot? guiStyleSnapshot;
    private UixShowcaseDialog? showcase;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

    /// <summary>Early, so the theme and fonts are in place before other mods build their dialogs.</summary>
    public override double ExecuteOrder() => 0.01;

    public override void StartClientSide(ICoreClientAPI api)
    {
        capi = api;
        ILogger logger = Mod.Logger;

        UixTheme theme = ThemeConfig.Load(logger);

        fonts = new FontRegistrar(logger);
        try
        {
            fonts.RegisterModFonts(Mod, AssetDomain);
        }
        catch (Exception ex)
        {
            logger.Error("[BetterUIX] Font registration failed: {0}", ex);
        }
        VerifyFont(logger, theme.Typography.FontFamily);
        VerifyFont(logger, theme.Typography.MediumFontFamily);

        runtime = UixRuntime.Start(api, theme, AssetDomain);
        if (!runtime.Shapes.IsReady)
        {
            logger.Warning("[BetterUIX] SDF shape shader is not ready; shapes will use the flat fallback.");
        }

        if (theme.ApplyToGuiStyle)
        {
            guiStyleSnapshot = UixGuiStyleBridge.Apply(theme);
        }

        api.Input.RegisterHotKey(ShowcaseHotkey, "BetterUIX: toggle showcase", GlKeys.U, HotkeyType.GUIOrOtherControls,
            ctrlPressed: true, shiftPressed: true);
        api.Input.SetHotKeyHandler(ShowcaseHotkey, _ => ToggleShowcase());
    }

    private static void VerifyFont(ILogger logger, string family)
    {
        if (string.IsNullOrWhiteSpace(family))
        {
            return;
        }
        try
        {
            if (FontRegistrar.CairoResolvesFamily(family))
            {
                logger.Notification("[BetterUIX] Cairo resolves font family '{0}'.", family);
            }
            else
            {
                logger.Warning("[BetterUIX] Cairo does NOT resolve font family '{0}'; text will use the fallback font.", family);
            }
        }
        catch (Exception ex)
        {
            logger.Warning("[BetterUIX] Could not verify font family '{0}': {1}", family, ex.Message);
        }
    }

    private bool ToggleShowcase()
    {
        if (capi is null)
        {
            return false;
        }
        showcase ??= new UixShowcaseDialog(capi);
        if (showcase.IsOpened())
        {
            showcase.TryClose();
        }
        else
        {
            showcase.TryOpen();
        }
        return true;
    }

    public override void Dispose()
    {
        if (showcase is not null)
        {
            if (showcase.IsOpened())
            {
                showcase.TryClose();
            }
            showcase.Dispose();
            showcase = null;
        }
        UixToasts.Reset();
        UixOverlays.Reset();
        UixPopups.CloseAll();
        guiStyleSnapshot?.Restore();
        guiStyleSnapshot = null;
        runtime?.Dispose();
        runtime = null;
        fonts?.Dispose();
        fonts = null;
        capi = null;
        base.Dispose();
    }
}
