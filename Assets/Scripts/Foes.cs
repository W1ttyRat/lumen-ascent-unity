// Everything that fights the heroes: the enemies of the first three worlds, mimics and the Moss King (the others are in Kinds.cs, their bosses' attacks in Bosses.cs, Bosses2.cs and Bosses3.cs). Their minds, blows, projectiles, warnings, and what happens when they are hit.
using System; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;

/** Whoever the enemies can fight: the hero of this machine, or a friend's. */
public interface IHero { Vector3 pos { get; } Vector3 vel { get; } bool alive { get; } bool Climbing { get; } bool onGround { get; } }

public struct Blow { public float knock, stagger; public string kind, element; public bool finisher; public Vector3 dir; }
public class Attack { public string name, kind, action, proj, sound; public float dur, reach, arc, mult, min, max, w = 1, cd, lunge, knock = 3, speed, gravity, ahead, radius, recover = -1, length, spread, splash, scale = 1; public int count = 1; public string fx; public Color? color; public bool heavy, ranged; public string status; public float home; public int phase = 1; public Action<Foe, Attack> run; public Action<Foe, Move> crash; public Func<bool> when; }
public class Kind { public string name, model, loot = "common"; public bool elite, boss, mini; public float walk, run, sight, poise, circle, circleSpeed = .42f, coolA, coolB, keepA, keepB, scale = 1, hover, stalk = 1.4f; public bool blink, shield, tempo, beast; public float haste = 1, girth; public string heir, adds = "goblin", fx = "stone", flesh = "flesh", growl = "growl_goblin", death = "enemy_death"; public float[] thresholds = { .6f, .25f }; public Color color, tele = U.Hex(0xff5a30); public Attack[] attacks; }
/** An attack under way. */
public class Move { public Attack def; public float t, dur, wind, w; public int i, n; public List<(float t, Action<Move> fn)> cues; public Action<Move, float> tick; public bool hit, turn = true, air, rush, end; public Fx.Warning tele; public int s; public float gap, spin, dash, v; }

public class Foe
{
    public string type, state = "idle", token, last; public Kind def; public FoeModel model; public int level, phase = 1, xp, gold, drops = 1, spawn = -1; public readonly Body body = new(); public Vector3 pos { get => body.pos; set => body.pos = value; }
    public int id; public IHero prey, dare; /** in a duel: the hero this only stands for */ public Friend rival; public float dareT, preyT; public bool guard, guarding, champion; public Vector3 seenFrom, seenTo; public float seen = 1, bob, blinkT = 2, yaw, homeYaw, hp, maxHp, full, damage, armor, height, radius, patrol, t, stateDur, cool, poise, maxPoise, poiseT, vulnerable = 1, losT, detour, detourT, blocked, wanderT, barT, barHp = 1, dead, wrathT, rest = 1, wait, stalk, away, burnT, burnD, burnN, chillT, iceT, speed, planT, stepT, roarT, vyaw, lean, bank, hop, fwd, step, sink, sinkFrom, sinkTo; public int side = 1, same, /** how many stages its looks have gone through */ wrath;
    public bool alive = true, hidden, active, summoned, asleep, los, brood, pendingPhase, isBoss, quick, landed, still; public (float half, float mult, bool heavy, float knock)? ram; /** when each class last struck it */ public readonly float[] marks = { -9, -9, -9, -9 }; public Vector3 home, wander, mv, kb, prev; public Move atk; public Attack plan; public readonly Dictionary<string, float> cds = new(); public Vector3 Mid => pos.Up(Mathf.Min(height * .55f, 2)); public string name => def.name;
    public void Sync() => model.root.SetPositionAndRotation(pos.Up(hop - sink), Quaternion.Euler(lean * Mathf.Rad2Deg, vyaw * Mathf.Rad2Deg, bank * Mathf.Rad2Deg));
    public void Settle() { vyaw = yaw; lean = bank = hop = fwd = 0; Sync(); }
    static readonly (float at, float r)[] Long = { (.78f, .36f), (0, .42f), (-.62f, .38f) };
    /** The part of the body closest to p: four-legged bodies are three rounds along the spine, everything else is one. */
    public Vector3 Near(Vector3 p, out float r) { r = radius; if (!def.beast) return pos; float S = height / 1.6f, best = 1e9f; var o = pos; foreach (var (at, k) in Long) { var q = pos + U.Dir(vyaw) * (at * S); float d = U.Flat(p, q) - k * S; if (d < best) { best = d; o = q; r = k * S; } } return o; }
    /** Nothing to hit: under the sand, or up on its thread. */
    public bool OutOfReach => Mathf.Abs(sink) > 1;
}

public partial class Foes
{
    const float Sleep = 60, Hide = 110, Leash = 18, DownTime = 8, PR = .4f, PH = 1.8f, Deg = Mathf.Deg2Rad;
    static Attack Melee(string n, string a, float dur, float reach, float arc, float mult, float lunge = 0, float w = 1, float knock = 3, float cd = 0) => new() { kind = "melee", name = n, action = a, dur = dur, reach = reach, arc = arc * Deg, mult = mult, max = reach * .85f + lunge * dur * .2f, lunge = lunge, w = w, knock = knock, cd = cd };
    static Attack Leap(string n, string a, float dur, float min, float max, float reach, float mult, float w, float knock, float cd) => new() { kind = "leap", name = n, action = a, dur = dur, min = min, max = max, reach = reach, arc = 120 * Deg, mult = mult, w = w, knock = knock, cd = cd };
    static Attack Shot(string n, float dur, string proj, float speed, float mult, float min, float max, float w = 1, float cd = 0) => new() { kind = "shoot", name = n, action = "cast", dur = dur, proj = proj, speed = speed, mult = mult, min = min, max = max, w = w, cd = cd, ranged = true };
    static Attack Slam(string n, string a, float dur, float ahead, float radius, float mult, float cd, float max = -1) => new() { kind = "slam", name = n, action = a, dur = dur, ahead = ahead, radius = radius, mult = mult, max = max > 0 ? max : ahead + radius * .7f, cd = cd, knock = 8, heavy = true };
    public static readonly Dictionary<string, Kind> Kinds = new()
    {
        ["goblin"] = new() { name = "Goblin Raider", walk = 1.6f, run = 4.6f, sight = 18, poise = 34, circle = 4, coolA = .9f, coolB = 1.7f, color = U.Hex(0x9ad36a), attacks = new[] { Melee("slash", "attack1", .95f, 1.75f, 110, 1, 2.5f, 3), Melee("stab", "attack2", 1.15f, 2.1f, 70, 1.25f, 5, 2) } },
        ["archer"] = new() { name = "Goblin Archer", walk = 1.6f, run = 4.2f, sight = 25, poise = 28, circle = 11, keepA = 8, keepB = 15, coolA = 1.3f, coolB = 2.2f, color = U.Hex(0xd6c06a), attacks = new[] { new Attack { kind = "shoot", name = "arrow", action = "attack1", dur = 1.5f, proj = "arrow", speed = 25, mult = .9f, min = 3, max = 22, gravity = 4, ranged = true }, Melee("kick", "attack2", .9f, 1.6f, 100, .55f, 0, 1, 7, 3) } },
        ["brute"] = new() { name = "Mire Brute", elite = true, growl = "growl_brute", death = "enemy_death_big", loot = "elite", walk = 1.3f, run = 3.5f, sight = 18, poise = 110, circle = 5, coolA = 1.2f, coolB = 2, color = U.Hex(0xd98a4a), attacks = new[] { Melee("club", "attack1", 1.35f, 2.7f, 150, 1, 1.5f, 2, 6), new Attack { kind = "slam", name = "smash", action = "slam", dur = 1.7f, ahead = 1.9f, radius = 2.5f, mult = 1.5f, max = 3.65f, w = 2, cd = 3, knock = 8, heavy = true }, new Attack { kind = "charge", name = "bull", action = "charge", dur = 1.7f, min = 6, max = 14, speed = 10, mult = 1.3f, cd = 7, knock = 10, heavy = true } } },
        ["mimic"] = new() { name = "Mimic", elite = true, flesh = "stone", growl = "growl_brute", death = "enemy_death_big", loot = "chest", walk = 1.8f, run = 5.2f, sight = 24, poise = 90, circle = 3, coolA = .6f, coolB = 1.3f, color = U.Hex(0xffb030), attacks = new[] { Melee("chomp", "attack1", .9f, 2, 110, 1, 4.5f, 3), Leap("lunge", "attack2", 1.15f, 3, 9, 2, 1.25f, 3, 6, 3), Melee("tongue", "cast", 1.2f, 3.6f, 40, .8f, 0, 2, 7, 3) } },
        ["mimicling"] = new() { name = "Mimicling", model = "mimic", flesh = "stone", scale = .4f, walk = 2, run = 6.2f, sight = 22, poise = 14, circle = 3, circleSpeed = .8f, coolA = .5f, coolB = 1.3f, color = U.Hex(0xffb030), attacks = new[] { Melee("nip", "attack1", .7f, 1.3f, 110, .7f, 4, 3), Leap("hop", "attack2", 1, 2.5f, 7, 1.4f, .85f, 2, 3, 3) } },
        ["wolf"] = new() { name = "Frost Wolf", growl = "growl_wolf", walk = 1.8f, run = 6.4f, sight = 22, poise = 26, circle = 5, circleSpeed = .6f, coolA = .9f, coolB = 1.8f, color = U.Hex(0xa8d8ff), attacks = new[] { Melee("bite", "attack1", .8f, 1.7f, 90, .9f, 3.5f, 2), Leap("pounce", "attack2", 1.15f, 3, 7.5f, 1.9f, 1.25f, 3, 5, 3) } },
        ["wraith"] = new() { name = "Rime Wraith", flesh = "spirit", growl = "growl_wraith", death = "wraith_death", blink = true, fx = "ice", walk = 1.4f, run = 4, sight = 24, poise = 34, circle = 10, keepA = 7, keepB = 14, coolA = 1.5f, coolB = 2.4f, color = U.Hex(0x7fe6ff), attacks = new[] { With(Shot("shards", 1.6f, "iceshard", 17, .75f, 2, 22, 2), a => { a.count = 3; a.spread = .16f; }), With(Shot("lance", 1.9f, "iceshard", 25, 1.4f, 6, 24, 1, 5), a => a.scale = 1.5f), Melee("claw", "attack1", 1, 2, 120, .9f, 0, 1, 5, 2) } },
        ["frostguard"] = new() { name = "Frostguard", elite = true, loot = "elite", flesh = "ice", growl = "growl_knight", death = "enemy_death_big", fx = "ice", walk = 1.4f, run = 3.8f, sight = 18, poise = 100, circle = 4.5f, coolA = 1, coolB = 1.9f, color = U.Hex(0x8cc6ff), attacks = new[] { Melee("cleave", "attack1", 1.25f, 2.7f, 130, 1, 2.5f, 2, 5), Melee("thrust", "attack2", 1.3f, 3.3f, 45, 1.25f, 4, 2, 5), With(Slam("icebreaker", "slam", 1.75f, 2.1f, 2.6f, 1.5f, 6), a => a.color = U.Hex(0xff5a48)) } },
        ["imp"] = new() { name = "Cinder Imp", growl = "growl_imp", death = "enemy_death_small", fx = "fire", hover = 1.3f, walk = 2, run = 5, sight = 24, poise = 20, circle = 8, keepA = 6, keepB = 12, coolA = 1.4f, coolB = 2.4f, color = U.Hex(0xff8a3a), attacks = new[] { With(Shot("fireball", 1.45f, "fireball", 15, .95f, 2.5f, 20, 3), a => a.splash = 1.5f), Melee("swipe", "attack1", .9f, 1.8f, 110, .8f, 3, 1, 3, 2) } },
        ["emberknight"] = new() { name = "Ember Knight", elite = true, loot = "elite", shield = true, flesh = "metal", growl = "growl_knight", death = "enemy_death_big", fx = "fire", walk = 1.4f, run = 3.7f, sight = 18, poise = 100, circle = 3.8f, coolA = .9f, coolB = 1.7f, color = U.Hex(0xff6a2a), attacks = new[] { Melee("cut", "attack1", 1.15f, 2.4f, 120, 1, 2.5f, 3, 4), With(Melee("overhead", "attack2", 1.45f, 2.7f, 70, 1.45f, 3.5f, 2, 6), a => a.heavy = true), new Attack { kind = "charge", name = "shieldrush", action = "charge", dur = 1.5f, min = 5, max = 11, speed = 9.5f, mult = 1.1f, cd = 7, knock = 9 } } },
        ["hellhound"] = new() { name = "Hellhound", growl = "growl_hound", death = "enemy_death_big", fx = "fire", walk = 1.8f, run = 6.8f, sight = 22, poise = 32, circle = 5.5f, circleSpeed = .6f, coolA = .8f, coolB = 1.6f, color = U.Hex(0xff5a1a), attacks = new[] { Melee("bite", "attack1", .8f, 1.8f, 90, .9f, 3.5f, 2), With(Leap("pounce", "attack2", 1.15f, 3, 8, 2, 1.25f, 3, 6, 3), a => a.fx = "fire") } },
        ["alphahound"] = new() { name = "Cinder Alpha", model = "hellhound", elite = true, loot = "elite", growl = "growl_hound", death = "enemy_death_big", fx = "fire", scale = 1.65f, walk = 1.7f, run = 6.2f, sight = 24, poise = 95, circle = 6, circleSpeed = .5f, coolA = .8f, coolB = 1.6f, color = U.Hex(0xff5a1a), attacks = new[] { Melee("bite", "attack1", .9f, 2.7f, 100, .95f, 4, 2), With(Leap("pounce", "attack2", 1.25f, 3.5f, 10, 2.9f, 1.3f, 3, 9, 4), a => a.fx = "fire"), With(Slam("stomp", "attack2", 1.1f, .8f, 3.4f, 1.1f, 6, 4), a => a.w = 2) } },
        ["mossking"] = new() { name = "The Moss King", boss = true, loot = "boss", flesh = "stone", growl = "growl_brute", death = "boss_death", walk = 3, run = 5, poise = 190, color = U.Hex(0x8fe06a), tele = U.Hex(0xff7a1e) },
        ["jotunn"] = new() { name = "Jötunn, the Pale Giant", boss = true, loot = "boss", flesh = "ice", growl = "growl_brute", death = "boss_death", fx = "ice", walk = 3.2f, run = 5.6f, stalk = 1.3f, poise = 220, thresholds = new[] { .66f, .33f }, color = U.Hex(0x4aa8ff), tele = U.Hex(0xff3348) },
        ["warlord"] = new() { name = "Vharok, Infernal Warlord", boss = true, loot = "boss", flesh = "metal", growl = "growl_brute", death = "boss_death", fx = "fire", walk = 4.2f, run = 7, stalk = 1.1f, poise = 250, thresholds = new[] { .7f, .35f }, color = U.Hex(0xff5a20), tele = U.Hex(0xff3a10) },
    };
    static Attack With(Attack a, Action<Attack> set) { set(a); return a; }

