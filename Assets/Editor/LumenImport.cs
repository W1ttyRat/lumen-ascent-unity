// Turns the export of the browser game (the Import folder) into Unity assets and builds the scene. Menu: Lumen > Import, or -executeMethod LumenImport.Run.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEngine.UIElements;

public class LumenTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Resources/Icons/")) { var i = (TextureImporter)assetImporter; i.alphaIsTransparency = true; i.mipmapEnabled = true; i.wrapMode = TextureWrapMode.Clamp; i.npotScale = TextureImporterNPOTScale.None; i.textureCompression = TextureImporterCompression.Uncompressed; return; }
        if (!assetPath.StartsWith(LumenImport.Out + "/Textures/")) return; var t = (TextureImporter)assetImporter; bool data = assetPath.Contains(".linear");
        t.sRGBTexture = !data; t.wrapMode = assetPath.Contains(".repeat") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 2048; t.npotScale = TextureImporterNPOTScale.None;
        t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true, maxTextureSize = 2048, format = assetPath.Contains("skynoise") ? TextureImporterFormat.RGBA32 : TextureImporterFormat.BC7 });
        if (assetPath.Contains("_near_map") || assetPath.Contains("part")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .34f; }
    }
}

public class LumenSounds : AssetPostprocessor
{
    void OnPreprocessAudio() { var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool big = assetPath.Contains("music_") || assetPath.Contains("bed_"); s.loadType = big ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = big ? .8f : .7f; a.defaultSampleSettings = s; }
}

public static class LumenImport
{
    public const string Out = "Assets/World"; const string In = "Import/";
    [Serializable] class Attr { public string name; public int size, offset; }
    [Serializable] class Group { public int start, count; }
    [Serializable] class MeshJ { public string name; public int vertices, indices, indexOffset; public Attr[] attrs; public Group[] groups; }
    [Serializable] class Val { public string name; public float[] v; }
    [Serializable] class Tex { public string name, id; }
    [Serializable] class MatJ { public string name, key, wind, leaf; public Val[] values; public Tex[] textures; public float cut, rough, metal; public float[] color, emissive; public bool transparent, additive; }
    [Serializable] class NodeJ { public string name; public int mesh, instances, instanceOffset; public int[] materials; public float[] matrix, reach; public bool cast; }
    [Serializable] class BoneJ { public string name; public int parent; }
    [Serializable] class MuzzleJ { public string bone; public float[] pos; }
    [Serializable] class RigJ { public BoneJ[] bones; public float[] bind; public float height, radius; public MuzzleJ muzzle; }
    [Serializable] class BundleJ { public MeshJ[] meshes; public MatJ[] materials; public NodeJ[] nodes; public RigData.Clip[] clips; public RigJ rig; }
    [Serializable] class ColJ { public string type, surface; public float[] center, half; public float yaw, radius, halfH; }
    [Serializable] class ClimbJ { public float[] center, normal; public float width, height; }
    [Serializable] class SpotJ { public float[] pos, center; public float yaw, radius, patrol; public int tier, level; public string type; }
    [Serializable] class BossJ { public string type; public float[] pos; public int level; public SpotJ trigger, arena; }
    [Serializable] class BoundsJ { public float minX, maxX, minZ, maxZ; }
    [Serializable] class LightJ { public float[] pos, color; }
    [Serializable] class LevelJ { public string name, subtitle; public ColJ[] colliders; public ClimbJ[] climbs; public SpotJ spawn, merchant; public BoundsJ bounds; public float killY; public SpotJ[] spawns, checkpoints, chests, potions, path; public BossJ boss; public LightJ[] lights; public Flat[] flatLoot; }
    [Serializable] class Flat { public float[] v; }
    [Serializable] class RockJ { public float[] pos; public float yaw; }
    [Serializable] class PropsJ { public float[] hermit, hermitHere; public Flat[] flatMarks; public RockJ[] rocks; }

