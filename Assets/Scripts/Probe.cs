// Started with "-probe <folder>", the built game shows itself for half a minute, writes pictures and frame times there and quits. With "host" or "guest" after the folder, two running copies meet instead.
using System; using System.Collections; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.UIElements;
public class Probe : MonoBehaviour
{
    static string dir, role = ""; int shots;
    /** Before the game reads a save: the one of the player stays out of this. */
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Apart() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-probe"); if (i >= 0 && i + 1 < a.Length) Rpg.saveDir = a[i + 1]; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-probe"); if (i < 0 || i + 1 >= a.Length) return; dir = a[i + 1]; if (i + 2 < a.Length && a[i + 2] is "host" or "guest" or "worlds" or "text") role = a[i + 2]; Directory.CreateDirectory(dir); Rpg.test = true; var o = new GameObject("Probe"); DontDestroyOnLoad(o); o.AddComponent<Probe>(); }
    IEnumerator Start()
    {
        int errors = 0; Application.logMessageReceived += (m, s, t) => { if (t is LogType.Error or LogType.Exception && ++errors < 9) Note("ERROR " + m); }; QualitySettings.vSyncCount = 0; Note($"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}");
        if (role != "") { yield return role == "worlds" ? Worlds() : role == "text" ? Letters() : Meet(); Note($"{role} done with {errors} errors"); Application.Quit(); yield break; }
        yield return Look("title", 2); var g = Game.I; var P = Game.player;
        // the real way in: a click on "New journey", then keys and mouse buttons
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var kb = InputSystem.AddDevice<Keyboard>(); var ms = InputSystem.AddDevice<Mouse>(); Vector2 Of(string css) { var item = FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>(null, css); var c = item.worldBound.center; var size = item.panel.visualTree.layout.size; return new Vector2(c.x / size.x * Screen.width, (1 - c.y / size.y) * Screen.height); }
        IEnumerator Send(Key key, float s) { kb.MakeCurrent(); InputSystem.QueueStateEvent(kb, new KeyboardState(key)); yield return new WaitForSeconds(s); InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return new WaitForSeconds(.25f); }
        IEnumerator Click(Vector2 where) { ms.MakeCurrent(); InputSystem.QueueStateEvent(ms, new MouseState { position = where }); yield return new WaitForSeconds(.1f); InputSystem.QueueStateEvent(ms, new MouseState { position = where }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left)); yield return new WaitForSeconds(.1f); InputSystem.QueueStateEvent(ms, new MouseState { position = where }); yield return new WaitForSeconds(.3f); }
        yield return Click(Of("item")); yield return Look("classes", .5f); yield return Click(Of("main")); Note("menu click starts the game: " + (Game.state == "playing")); if (Game.state != "playing") { g.Begin(true); }
        var from = P.pos; yield return Send(Key.W, 1); Note($"W walks: {Vector3.Distance(from, P.pos):0.0} m"); kb.MakeCurrent(); InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); yield return new WaitForSeconds(.2f); Note("Space jumps: " + !P.body.onGround); InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return new WaitForSeconds(1); float turn = P.camYaw; ms.MakeCurrent(); InputSystem.QueueStateEvent(ms, new MouseState { delta = new Vector2(200, 0) }); yield return null; yield return null; Note($"mouse turns the camera: {P.camYaw - turn:0.00}"); InputSystem.QueueStateEvent(ms, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left)); yield return new WaitForSeconds(.15f); Note("mouse button attacks: " + P.Attacking); InputSystem.QueueStateEvent(ms, new MouseState()); yield return new WaitForSeconds(.8f);
        yield return Send(Key.I, .1f); Note("I opens the inventory: " + (Game.state == "panel")); yield return Send(Key.Escape, .1f); Note("Escape closes it: " + (Game.state == "playing")); yield return Send(Key.Escape, .1f); Note("Escape pauses: " + (Game.state == "paused")); yield return Send(Key.Escape, .1f); InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(ms);
        Game.input.fake = true; Game.input.move = Vector2.zero; P.Spawn(Game.level.start.pos, Game.level.start.yaw * Mathf.Deg2Rad); yield return Look("start", 3); P.Spawn(Game.level.path[4], .3f); yield return Look("hollow", 3); P.Spawn(Game.level.path[20], -1.2f); yield return Look("terrace", 3); foreach (var r in Game.depths.rooms.FindAll(r => r.kind is "H" or "P" or "G")) { P.Spawn(r.o + U.Dir(r.d * Mathf.PI / 2) * 3.4f, r.d * Mathf.PI / 2); yield return Look("depths" + r.id, 2); }
        P.Spawn(Game.level.Gate, U.Yaw(Game.level.bossPos - Game.level.Gate)); yield return new WaitForSeconds(9); P.hp = 900; yield return Look("boss", 4); Rpg.saveDir = dir; Rpg.test = false; var a = Game.rpg; a.AddGold(321); a.AddXp(500); a.Add(a.Roll(3, "chest", true), true); a.Add(a.Roll(3, "chest", true), true); a.Equip(a.pack[0]); a.Save(); var b = new Rpg(); b.Load(); string Sum(Rpg r) => $"{r.level} {r.gold} {r.pack.Count} {string.Join(",", r.pack.Select(i => i.name))} {string.Join(",", r.st)}"; Note("save and load match: " + (Sum(a) == Sum(b))); Rpg.test = true; for (int w = 2; w <= 3; w++) { Game.I.Travel(w); yield return Until($"world {w} opens", () => Game.level.world == w && Game.state == "playing", 30); Game.input.fake = true; yield return Look("world" + w, 3); }
        Note($"done with {errors} errors"); Application.Quit();
    }
    IEnumerator Until(string what, Func<bool> done, float seconds) { for (float to = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < to;) yield return null; Note($"{role} {what}: {done()}"); }
    /** Every world in turn: does it load, and how fast does it run at the start, half way up and in front of the boss? */
    IEnumerator Worlds()
    {
        for (int w = 1; w <= Game.Worlds.Length; w++)
        {
            Game.I.Travel(w); int n = w; yield return Until($"load world {w}", () => Game.level.world == n && Game.state == "playing", 60); Game.input.fake = true; var l = Game.level; yield return Look($"w{w}-start", 2);
            Game.player.Spawn(l.path[l.path.Length / 2], 1); yield return Look($"w{w}-middle", 2); Game.player.Spawn(l.Gate, U.Yaw(l.bossPos - l.Gate)); yield return new WaitForSeconds(1); for (int i = 0; i < 40; i++) { if (Game.player.alive) Game.player.hp = 9999; yield return new WaitForSeconds(.2f); } yield return Look($"w{w}-boss", 2); if (Game.depths is { } D) { foreach (var r in new[] { D.rooms[1], D.rooms[^1] }) { var f = U.Dir(r.d * Mathf.PI / 2); Game.player.Spawn(r.o + f * 3.4f, U.Yaw(f)); Game.player.hp = 9999; yield return Look($"w{w}-under{r.id}", 2); } }
        }
    }
    /** The shop at many window sizes and in several worlds: letters must keep their size. */
    IEnumerator Letters()
    {
        var full = Screen.currentResolution; foreach (int w in new[] { 1, 2, 3 })
        {
            Game.I.Travel(w); int n = w; yield return Until($"load world {w}", () => Game.level.world == n && Game.state == "playing", 60); Game.input.fake = true; Game.rpg.AddGold(700); Game.ui.Banner("J\u00f6tunn", "J\u00f6tunn");
            foreach (var (x, y, m) in new[] { (1920, 1080, FullScreenMode.Windowed), (1280, 720, FullScreenMode.Windowed), (full.width, full.height, FullScreenMode.FullScreenWindow), (1600, 1000, FullScreenMode.Windowed), (full.width, full.height, FullScreenMode.ExclusiveFullScreen), (1024, 768, FullScreenMode.Windowed) })
            {
                Screen.SetResolution(x, y, m); yield return new WaitForSeconds(.8f); foreach (var p in new[] { "inventory", "skills", "merchant" }) { Game.I.Panel(p); yield return new WaitForSeconds(.15f); if (p == "merchant") { foreach (var b in Game.ui.Root.Query<Button>(null, "segb").ToList()) if (b.text == "Gamble") { using var e = NavigationSubmitEvent.GetPooled(); e.target = b; b.SendEvent(e); } yield return new WaitForSeconds(.2f); ScreenCapture.CaptureScreenshot($"{dir}/t{++shots}-w{w}-{x}.png"); yield return new WaitForSeconds(.3f); } Game.I.Resume(); }
            }
        }
    }
    IEnumerator Meet()
    {
        bool host = role == "host"; Net.alone = true; string file = dir + "/code"; yield return new WaitForSeconds(1);
        if (host) { Note("host lobby opens: " + Net.Create()); File.WriteAllText(file + ".tmp", Net.code); File.Move(file + ".tmp", file); } else { yield return Until("finds a code", () => File.Exists(file), 30); Note("guest joins: " + Net.Join(File.ReadAllText(file))); }
        yield return Until("sees two names", () => Net.Names().Count() == 2, 30); if (host) { yield return new WaitForSeconds(1); Game.I.Travel(3); } yield return Until("plays in world 3", () => Game.level.world == 3 && Game.state == "playing", 40); Game.input.fake = true; yield return Until("sees the friend", () => Game.heroes.Count == 2, 30); if (host) Game.player.Spawn(Game.level.start.pos + new Vector3(1.5f, 0, 2), 0); yield return Look(role, 4); if (!host) yield break; yield return Until("sees the friend leave", () => Game.heroes.Count == 1, 25);
    }
    IEnumerator Look(string name, float seconds)
    {
        yield return new WaitForSeconds(1.5f); var t = new System.Collections.Generic.List<float>(); for (float to = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < to;) { t.Add(Time.unscaledDeltaTime * 1000); yield return null; }
        t.Sort(); Note($"{name}: {1000 / t.Average():0} fps, median {t[t.Count / 2]:0.0} ms, worst 1% {t[(int)(t.Count * .99f)]:0.0} ms"); ScreenCapture.CaptureScreenshot($"{dir}/p{++shots}-{name}.png"); yield return new WaitForSeconds(.5f);
    }
    static void Note(string s) => File.AppendAllText(dir + $"/probe{role}.txt", s + "\n");
}
