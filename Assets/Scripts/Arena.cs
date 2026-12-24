// The boss arena: a ring of stone that rises when the fight starts and lets nobody out, and rocks inside it to hide behind.
using System.Collections.Generic; using UnityEngine;
public class Arena
{
    static readonly int[] Light = { 0xa8ff8a, 0x8adcff, 0xff8a40, 0xffc05a, 0xc07aff, 0xff6a70, 0x5ac0ff, 0xa8ff6a, 0x9a9aff, 0xff5a2a }; // the veil of each world
    const float H = 3.2f, R = 1.3f; class Rock { public GameObject go; public Vector3 pos; public int hp = 3; public float press, up = 1; public Solid solid; }
    readonly List<Rock> rocks = new(); readonly Transform root, ring; readonly GameObject veil; readonly Material mat; readonly Vector3 c; readonly float radius; float k; bool closed; int phase; Foe who;
    public Arena(LevelData l)
    {
        root = new GameObject("Arena").transform; c = l.arena; radius = l.arenaRadius; for (int i = 0; i < l.rocks.Length; i++) { var g = PropLibrary.Make("arena_rock", root); g.transform.SetPositionAndRotation(l.rocks[i], Quaternion.Euler(0, l.rockYaws[i], 0)); rocks.Add(new Rock { go = g, pos = l.rocks[i], solid = Game.phys.Add(Solid.Cyl(l.rocks[i].Up(H / 2 - .1f), R, H / 2)) }); }
        ring = new GameObject("Ring").transform; ring.SetParent(root); float F = radius + .6f; int n = Mathf.RoundToInt(F * 2.9f); for (int i = 0; i < n; i++) { var p = c + U.Dir(i * U.Tau / n) * F; p.y = Mathf.Max(c.y - .3f, Game.phys.Ground(p.x, p.z, c.y + .8f) - .1f); float w = .55f + .12f * Mathf.Sin(i * 5.1f); var g = PropLibrary.Make("arena_rock", ring); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, i * 137.5f, 0)); g.transform.localScale = new Vector3(w, .9f + .22f * Mathf.Sin(i * 3.7f), w); }
        mat = Fx.Mat("Veil"); mat.SetVector("_Col", U.Hex(Light[l.world - 1])); veil = Fx.New("veil", Fx.Tube(Vector2.one * F), mat, root); veil.transform.position = c.Up(-.2f); veil.transform.localScale = new Vector3(1, 7, 1); ring.gameObject.SetActive(false); veil.SetActive(false);
    }
    public IEnumerable<int> Broken { get { for (int i = 0; i < rocks.Count; i++) if (rocks[i].hp == 0) yield return i; } } public void Break(int i) { if (i < rocks.Count && rocks[i].hp > 0) Crush(rocks[i]); }
    void Crush(Rock r) { bool on = Net.rec; Net.rec = false; Net.Rock(rocks.IndexOf(r)); r.hp = 0; r.solid.disabled = true; r.go.SetActive(false); var p = r.pos.Up(1.4f); Fx.Burst("stone", p, null, 2.6f, default, 40); Fx.Burst("dust", p, null, 2.4f, default, 26); Game.sound.Play("stone_crumble", 1, r.pos); Fx.Shake(.25f, .3f); Net.rec = on; }
    public void Update(float dt)
    {
        var b = Game.arena == this ? Game.foes.boss : null; bool on = b is { alive: true, active: true } || Versus.On || Practice.On, show = Game.state != "cutscene"; root.gameObject.SetActive(show); if (!show) return; int stage = on ? b?.phase ?? 1 : 0; if (stage != phase || who != b) { foreach (var r in rocks) { if (r.hp == 0) { r.up = 0; r.go.SetActive(true); } r.hp = 3; r.press = 0; } phase = stage; who = b; } // what was broken stands again with every stage
        if (on && !closed) { Game.sound.Play("stone_crumble", 1, c); Fx.Shake(.2f, .9f); } closed = on; k = Mathf.Clamp01(k + (on ? dt : -dt) / 1.1f); ring.gameObject.SetActive(k > 0); veil.SetActive(k > 0); float e = 1 - Mathf.Pow(1 - k, 3); ring.localPosition = Vector3.down * (H * 1.2f * (1 - e)); mat.SetFloat("_K", e);
        foreach (var r in rocks)
        {
            if (r.hp == 0) continue; if (r.up < 1) { if (r.up > 0 || U.Flat(Game.player.pos, r.pos) > R + 1) r.up = Mathf.Min(1, r.up + dt / .9f); r.go.transform.position = r.pos.Up(-H * (1 - r.up) * (1 - r.up)); if (r.up > .3f) r.solid.disabled = false; if (r.up < 1) continue; }
            if (!on || Net.Client || b == null || b.pos.y > r.pos.y + H) continue; if (U.Flat(b.pos, r.pos) >= b.radius + R + .25f) r.press = 0; else if (b.atk is { rush: true } || (r.press += dt) > .8f) Crush(r); // a charge goes straight through, a stubborn boss breaks it down
        }
    }
    /** Keeps the hero inside while the fight lasts. */
    public void Hold(Body b) { if (!closed || b.pos.y < c.y - 4 || b.pos.y > c.y + 20) return; var d = (b.pos - c).Y(0); float l = d.magnitude, m = radius - .3f; if (l <= m || l > m + 5) return; d /= l; b.pos = (c + d * m).Y(b.pos.y); float o = Vector3.Dot(b.vel, d); if (o > 0) b.vel -= d * o; }
    /** The camera may go through the ring: the stones between it and the hero are not drawn. */
    public void Open(Vector3 cam, Vector3 hero)
    {
        if (k <= 0) return; var d = (hero - cam).Y(0); float l = Mathf.Max(d.sqrMagnitude, .01f); foreach (Transform s in ring) { float t = Mathf.Clamp01(Vector3.Dot((s.position - cam).Y(0), d) / l); bool on = U.Flat(cam + d * t, s.position) > 1.5f && U.Flat(cam, s.position) > 3.5f; if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on); }
    }
    /** How far something may go from p along v without passing the ring of stone. */
    public float Room(Vector3 p, Vector3 v, float want)
    {
        if (k <= 0) return want; var o = (p - c).Y(0); var d = v.Y(0); float m = radius - .1f, a = d.sqrMagnitude, b = Vector3.Dot(o, d), q = m * m - o.sqrMagnitude; if (a < 1e-5f || q <= 0) return want; return Mathf.Min(want, (-b + Mathf.Sqrt(b * b + a * q)) / a);
    }
    /** Is there a standing rock between a and b, seen from above? */
    public bool Hides(Vector3 a, Vector3 b) { foreach (var r in rocks) if (r.hp > 0 && r.up >= 1 && Between(a, b, r.pos)) return true; return false; }
    public static bool Between(Vector3 a, Vector3 b, Vector3 p) { var d = (b - a).Y(0); float l = d.sqrMagnitude; if (l < 1e-6f) return false; float t = Vector3.Dot((p - a).Y(0), d) / l; return t > 0 && t < 1 && U.Flat(a + d * t, p) < R * .85f; }
    /** A heavy blow on the ground: every rock it touches takes one of three hits. */
    public void Strike(Vector3 p, float r) { foreach (var x in rocks) if (x.hp > 0 && x.up >= 1 && U.Flat(p, x.pos) < r + R && --x.hp < 1) Crush(x); }
}