    static byte[] bin; static BundleJ B; static string set; static Mesh[] meshes; static Material[] mats;
    static Vector3 V(float[] a) => new(a[0], a[1], a[2]);
    static float[] F(int off, int n) { var a = new float[n]; Buffer.BlockCopy(bin, off, a, 0, n * 4); return a; }
    static T Asset<T>(T o, string path) where T : UnityEngine.Object { path = $"{Out}/{path}"; Directory.CreateDirectory(Path.GetDirectoryName(path)); var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old) { EditorUtility.CopySerialized(o, old); return old; } AssetDatabase.CreateAsset(o, path); return o; }
    // nested number lists are the one thing Unity's JSON reader cannot take
    static string Fix(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"""(loot|marks)"":\[(\[.*?\])\]", m => $"\"flat{char.ToUpper(m.Groups[1].Value[0])}{m.Groups[1].Value[1..]}\":[" + System.Text.RegularExpressions.Regex.Replace(m.Groups[2].Value, @"\[(.*?)\]", "{\"v\":[$1]}") + "]");

    /** Only the scene, lights and look, from what Run already imported. */
    [MenuItem("Lumen/Rebuild scene")] public static void Rebuild() { Pipeline(); Scene(AssetDatabase.LoadAssetAtPath<LevelData>(Out + "/Level1.asset")); AssetDatabase.SaveAssets(); Debug.Log("LUMEN REBUILD DONE"); }
    [MenuItem("Lumen/Import")] public static void Run()
    {
        Effects(); var data = Level(); var props = Load("props"); Library(props);
        foreach (var r in new[] { "hero", "foe-goblin", "foe-archer", "foe-brute", "foe-mossking", "foe-mimic" }) Rig(r);
        Pipeline(); Scene(data); AssetDatabase.SaveAssets(); Debug.Log("LUMEN IMPORT DONE");
    }

    /** Effects, sounds and the interface's panel: the parts that do not touch the scene. */
    [MenuItem("Lumen/Import effects and sounds")] public static void Effects()
    {
        Directory.CreateDirectory(Out + "/Textures"); foreach (var f in Directory.GetFiles(In + "tex", "*.png")) { var to = $"{Out}/Textures/{Path.GetFileName(f)}"; if (!File.Exists(to) || new FileInfo(to).Length != new FileInfo(f).Length) File.Copy(f, to, true); }
        const string au = "Assets/Resources/Audio"; Directory.CreateDirectory(au); foreach (var f in Directory.GetFiles(In + "audio", "*.wav")) { var to = $"{au}/{Path.GetFileName(f)}"; if (!File.Exists(to) || new FileInfo(to).Length != new FileInfo(f).Length) File.Copy(f, to, true); }
        AssetDatabase.Refresh(); var b = Load("fx"); foreach (var m in mats) m.shader = Shader.Find("Lumen/Simple"); var lib = ScriptableObject.CreateInstance<PropLibrary>(); lib.props = b.nodes.Select(n => new PropLibrary.Prop { name = n.name, mesh = meshes[n.mesh], material = mats[n.materials[0]] }).ToArray(); lib.textures = new[] { "fx_atlas", "fx_glyphs" }.Select(t => AssetDatabase.LoadAssetAtPath<Texture2D>(Directory.GetFiles(Out + "/Textures", t + ".*.png")[0].Replace('\\', '/'))).ToArray(); Asset(lib, "Resources/Fx.asset");
        const string ui = "Assets/Resources/Ui/"; if (!File.Exists(ui + "Theme.tss")) { File.WriteAllText(ui + "Theme.tss", "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(ui + "Theme.tss"); }
        var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(ui + "Panel.asset"); if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, ui + "Panel.asset"); } p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ui + "Theme.tss"); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1600, 900); p.screenMatchMode = PanelScreenMatchMode.Expand; EditorUtility.SetDirty(p); AssetDatabase.SaveAssets(); Debug.Log("LUMEN EFFECTS DONE");
    }

    static BundleJ Load(string name)
    {
        set = name; bin = File.ReadAllBytes(In + name + ".bin"); B = JsonUtility.FromJson<BundleJ>(File.ReadAllText(In + name + ".json")); meshes = B.meshes.Select((m, i) => MeshOf(m, i)).ToArray(); mats = B.materials.Select((m, i) => MaterialOf(m, i)).ToArray(); return B;
    }
    static Mesh MeshOf(MeshJ j, int id)
    {
        var m = new Mesh { name = $"{j.name}_{id}", indexFormat = j.vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; int n = j.vertices; bool skin = j.attrs.Any(a => a.name == "skinIndex"); Vector3[] pos = null, nor = null; float[] si = null, sw = null;
        Vector3[] V3(float[] f) { var o = new Vector3[n]; for (int i = 0; i < n; i++) o[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return o; }
        Vector4[] V4(float[] f, int s) { var o = new Vector4[n]; for (int i = 0; i < n; i++) for (int k = 0; k < s; k++) o[i][k] = f[i * s + k]; return o; }
        foreach (var a in j.attrs)
        {
            var f = F(a.offset, n * a.size); if (a.name == "position") pos = V3(f); else if (a.name == "normal") nor = V3(f); else if (a.name == "skinIndex") si = f; else if (a.name == "skinWeight") sw = f;
        }
        if (j.name == "mist") // points become small quads
        {
            var sd = F(j.attrs.First(a => a.name == "sd").offset, n * 2); var p = new List<Vector3>(); var uv = new List<Vector2>(); var u1 = new List<Vector4>(); var ix = new List<int>();
            for (int i = 0; i < n; i++) { int o = p.Count; for (int k = 0; k < 4; k++) { p.Add(pos[i]); uv.Add(new Vector2(k & 1, k >> 1)); u1.Add(new Vector4(sd[i * 2], sd[i * 2 + 1], 0, 0)); } ix.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); }
            m.SetVertices(p); m.SetUVs(0, uv); m.SetUVs(1, u1); m.SetTriangles(ix, 0); m.RecalculateBounds(); m.bounds = new Bounds(m.bounds.center, m.bounds.size + Vector3.one * 12); return Asset(m, $"Meshes/{set}/{m.name}.asset");
        }
        m.SetVertices(pos); m.SetNormals(nor); var colors = Enumerable.Repeat(Color.white, n).ToArray();
        foreach (var a in j.attrs)
        {
            var f = F(a.offset, n * a.size);
            switch (a.name)
            {
                case "color": for (int i = 0; i < n; i++) colors[i] = new Color(f[i * a.size], f[i * a.size + 1], f[i * a.size + 2], 1); break;
                case "uv": m.SetUVs(0, V4(f, a.size).Select(v => (Vector2)v).ToArray()); break;
                case "aM": case "aMat": case "aFoam": case "aMask": case "aFx": m.SetUVs(1, V4(f, a.size)); break;
                case "aN": m.SetUVs(2, V4(f, a.size)); break;
            }
        }
        m.SetColors(colors);
        if (skin)
        {
            m.SetUVs(3, pos); m.SetUVs(4, nor); m.SetTangents(nor.Select(v => { var t = Vector3.Cross(Mathf.Abs(v.y) < .99f ? Vector3.up : Vector3.right, v).normalized; return new Vector4(t.x, t.y, t.z, 1); }).ToArray());
            m.boneWeights = Enumerable.Range(0, n).Select(i => { int o = i * 4; return new BoneWeight { boneIndex0 = (int)si[o], boneIndex1 = (int)si[o + 1], boneIndex2 = (int)si[o + 2], boneIndex3 = (int)si[o + 3], weight0 = sw[o], weight1 = sw[o + 1], weight2 = sw[o + 2], weight3 = sw[o + 3] }; }).ToArray(); m.bindposes = Binds();
        }
        var idx = new int[j.indices]; Buffer.BlockCopy(bin, j.indexOffset, idx, 0, idx.Length * 4); m.subMeshCount = j.groups.Length; for (int g = 0; g < j.groups.Length; g++) m.SetTriangles(idx, j.groups[g].start, j.groups[g].count, g, false);
        m.RecalculateBounds(); return Asset(m, $"Meshes/{set}/{m.name}.asset");
    }
    static Matrix4x4 M(float[] f, int o) { var m = new Matrix4x4(); for (int k = 0; k < 16; k++) m[k] = f[o + k]; return m; }
    static Matrix4x4[] Binds() => B.rig.bones.Select((_, i) => M(B.rig.bind, i * 16)).ToArray();

    static Material MaterialOf(MatJ j, int id)
    {
        string key = j.key ?? "", name = j.name ?? "", sh = "Simple", kw = null; bool l1p = key.StartsWith("l1p");
        if (key.StartsWith("lumen-tx")) { sh = "World"; kw = name.StartsWith("terrain") ? "_TERRAIN" : key.Contains("TX_L1") ? "_TOP" : null; }
        else if (key == "l1stone") sh = "Stone"; else if (key.StartsWith("l1water")) sh = "Water"; else if (key == "l1fall") sh = "Falls"; else if (l1p || name == "tex:bark") sh = "Foliage";
        else if (key.StartsWith("forestfoe") || key == "ember-solid") { sh = "Foe"; kw = key == "forestfoeR" ? "_ROCK" : key == "ember-solid" ? "_CRACKED" : null; } else if (key == "lumen-armor") sh = "Armor"; else if (key == "lumen-cape") sh = "Cape"; else if (key == "custom") sh = "Glow";
        var m = new Material(Shader.Find("Lumen/" + sh)) { name = $"{name.Replace(':', '_')}_{id}" }; if (kw != null) m.EnableKeyword(kw);
        float[] Get(string n) => j.values.FirstOrDefault(v => v.name == n)?.v; Color C(float[] v) => new Color(v[0], v[1], v[2], 1).gamma; Vector4 V4(string n) { var v = Get(n); return new Vector4(v[0], v[1], v[2], v[3]); }
        Texture2D T(string n) { var t = j.textures.FirstOrDefault(x => x.name == n); if (t == null) return null; return AssetDatabase.LoadAssetAtPath<Texture2D>(Directory.GetFiles(Out + "/Textures", t.id + ".*.png")[0].Replace('\\', '/')); }
        void Tx(string p, string n) { var t = T(n); if (t) m.SetTexture(p, t); }
        if (m.HasProperty("_Color")) m.SetColor("_Color", C(j.color)); if (m.HasProperty("_Emission")) m.SetColor("_Emission", C(j.emissive));
        switch (sh)
        {
            case "World": foreach (var n in new[] { "txA0", "txA1", "txA2", "txN0", "txN1", "txN2" }) Tx(n, n); m.SetVector("_TxScale", V4("txScale")); m.SetVector("_TxK", V4("txK")); m.SetVector("_TxK2", V4("txK2")); break;
            case "Water": m.SetFloat("_Lake", key.EndsWith("true") ? 1 : 0); break;
            case "Simple": m.SetFloat("_Rough", j.rough); m.SetFloat("_Metal", j.metal); if (name.EndsWith("_glow") || name.EndsWith("lamp") || name == "petal") m.SetFloat("_Glow", j.color[0]); break;
            case "Glow": bool shaft = name == "part87", mist = name == "mist"; m.SetFloat("_Kind", mist ? 0 : shaft ? 1 : 2); m.EnableKeyword(mist ? "_KIND_MIST" : shaft ? "_KIND_SHAFT" : "_KIND_FLAME"); m.SetFloat("_Src", (float)(mist ? BlendMode.SrcAlpha : BlendMode.One)); m.SetFloat("_Dst", (float)(mist ? BlendMode.OneMinusSrcAlpha : BlendMode.One)); break;
            case "Foliage":
                Tx("_MainTex", "map"); if (name == "tex:bark") { m.EnableKeyword("_BARK"); Tx("_BumpMap", "normalMap"); Tx("_RoughMap", "roughnessMap"); }
                m.SetFloat("_Rough", j.rough); m.SetFloat("_Cutoff", j.cut); m.SetFloat("_Thin", float.Parse(j.leaf ?? "0", System.Globalization.CultureInfo.InvariantCulture)); m.SetFloat("_Near", j.cut > 0 && id is 9 or 11 or 12 ? 2.6f : 0); string w = j.wind ?? "";
                if (l1p) { float gx = w.Contains("gust*.75") ? .75f : w.Contains("gust*.3;") ? .3f : w.Contains("gust*.08") ? .08f : 0, gz = gx == .08f ? .05f : gx > 0 ? .4f : 0; m.SetVector("_Sway", new Vector4(w.Contains("hh=max") ? 1 : 0, w.Contains(".045*gust") ? 1 : 0, gx, gz)); m.SetVector("_Hang", new Vector4(w.Contains("uTime*1.9+ip.y") ? 1 : 0, w.Contains("s*s*.12") ? 1 : 0, 0, 0)); var f = System.Text.RegularExpressions.Regex.Match(w, @"smoothstep\([\d.]+, ([\d.]+), dcam"); if (f.Success) m.SetFloat("_Fade", float.Parse(f.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) * 1.25f); }
                break;
            case "Foe": Tx("_MainTex", "uMap"); Tx("_BumpMap", kw == "_CRACKED" ? "uNrm" : "uNor"); if (kw == "_CRACKED") { Tx("_Crack", "uCrk"); m.SetVector("_Tile", new Vector4(Get("uScl")[0], 0, 0, 13)); m.SetColor("_Edge", C(Get("uHot"))); } else { m.SetVector("_Tile", V4("uTile")); m.SetColor("_Edge", C(Get("uEdge"))); m.SetFloat("_Rim", Get("uRim")[0]); } break;
            case "Armor": foreach (var n in new[] { "tA1", "tA2", "tDet", "tChain" }) Tx(n, n); break;
            case "Cape": Tx("_MainTex", "alphaMap"); break;
        }
        if (sh is "Armor" or "Cape") foreach (var (p, n) in new[] { ("_A", "uA"), ("_B", "uB"), ("_MetalCol", "uMetal"), ("_TrimCol", "uTrim"), ("_ClothCol", "uCloth") }) m.SetColor(p, C(Get(n)));
        return Asset(m, $"Materials/{set}/{m.name}.mat");
    }

    static LevelData Level()
    {
        var j = JsonUtility.FromJson<LevelJ>(Fix(File.ReadAllText(In + "level-data.json"))); var p = JsonUtility.FromJson<PropsJ>(Fix(File.ReadAllText(In + "props-data.json"))); var d = ScriptableObject.CreateInstance<LevelData>(); bin = File.ReadAllBytes(In + "heights.bin"); d.heights = F(0, bin.Length / 4);
        LevelData.Spot S(SpotJ s) => new() { pos = V(s.pos), yaw = s.yaw * Mathf.Rad2Deg, radius = s.radius, tier = s.tier };
        d.title = j.name; d.subtitle = j.subtitle; d.solids = j.colliders.Select(c => new LevelData.Solid { box = c.type == "box", center = V(c.center), half = c.type == "box" ? new Vector3(Mathf.Abs(c.half[0]), c.half[1], c.half[2]) : new Vector3(c.radius, c.halfH, c.radius), radius = c.radius, yaw = c.yaw, surface = c.surface }).ToArray();
        d.climbs = j.climbs.Select(c => new LevelData.Climb { center = V(c.center), normal = V(c.normal), width = c.width, height = c.height }).ToArray(); d.spawns = j.spawns.Select(s => new LevelData.Spawn { type = s.type, pos = V(s.pos), level = s.level, patrol = s.patrol }).ToArray();
        d.start = S(j.spawn); d.merchant = S(j.merchant); d.chests = j.chests.Select(S).ToArray(); d.checkpoints = j.checkpoints.Select(S).ToArray(); d.potions = j.potions.Select(s => V(s.pos)).ToArray(); d.path = j.path.Select(s => V(s.pos)).ToArray(); d.loot = j.flatLoot.Select(f => new Vector3(-f.v[0], f.v[1], f.v[2])).ToArray();
        d.bounds = new Vector4(j.bounds.minX, j.bounds.maxX, j.bounds.minZ, j.bounds.maxZ); d.killY = j.killY; d.bossType = j.boss.type; d.bossPos = V(j.boss.pos); d.bossLevel = j.boss.level; d.bossTrigger = V(j.boss.trigger.center); d.triggerRadius = j.boss.trigger.radius; d.arena = V(j.boss.arena.center); d.arenaRadius = j.boss.arena.radius;
        d.hermit = V(p.hermit); d.hermitNear = V(p.hermitHere); d.petals = p.flatMarks.Select(f => V(f.v)).ToArray(); d.rocks = p.rocks.Select(r => V(r.pos)).ToArray(); d.rockYaws = p.rocks.Select(r => r.yaw * Mathf.Rad2Deg).ToArray(); return Asset(d, "Level1.asset");
    }

    static void Library(BundleJ b)
    {
        var lib = ScriptableObject.CreateInstance<PropLibrary>(); lib.props = b.nodes.Select(n => new PropLibrary.Prop { name = n.name, mesh = meshes[n.mesh], material = mats[n.materials[0]] }).ToArray(); Asset(lib, "Resources/Props.asset");
    }
    static void Rig(string name)
    {
        Load(name); var r = ScriptableObject.CreateInstance<RigData>(); r.bones = B.rig.bones.Select(b => b.name).ToArray(); r.parents = B.rig.bones.Select(b => b.parent).ToArray(); r.clips = B.clips; int from = B.clips.Min(c => c.offset), to = B.clips.Max(c => c.offset + c.frames * r.bones.Length * 32); r.data = F(from, (to - from) / 4); foreach (var c in r.clips) c.offset = (c.offset - from) / 4;
        // clip data is stored in one run only when no mesh was added in between, which the exporter guarantees
        r.height = B.rig.height; r.radius = B.rig.radius; r.muzzleBone = B.rig.muzzle.bone; r.muzzle = V(B.rig.muzzle.pos); r.parts = B.nodes.Select(n => new RigData.Part { name = n.name, mesh = meshes[n.mesh], material = mats[n.materials[0]], reach = n.reach is { Length: 2 } ? new Vector2(n.reach[0], n.reach[1]) : default }).ToArray(); Asset(r, $"Resources/{name}.asset");
    }

    static void Pipeline()
    {
        const string dir = "Assets/Settings"; Directory.CreateDirectory(dir); var rend = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(dir + "/Renderer.asset");
        if (!rend)
        {
            rend = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rend, dir + "/Renderer.asset"); rend.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); rend.renderingMode = RenderingMode.ForwardPlus;
            var ao = (ScriptableRendererFeature)ScriptableObject.CreateInstance(typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion")); ao.name = "Ambient occlusion"; var rays = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); rays.name = "Sun rays"; var rm = new Material(Shader.Find("Lumen/Rays")); AssetDatabase.CreateAsset(rm, dir + "/Rays.mat"); rays.passMaterial = rm; rays.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing; rays.fetchColorBuffer = true; rays.requirements = ScriptableRenderPassInput.Depth;
            foreach (var f in new[] { ao, rays }) { AssetDatabase.AddObjectToAsset(f, rend); rend.rendererFeatures.Add(f); }
            var so = new SerializedObject(ao); var s = so.FindProperty("m_Settings"); s.FindPropertyRelative("Radius").floatValue = .45f; s.FindPropertyRelative("Intensity").floatValue = 1.6f; s.FindPropertyRelative("DirectLightingStrength").floatValue = .15f; s.FindPropertyRelative("Falloff").floatValue = 90; s.FindPropertyRelative("Downsample").boolValue = true; so.ApplyModifiedProperties(); EditorUtility.SetDirty(rend);
        }
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(dir + "/URP.asset"); if (!urp) { urp = UniversalRenderPipelineAsset.Create(rend); AssetDatabase.CreateAsset(urp, dir + "/URP.asset"); }
        var u = new SerializedObject(urp); void I(string n, int v) => u.FindProperty(n).intValue = v; void B1(string n, bool v) => u.FindProperty(n).boolValue = v; void Fl(string n, float v) => u.FindProperty(n).floatValue = v;
        B1("m_RequireDepthTexture", true); B1("m_RequireOpaqueTexture", true); I("m_OpaqueDownsampling", 0); I("m_MSAA", 1); I("m_MainLightShadowmapResolution", 4096); Fl("m_ShadowDistance", 110); I("m_ShadowCascadeCount", 4); u.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.07f, .2f, .48f); Fl("m_ShadowDepthBias", .6f); Fl("m_ShadowNormalBias", .7f); B1("m_SoftShadowsSupported", true); I("m_SoftShadowQuality", 2); I("m_ColorGradingMode", 1); B1("m_AllowPostProcessAlphaOutput", true); u.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.defaultRenderPipeline = urp; int q = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; } QualitySettings.SetQualityLevel(q, false); PlayerSettings.colorSpace = ColorSpace.Linear;
    }

    static readonly HashSet<string> Grass = new() { "part13", "part14" };
    static void Scene(LevelData level)
    {
        Load("level"); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var world = new GameObject("World"); var field = new GameObject("Trees, grass and stones"); field.transform.SetParent(world.transform); var kinds = new List<InstanceField.Kind>(); InstanceField.Kind last = null; int num = 0;
        foreach (var n in B.nodes)
        {
            var mm = n.materials.Select(i => mats[i]).ToArray();
            if (n.instances == 0)
            {
                var g = new GameObject(n.name); g.transform.SetParent(world.transform); var x = M(n.matrix, 0); g.transform.SetPositionAndRotation(x.GetPosition(), x.rotation); g.transform.localScale = x.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = meshes[n.mesh]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = meshes[n.mesh].subMeshCount > mm.Length ? Enumerable.Repeat(mm[0], meshes[n.mesh].subMeshCount).ToArray() : mm; r.shadowCastingMode = n.cast ? ShadowCastingMode.On : ShadowCastingMode.Off; g.isStatic = !mm[0].shader.name.EndsWith("Glow"); continue;
            }
            if (n.name.EndsWith("_mid")) { last.mid = meshes[n.mesh]; continue; }
            foreach (var m in mm) { m.EnableKeyword("_INSTANCED"); EditorUtility.SetDirty(m); }
            var data = ScriptableObject.CreateInstance<InstanceData>(); data.values = F(n.instanceOffset, n.instances * 20); float fade = mm[0].HasProperty("_Fade") ? mm[0].GetFloat("_Fade") : 0; if (Grass.Contains(n.name)) data.values = Thicken(data.values, level, 3);
            last = new InstanceField.Kind { name = n.name, near = meshes[n.mesh], materials = mm, data = Asset(data, $"Instances/{n.name}_{num++}.asset"), cast = n.cast, range = fade, chunk = n.name.StartsWith("tree") ? 16 : Grass.Contains(n.name) ? 20 : 34 }; kinds.Add(last);
        }
        field.AddComponent<InstanceField>().kinds = kinds.ToArray();
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.color = Hex(16765856); sun.intensity = 4.2f / Mathf.PI; sun.transform.forward = -new Vector3(-.7596203f, .4697652f, -.4497752f);
        var st = new GameObject("Stage").AddComponent<Stage>(); st.sun = sun; Color L(int h) => Hex(h).linear; st.fog = L(13222064); st.sunGlow = L(16767392); st.skyTop = L(4156840); st.skyHorizon = L(15975822); st.skyBottom = L(9075298); st.cloud = L(16769732); st.ridge = L(13222064) * .32f; st.hemiSky = L(11849198); st.hemiGround = L(6974020); st.heightFog = new Vector4(4, .0035f, .09f, .42f); st.env = 1; st.fogDensity = .0021f; st.hemi = 1.85f; st.rays = .8f;
        var sky = new Material(Shader.Find("Lumen/Sky")); sky.SetTexture("tNoise", AssetDatabase.LoadAssetAtPath<Texture2D>(Out + "/Textures/skynoise.linear.repeat.png")); st.sky = Asset(sky, "Materials/Sky.mat"); var bake = new Material(Shader.Find("Lumen/SkyBake")); bake.CopyPropertiesFromMaterial(sky); st.bake = Asset(bake, "Materials/SkyBake.mat");
        st.braziers = JsonUtility.FromJson<LevelJ>(Fix(File.ReadAllText(In + "level-data.json"))).lights.Select(l => { var g = new GameObject("Brazier light").AddComponent<Light>(); g.transform.SetParent(world.transform); g.transform.position = V(l.pos); g.type = LightType.Point; g.color = new Color(l.color[0], l.color[1], l.color[2]).gamma; g.intensity = 4.5f; g.range = 14; return g; }).ToArray();
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = .08f; cam.farClipPlane = 1200; cam.transform.position = new Vector3(0, 7, -106); cam.transform.rotation = Quaternion.Euler(8, 0, 0); cam.gameObject.AddComponent<AudioListener>(); var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.High; cd.dithering = true;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, Out + "/Look.asset"); T Fx<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
        Fx<Tonemapping>().mode.value = TonemappingMode.ACES; var bl = Fx<Bloom>(); bl.intensity.value = .45f; bl.threshold.value = 1; bl.scatter.value = .65f; var ca = Fx<ColorAdjustments>(); ca.postExposure.value = .8f; ca.saturation.value = 10; ca.contrast.value = 0; ca.colorFilter.value = new Color(.97f, 1, .97f); var vg = Fx<Vignette>(); vg.intensity.value = .22f; vg.smoothness.value = .5f; var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;
        var game = new GameObject("Game"); var type = Type.GetType("Game, Assembly-CSharp"); if (type != null) { var g = game.AddComponent(type); var so = new SerializedObject(g); so.FindProperty("levelData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelData>(Out + "/Level1.asset"); so.FindProperty("levelData").serializedObject.ApplyModifiedPropertiesWithoutUndo(); so.FindProperty("stage").objectReferenceValue = st; so.ApplyModifiedPropertiesWithoutUndo(); }
        Directory.CreateDirectory("Assets/Scenes"); EditorSceneManager.SaveScene(scene, "Assets/Scenes/VerdantHollow.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/VerdantHollow.unity", true) };
    }
    static Color Hex(int h) => new(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1);

    /** The browser could only afford a thin lawn: add copies of every tuft around it, on the ground. */
    static float[] Thicken(float[] v, LevelData level, int extra)
    {
        var o = new List<float>(v); var r = new System.Random(5); float R() => (float)r.NextDouble() * 2 - 1;
        for (int i = 0; i < v.Length; i += 20) for (int k = 0; k < extra; k++)
        {
            var m = M(v, i); Vector3 p = m.GetPosition(); float x = p.x + R() * .75f, z = p.z + R() * .75f, y = level.HeightAt(x, z), dy = p.y - level.HeightAt(p.x, p.z); float sx = Mathf.Abs(level.HeightAt(x + .4f, z) - y), sz = Mathf.Abs(level.HeightAt(x, z + .4f) - y); if (sx + sz > .5f) continue;
            m = Matrix4x4.Translate(new Vector3(x, y + dy, z)) * Matrix4x4.Rotate(Quaternion.Euler(0, R() * 180, 0)) * Matrix4x4.Translate(-p) * m; float s = .8f + .2f * R(); m *= Matrix4x4.Scale(Vector3.one * s); for (int c = 0; c < 16; c++) o.Add(m[c]); float t = 1 + .1f * R(); o.Add(v[i + 16] * t); o.Add(v[i + 17] * t); o.Add(v[i + 18] * t); o.Add(1);
        }
        return o.ToArray();
    }
}
