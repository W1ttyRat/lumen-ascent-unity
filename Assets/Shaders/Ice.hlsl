// The surface of ice, shared by every pass of Ice.shader.
#include "Lumen.hlsl"
TEXTURE2D(_Ice); SAMPLER(sampler_trilinear_repeat_aniso8);
CBUFFER_START(UnityPerMaterial) float _Glow; CBUFFER_END
#define ICE(q) SAMPLE_TEXTURE2D(_Ice, sampler_trilinear_repeat_aniso8, q).rgb
float3 Tap(float3 p, float3 w) { return ICE(p.zy) * w.x + ICE(p.xz) * w.y + ICE(p.xy) * w.z; }
void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
void Paint(Varyings i, bool front, inout Surf s)
{
    if (!front) s.normal = -s.normal;
    #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
    float3 P = Flip(i.ws), N = Flip(s.normal), vd = Flip(GetWorldSpaceNormalizeViewDir(i.ws)), C = i.color.rgb;
    #if defined(_CRYSTAL)
    float f = pow(saturate(1 - abs(dot(vd, N))), 1.5); float3 q = (P - vd * .22) * .55, a = ICE(q.xy + q.z * .6), b = ICE(q.zy * 1.7 + q.x * .5); float vein = a.r * .22 + b.b * .3, cl = smoothstep(.25, .85, a.g * .6 + b.g * .5), pulse = .85 + .15 * sin(_Time.y * 1.1 + P.x * .7 + P.z * .5);
    s.albedo = C * float3(.0116, .1441, .2462); s.rough = .1; s.emission = C * C * (float3(.01, .16, .28) * (.25 + 1.3 * cl) + float3(.1, .42, .5) * vein + float3(.12, .5, .7) * f) * pulse;
    #elif defined(_LAKE)
    float2 p = P.xz, par = vd.xz / max(vd.y, .22); float3 a = ICE(p * .055), b = ICE(p * .13 + .37 - par * .05), c = ICE(p * .031 + .71 - par * .045), d = ICE(p * .5); float cloud = smoothstep(.35, .8, b.g * .6 + c.g * .5);
    float3 deep = lerp(float3(.006, .035, .06), float3(.03, .13, .18), cloud) + float3(.1, .26, .32) * c.r * .55 + float3(.18, .38, .44) * b.r * .5; deep = lerp(deep, float3(.62, .8, .88), saturate(a.r * 1.1 + d.b * .16) * .75);
    float n = ICE(p * .021 + .13).g * .65 + ICE(p * .09).g * .35, snow = smoothstep(.56, .66, n + (C.r - .5) * 1.2) * .94; s.albedo = lerp(deep, float3(.7, .78, .9), snow); s.emission = float3(.01, .045, .06) * (cloud + c.r) * (1 - snow);
    float h = ICE(p * .17).g; float3 g = float3(h - ICE(p * .17 + float2(.012, 0)).g, 0, h - ICE(p * .17 + float2(0, .012)).g) * 1.1; s.normal = normalize(s.normal + Flip(g)); s.rough = lerp(.16 + (a.g - .4) * .3 + a.r * .35, .92, snow);
    #else
    float3 w = pow(abs(N), 4); w /= w.x + w.y + w.z; float3 pp = P * .16, a = Tap(pp, w), b = Tap(pp * .6 - vd * .09 + .31, w), d = Tap(P * .7, w); float f = 1 - saturate(dot(vd, N));
    float3 deep = lerp(float3(.035, .15, .24), float3(.16, .4, .52), b.g); deep = lerp(deep, float3(.42, .68, .8), smoothstep(.3, .9, a.g) * .55); deep += float3(.3, .5, .56) * (b.r * .35 + a.r * .45) + float3(.12, .2, .22) * d.b * .5; deep *= C * C;
    #if defined(_CAVE)
    deep *= .8; s.ao = .3;
    #endif
    float snow = smoothstep(.45, .8, N.y + (d.g - .5) * .5); s.albedo = lerp(deep, float3(.74, .82, .93), snow); s.emission = (float3(.05, .3, .42) * (.35 + b.g) + float3(.12, .42, .5) * b.r) * C.b * (1 - snow) * _Glow * (.5 + 1.4 * f);
    float3 g = (Tap(P * .33 + .2, float3(.34, .33, .33)) - Tap(P * .33 + .215, .33)) * 2.2; s.normal = normalize(s.normal + Flip(g)); s.rough = lerp(.16 + (d.g - .4) * .3 + d.r * .35, .92, snow);
    #endif
    #endif
}
