// Moves the bosses put together from: passes through the ring, rows that cross it, shelters, whirls and blows that change between near and far. Also what the first three bosses have beyond their old attacks.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
public partial class Foes
{
    /** Straight runs through the ring, one after another, that leave something behind where the boss ran. */
    Attack Passes(string name, int n, float half, float mult, float speed, float cd, Action<Foe, Vector3> trail, int phase = 1) => new() { name = name, min = 1.5f, max = 40, dur = 1.6f, recover = 1.5f, w = 4, cd = cd, phase = phase, run = (e, def) => Strikes(e, def, n + e.phase - 1, (_, d, at) =>
    {
        TurnNow(e); d = Mathf.Max(d, .7f); at.w = 0; Anim(e, "charge", d * 2 + .4f); return Dash(e, at, d, half, mult, speed, z => { z.knock = 10; z.strike = _ => Snd(e.def.growl, e.pos); });
    }, (at, dt) => { if (!Dashing(e, at, dt) || (at.w -= dt) > 0) return; at.w = .11f; trail(e, e.pos); }) };
    /** Rows that cross the ring from one side to the other. With a gap, one place in each row stays free, and it wanders. */
    void Rows(Foe e, Move a, float yaw, float from, int rows, float wait, float delay, float mult, bool gap, Action<int, Zone> set)
    {
        float R = level.arenaRadius, g = Rnd(-6, 6); Vector3 d = U.Dir(yaw), side = U.Right(yaw); for (int q = 0; q < rows; q++)
        {
            int i = q; g = Mathf.Clamp(g + Rnd(-3.6f, 3.6f), -R * .55f, R * .55f); float free = g; a.cues.Add((from + i * wait, _ =>
            {
                var c = (level.arena + d * (((i + .5f) / rows * 2 - 1) * R)).Y(e.pos.y); void Part(float s0, float s1, bool first) => Spot(e, c + side * s0, R / rows * .92f, delay, mult, null, 5, z => { z.shape = "line"; z.length = s1 - s0; z.yaw = U.Yaw(side); z.step = 2.6f; z.shake = first ? .12f : 0; z.sound = first ? "slam" : null; set?.Invoke(i, z); }); if (gap) { Part(-R, free - 2.4f, true); Part(free + 2.4f, R, false); } else Part(-R, R, true);
            }));
        }
    }
    /** Everything is struck except n circles of light. */
    void Shelter(Foe e, int n, float T, float mult, string spike, Color glow)
    {
        float R = level.arenaRadius; var c = level.arena.Y(e.pos.y); float b = Up ? U.Yaw(P.pos - c) : 0; var safe = new List<Vector3>(); for (int k = 0; k < n; k++) { var q = c + U.Dir(b + .7f + k * U.Tau / n + Rnd(-.3f, .3f)) * (R * Rnd(.3f, .6f)); q.y = Gy(q.x, q.z, e.pos.y + 1); safe.Add(q); Fx.Circle(q.Up(.03f), 2.5f, T, U.Hex(0xfff0a8)); Fx.Burst("heal", q, null, 1.4f, default, 24); }
        Snd("aegis", e.pos, 1, .7f); Spot(e, c, R + 3, T, mult, null, 6, z => { z.big = z.silent = true; z.shake = .6f; z.sound = "explosion"; z.safe = safe; z.strike = _ => { for (int k = 0; k < 16; k++) { var p = c + U.Dir(k * 2.4f) * (R * Mathf.Sqrt((k + .5f) / 16)); if (safe.Exists(q => U.Flat(q, p) < 3.4f)) continue; Fx.Burst("explosion", p, glow, 1.5f, default, 14); Spike(p, 3.2f, spike); } }; });
    }
    /** A blow around the boss, or one everywhere but around it. */
    void NearFar(Foe e, Move at, bool near, float d, float mult, string spike, Action<Zone> set = null)
    {
        if (near) { Spot(e, e.pos, 6, d, mult, at, 9, z => { z.big = true; z.shake = .35f; z.remote = true; set?.Invoke(z); }); return; } int k0 = 0; foreach (var (r, n) in new[] { (7.6f, 12), (11.4f, 18), (15, 22) }) for (int k = 0; k < n; k++) { var p = e.pos + U.Dir((k + .5f * (k0 % 2)) * U.Tau / n) * r; k0++; if (U.Flat(p, level.arena) > level.arenaRadius + .5f) continue; bool first = k0 == 1; Spot(e, p, 2.05f, d, mult, null, 5, z => { z.heavy = false; z.sound = first ? "slam" : null; z.shake = first ? .3f : 0; if (k0 % 2 > 0) { z.spike = 2.2f; z.spikeFx = spike; } set?.Invoke(z); }); }
    }
    /** Spins with its arms or its weapon out and comes after the hero. */
    Attack Whirl(string name, float r, float mult, float speed, float sec, float cd, int phase, Action<Foe, int> each = null) => new() { name = name, max = 14, dur = sec, recover = 2, w = 4, cd = cd, phase = phase, run = (e, def) =>
    {
        TurnNow(e); Anim(e, "attack1", 1.6f); Snd("boss_roar", e.pos, .7f); float hit = .1f; int n = 0; var a = Begin(e, def, sec + 1.2f, (at, dt) =>
        {
            if (at.t < .8f || at.t > sec + .8f) { Halt(e, dt); return; } Advance(e, dt, speed); if (Up && ToHero(e, out var h) <= e.radius + 2.5f) e.mv = h * (speed * .35f); e.yaw = U.Wrap(e.yaw + dt * 11); if (U.Chance(dt * 26)) Fx.Burst("dust", e.pos + U.Dir(e.yaw) * (r * .7f), null, 1, default, 6);
            if ((hit -= dt) > 0) return; hit = .55f; if (n % 2 == 0) Anim(e, n % 4 == 0 ? "attack2" : "attack1", 1.1f); Snd("swing_heavy", e.pos); Judge(new Zone { e = e, pos = e.pos, radius = r, mult = mult, heavy = false, knock = 6, remote = true }); each?.Invoke(e, n++);
        }); a.turn = false; a.tele = Fx.Circle(e.pos, r, .8f, e.def.tele);
    } };
    /** Rings of eruptions that walk outward, each with its ways through. */
    Attack Eruptions(string name, string spike, string status, float cd, int phase) => new() { name = name, max = 40, dur = 2, recover = 1.4f, w = 4, cd = cd, phase = phase, run = (e, def) =>
    {
        Anim(e, "slam", 1.6f); int n = 5 + e.phase; var a = Begin(e, def, .7f + n * .38f + .4f); a.turn = false; var c = e.pos; for (int q = 0; q < n; q++) { int i = q; a.cues.Add((.35f + i * .38f, _ => { if (i % 3 == 2) Anim(e, "slam", 1.1f); RingOf(e, c, 3 + i * 2.3f, 8 + i * 4, .75f, 2.4f + i * .12f, 2 + i / 2, spike, status); Fx.Shake(.15f, .2f); Snd("stone_crumble", c, .8f); })); }
    } };

