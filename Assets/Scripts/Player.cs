// The hero: running, jumping, climbing, dodging, sword combos, blocking and parrying, abilities, taking damage, and the camera behind them.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;

public partial class Player : IHero
{
    const float R = .4f, H = 1.8f, Run = 6.5f, Sprint = 9, JumpV = 8.95f, Jump2V = 8.2f, DodgeCost = 22, SprintCost = 13, HeavyCost = 18, DodgeTime = .46f, DodgeSpeed = 12.5f, ParryWindow = .2f, ComboWindow = .65f, MantleTime = .55f;
    /** Seconds a heavy attack has to be held for each of its stages. */ public static readonly float[] Stages = { .5f, 1.05f, 1.75f };
    class Swing { public float dur, mult, range, angle, knock, stagger, shake, stop; public string next; }
    static readonly Dictionary<string, Swing> Swings = new() // angle is the whole cone in radians
    {
        ["attack1"] = new() { dur = .44f, mult = 1, range = 2.7f, angle = 2.3f, knock = 2.5f, stagger = .25f, next = "attack2", shake = .08f, stop = .045f }, ["attack2"] = new() { dur = .44f, mult = 1.1f, range = 2.7f, angle = 2.3f, knock = 2.5f, stagger = .25f, next = "attack3", shake = .08f, stop = .045f },
        ["attack3"] = new() { dur = .64f, mult = 1.7f, range = 3, angle = 2.7f, knock = 6, stagger = .6f, next = "attack1", shake = .18f, stop = .08f }, ["heavy"] = new() { dur = .9f, mult = 2.5f, range = 3.2f, angle = 2, knock = 9, stagger = 1, next = "attack1", shake = .28f, stop = .11f },
    };
    class Act { public string name, kind, id; public float t, dur, yaw, power, spark; public int stage; public bool hit; public Foe target; }

    public readonly Body body = new() { radius = R, height = H }; public readonly HeroModel model = new(); public readonly Dictionary<string, float> cd = Rpg.abilities.Keys.ToDictionary(k => k, _ => 0f);
    public Vector3 pos { get => body.pos; set => body.pos = value; }
    public Vector3 vel => body.vel; public bool onGround => body.onGround; int burnN, poisonN, wrapN, wrapMax; float burnT, poisonT, wrapT, wrapFree, wrapHit; string held; Vector3 pull; Prop shell; public bool Poisoned => poisonN > 0; public string Held => wrapN > 0 ? held : null;
    public float yaw, hp = 100, energy = 50, stamina = 100, shield; public bool alive { get; private set; } = true; public bool blocking, sprinting; public Foe lockOn; public float camYaw, camPitch = .22f; public Vector3 respawn; public float respawnYaw;
    public float maxHp => Game.rpg.st[Stat.Life]; public float maxEnergy => Game.rpg.st[Stat.Energy]; public float maxStamina => Game.rpg.st[Stat.Stamina]; public bool Climbing => climbing || mantling; public bool Dodging => action?.kind == "dodge"; public bool Attacking => action?.kind == "attack"; public string Move => action?.name; public bool Parrying => action?.kind == "parry"; public bool Stunned => stun > 0; public bool Drinking => action?.kind == "drink"; /** The ability of this class that can hold two charges, or null. */ public Rpg.Ability Twice => Array.Find(Game.rpg.cls.abilities, a => a.two); public int WaveMax => Twice is { rank: > 0 } ? 2 : 1; public int WaveCharges => WaveMax - waveUsed; public Vector3 Mid => pos.Up(1.05f); public Color color = U.Hex(0x46f0e0);
    public string kindId = "sword"; Act action; string comboNext = "attack1", abilityId, element, shown = ""; Rpg.Weapon kind = Rpg.Weapons["sword"]; Fx.Trail trail; Vector3 wish, dodgeDir, mFrom, mTo; LevelData.Climb climb; Vector2 latch; bool latched, climbing, mantling, exhausted, freshBlock, parryReady, shieldUp; int waveUsed, airJumps = 1, airDodge = 1; readonly GameObject marker;
    float comboT, attackBuf, heavyBuf, jumpBuf, dodgeBuf, abilityBuf, iframes, grace, stun, stunImmune, rootT, pushT, hitStop, blockT, pressGap = 9, staminaDelay, combatT = 99, shieldT, potionCd, slowT, climbCd, climbPush, climbPhase, mT, stepDist, healAcc, airT, seenHp;
    Phys phys => Game.phys; public Color Tint => element != null ? Rpg.Elements[element].color : color; static void Say(string s) => Game.ui.Toast(s, "warn"); static bool Valid(Foe e) => e != null && e.alive && e.hp > 0 && !e.hidden && !e.OutOfReach;

    public Player() { model.mine = true; marker = Fx.New("lock-on", Fx.Quad, Fx.Mat("Marker")); marker.SetActive(false); }

    // ---------------------------------------------------------------- looks
    public void Refresh()
    {
        var r = Game.rpg; var w = r.Worn("weapon"); int sum = 0; foreach (var s in new[] { "helm", "chest", "gloves", "boots" }) sum += r.Worn(s)?.tier ?? 0; int armor = Mathf.Clamp(Mathf.Max(r.Worn("chest")?.tier ?? 0, Mathf.RoundToInt(sum / 4f)), 0, 4), tier = w?.tier ?? 0; kindId = w?.kind ?? r.cls.kinds[0]; element = w?.element; if (element == "") element = null; kind = Rpg.Weapons[kindId];
        string look = $"{tier}{kindId}{element}{armor}{r.skin}"; if (look == shown) return; shown = look; Net.Look(tier, kindId, element, armor, r.skin); model.SetWeapon(tier, kindId, element); model.SetArmor(armor); model.SetSkin(r.skin); color = Rpg.Shade(kindId, r.skin); (trail ??= new Fx.Trail(model.weaponBase, model.weaponTip, Tint, .18f)).SetColor(Tint);
    }
    void Popup(float n, bool heal = false) { if (heal) Fx.Healed(Mid, n); else Fx.Hurt(Mid, n); }

    // ---------------------------------------------------------------- helpers
    void Spend(float n) { stamina = Mathf.Max(0, stamina - n); staminaDelay = .7f; if (stamina <= 0) exhausted = true; } bool CanSpend => stamina > 1 && !exhausted; // any stamina left allows one more action
    Act Begin(string name, string k, float dur, float y, Foe target = null) { action = new Act { name = name, kind = k, dur = dur, yaw = y, target = target }; model.Play(name, dur); trail?.Stop(); return action; }
    void Cancel() { action = null; trail?.Stop(); } float YawTo(Foe e) => Mathf.Atan2(e.pos.x - pos.x, e.pos.z - pos.z); void ClearBuffers() => attackBuf = heavyBuf = abilityBuf = jumpBuf = dodgeBuf = 0;
    Foe FindTarget(float range, float dirYaw, float cone)
    {
        if (Valid(lockOn) && Vector3.Distance(lockOn.pos, pos) - lockOn.radius < range + 2) return lockOn; Foe best = null; float bs = 1e9f;
        foreach (var e in Game.foes.list) { if (!Valid(e)) continue; float dist = U.Flat(e.pos, pos) - e.radius; if (dist > range || Mathf.Abs(e.pos.y - pos.y) > Mathf.Max(3.5f, dist * .8f)) continue; float off = Mathf.Abs(U.Wrap(YawTo(e) - dirYaw)); if (off > cone / 2 && dist > .8f) continue; float s = dist + off * range * .45f; if (s < bs) { bs = s; best = e; } } return best;
    }
    (float yaw, Foe target) Aim(float range, float cone) { bool w = wish.sqrMagnitude > .05f; float b = w ? U.Yaw(wish) : camYaw; var t = FindTarget(range, b, cone); if (t == null && !w) t = FindTarget(range, yaw, cone); return (t != null ? YawTo(t) : b, t); }

