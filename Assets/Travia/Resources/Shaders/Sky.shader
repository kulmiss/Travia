// Three soft colours behind everything.
Shader "Travia/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "Queue"="Background" } ZWrite Off ZTest LEqual Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Travia.hlsl"
            struct V { float4 p : SV_POSITION; float y : TEXCOORD0; };
            V vert (float4 p : POSITION) { V o; o.p = float4(p.x, p.y * _ProjectionParams.x, UNITY_RAW_FAR_CLIP_VALUE, 1); o.y = p.y * .5 + .5; return o; }
            half4 frag (V i) : SV_Target { half3 t = half3(.0232, .314, .871), m = half3(.275, .645, 1), b = half3(.716, .888, 1); return half4(i.y > .5 ? lerp(m, t, i.y * 2 - 1) : lerp(b, m, i.y * 2), 1); }
            ENDHLSL
        }
    }
}
