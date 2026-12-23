// The woven light that seals a wall until the hermit has their flowers.
Shader "Lumen/FxGate" { Properties { _Col("Colour", Vector) = (1,1,1,1) _Size("Size", Vector) = (1,1,1,1) _K("K", Float) = 0 } SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" } Pass { Blend One OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex V
#pragma fragment F
#include "Assets/Shaders/Fx.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _Col, _Size; float _K; CBUFFER_END struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
O V(float4 p:POSITION, float2 uv:TEXCOORD0) { O o; o.p = TransformObjectToHClip(p.xyz); o.uv = uv; return o; }
half4 F(O i):SV_Target
{
    float2 p = i.uv * _Size.xy; float w = 0, T = _FxTime; for (int k = 0; k < 4; k++) { float2 r = p * (.8 + k * .35) + float2(sin(p.y * 1.1 + T * .3 + k * 2), cos(p.x * 1.3 - T * .25 + k)) * .5, g = abs(frac(r) - .5); w += smoothstep(.085, 0, min(g.x, g.y)) * (.55 - .1 * k); }
    float2 e = min(i.uv, 1 - i.uv) * float2(5, 8); float a = saturate(min(e.x, e.y)) * _K * (.55 + .15 * sin(T * 1.6)); return half4(_Col.rgb * (w * 1.5 + .18) * a, a * .5);
}
ENDHLSL } } }
