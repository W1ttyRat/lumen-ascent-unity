// The attacks of Jotunn, the Pale Giant (world 2) and Vharok, the Infernal Warlord (world 3), and the burning puddles he leaves. The Moss King's are in Foes.cs.
using System; using System.Collections.Generic; using UnityEngine;
public partial class Foes
{
    void Advance(Foe e, float dt, float speed) { if (Up && ToHero(e, out var n) > e.radius + 2.5f) Steer(e, n.x, n.z, speed, dt); else Halt(e, dt); } // keeps coming while casting
    static Vector3 Ahead(Foe e, float k) => e.pos + U.Dir(e.yaw) * k;
    Proj[] Fan(Foe e, string kind, int n, float spread, float speed, float mult, float scale = 1.6f, float r = .3f, Color? c = null, string status = null, float knock = 4) { var all = new Proj[n]; if (!Up) return all; var from = Muzzle(e); var v = Aim(from, speed, 0, .5f); for (int i = 0; i < n; i++) { all[i] = Shoot(e, kind, from, Quaternion.Euler(0, (n > 1 ? i / (n - 1f) - .5f : 0) * spread * Mathf.Rad2Deg, 0) * v, mult, 0, r, scale, 5, c); all[i].knock = knock; all[i].status = status; } Fx.Burst(e.def.fx, from, c, 1.6f); Snd(kind switch { "iceshard" => "ice_cast", "web" => "swing", _ => "fire_cast" }, e.pos); return all; }
    /** A circle of small eruptions; skip leaves out that many as a way through. */
    void RingOf(Foe e, Vector3 p, float R, int n, float delay = .8f, float spike = 2.2f, int skip = 0, string spikeFx = null, string status = null, Color? color = null) { float a0 = Rnd(0, U.Tau); for (int i = 0; i < n - skip; i++) Lay(new Zone { e = e, pos = p + U.Dir(a0 + i * U.Tau / n) * R, radius = 1.3f, delay = delay, mult = .7f, remote = true, heavy = false, knock = 4, sound = null, spike = spike, spikeFx = spikeFx, status = status, color = color ?? default, tint = color }); }
    void Sweep(Foe e, Attack def, float reach, float arc, float mult, Action<Zone> after) { TurnNow(e); Anim(e, "attack1", def.dur); var a = Begin(e, def, def.dur + .05f); a.turn = false; Lay(new Zone { e = e, pos = e.pos, shape = "cone", radius = reach, angle = arc * Deg, yaw = e.yaw, delay = def.dur / 2, mult = mult, atk = a, knock = 8, shake = .15f, sound = "swing_heavy", strike = after }); }
    static void Teleport(Foe e, Vector3 to) { e.pos = e.prev = to; e.body.vel = e.mv = Vector3.zero; }
    /** Where the boss can land near p. */
    Vector3 Landing(Foe e, Vector3 p) { p = InArena(e, p, e.radius + .4f); p.y = Gy(p.x, p.z, e.home.y + 1.5f); return level.Deadly(p.Up(.05f)) ? e.home : p; }

