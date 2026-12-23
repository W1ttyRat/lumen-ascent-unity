// Soft sheets of light and water of worlds 4 to 10: falling sand, flames, still water, the sea of stars, the dark sun, light through webs, magma, the storm and wormholes.
Shader "Lumen/Sheet"
{
    Properties { _Col("Colour", Vector) = (1,1,1,1) _Edge("Edge of the flame", Vector) = (1,.3,0,1) _Size("Waves across", Vector) = (10,10,0,0) _Glint("Glint", Float) = .5 _K("Strength", Float) = 0 _Slice("Turn", Float) = 0 [HideInInspector] _Src("", Float) = 5 [HideInInspector] _Dst("", Float) = 10 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off ZWrite Off Blend [_Src] [_Dst], Zero One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _WATER _SAND _FLAME _NEBULA _DARKSUN _SHAFT _STRUM _MAGMA _STORM _HOLE
            #include "Lumen.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Col, _Edge, _Size; float _Glint, _K, _Slice, _Src, _Dst; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(Attributes v) { V o; o.uv = v.uv; o.ws = TransformObjectToWorld(v.positionOS.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f *= f * (3 - 2 * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + 1), f.x), f.y); }
            float f3(float2 p) { return n(p) * .55 + n(p * 2.1 + 3) * .3 + n(p * 4.3 + 9) * .15; }
            half4 frag(V i) : SV_Target
            {
                float T = _Time.y, D = distance(i.ws, _WorldSpaceCameraPos); float2 U = i.uv, p = U * 2 - 1; float3 C = _Col.rgb; float r = length(p); float4 o;
                #if defined(_SAND)
                float f = f3(float2(U.x * 9, U.y * 2.5 + T * 1.9)), e = smoothstep(0, .18, U.x) * smoothstep(1, .82, U.x); o = float4(C * (.75 + .5 * f), smoothstep(.32, .7, f) * e * .85);
                #elif defined(_FLAME)
                float f = f3(float2(U.x * 3, U.y * 2.2 - T * 1.8)), w = (1 - U.y) * .75 * sqrt(saturate(U.y * 6)), a = smoothstep(0, .5, w - abs(p.x + (f - .5) * .9 * U.y) + f * .25 - .1) * (1 - U.y); o = float4(lerp(_Edge.rgb, C, a) * a * 2.2, 1);
                #elif defined(_NEBULA)
                p = (U - .5) * 22; r = length(p); float a = f3(p * .8 + float2(T * .02, 0) + f3(p * .5 - T * .015) * 2.2), b = f3(p * 2 + a * 2 - T * .03), st = step(.985, h(floor(p * 26))) * h(floor(p * 26) + 7); o = float4((lerp(float3(.02, .01, .07), C, smoothstep(.35, .85, a)) + float3(.1, .3, .6) * smoothstep(.55, .9, b) * .5 + st * float3(.8, .9, 1.2) * (1 - a)) * .75, smoothstep(11, 6, r));
                #elif defined(_DARKSUN)
                float a = atan2(p.y, p.x), rays = f3(float2(a * 3, r * 3 - T * .08)) * .6 + f3(float2(a * 9, r * 5 - T * .12)) * .4, ring = exp(-abs(r - .43) * 34) * 2.2, cor = smoothstep(1, .42, r) * pow(rays, 1.6) * 1.6 * step(.42, r); o = float4(C * (ring + cor) + float3(.7, .6, 1) * exp(-abs(r - .425) * 90) * 1.6, max(smoothstep(.43, .42, r), saturate(ring + cor)));
                #elif defined(_SHAFT)
                float a = U.x * 6.2832; float2 q = float2(cos(a), sin(a)); float k = smoothstep(.12, .5, f3(q * 2.6 + float2(T * .02, 0)) * f3(q * 7 + T * .03)) * smoothstep(0, .5, U.y) * smoothstep(1, .86, U.y) * smoothstep(4, 26, D); o = float4(C * k, k * .16);
                #elif defined(_STRUM)
                float a = atan2(-p.x, -p.y) - _Slice, s = smoothstep(-.02, .02, cos(a * 4) - .72), w = smoothstep(.55, 1, sin(r * 90 - T * 60)) + smoothstep(.96, 1, cos(a * 32)); o = float4(C * (w * .7 + .25), s * _K * smoothstep(1, .9, r));
                #elif defined(_MAGMA)
                p = (U - .5) * 110; float a = f3(p * .5 + float2(T * .03, T * .02) + f3(p * .35 - T * .02) * 1.8), c = f3(p * 1.4 + a * 2 + T * .04), k = smoothstep(.5, .58, a) * smoothstep(.75, .4, c); o = float4(lerp(float3(.018, .012, .018), C, k) + float3(1, .75, .3) * pow(k, 3) * .7, 1);
                #elif defined(_STORM)
                r = length(p * float2(1, 1.15)); float a = atan2(p.y, p.x), s = f3(float2(cos(a + r * 3 - T * .05), sin(a + r * 3 - T * .05)) * 2.2 + float2(0, r * 4 - T * .1)), eye = smoothstep(.16, .24, r) * smoothstep(1, .3, r), fl = step(.93, h(float2(floor(T * 3), 3))) * smoothstep(.55, .75, s) * .8; o = float4(C * pow(s, 1.5) * 2.2 * eye + float3(1, .8, .5) * exp(-abs(r - .2) * 26) * .7 + fl * float3(.7, .75, 1) * eye, saturate(eye * (.25 + s)));
                #elif defined(_HOLE)
                clip(1 - r); float a = atan2(p.y, p.x), s = .5 + .5 * sin(a * 3 + log(r + .02) * 7 + T * 5), t = .5 + .5 * sin(a * 7 - log(r + .02) * 11 + T * 8), ring = exp(-abs(r - .62) * 9), hole = smoothstep(.56, .38, r); float3 c = (float3(.45, .16, 1.6) * s + float3(.1, .7, 1.1) * t * .6) * ring * 2.4 + float3(1, .8, 1.8) * exp(-abs(r - .55) * 40) * 1.6; o = float4(c * (1 - hole * .95), max(hole, saturate(ring * (.35 + .65 * s))) * smoothstep(1, .8, r) * _K);
                #else
                p = U * _Size.xy; float a = f3(p + float2(T * .05, T * .03)), b = f3(p * 2.3 - float2(T * .07, -T * .04) + a); float3 v = normalize(_WorldSpaceCameraPos - i.ws), nn = normalize(float3((a - .5) * .25, 1, (b - .5) * .25)), sky = SAMPLE_TEXTURECUBE_LOD(_LumenEnv, sampler_LumenEnv, reflect(-v, nn), 1).rgb; o = float4(lerp(C * (.55 + .7 * a) + lerp(C, float3(.8, .85, .9), .5) * smoothstep(.6, .95, b) * _Glint, sky, .55 * pow(1 - saturate(dot(v, nn)), 3)), .94); o.rgb = Fog(o.rgb, i.ws, 1);
                #endif
                return max(o, 0);
            }
            ENDHLSL
        }
    }
}
