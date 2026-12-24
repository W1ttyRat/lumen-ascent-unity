// The ten mini-bosses that guard the depths below each world: what they are, how they fight and how they enter. Each has two stages, and the second adds to its attacks.
using System; using System.Collections.Generic; using UnityEngine;
public partial class Foes
{
    /** The guardian of each world, from the first to the last. */
    public static readonly string[] Minis = { "barrowstag", "keepbearer", "crucible", "entombed", "orrery", "hundredfold", "thunderdrum", "unfinished", "inkmaw", "stormroc" };
    static void MiniKinds()
    {
        void K(string type, string name, string flesh, string growl, string fx, float walk, float run, float haste, float poise, int color, int tele, string adds = "goblin") { var k = Kinds[type] = Boss(name, flesh, growl, fx, walk, run, .9f, haste, poise, .5f, 0, color, tele); k.thresholds = new[] { .5f }; k.mini = true; k.adds = adds; }
        K("barrowstag", "The Barrow Stag", "flesh", "growl_hound", "stone", 3, 7.5f, .95f, 150, 0x8affc0, 0xff7a1e); Kinds["barrowstag"].beast = true;
        K("keepbearer", "Keepbearer", "stone", "growl_brute", "ice", 2.6f, 5.2f, .95f, 190, 0x8adcff, 0xff3348, "wolf");
        K("crucible", "The Crucible", "metal", "growl_brute", "fire", 2.8f, 5.6f, .93f, 210, 0xff8a30, 0xff3a10, "imp");
        K("entombed", "The Entombed", "stone", "growl_wraith", "dust", 3.2f, 6.4f, .9f, 210, 0x3affa0, 0xff5a1a, "scarab");
        K("orrery", "The Orrery", "metal", "growl_wraith", "magic", 4, 7.5f, .88f, 220, 0xb47aff, 0xff4ad0, "voidling");
        K("hundredfold", "Hundredfold", "stone", "growl_hound", "dust", 3.8f, 8.2f, .87f, 230, 0xff9a3a, 0xff2a3c, "spiderling");
        K("thunderdrum", "The Thunderdrum", "flesh", "growl_brute", "magic", 3.6f, 6.8f, .86f, 240, 0x7ac8ff, 0x2a9aff, "foxwisp");
        K("unfinished", "The Unfinished", "stone", "growl_knight", "stone", 3.2f, 6.2f, .85f, 260, 0xffd070, 0xff8a2a, "sentinel");
        K("inkmaw", "The Inkmaw", "flesh", "growl_wraith", "magic", 3, 6, .84f, 250, 0x9a6aff, 0xb08aff, "tome");
        K("stormroc", "The Storm Roc", "flesh", "growl_hound", "magic", 4.6f, 9, .82f, 260, 0x8ad8ff, 0x20e8ff); Kinds["stormroc"].girth = 2;
    }
    Attack[] Mini(string type) => type switch { "barrowstag" => Barrowstag(), "keepbearer" => Keepbearer(), "crucible" => Crucible(), "entombed" => Entombed(), "orrery" => Orrery(), "hundredfold" => Hundredfold(), "thunderdrum" => Thunderdrum(), "unfinished" => Unfinished(), "inkmaw" => Inkmaw(), "stormroc" => Stormroc(), _ => null };

