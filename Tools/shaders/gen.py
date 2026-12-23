import sys
FWD='''#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP'''
def shader(name, about, props, cb, body, cull='Off', local='', passes=('F','S','D','N'), state='', tags='"RenderType"="Opaque" "Queue"="Geometry"'):
    def p(kind):
        n,mode,d,extra={'F':('Forward','UniversalForward','PASS_FORWARD',state),'S':('ShadowCaster','ShadowCaster','PASS_SHADOW','ColorMask 0'),'D':('DepthOnly','DepthOnly','PASS_DEPTH','ColorMask R'),'N':('DepthNormals','DepthNormals','PASS_NORMALS','')}[kind]
        return f'''
        Pass
        {{
            Name "{n}" Tags {{ "LightMode"="{mode}" }} {extra}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define {d}
            {FWD if kind=='F' else ''}
            #pragma target 4.5
            #pragma multi_compile_local _ _INSTANCED
            {local}
            #include "Lumen.hlsl"
{body.replace('@CB', 'CBUFFER_START(UnityPerMaterial) '+cb+' CBUFFER_END')}
            #include "LumenPass.hlsl"
            ENDHLSL
        }}'''
    return f'''// {about}
Shader "Lumen/{name}"
{{
    Properties
    {{
{props}
    }}
    SubShader
    {{
        Tags {{ "RenderPipeline"="UniversalPipeline" {tags} }}
        Cull {cull}
{''.join(p(k) for k in passes)}
    }}
}}
'''
def w(name,*a,**k): open(name+'.shader','w',newline='\n').write(shader(name,*a,**k))
NOBEND='        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m) {}\n'

