// The attacks of the bosses of worlds 4 to 6: Sahkra the Dune Empress, Nyxar the Hollow Star and Ysmera the Broodmother. They strike in a rhythm that never stays the same, see Strikes and Beat in Foes.cs.
using System; using System.Collections.Generic; using UnityEngine;
public partial class Foes
{
    // strikes measured from the boss: a cut in front, a row straight ahead, a spot anywhere
    void Cut(Foe e, float reach, float deg, float d, float mult, Move at, float knock = 7, Action<Zone> set = null) { var z = new Zone { e = e, pos = e.pos, shape = "cone", radius = reach, angle = deg * Deg, yaw = e.yaw, delay = d, mult = mult, atk = at, knock = knock, sound = "swing" }; set?.Invoke(z); Lay(z); }
    void Row(Foe e, float len, float half, float d, float mult, Move at, float knock = 7, Action<Zone> set = null) { var z = new Zone { e = e, pos = e.pos, shape = "line", radius = half, length = len, yaw = e.yaw, delay = d, mult = mult, atk = at, knock = knock }; set?.Invoke(z); Lay(z); }
    Zone Spot(Foe e, Vector3 p, float r, float d, float mult, Move at, float knock = 7, Action<Zone> set = null) { var z = new Zone { e = e, pos = p, radius = r, delay = d, mult = mult, atk = at, remote = at == null, knock = knock }; set?.Invoke(z); Lay(z); return z; }
    /** Throws something in an arc that lands on a marked circle after T seconds. */
    void Toss(Foe e, string kind, Vector3 to, float T, float r, float mult, Color c, float size, Action<Zone> set = null)
    {
        var from = Muzzle(e); float y = Gy(to.x, to.z, e.pos.y + 1.5f); const float g = 16; Shoot(e, kind, from, new Vector3((to.x - from.x) / T, (y - from.y + .5f * g * T * T) / T, (to.z - from.z) / T), 0, g, .35f, size, T + .05f, c).passed = true;
        Spot(e, to, r, T, mult, null, 2, z => { z.heavy = false; z.fx = "magic"; z.color = c; z.tint = c; set?.Invoke(z); });
    }
    /** Where the hero will be in d seconds if they keep running; k is how sure the boss is of it. */
    Vector3 Guess(Foe e, float d, float k = .5f) => InArena(e, (P.pos + P.vel.Y(0) * (d * k)).Y(e.pos.y), .6f);
    /** Vanishes and appears r metres from the hero. */
    void Rift(Foe e, float r)
    {
        var to = InArena(e, (P.pos + U.Dir(U.Yaw(e.pos - P.pos) + Rnd(-1.2f, 1.2f)) * r).Y(e.pos.y), e.radius + .4f); to.y = Gy(to.x, to.z, e.pos.y + 1.5f); if (Mathf.Abs(to.y - e.pos.y) > 1.5f) return;
        Fx.Burst("magic", e.pos.Up(1.8f), e.def.color, 2, default, 40); Teleport(e, to); Fx.Burst("magic", to.Up(1.8f), e.def.color, 2, default, 40); Snd("enemy_spawn", to, .8f, 1.3f);
    }
    /** Does something to every hero in turn. */
    void Each(Foe e, Action fn) { foreach (var h in Game.heroes) { P = h; if (Up) fn(); } Pick(e); }
    static float Clamp01(float x) => Mathf.Clamp01(x);

