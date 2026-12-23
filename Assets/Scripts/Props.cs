// Things the bosses of worlds 4 to 10 put into the arena: dust devils, webs, venom, eggs, planets, beams, a black hole, false copies. The host moves them, friends are told where they are, and every machine works out what they do to its own hero.
using System; using System.Collections.Generic; using System.IO; using UnityEngine; using Random = UnityEngine.Random;

/** One such thing. k is how strong or how grown it is, 0 to 1 (over 1: a thread that has caught someone). */
public class Prop
{
    public static readonly string[] Kinds = { "mist", "twister", "beam", "hole", "mound", "web", "thread", "venom", "shade", "egg", "planet", "orb", "phantom", "cocoon" }; public static readonly string[] Acts = { "", "spawn", "charge", "roar", "cast" };
    static readonly (int a, int b, int c, float lava, bool ring)[] Worlds = { (0x2a1450, 0xb478ff, 0xff7ad8, 0, true), (0x24080a, 0x8c2a14, 0xff9a2e, 1, false), (0x0c2340, 0x3f9ad8, 0xc8f4ff, 0, false), (0x3a2412, 0xd8a05a, 0xfff0c0, 0, true) };
    public readonly string kind; public readonly int variant, id; public readonly GameObject go; readonly List<Material> mats = new(); public readonly FoeModel model;
    public bool on; public Vector3 pos, to, scale = Vector3.one; public float yaw, k = 1, drop = 3; public Color color; public int act; int shown; // act: what a copy is doing, see Acts
    public Foe e; public float t, life, r, a, w; public bool go2; // for whoever moves it
    public float seen; Vector3 at; float yawAt; public Vector3 Shown => at; public float Turn => yawAt; bool fresh = true;

