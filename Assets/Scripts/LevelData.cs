// The layout of a world: heights, collision, spawns, chests, goals. Yaw 0 looks along +Z and grows clockwise, as Unity does.
using System; using UnityEngine;
[PreferBinarySerialization] public class LevelData : ScriptableObject
{
    [Serializable] public struct Solid { public bool box; public Vector3 center, half; public float yaw, radius; public string surface; }
    [Serializable] public struct Climb { public Vector3 center, normal; public float width, height; }
    [Serializable] public struct Spawn { public string type; public Vector3 pos; public int level; public float patrol; }
    [Serializable] public struct Spot { public Vector3 pos; public float yaw, radius; public int tier; }
    public string title, subtitle; public int size = 233; public float extent = 260; [HideInInspector] public float[] heights; public Solid[] solids; public Climb[] climbs; public Spawn[] spawns; public Spot start, merchant; public Spot[] chests, checkpoints; public Vector3[] potions, loot, path, petals, rocks; public float[] rockYaws; public Vector4 bounds; public float killY;
    public Vector3 bossPos, bossTrigger, arena, hermit, hermitNear; public int bossLevel; public float triggerRadius, arenaRadius; public string bossType;
    /** Ground height, on the same triangles the terrain mesh uses. The grid was laid out before the mirror, so x runs backwards. */
    public float HeightAt(float x, float z)
    {
        float gx = Mathf.Clamp((-x + extent / 2) / extent * (size - 1), 0, size - 1.0001f), gz = Mathf.Clamp((z + extent / 2) / extent * (size - 1), 0, size - 1.0001f); int i = (int)gx, j = (int)gz; float u = gx - i, v = gz - j; int o = j * size + i;
        float a = heights[o], b = heights[o + 1], c = heights[o + size], d = heights[o + size + 1]; return u > v ? a + u * (b - a) + v * (d - b) : a + v * (c - a) + u * (d - c);
    }
}
