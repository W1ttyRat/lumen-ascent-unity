// A glowing line, brightest along its middle: the bolts of a lightning weapon.
Shader "Lumen/FxLine" { Properties { _Col("Colour", Vector) = (1,1,1,1) } SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" } Pass { Blend One One ZWrite Off Cull Off
HLSLPROGRAM
#pragma vertex V
#pragma fragment F
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _Col; CBUFFER_END struct A { float4 p:POSITION; float2 uv:TEXCOORD0; }; struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
O V(A i) { O o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
half4 F(O i):SV_Target { float a = 1 - abs(i.uv.y * 2 - 1); return half4(_Col.rgb * a * a + pow(a, 6) * _Col.a, 0); }
ENDHLSL } } }