    static Mesh ball, disc, quads, mound, cocoon, twister, tube, belt, card;
    /** A profile of (radius, height) turned around the y axis. */
    public static Mesh Lathe(int n, params Vector2[] prof)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var ix = new List<int>(); int m = prof.Length; for (int j = 0; j < m; j++) for (int i = 0; i <= n; i++) { var d = U.Dir(i * U.Tau / n) * prof[j].x; v.Add(d.Y(prof[j].y)); uv.Add(new Vector2((float)i / n, (float)j / (m - 1))); if (i < n && j < m - 1) { int o = j * (n + 1) + i, q = o + n + 1; ix.AddRange(new[] { o, o + 1, q, q, o + 1, q + 1 }); } }
        var g = new Mesh(); g.SetVertices(v); g.SetUVs(0, uv); g.SetTriangles(ix, 0); g.RecalculateNormals(); var no = g.normals; for (int j = 0; j < m; j++) { int o = j * (n + 1); no[o] = no[o + n] = (no[o] + no[o + n]).normalized; } g.normals = no; g.bounds = new Bounds(Vector3.up, Vector3.one * 60); return g;
    }
    static Vector2[] Arc(int n, float from, float r, float squash = 1, float up = 0) { var p = new Vector2[n]; for (int i = 0; i < n; i++) { float b = Mathf.Lerp(from, Mathf.PI, i / (n - 1f)); p[i] = new Vector2(Mathf.Sin(b) * r + 1e-4f, -Mathf.Cos(b) * r * squash + up); } return p; }
    static Mesh Quads(int n) // a cloud of small cards, each with four random numbers
    {
        var s = Random.state; Random.InitState(41); var v = new List<Vector3>(); var u = new List<Vector4>(); var ix = new List<int>(); for (int i = 0; i < n; i++) { var q = new Vector4(Random.value, Random.value, Random.value, Random.value); int o = v.Count; foreach (var c in new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) }) { v.Add(c); u.Add(q); } ix.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
        Random.state = s; var g = new Mesh(); g.SetVertices(v); g.SetUVs(1, u); g.SetTriangles(ix, 0); g.bounds = new Bounds(Vector3.zero, Vector3.one * 60); return g;
    }
    static Mesh sac; public static Mesh Sac => sac ? sac : sac = Lathe(12, Arc(8, 0, 1)); // an egg of a nest, there are hundreds
    public static Mesh Ball { get { if (!ball) Shapes(); return ball; } }
    public static void Paint(Material m, int variant) { var q = Worlds[variant % 4]; m.SetVector("_A", U.Hex(q.a)); m.SetVector("_B", U.Hex(q.b)); m.SetVector("_C", U.Hex(q.c)); m.SetFloat("_Kind", q.lava); m.SetFloat("_Seed", variant * 7.3f); }
    static void Shapes()
    {
        ball = Lathe(36, Arc(24, 0, 1)); disc = Lathe(40, new Vector2(1, 0), new Vector2(1e-4f, 0)); quads = Quads(90); card = Quads(1); mound = Lathe(28, Arc(12, Mathf.PI / 2, 1, .5f)); tube = Lathe(14, new Vector2(1, 0), new Vector2(1, 1)); belt = Lathe(64, new Vector2(1.35f, 0), new Vector2(2.15f, 0));
        cocoon = Lathe(34, new(.02f, 0), new(.42f, .05f), new(.48f, .2f), new(.5f, .4f), new(.51f, .7f), new(.5f, .95f), new(.48f, 1.2f), new(.44f, 1.4f), new(.33f, 1.72f), new(.2f, 1.95f), new(.02f, 2.05f)); var t = new Vector2[15]; for (int i = 0; i < 15; i++) { float y = i / 14f; t[i] = new Vector2(.35f + 1.25f * Mathf.Pow(y, 1.5f), y * 5); } twister = Lathe(28, t);
    }
    Material Piece(int mode, Mesh mesh, Color c, bool solid = false, int queue = 3005, Transform under = null)
    {
        var m = Fx.Mat("Big"); m.SetInt("_Mode", mode); m.SetVector("_Col", c); m.SetFloat("_ZWrite", solid ? 1 : 0); m.renderQueue = solid ? 2900 : queue; mats.Add(m); var g = Fx.New(kind, mesh, m, under ? under : go.transform); if (solid) g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; last = g.transform; return m;
    }
    Transform last;
    public Prop(string kind, int variant, int id, string copyOf = null, Color? tint = null)
    {
        if (!ball) Shapes(); this.kind = kind; this.variant = variant; this.id = id; if (kind == "phantom") { model = new FoeModel(copyOf); model.Dissolve(.4f); go = model.rig.go; go.SetActive(false); return; } go = new GameObject(kind); go.transform.SetParent(Fx.Root, false); var c = tint ?? Color.white;
        switch (kind)
        {
            case "mist": Piece(0, quads, U.Hex(0xff7a22), false, 3009).SetVector("_A", new Vector4(17, 13 * Mathf.Deg2Rad)); break;
            case "twister": Piece(1, twister, U.Hex(0xe0b070), false, 3007); Piece(1, twister, U.Hex(0xe0b070), false, 3006); last.localScale = new Vector3(.6f, .92f, .6f); last.localRotation = Quaternion.Euler(0, 57, 0); break;
            case "beam": Piece(2, tube, U.Hex(0xa45cff), false, 3008); last.localRotation = Quaternion.Euler(90, 0, 0); last.localScale = new Vector3(.55f, 26, .55f); Piece(3, tube, Color.white, false, 3009); last.localRotation = Quaternion.Euler(90, 0, 0); last.localScale = new Vector3(.17f, 26, .17f); break;
            case "hole": Piece(4, card, c, false, 3012); last.localPosition = Vector3.up * 2.4f; Piece(5, disc, c, false, 3003); last.localPosition = Vector3.up * .08f; last.localScale = new Vector3(13, 1, 13); break;
            case "mound": { var m = new Material(Fx.PropMat("rock")); m.SetColor("_Color", new Color32(0xc9, 0x9a, 0x5a, 255)); mats.Add(m); var v = new Color[mound.vertexCount]; Array.Fill(v, Color.white); mound.colors = v; var r = Fx.New(kind, mound, m, go.transform).GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; break; }
            case "web": Piece(6, disc, U.Hex(0xdfeef2), false, 3002).SetFloat("_Seed", variant * 2.4f); break;
            case "thread": Piece(15, tube, U.Hex(0xeaf6ff), true); last.localRotation = Quaternion.Euler(90, 0, 0); last.localScale = new Vector3(.06f, 1, .06f); break;
            case "venom": Piece(7, disc, Color.white, false, 3002).SetFloat("_Seed", variant * 7.3f); break;
            case "shade": Piece(8, disc, Color.black, false, 3003); break;
            case "egg": Piece(9, ball, Color.white, true).SetFloat("_Seed", variant * 2); last.localScale = new Vector3(.55f, .66f, .55f); last.localPosition = Vector3.up * .5f; break;
            case "planet": { Paint(Piece(10, ball, Color.white, true), variant); if (Worlds[variant % 4].ring) { Paint(Piece(11, belt, Color.white), variant); last.localRotation = Quaternion.Euler(20, 0, 0); } break; }
            case "orb": Piece(12, ball, c, true); Piece(13, ball, c); last.localScale = Vector3.one * 1.5f; break;
            case "cocoon": Piece(14, cocoon, c, true); break;
        }
        go.SetActive(false);
    }
    static readonly int KId = Shader.PropertyToID("_K"), DropId = Shader.PropertyToID("_Drop"), ColId = Shader.PropertyToID("_Col");
    public void Look(string held) { var (c, m) = held switch { "web" => (0xe6f0f2, 0), "stone" => (0x8d8a80, 1), _ => (0x8fdcff, 2) }; mats[0].SetVector(ColId, U.Hex(c)); mats[0].SetFloat("_Kind", m); }
    public void Hide() { on = false; fresh = true; shown = 0; if (go) go.SetActive(false); }
    /** Shows it as it is now; glide: how fast a friend's screen catches up with the host. */
    public void Draw(float dt, float glide = 0)
    {
        if (!on) { if (go.activeSelf) Hide(); return; } if (!go.activeSelf) go.SetActive(true); if (fresh || glide <= 0) { at = pos; yawAt = yaw; fresh = false; } else { at = Vector3.Lerp(pos, at, Mathf.Exp(-glide * dt)); yawAt = U.DampAngle(yawAt, yaw, glide, dt); } var tr = go.transform;
        if (kind == "thread") { var d = to - at; tr.SetPositionAndRotation(at, d.sqrMagnitude > 1e-5f ? Quaternion.LookRotation(d) : Quaternion.identity); tr.localScale = new Vector3(1, 1, Mathf.Max(.01f, d.magnitude)); return; }
        tr.SetPositionAndRotation(at, Quaternion.Euler(0, yawAt * Mathf.Rad2Deg, 0)); if (model != null) { if (act != shown) { shown = act; model.Play(Acts[act], act == 2 ? 1.6f : 1); } model.Update(dt); return; }
        tr.localScale = scale; foreach (var m in mats) { m.SetFloat(KId, k); if (kind == "mist") { m.SetFloat(DropId, drop); m.SetVector(ColId, color); } }
    }
    public void Destroy() { foreach (var m in mats) UnityEngine.Object.Destroy(m); if (model != null) model.Destroy(); else UnityEngine.Object.Destroy(go); }

    static ushort H(float f) => Mathf.FloatToHalf(f);
    public void Write(BinaryWriter w) { w.Write((byte)id); w.Write((byte)Array.IndexOf(Kinds, kind)); w.Write((byte)variant); foreach (float f in new[] { pos.x, pos.y, pos.z }) w.Write(f); foreach (float f in new[] { yaw, scale.x, scale.y, scale.z, k, drop, to.x - pos.x, to.y - pos.y, to.z - pos.z, color.r, color.g, color.b }) w.Write(H(f)); w.Write((byte)act); }
    public struct State { public int id, kind, variant, act; public Vector3 pos; public float[] f; }
    public static State Read(BinaryReader r)
    {
        float F(float f) => float.IsNaN(f) || Mathf.Abs(f) > 1e5f ? throw new InvalidDataException() : f; var s = new State { id = r.ReadByte(), kind = r.ReadByte(), variant = r.ReadByte(), pos = new(F(r.ReadSingle()), F(r.ReadSingle()), F(r.ReadSingle())), f = new float[12] }; for (int i = 0; i < 12; i++) s.f[i] = F(Mathf.HalfToFloat(r.ReadUInt16())); s.act = r.ReadByte(); if (s.kind >= Kinds.Length - 1 || s.act >= Acts.Length) throw new InvalidDataException(); return s;
    }
    public void Set(State s) { on = true; seen = 0; pos = s.pos; yaw = s.f[0]; scale = new(s.f[1], s.f[2], s.f[3]); k = s.f[4]; drop = s.f[5]; to = pos + new Vector3(s.f[6], s.f[7], s.f[8]); color = new Color(s.f[9], s.f[10], s.f[11]); act = s.act; }
}

