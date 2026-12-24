// The rooms of the depths: halls that lock until their guards are dead, chasms, shafts, lifts, traps, turning beams, puzzles, hidden vaults and the ring of the mini-boss. Each is built in its own frame: x to the right, z onward, the door in the middle of the near wall.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
public partial class Depths
{
    const float Ring = 17, Door2 = 2, Tall = 5; static readonly Color[] Hue = { U.Hex(0xff4a3a), U.Hex(0xffc23a), U.Hex(0x5aff7a), U.Hex(0x4aa8ff) }; static readonly string[] Hues = { "red", "gold", "green", "blue" };
    static Room Sized(Room r)
    {
        (float w, float l, float h) q = r.kind switch { "H" => (21, 25, 0), "A" => (10, 26, 0), "T" => (8, 4 + 6.5f * r.arg.Length, 0), "G" => (17, 9 + r.arg.Sum(Need), 0), "S" => (15, 14 + 6 * int.Parse(r.arg), 6.2f * int.Parse(r.arg)), "L" => (16, 24, 12), "W" => (24, 30, 0), "P" => (19, 20, 0), "V" => (25, 25, 0), "M" => (19, 21, 0), "K" => (19, 13, 0), _ => throw new Exception("no room " + r.kind) }; (r.w, r.l, r.rise) = q; return r;
    }
    static float Need(char c) => c switch { 'F' => 13.5f, 'M' => 6.6f, _ => 5.6f };
    Room cur; Vector3 L(float x, float y, float z) => kit.At(x, y, z); void Go(float x, float y, float z, Func<bool> until = null, Transform on = null) => cur.nodes.Add(new Node { pos = L(x, y, z), until = until, on = on });
    static readonly Vector3 up = Vector3.up; static Vector3 V(float x, float y, float z) => new(x, y, z);

    void Raise(Room r)
    {
        cur = r; r.go = new GameObject($"room {r.id} {r.kind}"); r.root = r.go.transform; r.root.SetParent(root, false); kit.root = r.root; if (r.id > 0) Passage(halls[r.id - 1], r); kit.o = r.o; kit.q = Quaternion.Euler(0, r.d * 90, 0);
        switch (r.kind) { case "start": Start(r); break; case "H": Guards(r, int.Parse(r.arg), 4, true); break; case "A": Guards(r, 1, 6, false); break; case "T": Traps(r); break; case "G": Gap(r); break; case "S": Shaft(r); break; case "L": Lift(r); break; case "W": Wheel(r); break; case "P": Plates(r); break; case "V": Levers(r); break; case "M": Mirrors(r); break; case "K": Vault(r); break; case "boss": Boss(r); break; }
        kit.Flush(r.root); r.go.SetActive(false);
    }

