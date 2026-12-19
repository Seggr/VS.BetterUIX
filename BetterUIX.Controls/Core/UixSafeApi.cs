using System;
using System.Collections.Generic;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Func = System.Func<Vintagestory.API.Common.EnumMouseButton, bool>;

namespace BetterUIX.Controls.Core;

/// <summary>
/// Guarded reads of game API members that some <see cref="ICoreClientAPI"/> implementations leave unimplemented. Vanilla's main-menu
/// API (<c>MainMenuInputAPI</c>) throws <see cref="NotImplementedException"/> from <c>Input.MouseButton</c>, so a control that reads it
/// while rendering on the main menu crashes the game. Controls read the pointer buttons through <see cref="IsMouseButtonDown"/> instead:
/// <list type="bullet">
/// <item>an input API type with a registered source (<see cref="RegisterMouseButtonSource"/>: the mod registers the main menu's, backed by
/// the screen manager's own mouse-button table) is answered by that source, without touching the API;</item>
/// <item>any other type is read normally; the first <see cref="NotImplementedException"/> / <see cref="NotSupportedException"/> marks the
/// type unsupported (once, never retried) and from then on it answers "not pressed".</item>
/// </list>
/// The same "throws once -> never called again" rule guards the render matrix calls the main menu's <c>MainMenuRenderAPI</c> inherits
/// unimplemented from <c>RenderAPIBase</c> (<see cref="GlScale"/>, <see cref="GlRotate"/>, <see cref="GlLoadMatrix"/>,
/// <see cref="GlMatrixModeModelView"/>), per render API type and member: they return false when the call was skipped, so the caller can
/// draw without the transform (the menu resets its model-view matrix on every draw anyway, so the menu loses nothing). The same rule
/// guards <see cref="ICoreClientAPI.OpenedGuis"/> (<see cref="OpenedGuis"/>: the main menu's API has no dialogs and throws there),
/// <see cref="IGuiAPI.LoadedGuis"/> (<see cref="LoadedGuis"/>, same reason),
/// <see cref="ICoreClientAPI.World"/> (<see cref="World"/>) and <see cref="ICoreAPI.ChatCommands"/> (<see cref="ChatCommands"/>).
/// Never throws. Main thread only (like every GUI call).
/// </summary>
public static class UixSafeApi
{
    private static readonly Dictionary<Type, Func> Sources = new();
    private static readonly HashSet<Type> Unsupported = new();
    private static readonly HashSet<(Type Type, string Member)> UnsupportedMembers = new();

    /// <summary>
    /// Answers mouse-button reads for every input API of <paramref name="inputApiType"/> (exact type) with <paramref name="isDown"/>
    /// (replaces an earlier source for the type).
    /// </summary>
    public static void RegisterMouseButtonSource(Type inputApiType, Func isDown)
    {
        ArgumentNullException.ThrowIfNull(inputApiType);
        ArgumentNullException.ThrowIfNull(isDown);
        Sources[inputApiType] = isDown;
    }

    /// <summary>Removes the source of <paramref name="inputApiType"/> (no-op when none is registered).</summary>
    public static void UnregisterMouseButtonSource(Type inputApiType)
    {
        if (inputApiType is not null)
        {
            Sources.Remove(inputApiType);
        }
    }

    /// <summary>True once a read of <paramref name="inputApiType"/>'s <c>MouseButton</c> threw (it is no longer read).</summary>
    public static bool IsKnownUnsupported(Type inputApiType) => inputApiType is not null && Unsupported.Contains(inputApiType);

    /// <summary>
    /// True once <paramref name="member"/> (e.g. <c>"GlScale"</c>, or <c>"OpenedGuis"</c> for a client API type) of
    /// <paramref name="renderApiType"/> threw (it is no longer called).
    /// </summary>
    public static bool IsKnownUnsupported(Type renderApiType, string member) =>
        renderApiType is not null && member is not null && UnsupportedMembers.Contains((renderApiType, member));

    /// <summary>Forgets every source and every unsupported type / member (tests; a host shutting down).</summary>
    public static void Reset()
    {
        Sources.Clear();
        Unsupported.Clear();
        UnsupportedMembers.Clear();
    }

