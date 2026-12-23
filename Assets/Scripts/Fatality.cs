// The finishing moves on ordinary enemies that stagger at the end of their life (world 5). Four short scenes, never the same twice in a row.
using System; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;
public partial class Cinema
{
    int lastFatal = -1; public int FatalStyle() => lastFatal < 0 ? Random.Range(0, 4) : (lastFatal + Random.Range(1, 4)) % 4; public void Fatal(Foe e, Action fn, int which = -1, Friend by = null) { star = by; var x = new Fatality(this, e, which >= 0 ? which : FatalStyle(), () => { show = null; star = null; fn(); }); lastFatal = x.style; show = x.Update; }
    class Fatality
    {
        static readonly (string name, float end, float slowA, float slowB)[] Styles = { ("Cut in two", 2.7f, .85f, 1.75f), ("Down to earth", 2.9f, .75f, 1.2f), ("Hollowed out", 3.1f, 9, 9), ("Lost in the void", 3.1f, 1, 1.25f) };
        readonly Cinema C; readonly Foe e; readonly Action done; public readonly int style; readonly Vector3 c, f, s; readonly float scale, yaw, D; readonly int side = U.Chance(.5f) ? -1 : 1; readonly Prop hole; readonly List<(float t, Action fn)> cues = new(); Vector3 hero; float t, up, back, spin, tilt, size = 1; int cue; bool killed; static readonly Color Violet = U.Hex(0xa45cff), Pale = U.Hex(0xc9a8ff);
        Vector3 At(float a, float b, float y) => c + f * a + s * b + Vector3.up * y; float K(float a, float b) => U.Smooth(0, 1, Mathf.Clamp01((t - a) / (b - a))); static float L(float a, float b, float k) => Mathf.LerpUnclamped(a, b, k); // measured from the victim: toward the hero, sideways, up
        void Sfx(string n, float v = 1, float r = 1) => Game.sound.Play(n, v, c, r); static void B(string n, Vector3 p, float scale, int count = 0, Color? col = null) { if (count > 0) Fx.Burst(n, p, col, scale, default, count); else Fx.Burst(n, p, col, scale); } void Pose(string n, float d) => C.Act(n, d); Vector3 Chest => At(-back, 0, up + e.height * .5f); void On(float at, Action fn) => cues.Add((at, fn));
        void Wound(float n) { var p = Chest; B("crit", p, n); B("spark", p, n); B("hit", p, n); e.model.Flash(); Sfx("hit_flesh"); Fx.Shake(.16f * n, .2f); }
        void Gone() { var p = Chest; B("explosion", p, 1.5f, 0, e.def.color); B("death", p, 1.8f, 0, e.def.color); B("crit", p, 3); Sfx("explosion", .8f); Sfx("crit"); Fx.Shake(.6f, .5f); Kill(); } void Kill() { if (killed) return; killed = true; e.model.Show(false); Game.foes.Execute(e); }
        public Fatality(Cinema owner, Foe victim, int k, Action fn)
        {
            C = owner; C.e = e = victim; done = fn; c = e.pos; f = ((C.star?.pos ?? Game.player.pos) - c).Y(0); f = f.sqrMagnitude < .05f ? Vector3.forward : f.normalized; s = new Vector3(-f.z, 0, f.x); D = e.radius + 1.35f; scale = e.model.root.localScale.x; yaw = U.Yaw(f); var far = At(-D - .6f, 0, 0); if (k == 0 && Mathf.Abs(Game.phys.Ground(far.x, far.z, c.y + 1) - c.y) > .8f) k = 1; style = k; e.model.Play("stagger", 4); // on narrow ground the hero only stands where there is ground
            if (k == 0) { On(0, () => { Pose("charge", 5); Sfx("aegis", .6f); }); On(.62f, () => { Pose("heavy", .42f); Sfx("swing_heavy"); }); On(.8f, () => { Sfx("hit_metal"); Wound(1.6f); }); On(1.25f, () => Pose("flourish", 1.3f)); On(1.75f, () => { Sfx("shield_break"); Gone(); }); }
            else if (k == 1) { On(0, () => Pose("attack3", .6f)); On(.28f, () => { Wound(1.5f); Sfx("swing_heavy"); B("slam", c, 1.2f); }); On(.6f, () => { Pose("jump", .6f); Sfx("jump"); B("dust", hero, 1.4f); }); On(1.15f, () => { Pose("heavy", .5f); Sfx("swing_heavy"); }); On(1.42f, () => Wound(2)); On(1.62f, () => { B("slam", c, 2.6f); B("nova", c, 1.6f, 0, U.Hex(0x9a5cff)); Sfx("slam"); Gone(); }); On(1.95f, () => Pose("land", .5f)); }
            else if (k == 2) { On(0, () => { Pose("cast", 3); Sfx("nova", .5f); }); On(.4f, () => { Sfx("enemy_spawn", .5f, .6f); B("magic", Chest, 1.4f, 20, Pale); }); for (int q = 0; q < 14; q++) { int i = q; On(.6f + i * .1f, () => { foreach (float w in new[] { .15f, .45f, .75f }) B("magic", Vector3.Lerp(Chest, At(D, 0, 1.4f), w), .4f, 5, Pale); if (i % 4 == 0) { e.model.Flash(); Fx.Shake(.1f, .15f); } }); } On(2.05f, () => { Sfx("levelup", .4f); B("nova", At(D, 0, 1), .8f, 0, Pale); Gone(); }); }
            else { hole = new Prop("hole", 0, 0, null, Violet); On(0, () => { Sfx("worm_hole"); Pose("cast", .7f); }); On(.75f, () => { Pose("attack2", .5f); Sfx("swing_heavy"); }); On(.98f, () => { Wound(2); Sfx("hit_stone"); B("slam", c, 1); }); On(1.95f, () => { var p = At(-5.4f, 0, 1.9f); B("magic", p, 3, 50, Violet); B("nova", p, 1.2f, 0, Violet); Sfx("enemy_spawn"); Sfx("explosion", .4f); Fx.Shake(.4f, .4f); Kill(); }); On(2.1f, () => Pose("flourish", 1.2f)); }
            Update(0);
        }
        void Frame()
        {
            if (style == 0) { float q = K(.62f, .82f); hero = At(L(D, -D - .6f, q), 0, 0); tilt = .25f * K(.8f, 1.7f); if (t > .82f && t < 1.75f) back = Mathf.Sin(t * 60) * .03f; }
            else if (style == 1) { up = t < 1.42f ? 5 * K(.28f, 1) : 5 * (1 - Mathf.Pow((Mathf.Min(t, 1.62f) - 1.42f) / .2f, 2)); spin = 9 * K(.28f, 1.42f); hero = At(L(D, 1, K(.6f, 1.1f)), 0, t < 1.42f ? 5.6f * K(.6f, 1.1f) : 5.6f * (1 - K(1.45f, 1.7f))); }
            else if (style == 2) { up = 1.3f * K(.3f, 1.5f); tilt = -.45f * K(.3f, 1.2f); back = Mathf.Sin(t * 47) * .05f * K(.5f, 1.8f); if (!killed) e.model.Dissolve(.62f * K(.9f, 2.05f)); hero = At(D, 0, 0); }
            else { float q = Mathf.Clamp01((t - .98f) / .97f), g = K(.1f, .8f) * (1 - K(2, 2.4f)); back = 5.4f * q * q; up = 1.6f * q; spin = 16 * q * q; size = 1 - .9f * q * q * q; hole.on = g > .01f; hole.pos = At(-5.6f, 0, -.5f); hole.k = g; hero = At(L(D, D - .5f, K(.75f, .98f)), 0, 0); }
        }
        float View()
        {
            float q; switch (style)
            {
                case 0: if (t < .6f) { C.cam = At(D + 1.7f, .8f, 1.2f); C.look = At(0, 0, 1.2f); return 44; } q = K(.6f, 2.7f); C.cam = At(-D - 3.4f + q * .5f, -1.5f * side, .7f + q * .4f); C.look = At(-1, 0, 1.25f); return 46;
                case 1: C.cam = At(3.2f, 5.6f * side, L(1.1f, 3.4f, K(.3f, 1.1f)) - 2.2f * K(1.42f, 1.7f)); C.look = At(.4f, 0, t < 1.42f ? L(1.1f, 4.6f, K(.3f, 1.1f)) : 4.6f - 3.6f * K(1.42f, 1.65f)); return 52;
                case 2: q = K(0, 3); float a = L(.9f, 2.1f, q), r = L(4.6f, 3.6f, q); C.cam = At(D * .5f + Mathf.Cos(a) * r, Mathf.Sin(a) * r * side, 1.3f); C.look = At(D * .45f, 0, 1.35f); return 48;
                default: q = K(0, 3); C.cam = At(D + 2.2f, 2.6f * side, 1.7f); C.look = At(-2.6f - 1.2f * q, 0, 1.4f); return 56;
            }
        }
        void End() { Kill(); hole?.Destroy(); hero = At(style > 0 ? D : -D - .6f, 0, 0); hero.y = Game.phys.Ground(hero.x, hero.z, c.y + 1); if (Mathf.Abs(hero.y - c.y) > 1) hero = c; if (C.star != null) C.star.Release(); else Game.player.Puppet(0, hero, U.Yaw(-f)); Game.player.TakeCamera(e, .7f); Game.ui.Banner("Fatality", Styles[style].name); done(); }
        public void Update(float dt)
        {
            if (!e.alive) Kill(); if (t > .25f && Skip) { End(); return; } var y = Styles[style]; t += dt * (t > y.slowA && t < y.slowB ? .45f : 1); while (cue < cues.Count && t >= cues[cue].t) cues[cue++].fn(); Frame(); if (!killed) { var o = e.model.root; o.SetPositionAndRotation(At(-back, 0, up), Quaternion.Euler(tilt * Mathf.Rad2Deg, (yaw + spin) * Mathf.Rad2Deg, 0)); o.localScale = Vector3.one * (scale * size); e.model.Update(dt * .7f); }
            hole?.Draw(dt); C.Puppet(dt, hero, U.Yaw(-f)); C.Place(View(), 1.2f); if (t >= y.end) End();
        }
    }
}