w('World','Rock, cliff and ground: textures projected from three sides, moss or grass on the tops, dirt where the terrain mask says so.',
'''        _Color("Color", Color) = (1,1,1,1) [HDR] _Emission("Emission", Color) = (0,0,0,0)
        _TxScale("Scales", Vector) = (0.3,0.3,0.3,0.31) _TxK("Normal, top, macro, sharpness", Vector) = (1,0.5,0.42,5) _TxK2("Slope start, end, wet, ao", Vector) = (0.82,0.6,0,1)
        txA0("Base", 2D) = "white" {} txN0("Base normal", 2D) = "bump" {} txA1("Top or slope", 2D) = "white" {} txN1("Top or slope normal", 2D) = "bump" {} txA2("Extra", 2D) = "white" {} txN2("Extra normal", 2D) = "bump" {}''',
'float4 _Color, _Emission, _TxScale, _TxK, _TxK2;',
'''        TEXTURE2D(txA0); TEXTURE2D(txN0); TEXTURE2D(txA1); TEXTURE2D(txN1); TEXTURE2D(txA2); TEXTURE2D(txN2); SAMPLER(sampler_trilinear_repeat_aniso8);
        @CB
        struct TxL { float4 a; float3 g; float2 ra; };
        #define TXARG Texture2D A, Texture2D N
        void txAdd(TXARG, float2 uv, float2 dx, float2 dy, float3 U, float3 V, float w, inout TxL o)
        {
            float4 n = SAMPLE_TEXTURE2D_GRAD(N, sampler_trilinear_repeat_aniso8, uv, dx, dy); float2 t = n.xy * 2 - 1, g = t / sqrt(max(.04, 1 - dot(t, t)));
            o.a += SAMPLE_TEXTURE2D_GRAD(A, sampler_trilinear_repeat_aniso8, uv, dx, dy) * w; o.g += (U * g.x + V * g.y) * w; o.ra += n.zw * w;
        }
        void txTri(TXARG, float3 p, float3 dx, float3 dy, float3 w, float s, float k, inout TxL o)
        {
            p *= s; dx *= s; dy *= s;
            [branch] if (w.x > .004) txAdd(A, N, p.zy, dx.zy, dy.zy, float3(0,0,1), float3(0,1,0), w.x * k, o);
            [branch] if (w.y > .004) txAdd(A, N, p.xz + .37, dx.xz, dy.xz, float3(1,0,0), float3(0,0,1), w.y * k, o);
            [branch] if (w.z > .004) txAdd(A, N, p.xy + .71, dx.xy, dy.xy, float3(1,0,0), float3(0,1,0), w.z * k, o);
        }
        // near scale, cross-fading to a larger scale in the distance so repeats never line up
        TxL txTriD(TXARG, float3 p, float3 dx, float3 dy, float3 w, float s, float far) { TxL o = (TxL)0; [branch] if (far < .99) txTri(A, N, p, dx, dy, w, s, 1 - far, o); [branch] if (far > .01) txTri(A, N, p + 3.7, dx, dy, w, s * _TxScale.w, far, o); return o; }
        float2 Rot(float2 v) { return float2(.8 * v.x - .6 * v.y, .6 * v.x + .8 * v.y); }
        TxL txGround(TXARG, float3 p, float3 dx, float3 dy, float s, float m)
        {
            TxL o = (TxL)0; float t = s * _TxScale.w;
            [branch] if (m < .99) txAdd(A, N, p.xz * s, dx.xz * s, dy.xz * s, float3(1,0,0), float3(0,0,1), 1 - m, o);
            [branch] if (m > .01) txAdd(A, N, Rot(p.xz) * t + .43, Rot(dx.xz) * t, Rot(dy.xz) * t, float3(.8,0,-.6), float3(.6,0,.8), m, o); return o;
        }
        float txHB(float t, float ha, float hb) { return smoothstep(-.22, .22, t * 2 - 1 + (hb - ha) * .75); }
        TxL txMix(TxL a, TxL b, float t) { TxL o; o.a = lerp(a.a, b.a, t); o.g = lerp(a.g, b.g, t); o.ra = lerp(a.ra, b.ra, t); return o; }
'''+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 P = Flip(i.ws), N = Flip(s.normal) * (front ? 1 : -1), dx = ddx(P), dy = ddy(P), w = max(abs(N) - .12, 0); w = pow(w, _TxK.w); w /= max(w.x + w.y + w.z, 1e-5);
            float dist = length(i.ws - _WorldSpaceCameraPos), m1 = n3(P * .11), m2 = n3(P * .43 + 7), m3 = n3(P * .029 + 3), mac = m1 * .5 + m2 * .25 + m3 * .45 - .6, far = smoothstep(14, 60, dist) * .8; TxL r;
            #if defined(_TERRAIN)
            float mask = i.a.x, mx = clamp(smoothstep(.38, .62, m2 * .5 + m1 * .5) * .55 + far * .5, 0, .9); r = txGround(txA0, txN0, P, dx, dy, _TxScale.x, mx);
            [branch] if (mask > .01) { TxL x = txGround(txA2, txN2, P, dx, dy, _TxScale.z, mx); r = txMix(r, x, txHB(saturate(mask + mac * .35 * (1 - abs(mask * 2 - 1))), r.a.a, x.a.a)); }
            float sl = 1 - smoothstep(_TxK2.y, _TxK2.x, N.y + mac * .16); float3 bent = P + float3(0, (m1 + m3 * 2 - 1.5) * .9, 0);
            [branch] if (sl > .005) { TxL x = txTriD(txA1, txN1, bent, dx, dy, w, _TxScale.y, far); r = txMix(r, x, txHB(sl, r.a.a, x.a.a)); }
            #else
            r = txTriD(txA0, txN0, P, dx, dy, w, _TxScale.x, far);
            #if defined(_TOP)
            float3 p1 = normalize(N + (r.g - N * dot(N, r.g)) * .8); float e1 = lerp(1.12, -.12, _TxK.y), tp = smoothstep(e1 - .2, e1 + .2, N.y * .62 + p1.y * .38 + mac * .3 + (.5 - r.a.a) * .22);
            [branch] if (tp > .004) { TxL x = txTriD(txA1, txN1, P, dx, dy, w, _TxScale.y, far); float t = txHB(tp, r.a.a * .6 + .2, x.a.a); x.g += r.g * .25; r = txMix(r, x, t); }
            #endif
            #endif
            float3 tint = 1 + _TxK.z * (mac * float3(1, .97, .9) + (m3 - .5) * float3(.28, 0, -.28)), G = r.g * _TxK.x;
            s.albedo *= _Color.rgb * r.a.rgb * max(tint, .2); s.rough = clamp(r.ra.x * (1 + mac * .12), .03, 1); s.ao = lerp(1, r.ra.y, _TxK2.w); s.normal = Flip(normalize(N + G - N * dot(N, G))); s.emission = _Emission.rgb;
            #endif
        }''', local='#pragma shader_feature_local _ _TERRAIN _TOP')

w('Stone','Weathered carved limestone: grain, pits, cracks, rain stains, lichen, and moss on the ledges.','','float _Unused;',
'''        @CB
'''+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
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
        }''',cull='Back')