    /// <summary><c>render.GlScale(x, y, z)</c>; false (nothing applied) when <paramref name="render"/> is null or does not implement it.</summary>
    public static bool GlScale(IRenderAPI? render, float x, float y, float z) =>
        TryRender(render, nameof(IRenderAPI.GlScale), r => r.GlScale(x, y, z));

    /// <summary><c>render.GlRotate(angle, x, y, z)</c>; false (nothing applied) when <paramref name="render"/> is null or does not implement it.</summary>
    public static bool GlRotate(IRenderAPI? render, float angle, float x, float y, float z) =>
        TryRender(render, nameof(IRenderAPI.GlRotate), r => r.GlRotate(angle, x, y, z));

    /// <summary><c>render.GlLoadMatrix(matrix)</c>; false (nothing applied) when <paramref name="render"/> is null or does not implement it.</summary>
    public static bool GlLoadMatrix(IRenderAPI? render, double[] matrix) =>
        TryRender(render, nameof(IRenderAPI.GlLoadMatrix), r => r.GlLoadMatrix(matrix));

    /// <summary><c>render.GlMatrixModeModelView()</c>; false (nothing applied) when <paramref name="render"/> is null or does not implement it.</summary>
    public static bool GlMatrixModeModelView(IRenderAPI? render) =>
        TryRender(render, nameof(IRenderAPI.GlMatrixModeModelView), r => r.GlMatrixModeModelView());

    private static bool TryRender(IRenderAPI? render, string member, Action<IRenderAPI> call)
    {
        if (render is null)
        {
            return false;
        }
        (Type, string) key = (render.GetType(), member);
        if (UnsupportedMembers.Contains(key))
        {
            return false;
        }
        try
        {
            call(render);
            return true;
        }
        catch (Exception ex) when (ex is NotImplementedException or NotSupportedException)
        {
            UnsupportedMembers.Add(key);
            return false;
        }
    }

    /// <summary>
    /// A snapshot of the <see cref="GuiDialog"/>s in <c>api.OpenedGuis</c> (the open dialogs and HUDs); empty when <paramref name="api"/> is null, its list is null or
    /// its type does not implement the member (the main menu's API: the first <see cref="NotImplementedException"/> /
    /// <see cref="NotSupportedException"/> marks the type, which is never asked again). Never throws for those; other exceptions
    /// propagate like the member's own.
    /// </summary>
    public static IReadOnlyList<GuiDialog> OpenedGuis(ICoreClientAPI? api)
    {
        if (api is null)
        {
            return Array.Empty<GuiDialog>();
        }
        (Type, string) key = (api.GetType(), nameof(ICoreClientAPI.OpenedGuis));
        if (UnsupportedMembers.Contains(key))
        {
            return Array.Empty<GuiDialog>();
        }
        try
        {
            if (api.OpenedGuis is not { } opened)
            {
                return Array.Empty<GuiDialog>();
            }
            var dialogs = new List<GuiDialog>();
            foreach (object gui in opened)
            {
                if (gui is GuiDialog dialog)
                {
                    dialogs.Add(dialog);
                }
            }
            return dialogs;
        }
        catch (Exception ex) when (ex is NotImplementedException or NotSupportedException)
        {
            UnsupportedMembers.Add(key);
            return Array.Empty<GuiDialog>();
        }
    }

    /// <summary>
    /// A snapshot of <c>api.Gui.LoadedGuis</c> (every loaded dialog and HUD, open or not); empty when <paramref name="api"/> is null, its
    /// GUI API or list is null or its type does not implement the member (the main menu's <c>MainMenuGuiAPI</c>: the first
    /// <see cref="NotImplementedException"/> / <see cref="NotSupportedException"/> marks the client API type, which is never asked again).
    /// Never throws for those; other exceptions propagate like the member's own.
    /// </summary>
    public static IReadOnlyList<GuiDialog> LoadedGuis(ICoreClientAPI? api)
    {
        if (api is null)
        {
            return Array.Empty<GuiDialog>();
        }
        (Type, string) key = (api.GetType(), nameof(IGuiAPI.LoadedGuis));
        if (UnsupportedMembers.Contains(key))
        {
            return Array.Empty<GuiDialog>();
        }
        try
        {
            if (api.Gui?.LoadedGuis is not { } loaded)
            {
                return Array.Empty<GuiDialog>();
            }
            var dialogs = new List<GuiDialog>(loaded.Count);
            foreach (GuiDialog? dialog in loaded)
            {
                if (dialog is not null)
                {
                    dialogs.Add(dialog);
                }
            }
            return dialogs;
        }
        catch (Exception ex) when (ex is NotImplementedException or NotSupportedException)
        {
            UnsupportedMembers.Add(key);
            return Array.Empty<GuiDialog>();
        }
    }

