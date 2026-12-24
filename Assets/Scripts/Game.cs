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
    public static Game I; public static LevelData level; public static Phys phys; public static Player player; public static Foes foes; public static Rpg rpg; public static World world; public static Arena arena; public static Depths depths; public static Ui ui; public static Sound sound; public static Camera cam; public static Controls input; public static Settings settings; public static Cinema cinema;
    public static string state = "menu"; public static float time, clock; public readonly Run run = new(); public static bool manual; static bool again; public static readonly System.Collections.Generic.List<IHero> heroes = new(); public static readonly string[] Worlds = { "Verdant Hollow", "Frostspire", "Cinder Citadel", "Sunken Necropolis", "Shattered Firmament", "Silken Abyss", "Vermilion Vale", "Gorgon Gardens", "Drowned Athenaeum", "Worldcrown" };
    /** How much tougher enemies are for a party: a boss has a whole life for every hero and a little more, because different classes help each other, the others 60% more for each friend. */
    public static float Crowd(bool boss) => boss ? heroes.Count + .15f * (heroes.Count - 1) : 1 + .6f * (heroes.Count - 1);
    /** Does the world go on? With friends it does not wait for menus. */
    public static bool Live => state == "playing" || Net.On && state is "panel" or "paused" or "timing"; bool seenBoss; float deadT, bossDead, objT; string panel; ColorAdjustments look; float exposure; public Mood mood;

    void Awake()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-GB"); I = this; time = 0; state = "menu"; level = Instantiate(levelData); settings ??= Settings.Load(); cam = Camera.main; input = new Controls(); phys = new Phys(level); depths = Versus.On || Practice.On || Depths.skip ? null : new Depths(level); level.Crowd(phys); rpg = new Rpg(); if (Rpg.HasSave) rpg.Load(); if (Versus.On || Practice.On) rpg.Even(); sound = new Sound(); ui = new Ui(); Fx.Init(); player = new Player(); heroes.Clear(); heroes.Add(player); arena = new Arena(level); depths?.Focus(); foes = new Foes(level); world = new World(level); cinema = new Cinema(); Versus.Fresh(); if (!Net.Client && !Versus.On && !Practice.On) foes.SpawnLevel();
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None)) if (v.profile.TryGet(out look)) { exposure = look.postExposure.value; mood = new Mood(stage, v.profile); } settings.Apply(); sound.Volumes(); Physics.simulationMode = SimulationMode.Script; player.Spawn(level.start.pos, level.start.yaw * Mathf.Deg2Rad); player.Restore(); sound.Music(level.music); Net.Loaded(); Lock(false); ui.Show("title"); if (again) { again = false; Begin(false); }
    }
    void OnDestroy() { if (I != this) return; foes.Free(); Fx.Free(); ui.Free(); Dim(0); Destroy(level); }
    /** Darkens the picture, for the executions. */
    public void Dim(float k) { if (look) look.postExposure.value = exposure + Mathf.Log(Mathf.Max(.02f, 1 - k), 2); }
    static bool locked; static void Lock(bool on) { locked = on; Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on; }

    public void Begin(bool fresh)
    {
        if (fresh) { rpg.Reset(); rpg.Restock(); player.Refresh(); } if (!Versus.On) rpg.world = level.world; player.Spawn(level.start.pos, level.start.yaw * Mathf.Deg2Rad); player.Restore(); player.UpdateCamera(.016f); state = "playing"; Lock(true); input.Swallow(); ui.Show("hud"); ui.Banner(Practice.On ? "Practice" : Versus.On ? "Duel" : level.title, Practice.On ? "Nothing here is lost or won" : Versus.On ? level.title : level.subtitle); if (Practice.On) Practice.Start(); else foes.Calm(6);
    }
    public void Menu() { rpg.Save(); Net.Leave(); Versus.On = Practice.On = false; Reload(false, level.world); }
    /** Into the practice area, alone and with a lent hero. */
    public void Practise() { if (Rpg.HasSave) rpg.Save(); Net.Leave(); Practice.On = true; Reload(true, 1); }
    /** Goes to a world and starts it; a host takes the party along, to climb it or to fight each other there. */
    public void Travel(int world, bool duel = false) { if (Net.Client) return; Net.Travel(world, duel); Go(world, duel); }
    public void Go(int world, bool duel = false) { Versus.On = duel; Practice.On = false; if (!Rpg.HasSave) { rpg.Reset(); rpg.Restock(); } rpg.Save(); Reload(true, world); } void Reload(bool play, int world) { again = play; state = "loading"; Time.timeScale = 1; SceneManager.LoadScene(Mathf.Clamp(world, 1, Worlds.Length) - 1); }
    public void Resume() { if (state is not ("paused" or "panel")) return; panel = null; state = "playing"; Lock(true); input.Swallow(); ui.Show("hud"); }
    public void Pause() { if (state != "playing") return; state = "paused"; Lock(false); ui.Show("pause"); }
    public void Panel(string name) { if (state == "panel" && panel == name) { Resume(); return; } if (state is not ("playing" or "panel")) return; panel = name; state = "panel"; Lock(false); ui.Show(name); }
    public void Respawn() { var c = world.Checkpoint; if (!Net.On) { foes.Respawn(); depths?.Reset(); Fx.Clear(); ui.Boss(null); sound.Music(level.music); } foes.Calm(3); player.Spawn(c?.pos ?? level.start.pos, c != null ? player.respawnYaw : level.start.yaw * Mathf.Deg2Rad); player.Restore(); deadT = 0; state = "paused"; Resume(); }

    public void GearChanged() => player?.Refresh(); public void LevelUp() => player?.LevelUp(); public void PlayerDied() { panel = null; state = "dead"; if (Versus.On || Practice.On) { deadT = 0; Lock(true); ui.Show("hud"); return; } lost = false; lone = 0; had = world.Far; deadT = player.Down ? 0 : 1.8f; if (player.Down) { Lock(true); ui.Show("hud"); } }
    /** A knocked down hero is back on their feet. */
    public void Raised() { lone = deadT = 0; if (state != "dead") return; state = "playing"; Lock(true); input.Swallow(); ui.Show("hud"); }
    /** Knocked down: time runs out unless somebody helps. When the boss is back asleep, the whole party has fallen and this is a death like any other. */
    void Fallen(float dt)
    {
        lone = foes.boss is { alive: true, active: false } ? lone + dt : 0; if (lone > .7f) { lone = 0; player.fallen = false; player.downT = 0; lost = true; deadT = .6f; return; }
        if (!player.Down || Helper != null) return; if ((player.downT -= dt) > 0) return; player.downT = 0; Lock(false); ui.Show("death");
    }
    bool lost; int had; // lost: nobody of the party stood any more, so everyone may rise by themselves. had: how far the party was when this hero fell
    /** Dead on the way up while a friend still stands: this hero comes back when the friend gets to a new beacon. */
    public static bool Waiting => state == "dead" && Net.On && !Versus.On && !player.Down && !I.lost && heroes.Exists(h => h != (IHero)player && h.alive);
    void Wait(float dt)
    {
        if (lost || player.fallen || bossDead > 0) return; if (!heroes.Exists(h => h != (IHero)player && h.alive)) { if ((lone += dt) > .7f) { lost = true; if (deadT <= 0) ui.Show("death"); } return; }
        lone = 0; if (deadT > 0 || world.Far <= had && !foes.Entered) return; world.Join(); Respawn(); Fx.Burst("levelup", player.pos, player.color); ui.Toast("Your friend lit the way. You rise again", "good");
    }
    float lone; public static Friend Helper => heroes.Find(h => h is Friend { Helping: true } && Vector3.Distance(h.pos, player.pos) < 3) as Friend; public void Killed(Foe e) { run.kills++; run.xp += e.xp; run.gold += e.gold; }
    void Scene(bool on, bool shared = false)
    {
        if (on) { if (cinema.Active) cinema.Cut(); Cinema.Fresh(shared); panel = null; } state = on ? "cutscene" : player.alive ? "playing" : "dead"; Lock(true); ui.Show(on ? null : "hud"); ui.Bars(on); ui.Skip(0, 0); input.Swallow(); if (state == "dead" && deadT <= 0 && !player.Down) { Lock(false); ui.Show("death"); }
    }
    /** Can a scene take the screen? */
    static bool Open => state is "playing" or "panel" or "paused" or "timing" or "dead" or "cutscene";
    /** A scene the whole party sees: 0 a boss enters, 1 the finishing blow, 2 a bigger boss takes over. The host starts and ends it, meanwhile the world holds still. */
    void Together(int kind, Foe b, Foe h, byte by, int style, Action fn)
    {
        if (Net.Host) Net.Scene(kind, b, h, by, style); Scene(true, Net.On); void End() { if (Net.Host) Net.Cut(); Scene(false); fn(); } var star = by == Net.Me ? null : Net.Hero(by);
        if (kind == 0) cinema.Entrance(b, End); else if (kind == 1) cinema.Finisher(b, End, style, star); else cinema.Handover(b, h, End);
    }
    /** The host began a scene. */
    public void Watch(int kind, Foe b, Foe h, byte by, int style)
    {
        if (!Open || b == null || kind == 2 && h == null) { Net.Vote(); return; } if (kind is 0 or 2) { seenBoss = true; sound.Music(kind == 2 ? null : "boss"); ui.Boss(null); } Together(kind, b, h, by, style, () => { var now = kind == 2 ? h : b; ui.Boss(now); if (kind == 2) sound.Music("boss"); });
    }
    /** A finishing blow reached the host: hit or miss, and whose it was. */
    public void Finished(Foe b, bool hit, byte by) { if (b.state != "downed") return; if (!hit || !Open || state == "cutscene") { foes.Settle(b, hit); return; } Together(1, b, null, by, cinema.Style(by == Net.Me ? player.kindId : Net.Hero(by)?.Kind ?? "sword"), () => foes.Rise(b)); }
    /** @returns whether a cutscene shows the boss, so it must not enter by itself */
    public bool BossStarts(Foe b) { sound.Music("boss"); if (seenBoss || !Open) { ui.Boss(b); return false; } seenBoss = true; Together(0, b, null, 0, 0, () => ui.Boss(b)); return true; }
    public void StartFinish(Foe b) { if (state != "playing") return; state = "timing"; ui.Prompt(null); cinema.Timing(b, hit => { if (Net.On) { state = "playing"; input.Swallow(); if (!hit) ui.Banner("Missed", b.name + " gets back up"); if (Net.Client) Net.Finish(hit); else Finished(b, hit, 0); return; } if (!hit) { state = "playing"; input.Swallow(); ui.Banner("Missed", b.name + " gets back up"); foes.Rise(b); return; } Scene(true); cinema.Finisher(b, () => { Scene(false); ui.Boss(b); foes.Rise(b); }); }); }
    /** Something bigger eats the boss and takes its place. */
    public void Heir(Foe b) { var h = foes.Heir(b); void Go() { foes.Succeed(b, h); sound.Music("boss"); ui.Boss(h); } if (!Open) { Fx.Burst("explosion", b.pos.Up(2), null, 5); Fx.Burst("nova", b.pos, h.def.color, 4); Fx.Shake(1, 1.5f); sound.Play("boss_roar", 1, b.pos, .8f); Go(); return; } sound.Music(null); ui.Boss(null); Together(2, b, h, 0, 0, Go); }
    public void BossDied(Foe b)
    {
        player.Revive(.5f); ui.Boss(null); sound.Music(null); if (b.def.mini) { seenBoss = false; if (!Open) { sound.Music(level.music); depths.Won(); return; } Scene(true); cinema.Death(b, () => { Scene(false); sound.Music(level.music); depths.Won(); }); return; } // the way up opens, and whoever fell is raised with it
        if (!Open) { bossDead = 4.5f; return; } Scene(true); cinema.Death(b, () => { ui.Bars(false); Complete(); });
    }
    void Complete() { run.done = true; deadT = 0; state = "complete"; rpg.Complete(level.world); Lock(false); ui.Summary(run); sound.Play("levelup"); sound.Music(level.music); }
    /** Stays in the world after its boss fell. */
    public void Stay() { if (!player.alive) { Respawn(); return; } state = "paused"; Resume(); }

    void Update() { if (manual) return; input.Read(); Net.Update(Time.unscaledDeltaTime); Step(Mathf.Clamp(Time.deltaTime, .0005f, .05f)); }
    public void Step(float dt)
    {
        var s = state; if (s is not ("paused" or "panel" or "loading")) time += dt; if (s is "playing" or "panel" or "paused") { if (input.Pressed("pause")) { if (s == "playing") Pause(); else ui.Back(); } else if (input.Pressed("inventory")) Panel("inventory"); else if (input.Pressed("skills")) Panel("skills"); }
        mood?.Update(dt, foes.boss is { alive: true, active: true }); clock = Net.Client ? Net.Clock : clock + (state is "paused" or "panel" or "loading" && !Net.On ? 0 : dt); if (state is "playing" or "dead" || Net.On && state is not ("menu" or "loading") && !Cut)
        {
            bool busy = state is not ("playing" or "dead") || Versus.Frozen; if (busy) input.Mute(true); if (Live) run.time += dt; phys.Drive(clock, foes.Bodies(player.body)); rpg.Update(dt); Net.rec = Net.On; if (state != "cutscene") player.Update(dt); Net.rec = false; foes.Update(dt); if (busy) input.Mute(false); if (player.fallen) Fallen(dt); if (Net.On && !Versus.On) { world.Follow(); if (state == "dead") Wait(dt); } if (Practice.On) Practice.Update(dt); else if (Live && !Versus.On) { world.nests.Tick(dt); depths?.Tick(dt); } if (state == "playing" && !Versus.On && !Practice.On) { world.Update(dt); Objective(dt); } if (state is "timing" or "cutscene") cinema.Update(dt); Fx.Update(dt); if (state != "cutscene") player.UpdateCamera(dt); depths?.Look();
            if (deadT > 0 && (deadT -= dt) <= 0) { Lock(false); ui.Show("death"); } if (bossDead > 0 && (Live || Net.On && state == "dead") && (bossDead -= dt) <= 0) Complete();
        }
        else if (s is "timing" or "cutscene") { float speed = cinema.Update(dt); Fx.Update(dt * speed); if (state == "timing") player.UpdateCamera(dt); }
        else if (s == "menu") { if (input.Pressed("pause")) ui.Back(); float a = Mathf.Sin(time * .1f) * .3f + level.start.yaw * Mathf.Deg2Rad + 2.75f; var p = player.pos; player.Hold(dt, p + U.Dir(a)); var at = p + U.Dir(a) * 4.3f; at.y = Mathf.Max(p.y + 1.15f, phys.HeightAt(at.x, at.z) + .5f); cam.fieldOfView = 40; cam.transform.position = at; cam.transform.LookAt(p.Up(1.15f)); cam.transform.position -= cam.transform.right * (cam.aspect > 1.3f ? .95f : 0); Fx.Update(dt); }
        else if (s == "complete") { player.Hold(dt, player.pos + U.Dir(player.yaw)); Fx.Update(dt); }
        if (s is not ("paused" or "panel") || Net.On) { arena.Update(dt); depths?.Rest(dt); } sound.Update(dt); ui.Update(dt);
    }
    /** A scene that stops the world is running. */
    public static bool Cut => state == "cutscene";
    void OnApplicationFocus(bool on) { if (on && !manual && !Application.isEditor) { Cursor.lockState = CursorLockMode.None; Lock(locked); } if (!on && !manual && !Application.isEditor && !Net.On) Pause(); }
    void Objective(float dt) { if ((objT -= dt) > 0) return; objT = .5f; var b = foes.boss; int away = foes.Missing; ui.Objective(away > 0 ? $"Waiting for the whole party, {heroes.Count - away} of {heroes.Count} in the arena" : depths?.Text ?? (b is not { alive: true } && !Net.Client || run.done ? "The summit is yours" : b != null && Vector3.Distance(player.pos, b.pos) < 45 ? "Defeat " + b.name : "Climb to " + level.summit)); }
    /** Where the star on the compass points. */
    public static Vector3 Goal { get { if (depths?.Target is { } q) return q; var p = level.path; int n = 0; for (int i = 1; i < p.Length; i++) if ((p[i] - player.pos).sqrMagnitude < (p[n] - player.pos).sqrMagnitude) n = i; return n + 2 < p.Length ? p[n + 2] : level.bossPos; } }
}
