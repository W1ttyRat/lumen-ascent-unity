// Rock, cliff and ground: textures projected from three sides, moss or grass on the tops, dirt where the terrain mask says so.
Shader "Lumen/World"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1) [HDR] _Emission("Emission", Color) = (0,0,0,0)
        _TxScale("Scales", Vector) = (0.3,0.3,0.3,0.31) _TxK("Normal, top, macro, sharpness", Vector) = (1,0.5,0.42,5) _TxK2("Slope start, end, wet, ao", Vector) = (0.82,0.6,0,1) _Heat("Cracks, lava light, metal, rough", Vector) = (0,1,0,1) _Shift("How far it has moved", Vector) = (0,0,0,0)
        txA0("Base", 2D) = "white" {} txN0("Base normal", 2D) = "bump" {} txA1("Top or slope", 2D) = "white" {} txN1("Top or slope normal", 2D) = "bump" {} txA2("Extra", 2D) = "white" {} txN2("Extra normal", 2D) = "bump" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } 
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
            #pragma shader_feature_local _ _TERRAIN _TOP
            #pragma shader_feature_local _ _HEAT
            #include "Lumen.hlsl"
            #include "World.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_SHADOW
            
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _TERRAIN _TOP
            #pragma shader_feature_local _ _HEAT
            #include "Lumen.hlsl"
            #include "World.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_DEPTH
            
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _TERRAIN _TOP
            #pragma shader_feature_local _ _HEAT
            #include "Lumen.hlsl"
            #include "World.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } 
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define PASS_NORMALS
            
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            #pragma shader_feature_local _ _TERRAIN _TOP
            #pragma shader_feature_local _ _HEAT
            #include "Lumen.hlsl"
            #include "World.hlsl"
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
