using System;
using BetterUIX.Controls.Theme;
using OpenTK.Graphics.OpenGL;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// Draws rounded (and/or chamfered) rectangles with gradient fill, optional vignette, border and soft shadow using the <c>uixshape</c>
/// SDF shader. Call <see cref="Draw"/> only from inside a GUI render callback
/// (e.g. <see cref="GuiElement.RenderInteractiveElements"/>), where the ortho matrices are current.
/// One instance is shared by all elements through <c>UixRuntime</c>.
/// </summary>
public sealed class SdfShapeRenderer : IDisposable
{
    /// <summary>Program name; the files are <c>shaders/uixshape.vsh</c> and <c>shaders/uixshape.fsh</c>.</summary>
    public const string ProgramName = "uixshape";

    private readonly ICoreClientAPI capi;
    private readonly string assetDomain;
    // Reused by every draw (render thread only; UniformMatrix uploads it at once).
    private readonly float[] modelViewAtZ = new float[16];
    private IShaderProgram? program;
    private MeshRef? quad;
    private bool disposed;
    private bool loggedFallback;

    public SdfShapeRenderer(ICoreClientAPI capi, string assetDomain)
    {
        this.capi = capi ?? throw new ArgumentNullException(nameof(capi));
        this.assetDomain = assetDomain ?? throw new ArgumentNullException(nameof(assetDomain));

        // Unit quad (0..1) with uv; the vertex shader stretches it over the shape's quad rect.
        quad = capi.Render.UploadMesh(QuadMeshUtil.GetCustomQuadModelData(0f, 0f, 0f, 1f, 1f));

        capi.Event.ReloadShader += LoadShader;
        LoadShader();
    }

    /// <summary>True when the shader compiled and the quad mesh exists.</summary>
    public bool IsReady => !disposed && program is { Disposed: false, LoadError: false } && quad is not null;

    /// <summary>
    /// (Re)creates and compiles the program. Registered on <c>capi.Event.ReloadShader</c>: the game's
    /// shader registry disposes every registered program on reload, so a fresh one is built each time.
    /// </summary>
    public bool LoadShader()
    {
        if (disposed)
        {
            return true;
        }
        try
        {
            IShaderProgram prog = capi.Shader.NewShaderProgram();
            prog.VertexShader = capi.Shader.NewShader(EnumShaderType.VertexShader);
            prog.FragmentShader = capi.Shader.NewShader(EnumShaderType.FragmentShader);
            prog.AssetDomain = assetDomain;
            capi.Shader.RegisterFileShaderProgram(ProgramName, prog);
            bool ok = prog.Compile();
            program = prog;
            if (!ok)
            {
                capi.Logger.Error("[BetterUIX] Shader '{0}:{1}' failed to compile; falling back to flat rectangles.", assetDomain, ProgramName);
            }
            loggedFallback = false;
            return ok;
        }
        catch (Exception ex)
        {
            capi.Logger.Error("[BetterUIX] Could not load shader '{0}:{1}': {2}", assetDomain, ProgramName, ex);
            program = null;
            return false;
        }
    }

    /// <summary>
    /// Draws one shape. Saves and restores the active shader and the GL state it touches.
    /// <para>
    /// A shape with a drop shadow is drawn in two passes: first the shadow alone (<see cref="UixShapeStyle.ShadowOnly"/>) with depth
    /// writes OFF, then the body (<see cref="UixShapeStyle.BodyOnly"/>) with the caller's depth-write state. A shadow is a mostly
    /// transparent decoration around the shape: if it wrote depth (the shader only discards alpha &lt;= 0.0005) everything drawn later
    /// at a lower z under its fringe would fail the depth test and leave a see-through hole (the item tooltip drawn inside the
    /// character dialog hid the next composer, Gourmand 1.9.7 report). A shape without a shadow is one pass, exactly as before.
    /// </para>
    /// <para>
    /// At <see cref="UixShapeStyle.Opacity"/> 1 the two passes compose the same pixels as one (premultiplied "over"; the shadow term
    /// is zero inside the shape). Below 1 they differ on the shape's ~1 px anti-aliased edge only, where body and shadow overlap: one
    /// pass gives <c>o(S + H(1 - a))</c>, two passes <c>oS + oH(1 - oa)</c> over the destination, i.e. the ring's shadow is stronger
    /// by <c>o(1 - o) a H</c> (o opacity, S / a body colour / alpha, H shadow, all premultiplied). Negligible, and accepted.
    /// </para>
    /// </summary>
    /// <param name="style">Geometry and paint, in render pixels.</param>
    /// <param name="z">Ortho depth, same convention as <c>Render2DTexture</c> (GUI elements use 50).</param>
    public void Draw(in UixShapeStyle style, float z = Core.UixZ.Base)
    {
        float ambient = AmbientOpacity;
        if (ambient >= 1f || float.IsNaN(ambient))
        {
            DrawCore(style, z);
            return;
        }
        if (ambient <= 0f)
        {
            return;
        }
        DrawCore(style with { Opacity = style.Opacity * ambient }, z);
    }

    /// <summary>
    /// An opacity multiplied into every <see cref="Draw"/> (1 = none), for a caller that fades a whole group of drawers it does not own
    /// (the cinematic HUD fade sets it around a vanilla HUD's render and restores the previous value right after). Render thread only;
    /// whoever sets it restores it (try / finally or a Harmony finalizer). Values at or below 0 skip the draws; NaN counts as 1.
    /// </summary>
    public float AmbientOpacity { get; set; } = 1f;

