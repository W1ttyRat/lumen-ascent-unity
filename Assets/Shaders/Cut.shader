// Cut-out cards that move in the wind: snowy pines (default), the banners of world 2 (_BANNER) and of world 3 (_DRAPE).
Shader "Lumen/Cut"
{
    Properties { _MainTex("Map", 2D) = "white" {} _Lift("Glow of the map", Color) = (0,0,0,0) _Cutoff("Cut", Float) = 0.4 _Rough("Roughness", Float) = 0.88 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" } Cull Off
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #define PASS_FORWARD
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _BANNER _DRAPE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Cut.hlsl"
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
            #pragma shader_feature_local _ _BANNER _DRAPE
            #include "Cut.hlsl"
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
            #pragma shader_feature_local _ _BANNER _DRAPE
            #include "Cut.hlsl"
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
            #pragma shader_feature_local _ _BANNER _DRAPE
            #include "Cut.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
