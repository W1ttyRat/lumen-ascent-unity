// The creatures of world 3: charred hide and iron with glowing cracks, and wings or cloth (_WING).
Shader "Lumen/Ember"
{
    Properties { _MainTex("Map", 2D) = "white" {} _BumpMap("Normal", 2D) = "bump" {} _Crack("Cracks", 2D) = "black" {} [HDR] _Hot("Hot", Color) = (1,0.27,0.04,1) [HDR] _Hot2("Hotter", Color) = (1,0.6,0.2,1) _Scl("Scale", Float) = 1 _Cs("Crack scale", Float) = 1 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _GlowK("Glow", Float) = 1 _Wind("Wind", Float) = 0.01 }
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
            #pragma shader_feature_local _ _WING
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Ember.hlsl"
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
            #pragma shader_feature_local _ _WING
            #include "Ember.hlsl"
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
            #pragma shader_feature_local _ _WING
            #include "Ember.hlsl"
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
            #pragma shader_feature_local _ _WING
            #include "Ember.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
