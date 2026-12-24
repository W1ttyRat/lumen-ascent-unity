// What the Stoneheart, the Starweaver and the Lanternkeeper can do: weapons that throw, their abilities, and the healing, shields and circles a whole party shares.
using System; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;

public partial class Player
{
    static readonly Color Frost = U.Hex(0x7fd8ff), Ember = U.Hex(0xff8a30); Rpg Rules => Game.rpg; Color Own => Rules.cls.color; bool Is(string id) => action?.id == id;
    static string Voice(string id) => id switch { "arrow" => "arrow_shoot", "challenge" => "boss_roar", "ram" => "swing_heavy", "dome" or "sanctuary" or "dawn" => "aegis", "mountain" => "jump", "comet" or "moths" => "fire_cast", "stillness" => "ice_cast", "blink" => "dodge", "starfall" => "nova", "mend" => "wave", _ => id };
    /** How far an ability looks for an enemy to turn to; 0 for those that need none. */
    static float Sight(string id) => id switch { "arrow" => 42, "wave" => 24, "comet" => 17, "starfall" => 15, "ram" => 14, "mountain" => 13, _ => 0 };

    // ---------------------------------------------------------------- weapons that throw
    void Throw(Swing s, float power, bool heavy, bool fin)
    {
        var a = action; int n = kind.count + (fin && kind.count > 1 ? 2 : 0); float cost = kind.cost * (heavy ? 1.5f + power * 2 : 1); bool dry = energy < cost; if (kind.cost > 0) energy = Mathf.Max(0, energy - cost); float mult = s.mult * kind.mult * (1 + 1.7f * power) * (dry ? .35f : 1), big = kind.size * (fin ? 1.35f : 1) * (1 + .5f * power) * (dry ? .6f : 1); // without energy only a spark is left
        for (int i = 0; i < n; i++)
        {
            var w = Loose(kind.shot, a.target, (i - (n - 1) / 2f) * kind.spread, mult, kind.speed, kind.reach, .55f + big * .4f, big, Tint); w.how = heavy ? "heavy" : "shot"; w.knock = s.knock * kind.knock; w.stagger = s.stagger * kind.stagger; w.element = element; w.fin = fin; w.home = kind.home; w.prey = a.target; w.gain = kind.cost > 0 ? 0 : (heavy ? 5 : 3) / (float)kind.count; w.mend = kind.mend; if (kind.blast > 0 && !dry) { w.blast = kind.blast * (fin ? 1.4f : 1) * (1 + .4f * power); w.share = .4f; } if (kind.home > 0 && !Valid(w.prey)) w.home = 0;
        }
        hitStop = 0; Fx.Shake(s.shake * .5f, .12f);
    }
    /** Something of ours that flies: from the chest, at t or straight ahead. */
    Wave Loose(string shot, Foe t, float off, float mult, float speed, float range, float radius, float size, Color c, Vector3? from = null, Vector3? dir = null)
    {
        var w = new Wave { id = "", how = "wave", speed = speed, range = range, radius = radius, knock = 4, stagger = .5f, pos = from ?? Mid + U.Dir(yaw) * .5f, mult = mult, dir = dir ?? U.Dir(yaw), color = c }; if (dir != null) w.aimed = true;
        else if (Valid(t)) { var d = (t.pos.Up(t.height * .5f) - w.pos).normalized; w.aimed = Mathf.Abs(d.y) > .12f; w.dir = w.aimed ? d : d.Y(0).normalized; } if (off != 0) w.dir = Quaternion.Euler(0, off * Mathf.Rad2Deg, 0) * w.dir;
        w.fx = new Fx.Shot(shot, w.pos, c, size); w.fx.go.transform.rotation = Quaternion.LookRotation(w.dir); waves.Add(w); return w;
    }
    Foe Closest(Vector3 p, float r, ICollection<Foe> not = null) { Foe b = null; foreach (var e in Game.foes.list) if (Valid(e) && (not == null || !not.Contains(e))) { float d = Vector3.Distance(e.pos, p); if (d < r) { r = d; b = e; } } return b; }
    void Seek(Wave w, float dt) { if (!Valid(w.prey) || w.hit.Contains(w.prey)) w.prey = Closest(w.pos, 12, w.hit); if (w.prey == null) return; w.aimed = true; var to = w.prey.pos.Up(w.prey.height * .5f) - w.pos; w.dir = Vector3.Slerp(w.dir, to.normalized, 1 - Mathf.Exp(-w.home * dt * Mathf.Clamp(9 / Mathf.Max(1, to.magnitude), 1, 4))).normalized; }

