// Weathered carved limestone: grain, pits, cracks, rain stains, lichen, and moss on the ledges.
Shader "Lumen/Stone"
{
    Properties
    {

    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back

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
        CBUFFER_START(UnityPerMaterial) float _Unused; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 W = Flip(i.ws), B = W + frac(Flip(i.origin) * float3(.731, .917, .533)) * 37; float3 N = s.normal; float dist = length(i.ws - _WorldSpaceCameraPos), lod = exp(-dist * .05);
            float a1 = n3(B * 2.1), a2 = n3(B * 6.7 + 5), a3 = n3(B * 23), a4 = n3(B * 61);
            float pit = smoothstep(.76, .9, n3(float3(dot(B, float3(7.1, 5.3, 2.2)), dot(B, float3(-5.9, 6.4, 3.1)), dot(B, float3(1.3, -3.7, 8.6))) + 9)) * lod;
            float crack = (1 - smoothstep(0, .03, abs(n3(float3(dot(B, float3(1.1, .6, -.7)), dot(B, float3(-.5, 1.2, .6)), dot(B, float3(.8, -.3, 1.1))) * 1.3) * .62 + a2 * .24 + a3 * .14 - .5))) * smoothstep(.52, .68, n3(B.zxy * .83 + 3)) * lod;
            float h = a2 * .016 + a3 * .006 * lod + a4 * .0022 * lod - pit * .012 - crack * .008;
            float3 st = lerp(float3(.185, .178, .16), float3(.36, .34, .295), a1 * .65 + a2 * .35); st = lerp(st, float3(.12, .125, .115), smoothstep(.42, .75, n3(float3(W.x * 1.7, W.y * .35, W.z * 1.7))) * .7); st *= .82 + .36 * a3; st *= 1 - .45 * pit - .5 * crack;
            st = lerp(st, float3(.36, .36, .24), smoothstep(.68, .76, n3(B * 5.3 + 21) * .8 + a3 * .2) * .5);
            float moss = smoothstep(.62, .8, saturate(N.y) * .38 + n3(W * .8 + 2) * .34 + a1 * .16 + a3 * .14) * .9; st = lerp(st, lerp(float3(.05, .07, .016), float3(.135, .165, .045), a3 * .6 + a4 * .5), moss * .92); h += moss * (.008 + a3 * .012 + a4 * .006) * lod * lod;
            s.albedo *= st; s.rough = lerp(.82 + .14 * a3, 1, moss); s.ao = 1 - .35 * pit - .3 * crack; s.thin = moss * .12;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float dt = dot(dx, r1); s.normal = normalize(abs(dt) * N - sign(dt) * (ddx(h) * r1 + ddy(h) * r2) * 1.15);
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
        CBUFFER_START(UnityPerMaterial) float _Unused; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 W = Flip(i.ws), B = W + frac(Flip(i.origin) * float3(.731, .917, .533)) * 37; float3 N = s.normal; float dist = length(i.ws - _WorldSpaceCameraPos), lod = exp(-dist * .05);
            float a1 = n3(B * 2.1), a2 = n3(B * 6.7 + 5), a3 = n3(B * 23), a4 = n3(B * 61);
            float pit = smoothstep(.76, .9, n3(float3(dot(B, float3(7.1, 5.3, 2.2)), dot(B, float3(-5.9, 6.4, 3.1)), dot(B, float3(1.3, -3.7, 8.6))) + 9)) * lod;
            float crack = (1 - smoothstep(0, .03, abs(n3(float3(dot(B, float3(1.1, .6, -.7)), dot(B, float3(-.5, 1.2, .6)), dot(B, float3(.8, -.3, 1.1))) * 1.3) * .62 + a2 * .24 + a3 * .14 - .5))) * smoothstep(.52, .68, n3(B.zxy * .83 + 3)) * lod;
            float h = a2 * .016 + a3 * .006 * lod + a4 * .0022 * lod - pit * .012 - crack * .008;
            float3 st = lerp(float3(.185, .178, .16), float3(.36, .34, .295), a1 * .65 + a2 * .35); st = lerp(st, float3(.12, .125, .115), smoothstep(.42, .75, n3(float3(W.x * 1.7, W.y * .35, W.z * 1.7))) * .7); st *= .82 + .36 * a3; st *= 1 - .45 * pit - .5 * crack;
            st = lerp(st, float3(.36, .36, .24), smoothstep(.68, .76, n3(B * 5.3 + 21) * .8 + a3 * .2) * .5);
            float moss = smoothstep(.62, .8, saturate(N.y) * .38 + n3(W * .8 + 2) * .34 + a1 * .16 + a3 * .14) * .9; st = lerp(st, lerp(float3(.05, .07, .016), float3(.135, .165, .045), a3 * .6 + a4 * .5), moss * .92); h += moss * (.008 + a3 * .012 + a4 * .006) * lod * lod;
            s.albedo *= st; s.rough = lerp(.82 + .14 * a3, 1, moss); s.ao = 1 - .35 * pit - .3 * crack; s.thin = moss * .12;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float dt = dot(dx, r1); s.normal = normalize(abs(dt) * N - sign(dt) * (ddx(h) * r1 + ddy(h) * r2) * 1.15);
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
        CBUFFER_START(UnityPerMaterial) float _Unused; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 W = Flip(i.ws), B = W + frac(Flip(i.origin) * float3(.731, .917, .533)) * 37; float3 N = s.normal; float dist = length(i.ws - _WorldSpaceCameraPos), lod = exp(-dist * .05);
            float a1 = n3(B * 2.1), a2 = n3(B * 6.7 + 5), a3 = n3(B * 23), a4 = n3(B * 61);
            float pit = smoothstep(.76, .9, n3(float3(dot(B, float3(7.1, 5.3, 2.2)), dot(B, float3(-5.9, 6.4, 3.1)), dot(B, float3(1.3, -3.7, 8.6))) + 9)) * lod;
            float crack = (1 - smoothstep(0, .03, abs(n3(float3(dot(B, float3(1.1, .6, -.7)), dot(B, float3(-.5, 1.2, .6)), dot(B, float3(.8, -.3, 1.1))) * 1.3) * .62 + a2 * .24 + a3 * .14 - .5))) * smoothstep(.52, .68, n3(B.zxy * .83 + 3)) * lod;
            float h = a2 * .016 + a3 * .006 * lod + a4 * .0022 * lod - pit * .012 - crack * .008;
            float3 st = lerp(float3(.185, .178, .16), float3(.36, .34, .295), a1 * .65 + a2 * .35); st = lerp(st, float3(.12, .125, .115), smoothstep(.42, .75, n3(float3(W.x * 1.7, W.y * .35, W.z * 1.7))) * .7); st *= .82 + .36 * a3; st *= 1 - .45 * pit - .5 * crack;
            st = lerp(st, float3(.36, .36, .24), smoothstep(.68, .76, n3(B * 5.3 + 21) * .8 + a3 * .2) * .5);
            float moss = smoothstep(.62, .8, saturate(N.y) * .38 + n3(W * .8 + 2) * .34 + a1 * .16 + a3 * .14) * .9; st = lerp(st, lerp(float3(.05, .07, .016), float3(.135, .165, .045), a3 * .6 + a4 * .5), moss * .92); h += moss * (.008 + a3 * .012 + a4 * .006) * lod * lod;
            s.albedo *= st; s.rough = lerp(.82 + .14 * a3, 1, moss); s.ao = 1 - .35 * pit - .3 * crack; s.thin = moss * .12;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float dt = dot(dx, r1); s.normal = normalize(abs(dt) * N - sign(dt) * (ddx(h) * r1 + ddy(h) * r2) * 1.15);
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
        CBUFFER_START(UnityPerMaterial) float _Unused; CBUFFER_END
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}
        void Paint(Varyings i, bool front, inout Surf s)
        {
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 W = Flip(i.ws), B = W + frac(Flip(i.origin) * float3(.731, .917, .533)) * 37; float3 N = s.normal; float dist = length(i.ws - _WorldSpaceCameraPos), lod = exp(-dist * .05);
            float a1 = n3(B * 2.1), a2 = n3(B * 6.7 + 5), a3 = n3(B * 23), a4 = n3(B * 61);
            float pit = smoothstep(.76, .9, n3(float3(dot(B, float3(7.1, 5.3, 2.2)), dot(B, float3(-5.9, 6.4, 3.1)), dot(B, float3(1.3, -3.7, 8.6))) + 9)) * lod;
            float crack = (1 - smoothstep(0, .03, abs(n3(float3(dot(B, float3(1.1, .6, -.7)), dot(B, float3(-.5, 1.2, .6)), dot(B, float3(.8, -.3, 1.1))) * 1.3) * .62 + a2 * .24 + a3 * .14 - .5))) * smoothstep(.52, .68, n3(B.zxy * .83 + 3)) * lod;
            float h = a2 * .016 + a3 * .006 * lod + a4 * .0022 * lod - pit * .012 - crack * .008;
            float3 st = lerp(float3(.185, .178, .16), float3(.36, .34, .295), a1 * .65 + a2 * .35); st = lerp(st, float3(.12, .125, .115), smoothstep(.42, .75, n3(float3(W.x * 1.7, W.y * .35, W.z * 1.7))) * .7); st *= .82 + .36 * a3; st *= 1 - .45 * pit - .5 * crack;
            st = lerp(st, float3(.36, .36, .24), smoothstep(.68, .76, n3(B * 5.3 + 21) * .8 + a3 * .2) * .5);
            float moss = smoothstep(.62, .8, saturate(N.y) * .38 + n3(W * .8 + 2) * .34 + a1 * .16 + a3 * .14) * .9; st = lerp(st, lerp(float3(.05, .07, .016), float3(.135, .165, .045), a3 * .6 + a4 * .5), moss * .92); h += moss * (.008 + a3 * .012 + a4 * .006) * lod * lod;
            s.albedo *= st; s.rough = lerp(.82 + .14 * a3, 1, moss); s.ao = 1 - .35 * pit - .3 * crack; s.thin = moss * .12;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float dt = dot(dx, r1); s.normal = normalize(abs(dt) * N - sign(dt) * (ddx(h) * r1 + ddy(h) * r2) * 1.15);
            #endif
        }
            #include "LumenPass.hlsl"
            ENDHLSL
        }
    }
}
