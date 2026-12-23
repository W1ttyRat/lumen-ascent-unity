// The sky of the browser game: gradient, sun, lit clouds and hazy mountain ridges.
Shader "Lumen/Sky"
{
    Properties { tNoise("Noise", 2D) = "gray" {} _Face("Face", Float) = 0 _RoughMip("Roughness", Float) = 0 }
    HLSLINCLUDE
    #pragma target 4.5
    #include "Sky.hlsl"
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass { HLSLPROGRAM
            #pragma vertex vertSky
            #pragma fragment frag
            float4 frag(V i) : SV_Target { return float4(Sky(Flip(normalize(i.dir)), false, hs(float3(i.cs.xy, 3.7))), 1); }
            ENDHLSL }
    }
}
