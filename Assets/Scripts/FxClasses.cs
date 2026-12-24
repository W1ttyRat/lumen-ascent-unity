// The light and dust that belong to one class only: bursts for their abilities and blows, and what plays around the hero all the time.
using System; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;
public static partial class Fx
{
    /** One small light: 0 an ember, 1 a star, 2 a soft glow, 3 a streak. */
    public static void Wisp(Vector3 p, Vector3 v, Color c, float k, float size, float sec, int look = 0, float wob = 0, float g = 0)
    {
        At(p); vel = v; Col(c, k); life = sec; s0 = size; s1 = look == 2 ? size * 1.3f : size * .2f; turb = wob; grav = g; drag = .6f; fin = .15f; frame = look == 1 ? Star : look == 2 ? Glow : look == 3 ? Streak : Ember; if (look == 3) stretch = .08f; floor = NoFloor; Put(add);
    }
    /** A puff of dust with a few chips of stone, under a heavy foot. */
    public static void Step(Vector3 p, float k) { S = 1; N = 1; dir = default; FL = p.y; Smoke(p, .34f, .31f, .27f, .3f * k, 3, .7f, .7f, 1.1f, .4f, .15f, .05f); Debris(p, Stone, 3 * k, 2.4f, .5f, 1.2f, .6f); FL = NoFloor; }
    /** Straight lights that shoot up from a circle. */
    static void Pillars(Vector3 p, Color c, float k, float n, float rad, float up, float sec, float wait) { for (int i = Cnt(n); i > 0; i--) { At(p); pos += U.Dir(Random.value * U.Tau) * (rad * S * Rt(Random.value)); vel.y = up * R(.6f, 1.2f); life = sec * R(.6f, 1.1f); s0 = R(.05f, .13f) * Rt(S); s1 = .02f; drag = .8f; stretch = .22f; frame = Streak; floor = NoFloor; Col(c, k * R(.6f, 1.3f)); delay = R(0, wait); fin = .12f; Put(add); } }
    // ---------------------------------------------------------------- standing stones that break out of the ground, and sink again
    static Material rough; class Slab { public GameObject go; public Material mat, vein, rock, ice; public float t, h, sec; } static readonly List<Slab> slabs = new(); static Mesh slab;
    /** One rough stone: six uneven sides and a slanted top. */
    static Mesh SlabMesh()
    {
        if (slab) return slab; const int n = 11, rows = 6; var v = new List<Vector3>(); var c = new List<Color>(); var ix = new List<int>(); var veins = new List<int>(); float N(int i, int r) => Mathf.PerlinNoise(i % n * .83f + 3.1f, r * .71f + 7.7f); float[] wide = { .33f, .31f, .27f, .24f, .17f, .07f }, high = { -.25f, .12f, .4f, .64f, .84f, 1 };
        Vector3 P(int i, int r) { float a = i % n * U.Tau / n + (N(i, r) - .5f) * .5f, w = wide[r] * (.7f + .62f * N(i + 5, r)); return new Vector3(Mathf.Sin(a) * w + r * r * .004f, high[r] + (N(i, r + 9) - .5f) * (r is 0 ? 0 : .13f), Mathf.Cos(a) * w * .78f); }
        void Tri(List<int> to, Vector3 a, Vector3 b, Vector3 d) { foreach (var q in new[] { a, b, d }) { to.Add(v.Count); v.Add(q); c.Add(Color.white); } } for (int i = 0; i < n; i++) { for (int r = 0; r < rows - 1; r++) { Tri(ix, P(i, r), P(i + 1, r), P(i, r + 1)); Tri(ix, P(i + 1, r), P(i + 1, r + 1), P(i, r + 1)); } Tri(ix, P(i, rows - 1), P(i + 1, rows - 1), new Vector3(.1f, 1.01f, 0)); }
        for (int i = 0; i < n; i += 2) for (int r = 0, k = i; r < rows - 1; r++) { int to = k + (N(k, r + 3) > .5f ? 1 : 0); Vector3 a = P(k, r) * 1.015f, b = P(to, r + 1) * 1.015f, side = Vector3.Cross(b - a, (a + b).Y(0)).normalized * (.011f * (1.3f - r * .2f)); Tri(veins, a - side, a + side, b); Tri(veins, b, a + side, a - side); k = to; } // seams of light that wander up along the edges
        slab = new Mesh { subMeshCount = 2 }; slab.SetVertices(v); slab.SetColors(c); slab.SetTriangles(ix, 0); slab.SetTriangles(veins, 1); slab.RecalculateNormals(); slab.RecalculateBounds(); return slab;
    }
    /** Four rough stones in one mesh, for the spikes of enemies. */
    public static Mesh Cluster()
    {
        var one = SlabMesh(); var at = new[] { Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(.9f, 1, .9f)), Matrix4x4.TRS(new Vector3(.24f, 0, .1f), Quaternion.Euler(6, 70, -21), new Vector3(.62f, .66f, .62f)), Matrix4x4.TRS(new Vector3(-.2f, 0, .18f), Quaternion.Euler(10, 150, 19), new Vector3(.62f, .74f, .62f)), Matrix4x4.TRS(new Vector3(.02f, 0, -.26f), Quaternion.Euler(-14, 220, 6), new Vector3(.55f, .54f, .55f)) };
        Mesh Part(int sub) { var m = new Mesh(); m.CombineMeshes(Array.ConvertAll(at, x => new CombineInstance { mesh = one, subMeshIndex = sub, transform = x })); return m; }
        var all = new Mesh(); all.CombineMeshes(new[] { new CombineInstance { mesh = Part(0) }, new CombineInstance { mesh = Part(1) } }, false, false); all.RecalculateBounds(); return all;
    }
    /** @returns the stone and the light in its seams */
    public static Material[] StoneLook(Color stone, Color glow, bool crystal) { var body = new Material(crystal ? PropMat("rock") : Rough()); body.SetColor("_Color", stone); body.SetColor("_Emission", glow * (crystal ? .22f : .02f)); var vein = new Material(PropMat("rock")); vein.SetColor("_Color", Color.black); vein.SetColor("_Emission", glow); return new[] { body, vein }; }
    static Material Rough() { if (!rough) rough = Array.Find(Resources.Load<PropLibrary>("Kit10").props, p => p.name == "trim").material; return rough; }
    /** A stone h metres tall breaks out of the ground at p after wait and stays for sec. lean: which way it tilts. glow: the light in it. ice: a crystal instead. */
    public static GameObject Rise(Vector3 p, float h, Vector3 lean, float sec, float wait, Color glow, bool ice = false)
    {
        var s = slabs.Find(x => x.t >= x.sec); if (s == null) { if (slabs.Count > 110) return null; var mat = new Material(Rough()); slabs.Add(s = new Slab { go = New("slab", SlabMesh(), mat), mat = mat, rock = mat, ice = new Material(PropMat("rock")), vein = new Material(PropMat("rock")) }); var r = s.go.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
        s.t = -wait; s.h = h; s.sec = sec; s.go.transform.SetPositionAndRotation(p.Y(Game.phys.Ground(p.x, p.z, p.y + 1.5f, .1f)), Quaternion.FromToRotation(Vector3.up, Vector3.up + lean) * Quaternion.Euler(0, R(0, 360), 0)); s.mat = ice ? s.ice : s.rock; s.vein.SetColor("_Color", Color.black); s.vein.SetColor("_Emission", Full(glow, ice ? 1.6f : 3.2f)); s.go.GetComponent<MeshRenderer>().sharedMaterials = new[] { s.mat, s.vein }; s.mat.SetColor("_Color", ice ? new Color(.7f, .92f, 1) : new Color(.95f, .9f, .85f) * R(.8f, 1.15f)); s.mat.SetColor("_Emission", glow * (ice ? .35f : .02f)); s.go.SetActive(false); return s.go;
    }
    static void Slabs(float dt) { foreach (var s in slabs) { if (s.t >= s.sec) continue; s.t += dt; if (s.t < 0) continue; if (s.t >= s.sec) { s.go.SetActive(false); continue; } float k = s.t < .16f ? 1.12f * Mathf.Sin(s.t / .16f * 1.35f) : s.t < .3f ? Mathf.Lerp(1.09f, 1, (s.t - .16f) / .14f) : Mathf.Clamp01((s.sec - s.t) / .45f); s.go.SetActive(true); s.go.transform.localScale = new Vector3(s.h * .8f, Mathf.Max(.02f, s.h * k), s.h * .8f); } }
    /** Stones in a circle, leaning outwards. */
    static void StoneRing(Vector3 g, float n, float r, float h, float sec, float wait, float lean = .5f, bool ice = false) { float turn = Random.value * U.Tau; for (int i = 0; i < n; i++) { var d = U.Dir(turn + (i + R(-.25f, .25f)) * U.Tau / n); Rise(g + d * (r * R(.88f, 1.12f)), h * R(.65f, 1.2f), d * (lean * R(.6f, 1.3f)), sec * R(.85f, 1.1f), wait + R(0, .05f), C, ice); } }
    static void Class(string kind, Vector3 p)
    {
        var g = Gnd(p); switch (kind)
        {
            // ---- what a blow leaves
            case "chips": Debris(p, Stone, 8, 6, .8f, .9f, .7f); Smoke(p, .33f, .3f, .26f, .32f, 3, .7f, .6f); Sparks(p, Hot, 2.4f, 5, 7); break;
            case "stars": Shine(p, White, 2, .7f, .16f, Star, 1.8f); for (int i = Cnt(12); i > 0; i--) { At(p); vel = RDir(.9f, .2f) * (R(2, 6.5f) * Rt(S)); Col(U.Chance(.25f) ? White : C, R(1.8f, 3.4f)); life = R(.35f, .85f); s0 = R(.09f, .24f) * Rt(S); s1 = .02f; drag = 2.6f; frame = Star; spin = R(-3, 3); floor = NoFloor; Put(add); } break;
            case "embers": Motes(p, C, 2.8f, 12, .3f, h: .3f, swirl: 1.4f, away: 1.2f, rise: 1.4f, wob: .3f, stars: .05f); Shine(p, C, .9f, 1.1f, .3f); break;
            // ---- what an elemental weapon does to the ground with its big blows
            case "blaze": { float s = S; Make("explosion", p); S = s; for (int i = Cnt(26); i > 0; i--) { var q = g + U.Dir(Random.value * U.Tau) * (2.1f * s * Rt(Random.value)); At(q.Up(.12f)); delay = R(.1f, 1.7f); vel = new Vector3(R(-.2f, .2f), R(.9f, 1.9f), R(-.2f, .2f)); Col(C, R(1, 1.7f)); life = R(.35f, .7f); s0 = R(.28f, .55f) * Rt(s); s1 = s0 * .5f; grav = -1; frame = Flame0 + Random.Range(0, 2); rot = R(-.3f, .3f); warm = 1; floor = NoFloor; fin = .15f; Put(add); if (i % 2 == 0) Wisp(q, Vector3.up * R(1, 2.4f), Hot, 2.2f, .06f, R(.7f, 1.5f), 0, .5f); } break; }
            case "rime": { float s = S; Make("ice", p); S = s; StoneRing(g, 6, .5f * s, 1.05f * Rt(s), 1.5f, 0, .45f, true); StoneRing(g, 9, 1.25f * s, .7f * Rt(s), 1.3f, .06f, .7f, true); Mark(6, g, 2.2f * s, 2.4f, C, 1); DustRing(p.Y(g.y + .1f), .74f, .86f, .95f, .3f, 12, 5, .4f, .9f); Flash(p, C, 26, .35f, 12); break; }
            case "storm":
                { float s = S; Flash(p, C, 90, .22f, 18); Shine(p, White, 2.6f, 1.5f, .12f, Flash0, 1.7f); Mark(1, g, 1.7f * s, 1.6f, C, 1.5f); Sparks(p, C, 4, 46, 15, 1.1f, .9f, 9, .5f, 0); DustRing(p.Y(g.y + .1f), .36f, .36f, .4f, .3f, 12, 6, .4f, .9f); if (Game.foes != null) { Game.foes.Bolt(g + new Vector3(R(-1.5f, 1.5f), 9, R(-1.5f, 1.5f)), g.Up(.1f)); float turn = Random.value * U.Tau; for (int i = 0; i < 4; i++) Game.foes.Bolt(g.Up(.25f), g + U.Dir(turn + i * U.Tau / 4 + R(-.4f, .4f)) * (R(1.3f, 2.4f) * s) + Vector3.up * .15f); } S = s; break; }
            // ---- a heavy blow that was held: what gathers with each stage, and what each class lets go
            case "gather":
                Mark(0, g, 2.6f * S, .45f, C, 1.6f); Flash(p.Up(1), C, 20 * S, .3f, 10); for (int i = Cnt(44); i > 0; i--) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * .8f; At(p.Up(.9f) + d * (2.6f * S)); vel = -d * (6.5f * S) + Vector3.Cross(d, Vector3.up) * 3; Col(U.Chance(.2f) ? White : C, R(1.8f, 3.4f)); life = R(.22f, .4f); s0 = R(.06f, .13f); s1 = .02f; stretch = .06f; frame = Streak; floor = NoFloor; Put(add); } Pillars(g, C, 2, 16 * S, 1, 5, .6f, .15f); DustRing(p, .4f, .37f, .32f, .3f, 12 * S, 4, .4f, .7f); break;
            case "sunfall":
                Mark(1, g, 2.3f * S, 2.6f, C, 1.3f); Mark(0, g, 3.8f * S, .5f, C, 1.6f); Flash(p.Up(.6f), C, 44 * S, .35f, 18); Shine(p.Up(.5f), White, 2.2f, 2.4f, .16f, Star, 1.8f); Shine(p.Up(.4f), C, 1.6f, 2.8f, .22f, Flash0); Sparks(p.Up(.3f), C, 3.6f, 46, 13, 1.2f, 1.2f, up: .7f); Pillars(g, C, 2.6f, 30, 1.5f, 8, .6f, .15f); DustRing(p, .4f, .37f, .33f, .4f, 20, 8, .5f, 1.1f); Debris(p, Stone, 16, 8, 1, 1.1f); break;
            case "upheaval": StoneRing(g, 2, .45f * S, 1.5f * S, 1.1f, 0, .35f); Mark(1, g, 1.3f * S, 2.2f, C, 1.1f); Debris(p, Stone, 16, 7, 1.2f, 1.3f); Smoke(p, .33f, .3f, .26f, .45f, 6, 1.1f, 1, rise: 1.8f, rad: .5f); Sparks(p, C, 2.4f, 8, 7, up: .8f); break;
            case "starburst": Flash(p, C, 50 * S, .4f, 16); Shine(p, White, 2.2f, 1.6f, .2f, Star, 2.4f); Shine(p, C, 1.8f, .5f, .35f, RingF, 7); Shine(p, C, 1.2f, 2.6f, .3f); Motes(p, C, 3, 44, .4f, swirl: 4.5f, away: 3, rise: .8f, wob: .4f, stars: .6f); Mark(0, g, 2.6f * S, .5f, C, 1.2f); Pillars(g, C, 2, 14, 1.2f, 6, .6f, .2f); break;
            case "ward": At(p); Col(Stone, R(.8f, 1.2f)); life = .3f; s0 = .17f; s1 = .1f; frame = Chunk; spin = 3; floor = NoFloor; warm = 1; Put(alp); Wisp(p, Vector3.up * .3f, C, 1.5f, .09f, .4f); break;
            // ---- Dawnblade
            case "aegis": Dome(p, C, 1.3f, 1.9f * S, .8f); Flash(p, C, 34, .6f, 14); Mark(2, g, 2.3f * S, 2.2f, C, 1.3f); Mark(0, g, 3 * S, .6f, C, 1.3f); Pillars(g, C, 2.4f, 34, 1.3f, 6, .9f, .4f); for (int m = Cnt(48), i = 0; i < m; i++) { float a = i * U.Tau / m * 2, y = i / (float)m; At(p + new Vector3(Mathf.Cos(a) * 1.05f, y * 2 - .9f, Mathf.Sin(a) * 1.05f)); vel = new Vector3(-Mathf.Sin(a), .3f, Mathf.Cos(a)) * 1.6f; Col(C, R(2, 3.4f)); life = R(.6f, 1); s0 = R(.08f, .16f); s1 = .02f; delay = y * .35f; frame = i % 6 == 0 ? Star : Ember; floor = NoFloor; Put(add); } break;
            case "loosed": Shine(p, White, 2.4f, .9f, .14f, Flash0, 1.8f); Shine(p, C, 1.8f, .4f, .32f, RingF, 8); Flash(p, C, 40, .3f, 14); Sparks(p, C, 3.6f, 34, 14, 1.1f, .9f, 3, cool: 0); Mark(0, g, 2.4f * S, .4f, C, 1.2f); DustRing(p.Y(g.y + .1f), .4f, .38f, .34f, .3f, 12, 5, .3f, .8f); break;
            // ---- Stoneheart
            case "shout":
                Flash(p, C, 26, .5f, 18); for (int i = 0; i < 3; i++) { Mark(0, g, 5.4f * S * (1 + i * .22f), .7f, C, 1.5f - i * .35f, i * .13f); At(p); Col(C, 1.4f); life = .5f; s0 = .6f * S; s1 = 6.5f * S; frame = RingF; delay = i * .11f; floor = NoFloor; Put(add); } DustRing(p, .4f, .36f, .3f, .4f, 26, 11, .5f, 1.1f); Debris(g.Up(.1f), Stone, 26, 5, .9f, 2.4f, .8f); Pillars(g, C, 1.8f, 16, 3, 5, .7f, .25f); break;
            case "quake":
                StoneRing(g, 7, 1.5f * S, 1.7f * Rt(S), 2.4f, 0, .7f); StoneRing(g, 11, 3 * S, 1.25f * Rt(S), 2, .1f, .55f); StoneRing(g, 14, 4.5f * S, .7f * Rt(S), 1.6f, .2f, .4f); Mark(0, g, 4.3f * S, .6f, C, 1.6f); Mark(1, g, 2.9f * S, 4, C, 1.3f); Flash(p.Up(.4f), C, 38, .4f, 20); Shine(p.Up(.3f), C, 1.6f, 3, .16f, Flash0); DustRing(p, .38f, .34f, .29f, .6f, 34, 10, .6f, 1.5f, 1.4f); Smoke(p, .32f, .29f, .25f, .55f, 14, 1.8f, 1.4f, rise: 3, rad: 1.2f); Debris(p, Stone, 54, 11, 1.7f, 1.3f, 1.3f);
                { float s = S, turn = Random.value * U.Tau; var d0 = dir; for (int k = 0; k < 7; k++) { var way = U.Dir(turn + k * U.Tau / 7 + R(-.2f, .2f)); for (int j = 1; j < 6; j++) { var q = g + way * (j * .72f * s) + U.Dir(j * 9 + k) * .16f; At(q.Up(.1f)); delay = j * .045f; vel = Vector3.up * R(2.5f, 6); Col(C, 2.6f); life = R(.35f, .7f); s0 = .16f; s1 = .03f; stretch = .1f; grav = 6; frame = Streak; floor = NoFloor; Put(add); At(q.Up(.1f)); delay = j * .045f; vel = way * 1.5f + Vector3.up * R(3, 6.5f); Col(Stone, R(.6f, 1.2f)); life = R(.7f, 1.1f); s0 = R(.14f, .3f); s1 = s0 * .8f; grav = 15; spin = R(-9, 9); frame = Chunk; floor = FL; warm = 1; Put(alp); } } dir = d0; } break;
            case "hearth": Mark(2, g, 5 * S, 2.2f, C, .8f); Mark(0, g, 5.4f * S, .8f, C, .7f); Flash(p, C, 22, .7f, 16); for (int m = Cnt(34), i = 0; i < m; i++) { At(g + U.Dir(i * U.Tau / m) * (4.8f * S)); vel.y = R(4, 7.5f); Col(Stone, R(.7f, 1.3f)); life = R(.8f, 1.1f); s0 = R(.16f, .34f); s1 = s0 * .8f; grav = 13; spin = R(-6, 6); frame = Chunk; floor = FL; warm = 1; delay = R(0, .15f); Put(alp); } Pillars(g, C, 2, 40, 4.6f, 3.4f, 1, .4f); break;
            // ---- Starweaver
            case "sky": Mark(2, g, 3.4f * S, 2.8f, C, 1.6f); Mark(2, g, 1.9f * S, 2.8f, White, .7f, .1f); Pillars(g, C, 2.4f, 46, 2.6f, 11, 1, 1.2f); Flash(p, C, 34, 1, 18); for (int i = Cnt(40); i > 0; i--) { At(p); var d = U.Dir(Random.value * U.Tau); pos += d * R(.6f, 2.6f) * S + Vector3.up * R(0, 2.6f); vel = new Vector3(-d.z, .3f, d.x) * 2; Col(U.Chance(.3f) ? White : C, R(1.5f, 3)); life = R(.9f, 1.8f); s0 = R(.1f, .3f); s1 = .02f; frame = Star; fin = .3f; delay = R(0, .6f); floor = NoFloor; Put(add); } break;
            case "warp": Shine(p, White, 2, .5f, .22f, Star, 4); Shine(p, C, 1.6f, 2.8f, .3f, RingF, .1f); Flash(p, C, 60, .3f); for (int i = Cnt(54); i > 0; i--) { var d = Random.onUnitSphere; At(p + d * (1.9f * S)); vel = -d * 5.4f + Vector3.Cross(d, Vector3.up) * 3; Col(U.Chance(.2f) ? White : C, R(1.5f, 3.4f)); life = R(.2f, .42f); s0 = R(.06f, .16f); s1 = .01f; stretch = .05f; frame = U.Chance(.3f) ? Star : Streak; floor = NoFloor; Put(add); } Pillars(g, C, 2.2f, 18, .5f, 7, .5f, .1f); Mark(2, g, 1.5f * S, 1.1f, C, 1.4f); break;
            case "frost":
                StoneRing(g, 8, 2.4f * S, 1.1f, 2.2f, .06f, .6f, true); StoneRing(g, 13, 4.6f * S, 1.5f, 2, .16f, .5f, true); Mark(0, g, 6.4f * S, .7f, C, 1.6f); Mark(6, g, 5 * S, 3.4f, C, 1.3f); Dome(p.Up(.3f), C, 1.1f, 6 * S, .6f); Flash(p, C, 45, .6f, 20); { float s = S; for (int m = Cnt(60), i = 0; i < m; i++) { float q = Rt(Random.value) * 5.6f * s; At(g + U.Dir(i * 2.4f) * q); delay = q * .035f; vel = U.Dir(i * 2.4f) * .8f + Vector3.up * R(3, 6.5f); Col(Color.Lerp(C, White, .5f), R(.7f, 1.2f)); life = R(.5f, .9f); s0 = R(.2f, .55f); s1 = s0 * .5f; stretch = .06f; grav = 13; frame = Shard; floor = FL; warm = .3f; Put(alp); } } Smoke(p, .75f, .87f, .96f, .34f, 18, 1.8f, 1.8f, 5, .3f, 1.6f); for (int i = Cnt(46); i > 0; i--) { At(g + new Vector3(R(-5, 5) * S, R(.4f, 3), R(-5, 5) * S)); vel.y = R(-.5f, .1f); Col(White, R(.8f, 1.8f)); life = R(1, 2.4f); s0 = R(.05f, .13f); s1 = s0 * .6f; turb = .3f; fin = .2f; frame = U.Chance(.4f) ? Star : Ember; floor = NoFloor; Put(add); } break;
            // ---- Lanternkeeper
            case "dawnlight": Flash(p.Up(1), C, 36, 1.2f, 24); Mark(0, g, 6 * S, 1, C, .6f); Mark(0, g, 4 * S, 1, White, .25f, .15f); Pillars(g, C, 2.6f, 70, 1.8f, 9, 1.1f, .5f); Pillars(g, White, 1.6f, 14, .5f, 13, .9f, .3f); Motes(p, C, 3, 60, 2.6f, h: .8f, swirl: 1.6f, rise: 2.6f, len: 1.6f, wait: .6f, wob: .3f); Shine(p.Up(1.1f), C, 1.1f, 4, .9f); Shine(p.Up(1.1f), White, 1.6f, 2.6f, .5f, Star, 1.8f); break;
            case "wings": for (int m = Cnt(34), i = 0; i < m; i++) { At(p); float a = i * U.Tau / m * 3; var d = U.Dir(a); pos += d * .3f; vel = d * R(1, 3.4f) + new Vector3(-d.z, R(.8f, 2.4f), d.x) * 1.5f; Col(C, R(1.8f, 3.4f)); life = R(.7f, 1.5f); s0 = R(.09f, .2f); s1 = .02f; drag = 1.6f; turb = .5f; grav = -.5f; frame = Ember; floor = NoFloor; delay = R(0, .15f); Put(add); } Flames(p, C, 1, 8, .7f, 1.4f, .2f); Shine(p, C, 1.2f, 1.8f, .4f); break;
            // ---- the last blow of an execution, and what follows it
            case "cataclysm":
                {
                    float s = S; Flash(p.Up(2), White, 170, .12f, 30); Flash(p.Up(1.5f), C, 150, 1.4f, 32); Shine(p.Up(1), White, 2.6f, 2.6f, .22f, Star, 2.6f); Shine(p.Up(1), C, 1.6f, 4.6f, .7f); Shine(p.Up(1), C, 1.5f, .8f, .5f, RingF, 9); Shine(p.Up(1), White, .9f, .5f, .7f, RingF, 14); Mark(0, g, 5 * s, .9f, C, 1.5f); Mark(0, g, 3.2f * s, 1.2f, White, .4f, .12f); Mark(1, g, 2.6f * s, 6, C, 1.6f); Mark(7, g, 2.4f * s, 6, C, 1.2f);
                    S = Rt(s); Pillars(g, C, 3, 110, 3, 19, 1.1f, .35f); Pillars(g, White, 2, 26, 1, 27, .8f, .2f); for (int i = Cnt(150); i > 0; i--) { At(p.Up(.4f)); vel = U.Dir(Random.value * U.Tau) * R(9, 30); vel.y = R(.2f, 9) * Random.value; drag = 3; grav = 4; life = R(.4f, 1.1f); s0 = R(.07f, .2f); s1 = .02f; stretch = .06f; frame = Streak; floor = FL; Col(U.Chance(.25f) ? White : C, R(2, 4)); Put(add); }
                    foreach (float w in new[] { 0, .14f, .3f }) { DustRing(p.Y(g.y + .15f), .34f, .32f, .31f, .42f, 30, 9 + w * 26, .8f, 1.7f, 1.7f); } Smoke(p, .2f, .19f, .19f, .5f, 26, 2.4f, 2.4f, 3, 3.4f, 1.6f); Debris(p, Stone, 70, 15, 1.7f, 1.2f, 1.6f); Flames(p, C, 1.3f, 30, 1.8f, 5, .8f, 2.6f, 1.3f, 1.7f);
                    for (int i = Cnt(150); i > 0; i--) { var q = p + U.Dir(Random.value * U.Tau) * (9 * Rt(Random.value)); Wisp(q.Up(R(0, 7)), new Vector3(R(-.5f, .5f), R(-.5f, 1.1f), R(-.5f, .5f)), U.Chance(.3f) ? White : C, R(1.4f, 3), R(.04f, .14f), R(1.6f, 4.2f), i % 5 == 0 ? 1 : 0, .7f); } S = s; break; // embers that stay in the air for a long time
                }
            case "aftershock": for (int k = 0; k < 9; k++) { var q = g + U.Dir(k * U.Tau / 9 + R(-.2f, .2f)) * (R(1.6f, 2.6f) * S); Flames(q.Up(.2f), C, 1.1f, 7, .8f, 2.4f, .3f, 2.4f, .8f, 1.2f); Sparks(q, C, 3, 7, 9, 1, 1.2f, up: 1.2f); } Mark(0, g, 4 * S, .6f, C, 1); DustRing(p.Y(g.y + .15f), .33f, .31f, .3f, .35f, 22, 9, .8f, 1.5f, 1.5f); Pillars(g, C, 2.4f, 40, 2.4f, 10, .9f, .3f); Flash(p.Up(1), C, 60, .5f, 24); break;
            default: Debug.LogError("no burst " + kind); break;
        }
    }
}
/** Lights and dust around one hero, drawn on every machine from what its body does; nothing of this is sent. */
public class Flair
{
    readonly HeroModel m; string id = "dawnblade"; Color c; float t, gap, spark, stride; public Flair(HeroModel m) => this.m = m; public void Set(Rpg.Class k) { id = k.id; c = k.color; }
    static bool Every(ref float gap, float dt, float each) { if ((gap -= dt) > 0) return false; gap = Mathf.Max(gap + each, 0); return true; }
    /** step: how far along two paces, 0..1; move: the one-shot move that plays, k how far it is. */
    public void Update(float dt, string kind, float speed, float step, bool ground, string move, float k)
    {
        if (dt <= 0 || Game.cam && (Game.cam.transform.position - m.root.position).sqrMagnitude > 1600) return; t += dt; var p = m.root.position; var tip = m.weaponTip.position; bool swing = move != null && k is > .2f and < .85f;
        switch (id)
        {
            case "stoneheart":
                if (Mathf.Floor(step * 2) != Mathf.Floor(stride * 2) && ground && speed > 1) Fx.Step(p, speed > 6 ? 1.2f : .7f); stride = step; if (move == "ram" && Every(ref spark, dt, .02f)) { var f = m.root.forward; var side = m.root.right * Random.Range(-.8f, .8f); Fx.Step(p + side, 1); Fx.Wisp(p + f * .9f + side + Vector3.up * Random.Range(.3f, 1.8f), -f * 7 + side * 3, c, 2.4f, .16f, .3f, 3); Fx.Wisp(p + f * 1.1f + Vector3.up, f * 14, c, .5f, 1.5f, .1f, 2); }
                if (Every(ref gap, dt, swing ? .03f : .22f)) { var q = swing ? Vector3.Lerp(m.weaponBase.position, tip, Random.value) : p + Vector3.up * Random.Range(.9f, 1.6f) + Random.insideUnitSphere * .35f; Fx.Wisp(q, Vector3.up * Random.Range(.2f, .9f), c, 1.8f, .06f, .7f, 0, .25f, swing ? 6 : -.4f); } break;
            case "starweaver":
                if (move == "twirl" && k < .9f)
                {
                    var f = m.root.forward; var o = p + Vector3.up * 1.05f; Fx.Wisp(o, f * 6, Color.Lerp(c, Color.white, .5f), 1.5f, .75f, .12f, 2); if (!Every(ref gap, dt, .008f)) break;
                    for (int i = 0; i < 4; i++) { float a = k * 22 + i * U.Tau / 4; var d = m.root.right * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a); Fx.Wisp(o + d * (.42f - .25f * k) + f * Random.Range(-.3f, .1f), d * .5f - f * 1.5f, i % 2 == 0 ? c : Color.Lerp(c, Color.white, .6f), 2.6f, i == 0 ? .26f : .12f, .55f, i == 0 ? 1 : i == 1 ? 3 : 0, .3f); } break;
                }
                if (Every(ref gap, dt, .035f)) for (int i = 0; i < 2; i++) { float a = t * (move != null ? 6.5f : 2.3f) + i * Mathf.PI; Fx.Wisp(p + new Vector3(Mathf.Cos(a) * .72f, 1.05f + .3f * Mathf.Sin(a * .7f + i * 2), Mathf.Sin(a) * .72f), Vector3.zero, i == 0 ? c : Color.Lerp(c, Color.white, .6f), 1.7f, .1f, .42f, Random.value < .2f ? 1 : 0); }
                if (Every(ref spark, dt, swing ? .02f : .11f)) { Fx.Wisp(tip + Random.insideUnitSphere * .07f, Random.insideUnitSphere * (swing ? 1.6f : .3f), c, 2, .11f, .55f, 1, .2f); if (ground && !swing) Fx.Wisp(p + new Vector3(Random.Range(-.3f, .3f), .1f, Random.Range(-.3f, .3f)), Vector3.up * .25f - m.root.forward * (speed * .1f), c, .5f, .34f, .5f, 2); } break;
            case "lanternkeeper":
                if (Every(ref gap, dt, .16f)) { float a = Random.value * U.Tau, r = Random.Range(.5f, 1.3f); Fx.Wisp(p + new Vector3(Mathf.Cos(a) * r, Random.Range(.4f, 2), Mathf.Sin(a) * r), new Vector3(-Mathf.Sin(a), Random.Range(-.1f, .3f), Mathf.Cos(a)) * .5f, c, 1.8f, .07f, 1.7f, 0, .4f); }
                if (Every(ref spark, dt, swing ? .02f : .07f)) { var q = kind == "lantern" ? Vector3.Lerp(m.weaponBase.position, tip, .5f) : tip; Fx.Wisp(q + Random.insideUnitSphere * .05f, Vector3.up * Random.Range(.3f, 1) + Random.insideUnitSphere * .3f, c, 2, swing ? .13f : .09f, .6f, 0, .3f, -.5f); if (kind == "lantern") Fx.Wisp(q, Vector3.zero, c, .35f, .55f, .16f, 2); } break;
            default:
                if (swing && Every(ref spark, dt, .02f)) Fx.Wisp(Vector3.Lerp(m.weaponBase.position, tip, Random.Range(.4f, 1)), Random.insideUnitSphere * .8f + m.root.forward, m.Tint, 2.2f, .09f, .35f, Random.value < .15f ? 1 : 0, 0, 1); else if (speed > 7 && Every(ref gap, dt, .04f)) Fx.Wisp(p + new Vector3(Random.Range(-.3f, .3f), Random.Range(.1f, 1.4f), Random.Range(-.3f, .3f)), -m.root.forward * 2, m.Tint, 1.6f, .07f, .4f, 3); break;
        }
    }
}
