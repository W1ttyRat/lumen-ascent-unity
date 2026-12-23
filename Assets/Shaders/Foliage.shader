// Leaves, grass, ferns, flowers, ivy and bark: sways in the wind, lets the sun shine through, thins out close to the camera.
Shader "Lumen/Foliage"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1) _MainTex("Map", 2D) = "white" {} _BumpMap("Normal", 2D) = "bump" {} _RoughMap("Occlusion and roughness", 2D) = "white" {}
        _Cutoff("Cutoff", Float) = 0 _Thin("Light through", Float) = 0 _Rough("Roughness", Float) = 1 _Fade("Shrink distance", Float) = 0 _Near("Clear near camera", Float) = 0
        _Sway("Tree, leaf, grass x, grass z", Vector) = (0,0,0,0) _Hang("Ivy, vine", Vector) = (0,0,0,0)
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
            #pragma shader_feature_local _BARK
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); float4 _Push;
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Sway, _Hang; float _Cutoff, _Thin, _Rough, _Fade, _Near; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
        {
            float T = _Time.y, ph = -o.x * .35 + o.z * .27, gust = .55 + .45 * sin(T * .45 - o.x * .05 + o.z * .04); float3 q = p; float hh = max(p.y, 0), b = hh * hh * .00055 * gust * _Sway.x;
            p.x += b * sin(T * 1.1 + ph); p.z += b * .7 * sin(T * .9 + ph * 1.3); p += _Sway.y * .045 * gust * float3(sin(T * 2.7 + q.x * 2 + ph), sin(T * 3.1 + q.z * 2.3 + ph), cos(T * 2.3 + q.y * 1.7));
            float k = q.y * q.y, w = sin(T * 1.7 + ph * 1.6) * .5 + sin(T * 3.3 + ph * 4) * .22 + .35; p.x += k * w * gust * _Sway.z; p.z += k * w * gust * _Sway.w;
            // grass parts around the hero
            if (_Sway.z > .2) { float2 d = o.xz - _Push.xz; float l = length(d); float a = saturate(1 - l / 1.1) * saturate(1 - abs(o.y - _Push.y) / 1.5); float2 u = l > .01 ? d / l : float2(1, 0); float3 local = mul((float3x3)transpose(m), float3(u.x, 0, u.y)); p += normalize(local + 1e-5) * a * hh * .55; p.y *= 1 - .45 * a; }
            p.z += _Hang.x * .03 * sin(T * 1.9 + o.y * 3 - o.x); float s = .5 - q.y; p.x += _Hang.y * s * s * .12 * gust * sin(T * 1.3 + ph * 3 + o.y); p.z += _Hang.y * s * s * .08 * sin(T * 1.1 + ph * 5);
            if (_Fade > 0) p *= 1 - smoothstep(_Fade * .62, _Fade, distance(_WorldSpaceCameraPos.xz, o.xz));
        }
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (_Cutoff > 0)
            {
                // keep the leaves from dissolving away in the smaller mip levels
                float2 px = i.uv * 256; float lod = max(0, .5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px))))); clip(t.a * (1 + lod * .22) - _Cutoff);
                #if !defined(PASS_SHADOW)
                float d = length(i.ws - _WorldSpaceCameraPos); if (d < _Near) clip(smoothstep(_Near * .35, _Near, d) - frac(52.98 * frac(dot(floor(i.positionCS.xy), float2(.0671, .00584)))));
                #endif
            }
            s.albedo *= t.rgb * _Color.rgb; s.rough = _Rough; s.thin = _Thin; s.spec = _Thin > 0 ? .55 : 1;
            #if defined(_BARK) && (defined(PASS_FORWARD) || defined(PASS_NORMALS))
            float4 orm = SAMPLE_TEXTURE2D(_RoughMap, sampler_MainTex, i.uv); s.ao = orm.r; s.rough = _Rough * orm.g; float2 g = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, i.uv).xy * 2 - 1;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), N = s.normal, r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float q = rcp(sqrt(max(max(dot(T, T), dot(B, B)), 1e-20))); s.normal = normalize(N * sqrt(saturate(1 - dot(g, g))) + (T * g.x + B * g.y) * q * sign(dot(dx, r1)));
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
            #pragma shader_feature_local _BARK
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); float4 _Push;
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Sway, _Hang; float _Cutoff, _Thin, _Rough, _Fade, _Near; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
        {
            float T = _Time.y, ph = -o.x * .35 + o.z * .27, gust = .55 + .45 * sin(T * .45 - o.x * .05 + o.z * .04); float3 q = p; float hh = max(p.y, 0), b = hh * hh * .00055 * gust * _Sway.x;
            p.x += b * sin(T * 1.1 + ph); p.z += b * .7 * sin(T * .9 + ph * 1.3); p += _Sway.y * .045 * gust * float3(sin(T * 2.7 + q.x * 2 + ph), sin(T * 3.1 + q.z * 2.3 + ph), cos(T * 2.3 + q.y * 1.7));
            float k = q.y * q.y, w = sin(T * 1.7 + ph * 1.6) * .5 + sin(T * 3.3 + ph * 4) * .22 + .35; p.x += k * w * gust * _Sway.z; p.z += k * w * gust * _Sway.w;
            // grass parts around the hero
            if (_Sway.z > .2) { float2 d = o.xz - _Push.xz; float l = length(d); float a = saturate(1 - l / 1.1) * saturate(1 - abs(o.y - _Push.y) / 1.5); float2 u = l > .01 ? d / l : float2(1, 0); float3 local = mul((float3x3)transpose(m), float3(u.x, 0, u.y)); p += normalize(local + 1e-5) * a * hh * .55; p.y *= 1 - .45 * a; }
            p.z += _Hang.x * .03 * sin(T * 1.9 + o.y * 3 - o.x); float s = .5 - q.y; p.x += _Hang.y * s * s * .12 * gust * sin(T * 1.3 + ph * 3 + o.y); p.z += _Hang.y * s * s * .08 * sin(T * 1.1 + ph * 5);
            if (_Fade > 0) p *= 1 - smoothstep(_Fade * .62, _Fade, distance(_WorldSpaceCameraPos.xz, o.xz));
        }
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (_Cutoff > 0)
            {
                // keep the leaves from dissolving away in the smaller mip levels
                float2 px = i.uv * 256; float lod = max(0, .5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px))))); clip(t.a * (1 + lod * .22) - _Cutoff);
                #if !defined(PASS_SHADOW)
                float d = length(i.ws - _WorldSpaceCameraPos); if (d < _Near) clip(smoothstep(_Near * .35, _Near, d) - frac(52.98 * frac(dot(floor(i.positionCS.xy), float2(.0671, .00584)))));
                #endif
            }
            s.albedo *= t.rgb * _Color.rgb; s.rough = _Rough; s.thin = _Thin; s.spec = _Thin > 0 ? .55 : 1;
            #if defined(_BARK) && (defined(PASS_FORWARD) || defined(PASS_NORMALS))
            float4 orm = SAMPLE_TEXTURE2D(_RoughMap, sampler_MainTex, i.uv); s.ao = orm.r; s.rough = _Rough * orm.g; float2 g = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, i.uv).xy * 2 - 1;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), N = s.normal, r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float q = rcp(sqrt(max(max(dot(T, T), dot(B, B)), 1e-20))); s.normal = normalize(N * sqrt(saturate(1 - dot(g, g))) + (T * g.x + B * g.y) * q * sign(dot(dx, r1)));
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
            #pragma shader_feature_local _BARK
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); float4 _Push;
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Sway, _Hang; float _Cutoff, _Thin, _Rough, _Fade, _Near; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
        {
            float T = _Time.y, ph = -o.x * .35 + o.z * .27, gust = .55 + .45 * sin(T * .45 - o.x * .05 + o.z * .04); float3 q = p; float hh = max(p.y, 0), b = hh * hh * .00055 * gust * _Sway.x;
            p.x += b * sin(T * 1.1 + ph); p.z += b * .7 * sin(T * .9 + ph * 1.3); p += _Sway.y * .045 * gust * float3(sin(T * 2.7 + q.x * 2 + ph), sin(T * 3.1 + q.z * 2.3 + ph), cos(T * 2.3 + q.y * 1.7));
            float k = q.y * q.y, w = sin(T * 1.7 + ph * 1.6) * .5 + sin(T * 3.3 + ph * 4) * .22 + .35; p.x += k * w * gust * _Sway.z; p.z += k * w * gust * _Sway.w;
            // grass parts around the hero
            if (_Sway.z > .2) { float2 d = o.xz - _Push.xz; float l = length(d); float a = saturate(1 - l / 1.1) * saturate(1 - abs(o.y - _Push.y) / 1.5); float2 u = l > .01 ? d / l : float2(1, 0); float3 local = mul((float3x3)transpose(m), float3(u.x, 0, u.y)); p += normalize(local + 1e-5) * a * hh * .55; p.y *= 1 - .45 * a; }
            p.z += _Hang.x * .03 * sin(T * 1.9 + o.y * 3 - o.x); float s = .5 - q.y; p.x += _Hang.y * s * s * .12 * gust * sin(T * 1.3 + ph * 3 + o.y); p.z += _Hang.y * s * s * .08 * sin(T * 1.1 + ph * 5);
            if (_Fade > 0) p *= 1 - smoothstep(_Fade * .62, _Fade, distance(_WorldSpaceCameraPos.xz, o.xz));
        }
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (_Cutoff > 0)
            {
                // keep the leaves from dissolving away in the smaller mip levels
                float2 px = i.uv * 256; float lod = max(0, .5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px))))); clip(t.a * (1 + lod * .22) - _Cutoff);
                #if !defined(PASS_SHADOW)
                float d = length(i.ws - _WorldSpaceCameraPos); if (d < _Near) clip(smoothstep(_Near * .35, _Near, d) - frac(52.98 * frac(dot(floor(i.positionCS.xy), float2(.0671, .00584)))));
                #endif
            }
            s.albedo *= t.rgb * _Color.rgb; s.rough = _Rough; s.thin = _Thin; s.spec = _Thin > 0 ? .55 : 1;
            #if defined(_BARK) && (defined(PASS_FORWARD) || defined(PASS_NORMALS))
            float4 orm = SAMPLE_TEXTURE2D(_RoughMap, sampler_MainTex, i.uv); s.ao = orm.r; s.rough = _Rough * orm.g; float2 g = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, i.uv).xy * 2 - 1;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), N = s.normal, r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float q = rcp(sqrt(max(max(dot(T, T), dot(B, B)), 1e-20))); s.normal = normalize(N * sqrt(saturate(1 - dot(g, g))) + (T * g.x + B * g.y) * q * sign(dot(dx, r1)));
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
            #pragma shader_feature_local _BARK
            #include "Lumen.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); float4 _Push;
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Sway, _Hang; float _Cutoff, _Thin, _Rough, _Fade, _Near; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
        {
            float T = _Time.y, ph = -o.x * .35 + o.z * .27, gust = .55 + .45 * sin(T * .45 - o.x * .05 + o.z * .04); float3 q = p; float hh = max(p.y, 0), b = hh * hh * .00055 * gust * _Sway.x;
            p.x += b * sin(T * 1.1 + ph); p.z += b * .7 * sin(T * .9 + ph * 1.3); p += _Sway.y * .045 * gust * float3(sin(T * 2.7 + q.x * 2 + ph), sin(T * 3.1 + q.z * 2.3 + ph), cos(T * 2.3 + q.y * 1.7));
            float k = q.y * q.y, w = sin(T * 1.7 + ph * 1.6) * .5 + sin(T * 3.3 + ph * 4) * .22 + .35; p.x += k * w * gust * _Sway.z; p.z += k * w * gust * _Sway.w;
            // grass parts around the hero
            if (_Sway.z > .2) { float2 d = o.xz - _Push.xz; float l = length(d); float a = saturate(1 - l / 1.1) * saturate(1 - abs(o.y - _Push.y) / 1.5); float2 u = l > .01 ? d / l : float2(1, 0); float3 local = mul((float3x3)transpose(m), float3(u.x, 0, u.y)); p += normalize(local + 1e-5) * a * hh * .55; p.y *= 1 - .45 * a; }
            p.z += _Hang.x * .03 * sin(T * 1.9 + o.y * 3 - o.x); float s = .5 - q.y; p.x += _Hang.y * s * s * .12 * gust * sin(T * 1.3 + ph * 3 + o.y); p.z += _Hang.y * s * s * .08 * sin(T * 1.1 + ph * 5);
            if (_Fade > 0) p *= 1 - smoothstep(_Fade * .62, _Fade, distance(_WorldSpaceCameraPos.xz, o.xz));
        }
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (_Cutoff > 0)
            {
                // keep the leaves from dissolving away in the smaller mip levels
                float2 px = i.uv * 256; float lod = max(0, .5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px))))); clip(t.a * (1 + lod * .22) - _Cutoff);
                #if !defined(PASS_SHADOW)
                float d = length(i.ws - _WorldSpaceCameraPos); if (d < _Near) clip(smoothstep(_Near * .35, _Near, d) - frac(52.98 * frac(dot(floor(i.positionCS.xy), float2(.0671, .00584)))));
                #endif
            }
            s.albedo *= t.rgb * _Color.rgb; s.rough = _Rough; s.thin = _Thin; s.spec = _Thin > 0 ? .55 : 1;
            #if defined(_BARK) && (defined(PASS_FORWARD) || defined(PASS_NORMALS))
            float4 orm = SAMPLE_TEXTURE2D(_RoughMap, sampler_MainTex, i.uv); s.ao = orm.r; s.rough = _Rough * orm.g; float2 g = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, i.uv).xy * 2 - 1;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), N = s.normal, r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float q = rcp(sqrt(max(max(dot(T, T), dot(B, B)), 1e-20))); s.normal = normalize(N * sqrt(saturate(1 - dot(g, g))) + (T * g.x + B * g.y) * q * sign(dot(dx, r1)));
            #endif
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
