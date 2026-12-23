// Fur in layers: the same body drawn again and again, each time a little further out, with only the hairs that reach that far left. Made for the nine-tailed fox: lengths and colours are laid out on its resting pose.
#include "Assets/Shaders/Lumen.hlsl"
CBUFFER_START(UnityPerMaterial) float4 _Hot, _Hot2; float _H, _Flash, _Dissolve, _GlowK; CBUFFER_END
static const float Size = 2.5; static const float3 Rump = float3(0, 1, -.72);

/** 1 on the tails. q: the resting pose at the size it was modelled in. */
float Tail(float3 q) { return smoothstep(-.7, -.82, q.z) * smoothstep(.62, .78, q.y); }
/** Which way the hair lies: back and down, on the tails away from the body. */
float3 Lie(float3 q) { return normalize(lerp(float3(0, -.45, -1), normalize(q - Rump + float3(0, 0, -.001)), Tail(q))); }
/** How long the hair is, in metres. */
float Length(float3 q, float3 col, float4 fx)
{
    if (fx.w > .3 || fx.z < .5 || (fx.y > .1 && Tail(q) < .5)) return 0; if (col.r > col.g * 4 && q.z > .22 && q.z < .64 && q.y > .85) return 0; // bell, claws, eyes and the shrine rope stay bare
    float t = length(q - Rump) / 1.72, tail = Tail(q), rope = abs(q.z - .44 + (q.y - 1.06) * .536) / 1.134;
    float body = lerp(.03, .085, smoothstep(.35, .75, q.y)); body = lerp(body, .13, smoothstep(.1, .35, q.z) * smoothstep(.7, .88, q.y)); body *= lerp(.25, 1, smoothstep(.02, .08, rope)); body = lerp(body, .016, smoothstep(.72, .86, q.z)); body = lerp(body, .06, smoothstep(.055, .09, abs(q.x)) * smoothstep(1.35, 1.29, q.y) * smoothstep(.92, .84, q.z)); body = lerp(body, .014, smoothstep(1.4, 1.46, q.y)); // short on the face and ears, a ruff on the cheeks
    return lerp(body, .05 + .17 * pow(saturate(sin(3.14159 * saturate(t * .86 + .06))), .8), tail);
}
void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
{
    float3 q = Flip(v.bindPos) / Size, bn = normalize(v.bindNormal), bt = BindTangent(bn), bb = cross(bn, bt), on = normalize(n), ot = normalize(v.tangentOS.xyz + 1e-6), ob = cross(on, ot);
    if (_H <= 0) return; float L = Length(q, v.color.rgb, v.a), k = Tail(q); float3 f = Flip(Lie(q)), way = ot * dot(f, bt) + ob * dot(f, bb); // the lie of the hair, turned with the bones
    p += on * (L * _H * lerp(.8, 1, k)) + way * (L * _H * _H * 1.1) + float3(0, -1, 0) * (L * _H * _H * .25) + sin(_Time.y * 2.3 + v.bindPos.zxy * 1.7) * (L * _H * _H * .1);
}
void Paint(Varyings i, bool front, inout Surf s)
{
    float3 P = Flip(i.bp); float edge = 0;
    if (_Dissolve > 0) { float d = (n3(P * 2.4) * .6 + n3(P * 6.2) * .4) * .62 + .19, th = _Dissolve * 1.02; clip(d - th); edge = 1 - smoothstep(0, .07, d - th); }
    #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
    float3 q = P / Size, f = Lie(q); float4 fx = i.a; float L = Length(q, i.color.rgb, fx), k = Tail(q); if (_H > 0) clip(L - .008);
    // long along the lie of the hair and fine across it, so that it reads as strands from any side
    float3 r = P - Rump * Size; float far = length(r); float3 c = k > .5 ? r / max(far, .1) * 85 + r * 2.5 : (P - f * dot(P, f) * .9) * lerp(62, 80, smoothstep(.7, .85, q.z));
    float hair = n3(c) * .6 + n3(c.zxy * 2.3 + 5) * .4, tuft = lerp(n3(c * .17 + 9), .55, smoothstep(.7, .84, q.z)), blur = saturate(length(fwidth(P)) * 30 - .3); hair = lerp(hair, .5, blur * .8);
    clip(_H > 0 ? hair * .72 + tuft * .42 - lerp(.3, .82, _H) : 1);
    float3 V = GetWorldSpaceNormalizeViewDir(i.ws); s.normal = normalize(i.n) * (front ? 1 : -1); float fr = pow(saturate(1 - abs(dot(s.normal, V))), 3), furry = step(.008, L);
    float t = length(q - Rump) / 1.72; float3 white = float3(.66, .62, .57), tip = lerp(float3(.5, .03, .02), float3(.24, .008, .02), smoothstep(.85, 1.05, t)); if (furry > 0 && q.z > .7 && i.color.r < i.color.g * 3 && i.color.g > .1) s.albedo = white; s.albedo = lerp(s.albedo, lerp(white, tip, smoothstep(.6, .84, t + (hair - .5) * .35)), k * furry);
    if (q.y < .72 && i.color.r > i.color.g * 4) s.albedo *= float3(.38, .6, .7); fx.y *= 1 - .9 * k; // socks of a deep red; the tips of the tails are hair, not embers
    s.albedo *= lerp(1, lerp(L < .03 ? .75 : .42, 1.12, _H) * lerp(.72 + .56 * hair, .86 + .28 * hair, smoothstep(.7, .84, q.z)) * lerp(.85, 1.1, tuft), furry); s.normal = normalize(s.normal + BindToWorld(i, Flip(f)) * (.35 * furry * (hair - .2)));
    s.rough = clamp(lerp(fx.z, .72, furry), .12, 1); s.metal = fx.w; s.spec = lerp(1, .45, furry); s.ao = lerp(1, lerp(.55, 1, _H), furry); s.thin = 0;
    float heat = saturate(_GlowK - 1); s.emission = lerp(_Hot.rgb, _Hot2.rgb, fx.y * .4) * fx.y * (1.15 + 1.1 * heat) + _Hot.rgb * fr * (.05 + .14 * heat) * (.3 + .7 * _H) + float3(1, .78, .6) * _Flash * (.17 + fr) + lerp(_Hot.rgb, _Hot2.rgb, .4) * edge * 3.5;
    #endif
}
