// The scenes that take the camera: how bosses enter and end, the timing ring before an execution, and the four oldest executions, the others are in Executions.cs. The scenes of the last fight in Duel.cs.
using System; using System.Collections.Generic; using UnityEngine; using Random = UnityEngine.Random;
public partial class Cinema
{
    class Shot { public float dur, h0, h1, fov, speed = 1; public string on; public Vector3 a, b; public (float t, string cue)[] cues; }
    static Shot S(float dur, string on, Vector3 a, Vector3 b, float h0, float h1, float fov, float speed, params (float, string)[] cues) => new() { dur = dur, on = on, a = a, b = b, h0 = h0, h1 = h1, fov = fov, speed = speed, cues = cues };
    // Boss shots are measured in boss heights, hero shots in metres: toward the other one, sideways, up. The shots are in Shots.cs.
    Shot[] shots; int n, cue; float t, climb, form, silk; Prop strand; Vector3 knot; Action<float> show; bool dying; Foe e; Action done; Vector3 f, s, cam, look; Finish fin; public Dial dial;
    public class Dial { public const float Turn = 1.7f, Arc = 18; public float from, angle, rest; public string state = "run"; public void Step(float dt, bool press) { if (state != "run") return; angle += 360 / Turn * dt; if (press) state = angle >= from && angle <= from + Arc ? "hit" : "miss"; else if (angle >= 360) state = "miss"; } }
    Action<bool> dialDone; static Player P => Game.player; static bool Press => Game.input.Pressed("jump") || Game.input.Pressed("pause"); static bool Skip => cut || !Shared && Press;
    /** Shared: the whole party watches, and it ends early only when everyone wants to. */
    public static bool Shared; static bool cut, voted; Friend star; public static void Fresh(bool shared) { cut = voted = false; Shared = shared; } public bool Active => shots != null || fin != null || show != null || dial != null;
    /** Ends whatever runs, at once. */
    public void Cut() { if (dial != null) { dial = null; Game.ui.Dial(null); } cut = true; for (int i = 0; i < 4 && Active; i++) Update(.35f); cut = false; }
    /** The friend this scene is about has left. */
    public void Left(Friend f) { if (star != f) return; star = null; Cut(); }
    void Act(string n, float d) => (star?.Model ?? P.model).Play(n, d); void Puppet(float dt, Vector3 at, float y) { if (star != null) { star.Puppet(dt, at, y); P.Hold(dt, e.pos); } else P.Puppet(dt, at, y); }
    public bool Finishing => fin != null || show != null;

