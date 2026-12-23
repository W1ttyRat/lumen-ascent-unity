// The sky itself, shared by the skybox and by the passes that bake it into ambient light.
#include "Lumen.hlsl"
TEXTURE2D(tNoise); SAMPLER(sampler_tNoise); TEXTURECUBE(_SkyCube); SAMPLER(sampler_SkyCube);
float4 _SkyTop, _SkyHorizon, _SkyBottom, _SkySun, _SkySunDir, _SkyCloud, _SkyRidge, _SkyP, _SkyN; float _Face, _RoughMip; // _SkyP: clouds, haze, ridges, sun size; _SkyN: stars, aurora
float4 sn(float2 p) { p = p * 256 + .5; float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return SAMPLE_TEXTURE2D_LOD(tNoise, sampler_tNoise, (i + f - .5) / 256, 0); }
float cloudD(float2 p, float lod) { float T = _Time.y; float2 w = float2(T * .0016, T * .0007); float4 a = sn(p * .06 + w); p += (a.gb - .5) * .55; float d = a.r * .62 + sn(p * .19 + w * 2.2).g * .3; if (lod > .5) d += (sn(p * .62 + w * 4).r - .5) * .2 + (sn(p * 1.9 + w * 7).a - .5) * .085; return d + .04; }
float hs(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float Stars(float3 d, float scale, float dens) { float3 p = d * scale, c = floor(p), f = frac(p) - .5; float r = hs(c); if (r > dens) return 0; float3 o = float3(hs(c + 11.3), hs(c + 47.7), hs(c + 91.1)) - .5; float mag = hs(c + 5.5); mag = .15 + mag * mag * mag * 2.2; return mag * (.75 + .25 * sin(_Time.y * (1 + 3 * o.x) + r * 900)) * smoothstep(.16, 0, length(f - o * .6)); }
float3 Aurora(float3 d, float jit)
{
    float3 acc = 0; const int STEPS = 22; float T = _Time.y;
    for (int i = 0; i < STEPS; i++) { float s = (i + jit) / STEPS, h = .85 + s * .42; float2 p = d.xz * (h / (d.y + .22)); p += (sn(p * .045 + T * .0011).rg - .5) * 2.1; float n = sn(float2(p.x * .055 + T * .0009, p.y * .085 + .37)).r - .5, band = exp(-n * n * 1500) + .12 * exp(-n * n * 260), rays = .45 + .9 * sn(float2(p.x * .85 + T * .004, p.y * .05)).g; acc += lerp(float3(.026, 1, .323), float3(.195, .074, 1), smoothstep(.08, .75, s)) * band * rays * smoothstep(.44, .7, sn(p * .032 + .61).r) * smoothstep(0, .2, s) * 1.15 * exp(-s * 3.6); }
    return acc * (11.0 / STEPS) * smoothstep(.02, .22, d.y);
}
// d is in the browser game's space
float3 Sky(float3 d, bool env, float jit = .5)
{
    float3 S = Flip(_SkySunDir.xyz); float h = max(d.y, 0), mu = dot(d, S), mp = max(mu, 0); float3 col = lerp(_SkyHorizon.rgb, _SkyTop.rgb, 1 - exp(-h * 3.4)); float low = exp(-h * 4);
    col += _SkySun.rgb * (pow(mp, 5) * .1 * (.35 + low) + pow(mp, 40) * .26 + pow(mp, 350) * .8 + pow(mp, 2600) * (_SkyN.x > .45 ? 0 : 5)); float3 back = 0; float ang = acos(clamp(mu, -1, 1)), rad = .018 * _SkyP.w, disc = smoothstep(rad, rad * .72, ang);
    if (!env && _SkyN.x > 0 && d.y > -.05) { float st = Stars(d, 95, .16) + Stars(d.zxy, 210, .09) * .45, mw = exp(-pow(dot(d, normalize(float3(.55, .35, -.75))) * 3.4, 2)); float4 mn = sn(d.xz * .9 + d.y * .4); back += float3(.8, .89, 1) * st * 1.5 * _SkyN.x * smoothstep(0, .25, h) + float3(.2, .25, .42) * mw * mn.r * mn.r * mn.b * .42 * _SkyN.x * smoothstep(.05, .4, h); }
    if (_SkyN.y > 0 && d.y > 0) back += Aurora(d, jit) * _SkyN.y * (env ? .6 : 1);
    if (!env && disc > 0 && _SkyN.x > .45) { float3 t = normalize(cross(float3(0, 1, 0), S)), b = cross(S, t); float2 q = float2(dot(d, t), dot(d, b)) / rad; float shade = (.4 + .75 * smoothstep(.33, .66, sn(q * .055 + .3).r * .7 + sn(q * .21).g * .3)) * sqrt(max(1 - dot(q, q) * .75, 0)); back *= 1 - disc; col += _SkySun.rgb * disc * shade * 3.2; } // the moon
    else if (!env && disc > 0) col += _SkySun.rgb * disc * 26 * (.4 + .6 * sqrt(max(1 - pow(ang / rad, 2), 0)));
    float cov = 0; float3 cc = 0;
    if (d.y > .01)
    {
        float2 p = d.xz * (3.4 / (d.y + .13)); float th = lerp(.7, .36, _SkyP.x), dn = cloudD(p, 1) - th; cov = smoothstep(0, .17, dn);
        if (cov > .001) { float2 to = S.xz / (length(S.xz) + .3); float occ = max(cloudD(p + to * .34, 1) - th, 0) + max(cloudD(p + to * .95, 0) - th, 0) * .8, lit = exp(-occ * 7.5), edge = exp(-max(dn, 0) * 9), phase = .3 + .45 * mp * mp + 1.9 * pow(mp, 14) * edge; float3 amb = lerp(_SkyHorizon.rgb, _SkyTop.rgb, .45) * .62 + _SkyCloud.rgb * .1; cc = amb * (.55 + .45 * edge) + _SkyCloud.rgb * _SkySun.rgb * lit * phase * .85; cov *= smoothstep(.015, .16, d.y) * .96; }
    }
    col = lerp(col + back, cc, cov); float3 fogc = FogTint(_FogCol.rgb, Flip(normalize(float3(d.x, min(d.y, .02), d.z))));
    if (!env && d.y < .5 && d.y > -.1)
    {
        float2 a = normalize(d.xz + 1e-5); float el = d.y / max(length(d.xz), 1e-3), aa = fwidth(el) * .8 + 1e-5;
        for (int i = 0; i < 3; i++) { float2 o = float2(.13 + i * .37, .71 - i * .23); float s = .16 + i * .05; float4 n1 = sn(a * s + o); float n = n1.b * .55 + sn(a * s * 3.1 + o.yx).b * .27 + sn(a * s * 9.7 + o).b * .11 + sn(a * s * 27 + o).b * .045, hgt = _SkyP.z * ((.215 - i * .055) * n * n * 1.9 - .012), m = smoothstep(hgt + aa, hgt - aa, el), body = saturate(el / max(hgt, 1e-3)); col = lerp(col, lerp(_SkyRidge.rgb * (.85 + .5 * n1.g), fogc, saturate(.8 - i * .17 + (1 - body) * .35)), m); }
    }
    col = lerp(col, fogc, d.y > 0 ? exp(-h * _SkyP.y) * .9 : .9 + .1 * smoothstep(0, -.02, d.y)); float3 below = lerp(fogc, _SkyBottom.rgb, env ? smoothstep(0, -.25, d.y) : smoothstep(-.1, -.8, d.y)); col = lerp(col, below, smoothstep(0, -.02, d.y)); return max(env ? min(col, 14) : col, 0);
}
struct V { float4 cs : SV_POSITION; float3 dir : TEXCOORD0; };
V vertSky(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.dir = p.xyz; return o; }
V vertFace(uint id : SV_VertexID)
{
    float2 uv = float2((id << 1) & 2, id & 2), c = uv * 2 - 1; V o; o.cs = float4(uv * float2(2, -2) + float2(-1, 1), .5, 1); int f = (int)_Face;
    o.dir = f == 0 ? float3(1, -c.y, -c.x) : f == 1 ? float3(-1, -c.y, c.x) : f == 2 ? float3(c.x, 1, c.y) : f == 3 ? float3(c.x, -1, -c.y) : f == 4 ? float3(c.x, -c.y, 1) : float3(-c.x, -c.y, -1); return o;
}