    public readonly List<Foe> list = new(); public Foe boss; readonly Stack<FoeModel> goblins = new(); readonly LevelData level; float time, attackGap, calmT; Vector3? calmAt; readonly GraphicsBuffer barBuf; readonly Material barMat; readonly Vector4[] barData = new Vector4[64]; readonly Dictionary<string, Attack> pattern = new(); Attack[] patterns;
    static float Rnd(float a, float b) => Random.Range(a, b); static IHero P; static Phys Ph => Game.phys; static bool Up => P.alive; static void Snd(string n, Vector3 p, float v = 1, float rate = 1) => Game.sound.Play(n, v, p, rate); static float Gy(float x, float z, float maxY) => Ph.Ground(x, z, maxY); void Anim(Foe e, string a, float d) { if (e.alive) Net.Act(e, a, d); e.model.Play(a, d); } // everyone plays a death by themselves

    public Foes(LevelData l) { level = l; barBuf = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 32, 32); barMat = Fx.Mat("Bars"); barMat.SetBuffer("_Bars", barBuf); MakeSpikes(); P = Game.player; Learn(l.bossType); for (int i = 0; i < 6; i++) { var g = Fx.New("shockwave", Fx.Tube(Vector2.one), Fx.Mat("Veil")); g.SetActive(false); ringPool.Add(g); } }
    public void Free() { barBuf.Release(); FreeProps(); }
    /** The next boss of this world, once the way to it is open. */ public void Next() { Learn(level.bossType); if (!Net.Client) Place(); }
    void Learn(string type) { patterns = type switch { "jotunn" => Jotunn(), "warlord" => Warlord(), "scorpion" => Scorpion(), "nyxar" => Nyxar(), "broodmother" => Broodmother(), "kitsune" => Kitsune(), "medusa" => Medusa(), "archmage" => Archmage(), "dragon" => Dragon(), "hydra" => Hydra(), "unbound" => Unbound(), _ => Mini(type) ?? MossKing() }; pattern.Clear(); foreach (var p in patterns) pattern[p.name] = p; }
    public void SpawnLevel()
    {
        for (int i = 0; i < level.spawns.Length; i++) SpawnAt(i); Place(); if (level.world == 1) for (int i = 0; i < 2; i++) { var m = new FoeModel("goblin"); m.Show(false); goblins.Push(m); } // kept ready so the summons do not stutter
    }
    void Place() { bool on = Net.rec; Net.rec = Net.Host; boss = Make(level.bossType, level.bossPos, level.bossLevel); boss.state = "dormant"; boss.hidden = true; boss.yaw = boss.homeYaw = U.Yaw(level.bossTrigger - boss.pos); boss.Settle(); Net.rec = on; }
    void SpawnAt(int i) { var s = level.spawns[i]; Make(s.type, s.pos, Mathf.Max(1, s.level), s.patrol, false, null, i); }
    Foe Make(string type, Vector3 p, int lvl, float patrol = 4, bool summoned = false, float? yaw = null, int spawn = -1)
    {
        var def = Kinds[type]; var m = summoned && type == "goblin" && goblins.Count > 0 ? goblins.Pop() : new FoeModel(def.model ?? type); var s = Game.rpg.FoeStats(type, lvl); m.root.localScale = Vector3.one * def.scale; var e = new Foe { type = type, def = def, model = m, level = lvl, hp = s.hp, maxHp = s.hp, full = s.hp, damage = s.dmg * (def.boss ? .8f : 1), armor = s.armor, xp = s.xp, gold = s.gold, isBoss = def.boss, height = m.height * def.scale, radius = Mathf.Clamp(m.radius * def.scale, .3f, def.girth > 0 ? def.girth : def.boss ? 1.8f : .9f), patrol = patrol, summoned = summoned, poise = def.poise, maxPoise = def.poise, cool = Rnd(.2f, .9f), losT = Rnd(0, .25f), wanderT = Rnd(.5f, 4), yaw = yaw ?? Rnd(-3.14f, 3.14f), side = U.Chance(.5f) ? -1 : 1, id = ++ids, spawn = spawn, guard = def.shield }; e.hp = e.maxHp = Mathf.Round(e.full * Game.Crowd(def.boss));
        p.y = Gy(p.x, p.z, p.y + 1.5f) + def.hover; e.body.flying = def.hover > 0; e.pos = e.home = e.wander = e.prev = p; e.homeYaw = e.yaw; e.body.radius = e.radius; e.body.height = e.height; m.Dissolve(0); m.Show(true); e.Settle(); list.Add(e); Net.Foe(e); return e;
    }
    int ids; public void Remove(Foe e) { Net.Gone(e); Cancel(e); e.alive = false; e.token = null; e.model.Destroy(); list.Remove(e); if (boss == e) boss = null; }
    void ClearHazards() { foreach (var p in shots) p.fx.Destroy(); shots.Clear(); for (int i = zones.Count - 1; i >= 0; i--) Drop(i); judged.Clear(); foreach (var w in rings) w.go.SetActive(false); rings.Clear(); foreach (var s in spikes) s.go.SetActive(false); foreach (var d in puddles) d.go.SetActive(false); ClearProps(); }
    void HardReset(Foe e)
    {
        Cancel(e); e.guard = e.def.shield; e.prey = null; e.token = null; e.pos = e.prev = e.wander = e.home; e.body.vel = e.mv = e.kb = Vector3.zero; e.yaw = e.homeYaw; e.hp = e.maxHp; e.barHp = 1; e.barT = 0; e.poise = e.maxPoise = e.def.poise; e.vulnerable = 1; e.state = e.isBoss ? "dormant" : "idle"; e.hidden = e.isBoss; e.t = e.blocked = e.wait = e.away = e.burnT = e.chillT = 0; e.phase = 1; e.pendingPhase = e.active = false; e.sink = 0; e.last = null; e.plan = null; e.cds.Clear(); e.body.onGround = false; e.wanderT = Rnd(1, 4); e.model.Stop(); Anim(e, "spawn", .6f); e.Settle();
    }
    /** After the hero fell: everyone is back in place. */
    public void Respawn() { ClearHazards(); for (int i = list.Count - 1; i >= 0; i--) if (!list[i].isBoss && (list[i].summoned || !list[i].alive || list[i].spawn < 0)) Remove(list[i]); var have = new HashSet<int>(); foreach (var e in list) { if (!e.isBoss) have.Add(e.spawn); if (e.alive) HardReset(e); } for (int i = 0; i < level.spawns.Length; i++) if (!have.Contains(i)) SpawnAt(i); }
    void GiveUp() { ClearHazards(); for (int i = list.Count - 1; i >= 0; i--) if (list[i].summoned) Remove(list[i]); HardReset(boss); Game.ui.Boss(null); Game.sound.Music(level.music); }
    /** Nobody notices the hero for a while, or until they walk away from here. */
    public void Calm(float seconds) { calmT = time + seconds; calmAt = Game.player.pos; }

    // ---------------------------------------------------------------- attacks
    /** How many may attack at once: more when there are more heroes to share them. */ int Room(bool ranged) => (!ranged && boss is { active: true } ? 1 : 2) + Game.heroes.Count - 1;
    int Tokens(string k) { int n = 0; foreach (var e in list) if (e.token == k) n++; return n; }
    void Cancel(Foe e) { var a = e.atk; if (a == null) return; e.atk = null; e.body.flying = e.def.hover > 0; if (e.sink != 0) e.sink = 0; if (e.isBoss) ClearProps(true); for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].atk == a) Drop(i); a.tele?.Cancel(); }
    Move Begin(Foe e, Attack def, float dur, Action<Move, float> tick = null, params (float, Action<Move>)[] cues) { e.atk = new Move { def = def, dur = dur, cues = new(cues), tick = tick }; e.state = "attack"; e.t = 0; e.last = def.name; e.cds[def.name] = time + def.cd + dur; return e.atk; }
    static void Set(Foe e, string s, float dur = 0) { e.state = s; e.t = 0; e.stateDur = dur; }
    static float ToHero(Foe e, out Vector3 dir) { dir = (P.pos - e.pos).Y(0); float l = dir.magnitude; dir = l > 1e-4f ? dir / l : U.Dir(e.yaw); return l; } static void TurnNow(Foe e) { ToHero(e, out var d); e.yaw = U.Yaw(d); }
    /** A blow against the hero of this machine. Every machine decides by itself whether its own hero is hit, from what its player sees, and tells the host. */
    string Hurt(Foe e, float mult, Vector3 dir = default, bool heavy = false, float knock = 3, float root = 0, string status = null)
    {
        P = Game.player; if (!Up) return "dodged"; if (dir.Y(0).sqrMagnitude < 1e-6f) ToHero(e, out dir); bool b = busy, on = Net.rec; busy = false; Net.rec = Net.On; var r = Game.player.TakeDamage(e.damage * mult, e, dir, heavy, knock, root, status); if (r == "hit") { e.landed = true; if (heavy) Fx.Shake(.35f, .25f); } busy = b; Net.rec = on; return r; // what one hero feels is not for the others
    }
    /** What a hero's machine said about a blow: 0 a struck area, 1 a projectile, 2 a charge. */
    public void Heard(int kind, int id, string r, IHero h)
    {
        P = h; if (kind == 0) { if (judged.TryGetValue(id, out var z) && z.e.alive) Struck(z, r); return; } if (kind == 1) { var p = shots.Find(x => x.fx.net == id); if (p is { reflected: false, passed: false }) Met(p, r, h); return; }
        var e = list.Find(x => x.id == id); if (e is { alive: true }) Rammed(e, r);
    }
    public void Parried(Foe e) { if (!e.alive) return; if (e.isBoss) { e.poise -= e.maxPoise * .4f; if (e.poise <= 0) BreakPoise(e); } else { e.vulnerable = 1.5f; Stagger(e, 1.9f); } }
    bool InArc(Foe e, float reach, float arc) { var p = P.pos; float l = ToHero(e, out var d); if (l - PR > reach + e.radius * .5f || p.y > e.pos.y + Mathf.Max(e.height, 1.6f) || p.y + PH < e.pos.y - .4f || l > e.radius + .35f && Mathf.Abs(U.Wrap(U.Yaw(d) - e.yaw)) > arc / 2) return false; return l < 1.2f || Ph.Sees(e.pos.Up(1), p.Up(1)); }

    // ---------------------------------------------------------------- warned areas on the ground
    class Chase { public bool caught; }
    class Zone { public Foe e; public Move atk; public Vector3 pos; public string shape = "circle", fx, sound = "slam", spikeFx, status; public float t, radius = 2, angle, length, step = 2.2f, yaw, delay, mult = 1, knock = 7, shake, spike, root; public bool big, heavy = true, remote, silent; public Color? tint; public Color color; public Action<Zone> strike, onHit; public List<Vector3> safe; public Chase chase; public Fx.Warning tele; public int id; }
    readonly List<Zone> zones = new();
    void Lay(Zone z)
    {
        if (z.color == default) z.color = z.e.def.tele; z.fx ??= z.e.def.fx; z.pos.y = Gy(z.pos.x, z.pos.z, z.pos.y + 1); if (!z.silent) z.tele = z.shape == "cone" ? Fx.Cone(z.pos, z.yaw, z.radius, z.angle, z.delay, z.color) : z.shape == "line" ? Fx.Line(z.pos, z.yaw, z.length, z.radius * 2, z.delay, z.color) : Fx.Circle(z.pos, z.radius, z.delay, z.color); zones.Add(z); Tell(z);
    }
    void Drop(int i) { zones[i].tele?.Cancel(); Net.Spare(zones[i].id); zones.RemoveAt(i); } public void Spared(int id) => zones.RemoveAll(z => z.id == id);
    bool Inside(Zone z) { var p = P.pos; if (z.shape == "arc") return InArc(z.e, z.radius, z.angle); if (z.shape == "ball") return Vector3.Distance(p, z.pos) < z.radius + PR; float dx = p.x - z.pos.x, dz = p.z - z.pos.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (p.y > z.pos.y + 2.4f || p.y < z.pos.y - 2) return false; if (z.shape == "line") { float f = dx * Mathf.Sin(z.yaw) + dz * Mathf.Cos(z.yaw), s = Mathf.Abs(dx * Mathf.Cos(z.yaw) - dz * Mathf.Sin(z.yaw)); return f > -PR * .6f && f < z.length + PR * .6f && s < z.radius + PR * .6f; } if (d > z.radius + PR * .6f) return false; return z.shape != "cone" || d < .8f || Mathf.Abs(U.Wrap(Mathf.Atan2(dx, dz) - z.yaw)) <= z.angle / 2 + .05f; }
    void Strike(Zone z)
    {
        var e = z.e; at = z.pos; Pick(e); if (z.shape == "line") for (float f = 1; f < z.length; f += z.step) { var c = z.pos + U.Dir(z.yaw) * f; Fx.Burst(z.fx, c.Up(.1f), z.tint, 1.2f, default, 10); if (z.spike > 0) Spike(c, z.spike, z.spikeFx ?? z.fx); } else if (z.shape == "cone") for (int k = -1; k <= 1; k++) { Fx.Burst(z.fx, (z.pos + U.Dir(z.yaw + k * z.angle * .3f) * z.radius * .65f).Up(.3f), z.tint, 1, default, 8); if (z.radius > 11) Fx.Burst(z.fx, (z.pos + U.Dir(z.yaw + k * z.angle * .3f) * z.radius * .35f).Up(.3f), z.tint, 1, default, 8); } else { var c = z.pos.Up(.1f); Fx.Burst(z.big ? "slam" : z.fx, c, z.tint ?? e.def.color, Mathf.Clamp(z.radius / 2.2f, .7f, 2.2f), default, z.big ? 26 : 12); if (z.big) Fx.Burst(z.fx, c, z.tint, 1.4f, default, 16); if (z.spike > 0 && !(z.chase != null && Inside(z))) Spike(z.pos, z.spike, z.spikeFx ?? z.fx); }
        if (z.shake > 0) Fx.Shake(z.shake, .35f); if (z.sound != null) Snd(z.sound, z.pos); z.strike?.Invoke(z); if (z.big && z.shape == "circle") Game.arena.Strike(z.pos, z.radius);
        Reach(z); Pick(e);
    }
    readonly Dictionary<int, Zone> judged = new(); int judgements;
    /** An area strikes: this machine looks after its own hero, the friends' machines after theirs. */
    void Judge(Zone z, IHero spare = null) { Tell(z, spare); if (spare != Game.player) Reach(z); Pick(z.e); }
    /** Warned areas are told when the warning starts, so that on every screen the blow falls exactly when the warning ends. */
    void Tell(Zone z, IHero spare = null) { z.id = ++judgements; judged[z.id] = z; judged.Remove(z.id - 200); Net.Judge(new Verdict { delay = z.delay, e = z.e, id = z.id, shape = z.shape, pos = z.pos, radius = z.radius, angle = z.angle, length = z.length, yaw = z.yaw, mult = z.mult, knock = z.knock, root = z.chase != null ? 1.5f : z.root, heavy = z.heavy, status = z.status, safe = z.safe }, spare as Friend); }
    /** The part of a struck area that the friends' machines need. */
    public struct Verdict { public Foe e; public int id; public string shape, status; public Vector3 pos; public float delay, radius, angle, length, yaw, mult, knock, root; public bool heavy; public List<Vector3> safe; }
    public static Action<Foe, Vector3> watch; // for the checks
    public void Judged(Verdict v) { var z = new Zone { delay = v.delay, e = v.e, id = v.id, shape = v.shape, pos = v.pos, radius = v.radius, angle = v.angle, length = v.length, yaw = v.yaw, mult = v.mult, knock = v.knock, root = v.root, heavy = v.heavy, status = v.status, safe = v.safe }; if (v.delay > 0) zones.Add(z); else Reach(z); }
    /** Does a struck area touch the hero of this machine? */
    void Reach(Zone z)
    {
        P = Game.player; bool round = z.shape is "circle" or "ball"; if (!Up || !Inside(z) || z.chase is { caught: true } || z.safe != null && z.safe.Exists(q => U.Flat(q, P.pos) < 2.6f) || !round && z.shape != "arc" && Game.arena.Hides(z.pos, P.pos)) return; var d = (P.pos - z.pos).Y(0); if (d.sqrMagnitude < .01f || !round) ToHero(z.e, out d);
        var r = Hurt(z.e, z.mult, d, z.heavy, z.knock, z.chase != null ? 1.5f : z.root, z.status); if (r == "dodged") return; if (Net.Client) Net.Struck(0, z.id, r); else Struck(z, r);
    }
    /** What follows for the enemy when its blow met the current hero. */
    void Struck(Zone z, string r)
    {
        if (r == "parried" && !z.remote) Parried(z.e); if (r != "hit") return; z.e.landed = true; z.onHit?.Invoke(z); if (z.chase is { caught: false }) { z.chase.caught = true; foreach (var o in zones) if (o.chase == z.chase) Net.Spare(o.id); for (int i = 0; i < 7; i++) Spike((P.pos + U.Dir(i / 7f * U.Tau) * 1.05f).Y(z.pos.y), 1.45f); Snd("stone_crumble", P.pos); } // caught: roots close around the hero and the rest lets go
    }
    void UpdateZones(float dt) { for (int i = 0; i < zones.Count; i++) { var z = zones[i]; z.t += dt; if (z.t < z.delay) continue; zones.RemoveAt(i--); if (z.e.alive) { if (Net.Client) { if (z.safe == null) watch?.Invoke(z.e, z.pos); Reach(z); } else Strike(z); } if (zones.Count == 0) break; } }

    // ---------------------------------------------------------------- rings that run outward: jump over them
    class Ring { public Foe e; public GameObject go; public Material mat; public Vector3 pos; public float r = 1, max, mult, speed = 9; public bool done; } readonly List<Ring> rings = new(); readonly List<GameObject> ringPool = new();
    public void Wave(Foe e, Vector3 p, float max, float mult, float speed = 9) { Net.Wave(e, p, max, mult, speed); var g = ringPool.Find(x => !x.activeSelf); if (g == null) return; p.y = Gy(p.x, p.z, p.y + 1); g.SetActive(true); g.transform.position = p; var w = new Ring { e = e, go = g, mat = g.GetComponent<MeshRenderer>().sharedMaterial, pos = p, max = max, mult = mult, speed = speed }; w.mat.SetVector("_Col", e.def.color); rings.Add(w); bool on = Net.rec; Net.rec = false; Fx.Burst("dust", p, null, 1.5f, default, 14); Net.rec = on; }
    void UpdateRings(float dt)
    {
        for (int i = rings.Count - 1; i >= 0; i--)
        {
            if (i >= rings.Count) continue; var w = rings[i]; float r0 = w.r; w.r += w.speed * dt; float fade = Mathf.Clamp01((w.max - w.r) / 3); w.go.transform.localScale = new Vector3(w.r, .5f + .7f * fade, w.r); w.mat.SetFloat("_K", 7 * fade);
            P = Game.player; if (!w.done && Up) { float d = U.Flat(P.pos, w.pos), y = P.pos.y - w.pos.y; if (d >= r0 - .35f && d <= w.r + .35f && y < .55f && y > -1.5f) { w.done = true; if (!Game.arena.Hides(w.pos, P.pos)) Hurt(w.e, w.mult, P.pos - w.pos, true, 7); } } if (w.r >= w.max || !w.e.alive) { w.go.SetActive(false); rings.Remove(w); }
        }
    }

    // ---------------------------------------------------------------- roots out of the ground
    class Spk { public GameObject go; public MeshRenderer mr; public float t, h; } readonly List<Spk> spikes = new(); readonly Dictionary<string, Material> spikeMats = new();
    void MakeSpikes()
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var ix = new List<int>(); void Cone(float x, float z, float len, float r, float a) { var q = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg); for (int i = 0; i < 6; i++) { var p = new[] { new Vector3(Mathf.Sin(i * U.Tau / 6) * r, 0, Mathf.Cos(i * U.Tau / 6) * r), new Vector3(0, len, 0), new Vector3(Mathf.Sin((i + 1) * U.Tau / 6) * r, 0, Mathf.Cos((i + 1) * U.Tau / 6) * r) }; var no = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized; if (Vector3.Dot(no, p[0] + p[2]) < 0) no = -no; foreach (var k in p) { ix.Add(v.Count); v.Add(q * k + new Vector3(x, -.04f, z)); n.Add(q * no); c.Add(Color.white); } } }
        Cone(0, 0, 1, .3f, 0); Cone(.24f, .1f, .62f, .2f, -.4f); Cone(-.2f, .18f, .7f, .2f, .36f); Cone(.02f, -.26f, .5f, .18f, .1f); var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(ix, 0); m.RecalculateBounds(); var mat = new Material(Fx.PropMat("rock")); mat.SetColor("_Color", new Color32(0x5b, 0x3d, 0x22, 255)); mat.SetColor("_Emission", U.Hex(0x162608)); spikeMats["stone"] = mat; void Look(string k, int col, Color glow) { var x = spikeMats[k] = new Material(mat); x.SetColor("_Color", new Color32((byte)(col >> 16), (byte)(col >> 8), (byte)col, 255)); x.SetColor("_Emission", glow); } Look("ice", 0xbfe8ff, new Color(.05f, .2f, .34f)); Look("fire", 0x2a1610, new Color(1.6f, .3f, .03f)); void Dark(string k, int col, int glow, float s) => Look(k, col, U.Hex(glow) * s); Dark("sting", 0x24150a, 0x6fc01a, .035f); Dark("star", 0x2a1450, 0xa45cff, 1.6f); Dark("web", 0x14090c, 0xff2030, .25f); Dark("fox", 0x0c2448, 0x2a8cff, .55f); Dark("ember", 0x2b1712, 0xff4708, .4f); Dark("marble", 0x9a9a8c, 0x2a4a20, .15f);
        for (int i = 0; i < 80; i++) { var g = Fx.New("root", m, mat); var r = g.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; g.SetActive(false); spikes.Add(new Spk { go = g, mr = r }); }
    }
    public void Spike(Vector3 p, float h, string fx = "stone") { if (Net.Host) Net.Spike(p, h, fx); var s = spikes.Find(x => !x.go.activeSelf); if (s == null) return; s.mr.sharedMaterial = spikeMats.GetValueOrDefault(fx, spikeMats["stone"]); s.go.SetActive(true); s.go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Rnd(0, 360), 0)); s.t = 0; s.h = h * Rnd(.85f, 1.15f); s.go.transform.localScale = new Vector3(h * .8f, .01f, h * .8f); }
    void UpdateSpikes(float dt) { foreach (var s in spikes) if (s.go.activeSelf) { s.t += dt; float k = s.t < .12f ? s.t / .12f : Mathf.Clamp01((1.5f - s.t) / .5f); var q = s.go.transform.localScale; q.y = Mathf.Max(.01f, s.h * k); s.go.transform.localScale = q; if (s.t > 1.5f) s.go.SetActive(false); } }

    // ---------------------------------------------------------------- projectiles
    class Proj { public Foe e; public string kind; public Vector3 pos, vel; public float g, life = 5, mult, r = .18f, knock = 3, splash, home; public IHero prey; public bool reflected, passed, missed, told; public string status; public Color? color; public Fx.Shot fx; } readonly List<Proj> shots = new();
    Vector3 Muzzle(Foe e) { if (e.model.muzzle) { e.Sync(); var p = e.model.muzzle.position; if (Vector3.Distance(p, e.pos) < e.height * 1.8f + 2) return p; } return (e.pos + U.Dir(e.yaw) * (e.radius + .3f)).Up(e.height * .7f); }
    static Vector3 Aim(Vector3 from, float speed, float g, float lead) { var p = P.pos.Up(1.05f); var v = P.vel.Y(0); var o = p; float t = Vector3.Distance(from, o) / speed; for (int k = 0; k < 2; k++) { o = p + v * (t * lead); t = Vector3.Distance(from, o) / speed; } var r = (o - from).normalized * speed; r.y += .5f * g * t; return r; }
    Proj Shoot(Foe e, string kind, Vector3 from, Vector3 vel, float mult, float g, float r = .18f, float scale = 1, float life = 5, Color? c = null)
    {
        var a = e.pos.Y(from.y); var d = from - a; float l = d.magnitude; if (l > .05f) { var h = Ph.Ray(a, d / l, l); if (h.any) from = a + d / l * Mathf.Max(0, h.dist - .1f); } // a muzzle poking through a wall must not shoot through it
        var p = new Proj { e = e, kind = kind, pos = from, vel = vel, mult = mult, g = g, r = r, life = life, color = c, fx = new Fx.Shot(kind, from, c, scale) }; p.fx.go.transform.rotation = Quaternion.LookRotation(vel); shots.Add(p); return p;
    }
    void EndShot(Proj p, bool impact) { shots.Remove(p); p.fx.Destroy(); if (impact && p.splash > 0) { Fx.Burst("explosion", p.pos, p.color, p.splash / 1.8f); Snd("explosion", p.pos); } else if (impact) Fx.Burst(p.kind switch { "rock" => "stone", "fireball" => "fire", "iceshard" => "ice", "web" => "dust", "planet" => "magic", _ => "spark" }, p.pos, p.color, 1, default, 8); }
    /** A fireball bursts: whoever stands close is burnt, or the enemies when it was sent back. */
    void Splash(Proj p, IHero spare = null)
    {
        if (p.splash <= 0) return; if (p.reflected) { DamageRadius(p.pos, p.splash, .8f, new Blow { knock = 4, kind = "reflect" }); return; } Judge(new Zone { e = p.e, shape = "ball", pos = p.pos, radius = p.splash, mult = p.mult * .6f, heavy = false, knock = p.knock, status = p.status, remote = true }, spare);
    }
    /** A projectile met a hero: sent back, or spent. */
    void Met(Proj p, string r, IHero h)
    {
        if (r == "parried") { p.reflected = true; p.life = 4; p.g = 0; if (h is Friend) p.pos = h.pos.Up(1.2f); var back = p.e.alive ? p.e.pos.Up(p.e.height * .55f) - p.pos : -p.vel; p.vel = back.normalized * Mathf.Max(p.vel.magnitude * 1.4f, 18); p.fx.MoveTo(p.pos); Net.Arm(p.fx.net, null); return; }
        if (r == "hit") p.e.landed = true; Splash(p, h); EndShot(p, true);
    }
    /** A guest's machine: did a projectile on its way from a to b meet the hero? Null when it did not. */
    public string Graze(Foe e, Vector3 a, Vector3 b, float mult, float r, float knock, string status) { var d = b - a; float l = d.magnitude; return l < 1e-5f || !Game.player.alive || Enter(a, d / l, l, Game.player.pos, PR + r, PH) < 0 ? null : Hurt(e, mult, d, false, knock, 0, status); }
    void UpdateShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            if (i >= shots.Count) continue; var p = shots[i]; if (!p.told) { p.told = true; if (!p.passed) Net.Arm(p.fx.net, p.e, p.mult, p.r, p.knock, p.status); } p.life -= dt; p.vel.y -= p.g * dt; if (p.home > 0 && !p.reflected && p.prey is { alive: true }) { var w = p.prey.pos.Up(1) - p.pos; if (w.magnitude < 2.6f) p.home = 0; else p.vel = Vector3.Lerp(p.vel.normalized, w.normalized, p.home * dt).normalized * p.vel.magnitude; } float sp = p.vel.magnitude, step = sp * dt; if (p.life <= 0 || step < 1e-6f) { EndShot(p, false); continue; } var d = p.vel / sp; var h = Ph.Ray(p.pos, d, step + p.r); float travel = h.any ? Mathf.Clamp(h.dist - p.r, 0, step) : step; bool stop = h.any;
            if (!p.reflected && !p.passed)
            {
                P = Game.player; float t = p.missed || !Up ? -1 : Enter(p.pos, d, travel, P.pos, PR + p.r, PH); if (t >= 0)
                {
                    p.pos += d * t; var r = Hurt(p.e, p.mult, p.vel, false, p.knock, 0, p.status); if (!shots.Contains(p)) continue; // the blow killed the hero and everything was cleared
                    if (r == "dodged") { p.missed = true; travel -= t; } else { Met(p, r, P); continue; }
                }
            }
            else if (p.reflected) { Foe hit = null; foreach (var e in list) if (e.alive && !e.OutOfReach && Enter(p.pos, d, travel, e.Near(p.pos, out float er).Y(e.pos.y), er + p.r + .1f, e.height) >= 0) { hit = e; break; } if (hit != null) { Splash(p); Damage(hit, 1.6f, new Blow { knock = 5, dir = d, kind = "reflect", stagger = 60 }); if (shots.Contains(p)) EndShot(p, true); continue; } }
            p.pos += d * travel; float gy = Ph.HeightAt(p.pos.x, p.pos.z); if (p.pos.y < gy + .03f) { p.pos.y = gy + .05f; stop = true; } if (stop) { Splash(p); if (shots.Contains(p)) EndShot(p, true); } else p.fx.MoveTo(p.pos);
        }
    }
    /** How far along a segment it enters an upright cylinder, or -1. */
    static float Enter(Vector3 o, Vector3 d, float len, Vector3 feet, float r, float h)
    {
        float dx = o.x - feet.x, dz = o.z - feet.z, A = d.x * d.x + d.z * d.z, B = dx * d.x + dz * d.z, C = dx * dx + dz * dz - r * r, t = 0; if (C > 0) { if (A < 1e-8f) return -1; float D = B * B - A * C; if (D < 0) return -1; t = (-B - Mathf.Sqrt(D)) / A; if (t < 0 || t > len) return -1; }
        float y = o.y + d.y * t; if (y >= feet.y - .15f && y <= feet.y + h + .15f) return t; if (d.y < -.2f && y > feet.y + h) { float t2 = (feet.y + h - o.y) / d.y; if (t2 > len || t2 < t) return -1; float ex = dx + d.x * t2, ez = dz + d.z * t2; return ex * ex + ez * ez <= r * r ? t2 : -1; } return -1;
    }

    // ---------------------------------------------------------------- walking
    bool InBounds(Foe e, float x, float z) { var b = level.Edge(x); if (x < b.x + .5f || x > b.y - .5f || z < b.z + .5f || z > b.w - .5f) return false; return !e.isBoss && !e.summoned || U.Flat(new Vector3(x, 0, z), level.arena) < level.arenaRadius - e.radius * .8f; }
    /** Looks ahead for ledges, cliffs and the edge of the arena. */
    bool Safe(Foe e, float nx, float nz, float dist) { float y = e.pos.y - (e.body.flying ? e.def.hover : 0); int n = Mathf.CeilToInt(dist / .4f); for (int i = 1; i <= n; i++) { float d = Mathf.Min(dist, i * .4f), x = e.pos.x + nx * d, z = e.pos.z + nz * d; if (!InBounds(e, x, z)) return false; float g = Gy(x, z, y + .55f); if (y - g > .8f || g - y > .75f || level.Deadly(new Vector3(x, g + .05f, z))) return false; y = g; } return true; }
    bool Clear(Foe e, float nx, float nz, float dist) { if (!Safe(e, nx, nz, dist)) return false; for (int s = -1; s <= 1; s += 2) { float x = e.pos.x + (nx * .64f + nz * s * .77f) * .7f, z = e.pos.z + (nz * .64f - nx * s * .77f) * .7f; if (e.pos.y - Gy(x, z, e.pos.y + .55f) > 1.05f + (e.body.flying ? e.def.hover : 0)) return false; } return true; }
    static readonly float[] Try = { 0, .6f, 1.2f, 1.9f };
    bool Steer(Foe e, float dx, float dz, float speed, float dt)
    {
        if (dx * dx + dz * dz < 1e-8f || speed <= 0) { Halt(e, dt); return false; } if (e.chillT > 0) speed *= e.isBoss ? .75f : .5f; float b = Mathf.Atan2(dx, dz), look = e.radius + .7f + speed * .06f, ang = 0; if (e.detourT > 0) e.detourT -= dt; else e.detour = 0; bool ok = false;
        if (e.detour != 0 && Clear(e, Mathf.Sin(b + e.detour), Mathf.Cos(b + e.detour), look)) { ang = e.detour; ok = true; } for (int k = 0; k < 4 && !ok; k++) for (int j = 0; j < (k > 0 ? 2 : 1); j++) { float o = Try[k] * (j == 0 ? e.side : -e.side); if (Clear(e, Mathf.Sin(b + o), Mathf.Cos(b + o), look)) { ang = o; ok = true; if (k > 0) { e.detour = o; e.detourT = .35f; } break; } }
        if (!ok) { Halt(e, dt); e.blocked += dt; return false; } if (e.body.hitWall && e.speed < speed * .45f && e.detourT <= 0) { e.side = -e.side; e.detour = 1.25f * e.side; e.detourT = .8f; e.blocked += .5f; } // pressed against something: slide sideways
        var v = U.Dir(b + ang) * speed; e.mv.x = U.Damp(e.mv.x, v.x, 9, dt); e.mv.z = U.Damp(e.mv.z, v.z, 9, dt); if (ang == 0) e.blocked = Mathf.Max(0, e.blocked - dt * .5f); return true;
    }
    static void Halt(Foe e, float dt, float k = 12) => e.mv *= Mathf.Exp(-k * dt); static void Face(Foe e, float yaw, float dt, float rate = 9) => e.yaw = U.DampAngle(e.yaw, yaw, rate, dt); static void FaceHero(Foe e, float dt, float rate = 9) => Face(e, U.Yaw(P.pos - e.pos), dt, rate);
    void Physics(Foe e, float dt)
    {
        bool air = e.atk is { air: true }; float s = e.mv.Y(0).magnitude; if (!air && s > .1f && e.body.onGround && !Clear(e, e.mv.x / s, e.mv.z / s, e.radius * .5f + .35f + s * dt)) e.mv = Vector3.zero; ref var v = ref e.body.vel; v.x = e.mv.x + e.kb.x; v.z = e.mv.z + e.kb.z;
        if (e.alive && !e.isBoss)
        {
            foreach (var o in list) { if (o == e || !o.alive || o.asleep) continue; float dx = e.pos.x - o.pos.x, dz = e.pos.z - o.pos.z, m = e.radius + o.radius + .35f, q = dx * dx + dz * dz; if (q >= m * m || Mathf.Abs(e.pos.y - o.pos.y) > 2.5f) continue; float d = Mathf.Sqrt(q) + .01f, f = (m - d) * 9 / d, sx = (q > 0 ? dx : e.side * .01f) * f, sz = (q > 0 ? dz : .01f) * f, sl = Mathf.Sqrt(sx * sx + sz * sz); if (sl > .01f && (air || Clear(e, sx / sl, sz / sl, e.radius + .4f))) { v.x += sx; v.z += sz; } }
            if (e.body.flying) { e.bob += dt * 2.4f; v.y = Mathf.Clamp((Gy(e.pos.x, e.pos.z, e.pos.y + .5f) + e.def.hover + Mathf.Sin(e.bob) * .18f - e.pos.y) * 4, -5, 5); }
            if (Up && Mathf.Abs(P.pos.y - e.pos.y) < Mathf.Max(e.height, 1.5f)) { float dx = e.pos.x - P.pos.x, dz = e.pos.z - P.pos.z, m = e.radius + PR, d = Mathf.Sqrt(dx * dx + dz * dz) + .01f; if (d < m) { v.x += dx / d * (m - d) * 9; v.z += dz / d * (m - d) * 9; } }
        }
        Ph.Move(e.body, dt); e.kb *= Mathf.Exp(-(e.body.onGround || e.body.flying ? 6 : 1.5f) * dt); if (e.isBoss) { var d = (e.pos - level.arena).Y(0); float m = level.arenaRadius - e.radius * .8f; if (d.magnitude > m) e.pos = (level.arena + d.normalized * m).Y(e.pos.y); }
        float sp = U.Flat(e.pos, e.prev) / Mathf.Max(dt, 1e-4f); e.speed = U.Damp(e.speed, Mathf.Min(sp, 16), 12, dt); e.prev = e.pos; if (e.alive && (e.pos.y < level.killY || e.body.onGround && level.Deadly(e.pos))) { if (e.isBoss) HardReset(e); else Die(e); }
    }
    /** Where it looks: at its prey, on a friend's machine at the nearest hero. */
    static Vector3? Eyes(Foe e) { var h = e.prey; if (Net.Client || h == null) { h = null; float bd = 1e9f; foreach (var x in Game.heroes) { float d = (x.pos - e.pos).sqrMagnitude; if (x.alive && d < bd) { bd = d; h = x; } } } return h?.pos.Up(1.5f); }
    /** The body follows the mind: turns take a moment, speed tips it forward, curves tip it inward, a rush bounds. Hits never read these. */
    void Sway(Foe e, float dt)
    {
        var a = e.atk; bool rush = a != null && (a.rush || a.dash > 0), air = a is { air: true }; float vx = e.mv.x, vz = e.mv.z, size = Mathf.Min(1, e.height / (e.radius * 4)) * (e.def.beast ? .5f : 1), want = e.yaw; if (a == null && vx * vx + vz * vz > 1 && e.state != "stagger") { float off = U.Wrap(Mathf.Atan2(vx, vz) - e.yaw); if (e.def.beast) want += off; else if (Mathf.Abs(off) < 2.2f) want += Mathf.Clamp(off, -.75f, .75f); } // feet go where the body goes
        e.model.motion.look = e.state is "idle" or "dormant" or "return" ? null : Eyes(e); float y0 = e.vyaw; e.vyaw = U.DampAngle(y0, want, e.isBoss ? 10 : 13, dt); float turn = Mathf.Clamp(U.Wrap(e.vyaw - y0) / dt, -5, 5), f = vx * Mathf.Sin(e.vyaw) + vz * Mathf.Cos(e.vyaw), acc = Mathf.Clamp((f - e.fwd) / dt, -40, 40); e.fwd = f;
        float lean = (air ? 0 : Mathf.Clamp(f * .013f + acc * .003f, -.14f, .2f)) + (rush ? .1f : 0) - Mathf.Min(1, a?.wind ?? 0) * .13f; e.lean = U.Damp(e.lean, lean * size, 9, dt); e.bank = U.Damp(e.bank, Mathf.Clamp(-turn * (.02f + Mathf.Abs(f) * .006f), -.2f, .2f) * size, 7, dt);
        if (rush && e.body.onGround) { e.step += dt * (e.isBoss ? 9 : 13); e.hop = Mathf.Abs(Mathf.Sin(e.step)) * Mathf.Min(.3f, e.height * .06f); if ((e.stepT -= dt) <= 0) { e.stepT = .09f; Fx.Burst("dust", e.pos, null, e.isBoss ? 1.6f : .8f, default, e.isBoss ? 8 : 4); } } else { e.step = 0; e.hop = U.Damp(e.hop, 0, 14, dt); }
    }

    // ---------------------------------------------------------------- ordinary attacks
    void StrikeMelee(Foe e, Attack d) { if (d.fx != null) Fx.Burst(d.fx, (e.pos + U.Dir(e.yaw)).Up(.4f), null, 1.2f); Judge(new Zone { e = e, pos = e.pos, shape = "arc", radius = d.reach, angle = d.arc, mult = d.mult, heavy = d.heavy, knock = d.knock, status = d.status }); }
    void StartAttack(Foe e, Attack d)
    {
        float S = d.dur * .5f; Anim(e, d.action, d.dur); attackGap = .3f;
        if (d.kind == "melee") Begin(e, d, d.dur, (a, dt) => { if (d.lunge > 0 && a.t > S * .55f && a.t < S) e.mv = U.Dir(e.yaw) * (ToHero(e, out _) > e.radius + PR + .5f ? d.lunge : 0); else if (a.t >= S) e.mv *= .8f; }, (S, _ => StrikeMelee(e, d)));
        else if (d.kind == "leap") Begin(e, d, d.dur, (a, dt) => { if (a.air) { if (a.t > S && (e.body.onGround || a.t > d.dur * .85f)) { a.air = false; e.mv *= .12f; } } else if (a.t > d.dur * .2f) Halt(e, dt, 10); },
            (d.dur * .2f, a => { float T = d.dur * .36f, dist = Mathf.Clamp(ToHero(e, out var n) - e.radius - .5f, 0, d.max); e.yaw = U.Yaw(n); while (dist > .5f && !Safe(e, n.x, n.z, dist + .6f)) dist -= 1; a.turn = false; if (dist <= .5f) return; a.air = true; e.mv = n * (dist / T); e.body.vel.y = Phys.Gravity * T * .5f; e.body.onGround = false; }), (S, _ => StrikeMelee(e, d)));
        else if (d.kind == "shoot") Begin(e, d, d.dur, null, (S, _ => { if (!Up) return; var from = Muzzle(e); var v = Aim(from, d.speed, d.gravity, .75f); for (int i = 0; i < d.count; i++) { var p = Shoot(e, d.proj, from, d.count > 1 ? Quaternion.Euler(0, (i - (d.count - 1) / 2f) * d.spread * Mathf.Rad2Deg, 0) * v : v, d.mult, d.gravity, .18f, d.scale, 5, d.color); p.splash = d.splash; p.home = d.home; p.prey = P; p.status = d.status; } Snd(d.proj switch { "iceshard" => "ice_cast", "fireball" => "fire_cast", _ => "arrow_shoot" }, e.pos); }));
        else if (d.kind == "slam") { var a = Begin(e, d, d.dur); a.turn = false; float l = ToHero(e, out var n); e.yaw = U.Yaw(n); Lay(new Zone { e = e, pos = e.pos + n * Mathf.Min(d.ahead, Mathf.Max(l, e.radius + .4f)), radius = d.radius, delay = S, mult = d.mult, knock = d.knock, heavy = d.heavy, atk = a, big = true, shake = .2f, color = d.color ?? default }); }
        else StartCharge(e, d, e.radius + .35f);
    }
    /** Winds up behind a line on the ground, then rushes until a wall, a ledge, the end of the line or the hero stops it. */
    void StartCharge(Foe e, Attack d, float half)
    {
        float S = d.dur * .5f; ToHero(e, out var n); float len = d.length > 0 ? d.length : d.max + 2; while (len > 1 && !Safe(e, n.x, n.z, len)) len -= 1; e.yaw = U.Yaw(n); float T = S + len / d.speed + .12f;
        var a = Begin(e, d, T + .45f, (at, dt) =>
        {
            if (!at.rush) { float k = at.t / S; at.wind = at.end ? 0 : Mathf.Sin(Mathf.Min(1, k) * Mathf.PI * .5f); if (!at.end && k > .15f && k < .8f) e.mv = n * -1.1f; else Halt(e, dt, at.end ? 7 : 12); return; } if (at.t > T || at.end) { at.rush = false; at.end = true; Halt(e, dt); return; } // gathers itself backwards, skids to a halt afterwards
            if (!Safe(e, n.x, n.z, e.radius + .4f + d.speed * dt) || e.body.hitWall && at.t > S + .1f) { at.end = true; e.mv = Vector3.zero; d.crash?.Invoke(e, at); return; } at.wind = 0; e.mv = n * (d.speed * Mathf.Min(1, .25f + (at.t - S) / .24f * .75f));
            if (!at.hit) { var r = Ram(e, half, d.mult, d.heavy, d.knock); Pick(e); if (r != null) { at.hit = true; Rammed(e, r); } }
        }, (S, at => { at.rush = true; Net.Rush(e, half, d.mult, d.heavy, d.knock); Snd(e.def.growl, e.pos); }));
        a.turn = false; a.tele = Fx.Line(e.pos.Y(Gy(e.pos.x, e.pos.z, e.pos.y + .5f)), e.yaw, len + 1, half * 2, S, e.def.tele);
    }
    /** Does a rushing enemy run into the hero of this machine? Null when it does not. */
    string Ram(Foe e, float half, float mult, bool heavy, float knock) { P = Game.player; return !Up || ToHero(e, out var h) >= half + PR + .5f || Vector3.Dot(h, U.Dir(e.yaw)) <= -.2f || Mathf.Abs(P.pos.y - e.pos.y) >= Mathf.Max(2, e.height * .7f) ? null : Hurt(e, mult, default, heavy, knock); }
    void Rammed(Foe e, string r) { if (r == "dodged" || e.atk is not { rush: true } a) return; if (r == "hit") e.landed = true; if (r == "parried" || !e.isBoss) a.end = true; if (r == "parried") Parried(e); }
    /** Seconds until the next strike of a boss with tempo: fast and slow come at random, and a strike that lands always changes the pace. */
    static float Beat(Foe e) { bool q = e.landed || e.same > 1 ? !e.quick : U.Chance(.5f); e.same = q == e.quick ? e.same + 1 : 0; e.quick = q; e.landed = false; return (q ? Rnd(.42f, .56f) : Rnd(1, 1.5f)) * e.def.haste; }
    /** n strikes in an uneven rhythm. hit(i, d) starts strike i, which lands after d seconds, and says how long it takes. */
    Move Strikes(Foe e, Attack def, int n, Func<int, float, Move, float> hit, Action<Move, float> tick = null)
    {
        var a = Begin(e, def, 1e9f, (at, dt) => { if (tick != null) tick(at, dt); else Halt(e, dt); if ((at.gap -= dt) > 0) return; if (at.s >= n) { at.dur = at.t; return; } float d = at.s > 0 ? Beat(e) : Rnd(.65f, .85f); at.gap = hit(at.s++, d, at) + .1f; }); a.turn = false; e.cds[def.name] = time + def.cd + n; return a;
    }
    void RunAttack(Foe e, float dt)
    {
        var a = e.atk; if (a == null) { Set(e, e.isBoss ? "fight" : "chase"); return; } a.t += dt; if (a.turn && a.t < (a.def.dur > 0 ? a.def.dur : 1) * .36f && Up) FaceHero(e, dt, e.isBoss ? 5 : 10); if (a.tick == null) Halt(e, dt); else a.tick(a, dt); while (e.atk == a && a.i < a.cues.Count && a.t >= a.cues[a.i].t) a.cues[a.i++].fn(a); if (e.atk != a || a.t < a.dur) return;
        e.atk = null; e.mv *= .3f; if (e.isBoss) { e.body.flying = false; ClearProps(true); } e.sink = 0; float rec = a.def.recover >= 0 ? a.def.recover : e.isBoss ? 1.2f : Rnd(.35f, .6f); if (e.def.tempo) rec *= Beat(e) < .6f ? .35f : 1.3f; Set(e, "recover", rec); e.cool = Rnd(e.def.coolA, e.def.coolB);
    }
    T Weighted<T>(IEnumerable<(T item, float w)> from) { var l = new List<(T item, float w)>(from); float sum = 0; foreach (var x in l) sum += x.w; float r = Random.value * sum; foreach (var x in l) if ((r -= x.w) <= 0) return x.item; return default; }
    bool OnCd(Foe e, string n) => e.cds.TryGetValue(n, out float t) && t > time;
    bool TryAttack(Foe e, float d, float dy)
    {
        if (e.cool > 0 || attackGap > 0) return false; if (e.plan == null || time > e.planT || d < e.plan.min) { IEnumerable<(Attack, float)> Fit() { foreach (var x in e.def.attacks) if (d >= x.min && d <= x.max + e.radius + 2 && !OnCd(e, x.name)) yield return (x, x.w * (e.last == x.name ? .5f : 1)); } e.plan = Weighted(Fit()); e.planT = time + 1.6f; } // settles on one attack, then closes in for it
        var a = e.plan; if (a == null || d > a.max + e.radius || !e.los || !a.ranged && Mathf.Abs(dy) > 1.7f + e.def.hover) return false; if (a.kind is "leap" or "charge") { ToHero(e, out var n); if (!Safe(e, n.x, n.z, Mathf.Max(1, d - 1))) return false; } string k = a.ranged ? "ranged" : "melee"; if (Tokens(k) >= Room(a.ranged)) return false; e.token = k; e.plan = null; if (e.brood) SpitBrood(e); else StartAttack(e, a); return true;
    }

    // ---------------------------------------------------------------- the mind of an ordinary enemy
    void Alert(Foe e) { if (!e.alive || e.isBoss || e.state is not ("idle" or "return")) return; Set(e, "notice", Rnd(.45f, .7f)); Anim(e, "roar", .8f); Snd("enemy_attack", e.pos, .6f); e.blocked = 0; }
    void AlertNear(Foe e) { foreach (var o in list) if (o != e && !o.isBoss && o.state == "idle" && Vector3.Distance(o.pos, e.pos) < 10) Alert(o); }
    /** What eats a doomed boss, hidden until its scene wants it. */
    public Foe Heir(Foe e) { var h = Make(e.def.heir, level.arena, e.level + 1, 0, false, e.yaw); h.home = e.home; h.hidden = h.active = true; Set(h, "intro", 2.4f); h.pos = h.prev = e.pos; h.Settle(); h.model.Show(false); return h; }
    /** The old boss is gone, without loot or death cry; h is the boss now. */
    public void Succeed(Foe e, Foe h) { ClearHazards(); boss = h; h.hidden = false; Learn(h.type); Remove(e); }
    void Think(Foe e, float dt)
    {
        var p = P.pos; var def = e.def; float dx = p.x - e.pos.x, dz = p.z - e.pos.z, d = Mathf.Sqrt(dx * dx + dz * dz), dy = p.y - e.pos.y, homeD = U.Flat(e.pos, e.home); bool keep = def.keepB > 0; e.t += dt; e.cool -= dt; e.blinkT -= dt; if ((e.losT -= dt) <= 0) { e.losT = .22f; e.los = d < def.sight * 2 && Ph.Sees(e.pos.Up(e.height * .8f), p.Up(1.4f)); }
        if (e.state is "chase" or "circle" or "recover" or "notice" && (!Up || !e.summoned && homeD > Leash || d > def.sight * 2 || e.blocked > 6)) { e.token = null; Set(e, "return"); e.blocked = 0; }
        switch (e.state)
        {
            case "spawning": Halt(e, dt); if (Up) FaceHero(e, dt); if (e.t > e.stateDur) Set(e, "chase"); break;
            case "idle":
                if (Up && calmAt == null && d < def.sight && Mathf.Abs(dy) < 9 && e.los && (Mathf.Abs(U.Wrap(Mathf.Atan2(dx, dz) - e.yaw)) < 1.25f || d < def.sight * .5f)) { Alert(e); AlertNear(e); break; } float wx = e.wander.x - e.pos.x, wz = e.wander.z - e.pos.z; bool far = wx * wx + wz * wz > .25f;
                if (far && e.wanderT > -6 && Steer(e, wx, wz, def.walk, dt)) { Face(e, U.Yaw(e.mv), dt, 5); e.wanderT -= dt; if (e.wanderT <= -6) e.wander = e.pos; }
                else { Halt(e, dt); if (far) e.wander = e.pos; if (e.wanderT < 0) e.wanderT = Rnd(1.5f, 5); if ((e.wanderT -= dt) <= 0) { e.wanderT = 0; float r = Mathf.Sqrt(Random.value) * e.patrol; if (r > .7f) e.wander = e.home + U.Dir(Rnd(0, U.Tau)) * r; else e.wanderT = Rnd(1.5f, 5); } } break;
            case "notice": Halt(e, dt); FaceHero(e, dt); if (e.t > e.stateDur) Set(e, "chase"); break;
            case "chase":
                if (TryAttack(e, d, dy)) break; if (def.blink && d < 4.5f && e.blinkT <= 0 && Blink(e)) break; if (keep) { if (d < def.keepA && Steer(e, -dx, -dz, def.run * .8f, dt)) { FaceHero(e, dt); break; } if (d <= def.keepB && e.los) { Set(e, "circle", Rnd(1.2f, 2.6f)); break; } } else if (d < def.circle && (e.cool > 0 || Tokens("melee") >= Room(false))) { Set(e, "circle", Rnd(.8f, 2)); e.side = U.Chance(.5f) ? -1 : 1; break; }
                if (!keep && d < e.radius + PR + .45f) { Halt(e, dt); FaceHero(e, dt); break; } if (Steer(e, dx, dz, def.run, dt) && e.detour != 0) Face(e, U.Yaw(e.mv), dt, 7); else FaceHero(e, dt); break;
            case "circle":
                if (TryAttack(e, d, dy)) break; if (def.blink && d < 4 && e.blinkT <= 0 && Blink(e)) break; float R = keep ? (def.keepA + def.keepB) / 2 : def.circle, k = Mathf.Clamp((d - R) / 2, -1, 1), l = Mathf.Max(d, .01f); if (!Steer(e, dx / l * k - dz / l * e.side, dz / l * k + dx / l * e.side, def.run * def.circleSpeed, dt)) e.side = -e.side; FaceHero(e, dt); if (e.t > e.stateDur || d > R + (keep ? 8 : 3.5f) || keep && !e.los) { if (U.Chance(.4f)) e.side = -e.side; Set(e, "chase"); } break;
            case "attack": RunAttack(e, dt); break;
            case "recover": Halt(e, dt); if (e.t > .2f) FaceHero(e, dt, 5); if (e.t > e.stateDur) { e.token = null; Set(e, "chase"); } break;
            case "stagger": Halt(e, dt); if (e.t > e.stateDur) { e.vulnerable = 1; e.guard = def.shield; e.poise = e.maxPoise; e.cool = Mathf.Max(e.cool, .25f); Set(e, "chase"); } break;
            case "return":
                var h = e.home - e.pos; e.hp = Mathf.Min(e.maxHp, e.hp + e.maxHp * .2f * dt); if (homeD < 1) { Set(e, "idle"); e.wander = e.home; e.hp = e.maxHp; break; } if (Up && d < 7 && homeD < Leash * .6f && e.los && e.t > 1.5f) { Set(e, "chase"); e.blocked = 0; break; }
                Steer(e, h.x, h.z, def.run * .85f, dt); if (e.mv.magnitude > .3f) Face(e, U.Yaw(e.mv), dt, 7); if (e.t > 9 && (d > 22 || !e.los) || e.t > 25) HardReset(e); break;
        }
    }
    /** Slips away to a free spot some metres off. */
    bool Blink(Foe e)
    {
        for (int k = 0; k < 8; k++)
        {
            var to = e.pos + U.Dir(U.Yaw(e.pos - P.pos) + Rnd(-1.4f, 1.4f)) * Rnd(6, 9); to.y = Gy(to.x, to.z, e.pos.y + 1.2f); if (!InBounds(e, to.x, to.z) || Mathf.Abs(to.y - e.pos.y) > 1.5f || level.Deadly(to.Up(.05f)) || U.Flat(to, e.home) > Leash * .8f || !Ph.Sees(e.pos.Up(1), to.Up(1))) continue;
            Fx.Burst("magic", e.pos.Up(1), e.def.color, 1, default, 20); Teleport(e, to); Fx.Burst("magic", to.Up(1), e.def.color, 1, default, 20); Snd("enemy_spawn", to, .7f, 1.3f); e.blinkT = 7; e.cool = Mathf.Min(e.cool, .4f); return true;
        }
        e.blinkT = 1; return false;
    }
    /** A hero dares the enemies around them: for some seconds they fight nobody else. Returns how many heard it. */
    public int Taunt(IHero h, float r, float sec)
    {
        int n = 0; foreach (var e in list) if (e.alive && e.rival == null && !e.hidden && !e.OutOfReach && U.Flat(e.pos, h.pos) < r + e.radius && Mathf.Abs(e.pos.y - h.pos.y) < 8) { n++; if (Net.Client) continue; e.dare = h; e.dareT = time + sec; if (e.atk == null) e.prey = h; if (!e.isBoss && e.state is "idle" or "return" or "notice") { Set(e, "chase"); e.blocked = 0; } }
        if (Net.Client && n > 0) Net.Taunt(r, sec); return n;
    }
    /** Whoever fights goes for one hero for some seconds or a whole attack, then chooses anew: near ones are likelier, but nobody is safe behind a friend. A dare decides for them. */
    void Pick(Foe e)
    {
        bool gone = e.prey is not { alive: true }; if (Game.heroes.Count > 1 && (e.atk == null || gone))
        {
            if (time < e.dareT && e.dare is { alive: true }) { e.prey = e.dare; e.preyT = 0; }
            else if (gone || time > e.preyT) { bool fights = e.state is "chase" or "circle" or "recover" or "fight"; e.prey = Choose(e, fights) ?? e.prey; e.preyT = fights ? time + Rnd(2.5f, 5) : 0; }
        }
        P = Game.heroes.Count > 1 ? e.prey ?? Game.player : Game.player;
    }
    IHero Choose(Foe e, bool any)
    {
        IHero near = null; float bd = 1e9f; foreach (var h in Game.heroes) if (h.alive) { float d = (h.pos - e.pos).sqrMagnitude; if (d < bd) { bd = d; near = h; } }
        float far = e.isBoss ? 60 : e.def.sight * 1.2f; IEnumerable<(IHero, float)> Seen() { foreach (var h in Game.heroes) { float d = Vector3.Distance(h.pos, e.pos); if (h.alive && d < far && Mathf.Abs(h.pos.y - e.pos.y) < 9) yield return (h, (h == e.prey ? .6f : 1) / (6 + d)); } }
        return any ? Weighted(Seen()) ?? near : near;
    }
    /** The hunt's prey: bigger, tougher and marked. */
    public Foe Champion(int spawn) { var e = list.Find(x => x.spawn == spawn && x.alive); if (e != null && !e.champion) { e.champion = true; e.full *= 1.9f; e.maxHp = e.hp = Mathf.Round(e.maxHp * 1.9f); e.height *= 1.3f; e.model.root.localScale *= 1.3f; } return e; }
    /** A chest that was no chest wakes up where it stood. */
    public Foe Mimic(Vector3 p, float yaw, int lvl) { var m = Make("mimic", p, lvl, 2, false, yaw); m.brood = U.Chance(.5f); m.state = "spawning"; m.stateDur = 1; m.cool = .1f; Anim(m, "spawn", 1); Snd("boss_roar", m.pos, .7f, 1.4f); Fx.Shake(.15f, .3f); return m; }
    /** Called up by a hall or a nest: brings no gold and little experience. */
    public Foe QuestFoe(string type, Vector3 p, int lvl) { bool on = Net.rec; Net.rec = Net.Host; var m = Make(type, p, lvl, 3); m.xp = Mathf.RoundToInt(m.xp * .3f); m.gold = m.drops = 0; m.state = "spawning"; m.stateDur = m.cool = .8f; Anim(m, "spawn", .8f); Fx.Burst("magic", m.pos, m.def.color, 1, default, 18); Net.rec = on; return m; }
    static readonly Attack Brood = new() { name = "brood", dur = 1.7f };
    /** Some mimics are mothers: before the first bite three little ones jump out of the mouth. */
    void SpitBrood(Foe e)
    {
        e.brood = false; Anim(e, "cast", 1.7f); Snd("boss_roar", e.pos, .5f, 1.4f); var a = Begin(e, Brood, 1.7f); for (int k = 0; k < 3; k++) { int i = k; a.cues.Add((.7f + i * .16f, _ => { float y = e.yaw + (i - 1) * .75f; var m = Make("mimicling", e.pos + U.Dir(y) * .5f, e.level, 2, false, y); m.gold = m.drops = 0; m.pos = m.pos.Y(e.pos.y + e.height * .55f); m.body.onGround = false; m.body.vel.y = 6.5f; m.kb = U.Dir(y) * 4.5f; m.state = "spawning"; m.stateDur = .95f; m.cool = .3f + i * .25f; Anim(m, "attack2", .9f); m.Sync(); Fx.Burst("magic", e.Mid, U.Hex(0xffb030), 1, default, 14); Snd("jump", e.pos); })); }
    }

    // ---------------------------------------------------------------- the Moss King
    Vector3 InArena(Foe e, Vector3 p, float pad = 1) { var d = (p - level.arena).Y(0); float m = level.arenaRadius - pad; return d.magnitude > m ? (level.arena + d.normalized * m).Y(p.y) : p; }
    Vector3 Lead(float s) => P.pos + P.vel.Y(0) * s; int Live() { int n = 0; foreach (var o in list) if (o.summoned && o.alive) n++; return n; }
    /** Throws something in an arc onto a marked circle. */
    void Lob(Foe e, string kind, Vector3 to, float T, float radius, float mult, Color? c = null, Action<Zone> strike = null)
    {
        to = InArena(e, to.Y(e.pos.y)); var from = Muzzle(e); float y = Gy(to.x, to.z, e.pos.y + 1.5f); const float g = 16; Shoot(e, kind, from, new Vector3((to.x - from.x) / T, (y - from.y + .5f * g * T * T) / T, (to.z - from.z) / T), 0, g, .35f, 2.2f, T + .05f, c).passed = true; bool rock = kind == "rock"; Lay(new Zone { e = e, pos = to, radius = radius, delay = T, mult = mult, remote = true, big = rock, shake = rock ? .15f : 0, knock = 6, fx = rock ? "stone" : "magic", color = c ?? default, tint = c, strike = strike });
    }
    void Pool(Foe e, Vector3 p, int ticks) => Lay(new Zone { e = e, pos = p, radius = 2.4f, delay = .75f, mult = .3f, remote = true, heavy = false, knock = 0, sound = null, fx = "magic", color = Poison, tint = Poison, strike = z => { if (ticks > 1) Pool(e, z.pos, ticks - 1); } }); static readonly Color Poison = U.Hex(0x6dff3a);
    void Summon(Foe e, int n)
    {
        int live = Live(); for (int i = 0; i < n && live < 3; i++) for (int k = 0; k < 10; k++) { var p = InArena(e, e.pos + U.Dir(Rnd(0, U.Tau)) * Rnd(4, 7), 2); p.y = Gy(p.x, p.z, e.pos.y + 1); if (Mathf.Abs(p.y - e.pos.y) > 1.2f) continue; Hatch(e, p); live++; break; }
    }
    void Hatch(Foe e, Vector3 p) { var m = Make(e.def.adds, p, Mathf.Max(1, e.level - 1), 3, true); m.full *= .7f; m.maxHp = m.hp = Mathf.Round(m.maxHp * .7f); m.xp = Mathf.RoundToInt(m.xp * .4f); m.gold = 0; m.state = "spawning"; m.stateDur = 1.1f; m.cool = 1.2f; Anim(m, "spawn", 1); Fx.Burst("magic", m.pos, e.def.color, 1, default, 18); Snd("enemy_spawn", m.pos); }
    Attack[] MossKing() => new[]
    {
        new Attack { name = "swings", max = 5.5f, dur = 1.4f, recover = .8f, w = 7, run = (e, def) => { int n = e.phase > 1 ? 3 : 2; const float gap = .95f; var a = Begin(e, def, n * gap + .35f, (at, dt) => { if (at.t % gap < .5f && at.t < n * gap && Up && ToHero(e, out _) > e.radius + 1.6f) e.mv = U.Dir(e.yaw) * 4.5f; else Halt(e, dt); }); a.turn = false; for (int k = 0; k < n; k++) { int i = k; a.cues.Add((i * gap, _ => { TurnNow(e); Anim(e, i % 2 == 1 ? "attack2" : "attack1", 1.1f); Lay(new Zone { e = e, pos = e.pos, shape = "cone", radius = 5.2f, angle = 120 * Deg, yaw = e.yaw, delay = .55f, mult = i == 2 ? .85f : .6f, atk = a, heavy = false, knock = i == 2 ? 7 : 3, sound = "swing_heavy" }); })); } } }, // plain fists, left and right, stepping in as he swings
        new Attack { name = "fistfall", max = 5.72f, dur = 2, recover = 1.3f, w = 3, run = (e, def) => { TurnNow(e); Anim(e, "slam", 2); var a = Begin(e, def, 2.1f); a.turn = false; Lay(new Zone { e = e, pos = e.pos + U.Dir(e.yaw) * 3, radius = 3.4f, delay = 1, mult = 1.3f, atk = a, big = true, shake = .4f, strike = z => { if (e.phase > 1) Wave(e, z.pos, 14, .7f); } }); } },
        new Attack { name = "rootsweep", max = 5.4f, dur = 1.8f, recover = 1, w = 3, run = (e, def) => { TurnNow(e); Anim(e, "attack1", 1.8f); var a = Begin(e, def, 1.85f); a.turn = false; Lay(new Zone { e = e, pos = e.pos, shape = "cone", radius = 6, angle = 165 * Deg, yaw = e.yaw, delay = .9f, mult = 1.05f, atk = a, knock = 8, shake = .15f, sound = "swing_heavy" }); } },
        new Attack { name = "boulders", min = 2.5f, max = 40, dur = 1.8f, recover = 1, w = 3, cd = 4, run = (e, def) => { int n = e.phase; var a = Begin(e, def, 1.4f + n * .7f); for (int i = 0; i < n; i++) { float d = i > 0 ? 1 : 1.9f; a.cues.Add((i * .55f + (i > 0 ? .45f : 0), _ => Anim(e, "cast", d))); a.cues.Add((.95f + i, _ => { if (Up) { Lob(e, "rock", Lead(.5f), 1, 2.6f, 1.1f); Snd("swing_heavy", e.pos); } })); } a.cues.Sort((x, y) => x.t.CompareTo(y.t)); } },
        new Attack { name = "stampede", action = "charge", min = 3.5f, max = 20, dur = 1.9f, speed = 13, mult = 1.3f, knock = 12, heavy = true, recover = 1.4f, w = 3, cd = 8, run = (e, def) => { Anim(e, "charge", 1.9f); def.recover = 1.4f; def.length = level.arenaRadius * 1.6f; StartCharge(e, def, e.radius * .9f + .3f); }, crash = (e, at) => { Fx.Shake(.5f, .4f); Fx.Burst("stone", e.pos, null, 2, default, 30); Snd("stone_crumble", e.pos); at.def.recover = 2.6f; Anim(e, "stagger", 2.4f); at.dur = at.t + .1f; } },
        new Attack { name = "quake", max = 18, dur = 1.4f, recover = 1.2f, w = 2, cd = 9, run = (e, def) => { int n = e.phase > 2 ? 3 : 2; var a = Begin(e, def, (n - 1) * 1.15f + 1.4f); for (int i = 0; i < n; i++) { float t = i * 1.15f; a.cues.Add((t, m => { Anim(e, "slam", 1.4f); m.tele = Fx.Circle(e.pos, 2.6f, .7f, e.def.tele); })); a.cues.Add((t + .7f, _ => { Fx.Shake(.35f, .3f); Fx.Burst("slam", e.pos, e.def.color, 1.8f, default, 24); Snd("slam", e.pos); Wave(e, e.pos, level.arenaRadius * 1.3f, .8f); })); } a.cues.Sort((x, y) => x.t.CompareTo(y.t)); } },
        new Attack { name = "rootchase", min = 3, max = 40, dur = 1.6f, recover = 1, w = 5, cd = 8, run = (e, def) => { TurnNow(e); Anim(e, "slam", 1.4f); int n = 9 + e.phase * 2; var at = e.pos + U.Dir(e.yaw) * 1.5f; float yaw = e.yaw; var chase = new Chase(); var a = Begin(e, def, .9f + n * .24f); for (int k = 0; k < n; k++) { int i = k; a.cues.Add((.6f + i * .24f, _ => { if (chase.caught) return; if (Up) yaw += Mathf.Clamp(U.Wrap(U.Yaw(P.pos - at) - yaw), -.5f, .5f); at = InArena(e, at + U.Dir(yaw) * 1.7f, .5f); Lay(new Zone { e = e, pos = at, radius = 1.5f, delay = .6f, mult = .75f, remote = true, heavy = false, knock = 0, chase = chase, shake = .08f, spike = 2.4f, sound = i % 3 > 0 ? null : "stone_crumble" }); })); } } }, // roots sprout one after another and hold whoever they catch
        new Attack { name = "spores", min = 2, max = 40, dur = 1.6f, recover = 1, w = 2, cd = 12, run = (e, def) => { Anim(e, "cast", 1.7f); Begin(e, def, 1.7f, null, (.85f, _ => { Snd("fire_cast", e.pos); for (int i = 0; i < 2 + e.phase && Up; i++) Lob(e, "fireball", P.pos + U.Dir(Rnd(0, U.Tau)) * (i > 0 ? Rnd(3, 6) : 0), 1 + i * .12f, 2.4f, .6f, Poison, z => Pool(e, z.pos, 6)); })); } }, // sacs that leave poison on the ground
        new Attack { name = "callraiders", max = 40, dur = 1.8f, recover = .9f, w = 3, cd = 24, phase = 2, when = () => Live() == 0, run = (e, def) => { Anim(e, "roar", 1.8f); Begin(e, def, 1.8f, null, (.9f, _ => { Fx.Shake(.2f, .4f); Snd("boss_roar", e.pos); Summon(e, e.phase > 2 ? 3 : 2); })); } },
    };
    public IEnumerable<string> Attacks => pattern.Keys;
    public void Force(string name) { bool on = Net.rec; Net.rec = Net.Host; Cancel(boss); pattern[name].run(boss, pattern[name]); Net.rec = on; }
    public void StartBoss() { var e = boss; if (e == null || e.active || !e.alive) return; e.active = true; e.away = 0; Set(e, "intro", 2.4f); TurnNow(e); if (Game.I.BossStarts(e)) return; e.hidden = false; Fx.Burst("stone", e.pos, null, 3, default, 50); Fx.Burst("nova", e.pos, e.def.color, 2); Anim(e, "roar", 2.4f); Snd("boss_roar", e.pos); Fx.Shake(.4f, 1.2f); }
    /** Beaten to its knees between two stages; gets up angrier. */
    public void Rise(Foe e) { if (e.state != "downed") return; bool on = Net.rec; Net.rec = Net.Host; e.vulnerable = 1; Set(e, "phase", 2.4f); Anim(e, "spawn", 1.4f); e.roarT = 1.3f; e.poise = e.maxPoise; Game.ui.BossStage(); Game.sound.Phase(); Snd("boss_roar", e.pos, 1, .92f); CheckPhase(e); Net.rec = on; }
    /** The execution takes 7% of the boss's life, whatever the hero wears, and never kills. */
    public void Finish(Foe e) { float n = Mathf.Round(e.maxHp * .07f); if (!Net.Client) e.hp = Mathf.Max(1, e.hp - n); e.model.Flash(); Fx.Number(e.pos.Up(Mathf.Min(e.height, 3.2f) + .6f), n, true); Snd("hit_stone", e.pos); Snd("crit", e.pos, .8f); }
    /** After the timing: the blow lands or it does not, and the boss gets up. */
    public void Settle(Foe e, bool hit) { if (e.state != "downed") return; if (hit) { Finish(e); Fx.Burst("explosion", e.pos.Up(1), null, 3); Fx.Burst("nova", e.pos, null, 2); Fx.Shake(.8f, .7f); } Rise(e); }
    public IEnumerable<Body> Bodies(Body hero) { yield return hero; if (!Net.Client) foreach (var e in list) if (e.alive && !e.asleep) yield return e.body; }
    public Foe Finishable => boss is { state: "downed" } && Game.player.alive && Vector3.Distance(boss.pos, Game.player.pos) < boss.radius + 7 ? boss : null;
    void Prowl(Foe e, float dt, float k = 1) { float d = ToHero(e, out var n), near = e.radius + 2.2f; if (!e.def.beast) FaceHero(e, dt, 5); else if (e.mv.magnitude > .8f) Face(e, U.Yaw(e.mv), dt, 8); if (d > near + 1.5f) { Steer(e, n.x, n.z, (d > 5.5f ? e.def.run : e.def.walk) * k, dt); return; } float inward = Mathf.Clamp((d - near) / 1.5f, -1, 1); if (!Steer(e, n.x * inward - n.z * e.side, n.z * inward + n.x * e.side, e.def.walk * .75f * k, dt)) e.side = -e.side; }
    /** Does this hero stand inside the ring, where the fight begins? */
    /** Has a friend gone into the arena? */ public bool Entered => Game.heroes.Exists(h => h != (IHero)Game.player && h.alive && U.Flat(h.pos, level.arena) < level.arenaRadius - 1 && Mathf.Abs(h.pos.y - level.arena.y) < 8);
    bool Ready(IHero h) => h.alive && !h.Climbing && h.onGround && U.Flat(h.pos, level.arena) < level.arenaRadius - 1 && Mathf.Abs(h.pos.y - level.arena.y) < 8;
    /** Friends who are not in the arena yet, while this hero waits there for the boss. */
    public int Missing => boss is { alive: true, state: "dormant" } && Ready(Game.player) ? Game.heroes.FindAll(h => !Ready(h)).Count : 0;
    /** Is a party's boss fight going on around p? */
    public bool Fighting(Vector3 p) => Net.On && Game.heroes.Count > 1 && boss is { alive: true, active: true } && U.Flat(p, level.arena) < level.arenaRadius + 6; float wiped;
    void ThinkBoss(Foe e, float dt)
    {
        var p = P.pos; e.t += dt; if (e.state == "dormant") { Halt(e, dt); if (Game.heroes.TrueForAll(Ready)) StartBoss(); return; }
        if (!Net.On || Game.heroes.Exists(h => h.alive)) wiped = 0; else if ((wiped += dt) > 1.5f) { wiped = 0; GiveUp(); return; } // the whole party is down
        float d = ToHero(e, out _); e.away = U.Flat(p, level.arena) > level.arenaRadius * 1.4f + 4 || Mathf.Abs(p.y - e.home.y) > 14 ? e.away + dt : 0; if (e.away > 7) { GiveUp(); return; } // the hero ran away
        if (e.pendingPhase && e.def.heir != null && e.phase == e.def.thresholds.Length && e.atk is not { air: true }) { e.pendingPhase = false; Cancel(e); ClearHazards(); Set(e, "doomed"); e.vulnerable = 0; Anim(e, "stagger", 3); Game.I.Heir(e); return; } // its last phase belongs to something bigger
        if (e.pendingPhase && e.atk is not { air: true }) { e.pendingPhase = false; e.phase++; Cancel(e); ClearHazards(); Set(e, "downed", DownTime); Anim(e, "die", 1.6f); Snd("boss_roar", e.pos, .7f); Fx.Shake(.5f, .9f); Fx.Burst("parry", e.pos.Up(e.height * .6f), null, 3); Game.ui.Banner("Brought to its knees", "Get close and finish it"); return; }
        switch (e.state)
        {
            case "intro": Halt(e, dt); if (Up) FaceHero(e, dt, 4); if (e.t > e.stateDur) { Set(e, "fight"); e.rest = .4f; } break;
            case "doomed": Halt(e, dt); break;
            case "downed": Halt(e, dt); if (e.t > e.stateDur) Rise(e); break;
            case "phase": Halt(e, dt); if (Up) FaceHero(e, dt, 4); if (e.roarT > 0 && (e.roarT -= dt) <= 0) { Anim(e, "roar", 1.4f); Snd("boss_roar", e.pos); Fx.Shake(.5f, .9f); Fx.Burst("nova", e.pos.Up(1), e.def.color, 2); } if (e.t > e.stateDur) { Set(e, "fight"); e.rest = .3f; e.last = null; } break;
            case "stagger": Halt(e, dt); if (e.t > e.stateDur) { e.vulnerable = 1; e.poise = e.maxPoise; Set(e, "fight"); e.rest = .3f; } break;
            case "attack": RunAttack(e, dt); break;
            case "recover": float T = e.stateDur * (1.27f - .12f * e.phase); if (e.t > T * .55f && Up) Prowl(e, dt, .8f); else Halt(e, dt); if (e.t > T) { Set(e, "fight"); e.rest = !e.def.tempo ? Rnd(.1f, .5f) : e.quick ? .05f : Rnd(.3f, .9f); e.wait = 0; e.stalk = e.def.stalk * Rnd(.6f, 1.4f); if (U.Chance(.5f)) e.side = -e.side; } break; // a short opening to hit back
            default:
                if (!Up) { Halt(e, dt); break; } e.rest -= dt; e.wait += dt; Prowl(e, dt); if (e.rest > 0 || d >= e.radius + 3.5f && e.wait <= e.stalk) break; // closes in first, attacks from afar only when that takes too long
                IEnumerable<(Attack, float)> Fit() { foreach (var a in patterns) if (a.phase <= e.phase && a.name != e.last && !OnCd(e, a.name) && d >= a.min && d <= a.max + e.radius * .5f && (a.when == null || a.when())) yield return (a, a.w * (e.cds.ContainsKey(a.name) ? 1 : 1.8f)); } var pick = Weighted(Fit()); if (pick != null) { e.mv = Vector3.zero; pick.run(e, pick); } break;
        }
    }
    static void CheckPhase(Foe e) { if (e.alive && e.phase <= e.def.thresholds.Length && e.hp / e.maxHp <= e.def.thresholds[e.phase - 1]) e.pendingPhase = true; }

    // ---------------------------------------------------------------- being hit
    void Stagger(Foe e, float dur) { Cancel(e); e.token = null; e.guard = false; Set(e, "stagger", dur); Anim(e, "stagger", dur); e.mv = Vector3.zero; }
    void BreakPoise(Foe e) { if (e.atk is { air: true }) { e.poise = e.maxPoise * .3f; return; } if (!e.isBoss) { Stagger(e, e.def.elite ? 1.25f : .85f); return; } if (!e.active || e.state is "intro" or "phase" or "downed" or "doomed") { e.poise = 1; return; } e.maxPoise *= 1.15f; e.poise = e.maxPoise; e.vulnerable = 1.35f; Stagger(e, 2.6f); Fx.Burst("parry", e.pos.Up(e.height * .6f), null, 2); Fx.Shake(.3f, .3f); }
    static string Flesh(Foe e) => "hit_" + e.def.flesh;
    /** One blow from the hero. Returns what it took, 0 when nothing was hit. */
    public float Damage(Foe e, float mult, Blow o)
    {
        if (e == null || !e.alive || e.hidden || e.OutOfReach || !list.Contains(e)) return 0; if (e.rival != null) return Versus.Strike(e, mult, o); var (raw, crit) = Game.rpg.Damage(mult, o.kind); if (e.chillT > 0) raw *= 1 + Game.rpg.Sum("brittle"); float amount = Game.rpg.FoeMitigate(raw * e.vulnerable, e.armor); var d = (o.dir != default ? o.dir : e.pos - Game.player.pos).Y(0); d = d.sqrMagnitude < 1e-6f ? U.Dir(e.yaw) : d.normalized;
        float poise = o.stagger <= 5 ? o.stagger > 0 ? o.stagger * 60 : 18 * mult : o.stagger; var at = (e.pos - d * (e.radius * .8f)).Up(Mathf.Min(e.height * .6f, 2.2f)); if (e.isBoss && e.state is "intro" or "phase") amount *= .4f; else if (e.isBoss && e.state == "downed") amount *= .01f; // on its knees only the execution counts
        bool blocked = false; if (e.guarding && -Vector3.Dot(d, U.Dir(e.yaw)) > .35f) { if (o.kind is "heavy" or "nova" or "reflect" || poise >= 45) { poise = -1; Fx.Burst("parry", at); Snd("shield_break", at); } else { blocked = true; crit = false; amount *= .12f; poise = 0; o.knock = 1.5f; Fx.Burst("spark", at, null, 1, default, 12); Snd("block", at); } } // a raised shield: only heavy blows get through
        amount = Mathf.Max(1, Mathf.Round(amount)); e.barT = 5; e.model.Flash(); e.model.motion.Jolt(d, blocked ? .4f : crit ? 1.3f : .8f); if (!blocked) Fx.Burst(crit ? "crit" : "hit", at, null, 1, d.Y(.3f)); if (!blocked && Game.rpg.cls.hit is { } own) Fx.Burst(own, at, Game.rpg.cls.color, .8f, d.Y(.3f)); if (!blocked && Flesh(e) == "hit_flesh") Fx.Burst("blood", at, null, .8f, d.Y(.3f), 12); Fx.Number(at.Y(e.pos.y + Mathf.Min(e.height, 3.2f) + .2f), amount, crit);
        if (!blocked) Snd(Flesh(e), at, crit ? 1.1f : .95f); if (crit) Snd("crit", at, .8f); else if (!e.isBoss && U.Chance(.4f)) Snd("enemy_hurt", at, .6f, e.def.elite ? .65f : e.type is "goblin" or "imp" ? 1.25f : 1); Game.sound.Heat(.15f); Game.ui.Target(e); Game.player.Landed(amount); o.dir = d; if (crit && o.kind != "set") Game.rpg.Unleash("ember", e.pos); if (Net.Client) Net.Hit(e, amount, poise, o, blocked); else Take(e, amount, poise, o, blocked, Game.rpg.cls); return amount;
    }
    /** The part of a blow that changes the enemy; with friends only the host does this. poise -1 breaks a shield. */
    public void Take(Foe e, float amount, float poise, Blow o, bool blocked, Rpg.Class by)
    {
        if (!e.alive || e.hidden) return; var d = o.dir; if (Game.heroes.Count > 1) amount = Mathf.Round(amount * Together(e, Array.IndexOf(Rpg.Classes, by), o.kind == "heavy", blocked)); e.hp = Mathf.Max(e.def.heir != null ? 1 : 0, e.hp - amount); e.barT = 5; if (blocked) e.cool = Mathf.Min(e.cool, .35f); if (poise < 0) { e.vulnerable = 1.25f; Stagger(e, 2.2f); poise = 0; }
        if (e.hp <= 0) { e.kb += d * o.knock; Die(e); return; } if (e.isBoss) { if (e.state is "downed" or "doomed") return; CheckPhase(e); e.poise -= poise * .6f; e.poiseT = 4; if (e.poise <= 0 && e.state != "stagger") BreakPoise(e); return; }
        if (e.state is "idle" or "return" or "notice") { Set(e, "chase"); e.blocked = 0; AlertNear(e); } e.kb += d * (o.knock * (e.def.elite ? .45f : 1)); if (e.state != "stagger") { e.poise -= poise; e.poiseT = 3; if (e.poise <= 0) BreakPoise(e); else if (e.atk == null && e.state != "spawning") Anim(e, "hit", .35f); } else if (e.stateDur < 1.5f) Anim(e, "hit", .35f);
    }
    /** Classes help each other: every other class that struck this enemy lately adds 8%, whoever strikes an enemy the Stoneheart holds gains 15%, and a heavy blow shatters what the Starweaver has frozen. */
    float Together(Foe e, int by, bool heavy, bool blocked)
    {
        float k = 1; for (int i = 0; i < 4; i++) if (i != by && time - e.marks[i] < 4) k += .08f; e.marks[by] = time; if (blocked) return 1; if (by != 1 && time < e.dareT) k += .15f;
        if (heavy && by != 2 && e.chillT > 0 && time - e.marks[2] < 6) { k += .5f; e.chillT = 0; Fx.Burst("frost", e.Mid, U.Hex(0x7fd8ff), .4f); Snd("ice_hit", e.pos); bool b = busy; busy = true; Fx.Text(e.pos.Up(Mathf.Min(e.height, 3.2f) + .6f), "Shatter", U.Hex(0x7fd8ff)); busy = b; } return k;
    }
    public void Die(Foe e, bool silent = false)
    {
        if (!e.alive) return; bool on = Net.rec; Net.rec = false; Fall(e, silent); Net.rec = on; } // every machine shows the death by itself
    void Fall(Foe e, bool silent)
    {
        e.alive = false; e.hp = 0; Cancel(e); e.token = null; Set(e, "dead"); e.dead = 0; e.mv = Vector3.zero; for (int i = zones.Count - 1; i >= 0; i--) if (zones[i].e == e) Drop(i); Anim(e, "die", e.isBoss ? 2.4f : 1.1f); Net.Killed(e, silent); if (silent) return;
        if (e.isBoss) { ClearHazards(); foreach (var o in list.ToArray()) if (o.summoned) Die(o, true); Fx.Shake(.6f, 1); Snd("boss_death", e.pos); } else Snd(e.def.death, e.pos, 1, e.type == "goblin" ? 1.2f : 1); Reward(e);
    }
    /** Everyone in the party gets their own share. */
    public void Reward(Foe e)
    {
        var r = Game.rpg; r.Killed(e.pos); if (Practice.On) return; Game.I.Killed(e); r.AddGold(e.gold); if (!e.summoned) for (int k = 0; k < (e.def.mini ? 1 : e.isBoss ? 2 : Mathf.Min(1, e.drops)); k++) { var it = e.isBoss ? r.RollSet(e.level) : r.Roll(e.level, e.def.loot); if (it != null) r.Add(it); } r.AddXp(e.xp); if (e.isBoss) Game.I.BossDied(e);
    }
    void Corpse(Foe e, float dt) { float was = e.dead, t0 = e.isBoss ? 2.4f : 1.5f, T = e.isBoss ? 1.8f : 1.2f; e.dead += dt; if (was < t0 && e.dead >= t0) Fx.Burst("death", e.pos.Up(e.height * .3f), e.def.color, e.isBoss ? 3 : 1); if (e.dead > t0) e.model.Dissolve(Mathf.Clamp01((e.dead - t0) / T)); if (e.dead > t0 + T) Remove(e); }

    /** What an elemental weapon adds: fire burns, ice slows and its finishers freeze, lightning leaps on. */
    public void Afflict(Foe e, string el, float amount, float mult, bool fin)
    {
        if (e.rival != null && el != "lightning") Versus.Mark(e, el == "fire", fin && amount == 0); else if (e.alive && el != "lightning") { if (Net.Client) Net.Status(e, el == "fire", amount, fin); else Status(e, el == "fire", amount, fin); }
        if (el == "fire") Fx.Burst("fire", e.Mid, null, .5f, default, 10);
        else if (el == "ice") Fx.Burst("ice", e.Mid, null, .45f, default, 10);
        else { var near = list.FindAll(o => o != e && o.alive && !o.hidden && Vector3.Distance(o.pos, e.pos) < 7); near.Sort((a, b) => (a.pos - e.pos).sqrMagnitude.CompareTo((b.pos - e.pos).sqrMagnitude)); var from = e.Mid; var hop = from; for (int i = 0; i < near.Count && i < (fin ? 4 : 2); i++) { Bolt(hop, near[i].Mid); hop = near[i].Mid; Damage(near[i], mult * .4f, new Blow { kind = "shock", knock = 1, stagger = .2f }); } if (e.alive) { Bolt(from + new Vector3(Rnd(-1, 1), 4, Rnd(-1, 1)), from); Damage(e, mult * .16f, new Blow { kind = "shock", stagger = .05f }); } }
    }
    public void Status(Foe e, bool fire, float amount, bool fin)
    {
        if (!e.alive) return; if (fire) { e.burnD = Mathf.Max(e.burnT > 0 ? e.burnD : 0, amount * .12f); e.burnT = 3; return; }
        e.chillT = fin ? 3.5f : 2.5f; if (fin && !e.isBoss && e.state != "spawning" && e.atk is not { air: true }) { Stagger(e, e.def.elite ? 1 : 1.8f); Snd("ice_hit", e.pos, .6f); }
    }
    class Spark { public LineRenderer l; public Material m; public float t; } readonly List<Spark> bolts = new(); static readonly Color Volt = U.Hex(0xb9a2ff);
    public void Bolt(Vector3 a, Vector3 b) { if (Net.rec) Net.Bolt(a, b); var s = bolts.Find(x => x.t <= 0); if (s == null) { s = new Spark { m = Fx.Mat("Line") }; s.l = new GameObject("bolt").AddComponent<LineRenderer>(); s.l.sharedMaterial = s.m; s.l.widthMultiplier = .16f; s.l.positionCount = 7; s.l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bolts.Add(s); } float j = Vector3.Distance(a, b) * .1f; for (int i = 0; i < 7; i++) s.l.SetPosition(i, Vector3.Lerp(a, b, i / 6f) + (i is 0 or 6 ? Vector3.zero : Random.insideUnitSphere * j)); s.t = .2f; s.l.enabled = true; bool on = Net.rec; Net.rec = false; Fx.Burst("spark", b, Volt, 1, default, 12); Net.rec = on; }
    void UpdateAfflictions(float dt)
    {
        foreach (var s in bolts) if (s.t > 0) { s.t -= dt; float k = Mathf.Max(0, s.t / .2f); s.m.SetVector("_Col", new Vector4(Volt.r * 3 * k, Volt.g * 3 * k, Volt.b * 3 * k, 3 * k)); if (s.t <= 0) s.l.enabled = false; }
        if (!Net.Client) foreach (var e in list.ToArray())
        {
            if (!e.alive) continue; if (e.chillT > 0) { e.chillT -= dt; if ((e.iceT -= dt) <= 0) { e.iceT = .25f; Fx.Burst("ice", e.Mid, null, .18f, default, 3); } } if (e.burnT <= 0 || e.state is "intro" or "phase" or "downed" or "doomed") continue; e.burnT -= dt; if ((e.burnN -= dt) > 0) continue; e.burnN = .5f; Fx.Burst("fire", e.Mid, null, .4f, default, 7);
            float n = Mathf.Max(1, Mathf.Round(e.burnD)); e.hp = Mathf.Max(e.def.heir != null ? 1 : 0, e.hp - n); e.barT = 5; Fx.Text(e.pos.Up(Mathf.Min(e.height, 3.2f)), n.ToString("0"), new Color(1, .25f, .04f)); if (e.hp <= 0) Die(e); else if (e.isBoss) CheckPhase(e);
        }
    }
    public int DamageArc(Vector3 p, float yaw, float range, float angle, float mult, Blow o)
    {
        Game.world.Smash(p, range, yaw, angle); int n = 0; foreach (var e in list.ToArray())
        {
            if (!e.alive) continue; var q = e.Near(p, out float R); float dx = q.x - p.x, dz = q.z - p.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d - R > range || e.pos.y > p.y + 2.7f || e.pos.y + e.height < p.y - .9f || d > R + .2f && Mathf.Abs(U.Wrap(Mathf.Atan2(dx, dz) - yaw)) > angle / 2 + Mathf.Asin(Mathf.Min(1, R / d)) * .8f) continue;
            if (d - R > .8f && !Ph.Sees(p.Up(1.1f), e.pos.Up(Mathf.Min(1.1f, e.height * .6f)))) continue; o.dir = new Vector3(dx, 0, dz); float a = Damage(e, mult, o); if (a > 0) { n++; if (o.element != null) Afflict(e, o.element, a, mult, o.finisher); }
        }
        return n;
    }
    public void DamageRadius(Vector3 p, float r, float mult, Blow o) { Game.world.Smash(p, r); foreach (var e in list.ToArray()) { if (!e.alive || U.Flat(e.Near(p, out float er), p) - er > r || e.pos.y > p.y + r || e.pos.y + e.height < p.y - r) continue; o.dir = (e.pos - p).Y(0); Damage(e, mult, o); } }

    // ---------------------------------------------------------------- every frame
    /** Something is going on among the enemies right now, at this place: friends feel it too. */
    public bool busy; public Vector3 at; static void Alone(Action fn) { bool on = Net.rec; Net.rec = false; fn(); Net.rec = on; }
    public void Update(float dt) { dt = Mathf.Min(dt, .05f); if (dt <= 0) return; if (Versus.On) { time += dt; Versus.Update(dt); UpdateAfflictions(dt); Bars(dt); return; } if (Net.Client) { Copy(dt); return; } Net.rec = Net.Host; busy = true; Run(dt); busy = Net.rec = false; }

    // ---------------------------------------------------------------- a guest's machine: the enemies only do what the host says
    public void Clear() { ClearHazards(); for (int i = list.Count - 1; i >= 0; i--) Remove(list[i]); }
    /** Everyone is as strong as the party is big, also when somebody comes or goes in the middle of a fight. */
    public void Party() { foreach (var e in list) if (e.alive) { float k = e.hp / e.maxHp; e.maxHp = Mathf.Round(e.full * Game.Crowd(e.isBoss)); e.hp = Mathf.Max(1, Mathf.Round(e.maxHp * k)); } }
    public void Welcome(int id, string type, int lvl, Vector3 p, float yaw, int spawn, bool summoned)
    {
        if (!Kinds.ContainsKey(type) || list.Exists(e => e.id == id)) return; var e = Make(type, p, lvl, 4, summoned, yaw, spawn); e.id = id; e.pos = e.seenFrom = e.seenTo = p; if (e.isBoss) { boss = e; e.state = "dormant"; e.hidden = true; }
    }
    public void Follow(Foe e, Net.Puppet n)
    {
        bool Is(int f) => (n.flags & f) != 0; if (n.hp < e.hp) { e.barT = 5; e.model.Flash(); } e.hp = n.hp; e.maxHp = Mathf.Max(1, n.maxHp); e.phase = n.phase; e.vulnerable = n.vulnerable; e.guard = Is(1); e.guarding = Is(2); e.hidden = Is(8); e.chillT = Is(256) ? 1 : 0; e.asleep = false; e.yaw = n.yaw; e.seenFrom = (n.pos - e.pos).sqrMagnitude > 12 ? n.pos : e.pos; e.seenTo = n.pos; e.seen = 0; e.sinkFrom = e.sink; e.sinkTo = n.sink;
        if (Is(16)) { e.atk ??= new Move(); e.atk.rush = Is(32); e.atk.air = Is(64); e.atk.wind = n.wind; } else e.atk = null; if (Is(128)) Champion(e.spawn);
        if (e.isBoss && Is(4) != e.active) { e.active = Is(4); if (e.active) Game.I.BossStarts(e); else { ClearHazards(); Game.ui.Boss(null); Game.sound.Music(level.music); } }
        if (e.state == n.state) return; if (n.state == "downed") Game.ui.Banner("Brought to its knees", "Get close and finish it"); else if (e.state == "downed") { Game.ui.BossStage(); Game.sound.Phase(); } e.state = n.state; e.t = 0;
    }
    void Copy(float dt)
    {
        time += dt; for (int i = list.Count - 1; i >= 0; i--)
        {
            var e = list[i]; e.model.Show(Vector3.Distance(e.pos, Game.player.pos) < Hide && !e.hidden); if (!e.alive) { Corpse(e, dt); if (list.Contains(e)) { e.Sync(); e.model.Locomotion(0); e.model.Update(dt); } continue; } if (Game.Cut) continue;
            e.seen = Mathf.Min(1, e.seen + dt / Net.Glide); var was = e.pos; e.pos = Vector3.Lerp(e.seenFrom, e.seenTo, e.seen); e.sink = Mathf.Lerp(e.sinkFrom, e.sinkTo, e.seen); var v = (e.pos - was).Y(0) / dt; if (v.magnitude > 30) v = Vector3.zero; e.mv = Vector3.Lerp(v, e.mv, Mathf.Exp(-12 * dt)); e.speed = U.Damp(e.speed, Mathf.Min(v.magnitude, 16), 12, dt); e.body.onGround = e.atk is not { air: true }; if (e.hidden) continue; if (e.ram is { } x && e.atk is { rush: true }) { var r = Ram(e, x.half, x.mult, x.heavy, x.knock); if (r != null) { e.ram = null; Net.Struck(2, e.id, r); } }
            if (e.isBoss) Wrath(e, dt); Sway(e, dt); e.Sync(); e.model.Locomotion(e.atk is { air: true } || e.state == "stagger" ? 0 : e.fwd < -.6f ? -e.speed : e.speed); e.model.Update(dt);
        }
        if (!Game.Cut) { UpdateZones(dt); UpdateRings(dt); UpdateSpikes(dt); UpdateAfflictions(dt); UpdatePuddles(dt); UpdateProps(dt); } Bars(dt);
    }
    void Run(float dt)
    {
        bool cut = Game.Cut; time += dt; attackGap -= dt; if (calmAt != null && time > calmT && Vector3.Distance(calmAt.Value, Game.player.pos) > 5) calmAt = null;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (i >= list.Count) continue; var e = list[i]; at = e.pos; Pick(e); float d = Vector3.Distance(e.pos, P.pos); e.guarding = e.guard && e.atk == null && e.state != "idle"; e.model.Show(Vector3.Distance(e.pos, Game.player.pos) < Hide && !e.hidden); if (!e.alive) { Alone(() => Corpse(e, dt)); if (list.Contains(e) && d < Sleep) { Physics(e, dt); e.Sync(); e.model.Locomotion(0); e.model.Update(dt); } continue; } if (cut) continue; // the living hold still
            if (d > Sleep && !e.active) { if (!e.asleep) { e.asleep = true; if (e.state is not ("idle" or "dormant")) HardReset(e); } continue; } e.asleep = false; if (e.poiseT > 0) e.poiseT -= dt; else if (e.state != "stagger") e.poise = Mathf.Min(e.maxPoise, e.poise + e.maxPoise * .35f * dt);
            if (e.isBoss) ThinkBoss(e, dt); else if (e.still) { Halt(e, dt); e.kb = Vector3.zero; } else Think(e, dt); if (Game.Cut || !list.Contains(e)) continue; if (e.alive) Physics(e, dt); if (!list.Contains(e)) continue; Alone(() => { if (e.isBoss) Wrath(e, dt); Sway(e, dt); }); e.Sync(); if (e.hidden) continue; e.model.Locomotion(e.atk is { air: true } || e.state == "stagger" ? 0 : e.fwd < -.6f ? -e.speed : e.speed); e.model.Update(dt);
        }
        if (!cut) { UpdateZones(dt); UpdateRings(dt); UpdateShots(dt); UpdateSpikes(dt); UpdateAfflictions(dt); Alone(() => UpdatePuddles(dt)); UpdateProps(dt); } Bars(dt);
    }
    void Bars(float dt)
    {
        int n = 0; foreach (var e in list) { float f = e.hp / e.maxHp; e.barHp = e.barHp > f ? Mathf.Max(f, e.barHp - dt * .55f) : f; e.barT -= dt; if (e.isBoss || e.barT <= 0 || n >= 32 || e.asleep || !e.alive && e.dead > .7f) continue; barData[n * 2] = new Vector4(e.pos.x, e.pos.y + e.height + .35f, e.pos.z, Mathf.Min(1, e.barT * 1.5f) * (e.alive ? 1 : 1 - e.dead / .7f)); barData[n * 2 + 1] = new Vector4(f, e.barHp, e.def.elite ? 1 : 0, 0); n++; }
        if (n == 0 || Game.state == "cutscene") return; barBuf.SetData(barData); Graphics.RenderPrimitives(new RenderParams(barMat) { worldBounds = Fx.Everywhere }, MeshTopology.Triangles, 6, n);
    }
}