w('Foliage','Leaves, grass, ferns, flowers, ivy and bark: sways in the wind, lets the sun shine through, thins out close to the camera.',
'''        _Color("Color", Color) = (1,1,1,1) _MainTex("Map", 2D) = "white" {} _BumpMap("Normal", 2D) = "bump" {} _RoughMap("Occlusion and roughness", 2D) = "white" {}
        _Cutoff("Cutoff", Float) = 0 _Thin("Light through", Float) = 0 _Rough("Roughness", Float) = 1 _Fade("Shrink distance", Float) = 0 _Near("Clear near camera", Float) = 0
        _Sway("Tree, leaf, grass x, grass z", Vector) = (0,0,0,0) _Hang("Ivy, vine", Vector) = (0,0,0,0)''',
'float4 _Color, _Sway, _Hang; float _Cutoff, _Thin, _Rough, _Fade, _Near;',
'''        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); float4 _Push;
        @CB
        void Bend(inout float3 p, inout float3 n, float3 o, Attributes v, float4x4 m)
        {
            float T = _Time.y, ph = -o.x * .35 + o.z * .27, gust = .55 + .45 * sin(T * .45 - o.x * .05 + o.z * .04); float3 q = p; float hh = max(p.y, 0), b = hh * hh * .00055 * gust * _Sway.x;
            p.x += b * sin(T * 1.1 + ph); p.z += b * .7 * sin(T * .9 + ph * 1.3); p += _Sway.y * .045 * gust * float3(sin(T * 2.7 + q.x * 2 + ph), sin(T * 3.1 + q.z * 2.3 + ph), cos(T * 2.3 + q.y * 1.7));
            float k = q.y * q.y, w = sin(T * 1.7 + ph * 1.6) * .5 + sin(T * 3.3 + ph * 4) * .22 + .35; p.x += k * w * gust * _Sway.z; p.z += k * w * gust * _Sway.w;
            // grass parts around the hero
            if (_Sway.z > .2) { float2 d = o.xz - _Push.xz; float l = length(d); float a = saturate(1 - l / 1.1) * saturate(1 - abs(o.y - _Push.y) / 1.5); float2 u = l > .01 ? d / l : float2(1, 0); float3 local = mul((float3x3)transpose(m), float3(u.x, 0, u.y)); p += normalize(local + 1e-5) * a * hh * .55; p.y *= 1 - .45 * a; }
            p.z += _Hang.x * .03 * sin(T * 1.9 + o.y * 3 - o.x); float s = .5 - q.y; p.x += _Hang.y * s * s * .12 * gust * sin(T * 1.3 + ph * 3 + o.y); p.z += _Hang.y * s * s * .08 * sin(T * 1.1 + ph * 5);
            if (_Fade > 0) p *= 1 - smoothstep(_Fade * .62, _Fade, distance(_WorldSpaceCameraPos.xz, o.xz));
        }
        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
            if (_Cutoff > 0)
            {
                // keep the leaves from dissolving away in the smaller mip levels
                float2 px = i.uv * 256; float lod = max(0, .5 * log2(max(dot(ddx(px), ddx(px)), dot(ddy(px), ddy(px))))); clip(t.a * (1 + lod * .22) - _Cutoff);
                #if !defined(PASS_SHADOW)
                float d = length(i.ws - _WorldSpaceCameraPos); if (d < _Near) clip(smoothstep(_Near * .35, _Near, d) - frac(52.98 * frac(dot(floor(i.positionCS.xy), float2(.0671, .00584)))));
                #endif
            }
            s.albedo *= t.rgb * _Color.rgb; s.rough = _Rough; s.thin = _Thin; s.spec = _Thin > 0 ? .55 : 1;
            #if defined(_BARK) && (defined(PASS_FORWARD) || defined(PASS_NORMALS))
            float4 orm = SAMPLE_TEXTURE2D(_RoughMap, sampler_MainTex, i.uv); s.ao = orm.r; s.rough = _Rough * orm.g; float2 g = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, i.uv).xy * 2 - 1;
            float3 dx = ddx(i.ws), dy = ddy(i.ws), N = s.normal, r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float q = rcp(sqrt(max(max(dot(T, T), dot(B, B)), 1e-20))); s.normal = normalize(N * sqrt(saturate(1 - dot(g, g))) + (T * g.x + B * g.y) * q * sign(dot(dx, r1)));
            #endif
        }''',local='#pragma shader_feature_local _BARK')

