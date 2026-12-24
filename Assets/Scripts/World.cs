// What stands in the world to be found: chests, potions, sacks, checkpoints and the merchant. What lies below the world is in Depths.cs.
using System.Collections.Generic; using UnityEngine;
public class World
{
    class Chest { public LevelData.Spot at; public Transform hinge; public GameObject go; public Material glow; public Solid solid; public bool open, mimic; public float t, asked = -9; } class Pick { public Vector3 pos; public GameObject go; public Transform glint; public bool taken; public float asked = -9; public int id; public Item item; }
    readonly List<Chest> chests = new(); readonly List<Pick> potions = new(), loot = new(), dropped = new(); int drops; readonly List<Fx.Beacon> beacons = new(); readonly LevelData level; readonly Transform root = new GameObject("Things").transform; public readonly Nests nests; Transform lamp; int active = -1;
    static readonly Color Gold = U.Hex(0xffd27a);
    public LevelData.Spot? Checkpoint => active < 0 ? null : Game.depths is { open: true } d && Depths.Under(level.checkpoints[active].pos) ? d.Above : level.checkpoints[active]; // nobody has to go through the depths twice

    public World(LevelData l)
    {
        level = l; foreach (var c in l.chests)
        {
            var g = new GameObject("chest"); g.transform.SetParent(root); g.transform.SetPositionAndRotation(c.pos, Quaternion.Euler(0, c.yaw, 0)); PropLibrary.Make("chest_base", g.transform); var h = new GameObject("hinge").transform; h.SetParent(g.transform, false); h.localPosition = new Vector3(0, .52f, -.35f); PropLibrary.Make("chest_lid", h);
            var glow = Fx.Mat("Line"); glow.SetVector("_Col", Vector4.zero); var q = Fx.New("glow", Plane(.95f, .55f), glow, g.transform); q.transform.localPosition = new Vector3(0, .535f, 0); chests.Add(new Chest { at = c, go = g, hinge = h, glow = glow, solid = Game.phys.Add(new Solid { box = true, center = c.pos.Up(.4f), half = new Vector3(.6f, .42f, .42f), yaw = c.yaw * Mathf.Deg2Rad, noCamera = true, surface = "wood" }) });
        }
        var pool = new List<Chest>(Net.Client ? new() : chests); for (int n = U.Chance(.35f) ? 2 : 1; n > 0 && pool.Count > 1; n--) { var m = pool[Random.Range(0, pool.Count)]; m.mimic = true; pool.Remove(m); } // rolled anew each time; watch the lid, now and then it twitches
        foreach (var p in l.potions) { var g = PropLibrary.Make("flask", root); g.transform.position = p; potions.Add(new Pick { pos = p, go = g }); } var star = Fx.Mat("Glint"); foreach (var p in l.loot) { var g = PropLibrary.Make("sack", root); g.transform.position = p; var s = Fx.New("glint", Fx.Quad, star, g.transform); s.transform.localPosition = Vector3.up * .45f; loot.Add(new Pick { pos = p, go = g, glint = s.transform }); }
        foreach (var c in l.checkpoints) beacons.Add(new Fx.Beacon(c.pos, U.Hex(0x5ff2e0)));
        Game.rpg.Restock(); var man = new GameObject("merchant").transform; man.SetParent(root); man.SetPositionAndRotation(l.merchant.pos, Quaternion.Euler(0, l.merchant.yaw, 0)); foreach (var n in new[] { "merchant_body", "merchant_glow", "merchant_lamp", "merchant_cage", "merchant_box", "merchant_sign" }) { var g = PropLibrary.Make(n, man, n is not ("merchant_glow" or "merchant_lamp")); if (n == "merchant_lamp") lamp = g.transform; } Game.phys.Add(new Solid { center = l.merchant.pos.Up(.9f), radius = .5f, half = new Vector3(.5f, .9f, .5f), noCamera = true });
        var li = new GameObject("lantern").AddComponent<Light>(); li.transform.SetParent(man, false); li.transform.localPosition = new Vector3(.4f, 1.6f, .8f); li.type = LightType.Point; li.color = new Color(1, .72f, .38f); li.intensity = 3; li.range = 9; nests = new Nests(l, root);
    }
    static Mesh Plane(float w, float d) { var m = new Mesh { vertices = new[] { new Vector3(-w / 2, 0, -d / 2), new(w / 2, 0, -d / 2), new(-w / 2, 0, d / 2), new(w / 2, 0, d / 2) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; m.RecalculateBounds(); return m; }
    static bool Near(Vector3 a, float r) => Vector3.Distance(a, Game.player.pos) < r;

    void Open(Chest c)
    {
        var r = Game.rpg; Game.sound.Play("chest", 1, c.at.pos); Fx.Burst("pickup", c.at.pos.Up(.8f), Gold); if (level.world >= 3 && U.Chance(.2f)) r.Unlock("wild"); if (level.world >= 6 && U.Chance(.2f)) r.Unlock("widow"); var it = r.Roll(r.level, c.at.tier > 0 ? "boss" : "chest"); if (it != null) r.Add(it); r.AddGold(20 + Random.Range(0, 21) + r.level * 6);
    }
    // ---------------------------------------------------------------- one of each for the whole party: 0 chests, 1 potions, 2 sacks, 3 what somebody dropped
    Pick Find(int kind, int i) { if (kind == 3) return dropped.Find(x => x.id == i); var l = kind == 1 ? potions : loot; return i < l.Count ? l[i] : null; }
    /** This hero wants it. A guest has to ask the host, and asks again when no answer comes. */
    void Want(int kind, int i, ref float asked) { if (!Net.Client) { Grant(kind, i, Net.Me, Game.rpg.level); return; } if (Time.unscaledTime - asked < 1) return; asked = Time.unscaledTime; Net.Claim(kind, i); }
    /** The host decides: whoever comes first gets it. */
    public void Grant(int kind, int i, byte who, int level)
    {
        if (kind > 3 || i < 0) return; bool mimic = false; if (kind == 0) { if (i >= chests.Count || chests[i].open) return; var c = chests[i]; mimic = c.mimic; if (mimic) { bool on = Net.rec; Net.rec = Net.Host; Game.foes.Mimic(c.at.pos, c.at.yaw * Mathf.Deg2Rad, level).drops = c.at.tier > 0 ? 2 : 1; Net.rec = on; } } else if (Find(kind, i) is not { taken: false }) return;
        Net.Taken(kind, i, who, mimic); Taken(kind, i, who == Net.Me, mimic);
    }
    /** It is gone, and if it is mine I have it now. Before: it was taken before this player came. */
    public void Taken(int kind, int i, bool mine, bool mimic, bool before = false)
    {
        if (kind == 0) { if (i >= chests.Count || chests[i].open) return; var c = chests[i]; c.open = true; c.mimic = mimic; if (mimic) { c.t = 1; c.go.SetActive(false); c.solid.disabled = true; } else if (mine) Open(c); else if (!before) Game.sound.Play("chest", 1, c.at.pos); return; }
        var p = Find(kind, i); if (p == null || p.taken) return; p.taken = true; p.go.SetActive(false); if (kind == 3) { dropped.Remove(p); Object.Destroy(p.go); } if (!mine) return; if (kind == 2) { Take(p); return; }
        Fx.Burst("pickup", p.pos.Up(.4f), kind == 1 ? U.Hex(0xff6a78) : Gold); Game.sound.Play("pickup", 1, p.pos); if (kind == 1) Game.rpg.AddPotion(); else Game.rpg.Add(p.item);
    }
    // for the checks
    public string Bites => string.Concat(chests.ConvertAll(c => c.mimic ? "1" : "0")); public bool IsOpen(int i) => chests[i].open; public int Lying => dropped.Count; public Vector3 LiesAt => dropped[0].pos; public void Want(int kind, int i) { float at = -9; if (!IsOpen(i)) Want(kind, i, ref at); }
    /** Which chests bite is the host's to know. */
    public void Mimics(ulong mask) { for (int i = 0; i < chests.Count; i++) if (!chests[i].open) chests[i].mimic = (mask >> i & 1) != 0; }
    /** Tells a friend who just came what is left. */
    public void Tell(Net.Peer to)
    {
        ulong m = 0; for (int i = 0; i < chests.Count; i++) { if (chests[i].mimic && !chests[i].open) m |= 1UL << i; if (chests[i].open) Net.Taken(0, i, 255, chests[i].mimic, to); } Net.Mimics(m, to);
        for (int i = 0; i < potions.Count; i++) if (potions[i].taken) Net.Taken(1, i, 255, false, to); for (int i = 0; i < loot.Count; i++) if (loot[i].taken) Net.Taken(2, i, 255, false, to); foreach (var p in dropped) Net.Lay(p.id, p.item, p.pos, to);
    }
    /** Puts an item on the ground in front of the hero, for whoever wants it. */
    public void Drop(Item it) { var h = Game.player; var p = h.pos + U.Dir(h.yaw) * .9f; float y = Game.phys.Ground(p.x, p.z, h.pos.y + 1); p = Mathf.Abs(y - h.pos.y) > 1.2f ? h.pos : p.Y(y); if (Net.Client) Net.Drop(it, p); else Lay(it, p); Game.sound.Play("equip"); }
    /** Host: a new thing lies here. The oldest goes when there are too many. */
    public void Lay(Item it, Vector3 p) { if (dropped.Count >= 60) Grant(3, dropped[0].id, 254, 1); drops = drops % 60000 + 1; Net.Lay(drops, it, p); Put(drops, it, p); }
    public void Put(int id, Item it, Vector3 p) { if (dropped.Exists(x => x.id == id)) return; var g = PropLibrary.Make("sack", root); g.transform.position = p; var s = Fx.New("glint", Fx.Quad, Fx.Mat("Glint"), g.transform); s.transform.localPosition = Vector3.up * .45f; dropped.Add(new Pick { id = id, item = it, pos = p, go = g, glint = s.transform }); }
    static void Shine(Pick l) { float k = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Game.time * 1.6f + l.pos.x)), 12); l.glint.rotation = Game.cam.transform.rotation * Quaternion.Euler(0, 0, Game.time * 28); l.glint.localScale = Vector3.one * (.25f + .9f * k); }

    void Take(Pick l) { var r = Game.rpg; float k = Random.value; var it = k < .12f ? r.Roll(r.level, "chest", true) : null; if (it != null) r.Add(it); else if (k > .65f || !r.AddPotion()) r.AddGold(15 + Random.Range(0, 21) + r.level * 5); else Game.ui.Toast("A potion", "good"); Fx.Burst("pickup", l.pos.Up(.3f), Gold); Game.sound.Play("pickup", 1, l.pos); }

    float help;
    /** Holding the key next to a friend who is down brings them back to their feet. */
    bool Help(float dt)
    {
        var p = Game.player; Friend low = null; foreach (var h in Game.heroes) if (h is Friend { Down: true } f && Vector3.Distance(f.pos, p.pos) < 2.4f) low = f; if (low == null) { help = 0; p.Kneel(false); return false; }
        if (!Game.input.Down("interact") || p.Busy && !p.Helping) { p.Kneel(false); help = Mathf.Max(0, help - dt * .5f); Game.ui.Prompt($"Hold to help {low.peer.name} up, {Mathf.CeilToInt(low.Left)} s left"); return true; } // a blow interrupts, but most of the work is kept
        if (!p.Helping) p.Kneel(true); p.helping = true; if ((int)(help / .5f) != (int)((help + dt) / .5f)) Fx.Burst("heal", low.pos, null, .6f); help += dt; Game.ui.Prompt($"Helping {low.peer.name} up, {Mathf.Min(99, (int)(help / Player.HelpTime * 100))}%"); if (help < Player.HelpTime) return true; help = 0; p.Kneel(false); Net.Raise(low.peer.id); return true;
    }
    static bool Within(LevelData.Spot c, Vector3 p) => Vector3.Distance(c.pos, p) < (c.radius > 0 ? c.radius : 3);
    void Reach(int i) { if (active >= 0) beacons[active].Light(false); active = i; beacons[i].Light(true); Game.sound.Play("checkpoint"); Game.player.respawn = level.checkpoints[i].pos; Game.player.respawnYaw = Game.player.yaw; }
    int far = -1; readonly HashSet<Friend> stood = new();
    /** The farthest beacon anybody of the party has reached. */ public int Far => far = Mathf.Max(far, active);
    /** Is there no beacon ahead any more? Then whoever fell rises when a friend enters the arena. */ public bool Last => Far >= (Game.depths is { open: false } d ? d.lastBeacon : beacons.Count - 1);
    /** Weapons break nests and weak walls. */ public void Smash(Vector3 p, float range, float yaw = 0, float angle = 7) { nests.Smash(p, range, yaw, angle); Game.depths?.Smash(p, range); }
    /** This hero rises at the farthest beacon of the party. */ public void Join() { if (Far > active) Reach(far); }
    /** Watches the friends: how far they get and who falls. */
    public void Follow()
    {
        foreach (var h in Game.heroes) if (h is Friend f)
        {
            if (f.alive) { stood.Add(f); for (int i = Far + 1; i < beacons.Count; i++) if (Within(level.checkpoints[i], f.pos)) far = i; }
            else if (!f.Down && stood.Remove(f) && Game.player.alive && !Game.foes.Fighting(f.pos)) Game.ui.Toast(f.peer.name + (Last ? " has fallen and rises when you enter the arena" : " has fallen and rises when you reach a new beacon"), "warn");
        }
    }
    public void Update(float dt)
    {
        var p = Game.player.pos; var r = Game.rpg; Chest best = null; float bd = 2.4f; foreach (var c in chests)
        {
            if (c.open) { if (c.t < 1) { c.t = Mathf.Min(1, c.t + dt * 1.6f); float e = 1 - Mathf.Pow(1 - c.t, 3); c.hinge.localRotation = Quaternion.Euler(-1.9f * e * Mathf.Rad2Deg, 0, 0); c.glow.SetVector("_Col", new Vector4(2.2f, 1.3f, .35f, 1) * (.85f * e)); } continue; }
            if (c.mimic) { float k = (Game.time * .45f + c.at.pos.x + 1000) % 1; c.hinge.localRotation = Quaternion.Euler(k < .12f ? -5.2f * Mathf.Abs(Mathf.Sin(k * 52)) : 0, 0, 0); } float d = Vector3.Distance(c.at.pos, p); if (d < bd) { bd = d; best = c; }
        }
        for (int i = 0; i < potions.Count; i++) { var q = potions[i]; if (q.taken) continue; q.go.transform.position = q.pos.Up(.35f + Mathf.Sin(Game.time * 2.2f + q.pos.x) * .1f); q.go.transform.Rotate(0, dt * 86, 0); if (Near(q.pos, 1.5f) && r.potions < r.MaxPotions) Want(1, i, ref q.asked); }
        for (int i = 0; i < loot.Count; i++) { var l = loot[i]; if (l.taken) continue; Shine(l); if (Near(l.pos, 1.4f)) Want(2, i, ref l.asked); }
        Pick lying = null; float ld = 1.9f; foreach (var l in dropped) { Shine(l); float d = Vector3.Distance(l.pos, p); if (d < ld) { ld = d; lying = l; } }
        for (int i = active + 1; i < beacons.Count; i++) { var c = level.checkpoints[i]; if (!Within(c, p)) continue; Reach(i); Game.ui.Toast("Checkpoint reached", "good"); Game.player.Restore(); r.Save(); break; }
        if (Help(dt)) return; var task = Game.depths?.Use() ?? default; bool use = Game.input.Pressed("interact"), trade = best == null && lying == null && task.text == null && Near(level.merchant.pos, 2.8f); var down = Game.foes.Finishable; if (down != null) { Game.ui.Prompt("Execute"); if (use) Game.I.StartFinish(down); return; }
        Game.ui.Prompt(best != null ? "Open chest" : lying != null ? "Pick up " + lying.item.name : task.text ?? (trade ? "Trade with the merchant" : null)); if (!use) return; if (best != null) Want(0, chests.IndexOf(best), ref best.asked); else if (lying != null) { if (r.pack.Count >= Rpg.MaxPack) Game.ui.Toast("Your pack is full", "warn"); else Want(3, lying.id, ref lying.asked); } else if (task.text != null) task.run(); else if (trade) Game.I.Panel("merchant");
    }
}
