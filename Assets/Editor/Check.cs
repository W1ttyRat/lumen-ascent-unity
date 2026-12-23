// Plays the game by itself in batch mode, takes pictures on the way and fails loudly on any error. Run: Tools/play.sh tour | bot [-world 1..3]
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.UIElements;
public static class Check
{
    static string Arg(string k) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, k); return i < 0 ? null : a[i + 1]; } static string Mode => Arg("-check"); static readonly string W = "w" + (Arg("-world") ?? "1") + "-";
    static readonly Stack<IEnumerator> run = new(); static RenderTexture rt, uiRt; static int errors, n; static double began;
    public static void Run() { EditorSceneManager.OpenScene($"Assets/Scenes/{new[] { "VerdantHollow", "Frostspire", "CinderCitadel" }[int.Parse(Arg("-world") ?? "1") - 1]}.unity"); EditorApplication.isPlaying = true; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Before()
    {
        if (Mode == null) return; Game.manual = true; Rpg.test = true; Application.runInBackground = true; Application.logMessageReceived += (m, st, t) => { if (t is LogType.Error or LogType.Exception or LogType.Assert && !st.Contains("UnityEditor.Search") && ++errors < 12) Say("ERROR " + m.Split('\n')[0] + " @ " + string.Join(" < ", st.Split('\n').Where(x => x.Contains("Assets/Scripts")).Take(3).Select(x => x[(x.IndexOf("(at ") + 4)..].Trim(')')))); };
        Directory.CreateDirectory("Shots"); var p = Resources.Load<PanelSettings>("Ui/Panel"); uiRt = new RenderTexture(1600, 900, 24); p.targetTexture = uiRt; p.clearColor = true; p.colorClearValue = Color.clear; rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); began = EditorApplication.timeSinceStartup; run.Push(Mode switch { "bot" => Bot.Play(), "host" or "guest" => Duo.Play(Mode == "host"), _ => Tour() }); EditorApplication.update += Tick;
    }
    public static void Say(string s) => Debug.Log($"LUMEN {s}");
    static void Tick()
    {
        if (Game.cinema == null) { if (EditorApplication.timeSinceStartup - began > 40) { Say("FAILED the game did not start"); Quit(); } return; } if (Game.cam && Game.cam.targetTexture != rt) Game.cam.targetTexture = rt; if (EditorApplication.timeSinceStartup - began > (Mode == "tour" ? 240 : 540)) { Say("FAILED out of time"); Quit(); return; }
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

    static IEnumerator Tour()
    {
        var g = Game.I; var P = Game.player; var F = Game.foes; Game.input.fake = true; Steps(.5f); yield return Wait(1); yield return Snap("title"); g.Begin(true); Steps(1); yield return Snap("start"); Steps(3); yield return Snap("hermit");
        if (Game.level.world == 1) { foreach (var id in new[] { "wild", "rime", "dragon", "blood" }) { Game.rpg.Unlock(id); Game.rpg.SetSkin(id); Steps(1); yield return Snap("skin-" + id); P.camYaw = P.yaw; Game.input.Tap("jump"); g.Step(.016f); Steps(.35f); yield return Snap("skin-" + id + "-air"); Steps(1); } Game.rpg.SetSkin("aurora"); }
        foreach (var type in F.list.Where(x => !x.isBoss).Select(x => x.type).Distinct().ToArray()) { var e = F.list.First(x => x.type == type && x.alive); Go(e.pos + U.Dir(e.yaw) * 3.2f, e.pos); P.hp = 500; P.energy = 100; Steps(1.4f); Game.input.Tap("attack"); g.Step(.016f); Steps(.22f); yield return Snap("fight-" + type); P.hp = 500; Game.input.Tap("ability" + (1 + n / 2 % 3)); g.Step(.016f); Steps(.35f); yield return Snap("power-" + type); }
        Go(Game.level.chests[0].pos + Vector3.back * 2, Game.level.chests[0].pos); Steps(.6f); yield return Snap("chest"); Go(Game.level.merchant.pos + U.Dir(Game.level.merchant.yaw * Mathf.Deg2Rad) * 2.6f, Game.level.merchant.pos); Steps(.6f); yield return Snap("merchant");
        for (int i = 0; i < 8; i++) Game.rpg.Add(Game.rpg.Roll(4, "chest", true), true); Game.rpg.Equip(Game.rpg.pack[0]); Game.rpg.AddXp(500); Game.rpg.AddGold(900); Steps(.2f); foreach (var s in new[] { "inventory", "skills", "merchant" }) { g.Panel(s); yield return Wait(.5f); yield return Snap(s); g.Resume(); } g.Pause(); Game.rpg.Complete(1); Game.ui.Show("worlds"); yield return Wait(.5f); yield return Snap("worlds"); g.Resume(); g.Pause(); yield return Wait(.5f); yield return Snap("pause"); g.Resume();
        var b = F.boss; Go(Game.level.bossTrigger, b.pos); P.hp = 900; for (int i = 0; i < 90 && Game.state != "cutscene"; i++) Steps(.016f); Steps(1.6f); yield return Snap("wake"); Steps(1.9f); yield return Snap("hero"); Steps(2); yield return Snap("roar"); for (int i = 0; i < 600 && Game.state == "cutscene"; i++) Steps(.016f); Steps(1.5f); yield return Snap("arena");
        safe = true; foreach (var a in F.Attacks) { P.hp = 900; P.Restore(); F.Force(a); Steps(1.5f); yield return Snap("boss-" + a); Steps(1.5f); } for (int k = 0; k < 4; k++) { P.Restore(); g.Dim(0); int kind = k; Game.state = "cutscene"; Game.ui.Show(null); Game.ui.Bars(true); Game.cinema.Finisher(b, () => { Game.state = "playing"; Game.ui.Show("hud"); }, kind); foreach (float t in new[] { .7f, 2.1f, 1.55f }) { Steps(t); yield return Snap("finish" + k); } for (int i = 0; i < 600 && Game.state == "cutscene"; i++) Steps(.016f); }
        Game.ui.Bars(false); b.phase = 3; b.hp = 1; b.state = "fight"; F.Damage(b, 5, default); Steps(2); yield return Snap("death"); for (int i = 0; i < 900 && Game.state == "cutscene"; i++) Steps(.016f); yield return Wait(1); yield return Snap("complete"); safe = false; P.hp = 1; g.PlayerDied(); Steps(2); yield return Wait(1); yield return Snap("fallen");
    }
}
/** Plays a world with the game's own controls, from the first step to the last blow. It fights badly, so its life is topped up and the top-ups are counted. */
public static class Bot
{
    static Player P => Game.player; static Foes F => Game.foes; static float t; static int saves, deaths; const float Dt = 1 / 60f;
    static void Frame(Vector3? to, bool attack = false, bool jump = false, bool sprint = false)
    {
        var inp = Game.input; inp.Read(); inp.move = Vector2.zero; if (to is { } q) { var d = (q - P.pos).Y(0); P.camYaw = U.Yaw(d); inp.move = Vector2.up * Mathf.Min(1, d.magnitude * 1.5f); }
        if (attack && (int)(t * 60) % 9 == 0) inp.Tap("attack"); if (jump) inp.Tap("jump"); if (sprint) inp.Hold("sprint"); if (P.alive && P.hp < P.maxHp * .6f) { P.hp = P.maxHp; saves++; } t += Dt; Game.I.Step(Dt);
    }
    static Foe Threat() => F.list.Where(e => !e.isBoss && e.alive && !e.hidden && (e.state != "idle" || Vector3.Distance(e.pos, P.pos) < 3) && Mathf.Abs(e.pos.y - P.pos.y) < 2 && Vector3.Distance(e.pos, P.pos) < 7).OrderBy(e => (e.pos - P.pos).sqrMagnitude).FirstOrDefault();
    /** Walks to a point: fights what comes close, jumps gaps and climbs walls on the way. */
    static IEnumerator Go(Vector3 to, float near, string what, Func<bool> done = null)
    {
        float start = t, stuck = 0, side = 0, fought = 0; var last = P.pos; int k = 0;
        while (!(done?.Invoke() ?? U.Flat(P.pos, to) < near && Mathf.Abs(P.pos.y - to.y) < 1.8f && !P.Climbing))
        {
            if (Game.state == "dead") { yield return Revive(); yield return Along(Near(to)); start = t; continue; } if (Game.state != "playing") yield break; if (t - start - fought > 60) { Debug.LogError($"stuck on the way to {what}: at {P.pos}, wanted {to}, next to " + string.Join("; ", F.list.Where(x => Vector3.Distance(x.pos, P.pos) < 4).Select(x => $"{x.type} {x.state} {x.hp:0}/{x.maxHp:0} {x.pos} home {x.home} alive {x.alive}"))); P.Spawn(to.Up(.3f), P.yaw); yield break; }
            if ((P.pos - last).sqrMagnitude > 64) { last = P.pos; yield return Along(Near(to)); start = t; fought = 0; continue; } // fell and was put back
            var e = P.Climbing ? null : Threat(); if (e != null && fought < 90) { fought += Dt; Frame(e.pos, true); }
            else
            {
                var d = (to - P.pos).Y(0).normalized; bool gap = P.body.onGround && Game.phys.Ground(P.pos.x + d.x * .7f, P.pos.z + d.z * .7f, P.pos.y + .5f) < P.pos.y - 1 && to.y > P.pos.y - 1; if (side > 0) side -= Dt;
                Frame(side > 0 && !P.Climbing ? P.pos + (d + new Vector3(d.z, 0, -d.x) * ((int)(t / 3) % 2 * 3 - 1.5f)) * 3 : to, false, gap || P.body.hitWall && P.body.onGround && stuck > .4f && !P.Climbing);
                stuck = (P.pos - last).magnitude < .01f ? stuck + Dt : Mathf.Max(0, stuck - Dt * .5f); if (stuck > .8f && side <= 0) { side = .9f; stuck = .3f; } last = P.pos;
            }
            if (++k % 60 == 0) yield return null;
        }
    }
    static IEnumerator Revive() { deaths++; Check.Say($"fell at {P.pos}, {t:0} s"); for (int i = 0; i < 150; i++) Frame(null); Game.I.Respawn(); yield return null; }
    static int Near(Vector3 p) { var w = Game.level.path; int n = 0; for (int i = 1; i < w.Length; i++) if ((w[i] - p).sqrMagnitude < (w[n] - p).sqrMagnitude) n = i; return n; }
    static IEnumerator Along(int b) { int a = Near(P.pos), s = b >= a ? 1 : -1; for (int i = a; i != b + s; i += s) yield return Go(Game.level.path[i], 1, "path point " + i); }
    static IEnumerator Talk() { for (int i = 0; i < 20; i++) Frame(null); Game.input.Tap("interact"); Game.input.fake = true; Game.input.Read(); Game.input.Tap("interact"); Game.I.Step(Dt); yield return null; }
    public static IEnumerator Play()
    {
        var g = Game.I; var q = Game.world.quest; Game.input.fake = true; g.Begin(true); int lvl = new[] { 1, 1, 5, 9 }[Game.level.world]; while (Game.rpg.level < lvl) Game.rpg.AddXp(100); while (Game.rpg.points > 0) Game.rpg.SpendPoint(Game.rpg.points % 2); if (lvl > 1) foreach (var s in Rpg.Slots) { Item best = null; for (int tries = 0; tries < 60 && best == null; tries++) { var it = Game.rpg.Roll(lvl, "chest", true); if (it.slot == s && it.rarity > 1) best = it; } if (best != null) { Game.rpg.Add(best, true); Game.rpg.Equip(best); } } P.Restore(); for (int i = 0; i < 240; i++) Frame(null); yield return null;
        var task = Game.level.task; Vector3 last = P.pos; int stop = Near(Game.level.hermit);
        if (task.kind == "relay") foreach (var m in Game.level.petals) // one flame at a time
        {
            for (int tries = 0; tries < 4; tries++) { string text = null; yield return Along(Near(task.source)); yield return Go(task.source, 2.4f, "the fire"); yield return Talk(); text = q.Text; yield return Along(Near(m)); yield return Go(m, 1.8f, "a brazier"); if (q.Mask != 0 && !text.StartsWith("Light")) break; if (q.Lit(m)) break; Check.Say("the flame died on the way"); } Check.Say($"brazier lit at {t:0} s");
        }
        else for (int i = 0; i < 30 && !q.Back; i++) { var to = q.Target.Value; yield return Along(Near(to)); string text = q.Text; yield return Go(to, 1, "errand " + i, () => q.Text != text || U.Flat(P.pos, to) < 1 && Threat() == null); // the prey walks about, so look again where it is
            if (q.Text != text) Check.Say($"{q.Text} at {t:0} s"); }
        yield return Along(Near(Game.level.hermit)); yield return Go(Game.level.hermit, 2.4f, "the hermit"); yield return Talk(); if (!q.open) { Debug.LogError("the way did not open: " + q.Text); q.Open(); } yield return Check.Snap("bot-open");
        for (int i = Near(P.pos); i < Game.level.path.Length && Game.state == "playing"; i++) { yield return Go(Game.level.path[i], 1, "path point " + i); if (i % 6 == 0) { Check.Say($"path {i} at {t:0} s, level {Game.rpg.level}, {g.run.kills} kills"); yield return Check.Snap("bot-path" + i); } }
        yield return Go(Game.level.bossTrigger, 1, "the boss", () => Game.state == "cutscene" || F.boss.active); Check.Say($"boss at {t:0} s, level {Game.rpg.level}, {g.run.kills} kills, {saves} top-ups, {deaths} deaths"); float from = t; int shown = 0, k = 0; string was = "";
        while (Game.state != "complete")
        {
            if (t - from > 900) { Debug.LogError($"the boss took too long: {F.boss.hp}/{F.boss.maxHp}, {F.boss.state}, game {Game.state}"); yield break; } if (Game.state != was) { was = Game.state; Check.Say($"  {was} at {t - from:0} s, boss {F.boss.hp:0}/{F.boss.maxHp:0} phase {F.boss.phase}"); }
            if (Game.state == "dead") { yield return Revive(); yield return Along(Game.level.path.Length - 1); yield return Go(Game.level.bossTrigger, 1, "the boss", () => F.boss.active); continue; }
            if (Game.state == "timing") { var dial = Game.cinema.dial; bool hit = dial.angle > dial.from + 12 && dial.angle < dial.from + Cinema.Dial.Arc - 8; Game.input.Read(); if (hit) Game.input.Tap("jump"); t += Dt; g.Step(Dt); }
            else if (Game.state == "playing") { var b = F.boss; if (F.Finishable != null) { Game.input.Read(); Game.input.Tap("interact"); t += Dt; g.Step(Dt); } else Frame(b.pos, U.Flat(b.pos, P.pos) < b.radius + 3); if ((int)(t * 60) % 3000 == 0 && shown++ < 4) yield return Check.Snap("bot-boss"); }
            else Frame(null); if (++k % 60 == 0) yield return null;
        }
        Check.Say($"WORLD {Game.level.world} COMPLETE in {t:0} s of play, boss took {t - from:0} s, level {Game.rpg.level}, {g.run.kills} kills, {saves} top-ups, {deaths} deaths"); for (int i = 0; i < 90; i++) Frame(null); yield return Check.Snap("bot-complete");
    }
}
