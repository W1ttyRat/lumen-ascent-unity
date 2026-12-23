// The health bars over enemies, all in one draw call.
Shader "Lumen/FxBars" { SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" } Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex V
#pragma fragment F
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct Bar { float4 pos, d; }; StructuredBuffer<Bar> _Bars; // pos.xyz, opacity | life, life a moment ago, elite, 0
struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; nointerpolation float4 d:TEXCOORD1; nointerpolation float a:TEXCOORD2; };
static const float2 Q[6] = { float2(0,0), float2(0,1), float2(1,0), float2(1,0), float2(0,1), float2(1,1) };
O V(uint v:SV_VertexID, uint n:SV_InstanceID) { Bar b = _Bars[n]; O o; o.uv = Q[v]; o.d = b.d; o.a = b.pos.w; float2 s = float2(b.d.z > .5 ? 1.35 : 1, .13); float3 mv = mul(UNITY_MATRIX_V, float4(b.pos.xyz, 1)).xyz; mv.xy += (o.uv - .5) * s * clamp(-mv.z / 11, .85, 1.9); mv.z += .35; o.p = mul(UNITY_MATRIX_P, float4(mv, 1)); return o; }
half4 F(O i):SV_Target
{
    float2 S = float2(i.d.z > .5 ? 1.35 : 1, .13), p = i.uv * S, q = min(p, S - p); float b = .02; float3 c;
    if (min(q.x, q.y) < b) c = i.d.z > .5 ? float3(.55, .36, .08) : .01; else { float x = (p.x - b) / (S.x - 2 * b), sh = .65 + .5 * smoothstep(0, .13, p.y); c = x < i.d.x ? float3(.62, .035, .03) * sh : x < i.d.y ? float3(.9, .62, .3) : float3(.025, .02, .02); }
    return half4(c, i.a * .92);
}
ENDHLSL } } }
