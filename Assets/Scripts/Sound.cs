// Sound: finds a free voice for every effect, crossfades calm and fighting music, loops the boss theme without a gap and keeps the air of each world alive.
using System.Collections.Generic; using UnityEngine;
public class Sound
{
    const double LoopFrom = 7.619, LoopTo = 45.714; readonly Dictionary<string, List<AudioClip>> clips = new(); readonly Dictionary<string, float> last = new(); readonly Dictionary<string, int> turn = new(); readonly AudioSource[] voices = new AudioSource[28]; readonly AudioSource calm, fight, bed; readonly string theme = Game.level.music; readonly AudioSource[] boss = new AudioSource[2]; readonly Transform root = new GameObject("Sound").transform;
    string track; float heat, forest, bossVol, sfx = 1, music = 1, growl = 3, beat, bird = 2, leaf = 8, duck = 1; double nextLoop; int side;
    public Sound()
    {
        foreach (var c in Resources.LoadAll<AudioClip>("Audio")) { int i = c.name.LastIndexOf('_'); var k = c.name[..i]; if (!clips.TryGetValue(k, out var l)) clips[k] = l = new(); l.Add(c); }
        for (int i = 0; i < voices.Length; i++) { var s = voices[i] = Src("voice"); s.minDistance = 5; s.maxDistance = 70; s.dopplerLevel = 0; } calm = Src("calm", "music_" + theme, 0); fight = Src("fight", "music_" + theme, 1); bed = Src("bed", "bed_" + theme switch { "desert" => "forest", "silk" or "astral" => "frost", _ => theme }, 0); calm.loop = fight.loop = bed.loop = true; for (int i = 0; i < 2; i++) boss[i] = Src("boss", "music_boss", 0); double t = AudioSettings.dspTime + .3; calm.PlayScheduled(t); fight.PlayScheduled(t); bed.PlayScheduled(t);
    }
    AudioSource Src(string name, string clip = null, int i = 0) { var s = new GameObject(name).AddComponent<AudioSource>(); s.transform.SetParent(root); s.playOnAwake = false; s.volume = 0; if (clip != null && clips.TryGetValue(clip, out var l) && l.Count > i) s.clip = l[i]; return s; }
    public void Volumes() { var s = Game.settings; float C(float v) => Mathf.Pow(v, 1.6f); AudioListener.volume = C(s.master); sfx = C(s.sfx); music = C(s.music); }
    public void Play(string name, float volume = 1, Vector3? pos = null, float rate = 1)
    { if (Net.rec) Net.Sound(name, volume, pos, rate);
        if (!clips.TryGetValue(name, out var l)) { if (Application.isEditor) Debug.LogWarning("no sound " + name); return; } float now = Time.unscaledTime; if (last.TryGetValue(name, out float t) && now - t < .04f && !Game.manual) return; last[name] = now; AudioSource v = null; foreach (var s in voices) { if (!s.isPlaying) { v = s; break; } if (v == null || s.time > v.time) v = s; }
        int i = l.Count > 1 ? turn[name] = (turn.GetValueOrDefault(name) + Random.Range(1, l.Count)) % l.Count : 0; v.clip = l[i]; v.volume = volume * sfx; v.pitch = rate * (name.StartsWith("ui") || name.StartsWith("loot") || name is "levelup" or "checkpoint" ? 1 : Random.Range(.95f, 1.05f)); v.spatialBlend = pos != null ? .92f : 0; v.transform.position = pos ?? Vector3.zero; v.Play();
    }
    public void Step(string surface) { var k = "step_" + surface; Play(clips.ContainsKey(k) ? k : "step_stone", .55f); }
    public void Heat(float k) => heat = Mathf.Min(1, Mathf.Max(heat, .3f) + k); public void Phase() => heat = 1;
    public void Music(string name) { if (track == name) return; track = name; if (name != "boss") return; double t = AudioSettings.dspTime + .1; foreach (var b in boss) b.Stop(); side = 0; boss[0].time = 0; boss[0].PlayScheduled(t); boss[0].SetScheduledEndTime(nextLoop = t + LoopTo); }
    public void Update(float dt)
    {
        var g = Game.state; duck = U.Damp(duck, g is "paused" or "panel" ? .45f : 1, 5, dt); heat = Mathf.Max(0, heat - .07f * dt); bool near = false; foreach (var e in Game.foes.list) if (e.alive && !e.isBoss && e.state is "chase" or "circle" or "attack" or "recover" or "stagger") { near = true; break; } if (near) heat = Mathf.Max(heat, .3f); bool f = track == theme;
        forest = U.Damp(forest, f ? 1 : 0, 1.5f, dt); bossVol = U.Damp(bossVol, track == "boss" ? 1 : 0, 2, dt); float h = Mathf.SmoothStep(0, 1, heat * 1.6f), m = music * duck; calm.volume = m * forest * Mathf.Cos(h * Mathf.PI / 2) * .8f; fight.volume = m * forest * Mathf.Sin(h * Mathf.PI / 2) * .9f; bed.volume = sfx * .5f * duck; foreach (var b in boss) b.volume = m * bossVol * (.8f + .2f * heat);
        if (track == "boss" && AudioSettings.dspTime > nextLoop - 1) { side ^= 1; var b = boss[side]; b.time = (float)LoopFrom; b.PlayScheduled(nextLoop); nextLoop += LoopTo - LoopFrom; b.SetScheduledEndTime(nextLoop); }
        if (g is "paused" or "panel") return; var c = Game.cam.transform.position; Vector3 Around(float d, float up) => c + U.Dir(Random.value * U.Tau) * d + Vector3.up * up; if (theme == "abyss") { if ((bird -= dt) <= 0) { bird = Random.Range(3.5f, 9.5f); if (U.Chance(.6f)) Play("amb_whisper", Random.Range(.5f, .9f), Around(Random.Range(5, 10), 1), Random.Range(.7f, 1)); else Play("amb_groan", .9f, Around(20, -6)); } } else if (theme is "frost" or "ember") { if ((bird -= dt) <= 0) { bird = Random.Range(4f, 11); Play(theme == "frost" ? "amb_ice" : "amb_lava", Random.Range(.3f, .6f), Around(Random.Range(8, 20), 2)); } if (theme == "frost" && (leaf -= dt) <= 0) { leaf = Random.Range(25f, 60); Play("howl", .35f, Around(45, 5)); } } else if (theme == "forest") { if ((bird -= dt) <= 0) { bird = Random.Range(.8f, 5.3f); Play("amb_bird", Random.Range(.25f, .6f), Around(Random.Range(8, 20), 5)); } if ((leaf -= dt) <= 0) { leaf = Random.Range(6f, 15); Play("amb_leaves", .5f, Around(10, 4)); } } if (g != "playing") return;
        if ((growl -= dt) <= 0) { growl = Random.Range(2.5f, 6.5f); var l = Game.foes.list.FindAll(e => e.alive && !e.hidden && !e.isBoss && e.rival == null && !e.type.StartsWith("mimic") && Vector3.Distance(e.pos, Game.player.pos) < 22); if (l.Count > 0) { var e = l[Random.Range(0, l.Count)]; Play(e.def.growl, .6f, e.Mid); } }
        if (Game.player.hp < Game.player.maxHp * .25f && (beat -= dt) <= 0) { beat = .95f; Play("heartbeat", .8f); }
    }
}
