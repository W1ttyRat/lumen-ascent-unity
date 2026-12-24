// Plays the game by itself in batch mode, takes pictures on the way and fails loudly on any error. Run: Tools/play.sh tour | bot [-world 1..10]
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEngine.UIElements;
public static class Check
{
    static string Arg(string k) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, k); return i < 0 ? null : a[i + 1]; } static string Mode => Arg("-check"); public static string Hero => Arg("-hero"); static readonly string W = "w" + (Arg("-world") ?? "1") + "-";
    static readonly Stack<IEnumerator> run = new(); static RenderTexture rt, uiRt; static int errors, n; static double began;
    public static void Run() { EditorSceneManager.OpenScene(EditorBuildSettings.scenes[int.Parse(Arg("-world") ?? "1") - 1].path); EditorApplication.isPlaying = true; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Before()
    {
        if (Mode == null) return; Game.manual = true; Rpg.test = true; Application.runInBackground = true; Application.logMessageReceived += (m, st, t) => { if (t is LogType.Error or LogType.Exception or LogType.Assert && !st.Contains("UnityEditor.Search") && ++errors < 12) Say("ERROR " + m.Split('\n')[0] + " @ " + string.Join(" < ", st.Split('\n').Where(x => x.Contains("Assets/Scripts")).Take(3).Select(x => x[(x.IndexOf("(at ") + 4)..].Trim(')')))); };
        Directory.CreateDirectory("Shots"); var p = Resources.Load<PanelSettings>("Ui/Panel"); uiRt = new RenderTexture(1600, 900, 24); p.targetTexture = uiRt; p.clearColor = true; p.colorClearValue = Color.clear; rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); began = EditorApplication.timeSinceStartup; run.Push(Mode switch { "bot" => Bot.Play(), "host" or "guest" => Duo.Play(Mode == "host"), "text" => Letters(), "pack" => Pack(), "weapons" => Weapons(), "portrait" => Portrait(), "motion" => Moves(), "classes" => Classes(), "scenes" => Scenes(), "practice" => Practise(), "rooms" => Rooms(), "mini" => Mini(), _ => Tour() }); EditorApplication.update += Tick;
    }
    public static void Say(string s) => Debug.Log($"LUMEN {s}");
    static void Tick()
    {
        if (Game.cinema == null) { if (EditorApplication.timeSinceStartup - began > 40) { Say("FAILED the game did not start"); Quit(); } return; } if (Game.cam && Game.cam.targetTexture != rt) Game.cam.targetTexture = rt; if (EditorApplication.timeSinceStartup - began > (Mode == "tour" ? 420 : 900)) { Say("FAILED out of time"); Quit(); return; }
        try { while (true) { var top = run.Peek(); if (!top.MoveNext()) { run.Pop(); if (run.Count == 0) { Quit(); return; } continue; } if (top.Current is IEnumerator e) { run.Push(e); continue; } return; } } catch (Exception e) { errors++; Say("ERROR " + e.Message + " " + string.Join(" < ", e.StackTrace.Split('\n').Where(x => x.Contains("Assets")).Take(3).Select(x => x.Trim()))); Quit(); }
    }
    static void Quit() { EditorApplication.update -= Tick; Say($"DONE with {errors} errors in {EditorApplication.timeSinceStartup - began:0} s"); Resources.Load<PanelSettings>("Ui/Panel").targetTexture = null; EditorApplication.Exit(errors > 0 ? 1 : 0); }
    static bool safe; public static void Steps(float seconds, float dt = 1 / 60f) { for (float t = 0; t < seconds; t += dt) { if (safe && Game.player.alive) Game.player.hp = Mathf.Max(Game.player.hp, Game.player.maxHp * .8f); Game.input.Read(); Game.I.Step(dt); } }
    /** A picture while the game runs by itself. */
    public static IEnumerator Photo(string name) { yield return null; yield return null; yield return Merge(name); }
    /** A picture of the game with its interface on top. */
    public static IEnumerator Snap(string name)
    {
        for (int i = 0; i < 4; i++) { Game.I.Step(.016f); yield return null; } yield return Merge(name);
    }
    static IEnumerator Merge(string name)
    {
        yield return null; var a = Grab(rt); var b = Grab(uiRt); var p = a.GetPixels32(); var q = b.GetPixels32(); for (int i = 0; i < p.Length; i++) { float k = 1 - q[i].a / 255f; p[i] = new Color32((byte)Mathf.Min(255, q[i].r + p[i].r * k), (byte)Mathf.Min(255, q[i].g + p[i].g * k), (byte)Mathf.Min(255, q[i].b + p[i].b * k), 255); } a.SetPixels32(p); File.WriteAllBytes($"Shots/{W}{++n:00}-{name}.png", a.EncodeToPNG()); UnityEngine.Object.Destroy(a); UnityEngine.Object.Destroy(b);
    }
    static IEnumerator Wait(float real) { double to = EditorApplication.timeSinceStartup + real; while (EditorApplication.timeSinceStartup < to) { Game.I.Step(.016f); yield return null; } }
    static Texture2D Grab(RenderTexture r) { var old = RenderTexture.active; RenderTexture.active = r; var t = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, r.width, r.height), 0, 0); RenderTexture.active = old; return t; }
    static void Go(Vector3 p, Vector3 look) { Game.player.Spawn(p, U.Yaw(look - p)); Game.player.UpdateCamera(.016f); }

    /** Presses and lets go of the mouse in the middle of e, the way a player does. */
    static IEnumerator Click(VisualElement e) { var p = e.panel; var at = e.worldBound.center; foreach (var type in new[] { EventType.MouseMove, EventType.MouseDown, EventType.MouseUp }) { var o = new Event { type = type, mousePosition = at, button = 0, clickCount = 1 }; using EventBase ev = type == EventType.MouseDown ? PointerDownEvent.GetPooled(o) : type == EventType.MouseUp ? PointerUpEvent.GetPooled(o) : PointerMoveEvent.GetPooled(o); p.visualTree.SendEvent(ev); } yield return null; yield return null; }
    /** Clicking an item in the pack shows what can be done with it, a second click right after puts it on. */
    static IEnumerator Pack()
    {
        Game.I.Begin(true); Game.input.fake = true; var r = Game.rpg; while (r.pack.Count < 12) r.Add(r.Roll(3, "chest", true), true); Game.state = "playing"; Game.I.Panel("inventory"); yield return Wait(1); VisualElement Cell(int i) => Game.ui.Root.Q(null, "grid").Children().ElementAt(i); bool Sells() => Game.ui.Root.Query<Button>().ToList().Any(b => b.text == "Sell" || b.Query<Label>().ToList().Any(l => l.text.StartsWith("Sell")) && b.GetFirstAncestorWithClass("tip") != null);
        foreach (int i in new[] { 0, 11 }) { yield return Click(Cell(i)); yield return Wait(.3f); bool ok = Sells(); yield return Snap("pinned" + i); var tip = Game.ui.Root.Q(null, "tip"); var box = tip?.worldBound ?? default; var all = Game.ui.Root.worldBound; Say($"click on {i}: sell {ok}, tip {box}, screen {all}"); if (!ok || box.yMax > all.yMax + 1 || box.xMax > all.xMax + 1 || box.xMin < 0) Debug.LogError("the item shows no way to sell it"); yield return Wait(1); if (ok) { yield return Click(Cell(i)); yield return Wait(1); } }
        var it = r.pack[3]; yield return Click(Cell(3)); yield return Click(Cell(3)); yield return Wait(.3f); Say("double click wears it: " + r.IsWorn(it)); if (!r.IsWorn(it)) Debug.LogError("a double click does not wear the item");
        foreach (string page in new[] { "skills", "inventory" }) { Game.I.Panel(page); yield return Wait(.3f); Ok("the key switches to " + page, Game.state == "panel" && (Game.ui.Root.Q(null, "stat") != null) == (page == "inventory")); } var rows = Game.ui.Root.Query(null, "attr").ToList().Concat(Game.ui.Root.Query(null, "stat").ToList()).ToList(); int told = 0;
        foreach (var row in rows) { using (var ev = PointerEnterEvent.GetPooled()) { ev.target = row; row.SendEvent(ev); } yield return Wait(.15f); if (Game.ui.Root.Q(null, "tip") is { } t && t.Query<Label>().ToList().Any(l => l.text.Length > 25) && t.worldBound.yMax <= Game.ui.Root.worldBound.yMax && t.worldBound.xMax <= Game.ui.Root.worldBound.xMax) told++; if (row == rows[2] || row == rows[^4]) yield return Snap("stat-help"); using (var ev = PointerLeaveEvent.GetPooled()) { ev.target = row; row.SendEvent(ev); } yield return Wait(.05f); }
        Game.I.Resume(); r.AddGold(2000); r.UsePotion(); int had = r.potions, purse = r.gold; Game.I.Panel("merchant"); yield return Wait(.5f); yield return Snap("shop"); yield return Click(Game.ui.Root.Q<Button>("potion")); yield return Wait(.3f); Ok($"the merchant sells a potion for {r.PotionCost}", r.potions == had + 1 && r.gold == purse - r.PotionCost);
        Ok($"{told} of 15 numbers explain themselves", told == 15);
    }
    static VisualElement GetFirstAncestorWithClass(this VisualElement e, string c) { while (e != null && !e.ClassListContains(c)) e = e.parent; return e; }
    /** Do the letters keep their size after many worlds, and does the inventory open after the game was saved? */
    static IEnumerator Letters()
    {
        Rpg.saveDir = Path.GetFullPath("Temp"); File.Delete("Temp/save.json"); Rpg.test = false; Game.I.Begin(true); Game.input.fake = true;
        { var a = UnityEngine.TextCore.Text.FontAsset.CreateFontAsset("Georgia", "Regular", 64); a.TryAddCharacters(new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray())); bool good = Ui.Sound(a); var g = a.characterLookupTable['r'].glyph; var m = g.metrics; m.width *= 8; g.metrics = m; if (good && !Ui.Sound(a)) Say("a stretched letter is noticed"); else Debug.LogError($"font check wrong, {good}"); UnityEngine.Object.Destroy(a); }
        foreach (int w in new[] { 1, 2, 1, 3 })
        {
            if (Game.level.world != w) { Game.I.Travel(w); for (int i = 0; i < 2000 && !(Game.level && Game.level.world == w && Game.state == "playing"); i++) yield return null; Game.input.fake = true; } var s = Resources.FindObjectsOfTypeAll<UnityEngine.TextCore.Text.FontAsset>(); foreach (var f in s.Where(x => x.characterTable.Count > 0)) { f.characterLookupTable.TryGetValue('r', out var c); Say($"world {w} font {f.name} {f.GetEntityId()} pages {f.atlasTextureCount} size {f.faceInfo.pointSize} letters {f.characterTable.Count} r {c?.glyph.metrics.width}x{c?.glyph.metrics.height} {c?.glyph.glyphRect.width}x{c?.glyph.glyphRect.height}"); }
            Game.rpg.AddGold(400); Game.rpg.Save(); foreach (var p in new[] { "inventory", "skills", "merchant" }) { Game.I.Panel(p); yield return Wait(.4f); if (p == "merchant") foreach (var b in Game.ui.Root.Query<Button>(null, "segb").ToList()) if (b.text == "Gamble") { using var e = NavigationSubmitEvent.GetPooled(); e.target = b; b.SendEvent(e); } yield return Wait(.3f); yield return Snap(p); Game.I.Resume(); }
        }
        foreach (var add in new[] { "J\u00f6tunn", "\u00e4\u00f5\u00fc\u00c4\u00d6 \u017e\u0161", new string(Enumerable.Range(0xa1, 90).Select(i => (char)i).ToArray()), new string(Enumerable.Range(0x100, 200).Select(i => (char)i).ToArray()) })
        {
            Game.ui.Banner(add, add); yield return Wait(.5f); foreach (var f in Resources.FindObjectsOfTypeAll<UnityEngine.TextCore.Text.FontAsset>().Where(x => x.characterTable.Count > 0)) Say($"after {add.Length} letters: {f.name} pages {f.atlasTextureCount} of {f.atlasWidth} padding {f.atlasPadding} letters {f.characterTable.Count} mode {f.atlasPopulationMode}"); yield return Snap("spill"); Game.I.Panel("merchant"); yield return Wait(.4f); yield return Snap("spill-merchant"); Game.I.Resume();
        }
        Rpg.test = true;
    }
    /** The view from a place, cut to a square in the middle, added to a strip. */
    static IEnumerator Shoot(List<Color32[]> strip, Vector3 from, Vector3 at) { Game.cam.transform.position = from; Game.cam.transform.LookAt(at); yield return null; Fx.Update(0); Game.cam.Render(); var t = Grab(rt); strip.Add(t.GetPixels(620, 270, 360, 360).Select(c => (Color32)c).ToArray()); UnityEngine.Object.Destroy(t); }
    static void Strip(List<Color32[]> s, string name) { var t = new Texture2D(360 * s.Count, 360); for (int i = 0; i < s.Count; i++) t.SetPixels32(i * 360, 0, 360, 360, s[i]); File.WriteAllBytes($"Shots/{W}move-{name}.png", t.EncodeToPNG()); }
    /** Strips of the moves of the hero, the enemies and the boss, seen from the side. */
    static IEnumerator Moves()
    {
        var P = Game.player; var F = Game.foes; Game.input.fake = true; Steps(.5f); yield return Wait(1); Game.I.Begin(true); Steps(1); Game.ui.Show(null);
        foreach (var type in F.list.Where(x => !x.isBoss).Select(x => x.type).Distinct().ToArray())
        {
            var e = F.list.First(x => x.type == type && x.alive); Go(e.pos + U.Dir(e.yaw) * (e.radius + 2), e.pos); P.hp = 9000; for (int i = 0; i < 400 && !(e.state == "attack" && e.model.Now != null); i++) Steps(.016f); var s = new List<Color32[]>();
            for (int i = 0; i < 8; i++) { var side = Vector3.Cross(Vector3.up, U.Dir(e.vyaw)); yield return Shoot(s, e.Mid + side * (e.height + 2) + U.Dir(e.vyaw) * 1.5f + Vector3.up, e.Mid); Steps(.11f); } Strip(s, type); F.Damage(e, 1e6f, default); Steps(.5f);
        }
        var h = new List<Color32[]>(); Go(Game.level.start.pos, Game.level.start.pos + Vector3.forward * 5); Steps(.4f); foreach (var tap in new[] { "attack", "attack", "attack" }) { Game.input.Tap(tap); Game.I.Step(.016f); for (int i = 0; i < 3; i++) { Steps(.1f); yield return Shoot(h, P.pos.Up(1) + Vector3.Cross(Vector3.up, U.Dir(P.yaw)) * 4.4f, P.pos.Up(1)); } } Strip(h, "hero");
        var b = F.boss; Go(Game.level.Gate, b.pos); for (int i = 0; i < 1500 && !b.active || Game.state == "cutscene"; i++) { Game.input.Tap("jump"); Steps(.016f); } Steps(2); Game.ui.Show(null); foreach (var a in F.Attacks) { P.hp = P.maxHp; var s = new List<Color32[]>(); F.Force(a); for (int i = 0; i < 10; i++) { yield return Shoot(s, b.Mid + Vector3.Cross(Vector3.up, U.Dir(b.vyaw)) * (b.height * 1.6f + 3), b.Mid); Steps(.2f); } Strip(s, "boss-" + a); }
    }
    static void Ok(string what, bool ok) { if (ok) Say("ok, " + what); else Debug.LogError("WRONG, " + what); }
    /** Photographs the world's boss from the side, from the front and close to the face. */
    static IEnumerator Portrait()
    {
        var P = Game.player; var b = Game.foes.boss; Game.input.fake = true; Steps(.5f); yield return Wait(1); Game.I.Begin(true); Game.ui.Show(null); Go(Game.level.Gate, b.pos); for (int i = 0; i < 1500 && !b.active || Game.state == "cutscene"; i++) { Game.input.Tap("jump"); Steps(.016f); } Steps(1.5f); b.state = "stagger"; b.stateDur = 1e6f; P.Restore(); Go(b.pos + U.Dir(b.vyaw + 2.6f) * 12, b.pos); Steps(1); Game.ui.Show(null);
        var f = U.Dir(b.vyaw); var r = U.Right(b.vyaw); var head = b.model.root.GetComponentsInChildren<Transform>().First(x => x.name == "head").position; int n = 0;
        foreach (var (from, at, fov) in new[] { (b.Mid + r * 9 + Vector3.up, b.Mid, 45f), (b.Mid + f * 9 + r * 4 + Vector3.up, b.Mid, 45f), (head + f * 3.5f + r * 2.2f + Vector3.up * .3f, head + f * .3f, 30f), (head + r * 4, head + f * .3f, 30f) })
        {
            float old = Game.cam.fieldOfView; Game.cam.transform.position = from; Game.cam.transform.LookAt(at); Game.cam.fieldOfView = fov; yield return null; Game.cam.Render(); var t = Grab(rt); File.WriteAllBytes($"Shots/{W}portrait{n++}.png", t.EncodeToPNG()); UnityEngine.Object.Destroy(t); Game.cam.fieldOfView = old;
        }
        Say("photographed " + b.def.name);
    }
    /** Photographs what each weapon leaves behind, one sheet a weapon: a row for steel, fire, ice and lightning, in it a light finisher, a quick heavy blow and a fully charged one. */
    static IEnumerator Weapons()
    {
        var P = Game.player; var F = Game.foes; var g = Game.rpg; Game.input.fake = true; Steps(.5f); yield return Wait(1); Game.I.Begin(true); g.AddGold(900000); Game.ui.Show(null); var spot = F.list.First(x => !x.isBoss && x.alive); F.list.RemoveAll(x => x != spot); var at = Game.level.arena; float r = Game.level.arenaRadius * .5f;
        g.Become(Hero ?? "dawnblade"); foreach (var kind in g.cls.kinds)
        {
            var sheet = new Texture2D(360 * 7, 360 * 4); int row = 3; foreach (var el in new[] { null, "fire", "ice", "lightning" })
            {
                var it = g.Roll(20, "chest", true, "weapon", 3, kind, null); it.element = el; it.set = null; g.Add(it, true); g.Equip(it); var s = new List<Color32[]>(); bool far = Rpg.Weapons[kind].shot != null;
                IEnumerator Blow(string key, float held, params float[] when)
                {
                    spot.pos = at; Go(at + Vector3.back * (far ? 5 : 2.2f), at); P.Restore(); P.hp = P.maxHp; Steps(4); spot.pos = at; spot.hp = spot.maxHp = 1e7f; spot.state = "stagger"; spot.stateDur = 1e6f; Go(at + Vector3.back * (far ? 5 : 2.2f), at); P.Restore(); Steps(.1f); if (held > 0) { Game.input.keep.Add(key); for (float t = 0; t < held; t += .016f) { P.camYaw = P.yaw; Steps(.016f); } Game.input.keep.Clear(); } else { Game.input.Tap(key); Game.I.Step(.016f); }
                    if (key == "attack") for (int i = 0; i < 300 && P.Move != "attack3"; i++) { if (i % 6 == 0) { Game.input.Tap("attack"); Game.I.Step(.016f); } Steps(.016f); } float hp = spot.hp; for (int i = 0; i < 110 && spot.hp >= hp; i++) Steps(.016f); float now = 0; foreach (float w in when) { Steps(w - now); now = w; yield return Shoot(s, P.pos + new Vector3(4.2f, 4.6f, -2.6f) * (far ? 1.4f : 1), P.pos + U.Dir(P.yaw) * (far ? 3 : 1.4f) + Vector3.up * .5f); }
                }
                yield return Blow("attack", 0, .08f); yield return Blow("heavy", .05f, .08f, .4f, 1.2f); yield return Blow("heavy", Player.Stages[2] + .12f, .08f, .4f, 1.2f); for (int i = 0; i < s.Count; i++) sheet.SetPixels32(i * 360, row * 360, 360, 360, s[i]); row--;
            }
            File.WriteAllBytes($"Shots/weapon-{kind}.png", sheet.EncodeToPNG()); Say("photographed the " + kind);
        }
    }
    /** Every class: takes each of its weapons and abilities to an enemy, plain and fully upgraded, and checks that they do what they promise. */
    static IEnumerator Classes()
    {
        var P = Game.player; var F = Game.foes; var g = Game.rpg; Game.input.fake = true; Steps(.5f); yield return Wait(1); Game.ui.Show("classes"); yield return Wait(.4f); yield return Snap("classes"); foreach (var k in Rpg.Classes) { Ok($"{k.name} has 15 skills in three branches and four abilities", k.skills.Length == 15 && k.branches.All(x => k.skills.Count(s => s.branch == x.id) == 5) && k.abilities.Length == 4); Ok($"icons of {k.name}", k.kinds.Concat(k.abilities.Select(a => a.icon)).Concat(k.skills.Select(s => s.icon)).Append(k.icon).All(x => Resources.Load<Texture2D>("Icons/" + x))); }
        Game.I.Begin(true); while (g.level < 24) g.AddXp(9000); g.AddGold(900000); var spot = F.list.First(x => !x.isBoss && x.alive); var home = spot.pos; float away = spot.yaw; for (int i = 0; i < 24 && (Game.phys.Ray(home.Up(1), U.Dir(away), 9).any || Mathf.Abs(Game.phys.Ground(home.x + Mathf.Sin(away) * 7, home.z + Mathf.Cos(away) * 7, home.y + 3) - home.y) > 1.2f); i++) away += U.Tau / 24; /* no wall in between */ foreach (var e in F.list) if (e != spot && !e.isBoss) e.hp = 0; F.list.RemoveAll(x => x != spot && !x.isBoss);
        void Face(float d) { spot.hp = spot.maxHp = 1e7f; spot.chillT = 0; spot.pos = home; Go(home + U.Dir(away) * d, home); P.Restore(); P.hp = P.maxHp; P.energy = P.maxEnergy; Steps(.3f); }
        foreach (var k in Rpg.Classes.Where(x => Hero == null || x.id == Hero))
        {
            g.Become(k.id); Ok($"now a {k.name} with a {g.Worn("weapon").kind}, {P.maxHp:0} life, {P.maxEnergy:0} energy", g.cls == k && k.kinds.Contains(g.Worn("weapon").kind) && g.Sum("life") == 0); int cut = 0; for (int i = 0; i < 300; i++) if (!g.Fits(g.Roll(20, "chest", true, "weapon"))) cut++; Ok("only finds weapons that fit", cut == 0);
            var show = new List<Color32[]>(); IEnumerator Pose(float turn) { yield return Shoot(show, P.pos.Up(1.3f) + U.Dir(P.yaw + turn) * 3.1f, P.pos.Up(1.02f)); }
            Go(Game.level.start.pos, Game.level.start.pos + Vector3.forward * 9); Steps(1.5f); yield return Pose(.4f); yield return Pose(2.8f); foreach (string keep in new[] { "", "sprint" }) { Game.input.move = Vector2.up; for (int i = 0; i < 50; i++) { P.camYaw = 0; if (keep != "") Game.input.Hold(keep); Game.I.Step(.016f); } yield return Pose(1.5f); Game.input.move = Vector2.zero; Steps(.8f); } Game.input.Tap("dodge"); Game.I.Step(.016f); Steps(.25f); yield return Pose(.7f); Steps(1); Strip(show, "look");
            foreach (var kind in k.kinds)
            {
                Item it = null; for (int i = 0; i < 5; i++) { it = g.Roll(20, "chest", true, "weapon", 3, kind, null); it.element = null; } g.Add(it, true); g.Equip(it); Ok($"holds the {kind}", g.Worn("weapon") == it); var h = new List<Color32[]>(); bool far = Rpg.Weapons[kind].shot != null; Face(far ? 7 : 2.1f); float hp = spot.hp, life = P.hp = P.maxHp * .5f; float t = 0; for (int i = 0; i < 24; i++) { if (i % 2 == 0) { Game.input.Tap("attack"); Game.I.Step(.016f); } P.camYaw = P.yaw; Steps(.1f); t += .1f; if (i % 4 == 1) yield return Shoot(h, P.pos.Up(1.2f) + Vector3.Cross(Vector3.up, U.Dir(P.yaw)) * 3.6f + U.Dir(P.yaw) * 1.6f, P.pos.Up(1) + U.Dir(P.yaw) * .5f); }
                Strip(h, kind); Ok($"{kind}: {(hp - spot.hp) / t / g.st[0]:0.00} of attack a second", spot.hp < hp); Steps(1); if (Rpg.Weapons[kind].mend > 0) Ok("and it heals", P.hp > life);
            }
            float least = 0; for (int st = 0; st < 4; st++) // a held heavy attack, let go at each stage
            {
                var h = new List<Color32[]>(); bool far = Rpg.Weapons[g.Worn("weapon").kind].shot != null; Face(far ? 6 : 2.3f); spot.state = "stagger"; spot.stateDur = 1e6f; /* a target that hits back breaks the charge */ float hp = spot.hp, held = st == 0 ? .05f : Player.Stages[st - 1] + .12f, seen = 0; Game.input.keep.Add("heavy"); IEnumerator Look() => Shoot(h, P.pos.Up(1.5f) + Vector3.Cross(Vector3.up, U.Dir(P.yaw)) * 6.5f + U.Dir(P.yaw) * 1.5f, P.pos.Up(1.3f) + U.Dir(P.yaw) * .8f);
                for (float t = 0; t < held; t += 1 / 60f) { P.camYaw = P.yaw; Steps(.016f); if ((seen += 1 / 60f) > .58f) { seen = 0; yield return Look(); } } Game.input.keep.Clear(); for (int i = 0; i < 8; i++) { Steps(i < 6 ? .13f : .3f); yield return Look(); } Strip(h, "heavy" + st); Steps(2); float did = (hp - spot.hp) / g.st[0]; Ok($"heavy stage {st}: {did:0.00} of attack, before {least:0.00}", did > least * (st == 0 ? 1 : .7f)); least = Mathf.Max(did, least); spot.stateDur = 0;
            }
            for (int full = 0; full < 2; full++)
            {
                if (full == 1) { foreach (var a in k.abilities) for (int i = 0; i < 3; i++) Ok($"{a.id} rank {i + 1}", g.Upgrade(a.id)); for (int turn = 0; turn < 5; turn++) foreach (var s in k.skills) while (g.Learn(s.id)) { } Ok($"skills learned, {g.skills.Count(s => s.rank > 0)} of 15", g.skills.Sum(s => s.rank) == 23); }
                for (int i = 0; i < 4; i++)
                {
                    var a = k.abilities[i]; float d = a.id is "nova" or "challenge" or "stillness" or "mend" or "blink" ? 2.2f : 7; Face(d); if (a.id is "sanctuary" or "dawn") { spot.state = "stagger"; spot.stateDur = 1e6f; } /* its blows would hide the healing and the shield */ P.hp = Mathf.Round(P.maxHp * .4f); float hp = spot.hp, life = P.hp, energy = P.energy; var at = P.pos; Game.input.Tap("ability" + (i + 1)); Game.I.Step(.016f); Steps(.5f); yield return Snap($"{a.id}{full}"); Ok($"{a.id} cost {a.cost}", P.energy < energy - a.cost * .5f || P.Guarded); Steps(1.2f); bool circle = P.Circles > 0, guard = P.Guarded; if (a.id is "comet" or "dome" or "sanctuary" or "mountain" or "starfall") yield return Snap($"{a.id}{full}-late"); Steps(1.8f);
                    bool fine = a.id switch { "aegis" => P.shield > 0, "challenge" => spot.dare == P && guard, "dome" => circle && guard, "sanctuary" => circle && P.hp > life, "mend" => P.hp > life + P.maxHp * .1f, "dawn" => P.shield > P.maxHp * .15f, "blink" => U.Flat(P.pos, at) > 3 && spot.hp < hp, _ => spot.hp < hp }; Ok($"{a.id}{(full == 1 ? " with every upgrade" : "")}: {(hp - spot.hp) / g.st[0]:0.0} of attack, life {life:0} to {P.hp:0}, shield {P.shield:0}", fine); if (a.id is "sanctuary" or "dawn") spot.stateDur = 0; Steps(6);
                }
            }
            Face(9); Steps(.5f); yield return Snap("view"); if (k.id == "starweaver") // the stars fall where the ring lies, not on the nearest enemy
            {
                Face(9); float hp = spot.hp, energy = P.energy; string key = "ability" + (Array.FindIndex(k.abilities, a => a.id == "starfall") + 1); Game.input.Tap(key); Game.input.keep.Add(key); Steps(.6f); yield return Snap("aim"); Ok("holding only aims", P.energy >= energy && spot.hp == hp); Game.input.keep.Clear(); Steps(3); yield return Snap("aim-late"); Ok($"letting go casts, {(hp - spot.hp) / g.st[0]:0.0} of attack", P.energy < P.maxEnergy && spot.hp < hp);
                Steps(36); Face(9); spot.state = "stagger"; spot.stateDur = 1e6f; /* it must not walk into the circle */ P.camYaw += 2.6f; hp = spot.hp; energy = P.energy; Game.input.Tap(key); Game.input.keep.Add(key); Steps(.6f); Game.input.keep.Clear(); Steps(3); Ok("aimed beside the enemy it misses", spot.hp == hp && P.energy < P.maxEnergy - 5); spot.stateDur = 0;
            }
            Game.I.Panel("skills"); yield return Wait(.4f); yield return Snap("skills-" + k.id); Game.I.Resume();
        }
        if (Hero is not (null or "dawnblade")) yield break; g.Become("starweaver"); Ok("a new class starts without skills", g.skills.All(x => x.rank == 0)); g.Become("dawnblade"); Ok("the first class remembers its skills and upgrades", g.skills.Sum(s => s.rank) == 23 && Rpg.abilities["wave"].rank == 3 && Rpg.abilities["comet"].rank == 0); Ok("and its weapon", g.Fits(g.Worn("weapon"))); g.Become("starweaver"); var alien = g.Roll(20, "chest", true, "weapon"); g.Become("dawnblade"); g.Add(alien, true); var worn = g.Worn("weapon"); g.Equip(alien); Ok("a foreign weapon stays in the pack", g.Worn("weapon") == worn && g.pack.Contains(alien)); Game.I.Panel("inventory"); yield return Wait(.4f); yield return Snap("pack"); Game.I.Resume();
        var b = F.boss; Go(Game.level.Gate, b.pos); for (int i = 0; i < 1500 && !b.active || Game.state == "cutscene"; i++) { Game.input.Tap("jump"); Steps(.016f); } Steps(3); yield return Snap("bosslook");
    }
    /** What a boss looks like in each stage, and the camera of a hero who stands with the back to the ring. */
    static IEnumerator Rages(Foe b)
    {
        IEnumerator Close(string name) { yield return null; Fx.Update(0); Game.cam.Render(); var t = Grab(rt); File.WriteAllBytes($"Shots/{W}{name}.png", t.EncodeToPNG()); UnityEngine.Object.Destroy(t); } var P = Game.player; b.active = true; var c = Game.level.arena; Game.ui.Bars(false); var d = U.Dir(1); float r = Game.level.arenaRadius; for (int stage = 1; stage < 4; stage++)
        {
            if (stage > 1) { b.phase = stage; b.state = "downed"; Game.foes.Rise(b); } b.pos = c.Y(b.pos.y); Go(c + d * (b.height * 1.1f + 2.5f), c); P.Restore(); if (stage > 1) { Steps(1.35f); yield return Close($"rage-{b.type}-{stage}-turn"); } b.state = "stagger"; b.stateDur = 1e6f; Steps(2.5f); yield return Close($"rage-{b.type}-{stage}");
        }
        for (int i = 0; i < 2; i++) { Go(c + d * (r - .9f - i * 1.6f), c); P.Restore(); Steps(1.2f); yield return Close($"ring-{b.type}-{i}"); var q = Game.cam.WorldToViewportPoint(P.pos.Up(1.4f)); Ok($"at the ring the hero or the boss stays in the picture, at {q.x:0.00} {q.y:0.00}, {q.z:0.0} m away", Game.cam.WorldToViewportPoint(b.pos.Up(b.height * .6f)) is { z: > 1, x: > 0 and < 1, y: > 0 and < 1 } || q.z > 1 && q.x is > 0 and < 1 && q.y is > 0 and < 1); } b.state = "fight";
    }
    /** From the title through every lesson of the practice area with the real controls, once with each class; the save must stay as it was. */
    static IEnumerator Practise()
    {
        Rpg.saveDir = Path.GetFullPath("Temp"); File.Delete("Temp/save.json"); Rpg.test = false; yield return Wait(.5f); yield return Snap("title"); foreach (bool saved in new[] { false, true })
        {
            if (saved) { Game.I.Begin(true); Game.rpg.AddGold(77); Game.rpg.Save(); } string before = saved ? File.ReadAllText("Temp/save.json") : null; Game.I.Practise(); for (int i = 0; i < 3000 && !(Game.state == "playing" && Practice.On); i++) yield return null; Game.input.fake = true; var P = Game.player; var F = Game.foes; Steps(1); yield return Snap("practice-start");
            foreach (var k in saved ? Rpg.Classes[..1] : Rpg.Classes)
            {
                Game.rpg.Become(k.id); Practice.Again(); string was = ""; float t = 0; bool snapped = false; int tick = 0; Game.input.keep.Clear();
                while (!Practice.Done && t < 40)
                {
                    string now = Practice.Title; if (now != was) { was = now; t = 0; snapped = false; Game.input.keep.Clear(); Steps(1); if (F.list.Count > 0) Go(F.list[0].pos + U.Dir(1) * 2.4f, F.list[0].pos); } var e = F.list.Find(x => x.alive); if (e != null) P.camYaw = U.Yaw(e.pos - P.pos); P.stamina = P.maxStamina; tick++;
                    if (now.Contains("Light")) Game.input.Tap("attack"); else if (now.Contains("Heavy")) { if (tick % 10 == 0) Game.input.Tap("heavy"); } else if (now.Contains("Charged")) { if (tick % 30 < 24) Game.input.keep.Add("heavy"); else Game.input.keep.Clear(); } else if (now.Contains("Dodge")) Game.input.Tap("dodge"); else if (now.Contains("Parry")) { if (tick % 5 == 0) Game.input.keep.Clear(); else Game.input.keep.Add("block"); } else if (now.Contains("Aim")) { if (tick % 20 < 10) Game.input.keep.Add("ability4"); else Game.input.keep.Clear(); } else if (tick % 8 == 0) Game.input.Tap("ability" + (1 + tick / 8 % 4));
                    Game.I.Step(.016f); Steps(.1f); t += .1f; if (!snapped && t > .8f) { snapped = true; yield return Snap($"lesson-{k.id}"); }
                }
                Game.input.keep.Clear(); Ok($"{k.name} finishes the lessons, stopped at {Practice.Title}", Practice.Done);
            }
            Steps(4); Ok("a target and a partner stay for free practice", F.list.Count(x => x.alive) == 2); for (int i = 0; i < 20 && P.alive; i++) { P.hp = 1; P.TakeDamage(1e6f, null); Steps(.1f); } Ok("the hero falls", !P.alive); Steps(3); Ok("and is back soon", P.alive && Game.state == "playing"); yield return Snap("practice-free"); Game.I.Pause(); yield return Wait(.4f); yield return Snap("practice-menu"); Game.I.Menu(); for (int i = 0; i < 3000 && Game.state != "menu"; i++) yield return null; yield return Wait(.3f); Ok("the save is as it was", saved ? File.ReadAllText("Temp/save.json") == before && Game.rpg.gold == 77 : !File.Exists("Temp/save.json")); Ok("the world is a world again", !Practice.On && F != Game.foes && Game.foes.list.Count > 5);
        }
    }
    /** How the boss of this world enters, and with a class every execution of that class, each as one sheet of small pictures. */
    static IEnumerator Scenes()
    {
        var g = Game.I; var P = Game.player; var b = Game.foes.boss; Game.input.fake = true; Steps(.3f); yield return Wait(.5f); g.Begin(true); Bot.Dress(28); if (Hero != null) Game.rpg.Become(Hero); Go(Game.level.Gate, b.pos); P.Restore(); safe = true; Steps(.2f);
        IEnumerator Film(string name, Action<Action> run) { var s = new List<Color32[]>(); bool over = false; Game.state = "cutscene"; Game.ui.Show(null); run(() => { over = true; Game.state = "playing"; Game.ui.Show("hud"); }); float at = 0; while (!over && at < 70) { Steps(.45f); at += .45f; yield return null; Fx.Update(0); Game.cam.Render(); var t = Grab(rt); var q = t.GetPixels32(); var small = new Color32[400 * 225]; for (int y = 0; y < 225; y++) for (int x = 0; x < 400; x++) small[y * 400 + x] = q[y * 4 * 1600 + x * 4]; s.Add(small); UnityEngine.Object.Destroy(t); } int rows = (s.Count + 4) / 5; var o = new Texture2D(2000, rows * 225); for (int i = 0; i < s.Count; i++) o.SetPixels32(i % 5 * 400, (rows - 1 - i / 5) * 225, 400, 225, s[i]); File.WriteAllBytes($"Shots/{W}film-{name}.png", o.EncodeToPNG()); Ok($"{name} lasts {at:0.0} s", over && at > 4); Steps(.5f); }
        if (Hero == null) { yield return Film("enter-" + b.type, fn => Game.cinema.Entrance(b, fn)); { while (b.def.heir != null) { var old = b; yield return Rages(old); b = Game.foes.Heir(old); yield return Film("after-" + old.type, fn => Game.cinema.Handover(old, b, fn)); Game.foes.Succeed(old, b); b.active = true; b.state = "fight"; } yield return Rages(b); if (true) yield return Film("fall-" + b.type, fn => { b.alive = false; b.model.Play("die", 3); Game.cinema.Death(b, fn); }); if (Game.level.world != 1) yield break; } Game.rpg.AddGold(90000); safe = true; // and the merchant's games
            for (int i = 0; i < 8; i++)
            {
                if (Game.state != "panel") g.Panel("merchant"); yield return Wait(.2f); Click("Gamble"); yield return Wait(.2f); int gold = Game.rpg.gold; Click(i % 2 == 0 ? "Open one" : "Offer 500"); Ok("the stake is paid at once", Game.rpg.gold != gold || i % 2 == 0); Ok("one round at a time", Game.ui.Root.Q(null, "chance") != null); foreach (float w in new[] { .5f, .5f, .7f, .5f }) { yield return Wait(w); if (i < 5) yield return Snap($"gamble{i}-{w}{Time.frameCount % 100000}"); } yield return Wait(1.6f); Ok("the round ends", Game.ui.Root.Q(null, "chance") == null);
            }
            void Click(string s) { var b = Game.ui.Root.Query<Button>().ToList().Find(x => x.text == s || x.Query<Label>().ToList().Exists(l => l.text == s)); using var e = NavigationSubmitEvent.GetPooled(); e.target = b; b.SendEvent(e); } yield break; } b.hidden = false; b.model.Show(true); b.Sync(); foreach (int k in Cinema.Ends[Hero]) { P.Restore(); yield return Film($"end{k}", fn => Game.cinema.Finisher(b, fn, k)); g.Dim(0); }
        var seen = new HashSet<int>(); for (int i = 0; i < 40; i++) seen.Add(Game.cinema.Style(P.kindId)); Ok($"executions of the {Hero}: {string.Join(" ", seen)}", seen.All(x => Cinema.Ends[Hero].Contains(x)) && seen.Count > 1);
    }
    /** A look into every room of the depths, from the door and from above, and of the seal. */
    static IEnumerator Rooms()
    {
        var g = Game.I; Game.input.fake = true; g.Begin(true); Steps(.5f); var D = Game.depths; Ok("no room stands in another", !D.Clash); Say(D.Found); Steps(5); Ok($"the gate stands on the ground {D.Entrance}", Mathf.Abs(Game.phys.Ground(D.Entrance.x, D.Entrance.z, D.Entrance.y + .5f) - D.Entrance.y) < .1f && D.Entrance.y > Game.level.killY + 2); Go(D.Approach, D.Entrance); Steps(.6f); yield return Snap("seal"); { var c = Game.cam.transform; var b = D.Above; c.position = D.Entrance + U.Dir(b.yaw * Mathf.Deg2Rad + .35f) * 17 + Vector3.up * 5; c.LookAt(D.Entrance.Up(3)); yield return null; yield return Merge("gate-view"); } safe = true; if (Arg("-gate") != null) yield break;
        foreach (var r in D.rooms) { var f = U.Dir(r.d * Mathf.PI / 2); Go(r.o + f * (r.id == 0 ? 7 : 3.4f), r.o + f * 12); Steps(1); yield return Snap($"room{r.id}-{r.kind}"); if (Arg("-top") == null) continue; var c = Game.cam.transform; c.position = r.Mid + Vector3.up * (r.l * .75f + 6) - f * r.l * .45f; c.LookAt(r.Mid); yield return null; yield return Merge($"room{r.id}-above"); }
        foreach (var c in Game.level.chests.Select(c => c.pos).Concat(Game.level.potions).Concat(Game.level.loot).Concat(Game.level.checkpoints.Select(c => c.pos)).Where(Depths.Under)) { float y = Game.phys.Ground(c.x, c.z, c.y + .5f); if (Mathf.Abs(y - c.y) > .1f) Debug.LogError($"something floats at {c}, floor {y}"); } foreach (var s in Game.level.spawns.Where(s => Depths.Under(s.pos))) if (Mathf.Abs(Game.phys.Ground(s.pos.x, s.pos.z, s.pos.y + .5f) - s.pos.y) > .1f || Game.phys.Blocked(s.pos.x, s.pos.z, s.pos.y, .5f)) Debug.LogError($"a {s.type} has no floor at {s.pos} in room " + string.Join(",", D.rooms.Where(r => Depths.Inside(r, s.pos)).Select(r => $"{r.kind} {Vector3.Dot(s.pos - r.o, U.Dir(r.d * Mathf.PI / 2)):0.0} {Vector3.Dot(s.pos - r.o, U.Right(r.d * Mathf.PI / 2)):0.0}")) + $" floor {Game.phys.Ground(s.pos.x, s.pos.z, s.pos.y + .5f)}, blocked {Game.phys.Blocked(s.pos.x, s.pos.z, s.pos.y, .5f)}");
    }
    /** The mini-boss: its entrance, every attack in both stages, its end, and the way back. */
    static IEnumerator Mini()
    {
        var g = Game.I; var P = Game.player; var F = Game.foes; Game.input.fake = true; g.Begin(true); int lvl = new[] { 1, 3, 7, 11, 14, 17, 20, 23, 26, 29, 30 }[Game.level.world]; while (Game.rpg.level < lvl) Game.rpg.AddXp(500); Bot.Dress(lvl); P.Restore(); safe = true; var b = F.boss; Go(Game.level.Gate, b.pos); for (int i = 0; i < 120 && Game.state != "cutscene"; i++) Steps(.016f); Ok("the entrance plays", Game.state == "cutscene"); for (int i = 0; i < 12 && Game.state == "cutscene"; i++) { Steps(.75f); yield return Snap("mini-in"); }
        for (int i = 0; i < 600 && Game.state == "cutscene"; i++) Steps(.016f); Say($"{b.type}: {b.maxHp:0} life, level {b.level}, {b.height:0.0} m, state {Game.state}"); Steps(2); if (Arg("-dash") is { } dash) { var s = new List<Color32[]>(); F.Force(dash); for (int i = 0; i < 12; i++) { var side = Vector3.Cross(Vector3.up, U.Dir(b.vyaw)); yield return Shoot(s, b.pos.Up(b.height * .45f) + side * 7.5f + Vector3.up, b.pos.Up(b.height * .4f)); Steps(.12f); } Strip(s, "dash-" + b.type); yield break; } foreach (int stage in new[] { 1, 2 }) { b.phase = stage; foreach (var a in F.Attacks.ToArray()) { P.Restore(); if (b.state is "downed" or "phase" || !b.alive) break; F.Force(a); Steps(.8f); yield return Snap($"{stage}-{a}"); Steps(.8f); yield return Snap($"{stage}-{a}"); if (Arg("-cam") != null) { var r = Game.depths.rooms[^1]; var q = Quaternion.Euler(0, -90 * r.d, 0); Say($"{stage}-{a} hero {q * (P.pos - r.o)} camera {q * (Game.cam.transform.position - r.o)} dead {!P.alive}"); if (a == F.Attacks.Last()) foreach (var x in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (x.bounds.Intersects(new Bounds(Vector3.Lerp(P.pos.Up(1.5f), Game.cam.transform.position, .6f), Vector3.one))) Say($"between: {x.transform.parent?.name}/{x.name} {x.bounds.size} on {x.enabled && x.gameObject.activeInHierarchy}"); } Steps(1.6f); } }
        b.phase = 1; b.state = "fight"; b.hp = b.maxHp * .5f; F.Damage(b, 5, default); for (int i = 0; i < 200 && b.state != "downed"; i++) Steps(.016f); Ok("it kneels at half", b.state == "downed"); Steps(1); yield return Snap("mini-knees"); b.hp = 1; b.phase = 2; b.state = "fight"; F.Damage(b, 50, default); for (int i = 0; i < 7 && Game.state == "cutscene"; i++) { Steps(.8f); yield return Snap("mini-out"); } for (int i = 0; i < 600 && Game.state == "cutscene"; i++) Steps(.016f); Steps(3); yield return Snap("mini-after");
        var D = Game.depths; Ok("the seal is broken and the world's boss waits", D.open && Game.state == "playing" && F.boss != null && F.boss.type == Game.I.levelData.bossType && F.boss.hidden); Go(D.Out + (F.boss.pos - F.boss.pos), D.Out + Vector3.forward); Steps(.3f); yield return Bot.Talk(); Steps(1.2f); Ok($"the gate leads back {P.pos}", !Depths.Under(P.pos)); yield return Snap("mini-back");
    }
    static IEnumerator Tour()
    {
        var g = Game.I; var P = Game.player; var F = Game.foes; Game.input.fake = true; Steps(.5f); yield return Wait(1); yield return Snap("title"); g.Begin(true); if (Game.level.world > 3) { while (Game.rpg.level < 28) Game.rpg.AddXp(9000); while (Game.rpg.points > 0) Game.rpg.SpendPoint(1); Bot.Dress(28); P.Restore(); } Steps(1); yield return Snap("start"); Steps(3);
        if (Game.level.world == 1) { foreach (var id in new[] { "wild", "rime", "dragon", "blood", "widow", "foxfire", "seraph", "prism" }) { Game.rpg.Unlock(id); Game.rpg.SetSkin(id); Steps(1); yield return Snap("skin-" + id); P.camYaw = P.yaw; Game.input.Tap("jump"); g.Step(.016f); Steps(.35f); yield return Snap("skin-" + id + "-air"); Steps(1); } Game.rpg.SetSkin("aurora"); }
        foreach (var type in F.list.Where(x => !x.isBoss).Select(x => x.type).Distinct().ToArray()) { var e = F.list.First(x => x.type == type && x.alive); Go(e.pos + U.Dir(e.yaw) * 3.2f, e.pos); P.hp = 500; P.energy = 100; Steps(1.4f); Game.input.Tap("attack"); g.Step(.016f); Steps(.22f); yield return Snap("fight-" + type); P.hp = 500; Game.input.Tap("ability" + (1 + n / 2 % 3)); g.Step(.016f); Steps(.35f); yield return Snap("power-" + type); }
        if (Game.depths is { } D) { Go(D.Approach, D.Entrance); Steps(.6f); yield return Snap("gate"); D.Heard(Depths.Freed, 0); Steps(2); Say($"the seal is open, boss {F.boss?.type}"); }
        Go(Game.level.chests[0].pos + Vector3.back * 2, Game.level.chests[0].pos); Steps(.6f); yield return Snap("chest"); Go(Game.level.merchant.pos + U.Dir(Game.level.merchant.yaw * Mathf.Deg2Rad) * 2.6f, Game.level.merchant.pos); Steps(.6f); yield return Snap("merchant");
        for (int i = 0; i < 8; i++) Game.rpg.Add(Game.rpg.Roll(4, "chest", true), true); Game.rpg.Equip(Game.rpg.pack[0]); Game.rpg.AddXp(500); Game.rpg.AddGold(900); Steps(.2f); foreach (var s in new[] { "inventory", "skills", "merchant" }) { g.Panel(s); yield return Wait(.5f); yield return Snap(s); g.Resume(); } g.Pause(); Game.rpg.Complete(1); Game.ui.Show("worlds"); yield return Wait(.5f); yield return Snap("worlds"); g.Resume(); g.Pause(); yield return Wait(.5f); yield return Snap("pause"); g.Resume();
        var b = F.boss; Go(Game.level.Gate, b.pos); P.hp = 900; for (int i = 0; i < 90 && Game.state != "cutscene"; i++) Steps(.016f); Steps(1.6f); yield return Snap("wake"); Steps(1.9f); yield return Snap("hero"); Steps(2); yield return Snap("roar"); for (int i = 0; i < 600 && Game.state == "cutscene"; i++) Steps(.016f); Steps(1.5f); yield return Snap("arena");
        safe = true; foreach (var a in F.Attacks) { P.hp = 900; P.Restore(); if (F.boss.state is "downed" or "phase") break; F.Force(a); Steps(.8f); yield return Snap("boss-" + a); Steps(.9f); yield return Snap("boss-" + a); Steps(1.3f); } for (int k = 0; k < 4; k++) { P.Restore(); g.Dim(0); int kind = k; Game.state = "cutscene"; Game.ui.Show(null); Game.ui.Bars(true); Game.cinema.Finisher(b, () => { Game.state = "playing"; Game.ui.Show("hud"); }, kind); foreach (float t in new[] { .7f, 2.1f, 1.55f }) { Steps(t); yield return Snap("finish" + k); } for (int i = 0; i < 600 && Game.state == "cutscene"; i++) Steps(.016f); }
        Game.ui.Bars(false);
        while (b.def.heir != null) // the last fight goes on with another boss
        {
            safe = false; P.hp = 900; P.Restore(); b.phase = b.def.thresholds.Length; b.state = "fight"; var old = b; for (b.hp = b.maxHp * b.def.thresholds[^1]; Game.state != "cutscene" && F.boss == old;) { F.Damage(b, 50, default); Steps(.1f); } for (int i = 0; i < 40 && Game.state == "cutscene"; i++) { Steps(1.5f); yield return Snap("heir-" + old.type); } b = F.boss; Say($"after {old.type} comes {b.type}, {Game.state}"); Steps(2.5f); yield return Snap("arena-" + b.type); safe = true; foreach (var a in F.Attacks.ToArray()) { P.hp = 900; P.Restore(); F.Force(a); Steps(1.5f); yield return Snap(b.type + "-" + a); Steps(1.2f); yield return Snap(b.type + "-" + a); Steps(.5f); }
        }
        b.phase = 3; b.hp = 1; b.state = "fight"; F.Damage(b, 5, default); Steps(2); yield return Snap("death"); for (int i = 0; i < 900 && Game.state == "cutscene"; i++) Steps(.016f); yield return Wait(1); yield return Snap("complete"); safe = false; P.hp = 1; g.PlayerDied(); Steps(2); yield return Wait(1); yield return Snap("fallen");
    }
}
/** Plays a world with the game's own controls, from the first step to the last blow. It fights badly, so its life is topped up and the top-ups are counted. */
public static class Bot
{
    static Player P => Game.player; static Foes F => Game.foes; static float t; static int saves, deaths, fallen; const float Dt = 1 / 60f;
    static void Frame(Vector3? to, bool attack = false, bool jump = false, bool sprint = false)
    {
        var inp = Game.input; inp.Read(); inp.move = Vector2.zero; if (to is { } q) { var d = (q - P.pos).Y(0); P.camYaw = U.Yaw(d); inp.move = Vector2.up * Mathf.Min(1, d.magnitude * 1.5f); }
        if (attack && (int)(t * 60) % 9 == 0) inp.Tap("attack"); if (attack && Check.Hero != null && (int)(t * 60) % 90 == 0) inp.Tap("ability" + (1 + (int)(t * 60) / 90 % 4)); if (jump) inp.Tap("jump"); if (sprint) inp.Hold("sprint"); if (P.alive && P.hp < P.maxHp * .6f) { P.hp = P.maxHp; saves++; } t += Dt; Game.I.Step(Dt);
    }
    /** Puts on a full set of good gear for a level. */
    public static void Dress(int lvl) { foreach (var s in Rpg.Slots) { Item best = null; for (int tries = 0; tries < 60 && best == null; tries++) { var it = Game.rpg.Roll(lvl, "chest", true); if (it.slot == s && it.rarity > 1) best = it; } if (best != null) { Game.rpg.Add(best, true); Game.rpg.Equip(best); } } }
    static Foe Threat() => F.list.Where(e => !e.isBoss && e.alive && !e.hidden && (e.state != "idle" || Vector3.Distance(e.pos, P.pos) < 3) && Mathf.Abs(e.pos.y - P.pos.y) < 2 && Vector3.Distance(e.pos, P.pos) < 7).OrderBy(e => (e.pos - P.pos).sqrMagnitude).FirstOrDefault();
    static bool At(Vector3 to, float near) => U.Flat(P.pos, to) < near && Mathf.Abs(P.pos.y - to.y) < 1.8f && !P.Climbing && P.body.onGround;
    /** Walks to a point: fights what comes close, jumps gaps and climbs walls on the way. */
    static IEnumerator Go(Vector3 to, float near, string what, Func<bool> done = null)
    {
        float start = t, stuck = 0, side = 0, fought = 0; float floor = Mathf.Min(P.pos.y, to.y); var last = P.pos; int k = 0;
        while (!(done?.Invoke() ?? At(to, near)))
        {
            if (Game.state == "dead") { yield return Revive(); yield return Along(Near(to)); start = t; continue; } if (Game.state != "playing") yield break; if (t - start - fought > 60) { Debug.LogError($"stuck on the way to {what}: at {P.pos}, wanted {to}, climbing {P.Climbing}, attacking {P.Attacking}, stamina {P.stamina:0}, ground {P.onGround}, speed {P.body.vel}, holds {Game.input.move}, next to " + string.Join("; ", F.list.Where(x => Vector3.Distance(x.pos, P.pos) < 4).Select(x => $"{x.type} {x.state} {x.hp:0}/{x.maxHp:0} {x.pos} home {x.home} alive {x.alive}"))); P.Spawn(to.Up(.3f), P.yaw); yield break; }
            if (what.StartsWith("path") && (int)((t - start) * 60) % 600 == 599) Check.Say($"slow to {what}: {P.pos} fought {fought:0} stuck {stuck:0.0}"); if (P.body.onGround && P.pos.y < floor - 4 && !P.Climbing && fallen++ < 25) { Check.Say($"fell on the way to {what}"); int goal = Near(to), i = goal; while (i > 0 && Game.level.path[i].y > P.pos.y + 1.5f) i--; for (; i <= goal; i++) yield return Go(Game.level.path[i], 1, "path point " + i); start = t; fought = 0; last = P.pos; floor = Mathf.Min(P.pos.y, to.y); continue; }
            if ((P.pos - last).sqrMagnitude > 64) { last = P.pos; yield return Along(Near(to)); start = t; fought = 0; continue; } // fell and was put back
            var e = P.Climbing ? null : Threat(); if (e != null && fought < 90) { fought += Dt; Frame(e.pos, true); }
            else
            {
                var d = (to - P.pos).Y(0).normalized; bool gap = P.body.onGround && Game.phys.Ground(P.pos.x + d.x * .7f, P.pos.z + d.z * .7f, P.pos.y + .5f) < P.pos.y - 1 && to.y > P.pos.y - 1; if (side > 0) side -= Dt;
                Frame(side > 0 && !P.Climbing ? P.pos + (d + new Vector3(d.z, 0, -d.x) * ((int)(t / 3) % 2 * 3 - 1.5f)) * 3 : to, false, gap || P.body.hitWall && P.body.onGround && stuck > .4f && !P.Climbing);
                stuck = (P.pos - last).magnitude < .01f ? stuck + Dt : Mathf.Max(0, stuck - Dt * .5f); if (stuck > .8f && side <= 0) { side = .9f; stuck = .3f; } if ((P.pos - last).sqrMagnitude <= 64) last = P.pos;
            }
            if (++k % 60 == 0) yield return null;
        }
    }
    static IEnumerator Revive() { deaths++; Check.Say($"fell at {P.pos}, {t:0} s"); for (int i = 0; i < 150; i++) Frame(null); Game.I.Respawn(); yield return null; }
    static int Near(Vector3 p) { var w = Game.level.path; int n = 0; for (int i = 1; i < w.Length; i++) if (Far(w[i] - p) < Far(w[n] - p)) n = i; return n; } static float Far(Vector3 v) => v.Y(v.y * 3).sqrMagnitude; // a path above or below is no path
    static IEnumerator Along(int b) { int a = Near(P.pos), s = b >= a ? 1 : -1; for (int i = a; i != b + s; i += s) yield return Go(Game.level.path[i], 1, "path point " + i); }
    public static IEnumerator Talk() { for (int i = 0; i < 20; i++) Frame(null); Game.input.Tap("interact"); Game.input.fake = true; Game.input.Read(); Game.input.Tap("interact"); Game.I.Step(Dt); yield return null; }
    public static IEnumerator Play()
    {
        var g = Game.I; Game.input.fake = true; if (Check.Hero != null) Game.rpg.Become(Check.Hero); g.Begin(true); int lvl = new[] { 1, 1, 5, 9, 13, 16, 19, 22, 25, 28, 30 }[Game.level.world]; while (Game.rpg.level < lvl) Game.rpg.AddXp(100); while (Game.rpg.points > 0) Game.rpg.SpendPoint(Game.rpg.points % 2); if (lvl > 1) Dress(lvl); P.Restore(); for (int i = 0; i < 240; i++) Frame(null); yield return null;
        if (Game.level.world is 5 or 7 or 9) Check.Say("path " + string.Join(" ", Game.level.path.Take(14).Select((p, i) => $"{i}{p}")));
        if (Game.depths is { } D)
        {
            yield return Along(Near(D.Entrance)); yield return Go(D.Entrance, 2, "the gate"); yield return Talk(); if (!Depths.Under(P.pos)) { Debug.LogError("the gate does not lead down"); yield break; } Check.Say($"below at {t:0} s"); Check.Say("climbs " + string.Join("; ", Game.phys.climbs.Where(c => c.center.x < 900).Select(c => $"{c.center} n {c.normal} w {c.width} h {c.height}"))); yield return Below(D); if (!D.open) { Debug.LogError("the seal did not break"); yield break; }
            yield return Go(D.Out, 1.8f, "the gate back"); yield return Talk(); if (Depths.Under(P.pos)) Debug.LogError("the gate does not lead back"); Check.Say($"back above at {t:0} s, {saves} top-ups, {deaths} deaths"); yield return Check.Snap("bot-open");
        }
        for (int i = Near(P.pos); i < Game.level.path.Length && Game.state == "playing"; i++) { yield return Go(Game.level.path[i], 1, "path point " + i); if (i % 6 == 0) { Check.Say($"path {i} at {t:0} s, level {Game.rpg.level}, {g.run.kills} kills"); yield return Check.Snap("bot-path" + i); } }
        float from = t; yield return Fight(false);
        Check.Say($"WORLD {Game.level.world} COMPLETE in {t:0} s of play, boss took {t - from:0} s, level {Game.rpg.level}, {g.run.kills} kills, {saves} top-ups, {deaths} deaths"); for (int i = 0; i < 90; i++) Frame(null); yield return Check.Snap("bot-complete");
    }
    /** Fights the boss until it is over: the mini-boss when the seal breaks, the boss when the world is won. */
    static IEnumerator Fight(bool mini)
    {
        yield return Go(Game.level.bossTrigger, 1, "the boss", () => Game.state == "cutscene" || F.boss.active); if (!F.boss.active) yield return Go(Game.level.Gate, 1, "the arena", () => Game.state == "cutscene" || F.boss.active); Check.Say($"boss at {t:0} s, level {Game.rpg.level}, {g.run.kills} kills, {saves} top-ups, {deaths} deaths"); float from = t; int shown = 0, k = 0; string was = "";
        while (Game.state != "complete" && !(mini && Game.depths.open && Game.state == "playing"))
        {
            if (t - from > 900) { Debug.LogError($"the boss took too long: {F.boss.hp}/{F.boss.maxHp}, {F.boss.state}, game {Game.state}"); yield break; } if (Game.state != was && F.boss != null) { was = Game.state; Check.Say($"  {was} at {t - from:0} s, boss {F.boss.hp:0}/{F.boss.maxHp:0} phase {F.boss.phase}"); }
            if (Game.state == "dead") { yield return Revive(); if (mini) yield return Walk(Game.depths); else yield return Along(Game.level.path.Length - 1); yield return Go(Game.level.bossTrigger, 1, "the boss", () => F.boss.active); if (!F.boss.active) yield return Go(Game.level.Gate, 1, "the arena", () => F.boss.active); continue; }
            if (Game.state == "timing") { var dial = Game.cinema.dial; bool hit = dial.angle > dial.from + 5 && dial.angle < dial.from + Cinema.Dial.Arc - 5; Game.input.Read(); if (hit) Game.input.Tap("jump"); t += Dt; g.Step(Dt); }
            else if (Game.state == "playing") { var b = F.boss; if (F.Finishable != null) { Game.input.Read(); Game.input.Tap("interact"); t += Dt; g.Step(Dt); } else Frame(b.pos, U.Flat(b.pos, P.pos) < b.radius + 3); if ((int)(t * 60) % 3000 == 0 && shown++ < 4) yield return Check.Snap("bot-boss"); }
            else Frame(null); if (++k % 60 == 0) yield return null;
        }
    }
    static Game g => Game.I; static readonly HashSet<int> seenRooms = new();
    static IEnumerator Below(Depths D) { yield return Walk(D); yield return Fight(true); }
    /** Along the way through the depths: at every step it does what the step asks for. */
    static IEnumerator Walk(Depths D)
    {
        int at = 0; for (int i = 1; i < D.way.Count; i++) if ((D.way[i].At - P.pos).sqrMagnitude < (D.way[at].At - P.pos).sqrMagnitude) at = i; float since = t; int falls = 0;
        for (int i = at; i < D.way.Count; i++)
        {
            var n = D.way[i]; var r = D.rooms.Find(x => x.nodes.Contains(n)); if (seenRooms.Add(r.id)) { Check.Say($"room {r.id} {r.kind} {r.arg} at {t:0} s, {saves} top-ups, {falls} falls"); } bool back = false, thrown = false; float start = t; var last = P.pos; int beat = 0;
            while (true)
            {
                if (Game.state == "dead") { yield return Revive(); back = true; break; } if (Game.state != "playing") yield break; if (thrown) { falls++; back = true; break; } var to = n.At; bool there = U.Flat(P.pos, to) < (n.on ? 1.1f : .75f) && Mathf.Abs(P.pos.y - to.y) < 1.2f && !P.Climbing && P.body.onGround;
                if (there && (n.until?.Invoke() ?? true)) break; if (t - start > 150) { Debug.LogError($"stuck in room {r.id} {r.kind} at step {r.nodes.IndexOf(n)}: at {P.pos}, wanted {to}, text {D.Text}, foes " + string.Join("; ", F.list.Where(x => x.alive && !x.isBoss && Vector3.Distance(x.pos, P.pos) < 40).Select(x => $"{x.type} {x.state} {x.pos}"))); P.Spawn(to.Up(.2f), P.yaw); break; }
                var e = P.Climbing || n.on != null || r.kind is "T" or "G" or "L" ? null : Threat(); if (e == null && r.kind is "H" or "A" && r.begun && !r.done) e = F.list.Where(x => x.alive && !x.isBoss && Depths.Inside(r, x.pos)).OrderBy(x => (x.pos - P.pos).sqrMagnitude).FirstOrDefault();
                if (e != null) Frame(e.pos, true, stuckFor > .5f); else if (there) { if (n.until != null && ++beat % 30 == 0 && r.kind is "V" or "M") yield return Talk(); else Frame(null, false, false); }
                else
                {
                    var d = (to - P.pos).Y(0); var f = d.normalized; bool gap = P.body.onGround && d.magnitude > .8f && Game.phys.Ground(P.pos.x + f.x * .6f, P.pos.z + f.z * .6f, P.pos.y + .5f) < P.pos.y - 1.5f; bool again = !P.body.onGround && P.body.vel.y < -1 && d.magnitude > 1.2f && Game.phys.Ground(P.pos.x, P.pos.z, P.pos.y + .3f) < P.pos.y - 1.2f; Frame(to, false, gap || again || P.body.hitWall && P.body.onGround && stuckFor > .35f && !P.Climbing);
                }
                stuckFor = (P.pos - last).magnitude < .012f && !there ? stuckFor + Dt : 0; thrown = (P.pos - last).magnitude > 2.5f; last = P.pos; if (++steps % 60 == 0) yield return null; if (steps % 5400 == 0) yield return Check.Snap("bot-below");
            }
            if (back) { int k = i; float best = 1e9f; for (int j = 0; j <= i; j++) { float q = (D.way[j].At - P.pos).sqrMagnitude; if (q < best) { best = q; k = j; } } i = k - 1; }
        }
    }
    static float stuckFor; static int steps;
}