    // ---------------------------------------------------------------- sword
    bool StartAttack(bool heavy, int stage = 0) // stage 0..3: how long a heavy attack was charged
    {
        float power = stage / 3f; string name = heavy ? "heavy" : comboNext; var s = Swings[name]; bool far = kind.shot != null; var (y, t) = far ? Aim(kind.reach, 1.3f) : Aim((heavy ? 5.5f : 5) + kind.range, 2.4f); if (heavy) { if (!CanSpend) return false; Spend(HeavyCost * (1 + power * .5f)); }
        var a = Begin(stage > 1 ? name + stage : name, "attack", s.dur * kind.dur * (stage switch { 0 => 1, 1 => .7f, 2 => .8f, _ => .95f }), y, t); a.name = name; a.power = power; a.stage = stage; Practice.Did(stage > 2 ? "full" : heavy ? "heavy" : "light"); attackBuf = heavyBuf = 0; blocking = false; combatT = 0; if (kind.sound == "swing" || heavy && !far) Game.sound.Play(heavy ? "swing_heavy" : "swing", 1, null, name == "attack3" ? .86f : 1); return true;
    }
    void StartCharge() { var (y, t) = kind.shot != null ? Aim(kind.reach, 1.3f) : Aim(5.5f + kind.range, 2.4f); Begin("charge", "charge", 30, y, t); heavyBuf = attackBuf = 0; blocking = false; combatT = 0; }
    void UpdateCharge(float dt)
    {
        var a = action; float power = Mathf.Clamp01(a.t / Stages[2]); a.yaw = Valid(a.target) ? YawTo(a.target) : camYaw; yaw = U.DampAngle(yaw, a.yaw, 14, dt); combatT = 0; if (!Game.input.Down("heavy")) { if (!StartAttack(true, a.stage)) { Cancel(); model.Stop(); } return; }
        var tip = model.weaponTip.position; if (a.t > .2f && (a.spark -= dt) <= 0) { a.spark = .09f; Fx.Burst("magic", tip, Tint, .12f + .1f * a.stage, default, 5); Fx.Shake(.02f * a.stage, .1f); }
        if (a.stage < 3 && a.t >= Stages[a.stage]) { a.stage++; model.HitFlash(); Fx.Burst("gather", pos, Tint, .55f + .25f * a.stage); Fx.Burst("parry", tip, Tint, .5f + .3f * a.stage); Fx.Shake(.08f * a.stage, .2f); Game.sound.Play(a.stage > 2 ? "crit" : "levelup", .3f + .15f * a.stage, null, .8f + .25f * a.stage); }
    }
    void Strike()
    {
        var a = action; var s = Swings[a.name]; float power = a.power; if (a.stage > 0) Unleash(a.stage, a.target); bool heavy = a.name == "heavy", fin = heavy || a.name == "attack3"; if (kind.sound != "swing") Game.sound.Play(kind.sound, kindId == "bell" ? .7f : .55f, null, kindId == "bell" ? fin ? 1.1f : 1.5f : fin ? .9f : 1.25f); if (kind.shot != null) { Throw(s, power, heavy, fin); return; } bool quake = kindId is "hammer" or "menhir";
        int Cut() => Game.foes.DamageArc(pos, yaw, s.range + kind.range + power, Mathf.Min(s.angle * kind.angle, U.Tau * 1.2f), s.mult * kind.mult * (1 + 1.7f * power), new Blow { knock = s.knock * kind.knock * (1 + power * .6f), stagger = s.stagger * kind.stagger * (1 + power), kind = heavy ? "heavy" : "melee", element = element, finisher = fin }); int n = Cut(); if (kindId == "twinblade") later.Add((.13f, () => { if (alive) { Game.sound.Play("swing", .7f, null, 1.2f); Cut(); } }));
        if (n > 0 && kind.mend > 0) Send("glow", 12, kind.mend * Mathf.Min(n, 3) * (1 + Game.rpg.Sum("heal")), 0, 0); if (kindId == "bell") Fx.Burst("nova", Mid, Tint, .4f + (fin ? .2f : 0)); if (kindId == "menhir" && !fin) Fx.Burst("slam", pos + U.Dir(yaw) * 1.9f, Tint, .3f);
        if (fin && (element != null || quake || power > .5f))
        {
            var b = pos + U.Dir(yaw) * (1.6f + kind.range); if (quake || power > .5f) { Fx.Burst("slam", b, Tint, .45f + .4f * power); Fx.Shake(.15f + .25f * power, .25f); }
            if (element != null) { b.y += .8f; Fx.Burst(element switch { "fire" => "blaze", "ice" => "rime", _ => "storm" }, b, Tint, (element == "fire" ? .45f : .7f) + .45f * power); Game.sound.Play(element switch { "fire" => "fire_cast", "ice" => "ice_hit", _ => "wave" }, .5f, b); }
        }
        if (n > 0) { hitStop = s.stop; Fx.Shake(s.shake, .16f); energy = Mathf.Min(maxEnergy, energy + Mathf.Min(3, n) * (heavy ? 5 : 3)); } else if (heavy && body.onGround) { Fx.Shake(.1f, .15f); Fx.Burst("dust", pos + U.Dir(yaw) * 1.7f); }
    }