    /** What a charged blow lets loose besides itself, by class and stage. */
    void Unleash(int stage, Foe t)
    {
        var way = U.Dir(yaw); var at = pos + way * (1.7f + kind.range); var F = Game.foes; switch (Rules.cls.id)
        {
            case "dawnblade": Fx.Burst("sunfall", at, Tint, .35f + .3f * stage); if (stage > 1) for (int i = stage == 3 ? -1 : 0; i <= (stage == 3 ? 1 : 0); i++) { var w = Loose("lumenwave", t, i * .32f, .25f * stage, 25, 5 + 3 * stage, 1, .8f + .25f * stage, Tint); w.pierce = true; w.element = element; } break;
            case "stoneheart": // the ground itself goes on with the blow
                { var c = pos; for (int i = 0; i < 1 + 2 * stage; i++) { var p = c + way * (1.8f + kind.range + i * 1.25f); p.y = phys.Ground(p.x, p.z, c.y + 1); if (Mathf.Abs(p.y - c.y) > 2.5f) break; later.Add((.02f + i * .055f, () => { F.DamageRadius(p, 1.5f, .3f + .12f * stage, new Blow { knock = 2, stagger = .7f, kind = "nova" }); Fx.Burst("upheaval", p, Own, .45f + .2f * stage); Game.sound.Play("stone_crumble", .5f, p); })); } if (stage > 2) Shield(maxHp * .08f); break; }
            case "starweaver": Fx.Burst("starburst", Mid + way * .8f, Tint, .4f + .3f * stage); if (stage > 1) for (int i = 0; i < stage * 2; i++) { var w = Loose("dawnarrow", null, 0, .22f, 17, 15, .7f, .5f, Tint, Mid, (U.Dir(yaw + (i - stage + .5f) * .5f) + Vector3.up * .35f).normalized); w.home = 6; w.prey = t; } break;
            default: Fx.Burst("dawnlight", at, Tint, .25f + .2f * stage); Send("glow", 12, .015f * stage * (1 + Rules.Sum("heal")), 0, 0); if (stage > 2) { var g = at.Y(phys.Ground(at.x, at.z, at.y + 1)); Gift("fire", g, 3.2f, .16f, 4, 0, true); Net.Boon("fire", g, 3.2f, 0, 4, 0); } break;
        }
    }

