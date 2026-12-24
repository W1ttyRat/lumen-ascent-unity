// The second half of every world: the way up is sealed, a gate next to it leads into the depths, and only the death of the mini-boss at their end breaks the seal. This file holds the plan, the state everybody in the party shares and the way in and out; the rooms themselves are in Rooms.cs.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine;
public partial class Depths
{
    /** Where the depths lie: far from everything else. */ public const float Far = 1500; public static bool Under(Vector3 p) => p.x > Far - 600; public static bool skip; // skip: for checks that need only the old world
    class Theme { public string place, rooms; public string[] foes, elites; public int light, fog, high; public float density = .016f, hemi = 1, sun = .3f, wall = 9, light2 = 1; public bool open; }
    static readonly Theme[] Themes =
    {
        new() { place = "the Barrow", rooms = "T:SBS H:2 K P G:SSCS A S:2 H:3", foes = new[] { "goblin", "goblin", "archer" }, elites = new[] { "brute" }, light = 0x9dffb0, fog = 0x0c1f18, high = 0x28443a },
        new() { place = "the Frozen Keep", rooms = "A G:MCSS H:2 S:3 K M T:BSBS H:3", foes = new[] { "wolf", "wolf", "wraith" }, elites = new[] { "frostguard" }, light = 0x8adcff, fog = 0x10283c, high = 0x3a5a78 },
        new() { place = "the Old Foundry", rooms = "T:FSFB H:2 K V A G:MCSF S:2 H:3", foes = new[] { "imp", "hellhound", "hellhound" }, elites = new[] { "emberknight", "alphahound" }, light = 0xff9a4a, fog = 0x2a1a14, high = 0x8a6656 },
        new() { place = "the Sealed Tombs", rooms = "P H:2 T:SFSB K A M L:2 H:3", foes = new[] { "scarab", "scarab", "acolyte" }, elites = new[] { "jackal" }, light = 0xffcf7a, fog = 0x251a0c, high = 0x6a5230 },
        new() { place = "the Broken Observatory", rooms = "L:2 H:2 W K P H:3", foes = new[] { "voidling", "stalker" }, elites = new[] { "riftknight" }, light = 0xc79aff, fog = 0x140c2c, high = 0x4a3a78, open = true, density = .006f, sun = .8f },
        new() { place = "the Burrow", rooms = "A S:2 K H:2 V H:3", foes = new[] { "spiderling", "spiderling", "hornet" }, elites = new[] { "mantis" }, light = 0xffb050, fog = 0x24100c, high = 0x5a3022 },
        new() { place = "the Thunder Stair", rooms = "H:2 W L:2 K A T:BSBF P G:MSFS H:3", foes = new[] { "fox", "foxwisp" }, elites = new[] { "twintail", "foxblade" }, light = 0x9ad4ff, fog = 0x2a3448, high = 0x7a88a8, open = true, density = .008f, sun = .7f },
        new() { place = "the Quarry", rooms = "M H:2 K V T:SSBS A G:MCSF H:3", foes = new[] { "viper", "viper", "gorgon" }, elites = new[] { "sentinel" }, light = 0xffe0a0, fog = 0x5a6a70, high = 0xb8c4c0, open = true, density = .006f, sun = .9f },
        new() { place = "the Sunken Stacks", rooms = "H:2 P L:2 K A T:SBFB M H:3", foes = new[] { "apprentice", "tome", "tome" }, elites = new[] { "golem" }, light = 0xa58aff, fog = 0x100e2c, high = 0x3a3a6c },
        new() { place = "the Eyrie", rooms = "H:2 G:MCSFS W V S:3 A T:FBSB K L:2 H:3", foes = new[] { "wraith", "foxwisp", "hellhound", "stalker" }, elites = new[] { "riftknight", "foxblade", "golem" }, light = 0x8ae4ff, fog = 0x2a1a24, high = 0x7a6a80, open = true, density = .007f, sun = .8f },
    };
    /** A step on the way through: where to go, and what has to be true there before the next one. */
    public class Node { public Vector3 pos; public Func<bool> until; public Transform on; public Vector3 At => on ? on.position : pos; }
    public class Room { public int id; public string kind, arg; public Vector3 o; public int d; public float w, l, rise; public GameObject go; public Transform root; public bool done, begun; public int n; public Action<float> tick; public Action<int> hear; public Action reset; public Func<string> say; public readonly List<Node> nodes = new(); public Vector3 Mid => o + U.Dir(d * Mathf.PI / 2) * (l / 2) + Vector3.up * (rise / 2); }
    public readonly List<Room> rooms = new(); public readonly List<Node> way = new(); readonly Theme th; readonly LevelData level; readonly Kit kit; readonly Transform root; public readonly int lvl; public bool open; public static Depths I => Game.depths; static Player P => Game.player;
    /** The world's own boss, kept until the way to it is open. */
    readonly (string type, Vector3 pos, Vector3 trigger, Vector3 arena, float r, float tr, int lvl, Vector3[] rocks, float[] yaws) main; Arena old; public string Place => th.place;

