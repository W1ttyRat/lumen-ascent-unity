// Full screen pass before the post effects: light streaming from the sun between trees and rocks.
Shader "Lumen/Rays"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZTest Always ZWrite Off Cull Off Blend One Zero
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _RaySun, _RayCol; // screen position and strength, colour
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb; if (_RaySun.z <= 0) return half4(c, 1);
                float2 d = (_RaySun.xy - uv) / 20; float jit = frac(52.9829189 * frac(dot(floor(i.positionCS.xy), float2(.06711056, .00583715)))), sum = 0, w = 1, tw = 0; float2 p = uv + d * jit; float asp = _ScreenParams.x / _ScreenParams.y;
                for (int k = 0; k < 20; k++) { float sky = SampleSceneDepth(p) == UNITY_RAW_FAR_CLIP_VALUE; float2 e = (p - _RaySun.xy) * float2(asp, 1); sum += sky * w * exp(-dot(e, e) * 5); tw += w; w *= .955; p += d; }
                return half4(c + _RayCol.rgb * (sum / tw) * _RaySun.z, 1);
            }
            ENDHLSL
        }
    }
}
