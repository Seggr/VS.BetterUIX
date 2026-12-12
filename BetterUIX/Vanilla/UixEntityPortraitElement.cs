using System;
using BetterUIX.Controls.Core;
using BetterUIX.Controls.Rendering;
using BetterUIX.Controls.Vanilla;
using Cairo;
using Vintagestory.API.Client;
using Vintagestory.API.Common.Entities;

namespace BetterUIX.Vanilla;

/// <summary>
/// Renders a live entity (an NPC in the dialogue window) into its bounds with <c>IRenderAPI.RenderEntityToGui</c>, scissored to the
/// bounds, upper body filling the box (<see cref="UixNpcDialogueLayout.Portrait"/>). Lighting as vanilla's character dialogs (light
/// tilted by their -14 degree camera pitch; the model itself is drawn straight on so the geometry stays exact), restored afterwards.
/// No input. Any exception disables the element and is reported once through the log callback.
/// </summary>
internal sealed class UixEntityPortraitElement : UixPassiveElement
{
    /// <summary>Vanilla's character dialog yaw (facing the viewer, slightly turned).</summary>
    public const float Yaw = -1.2707963f;

    /// <summary>Unscaled depth of the model origin (vanilla character dialogs: 230 - 250).</summary>
    private const double Depth = 250.0;

    /// <summary>Vanilla raises a focused dialog's model by this much (above other dialogs).</summary>
    private const float FocusedLift = 150f;

    // Vanilla's GUI light (-1, -1, 0) normalised, rotated by its -14 degree pitch (GuiDialogCharacter.OnRenderGUI).
    private static readonly float LightX = -0.70710677f;
    private static readonly float LightY = (float)(-0.70710677 * Math.Cos(-14.0 * Math.PI / 180.0));
    private static readonly float LightZ = (float)(-0.70710677 * Math.Sin(-14.0 * Math.PI / 180.0));

    private readonly Func<Entity?> entity;
    private readonly Func<bool> focused;
    private readonly Action<Exception>? log;
    private bool failed;

    public UixEntityPortraitElement(ICoreClientAPI capi, ElementBounds bounds, Func<Entity?> entity, Func<bool> focused, Action<Exception>? log)
        : base(capi, bounds)
    {
        this.entity = entity ?? throw new ArgumentNullException(nameof(entity));
        this.focused = focused ?? throw new ArgumentNullException(nameof(focused));
        this.log = log;
    }

    public override void ComposeElements(Context ctxStatic, ImageSurface surfaceStatic) => Bounds.CalcWorldBounds();

    public override void RenderInteractiveElements(float deltaTime)
    {
        if (failed || entity() is not { } e || e.Properties?.Client?.Renderer is null)
        {
            return;
        }
        try
        {
            var box = new UixRect((float)Bounds.renderX, (float)Bounds.renderY, (float)Bounds.OuterWidth, (float)Bounds.OuterHeight);
            UixEntityPortrait portrait = UixNpcDialogueLayout.Portrait(box, e.SelectionBox?.YSize ?? 0f);
            if (portrait.Size <= 0f)
            {
                return;
            }
            IRenderAPI render = api.Render;
            render.GlPushMatrix();
            try
            {
                if (focused())
                {
                    render.GlTranslate(0f, 0f, FocusedLift);
                }
                render.CurrentActiveShader.Uniform("lightPosition", LightX, LightY, LightZ);
                // Inside a scrolling clip (the showcase) the clip applies too; stacking keeps any outer scissor.
                ElementBounds? clip = InsideClipBounds;
                if (clip is not null)
                {
                    render.PushScissor(clip, true);
                }
                render.PushScissor(Bounds, true);
                try
                {
                    render.RenderEntityToGui(deltaTime, e, portrait.PosX, portrait.PosY, scaled(Depth), Yaw, portrait.Size, -1);
                }
                finally
                {
                    render.PopScissor();
                    if (clip is not null)
                    {
                        render.PopScissor();
                    }
                    render.CurrentActiveShader.Uniform("lightPosition", 0.7071068f, -0.7071068f, 0f);
                }
            }
            finally
            {
                render.GlPopMatrix();
            }
        }
        catch (Exception ex)
        {
            failed = true;
            log?.Invoke(ex);
        }
    }
}
