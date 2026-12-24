// The body of an enemy: idle, walking and one-shot moves, with a hit flash, a glow that follows the move and a burning dissolve.
using System; using UnityEngine;
public class FoeModel
{
    public readonly Motion motion; public readonly Rig rig; public readonly float height, radius; readonly SkinnedMeshRenderer[] skins; readonly Material[] mats; readonly RigData.Clip idle; readonly RigData.Clip[] loco; readonly float[] P, Q, prev; RigData.Clip act; string name; float t, dur = 1, prevW, since, speed, target, phase, time, flash, glow = 1, upper, rage, rageTo, gone, surge; Material fury; bool hold;
    public FoeModel(string type)
    {
        rig = new Rig("foe-" + type, type); height = rig.data.height; radius = rig.data.radius; P = rig.Pose(); Q = rig.Pose(); prev = rig.Pose(); skins = Array.ConvertAll(rig.data.parts, p => rig.Skin(p)); mats = Array.ConvertAll(skins, s => s.material); if (type == "kitsune") mats = Fur(skins[0], mats); idle = rig.data.Find("idle"); soar = rig.data.Find("air"); dive = rig.data.Find("dive"); loco = Array.FindAll(rig.data.clips, c => c.name == "loco"); time = UnityEngine.Random.value * 20; motion = new Motion(rig, false) { weight = Mathf.Clamp(2.4f / height, .55f, 1) };
    }
    /** Real fur instead of a pattern on the skin: the body is drawn once more for every layer of hair. Unity lays each further material over the same mesh. */
    static Material[] Fur(SkinnedMeshRenderer s, Material[] rest)
    {
        const int N = 30; var coat = new Material[N]; for (int i = 0; i < N; i++) { var m = coat[i] = Fx.Mat("Fur"); m.SetVector("_Hot", rest[0].GetVector("_Hot")); m.SetVector("_Hot2", rest[0].GetVector("_Hot2")); m.SetFloat("_H", i / (N - 1f)); m.renderQueue = 2001 + i; if (i > 0) foreach (var pass in new[] { "ShadowCaster", "DepthOnly", "DepthNormals" }) m.SetShaderPassEnabled(pass, false); }
        UnityEngine.Object.Destroy(rest[0]); s.sharedMaterials = coat; var b = s.localBounds; b.Expand(.5f); s.localBounds = b; var all = new Material[N + rest.Length - 1]; coat.CopyTo(all, 0); Array.Copy(rest, 1, all, N, rest.Length - 1); return all;
    }
    public Transform root => rig.root; public Transform muzzle => rig.muzzle; public bool Has(string n) => rig.data.Find(n) != null;
    public void Play(string move, float d, float late = 0) { var c = rig.data.Find(move); if (c == null) return; prevW = act != null || upper > 0 ? 1 : 0; Array.Copy(P, prev, P.Length); act = c; name = move; dur = Mathf.Max(.05f, d); t = late / dur; since = 0; hold = move == "die"; }
    public string Now => act != null ? $"{name} {t:0.00} of {dur:0.0} s" : null; // for the checks
    public void Stop() { act = null; hold = false; }
    public void Locomotion(float v) => target = v;
    public void Flash() => flash = 1;
    /** The power of a later stage on the skin of a boss: 0 none, 1 a burning rim, 2 cracks as well. */
    public void Rage(int stage, Color c) { rageTo = stage; if (stage <= 0) return; if (!fury) { fury = Fx.Mat("Rage"); fury.SetFloat("_H", height); foreach (var s in skins) { var m = s.sharedMaterials; Array.Resize(ref m, m.Length + 1); m[^1] = fury; s.sharedMaterials = m; } } fury.SetVector("_Col", c); }
    /** The last blow: all of it breaks out at once. */
    public void Surge(Color c) { Rage(Mathf.Max(2, (int)rageTo), c); surge = 1; }
    public void Dissolve(float k) { gone = k; foreach (var m in mats) m.SetFloat("_Dissolve", k); foreach (var s in skins) { s.enabled = k < .995f; s.shadowCastingMode = k < .5f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; } }
    public void Show(bool on) { if (rig.go.activeSelf != on) rig.go.SetActive(on); }
    // the winged ones: how much they fly, how much of that is a dive, and where the beat of the wings is
    RigData.Clip soar, dive; float air, plunge, beat, sink; Vector3? was; public bool Winged => soar != null;
    void Fly(float dt)
    {
        var p = root.position; float vy = was is { } w && dt > 0 ? Mathf.Clamp((p.y - w.y) / dt, -30, 30) : 0; was = p; sink = U.Damp(sink, vy, 8, dt); air = U.Damp(air, p.y > Game.phys.Ground(p.x, p.z, p.y + 1) + height * .35f ? 1 : 0, 7, dt); plunge = Mathf.Clamp01((-sink - 6) / 12); beat += dt * (1 + Mathf.Clamp(sink, -2, 6) * .056f) / soar.seconds;
        if (air < .01f) return; rig.Sample(soar, beat, Q, true, 1 - plunge); rig.Sample(dive, time / dive.seconds, Q, true, plunge, true); rig.Mix(P, Q, air);
    }
    public void Update(float dt)
    {
        time += dt; speed = U.Damp(speed, target, 10, dt); rig.Sample(idle, time / idle.seconds, P, true); float mv = U.Smooth(.05f, .6f, speed);
        if (mv > 0)
        {
            int s = 0; while (s < loco.Length - 2 && speed > loco[s + 1].speed) s++; var a = loco[s]; var b = loco[s + 1]; float k = Mathf.Clamp01((speed - a.speed) / (b.speed - a.speed)); phase = (phase + dt * speed / Mathf.Lerp(a.stride, b.stride, k)) % 1; rig.Sample(a, phase, Q, true, 1 - k); rig.Sample(b, phase, Q, true, k, true); rig.Mix(P, Q, mv);
        }
        if (Winged) Fly(dt); float g = 1; upper = 0;
        if (act != null)
        {
            t += dt / dur; since += dt; float inT = Mathf.Min(.14f, dur * .2f), k = Mathf.Clamp01(t); upper = hold ? 1 : 1 - U.Smooth(.86f, 1, k); bool runs = name == "charge" && speed > 2; if (runs) upper *= .6f; float legs = (act.full > 0 || hold) && !runs ? upper : upper * (1 - U.Smooth(.3f, 1.2f, speed)), fade = U.Smooth(0, inT, since); rig.Sample(act, k, Q, false);
            rig.Mix(P, Q, legs, upper, legs, 1 - air); if (fade < 1) rig.Mix(P, prev, (1 - fade)); if (act.glow is { Length: > 1 }) { float f = k * (act.glow.Length - 1); int i = Mathf.Min((int)f, act.glow.Length - 2); g = Mathf.Lerp(act.glow[i], act.glow[i + 1], f - i); } if (t >= 1 && !hold) act = null;
        }
        rig.Apply(P); if (rig.go.activeInHierarchy) motion.Apply(dt, act != null ? name : null, Mathf.Clamp01(t), hold, .1f); flash = Mathf.Max(0, flash - dt * 6); glow = U.Damp(glow, g, 18, dt); foreach (var m in mats) { m.SetFloat("_Flash", flash * flash); m.SetFloat("_GlowK", glow * (1 + .45f * rage)); } if (fury) { rage = Mathf.MoveTowards(rage, rageTo, dt * 1.2f); surge = Mathf.Max(0, surge - dt * .4f); fury.SetFloat("_K", Mathf.Min(1, rage) * (.8f + .2f * Mathf.Sin(time * 2.4f) + .7f * surge) * (1 - gone)); fury.SetFloat("_Cracks", Mathf.Clamp01(rage - 1)); }
    }
    public void Destroy() { if (fury) UnityEngine.Object.Destroy(fury); foreach (var m in mats) UnityEngine.Object.Destroy(m); UnityEngine.Object.Destroy(rig.go); }
}