w('Simple','Props painted with vertex colours: chests, the merchant, the hermit, braziers.',
'''        _Color("Color", Color) = (1,1,1,1) [HDR] _Emission("Emission", Color) = (0,0,0,0) _Glow("Glow from colour", Float) = 0 _Rough("Roughness", Float) = 0.8 _Metal("Metalness", Float) = 0''',
'float4 _Color, _Emission; float _Glow, _Rough, _Metal;',
'''        @CB
'''+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            if (!front) s.normal = -s.normal; float3 c = s.albedo; s.albedo *= _Color.rgb * (1 - saturate(_Glow)); s.metal = _Metal; s.rough = _Rough; s.emission = _Emission.rgb + c * _Glow;
            #if defined(PASS_FORWARD)
            float3 P = i.ws; float g = n3(P * 34) * .5 + n3(P * 9) * .5; s.albedo *= .78 + .44 * g; s.rough = saturate(s.rough + (g - .5) * .25);
            #endif
        }''')

TRI='''        float3 TriW(float3 n, float k) { float3 w = pow(abs(normalize(n)), k); return w / (w.x + w.y + w.z); }
'''
w('Foe','Creatures of the forest: skin, cloth, metal and rock on one mesh, with a hit flash, glowing cracks and a burning dissolve.',
'''        _MainTex("Map", 2D) = "white" {} _BumpMap("Normal", 2D) = "bump" {} _Crack("Cracks", 2D) = "black" {}
        _Tile("Tiles, detail, normal, noise", Vector) = (3,0.75,0.55,13) _Edge("Edge", Color) = (1,0.55,0.12,1) _Rim("Rim", Float) = 0.04 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _GlowK("Glow", Float) = 1''',
'float4 _Tile, _Edge; float _Rim, _Flash, _Dissolve, _GlowK;',
'''        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_BumpMap); TEXTURE2D(_Crack);
        @CB
