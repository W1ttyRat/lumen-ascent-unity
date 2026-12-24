// How a boss changes with every stage of its fight: it grows clearly, its own element burns on its skin and circles over its head. Every machine shows this by itself, from the stage alone.
using UnityEngine;
public partial class Foes
{
    /** What it turns into: its own colour first, the angrier one last. */
    static Color Anger(Foe e, int stage) => stage < 2 ? e.def.color : Color.Lerp(e.def.color, e.def.tele, .75f);
    void Wrath(Foe e, float dt)
    {
        int stage = e.phase - (e.state == "downed" ? 2 : 1); var c = Anger(e, stage); float k = Mathf.Sqrt(e.height / 3);
        if (stage > e.wrath) { e.wrathT = 1.3f; Fx.Burst("gather", e.pos.Up(e.height * .3f), c, k); } if (stage != e.wrath) { e.wrath = stage; e.model.Rage(stage, c); }
        if (e.wrathT > 0 && (e.wrathT -= dt) <= 0) { Fx.Burst("sunfall", e.pos, c, 1.1f * k); Fx.Burst("shout", e.pos.Up(e.height * .5f), c, .5f * Mathf.Sqrt(e.height)); Fx.Burst(e.def.fx, e.pos.Up(e.height * .4f), null, 3); Fx.Shake(.6f, .8f); }
        float size = e.def.scale * (1 + .13f * stage); e.model.root.localScale = Vector3.one * Mathf.MoveTowards(e.model.root.localScale.x, size, dt * .1f); if (stage <= 0 || e.hidden || e.OutOfReach) return;
        int n = stage * 3; var top = e.pos.Up(e.hop + e.height * 1.12f); float r = .35f + e.height * .2f, far = Mathf.Min(1, 26 * dt); // the crown over its head
        for (int i = 0; i < n; i++) if (Random.value < far) { float a = time * (1.1f + .4f * stage) + i * U.Tau / n; var p = top + U.Dir(a) * r + Vector3.up * (Mathf.Sin(time * 2 + i * 2) * .12f); Fx.Wisp(p, Vector3.up * .5f, c, 2.6f, .34f * k, .3f, 2); if (U.Chance(.4f)) Fx.Wisp(p, Vector3.up * Rnd(.4f, 1.6f), c, 2.6f, .13f * k, .7f, Look(e), .5f); }
        for (float m = dt * 14 * stage; m > 0; m--) if (Random.value < m) { bool ice = e.def.fx == "ice"; Fx.Wisp(e.pos + U.Dir(Rnd(0, U.Tau)) * (e.radius * Rnd(.4f, 1.3f)) + Vector3.up * (e.height * Rnd(.05f, .9f)), Vector3.up * (ice ? -Rnd(.4f, 1.1f) : Rnd(.8f, 2.6f)), c, 2.4f, Rnd(.1f, .2f) * k, Rnd(.7f, 1.4f), Look(e), .6f); }
    }
    static int Look(Foe e) => e.def.fx is "magic" or "ice" ? 1 : 0;
}
