#version 330 core
#extension GL_ARB_explicit_attrib_location: enable

// BetterUIX SDF shape: a unit quad (0..1) stretched over quadRect (render pixels, y down).
layout(location = 0) in vec3 vertexPositionIn;

uniform mat4 projectionMatrix;
// Includes the GUI z (UixDepthMatrix.cs); never add z to the vertex. Vanilla's gui shader draws the text on a shape at the same z under
// depth func LEQUAL, and only the same inputs (z in the matrix, vertex z 0) round to the same depth on every GPU.
uniform mat4 modelViewMatrix;
uniform vec4 quadRect;

out vec2 fragPos;

void main(void)
{
	vec2 p = quadRect.xy + vertexPositionIn.xy * quadRect.zw;
	fragPos = p;
	gl_Position = projectionMatrix * modelViewMatrix * vec4(p, 0.0, 1.0);
}
