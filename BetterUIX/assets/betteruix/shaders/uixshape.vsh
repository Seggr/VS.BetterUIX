#version 330 core
#extension GL_ARB_explicit_attrib_location: enable

// BetterUIX SDF shape: a unit quad (0..1) stretched over quadRect (render pixels, y down).
layout(location = 0) in vec3 vertexPositionIn;

uniform mat4 projectionMatrix;
uniform mat4 modelViewMatrix;
uniform vec4 quadRect;
uniform float zDepth;

out vec2 fragPos;

void main(void)
{
	vec2 p = quadRect.xy + vertexPositionIn.xy * quadRect.zw;
	fragPos = p;
	gl_Position = projectionMatrix * modelViewMatrix * vec4(p, zDepth, 1.0);
}
