// Light and air of the world: hands sun, sky and fog values to the shaders, builds the blurred sky used as ambient light, and flickers the braziers.
using UnityEngine; using UnityEngine.Rendering;

[ExecuteAlways] public class Stage : MonoBehaviour
{
    public Texture2D lavaMap, heatNoise, ice; public float stars, aurora; public float[] glow; public string ambient = "fireflies"; public Light sun; public Light[] braziers; public Material sky, bake; public Color fog = Color.gray, sunGlow = Color.white, skyTop, skyHorizon, skyBottom, cloud, ridge, hemiSky, hemiGround; // all linear
    public float fogDensity = .0014f, hemi = 1.25f, env = .6f, clouds = .5f, haze = 11, ridges = 1, sunSize = 1, scatter = .55f, rays = .5f; public Vector4 heightFog;
    RenderTexture cube, blurred;
    void OnEnable() { Apply(); }
    void OnDisable() { if (cube) DestroyImmediate(cube); if (blurred) DestroyImmediate(blurred); }

    public void Apply()
    {
        if (!sky || !bake || !sun) return; Vector3 dir = -sun.transform.forward; Shader.SetGlobalVector("_FogCol", V(fog, fogDensity)); Shader.SetGlobalVector("_FogSun", new Vector4(dir.x, dir.y, dir.z, scatter)); Shader.SetGlobalVector("_FogSunCol", V(sunGlow, 7)); Shader.SetGlobalVector("_FogH", heightFog);
        Ambient();
        Shader.SetGlobalVector("_SkyTop", skyTop); Shader.SetGlobalVector("_SkyHorizon", skyHorizon); Shader.SetGlobalVector("_SkyBottom", skyBottom); Shader.SetGlobalVector("_SkySun", sunGlow); Shader.SetGlobalVector("_SkySunDir", dir); Shader.SetGlobalVector("_SkyCloud", cloud); Shader.SetGlobalVector("_SkyRidge", ridge); Shader.SetGlobalVector("_SkyP", new Vector4(clouds, haze, ridges, sunSize));
        Shader.SetGlobalVector("_SkyN", new Vector4(stars, aurora)); if (heatNoise) { Shader.SetGlobalTexture("_HeatNoise", heatNoise); Shader.SetGlobalTexture("_LavaMap", lavaMap); } if (ice) Shader.SetGlobalTexture("_Ice", ice);
        RenderSettings.skybox = sky; RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false;
        if (!cube) { cube = Cube(256); blurred = Cube(128); } var cmd = new CommandBuffer(); var b = new MaterialPropertyBlock();
        for (int f = 0; f < 6; f++) { b.SetFloat("_Face", f); cmd.SetRenderTarget(cube, 0, (CubemapFace)f); cmd.DrawProcedural(Matrix4x4.identity, bake, 0, MeshTopology.Triangles, 3, 1, b); }
        cmd.GenerateMips(cube); cmd.SetGlobalTexture("_SkyCube", cube);
        for (int m = 0; m < 7; m++) { float p = m / 6f, rough = p * (1.7f - .7f * p); for (int f = 0; f < 6; f++) { b.SetFloat("_Face", f); b.SetFloat("_RoughMip", (1.7f - Mathf.Sqrt(2.89f - 2.8f * p)) / 1.4f); cmd.SetRenderTarget(blurred, m, (CubemapFace)f); cmd.DrawProcedural(Matrix4x4.identity, bake, 1, MeshTopology.Triangles, 3, 1, b); } }
        cmd.SetGlobalTexture("_LumenEnv", blurred); Graphics.ExecuteCommandBuffer(cmd); cmd.Dispose();
    }
    /** The light that comes from everywhere. */
    public void Ambient() { Shader.SetGlobalVector("_HemiSky", V(hemiSky * (hemi / Mathf.PI), 1)); Shader.SetGlobalVector("_HemiGround", V(hemiGround * (hemi / Mathf.PI), 1)); Shader.SetGlobalFloat("_EnvLift", env); }
    static Vector4 V(Color c, float w) => new(c.r, c.g, c.b, w);
    static RenderTexture Cube(int size) { var t = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBHalf) { dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; t.Create(); return t; }

    void LateUpdate()
    {
        var cam = Camera.main; if (!cam || !sun) return; Vector3 d = -sun.transform.forward, p = cam.WorldToViewportPoint(cam.transform.position + d * 500); float facing = Mathf.Clamp01((Vector3.Dot(cam.transform.forward, d) - .1f) * 1.6f);
        Shader.SetGlobalVector("_RaySun", new Vector4(p.x, p.y, p.z > 0 ? facing * rays : 0, 0)); Shader.SetGlobalVector("_RayCol", sunGlow);
        if (Application.isPlaying) for (int i = 0; i < braziers.Length; i++) { float t = Time.time; braziers[i].intensity = (glow is { Length: > 0 } ? glow[i] : 4.5f) * (.85f + .1f * Mathf.Sin(t * 11 + i * 3) + .08f * Mathf.Sin(t * 23.7f + i)); }
    }
}
