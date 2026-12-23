// Small math helpers shared by the game code. Angles are in radians, yaw 0 looks along +Z.
using UnityEngine;
public static class U
{
    public const float Tau = Mathf.PI * 2;
    public static float Smooth(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    public static float Damp(float a, float b, float k, float dt) => b + (a - b) * Mathf.Exp(-k * dt);
    public static float Wrap(float a) { a = (a + Mathf.PI) % Tau; return (a < 0 ? a + Tau : a) - Mathf.PI; }
    public static float DampAngle(float a, float b, float k, float dt) => Wrap(a + Wrap(b - a) * (1 - Mathf.Exp(-k * dt)));
    public static Vector3 Dir(float yaw) => new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
    /** The right hand side of someone looking along yaw. */
    public static Vector3 Right(float yaw) => new(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
    public static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z);
    public static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
    public static Vector3 Y(this Vector3 v, float y) => new(v.x, y, v.z);
    public static Vector3 Up(this Vector3 v, float y) => new(v.x, v.y + y, v.z);
    public static bool Chance(float p) => Random.value < p;
    public static T Pick<T>(params T[] a) => a[Random.Range(0, a.Length)];
    /** A linear colour from a hex number, as shaders want it. */
    public static Color Hex(int h) => new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f).linear;
}