    // ---------------------------------------------------------------- abilities
    /** share: how much of its strength the burst has. bites: how many it may hit. burns: strength of the fire it leaves. */ class Wave { public string id, how = "wave", element; public float speed, range, radius, knock, stagger, dist, mult, home, blast, share = .45f, gain, mend, burns; public int bites = 1; public Foe prey; public Color color; public Vector3 pos, dir; public bool aimed, back, returning, pierce, fin, falls; public Fx.Shot fx; public readonly HashSet<Foe> hit = new(); }
    readonly List<Wave> waves = new(); readonly List<(float t, Action fn)> later = new();
    public void Later(Action fn) => later.Add((0, fn));
    bool TryAbility(string id)
    {
        var ab = Rpg.abilities[id]; bool twice = ab == Twice; if (!Game.rpg.Unlocked(ab)) { Say($"{ab.name} unlocks at level {ab.unlock}"); return true; } if (twice ? waveUsed >= WaveMax : cd[id] > 0) return false; if (id == "moths" && Closest(pos, 22) == null) { Say("No enemies near"); return true; } if (energy < ab.cost) { Say("Not enough energy"); return true; }
        if (id == "starfall" && !loose && Game.input.Down(KeyOf(id))) { StartAim(id); return true; } float sight = Sight(id); var (y, t) = spot is { } at ? (U.Yaw(at - pos), Closest(at, 5)) : sight > 0 ? Aim(sight, 1.1f) : (yaw, null); energy -= ab.cost; if (!twice || waveUsed++ == 0) cd[id] = ab.cooldown; Game.rpg.Cast(); Practice.Did("cast", id); if (spot != null) Practice.Did("aim"); blocking = false; combatT = 0; Game.sound.Play(Voice(id)); if (id == "ram") { StartRam(y); return true; } if (id == "mountain") { StartLeap(y, t); return true; }
        bool round = id is "nova" or "challenge" or "stillness" or "mend" or "dawn" or "dome" or "sanctuary"; Begin(id, "ability", round ? .7f : id == "arrow" ? .75f : id == "blink" ? .16f : .5f, y, t).id = id; return true;
    }
    void FireAbility(string id)
    {
        var ab = Rpg.abilities[id]; int r = ab.rank; var t = action.target; if (Art(id, r, ab.mult, ab.heal, t)) return;
        if (id == "wave") { Launch(id, t, 0, ab.mult, r > 2); Fx.Burst("loosed", Mid + U.Dir(yaw) * .6f, color, .7f, default, 12); } else if (id == "arrow") { foreach (float off in r > 1 ? new[] { 0, -.14f, .14f } : new[] { 0f }) Launch(id, t, off, ab.mult * (off != 0 ? .45f : 1)); Fx.Burst("loosed", Mid + U.Dir(yaw) * .8f, color); Fx.Shake(.2f, .2f); }
        else if (id == "nova") { float rad = r > 1 ? 8.7f : 6.5f, mult = ab.mult; void Blast(float m) { Game.foes.DamageRadius(pos, rad, mult * m, new Blow { knock = 10 * m, kind = "nova" }); Fx.Burst("nova", Mid, color, rad / 6.5f); Fx.Shake(.35f * m, .35f); } Blast(1); if (r > 0) later.Add((.45f, () => Blast(.55f))); if (r > 2) later.Add((.9f, () => Blast(.55f))); }
        else { shield = Mathf.Max(shield, ab.shield); shieldT = 8; shieldUp = true; Heal(maxHp * ab.heal); Fx.Burst("aegis", Mid, color); }
    }
    void EndShield() { if (!shieldUp) return; shieldUp = false; if (Rpg.abilities["aegis"].rank < 1) return; Game.foes.DamageRadius(pos, 5, 1.8f, new Blow { knock = 9, kind = "nova" }); Fx.Burst("nova", Mid, color, .75f); Game.sound.Play("shield_break"); Fx.Shake(.25f, .25f); }
    void Launch(string id, Foe t, float off, float mult, bool back = false)
    {
        bool arrow = id == "arrow"; int rank = Rpg.abilities[id].rank; var w = new Wave { id = id, speed = arrow ? 48 : 24, range = arrow ? 60 : 30, radius = arrow ? .75f : 1.15f, knock = arrow ? 9 : 5, stagger = arrow ? 1.2f : .5f, pos = Mid, mult = mult, aimed = arrow, back = back, pierce = rank > (arrow ? 0 : 1), blast = arrow && rank > 2 ? 3.4f : 0, color = color, dir = U.Dir(yaw) };
        if (Valid(t)) { var d = (t.pos.Up(t.height * .5f) - w.pos).normalized; w.aimed = arrow || Mathf.Abs(d.y) > .12f; if (!w.aimed) d = d.Y(0).normalized; if (d.sqrMagnitude > .5f) w.dir = d; } if (off != 0) w.dir = Quaternion.Euler(0, off * Mathf.Rad2Deg, 0) * w.dir; float sc = !arrow && rank > 1 ? 1.7f : 1; w.radius *= sc; w.fx = new Fx.Shot(arrow ? "dawnarrow" : "lumenwave", w.pos, color, sc); w.fx.go.transform.rotation = Quaternion.LookRotation(w.dir); waves.Add(w);
    }
    void EndWave(int i, bool boom)
    {
        var w = waves[i]; if (w.back && !w.returning) { w.returning = w.aimed = true; w.hit.Clear(); w.dist = 0; w.mult *= .6f; return; } // rank 3: turns around
        if (boom) Fx.Burst("magic", w.pos, w.color, w.id != "" ? 1 : .5f, w.dir); if (w.blast > 0 && (boom || w.id != "")) Blast(w); w.fx.Destroy(); waves.RemoveAt(i);
    }
    void Blast(Wave w) { Game.foes.DamageRadius(w.pos, w.blast, w.mult * w.share, new Blow { knock = 7, kind = w.how == "wave" ? "nova" : w.how }); if (w.id != "") Fx.Burst("nova", w.pos, color, .6f); else { Fx.Burst(w.blast > 2.5f ? "explosion" : "magic", w.pos, w.color, w.blast / 3.6f); Fx.Burst("stars", w.pos, w.color, w.blast / 2); } Game.sound.Play("explosion", w.how == "shot" ? .3f : .5f, w.pos); if (w.burns > 0) { var g = w.pos.Y(phys.Ground(w.pos.x, w.pos.z, w.pos.y + .5f)); Gift("fire", g, 3, w.burns, 4, 0, true); Net.Boon("fire", g, 3, 0, 4, 0); } }
    void ClearWaves() { foreach (var w in waves) w.fx.Destroy(); waves.Clear(); later.Clear(); }
    void UpdateWaves(float dt)
    {
        for (int i = later.Count - 1; i >= 0; i--) { var (t, fn) = later[i]; t -= dt; if (t <= 0) { later.RemoveAt(i); fn(); } else later[i] = (t, fn); }
        for (int i = waves.Count - 1; i >= 0; i--) { var w = waves[i]; if (Fly(w, i, dt)) w.fx.MoveTo(w.pos); }
    }
    /** One wave's way through this frame; false when it ended. */
    bool Fly(Wave w, int i, float dt)
    {
        float left = w.speed * dt; if (w.returning) { var d = Mid - w.pos; if (d.magnitude < 1.2f) { w.back = false; w.blast = 0; EndWave(i, false); return false; } w.dir = d.normalized; }
        if (w.home > 0) Seek(w, dt);
        while (left > 1e-6f)
        {
            float s = Mathf.Min(left, .45f); left -= s; if (!w.returning) { var h = phys.Ray(w.pos, w.dir, s + .35f); if (h.solid != null) { w.pos += w.dir * Mathf.Max(0, h.dist - .1f); EndWave(i, true); return false; } }
            w.pos += w.dir * s; w.dist += s; Game.world.Smash(w.pos, w.radius); float g = phys.Ground(w.pos.x, w.pos.z, w.pos.y + .1f, .1f); if (w.falls && w.pos.y < g + .5f) { w.pos.y = g + .4f; EndWave(i, true); return false; } if (g > w.pos.y + .25f && !w.returning) { EndWave(i, true); return false; } // ran into a cliff
            if (w.aimed) { if (w.pos.y < g + .4f) w.pos.y = Mathf.Min(g + .4f, w.pos.y + s); } else w.pos.y += Mathf.Clamp(g + 1.05f - w.pos.y, w.pos.y - g > 4 ? 0 : -.7f * s, 1.1f * s); // hugs the ground
            for (int k = Game.foes.list.Count - 1; k >= 0; k--)
            {
                var e = Game.foes.list[k]; if (w.falls || !Valid(e) || w.hit.Contains(e) || e.OutOfReach || U.Flat(e.Near(w.pos, out float er), w.pos) - er > w.radius || w.pos.y < e.pos.y - .9f || w.pos.y > e.pos.y + e.height + .9f) continue; w.hit.Add(e); float took = Game.foes.Damage(e, w.mult, new Blow { knock = w.knock, dir = w.dir, kind = w.how, stagger = w.stagger }); if (took > 0) { energy = Mathf.Min(maxEnergy, energy + w.gain); if (w.element != null) Game.foes.Afflict(e, w.element, took, w.mult, w.fin); if (w.mend > 0) Send("glow", 14, w.mend, 0, 0); } Fx.Shake(w.id == "arrow" ? .22f : .06f, .12f); if (!w.pierce && --w.bites <= 0) { EndWave(i, true); return false; } if (w.pierce && w.blast > 0) Blast(w);
            }
            if (w.dist >= w.range) { EndWave(i, false); return false; }
        }
        return true;
    }
    void TryPotion() { if (Versus.On) { Say("No potions in a duel"); return; } if (potionCd > 0 || Climbing || Dodging) return; if (hp >= maxHp - .5f) { Say("Health is already full"); return; } float f = Game.rpg.UsePotion(); if (f <= 0) { Say("No potions left"); return; } potionCd = 1; Begin("drink", "drink", .75f, yaw); Game.sound.Play("potion"); Heal(maxHp * f); if (Game.rpg.Sum("share") > 0) Net.Boon("mend", pos, 20, f, 0, 0); }