    // ---------------------------------------------------------------- world 4: Sahkra
    Attack[] Scorpion() => new[]
    {
        new Attack { name = "pincers", max = 6.5f, dur = 1.4f, recover = 1.3f, w = 4, run = (e, def) => { int n = 2 + e.phase; Strikes(e, def, n, (i, d, at) => // claws left and right, then the tail comes over the top
        {
            TurnNow(e); bool last = i == n - 1; Anim(e, last ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); if (last) Spot(e, Ahead(e, 4.2f), 2.6f, d, 1.2f, at, 7, z => { z.big = true; z.shake = .3f; z.spike = 1.6f; z.spikeFx = "sting"; }); else Cut(e, 6, 125, d, .75f, at, 3); return d;
        }, (_, dt) => Advance(e, dt, 4)); } },
        new Attack { name = "tailstab", min = 2, max = 40, dur = 1.4f, recover = 1.1f, w = 3, cd = 5, run = (e, def) => Strikes(e, def, 2 + e.phase, (_, d, _) => { if (!Up) return d; TurnNow(e); Anim(e, "slam", d * 2); Spot(e, Guess(e, d, .35f), 1.7f, d, .85f, null, 4, z => { z.heavy = false; z.shake = .15f; z.spike = 3.4f; z.spikeFx = "sting"; }); return d; }) }, // the stinger dives into the sand and comes up under the hero
        new Attack { name = "burrow", max = 40, dur = 1.4f, recover = 1.5f, w = 4, cd = 11, run = (e, def) => // hunts below the sand and breaks out from under the hero
        {
            Anim(e, "charge", 1.2f); Snd("stone_crumble", e.pos); int n = e.phase > 1 ? 2 : 1, done = 0; float deep = e.height * 1.15f, t = 0, puff = 0, hunt = 1; string s = "dig"; var m = Take("mound", e.pos); m.Hide();
            Begin(e, def, 1e9f, (at, dt) =>
            {
                t += dt; puff -= dt; if (s == "dig")
                {
                    Halt(e, dt); e.sink = deep * Mathf.Pow(Clamp01((t - .3f) / .5f), 2); if (puff < 0) { puff = .12f; Fx.Burst("dust", e.pos, null, 2, default, 14); } if (t > .8f) { s = "hunt"; t = 0; hunt = Beat(e) + .8f; at.air = true; }
                }
                else if (s == "hunt")
                {
                    m.on = true; m.pos = e.pos; m.yaw = e.yaw; m.scale = new Vector3(1.5f, 1.2f + .2f * Mathf.Sin(t * 17), 1.8f); float l = ToHero(e, out var h); if (Up && l > .8f) { e.yaw = U.Yaw(h); e.mv = h * Mathf.Min(8.5f, l * 4); } else Halt(e, dt); if (puff < 0) { puff = .07f; Fx.Burst("dust", e.pos, null, 1.2f, default, 6); }
                    if (t > hunt) { s = "wait"; t = 0; e.mv = Vector3.zero; Spot(e, e.pos, 3.3f, Beat(e), 1.3f, at, 10, z => { z.big = true; z.shake = .5f; z.strike = _ => { s = "out"; t = 0; done++; m.on = false; Anim(e, "roar", 1); if (e.phase > 1) RingOf(e, e.pos, 5.2f, 9); Snd("explosion", e.pos); Fx.Burst("stone", e.pos, null, 2.2f, default, 30); }; }); }
                }
                else if (s == "wait") { e.mv = Vector3.zero; m.scale = new Vector3(1.5f + t, 1.3f + t * 1.6f, 1.8f + t); m.yaw = e.yaw + Mathf.Sin(time * 60) * .05f; }
                else { Halt(e, dt); e.sink = deep * (1 - Clamp01(t / .22f)); if (t > .22f) { e.sink = 0; at.air = false; } if (t > .75f) { if (done >= n) at.dur = at.t; else { s = "dig"; t = .2f; Anim(e, "charge", .9f); } } }
            }).turn = false; e.cds[def.name] = time + 14;
        } },
        new Attack { name = "tailwhip", max = 5, dur = 1.2f, recover = .8f, w = 4, cd = 7, run = (e, def) => Strikes(e, def, e.phase > 1 ? 2 : 1, (_, d, at) => { Anim(e, "attack2", d * 2); at.spin = d; Spot(e, e.pos, 5.6f, d, 1, at, 10, z => { z.big = true; z.sound = "swing"; z.shake = .25f; z.strike = _ => Fx.Burst("dust", e.pos, null, 2.6f, default, 40); }); return d; }, (at, dt) => { Halt(e, dt); e.yaw += dt * 5 * (at.spin > 0 ? at.spin : 1); }) }, // hug her and the whole tail comes around
        new Attack { name = "sandspiral", max = 40, dur = 1.6f, recover = 1.4f, w = 5, cd = 13, phase = 2, run = (e, def) => // stingers climb out of the sand in turning arms
        {
            Anim(e, "slam", 1.6f); Snd("boss_roar", e.pos, .7f); int arms = e.phase + 1, dir = U.Chance(.5f) ? 1 : -1; const int rings = 7; float y0 = Rnd(0, U.Tau); var c = e.pos; var a = Begin(e, def, .35f + rings * .17f + .8f); a.turn = false;
            for (int q = 0; q < rings; q++) { int k = q; a.cues.Add((.35f + k * .17f, _ => { for (int i = 0; i < arms; i++) { var p = c + U.Dir(y0 + i * U.Tau / arms + dir * k * .42f) * (2.6f + k * 2); if (U.Flat(p, level.arena) < level.arenaRadius + 1) Spot(e, p, 1.45f, .75f, .8f, null, 5, z => { z.heavy = false; z.shake = .08f; z.spike = 2.6f + k * .15f; z.spikeFx = "sting"; }); } })); }
        } },
        new Attack { name = "dustdevils", max = 40, dur = 1.7f, recover = .7f, w = 5, cd = 15, run = (e, def) => { Anim(e, "roar", 1.7f); Snd("boss_roar", e.pos, .6f); int n = 2 + e.phase; Begin(e, def, 1.7f, null, (.8f, _ => { for (int k = 0; k < n; k++) { float a = k * U.Tau / n + e.yaw; var m = Take("twister", InArena(e, e.pos + U.Dir(a) * 4)); if (m == null) return; m.a = a; m.w = Rnd(-1, 1); m.k = 0; } })); } },
        new Attack { name = "venomarc", min = 1.5f, max = 40, dur = 1.4f, recover = 1, w = 3, cd = 7, run = (e, def) => Strikes(e, def, 1 + e.phase, (i, d, _) => // rows of venom: across the hero, then along the way out
        {
            if (!Up) return d; TurnNow(e); Anim(e, "cast", d * 1.6f); float y = e.yaw + (i % 2 > 0 ? 0 : Mathf.PI / 2); var c = P.pos.Y(e.pos.y); Snd("fire_cast", e.pos); for (int k = -2; k <= 2; k++) Toss(e, "fireball", InArena(e, c + U.Dir(y) * (k * 2.3f), .5f), d + .35f + Mathf.Abs(k) * .07f, 1.35f, .65f, U.Hex(0x9dff3a), 1.3f); return d + .4f;
        }) },
        new Attack { name = "skitter", min = 1.5f, max = 24, dur = 1.4f, recover = 1.2f, w = 3, cd = 6, run = (e, def) => Strikes(e, def, 1 + e.phase, (_, d, at) => { TurnNow(e); Anim(e, "charge", d + .5f); return Dash(e, at, d, 1.6f, .95f, 26, z => z.knock = 8, level.arenaRadius * 1.2f); }, (at, dt) => Dashing(e, at, dt)) }, // straight dashes with a pause nobody can count
    };
    /** A straight dash along a marked line; Dashing is the tick that goes with it. */
    float Dash(Foe e, Move at, float d, float half, float mult, float speed = 28, Action<Zone> set = null, float max = 0) { float L = Mathf.Min(max > 0 ? max : level.arenaRadius * 1.25f, 6 + ToHero(e, out _)); Row(e, L, half, d, mult, at, 7, z => { z.sound = "swing_heavy"; z.step = 2.6f; set?.Invoke(z); var more = z.strike; z.strike = q => { at.dash = L / speed; at.v = speed; more?.Invoke(q); }; }); return d + L / speed + .08f; }
    bool Dashing(Foe e, Move at, float dt) { if ((at.dash -= dt) > 0) { e.mv = U.Dir(e.yaw) * at.v; return true; } at.dash = 0; e.mv *= .5f; return false; }

