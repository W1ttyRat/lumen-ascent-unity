// Meshes and materials of the things that come and go in play: chests, the merchant, moonpetals, rocks.
using System; using UnityEngine;
public class PropLibrary : ScriptableObject
{
    [Serializable] public class Prop { public string name; public Mesh mesh; public Material material; }
    public Prop[] props; public Texture2D[] textures; static PropLibrary all, own; static int ownOf;
    public static GameObject Make(string name, Transform parent = null, bool shadow = true)
    {
        if (!all) all = Resources.Load<PropLibrary>("Props"); int w = Game.level.world; if (ownOf != w) { ownOf = w; own = Resources.Load<PropLibrary>("Props" + w); } var p = (own ? Array.Find(own.props, x => x.name == name) : null) ?? Array.Find(all.props, x => x.name == name); var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = p.material; if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g;
    }
}