    // ---------------------------------------------------------------- being hurt
    void Interrupt(float dur) { Cancel(); climbing = blocking = false; stun = dur; stunImmune = dur + 1; ClearBuffers(); model.Play("hit", dur); }
    void Lose(float n, Foe from = null, bool blocked = false, bool sound = true)
    {
        n = Mathf.Max(0, n); if (shield > 0) { float s = Mathf.Min(shield, n); shield -= s; n -= s; if (Rpg.abilities["aegis"].rank > 2 && Valid(from)) Game.foes.Damage(from, .6f, new Blow { kind = "reflect", stagger = .1f }); if (shield <= 0) EndShield(); }
        hp = Mathf.Max(0, hp - n); combatT = 0; if (sound) { Game.sound.Play(blocked ? "block" : "hurt"); Game.sound.Heat(.2f); } Game.ui.HitFrom(from); if (hp <= 0 && !Saved()) Die(); else Game.rpg.Hurt();
    }
    public void Die() { if (!alive) return; alive = false; burnN = poisonN = 0; Unwrap(true); hp = shield = stun = hitStop = 0; shieldUp = false; later.Clear(); Cancel(); climbing = mantling = blocking = sprinting = false; lockOn = null; model.grounded = true; model.vy = 0; model.climbing = model.blocking = model.sprinting = false; model.Play("die", 1.5f); Game.sound.Play("player_death"); fallen = Game.foes.Fighting(pos); downT = fallen ? Bleed : 0; Game.I.PlayerDied(); }
    /** In a party's boss fight a hero without life is only knocked down. Friends have this many seconds to help; later the hero has to wait until the boss or the whole party has fallen. */
    public const float Bleed = 45, HelpTime = 3; public float downT; public bool Down => downT > 0; public bool fallen, helping; public bool Helping => action?.kind == "help"; public bool Busy => action != null || stun > 0 || blocking || Climbing;
    public void Revive(float part) { if (!fallen) return; fallen = false; downT = 0; alive = true; seenHp = maxHp; hp = Mathf.Round(maxHp * part); stamina = maxStamina; exhausted = false; grace = 2; ClearBuffers(); model.Stop(); model.Play("land", .5f); Fx.Burst("heal", pos); Fx.Burst("nova", pos, color, .8f); Game.sound.Play("heal"); Game.I.Raised(); }
    public void Kneel(bool on) { if (on) Begin("cast", "help", HelpTime, yaw); else if (action?.kind == "help") Cancel(); }
    /** What came of a blow against the hero: dodged, parried, blocked or hit. */
    public string TakeDamage(float raw, Foe from, Vector3 dir = default, bool heavy = false, float knock = -1, float root = 0, string status = null)
    {
        if (!alive || !Game.Live || iframes > 0 || grace > 0 || mantling) { if (Dodging) Practice.Did("dodge"); return "dodged"; } var d = dir != default ? dir.Y(0) : from != null ? (pos - from.pos).Y(0) : Vector3.zero; if (d.sqrMagnitude > 1e-6f) d.Normalize();
        bool frontal = d.sqrMagnitude < .5f || -Vector3.Dot(d, U.Dir(yaw)) > .1f, blocked = false; bool duel = Versus.On; float dmg = duel ? raw : Game.rpg.Mitigate(raw, from?.level ?? Game.rpg.level), kb = knock >= 0 || duel ? knock : heavy ? 8 : 3; bool wall = kindId == "shield"; dmg *= Sheltered; combatT = 0;
        if (blocking && frontal)
        {
            if (parryReady && blockT <= ParryWindow) { iframes = Mathf.Max(iframes, .25f); hitStop = .09f; energy = Mathf.Min(maxEnergy, energy + 12); stamina = Mathf.Min(maxStamina, stamina + 15); exhausted = false; Begin("parry", "parry", .35f, U.Yaw(-d)); attackBuf = 0; var c = (pos - d * .7f).Up(1.25f); Fx.Burst("parry", c, color); Fx.Shake(.15f, .15f); Game.sound.Play("parry"); Game.sound.Heat(.2f); Practice.Did("parry"); return "parried"; }
            float cost = (heavy ? 30 : 14) * (wall ? .5f : 1) * (1 - Game.rpg.Sum("brace")); bool held = stamina >= cost * .5f; Spend(cost); blocked = true; if (held) { dmg *= (heavy ? .6f : .4f) * (wall ? .5f : 1); kb *= .4f; } else { dmg *= .8f; exhausted = true; } Fx.Burst("spark", (pos - d * .6f).Up(1.2f)); if (!held) Interrupt(.8f); // guard broken
        }
        body.vel += d * kb; pushT = .18f; model.motion.Jolt(d, blocked ? .5f : heavy ? 1.5f : 1); iframes = duel ? .08f : blocked ? .12f : .4f; Lose(dmg, from, blocked); if (!blocked && dmg >= 1) { model.HitFlash(); Game.ui.Pulse("damage", Mathf.Clamp(dmg / maxHp * 3, .25f, 1)); Popup(dmg); Fx.Shake(heavy ? .4f : .16f, .2f); }
        if (!blocked && alive) { Game.rpg.Unleash("frost", pos); float thorns = Game.rpg.Sum("thorns"); if (thorns > 0 && Valid(from)) Game.foes.Damage(from, thorns, new Blow { kind = "reflect", stagger = .1f }); } if (alive && !blocked) { if (root > 0) rootT = root; if (status != null) Afflict(status); bool armored = action?.kind is "charge" or "ram" or "leap" || action?.name == "heavy"; if (heavy && !(duel && stunImmune > 0) || dmg > maxHp * .2f && stunImmune <= 0 && !armored) { climbCd = .4f; Interrupt(heavy ? .55f : .32f); } else if (action == null && !climbing) model.Play("hit", .28f); } return blocked ? "blocked" : "hit";
    }
    /** What friends need to show this hero. */
    public void Write(System.IO.BinaryWriter w) => Friend.Write(w, new Friend.State { pos = pos, vel = body.vel, yaw = yaw, phase = climbPhase, hp = Down ? downT : hp, max = Down ? Bleed : maxHp, flags = (alive ? 1 : 0) | (body.onGround || airT < .08f ? 2 : 0) | (climbing ? 4 : 0) | (blocking || Rushing ? 8 : 0) | (sprinting || Rushing ? 16 : 0) | (Down ? 32 : 0) | (helping ? 64 : 0) | (wrapN > 0 ? (System.Array.IndexOf(Holds, held) + 1) * 128 : 0) });
    /** Sets the hero on fire: 4 to 6 health a second. Touching fire again starts the count over, it never stacks. */
    public void Burn(int seconds) { if (!alive || iframes > 0 || grace > 0 || mantling) return; if (burnN == 0) { burnT = 1; Fx.Burst("fire", pos.Up(.3f), null, .35f, default, 6); } burnN = seconds; }
    void UpdateBurn(float dt) { if (burnN == 0 || (burnT -= dt) > 0) return; burnT += 1; burnN--; float n = Versus.On ? Mathf.Max(1, Mathf.Round(maxHp * .012f)) : Random.Range(4, 7); Popup(n); Game.ui.Pulse("damage", .25f); Fx.Burst("fire", pos.Up(.3f), null, .35f, default, 6); Lose(n, null, false, false); }
    public static readonly string[] Holds = { "web", "stone", "ice" };
    /** What an attack leaves behind when it lands. */
    public void Afflict(string kind)
    {
        if (!alive) return; if (Array.IndexOf(Holds, kind) >= 0) Wrap(kind, kind == "stone" ? 5 : kind == "web" ? 4 : 3);
        else if (kind == "fire") { if (burnN == 0) { burnT = 1; Say("Burning"); } burnN = Mathf.Max(burnN, 4); }
        else if (kind == "poison") { if (poisonN == 0) { poisonT = 1; Say("Poisoned: slower and losing life"); } poisonN = 6; }
        else if (kind == "shock") { if (wrapN == 0) Interrupt(.75f); Fx.Burst("spark", Mid, U.Hex(0xb9a2ff)); Say("Shocked"); }
        else if (kind == "void") { energy = Mathf.Max(0, energy - maxEnergy * .5f); slowT = Mathf.Max(slowT, 1.5f); Say("Drained of energy"); }
    }
    static void Tear(string kind, Vector3 p, float scale, int n) => Fx.Burst(kind == "web" ? "dust" : kind, p, kind == "web" ? U.Hex(0xe8f2f5) : null, scale, default, n); static string HoldSound(string kind) => kind switch { "web" => "swing", "ice" => "ice_hit", _ => "stone_crumble" };
    /** Shuts the hero in; each press of the attack button tears at it. */
    void Wrap(string kind, int n) { if (wrapN > 0 || wrapFree > 0 || mantling) return; Cancel(); climbing = blocking = false; rootT = 0; held = kind; wrapN = wrapMax = n; wrapT = 6; ClearBuffers(); shell ??= new Prop("cocoon", 0, 0); shell.Look(kind); shell.on = true; Game.sound.Play(HoldSound(kind)); Say("Press attack to break free"); }
    void Unwrap(bool quiet) { if (shell != null) shell.Hide(); if (wrapN == 0 && quiet) return; wrapN = 0; if (quiet) return; wrapFree = 4; iframes = Mathf.Max(iframes, .6f); stun = 0; Tear(held, Mid, 1.4f, 26); Fx.Shake(.2f, .2f); }
    void UpdateWrap(float dt)
    {
        Tick(ref wrapFree, dt); Tick(ref wrapHit, dt); if (wrapN == 0) return; wrapT -= dt; stun = Mathf.Max(stun, dt * 2); ClearBuffers(); if (Game.input.Pressed("attack")) { wrapN--; wrapHit = .16f; Game.sound.Play(HoldSound(held), .6f); Tear(held, Mid, .6f, 8); }
        if (wrapN <= 0 || wrapT <= 0) { wrapN = 0; Unwrap(false); attackBuf = 0; return; } shell.pos = pos + new Vector3(Mathf.Sin(Game.time * 90) * wrapHit * .4f, 0, 0); shell.yaw = yaw; shell.k = (float)wrapN / wrapMax; shell.Draw(dt);
    }
    void UpdatePoison(float dt) { if (poisonN == 0) return; slowT = Mathf.Max(slowT, .1f); if ((poisonT -= dt) > 0) return; poisonT += 1; poisonN--; float n = Mathf.Max(1, Mathf.Round(maxHp * .012f)); Popup(n); Fx.Burst("fire", pos.Up(.8f), U.Hex(0x7dff3a), .3f, default, 5); Lose(n, null, false, false); }
    /** Sticky ground. */
    public void Chill(float s) => slowT = Mathf.Max(slowT, s); /** A rival turned this blow aside. */ public void Rebuffed() { if (alive && stunImmune <= 0) Interrupt(.9f); }
    public void Mire() => slowT = Mathf.Max(slowT, .25f); public void Pull(Vector3 v) => pull += v;
    void FallRespawn() { if (Game.level.music == "ember" && pos.y > Game.level.killY) { Fx.Burst("explosion", pos, null, .8f); Game.sound.Play("lava_burn"); } if (Game.foes.Fighting(pos)) Place(Game.level.Gate, U.Yaw(Game.level.arena - Game.level.Gate)); else Place(respawn, respawnYaw); grace = 1.5f; Game.ui.Pulse("damage", .7f); Lose(maxHp * .25f); } // friends cannot leave the ring to help
    /** In a duel all healing counts half, so that it ends. */ public void Regen(float n) { if (Versus.On) n *= .5f; if (alive) hp = Mathf.Min(maxHp, hp + n); }
    public void Heal(float n) { if (Versus.On) n *= .5f; n = Mathf.Min(maxHp - hp, n); if (!alive || n <= 0) return; hp += n; Fx.Burst("heal", Mid, color); Popup(n, true); Game.ui.Pulse("heal", .6f); if (n >= maxHp * .08f) Game.sound.Play("heal"); }
    /** Life steal: a part of every blow that lands. */
    public void Landed(float amount) { float ls = Game.rpg.st[Stat.Lifesteal]; if (!alive || ls <= 0 || hp >= maxHp) return; float n = Mathf.Min(amount * ls, maxHp * .08f); Regen(n); healAcc += n; if (healAcc >= Mathf.Max(5, maxHp * .04f)) { Popup(healAcc, true); healAcc = 0; } }
    public void Restore() { seenHp = maxHp; hp = maxHp; energy = maxEnergy; stamina = maxStamina; shield = 0; exhausted = fallen = false; downT = 0; foreach (var k in new List<string>(cd.Keys)) cd[k] = 0; waveUsed = 0; guardT = wardT = hotT = 0; alive = true; }
    public void LevelUp() { if (!alive) return; seenHp = hp = maxHp; energy = maxEnergy; stamina = maxStamina; exhausted = false; Fx.Burst("levelup", pos); Game.ui.Pulse("levelup", 1); Game.sound.Play("levelup"); if (action == null && !Climbing && body.onGround && !blocking) model.Play("levelup", .9f); }

