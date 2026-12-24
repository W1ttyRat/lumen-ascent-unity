// The hero's body: layers walking, blocking, jumping, climbing and one-shot moves, swaps armour and weapons, colours the light in the plates.
using System; using System.Collections.Generic; using UnityEngine;
public class HeroModel
{
    public readonly Motion motion; public readonly Rig rig; public readonly Transform weaponBase, weaponTip, muzzle; public bool grounded = true, climbing, blocking, sprinting; public float vy, climbPhase; public string element;
    public static readonly Dictionary<string, int[]> Skins = new() { ["aurora"] = new[] { 0x12e6ff, 0x18ff9a, 0x66727f, 0x9a8d78, 0x143642 }, ["solar"] = new[] { 0xffc23a, 0xff8a10, 0x75665a, 0xc08a3c, 0x4a2a0a }, ["void"] = new[] { 0x8a3bff, 0xff38d8, 0x5f5876, 0x8d7fae, 0x2a1a49 }, ["crimson"] = new[] { 0xff1a22, 0xff5a18, 0x685a5e, 0xa0664e, 0x560b10 }, ["wild"] = new[] { 0x7dff4a, 0xffe08a, 0x5a5240, 0x8a6a3a, 0x1c3a14 }, ["rime"] = new[] { 0xbff2ff, 0x5ab4ff, 0x8a9cae, 0xd8ecf6, 0x1e4a72 }, ["dragon"] = new[] { 0xff6a14, 0xffc83a, 0x2e2422, 0x8a3a18, 0x4a0e06 }, ["blood"] = new[] { 0xff0a28, 0xff4a4a, 0x1a0c10, 0x9a1420, 0x3a0008 }, ["prism"] = new[] { 0xffffff, 0xffffff, 0x16161f, 0xe8ecff, 0x0b0a16 }, ["seraph"] = new[] { 0xfff0b8, 0xffc04a, 0xd6d2c6, 0xe0b050, 0xb8a888 }, ["widow"] = new[] { 0xff2a50, 0xff7a9a, 0x1e1a20, 0x5a1a28, 0x14060c }, ["foxfire"] = new[] { 0x4ab8ff, 0xb8f0ff, 0xc4ccd6, 0xb83a30, 0xa02820 } };
    public static readonly Dictionary<string, int[]> Aura = new() { ["fire"] = new[] { 0xff7a1e, 0xff3a08, 0x7a5a50 }, ["ice"] = new[] { 0x8fe4ff, 0x4aa8ff, 0xa8c6d8 }, ["lightning"] = new[] { 0xc4b0ff, 0x7a5cff, 0x80789a } };
    static readonly int[] TierTrim = { 0x6f757c, 0x92704a, 0xa4a9b2, 0xb88f48, 0xd9a850 };
    static readonly Dictionary<string, float> Legs = new() { ["land"] = .6f, ["drink"] = 0, ["cast"] = .15f, ["hit"] = .35f, ["attack1"] = .25f, ["attack2"] = .25f, ["attack3"] = .8f, ["haft1"] = .25f, ["haft2"] = .25f, ["haft3"] = .8f, ["spear1"] = .35f, ["spear2"] = .35f, ["spear3"] = .8f, ["flourish"] = .2f, ["heavy"] = .8f, ["parry"] = .1f, ["twin1"] = .25f, ["twin2"] = .25f, ["twin3"] = .8f, ["shield1"] = .35f, ["shield2"] = .25f, ["shield3"] = .8f, ["haul1"] = .3f, ["haul2"] = .3f, ["haul3"] = .8f, ["menhir1"] = .5f, ["weave1"] = .1f, ["weave2"] = .1f, ["weave3"] = .3f, ["page1"] = .1f, ["page2"] = .1f, ["comet"] = .1f, ["swing1"] = .25f, ["swing2"] = .25f, ["swing3"] = .8f, ["ring1"] = .25f, ["ring2"] = .25f, ["strum1"] = .1f, ["strum2"] = .1f, ["moths"] = .15f, ["wave"] = .25f, ["arrow"] = .4f, ["aegis"] = .3f, ["mend"] = .3f, ["sun2"] = .8f, ["slab2"] = .8f, ["void2"] = .3f, ["void3"] = .6f, ["lamp2"] = .8f }; // how much of the legs a move takes while walking; the others take all
    static readonly Dictionary<string, string> Swap = new() { ["axe attack1"] = "haft1", ["axe attack3"] = "heavy", ["axe heavy"] = "haft3", ["hammer attack1"] = "haft1", ["hammer attack2"] = "haft2", ["hammer attack3"] = "heavy", ["hammer heavy"] = "haft3", ["spear attack1"] = "spear1", ["spear attack2"] = "spear2", ["spear attack3"] = "haft3", ["spear heavy"] = "spear3", ["spear charge"] = "spearcharge",
        ["twinblade attack1"] = "twin1", ["twinblade attack2"] = "twin2", ["twinblade attack3"] = "twin3", ["twinblade heavy"] = "twin3", ["shield attack1"] = "shield1", ["shield attack2"] = "shield2", ["shield attack3"] = "shield3", ["shield heavy"] = "shield3", ["anchor attack1"] = "haul1", ["anchor attack2"] = "haul2", ["anchor attack3"] = "haul3", ["anchor heavy"] = "haul3", ["menhir attack1"] = "menhir1", ["menhir attack2"] = "haul2", ["menhir attack3"] = "haul3", ["menhir heavy"] = "menhir1",
        ["weaver attack1"] = "weave1", ["weaver attack2"] = "weave2", ["weaver attack3"] = "weave3", ["weaver heavy"] = "weave3", ["tome attack1"] = "page1", ["tome attack2"] = "page2", ["keeper attack1"] = "swing1", ["keeper attack2"] = "swing2", ["keeper attack3"] = "swing3", ["keeper heavy"] = "swing3", ["bell attack1"] = "ring1", ["bell attack2"] = "ring2", ["bell heavy"] = "ring1", ["harp attack1"] = "strum1", ["harp attack2"] = "strum2",
        ["shield dodge"] = "shove", ["haul dodge"] = "shove", ["weaver dodge"] = "twirl", ["challenge"] = "beat", [" heavy2"] = "sun2", [" heavy3"] = "sun3", ["shield heavy2"] = "slab2", ["shield heavy3"] = "slab3", ["haul heavy2"] = "slab2", ["haul heavy3"] = "slab3", ["weaver heavy2"] = "void2", ["weaver heavy3"] = "void3", ["keeper heavy2"] = "lamp2", ["keeper heavy3"] = "lamp3", ["shield charge"] = "stonecharge", ["haul charge"] = "stonecharge", ["weaver charge"] = "starcharge", ["keeper charge"] = "lampcharge", ["mountain"] = "leap", ["stillness"] = "still", ["sanctuary"] = "kneel" };
    /** How a weapon is carried: walking, standing and guarding look different for each. The others are held like a sword. */
    static readonly Dictionary<string, string> Stance = new() { ["shield"] = "shield", ["anchor"] = "haul", ["menhir"] = "haul", ["staff"] = "weaver", ["orb"] = "weaver", ["tome"] = "weaver", ["lantern"] = "keeper", ["bell"] = "keeper", ["harp"] = "keeper" };
    static readonly Dictionary<string, int[]> Livery = new() { ["stoneheart"] = new[] { 0xffa030, 0xff5a14, 0x7d7264, 0xa07840, 0x4e2a16 }, ["starweaver"] = new[] { 0x9a7cff, 0x46c8ff, 0x3e3c6c, 0xd0b060, 0x2c1e66 }, ["lanternkeeper"] = new[] { 0xffc860, 0xffe9a0, 0x7e7260, 0xe0b058, 0xb8a67e } }; // the first skin takes the colours of the class
    static RigData extra; // clothes and moves of the classes
    readonly SkinnedMeshRenderer body, weapon, garb; readonly Flair flair; string stance; string cls = "dawnblade"; bool shown = true; public Color Tint => now[0]; readonly Cape cape; readonly Transform sword, hand, chest; readonly RigData.Clip up, down, climb; RigData.Clip idle, block; RigData.Clip[] loco; readonly float[] P, Q, R, prev;
    readonly Color[] now = new Color[5], want = new Color[5]; string skin = "aurora", kind = "sword"; int armor; RigData.Clip act; string name; float actT, actDur = 1, actW, prevW, since, fade, speed, target, dir, dirTarget, phase, time, blockW, airW, climbW, fallVy, boost, boostT, flash, glow = 1, dissolve, veil, drawn = 1; bool dying, stowed, snap = true;

