// Fireflies and drifting pollen in a box around the camera.
Shader "Lumen/FxAmbient"
{
    Properties {  }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12" } Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            
            #include "Assets/Shaders/Fx.hlsl"

            struct S { float4 s, b; }; StructuredBuffer<S> _Seeds; TEXTURE2D(_Map); SAMPLER(sampler_Map);
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 col : TEXCOORD1; float3 ws : TEXCOORD2; };
            V vert(uint vid : SV_VertexID, uint id : SV_InstanceID)
            {
                V o; S d = _Seeds[id]; float4 aS = d.s, aB = d.b; float s = aS.w, T = _FxTime; float3 box = float3(44, 13, 44), vel = float3(-.12, .05, .08) * (.65 + .7 * aB.y), sway = float3(sin(T * (.5 + s) + s * 40), sin(T * (.7 + aB.y) + s * 70) * .5, cos(T * (.6 + aB.x * .7) + s * 90)) * 1.1 * (.4 + aB.x);
                float3 cam = _WorldSpaceCameraPos, w = aS.xyz * box + vel * T + sway, rel = w - cam + box * .5; rel = rel - box * floor(rel / box) - box * .5; float3 ed = 1 - smoothstep(.36, .5, abs(rel) / box), mv = ToView(cam + rel); float z = -mv.z, size, a, frame; float3 col;
                if (aB.z < .42) { float bl = pow(max(0, sin(T * (.9 + s * 1.3) + s * 60)), 3); size = .2 * (.7 + aB.x * .6); a = bl * 1.1; col = lerp(float3(1.7, 2.6, .55), float3(2.7, 2.1, .6), aB.y); frame = 0; } else { size = .022 + .02 * aB.x; a = .3 * (.5 + .5 * sin(T * 1.3 + s * 50)); col = float3(.95, .95, .7); frame = 15; }
                float px = size * _ScreenParams.y * .5 * abs(UNITY_MATRIX_P._m11) / max(z, .1); if (px < 1.6) { a *= px / 1.6; size *= 1.6 / max(px, .01); } a *= ed.x * ed.y * ed.z * smoothstep(.25, 1.3, z); float2 c = QUAD[vid]; mv.xy += c * size * .5;
                o.ws = ViewToWorld(mv); o.uv = (float2(fmod(frame, 4), floor(frame / 4)) + c * .5 + .5) * .25; o.col = float4(col, a); o.cs = FromView(mv); return o;
            }
            half4 frag(V i) : SV_Target { float4 t = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv); float a = t.a * i.col.a * FogT(i.ws); clip(a - .003); return half4(i.col.rgb * t.r * a, 0); }
            ENDHLSL
        }
    }
}