    // ---------------------------------------------------------------- placement
    public void Place(Vector3 p, float y) { float g = phys.Ground(p.x, p.z, p.y + .8f, .25f); if (p.y < g || p.y - g < 1.5f) p.y = g + .02f; pos = p; body.vel = Vector3.zero; body.onGround = true; body.ground = null; body.coyote = body.landSpeed = 0; Cancel(); climbing = mantling = blocking = false; burnN = poisonN = 0; Unwrap(true); pull = default; stun = rootT = pushT = airT = hitStop = 0; lockOn = null; airJumps = airDodge = 1; ClearBuffers(); yaw = camYaw = U.Wrap(y); camPitch = .22f; snap = true; Sync(0); model.ResetCape(); }
    /** Puts the hero down here; falling off brings them back to the same place. */
    public void Spawn(Vector3 p, float y) { bool revive = !alive || seenHp == 0; respawn = p; respawnYaw = y; ClearWaves(); circles.Clear(); shieldUp = false; Refresh(); alive = true; if (revive) Restore(); Place(p, y); grace = 1; model.Dissolve(0); model.Show(true); if (revive) { model.Stop(); model.Play("land", .25f); } }
    void Sync(float dt)
    {
        if (action?.kind != "aim") ring?.Off(); model.root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0));
        if (alive) { model.grounded = body.onGround || airT < .08f; model.vy = body.vel.y; model.climbing = climbing; model.climbPhase = climbPhase; model.blocking = blocking || Rushing; model.sprinting = sprinting || Rushing; float sp = Climbing ? 0 : body.vel.Y(0).magnitude; model.Locomotion(body.onGround && !Dodging ? sp : 0, sp > .3f ? U.Wrap(U.Yaw(body.vel) - yaw) : 0); } else model.Locomotion(0); model.motion.look = Valid(lockOn) ? lockOn.Mid : null; model.Update(dt);
    }
    /** Cutscenes: the hero stops and faces p. */
    public void Hold(float dt, Vector3 p) { Cancel(); blocking = sprinting = false; lockOn = null; body.vel.x = body.vel.z = 0; phys.Move(body, dt); yaw = U.DampAngle(yaw, Mathf.Atan2(p.x - pos.x, p.z - pos.z), 8, dt); Sync(dt); model.Show(true); marker.SetActive(false); }
    /** The finisher moves the hero by hand. */
    public void Puppet(float dt, Vector3 at, float y) { action = null; trail?.Stop(); blocking = sprinting = false; lockOn = null; pos = at; body.vel = Vector3.zero; body.onGround = true; airT = 0; yaw = U.Wrap(y); Sync(dt); model.Show(true); marker.SetActive(false); }
    public void TrailOn(bool on) { if (on) trail?.Start(); else trail?.Stop(); }

    // ---------------------------------------------------------------- climbing
    void StartClimb(int i, Vector2 mv) { latched = mv.y < .5f; latch = mv; climb = phys.climbs[i]; climbing = true; Cancel(); blocking = sprinting = false; body.vel = Vector3.zero; body.onGround = false; body.ground = null; body.coyote = climbPush = jumpBuf = 0; airJumps = airDodge = 1; } // latched: grabbed with a key other than W, which keeps meaning up until it changes
    void StopClimb(float c) { climbing = false; climbCd = c; airT = 0; }
    void UpdateClimb(float dt, Vector2 mv)
    {
        if (latched) { if (Vector2.Dot(mv, latch) > .8f * latch.magnitude) mv = Vector2.up; else latched = false; } var n = climb.normal; float top = climb.center.y + climb.height, sx = -n.z, sz = n.x, side = (pos.x - climb.center.x) * sx + (pos.z - climb.center.z) * sz, o = (pos.x - climb.center.x) * n.x + (pos.z - climb.center.z) * n.z;
        float sp = (Game.input.Down("sprint") ? 4.3f : 3.1f) * Mathf.Min(1.25f, Game.rpg.st[Stat.Speed]), lim = Mathf.Max(0, climb.width / 2 - R * .8f), was = side; side = Mathf.Clamp(side + mv.x * sp * .8f * dt, -lim, lim); o = U.Damp(o, R + .04f, 16, dt); float dy = mv.y * sp * dt; climbPhase += (Mathf.Abs(dy) + Mathf.Abs(side - was)) * (dy < 0 ? -1 : 1);
        pos = new Vector3(climb.center.x + sx * side + n.x * o, pos.y + dy, climb.center.z + sz * side + n.z * o); yaw = U.DampAngle(yaw, U.Yaw(-n), 16, dt); body.vel = new Vector3(0, dt > 0 ? dy / dt : 0, 0); stepDist += Mathf.Abs(dy); if (stepDist > 1.1f) { stepDist = 0; Game.sound.Play("climb", .55f); }
        float g = phys.Ground(pos.x, pos.z, pos.y + .35f, .15f); if (pos.y >= top - 1) { StartMantle(top); return; } if (g >= pos.y - .02f) { pos = pos.Y(g); if (mv.y <= 0) { StopClimb(.2f); body.onGround = true; body.vel = Vector3.zero; return; } }
        if (jumpBuf > 0) { jumpBuf = 0; StopClimb(.4f); body.vel = (n * 6.2f).Y(7.2f); pushT = .25f; yaw = U.Yaw(n); Game.sound.Play("jump"); } else if (Game.input.Pressed("dodge") || Game.input.Pressed("block")) { dodgeBuf = 0; StopClimb(.5f); body.vel = (n * 1.5f).Y(0); }
    }
    void StartMantle(float top)
    {
        mantling = true; mT = 0; mFrom = pos; foreach (float f in new[] { 1.1f, .8f, .55f }) { mTo = pos - climb.normal * (f + R); float y = phys.Ground(mTo.x, mTo.z, top + .7f); mTo.y = Mathf.Max(top, y); if (Mathf.Abs(y - top) < .7f) { mTo.y = y; break; } } climbing = false; model.Play("mantle", MantleTime); climbCd = .4f; // lands where there is floor
    }
    void UpdateMantle(float dt) { mT = Mathf.Min(1, mT + dt / MantleTime); float k = U.Smooth(.42f, 1, mT); pos = new Vector3(Mathf.Lerp(mFrom.x, mTo.x, k), Mathf.Lerp(mFrom.y, mTo.y + .03f, U.Smooth(0, .68f, mT)), Mathf.Lerp(mFrom.z, mTo.z, k)); body.vel = Vector3.zero; if (mT >= 1) { mantling = false; body.onGround = true; body.ground = null; body.coyote = .1f; } }

    // ---------------------------------------------------------------- moving freely
    void Jump()
    {
        if (body.coyote > 0 || body.onGround) body.vel.y = JumpV;
        else if (airJumps > 0)
        {
            float g = phys.Ground(pos.x, pos.z, pos.y + .3f, .25f), vy = body.vel.y; if (vy < 0 && pos.y - g < -vy * Mathf.Min(jumpBuf, .13f)) return; // about to land: keep the press for a real jump
            airJumps--; body.vel.y = Jump2V; if (wish.sqrMagnitude > .05f) { float s = Mathf.Max(body.vel.Y(0).magnitude, Run * .8f); body.vel.x = wish.x * s; body.vel.z = wish.z * s; } Fx.Burst("magic", pos, color, .6f, default, 10);
        }
        else return; jumpBuf = body.coyote = 0; body.onGround = false; body.ground = null; airT = 1; if (action != null && action.kind != "attack") Cancel(); Game.sound.Play("jump");
    }
    void Dodge()
    {
        if (!CanSpend || !body.onGround && body.coyote <= 0 && airDodge-- <= 0) { dodgeBuf = 0; return; } dodgeBuf = 0; Spend(DodgeCost); blocking = false; dodgeDir = wish.sqrMagnitude > .05f ? wish.normalized : U.Dir(yaw); yaw = U.Yaw(dodgeDir); Begin("dodge", "dodge", DodgeTime, yaw); iframes = Mathf.Max(iframes, .35f); Game.rpg.Dodged(); if (body.vel.y < 0) body.vel.y = 0; if (kind.cost > 0) { Fx.Burst("warp", Mid, Own, .7f); Fx.Burst("stars", Mid, Own, 1, default, 10); later.Add((DodgeTime * .75f, () => Fx.Burst("starburst", Mid, Own, .4f))); } /* a wizard goes as a comet */ else if (body.onGround) Fx.Burst("dust", pos, null, .7f, default, 8); Game.sound.Play("dodge");
    }
    void Approach(float x, float z, float rate, float dt) { var v = Vector2.MoveTowards(new Vector2(body.vel.x, body.vel.z), new Vector2(x, z), rate * dt); body.vel.x = v.x; body.vel.z = v.y; }
    static void Tick(ref float v, float dt) => v = Mathf.Max(0, v - dt);

    public void Update(float dt)
    {
        dt = Mathf.Min(dt, .1f); helping = false; var inp = Game.input; var mv = inp.move; if (!alive) { body.vel.x = U.Damp(body.vel.x, 0, 6, dt); body.vel.z = U.Damp(body.vel.z, 0, 6, dt); if (dt > 0 && pos.y > Game.level.killY) phys.Move(body, dt); Game.arena.Hold(body); UpdateWaves(dt); Sync(dt); marker.SetActive(false); return; }
        float mh = maxHp; if (seenHp > 0 && mh != seenHp) hp = Mathf.Clamp01(hp / seenHp) * mh; seenHp = mh; hp = Mathf.Max(hp, 1); energy = Mathf.Clamp(energy, 0, maxEnergy); stamina = Mathf.Clamp(stamina, 0, maxStamina); // new gear keeps the ratio, it must not heal
        Tick(ref iframes, dt); Tick(ref grace, dt); Tick(ref stun, dt); Tick(ref stunImmune, dt); Tick(ref rootT, dt); Tick(ref pushT, dt); Tick(ref climbCd, dt); Tick(ref potionCd, dt); Tick(ref slowT, dt); Tick(ref staminaDelay, dt); Tick(ref attackBuf, dt); Tick(ref heavyBuf, dt); Tick(ref jumpBuf, dt); Tick(ref dodgeBuf, dt); Tick(ref abilityBuf, dt); combatT += dt;
        var arts = Game.rpg.cls.abilities; foreach (var a in arts) cd[a.id] = Mathf.Max(0, cd[a.id] - dt); if (Twice is { } two && waveUsed > 0 && cd[two.id] <= 0 && --waveUsed > 0) cd[two.id] = two.cooldown; UpdateGifts(dt); if (shield > 0) { shieldT -= dt; if (shieldT <= 0) { EndShield(); shield = Mathf.Max(0, shield - mh * .5f * dt); } }
        var st = Game.rpg.st; energy = Mathf.Min(maxEnergy, energy + st[Stat.EnergyRegen] * dt); if (staminaDelay <= 0) stamina = Mathf.Min(maxStamina, stamina + st[Stat.StaminaRegen] * (blocking ? .35f : 1) * dt); if (exhausted && stamina > maxStamina * .22f) exhausted = false; if (combatT > 6 && !Versus.On) Regen(mh * .02f * dt);
        wish = U.Dir(camYaw) * mv.y + U.Right(camYaw) * mv.x; if (inp.Pressed("attack")) attackBuf = .38f; if (inp.Pressed("heavy")) heavyBuf = .38f; if (inp.Pressed("jump")) jumpBuf = .15f; if (inp.Pressed("dodge")) dodgeBuf = .22f; for (int i = 0; i < 4; i++) if (inp.Pressed("ability" + (i + 1))) { abilityBuf = .35f; abilityId = arts[i].id; }
        pressGap += dt; if (inp.Pressed("block")) { freshBlock = pressGap > .35f; pressGap = 0; } // holding or mashing the key gives no free parries
        if (lockOn != null && (!Valid(lockOn) || Vector3.Distance(lockOn.pos, pos) > 34)) { bool dead = !Valid(lockOn); lockOn = null; if (dead) lockOn = FindTarget(13, camYaw, U.Tau); } if (inp.Pressed("lockon")) lockOn = lockOn != null ? null : FindTarget(26, camYaw, 1.8f); if (inp.Pressed("potion") && stun <= 0) TryPotion();
        UpdateWrap(dt); float adt = dt; if (hitStop > 0) { Tick(ref hitStop, dt); adt = dt * .08f; } // slows only the hero's animation, never the physics
        if (mantling) UpdateMantle(dt); else if (climbing) UpdateClimb(dt, mv); else UpdateFree(dt, adt, mv); UpdateBurn(dt); if (alive) UpdatePoison(dt); if (alive && (pos.y < Game.level.killY || Game.level.Deadly(pos))) FallRespawn(); if (alive) Game.arena.Hold(body); UpdateWaves(dt); Sync(adt); Mark();
    }

    void UpdateFree(float dt, float adt, Vector2 mv)
    {
        var inp = Game.input; if (action?.kind == "attack") comboT = ComboWindow; else Tick(ref comboT, dt); if (comboT <= 0) comboNext = "attack1"; bool free = stun <= 0;
        if (action != null)
        {
            var a = action; a.t += adt; float q = a.t / a.dur;
            if (a.kind == "attack") { TrailOn(q > .24f && q < .8f); if (Valid(a.target) && q < .45f) a.yaw = YawTo(a.target); yaw = U.DampAngle(yaw, a.yaw, 22, dt); if (!a.hit && q >= .5f) { a.hit = true; comboNext = Swings[a.name].next; Strike(); } }
            else if (a.kind == "ability") { if (Sight(a.id) > 0) { if (Valid(a.target) && q < .5f) a.yaw = YawTo(a.target); yaw = U.DampAngle(yaw, a.yaw, 24, dt); } if (!a.hit && q >= .5f) { a.hit = true; FireAbility(a.id); } } else if (a.kind == "parry") yaw = U.DampAngle(yaw, a.yaw, 20, dt);
            if (a.kind == "charge") UpdateCharge(dt); else if (a.kind is "ram" or "leap") UpdateCarry(dt); else if (a.kind == "aim") UpdateAim(dt); else if (q >= 1 && action == a) Cancel();
        }
        string busy = action?.kind; float k = action != null ? action.t / action.dur : 1; bool hit = action?.hit ?? false;
        if (free)
        {
            bool chain = action == null || busy == "attack" && hit && k > .68f || busy == "ability" && hit && k > .7f || busy == "dodge" && k > .7f || busy == "parry" && k > .25f;
            if (dodgeBuf > 0 && busy is not ("dodge" or "leap") && rootT <= 0) Dodge();
            else if (chain) { if (abilityBuf > 0 && TryAbility(abilityId)) abilityBuf = 0; else if (heavyBuf > 0) { if (inp.Down("heavy") && CanSpend) StartCharge(); else if (!StartAttack(true)) heavyBuf = 0; } else if (attackBuf > 0 || inp.Down("attack") && busy == "attack" && k > .85f) StartAttack(false); }
            if (jumpBuf > 0 && rootT <= 0 && action?.kind is not ("dodge" or "charge" or "ram" or "leap") && !(action?.kind == "attack" && !action.hit)) Jump();
        }
        if (free && inp.Down("block") && body.onGround && (action == null || action.kind == "attack" && action.hit && action.t / action.dur > .7f) && !exhausted) { if (!blocking) { Cancel(); blocking = true; blockT = 0; parryReady = freshBlock; freshBlock = false; } else blockT += dt; } else blocking = false;

        // horizontal speed
        busy = action?.kind; float wl = Mathf.Min(1, wish.magnitude), mul = Game.rpg.st[Stat.Speed]; bool moving = wl > .05f && free && rootT <= 0 && busy != "charge", canSprint = moving && inp.Down("sprint") && busy == null && !blocking && !exhausted && stamina > 0; if (canSprint && body.onGround) { Spend(SprintCost * dt); staminaDelay = .35f; } sprinting = canSprint && (body.onGround || sprinting);
        float sp = (sprinting ? Sprint : Run) * mul * wl, rate = body.onGround ? moving ? 46 : 58 : 17; if (blocking) sp *= .42f; if (slowT > 0) sp *= .5f; if (busy == "drink") sp *= .55f; if (busy is "ability" or "parry") sp *= .25f; if (busy == "aim") sp *= .5f; if (!free) sp = 0; if (pushT > 0) rate = 14;
        if (busy == "dodge") { float s = DodgeSpeed * mul * (1 - U.Smooth(.45f, 1, action.t / action.dur) * .5f); body.vel.x = dodgeDir.x * s; body.vel.z = dodgeDir.z * s; }
        else if (busy is "ram" or "leap") { }
        else if (busy == "attack" && kind.shot != null) Approach(moving ? wish.x / wl * sp * .45f : 0, moving ? wish.z / wl * sp * .45f : 0, rate, dt); // whoever throws keeps moving
        else if (busy == "attack" && pushT <= 0)
        {
            var l = Vector3.zero; float q = action.t / action.dur; if (q < .55f) { float s = 2.4f * (.4f + wl); if (Valid(action.target)) s = Mathf.Clamp((U.Flat(action.target.pos, pos) - action.target.radius - R - .75f) / Mathf.Max(.08f, (.5f - q) * action.dur), 0, 9); var f = U.Dir(action.yaw); l = f * s; if (body.onGround && phys.Ground(pos.x + f.x * .8f, pos.z + f.z * .8f, pos.y + .5f) < pos.y - 1) l = Vector3.zero; } // never lunge off a ledge
            Approach(l.x, l.z, body.onGround ? 60 : 17, dt);
        }
        else Approach(moving ? wish.x / wl * sp : 0, moving ? wish.z / wl * sp : 0, rate, dt);
        if (busy is null or "drink") { if (Valid(lockOn) && !sprinting && body.onGround) yaw = U.DampAngle(yaw, YawTo(lockOn), 14, dt); else if (blocking) { var t = FindTarget(6, camYaw, 2.6f); yaw = U.DampAngle(yaw, t != null ? YawTo(t) : camYaw, 14, dt); } else if (moving) yaw = U.DampAngle(yaw, U.Yaw(wish), body.onGround ? 15 : 8, dt); }

        // grab a face that can be climbed
        if (moving && climbCd <= 0 && (busy == null || busy == "dodge" && !body.onGround)) { var f = wish.normalized; int c = phys.FindClimb(pos, f, R, body.onGround ? .3f : .5f); if (c >= 0 && -Vector3.Dot(f, phys.climbs[c].normal) > .5f && body.vel.y < 7.5f) { climbPush += dt; if (climbPush > (body.onGround ? .07f : 0)) { StartClimb(c, mv); return; } } else climbPush = 0; } else climbPush = 0;
        if (busy is not ("dodge" or "ram" or "leap")) foreach (var e in Game.foes.list) // bodies push each other apart; a dodge passes through
        {
            if (!Valid(e)) continue; float dx = pos.x - e.pos.x, dz = pos.z - e.pos.z, min = R + e.radius * .9f, l = Mathf.Sqrt(dx * dx + dz * dz); if (l >= min || pos.y > e.pos.y + e.height || pos.y + H < e.pos.y) continue; var n = l > 1e-3f ? new Vector3(dx / l, 0, dz / l) : U.Dir(yaw + 1); float vn = body.vel.x * n.x + body.vel.z * n.z, want = Mathf.Min(6, (min - l) * 14); if (vn < want) body.vel += n * (want - vn);
        }
        bool wasGround = body.onGround; float vy = body.vel.y; if (busy == "dodge" && !wasGround && vy < 0) body.vel.y += Phys.Gravity * dt * .6f; if (rootT > 0) body.vel = new Vector3(0, Mathf.Min(body.vel.y, 0), 0); if (dt > 0) { var tug = pull; pull = default; body.vel += tug; phys.Move(body, dt); body.vel -= tug; }
        if (!body.onGround) { airT += dt; return; }
        if (!wasGround && airT > .12f) { float s = Mathf.Max(body.landSpeed, -vy); if (s > 2.5f) Game.sound.Play("land", Mathf.Clamp(s / 14, .25f, 1.2f)); if (s > 6 && action == null) model.Play("land", s > 15 ? .4f : .22f); if (s > 13) { Fx.Burst("dust", pos, null, 1.2f); Fx.Shake(Mathf.Clamp(s * .012f, .1f, .4f), .2f); slowT = .22f; } }
        airT = 0; airJumps = airDodge = 1; float v = body.vel.Y(0).magnitude; if (v > 1 && busy != "dodge") { stepDist += v * dt; if (stepDist > (sprinting ? 2.7f : 1.9f)) { stepDist = 0; Game.sound.Step(body.ground?.surface ?? "grass"); if (sprinting) Fx.Burst("dust", pos, null, .35f, default, 3); } }
    }
    void Mark() { marker.SetActive(lockOn != null); if (lockOn == null) return; var t = marker.transform; var c = Game.cam.transform; t.position = lockOn.pos.Up(lockOn.height * .6f); t.rotation = c.rotation; t.localScale = Vector3.one * (Mathf.Clamp(Vector3.Distance(t.position, c.position) * .045f, .25f, 1.4f) * (1 + .08f * Mathf.Sin(Game.time * 6))); }

    // ---------------------------------------------------------------- camera
    float zoom = 4.7f, zoomT = 4.7f, dist = 4.7f, fovNow = 60, idleLook = 9, shoulder = .5f, lift, cutT, cutDur = 1; bool snap = true; Vector3 follow, cutPos; Quaternion cutRot;
    /** Free distance from a point along a direction, with a margin. */
    float Sweep(Vector3 from, Vector3 dir, float len, float margin)
    {
        var h = phys.Ray(from, dir, len + margin, true); if (!h.any) return len; float t = h.dist; if (h.solid == null) { float lo = Mathf.Max(0, t - .25f), hi = t + .25f; for (int i = 0; i < 5; i++) { float m = (lo + hi) / 2; if (from.y + dir.y * m < phys.HeightAt(from.x + dir.x * m, from.z + dir.z * m)) hi = m; else lo = m; } t = lo; } return Mathf.Clamp(t - margin, 0, len); // the ground is only sampled roughly by the ray: refine it so the camera does not jitter
    }
    /** Shortens the camera's distance so it does not end up inside the boss. */
    static float ClearOf(Foe b, Vector3 from, Vector3 dir, float len) { if (b is not { alive: true, active: true }) return len; bool In(Vector3 q) => U.Flat(q, b.pos) < b.radius + .5f && q.y > b.pos.y - .5f && q.y < b.pos.y + b.height; if (In(from)) return len; for (float t = .35f; t < len; t += .15f) if (In(from + dir * t)) return t - .15f; return len; }
    public void UpdateCamera(float dt)
    {
        dt = Mathf.Min(dt, .1f); bool playing = Game.state == "playing"; var look = playing ? Game.input.look : Vector2.zero; idleLook = look != Vector2.zero ? 0 : idleLook + dt; var boss = Game.foes.boss; if (playing) zoomT = Mathf.Clamp(zoomT + Game.input.wheel * .7f, 2.6f, 9); zoom = U.Damp(zoom, zoomT, 10, dt); float want = zoom; if (alive && !Climbing && boss is { active: true, alive: true } && !Valid(lockOn)) want += 1.4f; // room to see the boss
        if (Valid(lockOn) && alive) { float h = U.Flat(lockOn.pos, pos), dy = lockOn.pos.y + lockOn.height * .5f - (pos.y + 1.4f); if (h > .6f) camYaw = U.DampAngle(camYaw, YawTo(lockOn), 7, dt); camPitch = U.Damp(camPitch, Mathf.Clamp(.24f - Mathf.Atan2(dy, Mathf.Max(h, 2)) * .55f, -.5f, .75f), 5, dt); want += Mathf.Clamp((lockOn.height - 2) * .55f, 0, 2.4f); }
        else
        {
            camYaw = U.Wrap(camYaw + look.x); camPitch = Mathf.Clamp(camPitch + look.y, -1, 1.3f);
            if (climbing) { want += .9f; if (idleLook > .6f) { camYaw = U.DampAngle(camYaw, U.Yaw(-climb.normal), 2.6f, dt); camPitch = U.Damp(camPitch, -.28f, 2.2f, dt); } } else if (mantling && idleLook > .6f) camPitch = U.Damp(camPitch, .2f, 4, dt); else if (!alive) { camYaw = U.Wrap(camYaw + dt * .18f); camPitch = U.Damp(camPitch, .5f, 1.2f, dt); }
        }
        var here = !alive && !Down && (fallen || Game.Waiting) && Game.heroes.Find(h => h != (IHero)this && h.alive) is { } seen ? seen.pos : pos; /* who waits to rise watches a friend */ if ((follow - here).sqrMagnitude > 100) snap = true; if (snap) follow = here; else { follow = new Vector3(U.Damp(follow.x, here.x, 20, dt), Mathf.Clamp(U.Damp(follow.y, here.y, body.onGround || climbing ? 11 : 15, dt), here.y - 1.3f, here.y + 1.3f), U.Damp(follow.z, here.z, 20, dt)); var e = Vector3.ClampMagnitude((follow - here).Y(0), 1); follow = (here + e).Y(follow.y); } // tight sideways, softer up and down so stairs do not shake the view
        float cp = Mathf.Cos(camPitch); var view = (U.Dir(camYaw) * cp).Y(-Mathf.Sin(camPitch)); var side = U.Right(camYaw); var head = follow.Up(1.55f); head.y = Mathf.Max(head.y, phys.HeightAt(head.x, head.z) + .4f); shoulder = U.Damp(shoulder, Sweep(head, side, climbing ? .2f : kind.shot != null ? 1.05f : .8f, .25f), 12, dt); var pivot = head + side * shoulder;
        float room = Sweep(pivot, -view, want, .28f), free = Mathf.Max(.35f, ClearOf(boss, pivot, -view, room)), cramped = Climbing || !alive ? 0 : 1 - U.Smooth(1.2f, 2.7f, room); lift = snap ? cramped : U.Damp(lift, cramped, cramped > lift ? 9 : 4, dt); dist = snap ? free : Mathf.Min(U.Damp(dist, free, free < dist ? 30 : 5, dt), free + .25f); var cam = Game.cam; var p = pivot - view * dist; var aim = pivot + view * 6;
        if (lift > .01f) // a wall right behind the hero: the camera climbs first, then draws back over the top of it, and looks over the hero at the enemy
        {
            float up = Sweep(p, Vector3.up, 1.7f, .3f) * Mathf.Min(1, lift * 2); p.y += up; var back = -U.Dir(camYaw); float far = 2.4f * Mathf.Max(0, lift * 2 - 1); p += back * ClearOf(boss, p, back, Sweep(p, back, far, .3f)); aim = pivot + view * Mathf.Lerp(6, 9, lift);
        }
        p.y = Mathf.Max(p.y, phys.HeightAt(p.x, p.z) + .3f); var rot = Quaternion.LookRotation(aim - p);
        cutT = snap ? 0 : Mathf.Max(0, cutT - dt); if (cutT > 0) { float k = U.Smooth(0, 1, 1 - cutT / cutDur); p = Vector3.Lerp(cutPos, p, k).Up(Mathf.Sin(Mathf.PI * k) * 1.2f); rot = Quaternion.Slerp(cutRot, rot, k); } cam.transform.SetPositionAndRotation(p + Fx.shake, rot); Game.arena.Open(p, pos);
        fovNow = snap ? 60 : U.Damp(fovNow, 60 + (sprinting && body.vel.Y(0).magnitude > Run ? 7 : Dodging ? 3 : 0), 6, dt); cam.fieldOfView = fovNow; model.Show(dist > .75f || lift > .4f); snap = false; // never look through the inside of the hero
    }
    /** Moves the camera from where a cutscene left it to behind the hero, looking at e. */
    public void TakeCamera(Foe e, float seconds = 1.3f) { var c = Game.cam; cutPos = c.transform.position; cutRot = c.transform.rotation; cutT = cutDur = seconds; follow = pos; dist = zoom; fovNow = c.fieldOfView; yaw = camYaw = YawTo(e); camPitch = Mathf.Clamp(-Mathf.Atan2(e.height * .5f - 1.6f, U.Flat(e.pos, pos)), -.45f, .1f); }
}