    void Play(Foe b, Shot[] what, bool death, Action fn) { e = b; shots = what; dying = death; done = fn; n = cue = 0; t = climb = form = silk = 0; f = (P.pos - b.pos).Y(0); f = f.sqrMagnitude > .01f ? f.normalized : U.Dir(b.yaw); s = new Vector3(-f.z, 0, f.x); if (!death) { b.yaw = U.Yaw(f); b.Settle(); } Calm(); Aim(0); }
    public void Entrance(Foe b, Action fn) => Play(b, Wakes[b.type], false, fn); public void Death(Foe b, Action fn) => Play(b, Falls[b.type], true, fn);
    // what moves the boss while it enters: a way through the air or over the ground, lights that gather, and things that happen a moment later
    Func<float, Vector3> route; float routeT, routeDur, pace, bank; Quaternion heading; bool turns; readonly List<Fx.Shot> motes = new(); float gather; readonly List<(float t, Action fn)> soon = new(); void Soon(float after, Action fn) => soon.Add((after, fn));
    void Way(float dur, Func<float, Vector3> at, float speed = 0, bool turn = false) { route = at; bank = 0; heading = e.model.root.rotation; routeT = 0; routeDur = dur; pace = speed; turns = turn; }
    void Entering(float dt)
    {
        for (int i = soon.Count - 1; i >= 0; i--) { var (w, fn) = soon[i]; w -= dt; if (w <= 0) { soon.RemoveAt(i); fn(); } else soon[i] = (w, fn); }
        if (gather > 0) { gather = Mathf.Max(0, gather - dt); float k = 1 - gather / 1.7f; for (int i = 0; i < motes.Count; i++) motes[i].MoveTo(e.pos + U.Dir(i * 2.4f + 6 * k * k) * Mathf.Lerp(11, .4f, k * k) + Vector3.up * (e.height * .55f + Mathf.Sin(i * 1.7f + k * 4) * Mathf.Lerp(4, .3f, k))); if (gather <= 0) NoMotes(); }
        if (route == null || !e.model.root) return; routeT += dt; float q = Mathf.Min(1, routeT / routeDur); var at = e.pos + route(q); var d = at - e.model.root.position; var old = heading; bool on = turns && d.Y(0).sqrMagnitude > 1e-5f && q < .93f; heading = Quaternion.Slerp(old, on ? Quaternion.LookRotation(d.Y(d.y * .5f)) : Quaternion.Euler(0, e.yaw * Mathf.Rad2Deg, 0), 1 - Mathf.Exp((on ? -7 : -8) * dt)); if (turns && dt > 0) bank = U.Damp(bank, on ? Mathf.Clamp(-Mathf.DeltaAngle(old.eulerAngles.y, heading.eulerAngles.y) / dt * .45f, -55, 55) : 0, 5, dt); e.model.root.rotation = heading * Quaternion.Euler(0, 0, bank); /* leans into its turns */ e.model.root.position = at; if (q >= 1) route = null;
    }
    void NoMotes() { foreach (var m in motes) m.Destroy(); motes.Clear(); } void Calm() { route = null; pace = gather = 0; soon.Clear(); NoMotes(); }
    void Slam(float k = 1) { Snd("slam", k); Burst("dust", 3 * k); Burst(e.def.fx, 2.5f * k); Fx.Burst("quake", e.pos, e.def.color, .55f * k * Mathf.Sqrt(e.height / 3)); Fx.Shake(.6f * k, .6f); }
    void Burst(string k, float scale, float up = .2f) => Fx.Burst(k, e.pos.Up(up), null, scale); void Snd(string k, float v = 1, float r = 1) => Game.sound.Play(k, v, e.pos, r);
    void Cue(string c)
    {
        switch (c)
        {
            case "climb": Arrive(); climb = 1.8f; e.model.Play("spawn", 2.6f); Burst("dust", 2.5f); Snd("slam", .6f); Fx.Shake(.25f, 1.9f); break;
            case "crumble": Snd("stone_crumble"); Burst("stone", 1.4f); break; case "roar": e.model.Play("roar", 2.6f); Snd("boss_roar"); Burst("dust", 3); Burst(e.def.fx, 2.5f, e.height * .5f); Fx.Shake(.45f, 1.6f); for (int i = 0; i < 3; i++) Soon(.35f + i * .4f, () => { Fx.Burst("shout", e.pos.Up(e.height * .6f), e.def.color, .5f * Mathf.Sqrt(e.height)); Fx.Shake(.3f, .35f); }); break;
            case "iced": // it has slept in the ice
                Arrive(); for (int i = 0; i < 9; i++) { var d = U.Dir(i * U.Tau / 9); Fx.Rise(e.pos + d * (e.radius + .7f), e.height * (.85f + .3f * Mathf.Sin(i * 5)), d * -.13f, 2.45f, 0, U.Hex(0x7fd8ff), true); } Burst("ice", 3); Snd("ice_cast"); Fx.Shake(.2f, 1); break;
            case "shatter": e.model.Play("attack1", 1.5f); Snd("ice_hit"); Snd("explosion"); for (int i = 0; i < 4; i++) Burst("ice", 3.5f, e.height * (.15f + i * .25f)); Fx.Burst("frost", e.pos.Up(.5f), U.Hex(0x7fd8ff), 1.1f); Fx.Shake(.8f, .7f); break;
            case "stride": // on foot, through the fire
                {
                    Arrive(); var from = f * -10; Way(2.9f, k => from * (1 - k), 10 / 2.9f); for (int i = 0; i < 6; i++) { int j = i; Soon(.25f + i * .46f, () => { var p = e.pos + from * (1 - (j * .46f + .25f) / 2.9f); Snd("slam", .45f); Fx.Shake(.25f, .2f); Fx.Burst("dust", p, null, 1.6f); foreach (int o in new[] { -1, 1 }) { var q = p + s * (o * (e.radius + 2)); Fx.Burst(e.def.fx, q.Up(.3f), null, 2.6f); Fx.Burst("sunfall", q, e.def.color, .7f); } Snd("fire_cast", .5f); }); } break;
                }
            case "tunnel": // something moves under the sand, in a circle that gets smaller
                for (int i = 0; i < 20; i++) { int j = i; Soon(i * .1f, () => { float k = j / 20f; var p = e.pos + (f * Mathf.Cos(k * 7) + s * Mathf.Sin(k * 7)) * (11 * (1 - k)); p.y = Game.phys.Ground(p.x, p.z, e.pos.y + 2); Fx.Burst("upheaval", p, e.def.color, .75f); Fx.Burst(e.def.fx, p, null, 1.4f); Snd("stone_crumble", .4f); Fx.Shake(.1f + k * .3f, .2f); }); } break;
            case "leapout": Arrive(); e.model.Play("attack2", 1.6f); Snd("explosion"); Slam(.8f); { float h = e.height; Way(1.05f, k => Vector3.up * (h * (-1.2f * (1 - k) + 7.5f * k * (1 - k)))); } Soon(1.05f, () => Slam()); break;
            case "flight": // over the hero's head, around the summit and down
                {
                    Arrive(); e.model.Play("cast", 2.6f); Snd("boss_roar"); Vector3 a = f * 32 + Vector3.up * 19, b = f * -6 + s * 8 + Vector3.up * 12, c2 = f * -46 - s * 26 + Vector3.up * 30, d = Vector3.zero; Way(4.4f, k => { float q = U.Smooth(0, 1, k) * .35f + k * .65f, r = 1 - q; return a * (r * r * r) + b * (3 * r * r * q) + c2 * (3 * r * q * q) + d * (q * q * q); }, 0, true); for (int i = 0; i < 5; i++) Soon(.35f + i * .75f, () => { Snd("swing_heavy", 1, .6f); Fx.Shake(.25f, .3f); });
                    for (int i = 0; i < 9; i++) Soon(.6f + i * .12f, () => { var m = e.model.muzzle ? e.model.muzzle.position : e.model.root.position; Fx.Burst("fire", m, null, 3); }); Soon(3.3f, () => e.model.Play("attack2", 1.9f)); Soon(4.35f, () => Slam(1.2f)); break;
                }
            case "gather": gather = 1.7f; for (int i = 0; i < 9; i++) motes.Add(new Fx.Shot("fireball", e.pos + U.Dir(i * 2.4f) * 11, e.def.color, .7f)); Fx.Mark(2, e.pos, e.radius + 4, 3.4f, e.def.color, 1.6f); Fx.Mark(2, e.pos, e.radius + 1.6f, 3.2f, e.def.color, 1.2f, .4f); Snd("aegis", .8f, .7f); Fx.Shake(.15f, 1.7f); break;
            case "swing": e.model.Play(e.model.Has("slam") ? "slam" : "attack2", 1.4f); Soon(.7f, () => Slam()); break;
            case "farewell": Farewell(); break; case "blow": if (dying) { e.model.Surge(e.def.color); for (int i = 0; i < 5; i++) Soon(.08f + i * .13f, () => { var at = e.pos + U.Dir(Random.value * U.Tau) * (e.radius * .7f) + Vector3.up * (e.height * Random.Range(.2f, .85f)); Fx.Burst("loosed", at, e.def.color, .8f); Snd("crit", .5f, .7f); }); } Burst(e.def.fx, 2, e.height * .5f); Fx.Shake(.5f, .6f); break; case "fall": Snd("slam"); Burst("dust", 3); Fx.Shake(.6f, .8f); break; case "burst": Snd(e.type switch { "mossking" or "scorpion" or "medusa" => "stone_crumble", "jotunn" => "ice_hit", "kitsune" => "nova", "broodmother" => "enemy_death_big", _ => "explosion" }); Burst(e.def.fx, 3, e.height * .2f); Fx.Shake(.3f, .6f); break;
            case "rift": Arrive(); form = 1; e.model.Play("spawn", 2.6f); e.model.Dissolve(1); Snd("nova", .7f); Burst("magic", 4, e.height * .6f); Burst("nova", 2, e.height * .5f); Fx.Shake(.2f, 1.2f); break; // out of thin air
            case "thread": Arrive(); e.model.Play("spawn", 4.2f); silk = .001f; Snd("growl_wraith", .7f); break; case "crack": Snd("ice_hit"); Burst("ice", 1.6f); break;
            case "flame": Snd("fire_cast"); Fx.Burst("nova", e.pos.Up(e.height * .6f), e.def.color, 1.6f); Fx.Burst("magic", e.pos.Up(e.height * .6f), e.def.color, 3, default, 60); break;
            case "triumph": P.model.Play("levelup", 1.8f); break; case "fallen": Game.ui.Banner(e.name + " has fallen"); break;
        }
    }
    void Arrive() { e.hidden = false; e.model.Show(true); }
    void End() { strand?.Hide(); Calm(); if (!dying) { e.hidden = false; e.model.Show(true); e.model.Dissolve(0); e.Sync(); e.t = e.stateDur - 2; P.TakeCamera(e, 1); } shots = null; var fn = done; done = null; fn(); }
    void Aim(float k)
    {
        var x = shots[n]; bool own = x.on is "boss" or "site" /* in metres */; float m = x.on == "boss" ? e.height : 1, side = !own || x.on == "site" && Vector3.Dot(f, Game.I.stage.sun.transform.forward) > .3f /* never into the sun */ ? -1 : 1; var b = own ? e.pos : P.pos; Vector3 At(Vector3 o) => b + f * (o.x * m * side) + s * (o.y * m) + Vector3.up * (o.z * m); cam = Vector3.Lerp(At(x.a), At(x.b), k); float h = Mathf.Lerp(x.h0, x.h1, k); if (x.on == "hero") look = b.Up(h); else { look = dying || !e.model.root ? e.pos : e.model.root.position; look.y = Mathf.Max(look.y, e.pos.y) + h * (x.on == "site" ? 4 : e.height); } Place(x.fov, .8f);
    }
    /** Puts the camera at cam, looking at look, in front of any wall between the two. */
    void Place(float fov, float min) { var d = cam - look; float l = d.magnitude; d /= l; var h = Game.phys.Ray(look, d, l + .3f, true); if (h.any) cam = look + d * Mathf.Max(min, h.dist - .3f); cam.y = Mathf.Max(cam.y, Game.phys.HeightAt(cam.x, cam.z) + .3f); var c = Game.cam; c.transform.position = cam + (Game.settings.shake ? Fx.shake : Vector3.zero); c.transform.LookAt(look); c.fieldOfView = fov; }

