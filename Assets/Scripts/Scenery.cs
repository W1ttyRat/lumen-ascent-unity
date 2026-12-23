// What moves in the later worlds without ever touching anyone: floating crystals, the horror and the worms behind the sky, and a flock of loose pages.
using System; using System.Collections.Generic; using UnityEngine;
public class Scenery : MonoBehaviour
{
    public Mesh page; public Material pageMat; public Transform horror; public Material horrorMat; public List<Transform> drifts = new(), worms = new(), holes = new(); public Transform sky; Vector3[] at; Material[] wormMat, holeMat; readonly int[] cycle = { -1, -1, -1 }; readonly bool[] said = new bool[3]; int called = -1; Material strum;
    static readonly int Open = Shader.PropertyToID("_Open"), K = Shader.PropertyToID("_K"), Head = Shader.PropertyToID("_Head"), Radius = Shader.PropertyToID("_Radius");
    /** Sorts an imported part by what it is. */
    public void Place(GameObject g, Material m)
    {
        if (m.IsKeywordEnabled("_HORROR")) { horror = g.transform; horrorMat = m; } else if (m.IsKeywordEnabled("_WORM")) worms.Add(g.transform); else if (m.IsKeywordEnabled("_HOLE")) holes.Add(g.transform); else if (m.IsKeywordEnabled("_STRUM")) sky = g.transform; else if (g.name == "mover") drifts.Add(g.transform);
    }
    // wormhole out, two points that bend the way, wormhole in
    static readonly Vector3[][] Paths = { P(34, -6, 66, 20, 34, 62, -2, 36, 30, -8, 8, 6), P(-68, 18, 62, -84, 52, 52, -94, 40, 0, -76, 14, -12), P(-6, 40, -76, 0, 78, -88, 46, 62, -88, 52, 20, -64), P(74, 28, -34, 98, 72, -32, 104, 92, 26, 82, 58, 38), P(24, 32, 34, 18, -10, 38, -22, -14, 26, -20, 20, 8), P(-44, 58, -44, -24, 102, -52, 28, 112, -48, 44, 72, -44) };
    static Vector3[] P(params float[] f) { var o = new Vector3[4]; for (int i = 0; i < 4; i++) o[i] = new Vector3(-f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return o; }
    static Vector3 Along(Vector3[] p, float t) { float s = 1 - t; return p[0] * (s * s * s) + p[1] * (3 * s * s * t) + p[2] * (3 * s * t * t) + p[3] * (t * t * t); }
    static float Ramp(float x) => Mathf.SmoothStep(0, 1, x);
    void Start()
    {
        at = drifts.ConvertAll(d => d.position).ToArray(); wormMat = worms.ConvertAll(w => w.GetComponent<Renderer>().material).ToArray(); holeMat = holes.ConvertAll(h => h.GetComponent<Renderer>().material).ToArray(); if (horror) horrorMat = horror.GetComponent<Renderer>().material; if (sky) strum = sky.GetComponent<Renderer>().material;
        foreach (var t in worms) t.GetComponent<MeshRenderer>().localBounds = new Bounds(Vector3.zero, Vector3.one * 600); if (page) { var r = new System.Random(9); float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); for (int i = 0; i < 170; i++) pages.Add((R(0, 6.28f), R(15, 60), R(-6, 58), R(.03f, .12f) * (i % 2 == 0 ? 1 : -1), R(0, 6.28f))); }
    }
    readonly List<(float a, float d, float y, float w, float s)> pages = new(); readonly Matrix4x4[] pose = new Matrix4x4[170];
    /** The boss of the abyss plucks her web: every second slice lights up. */
    public void Pluck(float yaw) { if (!strum) return; strum.SetFloat("_Slice", yaw); strum.SetFloat(K, 1); }
    void Update()
    {
        float t = Time.time; bool heard = Game.state == "playing" && Game.player != null; for (int i = 0; i < drifts.Count; i++) { bool cap = drifts.Count == 1; drifts[i].SetPositionAndRotation(at[i].Up(Mathf.Sin(t * (cap ? .6f : .5f) + i) * .5f), Quaternion.Euler(0, -t * (cap ? .18f : .3f + i % 5 * .1f) * Mathf.Rad2Deg, 0)); }
        if (strum) strum.SetFloat(K, Mathf.Max(0, strum.GetFloat(K) - Time.deltaTime * 2.2f));
        if (horror)
        {
            // one round takes about four and a half minutes; twice a minute it turns, looks straight at the islands and opens its mouth
            float a = 2.45f + t * .0233f, s = (t + 14) % 31, call = Ramp(s / 4) * (1 - Ramp((s - 11) / 5)), open = Ramp((s - 3.4f) / 1.6f) * (1 - Ramp((s - 9.5f) / 2)), y = a + Mathf.PI / 2 + .8f + .25f * Mathf.Sin(t * .07f) + call * (Mathf.PI / 2 - .8f - .25f * Mathf.Sin(t * .07f)); horrorMat.SetFloat(Open, open * (.9f + .1f * Mathf.Sin(t * 19)) + .06f + .05f * Mathf.Sin(t * .8f));
            horror.SetPositionAndRotation(new Vector3(-Mathf.Sin(a) * 560, 215 + 45 * Mathf.Sin(a * 2 + 1), Mathf.Cos(a) * 560), Quaternion.Euler(0, -y * Mathf.Rad2Deg, 0) * Quaternion.Euler(3.4f * Mathf.Sin(t * .11f), 0, 0) * Quaternion.Euler(0, 0, -5.7f * Mathf.Sin(t * .09f)));
            int n = Mathf.FloorToInt((t + 10.6f) / 31); if (n != called && called >= 0 && heard) { var p = Game.player.pos; Game.sound.Play("horror_call", 1, p + (horror.position - p).normalized * 30); Fx.Shake(.16f, 3.5f); } called = n;
        }
        for (int i = 0; i < worms.Count; i++)
        {
            const float Life = 17; float f = t / (Life + 2.5f) + i / 3f; int c = Mathf.FloorToInt(f); float s = (f - c) * (Life + 2.5f); float k(float a, float b) => Mathf.Clamp01((s - a) / (b - a)); var p = Paths[(c * 3 + i) % Paths.Length]; float r = 2.6f + (c * 7 + i * 3) % 5 * .4f; var m = wormMat[i];
            if (cycle[i] != c) { cycle[i] = c; said[i] = s > 2; for (int q = 0; q < 4; q++) m.SetVector("_P" + q, p[q]); m.SetFloat(Radius, r); for (int e = 0; e < 2; e++) { var h = holes[i * 2 + e]; h.position = p[e * 3]; h.rotation = Quaternion.LookRotation(Along(p, e == 0 ? .02f : .98f) - p[e * 3]); } }
            m.SetFloat(Head, k(1.4f, Life - 1) * 1.561f); worms[i].gameObject.SetActive(s > 1.4f && s < Life - 1); for (int e = 0; e < 2; e++) { float o = e == 0 ? k(0, 1.4f) * (1 - k(Life * .55f, Life * .55f + 1.5f)) : k(Life * .4f, Life * .4f + 1.4f) * (1 - k(Life - 1, Life + .6f)); var h = holes[i * 2 + e]; h.gameObject.SetActive(o > 0); h.localScale = Vector3.one * (r * 3 * (.05f + .95f * o)); holeMat[i * 2 + e].SetFloat(K, o); }
            if (!said[i] && s > 1.6f) { said[i] = true; float d = heard ? Vector3.Distance(p[0], Game.player.pos) : 999; if (d < 95) { Game.sound.Play("worm_hole", 1, p[0]); Game.sound.Play("worm_call", 1, p[0]); if (d < 45) Fx.Shake(.12f, 1.4f); } }
        }
        if (page) { for (int i = 0; i < pages.Count; i++) { var (a, d, y, w, s) = pages[i]; float b = a + t * w; pose[i] = Matrix4x4.TRS(new Vector3(Mathf.Sin(b) * d, y + Mathf.Sin(t * .7f + s) * 1.4f, Mathf.Cos(b) * d), Quaternion.Euler((t * .6f + s) * 57, b * 57, Mathf.Sin(t * 1.3f + s) * 57), Vector3.one); } for (int i = 0; i < pages.Count; i++) Graphics.RenderMesh(new RenderParams(pageMat) { shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = true }, page, 0, pose[i]); }
    }
}