    Attack[] MossKingMore() => new[]
    {
        Hop("treeleap", 4.2f, 1.35f, 8, (e, p) => { Wave(e, p, 18, .75f, 10); if (e.phase > 1) RingOf(e, p, 6.2f, 11, .75f, 2.6f, 2); }), Whirl("treewhirl", 5.2f, .6f, 6.5f, 3, 14, 1), Eruptions("forest", null, null, 13, 2),
        new Attack { name = "rootwall", max = 40, dur = 2.4f, recover = 1.3f, w = 4, cd = 14, phase = 2, run = (e, def) => { Anim(e, "slam", 1.8f); Snd("boss_roar", e.pos, .7f); int n = 7; var a = Begin(e, def, .9f + n * .5f); a.turn = false; Rows(e, a, Up ? U.Yaw(P.pos - e.pos) : e.yaw, .5f, n, .5f, .95f, .85f, true, (_, z) => z.spike = 2.8f); } }, // walls of roots roll over the ring, with one way through each
        new Attack { name = "wildwrath", max = 40, dur = 4, recover = 2, w = 8, cd = 24, phase = 3, run = (e, def) => // the whole hill answers: his fists on the ground, stones from the sky, roots under the hero
        {
            Anim(e, "roar", 1.6f); Snd("boss_roar", e.pos, 1, .8f); Fx.Shake(.4f, 1); var a = Begin(e, def, 6.6f); a.turn = false; Rain(e, a, 12, .38f, .95f, 2.1f, .8f, 1.3f, (i, z) => { if (i % 2 > 0) z.spike = 3; Shoot(e, "rock", z.pos.Up(17), Vector3.down * 17, 0, 0, .1f, 1.7f, 1).passed = true; });
            for (int q = 0; q < 4; q++) { int i = q; a.cues.Add((1.5f + i * 1.2f, _ => Anim(e, "slam", 1.2f))); a.cues.Add((2.1f + i * 1.2f, _ => { Fx.Shake(.4f, .3f); Fx.Burst("slam", e.pos, e.def.color, 2, default, 26); Snd("slam", e.pos); Wave(e, e.pos, level.arenaRadius * 1.4f, .7f, i % 2 > 0 ? 13 : 8.5f); })); } a.cues.Sort((x, y) => x.t.CompareTo(y.t));
        } },
    };
    Attack[] JotunnMore() => new[]
    {
        new Attack { name = "icebergs", min = 3, max = 40, dur = 1.8f, recover = 1.2f, w = 4, cd = 9, run = (e, def) => { int n = 2 + e.phase; var a = Begin(e, def, .8f + n * .85f, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 5); }); a.turn = false; for (int q = 0; q < n; q++) { int i = q; a.cues.Add((i * .85f, _ => Anim(e, i % 2 > 0 ? "attack2" : "attack1", 1.3f))); a.cues.Add((i * .85f + .6f, _ => { if (!Up) return; Snd("swing_heavy", e.pos); Lob(e, "rock", Lead(.5f), 1, 3.1f, 1.15f, El["ice"].color, z => { Fx.Burst("ice", z.pos.Up(.5f), null, 2.4f); Snd("ice_hit", z.pos); RingOf(e, z.pos, 4.4f, 8, .7f, 2.4f, 2, "ice", "ice"); }); })); } a.cues.Sort((x, y) => x.t.CompareTo(y.t)); } }, // blocks of a glacier that burst where they land
        Whirl("reaper", 5.8f, .65f, 6, 3.4f, 15, 2, (e, n) => { if (n % 2 == 0) for (int i = 0; i < 8; i++) Shoot(e, "iceshard", e.pos.Up(1.1f), U.Dir(e.yaw + i * U.Tau / 8) * 10, .45f, 0, .24f, 1.3f, 2.2f); }),
        new Attack { name = "glacier", max = 40, dur = 2.6f, recover = 1.4f, w = 4, cd = 15, phase = 2, run = (e, def) => { Anim(e, "slam", 1.8f); int n = 8; var a = Begin(e, def, .9f + n * .46f); a.turn = false; Rows(e, a, Up ? U.Yaw(P.pos - e.pos) : e.yaw, .5f, n, .46f, .95f, .85f, true, (_, z) => { z.spike = 2.8f; z.spikeFx = "ice"; z.status = "ice"; }); } },
        new Attack { name = "whiteout", max = 40, dur = 3, recover = 2, w = 8, cd = 22, phase = 3, run = (e, def) => { Anim(e, "roar", 2); Snd("boss_roar", e.pos, 1, .8f); Strikes(e, def, 2, (i, _, _) => { Anim(e, i > 0 ? "slam" : "cast", 3.4f); Shelter(e, 3 - i, 1.9f, 1.15f, "ice", El["ice"].color); return 2.1f; }); } }, // the cold takes everything but a few lights
    };
    Attack[] WarlordMore() => new[]
    {
        Passes("hellcharge", 2, 1.7f, 1.1f, 27, 10, (e, p) => Spot(e, p, 1.3f, .6f, .4f, null, 2, z => { z.heavy = false; z.status = "fire"; z.sound = null; z.spike = 1.8f; z.spikeFx = "ember"; })), Eruptions("eruption", "ember", "fire", 13, 2),
        Whirl("cyclone", 5.6f, .65f, 7.5f, 3.2f, 15, 2, (e, n) => { if (n % 3 == 0) Spill(e, e.pos - U.Dir(U.Yaw(P.pos - e.pos)) * 2, 1.6f); }),
        new Attack { name = "inferno", max = 40, dur = 5, recover = 2, w = 8, cd = 24, phase = 3, run = (e, def) => // fire near him, then everywhere but near him, while the sky burns
        {
            Anim(e, "roar", 1.8f); Snd("boss_roar", e.pos, 1, .85f); int n = 0; var a = Strikes(e, def, 5, (i, _, at) => { if (i == 0) return .5f; Anim(e, n % 2 > 0 ? "cast" : "slam", 2.4f); NearFar(e, at, n++ % 2 == 0, 1.2f, .95f, "ember", z => z.status = "fire"); return 1.35f; }); Rain(e, a, 9, .6f, 1, 1.9f, .7f, 1.2f, (_, z) => Shoot(e, "fireball", z.pos.Up(17), Vector3.down * 17, 0, 0, .1f, 1.8f, 1).passed = true);
        } },
    };
}