public partial class Foes
{
    public readonly List<Prop> props = new(); static int Cap(string k) => k switch { "web" => 12, "venom" => 10, "planet" => 7, "twister" or "egg" => 5, "beam" or "phantom" => 4, _ => 1 };
    static readonly HashSet<string> Lasting = new() { "web", "venom", "egg", "twister" }; // these outlive the attack that made them
    Color HoleTint => boss?.type == "archmage" ? U.Hex(0x9a3cff) : U.Hex(0xa45cff);
    Prop NewProp(string kind, int variant, int id) { var p = new Prop(kind, variant, id, boss?.type ?? level.bossType, kind == "hole" ? HoleTint : kind == "orb" ? U.Hex(0x4ab8ff) : null); props.Add(p); return p; }
    /** The nth thing of a kind, or the first one that is free; null when all are in use. */
    Prop Take(string kind, Vector3 pos, int n = -1)
    {
        int c = 0; Prop free = null; foreach (var x in props) if (x.kind == kind) { c++; if (n < 0 ? !x.on : x.variant == n) { free = x; break; } } if (free == null) { if (c >= Cap(kind)) return null; free = NewProp(kind, n < 0 ? c : n, props.Count); }
        free.on = true; free.pos = pos; free.t = free.yaw = 0; free.scale = Vector3.one; free.k = 1; free.e = boss; free.act = 0; free.go2 = false; free.color = Color.white; return free;
    }
    void ClearProps(bool attack = false) { foreach (var p in props) if (p.on && !(attack && Lasting.Contains(p.kind))) p.Hide(); }
    void FreeProps() { foreach (var p in props) p.Destroy(); props.Clear(); }
    void Web(Foe e, Vector3 at, float r) { at = InArena(e, at, 0); at.y = Gy(at.x, at.z, at.y + 1) + .05f; var p = Take("web", at); if (p == null) return; p.scale = Vector3.one * r; p.r = r; p.yaw = Rnd(0, U.Tau); p.k = .01f; }
    void Venom(Foe e, Vector3 at, float r, float life) { at.y = Gy(at.x, at.z, at.y + 1) + .05f; var p = Take("venom", at); if (p == null) return; p.scale = Vector3.one * r; p.r = r; p.life = life; p.k = .01f; }

