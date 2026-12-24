// The light in the gates to the depths: a deep whirl, drawn differently in every world.
Shader "Lumen/FxPortal" { Properties { _Col("Colour", Vector) = (1,1,1,1) _Col2("Second colour", Vector) = (1,1,1,1) _Size("Size", Vector) = (1,1,1,1) _K("K", Float) = 0 _Style("Style", Int) = 1 } SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+4" } Pass { Blend One OneMinusSrcAlpha ZWrite Off Cull Off
HLSLPROGRAM
#pragma target 4.5
#pragma vertex V
#pragma fragment F
#include "Assets/Shaders/Fx.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _Col, _Col2, _Size; float _K; int _Style; CBUFFER_END struct O { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; };
O V(float4 p:POSITION, float2 uv:TEXCOORD0) { O o; o.ws = TransformObjectToWorld(p.xyz); o.p = TransformWorldToHClip(o.ws); o.uv = uv; return o; }
float2 h2(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }
float2 cells(float2 p, float T) { float2 c = floor(p), f = p - c; float a = 9, b = 9; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = float2(x, y), o = h2(c + g); o = .5 + .4 * sin(T + 6.28 * o); float d = length(g + o - f); if (d < a) { b = a; a = d; } else if (d < b) b = d; } return float2(a, b - a); }
half4 F(O i):SV_Target
{
    float T = _FxTime; float2 p = (i.uv - .5) * _Size.xy, m = p + float2(0, .25); float r = length(m), an = atan2(m.y, m.x), w = _Size.x * .5, h = _Size.y * .5; int s = _Style;
    float edge = min(w - abs(p.x), min(h - abs(p.y), h - abs(p.y))); float2 q = float2(p.x, max(0, p.y - (h - w))); float arch = min(w - length(q), p.y + h); if (s == 3 || s == 5 || s == 6 || s == 9 || s == 10) edge = arch; if (s == 2) edge = min(edge, (h - p.y) * .72 - abs(p.x) * .62 + 1.1);
    float sw = fb(float2(an * 1.6 + r * .9 - T * .5, r * 1.1 - T * .6)), sw2 = fb(float2(an * 3.2 - r * 1.4 + T * .35, r * 2 - T * .9)), a = 0, b = 0; // a: the first colour, b: the second
    float arms = pow(.5 + .5 * sin(an * 3 + r * 2.4 - T * 1.7 + sw * 4), 3) * smoothstep(3.4, .4, r);
    if (s == 1) { a = arms * .7 + pow(sw, 2) * .9; b = smoothstep(.9, 1, vn(float2(p.x * 7, p.y * 7 - T * 2))) * 1.6; }
    else if (s == 2) { float2 c = cells(p * 1.1 + sw * .3, T * .25); a = smoothstep(.09, 0, c.y) * 1.2 + (1 - c.x) * .35; b = pow(sw2, 4) * .5; }
    else if (s == 3) { float f = fb(float2(p.x * 1.6 + sw, p.y * .8 - T * 1.1)); a = smoothstep(.45, .75, f) * 1.4; b = smoothstep(.35, .55, f) * .9 + .15; }
    else if (s == 4) { float ray = pow(.5 + .5 * cos(an * 16 + sin(T * .5) * 2), 6) * smoothstep(3.6, .6, r); a = ray * .9 + lineK(r - 1.15, .09) * 1.6 + smoothstep(1.1, .2, r) * .7; b = pow(sw, 2) * .7 + lineK(r - 1.6, .05); }
    else if (s == 5) { float2 g = floor(p * 5), o = h2(g); float st = smoothstep(.16, 0, length(frac(p * 5) - .25 - o * .5)) * step(.72, o.x) * (.6 + .4 * sin(T * 3 + o.y * 20)); a = arms * .8 + st * 2.2 + sw2 * .25; b = lineK(r - 1.7 - .1 * sin(T), .03) * 1.4 + lineK(abs(m.x * .5 + m.y) - .02, .02) * .5 + smoothstep(.5, 0, r) * 1.8; }
    else if (s == 6) { float2 c = cells(p * 1.5, T * .4); a = smoothstep(.12, 0, c.y) * .9 + pow(saturate(1 - c.x), 3) * 1.2; b = pow(sw, 3) * .9; }
    else if (s == 7) { a = pow(sw, 2) * .5; for (int k = 0; k < 4; k++) { float t = floor(T * 5 + k * 1.7); float x = (h2(float2(t, k)).x - .5) * _Size.x * .8 + (fb(float2(p.y * 1.3 + t * 3, k * 9)) - .5) * 2.4; a += lineK(p.x - x, .045) * (1 - frac(T * 5 + k * 1.7)) * 2.6; } b = arms * .35; }
    else if (s == 8) { float rp = sin(r * 7 - T * 2.6 + sw * 1.5); a = pow(.5 + .5 * rp, 4) * smoothstep(3.8, .5, r) + .2; b = pow(sw2, 3) * .8; }
    else if (s == 9) { float2 g = p * float2(3.4, 2.6) + float2(0, T * .5 * (1 + frac(floor(p.x * 3.4) * .37))); float2 c = floor(g), f = frac(g); float on = step(.45, h2(c).x), l = max(smoothstep(.08, 0, abs(f.x - .25 - .5 * h2(c + 3).x)), max(smoothstep(.08, 0, abs(f.y - .3)), smoothstep(.08, 0, abs(f.y - .7)) * step(.5, h2(c + 7).y))) * step(.15, f.x) * step(f.x, .85) * step(.15, f.y) * step(f.y, .85); b = on * l * 1.3; a = arms * .6 + pow(sw, 2) * .6; }
    else { float g = pow(.5 + .5 * sin(an * 2 + log(r + .2) * 7 - T * 3 + sw * 2), 2); a = g * .9 * smoothstep(3.8, .3, r); float t = floor(T * 4); a += lineK(p.x - (h2(float2(t, 2)).x - .5) * 3 - (fb(float2(p.y * 1.4 + t, 4)) - .5) * 2.4, .04) * 2 * step(.6, h2(float2(t, 5)).y); b = pow(sw2, 3) * 1.1; }
    float in_ = smoothstep(0, .12, edge), rim = exp(-max(edge, 0) * 3.2) * in_; float3 c = _Col.rgb * (a + rim * 1.5 + .06) + _Col2.rgb * (b * .9 + rim * rim * .5); float o = in_ * _K; return half4(c * o * FogT(i.ws) * 1.15, o * (.88 - .25 * rim) * lerp(.35, 1, _K));
}
ENDHLSL } } }
