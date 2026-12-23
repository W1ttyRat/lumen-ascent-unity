// Started with "-probe <folder>", the built game shows itself for half a minute, writes pictures and frame times there and quits.
using System; using System.Collections; using System.IO; using System.Linq; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel; using UnityEngine.UIElements;
public class Probe : MonoBehaviour
{
    static string dir; int shots;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-probe"); if (i < 0 || i + 1 >= a.Length) return; dir = a[i + 1]; Directory.CreateDirectory(dir); Rpg.test = true; Application.runInBackground = true; new GameObject("Probe").AddComponent<Probe>(); }
    IEnumerator Start()
    {
        int errors = 0; Application.logMessageReceived += (m, s, t) => { if (t is LogType.Error or LogType.Exception && ++errors < 9) Note("ERROR " + m); }; QualitySettings.vSyncCount = 0; Note($"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}");
        yield return Look("title", 2); var g = Game.I; var P = Game.player;
        // the real way in: a click on "New journey", then keys and mouse buttons
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; var kb = InputSystem.AddDevice<Keyboard>(); var ms = InputSystem.AddDevice<Mouse>(); var item = FindAnyObjectByType<UIDocument>().rootVisualElement.Q<Button>(null, "item"); var c = item.worldBound.center; var size = item.panel.visualTree.layout.size; var at = new Vector2(c.x / size.x * Screen.width, (1 - c.y / size.y) * Screen.height);
        IEnumerator Send(Key key, float s) { kb.MakeCurrent(); InputSystem.QueueStateEvent(kb, new KeyboardState(key)); yield return new WaitForSeconds(s); InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return new WaitForSeconds(.25f); }
        IEnumerator Click(Vector2 where) { ms.MakeCurrent(); InputSystem.QueueStateEvent(ms, new MouseState { position = where }); yield return new WaitForSeconds(.1f); InputSystem.QueueStateEvent(ms, new MouseState { position = where }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left)); yield return new WaitForSeconds(.1f); InputSystem.QueueStateEvent(ms, new MouseState { position = where }); yield return new WaitForSeconds(.3f); }
        yield return Click(at); Note("menu click starts the game: " + (Game.state == "playing")); if (Game.state != "playing") { g.Begin(true); }
        var from = P.pos; yield return Send(Key.W, 1); Note($"W walks: {Vector3.Distance(from, P.pos):0.0} m"); kb.MakeCurrent(); InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); yield return new WaitForSeconds(.2f); Note("Space jumps: " + !P.body.onGround); InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return new WaitForSeconds(1); float turn = P.camYaw; ms.MakeCurrent(); InputSystem.QueueStateEvent(ms, new MouseState { delta = new Vector2(200, 0) }); yield return null; yield return null; Note($"mouse turns the camera: {P.camYaw - turn:0.00}"); InputSystem.QueueStateEvent(ms, new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left)); yield return new WaitForSeconds(.15f); Note("mouse button attacks: " + P.Attacking); InputSystem.QueueStateEvent(ms, new MouseState()); yield return new WaitForSeconds(.8f);
        yield return Send(Key.I, .1f); Note("I opens the inventory: " + (Game.state == "panel")); yield return Send(Key.Escape, .1f); Note("Escape closes it: " + (Game.state == "playing")); yield return Send(Key.Escape, .1f); Note("Escape pauses: " + (Game.state == "paused")); yield return Send(Key.Escape, .1f); InputSystem.RemoveDevice(kb); InputSystem.RemoveDevice(ms);
        Game.input.fake = true; Game.input.move = Vector2.zero; P.Spawn(Game.level.start.pos, Game.level.start.yaw * Mathf.Deg2Rad); yield return Look("start", 3); P.Spawn(Game.level.path[4], .3f); yield return Look("hollow", 3); P.Spawn(Game.level.path[20], -1.2f); yield return Look("terrace", 3);
        P.Spawn(Game.level.bossTrigger, U.Yaw(Game.level.bossPos - Game.level.bossTrigger)); yield return new WaitForSeconds(9); P.hp = 900; yield return Look("boss", 4); Rpg.saveDir = dir; Rpg.test = false; var a = Game.rpg; a.AddGold(321); a.AddXp(500); a.Add(a.Roll(3, "chest", true), true); a.Add(a.Roll(3, "chest", true), true); a.Equip(a.pack[0]); a.Save(); var b = new Rpg(); b.Load(); string Sum(Rpg r) => $"{r.level} {r.gold} {r.pack.Count} {string.Join(",", r.pack.Select(i => i.name))} {string.Join(",", r.st)}"; Note("save and load match: " + (Sum(a) == Sum(b))); Rpg.test = true; Note($"done with {errors} errors"); Application.Quit();
    }
    IEnumerator Look(string name, float seconds)
    {
        yield return new WaitForSeconds(1.5f); var t = new System.Collections.Generic.List<float>(); for (float to = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < to;) { t.Add(Time.unscaledDeltaTime * 1000); yield return null; }
        t.Sort(); Note($"{name}: {1000 / t.Average():0} fps, median {t[t.Count / 2]:0.0} ms, worst 1% {t[(int)(t.Count * .99f)]:0.0} ms"); ScreenCapture.CaptureScreenshot($"{dir}/p{++shots}-{name}.png"); yield return new WaitForSeconds(.5f);
    }
    static void Note(string s) => File.AppendAllText(dir + "/probe.txt", s + "\n");
}
