// The stranger's errand that opens a sealed wall: pick things up, carry a flame, kill marked foes, touch stones in order, burst nests, hold a circle or catch a runaway page. Also the nests of the Silken Abyss.
using System; using System.Collections.Generic; using System.Linq; using UnityEngine; using Random = UnityEngine.Random;
public class Quest
{
    class Mark { public Vector3 pos; public Transform go; public GameObject beam; public Material gem; public bool done; public int spawn = -1; }
    readonly List<Mark> marks = new(); readonly Transform man, root; readonly LevelData level; readonly LevelData.Task task; readonly LevelData.Climb wall; readonly GameObject gate, sourceBeam, ring; readonly Material gateMat; readonly Solid block; readonly Vector3 gatePos; readonly float yaw; bool here = true, told, back; float wait = 2.6f, fade = 1, face, hold, puff; int n; readonly int need; public bool open;
    int[] order = { 0, 1, 2, 3 }; int seed; bool rite; float held, wave; readonly List<Foe> foes = new(); int spot; float fly = -1; // what the later errands remember
    string Who => task.name.Replace("The ", ""); Color light => task.light; static readonly Color Flame = U.Hex(0xff6a1a); static readonly (string name, Color c)[] Hues = { ("red", U.Hex(0xff4a3a)), ("gold", U.Hex(0xffc23a)), ("green", U.Hex(0x5aff7a)), ("blue", U.Hex(0x4aa8ff)) };
    string Kind => task.kind; string Ask => Kind != "order" ? task.ask : $"{task.ask} {string.Join(", then ", order.Select((h, i) => i > 0 ? Hues[h].name : char.ToUpper(Hues[h].name[0]) + Hues[h].name[1..]))}.";
    static bool Near(Vector3 a, float r) => Vector3.Distance(a, Game.player.pos) < r;