    /** What the things on the ground do to the hero of this machine. */
    void Touch(Prop p, float dt)
    {
        var h = Game.player; if (!p.on || !h.alive || !Game.Live) return; float d = U.Flat(h.pos, p.pos);
        if (p.kind is "beam" or "planet" or "twister" && graze <= 0 && boss is { alive: true }) // these strike whoever they touch, where this player sees them
        {
            var v = h.pos - p.Shown; float l = v.Y(0).magnitude; if (p.kind == "twister") { if (p.k >= .7f && l < 1.25f && Mathf.Abs(v.y) < 2.5f) { graze = .9f; Hurt(boss, .45f, v, false, 6); } }
            else if (p.kind == "planet") { if (Mathf.Abs(p.scale.x - .5f) < .02f && l < .85f && Mathf.Abs(v.y + .9f) < 1.4f) { graze = .8f; Hurt(boss, .5f, h.pos - boss.pos, false, 6); } } // the small ones that circle; a falling one has its own warned area
            else { var f = U.Dir(p.Turn); var s = U.Right(p.Turn); float side = Vector3.Dot(v, s); if (p.k >= .5f && Vector3.Dot(v, f) > .5f && Mathf.Abs(side) < .75f && Mathf.Abs(v.y + 1.1f) < 1.4f) { graze = .6f; Hurt(boss, .6f, s * (side < 0 ? -1 : 1), false, 3); } } return;
        } bool feet = Mathf.Abs(h.pos.y - p.pos.y) < .4f;
        if (p.kind == "web") { if (feet && d < p.scale.x * .9f) h.Mire(); }
        else if (p.kind == "venom") { if (p.k >= .95f && feet && d < p.scale.x * .85f && !h.Poisoned) h.Afflict("poison"); }
        else if (p.kind == "hole") { if (p.k > .5f && d > .4f && d < 13) h.Pull((p.pos - h.pos).Y(0) / d * ((2.6f + 2.4f * p.drop) * (1 - d / 26))); }
        else if (p.kind == "thread" && p.k > 1 && U.Flat(p.to, h.pos) < 2.5f && d > boss?.radius + 1.8f) h.Pull((p.pos - h.pos).Y(0) / d * Mathf.Min(17, d * 4));
    }
    void UpdateProps(float dt)
    {
        graze -= dt; if (!Net.Client) foreach (var p in props) if (p.on) MoveProp(p, dt);
        foreach (var p in props) { if (Net.Client && p.on && (p.seen += dt) > .35f) p.Hide(); p.Draw(dt, Net.Client ? 22 : 0); Touch(p, dt); }
        if (boss is { type: "scorpion", alive: true, active: true, phase: > 1, sink: 0 } b && (stormT -= dt) < 0) Alone(() => { stormT = .14f; float a = time * 5, r = 2.6f + Mathf.Sin(time * 3) * .6f; for (int s = 0; s < 2; s++) Fx.Burst("dust", (b.pos + U.Dir(a + s * Mathf.PI) * r).Up(.2f), null, 1.3f, default, 5); if (b.phase > 2) Fx.Burst("fire", b.Mid.Y(b.pos.y + b.height * .8f), U.Hex(0x9dff3a), .4f, default, 4); }); // the sand never settles around her
    }
    float stormT, graze;
    /** Things that go on by themselves once they are there. */
    void MoveProp(Prop p, float dt)
    {
        p.t += dt; bool dead = p.e is not { alive: true }; float In(float s) => Mathf.Clamp01(p.t / s);
        switch (p.kind)
        {
            case "web": if (dead) p.t = Mathf.Max(p.t, 10); if (p.t >= 11) { p.Hide(); return; } p.k = Mathf.Min(In(.25f), Mathf.Clamp01(11 - p.t)); break;
            case "venom": if (dead) p.t = Mathf.Max(p.t, p.life - 1); if (p.t >= p.life) { p.Hide(); return; } p.k = Mathf.Min(In(.3f), Mathf.Clamp01(p.life - p.t)); break;
            case "egg":
                p.k = In(3.4f); p.scale = Vector3.one * (Mathf.Min(1, p.k * 6) * (.8f + .4f * p.k)); bool crushed = false; if (p.t > .6f) foreach (var h in Game.heroes) crushed |= h.alive && U.Flat(h.pos, p.pos) < 1.15f && Mathf.Abs(h.pos.y - p.pos.y) < 1.2f; if (p.t < 3.4f && !crushed && !dead) return;
                p.Hide(); Fx.Burst("magic", p.pos.Up(.5f), U.Hex(crushed ? 0xffc060 : 0xff3a48), 1, default, 24); if (crushed) Snd("stone_crumble", p.pos, .6f, 1.5f); else if (!dead) Hatch(p.e, p.pos); break;
            case "twister":
                const float L = 8.5f; if (dead) p.t = Mathf.Max(p.t, L - .6f); if (p.t >= L) { p.Hide(); return; } p.k = Mathf.Min(In(.6f), Mathf.Clamp01((L - p.t) / .8f)); IHero near = null; foreach (var h in Game.heroes) if (h.alive && (near == null || U.Flat(h.pos, p.pos) < U.Flat(near.pos, p.pos))) near = h;
                if (near != null) p.a += Mathf.Clamp(U.Wrap(U.Yaw(near.pos - p.pos) + Mathf.Sin(p.t * 1.3f + p.w * 5) * .9f - p.a), -1.6f * dt, 1.6f * dt); p.pos = InArena(p.e, p.pos + U.Dir(p.a) * (3.9f * dt), .8f); p.scale = Vector3.one * (.4f + .6f * p.k); if (U.Chance(dt * 8)) Fx.Burst("dust", p.pos, null, .8f, default, 4); break;
            case "phantom": if (p.go2) p.pos += U.Dir(p.yaw) * (28 * dt); if (p.t > p.life || dead || !p.go2 && p.e.atk?.def.name is not ("mirrors" or "mirage")) { p.Hide(); Fx.Burst("magic", p.pos.Up(1.5f), p.e.def.color, 1, default, 16); } break;
        }
    }
    public void Seen(Prop.State s) { var p = props.Find(x => x.id == s.id); if (p == null) p = NewProp(Prop.Kinds[s.kind], s.variant, s.id); else if (Prop.Kinds[s.kind] != p.kind) { p.Destroy(); props.Remove(p); p = NewProp(Prop.Kinds[s.kind], s.variant, s.id); } p.Set(s); }
}
