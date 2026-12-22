// Everything solid in the game. Colour comes from the corners of the model (soft shading is baked in), from _Color, or from a picture.
Shader "Travia/World"
{
    Properties
    {
        [MainTexture] _MainTex ("Picture", 2D) = "white" {}  [MainColor] _Color ("Colour", Color) = (1,1,1,1)  _Ink ("Number colour", Color) = (0,0,0,0)  _Emit ("Glow", Color) = (0,0,0,0)
        _Cell ("Number place", Vector) = (0,0,0,0)  _Gloss ("Gloss", Range(0,1)) = 0  _UseVertex ("Colours of the model", Float) = 1  _Wave ("0 still, 1 sea, 2 flag", Float) = 0  [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" } Cull [_Cull]
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Travia.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; half3 c : COLOR0; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float depth : TEXCOORD3; };
            V vert (A i)
            {
                V o; float3 p = i.p.xyz, n = i.n; Move(p, n); o.w = Bend(TransformObjectToWorld(p)); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(n);
                o.c = lerp(half3(1, 1, 1), pow(max(i.c.rgb, .0001), 2.2), _UseVertex) * _Color.rgb; o.uv = i.uv; o.depth = -TransformWorldToView(o.w).z; return o;
            }
            half3 Sky (float3 d) { half3 up = half3(.08, .43, 1), mid = half3(.69, .87, 1), low = half3(1, .72, .38); return d.y > 0 ? lerp(mid, up, d.y) : lerp(mid, low, -d.y); }
            half4 frag (V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n); if (!front) n = -n; half3 c = i.c;
                if (_Ink.a > 0) { float2 u = (i.uv - .5) / _Cell.w + float2(.5, .5 + _Cell.z); float inside = step(abs(u.x - .5), .5) * step(abs(u.y - .5), .5); half m = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, (_Cell.xy + saturate(u)) / float2(6, 5)).a * inside; c = lerp(c, _Ink.rgb, m); }
                else c *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w)); half lit = saturate(dot(n, l.direction)) * l.shadowAttenuation;
                half3 hemi = lerp(half3(1, .738, .434), half3(.623, .823, 1), n.y * .5 + .5) * .452, env = lerp(half3(.86, .8, .7), half3(.62, .78, .95), n.y * .5 + .5) * .24;
                half3 r = c * (hemi + env + half3(1, .791, .521) * .748 * lit) + _Emit.rgb;
                float3 v = normalize(_WorldSpaceCameraPos - i.w); half f = pow(1 - saturate(dot(n, v)), 5); float3 h = normalize(v + l.direction);
                r += Sky(reflect(-v, n)) * (_Gloss * (.05 + .5 * f) + .02 * f) + _Gloss * _Gloss * pow(saturate(dot(n, h)), lerp(8, 220, _Gloss)) * 1.6 * l.shadowAttenuation;
                return half4(Haze(r, i.depth), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Travia.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            float4 vert (A i) : SV_POSITION
            {
                float3 p = i.p.xyz, n = i.n; Move(p, n); float4 o = TransformWorldToHClip(ApplyShadowBias(Bend(TransformObjectToWorld(p)), TransformObjectToWorldNormal(n), _LightDirection)); return ApplyShadowClamping(o);
            }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
