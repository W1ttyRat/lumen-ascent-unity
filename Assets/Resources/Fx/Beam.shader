// A column of light: beacons, the quest marks and the finishing blow.
Shader "Lumen/FxBeam"
{
    Properties { _Col("Colour", Vector) = (1,1,1,1) _T("T", Float) = 0 _K("K", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+7" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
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
                float h = saturate(i.uv.y), n = fb(float2(i.uv.x * 14, h * 2 - T * .35)), st = vn(float2(i.uv.x * 42, h * .8 - T * .6)), side = pow(nv + 1e-5, 1.6), I = side * (.2 + .7 * n * st + .25 * n) * pow(1 - h, 1.7) * smoothstep(0, .03, h) * _K; clip(I - .002); return half4(_Col.rgb * I * FogT(i.ws), I * .08);
            }
            ENDHLSL
        }
    }
}
