// A burning ball.
Shader "Lumen/FxBall"
{
    Properties { _Col("Colour", Vector) = (1,1,1,1) _T("T", Float) = 0 _K("K", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+0" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Assets/Shaders/Fx.hlsl"

            CBUFFER_START(UnityPerMaterial) float4 _Col; float _T, _K; CBUFFER_END 
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 l : TEXCOORD2; float3 uv : TEXCOORD3; };
            V vert(float4 pos : POSITION, float3 n : NORMAL, float3 uv : TEXCOORD0) { V o; o.l = pos.xyz; float t0 = _FxTime; pos.xyz *= 1 + .12 * sin(pos.x * 9 + t0 * 13) * sin(pos.y * 8 - t0 * 11) * sin(pos.z * 7 + t0 * 9); o.ws = TransformObjectToWorld(pos.xyz); o.n = TransformObjectToWorldNormal(n); o.uv = uv; o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.ws); float nv = abs(dot(normalize(i.n), v)), T = _FxTime;
                float n = fb(i.l.xy * 7 + float2(i.l.z * 5, T * 2.6)), k = nv, h = saturate(n * 1.25 - .25 + k * .45); float3 c = lerp(_Col.rgb * .22, _Col.rgb, smoothstep(.15, .6, h)); c = lerp(c, float3(1.15, .95, .6) * max(_Col.r, max(_Col.g, _Col.b)), smoothstep(.62, 1, h)); float4 fg = FogMix(i.ws); return half4(lerp(c, fg.rgb, fg.a), 1);
            }
            ENDHLSL
        }
    }
}
