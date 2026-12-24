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
    if (_Kind < .5) // a blade: dark metal with a bevel, a bright edge, and light that runs through it like water
    {
        float ax = abs(l.x), side = saturate(1 - nv * nv), flow = fb(float2(l.x * 9 + 3, l.y * 5 + T * 2.2)), vein = pow(saturate(1 - abs(flow - .5) * 7), 2), full = smoothstep(.02, .004, ax) * smoothstep(.05, .2, l.y), glint = exp(-70 * pow(frac(l.y * .55 + l.x * .5 + T * .55) - .5, 2)), fres = pow(side, 1.5);
        float3 steel = lerp(float3(.10, .12, .16), float3(.62, .68, .78), saturate(.25 + .55 * dot(normalize(i.n), normalize(float3(.4, .8, .3))) + fres * .6)) * (.8 + .3 * vn(float2(l.x * 60, l.y * 6)));
        float3 o = steel * .8 + C * (vein * 2.6 + fres * 1.5 + full * 3.4 + (1 - saturate(l.y)) * .5) + lerp(C, 1, .75) * glint * 1.3 * (.3 + fres); return half4(o * _K, _K);
    }
    if (_Kind < 1.5) { float r = length(l.xz), a = atan2(l.z, l.x), w = .008; clip(1 - r); float k = smoothstep(w * 2, w, abs(r - .96)) + smoothstep(w * 2, w, abs(r - .8)) + smoothstep(w * 2, w, abs(r - .42)), b = a + T * .6 + 20; k += step(.83, r) * step(r, .93) * step(.45, frac(b * 30 / 6.2832)) * step(.3, frac(b * 7 / 6.2832)) * .8; for (int j = 0; j < 2; j++) { float m = a - T * (j ? -.4 : .4) + 62.832; m = m - 2.0944 * floor(m / 2.0944) - 1.0472; k += smoothstep(w * 2, w, abs(r * cos(m) - .4)) * step(r, .8); } return half4(C * (k * 2.4 + pow(1 - r, 2) * .8) * _K, 0); }
    if (_Kind < 2.5) // a column: strands of light that rush down inside a soft glow, frayed at the rim
    {
        float a = atan2(l.z, l.x), y = saturate(l.y), n1 = fb(float2(a * 3.2, y * 5 + T * 3.2)), n2 = fb(float2(a * 5.5 + 9, y * 12 + T * 6)), strand = pow(saturate(n2 * 1.45), 4), f = pow(nv, 1 + n1 * 2.2), ends = saturate(1 - y) * smoothstep(0, .015, y + .01);
        float body = smoothstep(.25, .7, n1); return half4((C * (body * .75 + .05) + lerp(C, 1, .6) * strand * 1.7 + lerp(C, 1, .5) * pow(nv, 14) * .45) * f * f * ends * 1.1 * _K, 0);
    }
    if (_Kind < 3.5) { float r = length(l.xz), a = atan2(l.z, l.x), n = fb(float2(a * 3.5 + 8, r * 5 - T * 2)), n2 = fb(float2(a * 11, r * 9 + T)), e = smoothstep(.7, .985, r) * smoothstep(1, .985, r); return half4((lerp(C, 1, .45) * pow(e, 3) * 1.6 + C * e * pow(saturate(n * 1.35), 2) * 1.5 + lerp(C, 1, .3) * e * pow(n2, 5) * 5) * _K, 0); }
    float y = l.y * 2 - 1, n = fb(float2(l.y * 9, T * 1.5)), w = (1 - y * y) * .013, d = abs(l.x + (n - .5) * .004) / max(w, .0001), core = smoothstep(.28, .06, d), halo = exp(-d * d * 5); return half4((core * 4.2 + C * halo * (.8 + 1.4 * n)) * _K, 0);
}
ENDHLSL } } }
