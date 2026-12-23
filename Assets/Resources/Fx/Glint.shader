// A small star that winks over a forgotten sack.
Shader "Lumen/FxGlint" { SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+9" } Pass { Blend One One ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex V
#pragma fragment F
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A { float4 p:POSITION; float2 uv:TEXCOORD0; }; struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
O V(A i) { O o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; return o; }
half4 F(O i):SV_Target { float2 q = abs(i.uv); float a = saturate(1 - length(i.uv)), s = saturate(.03 / (q.x + .02) - .03) * a + saturate(.03 / (q.y + .02) - .03) * a; return half4(half3(2.4, 1.6, .55) * (s * a * .8 + pow(a, 6)), 0); }
ENDHLSL } } }