    // ---------------------------------------------------------------- abilities
    bool Art(string id, int r, float m, float heal, Foe t)
    {
        var F = Game.foes; var at = pos;
        switch (id)
        {
            case "challenge": { float R = r > 0 ? 18 : 12; guardT = r > 0 ? 9 : 6; int n = F.Taunt(this, R, guardT); Fx.Burst("shout", Mid, Own, R / 9); Fx.Shake(.4f, .5f); if (r > 1 && n > 0) Shield(maxHp * .05f * Mathf.Min(n, 8)); if (r > 2) F.DamageRadius(pos, 7, m, new Blow { knock = 3, stagger = 1.4f, kind = "nova" }); break; }
            case "dome": Fx.Burst("hearth", pos, Own, r > 0 ? 1.4f : 1); Fx.Shake(.25f, .3f); Game.sound.Play("slam", .7f); Send("dome", 5 * (r > 0 ? 1.4f : 1), 1, 7 + Rules.Sum("domelong"), r); break;
            case "sanctuary": Fx.Burst("dawnlight", pos, Own, r > 0 ? 1.2f : .9f); Send("sanctuary", 5 * (r > 0 ? 1.4f : 1), heal, 9 + Rules.Sum("domelong"), r); break;
            case "comet": Comet(t, 0, m, r); if (r > 1) { later.Add((.16f, () => Comet(t, -.13f, m * .4f, 0, .6f))); later.Add((.3f, () => Comet(t, .13f, m * .4f, 0, .6f))); } break;
            case "stillness":
                {
                    float R = r > 0 ? 8 : 6; void Cold(float k) { F.DamageRadius(at, R, m * k, new Blow { knock = 1, kind = "nova", stagger = .4f }); foreach (var e in F.list.ToArray()) if (Valid(e) && U.Flat(e.pos, at) < R + e.radius) F.Afflict(e, "ice", 0, 0, true); Fx.Burst("frost", at.Up(.6f), Frost, R / 6); Game.sound.Play("ice_hit", 1, at); Fx.Shake(.25f * k, .3f); } Cold(1); if (r > 1) later.Add((.9f, () => Cold(.5f)));
                    if (r > 2) for (int i = 0; i < 12; i++) { var w = Loose("iceshard", null, i * U.Tau / 12, m * .35f, 19, 14, .7f, 1, Frost); w.pierce = true; } break;
                }
            case "blink": Blink(r, m); break;
            case "starfall":
                {
                    var c = spot ?? (Valid(t) ? t.pos : pos + U.Dir(yaw) * 8); spot = null; int n = r > 0 ? 18 : 12; void Star(Vector3 p, float k, float size, float burst) { p.y = phys.Ground(p.x, p.z, c.y + 3); var up = phys.Ray(p.Up(1), Vector3.up, 13); var w = Loose("fireball", null, 0, m * k, 30, 40, .5f, size, Own, p.Up(up.any ? Mathf.Max(3, up.dist) : 14), new Vector3(.12f, -1, .05f).normalized); w.falls = true; w.blast = burst; w.share = 1; }
                    for (int i = 0; i < n; i++) { float a = i * 2.4f, q = Mathf.Sqrt((i + .5f) / n) * 5; int k = i; later.Add((.1f + i * 2f / n, () => Star((Valid(t) && k % 3 == 0 ? t.pos : c) + U.Dir(a) * (k % 3 == 0 ? q * .3f : q), 1, .8f, r > 1 ? 3 : 2.1f))); } if (r > 2) later.Add((2.5f, () => Star(Valid(t) ? t.pos : c, 4, 2.2f, 5.5f))); Fx.Burst("sky", pos, Own); Fx.Mark(2, c.Y(phys.Ground(c.x, c.z, c.y + 1)), 5.5f, 2.8f, Own, 1.2f); break;
                }
            case "mend": Send("mend", 16, heal, r > 1 ? 8 : 0, r + (Rules.Sum("mercy") > 0 ? 10 : 0)); if (Rules.Sum("kindle") > 0) Send("shield", 16, Rules.Sum("kindle"), 0, 0); Fx.Burst("dawnlight", pos, Own, .8f); if (r > 2) F.DamageRadius(pos, 7, m, new Blow { knock = 4, kind = "nova" }); break;
            case "moths":
                {
                    int n = r > 0 ? 8 : 5; Fx.Burst("wings", Mid + U.Dir(yaw) * .5f, Ember); for (int i = 0; i < n; i++) { int k = i; later.Add((i * .06f, () => { var w = Loose("dawnarrow", null, 0, m, 15, 34, .8f, .45f, Ember, Mid.Up(.4f), (U.Dir(yaw + (k - (n - 1) / 2f) * .42f) + Vector3.up * .55f).normalized); w.home = 6; w.mend = heal; w.bites = r > 2 ? 2 : 1; w.gain = 0; })); } break;
                }
            case "dawn": Send("rise", 40, r > 1 ? 1 : .5f, 0, 0); Send("shield", 40, heal, 0, 0); if (r > 1) Send("mend", 40, .5f, 0, 0); if (r > 2) Send("ward", 40, 1, 12, 0); Fx.Burst("dawnlight", pos, Own, 2); Fx.Burst("nova", Mid, Own, 1.6f); Fx.Shake(.3f, .5f); break;
            default: return false;
        }
        return true;
    }
    // ---------------------------------------------------------------- aiming at the ground
    const float Reach = 22; Vector3? spot; bool loose; Vector3 mark; Fx.Decal ring; static string KeyOf(string id) => "ability" + (Array.FindIndex(Game.rpg.cls.abilities, a => a.id == id) + 1);
    /** While the key is held a circle follows the crosshair. Letting go casts there; a quick tap looks for an enemy by itself. */
    void StartAim(string id) { Begin("charge", "aim", 30, camYaw).id = id; blocking = false; mark = Crosshair(); ring = Fx.Mark(3, mark, 5.5f, 1, Own, 1.4f); ring.loop = true; }
    void UpdateAim(float dt)
    {
        var a = action; combatT = 0; var to = Crosshair(); if ((to - mark).sqrMagnitude > .01f || !ring.active) { mark = to; ring.Set(3, mark, 5.5f, 1, Own * 1.4f, 0, 5.5f, 1, 0); } ring.mat.SetFloat("_T", .5f + .4f * Mathf.Sin(Game.time * 5)); yaw = U.DampAngle(yaw, U.Yaw(mark - pos), 16, dt);
        if (Game.input.Down(KeyOf(a.id))) return; spot = a.t < .18f ? null : mark; Cancel(); model.Stop(); loose = true; if (!TryAbility(a.id) || action == null) spot = null; loose = false;
    }
    /** The ground under the crosshair, at most Reach away. An enemy under it counts as its feet. */
    Vector3 Crosshair()
    {
        var c = Game.cam.transform; var o = c.position; var d = c.forward; if (Valid(lockOn)) return lockOn.pos; Foe on = null; float best = 60; var h = phys.Ray(o, d, 60); if (h.any) best = h.dist;
        foreach (var e in Game.foes.list) { if (!Valid(e)) continue; var m = e.pos.Up(e.height * .5f); float q = Vector3.Dot(m - o, d); if (q > 1 && q < best && Vector3.Distance(o + d * q, m) < e.radius + e.height * .3f) { best = q; on = e; } }
        var p = on != null ? on.pos : o + d * Mathf.Max(0, best - .4f); var f = (p - pos).Y(0); if (f.magnitude > Reach) p = (pos + f.normalized * Reach).Y(p.y); p.y = phys.Ground(p.x, p.z, p.y + 1); return p;
    }
    void Comet(Foe t, float off, float m, int r, float size = 1) { var w = Loose("fireball", t, off, m * .4f, 25, 18, .8f, size * 1.15f, Own); w.blast = (r > 0 ? 4.8f : 3.2f) * Mathf.Sqrt(size); w.share = 2; w.burns = r > 2 ? m * .16f : 0; }
    /** The farthest place in reach where there is floor; gaps are stepped over, walls are not. */
    void Blink(int r, float m)
    {
        var d = wish.sqrMagnitude > .05f ? wish.normalized : U.Dir(camYaw); float far = Mathf.Min(9, phys.Ray(Mid, d, 9.5f) is { solid: not null } h ? h.dist - R - .1f : 9); far = Mathf.Min(far, Game.arena.Room(pos, d, 9.4f) - .4f); /* not over the ring of a boss fight */ var to = pos; for (float q = .5f; q <= far; q += .5f) { var p = pos + d * q; float g = phys.Ground(p.x, p.z, pos.y + 1.3f, .3f); if (g > pos.y - 7 && g > Game.level.killY && !Game.level.Deadly(p.Y(g + .05f)) && phys.HeightAt(p.x, p.z) < pos.y + 1.3f) to = p.Y(Mathf.Max(g + .02f, Mathf.Min(pos.y, g + 3))); }
        void Stars(Vector3 p) { Game.foes.DamageRadius(p, 3.6f, m, new Blow { knock = 5, kind = "nova" }); Fx.Burst("nova", p.Up(1), Own, .55f); Fx.Burst("warp", p.Up(1), Own); }
        Stars(pos); pos = to; body.vel = Vector3.zero; body.ground = null; yaw = U.Yaw(d); iframes = Mathf.Max(iframes, .45f); if (r > 1) Stars(pos); else Fx.Burst("warp", Mid, Own); if (r > 2) Shield(maxHp * .12f); Quicken(Rules.Sum("rewind"), "blink"); model.ResetCape();
    }
    /** Takes seconds off all abilities but one. */
    void Quicken(float s, string but) { if (s > 0) foreach (var a in Rules.cls.abilities) if (a.id != but) cd[a.id] = Mathf.Max(0, cd[a.id] - s); }

