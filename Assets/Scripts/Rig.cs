// Plays the baked animation of a character: samples and blends clips on the processor and moves the bones.
using UnityEngine;
public class Rig
{
    public readonly RigData data; public readonly GameObject go; public readonly Transform root; public readonly Transform[] bones; public readonly Transform muzzle; readonly int n; readonly byte[] region; readonly bool[] flies; // region: 0 hips, 1 upper body, 2 legs; flies: wings and paws, which keep their beat in the air whatever the rest does
    static readonly System.Text.RegularExpressions.Regex Leg = new("^((l[abc][0-9]|[fh][abc]|hum|rad|met|paw)[LR]|b[a-g])$"); // legs of the hounds, the crawlers and the wolves, and the body of the Hundredfold
    public Rig(string asset, string name)
    {
        data = Resources.Load<RigData>(asset); go = new GameObject(name); root = go.transform; n = data.bones.Length; bones = new Transform[n]; region = new byte[n]; flies = System.Array.ConvertAll(data.bones, b => b.Length > 2 && b[^1] is 'L' or 'R' && (b.StartsWith("wa") || b.StartsWith("wb") || b.StartsWith("wc") || b.StartsWith("wf") || b.Length == 3 && b[0] is 'f' or 'h' && b[1] is 'a' or 'b' or 'c')); bool frost = System.Array.IndexOf(data.bones, "hips") >= 0 && System.Array.IndexOf(data.bones, "root") == 0; // the rigs of world 2 call shoulders "sh"
        for (int i = 0; i < n; i++) bones[i] = new GameObject(data.bones[i]).transform;
        for (int i = 0; i < n; i++)
        {
            int p = data.parents[i]; bones[i].SetParent(p < 0 ? root : bones[p], false); string b = data.bones[i]; region[i] = Leg.IsMatch(b) ? (byte)2 : frost ? b is "root" or "hips" ? (byte)0 : p >= 0 && region[p] == 2 || b.StartsWith("hp") || b.StartsWith("fem") || b.StartsWith("kl") || b.StartsWith("kb") || b.StartsWith("rb") ? (byte)2 : (byte)1 : b is "body" or "hips" or "pelvis" ? (byte)0 : p >= 0 && region[p] == 2 || b.StartsWith("th") || b.StartsWith("sh") && !b.StartsWith("sho") || b.StartsWith("ft") || b.StartsWith("tas") || b.StartsWith("kn") || b.StartsWith("tab") || b.StartsWith("sk") ? (byte)2 : (byte)1;
        }
        muzzle = new GameObject("muzzle").transform; muzzle.SetParent(Bone(data.muzzleBone), false); muzzle.localPosition = data.muzzle;
    }
    public Transform Bone(string name) => bones[System.Array.IndexOf(data.bones, name)];
    public float[] Pose() => new float[n * 8];
    public SkinnedMeshRenderer Skin(RigData.Part p)
    {
        var o = new GameObject(p.name); o.transform.SetParent(root, false); var r = o.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = p.mesh; r.material = p.material; r.bones = bones; r.rootBone = root; float h = data.height; r.localBounds = new Bounds(new Vector3(0, h * .5f, 0), new Vector3(h * 2.4f, h * 2.2f, h * 2.4f)); return r;
    }
    /** t counts whole clips. A looping clip wraps, others stop at their last frame. */
    public void Sample(RigData.Clip c, float t, float[] o, bool loop, float weight = 1, bool add = false)
    {
        float f = loop ? Mathf.Repeat(t, 1) * c.frames : Mathf.Clamp01(t) * (c.frames - 1); int a = (int)f, b = a + 1; f -= a; if (a >= c.frames) a = 0; if (b >= c.frames) b = loop ? 0 : a; a = c.offset + a * n * 8; b = c.offset + b * n * 8; var d = c.own ?? data.data;
        for (int i = 0; i < n * 8; i += 8)
        {
            float s = d[a + i + 3] * d[b + i + 3] + d[a + i + 4] * d[b + i + 4] + d[a + i + 5] * d[b + i + 5] + d[a + i + 6] * d[b + i + 6] < 0 ? -1 : 1, u = (1 - f) * weight, v = f * weight, w = v * s;
            if (add) { float q = 0; for (int k = 3; k < 7; k++) q += o[i + k] * (d[a + i + k] * u + d[b + i + k] * w); if (q < 0) { for (int k = 3; k < 7; k++) o[i + k] -= d[a + i + k] * u + d[b + i + k] * w; } else for (int k = 3; k < 7; k++) o[i + k] += d[a + i + k] * u + d[b + i + k] * w; o[i] += d[a + i] * u + d[b + i] * v; o[i + 1] += d[a + i + 1] * u + d[b + i + 1] * v; o[i + 2] += d[a + i + 2] * u + d[b + i + 2] * v; o[i + 7] += d[a + i + 7] * u + d[b + i + 7] * v; }
            else { for (int k = 0; k < 3; k++) o[i + k] = d[a + i + k] * u + d[b + i + k] * v; for (int k = 3; k < 7; k++) o[i + k] = d[a + i + k] * u + d[b + i + k] * w; o[i + 7] = d[a + i + 7] * u + d[b + i + 7] * v; }
        }
    }
    /** Moves pose a toward b, each part of the body by its own share. */
    public void Mix(float[] a, float[] b, float hips, float upper, float legs, float wings = 1)
    {
        for (int j = 0; j < n; j++)
        {
            float w = region[j] == 0 ? hips : region[j] == 1 ? upper : legs; if (flies[j]) w *= wings; if (w <= 0) continue; int i = j * 8; float s = a[i + 3] * b[i + 3] + a[i + 4] * b[i + 4] + a[i + 5] * b[i + 5] + a[i + 6] * b[i + 6] < 0 ? -1 : 1, l = 0;
            for (int k = 0; k < 8; k++) a[i + k] += ((k > 2 && k < 7 ? s * b[i + k] : b[i + k]) - a[i + k]) * w; for (int k = 3; k < 7; k++) l += a[i + k] * a[i + k]; l = 1 / Mathf.Sqrt(Mathf.Max(l, 1e-9f)); for (int k = 3; k < 7; k++) a[i + k] *= l;
        }
    }
    public void Mix(float[] a, float[] b, float w) => Mix(a, b, w, w, w);
    public void Apply(float[] p, Transform skip = null)
    {
        for (int i = 0, o = 0; i < n; i++, o += 8) { if (bones[i] == skip) continue; bones[i].SetLocalPositionAndRotation(new Vector3(p[o], p[o + 1], p[o + 2]), new Quaternion(p[o + 3], p[o + 4], p[o + 5], p[o + 6]).normalized); float s = p[o + 7]; bones[i].localScale = new Vector3(s, s, s); }
    }
}