    /** @returns how fast the rest of the world runs meanwhile */
    public float Update(float dt)
    {
        if (dial != null)
        {
            P.Hold(dt, e.pos); e.model.Update(dt * .3f); Game.ui.Dial(dial); if (dial.state != "run") { if ((dial.rest -= dt) > 0) return .3f; bool ok = dial.state == "hit"; dial = null; Game.ui.Dial(null); dialDone(ok); return .3f; }
            dial.Step(dt, Game.input.Pressed("jump")); if (dial.state == "run") return .3f; bool hit = dial.state == "hit"; dial.rest = hit ? .3f : .6f; Game.sound.Play(hit ? "crit" : "block"); if (hit) Fx.Shake(.3f, .25f); return .3f;
        }
        if (Shared && !voted && Press) { voted = true; Net.Vote(); }
        if (show != null) { show(dt); return 1; } if (fin != null) { fin.Update(dt); return fin?.slowNow ?? 1; } if (shots == null) return 1; if (Skip) { End(); return 1; } t += dt; var x = shots[n]; while (cue < x.cues.Length && t >= x.cues[cue].t) Cue(x.cues[cue++].cue);
        if (e.model.root) e.model.root.position = e.pos; if (climb > 0) { climb -= dt; e.model.root.position = e.pos.Up(-e.height * 1.15f * Mathf.Pow(Mathf.Max(0, climb / 1.8f), 1.6f)); if (Random.value < dt * 14) Burst(e.def.fx, 1.6f); }
        Entering(dt * x.speed);
        if (silk > 0) { silk += dt; float up = Mathf.Pow(Mathf.Max(0, silk - 3.1f), 2) * 22; if (up == 0 && e.model.muzzle) knot = e.model.muzzle.position; strand ??= new Prop("thread", 0, 0); strand.on = up < 44; strand.pos = knot.Up(up); strand.to = knot.Up(45); strand.Draw(dt); } // she comes down on it; once she stands it snaps
        if (form > 0) { form = Mathf.Max(0, form - dt / 1.7f); e.model.Dissolve(form); if (Random.value < dt * 10) Burst("magic", 1.6f, e.height * Random.value); }
        P.Hold(dt * x.speed, e.pos); Game.foes.Update(dt * x.speed); foreach (var o in Game.foes.list) if (o.alive && !o.asleep && !o.hidden) { o.model.Locomotion(o == e && route != null ? pace : 0); o.model.Update(dt); } Aim(U.Smooth(0, 1, Mathf.Min(1, t / x.dur))); if (t >= x.dur) { n++; t = cue = 0; if (n >= shots.Length) End(); } return x.speed;
    }
    public void Timing(Foe b, Action<bool> fn) { e = b; dialDone = fn; dial = new Dial { from = 110 + Random.value * 195 }; Game.sound.Play("aegis", .5f); }
    public void Finisher(Foe b, Action fn, int which = -1, Friend by = null) { e = b; star = by; style = which >= 0 ? which : Style(by?.Kind ?? P.kindId); fin = new Finish(this, b, style, () => { fin = null; star = null; fn(); }); }

