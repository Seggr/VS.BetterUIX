using System;

namespace BetterUIX.Controls.Rendering;

/// <summary>
/// The model-view matrix of a BetterUIX shape at GUI depth z, with the SAME float depth terms as vanilla's <c>Render2DTexture</c>.
/// <para>
/// Why z goes into the matrix: shapes (<c>uixshape</c> shader) and text / icons (vanilla <c>gui</c> shader) are drawn at the same z under
/// depth func LEQUAL, so text shows reliably on its panel only when both programs compute the same depth. Vanilla adds z to the matrix in
/// double, casts to float and draws vertices with z 0. With z in the vertex instead, a GPU / driver that evaluates
/// <c>projection * modelView</c> first can round differently: in game at z 50 the text can land one 24-bit depth step behind the panel
/// and be hidden.
/// </para>
/// <para>
/// What it does not guarantee: these are still two programs without <c>invariant gl_Position</c>. Equal inputs give equal depths when
/// both evaluate them alike, in either order of multiplication; fused multiply-add in only one of them can still differ by one step.
/// </para>
/// </summary>
public static class UixDepthMatrix
{
    /// <summary>
    /// <paramref name="modelView"/> (column-major, 16 values, only read) translated by (0, 0, <paramref name="z"/>) in double precision
    /// and cast to float into <paramref name="result"/>: the arithmetic of the game's <c>GlTranslate</c> + <c>CurrentModelViewMatrix</c>.
    /// Works for any matrix (rotation, scale), not only a translation.
    /// </summary>
    public static void TranslateZ(ReadOnlySpan<double> modelView, float z, Span<float> result)
    {
        if (modelView.Length < 16)
        {
            throw new ArgumentException("A 4x4 matrix needs 16 values.", nameof(modelView));
        }
        if (result.Length < 16)
        {
            throw new ArgumentException("A 4x4 matrix needs 16 values.", nameof(result));
        }
        for (int i = 0; i < 12; i++)
        {
            result[i] = (float)modelView[i];
        }
        for (int row = 0; row < 4; row++)
        {
            result[12 + row] = (float)(modelView[8 + row] * z + modelView[12 + row]);
        }
    }
}
