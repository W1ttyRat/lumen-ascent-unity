// Shared by every lit Lumen shader: vertex data, optional instancing from a buffer, lighting, fog, and the noise the browser shaders used.
// Mirrored to match the import: "Flip" turns a Unity vector back into the browser game's space, where textures and noise were laid out.
#ifndef LUMEN_INCLUDED
#define LUMEN_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float4 color : COLOR; float2 uv : TEXCOORD0; float4 a : TEXCOORD1; float4 b : TEXCOORD2; float3 bindPos : TEXCOORD3; float3 bindNormal : TEXCOORD4; uint id : SV_InstanceID; };
struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 color : TEXCOORD2; float2 uv : TEXCOORD3; float4 a : TEXCOORD4; float4 b : TEXCOORD5; float3 bp : TEXCOORD6; float3 bn : TEXCOORD7; float4 t : TEXCOORD8; float3 origin : TEXCOORD9; float3 bt : TEXCOORD10; };
struct Surf { float3 albedo; float3 normal; float3 emission; float metal, rough, ao, alpha, thin, spec; };

struct Inst { float4x4 m; float4 c; };
StructuredBuffer<Inst> _Inst; int _InstBase;
float4 _HemiSky, _HemiGround, _FogSun, _FogSunCol, _FogH, _FogCol; float _EnvLift, _AoMore;
TEXTURECUBE(_LumenEnv); SAMPLER(sampler_LumenEnv);

float3 Flip(float3 v) { return float3(-v.x, v.y, v.z); }
float h31(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
#define TRILERP(H) float3 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(lerp(H(i), H(i + float3(1,0,0)), f.x), lerp(H(i + float3(0,1,0)), H(i + float3(1,1,0)), f.x), f.y), lerp(lerp(H(i + float3(0,0,1)), H(i + float3(1,0,1)), f.x), lerp(H(i + float3(0,1,1)), H(i + float3(1,1,1)), f.x), f.y), f.z)
float n3(float3 p) { TRILERP(h31); }
float hS(float3 p) { return frac(sin(dot(p, float3(12.99, 78.23, 37.72))) * 43758.55); }
float nS(float3 p) { TRILERP(hS); }
float h21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float vn(float2 p) { float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1,0)), f.x), lerp(h21(i + float2(0,1)), h21(i + float2(1,1)), f.x), f.y); }
float fb(float2 p) { return vn(p) * .5 + vn(p * 2.1 + 3) * .28 + vn(p * 4.3 + 7) * .22; }

/** The tangent the importer stores for a bind-space normal; the skinned one then tells how the bone turned. */
float3 BindTangent(float3 n) { return normalize(cross(abs(n.y) < .99 ? float3(0, 1, 0) : float3(1, 0, 0), n)); }
/** Bind-space vector (Unity handed) to world space. */
float3 BindToWorld(Varyings i, float3 v) { float3 n = normalize(i.bn), t = BindTangent(n), b = cross(n, t), wn = normalize(i.n), wt = normalize(i.t.xyz); return wt * dot(v, t) + cross(wn, wt) * dot(v, b) + wn * dot(v, n); }

float3 FogTint(float3 base, float3 dir) { float s = max(dot(dir, _FogSun.xyz), 0); return base + _FogSunCol.rgb * _FogSun.w * (pow(s + 1e-4, max(_FogSunCol.w, 1)) * .8 + s * s * .2); }
float3 Fog(float3 c, float3 ws, float3 tint)
{
    float3 ray = ws - _WorldSpaceCameraPos; float fd = length(ray); float3 dir = ray / max(fd, 1e-3);
    float t = exp(-_FogCol.w * _FogCol.w * fd * fd), k = _FogH.z, q = dir.y * fd * k;
    float integral = abs(q) > 1e-3 ? (1 - exp(-clamp(q, -12, 40))) / q : 1;
    t *= lerp(1, exp(-min(_FogH.y * exp(-max(_WorldSpaceCameraPos.y - _FogH.x, -20) * k) * fd * integral, 30)), _FogH.w);
    return lerp(FogTint(_FogCol.rgb, dir) * tint, c, saturate(t));
}

float3 Shade(Surf s, float3 ws, float4 cs, bool transparent)
{
    float3 v = GetWorldSpaceNormalizeViewDir(ws), n = s.normal; float2 suv = GetNormalizedScreenSpaceUV(cs);
    BRDFData brdf; half alpha = 1; InitializeBRDFData(s.albedo, s.metal, half3(0, 0, 0), 1 - s.rough, alpha, brdf); brdf.specular *= s.spec;
    float ssao = transparent ? 1 : pow(saturate(GetScreenSpaceAmbientOcclusion(suv, transparent).indirectAmbientOcclusion), 1 + _AoMore), ao = s.ao * ssao;
    InputData inputData = (InputData)0; inputData.positionWS = ws; inputData.normalWS = n; inputData.viewDirectionWS = v; inputData.normalizedScreenSpaceUV = suv;
    Light sun = GetMainLight(TransformWorldToShadowCoord(ws, transparent), ws, half4(1, 1, 1, 1), true, transparent);
    float shadow = sun.shadowAttenuation, day = lerp(1, s.ao, .35); float3 c = LightingPhysicallyBased(brdf, sun, n, v) * day;
    // light that comes through leaves and grass from behind
    if (s.thin > 0) { float through = saturate(dot(-n, sun.direction) * .6 + .4) * .35 + pow(saturate(dot(-v, sun.direction)), 4) * 1.1; c += s.albedo * lerp(s.albedo, 1, .25) * float3(1.35, 1.2, .5) * sun.color * shadow * through * s.thin; }
    #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1), false); c += LightingPhysicallyBased(brdf, l, n, v);
    LIGHT_LOOP_END
    #endif
    // sky and ground light, then the blurred sky itself
    float3 hemi = lerp(_HemiGround.rgb, _HemiSky.rgb, n.y * .5 + .5) + SAMPLE_TEXTURECUBE_LOD(_LumenEnv, sampler_LumenEnv, n, 6).rgb * _EnvLift;
    float3 multi = max(ao, ao * (1 - (1 - ao) * (1 - s.albedo))); c += brdf.diffuse * hemi * multi;
    float nv = saturate(dot(n, v)), fresnel = Pow4(1 - nv); float3 r = reflect(-v, n);
    c += SAMPLE_TEXTURECUBE_LOD(_LumenEnv, sampler_LumenEnv, r, PerceptualRoughnessToMipmapLevel(brdf.perceptualRoughness)).rgb * _EnvLift * EnvironmentBRDFSpecular(brdf, fresnel) * ao * lerp(1, .55 + .45 * shadow, .6) * smoothstep(-.6, .15, r.y);
    return c + s.emission;
}
#endif
