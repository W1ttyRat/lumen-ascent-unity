// The flying crescent of light.
Shader "Lumen/FxWave"
{
    Properties { _Col("Colour", Vector) = (1,1,1,1) _T("T", Float) = 0 _K("K", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+11" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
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
                float x = abs(i.uv.x * 2 - 1), w = saturate(i.uv.y), n = fb(float2(i.uv.x * 9, w * 3 - T * 5)), st = vn(float2(i.uv.x * 46, w * 2 - T * 7)), tip = 1 - pow(x, 3), edge = exp(-pow((w - .9) / .055, 2)) * 2.4, body = pow(w, 2.4) * (.35 + 1.1 * n * st + .3 * n) * smoothstep(1, .93, w), I = (edge + body) * tip; clip(I - .004);
                float3 c = lerp(_Col.rgb, max(_Col.r, max(_Col.g, _Col.b)), clamp(edge * .33, 0, .7)); return half4(c * I * FogT(i.ws), min(I * .2, .5));
            }
            ENDHLSL
        }
    }
}