    // the two that carry the hero along
    Vector3 rushDir; float leapSpeed; bool Rushing => action?.kind == "ram"; bool Leaping => action?.kind == "leap"; readonly HashSet<Foe> trampled = new();
    void StartRam(float y) { action = new Act { name = "ram", kind = "ram", id = "ram", yaw = y, dur = Rpg.abilities["ram"].rank > 1 ? .75f : .5f }; model.Stop(); trail?.Stop(); rushDir = U.Dir(y); yaw = y; trampled.Clear(); model.Play("ram", action.dur); Fx.Burst("dust", pos, null, 1.2f); }
    void StartLeap(float y, Foe t) { action = new Act { name = "mountain", kind = "leap", id = "mountain", yaw = y, dur = 4 }; model.Stop(); trail?.Stop(); yaw = y; leapSpeed = Mathf.Clamp((Valid(t) ? U.Flat(t.pos, pos) - t.radius * .5f : wish.sqrMagnitude > .05f ? 7 : 0) / .8f, 0, 16); body.vel.y = 12.5f; body.onGround = false; body.ground = null; body.coyote = 0; airT = 1; model.Play("mountain", 1.6f); Fx.Burst("dust", pos, null, 1.4f); }
    void UpdateCarry(float dt)
    {
        var a = action; var F = Game.foes; int r = Rpg.abilities[a.id].rank; float m = Rpg.abilities[a.id].mult; combatT = 0; if (a.kind == "ram")
        {
            body.vel.x = rushDir.x * 17; body.vel.z = rushDir.z * 17; yaw = a.yaw; foreach (var e in F.list.ToArray()) if (Valid(e) && !trampled.Contains(e) && U.Flat(e.Near(pos + rushDir * .7f, out float er), pos + rushDir * .7f) < er + 1.2f && Mathf.Abs(e.pos.y - pos.y) < 2.5f) { trampled.Add(e); var side = (e.pos - pos).Y(0).normalized + rushDir; F.Damage(e, m, new Blow { knock = 9, stagger = 1.6f, kind = "heavy", dir = side }); Fx.Shake(.2f, .15f); if (r > 2) Quicken(1, "ram"); if (e.isBoss) a.t = a.dur; }
            Game.world.Smash(pos + rushDir, 1.3f); if ((a.spark -= dt) <= 0) { a.spark = .07f; Fx.Burst("upheaval", pos - rushDir * .8f, Own, .45f); } if (a.t < a.dur && !(a.t > .1f && body.vel.Y(0).magnitude < 3)) return; body.vel = body.vel.Y(0) * .25f; Cancel(); if (r > 0) { var b = pos + rushDir * 1.4f; F.DamageRadius(b, 4, m * .6f, new Blow { knock = 6, stagger = 1, kind = "nova" }); Fx.Burst("quake", b, Own, .7f); Fx.Shake(.35f, .3f); Game.sound.Play("slam", 1, b); model.Play("crash", .5f); } return;
        }
        iframes = Mathf.Max(iframes, .12f); if (Valid(lockOn)) a.yaw = YawTo(lockOn); yaw = U.DampAngle(yaw, a.yaw, 14, dt); body.vel.x = Mathf.Sin(a.yaw) * leapSpeed; body.vel.z = Mathf.Cos(a.yaw) * leapSpeed; if (!a.hit && body.vel.y < 0) { a.hit = true; if (r > 1) F.DamageRadius(pos.Y(phys.Ground(pos.x, pos.z, pos.y)), 9, m * .08f, new Blow { knock = -11, kind = "nova" }); } if (a.hit) body.vel.y -= 34 * dt;
        if (!(body.onGround && a.t > .15f) && a.t < 3) return; Cancel(); leapSpeed = 0; body.vel = Vector3.zero; model.Play("crash", .75f); var c = pos; void Crash(float R, float k) { F.DamageRadius(c, R, m * k, new Blow { knock = 9 * k, stagger = 2 * k, kind = "nova" }); Fx.Burst("quake", c, Own, R / 5); Fx.Shake(.6f * k, .5f); Game.sound.Play("slam", k, c); } Crash(5.5f, 1); if (r > 0) { later.Add((.35f, () => Crash(8, .4f))); later.Add((.7f, () => Crash(10.5f, .3f))); } if (r > 2) Shield(maxHp * .25f);
    }

