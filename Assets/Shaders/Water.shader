// Streams and the lake: moving ripples, foam, and a bed that shows through by real depth.
Shader "Lumen/Water"
{
    Properties
    {
        _Color("Deep colour", Color) = (0.12,0.23,0.21,1) _Lake("Lake", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20" }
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
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Color; float _Lake; CBUFFER_END
        float wv(float2 p) { float T = _Time.y; return fb(p + float2(0, -T * (_Lake > .5 ? .15 : 1.1))) * .6 + fb(p * 1.9 + float2(T * .23, -T * (_Lake > .5 ? .1 : 1.7))) * .4; }
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float2 fp = _Lake > .5 ? Flip(i.ws).xz * .12 : float2(i.uv.x * 3.4, i.uv.y * .85); float dist = length(i.ws - _WorldSpaceCameraPos), ed = _Lake > .5 ? 0 : abs(i.uv.x * 2 - 1), e = .07, a0 = wv(fp), ax = wv(fp + float2(e, 0)), ay = wv(fp + float2(0, e)), ws = _Lake > .5 ? .5 : 2.4 * exp(-dist * .045) + .15;
            s.normal = normalize(float3(-(a0 - ax) * ws, 1, (a0 - ay) * ws)); float2 uv = GetNormalizedScreenSpaceUV(i.positionCS); float eye = i.positionCS.w;
            float bed = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - eye; float2 off = s.normal.xz * .035 * saturate(bed) / max(1, eye * .15); float bed2 = LinearEyeDepth(SampleSceneDepth(uv + off), _ZBufferParams) - eye; if (bed2 > 0) { uv += off; bed = bed2; }
            float deep = _Lake > .5 ? 1 : 1 - exp(-max(bed, 0) * 1.9); float3 under = SampleSceneColor(uv) * lerp(1, float3(.55, .8, .74), deep);
            float foam = _Lake > .5 ? 0 : smoothstep(.62, .8, wv(fp * 2.1) * .75 + pow(ed, 5) * .27 + i.a.x * .62 + saturate(1 - bed * 7) * .3); s.albedo = lerp(_Color.rgb * deep, float3(.86, .9, .9), foam * .85); s.rough = lerp(.06, .7, foam); s.metal = .02; s.emission = under * (1 - deep * .82) * (1 - foam); s.alpha = _Lake > .5 ? 1 : 1 - smoothstep(.93, 1, ed);
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
