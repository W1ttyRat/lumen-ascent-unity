// What stands in the world to be found: chests, potions, sacks, checkpoints and the merchant. The stranger's errand is in Quest.cs.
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
        Game.sound.Play("chest", 1, c.at.pos); Fx.Burst("pickup", c.at.pos.Up(.8f), Gold); if (level.world >= 3 && U.Chance(.2f)) r.Unlock("wild"); if (level.world >= 6 && U.Chance(.2f)) r.Unlock("widow"); var it = r.Roll(r.level, c.at.tier > 0 ? "boss" : "chest"); if (it != null) r.Add(it); r.AddGold(20 + Random.Range(0, 21) + r.level * 6);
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
        var task = quest.Update(dt); bool use = Game.input.Pressed("interact"), trade = best == null && task.text == null && Near(level.merchant.pos, 2.8f); var down = Game.foes.Finishable; if (down != null) { Game.ui.Prompt("Execute"); if (use) Game.I.StartFinish(down); return; } var low = Game.foes.Beaten; if (low != null) { Game.ui.Prompt("Finish it"); if (use) Game.I.StartFatality(low); return; }
        Game.ui.Prompt(best != null ? "Open chest" : task.text ?? (trade ? "Trade with the merchant" : null)); if (!use) return; if (best != null) Open(best); else if (task.text != null) task.run(); else if (trade) Game.I.Panel("merchant");
    }
}