    // ---------------------------------------------------------------- walls, floors and doors
    float Side => th.open ? 1.1f : th.wall; void Unseen(float x0, float x1, float y0, float y1, float z0, float z1) => Game.phys.Add(new Solid { box = true, center = L((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), half = V(x1 - x0, y1 - y0, z1 - z0) / 2, yaw = kit.Yaw, noCamera = true });
    void Floor(float x0, float x1, float z0, float z1, float y = 0, float deep = 1.4f) { kit.Box("floor", x0, x1, y - .3f, y, z0, z1); kit.Box("wall", x0 + .1f, x1 - .1f, y - deep, y - .3f, z0 + .1f, z1 - .1f); }
    /** A wall along z at x, or along x at z when across. */
    void Wall(float a, float b0, float b1, float y0, float y1, bool across)
    {
        void B(string m, float p0, float p1, float q0, float q1, float s0, float s1, bool solid = false) { Vector3 c = across ? V((q0 + q1) / 2, (s0 + s1) / 2, (p0 + p1) / 2) : V((p0 + p1) / 2, (s0 + s1) / 2, (q0 + q1) / 2), h = (across ? V(q1 - q0, s1 - s0, p1 - p0) : V(p1 - p0, s1 - s0, q1 - q0)) / 2; kit.Block(m, c, h); if (solid) kit.Solid(c, h); }
        B("wall", a - .5f, a + .5f, b0, b1, y0, y1, true); float n = b1 - b0; if (y1 - y0 < 2) { B("trim", a - .6f, a + .6f, b0, b1, y1 - .1f, y1 + .15f); return; } B("trim", a - .68f, a + .68f, b0, b1, y0, y0 + .55f); B("trim", a - .64f, a + .64f, b0, b1, y1 - .4f, y1 + .1f); // plinth and coping
        for (int i = 0; i < n * (y1 - y0) / 9; i++) { float z = kit.R(b0 + .8f, b1 - .8f), y = kit.R(y0 + 1, y1 - 1), w = kit.R(.35f, .8f), h = kit.R(.18f, .34f), d = kit.R(.53f, .6f); B("wall", a - d, a + d, z - w, z + w, y - h, y + h); } // some stones stand out
        for (float z = b0 + 3; z < b1 - 2; z += 6) B("trim", a - .85f, a + .85f, z - .4f, z + .4f, y0, y1 - .4f);
    }
    /** A wall with a doorway in the middle. */
    void Front(float z, float w, float y0, float y1)
    {
        Wall(z, -w / 2 - 1, -Door2, y0, y1, true); Wall(z, Door2, w / 2 + 1, y0, y1, true); kit.Box("wall", -Door2 - .1f, Door2 + .1f, y0 + Tall, Mathf.Max(y1, y0 + Tall + 1), z - .5f, z + .5f); foreach (int s in new[] { -1, 1 }) { kit.Block("trim", V(s * (Door2 + .1f), y0 + Tall / 2, z), V(.32f, Tall / 2, .72f)); kit.Block("trim", V(s * 1.15f, y0 + Tall - .05f, z), V(1.15f, .3f, .74f), Quaternion.Euler(0, 0, -s * 13)); } kit.Block("accent", V(0, y0 + Tall + .3f, z), V(.4f, .5f, .8f));
    }
    /** Four walls, doors at both ends, the far one higher when the room rises. */
    void Shell(Room r, bool floor = true, float y0 = 0)
    {
        float w = r.w / 2, top = r.rise + (th.open ? 6.4f : th.wall); if (floor) Floor(-w, w, 0, r.l); foreach (int s in new[] { -1, 1 }) { if (th.open && r.rise == 0) { Wall(s * (w + .5f), 0, r.l, y0, Side, false); Unseen(s * (w + .5f) - .5f, s * (w + .5f) + .5f, 0, 16, 0, r.l); } else { Wall(s * (w + .5f), 0, r.l, y0, r.rise + (th.open ? 1.4f : th.wall), false); if (th.open) Unseen(s * (w + .5f) - .5f, s * (w + .5f) + .5f, 0, r.rise + 16, 0, r.l); } }
        Front(-.0f + .5f, r.w, 0, th.open ? 6.4f : th.wall); Front(r.l - .5f, r.w, r.rise, top); if (r.rise > 0) kit.Box("wall", -w, w, y0, r.rise - .3f, r.l - 1, r.l); if (th.open) foreach (float z in new[] { .5f, r.l - .5f }) Unseen(-w - 1, w + 1, z < 1 ? 6 : r.rise + 6, r.rise + 16, z - .5f, z + .5f);
    }
    class Door { public Solid s; public Transform go; public float k = 1, y; public bool open = true, was = true; }
    /** Bars that come down in a doorway. */
    Door Bars(Room r, float z, float y, bool open)
    {
        var d = new Door { open = open, was = open, k = open ? 1 : 0, y = y }; d.s = Game.phys.Add(new Solid { box = true, center = L(0, y + Tall / 2, z), half = V(Door2, Tall / 2, .25f), yaw = kit.Yaw, noCamera = true, disabled = open });
        d.go = kit.Thing("bars", V(0, y, z), () => { for (int i = 0; i < 7; i++) { float x = -1.8f + i * .6f; kit.Block("metal", V(x, Tall / 2, 0), V(.07f, Tall / 2, .07f)); kit.Turn("metal", V(x, 0, 0), 5, Quaternion.Euler(180, 0, 0), .1f, 0, 0, .3f); } foreach (float h in new[] { .9f, 2.3f, 3.7f }) kit.Block("metal", V(0, h, 0), V(1.9f, .08f, .1f)); kit.Block("glow", V(0, 2.3f, 0), V(.25f, .25f, .14f), Quaternion.Euler(0, 0, 45)); });
        var at = d.go.position; r.tick += dt => { if (d.open != d.was) { d.was = d.open; Game.sound.Play("stone_crumble", .8f, at); } d.k = Mathf.MoveTowards(d.k, d.open ? 1 : 0, dt * (d.open ? .8f : 2.5f)); d.s.disabled = d.k > .6f; d.go.position = at.Up(-(Tall + .4f) * d.k * d.k); }; return d;
    }
    /** What stands along the walls of an ordinary room. */
    void Furnish(Room r, float from, float to, float lamps = 6.5f)
    {
        float w = r.w / 2 - .1f; foreach (int s in new[] { -1, 1 }) { bool lamp = s > 0; for (float z = from; z < to; z += lamps / 2) { lamp = !lamp; if (lamp) kit.Torch(V(s * (w - .7f), 0, z), 5.5f, 15); else if (!th.open) kit.Dress(V(s * w, 0, z), -s * 90); else if (kit.Chance(.45f)) kit.Dress(V(s * w, 0, z), -s * 90); } }
    }
    void Abyss(Room r, float z0, float z1) { kit.Block("abyss", V(0, level.killY + .6f - r.o.y, (z0 + z1) / 2), V(r.w / 2, .1f, (z1 - z0) / 2)); foreach (float z in new[] { z0, z1 }) kit.Box("wall", -r.w / 2, r.w / 2, -12, -1, z == z0 ? z - .6f : z, z == z0 ? z : z + .6f); foreach (int s in new[] { -1, 1 }) kit.Block("wall", V(s * (r.w / 2 + .5f), -6, (z0 + z1) / 2), V(.5f, 6, (z1 - z0) / 2)); }
    Vector3 Up2(Vector3 p) => p.Y(Game.phys.Ground(p.x, p.z, p.y + 1)); void Spawn(string type, float x, float y, float z) => spawns.Add(new LevelData.Spawn { type = type, pos = L(x, y, z), level = lvl, patrol = 2 }); string Foe(bool big = false) { var a = big ? th.elites : th.foes; return a[kit.Pick(a.Length)]; }
    void Chest(float x, float z, float yaw, int tier = 0, float y = 0) => chests.Add(new LevelData.Spot { pos = L(x, y, z), yaw = kit.q.eulerAngles.y + yaw, tier = tier });

    void Passage(Hall h, Room r)
    {
        kit.o = h.o; kit.q = Quaternion.Euler(0, h.d * 90, 0); float H = th.open ? 1.1f : 6, e = h.len, y = h.up; Floor(-2.5f, 2.5f, 0, e - (y > 0 ? 2.4f : 0)); if (y > 0) for (int i = 0; i < 4; i++) { float s = e - 2.4f + i * .6f; kit.Box("trim", -2.5f, 2.5f, -1, (i + 1) * y / 4 - .02f, s, s + .62f); } Floor(-2.5f, 2.5f, e, e + 5, y);
        void W(float a, float b0, float b1, float base0, bool across) { Wall(a, b0, b1, base0 - .5f, base0 + H, across); if (th.open) { if (across) Unseen(b0, b1, base0, base0 + 16, a - .5f, a + .5f); else Unseen(a - .5f, a + .5f, base0, base0 + 16, b0, b1); } }
        foreach (int s in new[] { -1, 1 }) { W(s * 3, 0, e, y / 2, false); if (h.turn != s) W(s * 3, e, e + 5, y, false); } if (h.turn != 0) W(e + 5.5f, -3.5f, 3.5f, y, true); kit.Torch(V(h.turn > 0 ? -1.9f : 1.9f, h.turn == 0 ? 0 : y, h.turn == 0 ? e / 2 - 1 : e + 4.3f), 5, 12);
        cur.nodes.Add(new Node { pos = L(0, 0, 1) }); cur.nodes.Add(new Node { pos = L(0, y, e + 2.5f) }); if (r.id is 4 or 7 || r.kind == "boss") beacons.Add(new LevelData.Spot { pos = L(0, y, e + 1.4f), radius = 3 }); else if (e > 8 && kit.Chance(.6f)) sacks.Add(L(1.8f, 0, e / 2)); if (r.kind == "boss") potions.Add(L(-1.8f, 0, e / 2));
    }

    // ---------------------------------------------------------------- the rooms
    void Start(Room r)
    {
        float w = r.w / 2; Floor(-w, w, 0, r.l); foreach (int s in new[] { -1, 1 }) { Wall(s * (w + .5f), 0, r.l, 0, Side, false); if (th.open) Unseen(s * (w + .5f) - .5f, s * (w + .5f) + .5f, 0, 16, 0, r.l); kit.Column(V(s * 4, 0, 4), .55f, th.open ? 5 : 7.5f); kit.Column(V(s * 4, 0, 9.5f), .55f, th.open ? 5 : 7.5f); }
        Wall(.5f, -w - 1, w + 1, 0, th.open ? 6.4f : th.wall, true); Front(r.l - .5f, r.w, 0, th.open ? 6.4f : th.wall); Furnish(r, 2.5f, 12); var g = Stand(L(0, 0, 2), kit.Yaw, "Go back up", r.root); Link(door, g); beacons.Add(new LevelData.Spot { pos = L(0, 0, 8.4f), radius = 3.4f }); Go(0, 0, 5); Go(0, 0, r.l - 1.5f);
    }
    /** The guards of a hall come in waves; the doors stay shut until the last one is dead. */
    void Guards(Room r, int waves, int each, bool hall)
    {
        Shell(r); float w = r.w / 2; if (hall) foreach (int s in new[] { -1, 1 }) foreach (float z in new[] { 7f, 18 }) kit.Column(V(s * 5.6f, 0, z), .7f, th.open ? 6 : 8); Furnish(r, 3.5f, r.l - 2, hall ? 7 : 8); var a = Bars(r, .5f, 0, true); var b = Bars(r, r.l - .5f, 0, false); var alive = new List<Foe>(); float next = 0; int wave = 0; if (hall && waves > 2) Chest(w - 2, r.l - 2.4f, 215, 1); potions.Add(L(-w + 1.6f, 0, r.l - 1.8f)); var frame = (kit.o, kit.q);
        void Fill()
        {
            bool last = wave == waves - 1; int n = each + (wave > 0 ? 1 : 0) + (Game.heroes.Count - 1); for (int i = 0; i < n; i++)
            {
                string type = i == 0 && (last || each > 5) || last && waves > 2 && i == 1 ? Foe(true) : Foe(); for (int k = 0; k < 12; k++) { float x = UnityEngine.Random.Range(-w + 2, w - 2), z = hall ? UnityEngine.Random.Range(8, r.l - 3) : i % 2 > 0 ? UnityEngine.Random.Range(2.5f, 5) : UnityEngine.Random.Range(r.l - 8, r.l - 3); var p = frame.o + frame.q * V(x, 0, z); if (Game.phys.Blocked(p.x, p.z, p.y, .9f) || Game.heroes.Exists(h => U.Flat(h.pos, p) < 3)) continue; var f = Game.foes.QuestFoe(type, p, lvl); f.state = "spawning"; alive.Add(f); break; }
            }
        }
        r.hear = k => { if (k == -1) { a.open = Game.heroes.Count > 1; next = .5f; wave = 0; Game.sound.Play("horror_call", .8f, r.Mid); } if (k == -2) a.open = b.open = true; }; r.reset = () => { a.open = true; foreach (var f in alive) if (Game.foes.list.Contains(f)) Game.foes.Remove(f); alive.Clear(); next = 0; wave = 0; };
        float from = hall ? 4 : 9; r.tick += dt =>
        {
            if (r.done) { a.open = b.open = true; return; } if (!r.begun) { if (P.alive && Inside(r, P.pos) && Vector3.Dot(P.pos - r.o, Fwd(r.d)) > from) Do(Begin, r); return; } if (Net.Client) return; if (Alone(r) && Game.state != "cutscene") { if ((wait += dt) > 2.5f) { wait = 0; Do(Back, r); } return; } wait = 0;
            if (next > 0) { if ((next -= dt) <= 0) Fill(); return; } alive.RemoveAll(f => !f.alive || !Game.foes.list.Contains(f)); if (alive.Count > 0) return; if (++wave >= waves) Do(Clear, r); else { Do(Wave, r, wave); next = 1.1f; }
        };
        r.say = () => r.done ? null : !r.begun ? null : waves > 1 ? $"Defeat the guards, wave {r.n + 1} of {waves}" : "It is an ambush"; Go(0, 0, 2); Go(0, 0, hall ? 12 : 11, () => r.done); Go(0, 0, r.l - 1.6f);
    }

    /** Hurts the hero of this machine, as hard as an enemy of this place would. */
    float sore; void Hit(Vector3 dir, float k = 1.1f, bool heavy = false) { if (Game.clock < sore && sore - Game.clock < 2) return; sore = Game.clock + .7f; if (P.TakeDamage(Game.rpg.FoeStats(th.foes[0], lvl).dmg * k, null, dir, heavy, heavy ? 9 : 4) == "hit") Fx.Shake(.25f, .25f); }
    static float Beat(float period, float phase) => Mathf.Repeat(Game.clock / period + phase, 1);
    void Traps(Room r)
    {
        Shell(r); foreach (int s in new[] { -1, 1 }) for (int i = 0; i <= r.arg.Length; i++) kit.Torch(V(s * (r.w / 2 - .5f), 0, 2.2f + i * 6.5f), 3.6f, 10); Go(0, 0, 1.6f); for (int i = 0; i < r.arg.Length; i++) { float z = 4.6f + i * 6.5f, ph = i * .37f; Func<float, bool> safe = r.arg[i] switch { 'S' => Spikes(r, z, ph), 'B' => Blade(r, z + 1.6f, ph), _ => Flames(r, z, ph) }; Go(0, 0, z - 1.4f, () => safe(0) && safe(.45f) && safe(.9f)); Go(0, 0, z + 4.9f); }
        r.say = () => "Mind the traps";
    }
    /** Points that shoot out of the floor. They show themselves a moment before. */
    Func<float, bool> Spikes(Room r, float z, float ph)
    {
        float w = r.w / 2 - .3f; const float per = 2.8f; kit.Block("dark", V(0, .02f, z + 1.7f), V(w, .03f, 1.7f)); var t = kit.Thing("spikes", V(0, 0, z), () => { for (float x = -w + .4f; x < w; x += .8f) for (float q = .4f; q < 3.4f; q += .85f) kit.Turn("metal", V(x, 0, q), 5, null, .17f, 0, 0, 1.25f); }); var at = t.position; var (o, q) = (kit.o, kit.q); bool was = false;
        float K(float later) { float b = Beat(per, ph + later / per); return b < .46f ? 0 : b < .6f ? .16f : b < .64f ? .16f + (b - .6f) * 21 : b < .9f ? 1 : (1 - b) * 10; }
        r.tick += _ => { if (!r.go.activeSelf) return; float k = K(0); t.position = at.Up(-1.3f * (1 - k)); bool on = k > .6f; if (on && !was && Near(at, 18)) Game.sound.Play("hit_stone", .5f, at); was = on; if (!on) return; var p = Quaternion.Inverse(q) * (P.pos - o); if (Mathf.Abs(p.x) < w && p.z > z - .1f && p.z < z + 3.5f && p.y < 1 && p.y > -1) Hit(default); }; return s => K(s) < .2f;
    }
    /** A blade that swings across. */
    Func<float, bool> Blade(Room r, float z, float ph)
    {
        const float len = 6.2f, per = 3; kit.Block("trim", V(0, len + 1, z), V(r.w / 2, .3f, .4f)); var t = kit.Thing("blade", V(0, len + .9f, z), () => { kit.Block("metal", V(0, -len / 2, 0), V(.07f, len / 2, .07f)); kit.Turn("metal", V(0, -len + .1f, -.05f), 20, Quaternion.Euler(90, 0, 0), 0, 0, 1.15f, .05f, 0, .1f); kit.Block("dark", V(0, -len + .1f, 0), V(.25f, .25f, .14f)); }); var q0 = t.rotation; bool was = false;
        float A(float later) => 58 * Mathf.Sin((Beat(per, ph + later / per)) * U.Tau); Vector3 Edge(float a) => t.position + q0 * Quaternion.Euler(0, 0, a) * V(0, -len + .1f, 0);
        r.tick += _ => { if (!r.go.activeSelf) return; float a = A(0); t.rotation = q0 * Quaternion.Euler(0, 0, a); bool side = a > 0; if (side != was && Near(t.position, 16)) Game.sound.Play("swing_heavy", .6f, t.position); was = side; var d = P.pos.Up(.9f) - Edge(a); if (Mathf.Abs(Vector3.Dot(d, q0 * Vector3.forward)) < .5f && d.magnitude < 1.5f) Hit(q0 * V(side ? -1 : 1, 0, 0), 1.3f, true); }; return s => Mathf.Abs(A(s)) > 30;
    }
    /** Fire out of the walls, from the left and the right in turn. */
    Func<float, bool> Flames(Room r, float z, float ph)
    {
        const float per = 4.2f; float w = r.w / 2; foreach (int s in new[] { -1, 1 }) { float q = z + (s > 0 ? 2.4f : .8f); kit.Block("dark", V(s * (w - .1f), 1.1f, q), V(.35f, .5f, .5f)); kit.Turn("metal", V(s * (w - .4f), 1.1f, q), 8, Quaternion.Euler(0, 0, s * 90), .32f, 0, .2f, .3f, .12f, .3f); kit.Block("dark", V(0, .015f, q), V(w, .025f, .7f)); } var (o, rot) = (kit.o, kit.q); float puff = 0;
        bool On(int s, float later) { float b = Beat(per, ph + (s > 0 ? .5f : 0) + later / per); return b > .58f && b < .8f; } r.tick += dt =>
        {
            if (!r.go.activeSelf || !Near(o + rot * V(0, 0, z), 32)) return; bool flick = (puff -= dt) <= 0; if (flick) puff = .05f; var p = Quaternion.Inverse(rot) * (P.pos - o); foreach (int s in new[] { -1, 1 }) { float q = z + (s > 0 ? 2.4f : .8f); if (!On(s, 0)) { if (flick && On(s, .5f)) Fx.Burst("fire", o + rot * V(s * (w - .8f), 1.1f, q), kit.light, .4f, default, 3); continue; } if (flick) Fx.Burst("fire", o + rot * V(s * (w - .8f), 1.1f, q), null, 1.3f, rot * V(-s * 11, 0, 0), 9); if (Mathf.Abs(p.z - q) < .85f && p.y < 1.9f && p.y > -1) { Hit(default, .8f); P.Burn(3); } }
        };
        return s => !On(-1, s) && !On(1, s);
    }

    /** Stones over nothing: S stands, C crumbles, M moves from side to side, F is a ferry. Nobody should have to wait on a C, so an S comes before every F. */
    void Gap(Room r)
    {
        Shell(r, false, -.5f); float w = r.w / 2; Floor(-w, w, 0, 4.5f, 0, 12); Floor(-w, w, r.l - 4.5f, r.l, 0, 12); Abyss(r, 4.5f, r.l - 4.5f); foreach (int s in new[] { -1, 1 }) { kit.Torch(V(s * (w - 1), 0, 3.4f)); kit.Torch(V(s * (w - 1), 0, r.l - 3.2f)); } Go(0, 0, 2); Go(0, 0, 3.9f); float z = 4.5f, x = 0, y = 0; int i = 0; Func<bool> go = null; void Ready(Func<bool> f) { var n = cur.nodes[^1]; var old = n.until; n.until = old == null ? f : () => old() && f(); }
        foreach (char c in r.arg)
        {
            i++; if (c == 'F')
            {
                float a = z + 1.9f, b = z + 13.5f - .7f; var t = Raft(r, V(x, 0, a), 1.7f, 9, new[] { V(x, 0, a), V(x, 0, a), V(0, .8f, b), V(0, .8f, b) }); Vector3 near = L(x, 0, a), far = L(0, .8f, b); Ready(() => U.Flat(t.position, near) < .8f); Go(x, 0, a, () => U.Flat(t.position, far) < .7f, t); x = 0; y = .8f; z += 13.5f; continue;
            }
            float step = Need(c), s = z + step - 1.35f; float nx = c == 'M' ? 0 : Mathf.Clamp(x + (kit.Chance(.5f) ? 1 : -1) * kit.R(1, 2.4f), -4, 4), ny = Mathf.Clamp(y + kit.R(-.5f, .9f), -.4f, 1.6f); if (c == 'M') ny = Mathf.Min(ny, .8f);
            if (c == 'M') { var t = Raft(r, V(0, ny, s), 1.6f, 7, new[] { V(-4, ny, s), V(-4, ny, s), V(4, ny, s), V(4, ny, s) }); var mid = L(x, ny, s); Ready(() => U.Flat(t.position, mid) < 1.6f); Go(0, ny, s, null, t); x = 0; }
            else if (c == 'C') { Crumble(r, V(nx, ny, s), 1.35f); Go(nx, ny, s); x = nx; }
            else { kit.Block("floor", V(nx, ny - .2f, s), V(1.4f, .2f, 1.4f), Quaternion.Euler(0, kit.R(-9, 9), 0), .1f); for (int k = 0; k < 6; k++) kit.Block("wall", V(nx + kit.R(-.1f, .1f), ny - 1.2f - k * 1.9f, s + kit.R(-.1f, .1f)), V(1.15f - k * .05f, .98f, 1.15f - k * .05f), Quaternion.Euler(0, kit.R(-12, 12), 0), .15f); kit.Solid(V(nx, ny - 6, s), V(1.35f, 6, 1.35f)); if (i == 2) sacks.Add(L(nx + .8f, ny, s)); Go(nx, ny, s); x = nx; }
            y = ny; z += step;
        }
        Go(0, 0, r.l - 2); r.say = () => "Cross the chasm";
    }
    /** A stone that moves on a track and carries whoever stands on it. */
    Transform Raft(Room r, Vector3 at, float half, float period, Vector3[] track)
    {
        var t = kit.Thing("raft", at, () => { kit.Block("floor", V(0, -.15f, 0), V(half, .15f, half), null, .08f); kit.Block("trim", V(0, -.4f, 0), V(half * .9f, .16f, half * .9f), null, .12f); kit.Turn("dark", V(0, -.5f, 0), 6, Quaternion.Euler(180, 0, 0), half * .8f, 0, half * .4f, .7f, 0, 1.3f); kit.Block("glow", V(0, -.3f, 0), V(half * 1.02f, .035f, half * 1.02f)); }); foreach (var m in t.GetComponentsInChildren<MeshRenderer>()) shifts.Add((m.sharedMaterial, t));
        Game.phys.Mover(L(at.x, at.y, at.z), V(half, .3f, half), kit.Yaw, period, track.Select(p => L(p.x, p.y, p.z)).ToArray(), t); return t;
    }
    /** Falls a moment after somebody stepped on it, and comes back. */
    void Crumble(Room r, Vector3 at, float half)
    {
        var t = kit.Thing("loose stone", at, () => { for (int i = 0; i < 4; i++) kit.Block("wall", V((i % 2 - .5f) * half, -.2f, (i / 2 - .5f) * half), V(half * .49f, .2f, half * .49f), Quaternion.Euler(kit.R(-3, 3), 0, kit.R(-3, 3)), .08f); kit.Block("dark", V(0, -.45f, 0), V(half * .7f, .1f, half * .7f)); }); foreach (var m in t.GetComponentsInChildren<MeshRenderer>()) shifts.Add((m.sharedMaterial, t)); var s = kit.Solid(at + up * -.3f, V(half, .3f, half)); var p0 = t.position; float k = 0;
        r.tick += dt => { if (k == 0) { if (P.body.ground == s && P.body.onGround) { k = .001f; Game.sound.Play("stone_crumble", .7f, p0); } return; } k += dt; if (k < .8f) { t.position = p0 + V(Mathf.Sin(k * 70), 0, Mathf.Cos(k * 57)) * .04f; return; } s.disabled = k < 4; float f = k - .8f; t.position = p0.Up(k < 3.4f ? -9 * f * f : -.0f); if (k > 1.9f) t.gameObject.SetActive(k > 3.4f); if (k > 4) { k = 0; t.position = p0; } };
    }

    /** One wall after another, with a landing between them. */
    void Shaft(Room r)
    {
        int n = int.Parse(r.arg); float w = r.w / 2, h = 6.2f; Shell(r, false, -1); Floor(-w, w, 0, 7.5f); Go(0, 0, 2); kit.Torch(V(-w + 1, 0, 2.4f)); kit.Torch(V(w - 1, 0, 2.4f)); kit.Dress(V(-w, 0, 5), 90);
        for (int i = 0; i < n; i++)
        {
            float z = 7.5f + i * 6, y = i * h, x = i % 2 == 0 ? -4 : 4; bool last = i == n - 1; float to = last ? r.l : z + 6.5f; kit.Box("wall", -w, w, y - 1, y + h - .3f, z, to); kit.Box("floor", -w, w, y + h - .3f, y + h, z - .06f, to); foreach (float q in new[] { x - 2.2f, x + 2.2f }) { kit.Block("trim", V(q, y + h / 2, z), V(.22f, h / 2, .25f)); kit.Block("glow", V(q, y + h / 2, z - .27f), V(.05f, h / 2 - .4f, .03f)); }
            for (float a = .5f; a < h; a += .62f) for (int k = 0; k < 3; k++) kit.Block("trim", V(x + (k - 1) * 1.3f + kit.R(-.4f, .4f), y + a + kit.R(-.1f, .1f), z - .1f), V(kit.R(.22f, .42f), .11f, .2f), Quaternion.Euler(0, kit.R(-10, 10), kit.R(-8, 8)), .05f); Game.phys.Climb(new LevelData.Climb { center = L(x, y, z), normal = -(kit.q * Vector3.forward), width = 4.2f, height = h });
            Go(x, y, z - 1.6f); Go(x, y, z - .5f); Go(x, y + h, z + 1.6f); kit.Torch(V(-x * 1.5f, y + h, to - .9f)); if (last) break; kit.Dress(V(x * 1.4f, y + h, to), 180); Spawn(i == 0 ? th.foes[^1] : Foe(), -x, y + h, z + 3); Spawn(Foe(), -x * .4f, y + h, z + 4); if (i == 0) sacks.Add(L(x * 1.6f, y + h, z + 1.2f));
        }
        Go(0, r.rise, r.l - 1.6f); r.say = () => "Climb the shaft";
    }
    /** Two stones that rise and sink, with a landing between them. */
    void Lift(Room r)
    {
        float w = r.w / 2, h = r.rise / 2; Shell(r, false, -.5f); Floor(-w, w, 0, 6, 0, 12); Abyss(r, 6, 18); kit.Box("wall", 1, w, -12, h - .3f, 7, 12); kit.Box("floor", 1, w, h - .3f, h, 6.95f, 12); kit.Box("wall", -w, w, -12, r.rise - .3f, 18, r.l); kit.Box("floor", -w, w, r.rise - .3f, r.rise, 17.9f, r.l); kit.Torch(V(w - 1, 0, 2.4f)); kit.Torch(V(-w + 1, 0, 2.4f)); kit.Torch(V(w - 1, h, 11.2f)); kit.Torch(V(w - 1.2f, r.rise, 20)); kit.Torch(V(-w + 1.2f, r.rise, 20));
        var a = Raft(r, V(-1.6f, 0, 8.2f), 2, 11, new[] { V(-1.6f, 0, 8.2f), V(-1.6f, 0, 8.2f), V(-1.6f, h, 8.2f), V(-1.6f, h, 8.2f) }); var b = Raft(r, V(3, h, 14.9f), 2.4f, 11, new[] { V(3, h, 14.9f), V(3, h, 14.9f), V(3, r.rise, 14.9f), V(3, r.rise, 14.9f) }); float a0 = L(0, 0, 0).y, a1 = L(0, h, 0).y, a2 = L(0, r.rise, 0).y;
        Go(0, 0, 2); Go(-1.6f, 0, 5.2f, () => a.position.y < a0 + .3f); Go(-1.6f, 0, 8.2f, () => a.position.y > a1 - .25f, a); Go(2.6f, h, 8.6f); Go(3, h, 11.3f, () => b.position.y < a1 + .3f); Go(3, h, 14.9f, () => b.position.y > a2 - .25f, b); Go(3, r.rise, 19.4f); Go(0, r.rise, r.l - 1.6f); Spawn(th.foes[^1], 5, h, 10); Spawn(th.foes[^1], -4, r.rise, 20.5f); sacks.Add(L(6.6f, h, 8.2f)); r.say = () => "Ride up";
    }
    /** An island with beams that turn at the height of the knees. */
    void Wheel(Room r)
    {
        Shell(r, false, -.5f); float w = r.w / 2, c = r.l / 2; Floor(-w, w, 0, 3.5f, 0, 12); Floor(-w, w, r.l - 3.5f, r.l, 0, 12); Abyss(r, 3.5f, r.l - 3.5f); const float R = 8.6f; kit.Turn("floor", V(0, -.3f, c), 28, null, R, 0, R, .3f, 0, .3f); kit.Turn("wall", V(0, 0, c), 28, null, 3, -9, R * .75f, -2, R - .1f, -.3f); Game.phys.Add(new Solid { center = L(0, -1, c), radius = R, half = V(R, 1, R) }); foreach (int s in new[] { -1, 1 }) { kit.Box("floor", -1.4f, 1.4f, -.4f, 0, s < 0 ? 3.4f : c + R - .4f, s < 0 ? c - R + .4f : r.l - 3.4f); kit.Torch(V(s * (w - 1), 0, 2)); kit.Torch(V(s * (w - 1), 0, r.l - 2)); }
        kit.Column(V(0, 0, c), 1, 5); kit.Lamp(V(0, 3.4f, c - 1.8f), 5, 13); kit.Lamp(V(0, 3.4f, c + 1.8f), 5, 13); const int arms = 3; var t = kit.Thing("beams", V(0, .45f, c), () => { for (int i = 0; i < arms; i++) { var q = Quaternion.Euler(0, i * 360f / arms, 0); kit.Block("metal", q * V(0, 0, R / 2 + .4f), V(.13f, .13f, R / 2 - .5f), q); kit.Block("glow", q * V(0, .15f, R / 2 + .4f), V(.04f, .03f, R / 2 - .6f), q); for (float z = 2; z < R - .5f; z += 1) kit.Turn("metal", q * V(0, 0, z), 5, Quaternion.Euler(0, 0, 90), .1f, .1f, 0, .4f); } }); var at = L(0, 0, c); float y0 = kit.Yaw; const float speed = 1.15f; float Turn() => y0 + Game.clock * speed;
        r.tick += _ => { if (!r.go.activeSelf) return; float a = Turn(); t.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); var p = P.pos - at; float l = p.Y(0).magnitude; if (l > R || l < 1.1f || p.y > .72f || p.y < -.6f) return; for (int i = 0; i < arms; i++) { float d = U.Wrap(U.Yaw(p) - a - i * U.Tau / arms) * l; if (d > -.35f && d < .6f) { Hit(U.Right(U.Yaw(p)), .9f); return; } } };
        Go(0, 0, 2); Go(0, 0, c - R + 1.2f); Go(-3.4f, 0, c - 3.4f); Go(-4.6f, 0, c); Go(-3.4f, 0, c + 3.4f); Go(0, 0, c + R - 1.2f); Go(0, 0, r.l - 1.6f); Spawn(Foe(), 4, 0, c + 2); Spawn(Foe(), -3, 0, c + 5); potions.Add(L(6.4f, 0, c)); r.say = () => "Jump over the beams";
    }

