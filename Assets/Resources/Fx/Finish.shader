// The light shapes of an execution: blades (0), seals on the ground (1), a column (2), rings (3) and cuts in the air (4).
Shader "Lumen/FxFinish" { Properties { _Col("Colour", Vector) = (1,1,1,1) _K("K", Float) = 0 _T("T", Float) = 0 _Kind("Kind", Float) = 0 } SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" } Pass { Blend One OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex V
#pragma fragment F
#include "Assets/Shaders/Fx.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _Col; float _K, _T, _Kind; CBUFFER_END struct O { float4 p:SV_POSITION; float3 l:TEXCOORD0, n:TEXCOORD1, w:TEXCOORD2; };
O V(float4 p:POSITION, float3 n:NORMAL) { O o; o.l = p.xyz; o.w = TransformObjectToWorld(p.xyz); o.n = TransformObjectToWorldNormal(n); o.p = TransformWorldToHClip(o.w); return o; }
half4 F(O i):SV_Target
{
    float3 v = normalize(_WorldSpaceCameraPos - i.w), C = _Col.rgb, l = i.l; float nv = abs(dot(normalize(i.n), v)), T = _T;
    if (_Kind < .5) { float rim = pow(1 - nv, 1.6), pulse = exp(-40 * pow(frac(l.y * .7 + T * .9) - .5, 2)), core = smoothstep(.03, 0, abs(l.x)), a = _K * (.8 + .2 * rim); return half4((C * (1.6 + 2 * rim) + lerp(C, 1, .6) * (core * 2.6 + pulse * 2.5) + (1 - l.y) * C) * a, a); }
    if (_Kind < 1.5) { float r = length(l.xz), a = atan2(l.z, l.x), w = .008; clip(1 - r); float k = smoothstep(w * 2, w, abs(r - .96)) + smoothstep(w * 2, w, abs(r - .8)) + smoothstep(w * 2, w, abs(r - .42)), b = a + T * .6 + 20; k += step(.83, r) * step(r, .93) * step(.45, frac(b * 30 / 6.2832)) * step(.3, frac(b * 7 / 6.2832)) * .8; for (int j = 0; j < 2; j++) { float m = a - T * (j ? -.4 : .4) + 62.832; m = m - 2.0944 * floor(m / 2.0944) - 1.0472; k += smoothstep(w * 2, w, abs(r * cos(m) - .4)) * step(r, .8); } return half4(C * (k * 2.4 + pow(1 - r, 2) * .8) * _K, 0); }
    if (_Kind < 2.5) { float f = pow(nv, 1.5), s = .7 + .3 * sin(atan2(l.z, l.x) * 9 + l.y * 20 - T * 16); return half4(lerp(C, 1, f * .6) * f * s * saturate(1 - l.y) * 2.2 * _K, 0); }
    if (_Kind < 3.5) { float r = length(l.xz); return half4(lerp(C, 1, .35) * smoothstep(.7, 1, r) * 2 * _K, 0); }
    float y = l.y * 2 - 1, w = (1 - y * y) * .013, d = abs(l.x) / max(w, .0001); return half4(lerp(C, 1, smoothstep(.55, .1, d)) * smoothstep(1, .2, d) * 3 * _K, 0);
}
ENDHLSL } } }
