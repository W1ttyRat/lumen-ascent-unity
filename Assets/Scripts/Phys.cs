// The game's own physics: a height map plus boxes and cylinders in a grid. Kept from the browser version so running, jumping and climbing feel the same.
using System.Collections.Generic; using UnityEngine;

public class Solid
{
    public bool box, disabled, noCamera, dynamic; public Vector3 center, half; public float radius, yaw, cos = 1, sin; public string surface = "stone"; public int stamp;
    public float Top => center.y + half.y; public float Bottom => center.y - half.y;
    public static Solid Box(Vector3 c, Vector3 h, float yaw = 0) => new() { box = true, center = c, half = h, yaw = yaw };
    public static Solid Cyl(Vector3 c, float r, float hh) => new() { center = c, radius = r, half = new Vector3(r, hh, r) };
}
/** Something that walks: feet position, velocity and size. */
public class Body { public Vector3 pos, vel; public float radius, height, coyote, landSpeed; public bool onGround, hitWall, flying; public Solid ground; }
public struct Hit { public bool any; public float dist; public Solid solid; }

public class Phys
{
    public const float Gravity = 22; const float Cell = 8, Step = .5f, MinNy = .62f, Eps = 1e-4f;
    readonly LevelData level; readonly Dictionary<int, List<Solid>> grid = new(); readonly List<Solid> dynamics = new(), near = new(); int stamp = 1; public LevelData.Climb[] climbs;
    static int Key(int i, int j) => i * 73856 + j; static int Fl(float v) => Mathf.FloorToInt(v / Cell);

    public Phys(LevelData l) { level = l; climbs = (LevelData.Climb[])l.climbs.Clone(); for (int i = 0; i < l.solids.Length; i++) { var s = l.solids[i]; int k = System.Array.FindIndex(l.movers ?? new LevelData.Mover[0], m => m.solid == i); var c = Add(new Solid { dynamic = k >= 0, box = s.box, center = s.center, half = s.half, radius = s.radius, yaw = s.yaw, surface = s.surface }); if (k >= 0) movers.Add((l.movers[k], c, null)); } var g = GameObject.Find("Movers"); if (g) raft = g.transform; }
    /** A floating stone; t is what the player sees of it. */
    public void Mover(Vector3 at, Vector3 half, float yaw, float period, Vector3[] track, Transform t) { var s = Add(new Solid { box = true, dynamic = true, center = at.Up(-half.y), half = half, yaw = yaw }); movers.Add((new LevelData.Mover { period = period, track = track }, s, t)); }
    public void Climb(LevelData.Climb c) { System.Array.Resize(ref climbs, climbs.Length + 1); climbs[^1] = c; }
    readonly List<(LevelData.Mover m, Solid s, Transform t)> movers = new(); readonly Transform raft;
    /** Moves the floating platforms along their tracks and carries whoever stands on them. */
    public void Drive(float time, IEnumerable<Body> riders)
    {
        foreach (var (m, s, t) in movers) { float f = Mathf.Repeat(time / m.period, 1) * m.track.Length; int i = (int)f % m.track.Length; var p = Vector3.Lerp(m.track[i], m.track[(i + 1) % m.track.Length], f - (int)f); if (t) { t.position = p; p.y -= s.half.y; } else if (raft) raft.position = p; var d = p - s.center; s.center = p; if (d.sqrMagnitude > 1) continue; foreach (var b in riders) if (b.ground == s && b.onGround) b.pos += d; }
    }
    public Solid Add(Solid c)
    {
        c.cos = Mathf.Cos(c.yaw); c.sin = Mathf.Sin(c.yaw); if (c.dynamic) { dynamics.Add(c); return c; } float r = c.box ? new Vector2(c.half.x, c.half.z).magnitude : c.radius;
        for (int i = Fl(c.center.x - r); i <= Fl(c.center.x + r); i++) for (int j = Fl(c.center.z - r); j <= Fl(c.center.z + r); j++) { if (!grid.TryGetValue(Key(i, j), out var a)) grid[Key(i, j)] = a = new(); a.Add(c); } return c;
    }
    public float HeightAt(float x, float z) => level.HeightAt(x, z);
    List<Solid> Query(float x, float z, float r)
    {
        near.Clear(); stamp++; for (int i = Fl(x - r); i <= Fl(x + r); i++) for (int j = Fl(z - r); j <= Fl(z + r); j++) if (grid.TryGetValue(Key(i, j), out var a)) foreach (var c in a) if (c.stamp != stamp && !c.disabled) { c.stamp = stamp; near.Add(c); }
        foreach (var c in dynamics) if (!c.disabled) near.Add(c); return near;
    }
    static float Sign(float v) => v < 0 ? -1 : 1;
    /** Flat distance to a solid's side (negative inside) and the direction out of it. */
    static (float d, float nx, float nz) Sep(Solid c, float x, float z)
    {
        float dx = x - c.center.x, dz = z - c.center.z; if (!c.box) { float l = Mathf.Sqrt(dx * dx + dz * dz); return (l - c.radius, l > Eps ? dx / l : 1, l > Eps ? dz / l : 0); }
        float lx = dx * c.cos - dz * c.sin, lz = dx * c.sin + dz * c.cos, qx = Mathf.Abs(lx) - c.half.x, qz = Mathf.Abs(lz) - c.half.z, nx, nz, d;
        if (qx > 0 || qz > 0) { float ox = Mathf.Max(qx, 0), oz = Mathf.Max(qz, 0), l = Mathf.Sqrt(ox * ox + oz * oz); d = l; nx = ox / l * Sign(lx); nz = oz / l * Sign(lz); } else if (qx > qz) { d = qx; nx = Sign(lx); nz = 0; } else { d = qz; nx = 0; nz = Sign(lz); }
        return (d, nx * c.cos + nz * c.sin, -nx * c.sin + nz * c.cos);
    }
    public Vector3 Normal(float x, float z) { const float e = .35f; return new Vector3(HeightAt(x - e, z) - HeightAt(x + e, z), 2 * e, HeightAt(x, z - e) - HeightAt(x, z + e)).normalized; }
    /** Highest surface at (x, z) that is not above maxY. */
    public float Ground(float x, float z, float maxY, out Solid on, float radius = .2f) { float y = HeightAt(x, z); on = null; foreach (var c in Query(x, z, radius + .1f)) { float t = c.Top; if (t <= maxY && t > y && Sep(c, x, z).d < radius) { y = t; on = c; } } return y; }
    public float Ground(float x, float z, float maxY, float radius = .2f) => Ground(x, z, maxY, out _, radius);
    public bool Blocked(float x, float z, float y, float r) { foreach (var c in Query(x, z, r)) if (c.Top > y + .6f && c.Bottom < y + 3 && Sep(c, x, z).d < r) return true; return false; }

