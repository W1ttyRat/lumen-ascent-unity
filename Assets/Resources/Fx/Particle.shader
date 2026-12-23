// Camera-facing particles moved entirely on the graphics card: sparks and light (additive), smoke, debris and blood (ALPHA).
Shader "Lumen/FxParticle"
{
    Properties {  }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+8" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ ALPHA
            #include "Assets/Shaders/Fx.hlsl"

            struct P { float4 a0, a1, a2, a3, a4, a5; }; StructuredBuffer<P> _Parts; TEXTURE2D(_Map); SAMPLER(sampler_Map);
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 col : TEXCOORD1; float4 x : TEXCOORD2; float t : TEXCOORD3; float3 ws : TEXCOORD4; };
            V vert(uint vid : SV_VertexID, uint id : SV_InstanceID)
            {
                V o = (V)0; P p0 = _Parts[id]; float4 a0 = p0.a0, a1 = p0.a1, a3 = p0.a3, a4 = p0.a4, a5 = p0.a5; float age = _FxTime - a0.w, t = age / a1.w; o.cs = float4(2, 2, 2, 1); if (age < 0 || t >= 1) return o;
                float k = max(a3.z, .02), e = exp(-k * age), f = (1 - e) / k; float3 v = a1.xyz * e; v.y -= a3.w * f; float3 p = a0.xyz + a1.xyz * f; p.y -= a3.w * (age - f) / k; float s = a4.y * 7.3;
                p += a5.y * min(age * 1.6, 1) * float3(sin(age * 2.1 + s) + .5 * sin(age * 4.7 + s * 2), .6 * sin(age * 1.7 + s * 3), cos(age * 2.4 + s * 1.7) + .5 * sin(age * 5.1 + s));
                float g = 1 - (1 - t) * (1 - t), size = lerp(a3.x, a3.y, g), roll = 1; if (p.y < a5.x + size * .28 && (a4.w > 0 || a3.w > 1)) { p.y = a5.x + size * .28; v *= .04; roll = 0; }
                float3 mv = ToView(p); float2 c = QUAD[vid], q; if (a4.w > 0) { float2 vv = mul((float3x3)UNITY_MATRIX_V, v).xy; float l = length(vv); float2 d = l > 1e-4 ? vv / l : float2(cos(a4.y), sin(a4.y)); q = d * c.x * (size + a4.w * l) + float2(-d.y, d.x) * c.y * size; } else { float r = a4.y + a4.z * f * roll, cs = cos(r), sn = sin(r); q = float2(c.x * cs - c.y * sn, c.x * sn + c.y * cs) * size; }
                mv.xy += q * .5; o.ws = ViewToWorld(mv); o.x = float4(o.ws.y - a5.x, size, a5.w, a5.x); o.uv = (float2(fmod(a4.x, 4), floor(a4.x / 4)) + c * .5 + .5) * .25;
                float fin = a5.z > 0 ? smoothstep(0, a5.z, t) : 1; o.t = t; o.col = p0.a2; o.col.a *= fin * smoothstep(.15, .9 + size * .35, -mv.z); o.cs = FromView(mv); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float4 tx = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv); float a = tx.a, soft = i.x.w > -9000 && i.x.y > .3 ? smoothstep(0, i.x.y * .3, i.x.x) : 1; if (i.x.y > .3) soft *= Soft(i.cs, i.x.y * .35);
                #ifdef ALPHA
                float er = i.t * .42; a = smoothstep(er, er + .75, a) * 1.25 * i.col.a * (1 - smoothstep(.55, 1, i.t)) * soft; clip(a - .004); float3 c = i.col.rgb * (.35 + .8 * tx.r) * lerp(1, _FxLight.rgb, i.x.z); float4 fg = FogMix(i.ws); c = lerp(c, fg.rgb, fg.a); a = min(a, 1); return half4(c * a, a);
                #else
                a *= i.col.a * (1 - i.t) * (1 - i.t * .4) * soft; clip(a - .002); float3 c = i.col.rgb; float cool = i.x.z; c = lerp(c, c * float3(.95, .38, .14), saturate(i.t * 1.5 * cool));
                float m = dot(c, float3(.3, .5, .2)); c = lerp(c, max(m, max(c.r, max(c.g, c.b)) * .8), tx.a * tx.a * .25 * (1 - i.t * cool)); return half4(c * tx.r * a * FogT(i.ws), a * .12);
                #endif
            }
            ENDHLSL
        }
    }
}