    // ---------------------------------------------------------------- what heroes do for each other: every machine gives its own hero what reaches them
    class Circle { public string kind; public Vector3 pos; public float r, amount, t, tick, glow, hurt; public int rank; public bool mine; } readonly List<Circle> circles = new(); float guardT, wardT, hotT, hot, orbit, halo;
    /** In a circle of light a friend has set down: more damage. */
    public float Blessing => circles.Exists(c => c.kind == "sanctuary" && c.rank > 1 && In(c)) ? 1.2f : 1; bool In(Circle c) => U.Flat(c.pos, pos) < c.r && Mathf.Abs(c.pos.y - pos.y) < 4; bool Domed => circles.Exists(c => c.kind == "dome" && In(c)); public int Circles => circles.Count; public bool Guarded => guardT > 0 || Domed;
    public void Shield(float n) { if (!alive) return; shield = Mathf.Max(shield, Mathf.Round(n)); shieldT = 8; }
    void Send(string what, float r, float amount, float sec, int rank) { Gift(what, pos, r, amount, sec, rank, true); Net.Boon(what, pos, r, amount, sec, rank); }
    /** Something good for every hero near p. amount: a part of the life of whoever gets it. */
    public void Gift(string what, Vector3 p, float r, float amount, float sec, int rank, bool mine = false)
    {
        if (what is "dome" or "sanctuary" or "fire") { if (circles.Count > 12) circles.RemoveAt(0); circles.Add(new Circle { kind = what, pos = p, r = r, amount = amount, t = sec, rank = rank, mine = mine, hurt = amount }); bool on = Net.rec; Net.rec = false; Fx.Mark(what == "dome" ? 2 : 8, p, r, sec, Shade(what), 1.2f); if (what == "dome") for (int i = 0; i < 9; i++) Fx.Rise(p + U.Dir(i * U.Tau / 9) * r, 1.9f, U.Dir(i * U.Tau / 9) * -.16f, sec, i * .03f, Shade(what)); Net.rec = on; return; }
        if (Vector3.Distance(p, pos) > r) return; if (what == "rise") { Revive(amount); return; } if (!alive) return;
        switch (what)
        {
            case "mend": if (rank % 10 > 0) { if (burnN > 0 || poisonN > 0) Game.sound.Play("pickup"); burnN = poisonN = 0; if (wrapN > 0) Unwrap(false); } Heal(Mathf.Round(maxHp * amount * (rank > 9 && hp < maxHp * .4f ? 2 : 1))); if (sec > 0) { hotT = sec; hot = amount * maxHp / sec; } break;
            case "glow": Regen(maxHp * amount); healAcc += maxHp * amount; if (healAcc >= maxHp * .04f && hp < maxHp) { Popup(healAcc, true); healAcc = 0; } break;
            case "shield": Shield(maxHp * amount); Fx.Burst("magic", Mid, color, .7f); break;
            case "ward": wardT = sec; Fx.Burst("magic", Mid.Up(.6f), U.Hex(0xffe0a0)); break;
        }
    }
    static Color Shade(string kind) => kind switch { "dome" => Rpg.Classes[1].color, "fire" => Ember, _ => Rpg.Classes[3].color };
    void UpdateGifts(float dt)
    {
        bool sent = Net.rec; if (guardT > 0 && (orbit -= dt) <= 0) { orbit = .06f; float a = Game.time * 3.2f; for (int i = 0; i < 3; i++) Fx.Burst("ward", pos + U.Dir(a + i * U.Tau / 3) * .95f + Vector3.up * (.5f + .35f * Mathf.Sin(a * .7f + i)), Own, 1); } if (wardT > 0 && (halo -= dt) <= 0) { halo = .05f; Net.rec = false; Fx.Wisp(pos + U.Dir(Game.time * 5) * .4f + Vector3.up * 2.05f, Vector3.zero, U.Hex(0xffe0a0), 2, .1f, .5f, 1); Net.rec = sent; } Tick(ref guardT, dt); Tick(ref wardT, dt); if (hotT > 0) { hotT -= dt; Regen(hot * dt); }
        for (int i = circles.Count - 1; i >= 0; i--)
        {
            var c = circles[i]; c.t -= dt; bool on = Net.rec; var tint = Shade(c.kind); if ((c.glow -= dt) <= 0) { Net.rec = false; c.glow = c.kind == "dome" ? .9f : .28f; if (c.kind == "dome") Fx.Dome(c.pos, tint, .8f, c.r, 1.5f); else { var q = c.pos + U.Dir(Random.value * U.Tau) * (c.r * Mathf.Sqrt(Random.value)); Fx.Burst(c.kind == "fire" ? "fire" : "magic", q.Up(.3f), tint, c.kind == "fire" ? .6f : .3f, default, 8); } Net.rec = on; }
            if (In(c) && alive) { if (c.kind == "sanctuary") Regen(maxHp * c.amount * dt); else if (c.kind == "dome" && c.rank > 1) Regen(maxHp * .02f * dt); }
            if (c.mine && (c.tick -= dt) <= 0) { c.tick = .5f; if (c.kind == "fire") Game.foes.DamageRadius(c.pos, c.r, c.hurt, new Blow { kind = "nova", stagger = .05f }); else if (c.kind == "sanctuary" && c.rank > 2) foreach (var e in Game.foes.list.ToArray()) if (Valid(e) && U.Flat(e.pos, c.pos) < c.r) Game.foes.Afflict(e, "ice", 0, 0, false); }
            if (c.t > 0) continue; circles.RemoveAt(i); if (c.mine && c.kind == "dome" && c.rank > 2) { Game.foes.DamageRadius(c.pos, c.r + 1, 1.6f * Rules.spell, new Blow { knock = 11, stagger = 1, kind = "nova" }); Fx.Burst("nova", c.pos.Up(1), tint, c.r / 5); Game.sound.Play("shield_break", 1, c.pos); }
        }
    }
    /** What stands between the hero and a blow. */
    /** Everything that works on the hero right now: icon, colour, seconds left and what it does. */
    public IEnumerable<(string icon, Color c, float left, string name)> Working()
    {
        float Of(string k) { float m = 0; foreach (var c in circles) if (c.kind == k && In(c)) m = Mathf.Max(m, c.t); return m; } Color stone = Rpg.Classes[1].color, warm = Rpg.Classes[3].color, bad = U.Hex(0xe0756c);
        if (guardT > 0) yield return ("horn", stone, guardT, "30% less damage"); if (Of("dome") is > 0 and var d) yield return ("dome", stone, d, "Half damage"); if (shield >= 1) yield return ("shield", color, shieldT, $"Shield {Mathf.CeilToInt(shield)}"); if (Of("sanctuary") is > 0 and var s) yield return ("sanctuary", warm, s, Blessing > 1 ? "Healing, 20% more damage" : "Healing"); if (hotT > 0) yield return ("heart", warm, hotT, "Healing"); if (wardT > 0) yield return ("sun", warm, wardT, "Saved from death once");
        foreach (var x in Rules.Working()) yield return x; if (burnN > 0) yield return ("flame", bad, burnN - 1 + burnT, "Burning"); if (poisonN > 0) yield return ("drop", U.Hex(0x86c98a), poisonN - 1 + poisonT, "Poisoned"); else if (slowT > .3f) yield return ("boots", bad, slowT, "Slowed");
    }
    float Sheltered => (guardT > 0 ? .7f : 1) * (Domed ? .5f : 1);
    /** A friend's last gift: up again instead of falling. */
    bool Saved() { if (wardT <= 0) return false; wardT = 0; hp = Mathf.Round(maxHp * .33f); iframes = Mathf.Max(iframes, 1.5f); Fx.Burst("levelup", pos, U.Hex(0xffe0a0)); Game.sound.Play("heal"); return true; }
}
