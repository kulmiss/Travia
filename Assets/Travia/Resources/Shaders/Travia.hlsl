// Shared by all Travia shaders: the rolling horizon, the light and the haze.
#ifndef TRAVIA_INCLUDED
#define TRAVIA_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
float4 _TraviaFog; // near, far, bend strength
CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST; half4 _Color; half4 _Ink; half4 _Emit; float4 _Cell; half _Gloss; half _UseVertex; half _Wave;
CBUFFER_END
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

float3 Bend (float3 w) { float f = max(0, w.z - 2); w.y -= _TraviaFog.z * f * f; return w; }
void Move (inout float3 p, inout float3 n)
{
    float t = _Time.y;
    if (_Wave > 1.5) { float a = p.x * 3 - t * 4, s, c; sincos(a, s, c); p.z += s * .1 * p.x; n = normalize(float3(.3 * p.x * c + .1 * s, 0, -1)); }       // flag, pole at x = 0
    else if (_Wave > .5) { p.y += .035 * sin(p.x * 1.7 + t * 1.3) + .03 * sin(p.z * 1.3 + t); n = normalize(float3(-.06 * cos(p.x * 1.7 + t * 1.3), 1, -.04 * cos(p.z * 1.3 + t))); } // sea
}
half3 Haze (half3 c, float depth) { float f = smoothstep(_TraviaFog.x, _TraviaFog.y, depth); return lerp(c, half3(.610, .831, 1), f); }
#endif