    public void Move(Body b, float dt)
    {
        ref var p = ref b.pos; ref var v = ref b.vel; if (!b.flying) v.y = Mathf.Max(v.y - Gravity * dt, -45); int n = Mathf.Clamp(Mathf.CeilToInt(v.magnitude * dt / (b.radius * .5f)), 1, 12); float h = dt / n; bool was = b.onGround, grounded = was; b.onGround = false; b.hitWall = false; b.landSpeed = 0; var lim = level.Edge(p.x);
        for (int s = 0; s < n; s++)
        {
            float ox = p.x, oz = p.z, step = grounded ? Step : .25f; p.x = Mathf.Clamp(p.x + v.x * h, lim.x, lim.y); p.z = Mathf.Clamp(p.z + v.z * h, lim.z, lim.w);
            for (int it = 0; it < 3; it++)
            {
                bool any = false; foreach (var c in Query(p.x, p.z, b.radius + .1f))
                {
                    if (c.Top <= p.y + step || c.Bottom >= p.y + b.height) continue; var q = Sep(c, p.x, p.z); if (q.d >= b.radius - Eps) continue;
                    float push = b.radius - q.d; p.x += q.nx * push; p.z += q.nz * push; float vn = v.x * q.nx + v.z * q.nz; if (vn < 0) { v.x -= vn * q.nx; v.z -= vn * q.nz; } any = b.hitWall = true;
                }
                if (!any) break;
            }
            if (!b.flying && HeightAt(p.x, p.z) > p.y + .02f) // too steep to walk up
            {
                var tn = Normal(p.x, p.z); if (tn.y < MinNy) { Ground(p.x, p.z, p.y + step, out var on, b.radius * .6f); if (on == null) { float l = Mathf.Max(new Vector2(tn.x, tn.z).magnitude, 1e-5f), nx = tn.x / l, nz = tn.z / l, mv = (p.x - ox) * nx + (p.z - oz) * nz; if (mv < 0) { p.x -= mv * nx; p.z -= mv * nz; } if (HeightAt(p.x, p.z) > p.y + .3f) { p.x = ox; p.z = oz; } float vn = v.x * nx + v.z * nz; if (vn < 0) { v.x -= vn * nx; v.z -= vn * nz; } b.hitWall = true; } }
            }
            float prev = p.y; p.y += v.y * h; if (v.y > 0) foreach (var c in Query(p.x, p.z, b.radius)) if (c.Bottom >= prev + b.height - .15f && c.Bottom < p.y + b.height && Sep(c, p.x, p.z).d < b.radius * .7f) { p.y = c.Bottom - b.height; v.y = 0; }
            float g = Ground(p.x, p.z, Mathf.Max(prev, p.y) + step, out var solid, b.radius * .6f), snap = grounded && v.y <= 0 ? .4f : 0;
            if (p.y <= g + snap && v.y <= .01f)
            {
                if (!was && !b.onGround) b.landSpeed = -v.y; p.y = g; b.ground = solid; b.onGround = grounded = true; Vector3 tn;
                if (solid == null && !b.flying && (tn = Normal(p.x, p.z)).y < MinNy - .07f) { p.x += tn.x * 5 * h; p.z += tn.z * 5 * h; p.y = Mathf.Max(HeightAt(p.x, p.z), p.y - 9 * h); b.onGround = grounded = false; v.y = -4; } else v.y = b.flying ? Mathf.Max(v.y, 0) : -1;
            }
            else { if (p.y < g) p.y = g; grounded = b.onGround = false; b.ground = null; }
        }
        b.coyote = b.onGround ? .12f : Mathf.Max(0, b.coyote - dt);
    }

