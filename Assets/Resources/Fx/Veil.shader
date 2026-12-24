// The light between the stones that close the arena.
Shader "Lumen/FxVeil"
{
    Properties { _Col("Colour", Vector) = (1,1,1,1) _T("T", Float) = 0 _K("K", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+6" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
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
            V vert(float4 pos : POSITION, float3 n : NORMAL, float3 uv : TEXCOORD0) { V o; o.l = pos.xyz;  o.ws = TransformObjectToWorld(pos.xyz); o.n = TransformObjectToWorldNormal(n); o.uv = uv; o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.ws); float nv = abs(dot(normalize(i.n), v)), T = _FxTime;
                float x = i.uv.x * 6.2832, close = smoothstep(1.5, 9, i.cs.w), w = .5 + .25 * sin(x * 23 + T * .9) + .25 * sin(x * 41 - T * 1.3 + i.uv.y * 4), a = pow(max(1 - i.uv.y, 0), 1.8) * (.12 + .38 * w) * close * _K * Soft(i.cs, .5); return half4(_Col.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
