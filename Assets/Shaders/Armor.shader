// The Lumen Warden: worn plate, mail and trim with light running through the engraved channels.
Shader "Lumen/Armor"
{
    Properties
    {
        tA1("Relief", 2D) = "gray" {} tA2("Wear", 2D) = "gray" {} tDet("Detail", 2D) = "gray" {} tChain("Mail", 2D) = "gray" {} _A("Energy A", Color) = (0.07,0.9,1,1) _B("Energy B", Color) = (0.1,1,0.6,1) _MetalCol("Metal", Color) = (0.4,0.45,0.5,1) _TrimCol("Trim", Color) = (0.6,0.55,0.47,1) _ClothCol("Cloth", Color) = (0.08,0.21,0.26,1)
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
        TEXTURE2D(tA1); TEXTURE2D(tA2); TEXTURE2D(tDet); TEXTURE2D(tChain); SAMPLER(sampler_tA1); SAMPLER(sampler_tDet);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float D = Burn(P);
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float4 M = i.a, K = i.b; float2 uv = i.uv; float cl = saturate(M.z), solid = saturate(M.w), mail = step(1.5, M.z); float4 a1 = SAMPLE_TEXTURE2D(tA1, sampler_tA1, uv), a2 = SAMPLE_TEXTURE2D(tA2, sampler_tA1, uv), ch = SAMPLE_TEXTURE2D(tChain, sampler_tDet, uv);
            a1 = lerp(a1, float4(.5, .5, 0, 0), cl); a2 = lerp(a2, float4(.5, 0, 0, 0), cl); float3 w = pow(abs(normalize(BN)), 5); w /= w.x + w.y + w.z; float3 q = P * 5.5;
            float4 dX = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.zy), dY = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xz), dZ = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xy), det = dX * w.x + dY * w.y + dZ * w.z;
            float trim = max(M.y, a1.a * (1 - cl) * (1 - solid)), plate = M.x * (1 - trim), cav = smoothstep(.18, .5, a2.r), wear = smoothstep(.6, .78, a2.r + (det.a - .5) * .35); float3 steel = float3(.5, .52, .55), alb = _MetalCol.rgb * plate + _TrimCol.rgb * trim + _ClothCol.rgb * cl + steel * max(0, 1 - plate - trim - cl - solid);
            alb *= lerp(.2, 1, cav); alb = lerp(alb, lerp(alb * 1.9, steel, .35), wear * .55 * (1 - cl) * (1 - trim)); alb *= lerp(.72, 1.22, det.a); alb = lerp(alb, alb * float3(1.1, .86, .7), smoothstep(.62, .85, det.b) * .45 * (1 - cl)); alb = lerp(alb, float3(.34, .36, .39) * lerp(.12, 1, ch.b), mail); alb *= K.y; alb *= 1 - solid * .9;
            s.albedo = alb; s.rough = lerp(clamp(K.x + (det.b - .5) * .3 * (1 - cl) + (1 - cav) * .3 - wear * .1 - trim * .06, .13, 1), .42, mail); s.metal = lerp(1, mail * .9, cl) * lerp(.55, 1, cav); s.ao = lerp(.45, 1, cav) * saturate(K.y);
            float3 g = 0; float2 u = dX.xy * 2 - 1; g += float3(0, u.y, u.x) * w.x; u = dY.xy * 2 - 1; g += float3(u.x, 0, u.y) * w.y; u = dZ.xy * 2 - 1; g += float3(u.x, u.y, 0) * w.z;
            float3 N = s.normal * (front ? 1 : -1), dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(uv), uy = ddy(uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float dd = max(dot(T, T), dot(B, B)), sc = dd == 0 ? 0 : rsqrt(dd) * sign(dot(dx, r1)); float2 mN = lerp(a1.xy * 2 - 1, ch.xy * 2 - 1, mail); if (cl > .5 && mail < .5) mN = 0;
            float3 V = GetWorldSpaceNormalizeViewDir(i.ws); s.normal = normalize(N + (T * mN.x + B * mN.y) * sc * 1.15 + BindToWorld(i, Flip(g)) * (.17 + cl * .2) * (1 - solid));
            float f = K.z, gl = a1.b + a2.g * smoothstep(.5, 3, _Tier) * .85; gl *= lerp(1, solid, step(.01, solid)); gl = max(gl * K.w, 0); float3 ec = Energy(f); float pu = Pulse(f); float3 e = lerp(ec, 1, .22 * gl * saturate(pu - .4) * (1 - _Rainbow * .6)) * gl * (1.05 + 1.05 * pu) * _GlowK * (1 + _Boost) * 1.5;
            float nv = saturate(dot(V, N)), fr = pow(1 - nv, 3.6); e += ec * fr * (.22 + .3 * _Boost) * _GlowK * (1 - solid) * K.y; e += ec * SAMPLE_TEXTURE2D_LOD(tA1, sampler_tA1, uv, 4.5).b * (1 - cl) * .14 * _GlowK * (1 - solid);
            s.emission = e + float3(1, .85, .8) * _Flash * (.25 + .9 * fr) + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
            #endif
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
        TEXTURE2D(tA1); TEXTURE2D(tA2); TEXTURE2D(tDet); TEXTURE2D(tChain); SAMPLER(sampler_tA1); SAMPLER(sampler_tDet);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float D = Burn(P);
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float4 M = i.a, K = i.b; float2 uv = i.uv; float cl = saturate(M.z), solid = saturate(M.w), mail = step(1.5, M.z); float4 a1 = SAMPLE_TEXTURE2D(tA1, sampler_tA1, uv), a2 = SAMPLE_TEXTURE2D(tA2, sampler_tA1, uv), ch = SAMPLE_TEXTURE2D(tChain, sampler_tDet, uv);
            a1 = lerp(a1, float4(.5, .5, 0, 0), cl); a2 = lerp(a2, float4(.5, 0, 0, 0), cl); float3 w = pow(abs(normalize(BN)), 5); w /= w.x + w.y + w.z; float3 q = P * 5.5;
            float4 dX = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.zy), dY = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xz), dZ = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xy), det = dX * w.x + dY * w.y + dZ * w.z;
            float trim = max(M.y, a1.a * (1 - cl) * (1 - solid)), plate = M.x * (1 - trim), cav = smoothstep(.18, .5, a2.r), wear = smoothstep(.6, .78, a2.r + (det.a - .5) * .35); float3 steel = float3(.5, .52, .55), alb = _MetalCol.rgb * plate + _TrimCol.rgb * trim + _ClothCol.rgb * cl + steel * max(0, 1 - plate - trim - cl - solid);
            alb *= lerp(.2, 1, cav); alb = lerp(alb, lerp(alb * 1.9, steel, .35), wear * .55 * (1 - cl) * (1 - trim)); alb *= lerp(.72, 1.22, det.a); alb = lerp(alb, alb * float3(1.1, .86, .7), smoothstep(.62, .85, det.b) * .45 * (1 - cl)); alb = lerp(alb, float3(.34, .36, .39) * lerp(.12, 1, ch.b), mail); alb *= K.y; alb *= 1 - solid * .9;
            s.albedo = alb; s.rough = lerp(clamp(K.x + (det.b - .5) * .3 * (1 - cl) + (1 - cav) * .3 - wear * .1 - trim * .06, .13, 1), .42, mail); s.metal = lerp(1, mail * .9, cl) * lerp(.55, 1, cav); s.ao = lerp(.45, 1, cav) * saturate(K.y);
            float3 g = 0; float2 u = dX.xy * 2 - 1; g += float3(0, u.y, u.x) * w.x; u = dY.xy * 2 - 1; g += float3(u.x, 0, u.y) * w.y; u = dZ.xy * 2 - 1; g += float3(u.x, u.y, 0) * w.z;
            float3 N = s.normal * (front ? 1 : -1), dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(uv), uy = ddy(uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float dd = max(dot(T, T), dot(B, B)), sc = dd == 0 ? 0 : rsqrt(dd) * sign(dot(dx, r1)); float2 mN = lerp(a1.xy * 2 - 1, ch.xy * 2 - 1, mail); if (cl > .5 && mail < .5) mN = 0;
            float3 V = GetWorldSpaceNormalizeViewDir(i.ws); s.normal = normalize(N + (T * mN.x + B * mN.y) * sc * 1.15 + BindToWorld(i, Flip(g)) * (.17 + cl * .2) * (1 - solid));
            float f = K.z, gl = a1.b + a2.g * smoothstep(.5, 3, _Tier) * .85; gl *= lerp(1, solid, step(.01, solid)); gl = max(gl * K.w, 0); float3 ec = Energy(f); float pu = Pulse(f); float3 e = lerp(ec, 1, .22 * gl * saturate(pu - .4) * (1 - _Rainbow * .6)) * gl * (1.05 + 1.05 * pu) * _GlowK * (1 + _Boost) * 1.5;
            float nv = saturate(dot(V, N)), fr = pow(1 - nv, 3.6); e += ec * fr * (.22 + .3 * _Boost) * _GlowK * (1 - solid) * K.y; e += ec * SAMPLE_TEXTURE2D_LOD(tA1, sampler_tA1, uv, 4.5).b * (1 - cl) * .14 * _GlowK * (1 - solid);
            s.emission = e + float3(1, .85, .8) * _Flash * (.25 + .9 * fr) + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
            #endif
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
        TEXTURE2D(tA1); TEXTURE2D(tA2); TEXTURE2D(tDet); TEXTURE2D(tChain); SAMPLER(sampler_tA1); SAMPLER(sampler_tDet);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float D = Burn(P);
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float4 M = i.a, K = i.b; float2 uv = i.uv; float cl = saturate(M.z), solid = saturate(M.w), mail = step(1.5, M.z); float4 a1 = SAMPLE_TEXTURE2D(tA1, sampler_tA1, uv), a2 = SAMPLE_TEXTURE2D(tA2, sampler_tA1, uv), ch = SAMPLE_TEXTURE2D(tChain, sampler_tDet, uv);
            a1 = lerp(a1, float4(.5, .5, 0, 0), cl); a2 = lerp(a2, float4(.5, 0, 0, 0), cl); float3 w = pow(abs(normalize(BN)), 5); w /= w.x + w.y + w.z; float3 q = P * 5.5;
            float4 dX = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.zy), dY = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xz), dZ = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xy), det = dX * w.x + dY * w.y + dZ * w.z;
            float trim = max(M.y, a1.a * (1 - cl) * (1 - solid)), plate = M.x * (1 - trim), cav = smoothstep(.18, .5, a2.r), wear = smoothstep(.6, .78, a2.r + (det.a - .5) * .35); float3 steel = float3(.5, .52, .55), alb = _MetalCol.rgb * plate + _TrimCol.rgb * trim + _ClothCol.rgb * cl + steel * max(0, 1 - plate - trim - cl - solid);
            alb *= lerp(.2, 1, cav); alb = lerp(alb, lerp(alb * 1.9, steel, .35), wear * .55 * (1 - cl) * (1 - trim)); alb *= lerp(.72, 1.22, det.a); alb = lerp(alb, alb * float3(1.1, .86, .7), smoothstep(.62, .85, det.b) * .45 * (1 - cl)); alb = lerp(alb, float3(.34, .36, .39) * lerp(.12, 1, ch.b), mail); alb *= K.y; alb *= 1 - solid * .9;
            s.albedo = alb; s.rough = lerp(clamp(K.x + (det.b - .5) * .3 * (1 - cl) + (1 - cav) * .3 - wear * .1 - trim * .06, .13, 1), .42, mail); s.metal = lerp(1, mail * .9, cl) * lerp(.55, 1, cav); s.ao = lerp(.45, 1, cav) * saturate(K.y);
            float3 g = 0; float2 u = dX.xy * 2 - 1; g += float3(0, u.y, u.x) * w.x; u = dY.xy * 2 - 1; g += float3(u.x, 0, u.y) * w.y; u = dZ.xy * 2 - 1; g += float3(u.x, u.y, 0) * w.z;
            float3 N = s.normal * (front ? 1 : -1), dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(uv), uy = ddy(uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float dd = max(dot(T, T), dot(B, B)), sc = dd == 0 ? 0 : rsqrt(dd) * sign(dot(dx, r1)); float2 mN = lerp(a1.xy * 2 - 1, ch.xy * 2 - 1, mail); if (cl > .5 && mail < .5) mN = 0;
            float3 V = GetWorldSpaceNormalizeViewDir(i.ws); s.normal = normalize(N + (T * mN.x + B * mN.y) * sc * 1.15 + BindToWorld(i, Flip(g)) * (.17 + cl * .2) * (1 - solid));
            float f = K.z, gl = a1.b + a2.g * smoothstep(.5, 3, _Tier) * .85; gl *= lerp(1, solid, step(.01, solid)); gl = max(gl * K.w, 0); float3 ec = Energy(f); float pu = Pulse(f); float3 e = lerp(ec, 1, .22 * gl * saturate(pu - .4) * (1 - _Rainbow * .6)) * gl * (1.05 + 1.05 * pu) * _GlowK * (1 + _Boost) * 1.5;
            float nv = saturate(dot(V, N)), fr = pow(1 - nv, 3.6); e += ec * fr * (.22 + .3 * _Boost) * _GlowK * (1 - solid) * K.y; e += ec * SAMPLE_TEXTURE2D_LOD(tA1, sampler_tA1, uv, 4.5).b * (1 - cl) * .14 * _GlowK * (1 - solid);
            s.emission = e + float3(1, .85, .8) * _Flash * (.25 + .9 * fr) + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
            #endif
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
        TEXTURE2D(tA1); TEXTURE2D(tA2); TEXTURE2D(tDet); TEXTURE2D(tChain); SAMPLER(sampler_tA1); SAMPLER(sampler_tDet);
        CBUFFER_START(UnityPerMaterial) float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost; CBUFFER_END
        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float D = Burn(P);
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float4 M = i.a, K = i.b; float2 uv = i.uv; float cl = saturate(M.z), solid = saturate(M.w), mail = step(1.5, M.z); float4 a1 = SAMPLE_TEXTURE2D(tA1, sampler_tA1, uv), a2 = SAMPLE_TEXTURE2D(tA2, sampler_tA1, uv), ch = SAMPLE_TEXTURE2D(tChain, sampler_tDet, uv);
            a1 = lerp(a1, float4(.5, .5, 0, 0), cl); a2 = lerp(a2, float4(.5, 0, 0, 0), cl); float3 w = pow(abs(normalize(BN)), 5); w /= w.x + w.y + w.z; float3 q = P * 5.5;
            float4 dX = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.zy), dY = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xz), dZ = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xy), det = dX * w.x + dY * w.y + dZ * w.z;
            float trim = max(M.y, a1.a * (1 - cl) * (1 - solid)), plate = M.x * (1 - trim), cav = smoothstep(.18, .5, a2.r), wear = smoothstep(.6, .78, a2.r + (det.a - .5) * .35); float3 steel = float3(.5, .52, .55), alb = _MetalCol.rgb * plate + _TrimCol.rgb * trim + _ClothCol.rgb * cl + steel * max(0, 1 - plate - trim - cl - solid);
            alb *= lerp(.2, 1, cav); alb = lerp(alb, lerp(alb * 1.9, steel, .35), wear * .55 * (1 - cl) * (1 - trim)); alb *= lerp(.72, 1.22, det.a); alb = lerp(alb, alb * float3(1.1, .86, .7), smoothstep(.62, .85, det.b) * .45 * (1 - cl)); alb = lerp(alb, float3(.34, .36, .39) * lerp(.12, 1, ch.b), mail); alb *= K.y; alb *= 1 - solid * .9;
            s.albedo = alb; s.rough = lerp(clamp(K.x + (det.b - .5) * .3 * (1 - cl) + (1 - cav) * .3 - wear * .1 - trim * .06, .13, 1), .42, mail); s.metal = lerp(1, mail * .9, cl) * lerp(.55, 1, cav); s.ao = lerp(.45, 1, cav) * saturate(K.y);
            float3 g = 0; float2 u = dX.xy * 2 - 1; g += float3(0, u.y, u.x) * w.x; u = dY.xy * 2 - 1; g += float3(u.x, 0, u.y) * w.y; u = dZ.xy * 2 - 1; g += float3(u.x, u.y, 0) * w.z;
            float3 N = s.normal * (front ? 1 : -1), dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(uv), uy = ddy(uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float dd = max(dot(T, T), dot(B, B)), sc = dd == 0 ? 0 : rsqrt(dd) * sign(dot(dx, r1)); float2 mN = lerp(a1.xy * 2 - 1, ch.xy * 2 - 1, mail); if (cl > .5 && mail < .5) mN = 0;
            float3 V = GetWorldSpaceNormalizeViewDir(i.ws); s.normal = normalize(N + (T * mN.x + B * mN.y) * sc * 1.15 + BindToWorld(i, Flip(g)) * (.17 + cl * .2) * (1 - solid));
            float f = K.z, gl = a1.b + a2.g * smoothstep(.5, 3, _Tier) * .85; gl *= lerp(1, solid, step(.01, solid)); gl = max(gl * K.w, 0); float3 ec = Energy(f); float pu = Pulse(f); float3 e = lerp(ec, 1, .22 * gl * saturate(pu - .4) * (1 - _Rainbow * .6)) * gl * (1.05 + 1.05 * pu) * _GlowK * (1 + _Boost) * 1.5;
            float nv = saturate(dot(V, N)), fr = pow(1 - nv, 3.6); e += ec * fr * (.22 + .3 * _Boost) * _GlowK * (1 - solid) * K.y; e += ec * SAMPLE_TEXTURE2D_LOD(tA1, sampler_tA1, uv, 4.5).b * (1 - cl) * .14 * _GlowK * (1 - solid);
            s.emission = e + float3(1, .85, .8) * _Flash * (.25 + .9 * fr) + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
            #endif
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
