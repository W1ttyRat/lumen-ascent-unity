// Layered fur; see Fur.hlsl. Layer 0 is the skin under it.
Shader "Lumen/FxFur"
{
    Properties { [HDR] _Hot("Hot", Color) = (1,0.27,0.04,1) [HDR] _Hot2("Hotter", Color) = (1,0.6,0.2,1) _H("Layer", Float) = 0 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _GlowK("Glow", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #define PASS_FORWARD
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
                                    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Fur.hlsl"
            #include "Assets/Shaders/LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #define PASS_SHADOW
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
                                    #include "Fur.hlsl"
            #include "Assets/Shaders/LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #define PASS_DEPTH
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
                                    #include "Fur.hlsl"
            #include "Assets/Shaders/LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #define PASS_NORMALS
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
                                    #include "Fur.hlsl"
            #include "Assets/Shaders/LumenPass.hlsl"
            ENDHLSL
        }
    }
}