    // ---------------------------------------------------------------- the executions
    partial class Finish
    {
        const int N = 18, Cuts = 11; const float Leap = 1.15f, Apex = 1.85f, Rain = 3.1f, Dive = 4.15f; readonly Cinema C; readonly Foe e; readonly int kind; readonly Action done; readonly GameObject group = new("Execution"); readonly GameObject big, pillar; readonly GameObject[] small = new GameObject[N], runes = new GameObject[5], waves = new GameObject[3], cuts = new GameObject[Cuts]; readonly Dictionary<GameObject, Material> mats = new(); readonly Color col;
        readonly float D, H, back; float hit, end, slowA, slowB, hold = .3f; readonly Vector3 c, f, s, p0, top; readonly Vector3[] from = new Vector3[N], to = new Vector3[N], path = new Vector3[Cuts + 1]; readonly List<(float t, Action fn)> cues = new(); Vector3 hero; float t, yaw, slow, lift; int cue, fallen; bool struck; public float slowNow => t > slowA && t < slowB ? .5f : 1;
        static readonly Dictionary<string, float[]> Half = new() { ["sword"] = new[] { 0, 0, .026f, .12f, .03f, .4f, .036f, .74f, .06f, .755f, .15f, .73f, .16f, .755f, .05f, .79f, .012f, .8f, .012f, .94f, .028f, .965f, 0, 1 }, ["axe"] = new[] { 0, .02f, .03f, .06f, .13f, .05f, .24f, -.02f, .29f, .15f, .24f, .32f, .13f, .25f, .03f, .24f, .018f, .27f, .018f, .97f, 0, 1 }, ["spear"] = new[] { 0, 0, .06f, .15f, .03f, .25f, .09f, .3f, .02f, .32f, .014f, .35f, .014f, .97f, 0, 1 }, ["hammer"] = new[] { 0, 0, .17f, 0, .2f, .03f, .2f, .19f, .17f, .22f, .04f, .22f, .02f, .25f, .02f, .96f, 0, 1 } };
        static Mesh Blade(string k) { var h = Half.TryGetValue(k, out var q) ? q : Half["sword"]; int n = h.Length / 2; var v = new Vector3[n * 2]; var no = new Vector3[n * 2]; var ix = new List<int>(); for (int i = 0; i < n; i++) { v[i * 2] = new(-h[i * 2], h[i * 2 + 1]); v[i * 2 + 1] = new(h[i * 2], h[i * 2 + 1]); float w = Mathf.Min(1.2f, h[i * 2] * 12); no[i * 2] = new Vector3(-w, 0, 1).normalized; no[i * 2 + 1] = new Vector3(w, 0, 1).normalized; if (i > 0) ix.AddRange(new[] { i * 2 - 2, i * 2 - 1, i * 2, i * 2, i * 2 - 1, i * 2 + 1 }); } return new Mesh { vertices = v, normals = no, triangles = ix.ToArray() }; }
        static Mesh Flat(float r0, int seg) { var v = new List<Vector3>(); var no = new List<Vector3>(); var ix = new List<int>(); for (int i = 0; i <= seg; i++) { float a = i * U.Tau / seg, o = seg == 4 ? Mathf.Sqrt(2) : 1; v.Add(U.Dir(a) * r0); v.Add(U.Dir(a) * o); no.Add(Vector3.up); no.Add(Vector3.up); if (i > 0) ix.AddRange(new[] { i * 2 - 2, i * 2 - 1, i * 2, i * 2, i * 2 - 1, i * 2 + 1 }); } return new Mesh { vertices = v.ToArray(), normals = no.ToArray(), triangles = ix.ToArray() }; }
        GameObject Part(Mesh m, int k) { var mat = Fx.Mat("Finish"); mat.SetFloat("_Kind", k); mat.SetVector("_Col", col); mat.SetFloat("_K", 1); var g = Fx.New("part", m, mat, group.transform); mats[g] = mat; g.SetActive(false); return g; }
        float K(float a, float b) => U.Smooth(0, 1, Mathf.Clamp01((t - a) / (b - a))); static float L(float a, float b, float k) => Mathf.LerpUnclamped(a, b, k); Vector3 At(float a, float b, float y) => c + f * a + s * b + Vector3.up * y;
        void Sfx(string n, float v = 1) => Game.sound.Play(n, v, c); void B(string k, Vector3 p, float scale, int count = 20) => Fx.Burst(k, p, k is "explosion" or "stone" or "dust" ? null : col, scale, default, count); void Pose(string n, float d) => C.Act(n, d); void On(float at, Action fn) => cues.Add((at, fn)); void Flash() => e.model.Flash(); void Strikes() { Vector3 x = At(0, 0, lift + 1.5f); B("crit", x, 1.2f); B("spark", x, 1.6f); }