    Attack[] Jotunn() => new[]
    {
        new Attack { name = "axecleave", dur = 1.7f, max = 5.94f, recover = 1, w = 3, run = (e, def) => Sweep(e, def, 6.6f, 150, 1.05f, _ => { if (e.phase < 2 || e.atk == null) return; var a = e.atk; a.dur += 1.25f; Anim(e, "attack2", 1.3f); TurnNow(e); Lay(new Zone { e = e, pos = e.pos, shape = "cone", radius = 6.6f, angle = 150 * Deg, yaw = e.yaw, delay = .65f, mult = .95f, atk = a, knock = 8, sound = "swing_heavy" }); }) },
        new Attack { name = "fissure", min = 1.5f, max = 22, dur = 2, recover = 1.4f, w = 3, cd = 4, run = (e, def) => { TurnNow(e); Anim(e, "slam", 2); var a = Begin(e, def, 2.1f); a.turn = false; int n = e.phase > 1 ? 3 : 1; for (int i = 0; i < n; i++) Lay(new Zone { e = e, pos = e.pos, shape = "line", radius = 1.2f, length = level.arenaRadius * 1.4f, yaw = e.yaw + (i - (n - 1) / 2f) * .42f, delay = 1, mult = 1.25f, atk = a, knock = 7, shake = i > 0 ? 0 : .4f, remote = true, spike = 1.9f, sound = i > 0 ? null : "slam" }); } },
        new Attack { name = "icicles", min = 2.5f, max = 40, dur = 1.6f, recover = 1, w = 3, cd = 4, run = (e, def) => { int n = e.phase > 1 ? 3 : 2; var a = Begin(e, def, n + .6f, (_, dt) => { Advance(e, dt, 2.2f); if (Up) FaceHero(e, dt, 4); }); a.turn = false; for (int i = 0; i < n; i++) { int k = i; a.cues.Add((i, _ => Anim(e, "cast", 1.4f))); a.cues.Add((i + .7f, _ => Fan(e, "iceshard", 5 + k % 2, .9f, 14, .7f, 1.6f, .3f))); } } },
        new Attack { name = "avalanche", min = 3.5f, max = 22, dur = 1.9f, recover = 1.6f, w = 3, cd = 7, run = (e, def) =>
        {
            Anim(e, "slam", 2.2f); const float T = .75f; Begin(e, def, 2.2f, (at, dt) => { if (!at.air) Halt(e, dt); }, (.35f, at =>
            {
                var to = Landing(e, Lead(.35f)); e.yaw = U.Yaw(to - e.pos); at.turn = false; at.air = true; e.mv = (to - e.pos).Y(0) / T; e.body.vel.y = Phys.Gravity * T * .5f + (to.y - e.pos.y) / T; e.body.onGround = false;
                Lay(new Zone { e = e, pos = to, radius = 3.6f, delay = T, mult = 1.35f, atk = at, big = true, shake = .5f, strike = _ => { at.air = false; e.mv = Vector3.zero; if (e.phase < 2) return; for (int i = 0; i < 10; i++) Shoot(e, "iceshard", to.Up(1.1f), U.Dir(i / 10f * U.Tau) * 11, .5f, 0, .25f, 1.3f, 2); Snd("ice_hit", to); } });
            })); } },
        new Attack { name = "iceprison", max = 40, dur = 1.8f, recover = 1.1f, w = 3, cd = 10, phase = 2, run = (e, def) => { Anim(e, "slam", 1.9f); Begin(e, def, 2.4f, null, (.4f, _ => { if (!Up) return; var c = InArena(e, P.pos.Y(e.pos.y), 2); RingOf(e, c, 3.7f, 11, .7f, 2.8f, 2); Lay(new Zone { e = e, pos = c, radius = 3.1f, delay = 2, mult = 1.2f, remote = true, big = true, shake = .35f, spike = 3.4f }); Snd("ice_cast", c); })); } }, // walls of ice with one gap, then the middle bursts
        new Attack { name = "blizzard", max = 40, dur = 3.8f, recover = 1.4f, w = 2, cd = 14, phase = 2, run = (e, def) =>
        {
            Anim(e, "cast", 1.4f); var a = Begin(e, def, 3.8f, (at, dt) =>
            {
                if (at.t < 1) Halt(e, dt); else Advance(e, dt, 2.4f); if (at.t < 1 || at.t > 3.5f || (at.w -= dt) > 0) return; at.w = .17f; int k = ++at.n, arms = e.phase; if (k % 4 == 0) Snd("ice_hit", e.pos, .5f);
                for (int i = 0; i < arms; i++) { var d = U.Dir(e.yaw + k * .36f + i * U.Tau / arms); Shoot(e, "iceshard", (e.pos + d * 1.7f).Up(1.15f), d * 8.5f, .5f, 0, .25f, 1.3f, 2.6f); }
            }, (.9f, _ => { Anim(e, "roar", 2.8f); Snd("ice_cast", e.pos); })); a.turn = false; a.tele = Fx.Circle(e.pos, 3, 1, e.def.tele); } }, // a turning spiral of shards
        new Attack { name = "frostbreath", min = 2, max = 9, dur = 4.2f, recover = 1.5f, w = 2, cd = 11, run = (e, def) =>
        {
            TurnNow(e); Anim(e, "cast", 1.1f); float hit = 0; var a = Begin(e, def, 4, (at, dt) =>
            {
                if (at.t < 1 || at.t > 3.4f) { Halt(e, dt); return; } Advance(e, dt, 1.5f); float l = ToHero(e, out var n); if (Up) e.yaw = U.Wrap(e.yaw + Mathf.Clamp(U.Wrap(U.Yaw(n) - e.yaw), -.85f * dt, .85f * dt));
                if ((at.w -= dt) <= 0) { at.w = .05f; var m = Ahead(e, e.radius + .4f).Up(e.height * .66f); l = Mathf.Clamp(l - e.radius - .4f, 2, 7); float y = P.pos.y + .8f - m.y; foreach (float o in new[] { -.26f, 0, .26f }) Fx.Burst("frostbreath", m, null, 1, (U.Dir(e.yaw + o) * l).Y(y), 8); if (++at.n % 5 == 0) { var s = e.pos + U.Dir(e.yaw + Rnd(-.36f, .36f)) * Rnd(3, 9); Spike(s.Y(Gy(s.x, s.z, e.pos.y + 1)), Rnd(.5f, .9f), "ice"); } }
                if ((hit -= dt) > 0) return; hit = .45f; Judge(new Zone { e = e, pos = e.pos, shape = "arc", radius = 9.5f, angle = 48 * Deg, mult = .32f, heavy = false, knock = 1.5f, remote = true });
            }, (1, _ => { Anim(e, "roar", 2.6f); Snd("ice_cast", e.pos); }), (2.2f, _ => Snd("ice_cast", e.pos))); a.turn = false; a.tele = Fx.Cone(e.pos, e.yaw, 9.5f, 48 * Deg, 1, e.def.tele); } },
    };

