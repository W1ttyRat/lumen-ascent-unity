// Meshes and materials of the things that come and go in play: chests, the merchant, moonpetals, rocks.
using System; using UnityEngine;
public class PropLibrary : ScriptableObject
{
    [Serializable] public class Prop { public string name; public Mesh mesh; public Material material; }
    public Prop[] props; public Texture2D[] textures; static PropLibrary all;
    public static GameObject Make(string name, Transform parent = null, bool shadow = true)
    {
        all ??= Resources.Load<PropLibrary>("Props"); var p = Array.Find(all.props, x => x.name == name); var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = p.material; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }
}
