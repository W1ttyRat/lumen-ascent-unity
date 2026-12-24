// The surface of rock, ground and masonry, shared by every pass of World.shader. _HEAT adds the light of the lava and glowing cracks (world 3).
TEXTURE2D(txA0); TEXTURE2D(txN0); TEXTURE2D(txA1); TEXTURE2D(txN1); TEXTURE2D(txA2); TEXTURE2D(txN2); SAMPLER(sampler_trilinear_repeat_aniso8);
CBUFFER_START(UnityPerMaterial) float4 _Color, _Emission, _TxScale, _TxK, _TxK2, _Heat, _Shift; CBUFFER_END
TEXTURE2D(_LavaMap); SAMPLER(sampler_LavaMap); TEXTURE2D(_HeatNoise); SAMPLER(sampler_HeatNoise);
struct TxL { float4 a; float3 g; float2 ra; };
#define TXARG Texture2D A, Texture2D N
void txAdd(TXARG, float2 uv, float2 dx, float2 dy, float3 U, float3 V, float w, inout TxL o)
{
    float4 n = SAMPLE_TEXTURE2D_GRAD(N, sampler_trilinear_repeat_aniso8, uv, dx, dy); float2 t = n.xy * 2 - 1, g = t / sqrt(max(.04, 1 - dot(t, t)));
    o.a += SAMPLE_TEXTURE2D_GRAD(A, sampler_trilinear_repeat_aniso8, uv, dx, dy) * w; o.g += (U * g.x + V * g.y) * w; o.ra += n.zw * w;
}
void txTri(TXARG, float3 p, float3 dx, float3 dy, float3 w, float s, float k, inout TxL o)
{
    p *= s; dx *= s; dy *= s;
    [branch] if (w.x > .004) txAdd(A, N, p.zy, dx.zy, dy.zy, float3(0,0,1), float3(0,1,0), w.x * k, o);
    [branch] if (w.y > .004) txAdd(A, N, p.xz + .37, dx.xz, dy.xz, float3(1,0,0), float3(0,0,1), w.y * k, o);
    [branch] if (w.z > .004) txAdd(A, N, p.xy + .71, dx.xy, dy.xy, float3(1,0,0), float3(0,1,0), w.z * k, o);
}
// near scale, cross-fading to a larger scale in the distance so repeats never line up
TxL txTriD(TXARG, float3 p, float3 dx, float3 dy, float3 w, float s, float far) { TxL o = (TxL)0; [branch] if (far < .99) txTri(A, N, p, dx, dy, w, s, 1 - far, o); [branch] if (far > .01) txTri(A, N, p + 3.7, dx, dy, w, s * _TxScale.w, far, o); return o; }
float2 Rot(float2 v) { return float2(.8 * v.x - .6 * v.y, .6 * v.x + .8 * v.y); }
TxL txGround(TXARG, float3 p, float3 dx, float3 dy, float s, float m)
{
    TxL o = (TxL)0; float t = s * _TxScale.w;
    [branch] if (m < .99) txAdd(A, N, p.xz * s, dx.xz * s, dy.xz * s, float3(1,0,0), float3(0,0,1), 1 - m, o);
    [branch] if (m > .01) txAdd(A, N, Rot(p.xz) * t + .43, Rot(dx.xz) * t, Rot(dy.xz) * t, float3(.8,0,-.6), float3(.6,0,.8), m, o); return o;
}
float txHB(float t, float ha, float hb) { return smoothstep(-.22, .22, t * 2 - 1 + (hb - ha) * .75); }
TxL txMix(TxL a, TxL b, float t) { TxL o; o.a = lerp(a.a, b.a, t); o.g = lerp(a.g, b.g, t); o.ra = lerp(a.ra, b.ra, t); return o; }
void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
void Paint(Varyings i, bool front, inout Surf s)
{
    #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
    float3 P = Flip(i.ws - _Shift.xyz), N = Flip(s.normal) * (front ? 1 : -1), dx = ddx(P), dy = ddy(P), w = max(abs(N) - .12, 0); w = pow(w, _TxK.w); w /= max(w.x + w.y + w.z, 1e-5);
    float dist = length(i.ws - _WorldSpaceCameraPos), m1 = n3(P * .11), m2 = n3(P * .43 + 7), m3 = n3(P * .029 + 3), mac = m1 * .5 + m2 * .25 + m3 * .45 - .6, far = smoothstep(14, 60, dist) * .8; TxL r;
    #if defined(_TERRAIN)
    float mask = i.a.x, mx = clamp(smoothstep(.38, .62, m2 * .5 + m1 * .5) * .55 + far * .5, 0, .9); r = txGround(txA0, txN0, P, dx, dy, _TxScale.x, mx);
    [branch] if (mask > .01) { TxL x = txGround(txA2, txN2, P, dx, dy, _TxScale.z, mx); r = txMix(r, x, txHB(saturate(mask + mac * .35 * (1 - abs(mask * 2 - 1))), r.a.a, x.a.a)); }
    float sl = 1 - smoothstep(_TxK2.y, _TxK2.x, N.y + mac * .16); float3 bent = P + float3(0, (m1 + m3 * 2 - 1.5) * .9, 0);
    [branch] if (sl > .005) { TxL x = txTriD(txA1, txN1, bent, dx, dy, w, _TxScale.y, far); r = txMix(r, x, txHB(sl, r.a.a, x.a.a)); }
    #else
    r = txTriD(txA0, txN0, P, dx, dy, w, _TxScale.x, far);
    #if defined(_TOP)
    float3 p1 = normalize(N + (r.g - N * dot(N, r.g)) * .8); float e1 = lerp(1.12, -.12, _TxK.y), tp = smoothstep(e1 - .2, e1 + .2, N.y * .62 + p1.y * .38 + mac * .3 + (.5 - r.a.a) * .22);
    [branch] if (tp > .004) { TxL x = txTriD(txA1, txN1, P, dx, dy, w, _TxScale.y, far); float t = txHB(tp, r.a.a * .6 + .2, x.a.a); x.g += r.g * .25; r = txMix(r, x, t); }
    #endif
    #endif
    float3 tint = 1 + _TxK.z * (mac * float3(1, .97, .9) + (m3 - .5) * float3(.28, 0, -.28)), G = r.g * _TxK.x;
    s.albedo *= _Color.rgb * r.a.rgb * max(tint, .2); s.rough = clamp(r.ra.x * (1 + mac * .12), .03, 1); s.ao = lerp(1, r.ra.y, _TxK2.w); s.normal = Flip(normalize(N + G - N * dot(N, G))); s.emission = _Emission.rgb; s.metal = _Heat.z; s.rough = clamp(s.rough * _Heat.w, .03, 1);
    #if defined(_HEAT) && defined(PASS_FORWARD)
    float T = _Time.y, prox = SAMPLE_TEXTURE2D_LOD(_LavaMap, sampler_LavaMap, P.xz / 268.8 + .5, 0).r, flick = .9 + .1 * sin(T * .6 + P.x * .05) * sin(T * .43 + P.z * .06);
    s.emission += s.albedo * float3(1, .23, .045) * prox * exp(-max(P.y, 0) * .115) * (.62 - .55 * s.normal.y) * 2.6 * _Heat.y * flick;
    #define HN(q) SAMPLE_TEXTURE2D(_HeatNoise, sampler_HeatNoise, q)
    [branch] if (_Heat.x > .5)
    {
        float2 cp = P.xz + P.y * float2(.55, .45); float4 n0 = HN(cp * .013), n1 = HN(cp * .055 + (n0.rg - .5) * .12), n2 = HN(cp * .19);
        float m = _Heat.x < 1.5 ? smoothstep(.12, .55, prox) * smoothstep(26, 1.5, P.y) * smoothstep(.36, .62, n0.r + prox * .35 - max(P.y - 3, 0) * .018) : smoothstep(.62, .8, n0.r) * .8;
        float ck = (1 - smoothstep(0, .055, n1.b + (n2.a - .5) * .05)) * m, halo = (1 - smoothstep(0, .34, n1.b)) * m; s.albedo *= 1 - .6 * ck; s.emission += (float3(3.2, .62, .07) * ck + float3(.42, .05, .008) * halo * halo) * (.75 + .25 * sin(T * .8 + n0.g * 14));
    }
    #endif
    #endif
}
