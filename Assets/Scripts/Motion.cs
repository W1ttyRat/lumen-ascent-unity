// Gives weight to the baked animation of any body, on top of it: breath, eyes that follow the enemy, winding up and throwing the whole body into a blow, jolts when hit, leaning into turns.
using UnityEngine;
public class Motion
{
    public Vector3? look; public float weight = 1; // look: what the head turns to; weight: heavy bodies move less
    readonly Transform root, hips, spine, chest, neck, head; readonly float height, seed = Random.value * 9; readonly bool leans; float time, headYaw, headPitch, was, calm = 1; Vector2 jolt, joltV, lean; Vector3 last, speed; bool fresh = true;
    public Motion(Rig rig, bool leans) { Transform B(string n) { int i = System.Array.IndexOf(rig.data.bones, n); return i < 0 ? null : rig.bones[i]; } root = rig.root; hips = rig.bones[0]; spine = B("spine"); chest = B("chest") ?? spine; neck = B("neck"); head = B("head"); height = rig.data.height; this.leans = leans; }
    /** Knocks the upper body along a direction in the world. */
    public void Jolt(Vector3 dir, float k) { var d = root.InverseTransformDirection(dir.Y(0).normalized); joltV += new Vector2(d.z, -d.x) * (k * weight * 420); joltV = Vector2.ClampMagnitude(joltV, 520); }
    /** -1 wound up, 1 as the blow lands, 0 before and after. Every move strikes halfway. */
    public static float Drive(float k) { float snap = U.Smooth(.36f, .5f, k); return -U.Smooth(0, .3f, k) * (1 - snap) + snap * (1 - U.Smooth(.58f, .96f, k)); }
    static void Turn(Transform b, Vector3 axis, float deg) { if (b && Mathf.Abs(deg) > .01f) b.rotation = Quaternion.AngleAxis(deg, axis) * b.rotation; }
    /** After the pose of this frame was set. move and k: the one-shot move that plays and how far it is. */
    public void Apply(float dt, string move, float k, bool dead, float lunge = 0)
    {
        if (dt <= 0) return; time += dt; calm = U.Damp(calm, dead ? 0 : move != null ? .3f : 1, 6, dt); var up = root.up; var right = root.right; var ahead = root.forward;
        joltV += (-jolt * 210 - joltV * 15) * dt; jolt = Vector2.ClampMagnitude(jolt + joltV * dt, 26); // a spring that swings back
        float pitch = jolt.x, roll = jolt.y, yaw = 0; if (calm > .01f) { pitch += Mathf.Sin(time * 1.9f + seed) * 1.6f * calm; yaw += Mathf.Sin(time * .7f + seed) * 3.5f * calm; roll += Mathf.Sin(time * .95f + seed) * 1.5f * calm; }
        if (!dead && move != null && (move.StartsWith("attack") || move is "slam" or "cast" or "heavy" or "haft1" or "haft2" or "haft3" or "spear1" or "spear2" or "spear3"))
        {
            float d = Drive(k), side = move is "attack1" or "haft1" or "heavy" ? 1 : move is "attack2" or "haft2" ? -1 : 0; pitch += d * (side == 0 ? 15 : 9) * weight; yaw -= d * side * 17 * weight; if (lunge > 0) hips.position += ahead * (d * lunge * height * weight);
        }
        if (leans)
        {
            float turn = Mathf.DeltaAngle(was, root.eulerAngles.y) / dt; was = root.eulerAngles.y; var v = (root.position - last) / dt; last = root.position; if (fresh || v.sqrMagnitude > 900) { v = speed = Vector3.zero; turn = 0; fresh = false; } speed = Vector3.Lerp(v, speed, Mathf.Exp(-14 * dt)); var push = v - speed; // leans into what changes its speed, and into curves
            lean = Vector2.Lerp(new Vector2(Mathf.Clamp(Vector3.Dot(push, ahead) * 5, -12, 14), Mathf.Clamp(-turn * .02f * Mathf.Min(1, speed.magnitude / 4) - Vector3.Dot(push, right) * 4, -12, 12)), lean, Mathf.Exp(-9 * dt)); if (!dead) { pitch += lean.x; roll += lean.y; }
        }
        Turn(spine, right, pitch * .55f); Turn(chest, right, pitch * .45f); Turn(spine, ahead, roll * .6f); Turn(chest, ahead, roll * .4f); Turn(spine, up, yaw * .45f); Turn(chest, up, yaw * .55f);
        float wantYaw = 0, wantPitch = 0; if (!dead && look is { } at && head) { var to = root.InverseTransformDirection(at - head.position); float a = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; if (Mathf.Abs(a) < 110) { wantYaw = Mathf.Clamp(a, -55, 55); wantPitch = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -25, 30); } if (move != null) { wantYaw *= .4f; wantPitch *= .4f; } }
        headYaw = U.Damp(headYaw, wantYaw, 7, dt); headPitch = U.Damp(headPitch, wantPitch, 7, dt); Turn(neck, up, headYaw * .4f); Turn(head, up, headYaw * (neck ? .6f : 1)); Turn(head, right, headPitch * .6f - pitch * .35f);
    }
}
