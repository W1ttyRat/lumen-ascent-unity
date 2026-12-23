// Waterfalls: three sheets of torn, falling water.
Shader "Lumen/Falls"
{
    Properties
    {

    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10" }
        Cull Off

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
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
            #define LUMEN_TRANSPARENT
            #include "Lumen.hlsl"
        CBUFFER_START(UnityPerMaterial) float _Unused; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float t = i.color.r, ly = i.color.g, uu = i.uv.x - ly * 7.4, e = abs(uu * 2 - 1), v = i.uv.y * (1 - .25 * t) - _Time.y * (.62 + ly * .2), st = fb(float2(i.uv.x * 13, v * 2.2)), st2 = fb(float2(i.uv.x * 30 + 4, v * 3.7));
            float a = smoothstep(.3, .72, st * .62 + st2 * .42 + t * .1 - ly * .1); a = lerp(a, 1, .25 * (1 - ly)); a *= 1 - smoothstep(.72 + .2 * st, 1, e); a *= smoothstep(1.02, .9, t + st * .06);
            s.albedo = lerp(float3(.26, .42, .42), float3(.93, .97, .98), saturate(a * .8 + st2 * .35)); s.alpha = a * .88; s.rough = .35; s.thin = .5; s.normal = normalize(float3(-(st - .5) * 1.6, .45, -1));
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
