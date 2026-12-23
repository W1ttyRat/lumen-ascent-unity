// Unlit effects of the levels. World 1: mist, shafts of light, brazier flames. World 2: sheets of fog, torches. World 3: fires, haloes, runes, sparks, the smoke of the volcano. Blaze: fire on the skin of creatures.
Shader "Lumen/Glow"
{
    Properties { [KeywordEnum(Mist, Shaft, Flame, Sheet, Torch, Fire, Halo, Rune, Spark, Smoke, Blaze)] _Kind("Kind", Float) = 0 _MainTex("Map", 2D) = "white" {} [HDR] _Tint("Tint", Color) = (1,1,1,1) [HDR] _Hot("Hot", Color) = (1,0.27,0.04,1) [HDR] _Hot2("Hotter", Color) = (1,0.6,0.2,1) _Cone("Cone top", Vector) = (250,285,-400,0) _Dissolve("Dissolve", Float) = 0 _GlowK("Glow", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Src("Src", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" } Cull Off ZWrite Off Blend [_Src] [_Dst], Zero One
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _KIND_MIST _KIND_SHAFT _KIND_FLAME _KIND_SHEET _KIND_TORCH _KIND_FIRE _KIND_HALO _KIND_RUNE _KIND_SPARK _KIND_SMOKE _KIND_BLAZE
            #include "Lumen.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_Ice); SAMPLER(sampler_Ice); TEXTURE2D(_HeatNoise); SAMPLER(sampler_HeatNoise);
            CBUFFER_START(UnityPerMaterial) float4 _Tint, _Hot, _Hot2, _Cone; float _Dissolve, _GlowK; CBUFFER_END
            #define N(q) SAMPLE_TEXTURE2D(_HeatNoise, sampler_HeatNoise, q)
            struct V { float4 cs : SV_POSITION; float2 q : TEXCOORD0; float2 f : TEXCOORD1; float4 c : TEXCOORD2; float3 ws : TEXCOORD3; };
            float FogT2(float3 ws) { return Fog(float3(1, 1, 1), ws, float3(0, 0, 0)).r; }
            V vert(Attributes v)
            {
                V o; float T = _Time.y, zoff = 0; o.q = v.uv; o.f = 0; o.c = v.color; float3 w = v.positionOS.xyz, cam = _WorldSpaceCameraPos;
                #if defined(_KIND_MIST)
                float2 sd = v.a.xy; float t = frac(sd.x + T * (.13 + sd.x * .08)); w += float3(-sin(sd.x * 40 + T * .5) * t, t * sd.y * 1.5, -t * 1.6); float2 c = (v.uv - .5) * (.55 + .93 * t) * sd.y * 1.3; w += UNITY_MATRIX_V[0].xyz * c.x + UNITY_MATRIX_V[1].xyz * c.y; o.f.x = sin(t * 3.14) * .16;
                #elif defined(_KIND_SHAFT) && defined(_INSTANCED)
                Inst n = _Inst[v.id + _InstBase]; float3 b = n.m._m03_m13_m23, sd = _FogSun.xyz; float wd = length(n.m._m00_m10_m20), l = length(n.m._m01_m11_m21); float3 c = b + sd * l * v.positionOS.y, s = normalize(cross(sd, normalize(cam - c))); w = c + s * v.positionOS.x * wd * (1 + v.uv.y * .4); float d = distance(cam, c); o.f = float2(smoothstep(3, 12, d) * (1 - smoothstep(45, 80, d)), b.x);
                #elif defined(_KIND_FLAME)
                float3 c = TransformObjectToWorld(0), e = cam - c, r = normalize(float3(e.z, 0, -e.x)); w = c + r * v.positionOS.x + float3(0, v.positionOS.y, 0); o.f.y = c.z;
                #elif defined(_KIND_SHEET)
                w = TransformObjectToWorld(w); o.f.x = distance(w, cam);
                #elif (defined(_KIND_TORCH) || defined(_KIND_FIRE) || defined(_KIND_HALO)) && defined(_INSTANCED)
                Inst n = _Inst[v.id + _InstBase]; float3 c = n.m._m03_m13_m23, right = UNITY_MATRIX_V[0].xyz; float sx = length(n.m._m00_m10_m20), sy = length(n.m._m01_m11_m21);
                #if defined(_KIND_TORCH)
                w = c + (normalize(float3(right.x, 0, right.z)) * v.positionOS.x + float3(0, v.positionOS.y, 0)) * sx; zoff = .25 * sx; o.f.y = -c.x * 3.1 + c.z * 1.7;
                #elif defined(_KIND_FIRE)
                w = c + right * v.positionOS.x * sx + float3(0, (v.positionOS.y + .42) * sy, 0); o.f = float2(distance(w, cam), frac(abs(-c.x * .37 + c.z * .71)) * 40);
                #else
                w = c + right * v.positionOS.x * sx + UNITY_MATRIX_V[1].xyz * v.positionOS.y * sy; o.f = float2(distance(w, cam), frac(abs(-c.x * .37 + c.z * .71)) * 40);
                #endif
                #elif defined(_KIND_RUNE)
                #if defined(_INSTANCED)
                w = mul(_Inst[v.id + _InstBase].m, float4(w, 1)).xyz;
                #else
                w = TransformObjectToWorld(w);
                #endif
                zoff = .02;
                #elif defined(_KIND_SPARK)
                float s = v.a.x, a, sz; if (v.a.y < .5) { a = frac(T * (.09 + .08 * s) + s * 17); w += float3(-sin(T * .8 + s * 50) * 1.4 * a - a * 3, a * (7 + 16 * s), cos(T * .7 + s * 80) * 1.4 * a); o.f.x = (1 - a) * smoothstep(0, .05, a); sz = .05 + .07 * frac(s * 9.7); }
                else { a = frac(T * .13 + s); float an = s * 251, t = a * 5, k = 10 + 22 * frac(s * 7); w += float3(-sin(an) * k, 52 + 38 * frac(s * 13), cos(an) * k) * t - float3(0, 9 * t * t, 0); o.f.x = (1 - a) * 1.6; sz = 1.6 + 2 * frac(s * 31); }
                sz = max(sz, distance(w, cam) / 800); w += (UNITY_MATRIX_V[0].xyz * (v.uv.x - .5) + UNITY_MATRIX_V[1].xyz * (v.uv.y - .5)) * sz;
                #elif defined(_KIND_SMOKE)
                float s = v.id / 46.0, a = frac(s + T * .0055), j = frac(s * 37.3), j2 = frac(s * 91.7), sz = (42 + 185 * pow(a, .8)) * (.8 + .5 * j), ro = j * 6.28 + a * (j2 - .5) * 2.5; float3 c = _Cone.xyz + float3(10 - 150 * a * a - 55 * a - (j - .5) * 70 * a, -22 + 330 * pow(a, .72), (j2 - .5) * 60 * a);
                float2 q = float2(cos(ro) * v.positionOS.x - sin(ro) * v.positionOS.y, sin(ro) * v.positionOS.x + cos(ro) * v.positionOS.y) * sz; w = c + UNITY_MATRIX_V[0].xyz * q.x + UNITY_MATRIX_V[1].xyz * q.y; o.f = float2(a, s);
                #elif defined(_KIND_BLAZE)
                w = TransformObjectToWorld(w); float sc = length(UNITY_MATRIX_M._m00_m10_m20), s = v.a.z, t = T * (1 + frac(s * 7.3) * .7) + s * 31, y = v.a.y, k = v.a.w * sc, h = k * (.72 + .28 * sin(t * 4.7) + .16 * sin(t * 11.3)); float3 ax = normalize(float3(sin(t * 2.1) * .12, 1, cos(t * 1.7) * .12)), vd = normalize(cam - w), sd = normalize(cross(ax, vd));
                w += ax * (y - .16) * h + sd * (v.a.x * k * .25 + sin(t * 6 - y * 5) * y * y * h * .12) + vd * .02 * k; o.q = float2(v.a.x * .5 + .5, y); o.f.x = s;
                #endif
                o.ws = w; o.cs = TransformWorldToHClip(w + normalize(cam - w) * zoff); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float T = _Time.y; float2 q = i.q; float soft = saturate((LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)), _ZBufferParams) - i.cs.w) * .8);
                #if defined(_KIND_MIST)
                float d = length(q - .5) * 2; return half4(.95, .93, .88, i.f.x * soft * pow(max(0, 1 - d), 1.6));
                #elif defined(_KIND_SHAFT)
                float e = 1 - abs(q.x * 2 - 1), a = e * e * (3 - 2 * e) * smoothstep(0, .25, q.y) * smoothstep(1, .3, q.y); a *= .45 + .75 * vn(float2(q.x * 5 + i.f.y, T * .12 + i.f.y)); return half4(float3(1, .78, .45) * a * i.f.x * soft * .06, 1);
                #elif defined(_KIND_SHEET)
                float3 P = Flip(i.ws); float2 p = P.xz * .018 + P.y * .05; float a = SAMPLE_TEXTURE2D(_Ice, sampler_Ice, p + float2(T * .006, T * .003)).g * .6 + SAMPLE_TEXTURE2D(_Ice, sampler_Ice, p * 2.3 - float2(T * .011, 0)).g * .4; return half4(i.c.rgb, smoothstep(.36, .75, a) * (1 - smoothstep(.15, .5, length(q - .5))) * .55 * smoothstep(1.5, 9, i.f.x) * soft);
                #elif defined(_KIND_TORCH)
                float2 p = (q - .5) * 2; float y = (p.y + .42) / 1.1, t = T * 1.7 + i.f.y; float2 z = float2(p.x * 3.4, p.y * 2.6 - t * 1.5); float w = vn(z) * .6 + vn(z * 2.3 + 3) * .4, x = p.x + (w - .5) * .55 * saturate(y), d = abs(x) / (.33 * pow(saturate(1 - y), .62) * smoothstep(-.12, .16, y) + .001), f = smoothstep(1, .25, d) * step(-.12, y) * step(y, 1); f *= smoothstep(0, .55, w + .55 - y * .75);
                float3 c = lerp(lerp(float3(1, .16, .02), float3(1, .55, .12), f), float3(1, .88, .5), smoothstep(.55, 1, f)); float g = pow(max(0, 1 - length(p * float2(1, .9) + float2(0, .12))), 2.6); return half4(c * f * 2.6 + float3(1, .38, .09) * g * .42 * (.9 + .1 * sin(t * 7)), 1);
                #elif defined(_KIND_FIRE)
                float t = T * 1.25 + i.f.y; float4 n = N(float2(q.x * .32 + i.f.y, q.y * .3 - t * .42)), m = N(float2(q.x * .7 - i.f.y, q.y * .55 - t * .75)); float x = (q.x - .5) * 2 + (n.r - .5) * 1.15 * q.y + (m.r - .5) * .4 * q.y, w = .62 * pow(max(1 - q.y, 0), .62) * (.55 + .45 * smoothstep(0, .16, q.y)), b = 1 - smoothstep(.25, 1.05, abs(x) / max(w, .001) + (m.g - .42) * .75 * (.25 + q.y));
                b *= smoothstep(1, .62, q.y + (n.g - .5) * .55) * smoothstep(0, .08, q.y); float3 c = float3(2.6, .55, .06) * b + float3(1.4, 1.25, .38) * pow(b * b * (1 - q.y * .75), 1.8) * 1.7; return half4(c * (1 - .35 * q.y) * smoothstep(.6, 2.6, i.f.x), 1);
                #elif defined(_KIND_HALO)
                return half4(float3(1, .3, .06) * pow(max(1 - length(q - .5) * 2, 0), 2.6) * .34 * (.9 + .1 * sin(T * 6 + i.f.y)) * smoothstep(1, 7, i.f.x) * soft, 1);
                #elif defined(_KIND_RUNE)
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, q); return half4(_Tint.rgb * t.rgb * t.a * (.75 + .25 * sin(T * 1.7)) * FogT2(i.ws), 1);
                #elif defined(_KIND_SPARK)
                return half4(float3(3.2, .85, .14) * max(1 - length(q - .5) * 2, 0) * i.f.x, 1);
                #elif defined(_KIND_SMOKE)
                float2 p = q - .5; float4 n = N(q * .33 + i.f.y * 7 + T * .002), m = N(q * .8 + i.f.y * 3); float d = smoothstep(1, .25, length(p) * 2 + (n.r - .5) * .95 + (m.r - .5) * .4), l = saturate(.5 + (n.r - .5) * 1.3 + (m.r - .5) * .7 - p.x * .7 + p.y * .5); float3 c = lerp(float3(.035, .02, .022), float3(.27, .12, .085), l) + float3(1.5, .3, .05) * exp(-i.f.x * 11) * (1.2 - l) * 1.3; return half4(lerp(c, _FogCol.rgb * 1.2, .22), d * .72 * smoothstep(0, .03, i.f.x) * smoothstep(1, .55, i.f.x));
                #elif defined(_KIND_BLAZE)
                float x = q.x * 2 - 1, y = q.y; float2 z = float2(q.x * .55 + i.f.x * 5, y * .7 - T * (.9 + i.f.x * .5)); float n = N(z).r, n2 = N(z * 2.1 + float2(.3, -T * .6)).g; x += (n - .5) * 1.1 * y; float prof = sqrt(saturate(y * 7)) * pow(max(1 - y, 0), .75) * .95, a = smoothstep(0, .85, (1 - abs(x) / max(prof, .02)) * 1.25 - (1 - n2) * (.35 + 1.5 * y) + .25);
                float3 c = lerp(float3(.75, .06, .005), float3(1, .3, .03), smoothstep(.05, .45, a)); c = lerp(c, float3(1, .6, .17), smoothstep(.6, 1, a) * (1 - y * .8)); float top = (1 - smoothstep(.75, 1, y)) * step(_Dissolve, .6); return half4(c * a * top * (1.25 + .4 * saturate(_GlowK - 1)) * FogT2(i.ws), min(1, a * .8) * top);
                #else
                float n = fb(float2(q.x * 4 + i.f.y, q.y * 3 - T * 2.4)), w = .75 * pow(max(1 - q.y, 0), .6) * smoothstep(-.12, .25, q.y), a = smoothstep(w, w * .15, abs(q.x - .5 + (n - .45) * .5 * q.y) * 2 + n * q.y * .9) * smoothstep(0, .12, q.y); return half4(lerp(float3(1.1, .2, .02), float3(1.5, .85, .25), a * a) * a * 2.2, 1);
                #endif
            }
            ENDHLSL
        }
    }
}