    public Depths(LevelData l)
    {
        level = l; th = Themes[l.world - 1]; kit = new Kit(l.world, U.Hex(th.light)); root = new GameObject("Depths").transform; main = (l.bossType, l.bossPos, l.bossTrigger, l.arena, l.arenaRadius, l.triggerRadius, l.bossLevel, l.rocks, l.rockYaws); Seal();
        lvl = l.spawns.Length > 0 ? l.spawns.OrderBy(s => (s.pos - door.pos).sqrMagnitude).Take(4).Max(s => s.level) : l.bossLevel - 2; l.killY = Mathf.Min(l.killY, -5); Plan(); foreach (var r in rooms) Raise(r); Lay();
    }

    // ---------------------------------------------------------------- the seal on the way up and the gates in and out
    class Gate { public Vector3 pos, to; public float yaw, toYaw; public string text; public Material mat; public GameObject go; public Func<bool> on; public float k; }
    readonly List<Gate> gates = new(); Gate door; Material sealMat; GameObject seal; LevelData.Climb wall; int climb = -1; Solid bar; float fade = 1; Vector3 sealPos;
    /** World 10 has no wall to climb: its seal stands across the causeway. */
    void Seal()
    {
        float w, h, yaw; if (level.climbs.Length > 0) { climb = level.task?.climb ?? 0; wall = Game.phys.climbs[climb]; Game.phys.climbs[climb].width = 0; yaw = U.Yaw(wall.normal); sealPos = (wall.center + wall.normal * .45f).Up(wall.height / 2); w = wall.width + 1.4f; h = wall.height + 1.2f; }
        else { yaw = 0; w = 14; h = 9; sealPos = new Vector3(0, -4, 50).Up(h / 2); bar = Game.phys.Add(new Solid { box = true, center = sealPos, half = new Vector3(w, h * 2, .4f), noCamera = true }); }
        sealMat = Portal(w, h); seal = Fx.New("sealed way", Fx.Quad, sealMat, root); seal.transform.SetPositionAndRotation(sealPos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0)); seal.transform.localScale = new Vector3(w, h, 1);
        var at = level.climbs.Length > 0 ? level.hermit : new Vector3(-6.5f, -4, 72); at.y = Game.phys.Ground(at.x, at.z, at.y + .7f); var near = level.path.OrderBy(p => (p - at).Y((p.y - at.y) * 3).sqrMagnitude).First(); door = Stand(at, U.Yaw(near - at), "Enter " + th.place, root);
    }
    Material Portal(float w, float h) { var m = Fx.Mat("Gate"); m.SetVector("_Col", U.Hex(th.light)); m.SetVector("_Size", new Vector4(w, h)); m.SetFloat("_K", 1); return m; }
    /** An arch with light in it. */
    Gate Stand(Vector3 p, float yaw, string text, Transform under, Func<bool> on = null)
    {
        kit.Flush(kit.root ? kit.root : under); var (o, q, r) = (kit.o, kit.q, kit.root); kit.o = p; kit.q = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0); kit.root = under; var g = new Gate { pos = p, yaw = yaw, text = text, on = on, go = new GameObject("gate") }; g.go.transform.SetParent(under, false); kit.root = g.go.transform;
        foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) kit.Block("trim", new(s * 1.55f, .5f + i * 1.02f, 0), new Vector3(.36f, .52f, .42f) * (i == 0 ? 1.15f : 1), Quaternion.Euler(0, s * i * 4, 0), .1f); kit.Block("trim", new(s * 1.05f, 3.3f, 0), new(.62f, .3f, .38f), Quaternion.Euler(0, 0, -s * 24), .1f); kit.Block("glow", new(s * 1.55f, 1.7f, .4f), new(.05f, .35f, .04f)); kit.Post(new(s * 1.55f, 0, 0), .42f, 3); }
        kit.Block("accent", new(0, 3.7f, 0), new(.36f, .42f, .46f), Quaternion.Euler(0, 0, 45), .08f); kit.Lamp(new(0, 1.8f, 1.2f), 5, 9); kit.Flush(g.go.transform); g.mat = Portal(2.6f, 3.2f); foreach (int s in new[] { 0, 1 }) { var v = Fx.New("light", Fx.Quad, g.mat, g.go.transform); v.transform.SetPositionAndRotation(p.Up(1.6f), Quaternion.Euler(0, yaw * Mathf.Rad2Deg + s * 180, 0)); v.transform.localScale = new Vector3(2.6f, 3.2f, 1); }
        (kit.o, kit.q, kit.root) = (o, q, r); gates.Add(g); g.go.SetActive(on == null); return g;
    }
    static void Link(Gate a, Gate b) { a.to = b.pos + U.Dir(b.yaw) * 1.6f; a.toYaw = b.yaw; b.to = a.pos + U.Dir(a.yaw) * 1.6f; b.toYaw = a.yaw; }
    void Through(Gate g)
    {
        P.Place(g.to, g.toYaw); P.respawn = g.to; P.respawnYaw = g.toYaw; P.UpdateCamera(.016f); dark = 1; Game.sound.Play("nova", .7f); Fx.Burst("magic", g.to.Up(1), kit.light, 1.6f, default, 40); if (Under(g.to) && !shown) { shown = true; Game.ui.Banner(char.ToUpper(th.place[0]) + th.place[1..], "Find what holds the seal"); } if (!Under(g.to)) Game.world.Join();
    }
    bool shown; float dark;

    // ---------------------------------------------------------------- the plan: every room follows the last one, and none may stand in another
    readonly List<Rect> taken = new(); static Vector3 Fwd(int d) => U.Dir(d * Mathf.PI / 2); static Vector3 Rgt(int d) => U.Dir((d + 1) * Mathf.PI / 2);
    static Rect Area(Vector3 o, int d, float w, float l) { Vector3 a = o + Rgt(d) * (w / 2 + 1.1f), b = o - Rgt(d) * (w / 2 + 1.1f) + Fwd(d) * l; return Rect.MinMaxRect(Mathf.Min(a.x, b.x) + .05f, Mathf.Min(a.z, b.z) + .05f, Mathf.Max(a.x, b.x) - .05f, Mathf.Max(a.z, b.z) - .05f); }
    class Hall { public Vector3 o; public int d; public float len, up; public int turn; } readonly List<Hall> halls = new();
    void Plan()
    {
        var list = new List<Room> { new() { kind = "start", w = 14, l = 13 } }; foreach (var s in th.rooms.Split(' ')) list.Add(Sized(new Room { kind = s[..1], arg = s.Length > 2 ? s[2..] : "" })); list.Add(new Room { kind = "boss", w = 2 * Ring + 5, l = 2 * Ring + 6 }); for (int i = 0; i < list.Count; i++) list[i].id = i;
        bool Put(int i, Vector3 o, int d)
        {
            var r = list[i]; var a = Area(o, d, r.w, r.l); if (taken.Take(taken.Count - 1).Any(x => x.Overlaps(a))) return false; r.o = o; r.d = d; taken.Add(a); if (i == list.Count - 1) return true; var end = o + Fwd(d) * r.l + Vector3.up * r.rise; float up = i % 2 > 0 ? 1.6f : 0; int pref = kit.Chance(.5f) ? 1 : -1;
            foreach (float len in new[] { 6, 12, 20 }) foreach (int t in new[] { pref, -pref, 0 })
            {
                var c = end + Fwd(d) * (len + 2.5f) + Vector3.up * up; int nd = (d + t + 4) % 4; var p = Area(end, d, 5, len + 5); if (taken.Take(taken.Count - 1).Any(x => x.Overlaps(p))) continue; taken.Add(p); halls.Add(new Hall { o = end, d = d, len = len, up = up, turn = t }); if (Put(i + 1, c + Fwd(nd) * 2.5f, nd)) return true; taken.RemoveAt(taken.Count - 1); halls.RemoveAt(halls.Count - 1);
            }
            taken.RemoveAt(taken.Count - 1); return false;
        }
        if (!Put(0, new Vector3(Far, level.killY + 14, 0), 0)) throw new Exception("the rooms do not fit"); rooms.AddRange(list);
    }
    /** Do two rooms stand in each other? For the checks. */
    public bool Clash { get { for (int i = 0; i < taken.Count; i++) for (int j = i + 2; j < taken.Count; j++) if (taken[i].Overlaps(taken[j])) return true; return false; } }

    // ---------------------------------------------------------------- what the level has to know about it: beacons, spawns, things to find
    readonly List<LevelData.Spot> beacons = new(), chests = new(); readonly List<LevelData.Spawn> spawns = new(); readonly List<Vector3> potions = new(), sacks = new(); public int firstBeacon, lastBeacon;
    void Lay()
    {
        foreach (var r in rooms) way.AddRange(r.nodes); int Close(Vector3 p) { int n = 0; for (int i = 1; i < level.path.Length; i++) if ((level.path[i] - p).Y((level.path[i].y - p.y) * 3).sqrMagnitude < (level.path[n] - p).Y((level.path[n].y - p.y) * 3).sqrMagnitude) n = i; return n; }
        var cps = level.checkpoints.ToList(); int at = climb < 0 ? cps.FindIndex(c => c.pos.z < sealPos.z) : cps.FindIndex(c => Close(c.pos) > Close(climb >= 0 ? wall.center : door.pos)); if (at < 0) at = cps.Count; firstBeacon = at; lastBeacon = at + beacons.Count - 1; cps.InsertRange(at, beacons); level.checkpoints = cps.ToArray();
        level.chests = level.chests.Concat(chests).ToArray(); level.potions = level.potions.Concat(potions).ToArray(); level.loot = level.loot.Concat(sacks).Concat((level.petals ?? new Vector3[0]).Where(p => p.y > level.killY).Select(p => p.Y(Game.phys.Ground(p.x, p.z, p.y + .5f)))).ToArray(); level.spawns = level.spawns.Concat(spawns).ToArray(); // what the errands once asked for has left a sack behind
        level.below = new Vector4(taken.Min(a => a.xMin), taken.Max(a => a.xMax), taken.Min(a => a.yMin), taken.Max(a => a.yMax));
    }

    // ---------------------------------------------------------------- first its own guardian, then the boss of the world
    /** Before the enemies are made: the fight at the end of the depths comes first. */
    public void Focus()
    {
        old = Game.arena; var b = rooms[^1]; level.bossType = Foes.Minis[level.world - 1]; level.arena = b.o + Fwd(b.d) * (Ring + 3); level.arenaRadius = Ring - .5f; level.triggerRadius = 6; level.bossTrigger = b.o + Fwd(b.d) * 5; level.bossPos = level.arena + Fwd(b.d) * 6; level.bossLevel = Mathf.Max(1, main.lvl - 1);
        level.rocks = Enumerable.Range(0, 5).Select(i => level.arena + U.Dir(b.d * Mathf.PI / 2 + .9f + i * U.Tau / 5) * (i % 2 == 0 ? 9.5f : 11.5f)).ToArray(); level.rockYaws = new float[] { 20, 100, 190, 250, 320 }; Game.arena = new Arena(level);
    }
    /** The seal breaks: everything points at the world's own boss from now on. */
    void Free()
    {
        open = true; (level.bossType, level.bossPos, level.bossTrigger, level.arena, level.arenaRadius, level.triggerRadius, level.bossLevel, level.rocks, level.rockYaws) = main; (old, Game.arena) = (Game.arena, old); if (climb >= 0) Game.phys.climbs[climb] = wall; else bar.disabled = true; Game.foes.Next();
    }
    /** The mini-boss is dead. Every machine of the party comes here by itself. */
    public void Won()
    {
        if (open) return; Free(); rooms[^1].done = true; Fx.Burst("explosion", sealPos, kit.light, 1.6f); Game.ui.Banner("The seal is broken", "A gate leads back to the climb"); Game.sound.Play("stone_crumble"); Game.sound.Play("checkpoint"); var r = Game.rpg; r.AddGold(60 + 14 * r.level); r.AddPotion();
    }

    // ---------------------------------------------------------------- what the party shares: every deed is a pair of numbers, and whoever joins later gets them all again
    public const byte Begin = 1, Wave = 2, Clear = 3, Back = 4, Step = 5, Wrong = 6, Freed = 9; readonly List<(byte kind, byte i)> log = new(); public IEnumerable<(byte, byte)> Log => open ? log.Append((Freed, (byte)0)) : log;
    /** Something happened in room i; n says to which part. */
    void Do(byte kind, Room r, int n = 0) { byte i = (byte)(r.id * 16 + n); Net.Deed(kind, i); Heard(kind, i); }
    public void Heard(byte kind, byte i)
    {
        if (kind == Freed) { if (!open) { Free(); rooms[^1].done = true; } return; } if (i >> 4 >= rooms.Count) return; var r = rooms[i >> 4]; if (kind == Back) log.RemoveAll(x => x.i >> 4 == i >> 4); else log.Add((kind, i)); int n = i & 15;
        switch (kind)
        {
            case Begin: if (!r.begun && !r.done) { r.begun = true; r.n = 0; r.hear?.Invoke(-1); } break; case Wave: r.n = n; break; case Back: if (!r.done) { r.begun = false; r.n = 0; r.reset?.Invoke(); } break;
            case Clear: if (!r.done) { r.done = true; Game.ui.Toast("The way is clear", "good"); Game.sound.Play("loot_rare", 1, r.Mid); r.hear?.Invoke(-2); } break; case Step: r.hear?.Invoke(n); break; case Wrong: r.hear?.Invoke(-3); break;
        }
    }
    /** After everybody fell: what was not finished begins again. */
    public void Reset() { foreach (var r in rooms) if (!r.done && (r.begun || r.kind == "P" && r.n > 0)) Do(Back, r); }
    /** The ring of the fight that is over sinks away. */
    public void Rest(float dt) => old?.Update(dt);

    // ---------------------------------------------------------------- every frame
    readonly List<Transform> drifting = new(); readonly List<(Material m, Transform t)> shifts = new(); static readonly int Shift = Shader.PropertyToID("_Shift"); Room here; int lookOn = -1; float wait;
    /** The air and the rooms that are shown, also while a scene plays. */
    public void Look()
    {
        var eye = Game.state == "cutscene" ? Game.cam.transform.position : P.pos; bool under = Under(eye); if (lookOn != (under ? 1 : 0)) Air(under); foreach (var r in rooms) { bool near = under && (Mathf.Abs(r.id - (here?.id ?? 0)) <= 2 || U.Flat(r.Mid, eye) < 45); if (r.go.activeSelf != near) r.go.SetActive(near); }
    }
    public void Tick(float dt)
    {
        bool under = Under(P.pos); foreach (var (m, t) in shifts) m.SetVector(Shift, t.position); if (dark > 0) { dark = Mathf.Max(0, dark - dt * 1.4f); if (Game.state != "cutscene") Game.I.Dim(dark); }
        foreach (var r in rooms) { if (under && P.alive && Inside(r, P.pos)) { if (here != r) { here = r; if (P.body.onGround || r.nodes.Count > 0) { P.respawn = (r.o + Fwd(r.d) * 1.6f).Up(.1f); P.respawnYaw = r.d * Mathf.PI / 2; } } } }
        foreach (var r in rooms) r.tick?.Invoke(dt); foreach (var g in gates) { bool on = g.on?.Invoke() ?? true; if (g.on != null) { g.k = Mathf.Clamp01(g.k + (on ? dt : -dt) / 1.5f); g.go.SetActive(g.k > 0); g.mat.SetFloat("_K", g.k); } }
        if (open && fade > 0) { fade -= dt / 1.6f; sealMat.SetFloat("_K", Mathf.Max(0, fade)); if (fade <= 0) seal.SetActive(false); }
    }
    public static bool Inside(Room r, Vector3 p) { var v = p - r.o; float x = Vector3.Dot(v, Rgt(r.d)), z = Vector3.Dot(v, Fwd(r.d)); return z > .5f && z < r.l && Mathf.Abs(x) < r.w / 2 && v.y > -3; }
    bool Alone(Room r) => !Game.heroes.Exists(h => h.alive && Inside(r, h.pos));
    static bool Near(Vector3 a, float r) => Vector3.Distance(a, P.pos) < r; readonly List<(Room r, Vector3 p, string text, Func<bool> on, Action run)> uses = new();
    /** What can be used where the hero stands. */
    public (string text, Action run) Use()
    {
        foreach (var g in gates) if (g.go.activeSelf && Near(g.pos, 2.3f)) return (g.text, () => Through(g)); foreach (var u in uses) if (Near(u.p, 2.4f) && u.on()) return (u.text, u.run); return default;
    }
    public string Text { get { if (!Under(P.pos)) return open ? null : Nearing ? "The way up is sealed. Go through " + th.place : null; if (open) return "Return through the gate"; return here?.say?.Invoke() ?? (here == rooms[^1] ? null : "Find what holds the seal"); } }
    bool Nearing { get { int n = Closest(level.path, P.pos); return n + 3 >= Closest(level.path, climb >= 0 ? wall.center : door.pos); } } static int Closest(Vector3[] p, Vector3 a) { int n = 0; for (int i = 1; i < p.Length; i++) if ((p[i] - a).sqrMagnitude < (p[n] - a).sqrMagnitude) n = i; return n; }
    /** Where the compass points while the seal holds. */
    public Vector3? Target { get { if (!Under(P.pos)) return !open && Nearing ? door.pos : null; if (open) return gates.Find(g => g.on != null).pos; if (here == rooms[^1]) return level.bossPos; int n = 0; for (int i = 1; i < way.Count; i++) if ((way[i].At - P.pos).sqrMagnitude < (way[n].At - P.pos).sqrMagnitude) n = i; return way[Mathf.Min(n + 1, way.Count - 1)].At; } }
    public Vector3 Entrance => door.pos; /** In front of the gate, in the world above. */ public LevelData.Spot Above => new() { pos = door.pos + U.Dir(door.yaw) * 1.6f, yaw = door.yaw * Mathf.Rad2Deg }; public Vector3 Out => gates.Find(g => g.on != null).pos;

    /** The air below: its own fog, sky and light, or that of the world again. */
    (Color fog, float den, Vector4 h, Color a, Color b, Color t, Color z, Color d, Color c, float cl, float st, float ra, float au, Color su, float ri)? air;
    void Air(bool under)
    {
        lookOn = under ? 1 : 0; var s = Game.I.stage; air ??= (s.fog, s.fogDensity, s.heightFog, s.hemiSky, s.hemiGround, s.skyTop, s.skyHorizon, s.skyBottom, s.cloud, s.clouds, s.stars, s.rays, s.aurora, s.sunGlow, s.ridges); var k = air.Value;
        if (under) { Color f = U.Hex(th.fog) * (th.open ? 1 : 1.7f), hi = U.Hex(th.high) * (th.open ? 1 : 3.8f); s.fog = f; s.fogDensity = th.density; s.heightFog = new Vector4(level.killY + 9, th.open ? .01f : .03f, .1f, .8f); s.hemiSky = hi; s.hemiGround = Color.Lerp(f, hi, .35f); if (!th.open) { s.skyTop = f * .6f; s.skyHorizon = f; s.skyBottom = f * .5f; s.cloud = f; s.clouds = s.stars = s.aurora = s.ridges = 0; s.sunGlow = f; } Game.I.mood?.Base(th.sun, th.hemi, th.open ? 1 : .8f, th.open ? 1 : 0); }
        else { (s.fog, s.fogDensity, s.heightFog, s.hemiSky, s.hemiGround, s.skyTop, s.skyHorizon, s.skyBottom, s.cloud, s.clouds, s.stars, _, s.aurora, s.sunGlow, s.ridges) = k; Game.I.mood?.Base(1, 1, 1, 1); }
        s.Apply();
    }
    /** Weapons break weak walls. */
    readonly List<(Room r, Vector3 p, float R, Action hit)> weak = new();
    public void Smash(Vector3 p, float range) { foreach (var w in weak.ToArray()) if (!w.r.done && Vector3.Distance(w.p, p.Up(.8f)) < range + w.R) w.hit(); }
}
