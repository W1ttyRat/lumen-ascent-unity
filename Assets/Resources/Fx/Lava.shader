// A puddle of lava on the floor of the boss arena.
Shader "Lumen/FxLava" { Properties { _K("K", Float) = 0 _Seed("Seed", Float) = 0 } SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" } Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -4, -4
HLSLPROGRAM
#pragma target 4.5
#pragma vertex V
#pragma fragment F
#include "Assets/Shaders/Fx.hlsl"
CBUFFER_START(UnityPerMaterial) float _K, _Seed; CBUFFER_END struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
O V(float4 p:POSITION, float2 uv:TEXCOORD0) { O o; o.p = TransformObjectToHClip(p.xyz); o.uv = uv * 2 - 1; return o; }
float h(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); } float n(float2 p) { float2 i = floor(p), f = frac(p); f *= f * (3 - 2 * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + 1), f.x), f.y); }
half4 F(O i):SV_Target
{
    float T = _FxTime; float2 q = i.uv * 3 + _Seed; float r = length(i.uv) * 1.17 + (n(q * .8) - .5) * .34, a = 1 - smoothstep(_K * .8, _K * .86, r); clip(a - .01);
    float c = n(q * 1.4 + float2(T * .35, -T * .2) + n(q * 2 + T * .25) * 1.6), rim = smoothstep(_K * .55, _K * .82, r), hot = smoothstep(.3, .75, c) * (1 - rim * .85);
    float3 col = lerp(float3(.025, .006, .003), lerp(float3(.42, .035, .002), float3(1, .27, .02), hot * hot), saturate(hot + .28 * (1 - rim))); return half4(col * 2.2 * (.9 + .15 * sin(T * 3 + _Seed)), a);
}
ENDHLSL } } }
