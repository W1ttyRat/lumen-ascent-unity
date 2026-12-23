// The ribbon of light behind a swinging weapon. uv is age, place across the blade, strength.
Shader "Lumen/FxTrail"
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
                float age = saturate(i.uv.x), w = saturate(i.uv.y), f = 1 - age, n = fb(float2(w * 9, age * 2.2 - T * .7)), st = vn(float2(w * 38, age * 3)), edge = smoothstep(1, .965, w), body = pow(w, 2.1) * (.28 + .8 * n * (.4 + .9 * st)), core = exp(-pow((w - .93) / .05, 2)) * 1.7 * f, er = smoothstep(age * .95 - .12, age * .95 + .3, n * .6 + w * .5);
                float I = (body * 1.25 + core) * edge * pow(f, 1.4) * er * i.uv.z; clip(I - .003); float3 c = lerp(_Col.rgb, max(_Col.r, max(_Col.g, _Col.b)), clamp(core * .42, 0, .62)); return half4(c * I * FogT(i.ws), min(I * .22, .4));
            }
            ENDHLSL
        }
    }
}
