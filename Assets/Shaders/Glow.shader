// Unlit effects of the level: mist at the waterfalls, shafts of light between the trees, and brazier flames.
Shader "Lumen/Glow"
{
    Properties { [KeywordEnum(Mist, Shaft, Flame)] _Kind("Kind", Float) = 0 [Enum(UnityEngine.Rendering.BlendMode)] _Src("Src", Float) = 1 [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst", Float) = 1 }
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
            #pragma shader_feature_local _KIND_MIST _KIND_SHAFT _KIND_FLAME
            #include "Lumen.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct V { float4 cs : SV_POSITION; float2 q : TEXCOORD0; float2 f : TEXCOORD1; };
            V vert(Attributes v)
            {
                V o; float T = _Time.y; o.q = v.uv; o.f = 0; float3 w = v.positionOS.xyz, cam = _WorldSpaceCameraPos;
                #if defined(_KIND_MIST)
                float2 sd = v.a.xy; float t = frac(sd.x + T * (.13 + sd.x * .08)); w += float3(-sin(sd.x * 40 + T * .5) * t, t * sd.y * 1.5, -t * 1.6); float2 c = (v.uv - .5) * (.55 + .93 * t) * sd.y * 1.3; w += UNITY_MATRIX_V[0].xyz * c.x + UNITY_MATRIX_V[1].xyz * c.y; o.f.x = sin(t * 3.14) * .16;
                #elif defined(_KIND_SHAFT) && defined(_INSTANCED)
                Inst n = _Inst[v.id + _InstBase]; float3 b = n.m._m03_m13_m23, sd = _FogSun.xyz; float wd = length(n.m._m00_m10_m20), l = length(n.m._m01_m11_m21); float3 c = b + sd * l * v.positionOS.y, s = normalize(cross(sd, normalize(cam - c))); w = c + s * v.positionOS.x * wd * (1 + v.uv.y * .4); float d = distance(cam, c); o.f = float2(smoothstep(3, 12, d) * (1 - smoothstep(45, 80, d)), b.x);
                #elif defined(_KIND_FLAME)
                float3 c = TransformObjectToWorld(0), e = cam - c, r = normalize(float3(e.z, 0, -e.x)); w = c + r * v.positionOS.x + float3(0, v.positionOS.y, 0); o.f.y = c.z;
                #endif
                o.cs = TransformWorldToHClip(w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float T = _Time.y; float2 q = i.q; float soft = saturate((LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)), _ZBufferParams) - i.cs.w) * .8);
                #if defined(_KIND_MIST)
                float d = length(q - .5) * 2; return half4(.95, .93, .88, i.f.x * soft * pow(max(0, 1 - d), 1.6));
                #elif defined(_KIND_SHAFT)
                float e = 1 - abs(q.x * 2 - 1), a = e * e * (3 - 2 * e) * smoothstep(0, .25, q.y) * smoothstep(1, .3, q.y); a *= .45 + .75 * vn(float2(q.x * 5 + i.f.y, T * .12 + i.f.y)); return half4(float3(1, .78, .45) * a * i.f.x * soft * .06, 1);
                #else
                float n = fb(float2(q.x * 4 + i.f.y, q.y * 3 - T * 2.4)), w = .75 * pow(max(1 - q.y, 0), .6) * smoothstep(-.12, .25, q.y), a = smoothstep(w, w * .15, abs(q.x - .5 + (n - .45) * .5 * q.y) * 2 + n * q.y * .9) * smoothstep(0, .12, q.y); return half4(lerp(float3(1.1, .2, .02), float3(1.5, .85, .25), a * a) * a * 2.2, 1);
                #endif
            }
            ENDHLSL
        }
    }
}
