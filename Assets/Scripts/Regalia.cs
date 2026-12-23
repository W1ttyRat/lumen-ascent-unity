// What the rarer skins wear on top of the armour: antlers, crowns, horns, wings and a halo, hung on the hero's chest and head.
using System; using System.Collections.Generic; using UnityEngine;
public class Regalia
{
    static PropLibrary lib; readonly Transform chest, head; readonly List<GameObject> parts = new(); readonly List<(Transform arm, Transform tip)> wings = new(); Transform halo; string worn; float t, beat = .2f, fold = 1; bool shown = true;
    public Regalia(Transform chest, Transform head) { this.chest = chest; this.head = head; if (!lib) lib = Resources.Load<PropLibrary>("Regalia"); }

    Transform Hang(string part, Transform parent, bool top = true)
    {
        var p = Array.Find(lib.props, x => x.name == $"{worn}_{part}"); if (p == null) return null; var g = new GameObject(part); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = p.mesh; g.AddComponent<MeshRenderer>().sharedMaterial = p.material; if (top) parts.Add(g); return g.transform;
    }
    public void Set(string skin)
    {
        if (skin == worn) return; worn = skin; foreach (var g in parts) UnityEngine.Object.Destroy(g); parts.Clear(); wings.Clear(); shown = true;
        Hang("head", head); Hang("back", chest); halo = Hang("halo", head); if (halo) halo.localRotation = Quaternion.AngleAxis(-.15f * Mathf.Rad2Deg, Vector3.right);
        for (int s = 1; s >= -1; s -= 2) { var arm = Hang("wing", chest); if (!arm) break; var side = new GameObject("side").transform; side.SetParent(chest, false); side.localPosition = new Vector3(-.075f * s, .17f, -.17f); side.localScale = new Vector3(s, 1, 1); arm.SetParent(side, false); parts.Add(side.gameObject); var tip = Hang("tip", arm, false); tip.localPosition = new Vector3(-.42f, .34f, 0); wings.Add((arm, tip)); }
    }
    static Quaternion Turn(float y, float z) => Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.forward);
    /** air 0..1 spreads the wings, speed streams them back, show = false while the hero dissolves */
    public void Update(float dt, float air, float speed, bool show)
    {
        if (parts.Count == 0) return; if (show != shown) { shown = show; foreach (var g in parts) g.SetActive(show); } bool fly = air > .3f;
        beat = Mathf.Lerp(beat, fly ? 9 : 1.6f, dt * 5); fold = Mathf.Lerp(fold, fly ? 0 : speed > 5 ? .75f : .45f, dt * 6); t += dt * beat; float f = Mathf.Sin(t) * (fly ? .42f : .06f);
        foreach (var (arm, tip) in wings) { arm.localRotation = Turn(.35f + fold * .55f + f * .7f, .12f - fold * .18f + f); tip.localRotation = Turn(fold * .35f + Mathf.Sin(t - .8f) * (fly ? .35f : .05f), -fold * .75f + Mathf.Sin(t - .7f) * (fly ? .3f : .04f)); }
        if (halo) halo.localPosition = new Vector3(0, .26f + .01f * Mathf.Sin(t), -.17f);
    }
}
