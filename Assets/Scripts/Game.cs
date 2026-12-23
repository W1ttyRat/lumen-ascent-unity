// Runs the game: builds the world when the scene starts, steps everything in order each frame and moves between title, play, panels, scenes, death and victory.
using System; using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEngine.SceneManagement;

[Serializable] public class Settings
{
    public float master = .8f, music = .6f, sfx = .9f, sensitivity = 1; public bool invertY, shake = true, fullscreen = true; public int quality = 1;
    public static Settings Load() { var s = new Settings(); JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("settings", "{}"), s); return s; }
    static readonly float[] Scale = { .6f, .8f, 1 }, Shadow = { 45, 75, 110 };
    public void Apply() { PlayerPrefs.SetString("settings", JsonUtility.ToJson(this)); if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { a.renderScale = Scale[quality]; a.shadowDistance = Shadow[quality]; } if (!Application.isEditor && Screen.fullScreen != fullscreen) Screen.fullScreenMode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed; }
}
public class Run { public float time; public int kills, xp, gold; public bool done; }

[DefaultExecutionOrder(-10)] public class Game : MonoBehaviour
{
    public LevelData levelData; public Stage stage;
    public static Game I; public static LevelData level; public static Phys phys; public static Player player; public static Foes foes; public static Rpg rpg; public static World world; public static Arena arena; public static Ui ui; public static Sound sound; public static Camera cam; public static Controls input; public static Settings settings; public static Cinema cinema;
    public static string state = "menu"; public static float time, clock; public readonly Run run = new(); public static bool manual; static bool again; public static readonly System.Collections.Generic.List<IHero> heroes = new(); public static readonly string[] Worlds = { "Verdant Hollow", "Frostspire", "Cinder Citadel", "Sunken Necropolis", "Shattered Firmament", "Silken Abyss", "Vermilion Vale", "Gorgon Gardens", "Drowned Athenaeum", "Worldcrown" };
    /** How much tougher a boss is for a party. */
    public static float Crowd => 1 + .7f * (heroes.Count - 1);
    /** Does the world go on? With friends it does not wait for menus. */
    public static bool Live => state == "playing" || Net.On && state is "panel" or "paused" or "timing"; bool seenBoss; float deadT, bossDead, objT; string panel; ColorAdjustments look; float exposure;

    void Awake()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-GB"); I = this; time = 0; state = "menu"; level = levelData; settings ??= Settings.Load(); cam = Camera.main; input = new Controls(); phys = new Phys(level); rpg = new Rpg(); if (Rpg.HasSave) rpg.Load(); sound = new Sound(); ui = new Ui(); Fx.Init(); player = new Player(); heroes.Clear(); heroes.Add(player); arena = new Arena(level); foes = new Foes(level); world = new World(level); cinema = new Cinema(); if (!Net.Client) foes.SpawnLevel();
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.profile.TryGet(out look)) exposure = look.postExposure.value; settings.Apply(); sound.Volumes(); Physics.simulationMode = SimulationMode.Script; player.Spawn(level.start.pos, level.start.yaw * Mathf.Deg2Rad); player.Restore(); sound.Music(level.music); Net.Loaded(); ui.Show("title"); if (again) { again = false; Begin(false); }
    }
    void OnDestroy() { if (I != this) return; foes.Free(); Fx.Free(); ui.Free(); Dim(0); }
    /** Darkens the picture, for the executions. */
    public void Dim(float k) { if (look) look.postExposure.value = exposure + Mathf.Log(Mathf.Max(.02f, 1 - k), 2); }
    static void Lock(bool on) { Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on; }

    public void Begin(bool fresh)
    {
        if (fresh) { rpg.Reset(); rpg.Restock(); player.Refresh(); } rpg.world = level.world; player.Spawn(level.start.pos, level.start.yaw * Mathf.Deg2Rad); player.Restore(); player.UpdateCamera(.016f); state = "playing"; Lock(true); input.Swallow(); ui.Show("hud"); ui.Banner(level.title, level.subtitle); foes.Calm(6);
    }
    public void Menu() { rpg.Save(); Net.Leave(); Reload(false, level.world); }
    /** Goes to a world and starts it; a host takes the party along. */
    public void Travel(int world) { if (Net.Client) return; Net.Travel(world); Go(world); }
    public void Go(int world) { if (!Rpg.HasSave) { rpg.Reset(); rpg.Restock(); } rpg.Save(); Reload(true, world); } void Reload(bool play, int world) { again = play; state = "loading"; Time.timeScale = 1; SceneManager.LoadScene(Mathf.Clamp(world, 1, Worlds.Length) - 1); }
    public void Resume() { if (state is not ("paused" or "panel")) return; panel = null; state = "playing"; Lock(true); input.Swallow(); ui.Show("hud"); }
    public void Pause() { if (state != "playing") return; state = "paused"; Lock(false); ui.Show("pause"); }
    public void Panel(string name) { if (state == "panel" && panel == name) { Resume(); return; } if (state is not ("playing" or "panel")) return; panel = name; state = "panel"; Lock(false); ui.Show(name); }
    public void Respawn() { var c = world.Checkpoint; if (!Net.On) { foes.Respawn(); Fx.Clear(); ui.Boss(null); sound.Music(level.music); } foes.Calm(3); player.Spawn(c?.pos ?? level.start.pos, c != null ? player.respawnYaw : level.start.yaw * Mathf.Deg2Rad); player.Restore(); deadT = 0; state = "paused"; Resume(); }

    public void GearChanged() => player?.Refresh(); public void LevelUp() => player?.LevelUp(); public void PlayerDied() { state = "dead"; deadT = 1.8f; world.quest.Died(); } public void Killed(Foe e) { world.quest.Slain(e.spawn); run.kills++; run.xp += e.xp; run.gold += e.gold; }
    void Scene(bool on) { state = on ? "cutscene" : "playing"; ui.Show(on ? null : "hud"); ui.Bars(on); input.Swallow(); }
    /** @returns whether a cutscene shows the boss, so it must not enter by itself */
    public bool BossStarts(Foe b) { sound.Music("boss"); if (seenBoss || state != "playing" || Net.On) { ui.Boss(b); return false; } seenBoss = true; Scene(true); cinema.Entrance(b, () => { Scene(false); ui.Boss(b); }); return true; }
    public void StartFinish(Foe b) { if (state != "playing") return; state = "timing"; ui.Prompt(null); cinema.Timing(b, hit => { if (Net.On) { state = "playing"; input.Swallow(); if (!hit) ui.Banner("Missed", b.name + " gets back up"); if (Net.Client) Net.Finish(hit); else foes.Settle(b, hit); return; } if (!hit) { state = "playing"; input.Swallow(); ui.Banner("Missed", b.name + " gets back up"); foes.Rise(b); return; } Scene(true); cinema.Finisher(b, () => { Scene(false); ui.Boss(b); foes.Rise(b); }); }); }
    /** Finishing off a beaten enemy: a short scene, or with friends simply its end. */
    public void StartFatality(Foe e) { if (state != "playing") return; ui.Prompt(null); if (Net.On) { if (Net.Client) Net.Execute(e); else foes.Execute(e); ui.Banner("Fatality", ""); return; } Scene(true); cinema.Fatal(e, () => Scene(false)); }
    /** Something bigger eats the boss and takes its place. */
    public void Heir(Foe b) { var h = foes.Heir(b); void Go() { foes.Succeed(b, h); sound.Music("boss"); ui.Boss(h); } if (state != "playing" || Net.On) { Fx.Burst("explosion", b.pos.Up(2), null, 5); Fx.Burst("nova", b.pos, h.def.color, 4); Fx.Shake(1, 1.5f); sound.Play("boss_roar", 1, b.pos, .8f); Go(); return; } sound.Music(null); ui.Boss(null); Scene(true); cinema.Handover(b, h, () => { Scene(false); Go(); }); }
    public void BossDied(Foe b) { ui.Boss(null); sound.Music(null); if (state != "playing" || Net.On) { bossDead = 4.5f; return; } Scene(true); cinema.Death(b, () => { ui.Bars(false); Complete(); }); }
    void Complete() { run.done = true; state = "complete"; rpg.Complete(level.world); Lock(false); ui.Summary(run); sound.Play("levelup"); sound.Music(level.music); }
    /** Stays in the world after its boss fell. */
    public void Stay() { if (!player.alive) { Respawn(); return; } state = "paused"; Resume(); }

    void Update() { if (manual) return; input.Read(); Net.Update(Time.unscaledDeltaTime); Step(Mathf.Clamp(Time.deltaTime, .0005f, .05f)); }
    public void Step(float dt)
    {
        var s = state; if (s is not ("paused" or "panel" or "loading")) time += dt; if (s is "playing" or "panel" or "paused") { if (input.Pressed("pause")) { if (s == "playing") Pause(); else ui.Back(); } else if (input.Pressed("inventory")) Panel("inventory"); else if (input.Pressed("skills")) Panel("skills"); }
        clock = Net.Client ? Net.Clock : clock + (state is "paused" or "panel" or "loading" && !Net.On ? 0 : dt); if (state is "playing" or "dead" || Net.On && state is not ("menu" or "loading"))
        {
            bool busy = state is not ("playing" or "dead"); if (busy) input.Mute(true); if (Live) run.time += dt; phys.Drive(clock, foes.Bodies(player.body)); rpg.Update(dt); Net.rec = Net.On; player.Update(dt); Net.rec = false; foes.Update(dt); if (busy) input.Mute(false); if (Live) world.quest.Tick(dt); if (state == "playing") { world.Update(dt); Objective(dt); } if (state == "timing") cinema.Update(dt); Fx.Update(dt); if (state != "cutscene") player.UpdateCamera(dt);
            if (deadT > 0 && (deadT -= dt) <= 0) { Lock(false); ui.Show("death"); } if (bossDead > 0 && (Live || Net.On && state == "dead") && (bossDead -= dt) <= 0) Complete();
        }
        else if (s is "timing" or "cutscene") { float speed = cinema.Update(dt); Fx.Update(dt * speed); if (state == "timing") player.UpdateCamera(dt); }
        else if (s == "menu") { if (input.Pressed("pause")) ui.Back(); float a = Mathf.Sin(time * .1f) * .3f + level.start.yaw * Mathf.Deg2Rad + 2.75f; var p = player.pos; player.Hold(dt, p + U.Dir(a)); var at = p + U.Dir(a) * 4.3f; at.y = Mathf.Max(p.y + 1.15f, phys.HeightAt(at.x, at.z) + .5f); cam.fieldOfView = 40; cam.transform.position = at; cam.transform.LookAt(p.Up(1.15f)); cam.transform.position -= cam.transform.right * (cam.aspect > 1.3f ? .95f : 0); Fx.Update(dt); }
        else if (s == "complete") { player.Hold(dt, player.pos + U.Dir(player.yaw)); Fx.Update(dt); }
        if (s is not ("paused" or "panel") || Net.On) arena.Update(dt); sound.Update(dt); ui.Update(dt);
    }
    void OnApplicationFocus(bool on) { if (!on && !manual && !Application.isEditor && !Net.On) Pause(); }
    void Objective(float dt) { if ((objT -= dt) > 0) return; objT = .5f; var b = foes.boss; ui.Objective(world.quest.Text ?? (b is not { alive: true } && !Net.Client || run.done ? "The summit is yours" : b != null && Vector3.Distance(player.pos, b.pos) < 45 ? "Defeat " + b.name : "Climb to " + level.summit)); }
    /** Where the star on the compass points. */
    public static Vector3 Goal { get { if (world.quest.Target is { } q) return q; var p = level.path; int n = 0; for (int i = 1; i < p.Length; i++) if ((p[i] - player.pos).sqrMagnitude < (p[n] - player.pos).sqrMagnitude) n = i; return n + 2 < p.Length ? p[n + 2] : level.bossPos; } }
}
