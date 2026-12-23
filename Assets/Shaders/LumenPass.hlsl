// The four passes of a lit Lumen shader. The shader defines Bend (moves a vertex in its own space) and Paint (fills the surface) before including this.
float3 _LightDirection;

Varyings vert(Attributes v)
{
    Varyings o = (Varyings)0; float4x4 m = GetObjectToWorldMatrix(); o.color = v.color;
    #if defined(_INSTANCED)
    Inst q = _Inst[v.id + _InstBase]; m = q.m; o.color *= q.c;
    #endif
    o.origin = m._m03_m13_m23; float3 p = v.positionOS.xyz, n = v.normalOS; Bend(p, n, o.origin, v, m);
    o.ws = mul(m, float4(p, 1)).xyz;
    #if defined(_INSTANCED)
    float3 sq = float3(dot(m._m00_m10_m20, m._m00_m10_m20), dot(m._m01_m11_m21, m._m01_m11_m21), dot(m._m02_m12_m22, m._m02_m12_m22)); o.n = normalize(mul((float3x3)m, n / max(sq, 1e-8)));
    #else
    o.n = TransformObjectToWorldNormal(n);
    #endif
    o.uv = v.uv; o.a = v.a; o.b = v.b; o.bp = v.bindPos; o.bn = v.bindNormal; o.t = float4(normalize(mul((float3x3)m, v.tangentOS.xyz + 1e-6)), v.tangentOS.w);
    #if defined(PASS_SHADOW)
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, _LightDirection)));
    #else
    o.positionCS = TransformWorldToHClip(o.ws);
    #endif
    return o;
}
Surf Start(Varyings i) { Surf s; s.albedo = i.color.rgb; s.normal = normalize(i.n); s.emission = 0; s.metal = 0; s.rough = 1; s.ao = 1; s.alpha = 1; s.thin = 0; s.spec = 1; return s; }

#if defined(PASS_FORWARD)
half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
{
    Surf s = Start(i); Paint(i, front, s); s.rough = clamp(s.rough, .05, 1);
    #if defined(LUMEN_TRANSPARENT)
    return half4(Fog(Shade(s, i.ws, i.positionCS, true), i.ws, 1), s.alpha);
    #else
    return half4(Fog(Shade(s, i.ws, i.positionCS, false), i.ws, 1), 1);
    #endif
}
#elif defined(PASS_NORMALS)
half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target { Surf s = Start(i); Paint(i, front, s); return half4(PackNormalWSToTexture(s.normal), 0); }
#else
half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target { Surf s = Start(i); Paint(i, front, s); return i.positionCS.z; }
#endif
