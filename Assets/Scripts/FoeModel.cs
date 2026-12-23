// The body of an enemy: idle, walking and one-shot moves, with a hit flash, a glow that follows the move and a burning dissolve.
using System; using UnityEngine;
public class FoeModel
{
    public readonly Motion motion; public readonly Rig rig; public readonly float height, radius; readonly SkinnedMeshRenderer[] skins; readonly Material[] mats; readonly RigData.Clip idle; readonly RigData.Clip[] loco; readonly float[] P, Q, prev; RigData.Clip act; string name; float t, dur = 1, prevW, since, speed, target, phase, time, flash, glow = 1, upper; bool hold;
    public FoeModel(string type)
    {
        rig = new Rig("foe-" + type, type); height = rig.data.height; radius = rig.data.radius; P = rig.Pose(); Q = rig.Pose(); prev = rig.Pose(); skins = Array.ConvertAll(rig.data.parts, p => rig.Skin(p)); mats = Array.ConvertAll(skins, s => s.material); idle = rig.data.Find("idle"); loco = Array.FindAll(rig.data.clips, c => c.name == "loco"); time = UnityEngine.Random.value * 20; motion = new Motion(rig, false) { weight = Mathf.Clamp(2.4f / height, .55f, 1) };
    }
    public Transform root => rig.root; public Transform muzzle => rig.muzzle; public bool Has(string n) => rig.data.Find(n) != null;
    public void Play(string move, float d, float late = 0) { var c = rig.data.Find(move); if (c == null) return; prevW = act != null || upper > 0 ? 1 : 0; Array.Copy(P, prev, P.Length); act = c; name = move; dur = Mathf.Max(.05f, d); t = late / dur; since = 0; hold = move == "die"; }
    public string Now => act != null ? $"{name} {t:0.00} of {dur:0.0} s" : null; // for the checks
    public void Stop() { act = null; hold = false; }
    public void Locomotion(float v) => target = v;
    public void Flash() => flash = 1;
    public void Dissolve(float k) { foreach (var m in mats) m.SetFloat("_Dissolve", k); foreach (var s in skins) { s.enabled = k < .995f; s.shadowCastingMode = k < .5f ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; } }
    public void Show(bool on) { if (rig.go.activeSelf != on) rig.go.SetActive(on); }
    public void Update(float dt)
    {
        time += dt; speed = U.Damp(speed, target, 10, dt); rig.Sample(idle, time / idle.seconds, P, true); float mv = U.Smooth(.05f, .6f, speed);
        if (mv > 0)
        {
            int s = 0; while (s < loco.Length - 2 && speed > loco[s + 1].speed) s++; var a = loco[s]; var b = loco[s + 1]; float k = Mathf.Clamp01((speed - a.speed) / (b.speed - a.speed)); phase = (phase + dt * speed / Mathf.Lerp(a.stride, b.stride, k)) % 1; rig.Sample(a, phase, Q, true, 1 - k); rig.Sample(b, phase, Q, true, k, true); rig.Mix(P, Q, mv);
        }
        float g = 1; upper = 0;
        if (act != null)
        {
            t += dt / dur; since += dt; float inT = Mathf.Min(.14f, dur * .2f), k = Mathf.Clamp01(t); upper = hold ? 1 : 1 - U.Smooth(.86f, 1, k); float legs = act.full > 0 || hold ? upper : upper * (1 - U.Smooth(.3f, 1.2f, speed)), fade = U.Smooth(0, inT, since); rig.Sample(act, k, Q, false);
            rig.Mix(P, Q, legs, upper, legs); if (fade < 1) rig.Mix(P, prev, (1 - fade)); if (act.glow is { Length: > 1 }) { float f = k * (act.glow.Length - 1); int i = Mathf.Min((int)f, act.glow.Length - 2); g = Mathf.Lerp(act.glow[i], act.glow[i + 1], f - i); } if (t >= 1 && !hold) act = null;
        }
        rig.Apply(P); if (rig.go.activeInHierarchy) motion.Apply(dt, act != null ? name : null, Mathf.Clamp01(t), hold, .1f); flash = Mathf.Max(0, flash - dt * 6); glow = U.Damp(glow, g, 18, dt); foreach (var m in mats) { m.SetFloat("_Flash", flash * flash); m.SetFloat("_GlowK", glow); }
    }
    public void Destroy() { foreach (var m in mats) UnityEngine.Object.Destroy(m); UnityEngine.Object.Destroy(rig.go); }
}
