// Builds the weapons of the newer classes from simple solids, in the same metal, trim, leather and light as the armour. A weapon points along z, with the hand at 0; five sizes, the finer ones wear more ornament.
using System; using System.Collections.Generic; using UnityEngine;
public class Arms
{
    // what a surface is: plate, trim, cloth (leather, wood and stone), light; then roughness, brightness and how strongly it glows
    readonly struct Look { public readonly Vector4 a; public readonly float rough, k, glow; public readonly Vector2 uv; public Look(float plate, float trim, float cloth, float light, float rough, float k, float glow, float u, float v) { a = new Vector4(plate, trim, cloth, light); this.rough = rough; this.k = k; this.glow = glow; uv = new Vector2(u, v); } }
    static readonly Look Plate = new(1, 0, 0, 0, .34f, 1, 1, .76f, .76f), Trim = new(0, 1, 0, 0, .28f, 1, 1, .38f, .88f), Wood = new(0, 0, 1, 0, .7f, 1.1f, 1, .3f, .3f), Stone = new(.55f, 0, 0, 0, .92f, .62f, 1, .76f, .76f), Paper = new(0, 0, 0, 0, .95f, 2.2f, 1, .76f, .76f), Light = new(0, 0, 0, 1, .12f, 1, .85f, .83f, .94f), Glow = new(0, 0, 0, 1, .12f, 1, 1.5f, .83f, .94f);
    readonly List<Vector3> v = new(), n = new(); readonly List<Vector2> uv = new(); readonly List<Vector4> a = new(), b = new(); readonly List<int> ix = new();

