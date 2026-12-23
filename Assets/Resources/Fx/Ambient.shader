// What floats in the air around the camera: fireflies and pollen (0), snow (1) or embers and ash (2).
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

            struct S { float4 s, b; }; StructuredBuffer<S> _Seeds; TEXTURE2D(_Map); SAMPLER(sampler_Map); int _Mode; float4 _Box, _Vel, _P;
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 col : TEXCOORD1; float3 ws : TEXCOORD2; float solid : TEXCOORD3; };
            V vert(uint vid : SV_VertexID, uint id : SV_InstanceID)
            {
                V o; S d = _Seeds[id]; float4 aS = d.s, aB = d.b; float s = aS.w, T = _FxTime; float3 box = _Box.xyz, vel = _Vel.xyz * (.65 + .7 * aB.y); float2 sw = _P.xy; float3 sway = float3(sin(T * (.5 + s) + s * 40), sin(T * (.7 + aB.y) + s * 70) * sw.y, cos(T * (.6 + aB.x * .7) + s * 90)) * sw.x * (.4 + aB.x);
                float3 cam = _WorldSpaceCameraPos, w = aS.xyz * box + vel * T + sway, rel = w - cam + box * .5; rel = rel - box * floor(rel / box) - box * .5; float3 ed = 1 - smoothstep(.36, .5, abs(rel) / box), mv = ToView(cam + rel); float z = -mv.z, size, a, frame; float3 col;
                o.solid = _Mode == 1 ? 1 : 0; if (_Mode == 1) { size = lerp(.022, .06, aB.x * aB.x); a = .85; col = float3(.86, .92, 1) * _FxLight.rgb; frame = aB.x > .72 ? 8 : 15; size *= frame == 8 ? 1.5 : 1.6; } else if (_Mode == 2) { if (aB.z < .3) { size = .03 + .03 * aB.x; a = .42; col = float3(.17, .15, .145); frame = 11; o.solid = 1; } else { size = (.028 + .05 * aB.x * aB.x) * 1.5; a = .55 + .45 * sin(T * (6 + 9 * s) + s * 80); col = lerp(float3(3.6, 1.1, .22), float3(3.2, .55, .08), aB.y); frame = 15; } } else if (_Mode == 3) { size = lerp(.012, .034, aB.x * aB.x); a = .5; col = float3(.95, .72, .44) * _FxLight.rgb; frame = 15; o.solid = 1; } else if (_Mode == 4) { float tw = pow(.5 + .5 * sin(T * (.8 + s * 2) + s * 70), 3); size = .03 + .07 * aB.x * aB.x; a = .25 + .75 * tw; col = lerp(float3(.9, .7, 2.6), float3(.5, 1.5, 2.6), aB.y); frame = 15; } else if (aB.z < .42) { float bl = pow(max(0, sin(T * (.9 + s * 1.3) + s * 60)), 3); size = .2 * (.7 + aB.x * .6); a = bl * 1.1; col = lerp(float3(1.7, 2.6, .55), float3(2.7, 2.1, .6), aB.y); frame = 0; } else { size = .022 + .02 * aB.x; a = .3 * (.5 + .5 * sin(T * 1.3 + s * 50)); col = float3(.95, .95, .7); frame = 15; }
                float px = size * _ScreenParams.y * .5 * abs(UNITY_MATRIX_P._m11) / max(z, .1); if (px < 1.6) { a *= px / 1.6; size *= 1.6 / max(px, .01); } a *= ed.x * ed.y * ed.z * smoothstep(.25, 1.3, z); float2 c = QUAD[vid]; mv.xy += c * size * .5;
                o.ws = ViewToWorld(mv); o.uv = (float2(fmod(frame, 4), floor(frame / 4)) + c * .5 + .5) * .25; o.col = float4(col, a); o.cs = FromView(mv); return o;
            }
            half4 frag(V i) : SV_Target { float4 t = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv); float a = t.a * i.col.a * FogT(i.ws); clip(a - .003); return half4(i.col.rgb * t.r * a, a * i.solid); }
            ENDHLSL
        }
    }
}