    private void DrawCore(in UixShapeStyle style, float z)
    {
        if (disposed || style.IsInvisible)
        {
            return;
        }
        if (!IsReady)
        {
            DrawFallback(style, z);
            return;
        }

        IRenderAPI render = capi.Render;
        IShaderProgram prog = program!;

        using UixGlStateGuard guard = UixGlStateGuard.Capture(render);
        render.GlToggleBlend(true, EnumBlendMode.PremultipliedAlpha);
        prog.Use();
        try
        {
            prog.UniformMatrix("projectionMatrix", render.CurrentProjectionMatrix);
            // z goes into the matrix, from the double-precision stack, exactly like Render2DTexture: see UixDepthMatrix.
            UixDepthMatrix.TranslateZ(render.MvMatrix.Top, z, modelViewAtZ);
            prog.UniformMatrix("modelViewMatrix", modelViewAtZ);
            SetSharedUniforms(prog, style);
            if (!style.HasShadow)
            {
                RenderPass(prog, style);
                return;
            }
            // Shadow pass: never writes depth (restored by the guard, and right below for the body pass).
            GL.DepthMask(false);
            RenderPass(prog, style.ShadowOnly());
            GL.DepthMask(guard.DepthWriteEnabled);
            if (style.HasBody)
            {
                RenderPass(prog, style.BodyOnly());
            }
        }
        finally
        {
            prog.Stop();
        }
    }

    /// <summary>
    /// Uploads the uniforms both passes share (geometry, gradient direction, vignette range, border width, shadow geometry, opacity):
    /// <see cref="UixShapeStyle.ShadowOnly"/> and <see cref="UixShapeStyle.BodyOnly"/> change colours only.
    /// </summary>
    private static void SetSharedUniforms(IShaderProgram prog, in UixShapeStyle style)
    {
        UixCornerRadii radii = style.Radii.ClampTo(style.Rect.Width, style.Rect.Height);
        UixCornerCuts cuts = style.Cuts.ClampTo(style.Rect.Width, style.Rect.Height);
        (float gx, float gy) = UixShapeStyle.GradientDirection(style.GradientAngleDegrees);

        prog.Uniform("shapeRect", style.Rect.X, style.Rect.Y, style.Rect.Width, style.Rect.Height);
        prog.Uniform("cornerRadii", radii.TopLeft, radii.TopRight, radii.BottomRight, radii.BottomLeft);
        prog.Uniform("cornerCuts", cuts.TopLeft, cuts.TopRight, cuts.BottomRight, cuts.BottomLeft);
        prog.Uniform("gradientDir", gx, gy);
        // Uniforms keep their last value per program, so the defaults (no vignette) are sent every draw.
        prog.Uniform("vignetteRange", Math.Clamp(style.VignetteRange, 0f, 1f));
        prog.Uniform("borderWidth", Math.Max(0f, style.BorderWidth));
        prog.Uniform("shadowOffset", style.ShadowOffsetX, style.ShadowOffsetY);
        prog.Uniform("shadowBlur", Math.Max(0f, style.ShadowBlur));
        prog.Uniform("opacity", Math.Clamp(style.Opacity, 0f, 1f));
    }

    /// <summary>
    /// Uploads what differs per pass (the quad <paramref name="pass"/> needs and its fill / vignette / border / shadow colours) and
    /// renders the quad. The shared uniforms (<see cref="SetSharedUniforms"/>) and the matrices / z are already set.
    /// </summary>
    private void RenderPass(IShaderProgram prog, in UixShapeStyle pass)
    {
        UixRect quadRect = pass.ComputeQuad();
        prog.Uniform("quadRect", quadRect.X, quadRect.Y, quadRect.Width, quadRect.Height);
        SetColor(prog, "fillFrom", pass.FillFrom);
        SetColor(prog, "fillTo", pass.FillTo);
        SetColor(prog, "vignetteColor", pass.VignetteColor);
        SetColor(prog, "borderColor", pass.BorderColor);
        SetColor(prog, "shadowColor", pass.ShadowColor);
        capi.Render.RenderMesh(quad);
    }

    private static void SetColor(IShaderProgram prog, string name, UixColor c)
        => prog.Uniform(name, c.R, c.G, c.B, c.A);

    /// <summary>Flat, square-cornered fallback used when the shader is unavailable.</summary>
    private void DrawFallback(in UixShapeStyle style, float z)
    {
        if (!loggedFallback)
        {
            capi.Logger.Warning("[BetterUIX] SDF shader not ready; drawing flat fallback rectangles.");
            loggedFallback = true;
        }
        UixColor fill = UixColor.Lerp(style.FillFrom, style.FillTo, 0.5f).MultiplyAlpha(style.Opacity);
        if (fill.A <= 0f && style.BorderWidth > 0f)
        {
            fill = style.BorderColor.MultiplyAlpha(style.Opacity * 0.5f);
        }
        if (fill.A <= 0f)
        {
            return;
        }
        // RenderRectangle decodes the int as ARGB (ColorUtil.ToRGBAVec4f).
        int argb = ColorUtil.ToRgba((int)(fill.A * 255f), (int)(fill.R * 255f), (int)(fill.G * 255f), (int)(fill.B * 255f));
        UixRect r = style.Rect;
        capi.Render.RenderRectangle(r.X, r.Y, z, r.Width, r.Height, argb);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        capi.Event.ReloadShader -= LoadShader;
        quad?.Dispose();
        quad = null;
        if (program is { Disposed: false })
        {
            program.Dispose();
        }
        program = null;
    }
}
