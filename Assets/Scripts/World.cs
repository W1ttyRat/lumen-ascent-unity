// What stands in the world to be found: chests, potions, sacks, checkpoints, the merchant, and the stranger's errand that opens the way up.
using System.Collections.Generic; using UnityEngine;
public class World
{
    class Chest { public LevelData.Spot at; public Transform hinge; public GameObject go; public Material glow; public Solid solid; public bool open, mimic; public float t; } class Pick { public Vector3 pos; public GameObject go; public Transform glint; public bool taken; }
    readonly List<Chest> chests = new(); readonly List<Pick> potions = new(), loot = new(); readonly List<Fx.Beacon> beacons = new(); readonly LevelData level; readonly Transform root = new GameObject("Things").transform; public readonly Quest quest; Transform lamp; int active = -1;
    static readonly Color Gold = U.Hex(0xffd27a);
    public LevelData.Spot? Checkpoint => active >= 0 ? level.checkpoints[active] : null;

    public World(LevelData l)
    {
        level = l; foreach (var c in l.chests)
        {
            var g = new GameObject("chest"); g.transform.SetParent(root); g.transform.SetPositionAndRotation(c.pos, Quaternion.Euler(0, c.yaw, 0)); PropLibrary.Make("chest_base", g.transform); var h = new GameObject("hinge").transform; h.SetParent(g.transform, false); h.localPosition = new Vector3(0, .52f, -.35f); PropLibrary.Make("chest_lid", h);
            var glow = Fx.Mat("Line"); glow.SetVector("_Col", Vector4.zero); var q = Fx.New("glow", Plane(.95f, .55f), glow, g.transform); q.transform.localPosition = new Vector3(0, .535f, 0); chests.Add(new Chest { at = c, go = g, hinge = h, glow = glow, solid = Game.phys.Add(new Solid { box = true, center = c.pos.Up(.4f), half = new Vector3(.6f, .42f, .42f), yaw = c.yaw * Mathf.Deg2Rad, noCamera = true, surface = "wood" }) });
        }
        var pool = new List<Chest>(chests); for (int n = U.Chance(.35f) ? 2 : 1; n > 0 && pool.Count > 1; n--) { var m = pool[Random.Range(0, pool.Count)]; m.mimic = true; pool.Remove(m); } // rolled anew each time; watch the lid, now and then it twitches
        foreach (var p in l.potions) { var g = PropLibrary.Make("flask", root); g.transform.position = p; potions.Add(new Pick { pos = p, go = g }); } var star = Fx.Mat("Glint"); foreach (var p in l.loot) { var g = PropLibrary.Make("sack", root); g.transform.position = p; var s = Fx.New("glint", Fx.Quad, star, g.transform); s.transform.localPosition = Vector3.up * .45f; loot.Add(new Pick { pos = p, go = g, glint = s.transform }); }
        foreach (var c in l.checkpoints) beacons.Add(new Fx.Beacon(c.pos, U.Hex(0x5ff2e0)));
        Game.rpg.Restock(); var man = new GameObject("merchant").transform; man.SetParent(root); man.SetPositionAndRotation(l.merchant.pos, Quaternion.Euler(0, l.merchant.yaw, 0)); foreach (var n in new[] { "merchant_body", "merchant_glow", "merchant_lamp", "merchant_cage", "merchant_box", "merchant_sign" }) { var g = PropLibrary.Make(n, man, n is not ("merchant_glow" or "merchant_lamp")); if (n == "merchant_lamp") lamp = g.transform; } Game.phys.Add(new Solid { center = l.merchant.pos.Up(.9f), radius = .5f, half = new Vector3(.5f, .9f, .5f), noCamera = true });
        var li = new GameObject("lantern").AddComponent<Light>(); li.transform.SetParent(man, false); li.transform.localPosition = new Vector3(.4f, 1.6f, .8f); li.type = LightType.Point; li.color = new Color(1, .72f, .38f); li.intensity = 3; li.range = 9; quest = new Quest(l, root);
    }
    static Mesh Plane(float w, float d) { var m = new Mesh { vertices = new[] { new Vector3(-w / 2, 0, -d / 2), new(w / 2, 0, -d / 2), new(-w / 2, 0, d / 2), new(w / 2, 0, d / 2) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; m.RecalculateBounds(); return m; }
    static bool Near(Vector3 a, float r) => Vector3.Distance(a, Game.player.pos) < r;

    void Open(Chest c)
    {
        var r = Game.rpg; c.open = true; if (c.mimic) { c.t = 1; c.go.SetActive(false); c.solid.disabled = true; if (Net.Client) Net.Mimic(c.at.pos, c.at.yaw * Mathf.Deg2Rad, r.level, c.at.tier > 0 ? 2 : 1); else Game.foes.Mimic(c.at.pos, c.at.yaw * Mathf.Deg2Rad, r.level).drops = c.at.tier > 0 ? 2 : 1; return; }
        Game.sound.Play("chest", 1, c.at.pos); Fx.Burst("pickup", c.at.pos.Up(.8f), Gold); if (level.world == 3 && U.Chance(.2f)) r.Unlock("wild"); var it = r.Roll(r.level, c.at.tier > 0 ? "boss" : "chest"); if (it != null) r.Add(it); r.AddGold(20 + Random.Range(0, 21) + r.level * 6);
    }
    void Take(Pick l) { var r = Game.rpg; l.taken = true; l.go.SetActive(false); float k = Random.value; var it = k < .12f ? r.Roll(r.level, "chest", true) : null; if (it != null) r.Add(it); else if (k > .65f || !r.AddPotion()) r.AddGold(15 + Random.Range(0, 21) + r.level * 5); else Game.ui.Toast("A potion", "good"); Fx.Burst("pickup", l.pos.Up(.3f), Gold); Game.sound.Play("pickup", 1, l.pos); }

    public void Update(float dt)
    {
        var p = Game.player.pos; var r = Game.rpg; Chest best = null; float bd = 2.4f; foreach (var c in chests)
        {
            if (c.open) { if (c.t < 1) { c.t = Mathf.Min(1, c.t + dt * 1.6f); float e = 1 - Mathf.Pow(1 - c.t, 3); c.hinge.localRotation = Quaternion.Euler(-1.9f * e * Mathf.Rad2Deg, 0, 0); c.glow.SetVector("_Col", new Vector4(2.2f, 1.3f, .35f, 1) * (.85f * e)); } continue; }
            if (c.mimic) { float k = (Game.time * .45f + c.at.pos.x + 1000) % 1; c.hinge.localRotation = Quaternion.Euler(k < .12f ? -5.2f * Mathf.Abs(Mathf.Sin(k * 52)) : 0, 0, 0); } float d = Vector3.Distance(c.at.pos, p); if (d < bd) { bd = d; best = c; }
        }
        foreach (var q in potions) { if (q.taken) continue; q.go.transform.position = q.pos.Up(.35f + Mathf.Sin(Game.time * 2.2f + q.pos.x) * .1f); q.go.transform.Rotate(0, dt * 86, 0); if (Near(q.pos, 1.5f) && r.AddPotion()) { q.taken = true; q.go.SetActive(false); Fx.Burst("pickup", q.go.transform.position, U.Hex(0xff6a78)); Game.sound.Play("pickup", 1, q.pos); } }
        foreach (var l in loot) { if (l.taken) continue; float k = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Game.time * 1.6f + l.pos.x)), 12); l.glint.rotation = Game.cam.transform.rotation * Quaternion.Euler(0, 0, Game.time * 28); l.glint.localScale = Vector3.one * (.25f + .9f * k); if (Near(l.pos, 1.4f)) Take(l); }
        for (int i = active + 1; i < beacons.Count; i++) { var c = level.checkpoints[i]; if (!Near(c.pos, c.radius > 0 ? c.radius : 3)) continue; if (active >= 0) beacons[active].Light(false); active = i; beacons[i].Light(true); Game.sound.Play("checkpoint"); Game.ui.Toast("Checkpoint reached", "good"); Game.player.respawn = c.pos; Game.player.respawnYaw = Game.player.yaw; Game.player.Restore(); r.Save(); break; }
        var task = quest.Update(dt); bool use = Game.input.Pressed("interact"), trade = best == null && task.text == null && Near(level.merchant.pos, 2.8f); var down = Game.foes.Finishable; if (down != null) { Game.ui.Prompt("Execute"); if (use) Game.I.StartFinish(down); return; }
        Game.ui.Prompt(best != null ? "Open chest" : task.text ?? (trade ? "Trade with the merchant" : null)); if (!use) return; if (best != null) Open(best); else if (task.text != null) task.run(); else if (trade) Game.I.Panel("merchant");
    }
}

