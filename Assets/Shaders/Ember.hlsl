// The surface of the ember creatures, shared by every pass of Ember.shader.
#include "Lumen.hlsl"
TEXTURE2D(_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_Crack); SAMPLER(sampler_linear_repeat_aniso8);
CBUFFER_START(UnityPerMaterial) float4 _Hot, _Hot2; float _Scl, _Cs, _Flash, _Dissolve, _GlowK, _Wind; CBUFFER_END
#define TX(T, q) SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, q)
void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
{
    #if defined(_WING)
    p += n * sin(_Time.y * 7 - v.bindPos.x * 3 + v.bindPos.y * 4) * _Wind * v.uv.y;
    #endif
}
void Paint(Varyings i, bool front, inout Surf s)
{
    float3 P = Flip(i.bp), BN = Flip(i.bn); float edge = 0;
    if (_Dissolve > 0) { float d = (n3(P * _Cs * 5) * .6 + n3(P * _Cs * 13) * .4) * .62 + .19, th = _Dissolve * 1.02; clip(d - th); edge = 1 - smoothstep(0, .07, d - th); }
    #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
    float4 fx = i.a; float3 V = GetWorldSpaceNormalizeViewDir(i.ws), N = normalize(BN), w = pow(abs(N), 4), mean = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat_aniso8, .5, 12).rgb, D, np; w /= w.x + w.y + w.z; float4 cr; float ev = 0, heat = saturate(_GlowK - 1), ng = 1, T = _Time.y;
    #if defined(_WING)
    cr = TX(_Crack, i.uv); D = TX(_MainTex, i.uv * 2).rgb / max(mean, .03); ev = smoothstep(.35, 1, cr.r) * step(.001, fx.x); s.albedo *= lerp(1, .45, ev); np = normalize(N + float3((cr.zw * 2 - 1) * .9 * step(.001, fx.x) + (TX(_BumpMap, i.uv * 2).xy * 2 - 1) * .4, 0));
    #else
    float3 a = P * _Scl, c = P * _Cs; cr = TX(_Crack, c.zy) * w.x + TX(_Crack, c.xz) * w.y + TX(_Crack, c.xy) * w.z; D = (TX(_MainTex, a.zy).rgb * w.x + TX(_MainTex, a.xz).rgb * w.y + TX(_MainTex, a.xy).rgb * w.z) / max(mean, .03); ng = smoothstep(.34, .62, n3(P * _Cs * 1.7 - float3(0, T * .12, 0)));
    #define TN(T, q, e) (float3(0, (TX(T, q.zy).e * 2 - 1).yx) * w.x + float3((TX(T, q.xz).e * 2 - 1).x, 0, (TX(T, q.xz).e * 2 - 1).y) * w.y + float3(TX(T, q.xy).e * 2 - 1, 0) * w.z)
    np = normalize(N + TN(_BumpMap, a, xy) * .75 + TN(_Crack, c, zw) * (.25 + .9 * smoothstep(.02, .35, fx.x)));
    #endif
    D = clamp(D, 0, 2.5); s.albedo *= lerp(1, D, .7) * lerp(1, lerp(1.12, .3, smoothstep(0, .6, cr.r)), smoothstep(.02, .35, fx.x)); s.rough = clamp(fx.z * (.75 + .5 * dot(D, .33)) + (.5 - cr.g) * .25, .12, 1); s.metal = fx.w; s.normal = normalize(BindToWorld(i, Flip(np))) * (front ? 1 : -1);
    float hot = smoothstep(.4, 1, cr.r), g = fx.x * (.55 + .55 * heat) * (.62 + .38 * sin(T * 1.9 + P.y * 4 / _Cs + cr.g * 7)), fr = pow(saturate(1 - abs(dot(s.normal, V))), 3); float3 hc = lerp(_Hot.rgb * float3(.8, .35, .2), lerp(_Hot.rgb, _Hot2.rgb, hot * hot * .5), hot);
    s.emission = hc * g * (hot * lerp(.35, 1, ng) * 3.2 + cr.r * _Hot2.rgb * .16 * ng) + lerp(_Hot.rgb, _Hot2.rgb, fx.y * .4) * fx.y * (1.15 + 1.1 * heat) + _Hot.rgb * fr * (.05 + .12 * fx.x + .1 * heat);
    #if defined(_WING)
    s.emission += s.albedo * float3(1, .35, .15) * (1 - ev) * (.2 + .4 * heat) * i.uv.x * step(.001, fx.x);
    #endif
    s.emission += float3(1, .78, .6) * _Flash * (.17 + fr) + lerp(_Hot.rgb, _Hot2.rgb, .4) * edge * 3.5;
    #endif
}
