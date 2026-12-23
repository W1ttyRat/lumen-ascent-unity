// What the rarer skins wear on top of the armour: antlers, crowns, horns, wings, tails, spider legs, a halo and a crystal sun, hung on the hero's chest and head.
using System; using System.Collections.Generic; using UnityEngine;
public class Regalia
{
    static PropLibrary lib; readonly Transform chest, head; readonly List<GameObject> parts = new(); readonly List<(Transform arm, Transform tip)> wings = new(); readonly List<Transform> tails = new(), legs = new(), stones = new(), suns = new(); Transform halo; string worn; float t, clock, beat = .2f, fold = 1; bool shown = true;
    public Regalia(Transform chest, Transform head) { this.chest = chest; this.head = head; if (!lib) lib = Resources.Load<PropLibrary>("Regalia"); }

    Transform Hang(string part, Transform parent, bool top = true)
    {
        GameObject g = null; foreach (var p in lib.props) if (p.name == $"{worn}_{part}") { var o = new GameObject(part); o.transform.SetParent(g ? g.transform : parent, false); o.AddComponent<MeshFilter>().sharedMesh = p.mesh; o.AddComponent<MeshRenderer>().sharedMaterial = p.material; g = g ? g : o; } if (g && top) parts.Add(g); return g ? g.transform : null;
    }
    public void Set(string skin)
    {
        if (skin == worn) return; worn = skin; foreach (var g in parts) UnityEngine.Object.Destroy(g); parts.Clear(); wings.Clear(); tails.Clear(); legs.Clear(); stones.Clear(); suns.Clear(); shown = true;
        Hang("head", head); Hang("back", chest); halo = Hang("halo", head); if (halo) halo.localRotation = Quaternion.AngleAxis(-.15f * Mathf.Rad2Deg, Vector3.right);
        bool prism = worn == "prism"; for (int w = 0; w < (prism ? 3 : 1); w++) for (int s = 1; s >= -1; s -= 2) { var arm = Hang("wing", chest); if (!arm) break; var side = new GameObject("side").transform; side.SetParent(chest, false); float z = w == 0 ? 1 : w == 1 ? .85f : .62f; side.localPosition = new Vector3(-.075f * s, .17f - w * .17f, -.17f - w * .03f); side.localScale = new Vector3(s * z, z, z); if (prism) side.localRotation = Turn(0, s * (w == 0 ? .3f : w == 1 ? -.35f : -.95f)); arm.SetParent(side, false); parts.Add(side.gameObject); var tip = Hang("tip", arm, false); tip.localPosition = new Vector3(-.42f, worn == "seraph" ? .3f : .34f, 0); wings.Add((arm, tip)); }
        if (worn == "foxfire") for (int i = 0; i < 5; i++) { var o = Hang("tail", chest); o.localPosition = new Vector3(0, -.24f, -.1f); tails.Add(o); }
        if (worn == "widow") for (int i = 0; i < 6; i++) { int s = i < 3 ? 1 : -1, k = i % 3; var o = Hang("leg", chest); o.localPosition = new Vector3(-.05f * s, .14f - k * .07f, -.16f); o.localScale = new Vector3(s * (1 - k * .08f), 1 - k * .12f, 1); legs.Add(o); }
        if (prism) { for (int i = 0; i < 2; i++) { var o = Hang("sun" + i, chest); o.localPosition = new Vector3(0, .16f, i == 0 ? -.3f : -.27f); suns.Add(o); } for (int i = 0; i < 9; i++) stones.Add(Hang("stone", chest)); }
    }
    static Quaternion Turn(float y, float z) => Quaternion.AngleAxis(-y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(-z * Mathf.Rad2Deg, Vector3.forward);
    /** air 0..1 spreads the wings, speed streams them back, show = false while the hero dissolves */
    public void Update(float dt, float air, float speed, bool show)
    {
        if (parts.Count == 0) return; if (show != shown) { shown = show; foreach (var g in parts) g.SetActive(show); } bool fly = air > .3f;
        beat = Mathf.Lerp(beat, fly ? 9 : 1.6f, dt * 5); fold = Mathf.Lerp(fold, fly ? 0 : speed > 5 ? .75f : .45f, dt * 6); t += dt * beat; float f = Mathf.Sin(t) * (fly ? .42f : .06f);
        foreach (var (arm, tip) in wings) { arm.localRotation = Turn(.35f + fold * .55f + f * .7f, .12f - fold * .18f + f); tip.localRotation = Turn(fold * .35f + Mathf.Sin(t - .8f) * (fly ? .35f : .05f), -fold * .75f + Mathf.Sin(t - .7f) * (fly ? .3f : .04f)); }
        clock += dt; float S(float x) => Mathf.Sin(x);
        for (int i = 0; i < tails.Count; i++) tails[i].localRotation = Quaternion.AngleAxis((.15f * S(t * .9f + i) - Mathf.Min(.5f, speed * .06f)) * Mathf.Rad2Deg, Vector3.right) * Turn((i - 2) * .42f + .16f * S(t * .8f + i * 1.4f), .1f * S(t + i * 2));
        for (int i = 0; i < legs.Count; i++) { int s = i < 3 ? 1 : -1, k = i % 3; legs[i].localRotation = Quaternion.AngleAxis(.1f * S(t * 1.3f + i * 1.1f) * Mathf.Rad2Deg, Vector3.right) * Turn(s * (.1f + .28f * k) + .07f * S(t + i), s * (.25f - k * .45f + .08f * S(t * 1.1f + i * 2))); }
        for (int i = 0; i < suns.Count; i++) suns[i].localRotation = Turn(0, clock * (i == 0 ? .22f : -.4f));
        for (int i = 0; i < stones.Count; i++) { float q = clock * .8f + i * U.Tau / 9; stones[i].localPosition = new Vector3(-S(q) * .85f, -.25f + .3f * S(q * 2 + i), Mathf.Cos(q) * .85f); stones[i].localRotation = Turn(q * 3, 0); }
        if (halo) halo.localPosition = new Vector3(0, .26f + .01f * Mathf.Sin(t), -.17f);
    }
}