    public HeroModel()
    {
        rig = new Rig("hero", "Hero"); motion = new Motion(rig, true); var d = rig.data; muzzle = rig.muzzle; sword = rig.Bone("sword"); hand = rig.Bone("handR"); chest = rig.Bone("chest"); P = rig.Pose(); Q = rig.Pose(); R = rig.Pose(); prev = rig.Pose();
        idle = d.Find("idle"); block = d.Find("block"); up = d.Find("airup"); down = d.Find("airdown"); climb = d.Find("climb"); loco = Array.FindAll(d.clips, c => c.name == "loco"); body = rig.Skin(d.FindPart("armor0")); if (!extra) extra = Resources.Load<RigData>("classes"); foreach (var c in extra.clips) c.own = extra.data; garb = rig.Skin(extra.parts[0]); garb.sharedMaterial = body.material; garb.enabled = false; flair = new Flair(this); weapon = rig.Skin(d.FindPart("sword0"));
        weaponBase = new GameObject("base").transform; weaponTip = new GameObject("tip").transform; weaponBase.SetParent(sword, false); weaponTip.SetParent(sword, false); cape = new Cape(d.FindPart("cape"), rig); regalia = new Regalia(chest, rig.Bone("head")); SetSkin(skin); SetWeapon(0, "sword", null); Update(0);
    }
    public Transform root => rig.root;
    public bool mine; // the hero of this machine, whose moves friends should see
    public void Play(string move, float dur = .6f)
    {
        if (mine && Net.rec) Net.Move(move, dur);
        if (Swap.TryGetValue(kind + " " + move, out var s) || Swap.TryGetValue(stance + " " + move, out s) || Swap.TryGetValue(move, out s)) move = s; if (act != null) { Array.Copy(R, prev, R.Length); prevW = actW; } else prevW = 0;
        act = rig.data.Find(move) ?? extra.Find(move) ?? rig.data.Find("attack1"); name = move; actT = 0; actDur = Mathf.Max(.05f, dur); fade = since = 0; dying = move == "die"; bool charge = move.EndsWith("charge"); if (charge && act.own != null) actDur = Player.Stages[^1]; if (charge) boostT = 30; else if (move == "levelup") boostT = 1.6f; else if (move is "nova" or "cast" or "heavy" || act.own != null && move[^1] is < '0' or > '9') boostT = .9f; else if (boostT > 2) boostT = .5f;
    }
    public void Stop() { act = null; actW = 0; dying = false; }
    public void Locomotion(float v, float d = 0) { target = v; dirTarget = d; }
    public void HitFlash() => flash = 1;
    public void Dissolve(float k) { dissolve = k; foreach (var r in new Renderer[] { body, weapon, cape.mesh }) r.enabled = k < .995f; garb.enabled = k < .995f && cls != "dawnblade"; }
    public void Show(bool on) { if (rig.go.activeSelf != on) rig.go.SetActive(on); shown = on; cape.go.SetActive(on && cls != "stoneheart"); }
    public void ResetCape() => cape.Reset();
    readonly Regalia regalia;
    public void SetSkin(string id) { skin = Skins.ContainsKey(id) ? id : "aurora"; regalia.Set(skin); var s = skin == "aurora" && Livery.TryGetValue(cls, out var own) ? own : Skins[skin]; for (int i = 0; i < 5; i++) want[i] = U.Hex(s[i]); want[3] = Color.Lerp(U.Hex(TierTrim[armor]), want[3], .6f); }
    public void SetArmor(int tier) { armor = tier; var p = rig.data.FindPart("armor" + tier); body.sharedMesh = Bare(p.mesh, cls, tier); garb.enabled = cls != "dawnblade" && dissolve < .995f; if (cls != "dawnblade") garb.sharedMesh = extra.FindPart(cls + tier / 2).mesh; SetSkin(skin); }
    static readonly Dictionary<string, Mesh> bare = new();
    /** The armour without what the clothes of a class take the place of: crest and shoulder plates, for cloth also the plates over the thighs. */
    Mesh Bare(Mesh m, string c, int tier)
    {
        if (c == "dawnblade") return m; if (bare.TryGetValue(c + tier, out var had) && had) return had; var bones = rig.data.bones; int head = Array.IndexOf(bones, "head"); var mid = m.bindposes[head].inverse.MultiplyPoint3x4(new Vector3(0, .06f, 0)); var v = m.vertices; var w = m.boneWeights; var off = new bool[v.Length];
        for (int i = 0; i < v.Length; i++) { string b = bones[w[i].boneIndex0]; var d = v[i] - mid; off[i] = b.StartsWith("paul") || c != "stoneheart" && b.StartsWith("tas") || w[i].boneIndex0 == head && new Vector3(d.x / .125f, d.y / .185f, d.z / .15f).sqrMagnitude > 1; }
        var t = m.triangles; var keep = new List<int>(t.Length); for (int i = 0; i < t.Length; i += 3) if (!off[t[i]] && !off[t[i + 1]] && !off[t[i + 2]]) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        var o = UnityEngine.Object.Instantiate(m); o.hideFlags = HideFlags.HideAndDontSave; o.SetTriangles(keep, 0); return bare[c + tier] = o;
    }
    /** The weapon tells the class, for friends as well. */
    void Wear(string k)
    {
        var c = Rpg.Holder(k); string s = Stance.GetValueOrDefault(k); flair.Set(c); if (s != stance || idle == null) { stance = s; var d = s == null ? rig.data : extra; string x = s == null ? "" : "-" + s; idle = d.Find("idle" + x); block = d.Find("block" + x); loco = Array.FindAll(d.clips, q => q.name == "loco" + x); }
        if (cls == c.id) return; cls = c.id; rig.root.localScale = Vector3.one * (cls == "stoneheart" ? 1.08f : 1); cape.go.SetActive(shown && cls != "stoneheart"); cape.Reset(); SetArmor(armor);
    }
    public void SetWeapon(int tier, string k, string el) { kind = k; Wear(k); element = el; var p = Arms.Get(k, tier, rig.data); weapon.sharedMesh = p.mesh; weaponBase.localPosition = new Vector3(0, 0, p.reach.x); weaponTip.localPosition = new Vector3(0, 0, p.reach.y); }
    static float Stride(float v) => Mathf.Lerp(.75f + .45f * v, 1.55f + .232f * v, U.Smooth(2.5f, 5.5f, v));

