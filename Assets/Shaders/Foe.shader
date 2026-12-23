// Creatures of the forest: skin, cloth, metal and rock on one mesh, with a hit flash, glowing cracks and a burning dissolve.
Shader "Lumen/Foe"
{
    Properties
    {
        _MainTex("Map", 2D) = "white" {} _BumpMap("Normal", 2D) = "bump" {} _Crack("Cracks", 2D) = "black" {}
        _Tile("Tiles, detail, normal, noise", Vector) = (3,0.75,0.55,13) _Edge("Edge", Color) = (1,0.55,0.12,1) _Rim("Rim", Float) = 0.04 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _GlowK("Glow", Float) = 1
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
            #pragma shader_feature_local _ _ROCK _CRACKED
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_linear_repeat_aniso8); TEXTURE2D(_BumpMap); TEXTURE2D(_Crack);
        CBUFFER_START(UnityPerMaterial) float4 _Tile, _Edge; float _Rim, _Flash, _Dissolve, _GlowK; CBUFFER_END
        float3 TriW(float3 n, float k) { float3 w = pow(abs(normalize(n)), k); return w / (w.x + w.y + w.z); }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float edge = 0;
            if (_Dissolve > 0) { float d = n3(P * _Tile.w) * .65 + n3(P * _Tile.w * 2.7) * .35, th = _Dissolve * 1.02; d = d * .86 + .07; clip(d - th); edge = (1 - smoothstep(0, .09, d - th)) * smoothstep(0, .08, _Dissolve); }
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 w = TriW(BN, 4), q = P * _Tile.x, V = GetWorldSpaceNormalizeViewDir(i.ws); float2 X = q.zy, Y = q.xz, Z = q.xy;
            #define TRI3(T) (SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, X) * w.x + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Y) * w.y + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Z) * w.z)
            float2 nx = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, X).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Y).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Z).xy * 2 - 1;
            float3 pb = float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.xy, 0) * w.z, mean = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat_aniso8, .5, 12).rgb, tex = TRI3(_MainTex).rgb;
            #if defined(_CRACKED)
            // the mimic: glow in the cracks of the wood
            float4 fx = i.a; float2 cx = P.zy, cy = P.xz, cz = P.xy; float4 cr = SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cx) * w.x + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cy) * w.y + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cz) * w.z;
            float3 D = clamp(tex / max(mean, .03), 0, 2.5); s.albedo *= lerp(1, D, .7); s.rough = clamp(fx.z * (.75 + .5 * dot(D, .33)) + (.5 - cr.g) * .25, .12, 1); s.metal = fx.w; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * .75)));
            s.emission = lerp(_Edge.rgb, float3(1, .8, .3), fx.y * .4) * fx.y * (1.15 + 1.1 * saturate(_GlowK - 1));
            #else
            float3 mat = i.a.xyz; float lum = dot(tex, float3(.3, .6, .1)) / max(.02, dot(mean, float3(.3, .6, .1))); s.albedo *= lerp(1, clamp(lum, .25, 2.2), _Tile.y * (1 - min(1, mat.z))); float crk = 0;
            #if defined(_ROCK)
            { float3 r = P * 1.15 + float3(3.1, 0, 7.7); r += (float3(n3(r * 2.6), n3(r * 2.6 + 9), n3(r * 2.6 + 21)) - .5) * .7; float a = abs(n3(r) - .5) * 2, b = abs(n3(r * 2.3 + 4) - .5) * 2, msk = smoothstep(.42, .6, n3(P * .55 + 11)), px = max(1e-5, (length(ddx(P)) + length(ddy(P))) * .75), da = a / max(.8, fwidth(a) / px), db = b / max(1.6, fwidth(b) / px);
              crk = smoothstep(.02, .004, da) * msk; float drk = max(smoothstep(.06, .012, da), smoothstep(.03, 0, db) * .8); s.albedo *= 1 - .72 * drk * (1 - min(1, mat.z)); s.ao *= 1 - .5 * drk; }
            #endif
            s.rough = clamp(mat.x * lerp(1, 1.25 - .25 * lum, .7), .06, 1); s.metal = max(0, mat.y); s.spec = 1 + min(0, mat.y); s.ao *= 1 + min(0, mat.y) * .6; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * _Tile.z)));
            s.emission = i.color.rgb * mat.z * _GlowK * 1.3 + _Edge.rgb * crk * .75 * _GlowK * (.55 + .6 * n3(P * 3));
            #endif
            float fr = pow(1 - saturate(dot(s.normal, V)), 3); s.emission += (s.albedo * .6 + .02) * fr * _Rim * 2 + float3(1, .82, .62) * _Flash * (.2 + fr * .7) + _Edge.rgb * edge * 3.2;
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
            #pragma shader_feature_local _ _ROCK _CRACKED
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_linear_repeat_aniso8); TEXTURE2D(_BumpMap); TEXTURE2D(_Crack);
        CBUFFER_START(UnityPerMaterial) float4 _Tile, _Edge; float _Rim, _Flash, _Dissolve, _GlowK; CBUFFER_END
        float3 TriW(float3 n, float k) { float3 w = pow(abs(normalize(n)), k); return w / (w.x + w.y + w.z); }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float edge = 0;
            if (_Dissolve > 0) { float d = n3(P * _Tile.w) * .65 + n3(P * _Tile.w * 2.7) * .35, th = _Dissolve * 1.02; d = d * .86 + .07; clip(d - th); edge = (1 - smoothstep(0, .09, d - th)) * smoothstep(0, .08, _Dissolve); }
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 w = TriW(BN, 4), q = P * _Tile.x, V = GetWorldSpaceNormalizeViewDir(i.ws); float2 X = q.zy, Y = q.xz, Z = q.xy;
            #define TRI3(T) (SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, X) * w.x + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Y) * w.y + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Z) * w.z)
            float2 nx = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, X).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Y).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Z).xy * 2 - 1;
            float3 pb = float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.xy, 0) * w.z, mean = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat_aniso8, .5, 12).rgb, tex = TRI3(_MainTex).rgb;
            #if defined(_CRACKED)
            // the mimic: glow in the cracks of the wood
            float4 fx = i.a; float2 cx = P.zy, cy = P.xz, cz = P.xy; float4 cr = SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cx) * w.x + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cy) * w.y + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cz) * w.z;
            float3 D = clamp(tex / max(mean, .03), 0, 2.5); s.albedo *= lerp(1, D, .7); s.rough = clamp(fx.z * (.75 + .5 * dot(D, .33)) + (.5 - cr.g) * .25, .12, 1); s.metal = fx.w; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * .75)));
            s.emission = lerp(_Edge.rgb, float3(1, .8, .3), fx.y * .4) * fx.y * (1.15 + 1.1 * saturate(_GlowK - 1));
            #else
            float3 mat = i.a.xyz; float lum = dot(tex, float3(.3, .6, .1)) / max(.02, dot(mean, float3(.3, .6, .1))); s.albedo *= lerp(1, clamp(lum, .25, 2.2), _Tile.y * (1 - min(1, mat.z))); float crk = 0;
            #if defined(_ROCK)
            { float3 r = P * 1.15 + float3(3.1, 0, 7.7); r += (float3(n3(r * 2.6), n3(r * 2.6 + 9), n3(r * 2.6 + 21)) - .5) * .7; float a = abs(n3(r) - .5) * 2, b = abs(n3(r * 2.3 + 4) - .5) * 2, msk = smoothstep(.42, .6, n3(P * .55 + 11)), px = max(1e-5, (length(ddx(P)) + length(ddy(P))) * .75), da = a / max(.8, fwidth(a) / px), db = b / max(1.6, fwidth(b) / px);
              crk = smoothstep(.02, .004, da) * msk; float drk = max(smoothstep(.06, .012, da), smoothstep(.03, 0, db) * .8); s.albedo *= 1 - .72 * drk * (1 - min(1, mat.z)); s.ao *= 1 - .5 * drk; }
            #endif
            s.rough = clamp(mat.x * lerp(1, 1.25 - .25 * lum, .7), .06, 1); s.metal = max(0, mat.y); s.spec = 1 + min(0, mat.y); s.ao *= 1 + min(0, mat.y) * .6; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * _Tile.z)));
            s.emission = i.color.rgb * mat.z * _GlowK * 1.3 + _Edge.rgb * crk * .75 * _GlowK * (.55 + .6 * n3(P * 3));
            #endif
            float fr = pow(1 - saturate(dot(s.normal, V)), 3); s.emission += (s.albedo * .6 + .02) * fr * _Rim * 2 + float3(1, .82, .62) * _Flash * (.2 + fr * .7) + _Edge.rgb * edge * 3.2;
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
            #pragma shader_feature_local _ _ROCK _CRACKED
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_linear_repeat_aniso8); TEXTURE2D(_BumpMap); TEXTURE2D(_Crack);
        CBUFFER_START(UnityPerMaterial) float4 _Tile, _Edge; float _Rim, _Flash, _Dissolve, _GlowK; CBUFFER_END
        float3 TriW(float3 n, float k) { float3 w = pow(abs(normalize(n)), k); return w / (w.x + w.y + w.z); }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float edge = 0;
            if (_Dissolve > 0) { float d = n3(P * _Tile.w) * .65 + n3(P * _Tile.w * 2.7) * .35, th = _Dissolve * 1.02; d = d * .86 + .07; clip(d - th); edge = (1 - smoothstep(0, .09, d - th)) * smoothstep(0, .08, _Dissolve); }
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 w = TriW(BN, 4), q = P * _Tile.x, V = GetWorldSpaceNormalizeViewDir(i.ws); float2 X = q.zy, Y = q.xz, Z = q.xy;
            #define TRI3(T) (SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, X) * w.x + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Y) * w.y + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Z) * w.z)
            float2 nx = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, X).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Y).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Z).xy * 2 - 1;
            float3 pb = float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.xy, 0) * w.z, mean = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat_aniso8, .5, 12).rgb, tex = TRI3(_MainTex).rgb;
            #if defined(_CRACKED)
            // the mimic: glow in the cracks of the wood
            float4 fx = i.a; float2 cx = P.zy, cy = P.xz, cz = P.xy; float4 cr = SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cx) * w.x + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cy) * w.y + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cz) * w.z;
            float3 D = clamp(tex / max(mean, .03), 0, 2.5); s.albedo *= lerp(1, D, .7); s.rough = clamp(fx.z * (.75 + .5 * dot(D, .33)) + (.5 - cr.g) * .25, .12, 1); s.metal = fx.w; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * .75)));
            s.emission = lerp(_Edge.rgb, float3(1, .8, .3), fx.y * .4) * fx.y * (1.15 + 1.1 * saturate(_GlowK - 1));
            #else
            float3 mat = i.a.xyz; float lum = dot(tex, float3(.3, .6, .1)) / max(.02, dot(mean, float3(.3, .6, .1))); s.albedo *= lerp(1, clamp(lum, .25, 2.2), _Tile.y * (1 - min(1, mat.z))); float crk = 0;
            #if defined(_ROCK)
            { float3 r = P * 1.15 + float3(3.1, 0, 7.7); r += (float3(n3(r * 2.6), n3(r * 2.6 + 9), n3(r * 2.6 + 21)) - .5) * .7; float a = abs(n3(r) - .5) * 2, b = abs(n3(r * 2.3 + 4) - .5) * 2, msk = smoothstep(.42, .6, n3(P * .55 + 11)), px = max(1e-5, (length(ddx(P)) + length(ddy(P))) * .75), da = a / max(.8, fwidth(a) / px), db = b / max(1.6, fwidth(b) / px);
              crk = smoothstep(.02, .004, da) * msk; float drk = max(smoothstep(.06, .012, da), smoothstep(.03, 0, db) * .8); s.albedo *= 1 - .72 * drk * (1 - min(1, mat.z)); s.ao *= 1 - .5 * drk; }
            #endif
            s.rough = clamp(mat.x * lerp(1, 1.25 - .25 * lum, .7), .06, 1); s.metal = max(0, mat.y); s.spec = 1 + min(0, mat.y); s.ao *= 1 + min(0, mat.y) * .6; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * _Tile.z)));
            s.emission = i.color.rgb * mat.z * _GlowK * 1.3 + _Edge.rgb * crk * .75 * _GlowK * (.55 + .6 * n3(P * 3));
            #endif
            float fr = pow(1 - saturate(dot(s.normal, V)), 3); s.emission += (s.albedo * .6 + .02) * fr * _Rim * 2 + float3(1, .82, .62) * _Flash * (.2 + fr * .7) + _Edge.rgb * edge * 3.2;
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
            #pragma shader_feature_local _ _ROCK _CRACKED
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_linear_repeat_aniso8); TEXTURE2D(_BumpMap); TEXTURE2D(_Crack);
        CBUFFER_START(UnityPerMaterial) float4 _Tile, _Edge; float _Rim, _Flash, _Dissolve, _GlowK; CBUFFER_END
        float3 TriW(float3 n, float k) { float3 w = pow(abs(normalize(n)), k); return w / (w.x + w.y + w.z); }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float edge = 0;
            if (_Dissolve > 0) { float d = n3(P * _Tile.w) * .65 + n3(P * _Tile.w * 2.7) * .35, th = _Dissolve * 1.02; d = d * .86 + .07; clip(d - th); edge = (1 - smoothstep(0, .09, d - th)) * smoothstep(0, .08, _Dissolve); }
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 w = TriW(BN, 4), q = P * _Tile.x, V = GetWorldSpaceNormalizeViewDir(i.ws); float2 X = q.zy, Y = q.xz, Z = q.xy;
            #define TRI3(T) (SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, X) * w.x + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Y) * w.y + SAMPLE_TEXTURE2D(T, sampler_linear_repeat_aniso8, Z) * w.z)
            float2 nx = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, X).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Y).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_BumpMap, sampler_linear_repeat_aniso8, Z).xy * 2 - 1;
            float3 pb = float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.xy, 0) * w.z, mean = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_linear_repeat_aniso8, .5, 12).rgb, tex = TRI3(_MainTex).rgb;
            #if defined(_CRACKED)
            // the mimic: glow in the cracks of the wood
            float4 fx = i.a; float2 cx = P.zy, cy = P.xz, cz = P.xy; float4 cr = SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cx) * w.x + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cy) * w.y + SAMPLE_TEXTURE2D(_Crack, sampler_linear_repeat_aniso8, cz) * w.z;
            float3 D = clamp(tex / max(mean, .03), 0, 2.5); s.albedo *= lerp(1, D, .7); s.rough = clamp(fx.z * (.75 + .5 * dot(D, .33)) + (.5 - cr.g) * .25, .12, 1); s.metal = fx.w; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * .75)));
            s.emission = lerp(_Edge.rgb, float3(1, .8, .3), fx.y * .4) * fx.y * (1.15 + 1.1 * saturate(_GlowK - 1));
            #else
            float3 mat = i.a.xyz; float lum = dot(tex, float3(.3, .6, .1)) / max(.02, dot(mean, float3(.3, .6, .1))); s.albedo *= lerp(1, clamp(lum, .25, 2.2), _Tile.y * (1 - min(1, mat.z))); float crk = 0;
            #if defined(_ROCK)
            { float3 r = P * 1.15 + float3(3.1, 0, 7.7); r += (float3(n3(r * 2.6), n3(r * 2.6 + 9), n3(r * 2.6 + 21)) - .5) * .7; float a = abs(n3(r) - .5) * 2, b = abs(n3(r * 2.3 + 4) - .5) * 2, msk = smoothstep(.42, .6, n3(P * .55 + 11)), px = max(1e-5, (length(ddx(P)) + length(ddy(P))) * .75), da = a / max(.8, fwidth(a) / px), db = b / max(1.6, fwidth(b) / px);
              crk = smoothstep(.02, .004, da) * msk; float drk = max(smoothstep(.06, .012, da), smoothstep(.03, 0, db) * .8); s.albedo *= 1 - .72 * drk * (1 - min(1, mat.z)); s.ao *= 1 - .5 * drk; }
            #endif
            s.rough = clamp(mat.x * lerp(1, 1.25 - .25 * lum, .7), .06, 1); s.metal = max(0, mat.y); s.spec = 1 + min(0, mat.y); s.ao *= 1 + min(0, mat.y) * .6; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * _Tile.z)));
            s.emission = i.color.rgb * mat.z * _GlowK * 1.3 + _Edge.rgb * crk * .75 * _GlowK * (.55 + .6 * n3(P * 3));
            #endif
            float fr = pow(1 - saturate(dot(s.normal, V)), 3); s.emission += (s.albedo * .6 + .02) * fr * _Rim * 2 + float3(1, .82, .62) * _Flash * (.2 + fr * .7) + _Edge.rgb * edge * 3.2;
            #endif
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
