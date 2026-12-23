// Cut-out cards, shared by every pass of Cut.shader.
#include "Lumen.hlsl"
TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial) float4 _Lift; float _Cutoff, _Rough; CBUFFER_END
void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
{
    float T = _Time.y;
    #if defined(_BANNER)
    float k = 1 - v.uv.y, ph = -p.x * .6 + p.z * .6; p += n * (sin(T * 2.1 + ph - k * 4) * .16 + sin(T * 3.7 + ph * 2 - k * 7 + v.uv.x * 3) * .06 + .12) * k;
    #elif defined(_DRAPE)
    float w = -p.y, ph = T * 1.6 - o.x * .7 + o.z * .5; float x = p.x; p.z += w * w * .5 * (.35 + .5 * sin(ph)) + w * .16 * sin(ph * 1.7 - w * 7 - x * 3); p.x -= w * .03 * sin(ph * 1.2 - w * 5); n = normalize(float3(.12 * cos(-x * 17 + T - o.x), .25 * sin(T * 2.7 + p.y * 7), 1));
    #elif defined(_INSTANCED) // only the pines: measured from the foot of the tree, while merged meshes such as the webs are measured from the middle of the world
    float ph = -o.x * .4 + o.z * .3, k = p.y * .012 * length(p.xz) + p.y * p.y * .0006; p.x -= sin(T * 1.1 + ph) * k; p.z += cos(T * .9 + ph) * k * .6;
    #endif
}
void Paint(Varyings i, bool front, inout Surf s)
{
    float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(t.a - _Cutoff); s.rough = _Rough;
    #if defined(_BANNER) || defined(_DRAPE)
    if (!front) s.normal = -s.normal; s.albedo = t.rgb; s.emission = t.rgb * _Lift.rgb;
    #if defined(_BANNER)
    s.albedo *= i.color.rgb;
    #endif
    #else
    float up = front ? 1 : 0; s.albedo = t.rgb; if (i.uv.x < .75) { float sn = smoothstep(.02, .16, dot(t.rgb, .33) + .05); s.albedo = lerp(t.rgb, float3(.66, .75, .88), up * (.3 + .6 * sn) * i.color.b) * lerp(.55, 1, up); } s.albedo *= i.color.rgb;
    #endif
}