    // ---------------------------------------------------------------- puzzles
    /** Four plates, to be stepped on in the order of the crystals above the door. */
    void Plates(Room r)
    {
        Shell(r); Furnish(r, 3.2f, r.l - 2); var d = Bars(r, r.l - .5f, 0, false); int[] order = Enumerable.Range(0, 4).OrderBy(_ => kit.R(0, 1)).ToArray(); var at = new Vector3[4]; var plate = new (Transform t, Material m)[4]; var lamp = new Material[4]; bool[] on = new bool[4]; int last = -1;
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? -4.3f : 4.3f, z = i < 2 ? 6 : 13.5f; at[i] = L(x, 0, z); kit.Block("trim", V(x, -.02f, z), V(1.45f, .06f, 1.45f)); var t = kit.Thing("plate", V(x, .1f, z), () => { kit.Block("floor", V(0, 0, 0), V(1.15f, .09f, 1.15f)); kit.Block("glow", V(0, .07f, 0), V(.55f, .05f, .55f), Quaternion.Euler(0, 45, 0)); kit.Hoop("glow", V(0, .09f, 0), .95f, .04f, Quaternion.Euler(90, 0, 0), 16); }); plate[i] = (t, Glows(t)); kit.Lamp(V(x, 1.2f, z), 2.2f, 5, Hue[i]);
            var g = kit.Thing("crystal", V(i * .95f - 1.42f, Tall + 1.35f, r.l - 1.25f), () => { kit.Turn("glow", V(0, 0, 0), 5, null, 0, -.42f, .24f, 0, 0, .55f); kit.Hoop("accent", V(0, 0, 0), .42f, .04f, Quaternion.identity, 12); }); lamp[i] = Glows(g);
        }
        void Show() { for (int i = 0; i < 4; i++) { plate[i].m.SetColor("_Emission", Hue[i] * (on[i] ? 5 : .7f)); plate[i].t.position = at[i].Up(on[i] ? .02f : .1f); lamp[i].SetColor("_Emission", Hue[order[i]] * (i < r.n ? 7 : 1.6f)); } }
        Show(); r.hear = k => { if (k >= 0) { if (on[k]) return; on[k] = true; r.n++; Game.sound.Play("checkpoint", .6f, at[k]); Fx.Burst("pickup", at[k].Up(.3f), Hue[k]); } else if (k == -3) { on = new bool[4]; r.n = 0; Game.sound.Play("enemy_attack", 1, r.Mid); Game.ui.Toast("Wrong order. Something woke up", "warn"); if (!Net.Client) for (int i = 0; i < 2; i++) Game.foes.QuestFoe(Foe(), r.Mid + Rgt(r.d) * (i * 3 - 1.5f), lvl); } else if (k == -2) d.open = true; Show(); }; r.reset = () => { on = new bool[4]; Show(); };
        r.tick += _ => { if (r.done) { d.open = true; return; } int now = -1; if (P.alive && P.body.onGround) for (int i = 0; i < 4; i++) { var v = P.pos - at[i]; if (Mathf.Abs(v.x) < 1.1f && Mathf.Abs(v.z) < 1.1f && v.y < .8f) now = i; } if (now == last) return; last = now; if (now < 0 || on[now]) return; if (order[r.n] == now) { Do(Step, r, now); if (r.n == 4) Do(Clear, r); } else Do(Wrong, r); };
        r.say = () => r.done ? null : "Step on the plates in the order shown above the door: " + Hues[order[r.n]]; Go(0, 0, 2); for (int i = 0; i < 4; i++) { int k = i, p = order[i]; float x = p % 2 == 0 ? -4.3f : 4.3f, z = p < 2 ? 6 : 13.5f; Go(0, 0, i == 0 ? 3 : z); if (i == 0) Go(0, 0, z); Go(x, 0, z, () => r.n > k || r.done); Go(0, 0, z); } Go(0, 0, r.l - 4); Go(0, 0, r.l - 1.6f);
    }
    /** The glowing part of a thing, with a material of its own. */
    static Material Glows(Transform t) => t.Find("glow").GetComponent<MeshRenderer>().sharedMaterial;
    /** Three levers: one behind guards, one up on the stones, one on top of a wall. */
    void Levers(Room r)
    {
        Shell(r); Furnish(r, 3.4f, 9); var d = Bars(r, r.l - .5f, 0, false); float w = r.w / 2; bool[] on = new bool[3]; var arms = new Transform[3]; var glow = new Material[3]; kit.Column(V(-4, 0, 9), .8f, th.open ? 6 : 8); kit.Column(V(4, 0, 9), .8f, th.open ? 6 : 8);
        kit.Box("floor", -7.6f, -5.4f, 0, 1.3f, 14, 16.2f); kit.Box("floor", -10.6f, -8.4f, 0, 2.7f, 16, 18.2f); kit.Box("wall", -w, -7, 0, 4, 19.6f, r.l - 1); kit.Box("floor", -w, -7, 3.98f, 4.2f, 19.5f, r.l - 1); // stones to jump up
        kit.Box("wall", 6.5f, w, 0, 6, 16, r.l - 1); kit.Box("floor", 6.4f, w, 5.98f, 6.2f, 15.94f, r.l - 1); foreach (float x in new[] { 7f, 11.4f }) { kit.Block("trim", V(x, 3.1f, 16), V(.2f, 3.1f, .24f)); kit.Block("glow", V(x, 3.1f, 15.74f), V(.05f, 2.7f, .03f)); } for (float a = .5f; a < 6; a += .62f) for (int k = 0; k < 3; k++) kit.Block("trim", V(9.2f + (k - 1) * 1.3f + kit.R(-.4f, .4f), a, 15.9f), V(kit.R(.22f, .42f), .11f, .2f), null, .05f); Game.phys.Climb(new LevelData.Climb { center = L(9.2f, 0, 16), normal = -(kit.q * Vector3.forward), width = 4.2f, height = 6.2f });
        var at = new[] { V(-9.8f, 4.2f, 22), V(9.4f, 6.2f, 21), V(0, 0, 18) }; for (int i = 0; i < 3; i++) { var p = at[i]; kit.Block("trim", p + up * .4f, V(.45f, .4f, .45f)); var t = kit.Thing("lever", p + up * .8f, () => { kit.Block("metal", V(0, .55f, 0), V(.06f, .55f, .06f)); kit.Ball("glow", V(0, 1.15f, 0), .17f); }); arms[i] = t; glow[i] = Glows(t); kit.Lamp(p + V(0, 2, -.8f), 3, 7); int k = i; uses.Add((r, L(p.x, p.y, p.z), "Pull the lever", () => !on[k] && !r.done, () => { Do(Step, r, k); if (r.n == 3) Do(Clear, r); })); }
        void Show() { for (int i = 0; i < 3; i++) glow[i].SetColor("_Emission", on[i] ? kit.light * 7 : U.Hex(0xff3a20) * 2); } Show(); r.hear = k => { if (k >= 0 && !on[k]) { on[k] = true; r.n++; Game.sound.Play("stone_crumble", .8f, arms[k].position); if (r.n < 3) Game.ui.Toast($"{r.n} of 3 levers", "good"); } if (k == -2) d.open = true; Show(); }; r.reset = () => { on = new bool[3]; Show(); };
        var q0 = arms[0].rotation; float[] a2 = new float[3]; r.tick += dt => { if (r.done) d.open = true; for (int i = 0; i < 3; i++) { a2[i] = U.Damp(a2[i], on[i] ? 1 : 0, 7, dt); arms[i].rotation = q0 * Quaternion.Euler(Mathf.Lerp(-40, 40, a2[i]), 0, 0); } }; Spawn(Foe(true), 0, 0, 15.5f); Spawn(Foe(), -3, 0, 17); Spawn(Foe(), 3, 0, 17); Spawn(th.foes[^1], 9, 6.2f, 19); Chest(-11.2f, 20.4f, 90, 0, 4.2f); r.say = () => r.done ? null : $"Pull the levers: {r.n} of 3";
        Go(0, 0, 2); Go(0, 0, 16.4f, () => on[2]); Go(-4.4f, 0, 13); Go(-6.5f, 1.3f, 15.1f); Go(-9.5f, 2.7f, 17.1f); Go(-9.5f, 4.2f, 20.6f, () => on[0]); Go(-6, 0, 17.6f); Go(0, 0, 13); Go(9.2f, 0, 14.4f); Go(9.2f, 0, 15.5f); Go(9.2f, 6.2f, 17.6f); Go(9.4f, 6.2f, 19.6f, () => on[1]); Go(5, 0, 17); Go(0, 0, r.l - 2); Go(0, 0, r.l - 1.3f);
    }
    /** A ray of light has to reach the crystal over the door; three mirrors turn by an eighth each time. */
    void Mirrors(Room r)
    {
        bool lit = false; Shell(r); Furnish(r, 2.6f, 5, 4); foreach (float z in new[] { 15.5f, 18.6f }) { kit.Torch(V(-r.w / 2 + .9f, 0, z)); kit.Torch(V(r.w / 2 - .9f, 0, z)); } int f = kit.Chance(.5f) ? 1 : -1; var d = Bars(r, r.l - .5f, 0, false); float w = r.w / 2; var from = V(-f * (w - .6f), 1.35f, 6); var at = new[] { V(f * 5.5f, 1.35f, 6), V(f * 5.5f, 1.35f, 13), V(0, 1.35f, 13) }; int[] want = { 1, 1, 1 }, turn = { 2, 0, 3 }; var goal = V(0, 1.35f, r.l - 1.3f);
        // a mirror at 0 stands across z, 1 is /, 2 along z, 3 is \ seen from above; only the slanted ones send the light on
        kit.Block("dark", from + V(0, -.5f, 0), V(.5f, .9f, .5f)); kit.Ball("glow", from, .32f); kit.Lamp(from + V(f * .8f, .4f, 0), 4, 8); var eye = kit.Thing("receiver", goal, () => { kit.Turn("glow", V(0, 0, 0), 6, null, 0, -.4f, .26f, 0, 0, .5f); kit.Hoop("accent", V(0, 0, 0), .55f, .06f, Quaternion.identity, 16); }); var eyeMat = Glows(eye); var mir = new Transform[3]; var q0 = kit.q; float[] shown = turn.Select(t => t * 45f).ToArray();
        for (int i = 0; i < 3; i++) { var p = at[i]; kit.Turn("dark", V(p.x, 0, p.z), 8, null, .6f, 0, .5f, .2f, .16f, .35f, .14f, .6f, .3f, .7f, 0, .7f); kit.Post(V(p.x, 0, p.z), .35f, .7f); mir[i] = kit.Thing("mirror", p, () => { kit.Block("accent", V(0, 0, 0), V(.72f, .62f, .05f)); kit.Block("mirror", V(0, 0, 0), V(.62f, .52f, .07f)); }); int k = i; uses.Add((r, L(p.x, 0, p.z), "Turn the mirror", () => !r.done, () => { Do(Step, r, k); if (Reaches()) Do(Clear, r); })); }
        var rays = new List<GameObject>(); var mat = Fx.Mat("Beam"); mat.SetVector("_Col", kit.light * 1.6f); mat.SetFloat("_K", 1.2f); var tube = Fx.Tube(new Vector2(.09f, .09f)); for (int i = 0; i < 4; i++) { var g = Fx.New("ray", tube, mat, r.root); g.SetActive(false); rays.Add(g); } var room = r;
        void Trace()
        {
            var p = from; var v = V(f, 0, 0); lit = false; foreach (var g in rays) g.SetActive(false); for (int n = 0; n < 4; n++)
            {
                int hit = -1; float best = 40; for (int i = 0; i < 3; i++) { var o = at[i] - p; float t = Vector3.Dot(o, v); if (t > .1f && t < best && (o - v * t).magnitude < .2f) { best = t; hit = i; } } if (hit < 0) { bool door = v.z > .5f && Mathf.Abs(p.x) < .2f; best = v.z > .5f ? (door ? goal.z : r.l - 1) - p.z : v.z < -.5f ? p.z - 1 : Mathf.Abs(Mathf.Sign(v.x) * w - p.x); lit = door; }
                var x = rays[n].transform; x.SetPositionAndRotation(room.o + q0 * p, q0 * Quaternion.FromToRotation(Vector3.up, v)); x.localScale = new Vector3(1, best, 1); x.gameObject.SetActive(true); if (hit < 0) break; int m = turn[hit] % 4; if (m is 0 or 2) break; p = at[hit]; v = m == 1 ? V(v.z, 0, v.x) : V(-v.z, 0, -v.x);
            }
            eyeMat.SetColor("_Emission", kit.light * (lit ? 9 : .35f));
        }
        bool Reaches() => lit; Trace(); r.hear = k => { if (k >= 0) { turn[k]++; Game.sound.Play("equip", 1, mir[k].position); Trace(); } if (k == -2) d.open = true; }; r.reset = () => { }; r.n = 0;
        r.tick += dt => { if (r.done) d.open = true; for (int i = 0; i < 3; i++) { shown[i] = U.Damp(shown[i], turn[i] * 45f, 9, dt); mir[i].rotation = q0 * Quaternion.Euler(0, -shown[i], 0); } }; r.say = () => r.done ? null : "Turn the mirrors so that the light reaches the door";
        // which slant each mirror needs: the light comes along x, goes on along z, comes back along x and leaves along z
        int s0 = f > 0 ? 1 : 3, s1 = f > 0 ? 3 : 1, s2 = f > 0 ? 3 : 1; want = new[] { s0, s1, s2 }; for (int i = 0; i < 3; i++) turn[i] = want[i] + 1 + kit.Pick(2); for (int i = 0; i < 3; i++) shown[i] = turn[i] * 45; Trace(); Go(0, 0, 2); Go(0, 0, 4.4f); for (int i = 0; i < 3; i++) { int k = i; var p = at[i]; if (i == 0) Go(p.x - f * 1.1f, 0, 5, () => turn[k] % 4 == want[k] || r.done); else if (i == 1) Go(p.x - f * 1.1f, 0, 12, () => turn[k] % 4 == want[k] || r.done); else Go(f * 1.1f, 0, 12, () => turn[k] % 4 == want[k] || r.done); } Go(f * 2, 0, 16); Go(0, 0, r.l - 2.4f, () => r.done); Go(0, 0, r.l - 1.2f);
    }
    /** An ordinary room with a cracked wall; behind it lies a chest. */
    void Vault(Room r)
    {
        Shell(r); float w = r.w / 2; int s = kit.Chance(.5f) ? 1 : -1; float x = s * 3.6f; Wall(x, 1, 4.6f, 0, Mathf.Max(5, Side), false); Wall(x, 8.4f, r.l - 1, 0, Mathf.Max(5, Side), false); kit.Box("wall", x - .5f, x + .5f, 4, Mathf.Max(5, Side), 4.6f, 8.4f); if (th.open) Unseen(x - .5f, x + .5f, 4, 16, 1, r.l - 1);
        var t = kit.Thing("cracked wall", V(x, 0, 6.5f), () => { for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) kit.Block("wall", V(kit.R(-.12f, .12f), .5f + j, (i - 2) * .76f + (j % 2) * .2f - .1f), V(.42f, .48f, .37f), Quaternion.Euler(kit.R(-5, 5), kit.R(-6, 6), kit.R(-5, 5)), .09f); for (int i = 0; i < 6; i++) kit.Block("glow", V(-s * .47f, kit.R(.6f, 3.2f), kit.R(-1.3f, 1.3f)), V(.02f, kit.R(.2f, .5f), .025f), Quaternion.Euler(kit.R(-50, 50), 0, 0), .01f); }); var b = kit.Solid(V(x, 2, 6.5f), V(.45f, 2, 1.95f)); var at = L(x, 1.2f, 6.5f);
        weak.Add((r, at, 1.6f, () => { r.done = true; Do(Step, r); })); r.hear = _ => { if (b.disabled) return; r.done = true; b.disabled = true; t.gameObject.SetActive(false); Fx.Burst("stone", at, null, 2.6f, default, 40); Fx.Burst("dust", at, null, 2.4f, default, 26); Game.sound.Play("stone_crumble", 1, at); Fx.Shake(.25f, .3f); };
        Chest(s * (w - 1.3f), 6.5f, -s * 90, 1); sacks.Add(L(s * (w - 1.6f), 0, 3)); potions.Add(L(s * (w - 1.6f), 0, 10.4f)); kit.Lamp(V(s * (w - 2.5f), 2.4f, 6.5f), 4, 8, U.Hex(0xffc060)); foreach (float z in new[] { 3f, 10 }) kit.Torch(V(-s * (w - 1), 0, z)); kit.Dress(V(-s * w, 0, 6.5f), s * 90); Go(0, 0, 2); Go(-s, 0, r.l - 1.6f);
    }

    /** The round hall at the end. */
    void Boss(Room r)
    {
        const float R = Ring + 1.6f; var c = V(0, 0, Ring + 3); kit.Turn("floor", c + up * -.3f, 48, null, R, 0, R, .3f, 0, .3f); kit.Turn("wall", c, 40, null, R - .1f, -4, R - .1f, -.3f); Game.phys.Add(new Solid { center = L(c.x, -1, c.z), radius = R, half = V(R, 1, R) }); Floor(-2.6f, 2.6f, 0, 3); foreach (float q in new[] { 6f, 11.5f, 15.8f }) kit.Hoop("trim", c + up * .004f, q, .06f, Quaternion.Euler(90, 0, 0), 48); kit.Hoop("glow", c, 13.6f, .025f, Quaternion.Euler(90, 0, 0), 60);
        const int n = 26; for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI + i * U.Tau / n; var d = V(Mathf.Sin(a), 0, Mathf.Cos(a)); if (i == 0) continue; bool post = i is 1 or n - 1; if (post) kit.Column(c + d * (R + .2f), .8f, th.open ? 6.5f : 9); var p = c + d * (R + .5f); var q = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0); float h = th.open ? .55f : 4.8f, len = R * Mathf.PI / n + .15f; kit.Block("wall", p + up * h, V(len, h, .5f), q); kit.Solid(p + up * h, V(len, h + .2f, .68f), a); if (th.open) kit.Solid(p + up * 8, V(len, 8, .5f), a, "stone", false); // the camera only minds the part that can be seen
            kit.Block("trim", p + up * h * 2, V(len, .2f, .68f), q);
            if (post) continue; if (i % 3 == 0) kit.Column(c + d * (R - .5f), .75f, th.open ? 7 : 9); else if (i % 3 == 1) kit.Torch(c + d * (R - 1), 7, 19); else if (kit.Chance(.75f)) kit.Dress(c + d * (R + .1f), a * Mathf.Rad2Deg + 180);
        }
        if (th.open) { Unseen(-3.6f, -2.6f, 0, 16, 0, 3); Unseen(2.6f, 3.6f, 0, 16, 0, 3); } foreach (int s in new[] { -1, 1 }) Wall(s * 3.1f, 0, 3.4f, 0, th.open ? 1.1f : 6, false); kit.Lamp(c + up * 7, 9, 26);
        var g = Stand(L(0, 0, c.z + 13), kit.Yaw + Mathf.PI, "Back to the climb", r.root, () => r.done); g.to = door.pos + U.Dir(door.yaw) * 1.6f; g.toYaw = door.yaw; Go(0, 0, 1.6f); Go(0, 0, 6);
    }
}