'''+TRI+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float edge = 0;
            if (_Dissolve > 0) { float d = n3(P * _Tile.w) * .65 + n3(P * _Tile.w * 2.7) * .35, th = _Dissolve * 1.02; d = d * .86 + .07; clip(d - th); edge = (1 - smoothstep(0, .09, d - th)) * smoothstep(0, .08, _Dissolve); }
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float3 w = TriW(BN, 4), q = P * _Tile.x, V = GetWorldSpaceNormalizeViewDir(i.ws); float2 X = q.zy, Y = q.xz, Z = q.xy;
            #define TRI3(T) (SAMPLE_TEXTURE2D(T, sampler_MainTex, X) * w.x + SAMPLE_TEXTURE2D(T, sampler_MainTex, Y) * w.y + SAMPLE_TEXTURE2D(T, sampler_MainTex, Z) * w.z)
            float2 nx = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, X).xy * 2 - 1, ny = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, Y).xy * 2 - 1, nz = SAMPLE_TEXTURE2D(_BumpMap, sampler_MainTex, Z).xy * 2 - 1;
            float3 pb = float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.xy, 0) * w.z, mean = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, .5, 12).rgb, tex = TRI3(_MainTex).rgb;
            #if defined(_CRACKED)
            // the mimic: glow in the cracks of the wood
            float4 fx = i.a; float2 cx = P.zy, cy = P.xz, cz = P.xy; float4 cr = SAMPLE_TEXTURE2D(_Crack, sampler_MainTex, cx) * w.x + SAMPLE_TEXTURE2D(_Crack, sampler_MainTex, cy) * w.y + SAMPLE_TEXTURE2D(_Crack, sampler_MainTex, cz) * w.z;
            float3 D = clamp(tex / max(mean, .03), 0, 2.5); s.albedo *= lerp(1, D, .7); s.rough = clamp(fx.z * (.75 + .5 * dot(D, .33)) + (.5 - cr.g) * .25, .12, 1); s.metal = fx.w; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * .75)));
            s.emission = lerp(_Edge.rgb, float3(1, .8, .3), fx.y * .4) * fx.y * (1.15 + 1.1 * saturate(_GlowK - 1));
            #else
            float3 mat = i.a.xyz; float lum = dot(tex, float3(.3, .6, .1)) / max(.02, dot(mean, float3(.3, .6, .1))); s.albedo *= lerp(1, clamp(lum, .25, 2.2), _Tile.y * (1 - min(1, mat.z))); float crk = 0;
            #if defined(_ROCK)
            { float3 r = P * 1.15 + float3(3.1, 0, 7.7); r += (float3(n3(r * 2.6), n3(r * 2.6 + 9), n3(r * 2.6 + 21)) - .5) * .7; float a = abs(n3(r) - .5) * 2, b = abs(n3(r * 2.3 + 4) - .5) * 2, msk = smoothstep(.42, .6, n3(P * .55 + 11)), px = max(1e-5, (length(ddx(P)) + length(ddy(P))) * .75), da = a / max(.8, fwidth(a) / px), db = b / max(1.6, fwidth(b) / px);
              crk = smoothstep(.02, .004, da) * msk; float drk = max(smoothstep(.06, .012, da), smoothstep(.03, 0, db) * .8); s.albedo *= 1 - .72 * drk * (1 - min(1, mat.z)); s.ao *= 1 - .5 * drk; }
            #endif
            s.rough = clamp(mat.x * lerp(1, 1.25 - .25 * lum, .7), .06, 1); s.metal = max(0, mat.y); s.spec = 1 + min(0, mat.y); s.ao *= 1 + min(0, mat.y) * .6; s.normal = normalize(BindToWorld(i, Flip(normalize(BN) + pb * _Tile.z)));
            s.emission = i.color.rgb * mat.z * _GlowK * 1.3 + _Edge.rgb * crk * .75 * _GlowK * (.55 + .6 * n3(P * 3));
            #endif
            float fr = pow(1 - saturate(dot(s.normal, V)), 3); s.emission += (s.albedo * .6 + .02) * fr * _Rim * 2 + float3(1, .82, .62) * _Flash * (.2 + fr * .7) + _Edge.rgb * edge * 3.2;
            #endif
        }''',local='#pragma shader_feature_local _ _ROCK _CRACKED')