        public Finish(Cinema owner, Foe boss, int style, Action fn)
        {
            C = owner; e = boss; kind = style; done = fn; c = e.pos; D = e.radius + 5; f = ((C.star?.pos ?? P.pos) - c).Y(0); f = f.sqrMagnitude < .1f ? Vector3.forward : f.normalized; var l = Game.level; if (U.Flat(c + f * D, l.arena) > l.arenaRadius - 1) f = (l.arena - c).Y(0).normalized; s = new Vector3(-f.z, 0, f.x); p0 = At(D, 0, 0); p0.y = Game.phys.Ground(p0.x, p0.z, c.y + 1.5f); H = Mathf.Max(11, e.height * 1.5f + 6); top = At(3, 0, H); back = U.Yaw(-f); col = C.star?.Tint ?? P.Tint; col *= 1.1f / Mathf.Max(col.r, col.g, col.b, .01f);
            var weapon = C.star?.Kind ?? P.kindId; var m = Blade(weapon is "axe" or "spear" ? weapon : "sword"); big = Part(m, 0); for (int i = 0; i < N; i++) { small[i] = Part(m, 0); float a = L(-1.75f, 1.75f, i % 9 / 8f), r = i < 9 ? 5 : 7.2f; from[i] = At(5.5f + (i < 9 ? 0 : 1.5f), Mathf.Sin(a) * r, H + Mathf.Cos(a) * r * .8f + 1.5f); float b = i * 2.4f, q = Mathf.Sqrt((i + .5f) / N) * (e.radius + 3); to[i] = At(Mathf.Cos(b) * q, Mathf.Sin(b) * q, .4f); }
            var seal = Flat(0, 4); for (int i = 0; i < 5; i++) runes[i] = Part(seal, 1); pillar = Part(Fx.Tube(Vector2.one), 2); var ring = Flat(.7f, 72); for (int i = 0; i < 3; i++) waves[i] = Part(ring, 3); var cut = new Mesh { vertices = new[] { new Vector3(-.013f, 0), new(.013f, 0), new(-.013f, 1), new(.013f, 1) }, normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, triangles = new[] { 0, 1, 2, 2, 1, 3 } };
            for (int i = 0; i <= Cuts; i++) { if (i < Cuts) cuts[i] = Part(cut, 4); float a = i * 2.72f, r = i > 0 && i < Cuts ? e.radius + 4 : D; path[i] = i == 0 || i == Cuts ? p0 : At(Mathf.Cos(a) * r, Mathf.Sin(a) * r, i % 2 == 1 ? Mathf.Min(3.2f, e.height * .6f) * Mathf.Abs(Mathf.Sin(i * 1.7f)) : .1f); }
            if (kind is 0 or 1 or 3) { On(0, () => { Pose("charge", 30); Sfx("aegis"); B("levelup", p0, 1); }); On(.7f, () => { B("magic", p0, 2.4f, 60); Sfx("levelup", .7f); }); }
            if (kind == 0) // Dawnfall: up into the sky, a rain of blades, then the great one
            {
                hit = 4.45f; end = 6.5f; slowA = Apex; slowB = Rain; On(Leap, () => { B("nova", p0, 1.5f); B("slam", p0, 2); Sfx("jump"); Sfx("slam"); Fx.Shake(.4f, .4f); }); On(Apex, () => { Sfx("nova"); B("magic", top, 4, 70); }); On(2.5f, () => { Sfx("wave"); Fx.Shake(.15f, .8f); }); On(Dive, () => { Pose("heavy", .7f); Sfx("swing_heavy"); Sfx("boss_roar", .5f); }); On(hit, Strike); On(hit + .35f, Second); On(hit + .5f, () => Pose("land", .9f)); On(hit + 1.35f, () => Pose("flourish", 1.6f));
            }
            else if (kind == 1) // Thousand Cuts: a dozen dashes too fast to follow, a breath of silence, then every cut opens at once
            {
                hit = 4.3f; end = 6.1f; slowA = 3.1f; slowB = 4.3f; for (int k = 0; k < Cuts; k++) { int i = k; On(1.05f + i * .17f, () => { Pose("attack" + (1 + i % 3), .26f); Sfx(i % 2 == 1 ? "swing" : "swing_heavy", .7f); Sfx("exec_shing", .45f); var x = At(0, 0, 1.2f + i % 3 * .6f); B("crit", x, 1.3f); B("spark", x, 1.8f); Flash(); Fx.Shake(.3f, .14f); }); } On(3, () => { Pose("land", .8f); Sfx("land"); B("dust", p0, 1.4f); }); On(3.6f, () => { Pose("flourish", 1.4f); Sfx("swing", .4f); }); On(hit, () => { Sfx("shield_break"); Strike(); }); On(4.65f, Second);
            }
            else if (kind == 2) // Judgement: five seals open above the boss and the sky comes down through them
            {
                hit = 3.75f; end = 6.5f; slowA = 2.5f; slowB = 3.3f; hold = 1.3f; On(0, () => { Pose("levelup", 3.4f); Sfx("aegis"); B("levelup", p0, 1); }); On(.8f, () => { B("magic", p0, 2.4f, 60); Sfx("levelup", .7f); }); for (int k = 0; k < 5; k++) { int i = k; On(1.05f + i * .27f, () => { Game.sound.Play("exec_bell", .5f + i * .1f, c, .8f + i * .12f); B("magic", At(0, 0, 5 + i * 4.5f), 2 + i * .4f, 24); Fx.Shake(.12f + i * .05f, .25f); }); }
                On(3.3f, () => { Pose("cast", 1.1f); Sfx("fire_cast"); }); On(hit, Strike); for (int k = 0; k < 4; k++) { int i = k; On(hit + .25f * (i + 1), () => { Second(); B("crit", At(Mathf.Cos(i * 2.4f) * 2, Mathf.Sin(i * 2.4f) * 2, 1), 3); Fx.Shake(.8f, .35f); Flash(); }); } On(5.3f, () => Pose("flourish", 1.2f));
            }
            else if (kind > 3) Script(); else // Maelstrom: a wheel of blades lifts the boss off its feet, closes on it and throws it down
            {
                hit = 4.55f; end = 6.6f; slowA = 3.35f; slowB = 3.65f; On(1, () => { Pose("nova", 1.2f); Sfx("nova"); Fx.Shake(.15f, .6f); B("nova", p0, 1.5f); }); for (int k = 0; k < 9; k++) { int i = k; On(1.9f + i * .16f, () => { Strikes(); Sfx(i % 2 == 1 ? "swing" : "exec_shing", .55f); Flash(); Fx.Shake(.2f, .15f); }); }
                On(3.55f, () => Pose("cast", 1)); On(3.7f, () => { var x = At(0, 0, lift + 1.5f); B("crit", x, 4); B("magic", x, 3, 60); Sfx("crit"); Sfx("hit_metal"); Flash(); Fx.Shake(.6f, .3f); }); On(4.25f, () => { Pose("heavy", .7f); Sfx("swing_heavy"); }); On(hit, Strike); On(4.9f, Second); On(5.6f, () => Pose("flourish", 1.4f));
            }
            Game.sound.Play("exec_rise", .75f, c, 4.5f / hit); Update(0);
        }
        void Second() { B("aftershock", c, 2.4f); Sfx("explosion", .55f); Fx.Shake(.4f, .5f); }
        static readonly string[] Voice = { "choir", "shing", "choir", "shing", "stone", "stone", "stone", "star", "star", "bell", "choir", "bell" };
        void Strike() { if (struck) return; struck = true; var x = c.Up(1); B("cataclysm", c, 3); B("crit", x, 3); B(kind is 4 or 5 or 6 ? "quake" : kind is 2 or 7 or 8 ? "starburst" : kind >= 9 ? "embers" : "stars", x, 3, 60); Sfx("exec_boom"); Sfx("exec_" + Voice[kind], .9f); Sfx("crit", .7f); Fx.Shake(1.2f, 1.2f); Game.foes.Finish(e); }
        void Put(GameObject g, Vector3 p, Vector3 scale, float k, float turn = 0) { g.SetActive(k > 0); g.transform.SetPositionAndRotation(p, Quaternion.Euler(0, turn * Mathf.Rad2Deg, 0)); g.transform.localScale = scale; mats[g].SetFloat("_K", k); }
        void Rune(int i, float y, float size, float on, Vector3 p) => Put(runes[i], p.Up(y), Vector3.one * size, on, t * (i % 2 == 1 ? -.7f : .7f)); void Beam(Vector3 p, float r, float h, float on) => Put(pillar, p, new Vector3(r, h, r), on);
        void Aim(GameObject g, Vector3 tip, Vector3 dir, float len, float roll = 0, float k = 1) { g.SetActive(true); g.transform.SetPositionAndRotation(tip, Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(-dir, Game.cam.transform.position - tip), -dir), -dir) * Quaternion.Euler(0, roll * Mathf.Rad2Deg, 0)); g.transform.localScale = Vector3.one * len; mats[g].SetFloat("_K", k); }
        /** The wind-up they share: a circle on the ground, a column of light, the camera close to the hero. */
        void Windup(float until) { Rune(0, .08f, .1f + 4 * K(0, .7f), 1 - K(until + .4f, until + 1.4f), p0); Beam(p0, 1.5f * K(.3f, 1.1f) + .01f, 16, .35f * K(.3f, 1.1f) * (1 - K(until + .3f, until + .9f))); }
        float Close(float until, float side = 1) { float q = K(0, until); C.cam = At(D - L(2.9f, 2.2f, q), side * L(1.7f, -.5f, q), L(.4f, 1, q)); C.look = p0.Up(1.25f); return 40; } float WalkOff(float a, float b, float side = 1) { float q = K(a, b); C.cam = At(D + L(3.2f, 4.4f, q), side * L(1.1f, .5f, q), .75f); C.look = p0.Up(L(1.5f, 1.7f, q)); return 50; }

        void Frame()
        {
            if (kind == 0)
            {
                if (t < hit) Windup(Leap); if (t >= Leap && t < Dive) { float q = K(Leap, Apex + .25f); hero = Vector3.Lerp(p0, top, 1 - (1 - q) * (1 - q)).Up(K(Apex, Dive) * 1.2f); slow = t > Apex ? .4f : 1; } else if (t >= Dive && t < hit) { float q = (t - Dive) / (hit - Dive); hero = Vector3.Lerp(top.Up(1.2f), At(1.4f, 0, 1.2f), q * q); } else if (t >= hit + .5f) yaw += Mathf.PI; else if (t >= hit) hero = At(1.4f, 0, .2f); // walks out of the blast without looking back
                float form = K(Apex, 2.7f); if (form > 0 && t < hit) for (int i = 0; i < N; i++) { float q = Mathf.Clamp01((t - Rain - i * .05f) / .17f); var x = Vector3.Lerp(from[i], to[i], q * q); if (q <= 0) x.y += Mathf.Sin(t * 5 + i) * .12f; Aim(small[i], x, (to[i] - from[i]).normalized, 3.2f * Mathf.Clamp01(form * 2 - i % 9 / 9f) + .001f, Mathf.Sin(i * 7) * .7f); if (q >= 1 && fallen == i) { fallen++; B("crit", to[i], 1.2f); B("spark", to[i], 1.6f); if (i % 2 == 0) Sfx("exec_shing", .6f); B("stone", to[i], .8f, 8); Fx.Shake(.28f, .15f); Flash(); } }
                float gone = K(hit, hit + .9f); if (t < 2 || gone >= 1) return; var d = (f * -.35f).normalized.Y(-1.6f).normalized; var p = hero + d * (t < Dive ? 1.5f - 5.5f * (1 - K(2, 3)) : 5); if (t >= hit) p = At(.3f, 0, -1.2f); if (t < Dive) p.y += 3; Aim(big, p, d, 13 * K(2, 3) + .001f, .25f, K(2, 2.6f) * (1 - gone));
            }
            else if (kind == 1)
            {
                const float first = 1.05f, step = .17f; int i = Mathf.Min(Cuts - 1, Mathf.FloorToInt((t - first) / step)); if (t < first + .4f) Windup(first); if (t >= first && t < 3) { hero = Vector3.Lerp(path[i], path[i + 1], Mathf.Min(1, (t - first - i * step) / .11f)); yaw = U.Yaw(path[i + 1] - path[i]); } else if (t >= 3) yaw += Mathf.PI; // back turned to the boss
                for (int n = 0; n <= i && t < 5; n++) { float age = t - first - n * step; var d = path[n + 1] - path[n]; Aim(cuts[n], (path[n + 1] + d * .12f).Up(1), d.normalized, d.magnitude * 1.25f, 0, t < hit ? .22f + .8f * Mathf.Exp(-age * 7) + .25f * K(3.9f, 4.3f) : 2 * (1 - K(hit, hit + .6f))); }
            }
            else if (kind == 2)
            {
                if (t < 1.8f) Windup(1); float gone = 1 - K(5, 5.7f); for (int i = 0; i < 5; i++) { bool up = i > 0 || t >= 1.8f; Rune(i, i > 0 ? .5f + i * 5 : up ? .5f : .08f, up ? 2.6f + i * 1.7f + 1.2f * K(3.75f, 4.1f) : .1f + 4 * K(0, .7f), up ? K(1.05f + i * .27f, 1.4f + i * .27f) * gone * (1 + .8f * K(3.3f, 3.75f)) : 1, up ? c : p0); }
                if (t >= 3.3f && t < hit) Beam(c, .18f + .1f * Mathf.Sin(t * 60), 70, 2); if (t > 5.3f) yaw += Mathf.PI; // first the line it will follow
            }
            else if (kind > 3) Moment(); else
            {
                if (t < 2) Windup(1); float up = 1.2f + e.height * .5f; lift = 4.5f * K(1.3f, 3) + Mathf.Sin(t * 9) * .12f * K(1.3f, 2) * (1 - K(3.3f, 3.6f)); if (t > 4.3f) lift = Mathf.Max(0, 4.5f * (1 - Mathf.Pow((t - 4.3f) / (hit - 4.3f), 2))); float inn = Mathf.Clamp01((t - 3.6f) / .1f), rise = K(1.05f, 1.7f), turn = 1.2f * t + 7 * Mathf.Pow(Mathf.Max(0, Mathf.Min(t, 3.6f) - 1.4f), 1.6f); Rune(1, .1f, 1 + (e.radius + 5) * rise, t < hit ? rise : 0, c);
                if (rise > 0 && t < hit) for (int i = 0; i < N; i++) { int row = i % 3; float a = i * U.Tau * 3 / N + row * .35f + turn * (row == 1 ? -1 : 1), r = L(e.radius + 3.4f - row * .5f, .35f, inn); var x = c + U.Dir(a) * r + Vector3.up * (lift + L(-2, up + (row - 1) * 1.3f, rise)); var d = (c - x).Y(0).normalized; if (inn <= 0) d = Vector3.Lerp(d, U.Right(a) * (row == 1 ? 1 : -1), .55f); d.y = (1 - row) * .25f; Aim(small[i], x, d.normalized, 3 * rise + .001f, .4f); }
                if (t > hit + .9f) yaw += Mathf.PI;
            }
        }
        float View()
        {
            ref var a = ref C.cam; ref var b = ref C.look; float q, r, w; if (kind == 0)
            {
                if (t < Leap) return Close(Leap); if (t < Apex) { a = At(D + 4, 3, L(.7f, H * .55f, K(Leap, Apex))); b = hero.Up(1); return 58; } if (t < Rain) { q = K(Apex, Rain); a = At(L(-.4f, -3.2f, q), L(1.6f, .6f, q), H - L(.5f, 3, q)); b = At(3, 0, H + L(1.4f, 2.7f, q)); return L(56, 78, q); }
                if (t < Dive - .1f) { q = K(Rain, Dive); a = At(L(7, 5.5f, q) + e.radius, L(-8, -6.5f, q), 2.2f); b = At(0, 0, e.height * .45f + .8f); return 58; } if (t < hit + .75f) { a = At(6, 13 + e.radius, 3); b = At(.5f, 0, L(H * .62f, 4, K(Dive, hit))); return 66; } return WalkOff(hit + .75f, end);
            }
            if (kind == 1)
            {
                if (t < 1) return Close(1, -1); if (t < 3.05f) { w = L(.7f, 2.3f, K(.9f, 3.05f)); r = e.radius + 8.5f; a = At(Mathf.Cos(w) * r, Mathf.Sin(w) * r, 2.6f); b = At(0, 0, 1.6f); return 62; } if (t < hit + .02f) { q = K(3.05f, hit); a = At(D + L(2.4f, 3.1f, q), L(-.9f, -.5f, q), L(.5f, .9f, q)); b = p0.Up(1.25f); return 48; } if (t < hit + .7f) { a = At(D + 3, -9, 2.4f); b = At(1, 0, 2.4f); return 64; } return WalkOff(hit + .7f, end, -1);
            }
            if (kind == 2)
            {
                if (t < 1) return Close(1); if (t < 2.5f) { q = K(1, 2.5f); a = At(D + 1, L(3.5f, 5.5f, q), .7f); b = At(0, 0, L(3, 13, q)); return L(55, 76, q); } if (t < 3.3f) { a = At(2.5f, 1, L(36, 31, K(2.5f, 3.3f))); b = c; return 58; } if (t < 5.3f) { q = K(3.3f, 5.3f); a = At(8, L(-14, -11, q) - e.radius, 2.8f); b = At(2, 0, L(5, 6.5f, q)); return 72; } return WalkOff(5.3f, end);
            }
            if (kind > 3) return Film(); if (t < 1) return Close(1, -1); if (t < 3.35f) { q = K(1, 3.35f); w = L(-.5f, -2.6f, q); r = e.radius + L(10, 8, q); a = At(Mathf.Cos(w) * r, Mathf.Sin(w) * r, L(1.4f, 3.4f, q)); b = At(0, 0, lift + 1.2f + e.height * .3f); return 62; } if (t < 4.25f) { q = K(3.35f, 4.25f); a = At(D + 2.6f, L(1.5f, 1.1f, q), 1); b = At(0, 0, L(4.6f, 5.2f, q)); return 58; } if (t < hit + .9f) { a = At(7, 12 + e.radius, 1.6f); b = At(.5f, 0, 3.4f); return 62; } return WalkOff(hit + .9f, end, -1);
        }
        void Stop() { Strike(); for (int i = 0; i < lights.Count; i++) Out(i); UnityEngine.Object.Destroy(group); foreach (var m in mats.Values) UnityEngine.Object.Destroy(m); e.Sync(); Game.I.Dim(0); if (C.star != null) C.star.Release(); else P.Puppet(0, p0, back); P.TakeCamera(e, 1); done(); }
        public void Update(float dt)
        {
            if (t > .3f && Skip) { Stop(); return; } t += dt * (t > hit + .02f && t < hit + .12f ? .35f : 1); while (cue < cues.Count && t >= cues[cue].t) cues[cue++].fn(); foreach (Transform m in group.transform) m.gameObject.SetActive(false); foreach (var m in mats.Values) m.SetFloat("_T", t); hero = p0; yaw = back; slow = 1; Frame();
            if (t >= hit) { Rune(0, .08f, 2 + 9 * K(hit, hit + .9f), 1 - K(hit, end), c); Beam(c, .8f + 3 * K(hit, hit + .25f), 60, .8f * (1 - K(hit + hold, hit + hold + 1))); for (int i = 0; i < 3; i++) { float q = Mathf.Clamp01((t - hit - i * .16f) / .9f); Put(waves[i], c.Up(.3f + i * .7f), Vector3.one * (1 + 26 * (1 - (1 - q) * (1 - q))), q > 0 ? 1 - q : 0); } } // the blow itself looks the same whichever way it comes
            C.Puppet(dt * slow, hero, yaw); float dim = kind > 3 ? .5f : .74f; Game.I.Dim(t < hit ? dim * K(.1f, 1) : dim * (1 - K(hit, hit + .5f))); e.model.Locomotion(0); e.model.Update(dt * slow); e.model.root.position = e.pos.Up(lift); float zoom = View(); if (Game.depths is { } deep) zoom = deep.Below(ref C.cam, zoom); C.Place(zoom, 1.2f); if (t >= end) Stop();
        }
    }
}
