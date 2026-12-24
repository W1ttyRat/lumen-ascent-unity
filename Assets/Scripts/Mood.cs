// The picture has two looks: a bold glow while climbing, and a darker, warmer, cinematic one while a boss fights. Both are relative to what each world sets for itself.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public class Mood
{
    readonly Stage s; readonly float sun0, hemi0, env0, rays0; float sun, hemi, env, rays; readonly float bloom, threshold, contrast, saturation, vignette; readonly Color warm; readonly ColorAdjustments grade; readonly Bloom glow; readonly Vignette edge; readonly SplitToning tone; float boss, shown = -1;
    public Mood(Stage stage, VolumeProfile p)
    {
        T Get<T>() where T : VolumeComponent => p.TryGet(out T x) ? x : p.Add<T>(true); s = stage; grade = Get<ColorAdjustments>(); glow = Get<Bloom>(); edge = Get<Vignette>(); tone = Get<SplitToning>(); foreach (var c in new VolumeParameter[] { grade.contrast, grade.saturation, glow.intensity, glow.threshold, edge.intensity, tone.shadows, tone.highlights }) c.overrideState = true;
        sun = sun0 = s.sun.intensity; warm = s.sun.color; hemi = hemi0 = s.hemi; env = env0 = s.env; rays = rays0 = s.rays; bloom = glow.intensity.value; threshold = glow.threshold.value; contrast = grade.contrast.value; saturation = grade.saturation.value; vignette = edge.intensity.value; Update(0, false);
    }
    /** Another place, with a part of the light of the world above. */
    public void Base(float sunK, float hemiK, float envK, float raysK) { sun = sun0 * sunK; hemi = hemi0 * hemiK; env = env0 * envK; rays = rays0 * raysK; shown = -1; Update(0, false); }
    public void Update(float dt, bool fight)
    {
        boss = Mathf.MoveTowards(boss, fight ? 1 : 0, dt / 2); if (boss == shown) return; shown = boss; float k = U.Smooth(0, 1, boss); float L(float a, float b) => Mathf.Lerp(a, b, k); // k: 0 the glow, 1 the boss fight
        s.sun.intensity = sun * L(1.15f, 1.5f); s.sun.color = warm * Color.Lerp(Color.white, new Color(1, .86f, .68f), k); s.hemi = hemi * L(.8f, .6f); s.env = env * L(1, .75f); s.rays = rays * L(1.8f, 1.5f); s.Ambient(); Shader.SetGlobalFloat("_AoMore", L(0, .8f));
        glow.intensity.value = L(bloom * 2 + .3f, bloom); glow.threshold.value = L(.85f, threshold); grade.saturation.value = saturation + L(22, -4); grade.contrast.value = contrast + L(10, 16); edge.intensity.value = L(vignette, .32f); tone.shadows.value = Color.Lerp(new Color(.42f, .4f, .62f), new Color(.36f, .47f, .56f), k); tone.highlights.value = Color.Lerp(new Color(.55f, .53f, .45f), new Color(.6f, .52f, .42f), k);
    }
}