    // ---------------------------------------------------------------- what several of them share
    /** Cuts left and right in an uneven rhythm, one more in the second stage, and a heavy blow in front at the end. */
    Attack Combo(string name, int n, float reach, float deg, float mult, float end, Action<Foe, Vector3> after = null) => new() { name = name, max = reach, dur = 1.3f, recover = 1.2f, w = 4, run = (e, def) =>
    {
        int c = n + e.phase - 1; Strikes(e, def, c, (i, d, at) => { TurnNow(e); bool last = i == c - 1; Anim(e, last ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); if (last) Spot(e, Ahead(e, reach * .6f), end, d, mult * 1.4f, at, 8, z => { z.big = true; z.shake = .3f; z.strike = q => after?.Invoke(e, q.pos); }); else Cut(e, reach, deg, d, mult, at, 4); return d; }, (_, dt) => Advance(e, dt, 4.2f));
    } };
    /** A rush behind a line on the ground. A wall stuns it for a while. */
    Attack Rush(string name, float speed, float mult, float cd) => new() { name = name, action = "charge", min = 3.5f, max = 22, dur = 1.8f, speed = speed, mult = mult, knock = 11, heavy = true, w = 3, cd = cd, run = (e, def) => { Anim(e, "charge", 1.8f + 16 / speed); def.recover = 1.3f; def.length = level.arenaRadius * 1.6f; StartCharge(e, def, e.radius * .85f + .35f); }, crash = (e, at) => { Fx.Shake(.45f, .4f); Fx.Burst("stone", e.pos, null, 2, default, 26); Snd("stone_crumble", e.pos); at.def.recover = 2.4f; Anim(e, "stagger", 2.2f); at.dur = at.t + .1f; } };
    /** Jumps onto a marked circle. */
    Attack Hop(string name, float r, float mult, float cd, Action<Foe, Vector3> after = null) => new() { name = name, min = 3.5f, max = 22, dur = 1.9f, recover = 1.4f, w = 3, cd = cd, run = (e, def) =>
    {
        const float T = .8f; Anim(e, "slam", 2.3f); Begin(e, def, 2.2f, (at, dt) => { if (!at.air) Halt(e, dt); }, (.35f, at =>
        {
            var to = Landing(e, Lead(.35f)); e.yaw = U.Yaw(to - e.pos); at.turn = false; at.air = true; e.mv = (to - e.pos).Y(0) / T; e.body.vel.y = Phys.Gravity * T * .5f + (to.y - e.pos.y) / T; e.body.onGround = false; Spot(e, to, r, T, mult, at, 9, z => { z.big = true; z.shake = .45f; z.strike = _ => { at.air = false; e.mv = Vector3.zero; after?.Invoke(e, to); }; });
        })); } };
    /** Shots that hunt the hero, one after another. */
    Attack Hunters(string name, int n, float gap, string kind, Color c, float speed, float mult, float cd, string status = null, float home = 2) => new() { name = name, min = 2.5f, max = 40, dur = 1.5f, recover = 1, w = 3, cd = cd, run = (e, def) =>
    {
        int k = n + (e.phase - 1) * 2; var a = Begin(e, def, k * gap + .8f, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 4); }); a.turn = false; Anim(e, "cast", 1.2f); for (int q = 0; q < k; q++) { int i = q; a.cues.Add((.6f + i * gap, _ => { if (!Up) return; if (i > 0 && i % 3 == 0) Anim(e, "cast", 1); var from = Muzzle(e); var p = Shoot(e, kind, from, Quaternion.Euler(0, (i % 2 > 0 ? 1 : -1) * (25 + 12 * (i % 3)), 0) * Aim(from, speed, 0, 0), mult, 0, .3f, 1.5f, 4.5f, c); p.home = home; p.prey = P; p.knock = 3; p.status = status; Snd("fire_cast", e.pos, .8f); })); }
    } };
    /** Breath or a stream that burns in front for some seconds and turns slowly after the hero. */
    Attack Stream(string name, string fx, float reach, float deg, float mult, float sec, float cd, Color? c = null) => new() { name = name, min = 1, max = reach, dur = sec + 1, recover = 1.4f, w = 3, cd = cd, run = (e, def) =>
    {
        TurnNow(e); Anim(e, "cast", 1.3f); float hit = 0; var a = Begin(e, def, sec + 1.3f, (at, dt) =>
        {
            Halt(e, dt); if (at.t < 1 || at.t > sec + 1) return; float turn = .8f * dt; if (Up) { ToHero(e, out var n); e.yaw = U.Wrap(e.yaw + Mathf.Clamp(U.Wrap(U.Yaw(n) - e.yaw), -turn, turn)); }
            if ((at.w -= dt) <= 0) { at.w = .05f; var m = Muzzle(e); foreach (float o in new[] { -.28f, 0, .28f }) Fx.Burst(fx, m, c, 1.1f, (U.Dir(e.yaw + o * deg / 48) * (reach * .8f)).Y(e.pos.y + .6f - m.y), 7); }
            if ((hit -= dt) > 0) return; hit = .45f; Judge(new Zone { e = e, pos = e.pos, shape = "arc", radius = reach, angle = deg * Deg, mult = mult, heavy = false, knock = 1.5f, remote = true });
        }, (1, _ => { Anim(e, "roar", sec); Snd("fire_cast", e.pos); })); a.turn = false; a.tele = Fx.Cone(e.pos, e.yaw, reach, deg * Deg, 1, e.def.tele); } };
    /** Things that fall or grow where the hero is and will be. */
    Attack Hail(string name, int n, float gap, float delay, float r, float mult, float cd, Action<int, Zone> set, int phase = 1, string anim = "roar") => new() { name = name, max = 40, dur = 1.6f, recover = 1.1f, w = 3, cd = cd, phase = phase, run = (e, def) => { int k = n + (e.phase - 1) * 3; Anim(e, anim, 1.6f); Rain(e, Begin(e, def, 1 + k * gap + delay * .6f), k, gap, delay, r, mult, .6f, set); } };
    static readonly Color Ghost = U.Hex(0x8affc0), Molten = U.Hex(0xff7a20), Star = U.Hex(0xb47aff), Amber = U.Hex(0xffa030), Volts = U.Hex(0x7ac8ff), Seam = U.Hex(0xffd070), Ink = U.Hex(0x7a4aff);

    // ---------------------------------------------------------------- one by one
    Attack[] Barrowstag() => new[]
    {
        Combo("antlers", 2, 5.4f, 125, .7f, 2.6f), Rush("gallop", 14, 1.15f, 7), Hunters("wisps", 3, .35f, "fireball", Ghost, 9, .6f, 7),
        new Attack { name = "stomp", max = 16, dur = 1.6f, recover = 1.2f, w = 3, cd = 8, run = (e, def) => Strikes(e, def, 1 + e.phase, (_, d, at) => { TurnNow(e); Anim(e, "slam", d * 2); Spot(e, Ahead(e, 2), 2.4f, d, 1, at, 8, z => { z.big = true; z.shake = .3f; z.strike = q => Wave(e, q.pos, 18, .7f, 10); }); return d; }) }, // jump over the ring
        Hail("graves", 6, .3f, .85f, 1.5f, .7f, 9, (_, z) => { z.spike = 2.4f; z.shake = .06f; }, 1, "cast"), // roots and bones where the hero runs
        new Attack { name = "herd", max = 40, dur = 2, recover = 1.4f, w = 5, cd = 15, phase = 2, run = (e, def) => // the dead herd runs through the ring in rows, with gaps between them
        {
            Anim(e, "roar", 1.8f); Snd("howl", e.pos); float y = e.yaw + Mathf.PI / 2; var a = Begin(e, def, 4.4f); a.turn = false; for (int q = 0; q < 3; q++) { int w = q; a.cues.Add((.5f + w * 1.05f, _ => { var d = U.Dir(y + w * .7f); var side = new Vector3(d.z, 0, -d.x); float R = level.arenaRadius; for (int k = -2; k <= 2; k++) { var from = level.arena - d * R + side * (k * 5.4f + (w % 2) * 2.7f); Lay(new Zone { e = e, pos = from.Y(e.pos.y), shape = "line", radius = 1.15f, length = R * 2, yaw = U.Yaw(d), delay = 1, mult = .85f, remote = true, knock = 6, fx = "magic", tint = Ghost, step = 2.6f, sound = k == 0 ? "slam" : null, shake = k == 0 ? .25f : 0 }); } })); }
        } },
    };
    Attack[] Keepbearer() => new[]
    {
        Combo("claws", 2, 5.8f, 130, .72f, 2.8f), Rush("scuttle", 11, 1.15f, 8), Hop("collapse", 3.8f, 1.25f, 8, (e, p) => { RingOf(e, p, 5.8f, 10, .7f, 2.4f, 0, "ice"); if (e.phase > 1) Wave(e, p, 18, .7f); }),
        new Attack { name = "arrowslits", min = 2, max = 40, dur = 3, recover = 1.2f, w = 3, cd = 9, run = (e, def) => // every window of the tower shoots, round after round
        {
            Anim(e, "cast", 1.4f); var a = Begin(e, def, 3.2f, (at, dt) => { Halt(e, dt); if (at.t < .8f || at.t > 3 || (at.w -= dt) > 0) return; at.w = .42f; int k = at.n++, n = 9 + e.phase * 3; for (int i = 0; i < n; i++) { var d = U.Dir(e.yaw + k * .19f + i * U.Tau / n); Shoot(e, "iceshard", (e.pos + d * (e.radius + .4f)).Up(1.2f), d * 10, .5f, 0, .22f, 1.2f, 2.6f).knock = 3; } Snd("arrow_shoot", e.pos); }); a.turn = false; a.tele = Fx.Circle(e.pos, 3, .8f, e.def.tele); } },
        new Attack { name = "bombard", min = 3, max = 40, dur = 1.6f, recover = 1, w = 3, cd = 7, run = (e, def) => { int n = 2 + e.phase; Anim(e, "roar", 1.6f); var a = Begin(e, def, 1 + n * .4f); for (int q = 0; q < n; q++) { int i = q; a.cues.Add((.6f + i * .4f, _ => { if (Up) { Lob(e, "rock", i % 2 == 0 ? Lead(.5f) : P.pos + U.Dir(Rnd(0, U.Tau)) * 3, 1.1f, 2.4f, .95f); Snd("swing_heavy", e.pos); } })); } } }, // stones from the battlements
        Hail("avalanche", 7, .26f, .95f, 1.8f, .8f, 12, (_, z) => { z.fx = "ice"; z.spike = 2.6f; z.spikeFx = "ice"; z.sound = "ice_hit"; }, 2),
    };
    Attack[] Crucible() => new[]
    {
        Combo("hammer", 2, 5.6f, 120, .75f, 2.9f, (e, p) => { if (e.phase > 1) Spill(e, p, 1.9f); }), Rush("bellow", 11.5f, 1.2f, 9), Stream("furnace", "fire", 9, 50, .32f, 2.4f, 10),
        new Attack { name = "anvil", max = 7, dur = 2, recover = 1.5f, w = 3, cd = 6, run = (e, def) => { TurnNow(e); Anim(e, "slam", 2); var a = Begin(e, def, 2.1f); a.turn = false; Spot(e, Ahead(e, 3.4f), 3.6f, 1, 1.3f, a, 9, z => { z.big = true; z.shake = .5f; z.strike = q => { Wave(e, q.pos, 18, .75f, 10); Fan(e, "fireball", 7, 2.4f, 12, .5f, 1.1f); }; }); } },
        new Attack { name = "pour", max = 40, dur = 1.6f, recover = .9f, w = 4, cd = 10, run = (e, def) => { Anim(e, "cast", 1.6f); Begin(e, def, 1.6f, null, (.8f, _ => { for (int i = 0; i < 4 + e.phase * 2 && Up; i++) LobFire(e, InArena(e, P.pos + U.Dir(Rnd(0, U.Tau)) * (i > 0 ? Rnd(2.5f, 8) : 0)), .9f + i * .08f); Snd("lava_burn", e.pos); })); } }, // molten metal that stays
        new Attack { name = "casting", max = 40, dur = 3, recover = 1.4f, w = 5, cd = 14, phase = 2, run = (e, def) => { Anim(e, "slam", 1.6f); int dir = U.Chance(.5f) ? 1 : -1; float y0 = e.yaw; var a = Begin(e, def, 4.6f); a.turn = false; for (int q = 0; q < 6; q++) { int i = q; a.cues.Add((.2f + i * .6f, _ => { if (i % 2 > 0) Anim(e, "cast", 1.2f); for (int k = 0; k < 5; k++) Lay(new Zone { e = e, pos = e.pos, shape = "line", radius = .85f, length = level.arenaRadius * 1.8f, yaw = y0 + k * U.Tau / 5 + dir * i * .24f, delay = .85f, mult = .75f, remote = true, knock = 4, step = 3, sound = k > 0 ? null : "explosion", shake = k > 0 ? 0 : .12f }); })); } } }, // glowing channels that turn around it
    };
    Attack[] Entombed() => new[]
    {
        Combo("lid", 2, 5.4f, 140, .72f, 2.7f), Rush("procession", 12, 1.15f, 9), Hunters("curse", 4, .3f, "fireball", U.Hex(0x3affa0), 10, .55f, 8, "poison"), Hop("tombfall", 3.6f, 1.25f, 9, (e, p) => { if (e.phase > 1) RingOf(e, p, 5.6f, 9, .75f, 2.6f, 0, "sting"); }),
        new Attack { name = "grasp", min = 2, max = 40, dur = 1.6f, recover = 1.3f, w = 4, cd = 6, run = (e, def) => Strikes(e, def, 1 + e.phase, (_, d, at) => { TurnNow(e); d = Mathf.Max(d, .7f); Anim(e, "attack1", d * 2); Row(e, 13, 1.1f, d, .8f, at, 0, z => { z.heavy = false; z.root = 1.2f; z.fx = "dust"; z.tint = U.Hex(0xd8c090); z.sound = "swing_heavy"; }); return d; }) }, // the thing inside reaches out and holds on
        new Attack { name = "plague", max = 40, dur = 1.8f, recover = 1, w = 4, cd = 13, phase = 2, run = (e, def) => { Anim(e, "cast", 1.8f); Begin(e, def, 1.9f, null, (.9f, _ => { Snd("boss_roar", e.pos, .6f, 1.4f); for (int i = 0; i < 5 && Up; i++) Lob(e, "fireball", P.pos + U.Dir(i * 1.3f) * (i > 0 ? Rnd(3, 7) : 0), 1 + i * .1f, 2.2f, .55f, Poison, z => Pool(e, z.pos, 5)); })); } },
        Call("swarm", 3, 26),
    };
    Attack[] Orrery() => new[]
    {
        Combo("hands", 3, 5.6f, 130, .68f, 2.7f), Hunters("moons", 4, .28f, "fireball", Star, 11, .55f, 8), Rush("comet", 14, 1.15f, 9),
        new Attack { name = "clockwork", max = 40, dur = 3, recover = 1.4f, w = 4, cd = 11, run = (e, def) => // two hands go round the dial, one fast, one slow
        {
            Anim(e, "attack2", 1.6f); float y0 = Up ? U.Yaw(P.pos - e.pos) + 1 : e.yaw; int dir = U.Chance(.5f) ? 1 : -1; var a = Begin(e, def, 4.6f); a.turn = false; for (int q = 0; q < 11; q++) { int i = q; a.cues.Add((.2f + i * .32f, _ => { void Hand(float y, float len) => Lay(new Zone { e = e, pos = e.pos, shape = "line", radius = .9f, length = len, yaw = y, delay = .75f, mult = .7f, remote = true, knock = 4, fx = "magic", tint = Star, step = 3, sound = "swing" }); Hand(y0 + dir * i * .5f, level.arenaRadius * 1.8f); if (e.phase > 1) Hand(y0 + Mathf.PI - dir * i * .26f, 9); if (i % 4 == 0) Anim(e, i % 8 == 0 ? "attack1" : "attack2", 1.3f); })); }
        } },
        Hail("starfall", 7, .24f, .9f, 1.7f, .75f, 10, (_, z) => { z.fx = "magic"; z.tint = Star; z.spike = 2; z.spikeFx = "star"; }, 1, "cast"),
        new Attack { name = "eclipse", max = 40, dur = 2.4f, recover = 1.6f, w = 5, cd = 16, phase = 2, run = (e, def) => // everything burns except three circles of light
        {
            float R = level.arenaRadius; Anim(e, "cast", 4); Snd("aegis", e.pos, 1, .7f); var c = level.arena.Y(e.pos.y); float b = Up ? U.Yaw(P.pos - c) : 0; var safe = new List<Vector3>(); for (int k = 0; k < 3; k++) { var q = c + U.Dir(b + .6f + k * U.Tau / 3) * (R * Rnd(.35f, .6f)); q.y = Gy(q.x, q.z, e.pos.y + 1); safe.Add(q); Fx.Circle(q.Up(.03f), 2.5f, 2, U.Hex(0xfff0a8)); Fx.Burst("heal", q, null, 1.4f, default, 24); }
            var a = Begin(e, def, 2.7f); a.turn = false; Spot(e, c, R + 3, 2, 1.1f, null, 6, z => { z.big = z.silent = true; z.shake = .6f; z.sound = "explosion"; z.safe = safe; z.strike = _ => { for (int k = 0; k < 14; k++) { var p = c + U.Dir(k * 2.4f) * (R * Mathf.Sqrt((k + .5f) / 14)); if (!safe.Exists(q => U.Flat(q, p) < 3.4f)) { Fx.Burst("explosion", p, e.def.color, 1.5f, default, 14); Spike(p, 3, "star"); } } }; }); } },
    };
    Attack[] Hundredfold() => new[]
    {
        Combo("mandibles", 2, 5.4f, 115, .74f, 2.6f), Rush("stampede", 15, 1.15f, 7), Array.Find(Scorpion(), a => a.name == "burrow"), Array.Find(Scorpion(), a => a.name == "venomarc"),
        new Attack { name = "legs", max = 40, dur = 2, recover = 1.3f, w = 4, cd = 8, run = (e, def) => Strikes(e, def, 1 + e.phase, (i, d, _) => { TurnNow(e); d = Mathf.Max(d, .7f); Anim(e, "slam", d * 2); for (int k = -2; k <= 2; k++) Lay(new Zone { e = e, pos = e.pos, shape = "line", radius = .75f, length = 14, yaw = e.yaw + (k + (i % 2) * .5f) * .36f, delay = d, mult = .75f, remote = true, knock = 5, spike = 1.9f, spikeFx = "sting", step = 2.6f, shake = k == 0 ? .25f : 0, sound = k == 0 ? "slam" : null }); return d; }) }, // a fan of legs through the ground, the next one goes between
        new Attack { name = "coil", max = 40, dur = 2.6f, recover = 1.5f, w = 5, cd = 14, phase = 2, run = (e, def) => { Anim(e, "roar", 1.8f); var a = Begin(e, def, 3.6f); a.turn = false; a.cues.Add((.4f, _ => { if (!Up) return; var c = InArena(e, P.pos.Y(e.pos.y), 3); for (int k = 0; k < 3; k++) RingOf(e, c, 6.6f - k * 2.2f, 14 - k * 4, .9f + k * .7f, 2.4f, 3 - k, "web"); Snd("stone_crumble", c); })); } }, // rings that close around the hero, each with a gap
        Call("brood", 3, 26),
    };
    Attack[] Thunderdrum() => new[]
    {
        Combo("clubs", 3, 5.8f, 130, .7f, 3), Hop("leapfrog", 3.8f, 1.25f, 8, (e, p) => Wave(e, p, 16, .65f, 10)), Rush("bullrush", 13, 1.15f, 9),
        new Attack { name = "drumbeat", max = 40, dur = 2.6f, recover = 1.4f, w = 4, cd = 10, run = (e, def) => // rings in the rhythm of the drums: short, short, long
        {
            int n = 2 + e.phase; var a = Begin(e, def, 1e9f); a.turn = false; float at = .7f; for (int q = 0; q < n; q++) { int i = q; float gap = i % 3 == 1 ? 1.15f : .7f; a.cues.Add((at - .6f, _ => Anim(e, i % 2 > 0 ? "attack2" : "slam", 1.2f))); a.cues.Add((at, _ => { Fx.Burst("shout", e.pos.Up(e.height * .6f), Volts, 1.2f); Snd("slam", e.pos, 1, .8f + .1f * i); Fx.Shake(.25f, .3f); Wave(e, e.pos, level.arenaRadius * 1.5f, .65f, 9); })); at += gap; } a.cues.Sort((x, y) => x.t.CompareTo(y.t)); a.dur = at + .4f; } },
        Hail("lightning", 6, .3f, .8f, 1.7f, .75f, 8, (_, z) => { Element(z, "shock", .1f); }, 1, "cast"),
        new Attack { name = "thunderclap", max = 6, dur = 1.9f, recover = 1.5f, w = 4, cd = 8, run = (e, def) => { Anim(e, "roar", 2.2f); var a = Begin(e, def, 2.2f); a.turn = false; Spot(e, e.pos, 5.6f, 1.1f, 1.25f, a, 12, z => { z.big = true; z.shake = .5f; z.sound = "explosion"; z.strike = _ => { for (int i = 0; i < 6; i++) Bolt(e.pos.Up(e.height), e.pos + U.Dir(i * U.Tau / 6) * 5); if (e.phase > 1) RingOf(e, e.pos, 8, 12, .7f, 0, 0, null, "shock", Volts); }; }); } },
        new Attack { name = "storm", max = 40, dur = 3, recover = 1.4f, w = 5, cd = 15, phase = 2, run = (e, def) => { Anim(e, "roar", 2.4f); Snd("nova", e.pos, 1, .7f); var a = Begin(e, def, 3.8f); a.turn = false; var c = e.pos; for (int q = 0; q < 5; q++) { int i = q; a.cues.Add((.6f + i * .5f, _ => { int n = 5 + i * 3; for (int k = 0; k < n; k++) { var p = c + U.Dir(k * U.Tau / n + i * .4f) * (2.6f + i * 3); if (U.Flat(p, level.arena) < level.arenaRadius) Spot(e, p, 1.3f, .8f, .7f, null, 3, z => Element(z, "shock", .04f, k > 0)); } })); } } }, // bolts walk outward from him
    };
    Attack[] Unfinished() => new[]
    {
        Combo("sixarms", 4, 6, 120, .62f, 3, (e, p) => { if (e.phase > 1) RingOf(e, p, 4.6f, 8, .7f, 2.2f, 0, "marble"); }), Rush("shieldwall", 11.5f, 1.2f, 8), Hop("pedestal", 3.9f, 1.3f, 9, (e, p) => Wave(e, p, 17, .7f)),
        new Attack { name = "chisel", max = 40, dur = 1.8f, recover = 1.2f, w = 4, cd = 6, run = (e, def) => Strikes(e, def, 1 + e.phase, (i, d, at) => { TurnNow(e); d = Mathf.Max(d, .65f); Anim(e, "slam", d * 2); int n = i % 2 > 0 ? 2 : 3; for (int k = 0; k < n; k++) Lay(new Zone { e = e, pos = e.pos, shape = "line", radius = 1, length = 17, yaw = e.yaw + (k - (n - 1) / 2f) * .5f, delay = d, mult = .85f, atk = at, knock = 6, spike = 2, spikeFx = "marble", shake = k == 0 ? .3f : 0, sound = k == 0 ? "slam" : null }); return d; }) }, // cracks run through the floor
        new Attack { name = "javelins", min = 3, max = 40, dur = 1.6f, recover = 1, w = 3, cd = 7, run = (e, def) => { int n = 2 + e.phase; var a = Begin(e, def, .6f + n * .62f, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 5); }); a.turn = false; for (int q = 0; q < n; q++) { int i = q; a.cues.Add((i * .62f, _ => Anim(e, i % 2 > 0 ? "attack2" : "attack1", 1.1f))); a.cues.Add((i * .62f + .55f, _ => Fan(e, "arrow", 2 + i % 2, .22f, 26, .75f, 2.2f, .28f, Seam))); } a.cues.Sort((x, y) => x.t.CompareTo(y.t)); } },
        new Attack { name = "gallery", max = 40, dur = 2.2f, recover = 1.2f, w = 4, cd = 12, run = (e, def) => { Anim(e, "cast", 1.9f); Begin(e, def, 2.4f, null, (.4f, _ => { if (!Up) return; var c = InArena(e, P.pos.Y(e.pos.y), 2); RingOf(e, c, 3.9f, 12, .7f, 3.2f, 2, "marble"); Spot(e, c, 3.2f, 1.9f, 1.1f, null, 7, z => { z.big = true; z.shake = .35f; z.spike = 3.2f; z.spikeFx = "marble"; }); Snd("stone_crumble", c); })); } }, // pillars around the hero, one way out
        new Attack { name = "headlong", min = 3, max = 40, dur = 2, recover = 1.2f, w = 5, cd = 12, phase = 2, run = (e, def) => { TurnNow(e); Anim(e, "cast", 1.6f); var a = Begin(e, def, 3.8f); a.turn = false; for (int q = 0; q < 3; q++) { int i = q; a.cues.Add((.7f + i * .95f, _ => { if (Up) Lob(e, "rock", Lead(.4f), .95f, 2.9f, 1, Seam, z => { Wave(e, z.pos, 9, .5f, 8); Fx.Burst("nova", z.pos, Seam, 1); }); if (i < 2) Anim(e, "attack1", 1.2f); })); } } }, // he throws his own head, and it bounces
    };
    Attack[] Inkmaw() => new[]
    {
        Combo("lashes", 3, 6, 135, .68f, 2.8f), Hunters("quills", 5, .2f, "iceshard", Ink, 17, .5f, 7, null, .8f), Stream("spray", "magic", 10, 55, .3f, 2.4f, 11, Ink),
        new Attack { name = "tentacles", max = 40, dur = 1.6f, recover = 1.1f, w = 4, cd = 6, run = (e, def) => Strikes(e, def, 3 + e.phase, (i, d, _) => { if (!Up) return d; TurnNow(e); Anim(e, i % 2 > 0 ? "attack2" : "slam", d * 2); Spot(e, Guess(e, d, i % 2 > 0 ? .7f : .2f), 1.9f, d, .8f, null, 5, z => { z.fx = "magic"; z.tint = Ink; z.shake = .15f; z.spike = 3.4f; z.spikeFx = "star"; }); return d; }) }, // arms come up through the floor
        new Attack { name = "whirl", max = 6, dur = 1.6f, recover = 1.3f, w = 4, cd = 8, run = (e, def) => Strikes(e, def, e.phase, (_, d, at) => { d = Mathf.Max(d, .75f); Anim(e, "attack2", d * 2); at.spin = d; Spot(e, e.pos, 6, d, 1.05f, at, 11, z => { z.big = true; z.sound = "swing_heavy"; z.shake = .3f; z.tint = Ink; }); return d; }, (at, dt) => { Halt(e, dt); e.yaw += dt * 5; }) },
        new Attack { name = "manuscript", max = 40, dur = 2.6f, recover = 1.3f, w = 4, cd = 11, run = (e, def) => // it writes on the floor: lines from left to right
        {
            Anim(e, "cast", 1.6f); if (!Up) { Begin(e, def, .5f); return; } float y = U.Yaw(P.pos - e.pos) + Mathf.PI / 2; var d = U.Dir(y); var down = new Vector3(d.z, 0, -d.x); var c = P.pos.Y(e.pos.y); int n = 4 + e.phase; var a = Begin(e, def, 1 + n * .34f); a.turn = false; for (int q = 0; q < n; q++) { int i = q; a.cues.Add((.3f + i * .34f, _ => { Lay(new Zone { e = e, pos = c - d * 9 + down * ((i - (n - 1) / 2f) * 2.5f), shape = "line", radius = .9f, length = 18, yaw = y, delay = .9f, mult = .75f, remote = true, knock = 4, fx = "magic", tint = Ink, step = 2, sound = "swing" }); if (i % 3 == 2) Anim(e, "attack1", 1); })); } } },
        new Attack { name = "blot", max = 40, dur = 1.8f, recover = 1, w = 5, cd = 13, phase = 2, run = (e, def) => { Anim(e, "roar", 1.8f); Begin(e, def, 1.9f, null, (.9f, _ => { Snd("lava_burn", e.pos); for (int i = 0; i < 7 && Up; i++) Lob(e, "fireball", P.pos + U.Dir(i * 1.05f) * (i > 0 ? Rnd(3, 8) : 0), 1 + i * .08f, 2.2f, .5f, Ink, z => Pool(e, z.pos, 5)); })); } },
    };
    Attack[] Stormroc() => new[]
    {
        Combo("talons", 3, 6, 125, .68f, 3), Rush("dive", 16, 1.2f, 7), Array.Find(Scorpion(), a => a.name == "dustdevils"),
        new Attack { name = "swoop", max = 40, dur = 5, recover = 1.8f, w = 5, cd = 14, run = Flight },
        new Attack { name = "feathers", min = 2.5f, max = 40, dur = 1.6f, recover = 1, w = 3, cd = 6, run = (e, def) => { int n = 1 + e.phase; var a = Begin(e, def, .7f + n * .7f, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 5); }); a.turn = false; for (int q = 0; q < n; q++) { int i = q; a.cues.Add((i * .7f, _ => Anim(e, "cast", 1.2f))); a.cues.Add((i * .7f + .6f, _ => Fan(e, "iceshard", 7 + i % 2, 1.1f, 17, .6f, 1.6f, .28f, Volts, "shock"))); } a.cues.Sort((x, y) => x.t.CompareTo(y.t)); } },
        new Attack { name = "gale", max = 12, dur = 1.8f, recover = 1.3f, w = 3, cd = 8, run = (e, def) => Strikes(e, def, e.phase, (_, d, at) => { TurnNow(e); d = Mathf.Max(d, .85f); Anim(e, "slam", d * 2); Cut(e, 13, 75, d, .8f, at, 16, z => { z.fx = "dust"; z.shake = .3f; z.sound = "swing_heavy"; }); return d; }) }, // one beat of the wings throws everything back
        Hail("thunderheads", 8, .24f, .85f, 1.8f, .75f, 10, (_, z) => { Element(z, "shock", .1f); }, 2),
    };
}
public partial class Cinema
{
    static readonly Shot Look = S(1.4f, "hero", new(2.6f, .8f, 1.45f), new(2, .4f, 1.6f), 1.45f, 1.55f, 36, 1), Roar = S(3, "boss", new(1.9f, -.7f, .1f), new(1.5f, -.35f, .16f), .55f, .65f, 50, 1, (.25f, "roar"));
    /** The end of a mini-boss: shorter than that of a boss, for the climb goes on. */
    static readonly Shot[] Lesser = { S(1.6f, "boss", new(1, .4f, .6f), new(1.2f, .1f, .55f), .6f, .6f, 42, .35f, (0, "blow")), S(2.1f, "boss", new(1.7f, -.8f, .3f), new(1.5f, -.6f, .35f), .45f, .2f, 48, 1, (.7f, "fall"), (1.6f, "burst")), S(2, "boss", new(1.2f, .7f, .5f), new(1.6f, 1, .9f), .15f, .15f, 44, 1, (.1f, "fallen")) };
    static Shot[] First(params Shot[] a) { var l = new List<Shot>(a) { Look, Roar }; return l.ToArray(); }
    static Cinema()
    {
        Wakes["barrowstag"] = First(S(2.6f, "boss", new(1.3f, .6f, .1f), new(1.5f, .3f, .35f), .3f, .7f, 44, 1, (0, "climb"), (.2f, "crumble"), (1.1f, "crumble"), (1.8f, "flame")));
        Wakes["keepbearer"] = First(S(3, "boss", new(1.8f, .7f, .1f), new(1.5f, .4f, .4f), .5f, .6f, 50, 1, (0, "iced"), (.9f, "crack"), (1.5f, "crack"), (2, "crack"), (2.35f, "shatter")));
        Wakes["crucible"] = First(S(1.7f, "boss", new(1.2f, .5f, .05f), new(1.4f, .4f, .1f), .35f, .5f, 50, 1, (0, "stride")), S(1.4f, "boss", new(1.6f, -1.1f, .5f), new(1.3f, -.7f, .7f), .6f, .65f, 46, 1));
        Wakes["entombed"] = First(S(2.8f, "boss", new(1.5f, .3f, .1f), new(1.2f, .1f, .3f), .3f, .6f, 44, 1, (0, "climb"), (.3f, "crumble"), (1.3f, "crumble"), (2.1f, "flame")));
        Wakes["orrery"] = First(S(1.75f, "boss", new(2, .5f, .3f), new(1.7f, .2f, .2f), .6f, .6f, 54, 1, (0, "gather")), S(2.4f, "boss", new(1.6f, -.4f, .1f), new(1.4f, -.2f, .3f), .8f, .6f, 50, 1, (0, "rift"), (1.2f, "flame")));
        Wakes["hundredfold"] = First(S(2.1f, "over", new(-3.4f, 1.6f, 1.7f), new(-2.8f, 1.2f, 1.5f), .1f, .2f, 52, 1, (0, "tunnel")), S(1.9f, "boss", new(2.1f, .9f, .12f), new(1.8f, .5f, .25f), .5f, .5f, 54, 1, (0, "leapout")));
        Wakes["thunderdrum"] = First(S(1.8f, "boss", new(1.1f, .4f, .05f), new(1.3f, .3f, .12f), .4f, .5f, 50, 1, (0, "stride")), S(1.7f, "boss", new(1.5f, -.9f, .4f), new(1.2f, -.4f, .6f), .6f, .7f, 46, 1, (.4f, "swing")));
        Wakes["unfinished"] = First(S(2.8f, "boss", new(1.2f, .6f, .06f), new(1.4f, .3f, .3f), .2f, .65f, 44, 1, (0, "climb"), (.2f, "crumble"), (1, "crumble"), (1.8f, "crumble")));
        Wakes["inkmaw"] = First(S(1.75f, "boss", new(2.1f, -.4f, .4f), new(1.8f, -.2f, .2f), .5f, .5f, 54, 1, (0, "gather")), S(2.4f, "boss", new(1.7f, .5f, .1f), new(1.5f, .2f, .3f), .4f, .6f, 48, 1, (0, "climb"), (1.4f, "flame")));
        Wakes["stormroc"] = First(S(1.7f, "hero", new(4.2f, 1.1f, .5f), new(4.6f, 1.4f, .6f), 2.4f, 5.5f, 64, 1, (0, "flight")), S(1.7f, "over", new(-3, 1.6f, .7f), new(-2.7f, 1.4f, .8f), .3f, .3f, 62, 1), S(1.6f, "boss", new(1.9f, .9f, .2f), new(1.6f, .6f, .35f), .5f, .6f, 56, 1));
        foreach (var m in Foes.Minis) Falls[m] = Lesser;
    }
}