/** The stranger's errand that opens the first wall: pick things up, carry a flame to three braziers, or kill the marked foes. */
public class Quest
{
    class Mark { public Vector3 pos; public Transform go; public GameObject beam; public Light fire; public bool done; public int spawn = -1; }
    readonly List<Mark> marks = new(); readonly Transform man, root; readonly LevelData level; readonly LevelData.Task task; readonly LevelData.Climb wall; readonly GameObject gate, sourceBeam; readonly Material gateMat; readonly Solid block; readonly Vector3 gatePos; readonly float yaw; bool here = true, told, back; float wait = 2.6f, fade = 1, face, hold, puff; int n; public bool open;
    string Who => task.name.Replace("The ", ""); Color light => task.light; static readonly Color Flame = U.Hex(0xff6a1a);

    public Quest(LevelData l, Transform r)
    {
        level = l; root = r; task = l.task; wall = Game.phys.climbs[task.climb]; Game.phys.climbs[task.climb].width = 0; yaw = U.Yaw(wall.normal); gatePos = (wall.center + wall.normal * .45f).Up(wall.height / 2); float w = wall.width + 1.4f, h = wall.height + 1.2f; gateMat = Fx.Mat("Gate"); gateMat.SetVector("_Col", light); gateMat.SetVector("_Size", new Vector4(w, h)); gateMat.SetFloat("_K", 1); gate = Fx.New("sealed wall", Fx.Quad, gateMat, root); gate.transform.SetPositionAndRotation(gatePos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0)); gate.transform.localScale = new Vector3(w, h, 1);
        man = new GameObject("hermit").transform; man.SetParent(root); PropLibrary.Make("hermit_cloth", man); PropLibrary.Make("hermit_glow", man, false); face = Mathf.Atan2(l.start.pos.x - l.hermitNear.x, l.start.pos.z - l.hermitNear.z); man.position = l.hermitNear; block = Game.phys.Add(new Solid { center = l.hermit.Up(.9f), radius = .45f, half = new Vector3(.45f, .9f, .45f), noCamera = true, disabled = true });
        foreach (var p in l.petals) { var m = new Mark { pos = p, beam = Beam(p, light) }; m.go = PropLibrary.Make(task.kind == "relay" ? "quest_brazier" : "petal", root).transform; m.go.position = p; if (task.kind == "relay") m.go.localScale = Vector3.one * .8f; marks.Add(m); }
        if (task.kind == "relay") { var s = PropLibrary.Make("quest_brazier", root).transform; s.position = task.source; s.localScale = Vector3.one * 1.3f; Lamp(task.source, 1.8f); sourceBeam = Beam(task.source, Flame); } if (task.kind == "hunt") foreach (int i in task.prey) marks.Add(new Mark { pos = l.spawns[i].pos, spawn = i, beam = Beam(l.spawns[i].pos, light) });
    }
    static Mesh tube; GameObject Beam(Vector3 p, Color c) { if (!tube) tube = Fx.Tube(new Vector2(.22f, .1f)); var m = Fx.Mat("Beam"); m.SetVector("_Col", c); m.SetFloat("_K", .5f); var b = Fx.New("beam", tube, m, root); b.transform.position = p; b.transform.localScale = new Vector3(1, 16, 1); return b; }
    Light Lamp(Vector3 p, float y) { var l = new GameObject("flame").AddComponent<Light>(); l.transform.SetParent(root); l.transform.position = p.Up(y); l.type = LightType.Point; l.color = new Color(1, .55f, .2f); l.intensity = 9; l.range = 11; return l; }
    static bool Near(Vector3 a, float r) => Vector3.Distance(a, Game.player.pos) < r;
    void Tell() { told = true; Game.ui.Speak(task.name, task.ask); }
    void Leave() { here = false; Fx.Burst("magic", level.hermitNear.Up(1), light, 1, default, 30); man.position = level.hermit; face = yaw; block.disabled = false; }
    void Unseal() { open = true; Game.phys.climbs[task.climb] = wall; }
    /** One part of the errand is done. Friends hear of it, the hunt they see for themselves. */
    public void Count(int i, bool tell = true)
    {
        if (i < 0 || i >= marks.Count || marks[i].done) return; var m = marks[i]; m.done = true; n++; m.beam.SetActive(false); if (tell && m.spawn < 0) Net.Quest(i); if (task.kind == "collect") m.go.gameObject.SetActive(false); else if (task.kind == "relay") m.fire = Lamp(m.pos, 1.4f); Fx.Burst("pickup", m.pos.Up(1), light); Game.sound.Play("loot_rare", 1, m.pos);
        if (n >= marks.Count) { back = true; Game.ui.Banner("Task done", "Return to the " + Who); } else Game.ui.Toast($"{n} of {marks.Count} {task.things}", "good");
    }
    public void Slain(int spawn) { if (spawn >= 0) Count(marks.FindIndex(m => m.spawn == spawn)); }
    public bool Back => back; public bool Lit(Vector3 p) => marks.Exists(m => m.done && m.pos == p);
    /** Joining later: what the party has done already. */
    public void Catch(int mask, bool gone) { if (!gone) { for (int i = 0; i < marks.Count; i++) if ((mask >> i & 1) != 0) Count(i, false); return; } foreach (var m in marks) { m.done = true; m.beam.SetActive(false); if (task.kind == "collect") m.go.gameObject.SetActive(false); } n = marks.Count; back = true; if (!open) Unseal(); }
    public int Mask { get { int k = 0; for (int i = 0; i < marks.Count; i++) if (marks[i].done) k |= 1 << i; return k; } }
    /** The way opens; everyone in the party gets the reward. */
    public void Open(bool tell = true)
    {
        if (open) return; Unseal(); if (tell) Net.Quest(255); var r = Game.rpg; Game.ui.Speak(task.name, task.end); Game.sound.Play("stone_crumble", 1, gatePos); Game.sound.Play("checkpoint"); Fx.Burst("explosion", gatePos, light, 1.6f); Fx.Shake(.12f, .5f); Game.ui.Banner("The way is open", "Climb on"); r.AddGold(60 + 14 * r.level); r.AddPotion(); r.Add(r.Roll(r.level, "chest", true));
    }
    public (string text, System.Action run) Update(float dt)
    {
        if (!told && (wait -= dt) <= 0) Tell(); if (here && (!Near(level.hermitNear, 16) || Near(level.hermit, 12))) Leave(); var stands = here ? level.hermitNear : level.hermit; if (Near(stands, 9)) face = U.DampAngle(face, U.Yaw(Game.player.pos - stands), 4, dt); man.rotation = Quaternion.Euler(0, face * Mathf.Rad2Deg, 0); man.localScale = new Vector3(1, 1 + .008f * Mathf.Sin(Game.time * 1.6f), 1);
        bool flick = (puff -= dt) <= 0; if (flick) puff = .13f; void Burn(Vector3 p, float s) { if (flick && Near(p, 45)) Fx.Burst("fire", p, null, s, default, 8); } if (task.kind == "relay") { Burn(task.source.Up(1.2f), .75f); foreach (var m in marks) if (m.done) Burn(m.pos.Up(.8f), .5f); }
        if (open) { if (fade > 0) { fade -= dt / 1.6f; gateMat.SetFloat("_K", Mathf.Max(0, fade)); if (fade <= 0) gate.SetActive(false); } return default; }
        if (task.kind == "collect") { for (int i = 0; i < marks.Count; i++) { var m = marks[i]; if (m.done) continue; m.go.SetPositionAndRotation(m.pos.Up(1 + .12f * Mathf.Sin(Game.time * 2 + m.pos.x)), Quaternion.Euler(0, Game.time * 74, 0)); if (Near(m.pos.Up(.4f), 1.8f)) Count(i); } }
        else if (task.kind == "hunt") { foreach (var m in marks) { if (m.done) continue; var e = Game.foes.Champion(m.spawn); m.beam.SetActive(e != null); if (e != null) m.beam.transform.position = m.pos = e.pos; } }
        else if (!back)
        {
            if (hold > 0) { hold -= dt; var p = Game.player.pos.Up(2.05f); Burn(p, .4f); if (hold <= 0 || !Game.player.alive) { hold = 0; Game.ui.Toast("The flame died", "warn"); Game.sound.Play("hit_ice", 1, p); } } for (int i = 0; i < marks.Count && hold > 0; i++) if (!marks[i].done && Near(marks[i].pos, 2.4f)) { hold = 0; Count(i); }
            sourceBeam.SetActive(hold <= 0); if (hold <= 0 && !back && Near(task.source, 3)) return ("Take the flame", () => { told = true; hold = task.time; Game.sound.Play("fire_cast", 1, task.source); });
        }
        if (here && Near(level.hermitNear, 2.9f)) return ("Talk to the " + Who, Tell); if (!Near(level.hermit, 2.9f)) return default; return back ? ("Hand it over", () => Open()) : ("Talk to the " + Who, Tell);
    }
    /** The line under the compass while the way is sealed, or null. */
    public string Text => open || !told && n == 0 ? null : back ? "Return to the " + Who : task.kind switch { "relay" => hold > 0 ? $"Light a brazier: {Mathf.CeilToInt(hold)} s left" : $"Carry the flame to the braziers: {n} of {marks.Count}", "hunt" => $"Kill the {task.things}: {n} of {marks.Count}", _ => $"Find the {task.things}, {n} of {marks.Count}" };
    public Vector3? Target { get { if (Text == null) return null; if (back) return level.hermit; if (task.kind == "relay" && hold <= 0) return task.source; Mark b = null; foreach (var m in marks) if (!m.done && (b == null || (m.pos - Game.player.pos).sqrMagnitude < (b.pos - Game.player.pos).sqrMagnitude)) b = m; return b?.pos; } }
}