ENERGY='''        float3 Hue(float h) { return saturate(abs(fmod(h * 6 + float3(0, 4, 2), 6) - 3) - 1); }
        float3 Energy(float f) { float T = _Time.y; float3 c = lerp(_A.rgb, _B.rgb, .5 + .5 * sin(f * 5 - T * 1.1)); return lerp(c, lerp(.25, 1, Hue(frac(f * .75 - T * .13))), _Rainbow); }
        float Pulse(float f) { float w = frac(f * .95 - _Time.y * .6), w2 = frac(f * .95 - _Time.y * .6 + .12); return .5 + 1.5 * smoothstep(0, .04, w) * exp(-(1 - w) * 6) + .5 * exp(-(1 - w2) * 14); }
        float Burn(float3 b) { if (_Dissolve <= 0) return 1; float d = nS(b * 34) * .6 + nS(b * 9) * .4 + (1 - _Dissolve) * 1.2 - 1.06 + b.y * .12; clip(d); return d; }
'''
HP='''_A("Energy A", Color) = (0.07,0.9,1,1) _B("Energy B", Color) = (0.1,1,0.6,1) _MetalCol("Metal", Color) = (0.4,0.45,0.5,1) _TrimCol("Trim", Color) = (0.6,0.55,0.47,1) _ClothCol("Cloth", Color) = (0.08,0.21,0.26,1)
        _GlowK("Glow", Float) = 1 _Flash("Flash", Float) = 0 _Dissolve("Dissolve", Float) = 0 _Rainbow("Rainbow", Float) = 0 _Tier("Tier", Float) = 0 _Boost("Boost", Float) = 0'''
