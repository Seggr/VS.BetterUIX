#version 330 core

// BetterUIX SDF shape: rounded rectangle with per-corner radii and optional per-corner 45-degree
// chamfers, linear gradient fill with optional edge-darkening vignette, inner border and a soft drop
// shadow (elevation). Everything is resolved analytically per pixel, so edges stay
// crisp at any GUI scale. Output is premultiplied alpha (blend: ONE, ONE_MINUS_SRC_ALPHA).

in vec2 fragPos;

layout(location = 0) out vec4 outColor;

// Shape rectangle in render pixels (x, y, w, h), y down.
uniform vec4 shapeRect;
// Corner radii in pixels: top-left, top-right, bottom-right, bottom-left.
uniform vec4 cornerRadii;
// Corner chamfer (cut) sizes in pixels, same order as the radii; 0 = not cut (the default).
uniform vec4 cornerCuts;
// Straight-alpha gradient colours and the unit gradient direction (screen space, y down).
uniform vec4 fillFrom;
uniform vec4 fillTo;
uniform vec2 gradientDir;
// Edge darkening of the fill: straight-alpha colour (alpha = strength at the edge; 0 = off, the default)
// and how far it reaches inwards as a fraction of the edge-to-centre distance of the shorter axis.
uniform vec4 vignetteColor;
uniform float vignetteRange;
// Inner border (drawn inside the shape edge, like CSS box-sizing: border-box).
uniform vec4 borderColor;
uniform float borderWidth;
// Drop shadow: colour (alpha = strength), offset and blur radius in pixels.
uniform vec4 shadowColor;
uniform vec2 shadowOffset;
uniform float shadowBlur;
// Overall opacity multiplier.
uniform float opacity;

// Picks the per-corner value (radius or cut) for the quadrant of p.
float pickRadius(vec2 p, vec4 r)
{
	// p is relative to the rect centre; y grows downwards.
	if (p.x < 0.0) return p.y < 0.0 ? r.x : r.w;
	return p.y < 0.0 ? r.y : r.z;
}

// Signed distance to a rounded box centred on the origin (negative inside).
// Formula after Inigo Quilez's 2D distance functions: https://iquilezles.org/articles/distfunctions2d/
float sdRoundBox(vec2 p, vec2 halfSize, vec4 radii)
{
	float r = pickRadius(p, radii);
	vec2 q = abs(p) - halfSize + vec2(r);
	return min(max(q.x, q.y), 0.0) + length(max(q, vec2(0.0))) - r;
}

// Rounded box intersected with the corner's 45-degree chamfer half-plane. The cut term is skipped for
// uncut corners, so a shape without cuts gets exactly the rounded-box distance.
float sdShape(vec2 p, vec2 halfSize, vec4 radii, vec4 cuts)
{
	float d = sdRoundBox(p, halfSize, radii);
	float c = pickRadius(p, cuts);
	if (c > 0.0)
	{
		vec2 q = abs(p);
		d = max(d, (q.x + q.y - (halfSize.x + halfSize.y - c)) * 0.70710678);
	}
	return d;
}

vec4 premul(vec4 c)
{
	return vec4(c.rgb * c.a, c.a);
}

void main(void)
{
	vec2 halfSize = shapeRect.zw * 0.5;
	vec2 centre = shapeRect.xy + halfSize;
	vec2 p = fragPos - centre;

	float d = sdShape(p, halfSize, cornerRadii, cornerCuts);
	// Anti-aliasing width: one pixel's worth of distance change.
	float aa = max(fwidth(d), 0.0001);

	float shapeCov = clamp(0.5 - d / aa, 0.0, 1.0);
	float innerCov = clamp(0.5 - (d + borderWidth) / aa, 0.0, 1.0);
	float ringCov = max(shapeCov - innerCov, 0.0);

	// Linear gradient across the rect along gradientDir (CSS linear-gradient semantics).
	float extent = abs(gradientDir.x) * shapeRect.z + abs(gradientDir.y) * shapeRect.w;
	float t = extent > 0.0 ? clamp(dot(p, gradientDir) / extent + 0.5, 0.0, 1.0) : 0.0;
	vec4 fillColor = mix(fillFrom, fillTo, t);
	if (vignetteColor.a > 0.0)
	{
		// 0 at the edge, 1 on the centre line of the shorter axis.
		float inset = max(min(halfSize.x, halfSize.y), 0.0001);
		float n = clamp(-d / inset, 0.0, 1.0);
		float k = vignetteColor.a * (1.0 - smoothstep(0.0, max(vignetteRange, 0.0001), n));
		fillColor.rgb = mix(fillColor.rgb, vignetteColor.rgb, k);
	}
	vec4 fill = premul(fillColor) * shapeCov;

	vec4 border = premul(borderColor) * ringCov;
	vec4 shape = border + fill * (1.0 - border.a);

	// Soft shadow from the offset shape. Like CSS box-shadow it is only visible outside the box.
	float ds = sdShape(p - shadowOffset, halfSize, cornerRadii, cornerCuts);
	float blur = max(shadowBlur, 0.5);
	float shadowCov = 1.0 - smoothstep(-blur, blur, ds);
	vec4 shadow = premul(shadowColor) * shadowCov * (1.0 - shapeCov);

	vec4 result = shape + shadow * (1.0 - shape.a);
	result *= opacity;

	if (result.a <= 0.0005) discard;
	outColor = result;
}
