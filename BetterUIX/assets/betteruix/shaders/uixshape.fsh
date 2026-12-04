#version 330 core

// BetterUIX SDF shape: rounded rectangle with per-corner radii, linear gradient fill, inner border
// and a soft drop shadow (elevation). Everything is resolved analytically per pixel, so edges stay
// crisp at any GUI scale. Output is premultiplied alpha (blend: ONE, ONE_MINUS_SRC_ALPHA).

in vec2 fragPos;

layout(location = 0) out vec4 outColor;

// Shape rectangle in render pixels (x, y, w, h), y down.
uniform vec4 shapeRect;
// Corner radii in pixels: top-left, top-right, bottom-right, bottom-left.
uniform vec4 cornerRadii;
// Straight-alpha gradient colours and the unit gradient direction (screen space, y down).
uniform vec4 fillFrom;
uniform vec4 fillTo;
uniform vec2 gradientDir;
// Inner border (drawn inside the shape edge, like CSS box-sizing: border-box).
uniform vec4 borderColor;
uniform float borderWidth;
// Drop shadow: colour (alpha = strength), offset and blur radius in pixels.
uniform vec4 shadowColor;
uniform vec2 shadowOffset;
uniform float shadowBlur;
// Overall opacity multiplier.
uniform float opacity;

float pickRadius(vec2 p, vec4 r)
{
	// p is relative to the rect centre; y grows downwards.
	if (p.x < 0.0) return p.y < 0.0 ? r.x : r.w;
	return p.y < 0.0 ? r.y : r.z;
}

// Signed distance to a rounded box centred on the origin (negative inside).
float sdRoundBox(vec2 p, vec2 halfSize, vec4 radii)
{
	float r = pickRadius(p, radii);
	vec2 q = abs(p) - halfSize + vec2(r);
	return min(max(q.x, q.y), 0.0) + length(max(q, vec2(0.0))) - r;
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

	float d = sdRoundBox(p, halfSize, cornerRadii);
	// Anti-aliasing width: one pixel's worth of distance change.
	float aa = max(fwidth(d), 0.0001);

	float shapeCov = clamp(0.5 - d / aa, 0.0, 1.0);
	float innerCov = clamp(0.5 - (d + borderWidth) / aa, 0.0, 1.0);
	float ringCov = max(shapeCov - innerCov, 0.0);

	// Linear gradient across the rect along gradientDir (CSS linear-gradient semantics).
	float extent = abs(gradientDir.x) * shapeRect.z + abs(gradientDir.y) * shapeRect.w;
	float t = extent > 0.0 ? clamp(dot(p, gradientDir) / extent + 0.5, 0.0, 1.0) : 0.0;
	vec4 fill = premul(mix(fillFrom, fillTo, t)) * shapeCov;

	vec4 border = premul(borderColor) * ringCov;
	vec4 shape = border + fill * (1.0 - border.a);

	// Soft shadow from the offset shape. Like CSS box-shadow it is only visible outside the box.
	float ds = sdRoundBox(p - shadowOffset, halfSize, cornerRadii);
	float blur = max(shadowBlur, 0.5);
	float shadowCov = 1.0 - smoothstep(-blur, blur, ds);
	vec4 shadow = premul(shadowColor) * shadowCov * (1.0 - shapeCov);

	vec4 result = shape + shadow * (1.0 - shape.a);
	result *= opacity;

	if (result.a <= 0.0005) discard;
	outColor = result;
}