    // ---------------------------------------------------------------- world 5: Nyxar
    /** A dark star that drags everyone near it in for T seconds and then bursts. */
    (Prop hole, Zone zone) BlackHole(Foe e, float half, float r, float T, float mult) { var c = Up ? Vector3.Lerp(level.arena, P.pos, half).Y(e.pos.y) : e.pos; c = InArena(e, c, 3); c.y = Gy(c.x, c.z, e.pos.y + 1); var m = Take("hole", c); m.k = 0; Snd("enemy_spawn", c); return (m, Spot(e, c, r, T, mult, null, 11, z => { z.big = true; z.shake = .6f; z.sound = "explosion"; })); }
    static void Swirl(Prop m, float t, float T) { m.on = t < T; m.k = Clamp01(t / .5f) * Clamp01((T - t) / .15f); m.drop = t / T; }
    Attack[] Nyxar() => new[]
    {
        new Attack { name = "starblades", max = 14, dur = 1.4f, recover = 1.3f, w = 4, run = (e, def) => Strikes(e, def, 2 + e.phase, (i, d, at) => // steps through space, then cuts and thrusts out of time
        {
            if (!Up) return d; if (ToHero(e, out _) > 5.5f) Rift(e, e.radius + 2.6f); TurnNow(e); bool thrust = i % 3 == 2; Anim(e, thrust ? "cast" : i % 2 > 0 ? "attack2" : "attack1", d * 2); if (thrust) Row(e, 11, 1.1f, d, 1, at, 7, z => { z.spike = 1.5f; z.spikeFx = "star"; }); else Cut(e, 5.8f, 140, d, .8f, at, 3); return d;
        }) },
        new Attack { name = "singularity", max = 40, dur = 1.6f, recover = 1, w = 4, cd = 14, run = (e, def) =>
        {
            Anim(e, "slam", 1.6f); const float T = 3.4f; var (m, z) = BlackHole(e, .5f, 4, T, 1.35f); int n = 2 + e.phase, shot = 0; z.atk = Strikes(e, def, n, (i, d, at) => { Anim(e, "cast", d * 2); return i == n - 1 ? Mathf.Max(d, T + .3f - at.t) : d; }, (at, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 5); Swirl(m, at.t, T); if (at.s > 0 && shot != at.s && at.gap <= .1f) { shot = at.s; Fan(e, "planet", 3, .6f, 15, .6f, 1.4f, .4f, e.def.color); } });
        } },
        new Attack { name = "starbeams", max = 40, dur = 1.4f, recover = 1.2f, w = 3, cd = 13, run = (e, def) => // turning bars of light that change direction without warning
        {
            int n = e.phase > 2 ? 3 : 2; float y0 = e.yaw + Rnd(.6f, 1.2f), y = y0, v = (U.Chance(.5f) ? -1 : 1) * (.42f + .08f * e.phase), now = 0, flip = 1.6f, hit = 0; Anim(e, "roar", 1.2f); var beams = new Prop[n]; for (int i = 0; i < n; i++) { beams[i] = Take("beam", e.pos, i); beams[i].on = false; Fx.Line(e.pos, y0 + i * U.Tau / n, level.arenaRadius * 1.5f, 1.4f, 1, e.def.tele); }
            Begin(e, def, 6.2f, (at, dt) =>
            {
                Halt(e, dt); if (at.t < 1) return; if ((flip -= dt) <= 0) { flip = Beat(e) * 1.6f; v = -v; } now = U.Damp(now, v, 5, dt); y += now * dt; hit -= dt; float k = Clamp01((at.t - 1) / .15f) * Clamp01((6.1f - at.t) / .3f);
                for (int i = 0; i < n; i++) { float a = y + i * U.Tau / n; var m = beams[i]; m.on = k > 0; m.pos = e.pos.Up(1.1f); m.yaw = a; m.k = k; if (hit > 0 || k < .5f) continue; Each(e, () => { var p = P.pos - e.pos; float f = p.x * Mathf.Sin(a) + p.z * Mathf.Cos(a), s = p.x * Mathf.Cos(a) - p.z * Mathf.Sin(a); if (f > .5f && Mathf.Abs(s) < .75f && Mathf.Abs(p.y) < 1.4f) { hit = .6f; Hurt(e, .6f, U.Right(a) * (s < 0 ? -1 : 1), false, 3, true); } }); }
            }, (1, _ => { Anim(e, "cast", 5.2f); Snd("nova", e.pos); Fx.Shake(.2f, .4f); })).turn = false;
        } },
        new Attack { name = "mirrors", max = 40, dur = 1.4f, recover = 1.3f, w = 3, cd = 10, run = (e, def) => // false stars surround the hero and strike one after another
        {
            Anim(e, "roar", 1); int n = Mathf.Min(4, 2 + e.phase); float a0 = Rnd(0, U.Tau); var set = new List<Prop>(); for (int i = 0; i < n && Up; i++) { float y = a0 + i * U.Tau / n; var g = Take("phantom", InArena(e, (P.pos + U.Dir(y) * 6.5f).Y(e.pos.y)), i); g.life = 30; g.act = 1; g.yaw = y + Mathf.PI; Fx.Burst("magic", g.pos.Up(1.5f), e.def.color); set.Add(g); }
            Snd("enemy_spawn", e.pos); Strikes(e, def, n + 1, (i, d, _) => { if (i == 0 || i > set.Count || !Up) return d; var g = set[i - 1]; g.yaw = U.Yaw(P.pos - g.pos); g.act = 2; Spot(e, g.pos, 1.2f, d, .85f, null, 6, z => { z.shape = "line"; z.length = 13; z.yaw = g.yaw; z.step = 2.6f; z.sound = "enemy_spawn"; z.strike = _ => { g.go2 = true; g.life = g.t + .45f; }; }); return d; });
        } },
        new Attack { name = "constellation", max = 40, dur = 1.4f, recover = 1, w = 3, cd = 10, phase = 2, run = (e, def) => // stars light up around the hero, then the lines between them burn
        {
            Anim(e, "cast", 1.6f); int n = 4 + e.phase; var stars = new List<Vector3>(); var p = Up ? P.pos : e.pos; for (int i = 0; i < n; i++) { var q = InArena(e, (p + U.Dir(i * 2.4f + Rnd(-.3f, .3f)) * Rnd(4, 7.5f)).Y(e.pos.y), .5f); stars.Add(q); Fx.Circle(q, .8f, .8f + i * .5f, U.Hex(0xc08cff)); Fx.Burst("magic", q, e.def.color, 1, default, 10); }
            Strikes(e, def, n, (i, d, _) => { if (i == 0) return d; var a = stars[i - 1]; var l = stars[i] - a; if (i % 2 > 0) Anim(e, "cast", d * 2); Spot(e, a, 1, d, .8f, null, 4, z => { z.shape = "line"; z.length = l.magnitude; z.yaw = U.Yaw(l); z.heavy = false; z.spike = 1.8f; z.spikeFx = "star"; z.step = 1.6f; z.shake = .1f; z.sound = "enemy_spawn"; }); return d; }, (_, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 5); });
        } },
        new Attack { name = "orrery", max = 40, dur = 1.4f, recover = .8f, w = 5, cd = 11, run = (e, def) => // worlds circle him on widening paths, then he slings them one by one
        {
            Anim(e, "roar", 1.1f); Snd("enemy_spawn", e.pos); int n = 4 + e.phase, thrown = 0; float hit = 0; var set = new Prop[n]; for (int i = 0; i < n; i++) { set[i] = Take("planet", e.pos, i); set[i].on = false; }
            Strikes(e, def, n + 1, (i, d, _) =>
            {
                if (i == 0) return 1.7f; var m = set[i - 1]; thrown = i; if (i % 2 > 0) Anim(e, "cast", .8f); if (!m.on || !Up) return .1f; m.on = false; var p = Shoot(e, "planet", m.pos, Aim(m.pos, 20 + e.phase * 2, 0, .45f), .7f, 0, .45f, 1.7f, 5, e.def.color); p.knock = 6; Snd("enemy_spawn", m.pos, .7f, 1.4f); return d * .5f;
            }, (at, dt) =>
            {
                Advance(e, dt, 3); if (Up) FaceHero(e, dt, 5); float g = Clamp01((at.t - .2f) / .9f); hit -= dt; for (int k = thrown; k < n; k++)
                {
                    var m = set[k]; float a = at.t * (3.1f - k * .22f) + k * U.Tau / n, r = (1.8f + k % 3 * 1.1f) * g + Mathf.Sin(at.t * 1.5f + k) * .35f; m.on = g > 0; m.scale = Vector3.one * (.5f * g + .001f); m.pos = e.pos + U.Dir(a) * r + Vector3.up * (1.3f + Mathf.Sin(a + k) * .45f); if (g < 1 || hit > 0) continue;
                    Each(e, () => { if (hit <= 0 && U.Flat(P.pos, m.pos) < .85f && Mathf.Abs(P.pos.y + .9f - m.pos.y) < 1.4f) { hit = .8f; Hurt(e, .5f, P.pos - e.pos, false, 6, true); } });
                }
            });
        } },
        new Attack { name = "worldfall", max = 40, dur = 1.6f, recover = 1.1f, w = 5, cd = 13, phase = 2, run = (e, def) => // a whole planet comes down where the hero stands
        {
            int n = e.phase - 1; const float T = 1.55f; var falls = new List<(Prop m, Vector3 c, float t0)>(); Anim(e, "roar", 1.4f); Snd("boss_roar", e.pos, .7f); var a = Begin(e, def, .35f + n * 1.15f + 1, (at, dt) => { Halt(e, dt); if (Up) FaceHero(e, dt, 5); foreach (var (m, c, t0) in falls) { float t = at.t - t0, k = Clamp01(t / T); if (t >= T) { m.on = false; continue; } m.pos = c + new Vector3((1 - k) * 7, 1.4f + 22 * (1 - k * k), (k - 1) * 7); m.scale = Vector3.one * (2.3f * Clamp01(t / .3f) + .001f); } }); a.turn = false;
            for (int q = 0; q < n; q++) { int i = q; a.cues.Add((.35f + i * 1.15f, at => { if (!Up) return; if (i > 0) Anim(e, "slam", 1.2f); var c = InArena(e, P.pos.Y(e.pos.y)); c.y = Gy(c.x, c.z, e.pos.y + 1); falls.Add((Take("planet", c.Up(23), i), c, at.t)); Spot(e, c, 4.4f, T, 1.4f, null, 12, z => { z.big = true; z.shake = .7f; z.sound = "explosion"; z.strike = _ => { Fx.Burst("explosion", c.Up(.6f), null, 2.6f); Fx.Burst("stone", c, null, 2.4f, default, 40); RingOf(e, c, 6.4f, 8, .6f, 2.2f, 0, "star"); }; }); })); }
        } },
    };

    // ---------------------------------------------------------------- world 6: Ysmera
    Vector3 Mouth(Foe e) { e.Sync(); return e.model.muzzle ? e.model.muzzle.position : e.pos.Up(e.height * .7f - e.sink); } static readonly Color Silk = U.Hex(0xe8f2f5);
    Attack[] Broodmother() => new[]
    {
        new Attack { name = "legstabs", max = 7, dur = 1.4f, recover = 1.2f, w = 4, run = (e, def) => { int n = 2 + e.phase; Strikes(e, def, n, (i, d, at) => // front legs left and right, then both together
        {
            TurnNow(e); bool last = i == n - 1; float l = Mathf.Clamp(ToHero(e, out var h), 2.8f, 6.4f), s = last ? 0 : i % 2 > 0 ? -.7f : .7f; Anim(e, last ? "slam" : i % 2 > 0 ? "attack2" : "attack1", d * 2); Spot(e, e.pos + h * l + U.Right(U.Yaw(h)) * s, last ? 3 : 1.9f, d, last ? 1.25f : .8f, at, last ? 9 : 3, z => { z.big = z.heavy = last; z.shake = last ? .35f : .1f; z.sound = last ? "slam" : "swing"; z.spike = last ? 0 : 1.2f; z.spikeFx = "web"; }); return d;
        }, (_, dt) => Advance(e, dt, 5)); } },
        new Attack { name = "websnare", min = 1.5f, max = 40, dur = 1.4f, recover = .8f, w = 3, cd = 10, run = (e, def) => Strikes(e, def, 1 + e.phase, (_, d, _) => // balls of silk that wrap whoever they hit and leave sticky webs behind
        {
            if (!Up) return d; TurnNow(e); Anim(e, "cast", d * 1.6f); Snd("swing", e.pos); for (int k = 0; k < 2; k++) Toss(e, "web", InArena(e, ((k > 0 ? P.pos : Lead(.4f)) + U.Dir(Rnd(0, U.Tau)) * (k > 0 ? Rnd(3, 5) : 0)).Y(e.pos.y), .5f), d + .4f, 1.9f, .45f, Silk, 2.4f, z => { z.color = e.def.tele; z.knock = 0; z.status = "web"; z.strike = q => Web(e, q.pos, 2.7f); }); return d + .35f;
        }, (_, dt) => { Advance(e, dt, 3); if (Up) FaceHero(e, dt, 5); }) },
        new Attack { name = "silkdrop", max = 40, dur = 1.4f, recover = 1.4f, w = 4, cd = 24, run = (e, def) => // climbs out of sight on a thread; only the shadow tells where she comes down
        {
            Anim(e, "charge", 1); int n = e.phase, done = 0; const float up = 19; float t = 0, hunt = 1, wait = 1; bool off = false; string s = "up"; var line = Take("thread", e.pos); var S = Take("shade", e.pos); line.on = S.on = false; S.scale = Vector3.one * 3.9f;
            Begin(e, def, 1e9f, (at, dt) =>
            {
                t += dt; Halt(e, dt); if (s == "up") { float k = Clamp01((t - .35f) / .85f); if (k > 0 && !off) { off = at.air = true; Anim(e, "hang", 3); Snd("jump", e.pos); Fx.Burst("dust", e.pos, null, 1.8f, default, 18); } e.sink = -up * k * k; if (t > 1.25f) { s = "hunt"; t = 0; hunt = Beat(e) + .7f; } }
                else if (s == "hunt")
                {
                    S.on = true; S.pos = e.pos.Up(.06f); S.k = Clamp01(t / .4f) * .6f; float l = ToHero(e, out var h); if (Up && l > .3f) e.mv = h * Mathf.Min(9, l * 5);
                    if (t > hunt) { s = "wait"; t = 0; wait = Mathf.Max(.55f, Beat(e)); e.mv = Vector3.zero; Spot(e, e.pos, 3.6f, wait, 1.35f, at, 10, z => { z.big = true; z.shake = .55f; z.strike = _ => { s = "land"; t = 0; done++; e.sink = 0; S.on = false; Anim(e, "slam", .9f); for (int k = 0; k < 3 && e.phase > 1; k++) Web(e, e.pos + U.Dir(e.yaw + k * 2.1f + Rnd(-.4f, .4f)) * 4.4f, 2.2f); }; }); }
                }
                else if (s == "wait") { e.mv = Vector3.zero; S.k = .6f + .35f * Clamp01(t / wait); e.sink = -up * (1 - Clamp01((t - wait + .22f) / .22f)); }
                else { at.air = false; if (t > .7f) { if (done >= n) at.dur = at.t; else { s = "up"; t = .2f; off = false; } } }
                line.on = e.sink < -.3f; line.pos = Mouth(e); line.to = line.pos.Y(e.pos.y + 42);
            }).turn = false; e.cds[def.name] = time + 24;
        } },
        new Attack { name = "reel", min = 1.5f, max = 40, dur = 1.4f, recover = 1.1f, w = 3, cd = 9, run = (e, def) => // a line of silk; whoever it sticks to is hauled in and bitten
        {
            var T = Take("thread", e.pos); T.on = false; IHero caught = null; float show = 0; var end = e.pos; Strikes(e, def, 2 + e.phase, (_, d, at) =>
            {
                if (caught != null) { P = caught; TurnNow(e); caught = null; Pick(e); Anim(e, "charge", 1); Cut(e, 6, 110, .75f, 1.1f, at, 8); return .8f; } TurnNow(e); Anim(e, "cast", d * 2); var tip = (e.pos + U.Dir(e.yaw) * 17).Up(.8f); Row(e, 17, .85f, d, .4f, at, 0, z => { z.remote = true; z.heavy = false; z.root = .9f; z.step = 4; z.sound = "swing"; z.strike = _ => { show = .35f; end = tip; }; z.onHit = _ => { caught = P; show = .75f; Snd("arrow_hit", e.pos); }; }); return d + .55f;
            }, (_, dt) => { Halt(e, dt); if (caught is { alive: false }) caught = null; if (caught != null) Face(e, U.Yaw(caught.pos - e.pos), dt, 8); T.on = (show -= dt) > 0; T.pos = Mouth(e); T.k = caught != null ? 1.5f : 1; T.to = caught != null ? caught.pos.Up(1) : Vector3.Lerp(T.pos, end, Clamp01(show / .3f)); });
        } },
        new Attack { name = "orbit", min = 1.5f, max = 40, dur = 1.4f, recover = .9f, w = 3, cd = 8, run = (e, def) => // runs rings around the hero and flings webs whenever it suits her
        {
            Anim(e, "charge", 1); int dir = U.Chance(.5f) ? 1 : -1; Strikes(e, def, 3 + e.phase, (i, d, _) => { if (i == 0) return .7f; Anim(e, "cast", .8f); bool wide = i % 3 == 0; Fan(e, "web", wide ? 5 : 3, wide ? .9f : .36f, 18, .45f, 1.8f, .3f, Silk, "web", 1); return d * .9f; }, (_, dt) => { if (!Up) { Halt(e, dt); return; } float l = ToHero(e, out var h), k = Mathf.Clamp((l - 7.5f) / 3, -1, 1); FaceHero(e, dt, 8); if (!Steer(e, h.x * k - h.z * dir, h.z * k + h.x * dir, 8, dt)) Steer(e, h.x, h.z, 5, dt); });
        } },
        new Attack { name = "pluck", max = 40, dur = 1.4f, recover = 1.1f, w = 3, cd = 13, run = (e, def) => // strums the great web: every second slice of the arena snaps, then the others
        {
            float y0 = Rnd(0, U.Tau); Strikes(e, def, 2 + e.phase, (i, d, at) => { float o = y0 + i % 2 * Mathf.PI / 4; Anim(e, i % 2 > 0 ? "attack1" : "slam", d * 2); for (int q = 0; q < 4; q++) { int k = q; Spot(e, level.arena, level.arenaRadius + 2, d, .8f, at, 5, z => { z.shape = "cone"; z.angle = 44 * Deg; z.yaw = o + k * Mathf.PI / 2; z.remote = true; z.heavy = false; z.shake = k > 0 ? 0 : .2f; z.sound = k > 0 ? null : "arrow_shoot"; if (k == 0) z.strike = _ => { UnityEngine.Object.FindAnyObjectByType<Scenery>()?.Pluck(o); }; }); } return d; });
        } },
        new Attack { name = "eggs", max = 40, dur = 1.6f, recover = .8f, w = 4, cd = 22, phase = 2, when = () => Live() == 0 && !props.Exists(p => p.on && p.kind == "egg"), run = (e, def) => // sacs that hatch unless they are trampled in time
        {
            Anim(e, "cast", 1.6f); Begin(e, def, 1.6f, null, (.8f, _ => { int n = Mathf.Min(5, 1 + e.phase); float a0 = Rnd(0, U.Tau); Snd("enemy_spawn", e.pos); for (int i = 0; i < n; i++) { var p = InArena(e, e.pos + U.Dir(a0 + i * U.Tau / n) * Rnd(5, 8), 1.5f); p.y = Gy(p.x, p.z, e.pos.y + 1); var m = Take("egg", p); if (m == null) return; m.t = Rnd(-.5f, 0); m.k = 0; } }));
        } },
    };
}
