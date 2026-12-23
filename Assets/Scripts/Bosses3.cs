// The attacks of the bosses of worlds 7 to 10: Tamazusa, Euryale, Veyra, the dragon Vharoth, the hydra Ouranys that swallows him, and what it becomes.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;
public partial class Foes
{
    // ---------------------------------------------------------------- the five elements: what each looks like and what it does to a hero
    static readonly string[] Elements5 = { "fire", "ice", "shock", "poison", "void" };
    static readonly Dictionary<string, (string fx, Color color, string proj, string sound, string spike)> El = new() { ["fire"] = ("fire", U.Hex(0xff6a1a), "fireball", "fire_cast", "ember"), ["ice"] = ("ice", U.Hex(0x6fd8ff), "iceshard", "ice_hit", "ice"), ["shock"] = ("magic", U.Hex(0xc9a8ff), "fireball", "nova", "star"), ["poison"] = ("magic", U.Hex(0x7dff3a), "fireball", "enemy_spawn", "sting"), ["void"] = ("magic", U.Hex(0x9a3cff), "fireball", "enemy_spawn", "star") };
    void Element(Zone z, string k, float shake = 0, bool quiet = false) { var e = El[k]; z.fx = e.fx; z.color = e.color; z.tint = e.color; z.status = k; z.sound = quiet ? null : e.sound; z.heavy = false; z.knock = 3; z.shake = shake; if (k == "shock") { var more = z.strike; z.strike = q => { Bolt(q.pos + new Vector3(Rnd(-2, 2), 13, Rnd(-2, 2)), q.pos); more?.Invoke(q); }; } }
    static T[] Shuffled<T>(IEnumerable<T> a) => a.OrderBy(_ => Random.value).ToArray();
    /** Things fall around the hero, every second one where they are running to. */
    void Rain(Foe e, Move a, int n, float gap, float delay, float r, float mult, float from, Action<int, Zone> set) { for (int q = 0; q < n; q++) { int i = q; a.cues.Add((from + i * gap, _ => { if (!Up) return; var p = InArena(e, (i % 2 == 0 ? Lead(delay * .45f) : P.pos + new Vector3(Rnd(-6, 6), 0, Rnd(-6, 6))).Y(e.pos.y)); Spot(e, p, r, delay, mult, null, 4, z => { z.big = true; z.shake = .08f; z.heavy = false; set?.Invoke(i, z); }); })); } }
    Attack Call(string name, int n, float cd) => new() { name = name, max = 40, dur = 1.8f, recover = .9f, w = 3, cd = cd, phase = 2, when = () => Live() == 0, run = (e, def) => { Anim(e, "roar", 1.8f); Begin(e, def, 1.8f, null, (.9f, _ => { Fx.Shake(.2f, .4f); Snd("boss_roar", e.pos); Summon(e, n + (e.phase > 2 ? 1 : 0)); })); } };
    /** Breath that sweeps across the front: a cloud from the mouth and cones that burn one after another. */
    void Breath(Foe e, Attack def, string kind, float arc, int n, float step, float reach, float mult)
    {
        var m = Take("mist", e.pos); m.on = false; m.color = El[kind].color; int side = U.Chance(.5f) ? -1 : 1; const float T0 = .75f; float y0 = e.yaw, T = T0 + n * step; bool held = false; float At(float t) => y0 + side * arc * Deg * (Clamp01((t - T0) / (n * step)) - .5f); Anim(e, "cast", T0 * 2 + .4f); Snd("fire_cast", e.pos);
        var a = Begin(e, def, T + .35f, (at, dt) => { Halt(e, dt); e.yaw = At(at.t); if (at.t > T0 && !held) { held = true; Anim(e, "cast", (T - T0) * 2.6f); } float k = Clamp01((at.t - T0 + .2f) / .25f) * Clamp01((T + .2f - at.t) / .3f); m.on = k > 0; if (!m.on) return; m.pos = Muzzle(e); m.yaw = e.yaw; m.k = k * .7f; m.drop = m.pos.y - e.pos.y; }); a.turn = false;
        for (int q = 0; q < n; q++) { int i = q; a.cues.Add((i * step, _ => Spot(e, e.pos, reach, T0, mult, a, 3, z => { z.shape = "cone"; z.angle = (arc / n * 1.25f + 7) * Deg; z.yaw = At(T0 + (i + .5f) * step); Element(z, kind, .12f, i % 2 > 0); }))); }
    }

