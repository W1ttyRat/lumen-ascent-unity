// Turns the sky into light for the scene: pass 0 draws it into a cube map, pass 1 blurs that by roughness. Kept apart because Unity runs every pass of a skybox shader.
Shader "Lumen/SkyBake"
{
    Properties { tNoise("Noise", 2D) = "gray" {} _Face("Face", Float) = 0 _RoughMip("Roughness", Float) = 0 }
    HLSLINCLUDE
    #pragma target 4.5
    #include "Sky.hlsl"
    ENDHLSL
    SubShader
    {
        Cull Off ZWrite Off
        Pass { ZTest Always HLSLPROGRAM
            #pragma vertex vertFace
            #pragma fragment frag
            float4 frag(V i) : SV_Target { return float4(Sky(Flip(normalize(i.dir)), true), 1); }
            ENDHLSL }
        Pass { ZTest Always HLSLPROGRAM
            #pragma vertex vertFace
            #pragma fragment frag
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.dir), t = BindTangent(n), b = cross(n, t), sum = 0; float a = max(_RoughMip * _RoughMip, .002), w = 0; if (_RoughMip < .01) return SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, n, 1); const uint N = 64;
                for (uint k = 0; k < N; k++) { float2 x = float2((k + .5) / N, frac(k * .61803399)); float c = sqrt((1 - x.x) / (1 + (a * a - 1) * x.x)), s = sqrt(1 - c * c), ph = 6.2831853 * x.y; float3 hv = t * (s * cos(ph)) + b * (s * sin(ph)) + n * c, l = 2 * dot(n, hv) * hv - n; float nl = dot(n, l); if (nl > 0) { sum += SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, l, _RoughMip * 5).rgb * nl; w += nl; } }
                return float4(sum / max(w, 1e-3), 1);
            }
            ENDHLSL }
    }
}