    public Hit Ray(Vector3 o, Vector3 d, float max, bool camera = false)
    {
        float best = max; Solid hit = null; bool found = false; int seen = ++stamp;
        void Slab(float p, float r, float e, ref float t0, ref float t1) { if (Mathf.Abs(r) < 1e-6f) { if (Mathf.Abs(p) > e) t1 = -1; return; } float a = (-e - p) / r, b = (e - p) / r; if (a > b) (a, b) = (b, a); t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, b); }
        void Test(Solid c)
        {
            if (c.disabled || camera && c.noCamera) return; float t0 = 0, t1 = best; Slab(o.y - c.center.y, d.y, c.half.y, ref t0, ref t1); if (t0 > t1) return; float dx = o.x - c.center.x, dz = o.z - c.center.z;
            if (!c.box) { float A = d.x * d.x + d.z * d.z, B = dx * d.x + dz * d.z, C = dx * dx + dz * dz - c.radius * c.radius; if (A < 1e-9f) { if (C > 0) return; } else { float D = B * B - A * C; if (D < 0) return; D = Mathf.Sqrt(D); t0 = Mathf.Max(t0, (-B - D) / A); t1 = Mathf.Min(t1, (-B + D) / A); } }
            else { Slab(dx * c.cos - dz * c.sin, d.x * c.cos - d.z * c.sin, c.half.x, ref t0, ref t1); Slab(dx * c.sin + dz * c.cos, d.x * c.sin + d.z * c.cos, c.half.z, ref t0, ref t1); }
            if (t0 > t1 || t0 <= 0) return; if (t0 < best) { best = t0; hit = c; found = true; } // rays that start inside are ignored
        }
        int steps = Mathf.CeilToInt(max / (Cell * .45f)); for (int s = 0; s <= steps; s++) { float t = Mathf.Min(max, s * Cell * .45f); int i = Fl(o.x + d.x * t), j = Fl(o.z + d.z * t); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (grid.TryGetValue(Key(i + a, j + b), out var arr)) foreach (var c in arr) if (c.stamp != seen) { c.stamp = seen; Test(c); } }
        foreach (var c in dynamics) Test(c); const float st = .4f; for (float t = st; t < best; t += st) if (o.y + d.y * t < HeightAt(o.x + d.x * t, o.z + d.z * t)) { best = t - st * .5f; hit = null; found = true; break; }
        return new Hit { any = found, dist = best, solid = hit };
    }
    public bool Sees(Vector3 a, Vector3 b) { var d = b - a; float l = d.magnitude; return l < .01f || !Ray(a, d / l, l - .1f).any; }
    /** The climbable face someone touches while moving along dir, or -1. */
    public int FindClimb(Vector3 p, Vector3 dir, float radius, float reach)
    {
        for (int i = 0; i < climbs.Length; i++) { var c = climbs[i]; if (c.width <= 0) continue; float dx = p.x - c.center.x, dz = p.z - c.center.z, o = dx * c.normal.x + dz * c.normal.z, side = dx * -c.normal.z + dz * c.normal.x; if (o < -.2f || o > radius + reach || Mathf.Abs(side) > c.width / 2 || p.y < c.center.y - .8f || p.y > c.center.y + c.height - .3f || dir.x * c.normal.x + dir.z * c.normal.z > -.35f) continue; return i; }
        return -1;
    }
}