    /// <summary>
    /// <c>api.World</c>; null when <paramref name="api"/> is null, has no world or its type does not implement the member (the main
    /// menu's API: the first <see cref="NotImplementedException"/> / <see cref="NotSupportedException"/> marks the type, which is never
    /// asked again). Never throws for those; other exceptions propagate like the member's own.
    /// </summary>
    public static IClientWorldAccessor? World(ICoreClientAPI? api) => TryGet(api, nameof(ICoreClientAPI.World), a => a.World);

    /// <summary><c>api.ChatCommands</c>; null like <see cref="World"/> (the main menu's API throws there).</summary>
    public static IChatCommandApi? ChatCommands(ICoreAPI? api) => TryGet(api, nameof(ICoreAPI.ChatCommands), a => a.ChatCommands);

    /// <summary>Reads <paramref name="member"/> of <paramref name="api"/> under the "throws once -> never asked again" rule.</summary>
    private static TResult? TryGet<TApi, TResult>(TApi? api, string member, System.Func<TApi, TResult?> read)
        where TApi : class
        where TResult : class
    {
        if (api is null)
        {
            return null;
        }
        (Type, string) key = (api.GetType(), member);
        if (UnsupportedMembers.Contains(key))
        {
            return null;
        }
        try
        {
            return read(api);
        }
        catch (Exception ex) when (ex is NotImplementedException or NotSupportedException)
        {
            UnsupportedMembers.Add(key);
            return null;
        }
    }

    /// <summary>Whether the left mouse button is held (see <see cref="IsMouseButtonDown"/>).</summary>
    public static bool IsLeftMouseDown(ICoreClientAPI? api) => IsMouseButtonDown(api?.Input, EnumMouseButton.Left);

    /// <summary>Whether <paramref name="button"/> is held according to <paramref name="api"/>'s input; false when unknown. Never throws.</summary>
    public static bool IsMouseButtonDown(ICoreClientAPI? api, EnumMouseButton button) => IsMouseButtonDown(api?.Input, button);

    /// <summary>Whether <paramref name="button"/> is held according to <paramref name="input"/>; false when unknown. Never throws.</summary>
    public static bool IsMouseButtonDown(IInputAPI? input, EnumMouseButton button)
    {
        if (input is null)
        {
            return false;
        }
        Type type = input.GetType();
        if (Sources.TryGetValue(type, out Func? source))
        {
            try
            {
                return source(button);
            }
            catch (Exception)
            {
                return false;
            }
        }
        if (Unsupported.Contains(type))
        {
            return false;
        }
        try
        {
            return Read(input.MouseButton, button);
        }
        catch (Exception ex) when (ex is NotImplementedException or NotSupportedException)
        {
            Unsupported.Add(type);
            return false;
        }
    }

    /// <summary>
    /// Whether the key <paramref name="keyCode"/> (a <c>GlKeys</c> value) is held according to <paramref name="input"/>'s raw key state
    /// (<c>KeyboardKeyStateRaw</c>, set before the game dispatches the key event); false when unknown or out of range. Never throws.
    /// </summary>
    public static bool IsKeyDown(IInputAPI? input, int keyCode)
    {
        try
        {
            bool[]? state = TryGet(input, nameof(IInputAPI.KeyboardKeyStateRaw), i => i.KeyboardKeyStateRaw);
            return state is not null && keyCode >= 0 && keyCode < state.Length && state[keyCode];
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>The state of <paramref name="button"/> in <paramref name="state"/> (only left / middle / right are tracked there).</summary>
    internal static bool Read(MouseButtonState? state, EnumMouseButton button) => state is not null && button switch
    {
        EnumMouseButton.Left => state.Left,
        EnumMouseButton.Middle => state.Middle,
        EnumMouseButton.Right => state.Right,
        _ => false,
    };
}
