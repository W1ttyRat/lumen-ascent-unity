// Everything that flashes: particle bursts, marks and warnings on the ground, weapon trails, projectiles, damage numbers, beacons, fireflies and camera shake.
using System; using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering; using Random = UnityEngine.Random;

public static partial class Fx
{
    const int Glow = 0, Streak = 1, Smoke0 = 2, Flame0 = 5, RingF = 7, Star = 10, Chunk = 11, Shard = 12, Flash0 = 13, Drop = 14, Ember = 15; const float NoFloor = -9999;
    struct Part { public Vector4 a0, a1, a2, a3, a4, a5; }
    class Batch
    {
        public Part[] data; public GraphicsBuffer buf; public Material mat; public int head; public bool dirty; public float until;
        public Batch(int cap, bool alpha) { data = new Part[cap]; for (int i = 0; i < cap; i++) { data[i].a0.w = -100; data[i].a1.w = .01f; } buf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, cap, 96); mat = Mat("Particle"); mat.SetTexture("_Map", Tex("fx_atlas")); mat.SetBuffer("_Parts", buf); if (alpha) mat.EnableKeyword("ALPHA"); mat.renderQueue = alpha ? 3008 : 3010; dirty = true; }
        public void Draw() { if (dirty) { buf.SetData(data); dirty = false; } if (time < until) Graphics.RenderPrimitives(new RenderParams(mat) { worldBounds = Everywhere }, MeshTopology.Triangles, 6, data.Length); }
    }
    public static readonly Bounds Everywhere = new(Vector3.zero, Vector3.one * 5000);
    static Batch add, alp; public static float time = 1; static Transform root; public static Transform Root => root; static PropLibrary lib; static GraphicsBuffer seeds, nums; static Material ambient, numMat; struct Num { public Vector4 a0, a1, a2, a3; } static readonly Num[] numData = new Num[192]; static int numHead; static float numUntil, side = 1; static bool numDirty;
    public static Material Mat(string n) => new(Shader.Find("Lumen/Fx" + n)); public static Texture2D Tex(string n) => Array.Find(lib.textures, t => t.name.StartsWith(n)); public static Mesh FxMesh(string n) => Array.Find(lib.props, p => p.name == n).mesh;
    public static Material PropMat(string n) => Array.Find(lib.props, p => p.name == n).material;
    static float R(float a, float b) => a + (b - a) * Random.value;

    public static void Init()
    {
        lib = Resources.Load<PropLibrary>("Fx"); root = new GameObject("Effects").transform; time = 1; decals.Clear(); shells.Clear(); lights.Clear(); trails.Clear(); shots.Clear(); beacons.Clear(); shakes.Clear(); slabs.Clear(); sphere = null; add = new Batch(3600, false); alp = new Batch(1200, true); for (int i = 0; i < 14; i++) decals.Add(new Decal());
        for (int i = 0; i < 4; i++) { var g = New("shell", Sphere(), Mat("Shell")); g.SetActive(false); shells.Add(new Shell { go = g, mat = g.GetComponent<MeshRenderer>().sharedMaterial }); } for (int i = 0; i < 2; i++) { var l = new GameObject("flash").AddComponent<Light>(); l.transform.SetParent(root); l.type = LightType.Point; l.intensity = 0; l.range = 14; lights.Add(new Lamp { l = l }); }
        (int n, Vector3 box, Vector3 vel, Vector2 p, int mode) air = Game.I.stage.ambient switch { "snow" => (5200, new Vector3(34, 22, 34), new Vector3(1.7f, -2.1f, .7f), new Vector2(.45f, .2f), 1), "embers" => (1500, new Vector3(38, 20, 38), new Vector3(-.55f, .95f, .25f), new Vector2(.6f, .4f), 2), "sand" => (2600, new Vector3(40, 14, 40), new Vector3(-3.4f, -.12f, 1.5f), new Vector2(.7f, .5f), 3), "spores" => (1300, new Vector3(44, 20, 44), new Vector3(-.12f, .1f, .08f), new Vector2(.8f, .6f), 0), "stardust" => (1700, new Vector3(44, 24, 44), new Vector3(-.1f, .22f, .06f), new Vector2(.9f, .7f), 4), _ => (1500, new Vector3(44, 13, 44), new Vector3(-.12f, .05f, .08f), new Vector2(1.1f, .5f), 0) }; int n = air.n; seeds = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n, 32); var s = new Vector4[n * 2]; for (int i = 0; i < s.Length; i++) s[i] = new Vector4(Random.value, Random.value, Random.value, Random.value); seeds.SetData(s); ambient = Mat("Ambient"); ambient.SetBuffer("_Seeds", seeds); ambient.SetTexture("_Map", Tex("fx_atlas")); ambient.SetInt("_Mode", air.mode); ambient.SetVector("_Box", air.box); ambient.SetVector("_Vel", air.vel); ambient.SetVector("_P", air.p);
        nums = new GraphicsBuffer(GraphicsBuffer.Target.Structured, numData.Length, 64); for (int i = 0; i < numData.Length; i++) { numData[i].a0.w = -100; numData[i].a1.w = .01f; } numMat = Mat("Number"); numMat.SetBuffer("_Nums", nums); numMat.SetTexture("_Map", Tex("fx_glyphs")); numDirty = true;
        var st = Game.I.stage; var c = st.hemiSky * (st.hemi * .9f) + st.sunGlow * (4.2f * .16f); float m = Mathf.Max(c.r, c.g, c.b); if (m > 1.25f) c *= 1.25f / m; Shader.SetGlobalVector("_FxLight", c);
    }
    public static void Free() { add?.buf.Release(); alp?.buf.Release(); seeds?.Release(); nums?.Release(); }
    public static GameObject New(string name, Mesh mesh, Material mat, Transform parent = null) { var g = new GameObject(name); g.transform.SetParent(parent ? parent : root, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return g; }
    static Mesh quad; public static Mesh Quad => quad ? quad : quad = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new(.5f, -.5f), new(-.5f, .5f), new(.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
    static Mesh sphere; static Mesh Sphere()
    {
        if (sphere) return sphere; const int U1 = 48, V1 = 24; var v = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); for (int y = 0; y <= V1; y++) for (int x = 0; x <= U1; x++) { float a = x * U.Tau / U1, b = y * Mathf.PI / V1; v.Add(new Vector3(Mathf.Sin(b) * Mathf.Sin(a), -Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a)) * .5f); uv.Add(new Vector2((float)x / U1, (float)y / V1)); if (x < U1 && y < V1) { int i = y * (U1 + 1) + x, k = i + U1 + 1; ix.AddRange(new[] { i, i + 1, k, k, i + 1, k + 1 }); } }
        sphere = new Mesh(); sphere.SetVertices(v); sphere.SetNormals(v.ConvertAll(p => p * 2)); sphere.SetUVs(0, uv); sphere.SetTriangles(ix, 0); sphere.RecalculateBounds(); return sphere;
    }
    /** An open tube standing on the ground, one metre tall. uv runs around and up. */
    public static Mesh Tube(params Vector2[] rings)
    {
        const int N = 48; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>();
        foreach (var r in rings) for (int i = 0; i <= N; i++) { float a = i * U.Tau / N; for (int k = 0; k < 2; k++) { v.Add(new Vector3(Mathf.Sin(a) * (k == 0 ? r.x : r.y), k, Mathf.Cos(a) * (k == 0 ? r.x : r.y))); n.Add(U.Dir(a)); uv.Add(new Vector2(i / (float)N, k)); } if (i < N) { int o = v.Count - 2; ix.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 }); } }
        var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(ix, 0); m.RecalculateBounds(); return m;
    }

    // ---------------------------------------------------------------- one particle: fill in the fields, then Put
    static Vector3 pos, vel; static Color col; static float delay, life, s0, s1, drag, grav, rot, spin, stretch, floor = NoFloor, turb, fin, warm; static int frame;
    static void Put(Batch b) { float t0 = time + delay; b.data[b.head] = new Part { a0 = new(pos.x, pos.y, pos.z, t0), a1 = new(vel.x, vel.y, vel.z, life), a2 = col, a3 = new(s0, s1, drag, grav), a4 = new(frame, rot, spin, stretch), a5 = new(floor, turb, fin, warm) }; b.head = (b.head + 1) % b.data.Length; b.dirty = true; b.until = Mathf.Max(b.until, t0 + life); }
    static void At(Vector3 p) { pos = p; vel = Vector3.zero; delay = drag = grav = spin = stretch = turb = fin = warm = 0; col.a = 1; rot = Random.value * U.Tau; }
    static void Col(Color c, float k = 1) { col.r = c.r * k; col.g = c.g * k; col.b = c.b * k; }
    static Vector3 RDir(float spread, float up = 0) { var v = Random.onUnitSphere; if (dir != Vector3.zero) v = v * spread + dir; v.y += up; return v.normalized; }

    // ---------------------------------------------------------------- building blocks, around the scale S, colour C and floor FL of the burst
    static float S = 1, FL = NoFloor, N = 1; static Color C; static Vector3 dir; static int Cnt(float n) => Mathf.Max(1, Mathf.RoundToInt(n * N)); static float Rt(float v) => Mathf.Sqrt(v);
    static void Shine(Vector3 p, Color c, float k, float size, float sec, int f = Glow, float grow = 1.4f) { At(p); Col(c, k); life = sec; s0 = size * S; s1 = size * grow * S; frame = f; floor = FL; Put(add); }
    static void Sparks(Vector3 p, Color c, float k, float n, float sp, float size = 1, float len = 1, float g = 13, float up = .25f, float cool = 1, float str = .045f)
    {
        for (int i = Cnt(n); i > 0; i--) { At(p); var d = RDir(.75f, up); vel = d * (sp * Mathf.Pow(R(.25f, 1), 1.3f) * Rt(S)); Col(c, k * R(.7f, 1.3f)); pos += d * (.08f * S); life = R(.25f, .75f) * len; s0 = R(.035f, .075f) * size * Rt(S); s1 = s0 * .25f; drag = 1.6f; grav = g; stretch = str; frame = Streak; floor = FL; warm = cool; Put(add); }
    }
    static void Smoke(Vector3 p, float r, float g, float b, float a, float n, float size = 1, float len = 1, float speed = 1, float rise = .6f, float rad = .2f, float h = .2f, float along = 0, float grow = 2.8f, float gr = -.25f)
    {
        for (int i = Cnt(n); i > 0; i--)
        {
            At(p); var d = U.Dir(Random.value * U.Tau); pos += d * (rad * S * Rt(Random.value)); pos.y += R(0, h) * S; vel = d * (R(.4f, 1) * speed * Rt(S)); vel.y = R(.3f, 1) * rise; vel += dir * along; float v = R(.8f, 1.15f); col = new Color(r * v, g * v, b * v, a * R(.6f, 1)); life = R(.7f, 1.3f) * len; s0 = R(.25f, .45f) * size * S; s1 = s0 * grow;
            drag = 2.2f; grav = gr; frame = Smoke0 + Random.Range(0, 3); spin = R(-.8f, .8f); floor = FL; fin = .08f; warm = 1; turb = .08f; Put(alp);
        }
    }
    static void Debris(Vector3 p, Color c, float n, float sp, float size = 1, float up = .7f, float len = 1, int f = Chunk, float lit = 1) { for (int i = Cnt(n); i > 0; i--) { At(p); var d = RDir(.8f, up); vel = d * (sp * R(.35f, 1) * Rt(S)); Col(c, R(.55f, 1.2f)); pos.x += d.x * .1f; pos.z += d.z * .1f; life = R(.7f, 1.5f) * len; s0 = R(.05f, .17f) * size * S; s1 = s0 * .85f; drag = .35f; grav = 15; spin = R(-14, 14); frame = f; floor = FL; warm = lit; Put(alp); } }
    static void Flames(Vector3 p, Color c, float k, float n, float size = 1, float speed = 1, float rad = .25f, float rise = 1.2f, float len = 1, float grow = 1.5f)
    {
        for (int i = Cnt(n); i > 0; i--) { At(p); var d = U.Dir(Random.value * U.Tau); pos += d * (rad * S * Rt(Random.value)); vel = d * (speed * R(.3f, 1) * Rt(S)); vel.y = R(.6f, 1.6f) * rise; Col(c, k * R(.6f, 1.2f)); life = R(.3f, .7f) * len; s0 = R(.35f, .7f) * size * S; s1 = s0 * grow; drag = 2.5f; grav = -2; bool puff = U.Chance(.6f) || s0 > .7f; frame = puff ? Smoke0 + Random.Range(0, 3) : Flame0 + Random.Range(0, 2); if (!puff) rot = R(-.4f, .4f); spin = R(-1.5f, 1.5f); floor = FL; warm = 1; fin = .06f; Put(add); }
    }
    static void Motes(Vector3 p, Color c, float k, float n, float rad = .5f, bool ring = false, float h = .4f, float swirl = 0, float away = 0, float rise = 1.5f, float len = 1, float wob = .12f, float stars = .15f, float wait = 0)
    {
        for (int i = Cnt(n); i > 0; i--) { At(p); float a = Random.value * U.Tau, cs = Mathf.Cos(a), sn = Mathf.Sin(a), q = rad * S * (ring ? R(.85f, 1.05f) : Rt(Random.value)); pos += new Vector3(cs * q, R(0, h) * S, sn * q); vel = new Vector3(-sn * swirl + cs * away, R(.4f, 1) * rise, cs * swirl + sn * away); Col(c, k * R(.6f, 1.3f)); life = R(.6f, 1.2f) * len; bool st = U.Chance(stars); s0 = R(.05f, .13f); s1 = s0 * .2f; if (st) s0 *= 2.2f; drag = 1; grav = -.4f; turb = wob; frame = st ? Star : Ember; floor = NoFloor; fin = .1f; delay = R(0, wait); Put(add); }
    }
    static void DustRing(Vector3 p, float r, float g, float b, float a, float n, float sp, float rad = .4f, float size = 1, float len = 1)
    {
        for (int m = Cnt(n), i = 0; i < m; i++) { At(p); var d = U.Dir((i + Random.value) / m * U.Tau); pos += d * (rad * S); pos.y += .12f * S; vel = d * (sp * R(.7f, 1.15f) * Rt(S)); vel.y = R(.2f, .9f); float v = R(.8f, 1.15f); col = new Color(r * v, g * v, b * v, a * R(.6f, 1)); life = R(.7f, 1.25f) * len; s0 = R(.35f, .6f) * size * S; s1 = s0 * 2.7f; drag = 3; grav = -.2f; frame = Smoke0 + Random.Range(0, 3); spin = R(-.8f, .8f); floor = FL; fin = .06f; warm = 1; Put(alp); }
    }

    // ---------------------------------------------------------------- marks draped over the ground
    public class Decal
    {
        const int G = 21; readonly Mesh mesh = new(); public readonly Material mat = Mat("Decal"); public readonly GameObject go; public Vector3 at; public bool active, loop, tele; public float t0, dur, fade = -1, fade0; public int gen; readonly Vector3[] v = new Vector3[G * G], uv = new Vector3[G * G]; readonly List<int> ix = new();
        public Decal() { mesh.MarkDynamic(); go = New("mark", mesh, mat); go.SetActive(false); }
        public void Set(int kind, Vector3 p, float radius, float seconds, Color c, float wait, float length, float angle, float yaw)
        {
            at = p; active = true; gen++; t0 = time + wait; dur = seconds; fade = -1; go.SetActive(false); mat.SetFloat("_Kind", kind); mat.SetFloat("_R", radius); mat.SetFloat("_Seed", R(1, 60)); mat.SetFloat("_Amount", 1); mat.SetFloat("_T", 0); mat.SetVector("_Col", c); mat.SetFloat("_Len", length); mat.SetFloat("_Ang", angle);
            float x1 = radius * 1.04f, x0 = -x1, y0 = -x1, y1 = x1; if (kind == 5) { y0 = -.15f; y1 = length + .15f; x1 = radius + .15f; x0 = -x1; } if (kind == 4) { float h = angle / 2, L = length * 1.04f, w = h < Mathf.PI / 2 ? Mathf.Sin(h) * L : L; x1 = w + .1f; x0 = -x1; y0 = h < Mathf.PI / 2 ? -.1f : Mathf.Cos(Mathf.Min(h, Mathf.PI)) * L - .1f; y1 = L; }
            var f = U.Dir(yaw); var r = U.Right(yaw); var ph = Game.phys;
            for (int j = 0, q = 0; j < G; j++) for (int i = 0; i < G; i++, q++)
            {
                float lx = Mathf.Lerp(x0, x1, i / (G - 1f)), ly = Mathf.Lerp(y0, y1, j / (G - 1f)), dist = Mathf.Sqrt(lx * lx + ly * ly); var w = p + f * ly + r * lx; float y = ph.Ground(w.x, w.z, p.y + .8f + dist * .55f, out var on, .04f); if (on != null && y > p.y + .9f && (on.box ? Mathf.Max(on.half.x, on.half.z) : on.radius) < 2.4f) y = ph.Ground(w.x, w.z, Mathf.Min(p.y + .5f, on.Bottom + .5f), .04f); /* not over rocks and pillars */ float drop = Mathf.Abs(y - p.y); v[q] = new Vector3(w.x, y + .05f, w.z); uv[q] = new Vector3(lx, ly, 1 - U.Smooth(1.6f + dist * .8f, 2.4f + dist, drop)); // fades out where the ground falls away
            }
            float cell = Mathf.Max(x1 - x0, y1 - y0) / (G - 1), lim = cell * 1.9f + .3f; ix.Clear(); void Tri(int a, int b, int c2) { float ya = v[a].y, yb = v[b].y, yc = v[c2].y; if (Mathf.Max(ya, yb, yc) - Mathf.Min(ya, yb, yc) < lim) { ix.Add(a); ix.Add(b); ix.Add(c2); } } for (int j = 0; j < G - 1; j++) for (int i = 0; i < G - 1; i++) { int a = j * G + i; Tri(a, a + G, a + 1); Tri(a + 1, a + G, a + G + 1); }
            mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(ix, 0); mesh.RecalculateBounds();
        }
        public void Update(float dt)
        {
            if (!active) return; if (loop) { go.SetActive(true); return; } float t = (time - t0) / dur; if (t < 0) return;
            if (fade >= 0) { fade -= dt; if (fade <= 0) { Off(); return; } mat.SetFloat("_Amount", fade / fade0); } else if (t >= 1) { if (tele) { mat.SetFloat("_T", 1); fade = fade0 = .16f; } else Off(); return; } else mat.SetFloat("_T", t); go.SetActive(true);
        }
        public void Off() { active = loop = false; go.SetActive(false); }
    }
    static readonly List<Decal> decals = new();
    /** For the checks: seconds until the warning shown at p is over, or null when none is shown there. */
    public static float? Due(Vector3 p) { float? b = null; foreach (var d in decals) if (d.active && d.tele && U.Flat(d.at, p) < .05f) { float s = d.t0 + d.dur - time; if (b == null || Mathf.Abs(s) < Mathf.Abs(b.Value)) b = s; } return b; }
    public static Decal Mark(int kind, Vector3 p, float radius, float seconds, Color c, float k, float wait = 0, bool tele = false, float length = 0, float angle = 1, float yaw = 0)
    {
        Decal d = null, old = null; int plain = 0; foreach (var x in decals) if (!x.active) d ??= x; else if (!x.tele && !x.loop) { plain++; if (old == null || x.t0 < old.t0) old = x; } if (!tele && plain >= 28) d = old; else if (d == null) decals.Add(d = new Decal()); // blood and scorch marks take turns, a warning is always shown
        d.loop = false; d.tele = tele; d.Set(kind, p, radius, seconds, c * k, wait, length > 0 ? length : radius, angle, yaw); return d;
    }
    public class Warning { public int net; readonly Decal d; readonly int gen; public Warning(Decal x) { d = x; gen = x?.gen ?? 0; } public void Cancel() { if (net != 0) { Net.WarnOff(net); net = 0; } if (d != null && d.gen == gen && d.active && d.fade < 0) d.fade = d.fade0 = .18f; } }
    static readonly Color Danger = U.Hex(0xff3318);
    public static Warning Circle(Vector3 p, float r, float sec, Color? c = null) => Warn(3, p, r, sec, c ?? Danger);
    public static Warning Warn(int kind, Vector3 p, float r, float sec, Color c, float length = 0, float angle = 1, float yaw = 0, float late = 0) { var x = new Warning(Mark(kind, p, r, sec, c, 1.5f, -late, true, length, angle, yaw)); if (Net.rec) x.net = Net.Warn(kind, p, r, sec, c, length, angle, yaw); return x; }
    public static Warning Cone(Vector3 p, float yaw, float r, float angle, float sec, Color? c = null) => Warn(4, p, r, sec, c ?? Danger, r, angle, yaw);
    public static Warning Line(Vector3 p, float yaw, float length, float width, float sec, Color? c = null) => Warn(5, p, width / 2, sec, c ?? Danger, length, 1, yaw);

    // ---------------------------------------------------------------- domes and short lights
    class Shell { public GameObject go; public Material mat; public float t0, dur, r; public bool on; } static readonly List<Shell> shells = new(); class Lamp { public Light l; public float k, t0, dur = 1; public Shot owner; } static readonly List<Lamp> lights = new();
    public static void Dome(Vector3 p, Color c, float k, float r, float sec) { var s = shells[0]; foreach (var x in shells) { if (!x.on) { s = x; break; } if (x.t0 < s.t0) s = x; } s.on = true; s.t0 = time; s.dur = sec; s.r = r; s.go.transform.position = p; s.mat.SetVector("_Col", c * k); }
    public static Color Full(Color c, float k = 1) { float m = Mathf.Max(c.r, c.g, c.b, .01f); return new Color(c.r / m * k, c.g / m * k, c.b / m * k); }
    public static void Flash(Vector3 p, Color c, float k, float sec, float range = 14) { k /= Mathf.PI; Lamp b = null; foreach (var x in lights) if (x.owner == null && (b == null || x.l.intensity < b.l.intensity)) b = x; if (b == null || b.l.intensity > k * 2) return; b.k = k; b.t0 = time; b.dur = sec; b.l.range = range; b.l.color = Full(c).gamma; b.l.transform.position = p.Up(.4f); b.l.intensity = k; }

    // ---------------------------------------------------------------- bursts
    static readonly Color White = Color.white, Fire = new(1, .3f, .05f), Hot = new(1, .6f, .22f), Gold = new(1, .5f, .09f), Stone = new(.3f, .28f, .25f), Blood = new(.32f, .012f, .01f), Ice = new(.35f, .75f, 1), Green = new(.25f, 1, .42f), Cyan = new(.05f, .75f, 1), Violet = new(.55f, .2f, 1);
    static readonly Dictionary<string, Color> Def = new() { ["hit"] = new(1, .6f, .26f), ["crit"] = Gold, ["blood"] = Blood, ["stone"] = Stone, ["ice"] = Ice, ["frostbreath"] = Ice, ["fire"] = Fire, ["firejet"] = Fire, ["spark"] = Hot, ["dust"] = new(.36f, .33f, .28f), ["levelup"] = Gold, ["heal"] = Green, ["nova"] = Cyan, ["death"] = Violet, ["parry"] = new(1, .75f, .38f), ["slam"] = Fire, ["pickup"] = Gold, ["explosion"] = Fire, ["magic"] = Violet };
    static Vector3 Gnd(Vector3 p) => p.Y(FL > NoFloor + 1 ? FL : p.y);
    public static void Burst(string kind, Vector3 p, Color? color = null, float scale = 1, Vector3 along = default, float count = 20)
    {
        if (Net.rec) { Net.Burst(kind, p, color, scale, along, count); Net.rec = false; Burst(kind, p, color, scale, along, count); Net.rec = true; return; }
        if (Game.cam && (Game.cam.transform.position - p).sqrMagnitude > 14400) return; S = Mathf.Clamp(scale, .05f, 6); C = color ?? Def[kind]; dir = along.normalized; N = Mathf.Clamp(count / 20, .05f, 4); float g = Game.phys.Ground(p.x, p.z, p.y + .6f, .15f); FL = g > p.y - 25 ? g : NoFloor;
        if (kind is "levelup" or "heal" or "nova" or "dawnlight" or "sky" or "hearth" or "slam" && FL > p.y - 2) p.y = FL; Make(kind, p); S = N = 1; dir = default;
    }
    static void Make(string kind, Vector3 p)
    {
        switch (kind)
        {
            case "hit": Shine(p, C, 2.4f, 1.15f, .13f, Flash0, 1.5f); Shine(p, C, 1, 1.4f, .2f); Shine(p, White, 2.4f, .42f, .1f, Star, 1.6f); Sparks(p, C, 3.2f, 20, 9); Smoke(p, .3f, .29f, .28f, .26f, 3, .8f, .6f); break;
            case "crit": Shine(p, C, 2.2f, 2, .18f, Flash0, 1.5f); Shine(p, White, 2.2f, 1.7f, .2f, Star, 1.7f); Shine(p, C, 1.1f, .5f, .32f, RingF, 5.2f); Shine(p, C, .6f, 2.4f, .28f); Sparks(p, C, 3.8f, 46, 14, 1.25f); Sparks(p, White, 3, 12, 18, 1, .6f, cool: 0); Flash(p, C, 30, .2f); break;
            case "blood": for (int i = Cnt(20); i > 0; i--) { At(p); vel = RDir(.7f, .45f) * (R(1.5f, 6.5f) * Rt(S)); Col(C, R(.6f, 1.3f)); life = R(.45f, .95f); s0 = R(.035f, .1f) * S; s1 = s0 * .8f; drag = .8f; grav = 14; stretch = .03f; frame = Drop; floor = FL; warm = .8f; Put(alp); } Smoke(p, C.r * .9f, C.g, C.b, .42f, 4, .7f, .45f, .6f, along: 1.2f, grow: 2.2f); break;
            case "stone": Sparks(p, Hot, 2.6f, 9, 8, 1, .7f); Debris(p, C, 14, 5.5f); Smoke(p, C.r * 1.35f, C.g * 1.35f, C.b * 1.35f, .5f, 6, along: .6f); Shine(p, Hot, 1.6f, .6f, .1f, Flash0); break;
            case "ice": Shine(p, C, 1.8f, 1.4f, .2f, Flash0); Debris(p, Color.Lerp(C, White, .45f), 18, 6.5f, 1.25f, f: Shard, lit: .35f); Sparks(p, C, 2.6f, 16, 7, 1, 1.2f, 7, cool: 0); Smoke(p, .72f, .85f, .95f, .4f, 6, rise: .2f, gr: .5f); if (FL > p.y - 1.6f) Mark(6, Gnd(p), 1.3f * S, 1.8f, C, .8f); break;
            case "frostbreath": // one puff of a stream; dir points from the mouth to the ground ahead
                for (int m = Cnt(20), i = 0; i < m; i++) { At(p); vel = dir * (13 * S * R(.8f, 1.15f)) + new Vector3(R(-2.6f, 2.6f), R(-1, 1), R(-2.6f, 2.6f)); drag = .5f; floor = FL; life = R(.6f, .85f); s0 = R(.25f, .5f); s1 = R(1.7f, 2.9f); frame = Smoke0 + Random.Range(0, 3); spin = R(-2, 2); fin = .05f; if (i % 3 > 0) { col = new Color(.8f, .93f, 1, .5f); warm = .3f; Put(alp); } else { Col(C, .9f); Put(add); } }
                for (int m = Cnt(14), i = 0; i < m; i++) { At(p); vel = dir * (17 * S * R(.8f, 1.2f)) + new Vector3(R(-3.4f, 3.4f), R(-1.4f, 1.4f), R(-3.4f, 3.4f)); life = R(.4f, .65f); s0 = R(.06f, .15f); s1 = .03f; stretch = .05f; frame = Streak; floor = FL; Col(i % 2 > 0 ? White : C, 2.6f); Put(add); } break;
            case "fire": Flames(p, C, 1.5f, 14); Sparks(p, C, 3, 12, 4.5f, 1, 1.7f, -1.5f, .8f, 1, .03f); Smoke(p, .07f, .06f, .055f, .42f, 4, len: 1.4f, rise: 1.6f); Shine(p, C, 1.4f, 1.6f, .35f); break;
            case "firejet": // one puff of a jet; dir points out of the nozzle, S is how far it carries
                for (int m = Cnt(9), i = 0; i < m; i++) { At(p); pos += dir * R(0, .3f); vel = dir * (12 * S * R(.8f, 1.15f)) + new Vector3(R(-1, 1), R(-.5f, 1), R(-1, 1)); drag = .7f; grav = -1.5f; floor = FL; life = R(.42f, .62f); s0 = R(.18f, .3f); s1 = R(1, 1.6f); frame = i % 3 == 0 ? Flame0 + Random.Range(0, 2) : Smoke0 + Random.Range(0, 3); spin = R(-3, 3); fin = .03f; warm = 1; Col(i % 4 == 0 ? Hot : C, R(1.2f, 2)); Put(add); }
                for (int m = Cnt(5), i = 0; i < m; i++) { At(p); vel = dir * (15 * S * R(.7f, 1.2f)) + new Vector3(R(-2, 2), R(-1, 1.6f), R(-2, 2)); life = R(.4f, .7f); s0 = R(.04f, .09f); s1 = .02f; stretch = .05f; frame = Streak; floor = FL; warm = 1; Col(C, 3.2f); Put(add); } break;
            case "spark": Sparks(p, C, 3.4f, 16, 8); Shine(p, C, 2, .5f, .12f, Star); break;
            case "dust": DustRing(p, C.r * 1.2f, C.g * 1.2f, C.b * 1.2f, .6f, 12, 2.2f, .12f, .7f, .85f); break;
            case "levelup":
                Flash(p, C, 60, 1.1f, 18); Mark(2, Gnd(p), 2.7f * S, 2.6f, C, 1.5f); Mark(0, Gnd(p), 4.5f * S, .9f, C, 1.6f);
                for (int m = Cnt(110), i = 0; i < m; i++) { float k = i / (float)m, a = k * U.Tau * 5 + i % 2 * Mathf.PI, q = (1.15f - k * .45f) * S; At(p); pos += new Vector3(Mathf.Cos(a) * q, k * 2.6f * S, Mathf.Sin(a) * q); delay = k * .75f; vel = new Vector3(-Mathf.Sin(a) * 1.4f, 1.1f, Mathf.Cos(a) * 1.4f); drag = 1.5f; grav = -.5f; life = R(.6f, 1.1f); s0 = R(.09f, .19f) * S; s1 = .02f; Col(C, R(2, 3.6f)); frame = i % 7 > 0 ? Ember : Star; if (i % 7 == 0) s0 *= 2.4f; floor = NoFloor; Put(add); }
                Motes(p, C, 3, 60, 1.4f, h: .5f, rise: 3.6f, len: 1.2f, wait: .7f); p.y += 1.1f * S; Shine(p, C, .9f, 3.2f, .9f); Shine(p, White, 1.8f, 2.4f, .45f, Star, 1.8f);
                for (int i = 0; i < 9; i++) { At(p); pos += new Vector3(R(-.6f, .6f), 0, R(-.6f, .6f)) * S; vel.y = R(1.5f, 3.5f); life = R(.6f, 1.1f); s0 = .16f * S; s1 = .03f; stretch = .85f; frame = Streak; floor = NoFloor; Col(C, 1.4f); delay = R(0, .4f); fin = .2f; Put(add); } break;
            case "heal": Motes(p, C, 2.8f, 46, .8f, true, .6f, 1.6f, rise: 2.2f, wait: .5f); Shine(p.Up(1), C, .7f, 2.2f, .6f); break;
            case "nova":
                float rad = 5 * S, s = S; var q0 = p.Up(.6f); Mark(0, Gnd(p), rad * 1.12f, .75f, C, 1.5f); Mark(0, Gnd(p), rad * .8f, .9f, C, .8f, .1f); Mark(1, Gnd(p), rad * .42f, 1.6f, C, .9f); Dome(q0, C, 1.7f, rad, .55f); Flash(q0, C, 110, .55f, 20); S = Rt(s); Shine(q0, White, 2.4f, 2.2f, .16f, Flash0, 1.8f); Shine(q0, C, 1.4f, 3.4f, .35f);
                for (int m = Cnt(90), i = 0; i < m; i++) { At(q0); pos.y -= R(0, .4f); vel = U.Dir((i + Random.value) / m * U.Tau) * (rad * R(2.2f, 4.4f)); vel.y = R(-.3f, 2.4f); drag = 3.4f; grav = 2; life = R(.35f, .8f); s0 = R(.06f, .13f); s1 = .02f; stretch = .055f; frame = Streak; Col(C, R(2, 3.8f)); floor = FL; Put(add); }
                Motes(p, C, 2.6f, 36, rad * .55f / S, h: .4f, away: 1.5f, rise: 1.8f, wait: .25f); DustRing(p, .42f, .42f, .44f, .24f, 14, rad * 1.9f / Rt(S), size: .8f); S = s; break;
            case "death": Shine(p, C, 1.2f, 2, .4f); Motes(p, C, 2.4f, 44, .55f, h: 1.1f, rise: 1.6f, len: 1.5f, wob: .35f, wait: .4f); Sparks(p, C, 2.4f, 14, 5, cool: .4f); Smoke(p, .09f, .085f, .1f, .5f, 9, len: 1.5f, rise: .9f, rad: .4f, h: .9f); break;
            case "parry": Shine(p, C, 2.6f, 2.4f, .18f, Star, 1.5f); Shine(p, White, 2, .9f, .1f, Flash0, 1.8f); Shine(p, C, 1.2f, .4f, .3f, RingF, 6); Sparks(p, C, 4, 38, 13, 1.1f, 1.1f); Flash(p, C, 40, .22f); break;
            case "slam":
                var g = Gnd(p); float r = 3.2f * S; Mark(0, g, r * 1.25f, .7f, C, 1.1f); Mark(1, g, r * .85f, 3.2f, C, 1); DustRing(p, .36f, .33f, .29f, .55f, 26, 8, .6f, 1.35f, 1.25f); Smoke(p, .34f, .31f, .28f, .5f, 10, 1.6f, 1.2f, rise: 2.2f, rad: .9f); Debris(p, Stone, 34, 9, 1.5f, 1.1f, 1.2f); Sparks(p, C, 2.8f, 26, 11, up: .6f); Shine(p.Up(.3f), C, 1.5f, 2.6f, .16f, Flash0); Flash(p.Up(.3f), C, 50, .3f); break;
            case "pickup": Shine(p, C, 1.8f, 1, .25f, Star, 1.6f); Shine(p, C, 1.6f, .3f, .35f, RingF, 4.5f); Motes(p, C, 3, 22, .25f, swirl: 1.2f, away: .9f, rise: 2, len: .8f, stars: .3f); break;
            case "explosion":
                Flash(p, Hot, 160, .5f, 20); Shine(p, Hot, 2.2f, 3.2f, .14f, Flash0, 1.6f); Shine(p, C, .8f, 4.2f, .35f); Flames(p, C, 1.5f, 30, 1.8f, 5.5f, .4f, 2.4f, 1.15f, 1.9f); Flames(p, Hot, 1.4f, 10, 1.4f, 2, .25f, len: .7f); Sparks(p, C, 3.8f, 50, 13, 1.3f, 1.6f, up: .4f); Smoke(p, .055f, .05f, .048f, .72f, 15, 1.9f, 1.8f, 3, 2.4f, .6f); Debris(p, Stone, 14, 10, up: .9f);
                if (FL > p.y - 2) { Mark(0, Gnd(p), 3.6f * S, .5f, C, 1.6f); Mark(7, Gnd(p), 2.3f * S, 3, C, 1.3f); DustRing(p, .3f, .27f, .24f, .36f, 12, 7, size: 1.1f); } break;
            case "magic": Shine(p, C, 1.6f, 1.5f, .28f); Shine(p, C, 1.6f, .4f, .3f, RingF, 4.4f); Motes(p, C, 3, 30, .3f, swirl: 2, away: 1.8f, rise: .9f, wob: .3f, stars: .25f); Sparks(p, C, 2.8f, 12, 6, g: 2, cool: 0); break;
            default: Class(kind, p); break;
        }
    }

    // ---------------------------------------------------------------- the ribbon behind a blade
    public class Trail
    {
        const int Cap = 40, Sub = 5; struct Smp { public Vector3 b, t; public float time; public bool cut; } readonly List<Smp> s = new(); readonly Transform a, tip; readonly Mesh mesh = new(); readonly GameObject go; readonly Material mat = Mat("Trail"); public float life = .22f; bool on, cut; float sparkT; Color c; readonly List<Vector3> v = new(), uv = new(); readonly List<int> ix = new();
        public Trail(Transform b, Transform t, Color col, float sec = .22f) { a = b; tip = t; life = sec; mesh.MarkDynamic(); go = New("trail", mesh, mat); SetColor(col); trails.Add(this); }
        public void SetColor(Color col) { c = Full(col, 2.1f); mat.SetVector("_Col", c); }
        public void Start() { if (!on) on = cut = true; } public void Stop() => on = false; public void Clear() { s.Clear(); on = false; go.SetActive(false); }
        void Add(Smp p0, Smp p1, Smp p2, Smp p3, float t, float al)
        {
            Vector3 Cat(Vector3 q, Vector3 w, Vector3 e, Vector3 r) => .5f * (2 * w + (e - q) * t + (2 * q - 5 * w + 4 * e - r) * (t * t) + (3 * w - q - 3 * e + r) * (t * t * t)); float age = Mathf.Clamp01((time - Mathf.Lerp(p1.time, p2.time, t)) / life); int o = v.Count; v.Add(Cat(p0.b, p1.b, p2.b, p3.b)); v.Add(Cat(p0.t, p1.t, p2.t, p3.t)); uv.Add(new Vector3(age, 0, al)); uv.Add(new Vector3(age, 1, al)); if (o > 0) { ix.Add(o - 2); ix.Add(o - 1); ix.Add(o); ix.Add(o - 1); ix.Add(o + 1); ix.Add(o); }
        }
        public void Update(float dt)
        {
            while (s.Count > 0 && time - s[^1].time >= life) s.RemoveAt(s.Count - 1);
            if (on && dt > 0)
            {
                Vector3 b = a.position, t = tip.position; if (s.Count > 0 && (t - s[0].t).sqrMagnitude > 25) { s.Clear(); cut = true; } s.Insert(0, new Smp { b = b, t = t, time = time, cut = cut }); cut = false; if (s.Count > Cap) s.RemoveAt(Cap);
                if ((sparkT += dt) > .02f && s.Count > 1 && s[1].time > time - .1f) { sparkT = 0; At(t); vel = new Vector3(R(-.5f, .5f), R(-.2f, .8f), R(-.5f, .5f)) + (t - s[1].t) * 6; life0(); }
                void life0() { Fx.life = R(.25f, .55f); s0 = R(.04f, .09f); s1 = .01f; drag = 3; grav = 1; frame = Ember; floor = NoFloor; Col(c, 1.3f); Put(add); }
            }
            int n = s.Count; if (n < 2) { go.SetActive(false); return; } v.Clear(); uv.Clear(); ix.Clear();
            for (int i = 0; i < n - 1; i++) { if (s[i].cut) { Add(s[i], s[i], s[i], s[i], 0, 1); Add(s[i], s[i], s[i], s[i], 0, 0); Add(s[i + 1], s[i + 1], s[i + 1], s[i + 1], 0, 0); continue; } int p = i > 0 && !s[i - 1].cut ? i - 1 : i, nx = i + 2 < n && !s[i + 1].cut ? i + 2 : i + 1; for (int k = 0; k < Sub; k++) Add(s[p], s[i], s[i + 1], s[nx], k / (float)Sub, 1); }
            Add(s[n - 1], s[n - 1], s[n - 1], s[n - 1], 0, 1); mesh.Clear(); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetNormals(v); mesh.SetTriangles(ix, 0); go.SetActive(true);
        }
        public void Destroy() { trails.Remove(this); UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(mat); }
    }
    static readonly List<Trail> trails = new();

    // ---------------------------------------------------------------- things that fly
    public class Shot
    {
        static readonly Dictionary<string, Color> Colors = new() { ["arrow"] = new(.7f, .7f, .65f), ["fireball"] = Fire, ["iceshard"] = Ice, ["lumenwave"] = Cyan, ["dawnarrow"] = Cyan, ["rock"] = Stone, ["web"] = new(.85f, .9f, .92f), ["planet"] = new(.4f, .1f, 1) }; static readonly Dictionary<string, float> Steps = new() { ["arrow"] = .12f, ["fireball"] = .085f, ["iceshard"] = .09f, ["lumenwave"] = .055f, ["dawnarrow"] = .07f, ["rock"] = .13f, ["web"] = .16f, ["planet"] = .1f };
        public readonly GameObject go; readonly Transform spinner; readonly string kind; readonly Color c; readonly float sc; Vector3 last; float acc, age; Lamp lamp; Material own; public readonly int net;
        public Shot(string k, Vector3 p, Color? color = null, float scale = 1)
        {
            kind = k; c = color ?? Colors[k]; sc = scale; go = new GameObject(k); go.transform.SetParent(root); go.transform.position = last = p; go.transform.localScale = Vector3.one * scale; spinner = new GameObject("spin").transform; spinner.SetParent(go.transform, false); var mesh = k == "iceshard" ? Icicle() : k is "web" or "planet" ? Prop.Ball : FxMesh(k); GameObject Piece(Material m) => New(k, mesh, m, spinner);
            if (k is "arrow" or "rock") { var g = Piece(PropMat(k)); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = true; }
            else if (k == "lumenwave") { own = Mat("Wave"); own.SetVector("_Col", Full(c, 2.1f)); Piece(own).transform.localRotation = Quaternion.Euler(0, 0, -.12f * Mathf.Rad2Deg); foreach (var (a, s, z) in new[] { (.5f, .72f, -.12f), (-.75f, .6f, -.2f) }) { var t = Piece(own).transform; t.SetLocalPositionAndRotation(new Vector3(0, 0, z), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg)); t.localScale = Vector3.one * s; } }
            else if (k == "dawnarrow") { own = new Material(PropMat(k)); own.SetColor("_Color", Color.black); own.SetColor("_Emission", Color.Lerp(Full(c, 2.6f), new Color(2.4f, 2.4f, 2.4f), .3f).gamma); Piece(own); }
            else if (k == "iceshard") { own = new Material(PropMat("rock")); own.SetColor("_Color", new Color(.75f, .93f, 1)); own.SetColor("_Emission", color is { } dye ? (dye * 1.8f).gamma : new Color(.45f, 1.3f, 2)); Piece(own); }
            else if (k is "web" or "planet") { own = Mat("Big"); own.SetInt("_Mode", k == "web" ? 15 : 10); own.SetVector("_Col", c * .7f); own.SetFloat("_ZWrite", 1); own.renderQueue = 2900; Prop.Paint(own, Random.Range(0, 4)); Piece(own).transform.localScale = Vector3.one * (k == "web" ? .13f : .3f); }
            else { own = Mat("Ball"); own.SetVector("_Col", c * 3); own.SetInt("_ZWrite", 1); Piece(own); }
            shots.Add(this); if (k is not ("arrow" or "rock" or "iceshard" or "web")) { lamp = lights.Find(l => l.owner == null && l.l.intensity < 2); if (lamp != null) lamp.owner = this; } if (Net.rec) net = Net.Shot(this, k, p, color, scale);
        }
        public void MoveTo(Vector3 p) { var d = p - go.transform.position; go.transform.position = p; if (d.sqrMagnitude > 1e-8f) go.transform.rotation = Quaternion.LookRotation(d); }
        public void Destroy() { if (net != 0) Net.ShotEnd(net); shots.Remove(this); if (lamp != null) { lamp.owner = null; lamp.k = lamp.l.intensity = 0; } UnityEngine.Object.Destroy(go); if (own) UnityEngine.Object.Destroy(own); }
        public void Update(float dt)
        {
            age += dt; var here = go.transform.position; if (lamp != null) { lamp.l.color = Full(c).gamma; lamp.l.range = 12; lamp.l.transform.position = here; lamp.l.intensity = 8 * Mathf.Min(sc, 5) * (.9f + .1f * Mathf.Sin(time * 31)); }
            if (kind == "rock") spinner.Rotate(dt * 286, dt * 132, 0, Space.Self); else if (kind is "arrow" or "dawnarrow" or "iceshard") spinner.Rotate(0, 0, dt * 515, Space.Self);
            float L = Vector3.Distance(here, last); if (L > 15) { last = here; return; } float step = Steps[kind]; acc += L; int n = Mathf.Min(30, (int)(acc / step)); acc -= n * step; if (acc > step) acc = 0; float sp = dt > 0 ? L / dt : 0; var d = L > 0 ? (here - last) / L : Vector3.zero; Vector3 J(float q) => new(R(-q, q), R(-q, q), R(-q, q));
            for (int i = 0; i < n; i++)
            {
                At(Vector3.Lerp(last, here, (i + Random.value) / n)); floor = NoFloor;
                switch (kind)
                {
                    case "fireball":
                        pos += J(.09f) * sc; vel = d * (sp * .18f) + J(.35f); vel.y += .3f; drag = 2; grav = -1.2f; life = R(.22f, .5f); s0 = R(.42f, .62f) * sc; s1 = s0 * .45f; frame = Smoke0 + Random.Range(0, 3); spin = R(-3, 3); warm = 1; Col(c, R(1.3f, 2.4f)); Put(add);
                        if (i % 3 == 0) { frame = Streak; stretch = .05f; s0 = .05f * sc; s1 = .01f; life = R(.4f, .9f); vel += J(1.4f); Col(c, 3.5f); Put(add); } if (i % 4 == 0) { stretch = 0; frame = Smoke0 + Random.Range(0, 3); col = new Color(.07f, .06f, .055f, .32f); life = R(.6f, 1); s0 = .3f * sc; s1 = .85f * sc; fin = .25f; Put(alp); } break;
                    case "iceshard": pos += J(.07f); vel = J(.35f); life = R(.35f, .8f); s0 = R(.08f, .2f) * sc; s1 = .01f; frame = i % 4 > 0 ? Ember : Star; grav = 1.5f; Col(c, R(1.4f, 3)); Put(add); if (i % 2 == 0) { col = new Color(.72f, .86f, 1, .34f); life = R(.35f, .7f); s0 = .3f * sc; s1 = .75f * sc; frame = Smoke0 + Random.Range(0, 3); warm = .8f; Put(alp); } break;
                    case "lumenwave": float s = R(-1, 1) * 1.15f * sc, back = Mathf.Abs(s) * .45f; pos += new Vector3(d.z * s - d.x * back, R(-.12f, .12f) * sc + s * .1f, -d.x * s - d.z * back); vel = d * (sp * .22f) + J(.35f); vel.y += .15f; drag = 2.4f; life = R(.25f, .6f); bool st = i % 6 == 0; frame = st ? Star : Streak; stretch = st ? 0 : .07f; s0 = (st ? .3f : R(.05f, .1f)) * sc; s1 = .02f; Col(c, R(1.8f, 3.4f)); Put(add); break;
                    case "dawnarrow": float a = age * 26 + i * .5f, q = .16f * sc; pos += new Vector3(Mathf.Cos(a) * q * d.z, Mathf.Sin(a) * q, -Mathf.Cos(a) * q * d.x); vel = J(.35f); life = R(.35f, .75f); s0 = R(.12f, .24f) * sc; s1 = .01f; frame = i % 5 > 0 ? Ember : Star; Col(c, R(1.8f, 3.4f)); Put(add); break;
                    case "rock": pos += J(.2f) * sc; col = new Color(.34f, .31f, .27f, .2f); life = R(.4f, .8f); s0 = .4f * sc; s1 = 1.1f * sc; frame = Smoke0 + Random.Range(0, 3); warm = 1; fin = .1f; Put(alp); break;
                    default: col = new Color(.8f, .82f, .85f, .07f); life = .22f; s0 = .1f; s1 = .18f; frame = Glow; warm = 1; Put(alp); break;
                }
            }
            if (kind == "fireball") { At(here); floor = NoFloor; life = Mathf.Max(dt * 1.6f, .03f); s0 = s1 = 1.5f * sc; frame = Glow; Col(c, 1.1f); Put(add); } last = here;
        }
    }
    static readonly List<Shot> shots = new(); static Mesh icicle;
    /** A long crystal with three small ones around it, pointing along +Z. */
    static Mesh Icicle()
    {
        if (icicle) return icicle; var v = new List<Vector3>(); var c = new List<Color>(); var ix = new List<int>();
        void Add(float len, float r, Vector3 at, float yaw) { var q = Quaternion.Euler(0, yaw, 0); for (int i = 0; i < 6; i++) { Vector3 P(int k) => new(Mathf.Cos(k * U.Tau / 6) * r, Mathf.Sin(k * U.Tau / 6) * r, -len * .15f); foreach (var p in new[] { P(i), P(i + 1), new Vector3(0, 0, len * .6f), P(i + 1), P(i), new Vector3(0, 0, -len * .4f) }) { ix.Add(v.Count); v.Add(q * p + at); c.Add(Color.white); } } }
        Add(.95f, .13f, Vector3.zero, 0); Add(.5f, .075f, new Vector3(.09f, .03f, -.18f), 12); Add(.42f, .065f, new Vector3(-.08f, .05f, -.2f), -15); Add(.36f, .055f, new Vector3(.01f, -.09f, -.22f), 5); icicle = new Mesh(); icicle.SetVertices(v); icicle.SetColors(c); icicle.SetTriangles(ix, 0); icicle.RecalculateNormals(); return icicle;
    }

    // ---------------------------------------------------------------- numbers
    const string Glyphs = "0123456789+-!.,%ABCDEFGHIJKLMNOPQRSTUVWXYZ"; static readonly float[] Wide = { .543f, .391f, .489f, .488f, .506f, .470f, .505f, .437f, .525f, .505f, .544f, .311f, .310f, .275f, .275f, .671f, .584f, .583f, .553f, .638f, .557f, .522f, .619f, .695f, .359f, .467f, .626f, .532f, .775f, .642f, .628f, .543f, .628f, .612f, .505f, .531f, .638f, .587f, .849f, .620f, .565f, .535f };
    public static void Number(Vector3 p, float amount, bool crit = false) => Text(p, Mathf.Max(0, Mathf.RoundToInt(amount)) + (crit ? "!" : ""), crit ? new Color(1.5f, .62f, .08f) : new Color(1, .96f, .88f), crit ? .86f : .56f, crit);
    public static void Hurt(Vector3 p, float amount) => Text(p, "-" + Mathf.RoundToInt(amount), new Color(1, .1f, .07f)); public static void Healed(Vector3 p, float amount) => Text(p, "+" + Mathf.Max(1, Mathf.RoundToInt(amount)), new Color(.22f, 1, .38f));
    public static void Text(Vector3 p, string t, Color c, float size = .45f, bool crit = false)
    { if (Net.rec) Net.Text(p, t, c);
        t = t.ToUpperInvariant(); float W(char ch) { int i = Glyphs.IndexOf(ch); return i < 0 ? .3f : Wide[i]; } float w = 0, sec = crit ? 1.25f : .95f; foreach (var ch in t) w += W(ch); side = -side; float drift = side * R(.15f, .55f), x = -w / 2; p += new Vector3(R(-.25f, .25f), R(-.05f, .25f), R(-.25f, .25f));
        foreach (var ch in t) { float a = W(ch); int g = Glyphs.IndexOf(ch); if (g >= 0) { numData[numHead] = new Num { a0 = new(p.x, p.y, p.z, time), a1 = new(x + a / 2, size, g, sec), a2 = new(c.r, c.g, c.b, crit ? 1 : 0), a3 = new(drift, 0, 0, 0) }; numHead = (numHead + 1) % numData.Length; numDirty = true; } x += a; } numUntil = Mathf.Max(numUntil, time + sec);
    }

    // ---------------------------------------------------------------- shake
    struct Shk { public float a, t, d, s; } static readonly List<Shk> shakes = new(); public static Vector3 shake;
    public static void Shake(float amount, float sec = .3f) { if (Net.rec) Net.Shake(amount, sec); if (shakes.Count > 7) shakes.RemoveAt(0); shakes.Add(new Shk { a = Mathf.Min(amount, 1.2f), d = sec, s = Random.value * 100 }); }
    static void Shaking(float dt) { var v = Vector3.zero; for (int i = shakes.Count - 1; i >= 0; i--) { var s = shakes[i]; s.t += dt; if (s.t >= s.d) { shakes.RemoveAt(i); continue; } shakes[i] = s; float k = 1 - s.t / s.d, e = s.a * .42f * k * k * 2, f = s.t * 17 + s.s; v += new Vector3(Mathf.PerlinNoise(f, 1.3f) - .5f, Mathf.PerlinNoise(f, 7.7f) - .5f, Mathf.PerlinNoise(f, 13.1f) - .5f) * e; } shake = Game.settings.shake ? v : Vector3.zero; }

    // ---------------------------------------------------------------- beacons
    public class Beacon
    {
        static Mesh beam; readonly Material mat = Mat("Beam"); readonly GameObject go; readonly Vector3 p; readonly Color c; readonly Decal rune; bool on; float k = .18f, h = 3, acc, ra = .25f;
        public Beacon(Vector3 at, Color col) { p = at; c = col; if (!beam) beam = Tube(new Vector2(.62f, .42f), new Vector2(.2f, .16f)); go = New("beacon", beam, mat); go.transform.position = p; mat.SetVector("_Col", c * 1.7f); rune = Mark(2, p, 1.7f, 1, c, 1.2f); rune.loop = true; rune.mat.SetFloat("_T", .4f); beacons.Add(this); }
        public void Light(bool b) { if (b && !on) { Burst("pickup", p.Up(1.2f), c, 1.8f); Mark(0, p, 4, .9f, c, 1.5f); Flash(p, c, 40, .8f); } on = b; }
        public void Update(float dt)
        {
            k = U.Damp(k, on ? 1 : .2f, 3, dt); h = U.Damp(h, on ? 13 : 3, 3, dt); ra = U.Damp(ra, on ? 1 : .3f, 3, dt); mat.SetFloat("_K", k); go.transform.localScale = new Vector3(1, h, 1); rune.mat.SetFloat("_Amount", ra * (.88f + .12f * Mathf.Sin(time * 2))); if (!Game.cam || (Game.cam.transform.position - p).sqrMagnitude > 4900) return;
            for (acc += dt * (on ? 16 : 4); acc > 1; acc--) { float a = Random.value * U.Tau; At(p + U.Dir(a) * R(.3f, 1.5f) + Vector3.up * .05f); vel = U.Right(a) * .5f; vel.y = R(.5f, 1.4f); life = R(1.2f, 2.4f); s0 = R(.04f, .1f); s1 = .02f; drag = .4f; grav = -.2f; turb = .15f; fin = .15f; frame = Ember; floor = NoFloor; Col(c, 2.6f); Put(add); }
        }
    }
    static readonly List<Beacon> beacons = new();

    /** Drops everything that is under way, when the world starts over. */
    public static void Clear() { foreach (var s in shots.ToArray()) s.Destroy(); foreach (var t in trails) t.Clear(); foreach (var d in decals) if (!d.loop) d.Off(); foreach (var s in shells) { s.on = false; s.go.SetActive(false); } foreach (var l in lights) l.l.intensity = 0; foreach (var s in slabs) { s.t = s.sec; s.go.SetActive(false); } shakes.Clear(); shake = default; }
    /** Moves everything on; called late in the frame, when bones and camera are in place. */
    public static void Update(float dt)
    {
        time += dt; Shader.SetGlobalFloat("_FxTime", time); Shaking(dt); Slabs(dt); foreach (var t in trails) t.Update(dt); for (int i = shots.Count - 1; i >= 0; i--) shots[i].Update(dt); foreach (var b in beacons) b.Update(dt); foreach (var d in decals) d.Update(dt);
        foreach (var s in shells) if (s.on) { float t = (time - s.t0) / s.dur; s.on = t < 1; s.go.SetActive(s.on); s.go.transform.localScale = Vector3.one * (2 * s.r * (.12f + .88f * (1 - Mathf.Pow(Mathf.Max(0, 1 - t), 2.6f)))); s.mat.SetFloat("_T", t); }
        foreach (var l in lights) if (l.owner == null && l.l.intensity > 0) { float t = (time - l.t0) / l.dur; l.l.intensity = t >= 1 ? 0 : l.k * (1 - t) * (1 - t); }
        alp.Draw(); add.Draw(); Graphics.RenderPrimitives(new RenderParams(ambient) { worldBounds = Everywhere }, MeshTopology.Triangles, 6, seeds.count); if (numDirty) { nums.SetData(numData); numDirty = false; } if (time < numUntil) Graphics.RenderPrimitives(new RenderParams(numMat) { worldBounds = Everywhere }, MeshTopology.Triangles, 6, numData.Length);
    }
}