    void Put(Vector3 p, Vector3 q, Look l) { v.Add(p); n.Add(q.normalized); uv.Add(l.uv); a.Add(l.a); b.Add(new Vector4(l.rough, l.k, .78f + p.z * .87f, l.glow)); }
    /** A flat piece with these corners, seen from the side they run clockwise. */
    void Face(Look l, params Vector3[] c) { var q = Vector3.Cross(c[1] - c[0], c[2] - c[0]); int o = v.Count; foreach (var p in c) Put(p, q, l); for (int i = 2; i < c.Length; i++) ix.AddRange(new[] { o, o + i - 1, o + i }); }
    /** Rings of (z, radius) around an axis through c along z; a second radius squeezes it sideways. */
    void Lathe(Look l, Vector3 c, float flat, int seg, params Vector2[] r) => Turned(l, c, Quaternion.identity, flat, seg, r);
    void Turned(Look l, Vector3 c, Quaternion turn, float flat, int seg, params Vector2[] r)
    {
        for (int k = 0; k + 1 < r.Length; k++) { int o = v.Count; var d = r[k + 1] - r[k]; if (d.sqrMagnitude < 1e-9f) continue; for (int i = 0; i <= seg; i++) { float t = i * U.Tau / seg, x = Mathf.Cos(t), y = Mathf.Sin(t); var q = new Vector3(x / flat, y, 0).normalized * d.x; q.z = -d.y; for (int j = 0; j < 2; j++) Put(c + turn * new Vector3(x * r[k + j].y * flat, y * r[k + j].y, r[k + j].x), turn * q, l); if (i < seg) ix.AddRange(new[] { o + i * 2, o + i * 2 + 2, o + i * 2 + 1, o + i * 2 + 1, o + i * 2 + 2, o + i * 2 + 3 }); } }
    }
    void Ball(Look l, Vector3 c, float r, float flat = 1) { var s = new Vector2[9]; for (int i = 0; i < 9; i++) { float t = Mathf.PI * i / 8; s[i] = new Vector2(-Mathf.Cos(t) * r, Mathf.Sin(t) * r); } Lathe(l, c, flat, 14, s); }
    void Rod(Look l, float z0, float z1, float r0, float r1 = -1) { if (r1 < 0) r1 = r0; Lathe(l, default, 1, 10, new Vector2(z0, 0), new(z0, r0), new(z1, r1), new(z1, 0)); }
    /** A bar from p to q. */
    void Bar(Look l, Vector3 p, Vector3 q, float r0, float r1 = -1) { var d = q - p; if (r1 < 0) r1 = r0; Turned(l, p, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > .9f ? Vector3.right : Vector3.up), 1, 7, new Vector2(0, 0), new(0, r0), new(d.magnitude, r1), new(d.magnitude, 0)); }
    /** A bent bar through points; r runs from one thickness to the other. */
    void Bend(Look l, Func<float, Vector3> f, int steps, Func<float, float> r) { for (int i = 0; i < steps; i++) { float t = i / (float)steps, u = (i + 1f) / steps; var d = (f(u) - f(t)) * .06f; Bar(l, f(t) - d, f(u) + d, r(t), r(u)); } }
    void Ring(Look l, Vector3 c, float R, float r, Func<float, Vector3> on) => Bend(l, t => c + on(t * U.Tau) * R, 20, _ => r);
    /** A plate standing in the y z plane: an outline of (y, z) corners, h thick, its rim thinner by the bevel. */
    void Slab(Look l, float h, float bevel, params Vector2[] o)
    {
        Vector2 m = default; foreach (var p in o) m += p / o.Length; for (int s = -1; s <= 1; s += 2) for (int i = 0; i < o.Length; i++)
        {
            Vector2 p = o[i], q = o[(i + 1) % o.Length]; Vector3 P(Vector2 w, float x) => new(x * s, w.x, w.y); Vector2 In(Vector2 w) => w + (m - w).normalized * bevel; void F(params Vector3[] c) { if (s > 0) Array.Reverse(c); Face(l, c); } F(P(m, h), P(In(p), h), P(In(q), h)); F(P(In(p), h), P(p, h * .25f), P(q, h * .25f), P(In(q), h)); if (s > 0) Face(l, P(p, h * .25f), P(p, -h * .25f), P(q, -h * .25f), P(q, h * .25f));
        }
    }
    void Box(Look l, Vector3 c, Vector3 h) { for (int k = 0; k < 3; k++) for (int s = -1; s <= 1; s += 2) { Vector3 z = default, x = default, y = default; z[k] = s * h[k]; x[(k + 1) % 3] = h[(k + 1) % 3]; y[(k + 2) % 3] = h[(k + 2) % 3] * s; Face(l, c + z - x - y, c + z + x - y, c + z + x + y, c + z - x + y); } }
    void Grip(float z0, float z1, float r = .017f) { Rod(Wood, z0, z1, r); for (float z = z0 + .02f; z < z1 - .01f; z += .035f) Lathe(Wood, new Vector3(0, 0, z), 1, 8, new Vector2(-.009f, r), new(0, r * 1.22f), new(.009f, r)); }

    // ---------------------------------------------------------------- the weapons; g grows with the tier, fancy from the third on
    (float, float) Build(string kind, int tier)
    {
        float g = 1 + tier * .055f; bool fine = tier > 1, rich = tier > 3; Vector2 Yz(float y, float z) => new(y, z);
        switch (kind)
        {
            case "shield":
                {
                    float w = .3f * g, top = .72f * g, low = -.62f * g; Slab(Plate, .028f, .035f, Yz(-w, top * .82f), Yz(0, top), Yz(w, top * .82f), Yz(w * 1.04f, 0), Yz(w * .72f, low * .72f), Yz(0, low), Yz(-w * .72f, low * .72f), Yz(-w * 1.04f, 0)); Vector2[] rim = { Yz(-w, top * .82f), Yz(0, top), Yz(w, top * .82f), Yz(w * 1.04f, 0), Yz(w * .72f, low * .72f), Yz(0, low), Yz(-w * .72f, low * .72f), Yz(-w * 1.04f, 0) }; for (int i = 0; i < 8; i++) { var p = rim[i]; var q = rim[(i + 1) % 8]; Bar(Trim, new(0, p.x, p.y), new(0, q.x, q.y), .02f); }
                    for (int s = -1; s <= 1; s += 2) { Turned(Trim, new Vector3(s * .02f, 0, .06f), Quaternion.Euler(0, 90 * s, 0), 1, 16, new Vector2(0, .13f), new(.03f, .115f), new(.055f, .07f), new(.065f, 0)); Bar(Light, new(s * .034f, 0, top * .72f), new(s * .034f, 0, .22f), .009f); Bar(Light, new(s * .034f, 0, -.1f), new(s * .034f, 0, low * .72f), .009f); if (fine) for (int k = -1; k <= 1; k += 2) Bar(Light, new(s * .034f, k * w * .7f, top * .5f), new(s * .034f, k * .14f, .14f), .007f); Ball(rich ? Glow : Plate, new Vector3(s * .08f, 0, .06f), .035f); } Bar(Wood, new(.0f, -.09f, 0), new(0, .09f, 0), .02f); return (.05f, top);
                }
            case "anchor":
                {
                    float z = 1.0f * g, w = .36f * g; Grip(-.22f, .12f, .021f); Rod(Plate, .12f, z, .026f, .034f); Ring(Trim, new Vector3(0, 0, -.31f), .075f, .014f, t => new Vector3(0, Mathf.Cos(t), Mathf.Sin(t))); Bar(Trim, new(-.17f * g, 0, .26f), new(.17f * g, 0, .26f), .02f); for (int s = -1; s <= 1; s += 2) { Ball(Trim, new Vector3(s * .17f * g, 0, .26f), .03f); Vector3 Arm(float t) => new(0, s * w * Mathf.Sin(t * 1.45f), z - w * .95f * (1 - Mathf.Cos(t * 1.45f)) ); Bend(Plate, Arm, 7, t => Mathf.Lerp(.042f, .026f, t)); var e = Arm(1); Slab(Plate, .022f, .02f, Yz(e.y + s * .06f, e.z - .13f), Yz(e.y + s * .1f, e.z + .02f), Yz(e.y - s * .0f, e.z + .05f), Yz(e.y - s * .09f, e.z + .01f)); if (fine) Bar(Light, Arm(.25f) + Vector3.right * .034f, Arm(.8f) + Vector3.right * .026f, .008f); }
                    Ball(Trim, new Vector3(0, 0, z), .055f); if (rich) Ball(Glow, new Vector3(0, 0, z + .05f), .03f); Bar(Light, new(.03f, 0, .34f), new(.034f, 0, z * .85f), .007f); Bar(Light, new(-.03f, 0, .34f), new(-.034f, 0, z * .85f), .007f); return (.5f, z + .05f);
                }
            case "menhir":
                {
                    float z = .38f, h = .62f * g, w = .15f * g; Grip(-.34f, .2f, .022f); Rod(Wood, .2f, z + .1f, .026f); Rod(Trim, -.37f, -.33f, .03f); Vector2 P(float y, float t) => Yz(y * w, z + t * h); Slab(Stone, .1f * g, .045f, P(-.86f, 0), P(-1.05f, .3f), P(-.98f, .72f), P(-.55f, .97f), P(.1f, 1.04f), P(.72f, .9f), P(1.02f, .55f), P(.95f, .12f), P(.6f, -.03f));
                    Lathe(Trim, new Vector3(0, 0, z + .06f), .68f, 12, new Vector2(-.03f, w * .9f), new(-.025f, w * 1.12f), new(.025f, w * 1.12f), new(.03f, w * .9f)); for (int s = -1; s <= 1; s += 2) { float x = s * .1f * g; Vector3 R(float y, float t) => new(x, y * w, z + t * h); Bar(Light, R(0, .28f), R(0, .8f), .009f); Bar(Light, R(0, .74f), R(.42f, .58f), .008f); Bar(Light, R(0, .55f), R(.42f, .4f), .008f); if (fine) { Bar(Light, R(-.45f, .32f), R(-.45f, .66f), .007f); Bar(Light, R(-.45f, .66f), R(0, .8f), .007f); } } if (rich) for (int i = 0; i < 3; i++) Ball(Glow, new Vector3(0, (i - 1) * w * 1.4f, z + h * (1.06f + (i == 1 ? .08f : 0))), .022f); return (z, z + h);
                }
            case "staff":
                {
                    float z = .82f * g; Bend(Wood, t => new Vector3(Mathf.Sin(t * 9) * .008f, Mathf.Cos(t * 7) * .008f, Mathf.Lerp(-.78f, z - .1f, t)), 12, t => .017f + .006f * t); Rod(Trim, -.82f, -.74f, .012f, .024f); Grip(-.1f, .1f, .022f); Lathe(Trim, new Vector3(0, 0, z - .12f), 1, 10, new Vector2(-.03f, .02f), new(0, .04f), new(.03f, .024f)); for (int s = -1; s <= 1; s += 2) Bend(Trim, t => new Vector3(0, s * Mathf.Sin(t * 2.5f) * .13f * g, z - .1f + (1 - Mathf.Cos(t * 2.5f)) * .13f * g), 8, t => Mathf.Lerp(.018f, .006f, t)); if (fine) for (int s = -1; s <= 1; s += 2) Bend(Trim, t => new Vector3(s * Mathf.Sin(t * 2) * .1f * g, 0, z - .1f + (1 - Mathf.Cos(t * 2)) * .12f * g), 7, t => Mathf.Lerp(.015f, .005f, t));
                    Ball(Glow, new Vector3(0, 0, z + .04f * g), .052f * g); if (rich) Ring(Light, new Vector3(0, 0, z + .04f * g), .11f, .005f, t => new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0)); return (z - .15f, z + .16f * g);
                }
            case "orb":
                {
                    float r = .085f * g, z = .2f + r; Grip(-.11f, .06f, .018f); Ball(Trim, new Vector3(0, 0, -.13f), .026f); Lathe(Trim, default, 1, 12, new Vector2(.05f, .02f), new(.08f, .055f), new(.1f, .06f), new(.11f, .03f)); for (int k = 0; k < 4; k++) { var q = Quaternion.Euler(0, 0, 45 + k * 90); Bend(Trim, t => q * new Vector3(0, Mathf.Sin(t * 1.9f + .35f) * r * 1.2f, z - Mathf.Cos(t * 1.9f + .35f) * r * 1.2f), 5, t => Mathf.Lerp(.011f, .004f, t)); }
                    Ball(Glow, new Vector3(0, 0, z), r); Ring(Light, new Vector3(0, 0, z), r * 1.45f, .005f, t => new Vector3(Mathf.Cos(t), Mathf.Sin(t) * .94f, Mathf.Sin(t) * .34f)); if (fine) Ring(Trim, new Vector3(0, 0, z), r * 1.7f, .006f, t => new Vector3(Mathf.Cos(t) * .5f, Mathf.Sin(t), Mathf.Cos(t) * .86f)); if (rich) for (int k = 0; k < 3; k++) Ball(Light, new Vector3(Mathf.Cos(k * 2.1f), Mathf.Sin(k * 2.1f), .2f) * r * 1.9f + Vector3.forward * z, .014f); return (z - r, z + r * 1.4f);
                }
            case "tome":
                {
                    float w = .17f * g, h = .24f * g, z = .06f; for (int s = -1; s <= 1; s += 2) { var q = Quaternion.Euler(0, 0, s * 24); Vector3 P(float y, float t, float x) => q * new Vector3(x, s * y * w, 0) + Vector3.forward * (z + t * h); void Leaf(Look l, float x0, float x1, float e) { Vector3 A(int i, float x) => P(i is 1 or 2 ? 1 + e : .02f, i > 1 ? 1 + e * .6f : -e * .6f, x); Vector3[] lo = { A(0, x0), A(1, x0), A(2, x0), A(3, x0) }, hi = { A(0, x1), A(1, x1), A(2, x1), A(3, x1) }; void F(params Vector3[] c) { Face(l, c); Array.Reverse(c); Face(l, c); } F(lo); F(hi); for (int i = 0; i < 4; i++) F(lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i]); }
                        Leaf(Wood, -.012f, 0, .07f); Leaf(Paper, .001f, .034f, 0); for (int k = 0; k < 4; k++) Bar(Light, P(.16f, .84f - k * .2f, .036f), P(k == 3 ? .5f : .84f, .84f - k * .2f, .036f), .004f); foreach (var (y, t) in new[] { (1.05f, -.03f), (1.05f, 1.03f) }) Ball(Trim, P(y, t, -.004f), .018f); if (fine) Bar(Trim, P(1.06f, -.03f, -.004f), P(1.06f, 1.03f, -.004f), .008f); }
                    Bar(Trim, new(-.012f, 0, z - .03f), new(-.012f, 0, z + h + .03f), .014f); Grip(-.1f, .04f, .016f); if (rich) Ball(Glow, new Vector3(.1f, 0, z + h * .5f), .03f); return (z, z + h);
                }
            case "lantern":
                {
                    float z = .5f * g, r = .085f * g, h = .2f * g; Grip(-.24f, .1f, .018f); Rod(Wood, .1f, z - .04f, .017f); Ball(Trim, new Vector3(0, 0, -.26f), .026f); Lathe(Trim, new Vector3(0, 0, z), 1, 8, new Vector2(-.06f, .02f), new(-.02f, r * .7f), new(0, r * 1.2f), new(.018f, r * 1.2f), new(.02f, 0)); Lathe(Trim, new Vector3(0, 0, z + h), 1, 8, new Vector2(-.01f, 0), new(-.008f, r * 1.2f), new(.02f, r * 1.25f), new(.08f, r * .45f), new(.1f, .02f), new(.12f, .02f), new(.13f, 0)); for (int k = 0; k < 6; k++) { var q = U.Dir(k * U.Tau / 6); var p = new Vector3(q.x, q.z, 0) * (r * 1.02f); Bar(Trim, p + Vector3.forward * z, p + Vector3.forward * (z + h), .009f); }
                    Ball(Glow, new Vector3(0, 0, z + h * .5f), r * .72f); if (fine) Ring(Trim, new Vector3(0, 0, z + h * .5f), r * 1.16f, .007f, t => new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0)); if (rich) for (int k = 0; k < 4; k++) { float t = k * U.Tau / 4; Bar(Light, new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0) * r * 1.3f + Vector3.forward * (z + h * .5f), new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0) * r * 2 + Vector3.forward * (z + h * .5f), .009f, .002f); } return (z - .05f, z + h + .12f);
                }
            case "bell":
                {
                    float z = .26f, R = .15f * g, h = .27f * g; Grip(-.2f, .14f, .02f); Ball(Trim, new Vector3(0, 0, -.22f), .03f); Rod(Trim, .14f, z, .024f, .04f); Lathe(Plate, new Vector3(0, 0, z), 1, 20, new Vector2(-.01f, 0), new(0, R * .42f), new(.03f, R * .58f), new(h * .5f, R * .68f), new(h * .82f, R * .86f), new(h, R * 1.12f), new(h + .012f, R * 1.1f), new(h * .82f, R * .78f), new(h * .4f, R * .55f), new(.04f, 0)); foreach (float t in fine ? new[] { .3f, .78f, 1 } : new[] { .78f, 1 }) { float q = R * (t < .5f ? .66f : t < .9f ? .85f : 1.13f); Ring(Trim, new Vector3(0, 0, z + h * t), q, .01f, x => new Vector3(Mathf.Cos(x), Mathf.Sin(x), 0)); } for (int k = 0; k < 6; k++) { float t = k * U.Tau / 6; var d = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0); Bar(Light, d * R * .69f + Vector3.forward * (z + h * .42f), d * R * .79f + Vector3.forward * (z + h * .68f), .007f); }
                    Bar(Trim, new(0, 0, z + .04f), new(0, 0, z + h), .008f); Ball(rich ? Glow : Light, new Vector3(0, 0, z + h + .01f), .032f); return (z, z + h);
                }
            default: // harp
                {
                    float h = .5f * g, w = .3f * g, z = .02f; Vector3 Neck(float t) => new(0, w * t, z + h * (1 - .28f * t + .16f * Mathf.Sin(t * Mathf.PI))); Vector3 Belly(float t) => new(0, w * t * .98f - .02f, z + .02f + h * .16f * t * t); Grip(-.16f, .02f, .017f); Bend(Trim, t => new Vector3(0, -.03f * Mathf.Sin(t * Mathf.PI), Mathf.Lerp(0, z + h, t)), 7, _ => .017f); Bend(Trim, Neck, 9, t => Mathf.Lerp(.02f, .013f, t)); Bend(Wood, Belly, 7, t => Mathf.Lerp(.028f, .018f, t)); Bend(Trim, t => Vector3.Lerp(Belly(1), Neck(1), t) + Vector3.up * (.05f * Mathf.Sin(t * Mathf.PI)), 6, _ => .015f); int m = 5 + tier; for (int i = 1; i <= m; i++) { float t = i / (m + 1f); Bar(Light, Belly(t), Neck(t), .0035f); } Ball(Trim, Neck(0), .032f); Ball(rich ? Glow : Trim, Neck(1), .028f); if (fine) for (int i = 0; i < 3; i++) Ball(Light, Neck(.25f + i * .25f) + Vector3.forward * .03f, .012f); return (z, z + h);
                }
        }
    }

    static readonly Dictionary<string, (Mesh mesh, Vector2 reach)> made = new();
    /** The mesh for the hand of this rig and how far its edge reaches, from and to. */
    public static (Mesh mesh, Vector2 reach) Get(string kind, int tier, RigData d)
    {
        if (kind != "twinblade" && d.FindPart(kind + tier) is { } p) return (p.mesh, p.reach); if (made.TryGetValue(kind + tier, out var had) && had.mesh) return had; int hand = Array.IndexOf(d.bones, "sword"); var m = new Mesh { name = kind + tier, hideFlags = HideFlags.HideAndDontSave }; Vector2 reach; List<Vector3> at, no; var x = new Arms();
        if (kind == "twinblade") // the sword of the same tier, and once more the other way round
        {
            var s = d.FindPart("sword" + Mathf.Max(0, tier - 1)); reach = s.reach; var o = s.mesh; var bind = o.bindposes[hand]; at = new(); no = new(); var sv = o.vertices; var sn = o.normals; var si = o.triangles; o.GetUVs(0, x.uv); o.GetUVs(1, x.a); o.GetUVs(2, x.b); int c = sv.Length; foreach (float side in new[] { 1f, -1 }) for (int i = 0; i < c; i++) { var q = bind.MultiplyPoint3x4(sv[i]); var w = bind.MultiplyVector(sn[i]).normalized; at.Add(side > 0 ? q : new Vector3(q.x, -q.y, -.16f - q.z)); no.Add(side > 0 ? w : new Vector3(w.x, -w.y, -w.z)); }
            x.uv.AddRange(x.uv.ToArray()); x.a.AddRange(x.a.ToArray()); x.b.AddRange(x.b.ToArray()); x.ix.AddRange(si); foreach (int i in si) x.ix.Add(i + c);
        }
        else { var (r0, r1) = x.Build(kind, tier); reach = new Vector2(r0, r1); at = x.v; no = x.n; }
        int k = at.Count; m.indexFormat = k > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16; m.SetVertices(at); m.SetNormals(no); m.SetUVs(0, x.uv); m.SetUVs(1, x.a); m.SetUVs(2, x.b); m.SetUVs(3, at); m.SetUVs(4, no); m.SetColors(Repeat(Color.white, k)); m.SetTangents(Repeat(new Vector4(1, 0, 0, 1), k)); m.SetTriangles(x.ix, 0);
        var poses = new Matrix4x4[d.bones.Length]; Array.Fill(poses, Matrix4x4.identity); m.bindposes = poses; m.boneWeights = Repeat(new BoneWeight { boneIndex0 = hand, weight0 = 1 }, k).ToArray(); m.RecalculateBounds(); return made[kind + tier] = (m, reach);
    }
    static List<T> Repeat<T>(T x, int k) { var l = new List<T>(k); for (int i = 0; i < k; i++) l.Add(x); return l; }
}
