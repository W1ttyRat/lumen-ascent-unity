// Marks on the ground, draped over it by the mesh: shock rings, cracks, scorch, rune circles, frost and the warnings before a blow.
Shader "Lumen/FxDecal"
{
    Properties { _Kind("Kind", Float) = 0 _T("T", Float) = 0 _R("R", Float) = 0 _Len("Len", Float) = 0 _Ang("Ang", Float) = 0 _Seed("Seed", Float) = 0 _Amount("Amount", Float) = 0 _Col("Colour", Vector) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Assets/Shaders/Fx.hlsl"

            CBUFFER_START(UnityPerMaterial) float _Kind, _T, _R, _Len, _Ang, _Seed, _Amount; float4 _Col; CBUFFER_END 
            struct V { float4 cs : SV_POSITION; float2 p : TEXCOORD0; float f : TEXCOORD1; float3 ws : TEXCOORD2; };
            V vert(float4 pos : POSITION, float3 uv : TEXCOORD0) { V o; o.ws = pos.xyz; float3 mv = ToView(pos.xyz); mv *= 1 - min(.16 / max(length(mv), .3), .3); o.cs = FromView(mv); o.p = uv.xy; o.f = uv.z; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 vP = i.p; float r = length(vP), q = r / _R, I = 0, dark = 0; float3 c = _Col.rgb; float an = atan2(vP.x, vP.y); int kind = (int)(_Kind + .5);
                if (kind == 0)
                {
                    float fr = (1 - pow(max(1 - _T, 0), 2.6)) * .93, n = fb(float2(an * 3, _Seed) + vP * .8), w = lerp(.05, .11, _T), d = q - fr + (n - .5) * .07;
                    I = lineK(d, w) * (.5 + n) * 1.7 + lineK(d, w * .28) * 1.6 + smoothstep(fr - .55, fr, q) * step(q, fr) * .35 * n; I *= pow(max(1 - _T, 0), 1.5); dark = I * .3;
                }
                else if (kind == 1)
                {
                    float wv = fb(vP * 1.1 + _Seed) * 1.6, a2 = an + .3 * sin(an * 2 + _Seed) + .16 * sin(an * 3 + _Seed * 2.3) + (.5 - vn(float2(r * 3.4, _Seed))) * 1.1 + (vn(vP * 1.7 + _Seed) - .5) * .9, k = a2 * 7 / 6.2831 + _Seed, ray = abs(frac(k) - .5) * r * 6.2831 / 7, lenr = .12 + .88 * h21(float2(floor(k), _Seed));
                    float cell = lineK(ray, .05 + .05 * (1 - q)) * smoothstep(lenr, lenr * .55, q), rid = abs(vn(vP * 2.1 + wv + _Seed) - .5); cell = max(cell, lineK(rid, .035) * smoothstep(.85, .2, q) * .9);
                    float open = smoothstep(0, .06, _T - q * .05), heat = pow(max(1 - _T, 0), 2.2); I = cell * open * heat * 3 + smoothstep(.7, 0, q) * heat * heat * .35; dark = clamp(cell * .75 + smoothstep(1, .1, q + (wv - .8) * .35) * .5, 0, .85) * (1 - smoothstep(.55, 1, _T)) * open;
                }
                else if (kind == 2)
                {
                    float A = an / 6.2831, rot = _FxTime * .06; I = lineK(q - .94, .012) * 1.2 + lineK(q - .83, .008) + lineK(q - .52, .008) * .8; float seg = frac((A + rot) * 24), id = floor((A + rot) * 24), gl = step(.18, seg) * step(seg, .82) * step(.86, q) * step(q, .91), gx = floor((seg - .18) / .16), gy = floor((q - .86) / .0167);
                    I += gl * step(.45, h21(float2(id * 7 + gx, gy + 3))) * 1.1; for (int k = 0; k < 2; k++) { float aa = (A - rot * .7) * 3 + k * .5, w = (frac(aa) - .5) * 6.2831 / 3; I += lineK(q * cos(w) - .41, .009) * step(q, .835) * .8; }
                    I += lineK(frac((A - rot) * 48) - .5, .12) * step(.55, q) * step(q, .6) * .5; float rev = smoothstep(0, .18, _T); I *= smoothstep(rev * 1.1, rev * 1.1 - .12, q); I += smoothstep(1, 0, q) * .12; I *= 1 - smoothstep(.65, 1, _T); dark = I * .35;
                }
                else if (kind == 8) // a pool of light that stays: bright rim, drifting shimmer
                {
                    float n = fb(vP * .9 + _Seed + _FxTime * .12), shimmer = pow(1 - abs(vn(vP * 1.6 + n * 2.5 - _FxTime * .18) * 2 - 1), 4), edge = q + (n - .5) * .1;
                    I = (smoothstep(.99, .93, edge) * (.1 + .3 * shimmer + .35 * smoothstep(.55, .95, edge)) + lineK(edge - .93, .02) * .9) * smoothstep(0, .05, _T) * smoothstep(1, .92, _T);
                }
                else if (kind == 7)
                {
                    float n = fb(vP * 1.5 + _Seed), body = smoothstep(1, .6, q + (n - .5) * 1.1), vein = pow(1 - abs(vn(vP * 4.2 + n * 3 + _Seed) * 2 - 1), 5), heat = pow(max(1 - _T, 0), 1.6), rim = body * (1 - body) * 4;
                    I = body * vein * heat * (1.6 + sin(_FxTime * 5 + n * 20) * .4) + rim * heat * .9; dark = body * .82 * (1 - smoothstep(.55, 1, _T));
                }
                else if (kind == 6) { float n = fb(vP * 2.4 + _Seed), ridg = 1 - abs(vn(vP * 5 + n * 3) * 2 - 1), ed = smoothstep(1, .35, q + (n - .5) * .7) * smoothstep(q * .9 - .1, q * .9 + .05, _T * 5); I = ed * (.25 + pow(ridg, 5) * .9) * (1 - smoothstep(.5, 1, _T)); dark = I * .55; }
                else
                {
                    float d, fr; if (kind == 3) { d = r - _R; fr = q; } else if (kind == 4) { float ad = abs(an) - _Ang * .5, side = ad > 1.5708 ? r : sin(ad) * r; d = max(r - _Len, side); fr = r / _Len; } else { float2 b = abs(vP - float2(0, _Len * .5)) - float2(_R, _Len * .5); d = max(b.x, b.y); fr = vP.y / _Len; }
                    float ins = smoothstep(.03, -.03, d), edge = lineK(d + .05, .05) * 1.5 + exp(-abs(d + .05) * 5) * .45 * ins, hat = smoothstep(.35, .5, abs(frac((r - _FxTime * .6) * 1.1) - .5)), n = fb(vP * 1.7 + _FxTime * .25), fill = ins * step(fr, _T), front = ins * lineK((fr - _T) * (kind == 3 ? _R : _Len), .1);
                    I = edge + ins * (.13 + hat * .07) + fill * (.28 + .3 * n) + front * 1.3; I *= 1 + smoothstep(.8, 1, _T) * (.5 + .5 * sin(_FxTime * 38)) * .5; c = lerp(_Col.rgb, _Col.rgb * 1.3 + float3(.35, .25, .15), saturate(front + edge * .4)); dark = clamp(I * .95, 0, .85);
                }
                I *= i.f * _Amount; dark *= i.f * _Amount; clip(I + dark - .004); float fk = FogT(i.ws); return half4(c * I * fk, dark * fk);
            }
            ENDHLSL
        }
    }
}
