// Molten rock of world 3, unlit: the lake (default), streams and falls, the leaded windows lit from inside, and the volcano on the horizon.
Shader "Lumen/Lava"
{
    Properties { _Cone("Cone top", Vector) = (250,285,-400,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
        HLSLINCLUDE
        #pragma target 4.5
        #pragma vertex vert
        #pragma shader_feature_local _ _FALL _GLASS _CONE
        #include "Lumen.hlsl"
        TEXTURE2D(_HeatNoise); SAMPLER(sampler_HeatNoise);
        CBUFFER_START(UnityPerMaterial) float4 _Cone; CBUFFER_END
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float4 a : TEXCOORD3; };
        V vert(Attributes v)
        {
            V o; float3 p = TransformObjectToWorld(v.positionOS.xyz); o.uv = v.uv; o.a = v.a; o.n = TransformObjectToWorldNormal(v.normalOS + float3(0, 1e-5, 0));
            #if !defined(_FALL) && !defined(_GLASS) && !defined(_CONE)
            p.y += saturate(v.a.z * .5) * (.16 * sin(-p.x * .21 + _Time.y * .5) + .13 * sin(p.z * .27 - _Time.y * .37)); o.n = float3(0, 1, 0);
            #endif
            o.ws = p; o.cs = TransformWorldToHClip(p); return o;
        }
        #define N(q) SAMPLE_TEXTURE2D(_HeatNoise, sampler_HeatNoise, q)
        float3 Molten(float t) { t = clamp(t, 0, 1.5); return float3(3.4, .62, .07) * pow(t, 1.7) + float3(1.6, 1.75, .55) * pow(max(t - .55, 0), 2.2) * 3.2; }
        float2 Layer(float2 p)
        {
            float4 w = N(p * .017); float2 q = p + (w.rg - .5) * 7; float big = N(q * .0075 + .3).r; float4 c = N(q * .021), f = N(q * .083); float open = smoothstep(.5, .78, big + (f.r - .5) * .22);
            float crack = 1 - smoothstep(0, .13 + .2 * open, c.b + (f.g - .5) * .1), hair = (1 - smoothstep(0, .1, f.b)) * .42 * smoothstep(.25, .7, big + .1); return float2(max(max(crack * (.5 + .55 * big), hair), open * (.5 + .5 * f.g)) + pow(c.g, 3) * .35 * big, c.b * .7 + f.a * .22 + f.r * .3);
        }
        float FallMask(float2 uv, float s, out float4 a) { a = N(float2(uv.x * .16 + .1 * sin(s * .05), s * .028)); float4 b = N(float2(uv.x * .42 + a.r * .2, s * .075 + .4)); return 1 - abs(uv.x * 2 - 1) - (.16 * b.r + .05 * a.g * sin(uv.y * .7)); }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float T = _Time.y; float3 P = Flip(i.ws), sun = Flip(_FogSun.xyz), col; float d = distance(i.ws, _WorldSpaceCameraPos), far = 1 - exp(-d * d * _FogCol.w * _FogCol.w); float3 fog = _FogCol.rgb;
                #if defined(_FALL)
                float s = i.uv.y - T * i.a.x; float4 a; float m = FallMask(i.uv, s, a); clip(m); float4 b = N(float2(i.uv.x * .42 + a.r * .2, s * .075 + .4)), c = N(float2(i.uv.x * .9, s * .12 + a.g * .2)); float e = 1 - abs(i.uv.x * 2 - 1);
                float heat = (.3 + .42 * b.g * smoothstep(0, .6, e) + .16 * a.g) * (1 - .8 * smoothstep(.42, .66, a.r * .55 + c.r * .55) * (.45 + .55 * smoothstep(.9, .2, e))); col = Molten(heat) * (.55 + .45 * smoothstep(0, .25, e)); col = lerp(col, fog * 1.6, far * .6);
                #elif defined(_GLASS)
                float3 n = abs(i.n); float2 p = n.z > .5 ? P.xy : n.x > .5 ? P.zy : float2(P.x + P.z, P.y), g = float2(p.x + p.y * .62, p.x - p.y * .62) * 1.9, f = abs(frac(g) - .5), c = floor(g); float h = frac(sin(dot(c, float2(12.9, 78.2))) * 43758.5);
                float k = N(p * .02 + float2(0, T * .012)).r, fl = .8 + .2 * sin(T * 2.1 + P.x * .7 + P.z * .4) * sin(T * 1.3 + P.y); float3 a = h > .86 ? float3(1.3, .09, .04) : lerp(float3(1.5, .34, .05), float3(1.7, .72, .16), h); col = a * (.45 + 1.15 * k) * smoothstep(.5, .44, max(f.x, f.y)) * fl + float3(.02, .006, .003); col = lerp(col, fog, far * .5);
                #elif defined(_CONE)
                float4 n = N(P.xz * .006 + P.y * .004), n2 = N(P.xz * .03 + P.y * .02); float3 nn = normalize(Flip(i.n) + float3(n2.r - .5, 0, n2.g - .5) * .9); col = float3(.05, .036, .036) * (.5 + n.r + n2.a * .5) * (max(dot(nn, sun), 0) * float3(3.4, 1.5, .8) + float3(.5, .28, .3));
                float2 q = P.xz - float2(-_Cone.x, _Cone.z); float r = length(q), a = atan2(q.x, q.y), k = saturate((_Cone.y - P.y) / _Cone.y), w = a + .35 * (N(float2(r * .006, a * .3)).r - .5), vein = N(float2(w * .55, r * .0016 - T * .0016)).b, st = (1 - smoothstep(0, .05 + .06 * (1 - k), vein)) * smoothstep(.92, .15, k) * step(r, 200) * smoothstep(.3, .6, N(float2(w * .35 + .2, .3)).r + .25 * (1 - k));
                col += Molten(st * (.75 + .3 * sin(T * .7 + r * .08))) * .8 + float3(1.5, .32, .05) * exp(-k * 17) * step(r, 120); col = lerp(col, fog * 1.55, (1 - exp(-d * .0021)) * lerp(1, .55, smoothstep(20, 260, P.y)));
                #else
                float n = N(P.xz * .01).r, ph = frac(T * .045 + n), ph2 = frac(ph + .5); float2 l = lerp(Layer(P.xz - i.a.xy * (ph - .5) * 13), Layer(P.xz - i.a.xy * (ph2 - .5) * 13 + 17), abs(1 - 2 * ph)); float pulse = .86 + .2 * sin(T * .55 + n * 9 + P.x * .03) + .1 * sin(T * 1.7 + P.z * .12);
                float shore = 1 - smoothstep(0, 1.5, i.a.z), edge = 1 - smoothstep(0, .35, i.a.z + (l.y - .5) * .35), heat = l.x * pulse * (1 - .35 * shore) + edge * .75, cr = saturate(l.y); float3 nn = normalize(float3(-ddx(l.y) * 2.2, 1, -ddy(l.y) * 2.2));
                float3 crust = float3(.028, .019, .017) * (.45 + 1.1 * cr) + float3(.16, .06, .032) * pow(max(dot(nn, sun), 0), 2) * cr * .35 + float3(.32, .03, .004) * smoothstep(.12, .6, l.x + .2) * pulse * .5; col = crust * (1 - smoothstep(.15, .6, heat)) + Molten(heat * 1.02); col = lerp(col, fog * 1.5, far * .72);
                #endif
                return half4(col, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                #if defined(_FALL)
                float4 a; clip(FallMask(i.uv, i.uv.y - _Time.y * i.a.x, a));
                #endif
                return i.cs.z;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                #if defined(_FALL)
                float4 a; clip(FallMask(i.uv, i.uv.y - _Time.y * i.a.x, a));
                #endif
                return half4(PackNormalWSToTexture(normalize(i.n)), 0);
            }
            ENDHLSL
        }
    }
}