HC='float4 _A, _B, _MetalCol, _TrimCol, _ClothCol; float _GlowK, _Flash, _Dissolve, _Rainbow, _Tier, _Boost;'
w('Armor','The Lumen Warden: worn plate, mail and trim with light running through the engraved channels.',
'''        tA1("Relief", 2D) = "gray" {} tA2("Wear", 2D) = "gray" {} tDet("Detail", 2D) = "gray" {} tChain("Mail", 2D) = "gray" {} '''+HP,HC,
'''        TEXTURE2D(tA1); TEXTURE2D(tA2); TEXTURE2D(tDet); TEXTURE2D(tChain); SAMPLER(sampler_tA1); SAMPLER(sampler_tDet);
        @CB
'''+ENERGY+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            float3 P = Flip(i.bp), BN = Flip(i.bn); float D = Burn(P);
            #if defined(PASS_FORWARD) || defined(PASS_NORMALS)
            float4 M = i.a, K = i.b; float2 uv = i.uv; float cl = saturate(M.z), solid = saturate(M.w), mail = step(1.5, M.z); float4 a1 = SAMPLE_TEXTURE2D(tA1, sampler_tA1, uv), a2 = SAMPLE_TEXTURE2D(tA2, sampler_tA1, uv), ch = SAMPLE_TEXTURE2D(tChain, sampler_tDet, uv);
            a1 = lerp(a1, float4(.5, .5, 0, 0), cl); a2 = lerp(a2, float4(.5, 0, 0, 0), cl); float3 w = pow(abs(normalize(BN)), 5); w /= w.x + w.y + w.z; float3 q = P * 5.5;
            float4 dX = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.zy), dY = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xz), dZ = SAMPLE_TEXTURE2D(tDet, sampler_tDet, q.xy), det = dX * w.x + dY * w.y + dZ * w.z;
            float trim = max(M.y, a1.a * (1 - cl) * (1 - solid)), plate = M.x * (1 - trim), cav = smoothstep(.18, .5, a2.r), wear = smoothstep(.6, .78, a2.r + (det.a - .5) * .35); float3 steel = float3(.5, .52, .55), alb = _MetalCol.rgb * plate + _TrimCol.rgb * trim + _ClothCol.rgb * cl + steel * max(0, 1 - plate - trim - cl - solid);
            alb *= lerp(.2, 1, cav); alb = lerp(alb, lerp(alb * 1.9, steel, .35), wear * .55 * (1 - cl) * (1 - trim)); alb *= lerp(.72, 1.22, det.a); alb = lerp(alb, alb * float3(1.1, .86, .7), smoothstep(.62, .85, det.b) * .45 * (1 - cl)); alb = lerp(alb, float3(.34, .36, .39) * lerp(.12, 1, ch.b), mail); alb *= K.y; alb *= 1 - solid * .9;
            s.albedo = alb; s.rough = lerp(clamp(K.x + (det.b - .5) * .3 * (1 - cl) + (1 - cav) * .3 - wear * .1 - trim * .06, .13, 1), .42, mail); s.metal = lerp(1, mail * .9, cl) * lerp(.55, 1, cav); s.ao = lerp(.45, 1, cav) * saturate(K.y);
            float3 g = 0; float2 u = dX.xy * 2 - 1; g += float3(0, u.y, u.x) * w.x; u = dY.xy * 2 - 1; g += float3(u.x, 0, u.y) * w.y; u = dZ.xy * 2 - 1; g += float3(u.x, u.y, 0) * w.z;
            float3 N = s.normal * (front ? 1 : -1), dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float2 ux = ddx(uv), uy = ddy(uv); float3 T = r1 * ux.x + r2 * uy.x, B = r1 * ux.y + r2 * uy.y; float dd = max(dot(T, T), dot(B, B)), sc = dd == 0 ? 0 : rsqrt(dd) * sign(dot(dx, r1)); float2 mN = lerp(a1.xy * 2 - 1, ch.xy * 2 - 1, mail); if (cl > .5 && mail < .5) mN = 0;
            float3 V = GetWorldSpaceNormalizeViewDir(i.ws); s.normal = normalize(N + (T * mN.x + B * mN.y) * sc * 1.15 + BindToWorld(i, Flip(g)) * (.17 + cl * .2) * (1 - solid));
            float f = K.z, gl = a1.b + a2.g * smoothstep(.5, 3, _Tier) * .85; gl *= lerp(1, solid, step(.01, solid)); gl = max(gl * K.w, 0); float3 ec = Energy(f); float pu = Pulse(f); float3 e = lerp(ec, 1, .22 * gl * saturate(pu - .4) * (1 - _Rainbow * .6)) * gl * (1.05 + 1.05 * pu) * _GlowK * (1 + _Boost) * 1.5;
            float nv = saturate(dot(V, N)), fr = pow(1 - nv, 3.6); e += ec * fr * (.22 + .3 * _Boost) * _GlowK * (1 - solid) * K.y; e += ec * SAMPLE_TEXTURE2D_LOD(tA1, sampler_tA1, uv, 4.5).b * (1 - cl) * .14 * _GlowK * (1 - solid);
            s.emission = e + float3(1, .85, .8) * _Flash * (.25 + .9 * fr) + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
            #endif
        }''')
w('Cape','The hero\\\'s cape: woven cloth with a glowing pattern and torn edges.'.replace("\\\\'","'").replace("\\'","'"),
'''        _MainTex("Pattern", 2D) = "white" {} '''+HP,HC,
'''        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        @CB
'''+ENERGY+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            float4 ct = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(ct.g - .5); float2 c = i.uv; float dn = 1 - c.y, D = Burn(float3((c.x - .5) * .9, 1.45 - dn * 1.15, -.2)); if (!front) s.normal = -s.normal;
            float wo = nS(float3(c * float2(5, 7), 1)) * .6 + nS(float3(c * 22, 2)) * .4; s.albedo = _ClothCol.rgb * lerp(.75, 1.5, ct.b) * lerp(.7, 1.25, wo) * lerp(1, .55, dn * dn); s.rough = .86; s.thin = .25;
            float3 ec = Energy(.35 + dn * 1.1), V = GetWorldSpaceNormalizeViewDir(i.ws); float pu = Pulse(.35 + dn * 1.1), nv = abs(dot(V, s.normal)); s.emission = ec * (ct.r * (.3 + .85 * pu) * lerp(.75, 1.35, dn) * 1.4 + smoothstep(.55, 1, dn) * .035 + pow(1 - nv, 4) * .1) * _GlowK * (1 + _Boost * .6) + float3(1, .8, .75) * _Flash * .2 + (_Dissolve > 0 ? ec * 2.4 * smoothstep(.035, 0, D) : 0);
        }''')

