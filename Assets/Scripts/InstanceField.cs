// Draws thousands of copies of a few meshes (trees, grass, stones) from one GPU buffer per kind, split into chunks that are culled by distance.
using System.Collections.Generic; using System.Runtime.InteropServices; using UnityEngine; using UnityEngine.Rendering;

[ExecuteAlways] public class InstanceField : MonoBehaviour
{
    [System.Serializable] public class Kind { public string name; public Mesh near, mid; public Material[] materials; public InstanceData data; public bool cast; public float range, chunk = 34, shadowRange = 90; }
    public Kind[] kinds;
    [StructLayout(LayoutKind.Sequential)] struct Inst { public Matrix4x4 m; public Vector4 c; }
    class Chunk { public Bounds bounds; public int start, count; public MaterialPropertyBlock block; }
    class Live { public Kind k; public GraphicsBuffer buffer; public List<Chunk> chunks = new(); }
    readonly List<Live> live = new(); static readonly int Buf = Shader.PropertyToID("_Inst"), Base = Shader.PropertyToID("_InstBase");
    const float TreeSwap = 31;

    void OnEnable() { if (kinds == null) return; foreach (var k in kinds) if (k.data && k.near) live.Add(Build(k)); }
    void OnDisable() { foreach (var l in live) l.buffer.Dispose(); live.Clear(); }

    static Live Build(Kind k)
    {
        var f = k.data.values; int n = f.Length / 20; var cells = new Dictionary<Vector2Int, List<Inst>>();
        for (int i = 0; i < n; i++)
        {
            var q = new Inst(); int o = i * 20; for (int j = 0; j < 16; j++) q.m[j] = f[o + j]; q.c = new Vector4(f[o + 16], f[o + 17], f[o + 18], 1);
            var key = new Vector2Int(Mathf.FloorToInt(q.m.m03 / k.chunk), Mathf.FloorToInt(q.m.m23 / k.chunk)); if (!cells.TryGetValue(key, out var list)) cells[key] = list = new(); list.Add(q);
        }
        var all = new List<Inst>(n); var r = new Live { k = k, buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, n, Marshal.SizeOf<Inst>()) };
        foreach (var list in cells.Values)
        {
            var c = new Chunk { start = all.Count, count = list.Count, block = new MaterialPropertyBlock() }; bool first = true;
            foreach (var q in list) { float s = Mathf.Max(q.m.GetColumn(0).magnitude, q.m.GetColumn(1).magnitude, q.m.GetColumn(2).magnitude); var b = new Bounds(q.m.MultiplyPoint3x4(k.near.bounds.center), Vector3.one * (k.near.bounds.size.magnitude * s + 1)); if (first) { c.bounds = b; first = false; } else c.bounds.Encapsulate(b); }
            c.block.SetBuffer(Buf, r.buffer); c.block.SetInteger(Base, c.start); all.AddRange(list); r.chunks.Add(c);
        }
        r.buffer.SetData(all); return r;
    }

    void Update()
    {
        var cam = Camera.main; if (!cam) return; var eye = cam.transform.position;
        foreach (var l in live) foreach (var c in l.chunks)
        {
            float d = Mathf.Sqrt(c.bounds.SqrDistance(eye)); if (l.k.range > 0 && d > l.k.range) continue; var mesh = l.k.mid && d > TreeSwap ? l.k.mid : l.k.near;
            for (int s = 0; s < mesh.subMeshCount; s++) Graphics.RenderMeshPrimitives(new RenderParams(l.k.materials[Mathf.Min(s, l.k.materials.Length - 1)]) { worldBounds = c.bounds, matProps = c.block, shadowCastingMode = l.k.cast && d < l.k.shadowRange ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }, mesh, s, c.count);
        }
    }
}
