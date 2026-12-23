// The hero's cape: woven cloth with a glowing pattern and torn edges.
Shader "Lumen/Cape"
{
    Properties
    {
        _MainTex("Pattern", 2D) = "white" {} _A("Energy A", Color) = (0.07,0.9,1,1) _B("Energy B", Color) = (0.1,1,0.6,1) _MetalCol("Metal", Color) = (0.4,0.45,0.5,1) _TrimCol("Trim", Color) = (0.6,0.55,0.47,1) _ClothCol("Cloth", Color) = (0.08,0.21,0.26,1)
        _GlowK("Glow", Float) = 1 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _Rainbow("Rainbow", Float) = 0 _Tier("Tier", Float) = 0 _Boost("Boost", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } 
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_FORWARD
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 ct = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(ct.g - .5); float2 c = i.uv; float dn = 1 - c.y, D = Burn(float3((c.x - .5) * .9, 1.45 - dn * 1.15, -.2)); if (!front) s.normal = -s.normal;
            float wo = nS(float3(c * float2(5, 7), 1)) * .6 + nS(float3(c * 22, 2)) * .4; s.albedo = _ClothCol.rgb * lerp(.75, 1.5, ct.b) * lerp(.7, 1.25, wo) * lerp(1, .55, dn * dn); s.rough = .86; s.thin = .25;
            float3 ec = Energy(.35 + dn * 1.1), V = GetWorldSpaceNormalizeViewDir(i.ws); float pu = Pulse(.35 + dn * 1.1), nv = abs(dot(V, s.normal)); s.emission = ec * (ct.r * (.3 + .85 * pu) * lerp(.75, 1.35, dn) * 1.4 + smoothstep(.55, 1, dn) * .035 + pow(1 - nv, 4) * .1) * _GlowK * (1 + _Boost * .6) + float3(1, .8, .75) * _Flash * .2 + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_SHADOW
            
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 ct = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(ct.g - .5); float2 c = i.uv; float dn = 1 - c.y, D = Burn(float3((c.x - .5) * .9, 1.45 - dn * 1.15, -.2)); if (!front) s.normal = -s.normal;
            float wo = nS(float3(c * float2(5, 7), 1)) * .6 + nS(float3(c * 22, 2)) * .4; s.albedo = _ClothCol.rgb * lerp(.75, 1.5, ct.b) * lerp(.7, 1.25, wo) * lerp(1, .55, dn * dn); s.rough = .86; s.thin = .25;
            float3 ec = Energy(.35 + dn * 1.1), V = GetWorldSpaceNormalizeViewDir(i.ws); float pu = Pulse(.35 + dn * 1.1), nv = abs(dot(V, s.normal)); s.emission = ec * (ct.r * (.3 + .85 * pu) * lerp(.75, 1.35, dn) * 1.4 + smoothstep(.55, 1, dn) * .035 + pow(1 - nv, 4) * .1) * _GlowK * (1 + _Boost * .6) + float3(1, .8, .75) * _Flash * .2 + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_DEPTH
            
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 ct = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(ct.g - .5); float2 c = i.uv; float dn = 1 - c.y, D = Burn(float3((c.x - .5) * .9, 1.45 - dn * 1.15, -.2)); if (!front) s.normal = -s.normal;
            float wo = nS(float3(c * float2(5, 7), 1)) * .6 + nS(float3(c * 22, 2)) * .4; s.albedo = _ClothCol.rgb * lerp(.75, 1.5, ct.b) * lerp(.7, 1.25, wo) * lerp(1, .55, dn * dn); s.rough = .86; s.thin = .25;
            float3 ec = Energy(.35 + dn * 1.1), V = GetWorldSpaceNormalizeViewDir(i.ws); float pu = Pulse(.35 + dn * 1.1), nv = abs(dot(V, s.normal)); s.emission = ec * (ct.r * (.3 + .85 * pu) * lerp(.75, 1.35, dn) * 1.4 + smoothstep(.55, 1, dn) * .035 + pow(1 - nv, 4) * .1) * _GlowK * (1 + _Boost * .6) + float3(1, .8, .75) * _Flash * .2 + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } 
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_NORMALS
            
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 ct = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(ct.g - .5); float2 c = i.uv; float dn = 1 - c.y, D = Burn(float3((c.x - .5) * .9, 1.45 - dn * 1.15, -.2)); if (!front) s.normal = -s.normal;
            float wo = nS(float3(c * float2(5, 7), 1)) * .6 + nS(float3(c * 22, 2)) * .4; s.albedo = _ClothCol.rgb * lerp(.75, 1.5, ct.b) * lerp(.7, 1.25, wo) * lerp(1, .55, dn * dn); s.rough = .86; s.thin = .25;
            float3 ec = Energy(.35 + dn * 1.1), V = GetWorldSpaceNormalizeViewDir(i.ws); float pu = Pulse(.35 + dn * 1.1), nv = abs(dot(V, s.normal)); s.emission = ec * (ct.r * (.3 + .85 * pu) * lerp(.75, 1.35, dn) * 1.4 + smoothstep(.55, 1, dn) * .035 + pow(1 - nv, 4) * .1) * _GlowK * (1 + _Boost * .6) + float3(1, .8, .75) * _Flash * .2 + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
