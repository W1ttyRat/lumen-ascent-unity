// Checks that everything to be picked up lies on something the player can see: measures from each chest, potion, sack and errand mark down to the drawn ground. Run: Tools/unity.sh Lying.Run
using System.Collections.Generic; using System.Linq; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class Lying
{
    public static void Run()
    {
        int bad = 0; foreach (var s in EditorBuildSettings.scenes)
        {
            EditorSceneManager.OpenScene(s.path); var l = Object.FindFirstObjectByType<Game>().levelData; var ph = new Phys(l); var at = new List<(string n, Vector3 p)>(); void Add(string n, IEnumerable<Vector3> ps) { int i = 0; foreach (var p in ps) at.Add((n + i++, p)); }
            Add("chest", l.chests.Select(c => c.pos)); Add("potion", l.potions); Add("sack", l.loot); Add("beacon", l.checkpoints.Select(c => c.pos)); Add("mark", l.petals); Add("merchant", new[] { l.merchant.pos }); if (l.hermit.y > l.killY) Add("hermit", new[] { l.hermit, l.hermitNear });
            var top = new float[at.Count, 5]; for (int i = 0; i < at.Count; i++) for (int k = 0; k < 5; k++) top[i, k] = -999;
            void Mesh(Mesh m, Matrix4x4 x, Bounds b)
            {
                var near = Enumerable.Range(0, at.Count).Where(i => at[i].p.x > b.min.x - .3f && at[i].p.x < b.max.x + .3f && at[i].p.z > b.min.z - .3f && at[i].p.z < b.max.z + .3f && b.min.y < at[i].p.y + .6f).ToArray(); if (near.Length == 0) return;
                var v = m.vertices.Select(p => x.MultiplyPoint3x4(p)).ToArray(); var t = m.triangles; for (int q = 0; q < t.Length; q += 3) { var A = v[t[q]]; var B = v[t[q + 1]]; var C = v[t[q + 2]]; foreach (int i in near) for (int k = 0; k < 5; k++)
                {
                    var p = at[i].p + (k == 0 ? Vector3.zero : new Vector3(k == 1 ? .25f : k == 2 ? -.25f : 0, 0, k == 3 ? .25f : k == 4 ? -.25f : 0)); if (p.x < Mathf.Min(A.x, B.x, C.x) || p.x > Mathf.Max(A.x, B.x, C.x) || p.z < Mathf.Min(A.z, B.z, C.z) || p.z > Mathf.Max(A.z, B.z, C.z)) continue;
                    float d = (B.z - C.z) * (A.x - C.x) + (C.x - B.x) * (A.z - C.z); if (Mathf.Abs(d) < 1e-7f) continue; float a = ((B.z - C.z) * (p.x - C.x) + (C.x - B.x) * (p.z - C.z)) / d, c = ((C.z - A.z) * (p.x - C.x) + (A.x - C.x) * (p.z - C.z)) / d; if (a < 0 || c < 0 || a + c > 1) continue; float y = a * A.y + c * B.y + (1 - a - c) * C.y; if (y < p.y + .6f && y > top[i, k]) top[i, k] = y;
                } }
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.name != "mover" && r.GetComponent<MeshFilter>() is { sharedMesh: { } m }) Mesh(m, r.localToWorldMatrix, r.bounds);
            foreach (var f in Object.FindObjectsByType<InstanceField>(FindObjectsSortMode.None)) foreach (var k in f.kinds) { if (k.name.StartsWith("far") || k.name.StartsWith("tree")) continue; var v = k.data.values; for (int i = 0; i < v.Length; i += 20) { var x = new Matrix4x4(); for (int c = 0; c < 16; c++) x[c] = v[i + c]; var o = (Vector3)x.GetColumn(3); if (at.Any(q => (q.p - o).sqrMagnitude < 36)) Mesh(k.near, x, new Bounds(o, Vector3.one * 12)); } }
            for (int i = 0; i < at.Count; i++) { float best = Enumerable.Range(0, 5).Max(k => top[i, k]), gap = at[i].p.y - best, g = at[i].p.y - ph.Ground(at[i].p.x, at[i].p.z, at[i].p.y + .6f); bool moving = l.movers != null && l.movers.Any(m => m.track.Any(t => (t - at[i].p).sqrMagnitude < 9)); if (gap < .16f && gap > -.35f || moving) continue; bad++; Debug.Log($"LUMEN world {l.world} {at[i].n} at {at[i].p:0.00}: {gap:0.00} above what is drawn (centre {at[i].p.y - top[i, 0]:0.00}), {g:0.00} above the floor it stands on"); }
            Debug.Log($"LUMEN world {l.world}: {at.Count} things measured");
        }
        Debug.Log($"LUMEN DONE, {bad} not on the ground");
    }
}
