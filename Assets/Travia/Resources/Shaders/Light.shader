// See-through things without shadows: the ring around the next level, the glass helmet and confetti.
Shader "Travia/Light"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1) _Gloss ("Gloss", Range(0,1)) = 0 _UseVertex ("Colours of the model", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Travia.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR0; float3 n : TEXCOORD0; float3 w : TEXCOORD1; };
            V vert (A i) { V o; o.w = Bend(TransformObjectToWorld(i.p.xyz)); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.c = _Color * lerp(half4(1, 1, 1, 1), half4(pow(max(i.c.rgb, .0001), 2.2), i.c.a), _UseVertex); return o; }
            half4 frag (V i) : SV_Target { half4 c = i.c; if (_Gloss > 0) { float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.w); half f = pow(1 - saturate(abs(dot(n, v))), 3); c.a = saturate(c.a + f * _Gloss + pow(saturate(dot(n, normalize(v + float3(.49, .71, -.49)))), 90) * .8); } return c; }
            ENDHLSL
        }
    }
}
