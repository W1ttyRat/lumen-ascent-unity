// Props painted with vertex colours: chests, the merchant, the hermit, braziers.
Shader "Lumen/Simple"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1) [HDR] _Emission("Emission", Color) = (0,0,0,0) _Glow("Glow from colour", Float) = 0 _Rough("Roughness", Float) = 0.8 _Metal("Metalness", Float) = 0 _Rainbow("Every colour, moving", Float) = 0 _Own("Light of its own, w: how much it breathes", Vector) = (0,0,0,0)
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
            
            #include "Lumen.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Emission; float4 _Own; float _Glow, _Rough, _Metal, _Rainbow; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            if (!front) s.normal = -s.normal; float3 c = s.albedo; s.albedo *= _Color.rgb * (1 - saturate(_Glow)); s.metal = _Metal; s.rough = _Rough; s.emission = _Emission.rgb + c * _Glow; if (_Own.x + _Own.y + _Own.z > 0) { s.albedo = 0; s.emission = c * _Own.rgb * (1 + _Own.w * sin(_Time.y * 1.5)); }
            #if defined(PASS_FORWARD)
            if (_Rainbow > 0) { float l = length(TransformWorldToObject(i.ws).xy); float3 h = .12 + .88 * (.5 + .5 * cos(6.2832 * (l * .95 - _Time.y * .16 + float3(0, .33, .67)))); s.albedo = h; s.emission = h * h * (_Rainbow * (.55 + .45 * sin(_Time.y * 2.2 - l * 7)) + 1.6 * pow(1 - abs(dot(normalize(s.normal), normalize(_WorldSpaceCameraPos - i.ws))), 3)); }
            float3 P = i.ws; float g = n3(P * 34) * .5 + n3(P * 9) * .5; s.albedo *= .78 + .44 * g; s.rough = saturate(s.rough + (g - .5) * .25);
            #endif
        }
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
            
            #include "Lumen.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Emission; float4 _Own; float _Glow, _Rough, _Metal, _Rainbow; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            if (!front) s.normal = -s.normal; float3 c = s.albedo; s.albedo *= _Color.rgb * (1 - saturate(_Glow)); s.metal = _Metal; s.rough = _Rough; s.emission = _Emission.rgb + c * _Glow; if (_Own.x + _Own.y + _Own.z > 0) { s.albedo = 0; s.emission = c * _Own.rgb * (1 + _Own.w * sin(_Time.y * 1.5)); }
            #if defined(PASS_FORWARD)
            if (_Rainbow > 0) { float l = length(TransformWorldToObject(i.ws).xy); float3 h = .12 + .88 * (.5 + .5 * cos(6.2832 * (l * .95 - _Time.y * .16 + float3(0, .33, .67)))); s.albedo = h; s.emission = h * h * (_Rainbow * (.55 + .45 * sin(_Time.y * 2.2 - l * 7)) + 1.6 * pow(1 - abs(dot(normalize(s.normal), normalize(_WorldSpaceCameraPos - i.ws))), 3)); }
            float3 P = i.ws; float g = n3(P * 34) * .5 + n3(P * 9) * .5; s.albedo *= .78 + .44 * g; s.rough = saturate(s.rough + (g - .5) * .25);
            #endif
        }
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
            
            #include "Lumen.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Emission; float4 _Own; float _Glow, _Rough, _Metal, _Rainbow; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            if (!front) s.normal = -s.normal; float3 c = s.albedo; s.albedo *= _Color.rgb * (1 - saturate(_Glow)); s.metal = _Metal; s.rough = _Rough; s.emission = _Emission.rgb + c * _Glow; if (_Own.x + _Own.y + _Own.z > 0) { s.albedo = 0; s.emission = c * _Own.rgb * (1 + _Own.w * sin(_Time.y * 1.5)); }
            #if defined(PASS_FORWARD)
            if (_Rainbow > 0) { float l = length(TransformWorldToObject(i.ws).xy); float3 h = .12 + .88 * (.5 + .5 * cos(6.2832 * (l * .95 - _Time.y * .16 + float3(0, .33, .67)))); s.albedo = h; s.emission = h * h * (_Rainbow * (.55 + .45 * sin(_Time.y * 2.2 - l * 7)) + 1.6 * pow(1 - abs(dot(normalize(s.normal), normalize(_WorldSpaceCameraPos - i.ws))), 3)); }
            float3 P = i.ws; float g = n3(P * 34) * .5 + n3(P * 9) * .5; s.albedo *= .78 + .44 * g; s.rough = saturate(s.rough + (g - .5) * .25);
            #endif
        }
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
            
            #include "Lumen.hlsl"
        CBUFFER_START(UnityPerMaterial) float4 _Color, _Emission; float4 _Own; float _Glow, _Rough, _Metal, _Rainbow; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            if (!front) s.normal = -s.normal; float3 c = s.albedo; s.albedo *= _Color.rgb * (1 - saturate(_Glow)); s.metal = _Metal; s.rough = _Rough; s.emission = _Emission.rgb + c * _Glow; if (_Own.x + _Own.y + _Own.z > 0) { s.albedo = 0; s.emission = c * _Own.rgb * (1 + _Own.w * sin(_Time.y * 1.5)); }
            #if defined(PASS_FORWARD)
            if (_Rainbow > 0) { float l = length(TransformWorldToObject(i.ws).xy); float3 h = .12 + .88 * (.5 + .5 * cos(6.2832 * (l * .95 - _Time.y * .16 + float3(0, .33, .67)))); s.albedo = h; s.emission = h * h * (_Rainbow * (.55 + .45 * sin(_Time.y * 2.2 - l * 7)) + 1.6 * pow(1 - abs(dot(normalize(s.normal), normalize(_WorldSpaceCameraPos - i.ws))), 3)); }
            float3 P = i.ws; float g = n3(P * 34) * .5 + n3(P * 9) * .5; s.albedo *= .78 + .44 * g; s.rough = saturate(s.rough + (g - .5) * .25);
            #endif
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
