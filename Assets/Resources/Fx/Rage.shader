// The power that shows on a boss after each stage of the fight: a burning rim, and from the second one on glowing cracks all over the body.
Shader "Lumen/FxRage"
{
    Properties { _Col("Colour", Vector) = (1,1,1,1) _K("K", Float) = 0 _Cracks("Cracks", Float) = 0 _H("Height", Float) = 3 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2" } Cull Back ZWrite Off ZTest LEqual Blend One One
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #include "Assets/Shaders/Fx.hlsl"

            CBUFFER_START(UnityPerMaterial) float4 _Col; float _K, _Cracks, _H; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 l : TEXCOORD2; };
            V vert(float4 pos : POSITION, float3 n : NORMAL) { V o; o.l = pos.xyz / _H; o.ws = TransformObjectToWorld(pos.xyz + n * (.004 * _H)); o.n = TransformObjectToWorldNormal(n); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.ws); float nv = saturate(dot(normalize(i.n), v)), T = _FxTime;
                float fl = fb(float2(i.l.x * 5 + i.l.z * 4, i.l.y * 7 - T * 1.1)), rim = pow(1 - nv, 2.6) * (.35 + 1.3 * fl);
                float c = abs(fb(float2(i.l.x * 9 - i.l.z * 7, i.l.y * 10 + i.l.z * 5)) - .5), crack = (1 - smoothstep(.008, .045, c)) * (.55 + .45 * sin(T * 3 + i.l.y * 9));
                return half4(_Col.rgb * ((rim * 1.5 + crack * _Cracks * 2.2) * _K * FogT(i.ws)), 0);
            }
            ENDHLSL
        }
    }
}