    // ---------------------------------------------------------------- world 7: Tamazusa, quick, never where she was
    static readonly Color FoxFire = U.Hex(0x4ab8ff); Foe tailed; Transform[] tails;
    /** The tip of her tail i. */
    Vector3 Tail(Foe e, int i) { if (tailed != e) { tailed = e; var all = e.model.root.GetComponentsInChildren<Transform>(true); tails = Enumerable.Range(0, 9).Select(k => Array.Find(all, t => t.name == $"t{k}e")).ToArray(); } return tails[i] ? tails[i].position : e.pos.Up(4); }
    Attack[] Kitsune() => new[]
    {
        new Attack { name = "tailwhirl", max = 9, dur = 1.3f, recover = 1, w = 5, run = (e, def) => Strikes(e, def, 2 + e.phase, (i, d, at) => // a full turn that sweeps the ground, then all nine come down over her head
        {
            at.spin = 0; if (i % 2 == 0) { at.spin = Mathf.PI / d; Anim(e, "attack2", d * 2); Spot(e, e.pos, 6.4f, d, .85f, at, 8, z => { z.shake = .2f; z.sound = "swing_heavy"; z.strike = _ => { for (int k = 0; k < 9; k++) Fx.Burst("magic", Tail(e, k), FoxFire, 1, default, 5); }; }); return d; }
            TurnNow(e); Anim(e, "slam", d * 2); float l = Mathf.Clamp(ToHero(e, out var h), 3, 9); Spot(e, e.pos + h * l, 2.9f, d, 1, at, 6, z => { z.big = true; z.spike = 2.4f; z.spikeFx = "fox"; z.shake = .3f; }); return d;
        }, (at, dt) => { Halt(e, dt); if (at.spin != 0) e.yaw += dt * at.spin; else if (at.gap > .4f && Up) FaceHero(e, dt, 3); }) },
        new Attack { name = "ninetails", max = 15, dur = 1.4f, recover = 1.2f, w = 4, cd = 6, run = (e, def) => // nine tails strike one after another, first as a fan, then in no order at all
        {
            const float S = .21f; var idx = Enumerable.Range(0, 9); var order = e.phase > 1 ? Shuffled(idx) : U.Chance(.5f) ? idx.ToArray() : idx.Reverse().ToArray(); TurnNow(e); Anim(e, "slam", 1.7f); float y0 = e.yaw; var a = Begin(e, def, 1 + 9 * S); a.turn = false;
            for (int q = 0; q < 9; q++) { int i = q, k = order[q]; a.cues.Add((.1f + i * S, _ => { if (i % 3 == 2) Anim(e, "slam", 1.1f); Row(e, 15, .95f, .85f, .75f, a, 6, z => { z.yaw = y0 + (k - 4) * .27f; z.spike = 1.6f; z.spikeFx = "fox"; z.step = 2.4f; z.shake = .12f; z.sound = i % 2 > 0 ? null : "slam"; }); })); }
        } },
        new Attack { name = "nineflames", max = 40, dur = 3, recover = 1, w = 8, cd = 8, run = (e, def) => // a flame lights up on the tip of every tail, and every tail throws its own
        {
            var held = new Proj[9]; const float T0 = 1.25f; float gap = .24f - e.phase * .03f; var order = Shuffled(Enumerable.Range(0, 9)); TurnNow(e); Anim(e, "float", 3.6f); Snd("fire_cast", e.pos);
            var a = Begin(e, def, T0 + 9 * gap + .4f, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 4); for (int i = 0; i < 9; i++) if (held[i] != null) held[i].pos = Tail(e, i); }); a.turn = false;
            for (int q = 0; q < 9; q++) { int i = q; a.cues.Add((.15f + i * .1f, _ => { var p = Shoot(e, "fireball", Tail(e, i), Vector3.down * .01f, .5f, 0, .34f, 1.5f, 5, FoxFire); p.knock = 3; p.status = "fire"; p.passed = true; held[i] = p; Fx.Burst("magic", p.pos, FoxFire, .7f, default, 8); })); }
            for (int q = 0; q < 9; q++) { int i = q, k = order[q]; a.cues.Add((T0 + i * gap, _ => { var p = held[k]; held[k] = null; if (p == null || !Up || !shots.Contains(p)) return; if (i % 3 == 0) Snd("fire_cast", p.pos, .7f); p.vel = Aim(p.pos, 15 + e.phase, 0, i % 3 == 2 ? .75f : .15f); p.passed = false; p.life = 3; p.home = i % 3 == 1 ? 1.1f : 0; p.prey = P; Fx.Burst("magic", p.pos, FoxFire, 1, default, 10); })); }
        } },
        new Attack { name = "foxtrail", max = 40, dur = 3, recover = 1.1f, w = 4, cd = 11, run = (e, def) => // runs a circle of blue fire around the hero, then the circle falls inward
        {
            const float R = 7, T = 2.7f; var o = InArena(e, (Up ? P.pos : e.pos).Y(e.pos.y), R + 1.2f); int side = U.Chance(.5f) ? -1 : 1; float drop = 0; Snd("enemy_spawn", e.pos);
            Begin(e, def, T + .25f, (at, dt) =>
            {
                if (at.t > T - .35f) { Halt(e, dt); if (Up) FaceHero(e, dt, 8); return; } var p = (e.pos - o).Y(0); float d = Mathf.Max(p.magnitude, .01f), r = Mathf.Clamp((d - R) / 2.5f, -1, 1); p /= d; var way = new Vector3(p.z * side - p.x * r, 0, -p.x * side - p.z * r).normalized; e.mv = way * (17 * Clamp01(at.t / .3f)); e.yaw = U.Yaw(way);
                if ((drop -= dt) <= 0 && Mathf.Abs(d - R) < 2) { drop = .13f; Spot(e, e.pos, 1.35f, .55f, .45f, null, 2, z => { z.heavy = false; z.status = "fire"; z.color = FoxFire; z.fx = "magic"; z.sound = null; z.spike = 1.7f; z.spikeFx = "fox"; }); }
            }, (1.5f, a => Spot(e, o, 5.4f, T - 1.5f, 1.15f, a, 9, z => { z.big = z.remote = true; z.shake = .5f; z.sound = "explosion"; z.status = "fire"; z.strike = _ => Fx.Burst("nova", o, FoxFire, 2.2f); }))).turn = false;
        } },
        new Attack { name = "mirage", max = 40, dur = 1.4f, recover = 1.2f, w = 4, cd = 12, run = (e, def) => // one fox becomes several; each lights its tails and spits a fan of flame
        {
            int n = Mathf.Min(4, 1 + e.phase) + 1, real = Random.Range(0, n), made = 0; float a0 = Rnd(0, U.Tau); var set = new List<Prop>(); Snd("enemy_spawn", e.pos); Fx.Burst("magic", e.pos, e.def.color, 2.4f, default, 40);
            for (int i = 0; i < n && Up; i++) { float y = a0 + i * U.Tau / n; var q = InArena(e, (P.pos + U.Dir(y) * 9).Y(e.pos.y), 1.8f); Fx.Burst("magic", q.Up(1.5f), e.def.color); if (i == real) { Teleport(e, q); set.Add(null); continue; } var g = Take("phantom", q, made++); g.life = 30; g.yaw = y + Mathf.PI; g.act = 3; set.Add(g); }
            var order = Shuffled(Enumerable.Range(0, set.Count)); TurnNow(e); e.vyaw = e.yaw; Strikes(e, def, n + 1, (i, d, at) =>
            {
                if (i == 0) return .55f; if (!Up || i > order.Length) return d; var g = set[order[i - 1]]; var who = g != null ? g.pos : e.pos; float y = U.Yaw(P.pos - who); if (g != null) { g.yaw = y; g.act = 4; } else { TurnNow(e); Anim(e, "cast", d * 2); }
                at.cues.Add((at.t + d, _ => { var from = (who + U.Dir(y) * 2.2f).Up(2.6f); var u = Aim(from, 16, 0, .35f); foreach (float s in new[] { -.3f, -.1f, .1f, .3f }) { var p = Shoot(e, "fireball", from, Quaternion.Euler(0, s * Mathf.Rad2Deg, 0) * u, .55f, 0, .32f, 1.4f, 3, FoxFire); p.knock = 3; p.status = "fire"; } Fx.Burst("magic", from, FoxFire); Snd("fire_cast", from); if (g != null) g.life = g.t + .4f; })); return d * .85f;
            });
        } },
        new Attack { name = "ninthmoon", max = 40, dur = 5, recover = 1.8f, w = 7, cd = 26, phase = 2, run = (e, def) => // rises on her own fire while nine streams feed a blue star, then lets it fall
        {
            var orb = Take("orb", e.pos); orb.on = false; float y0 = e.pos.y, mote = 0, grow = 0, shot = -1; const float T = 3; int n = e.phase - 1; float last = T + (n - 1) * 2.2f + 1.45f; Vector3 to = e.pos, from = e.pos; Anim(e, "float", 3 + n * 2.4f); Snd("boss_roar", e.pos, .8f); Fx.Burst("nova", e.pos, FoxFire, 1.6f); Fx.Shake(.25f, 1.2f);
            var a = Begin(e, def, T + (n - 1) * 2.2f + 1.9f, (at, dt) =>
            {
                bool over = at.t > last; float k = Clamp01((at.t - (grow > 0 ? grow : .4f)) / (grow > 0 ? .75f : T - .6f)); e.mv = Vector3.zero; e.body.vel.y = Mathf.Clamp(((over ? y0 : y0 + 4.6f + Mathf.Sin(at.t * 2.2f) * .25f) - e.pos.y) * 2.6f, -9, 7); if (Up) FaceHero(e, dt, 3); if (over) { orb.on = false; return; }
                orb.on = at.t > .5f; if (shot < 0) { orb.pos = e.pos.Up(6.6f); orb.scale = Vector3.one * (.15f + 1.75f * k); } else { shot = Mathf.Min(1, shot + dt / 1.45f); orb.pos = Vector3.Lerp(from, to, shot * shot); } if ((mote -= dt) > 0 || k >= 1) return; mote = .05f; var tip = Tail(e, Random.Range(0, 9)); foreach (float q in new[] { .15f, .5f, .85f }) Fx.Burst("magic", Vector3.Lerp(tip, orb.pos, q), FoxFire, .6f, default, 2);
            }); a.turn = false; a.air = e.body.flying = true;
            for (int q = 0; q < n; q++) a.cues.Add((T + q * 2.2f, at => { if (!Up) return; to = Guess(e, 1.4f, .35f); to.y = Gy(to.x, to.z, y0 + 1.5f); from = orb.pos; shot = 0; Snd("nova", from); Fx.Shake(.3f, .4f); var c = to; Spot(e, c, 6.8f, 1.45f, 1.6f, at, 14, z => { z.big = z.remote = true; z.shake = .9f; z.sound = "explosion"; z.status = "fire"; z.strike = _ => { Fx.Burst("explosion", c, FoxFire, 2.4f); Fx.Burst("nova", c, FoxFire, 3.4f); Wave(e, c, level.arenaRadius * 1.6f, .7f, 10); RingOf(e, c, 8.6f, 9, .8f, 2.2f, 2, "fox", "fire", FoxFire); shot = -1; grow = at.t; }; }); }));
        } },
        new Attack { name = "moonleap", min = 3.5f, max = 22, dur = 1.9f, recover = 1.6f, w = 3, cd = 5, run = (e, def) =>
        {
            Anim(e, "slam", 2.2f); const float T = .75f; Begin(e, def, 2.2f, (at, dt) => { if (!at.air) Halt(e, dt); }, (.35f, at =>
            {
                var to = Landing(e, Lead(.35f)); e.yaw = U.Yaw(to - e.pos); at.turn = false; at.air = true; e.mv = (to - e.pos).Y(0) / T; e.body.vel.y = Phys.Gravity * T * .5f + (to.y - e.pos.y) / T; e.body.onGround = false; Spot(e, to, 3.7f, T, 1.35f, at, 7, z => { z.big = true; z.shake = .5f; z.strike = _ => { at.air = false; e.mv = Vector3.zero; if (e.phase > 1) RingOf(e, to, 5.4f, 10, .8f, 2.2f, 2, "fox", "fire"); }; });
            }));
        } },
        new Attack { name = "spiritgates", max = 40, dur = 1.6f, recover = 1, w = 4, cd = 13, phase = 2, run = (e, def) => // the arena is cut into lanes: every second one burns, then the others, then crossways
        {
            Anim(e, "roar", 1.4f); float R = level.arenaRadius, y0 = Rnd(0, U.Tau); Strikes(e, def, 1 + e.phase, (i, d, _) => { float y = y0 + (i > 1 ? Mathf.PI / 2 : 0), T = Mathf.Max(.75f, d); Anim(e, i % 2 > 0 ? "slam" : "cast", T * 2); for (int q = -4; q <= 4; q++) { int k = q; if ((k + i) % 2 != 0) continue; Spot(e, (level.arena + U.Right(y) * (k * R / 4.5f) - U.Dir(y) * R).Y(e.pos.y), R / 9.6f, T, .8f, null, 3, z => { z.shape = "line"; z.length = R * 2; z.yaw = y; z.step = 4.5f; z.shake = k != 0 ? 0 : .2f; z.sound = k > -3 ? null : "nova"; z.status = "fire"; }); } return T; });
        } },
        Call("pack", 2, 26),
    };

    // ---------------------------------------------------------------- world 8: Euryale, stone, venom, and a spear that comes twice
    static readonly Color Green = U.Hex(0x7dff3a);
    Attack[] Medusa() => new[]
    {
        new Attack { name = "trident", max = 9, dur = 1.3f, recover = 1.1f, w = 5, run = (e, def) => { int n = 3 + e.phase; Strikes(e, def, n, (i, d, at) => // thrust, thrust, sweep; the last thrust is thrown out far
        {
            TurnNow(e); bool last = i == n - 1, sweep = i % 3 == 2; Anim(e, last ? "charge" : sweep ? "attack2" : "attack1", d * 2); if (last) return Dash(e, at, d, 1.4f, 1.2f); if (sweep) Cut(e, 6.6f, 165, d, .9f, at, 5); else Row(e, 9.5f, 1, d, .8f, at, 4, z => z.sound = "swing"); return d;
        }, (at, dt) => { if (!Dashing(e, at, dt)) Advance(e, dt, 5.5f); }); } },
        new Attack { name = "gaze", min = 1.5f, max = 40, dur = 1.6f, recover = .9f, w = 5, cd = 11, run = (e, def) => // her eyes follow the hero, hold still for a heartbeat, and turn what they see to stone
        {
            float track = 0, glow = 0; Strikes(e, def, e.phase, (_, d, at) => { float T = Mathf.Max(.5f, d); const float follow = .85f; Anim(e, "roar", (follow + T) * 1.6f); Snd("enemy_attack", e.pos); track = follow; glow = follow + T; at.cues.Add((at.t + follow, _ => { if (Up) Cut(e, 17, 42, T, .5f, at, 0, z => { z.heavy = false; z.remote = true; z.status = "stone"; z.fx = "stone"; z.shake = .3f; z.sound = "stone_crumble"; z.tint = e.def.color; }); })); return follow + T + .1f; },
                (_, dt) => { Halt(e, dt); if ((track -= dt) > 0 && Up) FaceHero(e, dt, 9); if ((glow -= dt) > 0 && U.Chance(dt * 30)) Fx.Burst("magic", Muzzle(e), U.Hex(0x9dff4a), .5f, default, 4); });
        } },
        new Attack { name = "snakestorm", min = 2, max = 40, dur = 1.4f, recover = .9f, w = 3, cd = 8, run = (e, def) => Strikes(e, def, 3 + e.phase * 2, (i, d, _) => // the snakes in her hair spit at will
        {
            if (!Up) return d; if (i % 2 == 0) Anim(e, "cast", .9f); TurnNow(e); if (i % 4 == 3) Fan(e, "fireball", 5, .95f, 14, .5f, 1.1f, .3f, Green, "poison"); else { var from = Muzzle(e); var p = Shoot(e, "fireball", from, Quaternion.Euler(0, Rnd(-34, 34), 0) * Aim(from, 11, 0, .2f), .5f, 0, .28f, 1.2f, 3, Green); p.home = 2; p.prey = P; p.knock = 2; p.status = "poison"; Snd("enemy_spawn", from, .5f); } return d * .5f;
        }, (_, dt) => Advance(e, dt, 4)) },
        new Attack { name = "coil", max = 7, dur = 1.3f, recover = 1, w = 4, cd = 6, run = (e, def) => Strikes(e, def, 1 + e.phase, (i, d, at) => // the tail comes round, and round again wider or tighter
        {
            Anim(e, i % 2 > 0 ? "attack2" : "slam", d * 2); at.spin = 1 / d; if (i % 2 == 0) { Spot(e, e.pos, 5.4f, d, .95f, at, 8, z => { z.big = true; z.shake = .25f; z.sound = "swing_heavy"; }); return d; } bool struck = false; for (int q = 0; q < 10; q++) { int k = q; Spot(e, e.pos + U.Dir(k * U.Tau / 10) * 7.4f, 2.5f, d, .9f, at, 6, z => { z.shake = k > 0 ? 0 : .25f; z.sound = k > 0 ? null : "swing_heavy"; z.spare = () => struck; z.onHit = _ => struck = Game.heroes.Count == 1; }); } return d;
        }, (at, dt) => { Halt(e, dt); e.yaw += dt * 5 * (at.spin > 0 ? at.spin : 1); }) },
        new Attack { name = "venompools", max = 40, dur = 1.5f, recover = .8f, w = 3, cd = 11, run = (e, def) => { Anim(e, "cast", 1.5f); Begin(e, def, 1.5f, null, (.7f, _ => { for (int q = 0; q < 4 + e.phase && Up; q++) { int i = q; Toss(e, "fireball", InArena(e, (P.pos + U.Dir(Rnd(0, U.Tau)) * (i > 0 ? Rnd(2.8f, 8) : 0)).Y(e.pos.y)), .85f + i * .09f, 1.6f, .35f, Green, 1.2f, z => { z.knock = 1; z.shake = .05f; z.sound = i > 0 ? null : "slam"; z.status = "poison"; z.strike = p => Venom(e, p.pos, 1.8f, 6); }); } })); } }, // venom rains down and stays
        new Attack { name = "gallery", max = 40, dur = 1.6f, recover = 1, w = 4, cd = 13, phase = 2, run = (e, def) => // rings of stone close in on the hero; the way out is always somewhere else
        {
            Anim(e, "slam", 1.6f); Snd("stone_crumble", e.pos); Strikes(e, def, 2 + e.phase, (i, d, _) =>
            {
                if (!Up) return d; if (i % 2 > 0) Anim(e, "cast", d * 2); var p = P.pos.Y(e.pos.y); float a0 = Rnd(0, U.Tau), T = Mathf.Max(.65f, d); foreach (float R in new[] { 2.2f, 5 }) for (int q = 3; q < 12; q++) { int k = q; if (R < 3 && k % 2 > 0) continue; Spot(e, InArena(e, p + U.Dir(a0 + k * U.Tau / 12) * R, 0), R < 3 ? 1.5f : 1.45f, T, .75f, null, 3, z => { z.heavy = false; z.spike = 2.6f; z.spikeFx = "marble"; z.shake = .04f; z.sound = k == 4 ? "stone_crumble" : null; }); } return T;
            });
        } },
        Call("brood", 2, 25),
    };

    // ---------------------------------------------------------------- world 9: Veyra, five elements, five ways to suffer
    Attack[] Archmage() => new[]
    {
        new Attack { name = "staffwork", max = 8, dur = 1.3f, recover = 1, w = 4, run = (e, def) => { var kinds = Shuffled(Elements5); Strikes(e, def, 2 + e.phase, (i, d, at) => // steps through space and swings a staff that is never the same element twice
        {
            if (!Up) return d; string k = kinds[i % 5]; if (ToHero(e, out _) > 5) Rift(e, e.radius + 2.6f); TurnNow(e); Anim(e, i % 3 == 2 ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); if (i % 3 == 2) Spot(e, e.pos, 5, d, 1, at, 9, z => { z.big = true; Element(z, k, .3f); z.knock = 9; }); else Cut(e, 6, 130, d, .75f, at, 3, z => { Element(z, k); z.sound = "swing"; }); return d;
        }); } },
        new Attack { name = "pyre", max = 40, dur = 1.5f, recover = .8f, w = 3, cd = 8, run = (e, def) => Strikes(e, def, 2 + e.phase, (i, d, _) => // fire: a volley, and a wall of flame behind it
        {
            if (!Up) return d; TurnNow(e); Anim(e, "cast", d * 2); for (int q = -1; q <= 1; q++) { int s = q; Row(e, level.arenaRadius * 1.5f, .8f, d, .75f, null, 3, z => { z.yaw = e.yaw + s * (i % 2 > 0 ? .55f : .28f); z.remote = true; Element(z, "fire", s != 0 ? 0 : .15f); z.spike = 1.6f; z.spikeFx = "fire"; z.step = 2.4f; z.sound = s != 0 ? null : "explosion"; }); } if (e.phase > 1) Fan(e, "fireball", 3, .4f, 13, .45f, 1.2f, .3f, null, "fire"); return d;
        }, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 6); }) },
        new Attack { name = "glacier", max = 40, dur = 1.5f, recover = .9f, w = 3, cd = 9, run = (e, def) => Strikes(e, def, 3 + e.phase, (i, d, _) => // ice: spears grow along the hero's path and freeze what they touch
        {
            if (!Up) return d; Anim(e, "slam", d * 2); TurnNow(e); var q = Guess(e, d, i % 2 > 0 ? .95f : .3f); Spot(e, q, 2.5f, d, .8f, null, 3, z => { z.big = true; Element(z, "ice", .2f); z.spike = 3.4f; }); for (int k = 0; k < 4; k++) Spot(e, InArena(e, q + U.Dir(Rnd(0, U.Tau)) * 4.2f, 0), 1.3f, d + .2f, .6f, null, 3, z => { Element(z, "ice", 0, true); z.spike = 2.2f; }); return d * .85f;
        }) },
        new Attack { name = "tempest", max = 40, dur = 1.5f, recover = .8f, w = 3, cd = 9, run = (e, def) => { Anim(e, "roar", 1.6f); int n = 7 + e.phase * 3; Rain(e, Begin(e, def, 1.3f + n * .2f, (_, dt) => Advance(e, dt, 3)), n, .2f, .62f, 1.75f, .6f, .7f, (_, z) => Element(z, "shock", .1f)); } }, // lightning: strikes that hardly wait
        new Attack { name = "miasma", max = 40, dur = 1.4f, recover = .8f, w = 3, cd = 12, run = (e, def) => Strikes(e, def, 2 + e.phase, (i, d, _) => { if (!Up) return d; Anim(e, "cast", d * 1.8f); TurnNow(e); Toss(e, "fireball", Guess(e, .9f, i % 2 > 0 ? .8f : .1f), d + .35f, 2.2f, .55f, Green, 2, z => { z.knock = 1; z.status = "poison"; z.strike = p => Venom(e, p.pos, 2.5f, 7); }); return d * .8f; }, (_, dt) => Advance(e, dt, 3.5f)) }, // poison: seekers that burst into standing clouds
        new Attack { name = "voidrift", max = 40, dur = 1.6f, recover = .9f, w = 4, cd = 14, run = (e, def) => // a hole that drinks light, energy and anyone too slow; he keeps casting beside it
        {
            Anim(e, "slam", 1.6f); const float T = 3.1f; var (m, z) = BlackHole(e, .6f, 4.2f, T, 1.1f); z.status = "void"; z.tint = El["void"].color; z.heavy = false; z.knock = 10; int n = 2 + e.phase; var kinds = Shuffled(new[] { "fire", "ice", "poison" }); z.atk = Strikes(e, def, n, (i, d, at) => { TurnNow(e); Anim(e, "cast", d * 2); string k = kinds[i % 3]; if (i > 0) Fan(e, El[k].proj, 3, .5f, 16, .45f, 1.3f, .3f, El[k].color, k); return i == n - 1 ? Mathf.Max(d, T + .3f - at.t) : d; }, (at, dt) => { Halt(e, dt); Swirl(m, at.t, T); });
        } },
        new Attack { name = "wheel", max = 40, dur = 1.6f, recover = 1.2f, w = 5, cd = 15, phase = 2, run = (e, def) => // a wheel of all elements around him that turns, stops and turns back
        {
            Anim(e, "roar", 1.4f); float y = Rnd(0, U.Tau); var kinds = Shuffled(Elements5); Strikes(e, def, 3 + e.phase, (i, d, _) => { float T = Mathf.Max(.7f, d); y += (U.Chance(.5f) ? -1 : 1) * U.Tau / 10; Anim(e, i % 2 > 0 ? "slam" : "cast", T * 2); for (int q = 0; q < 5; q++) { int j = q; Cut(e, level.arenaRadius * 1.3f, 34, T, .75f, null, 3, z => { z.yaw = y + j * U.Tau / 5; z.remote = true; Element(z, kinds[j], j > 0 ? 0 : .2f, j > 1); }); } return T; });
        } },
    };

    // ---------------------------------------------------------------- world 10: the dragon everyone expected
    Attack[] Dragon() => new[]
    {
        new Attack { name = "jaws", max = 9, dur = 1.3f, recover = 1.1f, w = 5, run = (e, def) => { int n = 3 + e.phase; Strikes(e, def, n, (i, d, at) => // bite, claw, claw, then the whole weight of him
        {
            TurnNow(e); bool last = i == n - 1; Anim(e, last ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); if (last) Spot(e, Ahead(e, 4), 4.2f, d, 1.25f, at, 10, z => { z.big = true; z.shake = .45f; z.strike = q => RingOf(e, q.pos, 6, 9, .8f, 2.2f, 3, "ember", "fire"); }); else if (i % 2 > 0) Cut(e, 7, 135, d, .8f, at, 5); else Row(e, 8.5f, 1.5f, d, .95f, at, 7, z => z.sound = "swing_heavy"); return d;
        }, (_, dt) => Advance(e, dt, 6)); } },
        new Attack { name = "firebreath", min = 1, max = 40, dur = 2, recover = 1.1f, w = 5, cd = 8, run = (e, def) => { TurnNow(e); Breath(e, def, "fire", 130, 7, .2f - e.phase * .015f, 17, .85f); } },
        new Attack { name = "tailsweep", max = 7, dur = 1.2f, recover = .8f, w = 4, cd = 6, run = (e, def) => Strikes(e, def, e.phase, (_, d, at) => { Anim(e, "attack2", d * 2); at.spin = 1 / d; Spot(e, e.pos, 7.2f, d, 1, at, 11, z => { z.big = true; z.shake = .35f; z.sound = "swing_heavy"; }); return d; }, (at, dt) => { Halt(e, dt); e.yaw += dt * 4.5f * (at.spin > 0 ? at.spin : 1); }) },
        new Attack { name = "skydive", max = 40, dur = 6, recover = 1.4f, w = 5, cd = 14, run = Flight },
        new Attack { name = "wingbeat", max = 40, dur = 1.5f, recover = .9f, w = 3, cd = 11, run = (e, def) => Strikes(e, def, 1 + e.phase, (i, d, _) => { Anim(e, "roar", d * 2); TurnNow(e); Fx.Circle(e.pos, 3, d, e.def.tele); if (i > 0) { Wave(e, e.pos, level.arenaRadius * 1.4f, .75f, 13); Fx.Shake(.35f, .3f); Snd("slam", e.pos); Fan(e, "fireball", 3, .8f, 15, .45f, 1.4f, .3f, null, "fire"); } return d; }) }, // gusts to jump over, and embers blown along with them
        new Attack { name = "emberrain", max = 40, dur = 1.8f, recover = .9f, w = 3, cd = 13, phase = 2, run = (e, def) => { Anim(e, "roar", 1.8f); Snd("boss_roar", e.pos, .7f); int n = 12 + e.phase * 2; Rain(e, Begin(e, def, 1.6f + n * .2f, (at, dt) => { if (at.t > 1.4f) Advance(e, dt, 4); else Halt(e, dt); }), n, .2f, .95f, 2, .75f, .7f, (_, z) => { z.status = "fire"; z.strike = q => { if (U.Chance(.45f)) Spill(e, q.pos, 1.5f); }; }); } },
    };

    // ---------------------------------------------------------------- five heads, five breaths, no rest
    Attack[] Hydra() => new[]
    {
        new Attack { name = "fivejaws", max = 14, dur = 1.2f, recover = .8f, w = 6, run = (e, def) => { int n = 4 + e.phase; Strikes(e, def, n, (i, d, at) => // one head after another, each guessing where the hero runs; the last one does not guess
        {
            if (!Up) return d; TurnNow(e); bool last = i == n - 1; Anim(e, last ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); var v = (Guess(e, d, last ? 0 : new[] { .2f, .9f, .5f }[i % 3]) - e.pos).Y(0); Spot(e, e.pos + v.normalized * Mathf.Clamp(v.magnitude, 3, 12), last ? 4 : 2.4f, d, last ? 1.3f : .85f, at, last ? 11 : 4, z => { z.big = z.heavy = last; z.shake = last ? .5f : .18f; z.sound = last ? "slam" : "swing_heavy"; if (last) z.strike = q => RingOf(e, q.pos, 6.2f, 10, .6f, 2.2f, 3); }); return d * .92f;
        }, (_, dt) => Advance(e, dt, 6)); } },
        new Attack { name = "fivebreaths", max = 40, dur = 2, recover = .9f, w = 5, cd = 9, run = (e, def) => // the heads breathe in no order; every slice is another element
        {
            TurnNow(e); float y0 = e.yaw; const float W = 31; var order = new List<int>(); for (int r = 0; r < e.phase; r++) order.AddRange(Shuffled(Enumerable.Range(0, 5))); Anim(e, "cast", 1.6f); var a = Begin(e, def, .95f + order.Count * .3f); a.turn = false;
            for (int q = 0; q < order.Count; q++) { int i = q, h = order[q]; a.cues.Add((.15f + i * .3f, _ => { if (i % 5 == 3) Anim(e, "cast", 1.4f); Cut(e, level.arenaRadius * 1.5f, W, .72f, .85f, a, 3, z => { z.yaw = y0 + (h - 2) * W * Deg; z.remote = true; Element(z, Elements5[h], .12f); }); })); }
        } },
        new Attack { name = "deluge", max = 40, dur = 2, recover = 1, w = 4, cd = 10, run = (e, def) => { TurnNow(e); Breath(e, def, U.Pick(Elements5), 200, 9, .17f - e.phase * .012f, 20, .9f); } },
        new Attack { name = "quake", max = 40, dur = 1.4f, recover = .8f, w = 4, cd = 10, run = (e, def) => Strikes(e, def, 2 + e.phase, (i, d, _) => // rolling waves at an uneven pace, spears from the ground between them
        {
            Anim(e, "slam", d * 2); Fx.Circle(e.pos, 3.4f, d, e.def.tele); if (i == 0) return d; Wave(e, e.pos, level.arenaRadius * 1.4f, .8f, i % 2 > 0 ? 16 : 10); Fx.Shake(.4f, .3f); Snd("slam", e.pos); if (Up) Spot(e, Guess(e, .7f, .7f), 1.9f, .7f, .7f, null, 3, z => { z.heavy = false; z.spike = 3; z.spikeFx = "ice"; }); return d;
        }) },
        new Attack { name = "stampede", min = 2.5f, max = 40, dur = 1.4f, recover = 1, w = 4, cd = 8, run = (e, def) => Strikes(e, def, 1 + e.phase, (_, d, at) => { TurnNow(e); Anim(e, "charge", d + .7f); return Dash(e, at, d, 2.5f, 1.1f, 25, z => { z.knock = 12; z.shake = .35f; z.strike = _ => Snd("boss_roar", e.pos, .5f); }); }, (at, dt) => Dashing(e, at, dt)) }, // runs the hero down, turns, and does it again
        new Attack { name = "depths", max = 40, dur = 1.4f, recover = 1.1f, w = 4, cd = 16, run = (e, def) => // sinks into the black water; heads break the floor, and then all of her does
        {
            Anim(e, "charge", 1.1f); Snd("stone_crumble", e.pos); float deep = e.height * 1.2f, t = 0, puff = 0, wait = .1f; int n = 3 + e.phase, i = 0; string s = "dive"; Begin(e, def, 1e9f, (at, dt) =>
            {
                t += dt; if (s == "dive") { Halt(e, dt); e.sink = deep * Mathf.Pow(Clamp01((t - .35f) / .6f), 2); if ((puff -= dt) < 0) { puff = .12f; Fx.Burst("dust", e.pos, null, 2.4f, default, 14); } if (t > .95f) { s = "hunt"; t = 0; at.air = true; } }
                else if (s == "hunt")
                {
                    float l = ToHero(e, out var h); e.mv = Up && l > .6f ? h * Mathf.Min(12, l * 4) : Vector3.zero; if ((wait -= dt) > 0) return; if (i < n) { float d = Beat(e) * .85f; if (Up) Spot(e, Guess(e, d, i % 2 > 0 ? .8f : .1f), 2.2f, d, .8f, at, 5, z => { z.remote = true; z.heavy = false; z.shake = .2f; z.spike = 4.2f; z.spikeFx = "ice"; z.sound = "stone_crumble"; }); i++; wait = d * .7f; return; }
                    s = "rise"; t = 0; e.mv = Vector3.zero; Spot(e, e.pos, 5.2f, Mathf.Max(.75f, Beat(e)), 1.4f, at, 13, z => { z.big = true; z.shake = .7f; z.strike = _ => { s = "out"; t = 0; Anim(e, "roar", 1.3f); Snd("explosion", e.pos); Fx.Burst("stone", e.pos, null, 2.6f, default, 40); RingOf(e, e.pos, 7.6f, 14, .6f, 2.2f, 4, "ice"); }; });
                }
                else if (s == "rise") e.mv = Vector3.zero; else { Halt(e, dt); e.sink = deep * (1 - Clamp01(t / .22f)); if (t > .22f) { e.sink = 0; at.air = false; } if (t > .9f) at.dur = at.t; }
            }).turn = false; e.cds[def.name] = time + 20;
        } },
        new Attack { name = "elementstorm", max = 40, dur = 1.8f, recover = .8f, w = 4, cd = 13, phase = 2, run = (e, def) => { Anim(e, "roar", 1.8f); Snd("boss_roar", e.pos, .7f); int n = 14 + e.phase * 3; Rain(e, Begin(e, def, 1.4f + n * .17f, (at, dt) => { if (at.t > 1.2f) Advance(e, dt, 5); else Halt(e, dt); }), n, .17f, .85f, 2, .65f, .6f, (i, z) => Element(z, Elements5[i % 5], .06f, i % 2 > 0)); } }, // everything falls at once while she keeps walking
        new Attack { name = "lastlight", max = 40, dur = 2, recover = 1.4f, w = 7, cd = 19, phase = 2, run = (e, def) => // the whole arena dies except for small rounds of light; get into one, now
        {
            Anim(e, "roar", 1.6f); Snd("boss_roar", e.pos, .6f); var c = level.arena; float R = level.arenaRadius; Strikes(e, def, e.phase, (i, d, _) =>
            {
                float T = Mathf.Max(1.25f, 1.75f - i * .2f), b = Up ? U.Yaw(P.pos - c) : 0; var safe = new List<Vector3>(); for (int k = 0; k < 3; k++) { var q = (c + U.Dir(b + .7f + k * U.Tau / 3 + Rnd(-.3f, .3f)) * (R * Rnd(.3f, .62f))).Y(e.pos.y); safe.Add(q); Fx.Circle(q.Up(.03f), 2.5f, T, U.Hex(0xfff0a8)); Fx.Burst("heal", q, null, 1.4f, default, 24); } Anim(e, i % 2 > 0 ? "cast" : "slam", T * 2);
                Spot(e, c.Y(e.pos.y), R + 3, T, 1.15f, null, 6, z => { z.big = z.silent = true; z.shake = .7f; z.sound = "explosion"; z.spare = () => safe.Exists(q => U.Flat(q, P.pos) < 2.6f); z.strike = _ => { for (int k = 0; k < 14; k++) { var p = (c + U.Dir(k * 2.4f) * (R * Mathf.Sqrt((k + .5f) / 14))).Y(e.pos.y); if (safe.Exists(q => U.Flat(q, p) < 3.4f)) continue; Fx.Burst("explosion", p, e.def.color, 1.5f, default, 14); Spike(p, 3.2f, "star"); } }; }); return T + .15f;
            });
        } },
    };

    // ---------------------------------------------------------------- the hydra reborn: everything it was, everything it ate, and wings
    Attack[] Unbound() => new[]
    {
        new Attack { name = "sevenjaws", max = 14, dur = 1.2f, recover = .7f, w = 6, run = (e, def) => Strikes(e, def, 3 + e.phase, (i, d, at) => // heads strike in pairs left and right of the hero, then all of them where the hero stands
        {
            if (!Up) return d; TurnNow(e); bool all = i % 3 == 2; float l = Mathf.Clamp(ToHero(e, out var h), 4, 13); Anim(e, all ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); foreach (int k in all ? new[] { 0 } : new[] { -1, 1 }) Spot(e, e.pos + h * l + U.Right(U.Yaw(h)) * (k * 2.6f), all ? 4.6f : 2.5f, d, all ? 1.25f : .85f, at, all ? 11 : 4, z => { z.big = z.heavy = all; z.shake = all ? .5f : .18f; z.sound = all ? "slam" : "swing_heavy"; if (all) z.strike = q => { RingOf(e, q.pos, 6.8f, 11, .6f, 2.2f, 3, "ember"); Spill(e, q.pos, 2); }; }); return d * .95f;
        }, (_, dt) => Advance(e, dt, 7)) },
        new Attack { name = "crossfire", max = 40, dur = 1.6f, recover = .8f, w = 5, cd = 9, run = (e, def) => // seven lines of fire, one from each mouth, and again in the gaps
        {
            TurnNow(e); float y0 = e.yaw; Strikes(e, def, 2 + e.phase, (i, d, at) => { Anim(e, "cast", d * 2); for (int q = 0; q < 7; q++) { int k = q; Row(e, level.arenaRadius * 1.6f, 1.15f, d, .9f, at, 3, z => { z.yaw = y0 + (k + i % 2 / 2f) * U.Tau / 7; z.remote = true; Element(z, i % 2 > 0 ? "void" : "fire", k > 0 ? 0 : .25f, k > 0); if (k == 0) z.sound = "fire_cast"; }); } return d; });
        } },
        new Attack { name = "worldfire", max = 40, dur = 9, recover = 1.5f, w = 7, cd = 24, phase = 2, run = (e, def) => // over the arena on its wings, turning beams of fire below it, and then all of its weight
        {
            var c = level.arena.Y(e.pos.y); float T = 5.6f + e.phase * .6f, y0 = Rnd(0, U.Tau), next = 1.3f; const float up = 9; int turn = U.Chance(.5f) ? 1 : -1, k = 0; bool fell = false; Anim(e, "charge", 1.2f); Snd("boss_roar", e.pos); Fx.Burst("dust", e.pos, null, 3, default, 40);
            Begin(e, def, T + 2.6f, (at, dt) =>
            {
                var l = (c - e.pos).Y(0); e.mv = l.magnitude > .3f ? l.normalized * Mathf.Min(14, l.magnitude * 3) : Vector3.zero; at.air = at.t < T + 1.1f; e.sink = at.t < T + .85f ? -up * Mathf.Pow(Clamp01(at.t / 1.2f), .7f) : -up * (1 - Mathf.Pow(Clamp01((at.t - T - .85f) / .25f), 2)); if (Up && !fell) FaceHero(e, dt, 2);
                if (at.t > next && at.t < T - .6f)
                {
                    next += .34f; if (k % 4 == 0) { Anim(e, "cast", 1.3f); if (Up) Spot(e, Guess(e, .9f), 2.3f, .9f, .85f, null, 3, z => Element(z, "fire", .2f)); } for (int j = 0; j < 3; j++) { int q = j; Spot(e, c, 1.3f, .75f, .8f, null, 3, z => { z.shape = "line"; z.length = level.arenaRadius + 1; z.yaw = y0 + turn * k * .17f + q * U.Tau / 3; Element(z, "fire", 0, q > 0 || k % 2 > 0); }); } k++;
                }
                if (at.t > T && !fell) { fell = true; Anim(e, "slam", 2.2f); Spot(e, c, 8, 1.1f, 1.4f, null, 14, z => { z.big = true; z.shake = .9f; z.sound = "explosion"; z.strike = _ => { e.sink = 0; Wave(e, c, level.arenaRadius * 1.4f, .8f, 12); RingOf(e, c, 11, 16, .7f, 2.2f, 4, "ember"); }; }); }
            }).turn = false;
        } },
    }.Concat(Hydra().Where(a => a.name is "deluge" or "stampede" or "elementstorm" or "lastlight")).Concat(Dragon().Where(a => a.name is "skydive" or "wingbeat" or "tailsweep")).ToArray(); // it has forgotten nothing
}
