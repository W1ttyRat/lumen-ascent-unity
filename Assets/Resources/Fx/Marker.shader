// The ring around the enemy that is locked on; drawn over everything.
Shader "Lumen/FxMarker" { SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+31" } Pass { Blend One One ZTest Always ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex V
#pragma fragment F
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A { float4 p:POSITION; float2 uv:TEXCOORD0; }; struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
O V(A i) { O o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; return o; }
half4 F(O i):SV_Target { float r = length(i.uv), a = atan2(i.uv.y, i.uv.x), ring = smoothstep(.12, .0, abs(r - .78)) * (.35 + .65 * step(.35, abs(sin(a * 2)))) + smoothstep(.1, 0., r); return half4(half3(.45, 1.3, 1.2) * ring, 0); }
ENDHLSL } } }
