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
        if (assetPath.Contains("_near_map") || assetPath.Contains("part") || assetPath.Contains("wolf1_map") || assetPath.Contains("frostguard2_map")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .34f; }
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
    [Serializable] class MatJ { public string name, key, wind, leaf, frag; public bool basic; public Val[] values; public Tex[] textures; public float cut, rough, metal; public float[] color, emissive; public bool transparent, additive; }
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
    [Serializable] class LightJ { public float[] pos, color; public float intensity, distance; }
    [Serializable] class MoverJ { public int index; public float period; public float[] track; }
    [Serializable] class BloomJ { public float strength, radius, threshold; }
    [Serializable] class GradeJ { public float saturation, contrast, vignette; }
    [Serializable] class SkyJ { public float clouds, stars, aurora, sunSize; }
    [Serializable] class EnvJ { public float[] sunDir; public float sunIntensity, hemiIntensity, envIntensity, fogDensity, exposure; public BloomJ bloom; public GradeJ grade; public SkyJ sky; public string ambient; }
    [Serializable] class LampJ { public float[] color, ground; public float intensity; }
    [Serializable] class SkyValues { public LampJ light_DirectionalLight, light_HemisphereLight; public float[] uTop, uHorizon, uBottom, uSunCol, uCloudCol, uFogCol, uRidgeCol, uFogSun, uFogH; }
    [Serializable] class LevelJ { public string name, subtitle; public ColJ[] colliders; public ClimbJ[] climbs; public SpotJ spawn, merchant; public BoundsJ bounds; public float killY; public SpotJ[] spawns, checkpoints, chests, potions, path; public BossJ boss; public LightJ[] lights; public string music, summit; public MoverJ[] movers; public EnvJ env; public Flat[] flatLoot; }
    [Serializable] class NestJ { public float[] pos; public float r; public int from, n; public bool still; } [Serializable] class NestsJ { public NestJ[] nests; }
    [Serializable] class Flat { public float[] v; }
    [Serializable] class RockJ { public float[] pos; public float yaw; }
    [Serializable] class PropsJ { public string kind, name, ask, end, things, color; public int climb, count; public float time, radius; public float[] source; public int[] prey; public float[] hermit, hermitHere; public Flat[] flatMarks; public RockJ[] rocks; }

    static byte[] bin; static BundleJ B; static string set; static Mesh[] meshes; static Material[] mats;
    static Vector3 V(float[] a) => new(a[0], a[1], a[2]);
    static float[] F(int off, int n) { var a = new float[n]; Buffer.BlockCopy(bin, off, a, 0, n * 4); return a; }
    static T Asset<T>(T o, string path) where T : UnityEngine.Object { path = $"{Out}/{path.Replace('|', '-')}"; Directory.CreateDirectory(Path.GetDirectoryName(path)); var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old && old is not Mesh /* a copied mesh keeps its old corners: write it anew */) { EditorUtility.CopySerialized(o, old); return old; } AssetDatabase.CreateAsset(o, path); return o; }
    // nested number lists are the one thing Unity's JSON reader cannot take
    static string Fix(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"""(loot|marks)"":\[(\[.*?\])\]", m => $"\"flat{char.ToUpper(m.Groups[1].Value[0])}{m.Groups[1].Value[1..]}\":[" + System.Text.RegularExpressions.Regex.Replace(m.Groups[2].Value, @"\[(.*?)\]", "{\"v\":[$1]}") + "]");

    /** Only the scene, lights and look, from what Run already imported. */
    [MenuItem("Lumen/Rebuild scene")] public static void Rebuild() { Pipeline(); foreach (int w in Worlds()) Scene(w, AssetDatabase.LoadAssetAtPath<LevelData>($"{Out}/Level{w}.asset")); Scenes(); AssetDatabase.SaveAssets(); Debug.Log("LUMEN REBUILD DONE"); }
    static readonly string[] SceneNames = { "VerdantHollow", "Frostspire", "CinderCitadel", "SunkenNecropolis", "ShatteredFirmament", "SilkenAbyss", "VermilionVale", "GorgonGardens", "DrownedAthenaeum", "Worldcrown" };
    static string Tag(int w) => w > 1 ? w.ToString() : "";
    /** The worlds to work on: all, or those named on the command line, as in "-worlds 2-3". */
    static int[] Worlds() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-worlds"); return i < 0 ? Enumerable.Range(1, 10).ToArray() : a[i + 1].Split('-').Select(int.Parse).ToArray(); }
    static void Scenes() => EditorBuildSettings.scenes = SceneNames.Select(n => $"Assets/Scenes/{n}.unity").Where(File.Exists).Select(f => new EditorBuildSettingsScene(f, true)).ToArray();
    [MenuItem("Lumen/Import")] public static void Run()
    {
        Effects(); Regalia(); Pipeline(); foreach (int w in Worlds()) { var data = Level(w); Library(Load("props" + Tag(w)), "Props" + Tag(w)); foreach (var r in Rigs[w - 1]) Rig(r); Scene(w, data); }
        Scenes(); AssetDatabase.SaveAssets(); Debug.Log("LUMEN IMPORT DONE");
    }

    static readonly string[][] Rigs = { new[] { "hero", "foe-goblin", "foe-archer", "foe-brute", "foe-mossking", "foe-mimic", "foe-barrowstag" }, new[] { "foe-wolf", "foe-wraith", "foe-frostguard", "foe-jotunn", "foe-keepbearer" }, new[] { "foe-imp", "foe-hellhound", "foe-emberknight", "foe-warlord", "foe-crucible" }, new[] { "foe-scarab", "foe-acolyte", "foe-jackal", "foe-scorpion", "foe-entombed" }, new[] { "foe-voidling", "foe-stalker", "foe-riftknight", "foe-nyxar", "foe-orrery" }, new[] { "foe-spiderling", "foe-hornet", "foe-mantis", "foe-broodmother", "foe-hundredfold" }, new[] { "foe-fox", "foe-twintail", "foe-foxwisp", "foe-foxblade", "foe-kitsune", "foe-thunderdrum" }, new[] { "foe-viper", "foe-gorgon", "foe-sentinel", "foe-medusa", "foe-unfinished" }, new[] { "foe-apprentice", "foe-tome", "foe-golem", "foe-archmage", "foe-inkmaw" }, new[] { "foe-dragon", "foe-hydra", "foe-unbound", "foe-stormroc" } };
    /** Effects, sounds and the interface's panel: the parts that do not touch the scene. */
    [MenuItem("Lumen/Import effects and sounds")] public static void Effects()
    {
        Directory.CreateDirectory(Out + "/Textures"); foreach (var f in Directory.GetFiles(In + "tex", "*.png")) { var to = $"{Out}/Textures/{Path.GetFileName(f)}"; if (!File.Exists(to) || new FileInfo(to).Length != new FileInfo(f).Length) File.Copy(f, to, true); }
        const string au = "Assets/Resources/Audio"; Directory.CreateDirectory(au); foreach (var f in Directory.GetFiles(In + "audio", "*.wav")) { if (File.Exists($"{au}/{Path.GetFileNameWithoutExtension(f)}.ogg")) continue; /* long loops are kept packed: ffmpeg -i x.wav -c:a libvorbis -q:a 7 x.ogg */ var to = $"{au}/{Path.GetFileName(f)}"; if (!File.Exists(to) || new FileInfo(to).Length != new FileInfo(f).Length) File.Copy(f, to, true); }
        AssetDatabase.Refresh(); var b = Load("fx"); foreach (var m in mats) m.shader = Shader.Find("Lumen/Simple"); var lib = ScriptableObject.CreateInstance<PropLibrary>(); lib.props = b.nodes.Select(n => new PropLibrary.Prop { name = n.name, mesh = meshes[n.mesh], material = mats[n.materials[0]] }).ToArray(); lib.textures = new[] { "fx_atlas", "fx_glyphs" }.Select(t => AssetDatabase.LoadAssetAtPath<Texture2D>(Directory.GetFiles(Out + "/Textures", t + ".*.png")[0].Replace('\\', '/'))).ToArray(); Asset(lib, "Resources/Fx.asset");
        const string ui = "Assets/Resources/Ui/"; if (!File.Exists(ui + "Theme.tss")) { File.WriteAllText(ui + "Theme.tss", "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(ui + "Theme.tss"); }
        var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(ui + "Panel.asset"); if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, ui + "Panel.asset"); } p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ui + "Theme.tss"); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1600, 900); p.screenMatchMode = PanelScreenMatchMode.Expand; EditorUtility.SetDirty(p); AssetDatabase.SaveAssets(); Debug.Log("LUMEN EFFECTS DONE");
    }

    /** Every enemy of the worlds named with -worlds, or just those named with -only, after a change to their models or moves. */
    [MenuItem("Lumen/Import enemies")] public static void Foes() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-only"); foreach (int w in Worlds()) foreach (var r in Rigs[w - 1]) if (r != "hero" && (i < 0 || a[i + 1].Split(',').Contains(r[4..]))) Rig(r); AssetDatabase.SaveAssets(); Debug.Log("LUMEN FOES DONE"); }

    /** Clothes and moves of the classes, from Tools/export/classes.js. */
    [MenuItem("Lumen/Import classes")] public static void Classes() { const string at = Out + "/Resources/classes.asset"; AssetDatabase.DeleteAsset(at); Rig("classes"); foreach (var m in meshes) AssetDatabase.AddObjectToAsset(m, at); AssetDatabase.SaveAssets(); Debug.Log("LUMEN CLASSES DONE"); }

    [MenuItem("Lumen/Import wings and horns")] public static void Regalia()
    {
        var b = Load("regalia"); foreach (var n in b.nodes) { var m = mats[n.materials[0]]; bool halo = n.name.EndsWith("_halo"); m.SetFloat("_Rough", .45f); m.SetFloat("_Metal", .1f); m.SetFloat("_Glow", halo ? 1 : n.name.StartsWith("rime") || n.name.StartsWith("blood") ? .65f : n.name.StartsWith("widow") ? .55f : n.name.StartsWith("foxfire") ? .8f : n.name.StartsWith("seraph") ? .33f : .4f); if (n.name.StartsWith("prism")) { m.SetFloat("_Rainbow", 1.5f); m.SetFloat("_Rough", .12f); m.SetFloat("_Metal", .25f); m.SetFloat("_Glow", 0); } if (halo) { m.SetColor("_Emission", m.GetColor("_Color")); m.SetFloat("_Glow", 0); m.SetColor("_Color", Color.black); } EditorUtility.SetDirty(m); }
        Library(b, "Regalia"); AssetDatabase.SaveAssets(); Debug.Log("LUMEN REGALIA DONE");
    }

    static BundleJ Load(string name)
    {
        set = name; bin = File.ReadAllBytes(In + name + ".bin"); B = JsonUtility.FromJson<BundleJ>(File.ReadAllText(In + name + ".json")); meshes = B.meshes.Select((m, i) => MeshOf(m, i)).ToArray(); mats = name == "classes" ? new[] { AssetDatabase.LoadAssetAtPath<RigData>(Out + "/Resources/hero.asset").FindPart("armor0").material } : B.materials.Select((m, i) => MaterialOf(m, i)).ToArray(); return B; // the classes wear the hero's material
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
        if (j.name is "mist" or "sparks") // points become small quads
        {
            var sd = F(j.attrs.First(a => a.name is "sd" or "aS").offset, n * 2); var p = new List<Vector3>(); var uv = new List<Vector2>(); var u1 = new List<Vector4>(); var ix = new List<int>();
            for (int i = 0; i < n; i++) { int o = p.Count; for (int k = 0; k < 4; k++) { p.Add(pos[i]); uv.Add(new Vector2(k & 1, k >> 1)); u1.Add(new Vector4(sd[i * 2], sd[i * 2 + 1], 0, 0)); } ix.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); }
            m.SetVertices(p); m.SetUVs(0, uv); m.SetUVs(1, u1); m.SetTriangles(ix, 0); m.RecalculateBounds(); m.bounds = new Bounds(m.bounds.center, m.bounds.size + Vector3.one * 12); return Asset(m, $"Meshes/{set}/{m.name}.asset");
        }
        m.SetVertices(pos); m.SetNormals(nor); var colors = Enumerable.Repeat(Color.white, n).ToArray(); Vector4[] one = null; void One(float[] f, int s, int at) { one ??= new Vector4[n]; for (int i = 0; i < n; i++) for (int k = 0; k < s; k++) one[i][at + k] = f[i * s + k]; }
        foreach (var a in j.attrs)
        {
            var f = F(a.offset, n * a.size);
            switch (a.name)
            {
                case "color": for (int i = 0; i < n; i++) colors[i] = new Color(f[i * a.size], f[i * a.size + 1], f[i * a.size + 2], 1); break;
                case "uv": m.SetUVs(0, V4(f, a.size).Select(v => (Vector2)v).ToArray()); break;
                case "aK": m.SetUVs(1, V4(f, a.size)); break;
                case "aM": case "aMat": case "aFoam": case "aMask": case "aFx": m.SetUVs(1, V4(f, a.size)); break;
                case "aF": case "aFlow": case "aSpeed": case "aGlow": One(f, a.size, 0); break; case "aSway": One(f, 1, 1); break; case "aDepth": One(f, 1, 2); break;
                case "aN": m.SetUVs(2, V4(f, a.size)); break;
            }
        }
        if (one == null && j.name.StartsWith("terrain") && !j.attrs.Any(a => a.name == "aMat")) one = new Vector4[n]; // without it the shader reads the first uv set
        if (one != null) m.SetUVs(1, one); m.SetColors(colors);
        if (skin)
        {
            m.SetUVs(3, pos); m.SetUVs(4, nor); m.SetTangents(nor.Select(v => { var t = Vector3.Cross(Mathf.Abs(v.y) < .99f ? Vector3.up : Vector3.right, v).normalized; return new Vector4(t.x, t.y, t.z, 1); }).ToArray());
            m.boneWeights = Enumerable.Range(0, n).Select(i => { int o = i * 4; return new BoneWeight { boneIndex0 = (int)si[o], boneIndex1 = (int)si[o + 1], boneIndex2 = (int)si[o + 2], boneIndex3 = (int)si[o + 3], weight0 = sw[o], weight1 = sw[o + 1], weight2 = sw[o + 2], weight3 = sw[o + 3] }; }).ToArray(); m.bindposes = Binds();
        }
        var idx = new int[j.indices]; Buffer.BlockCopy(bin, j.indexOffset, idx, 0, idx.Length * 4); m.subMeshCount = j.groups.Length; for (int g = 0; g < j.groups.Length; g++) m.SetTriangles(idx, j.groups[g].start, j.groups[g].count, g, false);
        m.RecalculateBounds(); return set == "classes" ? m : Asset(m, $"Meshes/{set}/{m.name}.asset");
    }
    static Matrix4x4 M(float[] f, int o) { var m = new Matrix4x4(); for (int k = 0; k < 16; k++) m[k] = f[o + k]; return m; }
    static Matrix4x4[] Binds() => B.rig.bones.Select((_, i) => M(B.rig.bind, i * 16)).ToArray();

    /** Worlds 4 to 10 were all built with one kit, so one set of rules reads them. */
    static bool Own(string set) => (set.StartsWith("level") || set.StartsWith("props")) && int.TryParse(set[5..], out int w) && w > 3;
    static float Num(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    static string Sheet(string f) => f.Contains("uOpen") ? "_HORROR" : f.Contains("vS<0.") ? "_WORM" : f.Contains("uSlice") ? "_STRUM" : f.Contains("uK") ? "_HOLE" : f.Contains("vU.y*2.5+uT*1.9") ? "_SAND" : f.Contains("vU.y*2.2-uT*1.8") ? "_FLAME" : f.Contains("*22.; float r") ? "_NEBULA" : f.Contains("r-.43") ? "_DARKSUN" : f.Contains("a=vU.x*6.2832") ? "_SHAFT" : f.Contains("*110.") ? "_MAGMA" : f.Contains("float eye=") ? "_STORM" : "_WATER";
    static Material MaterialOf(MatJ j, int id)
    {
        string key = j.key ?? "", name = j.name ?? "", sh = "Simple", kw = null; bool l1p = key.StartsWith("l1p");
        if (key.StartsWith("lumen-tx")) { sh = "World"; kw = name.StartsWith("terrain") ? "_TERRAIN" : key.Contains("TX_L1") ? "_TOP" : null; }
        else if (key == "l1stone") sh = "Stone"; else if (key.StartsWith("l1water")) sh = "Water"; else if (key == "l1fall") sh = "Falls"; else if (l1p || name == "tex:bark") sh = "Foliage";
        else if (key.StartsWith("forestfoe") || key == "ember-solid") { sh = "Foe"; kw = key == "forestfoeR" ? "_ROCK" : key == "ember-solid" ? "_CRACKED" : null; } else if (key == "lumen-armor") sh = "Armor"; else if (key == "lumen-cape") sh = "Cape"; else if (key.StartsWith("frost:")) sh = "Frost"; else if (key == "custom") sh = "Glow";
        if (key.StartsWith("ember-solid") && set != "foe-mimic") { sh = "Ember"; kw = key.EndsWith("w") ? "_WING" : null; } string glow = null;
        if (set == "level2") { if (key.StartsWith("l2ice")) { sh = "Ice"; kw = key.StartsWith("l2icetrue") ? "_LAKE" : key.EndsWith("true") ? "_CAVE" : null; } else if (key == "l2crystal") { sh = "Ice"; kw = "_CRYSTAL"; } else if (key == "l2banner") { sh = "Cut"; kw = "_BANNER"; } else if (key == "l2pine") sh = "Cut"; else if (key == "custom") glow = name.StartsWith("mist") ? "_KIND_SHEET" : "_KIND_TORCH"; }
        if (set == "level3") { if (key == "plain") { sh = "Cut"; kw = "_DRAPE"; } else if (key == "custom" && !j.transparent) { sh = "Lava"; kw = name switch { "part1" => "_FALL", "part11" => "_GLASS", "part21" => "_CONE", _ => null }; } else if (key == "custom") glow = name switch { "sparks" => "_KIND_SPARK", "part15" => "_KIND_FIRE", "part16" => "_KIND_HALO", _ => "_KIND_SMOKE" }; else if (j.additive) { sh = "Glow"; glow = "_KIND_RUNE"; } }
        bool own = Own(set); if (own && !key.StartsWith("lumen-tx")) { sh = key == "custom" ? "Sheet" : j.cut > 0 ? "Cut" : "Simple"; if (key == "custom") kw = Sheet(j.frag); if (kw == "_HORROR" || kw == "_WORM") sh = "Horror"; }
        if (set.StartsWith("foe-") && key == "custom") glow = "_KIND_BLAZE"; Color Raw(float[] v) => new(v[0], v[1], v[2], 1);
        var m = new Material(Shader.Find("Lumen/" + sh)) { name = $"{name.Replace(':', '_')}_{id}" }; if (kw != null) m.EnableKeyword(kw);
        float[] Get(string n) => j.values.FirstOrDefault(v => v.name == n)?.v; Color C(float[] v) => new Color(v[0], v[1], v[2], 1).gamma; Vector4 V4(string n) { var v = Get(n); return new Vector4(v[0], v[1], v[2], v[3]); }
        Texture2D T(string n) { var t = j.textures.FirstOrDefault(x => x.name == n); if (t == null) return null; return AssetDatabase.LoadAssetAtPath<Texture2D>(Directory.GetFiles(Out + "/Textures", t.id + ".*.png")[0].Replace('\\', '/')); }
        void Tx(string p, string n) { var t = T(n); if (t) m.SetTexture(p, t); }
        if (m.HasProperty("_Color")) m.SetColor("_Color", C(j.color)); if (m.HasProperty("_Emission")) m.SetColor("_Emission", C(j.emissive));
        switch (sh)
        {
            case "World": foreach (var n in new[] { "txA0", "txA1", "txA2", "txN0", "txN1", "txN2" }) Tx(n, n); m.SetVector("_TxScale", V4("txScale")); m.SetVector("_TxK", V4("txK")); m.SetVector("_TxK2", V4("txK2"));
                if (key.Contains("|heat")) { var h = key[(key.IndexOf("|heat") + 5)..]; m.EnableKeyword("_HEAT"); m.SetVector("_Heat", new Vector4(h[0] - '0', float.Parse(h[1..], System.Globalization.CultureInfo.InvariantCulture), j.metal, j.rough)); } else if (own || set is "level2" or "props2" or "props3") m.SetVector("_Heat", new Vector4(0, 1, j.metal * .8f, j.rough)); break;
            case "Ice": Tx("_Ice", "uIce"); m.SetFloat("_Glow", key.Contains("0.24") ? .24f : .05f); break;
            case "Cut": Tx("_MainTex", "map"); m.SetFloat("_Cutoff", j.cut); m.SetFloat("_Rough", j.rough); if (kw == "_BANNER") m.SetColor("_Lift", new Color(.35f, .2f, .18f)); break;
            case "Sheet":
                { bool add = j.additive; m.SetColor("_Col", Raw(Get("uCol") ?? new float[3])); m.SetFloat("_Src", (float)BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)(add ? BlendMode.One : BlendMode.OneMinusSrcAlpha)); var g = System.Text.RegularExpressions.Regex.Match(j.frag, @"mix\(vec3\(([\d.]+),([\d.]+),([\d.]+)\)"); if (kw == "_FLAME" && g.Success) m.SetColor("_Edge", new Color(Num(g.Groups[1].Value), Num(g.Groups[2].Value), Num(g.Groups[3].Value)));
                  g = System.Text.RegularExpressions.Regex.Match(j.frag, @"p=vU\*vec2\(([\d.]+),([\d.]+)\)"); if (kw == "_WATER") { m.SetVector("_Size", new Vector4(Num(g.Groups[1].Value), Num(g.Groups[2].Value))); m.SetFloat("_Glint", Num(System.Text.RegularExpressions.Regex.Match(j.frag, @"smoothstep\(\.6,\.95,b\)\*([\d.]+)").Groups[1].Value)); } m.renderQueue = add ? 3000 : 2900; break; }
            case "Lava": m.SetVector("_Cone", new Vector4(250, 285, -400)); break;
            case "Frost": Tx("_MainTex", "tA"); Tx("_BumpMap", "tN"); Tx("_RoughMap", "tR"); Tx("_Fur", "map"); foreach (var k in key[6..].Split(',')) if (k != "TRI") m.EnableKeyword("_" + k); m.SetVector("_K", V4("uK")); m.SetVector("_F", V4("uF")); m.SetColor("_GlowCol", Raw(Get("uGlow"))); m.SetColor("_RimCol", Raw(Get("uRim"))); m.SetFloat("_Scale", Get("uDS")[0]); m.SetFloat("_RoughK", j.rough); m.SetFloat("_MetalK", j.metal); break;
            case "Ember": Tx("_MainTex", "uMap"); Tx("_BumpMap", "uNrm"); Tx("_Crack", "uCrk"); m.SetFloat("_Scl", Get("uScl")[0]); m.SetFloat("_Cs", Get("uCs")[0]); m.SetFloat("_Wind", Get("uWind")[0]); m.SetColor("_Hot", Raw(Get("uHot"))); m.SetColor("_Hot2", Raw(Get("uHot2"))); break;
            case "Glow" when glow != null: { bool over = glow is "_KIND_SHEET" or "_KIND_SMOKE"; m.EnableKeyword(glow); m.SetFloat("_Kind", Array.IndexOf(new[] { "_KIND_MIST", "_KIND_SHAFT", "_KIND_FLAME", "_KIND_SHEET", "_KIND_TORCH", "_KIND_FIRE", "_KIND_HALO", "_KIND_RUNE", "_KIND_SPARK", "_KIND_SMOKE", "_KIND_BLAZE" }, glow)); m.SetFloat("_Src", (float)(over ? BlendMode.SrcAlpha : BlendMode.One)); m.SetFloat("_Dst", (float)(over || glow == "_KIND_BLAZE" ? BlendMode.OneMinusSrcAlpha : BlendMode.One)); Tx("_MainTex", "map"); if (glow == "_KIND_RUNE") m.SetColor("_Tint", Raw(j.color) * (name is "mover" or "part19" ? 1.33f : name == "part18" ? 1.33f : 1.1f)); if (glow == "_KIND_SMOKE") m.renderQueue = 2900; if (glow == "_KIND_BLAZE") { m.SetColor("_Hot", Raw(Get("uHot"))); m.SetColor("_Hot2", Raw(Get("uHot2"))); } break; }
            case "Water": m.SetFloat("_Lake", key.EndsWith("true") ? 1 : 0); break;
            case "Simple" when own: m.SetFloat("_Rough", j.rough); m.SetFloat("_Metal", j.metal); if (j.basic) m.SetVector("_Own", new Vector4(j.color[0], j.color[1], j.color[2], name is "glyph" or "fox" or "rune" or "vein" or "eye" or "glow" ? .22f : 0)); break;
            case "Simple": if (set == "level3") { m.SetColor("_Color", Color.black); m.SetColor("_Emission", Raw(j.color)); } m.SetFloat("_Rough", j.rough); m.SetFloat("_Metal", j.metal); if (name.EndsWith("_glow") || name.EndsWith("lamp") || name == "petal") m.SetFloat("_Glow", j.color[0]); break;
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

    static LevelData Level(int w)
    {
        var j = JsonUtility.FromJson<LevelJ>(Fix(File.ReadAllText($"{In}level-data{Tag(w)}.json"))); var p = JsonUtility.FromJson<PropsJ>(Fix(File.ReadAllText($"{In}props-data{Tag(w)}.json"))); var d = ScriptableObject.CreateInstance<LevelData>(); bin = File.ReadAllBytes($"{In}heights{Tag(w)}.bin"); d.heights = F(0, bin.Length / 4); d.size = (int)Mathf.Sqrt(d.heights.Length); d.world = w; if (w > 1) { bin = File.ReadAllBytes($"{In}hazards{w}.bin"); d.hazards = F(0, bin.Length / 4); }
        LevelData.Spot S(SpotJ s) => new() { pos = V(s.pos), yaw = s.yaw * Mathf.Rad2Deg, radius = s.radius, tier = s.tier };
        d.title = j.name; d.subtitle = j.subtitle; d.solids = j.colliders.Select(c => new LevelData.Solid { box = c.type == "box", center = V(c.center), half = c.type == "box" ? new Vector3(Mathf.Abs(c.half[0]), c.half[1], c.half[2]) : new Vector3(c.radius, c.halfH, c.radius), radius = c.radius, yaw = c.yaw, surface = c.surface }).ToArray();
        d.climbs = j.climbs.Select(c => new LevelData.Climb { center = V(c.center), normal = V(c.normal), width = c.width, height = c.height }).ToArray(); d.spawns = j.spawns.Select(s => new LevelData.Spawn { type = s.type, pos = V(s.pos), level = s.level, patrol = s.patrol }).ToArray();
        d.start = S(j.spawn); d.merchant = S(j.merchant); d.chests = j.chests.Select(S).ToArray(); d.checkpoints = j.checkpoints.Select(S).ToArray(); d.potions = j.potions.Select(s => V(s.pos)).ToArray(); d.path = j.path.Select(s => V(s.pos)).ToArray(); d.loot = (j.flatLoot ?? new Flat[0]).Select(f => V(f.v)).ToArray();
        d.bounds = new Vector4(j.bounds.minX, j.bounds.maxX, j.bounds.minZ, j.bounds.maxZ); d.killY = j.killY; d.bossType = j.boss.type; d.bossPos = V(j.boss.pos); d.bossLevel = j.boss.level; d.bossTrigger = V(j.boss.trigger.center); d.triggerRadius = j.boss.trigger.radius; d.arena = V(j.boss.arena.center); d.arenaRadius = j.boss.arena.radius;
        d.hermit = V(p.hermit); d.hermitNear = V(p.hermitHere); d.petals = (p.flatMarks ?? new Flat[0]).Select(f => V(f.v)).ToArray(); d.rocks = p.rocks.Select(r => V(r.pos)).ToArray(); d.rockYaws = p.rocks.Select(r => r.yaw * Mathf.Rad2Deg).ToArray(); 
        d.music = j.music; if (!string.IsNullOrEmpty(j.summit)) d.summit = j.summit; d.movers = (j.movers ?? new MoverJ[0]).Select(m => new LevelData.Mover { solid = m.index, period = m.period, track = Enumerable.Range(0, m.track.Length / 3).Select(i => new Vector3(m.track[i * 3], m.track[i * 3 + 1], m.track[i * 3 + 2])).ToArray() }).ToArray();
        ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(p.color) ? "#b8ff9a" : p.color, out var light); d.task = w == 1 ? new LevelData.Task { ask = "The roots have closed the wall on the way up, and they only listen to flowers. Four moonpetals bloom in this hollow. Pick them as you go. I will wait by the wall.", end = "Ah, they still smell of moonlight. Up you go, and mind the king. He was a kinder man once.", light = light.linear } : new LevelData.Task { kind = p.kind, name = p.name, ask = p.ask, end = p.end, things = p.things, light = light.linear, climb = p.climb, time = p.time, count = p.count, radius = p.radius, source = p.source is { Length: 3 } ? V(p.source) : default, prey = p.prey };
        if (w == 6) { var nests = JsonUtility.FromJson<NestsJ>(Fix(File.ReadAllText($"{In}level-data6.json"))).nests; Load("level6"); var eggs = B.nodes.First(n => n.name == "part3"); var at = F(eggs.instanceOffset, eggs.instances * 20); d.nests = nests.Select(n => new LevelData.Nest { pos = V(n.pos), radius = n.r, still = n.still, eggs = Enumerable.Range(n.from, n.n).Select(i => { var m = M(at, i * 20); float r = m.lossyScale.x / .7f; var p = m.GetPosition(); return new Vector4(p.x, p.y - r * .7f, p.z, r); }).ToArray() }).ToArray(); }
        return Asset(d, $"Level{w}.asset");
    }

    static void Library(BundleJ b, string name)
    {
        var lib = ScriptableObject.CreateInstance<PropLibrary>(); lib.props = b.nodes.Select(n => new PropLibrary.Prop { name = n.name, mesh = meshes[n.mesh], material = mats[n.materials[0]] }).ToArray(); Asset(lib, $"Resources/{name}.asset");
    }
    static void Rig(string name)
    {
        Load(name); if (name.StartsWith("foe-")) foreach (var move in new[] { "attack1", "attack2", "slam", "charge", "cast", "roar", "hit", "stagger", "spawn", "die" }) if (B.clips.All(c => c.name != move)) Debug.LogError($"{name} has no {move}: it would stand still"); var r = ScriptableObject.CreateInstance<RigData>(); r.bones = B.rig.bones.Select(b => b.name).ToArray(); r.parents = B.rig.bones.Select(b => b.parent).ToArray(); r.clips = B.clips; int from = B.clips.Min(c => c.offset), to = B.clips.Max(c => c.offset + c.frames * r.bones.Length * 32); r.data = F(from, (to - from) / 4); foreach (var c in r.clips) c.offset = (c.offset - from) / 4;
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

    static readonly string[] Lawn = { "part13", "part14" }; // of the first world: other worlds use the same names for other things
    static void Scene(int w, LevelData level)
    {
        bool Grass(string name) => w == 1 && Lawn.Contains(name);
        Load("level" + Tag(w)); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var world = new GameObject("World"); var field = new GameObject("Trees, grass and stones"); field.transform.SetParent(world.transform); var movers = new GameObject("Movers"); movers.transform.SetParent(world.transform); var scenery = w > 3 ? world.AddComponent<Scenery>() : null; if (level.movers.Length > 0) movers.transform.position = level.movers[0].track[0]; Mesh low = w == 2 ? meshes[B.nodes.First(n => n.name == "part33").mesh] : null; var kinds = new List<InstanceField.Kind>(); InstanceField.Kind last = null; int num = 0;
        foreach (var n in B.nodes)
        {
            var mm = n.materials.Select(i => mats[i]).ToArray(); if (w == 6 && n.instances > 0) continue; // the nests, which the game builds itself
            if (w == 9 && n.instances > 0) { scenery.page = meshes[n.mesh]; scenery.pageMat = mm[0]; continue; }
            if (n.instances == 0)
            {
                var g = new GameObject(n.name); g.transform.SetParent(world.transform); var x = M(n.matrix, 0); g.transform.SetPositionAndRotation(x.GetPosition(), x.rotation); g.transform.localScale = x.lossyScale; if (n.name == "mover") g.transform.SetParent(movers.transform, true); g.AddComponent<MeshFilter>().sharedMesh = meshes[n.mesh]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = meshes[n.mesh].subMeshCount > mm.Length ? Enumerable.Repeat(mm[0], meshes[n.mesh].subMeshCount).ToArray() : mm; r.shadowCastingMode = n.cast ? ShadowCastingMode.On : ShadowCastingMode.Off; g.isStatic = n.name != "mover" && !mm[0].shader.name.EndsWith("Glow") && !(w > 3 && mm[0].shader.name is "Lumen/Sheet" or "Lumen/Horror"); if (w > 3) scenery.Place(g, mm[0]); continue;
            }
            if (n.name.EndsWith("_mid")) { last.mid = meshes[n.mesh]; continue; }
            foreach (var m in mm) { m.EnableKeyword("_INSTANCED"); EditorUtility.SetDirty(m); }
            var data = ScriptableObject.CreateInstance<InstanceData>(); data.values = F(n.instanceOffset, n.instances * 20); if (n.name == "part33" && w == 2) data.values = data.values[(330 * 20)..]; float fade = mm[0].HasProperty("_Fade") ? mm[0].GetFloat("_Fade") : 0; if (Grass(n.name)) data.values = Thicken(data.values, level, 3);
            last = new InstanceField.Kind { name = n.name, near = meshes[n.mesh], materials = mm, data = Asset(data, $"Instances/{(w > 1 ? "w" + w : "")}{n.name}_{num++}.asset"), cast = n.cast, range = fade, chunk = n.name.StartsWith("tree") ? 16 : Grass(n.name) ? 20 : 34 }; kinds.Add(last); if (n.name.StartsWith("far_part")) { last.chunk = 16; last.mid = Scaled(low, new[] { 1, 8.5f / 11.5f, 15 / 11.5f, .4f }[int.Parse(n.name[8..]) - 29]); }
        }
        field.AddComponent<InstanceField>().kinds = kinds.ToArray(); if (w == 2) for (int i = 0; i < level.climbs.Length; i++) { var g = new GameObject("Wall cap " + i) { isStatic = true }; g.transform.SetParent(world.transform); g.AddComponent<MeshFilter>().sharedMesh = Asset(Cap(level.climbs[i]), $"Meshes/{set}/cap{i}.asset"); g.AddComponent<MeshRenderer>().sharedMaterial = mats[B.nodes.First(n => n.name.StartsWith("snow|")).materials[0]]; }
        var lj = JsonUtility.FromJson<LevelJ>(Fix(File.ReadAllText($"{In}level-data{Tag(w)}.json"))); var e = lj.env; var sky = new Material(Shader.Find("Lumen/Sky")); sky.SetTexture("tNoise", AssetDatabase.LoadAssetAtPath<Texture2D>(Out + "/Textures/skynoise.linear.repeat.png"));
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.forward = -V(e.sunDir); var st = new GameObject("Stage").AddComponent<Stage>(); st.sun = sun; st.ambient = e.ambient;
        if (w == 1)
        {
            sun.color = Hex(16765856); sun.intensity = 4.2f / Mathf.PI; Color L(int h) => Hex(h).linear; st.fog = L(13222064); st.sunGlow = L(16767392); st.skyTop = L(4156840); st.skyHorizon = L(15975822); st.skyBottom = L(9075298); st.cloud = L(16769732); st.ridge = L(13222064) * .32f; st.hemiSky = L(11849198); st.hemiGround = L(6974020); st.heightFog = new Vector4(4, .0035f, .09f, .42f); st.env = 1; st.fogDensity = .0021f; st.hemi = 1.85f; st.rays = .8f;
        }
        else
        {
            var k = JsonUtility.FromJson<SkyValues>(File.ReadAllText($"{In}sky{w}.json")); Color L(float[] v) => new(v[0], v[1], v[2], 1); var d = k.light_DirectionalLight; var h = k.light_HemisphereLight; sun.color = L(d.color).gamma; sun.intensity = d.intensity / Mathf.PI; st.fog = L(k.uFogCol); st.sunGlow = L(k.uSunCol); st.skyTop = L(k.uTop); st.skyHorizon = L(k.uHorizon); st.skyBottom = L(k.uBottom); st.cloud = L(k.uCloudCol); st.ridge = L(k.uRidgeCol); st.hemiSky = L(h.color); st.hemiGround = L(h.ground); st.hemi = h.intensity * 1.5f;
            st.heightFog = new Vector4(k.uFogH[0], k.uFogH[1], k.uFogH[2], k.uFogH[3]); st.scatter = k.uFogSun[3]; st.fogDensity = e.fogDensity; st.env = e.envIntensity; st.clouds = e.sky.clouds; st.stars = e.sky.stars; st.aurora = e.sky.aurora; st.sunSize = w > 3 ? e.sky.sunSize : w == 2 ? 1.7f : 1.3f; if (w is 5 or 6 or 8 or 9 or 10) st.ridges = 0; st.rays = w == 2 ? .15f : .5f;
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Out}/Textures/{n}.png"); st.ice = w == 2 ? T("w2_part26_uIce.linear.repeat") : null; if (w == 3) { st.heatNoise = T("terrain_basalt_basalt_dirt_uNoiseH.linear.repeat"); st.lavaMap = T("terrain_basalt_basalt_dirt_uLavaMap.linear.clamp"); }
        }
        st.sky = Asset(sky, $"Materials/Sky{Tag(w)}.mat"); var bake = new Material(Shader.Find("Lumen/SkyBake")); bake.CopyPropertiesFromMaterial(sky); st.bake = Asset(bake, $"Materials/SkyBake{Tag(w)}.mat"); st.glow = lj.lights.Select(l => w == 1 ? 4.5f : l.intensity / Mathf.PI * .5f).ToArray();
        st.braziers = lj.lights.Select((l, i) => { var g = new GameObject("Brazier light").AddComponent<Light>(); g.transform.SetParent(world.transform); g.transform.position = V(l.pos); g.type = LightType.Point; g.color = new Color(l.color[0], l.color[1], l.color[2]).gamma; g.intensity = st.glow[i]; g.range = w == 1 ? 14 : l.distance; return g; }).ToArray();
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = .08f; cam.farClipPlane = 1200; cam.transform.position = level.start.pos + Quaternion.Euler(0, level.start.yaw, 0) * new Vector3(0, 3, -6); cam.transform.rotation = Quaternion.Euler(8, level.start.yaw, 0); cam.gameObject.AddComponent<AudioListener>(); var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; cd.antialiasingQuality = AntialiasingQuality.High; cd.dithering = true;
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, $"{Out}/Look{Tag(w)}.asset"); T Fx<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
        Fx<Tonemapping>().mode.value = TonemappingMode.ACES; var bl = Fx<Bloom>(); bl.intensity.value = .45f; bl.threshold.value = 1; bl.scatter.value = .65f; var ca = Fx<ColorAdjustments>(); ca.postExposure.value = .8f; ca.saturation.value = 10; ca.contrast.value = 0; ca.colorFilter.value = new Color(.97f, 1, .97f); var vg = Fx<Vignette>(); vg.intensity.value = .22f; vg.smoothness.value = .5f; if (w > 1) { bl.intensity.value = e.bloom.strength; bl.scatter.value = e.bloom.radius; ca.postExposure.value = .8f + Mathf.Log(e.exposure, 2); ca.saturation.value = (e.grade.saturation - 1) * 100; ca.contrast.value = (e.grade.contrast - 1) * 60; ca.colorFilter.value = w == 2 ? new Color(.92f, .95f, 1) : Color.white; vg.intensity.value = e.grade.vignette * .9f; } var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;
        var game = new GameObject("Game"); var type = Type.GetType("Game, Assembly-CSharp"); if (type != null) { var g = game.AddComponent(type); var so = new SerializedObject(g); so.FindProperty("levelData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LevelData>($"{Out}/Level{w}.asset"); so.FindProperty("levelData").serializedObject.ApplyModifiedPropertiesWithoutUndo(); so.FindProperty("stage").objectReferenceValue = st; so.ApplyModifiedPropertiesWithoutUndo(); }
        Directory.CreateDirectory("Assets/Scenes"); EditorSceneManager.SaveScene(scene, $"Assets/Scenes/{SceneNames[w - 1]}.unity");
    }
    /** Packed snow over the top of an ice wall: the ice is only a front, and behind its lip was a gap down to the ground. */
    static Mesh Cap(LevelData.Climb c)
    {
        const int nu = 24, nq = 12; float half = c.width / 2 + 1.7f; var side = new Vector3(c.normal.z, 0, -c.normal.x); var v = new List<Vector3>(); var t = new List<int>();
        for (int j = 0; j <= nq; j++) for (int i = 0; i <= nu; i++)
        {
            float u = (i / (float)nu - .5f) * 2 * half, q = -.35f - 3.75f * j / nq + .3f * (Mathf.PerlinNoise(u * .9f + 40, c.center.y) - .5f) * (j == 0 ? 1 : 0); var p = c.center + side * u + c.normal * q; bool rim = j == 0 || j == nq;
            v.Add(p.Up(c.height + (rim ? j == 0 ? -.12f : -.9f : .03f + .09f * Mathf.PerlinNoise(p.x * .8f + 90, p.z * .8f + 90)))); if (i < nu && j < nq) { int a = j * (nu + 1) + i, b = a + nu + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
        }
        var m = new Mesh { name = "cap", vertices = v.ToArray(), triangles = t.ToArray(), colors = Enumerable.Repeat(new Color(.74f, .82f, 1), v.Count).ToArray() }; m.RecalculateNormals(); if (m.normals[nu * 5].y < 0) { t.Reverse(); m.triangles = t.ToArray(); m.RecalculateNormals(); } m.RecalculateBounds(); return m;
    }
    static Mesh Scaled(Mesh m, float k) { if (k == 1) return m; var c = UnityEngine.Object.Instantiate(m); c.name = $"{m.name}_x{k:0.00}"; c.vertices = m.vertices.Select(v => v * k).ToArray(); c.RecalculateBounds(); return Asset(c, $"Meshes/{set}/{c.name}.asset"); }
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