T='"RenderType"="Transparent" "Queue"="Transparent-20"'
w('Water','Streams and the lake: moving ripples, foam, and a bed that shows through by real depth.',
'''        _Color("Deep colour", Color) = (0.12,0.23,0.21,1) _Lake("Lake", Float) = 0''','float4 _Color; float _Lake;',
'''        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
        @CB
        float wv(float2 p) { float T = _Time.y; return fb(p + float2(0, -T * (_Lake > .5 ? .15 : 1.1))) * .6 + fb(p * 1.9 + float2(T * .23, -T * (_Lake > .5 ? .1 : 1.7))) * .4; }
'''+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            float2 fp = _Lake > .5 ? Flip(i.ws).xz * .12 : float2(i.uv.x * 3.4, i.uv.y * .85); float dist = length(i.ws - _WorldSpaceCameraPos), ed = _Lake > .5 ? 0 : abs(i.uv.x * 2 - 1), e = .07, a0 = wv(fp), ax = wv(fp + float2(e, 0)), ay = wv(fp + float2(0, e)), ws = _Lake > .5 ? .5 : 2.4 * exp(-dist * .045) + .15;
            s.normal = normalize(float3(-(a0 - ax) * ws, 1, (a0 - ay) * ws)); float2 uv = GetNormalizedScreenSpaceUV(i.positionCS); float eye = i.positionCS.w;
            float bed = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - eye; float2 off = s.normal.xz * .035 * saturate(bed) / max(1, eye * .15); float bed2 = LinearEyeDepth(SampleSceneDepth(uv + off), _ZBufferParams) - eye; if (bed2 > 0) { uv += off; bed = bed2; }
            float deep = _Lake > .5 ? 1 : 1 - exp(-max(bed, 0) * 1.9); float3 under = SampleSceneColor(uv) * lerp(1, float3(.55, .8, .74), deep);
            float foam = _Lake > .5 ? 0 : smoothstep(.62, .8, wv(fp * 2.1) * .75 + pow(ed, 5) * .27 + i.a.x * .62 + saturate(1 - bed * 7) * .3); s.albedo = lerp(_Color.rgb * deep, float3(.86, .9, .9), foam * .85); s.rough = lerp(.06, .7, foam); s.metal = .02; s.emission = under * (1 - deep * .82) * (1 - foam); s.alpha = _Lake > .5 ? 1 : 1 - smoothstep(.93, 1, ed);
        }''',passes=('F',),local='#define LUMEN_TRANSPARENT',state='Blend SrcAlpha OneMinusSrcAlpha ZWrite Off',tags=T)
w('Falls','Waterfalls: three sheets of torn, falling water.','','float _Unused;',
'''        @CB
'''+NOBEND+'''        void Paint(Varyings i, bool front, inout Surf s)
        {
            float t = i.color.r, ly = i.color.g, uu = i.uv.x - ly * 7.4, e = abs(uu * 2 - 1), v = i.uv.y * (1 - .25 * t) - _Time.y * (.62 + ly * .2), st = fb(float2(i.uv.x * 13, v * 2.2)), st2 = fb(float2(i.uv.x * 30 + 4, v * 3.7));
            float a = smoothstep(.3, .72, st * .62 + st2 * .42 + t * .1 - ly * .1); a = lerp(a, 1, .25 * (1 - ly)); a *= 1 - smoothstep(.72 + .2 * st, 1, e); a *= smoothstep(1.02, .9, t + st * .06);
            s.albedo = lerp(float3(.26, .42, .42), float3(.93, .97, .98), saturate(a * .8 + st2 * .35)); s.alpha = a * .88; s.rough = .35; s.thin = .5; s.normal = normalize(float3(-(st - .5) * 1.6, .45, -1));
        }''',passes=('F',),local='#define LUMEN_TRANSPARENT',state='Blend SrcAlpha OneMinusSrcAlpha ZWrite Off',tags=T.replace('-20','-10'))
