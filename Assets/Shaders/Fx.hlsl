// Shared by the effect shaders: premultiplied output, fog that thins effects out, soft edges against the scene, and noise.
#ifndef FX_INCLUDED
#define FX_INCLUDED
#include "Lumen.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
float _FxTime; float4 _FxLight;
float FogT(float3 ws) { return Fog(float3(1, 1, 1), ws, float3(0, 0, 0)).r; }
/** Fog as a colour to blend towards: rgb and how much of it. */
float4 FogMix(float3 ws) { float t = FogT(ws); return float4(FogTint(_FogCol.rgb, normalize(ws - _WorldSpaceCameraPos)), 1 - t); }
float Soft(float4 cs, float width) { return saturate((LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(cs)), _ZBufferParams) - cs.w) / width); }
float3 ToView(float3 ws) { return mul(UNITY_MATRIX_V, float4(ws, 1)).xyz; }
float4 FromView(float3 v) { return mul(UNITY_MATRIX_P, float4(v, 1)); }
float3 ViewToWorld(float3 v) { return mul(UNITY_MATRIX_I_V, float4(v, 1)).xyz; }
float lineK(float d, float w) { return exp(-d * d / (w * w)); }
static const float2 QUAD[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };
#endif
