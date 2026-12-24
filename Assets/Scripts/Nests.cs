// The nests of the Silken Abyss: eggs that hatch when somebody walks too near, and burst when they are struck.
using System.Collections.Generic; using System.Linq; using UnityEngine;
public class Nests
{
    public const byte Deed = 20; class Nest { public LevelData.Nest at; public GameObject go; public Material m; public float k; public bool done; } readonly List<Nest> nests = new(); readonly List<Foe> brood = new();
    public Nests(LevelData l, Transform root)
    {
        foreach (var q in (l.nests ?? new LevelData.Nest[0]).OrderBy(x => x.still)) // the ones that hatch come first
        {
            var m = Fx.Mat("Big"); m.SetInt("_Mode", 9); m.SetFloat("_ZWrite", 1); m.renderQueue = 2900; m.SetFloat("_K", 0); m.SetFloat("_Seed", nests.Count * 2); m.SetVector("_Col", Color.white); var mesh = new Mesh(); mesh.CombineMeshes(q.eggs.Select(e => new CombineInstance { mesh = Prop.Sac, transform = Matrix4x4.TRS(new Vector3(e.x - q.pos.x, e.y - q.pos.y + e.w * .6f, e.z - q.pos.z), Quaternion.identity, new Vector3(e.w * .82f, e.w * .92f, e.w * .82f)) }).ToArray());
            var g = Fx.New("nest", mesh, m, root); g.transform.position = q.pos; nests.Add(new Nest { at = q, go = g, m = m, done = q.still });
        }
    }
    public IEnumerable<(byte, byte)> Log { get { for (int i = 0; i < nests.Count; i++) if (nests[i].done && !nests[i].at.still) yield return (Deed, (byte)i); } }
    public Vector3? First => nests.Find(n => !n.done)?.at.pos;
    /** It is gone on every machine; the host lets out what was inside. */
    public void Shatter(int i, bool tell = true)
    {
        if (i < 0 || i >= nests.Count || nests[i].done) return; var q = nests[i]; bool ripe = q.k >= 1; q.done = true; q.go.SetActive(false); Fx.Burst("magic", q.at.pos.Up(.5f), U.Hex(ripe ? 0xff3a48 : 0xffc060), 1.4f, default, 40); Game.sound.Play(ripe ? "enemy_spawn" : "loot_common", 1, q.at.pos); if (tell) Net.Deed(Deed, (byte)i); if (!ripe || Net.Client) return;
        float y = q.at.pos.y; foreach (int s in new[] { -1, 1 }) brood.Add(Game.foes.QuestFoe("nestling", q.at.pos + new Vector3(s * .4f, .05f, 0), 18 + (y > 15 ? 1 : 0) + (y > 30 ? 1 : 0)));
    }
    /** Weapons and abilities break nests: in a circle, or in a cone when an angle is given. */
    public void Smash(Vector3 p, float range, float yaw = 0, float angle = 7)
    {
        for (int i = 0; i < nests.Count; i++) { if (nests[i].done) continue; var d = nests[i].at.pos - p; float l = d.Y(0).magnitude, r = nests[i].at.radius; if (l - r > range || Mathf.Abs(d.y) > 2.5f || l > r + .3f && Mathf.Abs(U.Wrap(U.Yaw(d) - yaw)) > angle / 2 + Mathf.Asin(r / l)) continue; nests[i].k = 0; Shatter(i); }
    }
    public void Tick(float dt)
    {
        for (int i = 0; i < nests.Count; i++)
        {
            if (nests[i].done) continue; var q = nests[i]; bool near = false, wake = false; foreach (var h in Game.heroes) { if (!h.alive) continue; float d = U.Flat(h.pos, q.at.pos); if (Mathf.Abs(h.pos.y - q.at.pos.y) < 3) { near |= d < 14; wake |= d < 4.5f; } } if (q.k <= 0 && !wake) continue;
            if (q.k <= 0) Game.sound.Play("enemy_attack", .5f, q.at.pos); q.k = Mathf.Clamp01(q.k + (near ? dt : -dt) / 3.3f); q.m.SetFloat("_K", q.k); q.go.transform.localScale = Vector3.one * (1 + .22f * q.k + .05f * q.k * Mathf.Sin(Game.time * 17 + i)); if (q.k < 1 || Net.Client) continue; brood.RemoveAll(e => !e.alive); if (brood.Count < 6) Shatter(i);
        }
    }
}
