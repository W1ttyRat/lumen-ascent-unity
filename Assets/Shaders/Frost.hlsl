// The surface of the frost creatures, shared by every pass of Frost.shader.
#include "Lumen.hlsl"
TEXTURE2D(_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); TEXTURE2D(_Fur); SAMPLER(sampler_linear_repeat_aniso8);
CBUFFER_START(UnityPerMaterial) float4 _K, _F, _GlowCol, _RimCol; float _Scale, _RoughK, _MetalK, _Flash, _Dissolve, _GlowK; CBUFFER_END
float fnf(float3 p) { return n3(p) * .6 + n3(p * 2.3 + 7) * .4; }
float3 Triw(float3 n, float k) { float3 w = pow(abs(normalize(n)), k); return w / (w.x + w.y + w.z); }
void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) { if (v.a.y > 0) { float a = _Time.y * 2.3 + v.bindPos.y * 2.6 - v.bindPos.x * 3.1; p += v.a.y * float3(-sin(a) - .5 * sin(a * 2.3 + v.bindPos.z * 6), .35 * sin(a * 1.7 + 1), cos(a * .83) + .5 * cos(a * 1.9 - v.bindPos.x * 7)); } }
void Paint(Varyings i, bool front, inout Surf s)
{
    float3 P = Flip(i.bp), BN = Flip(i.bn), V = GetWorldSpaceNormalizeViewDir(i.ws); float edge = 0, frost = 0;
    if (_Dissolve > 0) { float d = clamp((fnf(P * _Scale) * .75 + n3(P * _Scale * 3.7) * .25 - .18) / .64, 0, 1), c = _Dissolve * 1.12 - .06; clip(d - c); edge = smoothstep(.13, 0, d - c); }
    #if defined(_FUR)
    float4 fm = SAMPLE_TEXTURE2D(_Fur, sampler_linear_repeat_aniso8, i.uv); clip(fm.a * (1) - .32); s.albedo *= fm.rgb * 1.35; if (!front) s.normal = -s.normal;
    #endif
    #if defined(_CLOTH)
    { float n = fnf(float3(P.x * 7, P.y * 2, P.z * 7)), n2 = fnf(P * float3(26, 8, 26)), e = smoothstep(.55, 1, i.uv.y) * _F.w; clip(n * .7 + n2 * .3 - e * .72 - .001); }
    #endif
    #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
    s.rough = _RoughK; s.metal = _MetalK;
    #if !defined(_FUR)
    float3 w = Triw(BN, 5), q = P * _K.x; float2 X = q.zy, Y = q.xz, Z = q.xy;
    #define TRI3(T) (SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, X) * w.x + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Y) * w.y + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Z) * w.z)
    s.albedo *= lerp(1, clamp(TRI3(_MainTex).rgb / max(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat_aniso8, .5, 10).rgb, .015), 0, 2.4), _K.y);
    float2 nx = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, X).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Y).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Z).xy * 2 - 1;
    float3 pb = (float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.xy, 0) * w.z) * _K.z; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb))) * (front ? 1 : -1);
    s.rough = clamp(s.rough + (TRI3(_RoughMap).g - SAMPLE_TEXTURE2D_LOD(_RoughMap, sampler_linear_repeat_aniso8, .5, 10).g) * _K.w, .06, 1);
    #endif
    #if !defined(_ICE)
    s.albedo = min(s.albedo * 1.55, .9);
    #endif
    #if defined(_FROST)
    { float fz = fnf(P * _F.y) * .5 + n3(P * _F.y * 4.3) * .2 + n3(P * _F.y * 13) * .2 + normalize(BN).y * .2; frost = smoothstep(.55, .66, fz) * _F.x * (.45 + .55 * n3(P * _F.y * 31)); s.albedo = lerp(s.albedo, float3(.42, .52, .62), frost); }
    #endif
    s.rough = lerp(s.rough, .82, frost); s.metal *= 1 - frost; float fr = pow(1 - saturate(abs(dot(V, s.normal))), 3);
    #if defined(_FUR)
    fr *= .6;
    #endif
    s.emission = _GlowCol.rgb * i.a.x * _GlowK + _RimCol.rgb * fr * 3;
    #if defined(_ICE)
    { float v = fnf(P * 3.1 + BN * .35), vein = 1 - smoothstep(0, .06, abs(v - .5)); s.emission += _GlowCol.rgb * (.035 + .1 * v * v + .1 * vein) * (1 - .5 * fr) * (.6 + .4 * _GlowK) + float3(.1, .16, .2) * fr; s.albedo *= .75 + .5 * v; }
    #else
    s.emission += s.albedo * float3(.1, .13, .17);
    #endif
    #if defined(_CRACKS)
    { float3 r = P * 1.45 + float3(n3(P * 2.7), n3(P * 2.7 + 9), n3(P * 2.7 + 17)) * .75; float a = abs(n3(r) - .5), b = abs(n3(r * 2.1 + 4) - .5), mk = smoothstep(.46, .66, fnf(P * .8 + 3)), l = (smoothstep(.03, .004, a) + .7 * smoothstep(.022, .003, b) * smoothstep(.12, .02, a)) * mk, h = smoothstep(.16, 0, a) * mk; s.albedo *= 1 - .55 * smoothstep(.07, .02, a) * mk; s.emission += _GlowCol.rgb * _F.z * (l * 1.5 + h * h * .12) * _GlowK * (.8 + .2 * sin(_Time.y * 1.7 + P.y * 1.5)); }
    #endif
    s.emission += float3(.75, .9, 1) * _Flash * (.26 + .9 * fr) + float3(.35, .85, 1) * edge * edge * 4;
    #endif
}
