// The light and dust that belong to one class only: bursts for their abilities and blows, and what plays around the hero all the time.
using System; using UnityEngine; using Random = UnityEngine.Random;
public static partial class Fx
{
    /** One small light: 0 an ember, 1 a star, 2 a soft glow, 3 a streak. */
    public static void Wisp(Vector3 p, Vector3 v, Color c, float k, float size, float sec, int look = 0, float wob = 0, float g = 0)
    {
        At(p); vel = v; Col(c, k); life = sec; s0 = size; s1 = look == 2 ? size * 1.3f : size * .2f; turb = wob; grav = g; drag = .6f; fin = .15f; frame = look == 1 ? Star : look == 2 ? Glow : look == 3 ? Streak : Ember; if (look == 3) stretch = .08f; floor = NoFloor; Put(add);
    }
    /** A puff of dust with a few chips of stone, under a heavy foot. */
    public static void Step(Vector3 p, float k) { S = 1; N = 1; dir = default; FL = p.y; Smoke(p, .34f, .31f, .27f, .3f * k, 3, .7f, .7f, 1.1f, .4f, .15f, .05f); Debris(p, Stone, 3 * k, 2.4f, .5f, 1.2f, .6f); FL = NoFloor; }
    /** Straight lights that shoot up from a circle. */
    static void Pillars(Vector3 p, Color c, float k, float n, float rad, float up, float sec, float wait) { for (int i = Cnt(n); i > 0; i--) { At(p); pos += U.Dir(Random.value * U.Tau) * (rad * S * Rt(Random.value)); vel.y = up * R(.6f, 1.2f); life = sec * R(.6f, 1.1f); s0 = R(.05f, .13f) * Rt(S); s1 = .02f; drag = .8f; stretch = .22f; frame = Streak; floor = NoFloor; Col(c, k * R(.6f, 1.3f)); delay = R(0, wait); fin = .12f; Put(add); } }
    static void Class(string kind, Vector3 p)
    {
        var g = Gnd(p); switch (kind)
        {
            // ---- what a blow leaves
            case "chips": Debris(p, Stone, 8, 6, .8f, .9f, .7f); Smoke(p, .33f, .3f, .26f, .32f, 3, .7f, .6f); Sparks(p, Hot, 2.4f, 5, 7); break;
            case "stars": Shine(p, White, 2, .7f, .16f, Star, 1.8f); for (int i = Cnt(12); i > 0; i--) { At(p); vel = RDir(.9f, .2f) * (R(2, 6.5f) * Rt(S)); Col(U.Chance(.25f) ? White : C, R(1.8f, 3.4f)); life = R(.35f, .85f); s0 = R(.09f, .24f) * Rt(S); s1 = .02f; drag = 2.6f; frame = Star; spin = R(-3, 3); floor = NoFloor; Put(add); } break;
            case "embers": Motes(p, C, 2.8f, 12, .3f, h: .3f, swirl: 1.4f, away: 1.2f, rise: 1.4f, wob: .3f, stars: .05f); Shine(p, C, .9f, 1.1f, .3f); break;
            // ---- Stoneheart
            case "shout":
                Flash(p, C, 26, .5f, 18); for (int i = 0; i < 3; i++) { Mark(0, g, 5.4f * S * (1 + i * .22f), .7f, C, 1.5f - i * .35f, i * .13f); At(p); Col(C, 1.4f); life = .5f; s0 = .6f * S; s1 = 6.5f * S; frame = RingF; delay = i * .11f; floor = NoFloor; Put(add); } DustRing(p, .4f, .36f, .3f, .4f, 26, 11, .5f, 1.1f); Debris(g.Up(.1f), Stone, 26, 5, .9f, 2.4f, .8f); Pillars(g, C, 1.8f, 16, 3, 5, .7f, .25f); break;
            case "quake":
                Mark(0, g, 4.3f * S, .6f, C, 1.6f); Mark(1, g, 2.9f * S, 4, C, 1.3f); Flash(p.Up(.4f), C, 38, .4f, 20); Shine(p.Up(.3f), C, 1.6f, 3, .16f, Flash0); DustRing(p, .38f, .34f, .29f, .6f, 34, 10, .6f, 1.5f, 1.4f); Smoke(p, .32f, .29f, .25f, .55f, 14, 1.8f, 1.4f, rise: 3, rad: 1.2f); Debris(p, Stone, 54, 11, 1.7f, 1.3f, 1.3f);
                { float s = S, turn = Random.value * U.Tau; var d0 = dir; for (int k = 0; k < 7; k++) { var way = U.Dir(turn + k * U.Tau / 7 + R(-.2f, .2f)); for (int j = 1; j < 6; j++) { var q = g + way * (j * .72f * s) + U.Dir(j * 9 + k) * .16f; At(q.Up(.1f)); delay = j * .045f; vel = Vector3.up * R(2.5f, 6); Col(C, 2.6f); life = R(.35f, .7f); s0 = .16f; s1 = .03f; stretch = .1f; grav = 6; frame = Streak; floor = NoFloor; Put(add); At(q.Up(.1f)); delay = j * .045f; vel = way * 1.5f + Vector3.up * R(3, 6.5f); Col(Stone, R(.6f, 1.2f)); life = R(.7f, 1.1f); s0 = R(.14f, .3f); s1 = s0 * .8f; grav = 15; spin = R(-9, 9); frame = Chunk; floor = FL; warm = 1; Put(alp); } } dir = d0; } break;
            case "hearth": Mark(2, g, 5 * S, 2.2f, C, .8f); Mark(0, g, 5.4f * S, .8f, C, .7f); Flash(p, C, 22, .7f, 16); for (int m = Cnt(34), i = 0; i < m; i++) { At(g + U.Dir(i * U.Tau / m) * (4.8f * S)); vel.y = R(4, 7.5f); Col(Stone, R(.7f, 1.3f)); life = R(.8f, 1.1f); s0 = R(.16f, .34f); s1 = s0 * .8f; grav = 13; spin = R(-6, 6); frame = Chunk; floor = FL; warm = 1; delay = R(0, .15f); Put(alp); } Pillars(g, C, 2, 40, 4.6f, 3.4f, 1, .4f); break;
            // ---- Starweaver
            case "sky": Mark(2, g, 3.4f * S, 2.8f, C, 1.6f); Mark(2, g, 1.9f * S, 2.8f, White, .7f, .1f); Pillars(g, C, 2.4f, 46, 2.6f, 11, 1, 1.2f); Flash(p, C, 34, 1, 18); for (int i = Cnt(40); i > 0; i--) { At(p); var d = U.Dir(Random.value * U.Tau); pos += d * R(.6f, 2.6f) * S + Vector3.up * R(0, 2.6f); vel = new Vector3(-d.z, .3f, d.x) * 2; Col(U.Chance(.3f) ? White : C, R(1.5f, 3)); life = R(.9f, 1.8f); s0 = R(.1f, .3f); s1 = .02f; frame = Star; fin = .3f; delay = R(0, .6f); floor = NoFloor; Put(add); } break;
            case "warp": Shine(p, White, 2, .5f, .22f, Star, 4); Shine(p, C, 1.6f, 2.8f, .3f, RingF, .1f); Flash(p, C, 60, .3f); for (int i = Cnt(54); i > 0; i--) { var d = Random.onUnitSphere; At(p + d * (1.9f * S)); vel = -d * 5.4f + Vector3.Cross(d, Vector3.up) * 3; Col(U.Chance(.2f) ? White : C, R(1.5f, 3.4f)); life = R(.2f, .42f); s0 = R(.06f, .16f); s1 = .01f; stretch = .05f; frame = U.Chance(.3f) ? Star : Streak; floor = NoFloor; Put(add); } Pillars(g, C, 2.2f, 18, .5f, 7, .5f, .1f); Mark(2, g, 1.5f * S, 1.1f, C, 1.4f); break;
            case "frost":
                Mark(0, g, 6.4f * S, .7f, C, 1.6f); Mark(6, g, 5 * S, 3.4f, C, 1.3f); Dome(p.Up(.3f), C, 1.1f, 6 * S, .6f); Flash(p, C, 45, .6f, 20); { float s = S; for (int m = Cnt(60), i = 0; i < m; i++) { float q = Rt(Random.value) * 5.6f * s; At(g + U.Dir(i * 2.4f) * q); delay = q * .035f; vel = U.Dir(i * 2.4f) * .8f + Vector3.up * R(3, 6.5f); Col(Color.Lerp(C, White, .5f), R(.7f, 1.2f)); life = R(.5f, .9f); s0 = R(.2f, .55f); s1 = s0 * .5f; stretch = .06f; grav = 13; frame = Shard; floor = FL; warm = .3f; Put(alp); } } Smoke(p, .75f, .87f, .96f, .34f, 18, 1.8f, 1.8f, 5, .3f, 1.6f); for (int i = Cnt(46); i > 0; i--) { At(g + new Vector3(R(-5, 5) * S, R(.4f, 3), R(-5, 5) * S)); vel.y = R(-.5f, .1f); Col(White, R(.8f, 1.8f)); life = R(1, 2.4f); s0 = R(.05f, .13f); s1 = s0 * .6f; turb = .3f; fin = .2f; frame = U.Chance(.4f) ? Star : Ember; floor = NoFloor; Put(add); } break;
            // ---- Lanternkeeper
            case "dawnlight": Flash(p.Up(1), C, 36, 1.2f, 24); Mark(2, g, 3.2f * S, 2.4f, C, .9f); Mark(0, g, 6 * S, 1, C, .6f); Mark(0, g, 4 * S, 1, White, .25f, .15f); Pillars(g, C, 2.6f, 70, 1.8f, 9, 1.1f, .5f); Pillars(g, White, 1.6f, 14, .5f, 13, .9f, .3f); Motes(p, C, 3, 60, 2.6f, h: .8f, swirl: 1.6f, rise: 2.6f, len: 1.6f, wait: .6f, wob: .3f); Shine(p.Up(1.1f), C, 1.1f, 4, .9f); Shine(p.Up(1.1f), White, 1.6f, 2.6f, .5f, Star, 1.8f); break;
            case "wings": for (int m = Cnt(34), i = 0; i < m; i++) { At(p); float a = i * U.Tau / m * 3; var d = U.Dir(a); pos += d * .3f; vel = d * R(1, 3.4f) + new Vector3(-d.z, R(.8f, 2.4f), d.x) * 1.5f; Col(C, R(1.8f, 3.4f)); life = R(.7f, 1.5f); s0 = R(.09f, .2f); s1 = .02f; drag = 1.6f; turb = .5f; grav = -.5f; frame = Ember; floor = NoFloor; delay = R(0, .15f); Put(add); } Flames(p, C, 1, 8, .7f, 1.4f, .2f); Shine(p, C, 1.2f, 1.8f, .4f); break;
            default: Debug.LogError("no burst " + kind); break;
        }
    }
}
/** Lights and dust around one hero, drawn on every machine from what its body does; nothing of this is sent. */
public class Flair
{
    readonly HeroModel m; string id = "dawnblade"; Color c; float t, gap, spark, stride; public Flair(HeroModel m) => this.m = m; public void Set(Rpg.Class k) { id = k.id; c = k.color; }
    static bool Every(ref float gap, float dt, float each) { if ((gap -= dt) > 0) return false; gap = Mathf.Max(gap + each, 0); return true; }
    /** step: how far along two paces, 0..1; move: the one-shot move that plays, k how far it is. */
    public void Update(float dt, string kind, float speed, float step, bool ground, string move, float k)
    {
        if (dt <= 0 || Game.cam && (Game.cam.transform.position - m.root.position).sqrMagnitude > 1600) return; t += dt; var p = m.root.position; var tip = m.weaponTip.position; bool swing = move != null && k is > .2f and < .85f;
        switch (id)
        {
            case "stoneheart":
                if (Mathf.Floor(step * 2) != Mathf.Floor(stride * 2) && ground && speed > 1) Fx.Step(p, speed > 6 ? 1.2f : .7f); stride = step; if (move == "ram" && Every(ref spark, dt, .02f)) { var f = m.root.forward; var side = m.root.right * Random.Range(-.8f, .8f); Fx.Step(p + side, 1); Fx.Wisp(p + f * .9f + side + Vector3.up * Random.Range(.3f, 1.8f), -f * 7 + side * 3, c, 2.4f, .16f, .3f, 3); Fx.Wisp(p + f * 1.1f + Vector3.up, f * 14, c, .5f, 1.5f, .1f, 2); }
                if (Every(ref gap, dt, swing ? .03f : .22f)) { var q = swing ? Vector3.Lerp(m.weaponBase.position, tip, Random.value) : p + Vector3.up * Random.Range(.9f, 1.6f) + Random.insideUnitSphere * .35f; Fx.Wisp(q, Vector3.up * Random.Range(.2f, .9f), c, 1.8f, .06f, .7f, 0, .25f, swing ? 6 : -.4f); } break;
            case "starweaver":
                if (Every(ref gap, dt, .035f)) for (int i = 0; i < 2; i++) { float a = t * (move != null ? 6.5f : 2.3f) + i * Mathf.PI; Fx.Wisp(p + new Vector3(Mathf.Cos(a) * .72f, 1.05f + .3f * Mathf.Sin(a * .7f + i * 2), Mathf.Sin(a) * .72f), Vector3.zero, i == 0 ? c : Color.Lerp(c, Color.white, .6f), 1.7f, .1f, .42f, Random.value < .2f ? 1 : 0); }
                if (Every(ref spark, dt, swing ? .02f : .11f)) { Fx.Wisp(tip + Random.insideUnitSphere * .07f, Random.insideUnitSphere * (swing ? 1.6f : .3f), c, 2, .11f, .55f, 1, .2f); if (ground && !swing) Fx.Wisp(p + new Vector3(Random.Range(-.3f, .3f), .1f, Random.Range(-.3f, .3f)), Vector3.up * .25f - m.root.forward * (speed * .1f), c, .5f, .34f, .5f, 2); } break;
            case "lanternkeeper":
                if (Every(ref gap, dt, .16f)) { float a = Random.value * U.Tau, r = Random.Range(.5f, 1.3f); Fx.Wisp(p + new Vector3(Mathf.Cos(a) * r, Random.Range(.4f, 2), Mathf.Sin(a) * r), new Vector3(-Mathf.Sin(a), Random.Range(-.1f, .3f), Mathf.Cos(a)) * .5f, c, 1.8f, .07f, 1.7f, 0, .4f); }
                if (Every(ref spark, dt, swing ? .02f : .07f)) { var q = kind == "lantern" ? Vector3.Lerp(m.weaponBase.position, tip, .5f) : tip; Fx.Wisp(q + Random.insideUnitSphere * .05f, Vector3.up * Random.Range(.3f, 1) + Random.insideUnitSphere * .3f, c, 2, swing ? .13f : .09f, .6f, 0, .3f, -.5f); if (kind == "lantern") Fx.Wisp(q, Vector3.zero, c, .35f, .55f, .16f, 2); } break;
            default:
                if (swing && Every(ref spark, dt, .02f)) Fx.Wisp(Vector3.Lerp(m.weaponBase.position, tip, Random.Range(.4f, 1)), Random.insideUnitSphere * .8f + m.root.forward, m.Tint, 2.2f, .09f, .35f, Random.value < .15f ? 1 : 0, 0, 1); else if (speed > 7 && Every(ref gap, dt, .04f)) Fx.Wisp(p + new Vector3(Random.Range(-.3f, .3f), Random.Range(.1f, 1.4f), Random.Range(-.3f, .3f)), -m.root.forward * 2, m.Tint, 1.6f, .07f, .4f, 3); break;
        }
    }
}