    Attack[] Warlord() => new[]
    {
        new Attack { name = "combo", max = 5.5f, dur = 1.3f, recover = 1.4f, w = 4, run = (e, def) =>
        {
            int n = e.phase > 1 ? 3 : 2; const float gap = .95f; var a = Begin(e, def, n * gap + .4f, (at, dt) => { float k = at.t % gap; if (k > .3f && k < .55f && at.t < n * gap && Up && ToHero(e, out _) > e.radius + 1.5f) e.mv = U.Dir(e.yaw) * 6; else Halt(e, dt); }); a.turn = false;
            for (int k = 0; k < n; k++) { int i = k; a.cues.Add((i * gap, _ => { TurnNow(e); Anim(e, i % 2 == 1 ? "attack2" : "attack1", 1.2f); Lay(new Zone { e = e, pos = Ahead(e, 1), shape = "cone", radius = 5.4f, angle = (i == 2 ? 220 : 130) * Deg, yaw = e.yaw, delay = .6f, mult = i == 2 ? 1.25f : .85f, atk = a, knock = i == 2 ? 9 : 4, sound = "swing_heavy" }); })); } } },
        new Attack { name = "hellfire", min = 3, max = 40, dur = 1.5f, recover = .9f, w = 3, cd = 6, run = (e, def) =>
        {
            int n = 2 + e.phase; var a = Begin(e, def, n * .6f + .6f, (_, dt) => { Advance(e, dt, 3); if (Up) FaceHero(e, dt, 5); }); a.turn = false;
            for (int k = 0; k < n; k++) { int i = k; a.cues.Add((i * .6f, _ => Anim(e, "cast", 1))); a.cues.Add((i * .6f + .5f, _ => { if (!Up) return; var from = Muzzle(e); var p = Shoot(e, "fireball", from, Quaternion.Euler(0, i % 2 > 0 ? 40 : -40, 0) * Aim(from, 9.5f, 0, 0), .75f, 0, .32f, 1.7f, 4.5f); p.knock = 4; p.splash = 1.6f; p.home = 2.2f; p.prey = P; Snd("fire_cast", e.pos); })); } } }, // slow fireballs that hunt
        new Attack { name = "emberstep", max = 40, dur = 1.3f, recover = 1.5f, w = 4, cd = 8, run = (e, def) =>
        {
            int n = e.phase > 1 ? 3 : 2; var a = Begin(e, def, .5f + n * 1.35f, (_, dt) => Halt(e, dt), (.1f, _ => Anim(e, "roar", .6f))); a.turn = false;
            for (int k = 0; k < n; k++) { int i = k; a.cues.Add((.5f + i * 1.35f, _ =>
            {
                if (!Up) return; float side = U.Yaw(e.pos - P.pos) + (U.Chance(.5f) ? -1 : 1) * Rnd(1, 1.7f); var to = Landing(e, (P.pos + U.Dir(side) * (e.radius + 2.4f)).Y(e.pos.y)); if (Mathf.Abs(to.y - e.pos.y) > 1.5f) to = e.pos;
                Fx.Burst("explosion", e.pos.Up(1.5f), null, 1.3f); Teleport(e, to); Fx.Burst("fire", to.Up(1.5f), null, 2.5f, default, 40); Snd("enemy_spawn", to); TurnNow(e); Anim(e, i % 2 > 0 ? "attack2" : "attack1", 1.5f); Lay(new Zone { e = e, pos = e.pos, shape = "cone", radius = 5.2f, angle = 130 * Deg, yaw = e.yaw, delay = .75f, mult = .95f, atk = a, knock = 5, sound = "swing_heavy" });
            })); } } }, // vanishes in fire, appears beside the hero and cuts
        new Attack { name = "skyfall", max = 40, dur = 6, recover = 2, w = 6, cd = 15, phase = 2, run = Flight },
        new Attack { name = "hellwheel", max = 40, dur = 3.4f, recover = 1.3f, w = 2, cd = 11, run = (e, def) =>
        {
            TurnNow(e); Anim(e, "slam", 1.6f); int n = 3 + e.phase, dir = U.Chance(.5f) ? -1 : 1; float y0 = e.yaw; var a = Begin(e, def, n * .6f + .6f); a.turn = false;
            for (int q = 0; q < n; q++) { int i = q; a.cues.Add((i * .6f, _ => { if (i % 2 > 0) Anim(e, "cast", 1.2f); for (int k = 0; k < 4; k++) Lay(new Zone { e = e, pos = e.pos, shape = "line", radius = .85f, length = level.arenaRadius * 1.4f, yaw = y0 + k * Mathf.PI / 2 + dir * i * .3f, delay = .85f, mult = .8f, remote = true, knock = 4, step = 3.2f, sound = k > 0 ? null : "explosion", shake = k > 0 ? 0 : .12f }); })); } } }, // a burning cross that turns around him
        new Attack { name = "lavapools", max = 40, dur = 1.6f, recover = .8f, w = 5, cd = 9, run = (e, def) => { Anim(e, "cast", 1.5f); Begin(e, def, 1.5f, null, (.7f, _ => { for (int i = 0; i < 4 + e.phase && Up; i++) LobFire(e, InArena(e, P.pos + U.Dir(Rnd(0, U.Tau)) * (i > 0 ? Rnd(2.5f, 8) : 0)), .9f + i * .1f); })); } },
        new Attack { name = "meteors", max = 40, dur = 1.8f, recover = 1, w = 2, cd = 11, phase = 2, run = (e, def) =>
        {
            Anim(e, "roar", 1.8f); int n = 7 + e.phase * 2; var a = Begin(e, def, 1.7f + n * .28f); for (int k = 0; k < n; k++) { int i = k; a.cues.Add((.8f + i * .28f, _ => { if (!Up) return; var p = InArena(e, (i % 2 == 0 ? Lead(.45f) : P.pos + new Vector3(Rnd(-6, 6), 0, Rnd(-6, 6))).Y(e.pos.y)); Lay(new Zone { e = e, pos = p, radius = 2.1f, delay = 1, mult = .85f, remote = true, big = true, shake = .08f, knock = 4, heavy = false }); Shoot(e, "fireball", p.Up(17), Vector3.down * 17, 0, 0, .1f, 2, 1).passed = true; })); } } },
        new Attack { name = "cataclysm", max = 6, dur = 2.2f, recover = 1.7f, w = 2, cd = 8, run = (e, def) => { TurnNow(e); Anim(e, "slam", 2.2f); var a = Begin(e, def, 2.3f); a.turn = false; Lay(new Zone { e = e, pos = e.pos, radius = 6.2f, delay = 1.1f, mult = 1.4f, atk = a, big = true, shake = .4f, strike = _ => { if (e.phase > 2) RingOf(e, e.pos, 8.5f, 12); } }); } },
    };
    /** Takes off, hangs above the hero and dives onto a marked circle, two or three times. */
    void Flight(Foe e, Attack def)
    {
        int n = e.def.heir != null || e.type == "unbound" ? 1 + e.phase : e.phase > 2 ? 3 : 2, done = 0; string s = "up"; float t = 0, y0 = e.pos.y; var to = e.pos; Anim(e, "roar", 1.4f); Snd("boss_roar", e.pos, .5f);
        var a = Begin(e, def, 1e9f, (at, dt) =>
        {
            t += dt; ref var v = ref e.body.vel;
            if (s == "up")
            {
                var p = Up ? P.pos : e.pos; var go = Vector3.Lerp(e.pos, p, .4f).Y(y0 + 8) - e.pos; e.mv = new Vector3(Mathf.Clamp(go.x * 2.6f, -16, 16), 0, Mathf.Clamp(go.z * 2.6f, -16, 16)); v.y = Mathf.Clamp(go.y * 2.6f, -30, 14); if (Up) FaceHero(e, dt, 5); if (t <= (done == 0 ? 1.5f : 1.1f)) return;
                s = "aim"; t = 0; to = Landing(e, p.Y(y0)); Anim(e, "slam", 2); Lay(new Zone { e = e, pos = to, radius = 3.5f, delay = 1, mult = 1.4f, atk = at, big = true, shake = .5f, knock = 10, strike = _ => { Teleport(e, to); RingOf(e, to, 4.6f, 8); s = "land"; t = 0; if (++done >= n) { e.body.flying = at.air = false; at.dur = at.t + .5f; } } });
            }
            else if (s == "aim") { if (t < .7f) { e.mv *= .85f; v.y = Mathf.Sin(t * 9) * .4f; } else { float left = Mathf.Max(1 - t, dt); e.mv = (to - e.pos).Y(0) / left; v.y = (to.y + .1f - e.pos.y) / left; e.yaw = U.Yaw(to - e.pos); } }
            else { Halt(e, dt); if (done < n && t > .55f) { s = "up"; t = 0; } }
        });
        e.cds[def.name] = time + def.cd + 6; a.turn = false; a.air = e.body.flying = true; e.body.vel.y = 6; Fx.Burst("dust", e.pos, null, 2, default, 24);
    }

