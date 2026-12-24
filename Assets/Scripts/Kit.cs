// Building blocks for the depths: bevelled stones, turned columns, lamps and the furniture of each world, gathered into one mesh per material and room.
using System; using System.Collections.Generic; using UnityEngine;
public class Kit
{
    class Buf { public readonly List<Vector3> v = new(), n = new(); public readonly List<Color> c = new(); public readonly List<int> ix = new(); public int Add(Vector3 p, Vector3 no, Color col) { v.Add(p); n.Add(no); c.Add(col); return v.Count - 1; } public void Tri(int i, int j, int k) { bool back = Vector3.Dot(Vector3.Cross(v[j] - v[i], v[k] - v[i]), n[i] + n[j] + n[k]) < 0; ix.Add(i); ix.Add(back ? k : j); ix.Add(back ? j : k); } }
    readonly PropLibrary lib; readonly int world; readonly System.Random rng; Dictionary<string, Buf> bufs = new(); public Vector3 o; public Quaternion q = Quaternion.identity; public float scale = 1; public Transform root; public readonly Color light;
    public Kit(int w, Color c) { world = w; light = c; lib = Resources.Load<PropLibrary>("Kit" + w); rng = new System.Random(w * 77); }
    public float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); public bool Chance(float p) => rng.NextDouble() < p; public int Pick(int n) => rng.Next(n);
    public Material Mat(string n) => Array.Find(lib.props, p => p.name == n).material; public Vector3 At(float x, float y, float z) => o + q * new Vector3(x, y, z) * scale; public float Yaw => q.eulerAngles.y * Mathf.Deg2Rad;
    Buf Of(string m) => bufs.TryGetValue(m, out var b) ? b : bufs[m] = new Buf();

    /** A stone with cut edges. */
    public void Block(string m, Vector3 c, Vector3 h, Quaternion? r = null, float b = .07f)
    {
        h *= scale; b *= scale; var u = Of(m); float s = R(.88f, 1.08f); var col = new Color(s, s, s, 1); var rot = q * (r ?? Quaternion.identity); var at = At(c.x, c.y, c.z); b = Mathf.Min(b, Mathf.Min(h.x, h.y, h.z) * .45f); var id = new int[3, 2, 2, 2];
        for (int a = 0; a < 3; a++) for (int i = 0; i < 8; i++) { int sa = i & 1, sb = i >> 1 & 1, sc = i >> 2; var p = Vector3.zero; int e = (a + 1) % 3, f = (a + 2) % 3; p[a] = h[a] * (sa * 2 - 1); p[e] = (h[e] - b) * (sb * 2 - 1); p[f] = (h[f] - b) * (sc * 2 - 1); var n = Vector3.zero; n[a] = sa * 2 - 1; id[a, sa, sb, sc] = u.Add(at + rot * p, rot * n, col); }
        for (int a = 0; a < 3; a++) for (int s0 = 0; s0 < 2; s0++) { int A = id[a, s0, 0, 0], B = id[a, s0, 1, 0], C = id[a, s0, 1, 1], D = id[a, s0, 0, 1]; u.Tri(A, B, C); u.Tri(A, C, D); }
        for (int a = 0; a < 3; a++) { int e = (a + 1) % 3; for (int s0 = 0; s0 < 2; s0++) for (int s1 = 0; s1 < 2; s1++) { int A = id[a, s0, s1, 0], B = id[a, s0, s1, 1], C = id[e, s1, 1, s0], D = id[e, s1, 0, s0]; u.Tri(A, B, C); u.Tri(A, C, D); } } // edges: face a at s0 meets face e at s1, along the third axis
        for (int i = 0; i < 8; i++) { int x = i & 1, y = i >> 1 & 1, z = i >> 2; u.Tri(id[0, x, y, z], id[1, y, z, x], id[2, z, x, y]); }
    }
    /** A profile (radius, height, radius, height, ...) turned around an upright axis. */
    public void Turn(string m, Vector3 c, int n, Quaternion? r, params float[] prof)
    {
        var u = Of(m); var rot = q * (r ?? Quaternion.identity); var at = At(c.x, c.y, c.z); float s = R(.9f, 1.07f); var col = new Color(s, s, s, 1); for (int j = 0; j + 3 < prof.Length; j += 2)
        {
            float r0 = prof[j] * scale, y0 = prof[j + 1] * scale, r1 = prof[j + 2] * scale, y1 = prof[j + 3] * scale; var sl = new Vector2(y1 - y0, r0 - r1); if (sl.sqrMagnitude < 1e-8f) continue; sl.Normalize(); int b = u.v.Count; for (int i = 0; i <= n; i++) { var d = U.Dir(i * U.Tau / n); var no = rot * (d * sl.x + Vector3.up * sl.y); u.Add(at + rot * (d * r0 + Vector3.up * y0), no, col); u.Add(at + rot * (d * r1 + Vector3.up * y1), no, col); } for (int i = 0; i < n; i++) { int k = b + i * 2; if (r0 > 1e-4f) u.Tri(k, k + 2, k + 1); if (r1 > 1e-4f) u.Tri(k + 1, k + 2, k + 3); }
        }
    }
    /** A bar from a to b. */
    public void Bar(string m, Vector3 a, Vector3 b, float r, int n = 6) { var d = b - a; Turn(m, a, n, Quaternion.FromToRotation(Vector3.up, d), 0, 0, r, 0, r, d.magnitude, 0, d.magnitude); }
    public void Ball(string m, Vector3 c, float r, float squash = 1) { var p = new float[14]; for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 6; p[i * 2] = Mathf.Sin(a) * r; p[i * 2 + 1] = -Mathf.Cos(a) * r * squash; } Turn(m, c, 10, null, p); }
    public void Hoop(string m, Vector3 c, float r, float w, Quaternion rot, int n = 20, float from = 0, float to = 1) { for (int i = 0; i < n; i++) { float a = Mathf.Lerp(from, to, (i + .5f) / n) * U.Tau; Block(m, c + rot * new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0), new Vector3(r * Mathf.PI * (to - from) / n * 1.04f, w, w), rot * Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg), .03f); } }
    public Solid Solid(Vector3 c, Vector3 h, float yaw = 0, string surface = "stone", bool seen = true) => Game.phys.Add(new Solid { box = true, center = At(c.x, c.y, c.z), half = h, yaw = Yaw + yaw, surface = surface, noCamera = !seen });
    public Solid Post(Vector3 c, float r, float h, bool seen = false) => Game.phys.Add(new Solid { center = At(c.x, c.y + h / 2, c.z), radius = r, half = new Vector3(r, h / 2, r), noCamera = !seen });
    /** A solid stone between two corners. */
    public Solid Box(string m, float x0, float x1, float y0, float y1, float z0, float z1, string surface = "stone") { var c = new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2; var h = new Vector3(x1 - x0, y1 - y0, z1 - z0) / 2; Block(m, c, h); return Solid(c, h, 0, surface); }
    /** Turns what was gathered into objects under parent. */
    public void Flush(Transform parent, bool own = false, bool shade = true)
    {
        foreach (var (k, b) in bufs) { if (b.v.Count == 0) continue; var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.SetVertices(b.v); m.SetNormals(b.n); m.SetColors(b.c); m.SetTriangles(b.ix, 0); m.RecalculateBounds(); var mat = Mat(k); var r = Fx.New(k, m, own ? new Material(mat) : mat, parent).GetComponent<MeshRenderer>(); r.shadowCastingMode = !shade || k is "glow" or "abyss" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
        bufs = new();
    }
    /** Something that moves by itself: built around its own middle, then put at a place in the room. */
    public Transform Thing(string name, Vector3 at, Action build, float yaw = 0)
    {
        var (b, o0, q0) = (bufs, o, q); var g = new GameObject(name).transform; g.SetParent(root, false); g.SetPositionAndRotation(At(at.x, at.y, at.z), q * Quaternion.Euler(0, yaw, 0)); bufs = new(); o = Vector3.zero; q = Quaternion.identity; build(); Flush(g, true); (bufs, o, q) = (b, o0, q0); return g;
    }
    public Light Lamp(Vector3 at, float k = 6, float range = 14, Color? c = null) { var l = new GameObject("light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = At(at.x, at.y, at.z); l.type = LightType.Point; l.color = Color.Lerp((c ?? light).gamma, Color.white, .22f); l.intensity = k; l.range = range; return l; }

    // ---------------------------------------------------------------- what the ten places are furnished with
    static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z); static Vector3 V(float x, float y, float z) => new(x, y, z);
    void Shard(string m, Vector3 c, float r, float h, float tilt, float yaw) => Turn(m, c, 5, E(0, yaw, 0) * E(tilt, 0, 0), 0, -.2f, r * .8f, 0, r, h * .7f, 0, h);
    public void Candles(Vector3 c, int n = 4) { for (int i = 0; i < n; i++) { float h = R(.15f, .5f); var p = c + V(R(-.4f, .4f), 0, R(-.3f, .3f)); Turn("accent", p, 7, null, .07f, 0, .06f, h, 0, h); Turn("glow", p + Vector3.up * h, 5, null, .001f, 0, .045f, .06f, 0, .2f); } }
    /** A column from the floor to h, in the manner of the world. */
    public void Column(Vector3 c, float r, float h)
    {
        Post(c, r * 1.15f, h, true); switch (world)
        {
            case 1 or 9: for (float y = 0; y < h; y += 1.2f) Block(y > 0 ? "trim" : "wall", c + V(0, y + .59f, 0), V(r, .59f, r) * (y == 0 ? 1.2f : R(.94f, 1.03f)), E(0, R(-3, 3), 0), .1f); Block("trim", c + V(0, h, 0), V(r * 1.4f, .3f, r * 1.4f)); break;
            case 2 or 10: { float y = 0; while (y < h) { float s = R(.9f, 1.5f); Block("trim", c + V(R(-.06f, .06f), y + s / 2, R(-.06f, .06f)), V(r * R(.85f, 1.1f), s / 2 + .04f, r * R(.85f, 1.1f)), E(0, R(0, 90), 0), .16f); y += s; } if (world == 2) for (int i = 0; i < 3; i++) Shard("accent", c + U.Dir(i * 2.1f) * r, .16f, R(.8f, 1.7f), 14, i * 120); break; }
            case 3: Block("dark", c + V(0, .4f, 0), V(r * 1.3f, .4f, r * 1.3f)); Block("wall", c + V(0, h / 2, 0), V(r * .8f, h / 2, r * .8f)); for (float y = 1.4f; y < h; y += 2.4f) Block("metal", c + V(0, y, 0), V(r, .14f, r)); Block("glow", c + V(0, h * .45f, 0), V(r * .82f, .5f, .1f)); break;
            case 5: Turn("wall", c, 6, null, r * 1.3f, 0, r * 1.3f, .4f, r, .6f, r * .8f, h * .62f, 0, h * .62f); Hoop("accent", c + V(0, h * .7f, 0), r * 1.2f, .05f, E(70, 0, 0), 16); Ball("glow", c + V(0, h * .7f, 0), r * .35f); break;
            case 6: for (int i = 0; i < 4; i++) { float a = i * 1.6f; Bar("trim", c + U.Dir(a) * r * .7f, c + V(0, h * .6f, 0) + U.Dir(a + 1.4f) * r * .35f, r * .4f, 7); Bar("trim", c + V(0, h * .55f, 0) + U.Dir(a + 1.4f) * r * .3f, c + V(0, h, 0) + U.Dir(a + 2.4f) * r, r * .34f, 7); } break;
            case 7: Turn("dark", c, 12, null, r * 1.2f, 0, r * 1.2f, .5f, r, .5f); Turn("trim", c, 12, null, r * .85f, .5f, r * .8f, h, 0, h); Turn("accent", c, 12, null, r * .92f, h * .8f, r * .92f, h * .84f); Block("trim", c + V(0, h - .3f, 0), V(r * 2.4f, .2f, r * .5f)); Block("trim", c + V(0, h - .3f, 0), V(r * .5f, .2f, r * 2.4f)); break;
            default: Block("trim", c + V(0, .25f, 0), V(r * 1.4f, .25f, r * 1.4f)); Turn(world == 4 ? "wall" : "trim", c, 14, null, r * 1.2f, .5f, r * 1.2f, .7f, r, .9f, r * .84f, h - .9f, r * 1.25f, h - .4f, r * 1.25f, h - .3f); if (world == 4) Turn("accent", c, 14, null, r, h - 1.2f, r, h - 1); Block("trim", c + V(0, h - .15f, 0), V(r * 1.4f, .18f, r * 1.4f)); break;
        }
    }
    /** A lamp of the world that stands on the floor. */
    public void Torch(Vector3 c, float k = 6, float range = 14)
    {
        float y = 1.6f; Post(c, .3f, 1.5f); switch (world)
        {
            case 2: for (int i = 0; i < 5; i++) Shard(i == 0 ? "glow" : "accent", c + U.Dir(i * 1.3f) * (i > 0 ? .3f : 0), .2f, i == 0 ? 1.6f : R(.6f, 1.1f), i == 0 ? 0 : 18, i * 74); y = 1.4f; break;
            case 5 or 10: Turn("dark", c, 6, null, .4f, 0, .16f, .3f, .1f, 1.3f); Ball("glow", c + V(0, 1.75f, 0), .24f); Hoop("accent", c + V(0, 1.75f, 0), .42f, .035f, E(20, 40, 0), 14); y = 1.9f; break;
            case 6: Turn("trim", c, 7, null, .4f, 0, .12f, .5f, .1f, 1.1f, .3f, 1.4f); Ball("glow", c + V(0, 1.6f, 0), .3f, 1.2f); y = 1.8f; break;
            case 7: Turn("wall", c, 6, null, .45f, 0, .45f, .2f, .16f, .3f, .14f, 1.1f, .4f, 1.25f, .4f, 1.35f, 0, 1.35f); Block("glow", c + V(0, 1.55f, 0), V(.2f, .2f, .2f)); Turn("wall", c, 6, null, .6f, 1.75f, .12f, 2.1f, 0, 2.2f); y = 1.8f; break;
            case 1 or 9: Turn("dark", c, 8, null, .35f, 0, .12f, .15f, .08f, 1.2f, .4f, 1.35f, .4f, 1.45f, 0, 1.45f); Candles(c + V(0, 1.45f, 0), 5); y = 2; break;
            default: Turn(world == 3 ? "metal" : "accent", c, 8, null, .4f, 0, .14f, .2f, .12f, 1, .5f, 1.35f, .5f, 1.5f, .3f, 1.4f); for (int i = 0; i < 5; i++) Shard("glow", c + V(0, 1.4f, 0) + U.Dir(i * 1.26f) * .15f, .1f, R(.35f, .7f), 10, i * 72); y = 2; break;
        }
        Lamp(c + V(0, y, 0), k, range);
    }
    /** A piece of furniture against a wall; it looks along +z after the turn. */
    public void Dress(Vector3 c, float yaw)
    {
        var r = E(0, yaw, 0); Vector3 P(float x, float y, float z) => c + r * V(x, y, z); int k = Pick(4); switch (world * 10 + k)
        {
            case 10: Block("wood", P(0, 1.2f, .3f), V(.5f, 1.15f, .28f), r * E(-6, 0, 0)); Block("wood", P(0, 1.35f, .62f), V(.42f, .9f, .05f), r * E(-6, 0, 0)); Block("accent", P(0, 1.7f, .7f), V(.05f, .4f, .03f), r); Block("accent", P(0, 1.85f, .7f), V(.2f, .05f, .03f), r); break; // coffin
            case 11 or 41: for (int i = 0; i < 3; i++) Turn(world == 4 && i == 1 ? "accent" : "trim", P(i * .7f - .7f, 0, .4f + (i % 2) * .3f), 10, null, .16f, 0, .32f, .35f, .3f, .6f, .14f, .85f, .2f, .95f, 0, .95f); break; // urns
            case 12 or 62: for (int i = 0; i < 4; i++) { float x = i * .7f - 1; Bar("wood", P(x, 5.4f + R(-1, 1), .05f), P(x + R(-.6f, .6f), 2.4f, .35f), .1f); Bar("wood", P(x + R(-.5f, .5f), 2.6f, .3f), P(x + R(-.8f, .8f), .1f, .8f), .06f); } break; // roots
            case 13 or 93: Block("trim", P(0, .45f, .5f), V(.8f, .45f, .4f), r); Candles(P(0, .9f, .5f), 7); break;
            case 20 or 50: for (int i = 0; i < 5; i++) Shard(i == 1 ? "glow" : "accent", P(i * .4f - .8f, 0, .4f), R(.2f, .36f), R(.9f, 2.3f), R(5, 25), yaw + R(-60, 60)); break; // crystals
            case 21: for (int i = 0; i < 7; i++) Turn("accent", P(i * .45f - 1.4f, 7.2f, .3f), 5, E(180, 0, 0), .16f, 0, .1f, R(.4f, 1), 0, R(1.2f, 2.4f)); Block("trim", P(0, 7.3f, .3f), V(1.8f, .2f, .35f), r); break; // icicles
            case 22: Block("wood", P(0, .9f, .3f), V(1, .08f, .08f), r); Block("wood", P(0, 1.7f, .3f), V(1, .08f, .08f), r); for (int i = 0; i < 4; i++) { Bar("wood", P(i * .5f - .75f, .05f, .5f), P(i * .5f - .75f, 2.4f, .25f), .035f); Shard("metal", P(i * .5f - .75f, 2.35f, .25f), .08f, .4f, 0, 0); } break; // spears
            case 23 or 101: Block("wood", P(0, 5.6f, .3f), V(.9f, .07f, .07f), r); Block("soft", P(0, 4, .3f), V(.75f, 1.5f, .03f), r); Shard("soft", P(0, 2.55f, .3f), .5f, .8f, 180, 0); Block("accent", P(0, 4.2f, .34f), V(.25f, .25f, .02f), r * E(0, 0, 45)); break; // banner
            case 30: Block("dark", P(0, .35f, .7f), V(.45f, .35f, .35f), r); Block("metal", P(0, .85f, .7f), V(.3f, .16f, .2f), r); Block("metal", P(0, 1.1f, .7f), V(.7f, .13f, .26f), r); break; // anvil
            case 31: foreach (float y in new[] { 1.1f, 2.3f, 3 }) Bar("metal", P(-2, y, .3f), P(2, y, .3f), .14f, 8); foreach (float x in new[] { -1.2f, .9f }) { Bar("metal", P(x, 0, .3f), P(x, 6, .3f), .2f, 8); Turn("accent", P(x, 2.3f, .3f), 10, null, .3f, -.1f, .3f, .1f); } break; // pipes
            case 32: Block("dark", P(0, 1.2f, .5f), V(1.2f, 1.2f, .5f), r); Block("glow", P(0, .95f, .98f), V(.7f, .5f, .05f), r); for (int i = 0; i < 5; i++) Block("metal", P(i * .3f - .6f, .95f, 1.05f), V(.04f, .55f, .04f), r); Block("dark", P(0, 3.6f, .4f), V(.5f, 1.3f, .4f), r); Lamp(P(0, 1.2f, 1.6f), 3, 7); break; // furnace
            case 33: for (int j = 0; j < 3; j++) for (int i = 0; i < 9; i++) Block("metal", P(j * .8f - .8f, 6 - i * .3f, .5f), V(.05f, .17f, .09f), r * E(0, i * 90, 0), .02f); Shard("metal", P(0, 3.2f, .5f), .2f, .6f, 180, 0); break; // chains
            case 40: Block("wall", P(0, 1.6f, .4f), V(.8f, 1.6f, .4f), r); Block("accent", P(0, 1.35f, .82f), V(.5f, 1.1f, .08f), r); Ball("accent", P(0, 2.7f, .82f), .34f); Block("soft", P(0, 1.5f, .92f), V(.35f, .12f, .04f), r); break; // upright sarcophagus
            case 42: Block("trim", P(0, .3f, .7f), V(.6f, .3f, .6f), r); Turn("wall", P(0, .6f, .7f), 4, r * E(0, 45, 0), .55f, 0, .34f, 3.4f, 0, 4); Shard("accent", P(0, 3.9f, .7f), .4f, .7f, 0, yaw + 45); break; // obelisk
            case 43: for (int i = 0; i < 6; i++) Block(i % 2 > 0 ? "accent" : "soft", P((i % 3) * .5f - .5f, 2 + i / 3 * .7f, .04f), V(.18f, .26f, .04f), r); Block("trim", P(0, .5f, .4f), V(1.1f, .5f, .35f), r); Turn("accent", P(0, 1, .4f), 10, null, .15f, 0, .4f, .2f, .42f, .26f, .3f, .2f); break; // offerings
            case 51 or 52: Turn("dark", P(0, 0, .8f), 8, null, .7f, 0, .5f, .3f, .15f, .5f, .12f, 1.4f); Hoop("accent", P(0, 2.3f, .8f), .95f, .06f, E(0, R(0, 90), 0)); Hoop("accent", P(0, 2.3f, .8f), .75f, .05f, E(65, R(0, 90), 0)); Ball(k == 1 ? "glow" : "soft", P(0, 2.3f, .8f), .3f); break; // armillary sphere
            case 53: Turn("dark", P(0, 3.4f, .1f), 24, r * E(90, 0, 0), 0, 0, 1.6f, 0, 1.6f, .1f, 0, .1f); Hoop("accent", P(0, 3.4f, .2f), 1.6f, .06f, r, 26); for (int i = 0; i < 9; i++) { float a = R(0, 6.3f), d = R(.2f, 1.3f); Ball("glow", P(Mathf.Sin(a) * d, 3.4f + Mathf.Cos(a) * d, .24f), R(.03f, .08f)); } break; // star chart
            case 60 or 61: for (int i = 0; i < 6; i++) { float s = R(.25f, .5f); Ball(i == 2 ? "glow" : "accent", P(R(-.9f, .9f), s * .8f, .3f + R(0, .7f)), s, 1.25f); } if (k == 1) Lamp(P(0, .8f, 1.2f), 2.5f, 6); break; // eggs in amber
            case 63: for (int i = 0; i < 5; i++) { float a = i * .5f - 1; Hoop("trim", P(a, .2f, .2f), 1.6f, .09f, r * E(0, 90, 0), 9, 0, .27f); } break; // ribs of a burrow
            case 70: Turn("soft", P(0, 1.3f, .7f), 16, r * E(90, 0, 0), 0, -.4f, .8f, -.4f, .95f, 0, .8f, .4f, 0, .4f); Turn("accent", P(0, 1.3f, .7f), 16, r * E(90, 0, 0), .86f, -.42f, .86f, -.34f); foreach (int s in new[] { -1, 1 }) Block("trim", P(s * .7f, .4f, .7f), V(.1f, .4f, .5f), r * E(0, 0, s * -18)); break; // drum
            case 71: Bar("trim", P(-1, 0, .5f), P(-.9f, 3.2f, .5f), .13f, 10); Bar("trim", P(1, 0, .5f), P(.9f, 3.2f, .5f), .13f, 10); Block("trim", P(0, 3.3f, .5f), V(1.6f, .12f, .16f), r); Block("dark", P(0, 3.48f, .5f), V(1.7f, .07f, .2f), r); Block("trim", P(0, 2.7f, .5f), V(1.1f, .08f, .08f), r); break; // small torii
            case 72: for (int i = 0; i < 3; i++) { Bar("dark", P(i * .9f - .9f, 5.5f, .5f), P(i * .9f - .9f, 4.2f, .5f), .015f, 4); Ball("glow", P(i * .9f - .9f, 3.9f - (i % 2) * .5f, .5f), .28f, 1.2f); } Bar("trim", P(-1.5f, 5.5f, .5f), P(1.5f, 5.5f, .5f), .06f); Lamp(P(0, 3.6f, 1), 3, 8); break; // paper lanterns
            case 73: Block("wood", P(0, 1.6f, .15f), V(1.3f, 1.5f, .06f), r); for (int i = 0; i < 5; i++) Block("trim", P(i * .6f - 1.2f, 1.6f, .22f), V(.05f, 1.5f, .04f), r); Block("accent", P(0, 3.15f, .2f), V(1.4f, .08f, .1f), r); break; // screen
            case 80: Block("wall", P(0, .9f, .8f), V(1, .9f, .7f), r * E(0, 8, 0), .04f); for (int i = 0; i < 4; i++) Block("dark", P(i * .4f - .6f, 1.85f, .8f), V(.05f, .08f, .3f), r); break; // block with chisel holes
            case 81 or 83: Block("trim", P(0, .6f, .6f), V(.45f, .6f, .45f), r); Turn("wall", P(0, 1.2f, .6f), 12, null, .45f, 0, .5f, .35f, .2f, .6f, .16f, .75f); Ball("wall", P(0, 2.15f, .6f), .28f, 1.3f); if (k == 3) Hoop("accent", P(0, 2.4f, .6f), .3f, .04f, E(90, 0, 0), 12); break; // bust
            case 82: foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { .2f, 1.1f }) Bar("wood", P(s * 1.3f, 0, z), P(s * 1.3f, 4.4f, z), .07f); foreach (float y in new[] { 2, 4 }) Block("wood", P(0, y, .65f), V(1.5f, .06f, .55f), r); Bar("wood", P(-1.3f, .1f, 1.1f), P(1.3f, 2, 1.1f), .05f); break; // scaffold
            case 90 or 91 or 92:
                {
                    Block("wood", P(0, 1.7f, .06f), V(1.3f, 1.7f, .06f), r); foreach (int s in new[] { -1, 1 }) Block("wood", P(s * 1.3f, 1.7f, .35f), V(.07f, 1.75f, .35f), r); for (int j = 0; j < 5; j++) { Block("wood", P(0, .08f + j * .83f, .35f), V(1.3f, .05f, .33f), r); if (j < 4) for (float x = -1.18f; x < 1.05f;) { float w = R(.05f, .13f), h = R(.22f, .33f); if (Chance(.88f)) Block(Pick(3) switch { 0 => "soft", 1 => "accent", _ => "dark" }, P(x + w, .14f + j * .83f + h, .36f), V(w * .9f, h, .22f), r * E(0, 0, Chance(.12f) ? 10 : 0), .015f); x += w * 2; } } break; // shelf
                }
            case 100: for (int i = 0; i < 4; i++) { Hoop("accent", P(i * .7f - 1, 0, .6f), 1.5f + i * .12f, .08f, r * E(0, 90, 0), 9, 0, .25f); } break; // ribs
            case 102: Turn("dark", P(0, 0, .7f), 6, null, .5f, 0, .2f, .6f, .08f, 4); Ball("glow", P(0, 4.2f, .7f), .22f); Hoop("accent", P(0, 3.2f, .7f), .5f, .04f, E(90, 0, 0), 12); Lamp(P(0, 4.2f, 1), 3, 9); break; // lightning rod
            case 103: for (int i = 0; i < 16; i++) { float a = i * U.Tau / 16; var d = U.Dir(a + .7f) * .7f; var p = P(0, .15f + (i % 3) * .14f, .9f) + U.Dir(a) * .75f; Bar("wood", p - d, p + d + V(0, R(-.1f, .15f), 0), .05f, 5); } foreach (int i in new[] { 0, 1 }) Ball("accent", P(i * .5f - .25f, .4f, .9f), .26f, 1.3f); break; // nest
        }
        Solid(P(0, .8f, .5f), V(1, .8f, .5f), yaw * Mathf.Deg2Rad, "stone", false);
    }
}
