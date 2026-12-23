// The hero's cape: a small cloth simulation that hangs from the shoulders and slides over the body.
using UnityEngine;
public class Cape
{
    const int NX = 11, NY = 15, RX = 25, RY = 37; const float Len = 1.13f; public readonly GameObject go; public readonly MeshRenderer mesh; readonly Mesh m; readonly Rig rig; readonly Transform chest; readonly Vector3[] p = new Vector3[NX * NY], o = new Vector3[NX * NY], pin = new Vector3[NX], tmp = new Vector3[RX * NY], pos = new Vector3[RX * RY], nor = new Vector3[RX * RY]; readonly (int a, int b, int c, int d, Vector4 w)[] wx = Weights(NX, RX), wy = Weights(NY, RY);
    readonly (Transform b, Vector3 l, float r)[] cols; readonly Vector3[] ball; bool first = true; float t, acc; Vector3 last;
    public Cape(RigData.Part part, Rig r)
    {
        rig = r; chest = r.Bone("chest"); go = new GameObject("Cape"); m = Object.Instantiate(part.mesh); m.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = m; mesh = go.AddComponent<MeshRenderer>(); mesh.material = part.material; go.transform.SetParent(r.root, false);
        for (int i = 0; i < NX; i++) { float u = i / (NX - 1f) * 2 - 1, a = u * 1.38f; pin[i] = new Vector3(-.192f * Mathf.Sin(a) * (.9f + .1f * Mathf.Abs(u)), .212f + .012f * Mathf.Abs(u) - .02f * Mathf.Exp(-u * u / .16f), -.128f * Mathf.Cos(a) - .022f - .017f * Mathf.Cos(u * 13.5f) * (1 - u * u * .6f)); }
        var c = new System.Collections.Generic.List<(Transform, Vector3, float)>(); void B(string b, float x, float y, float z, float q) => c.Add((r.Bone(b), new Vector3(x, y, z), q));
        B("hips", 0, -.03f, -.07f, .15f); B("hips", 0, 0, 0, .158f); B("hips", .07f, .02f, -.01f, .145f); B("hips", -.07f, .02f, -.01f, .145f); B("spine", 0, .07f, 0, .142f); B("chest", .07f, .05f, 0, .15f); B("chest", -.07f, .05f, 0, .15f); B("chest", 0, .12f, 0, .158f);
        foreach (var q in "LR") { B("th" + q, 0, -.1f, 0, .125f); B("th" + q, 0, -.22f, 0, .115f); B("th" + q, 0, -.34f, 0, .1f); B("kn" + q, 0, 0, 0, .1f); B("kn" + q, 0, -.13f, -.015f, .095f); B("kn" + q, 0, -.27f, 0, .08f); B("tas" + q, 0, -.07f, -.075f, .12f); B("paul" + q, 0, -.02f, 0, .115f); B("arm" + q, 0, -.15f, 0, .085f); B("el" + q, 0, 0, 0, .08f); B("el" + q, 0, -.14f, 0, .065f); }
        cols = c.ToArray(); ball = new Vector3[cols.Length];
    }
    static (int, int, int, int, Vector4)[] Weights(int n, int r)
    {
        var a = new (int, int, int, int, Vector4)[r]; for (int i = 0; i < r; i++) { float x = i / (r - 1f) * (n - 1); int k = Mathf.Min(n - 2, (int)x); float t = x - k; a[i] = (Mathf.Max(0, k - 1), k, k + 1, Mathf.Min(n - 1, k + 2), new Vector4(-.5f * t * t * t + t * t - .5f * t, 1.5f * t * t * t - 2.5f * t * t + 1, -1.5f * t * t * t + 2 * t * t + .5f * t, .5f * t * t * t - .5f * t * t)); } return a;
    }
    public void Reset() => first = true;
    void Link(int a, int b, float len, float soft) { var d = p[b] - p[a]; float l = Mathf.Max(d.magnitude, 1e-6f), f = (l - len) / l * soft; if (a < NX) p[b] -= d * f; else { p[a] += d * (f * .5f); p[b] -= d * (f * .5f); } }
    public void Update(float dt)
    {
        var rp = rig.root.position; if ((rp - last).sqrMagnitude > 4) first = true; last = rp; const float h = 1 / 60f; float floor = rp.y + .025f, dy = Len / (NY - 1);
        if (first) { for (int j = 0; j < NY; j++) for (int i = 0; i < NX; i++) { float k = j / (NY - 1f); var a = pin[i]; var q = chest.TransformPoint(new Vector3(a.x * (1 + .85f * k), a.y, a.z - .02f * Mathf.Sin(i * 2.3f) * k - .1f * U.Smooth(0, .35f, k) - .1f * k)); q.y -= k * Len * .97f; p[j * NX + i] = o[j * NX + i] = q; } first = false; acc = .034f; }
        acc = Mathf.Min(acc + dt, .05f); for (int i = 0; i < ball.Length; i++) ball[i] = cols[i].b.TransformPoint(cols[i].l); Vector3 back = -rig.root.forward;
        for (int it = 0; it < 3 && acc >= h; it++)
        {
            acc -= h; t += h; float g = .5f + .5f * Mathf.Sin(t * .7f) * Mathf.Sin(t * 1.9f + 1);
            for (int j = 1; j < NY; j++) for (int i = 0; i < NX; i++) { int k = j * NX + i; float q = j / (float)NY, wave = (Mathf.Sin(t * 2.6f + i * .75f + j * .5f) + .6f * Mathf.Sin(t * 4.3f - i * .9f + j * .35f)) * (.5f + g) * 1.1f * q, push = .9f + g * 1.3f + wave; var x = p[k]; var d = (x - o[k]) * .972f; d = new Vector3(Mathf.Clamp(d.x, -.3f, .3f), Mathf.Clamp(d.y, -.3f, .3f), Mathf.Clamp(d.z, -.3f, .3f)); p[k] = x + d + new Vector3(back.x * push, -9.5f, back.z * push) * (h * h); o[k] = x; }
            for (int i = 0; i < NX; i++) p[i] = o[i] = chest.TransformPoint(pin[i]);
            for (int n = 0; n < 5; n++)
            {
                for (int j = 1; j < NY; j++) { float w = .056f * (1 + 1.05f * j / NY), dg = Mathf.Sqrt(w * w + dy * dy); for (int i = 0; i < NX; i++) { int k = j * NX + i; Link(k - NX, k, dy, 1); if (i > 0) { Link(k - 1, k, w, .6f); Link(k - NX - 1, k, dg, .25f); Link(k - NX, k - 1, dg, .25f); } if (j > 1) Link(k - 2 * NX, k, dy * 2, .12f); } }
                if (n is 2 or 4) for (int k = NX; k < p.Length; k++) { var x = p[k]; for (int c = 0; c < ball.Length; c++) { var d = x - ball[c]; float l = d.sqrMagnitude, r = cols[c].r; if (l < r * r) x = ball[c] + d * (r / Mathf.Max(Mathf.Sqrt(l), 1e-6f)); } if (x.y < floor) x.y = floor; p[k] = x; }
            }
        }
        for (int j = 0; j < NY; j++) for (int i = 0; i < RX; i++) { var w = wx[i]; int k = j * NX; tmp[j * RX + i] = p[k + w.a] * w.w.x + p[k + w.b] * w.w.y + p[k + w.c] * w.w.z + p[k + w.d] * w.w.w; }
        var inv = go.transform.worldToLocalMatrix; for (int j = 0; j < RY; j++) { var w = wy[j]; for (int i = 0; i < RX; i++) pos[j * RX + i] = inv.MultiplyPoint3x4(tmp[w.a * RX + i] * w.w.x + tmp[w.b * RX + i] * w.w.y + tmp[w.c * RX + i] * w.w.z + tmp[w.d * RX + i] * w.w.w); }
        for (int j = 0; j < RY; j++) for (int i = 0; i < RX; i++) { var a = pos[j * RX + Mathf.Min(RX - 1, i + 1)] - pos[j * RX + Mathf.Max(0, i - 1)]; var b = pos[Mathf.Min(RY - 1, j + 1) * RX + i] - pos[Mathf.Max(0, j - 1) * RX + i]; nor[j * RX + i] = Vector3.Cross(a, b).normalized; }
        m.SetVertices(pos); m.SetNormals(nor); m.bounds = new Bounds(Vector3.up, Vector3.one * 5);
    }
}
