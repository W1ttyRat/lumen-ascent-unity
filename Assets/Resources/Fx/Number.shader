// Damage numbers that pop up, drift apart and fade.
Shader "Lumen/FxNumber"
{
    Properties {  }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+30" } Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Assets/Shaders/Fx.hlsl"

            struct N { float4 a0, a1, a2, a3; }; StructuredBuffer<N> _Nums; TEXTURE2D(_Map); SAMPLER(sampler_Map);
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 col : TEXCOORD1; };
            V vert(uint vid : SV_VertexID, uint id : SV_InstanceID)
            {
                V o = (V)0; N n = _Nums[id]; float age = _FxTime - n.a0.w, t = age / n.a1.w; o.cs = float4(2, 2, 2, 1); if (t < 0 || t >= 1) return o; bool crit = n.a2.w > .5; float up = 1 - pow(1 - t, 2.8), big = crit ? 1.75 : 1.25; float3 p = n.a0.xyz; p.y += up * (crit ? 1.25 : 1); float3 mv = ToView(p); float ds = clamp(-mv.z / 8, .55, 4);
                float pop = age < .09 ? lerp(.3, big, age / .09) : lerp(big, 1, smoothstep(.09, crit ? .3 : .2, age)); pop *= 1 - .35 * smoothstep(.75, 1, t); float s = n.a1.y * ds * pop; mv.x += n.a3.x * up * ds; if (crit && age < .25) mv.xy += float2(sin(age * 90), cos(age * 77)) * .03 * ds * (1 - age * 4);
                float2 c = QUAD[vid]; mv.xy += float2(n.a1.x + c.x * .5, c.y * .5) * s; o.uv = (float2(fmod(n.a1.z, 8), floor(n.a1.z / 8)) + c * float2(.5, -.5) + .5) / 8; o.col = float4(n.a2.rgb, smoothstep(0, .05, t) * (1 - smoothstep(.7, 1, t))); o.cs = FromView(mv); return o;
            }
            half4 frag(V i) : SV_Target { float4 t = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv); float a = t.a * i.col.a; clip(a - .01); return half4(i.col.rgb * t.rgb * a, a); }
            ENDHLSL
        }
    }
}