    // ---------------------------------------------------------------- lava that stays on the ground for a while and sets heroes on fire
    const float PuddleLife = 10; class Puddle { public GameObject go; public Material m; public Foe e; public float t, r; } readonly List<Puddle> puddles = new();
    void LobFire(Foe e, Vector3 to, float T)
    {
        var from = Muzzle(e); float y = Gy(to.x, to.z, e.pos.y + 1.5f); const float g = 16; Shoot(e, "fireball", from, new Vector3((to.x - from.x) / T, (y - from.y + .5f * g * T * T) / T, (to.z - from.z) / T), 0, g, .35f, 1.1f, T + .05f).passed = true;
        Lay(new Zone { e = e, pos = to, radius = 1.5f, delay = T, mult = .25f, remote = true, heavy = false, knock = 2, shake = .05f, strike = z => Spill(e, z.pos, Rnd(1.5f, 2)) });
    }
    public void Spill(Foe e, Vector3 p, float r)
    {
        if (Net.Host) Net.Spill(e, p, r); var d = puddles.Find(x => !x.go.activeSelf); if (d == null) { if (puddles.Count >= 14) return; var m = Fx.Mat("Lava"); m.SetFloat("_Seed", puddles.Count * 7.3f); puddles.Add(d = new Puddle { m = m, go = Fx.New("puddle", Fx.Quad, m) }); }
        d.go.SetActive(true); d.go.transform.SetPositionAndRotation(p.Y(Gy(p.x, p.z, p.y + 1) + .04f), Quaternion.Euler(90, 0, 0)); d.go.transform.localScale = Vector3.one * (r * 2); d.e = e; d.r = r; d.t = 0;
    }
    void UpdatePuddles(float dt)
    {
        foreach (var d in puddles) if (d.go.activeSelf)
        {
            float k = Mathf.Min(Mathf.Clamp01(d.t / .4f), Mathf.Clamp01(PuddleLife - d.t)); d.t += dt; if (!d.e.alive) d.t = Mathf.Max(d.t, PuddleLife - 1); d.m.SetFloat("_K", k); if (d.t >= PuddleLife) { d.go.SetActive(false); continue; } var c = d.go.transform.position;
            if (U.Chance(dt * 1.5f)) Fx.Burst("fire", c + new Vector3(Rnd(-.5f, .5f) * d.r, .1f, Rnd(-.5f, .5f) * d.r), null, .25f, default, 4); var p = Game.player; if (k > .5f && p.alive && Mathf.Abs(p.pos.y - c.y) < .4f && U.Flat(p.pos, c) < d.r * .85f) p.Burn(3); // every machine looks after its own hero
        }
    }
}