    public Quest(LevelData l, Transform r)
    {
        level = l; root = r; task = l.task; if (string.IsNullOrEmpty(task?.name)) { open = true; return; } // nobody waits on the crown
        wall = Game.phys.climbs[task.climb]; Game.phys.climbs[task.climb].width = 0; yaw = U.Yaw(wall.normal); gatePos = (wall.center + wall.normal * .45f).Up(wall.height / 2); float w = wall.width + 1.4f, h = wall.height + 1.2f; gateMat = Fx.Mat("Gate"); gateMat.SetVector("_Col", light); gateMat.SetVector("_Size", new Vector4(w, h)); gateMat.SetFloat("_K", 1); gate = Fx.New("sealed wall", Fx.Quad, gateMat, root); gate.transform.SetPositionAndRotation(gatePos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0)); gate.transform.localScale = new Vector3(w, h, 1);
        man = new GameObject("hermit").transform; man.SetParent(root); PropLibrary.Make("hermit_cloth", man); PropLibrary.Make("hermit_glow", man, false); face = Mathf.Atan2(l.start.pos.x - l.hermitNear.x, l.start.pos.z - l.hermitNear.z); man.position = l.hermitNear; block = Game.phys.Add(new Solid { center = l.hermit.Up(.9f), radius = .45f, half = new Vector3(.45f, .9f, .45f), noCamera = true, disabled = true });
        for (int i = 0; i < (Kind is "rite" or "nests" ? 0 : Kind == "chase" ? 1 : l.petals.Length); i++)
        {
            var p = l.petals[i]; var m = new Mark { pos = p, beam = Beam(p, Kind == "order" ? Hues[i].c : light) }; m.go = PropLibrary.Make(Kind == "relay" ? "quest_brazier" : Kind == "order" ? "quest_pillar" : l.world == 1 ? "petal" : "quest_mark0", root).transform; m.go.position = p; if (Kind == "relay") m.go.localScale = Vector3.one * .8f; marks.Add(m);
            if (Kind != "order") continue; m.gem = Fx.Mat("Big"); m.gem.SetInt("_Mode", 15); m.gem.SetFloat("_ZWrite", 1); m.gem.renderQueue = 2900; PropLibrary.Make("quest_mark0", m.go).GetComponent<MeshRenderer>().sharedMaterial = m.gem; Glow(m, i); Game.phys.Add(new Solid { center = p.Up(1.1f), radius = .4f, half = new Vector3(.4f, 1.1f, .4f), noCamera = true });
        }
        if (Kind == "relay") { var s = PropLibrary.Make("quest_brazier", root).transform; s.position = task.source; s.localScale = Vector3.one * 1.3f; Lamp(task.source, 1.8f); sourceBeam = Beam(task.source, Flame); } if (Kind == "hunt") foreach (int i in task.prey) marks.Add(new Mark { pos = l.spawns[i].pos, spawn = i, beam = Beam(l.spawns[i].pos, light) });
        if (Kind == "rite") { var m = Fx.Mat("Line"); m.SetVector("_Col", (Vector4)(light * 1.6f) + new Vector4(0, 0, 0, .6f)); ring = Fx.New("circle", Prop.Lathe(72, new Vector2(task.radius - .9f, 0), new Vector2(task.radius, 0)), m, root); ring.transform.position = l.hermit.Up(.08f); }
        foreach (var q in l.nests ?? new LevelData.Nest[0]) Lay(q); need = task.count > 0 ? task.count : Mathf.Max(1, marks.Count); Order(Random.Range(0, 24));
    }
    static void Glow(Mark m, int hue) => m.gem.SetVector("_Col", Hues[hue].c * (m.done ? 2.2f : .5f));
    void Order(int s) { seed = s; if (Kind != "order") return; var left = new List<int> { 0, 1, 2, 3 }; for (int i = 0; i < 4; i++) { int k = s % left.Count; s /= left.Count; order[i] = left[k]; left.RemoveAt(k); } }
    static Mesh tube; GameObject Beam(Vector3 p, Color c) { if (!tube) tube = Fx.Tube(new Vector2(.22f, .1f)); var m = Fx.Mat("Beam"); m.SetVector("_Col", c); m.SetFloat("_K", .5f); var b = Fx.New("beam", tube, m, root); b.transform.position = p; b.transform.localScale = new Vector3(1, 16, 1); return b; }
    void Lamp(Vector3 p, float y) { var l = new GameObject("flame").AddComponent<Light>(); l.transform.SetParent(root); l.transform.position = p.Up(y); l.type = LightType.Point; l.color = new Color(1, .55f, .2f); l.intensity = 9; l.range = 11; }
    void Tell() { told = true; Game.ui.Speak(task.name, Ask); }
    void Leave() { here = false; Fx.Burst("magic", level.hermitNear.Up(1), light, 1, default, 30); man.position = level.hermit; face = yaw; block.disabled = false; }
    void Unseal() { open = true; Game.phys.climbs[task.climb] = wall; if (ring) ring.SetActive(false); }
    /** One part of the errand is done. Friends hear of it, the hunt they see for themselves. */
    public void Count(int i, bool tell = true)
    {
        if (i < 0 || i >= marks.Count || marks[i].done) return; var m = marks[i]; m.done = true; n++; if (m.beam) m.beam.SetActive(false); if (tell && m.spawn < 0) Net.Quest(i); if (Kind is "collect" or "chase") m.go.gameObject.SetActive(false); else if (Kind == "relay") Lamp(m.pos, 1.4f); else if (Kind == "order") Glow(m, i);
        if (back || open) return; if (Kind != "nests") { Fx.Burst("pickup", m.pos.Up(1), light); Game.sound.Play("loot_rare", 1, m.pos); } if (n >= need) { back = true; Game.ui.Banner("Task done", "Return to the " + Who); } else Game.ui.Toast($"{n} of {need} {task.things}", "good");
    }
    /** Word from a friend: 0 and up a part done, 100 the rite begins, 101 it failed, 110 a wrong stone, 120 the page flew on, 255 the way is open. */
    public void Heard(int c)
    {
        if (c == 255) Open(false); else if (open) { if (c < 100 && Kind == "nests") Shatter(c, false, Net.Host); } else if (c < 100) { if (Kind == "nests") Shatter(c, false, Net.Host); else Count(c, false); } else if (c == 100) Begin(false); else if (c == 101) Fail(false); else if (c < 120) Wrong(c - 110, false); else Flee(c - 120, false);
    }
    public void Slain(int spawn) { if (spawn >= 0) Count(marks.FindIndex(m => m.spawn == spawn)); }
    public bool Back => back; public bool Lit(Vector3 p) => marks.Exists(m => m.done && m.pos == p);
    /** Joining later: what the party has done already. */
    public void Catch(long mask, int state, bool gone)
    {
        if (man == null) return; if (Kind == "chase") { for (int i = 1; i <= state && i < level.petals.Length; i++) { spot = i; marks[0].pos = level.petals[i]; } } else Order(state % 24); if (Kind == "rite" && state == 1 && !gone) Begin(false);
        for (int i = 0; i < marks.Count; i++) if ((mask >> i & 1) != 0 || gone && Kind != "nests") { if (gone || Kind == "nests") { if (!marks[i].done) n++; marks[i].done = true; if (marks[i].beam) marks[i].beam.SetActive(false); if (Kind is "collect" or "chase") marks[i].go.gameObject.SetActive(false); if (Kind == "nests") nests[i].go.SetActive(false); } else Count(i, false); }
        if (n >= need && Kind != "rite") back = true; if (gone) { back = true; if (!open) Unseal(); }
    }
    public long Mask { get { long k = 0; for (int i = 0; i < marks.Count; i++) if (marks[i].done) k |= 1L << i; return k; } } public int State => Kind == "chase" ? spot : Kind == "rite" ? rite ? 1 : 0 : seed;
    /** The way opens; everyone in the party gets the reward. */
    public void Open(bool tell = true)
    {
        if (open) return; Unseal(); if (tell) Net.Quest(255); var r = Game.rpg; Game.ui.Speak(task.name, task.end); Game.sound.Play("stone_crumble", 1, gatePos); Game.sound.Play("checkpoint"); Fx.Burst("explosion", gatePos, light, 1.6f); Fx.Shake(.12f, .5f); Game.ui.Banner("The way is open", "Climb on"); r.AddGold(60 + 14 * r.level); r.AddPotion(); r.Add(r.Roll(r.level, "chest", true));
    }

    // ---------------------------------------------------------------- the stones, the circle and the page
    void Wrong(int i, bool tell = true)
    {
        if (tell) Net.Quest(110 + i); n = 0; for (int k = 0; k < marks.Count; k++) { marks[k].done = false; marks[k].beam.SetActive(true); Glow(marks[k], k); } if (i >= marks.Count) return; var p = marks[i].pos; Game.sound.Play("enemy_attack", 1, p); Game.ui.Toast("Wrong stone. Something stirs in the sand", "warn"); if (!Net.Client) foreach (int s in new[] { -1, 1 }) Game.foes.QuestFoe("scarab", p + new Vector3(s * 2.2f, 0, 1.5f), 12);
    }
    void Begin(bool tell = true) { if (rite || open) return; told = rite = true; held = 0; wave = 1.5f; if (tell) Net.Quest(100); Game.ui.Speak(task.name, "S t a y . . . inside the circle."); }
    void Fail(bool tell = true) { if (!rite) return; rite = false; held = 0; if (tell) Net.Quest(101); }
    /** The hero of this machine fell; with nobody left the rite starts over. */
    public void Died() { hold = 0; if (!Game.heroes.Exists(h => h.alive)) Fail(); }
    void Rite(float dt)
    {
        bool inside = Game.heroes.Exists(h => h.alive && Vector3.Distance(h.pos, level.hermit) < task.radius); held = Mathf.Max(0, held + (inside ? dt : -.6f * dt)); if (Net.Client) return; if (held >= task.time) { Open(); return; }
        foes.RemoveAll(e => !e.alive); if ((wave -= dt) > 0) return; wave = 6.5f; float r = task.radius + 2.5f, a = Random.value * U.Tau; for (int i = 0; i < 6 && foes.Count < 5; i++, a += 1.7f) { var p = level.hermit + U.Dir(a) * r; p.y = Game.phys.Ground(p.x, p.z, p.y + .9f); if (Mathf.Abs(p.y - level.hermit.y) > .8f) continue; foes.Add(Game.foes.QuestFoe(i % 3 == 2 ? "gorgon" : "viper", p, 26)); if (i > 1) break; }
    }
    void Flee(int to, bool tell = true) { if (to <= spot || to >= level.petals.Length) return; spot = to; fly = 0; told = true; if (tell) Net.Quest(120 + to); Game.sound.Play("dodge", 1, marks[0].pos); Game.ui.Toast(to < level.petals.Length - 1 ? "It got away" : "It is getting tired", "info"); }
    void Chase(float dt)
    {
        var m = marks[0]; if (m.done) return; if (fly >= 0) { fly = Mathf.Min(1, fly + dt / 1.7f); m.pos = Vector3.Lerp(level.petals[spot - 1], level.petals[spot], fly).Up(5 * Mathf.Sin(fly * Mathf.PI)); if (fly >= 1) fly = -1; }
        else if (spot < level.petals.Length - 1) { if (Game.player.alive && Near(m.pos, 4.2f)) Flee(spot + 1); } else if (Near(m.pos, 1.8f)) Count(0); m.beam.transform.position = m.pos;
    }

    // ---------------------------------------------------------------- nests: eggs that hatch when somebody walks too near, and burst when they are struck
    class Nest { public LevelData.Nest at; public GameObject go; public Material m; public float k; public int mark = -1; } readonly List<Nest> nests = new(); readonly List<Foe> brood = new();
    void Lay(LevelData.Nest q)
    {
        var m = Fx.Mat("Big"); m.SetInt("_Mode", 9); m.SetFloat("_ZWrite", 1); m.renderQueue = 2900; m.SetFloat("_K", 0); m.SetFloat("_Seed", nests.Count * 2); m.SetVector("_Col", Color.white); var mesh = new Mesh(); mesh.CombineMeshes(q.eggs.Select(e => new CombineInstance { mesh = Prop.Sac, transform = Matrix4x4.TRS(new Vector3(e.x - q.pos.x, e.y - q.pos.y + e.w * .6f, e.z - q.pos.z), Quaternion.identity, new Vector3(e.w * .82f, e.w * .92f, e.w * .82f)) }).ToArray());
        var g = Fx.New("nest", mesh, m, root); g.transform.position = q.pos; var x = new Nest { at = q, go = g, m = m }; if (!q.still) { x.mark = marks.Count; marks.Add(new Mark { pos = q.pos }); nests.Insert(x.mark, x); } else nests.Add(x); // the ones that count come first
    }
    void Shatter(int i, bool tell = true, bool hatch = false)
    {
        if (i < 0 || i >= marks.Count || marks[i].done) return; var q = nests[i]; bool ripe = q.k >= 1; q.go.SetActive(false); Fx.Burst("magic", q.at.pos.Up(.5f), U.Hex(ripe ? 0xff3a48 : 0xffc060), 1.4f, default, 40); Game.sound.Play(ripe ? "enemy_spawn" : "loot_common", 1, q.at.pos); Count(i, tell); if (!ripe || Net.Client) return;
        float y = q.at.pos.y; foreach (int s in new[] { -1, 1 }) brood.Add(Game.foes.QuestFoe("nestling", q.at.pos + new Vector3(s * .4f, .05f, 0), 18 + (y > 15 ? 1 : 0) + (y > 30 ? 1 : 0)));
    }
    /** Weapons and abilities break nests: in a circle, or in a cone when an angle is given. */
    public void Smash(Vector3 p, float range, float yaw = 0, float angle = 7)
    {
        if (nests.Count > 0) for (int i = 0; i < marks.Count; i++) { if (marks[i].done) continue; var d = nests[i].at.pos - p; float l = d.Y(0).magnitude, r = nests[i].at.radius; if (l - r > range || Mathf.Abs(d.y) > 2.5f || l > r + .3f && Mathf.Abs(U.Wrap(U.Yaw(d) - yaw)) > angle / 2 + Mathf.Asin(r / l)) continue; nests[i].k = 0; Shatter(i); }
    }
    void Hatch(float dt)
    {
        for (int i = 0; i < marks.Count; i++)
        {
            if (marks[i].done) continue; var q = nests[i]; bool near = false, wake = false; foreach (var h in Game.heroes) { if (!h.alive) continue; float d = U.Flat(h.pos, q.at.pos); if (Mathf.Abs(h.pos.y - q.at.pos.y) < 3) { near |= d < 14; wake |= d < 4.5f; } } if (q.k <= 0 && !wake) continue;
            if (q.k <= 0) Game.sound.Play("enemy_attack", .5f, q.at.pos); q.k = Mathf.Clamp01(q.k + (near ? dt : -dt) / 3.3f); q.m.SetFloat("_K", q.k); q.go.transform.localScale = Vector3.one * (1 + .22f * q.k + .05f * q.k * Mathf.Sin(Game.time * 17 + i)); if (q.k < 1 || Net.Client) continue; brood.RemoveAll(e => !e.alive); if (brood.Count < 6) Shatter(i);
        }
    }

    /** What goes on by itself, also while this player looks at a menu. */
    public void Tick(float dt) { if (man == null) return; if (Kind == "nests") Hatch(dt); if (open) return; if (rite) Rite(dt); if (Kind == "chase") Chase(dt); }
    public (string text, Action run) Update(float dt)
    {
        if (man == null) return default; if (!told && (wait -= dt) <= 0) Tell(); if (here && (!Near(level.hermitNear, 16) || Near(level.hermit, 12))) Leave(); var stands = here ? level.hermitNear : level.hermit; bool stone = Kind == "rite" && !open; if (!stone && Near(stands, 9)) face = U.DampAngle(face, U.Yaw(Game.player.pos - stands), 4, dt); man.rotation = Quaternion.Euler(0, face * Mathf.Rad2Deg, 0); man.localScale = new Vector3(1, stone ? 1 : 1 + .008f * Mathf.Sin(Game.time * 1.6f), 1);
        bool flick = (puff -= dt) <= 0; if (flick) puff = .13f; void Burn(Vector3 p, float s) { if (flick && Near(p, 45)) Fx.Burst("fire", p, null, s, default, 8); } if (Kind == "relay") { Burn(task.source.Up(1.2f), .75f); foreach (var m in marks) if (m.done) Burn(m.pos.Up(.8f), .5f); }
        if (open) { if (fade > 0) { fade -= dt / 1.6f; gateMat.SetFloat("_K", Mathf.Max(0, fade)); if (fade <= 0) gate.SetActive(false); } return default; }
        if (Kind is "collect" or "chase") for (int i = 0; i < marks.Count; i++) { var m = marks[i]; if (m.done) continue; m.go.SetPositionAndRotation(m.pos.Up(1 + .12f * Mathf.Sin(Game.time * 2 + m.pos.x)), Quaternion.Euler(0, Game.time * 74, fly >= 0 ? fly * 690 : 0)); if (Kind == "collect" && Near(m.pos.Up(.4f), 1.8f)) Count(i); }
        else if (Kind == "hunt") foreach (var m in marks) { if (m.done) continue; var e = Game.foes.Champion(m.spawn); m.beam.SetActive(e != null); if (e != null) m.beam.transform.position = m.pos = e.pos; }
        else if (Kind == "order" && !back) { int i = marks.FindIndex(m => !m.done && Near(m.pos, 2.4f)); if (i >= 0) return ($"Touch the {Hues[i].name} stone", () => { told = true; if (order[n] == i) Count(i); else Wrong(i); }); }
        else if (Kind == "relay" && !back)
        {
            if (hold > 0) { hold -= dt; var p = Game.player.pos.Up(2.05f); Burn(p, .4f); if (hold <= 0 || !Game.player.alive) { hold = 0; Game.ui.Toast("The flame died", "warn"); Game.sound.Play("hit_ice", 1, p); } } for (int i = 0; i < marks.Count && hold > 0; i++) if (!marks[i].done && Near(marks[i].pos, 2.4f)) { hold = 0; Count(i); }
            sourceBeam.SetActive(hold <= 0); if (hold <= 0 && !back && Near(task.source, 3)) return ("Take the flame", () => { told = true; hold = task.time; Game.sound.Play("fire_cast", 1, task.source); });
        }
        if (here && Near(level.hermitNear, 2.9f)) return ("Talk to the " + Who, Tell); if (!Near(level.hermit, 2.9f) || rite) return default; return back ? ("Hand it over", () => Open()) : Kind == "rite" ? ("Begin the rite", () => Begin()) : ("Talk to the " + Who, Tell);
    }
    /** The line under the compass while the way is sealed, or null. */
    public string Text => open || !told && n == 0 ? null : back ? "Return to the " + Who : Kind switch { "relay" => hold > 0 ? $"Light a brazier: {Mathf.CeilToInt(hold)} s left" : $"Carry the flame to the braziers: {n} of {need}", "hunt" => $"Kill the {task.things}: {n} of {need}", "chase" => "Catch the runaway page", "order" => "Touch the stones: " + string.Join(", ", order.Skip(n).Select(i => Hues[i].name)), "nests" => $"Burst the nests: {n} of {need}", "rite" => rite ? $"Hold the circle: {Mathf.FloorToInt(held / task.time * 100)}%" : "Find the " + Who, _ => need > 1 ? $"Find the {task.things}, {n} of {need}" : "Find " + task.things };
    public Vector3? Target { get { if (Text == null) return null; if (back || Kind == "rite") return level.hermit; if (Kind == "relay" && hold <= 0) return task.source; if (Kind == "order") return marks[order[n]].pos; Mark b = null; float bd = 1e9f; var p = Game.player.pos; foreach (var m in marks) { if (m.done || Kind == "nests" && m.pos.y > wall.center.y + 3) continue; float d = Vector3.Distance(m.pos, p) + 2 * Mathf.Abs(m.pos.y - p.y); if (d < bd) { bd = d; b = m; } } return b?.pos; } }
}
