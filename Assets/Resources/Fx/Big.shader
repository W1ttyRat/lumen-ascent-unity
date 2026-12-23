// The large effects of the bosses of worlds 4 to 10, one look per _Mode: 0 breath, 1 dust devil, 2 and 3 star beam, 4 and 5 black hole, 6 web, 7 venom, 8 shadow, 9 egg, 10 planet, 11 its ring, 12 fire ball, 13 its glow, 14 what holds a hero still, 15 plain thread.
Shader "Lumen/FxBig"
{
    Properties { [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0 _ZWrite("ZWrite", Float) = 0 _Mode("Mode", Float) = 0 _K("K", Float) = 0 _Seed("Seed", Float) = 0 _Drop("Drop", Float) = 0 _Kind("Kind", Float) = 0 _Col("Colour", Vector) = (1,1,1,1) _A("A", Vector) = (0,0,0,0) _B("B", Vector) = (0,0,0,0) _C("C", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha Cull [_Cull] ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Assets/Shaders/Fx.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Mode, _Cull, _ZWrite, _K, _Seed, _Drop, _Kind; float4 _Col, _A, _B, _C; CBUFFER_END
            struct I { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 s : TEXCOORD1; };
            struct O { float4 cs : SV_POSITION; float3 o : TEXCOORD0; float3 n : TEXCOORD1; float3 v : TEXCOORD2; float4 u : TEXCOORD3; };
            float h(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float ns(float2 p) { float2 i = floor(p), f = frac(p); f *= f * (3 - 2 * f); return lerp(lerp(h(i), h(i + float2(1, 0)), f.x), lerp(h(i + float2(0, 1)), h(i + 1), f.x), f.y); }
            float fbm(float2 p) { return ns(p) * .55 + ns(p * 2.1 + 3.7) * .3 + ns(p * 4.3 + 9.1) * .15; }
            O vert(I i)
            {
                O o; float T = _FxTime; float3 p = i.p; o.o = p; o.u = float4(i.uv, 1, 0); float3 ws;
                if (_Mode == 0)
                {
                    float ph = frac(i.s.x + T * (.5 + .3 * i.s.y)), d = ph * _A.x, a = (i.s.z * 2 - 1) * _A.y * .95, low = step(.55, i.s.w), s = lerp(.45, 2.1, sqrt(ph)) * (.8 + .5 * i.s.y);
                    float3 c = float3(sin(a) * d, lerp(0, -_Drop + s * .45, low > .5 ? sqrt(ph) : ph) + (1 - low) * ph * .9, cos(a) * d); float3 mv = ToView(TransformObjectToWorld(c)); float w = T * (i.s.w - .5) * 1.4 + i.s.y * 6; float2 q = float2(cos(w) * i.p.x + sin(w) * i.p.y, -sin(w) * i.p.x + cos(w) * i.p.y);
                    mv.xy += q * s; o.o = float3(i.p.xy, i.s.x * 17); o.u.z = smoothstep(0, .08, ph) * (1 - smoothstep(.72, 1, ph)) * smoothstep(.5, 2.6, -mv.z); o.n = o.v = float3(0, 0, 1); o.cs = FromView(mv); return o;
                }
                if (_Mode == 4) { float3 mv = ToView(TransformObjectToWorld(float3(0, 0, 0))); mv.xy += i.p.xy * 2.6 * _K; o.n = o.v = float3(0, 0, 1); o.cs = FromView(mv); return o; }
                if (_Mode == 1) { p.x += sin(T * 2.3 + _Seed * 9 + p.y * 1.1) * .088 * p.y; p.z += cos(T * 1.9 + _Seed * 9 + p.y * 1.3) * .08 * p.y; }
                else if (_Mode == 9) p *= 1 + .05 * sin((T + _Seed) * (6 + 14 * _K) + p.y * 5) * (.4 + _K);
                else if (_Mode == 12 || _Mode == 13) p *= 1 + (_Mode == 12 ? .1 : .22) * (sin(i.p.x * 7 + T * 5) * sin(i.p.y * 6 - T * 7) * sin(i.p.z * 8 + T * 4));
                else if (_Mode == 14) p.xz *= 1 + .05 * sin(p.y * 19 + atan2(p.z, p.x) * 3);
                ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(i.n); o.v = _WorldSpaceCameraPos - ws; o.cs = TransformWorldToHClip(ws); return o;
            }
            half4 A(float3 c, float a) { a = saturate(a); return half4(c * a, a); }
            half4 frag(O i) : SV_Target
            {
                float T = _FxTime; float3 p = i.o, N = normalize(i.n), V = normalize(i.v); float f = abs(dot(N, V)); float3 C = _Col.rgb;
                if (_Mode == 0) { float r = length(p.xy), q = fbm(p.xy * 1.7 + p.z + float2(0, -T * .5)), a = smoothstep(1, .15, r + (q - .5) * .9) * i.u.z * _K * .5 * Soft(i.cs, .4); clip(a - .004); return A(C * (.7 + .65 * q), a); }
                if (_Mode == 1)
                {
                    float x = i.u.x * 6.2832, y = i.u.y, t = T + _Seed * 9; float2 c = float2(cos(x + t * 7 - y * 5), sin(x + t * 7 - y * 5)); float q = fbm(c * 2.2 + float2(y * 5 - t * 1.5, y * 3)), band = .5 + .5 * sin(x * 2 + t * 9 - y * 16);
                    float a = smoothstep(.3, .75, q * .75 + band * .35) * (1 - smoothstep(.7, 1, y)) * smoothstep(0, .06, y) * (.35 + .65 * f) * _K * .85; clip(a - .005); return A(C * (.55 + .8 * q), a);
                }
                if (_Mode == 2 || _Mode == 3) { float q = .7 + .3 * sin(i.u.y * 90 + T * 40) * ns(float2(i.u.y * 30 + T * 22, T * 6)); return half4((_Mode == 3 ? float3(1.8, 1.7, 2.1) : C * pow(f, 2.2) * 1.3) * q * _K, 0); }
                if (_Mode == 4)
                {
                    float r = length(p.xy), a = atan2(p.y, p.x), disc = smoothstep(.36, .34, r), ring = exp(-pow((r - .39) * 26, 2)) * 2.4, sw = fbm(float2(a * 2 + log(r + .02) * 5 + T * 3, r * 4)) * smoothstep(1, .45, r) * smoothstep(.33, .42, r);
                    float2 q = p.xy; q.y *= 4.5; float bar = exp(-pow(length(q) - .8, 2) * 18) * .9 * (1 - disc * step(0, p.y)); float3 c = lerp(C, 1, .35) * ring + C * sw * 1.6 + lerp(C, float3(1, .9, 1), .4) * bar; c *= smoothstep(1, .72, r); return half4(c, max(disc, saturate(max(max(c.r, c.g), c.b)) * .5));
                }
                if (_Mode == 5) { float r = length(p.xz); clip(1 - r); float a = atan2(p.z, p.x), s = .5 + .5 * sin(a * 5 + log(r + .03) * 7 + T * 6), q = fbm(float2(a * 2.5 + log(r + .03) * 4 + T * 2, r * 5 + T)); return half4(C * pow(s * q * 1.5, 2) * smoothstep(1, .55, r) * _K * 1.5, 0); }
                if (_Mode == 6)
                {
                    float r = length(p.xz), a = atan2(p.z, p.x) + _Seed, s = a * 11 / 6.2832, q = abs(frac(s) - .5), w = .8 + .35 * ns(float2(floor(s) * 3.7 + _Seed, 1)), spoke = smoothstep(.05, 0, (.5 - q) * r) * step(r, w * _K);
                    float rr = r * (1 + .16 * cos((frac(s) - .5) * 6.2832)) * 8 + ns(float2(floor(s), _Seed)) * .5, ring = smoothstep(.16, .02, abs(frac(rr) - .5)) * step(r, w * .93 * _K), gum = smoothstep(.55, 0, r) * .35 + .1 * step(r, w * _K * .9), al = max(max(spoke, ring * .85), gum) * min(1, _K * 1.5); clip(al - .02); return A(C * (.8 + .4 * ns(p.xz * 9 + _Seed)), al);
                }
                if (_Mode == 7)
                {
                    float2 q = p.xz * 2.6 + _Seed; float r = length(p.xz) + (fbm(q) - .5) * .35, a = smoothstep(_K * .9, _K * .78, r); clip(a - .01); float v = fbm(q * 1.6 + float2(T * .3, -T * .22)), b = smoothstep(.62, .7, fbm(q * 2.4 - T * .35)), rim = smoothstep(_K * .6, _K * .85, r);
                    return A(lerp(float3(.02, .07, .01), float3(.24, .75, .05), v * v) + float3(.35, .8, .1) * (b * .6 + rim * .45), a * .9);
                }
                if (_Mode == 8) { float r = length(p.xz), a = atan2(p.z, p.x), legs = smoothstep(.5, 1, abs(cos(a * 4))) * smoothstep(1, .5, r) * .8; return half4(0, 0, 0, max(smoothstep(.55, .3, r), legs) * _K); }
                if (_Mode == 9)
                {
                    float v = fbm(p.xy * 7 + p.z * 5), silk = smoothstep(.5, .62, ns(float2(p.y * 22 + p.x * 9, p.z * 6))), yolk = f * f * (.45 + .55 * _K) * (.8 + .2 * sin((T + _Seed) * (5 + 12 * _K))); return half4(lerp(float3(.62, .6, .55) * (.5 + .6 * v), float3(1.3, .16, .05), yolk * (1 - silk * .5)) + float3(.75, .78, .8) * silk * .35, 1);
                }
                if (_Mode == 10)
                {
                    float lon = atan2(p.z, p.x) + (T + _Seed) * .7, q = fbm(float2(sin(lon) * 2.2 + _Seed, cos(lon) * 2.2 + p.y * 2)), band = .5 + .5 * sin(p.y * 13 + q * 7 + _Seed), lava = _Kind; float3 day = lerp(_A.rgb, _B.rgb, lerp(band, smoothstep(.3, .7, q), lava));
                    float crack = smoothstep(.07, 0, abs(q - .48)) * lava, l = saturate(dot(N, normalize(float3(-.5, .75, .55)))), rim = pow(1 - f, 2.6); return half4(day * (.22 + 1.25 * l) + _C.rgb * (rim * 1.7 + crack * 2.4 + smoothstep(.8, 1, band) * .25 * (1 - lava)), 1);
                }
                if (_Mode == 11) { float r = length(p), k = smoothstep(1.35, 1.45, r) * smoothstep(2.15, 2, r) * (.35 + .65 * ns(float2(r * 26, 1))); return A(lerp(_B.rgb, _C.rgb, .4) * 1.3, k * .85); }
                if (_Mode == 12) { float q = fbm(float2(atan2(p.z, p.x) * 2 + T * .6, p.y * 3 - T * 1.4)); return half4(lerp(C * 1.5, float3(2.6, 3, 3.4), smoothstep(.45, 1, f * .75 + q * .45)) + C * pow(1 - f, 2) * 2, 1); }
                if (_Mode == 13) return half4(C * 1.6 * pow(f, 2.2) * .42, 0);
                if (_Mode == 14)
                {
                    float a = atan2(p.z, p.x), v = fbm(float2(a * 2.2, p.y * 3) + p.xz), hole = fbm(float2(sin(a) * 3, p.y * 4 + cos(a) * 2)); clip(.28 + _K * .8 - (hole * .75 + p.y * .16 + .05)); float3 c; float al = 1;
                    if (_Kind < .5) { float s1 = abs(sin(p.y * 26 + a * 4 + v * 5)), s2 = abs(sin(p.y * 17 - a * 6 + v * 4)), st = max(smoothstep(.55, 1, s1), smoothstep(.6, 1, s2)); c = C * (.42 + .55 * st) * (.55 + .55 * f); al = .82 + .18 * st; if (_K < .7 && st < .5 * (1 - _K)) discard; }
                    else if (_Kind < 1.5) { float cr = smoothstep(.05, 0, abs(v - .45)); c = C * (.35 + .7 * v) * (.45 + .65 * f) * (1 - .75 * cr); }
                    else { float cr = smoothstep(.06, 0, abs(v - .48)); c = C * (.35 + .9 * pow(1 - f, 2) + .8 * cr) + .1; al = .42 + .4 * (1 - f) + .35 * cr; } return A(c, al * smoothstep(.7, 2.8, distance(_WorldSpaceCameraPos, TransformObjectToWorld(p)))); // a held hero must not blind the camera
                }
                return half4(C * 1.3, 1);
            }
            ENDHLSL
        }
    }
}
