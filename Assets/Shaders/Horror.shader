// The thing that circles the broken islands of world 5, and the worms that cross its sky.
Shader "Lumen/Horror"
{
    Properties { _Open("Mouth", Float) = .06 _Head("Head along the way", Float) = 0 _Radius("Thickness", Float) = 2.6 _P0("Way 0", Vector) = (0,0,0,0) _P1("Way 1", Vector) = (0,0,0,0) _P2("Way 2", Vector) = (0,0,0,0) _P3("Way 3", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" } Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _HORROR _WORM
            #include "Lumen.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _P0, _P1, _P2, _P3; float _Open, _Head, _Radius; CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; float3 p : TEXCOORD2; float4 m : TEXCOORD3; float s : TEXCOORD4; };
            float3 way(float t) { float s = 1 - t; return _P0.xyz * s * s * s + _P1.xyz * 3 * s * s * t + _P2.xyz * 3 * s * t * t + _P3.xyz * t * t * t; }
            V vert(Attributes v)
            {
                V o; float T = _Time.y; float3 p = Flip(v.positionOS.xyz); o.p = p; o.m = v.a; o.s = 0;
                #if defined(_WORM)
                float s = _Head - p.z * .55, k = smoothstep(0, .25, p.z), gape = 1 + .12 * sin(T * 3) * step(.5, v.a.x); float3 t = normalize(way(s + .01) - way(s - .01)), X = normalize(cross(float3(0, 1, .01), t)), Y = cross(t, X), c = way(s) + X * sin(p.z * 13 - T * 2.6) * 1.3 * k + Y * cos(p.z * 9 - T * 1.9) * .8 * k, q = X * p.x + Y * p.y; o.n = normalize(q + 1e-5) * (v.a.x > 1.5 ? -1 : 1); o.ws = c + q * _Radius * gape; o.s = s;
                #else
                float w = v.a.x; if (v.a.w < 0) { p.y -= _Open * (15 + max(0, p.z - 20) * .5); p.z -= _Open * 4; } if (v.a.z > 1.5 && v.a.z < 2.5) p.y = p.y * (1 + _Open * .35) - _Open * 3; if (v.a.w > 0) p.y += sin(T * .42 - w * 1.6) * w * w * 150; else { float a = T * .5 + v.a.y - w * 5.5; p += float3(sin(a), cos(a * .83 + v.a.y) * .6, sin(a * .7 + 2 * v.a.y) * .7) * w * w * 26; }
                p *= 1 + .012 * sin(T * .6 + p.z * .03); o.ws = TransformObjectToWorld(Flip(p)); o.n = TransformObjectToWorldNormal(v.normalOS);
                #endif
                o.cs = TransformWorldToHClip(o.ws); return o;
            }
            float h(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5); }
            float n(float3 p) { TRILERP(h); }
            half4 frag(V i) : SV_Target
            {
                float T = _Time.y; float3 N = normalize(i.n), E = normalize(_WorldSpaceCameraPos - i.ws), P = i.p, c;
                #if defined(_WORM)
                clip(min(i.s, 1 - i.s)); float a = atan2(P.x, P.y), rim = pow(saturate(1 - abs(dot(N, E))), 2.2), band = abs(sin(P.z * 95)), sun = max(dot(N, normalize(float3(.42, .6, -.55))), 0); c = lerp(float3(.02, .008, .03), float3(.2, .07, .13), band) * (.45 + 1.5 * sun) + float3(.45, .16, .8) * rim * .7;
                float2 q = float2(a * 3.183, P.z * 30); c += float3(.15, 1.5, 1.3) * step(.78, h(float3(floor(q), 1))) * smoothstep(.34, .1, length(frac(q) - .5)) * (.6 + .4 * sin(T * 2 + P.z * 30)); c *= .75 + .25 * cos(a); if (i.m.x > 1.5) c = float3(1.5, .18, .1) * (.15 + .85 * smoothstep(0, .07, P.z)); else if (i.m.x > .5) c = float3(.85, .78, .62) * (.35 + .9 * sun + .3 * rim);
                c += float3(.7, .3, 2.2) * exp(-min(i.s, 1 - i.s) * 38) * 1.6; c = lerp(float3(.02, .008, .06), c, exp(-distance(_WorldSpaceCameraPos, i.ws) * .0035));
                #else
                if (dot(N, E) < 0) N = -N; float3 S = normalize(float3(120, 150, -230) - TransformObjectToWorld(float3(0, 0, 0))); float t = n(P * .16) * .6 + n(P * .5) * .4, rim = pow(saturate(1 - dot(N, E)), 2.6), sun = max(dot(N, S), 0); float4 M = i.m;
                if (M.z > 2.5) c = lerp(float3(.5, .42, .3), float3(.12, .07, .08), n(P * .5)) * (.12 + 1.2 * sun) + float3(.4, .12, .3) * rim * .5;
                else if (M.z > 1.5) c = lerp(float3(.05, 0, .01), float3(2.6, .34, .06), smoothstep(.25, .9, n(float3(P.xy * .25, T * .8 + P.z * .2))) * (.25 + .95 * _Open));
                else if (M.z > .5) { float blink = smoothstep(0, .05, abs(frac(T * .045) - .5)), k = max(dot(N, E), 0), slit = smoothstep(.04, .14, abs(N.x * E.z - N.z * E.x)); c = lerp(float3(.02, .05, .06), lerp(float3(1.5, .08, .03), float3(3.6, 1.25, .25), k * k * k) * (1 + _Open * .9) * lerp(.25, 1, slit), blink); }
                else
                {
                    float rot = n(P * .09 + 7), wet = pow(max(dot(N, normalize(S + E)), 0), 24); float3 skin = lerp(lerp(float3(.008, .014, .016), float3(.055, .075, .06), t), float3(.1, .022, .03), smoothstep(.5, .75, rot) * .7) * (.55 + .45 * smoothstep(.2, .5, abs(n(P * .3) - .5) * 4)); if (M.w > .9) skin = lerp(float3(.02, .006, .014), float3(.11, .02, .045), t);
                    c = skin * (.1 + 1.5 * sun) + float3(.3, .12, .55) * rim * (.3 + .8 * sun) + float3(.5, .5, .6) * wet * .35; c += float3(1, .07, .05) * smoothstep(.045, 0, abs(n(P * .1 + 3) - .5)) * smoothstep(.35, .65, n(P * .05)) * (.12 + .3 * pow(.5 + .5 * sin(T * 1.5 - P.z * .04), 4) + .8 * _Open); c = lerp(c, float3(.03, .012, .08), .2);
                }
                #endif
                return half4(max(c, 0), 1);
            }
            ENDHLSL
        }
    }
}
