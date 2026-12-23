// A character: bones, baked animation clips (eight floats a bone and frame: position, rotation, scale), meshes and materials.
using System; using UnityEngine;
[PreferBinarySerialization] public class RigData : ScriptableObject
{
    [Serializable] public class Clip { public string name; public int frames, offset; public float speed, dir, stride, seconds, full; public float[] glow; [NonSerialized] public float[] own; }
    [Serializable] public class Part { public string name; public Mesh mesh; public Material material; public Vector2 reach; }
    public string[] bones; public int[] parents; public Clip[] clips; public Part[] parts; public float height, radius; public string muzzleBone; public Vector3 muzzle;
    [HideInInspector] public float[] data;
    public Clip Find(string name) => Array.Find(clips, c => c.name == name);
    public Part FindPart(string name) => Array.Find(parts, p => p.name == name);
}
