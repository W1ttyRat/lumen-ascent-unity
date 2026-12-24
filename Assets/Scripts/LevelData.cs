// The layout of a world: heights, collision, spawns, chests, goals. Yaw 0 looks along +Z and grows clockwise, as Unity does.
using System; using UnityEngine;
[PreferBinarySerialization] public class LevelData : ScriptableObject
{
    [Serializable] public struct Solid { public bool box; public Vector3 center, half; public float yaw, radius; public string surface; }
    [Serializable] public struct Climb { public Vector3 center, normal; public float width, height; }
    /** More company for the enemies: beside every second ordinary one stands another of its own level, a neighbour's kind or its own. The same on every machine, and only added at the end, because quests know spawns by number. */
    public void Crowd(Phys ph)
    {
        static bool Plain(string t) => !Foes.Kinds[t].elite && !Foes.Kinds[t].boss; var all = new System.Collections.Generic.List<Spawn>(spawns); var plain = Array.FindAll(spawns, s => Plain(s.type)); for (int i = 0; i < plain.Length; i++)
        {
            if (i % 2 == 1) continue; var s = plain[i]; var kin = plain[(i + 1) % plain.Length]; string type = i % 4 == 0 && kin.level == s.level ? kin.type : s.type; bool near = false; foreach (var q in checkpoints) near |= (q.pos - s.pos).sqrMagnitude < 100; if (near || (start.pos - s.pos).sqrMagnitude < 400 || (merchant.pos - s.pos).sqrMagnitude < 144) continue;
            for (int k = 0; k < 8; k++) { var p = s.pos + U.Dir(i * 1.7f + k * .8f) * 2.8f; p.y = ph.Ground(p.x, p.z, s.pos.y + 1.2f, .5f); if (Mathf.Abs(p.y - s.pos.y) > .8f || Deadly(p.Up(.05f)) || ph.Blocked(p.x, p.z, p.y, .5f) || !ph.Sees(s.pos.Up(1), p.Up(1)) || U.Flat(p, arena) < arenaRadius + 3 && U.Flat(s.pos, arena) > arenaRadius) continue; all.Add(new Spawn { type = type, pos = p, level = s.level, patrol = s.patrol }); break; }
        }
        spawns = all.ToArray();
    }
    [Serializable] public struct Spawn { public string type; public Vector3 pos; public int level; public float patrol; }
    [Serializable] public struct Spot { public Vector3 pos; public float yaw, radius; public int tier; }
    [Serializable] public struct Mover { public int solid; public float period; public Vector3[] track; }
    /** What the browser game asks for at the first wall. Here only the number of that wall is used. */
    [Serializable] public class Task { public string kind = "collect", name = "Old Hermit", ask = "The roots have closed the wall on the way up, and they only listen to flowers. Four moonpetals bloom in this hollow. Pick them as you go. I will wait by the wall.", end = "Ah, they still smell of moonlight. Up you go, and mind the king. He was a kinder man once.", things = "moonpetals"; public Color light = new(.479f, 1, .323f); public int climb, count; public float time, radius; public Vector3 source; public int[] prey; }
    /** A nest of eggs: what comes out when somebody walks too near. */
    [Serializable] public class Nest { public Vector3 pos; public float radius; public bool still; public Vector4[] eggs; }
    public Nest[] nests; public int world = 1; public string music = "forest"; public Mover[] movers; public Task task; [HideInInspector] public float[] hazards; public string summit = "the summit";
    public string title, subtitle; public int size = 233; public float extent = 260; [HideInInspector] public float[] heights; public Solid[] solids; public Climb[] climbs; public Spawn[] spawns; public Spot start, merchant; public Spot[] chests, checkpoints; public Vector3[] potions, loot, path, petals, rocks; public float[] rockYaws; public Vector4 bounds, below; public float killY; /** The world, or the depths far beside it. */ public Vector4 Edge(float x) => x > Depths.Far - 600 ? below : bounds;
    public Vector3 bossPos, bossTrigger, arena, hermit, hermitNear; public int bossLevel; public float triggerRadius, arenaRadius; public string bossType;
    /** A place inside the arena, on the side the way up comes in. */
    public Vector3 Gate => Vector3.MoveTowards(arena, bossTrigger.Y(arena.y), arenaRadius * .6f);
    /** Ground height, on the same triangles the terrain mesh uses. The grid was laid out before the mirror, so x runs backwards. */
    public float HeightAt(float x, float z)
    {
        if (x > Depths.Far - 600) return killY - 12; // nothing but built floors down there
        float gx = Mathf.Clamp((-x + extent / 2) / extent * (size - 1), 0, size - 1.0001f), gz = Mathf.Clamp((z + extent / 2) / extent * (size - 1), 0, size - 1.0001f); int i = (int)gx, j = (int)gz; float u = gx - i, v = gz - j; int o = j * size + i;
        float a = heights[o], b = heights[o + 1], c = heights[o + size], d = heights[o + size + 1]; return u > v ? a + u * (b - a) + v * (d - b) : a + v * (c - a) + u * (d - c);
    }
    /** True where ravines, crevasses and lava swallow whoever stands at p. */
    public bool Deadly(Vector3 p) { if (hazards == null || hazards.Length == 0) return false; int i = Mathf.RoundToInt((-p.x + extent / 2) / extent * (size - 1)), j = Mathf.RoundToInt((p.z + extent / 2) / extent * (size - 1)); return i >= 0 && j >= 0 && i < size && j < size && p.y < hazards[j * size + i]; }
}
