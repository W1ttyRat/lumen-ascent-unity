// Ice of world 2: walls and blocks, the frozen lake (_LAKE), the dark cave (_CAVE) and glowing crystals (_CRYSTAL).
Shader "Lumen/Ice"
{
    Properties { _Ice("Ice", 2D) = "black" {} _Glow("Glow", Float) = 0.24 }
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
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _LAKE _CAVE _CRYSTAL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Ice.hlsl"
            #include "LumenPass.hlsl"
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
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _LAKE _CAVE _CRYSTAL
            #include "Ice.hlsl"
            #include "LumenPass.hlsl"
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
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _LAKE _CAVE _CRYSTAL
            #include "Ice.hlsl"
            #include "LumenPass.hlsl"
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
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _LAKE _CAVE _CRYSTAL
            #include "Ice.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
