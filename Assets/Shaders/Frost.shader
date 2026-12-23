// The creatures of world 2: skin, armour and cloth under frost (_FROST, _CLOTH, _CRACKS), fur cards (_FUR) and ice (_ICE).
Shader "Lumen/Frost"
{
    Properties { _MainTex("Map", 2D) = "white" {} _BumpMap("Normal", 2D) = "bump" {} _RoughMap("Rough", 2D) = "white" {} _Fur("Fur", 2D) = "white" {} _K("Scale, map, normal, rough", Vector) = (1,0.7,0.8,0.5) _F("Frost, its scale, cracks, tatters", Vector) = (0,5,0,1) [HDR] _GlowCol("Glow", Color) = (0.4,0.8,1,1) [HDR] _RimCol("Rim", Color) = (0.02,0.05,0.08,1) _Scale("Dissolve scale", Float) = 7 _RoughK("Roughness", Float) = 0.8 _MetalK("Metal", Float) = 0 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _GlowK("Power", Float) = 1 }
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
            #pragma shader_feature_local _ _FUR _ICE
            #pragma shader_feature_local _ _FROST
            #pragma shader_feature_local _ _CLOTH
            #pragma shader_feature_local _ _CRACKS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Frost.hlsl"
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
            #pragma shader_feature_local _ _FUR _ICE
            #pragma shader_feature_local _ _FROST
            #pragma shader_feature_local _ _CLOTH
            #pragma shader_feature_local _ _CRACKS
            #include "Frost.hlsl"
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
            #pragma shader_feature_local _ _FUR _ICE
            #pragma shader_feature_local _ _FROST
            #pragma shader_feature_local _ _CLOTH
            #pragma shader_feature_local _ _CRACKS
            #include "Frost.hlsl"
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
            #pragma shader_feature_local _ _FUR _ICE
            #pragma shader_feature_local _ _FROST
            #pragma shader_feature_local _ _CLOTH
            #pragma shader_feature_local _ _CRACKS
            #include "Frost.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