    void Loco(float[] o, float v)
    {
        int s = 0; float[] at = { 1.5f, 3, 4.5f, 6.5f, 9 }; while (s < 3 && v > at[s + 1]) s++; float ks = Mathf.Clamp01((v - at[s]) / (at[s + 1] - at[s])), dd = Mathf.Repeat(dir / U.Tau, 1) * 8; int a = (int)dd % 8; float kd = dd - (int)dd; bool first = true;
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
        {
            float w = (i == 0 ? 1 - ks : ks) * (j == 0 ? 1 - kd : kd); if (w < .001f) continue; float deg = (a + j) % 8 * 45; RigData.Clip c = null; foreach (var x in loco) if (x.speed == at[s + i] && Mathf.Abs(x.dir - deg) < 1) c = x; rig.Sample(c, phase, o, true, w, !first); first = false;
        }
    }
    public void Update(float dt)
    {
        dt = Mathf.Min(dt, .1f); time += dt; speed = U.Damp(speed, target, 11, dt); dir = speed < .15f ? dirTarget : U.DampAngle(dir, dirTarget, 10, dt); phase = (phase + dt * speed / Stride(speed)) % 1; float v = speed, mv = U.Smooth(.12f, 1.1f, v);
        rig.Sample(idle, time / idle.seconds, P, true); if (mv > 0) { Loco(Q, Mathf.Max(v, .5f)); rig.Mix(Q, Q, 0); rig.Mix(P, Q, mv); }
        blockW = U.Damp(blockW, blocking ? 1 : 0, 16, dt); if (blockW > .005f) { rig.Sample(block, 0, Q, false); float m = blockW * (1 - mv); rig.Mix(P, Q, m, blockW, m); }
        airW = U.Damp(airW, grounded || climbing ? 0 : 1, grounded ? 20 : 13, dt); if (airW > .005f) { fallVy = U.Damp(fallVy, vy, 14, dt); rig.Sample(up, 0, Q, false); rig.Sample(down, 0, R2, false); rig.Mix(Q, R2, U.Smooth(2.5f, -5, fallVy)); rig.Mix(P, Q, airW); } else fallVy = 0;
        climbW = U.Damp(climbW, climbing ? 1 : 0, 14, dt); if (climbW > .005f) { rig.Sample(climb, climbPhase, Q, true); rig.Mix(P, Q, climbW); }
        if (act != null)
        {
            actT += dt / actDur; since += dt; float inT = Mathf.Clamp(.16f * actDur, .05f, .12f); rig.Sample(act, Mathf.Min(1, actT), R, false);
            if (prevW > 0) { float w = 1 - U.Smooth(0, inT * 1.4f, since); if (w > 0) rig.Mix(R, prev, w); actW = Mathf.Max(prevW, U.Smooth(0, inT, since)); } else actW = U.Smooth(0, inT, since);
            float own = Mathf.Lerp(Legs.TryGetValue(name, out var l) ? l : 1, 1, 1 - U.Smooth(.6f, 2.2f, v)), low = own * (1 - airW * (own < 1 ? 1 : .35f)); if (actT >= 1 && !dying && !(name.EndsWith("charge") && since < 30)) { fade += dt; actW = 1 - U.Smooth(0, .2f, fade); }
            rig.Mix(P, R, actW * Mathf.Lerp(.45f, 1, low), actW, actW * low); if (fade >= .2f) act = null;
        }
        veil = act != null && name == "twirl" ? .98f * U.Smooth(.02f, .22f, actT) * (1 - U.Smooth(.68f, .98f, actT)) : 0; // the wizard's dash: the body turns to starlight and comes together again
        bool stow = climbing || act != null && name == "mantle" && actT < .75f; if (stow != stowed) { stowed = stow; drawn = 0; sword.SetParent(stow ? chest : hand, false); if (stow) sword.SetLocalPositionAndRotation(new Vector3(.14f, .27f, -.2f), Quaternion.LookRotation(new Vector3(-.52f, -.85f, 0), new Vector3(-.85f, .52f, 0))); }
        rig.Apply(P, stowed ? sword : null); if (rig.go.activeInHierarchy) motion.Apply(dt, climbing ? "climb" : act != null ? name : null, Mathf.Clamp01(actT), dying); drawn = Mathf.Min(1, drawn + dt * 6); sword.localScale = Vector3.one * Mathf.Max(.02f, U.Smooth(0, 1, drawn));
        float k = snap ? 1 : 1 - Mathf.Exp(-7 * dt); snap = false; for (int i = 0; i < 5; i++) now[i] = Color.Lerp(now[i], want[i], k); flash = Mathf.Max(0, flash - dt * 6); boostT = Mathf.Max(0, boostT - dt); boost = U.Damp(boost, boostT > 0 ? .35f : blocking ? .15f : 0, 8, dt); glow = U.Damp(glow, dying ? .45f : 1, 5, dt);
        foreach (var m in new[] { body.material, cape.mesh.material, weapon.material }) m.SetFloat("_Rainbow", skin == "prism" ? 1 : 0); Paint(body.material); Paint(cape.mesh.material); var wm = weapon.material; Paint(wm); if (element != null) { var c = Aura[element]; wm.SetColor("_A", U.Hex(c[0]).gamma); wm.SetColor("_B", U.Hex(c[1]).gamma); wm.SetColor("_MetalCol", U.Hex(c[2]).gamma); }
        if (rig.go.activeSelf) { if (dissolve < .3f) { bool on = Net.rec; Net.rec = false; flair.Update(dt, kind, speed, phase, grounded, act != null ? name : null, actT); Net.rec = on; } if (cape.go.activeSelf) cape.Update(dt); regalia.Update(dt, airW, speed, dissolve < .3f && veil < .3f); }
    }
    readonly float[] R2 = new float[512];
    void Paint(Material m) { m.SetColor("_A", now[0].gamma); m.SetColor("_B", now[1].gamma); m.SetColor("_MetalCol", now[2].gamma); m.SetColor("_TrimCol", now[3].gamma); m.SetColor("_ClothCol", now[4].gamma); m.SetFloat("_GlowK", glow); m.SetFloat("_Flash", flash * flash); m.SetFloat("_Dissolve", Mathf.Max(dissolve, veil)); m.SetFloat("_Tier", armor); m.SetFloat("_Boost", boost); }
}
